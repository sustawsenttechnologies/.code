using System.Diagnostics;
using System.Text;
using Code18.Format;
using Code18.Toolchains;

namespace Code18.Runtime.Core;

public sealed record ContainerSummary(string Path, ContainerProfile Profile, ContainerFlags Flags, int Sections, string Entry, long Bytes,
                                      ContainerManifest Manifest)
{
    public string Runtime => Manifest.Runtime;
    public string? Language => Manifest.Language;
    public bool IsGui => Manifest.IsGui;
}

/// <summary>
/// Executes a .code / .code18 container. The header is validated through a memory map (microseconds). Python
/// containers run straight from the map through the bootstrap; application containers are extracted once to the
/// app cache and started with the runtime their manifest names. Output is streamed as it arrives.
/// </summary>
public sealed class RunSession : IDisposable
{
    private Process? _process;
    private readonly Stopwatch _clock = new();

    public event Action<string, bool>? Output;   // (text, isError)
    public event Action<int, TimeSpan>? Exited;  // (exit code, wall time)

    public bool IsRunning => _process is { HasExited: false };
    public int? ProcessId => _process?.Id;
    public ContainerSummary? Container { get; private set; }

    public static ContainerSummary Inspect(string containerPath)
    {
        using var reader = ContainerReader.Open(containerPath);
        return Summarize(reader);
    }

    private static ContainerSummary Summarize(ContainerReader reader) =>
        new(reader.Path, reader.Header.Profile, reader.Header.Flags, reader.Sections.Count, reader.EntrySection.Name, reader.FileLength, reader.Manifest);

    /// <summary>Raised before a large application container is extracted for its first run.</summary>
    public event Action? Preparing;

    /// <exception cref="ContainerFormatException">The file is not a valid container.</exception>
    /// <exception cref="RuntimeNotFoundException">The language runtime the program needs is not installed.</exception>
    public void Start(string containerPath, IEnumerable<string>? args = null, string? workingDirectory = null, PythonInstallation? python = null)
    {
        if (IsRunning) throw new InvalidOperationException("A program is already running.");
        _clock.Restart();
        ProcessStartInfo psi;
        using (var reader = ContainerReader.Open(containerPath))
        {
            Container = Summarize(reader);
            psi = Container.Manifest.IsPython ? PythonStart(Container, args, python) : AppStart(reader, Container, args);
        }
        psi.Environment["CODE18_CONTAINER"] = Container.Path;
        Launch(psi, workingDirectory ?? Path.GetDirectoryName(Container.Path)!);
    }

    /// <summary>Runs a natively built program: its files in <paramref name="appDirectory"/>, started as the manifest says.</summary>
    /// <exception cref="RuntimeNotFoundException">The language runtime the program needs is not installed.</exception>
    public void StartNative(string appDirectory, ContainerManifest manifest, IEnumerable<string>? args = null, string? workingDirectory = null)
    {
        if (IsRunning) throw new InvalidOperationException("A program is already running.");
        _clock.Restart();
        string entry = Path.Combine(appDirectory, (manifest.Entry ?? "").Replace('/', '\\'));
        Container = new ContainerSummary(entry, default, default, 0, manifest.Entry ?? "", 0, manifest);
        ProcessStartInfo psi;
        if (manifest.IsPython)
        {
            var python = PythonLocator.Find() ?? throw new PythonNotFoundException();
            psi = new ProcessStartInfo(python.Executable) { ArgumentList = { "-X", "utf8", "-u", entry } };
            foreach (string a in args ?? []) psi.ArgumentList.Add(a);
            psi.Environment["PYTHONIOENCODING"] = "utf-8";
        }
        else psi = Prepare(RuntimeLauncher.Plan(manifest, appDirectory), manifest.Runtime, args);
        Launch(psi, workingDirectory ?? appDirectory);
    }

    private void Launch(ProcessStartInfo psi, string workingDirectory)
    {
        psi.UseShellExecute = false;
        psi.RedirectStandardInput = true;
        psi.RedirectStandardOutput = true;
        psi.RedirectStandardError = true;
        psi.CreateNoWindow = true;
        psi.StandardOutputEncoding = Encoding.UTF8;
        psi.StandardErrorEncoding = Encoding.UTF8;
        psi.StandardInputEncoding = new UTF8Encoding(false);
        psi.WorkingDirectory = workingDirectory;
        psi.Environment["CODE18_RUNTIME"] = "1";

        var p = new Process { StartInfo = psi, EnableRaisingEvents = true };
        p.Exited += OnExited;
        if (!p.Start()) throw new InvalidOperationException("Could not start the program.");
        _process = p;
        _ = PumpAsync(p.StandardOutput, false);
        _ = PumpAsync(p.StandardError, true);
    }

    private static ProcessStartInfo PythonStart(ContainerSummary c, IEnumerable<string>? args, PythonInstallation? python)
    {
        python ??= PythonLocator.Find() ?? throw new PythonNotFoundException();
        var psi = new ProcessStartInfo(python.Executable);
        psi.ArgumentList.Add("-X");
        psi.ArgumentList.Add("utf8");
        psi.ArgumentList.Add("-u");   // unbuffered: output appears immediately
        psi.ArgumentList.Add("-B");   // never write .pyc next to user files
        psi.ArgumentList.Add(RuntimePaths.EnsureBootstrap());
        psi.ArgumentList.Add(c.Path);
        foreach (string a in args ?? []) psi.ArgumentList.Add(a);
        psi.Environment["PYTHONIOENCODING"] = "utf-8";
        psi.Environment["PYTHONUNBUFFERED"] = "1";
        return psi;
    }

    private ProcessStartInfo AppStart(ContainerReader reader, ContainerSummary c, IEnumerable<string>? args)
    {
        // Check the runtime before spending time on extraction.
        string[] ids = RuntimeLauncher.ToolchainsFor(c.Runtime);
        if (ids.Length > 0 && ToolchainLocator.FindAny(ids) is null) throw new RuntimeNotFoundException(c.Runtime, ids);
        Preparing?.Invoke();
        return Prepare(RuntimeLauncher.Plan(c.Manifest, AppCache.Extract(reader)), c.Runtime, args);
    }

    private static ProcessStartInfo Prepare(LaunchPlan plan, string runtime, IEnumerable<string>? args)
    {
        var psi = new ProcessStartInfo(plan.Executable);
        foreach (string a in plan.Arguments) psi.ArgumentList.Add(a);
        foreach (string a in args ?? []) psi.ArgumentList.Add(a);
        foreach (var (k, v) in plan.Environment) psi.Environment[k] = v;
        // Ask common runtimes not to buffer or colour their output: it goes to a pipe, not a console.
        psi.Environment["NO_COLOR"] = "1";
        psi.Environment["DOTNET_SYSTEM_CONSOLE_ALLOW_ANSI_COLOR_REDIRECTION"] = "0";
        psi.Environment["PYTHONUNBUFFERED"] = "1";
        if (runtime == ContainerRuntimes.Java) psi.Environment["JAVA_TOOL_OPTIONS"] = "-Dstdout.encoding=UTF-8 -Dstderr.encoding=UTF-8";
        return psi;
    }

    private int _pumpsDone;

    private async Task PumpAsync(StreamReader reader, bool isError)
    {
        var buffer = new char[4096];
        try
        {
            int n;
            while ((n = await reader.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(false)) > 0)
                Output?.Invoke(new string(buffer, 0, n), isError);
        }
        catch (Exception) { /* process torn down */ }
        finally
        {
            if (Interlocked.Increment(ref _pumpsDone) == 2) RaiseExitedOnce();
        }
    }

    private int _exitRaised;

    private void OnExited(object? sender, EventArgs e)
    {
        // Wait for the output pumps to drain; they raise Exited once both streams are closed.
        if (Volatile.Read(ref _pumpsDone) == 2) RaiseExitedOnce();
    }

    private void RaiseExitedOnce()
    {
        var p = _process;
        if (p is null) return;
        try { if (!p.HasExited) p.WaitForExit(); } catch (Exception) { }
        if (Interlocked.Exchange(ref _exitRaised, 1) == 1) return;
        int code;
        try { code = p.ExitCode; } catch (Exception) { code = -1; }
        _clock.Stop();
        Exited?.Invoke(code, _clock.Elapsed);
    }

    public void WriteInput(string line)
    {
        var p = _process;
        if (p is null || p.HasExited) return;
        try
        {
            p.StandardInput.Write(line + "\n");
            p.StandardInput.Flush();
        }
        catch (IOException) { }
    }

    public void CloseInput()
    {
        try { _process?.StandardInput.Close(); } catch (IOException) { }
    }

    public void Stop()
    {
        try
        {
            if (_process is { HasExited: false } p) p.Kill(entireProcessTree: true);
        }
        catch (Exception) { }
    }

    public void Dispose()
    {
        Stop();
        _process?.Dispose();
    }
}
