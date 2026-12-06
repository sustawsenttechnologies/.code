using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace Code18.Compiler.Projects;

/// <summary>
/// Runs a build tool and reports its output line by line. Tools disagree on output encoding (Rust, Go and Node write
/// UTF-8; MSVC and MSBuild write the console code page), so each line is decoded as UTF-8 when it is valid UTF-8 and
/// with the OEM code page otherwise.
/// </summary>
public static class ToolRunner
{
    private static readonly Encoding StrictUtf8 = new UTF8Encoding(false, throwOnInvalidBytes: true);
    private static readonly Lazy<Encoding> Oem = new(() =>
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        try { return Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage); }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException) { return Encoding.Latin1; }
    });

    public static async Task<int> RunAsync(string exe, IEnumerable<string> args, string workingDirectory,
        IReadOnlyDictionary<string, string>? environment, Action<string> onLine, CancellationToken ct)
    {
        var psi = new ProcessStartInfo(exe)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
            CreateNoWindow = true,
            WorkingDirectory = workingDirectory,
        };
        foreach (string a in args) psi.ArgumentList.Add(a);
        if (environment is not null)
            foreach (var (k, v) in environment) psi.Environment[k] = v;
        psi.Environment["NO_COLOR"] = "1";
        psi.Environment["CLICOLOR"] = "0";
        psi.Environment["CARGO_TERM_COLOR"] = "never";
        psi.Environment["DOTNET_NOLOGO"] = "1";
        psi.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        psi.Environment["DOTNET_SKIP_FIRST_TIME_EXPERIENCE"] = "1";
        psi.Environment["NPM_CONFIG_UPDATE_NOTIFIER"] = "false";
        psi.Environment["NPM_CONFIG_FUND"] = "false";

        using var p = new Process { StartInfo = psi };
        try
        {
            if (!p.Start()) throw new InvalidOperationException($"Could not start {Path.GetFileName(exe)}.");
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            throw new InvalidOperationException($"Could not start {exe}: {ex.Message}", ex);
        }
        p.StandardInput.Close();
        using var reg = ct.Register(() =>
        {
            try { if (!p.HasExited) p.Kill(entireProcessTree: true); }
            catch (Exception) { }
        });
        var outTask = PumpAsync(p.StandardOutput.BaseStream, onLine);
        var errTask = PumpAsync(p.StandardError.BaseStream, onLine);
        await Task.WhenAll(outTask, errTask).ConfigureAwait(false);
        await p.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false);
        ct.ThrowIfCancellationRequested();
        return p.ExitCode;
    }

    private static async Task PumpAsync(Stream stream, Action<string> onLine)
    {
        var buffer = new byte[8192];
        var line = new MemoryStream();
        int n;
        while ((n = await stream.ReadAsync(buffer).ConfigureAwait(false)) > 0)
        {
            int start = 0;
            for (int i = 0; i < n; i++)
            {
                if (buffer[i] != (byte)'\n') continue;
                line.Write(buffer, start, i - start);
                Emit(line, onLine);
                start = i + 1;
            }
            line.Write(buffer, start, n - start);
        }
        if (line.Length > 0) Emit(line, onLine);
    }

    private static void Emit(MemoryStream line, Action<string> onLine)
    {
        var bytes = line.GetBuffer().AsSpan(0, (int)line.Length);
        string text;
        try { text = StrictUtf8.GetString(bytes); }
        catch (DecoderFallbackException) { text = Oem.Value.GetString(bytes); }
        line.SetLength(0);
        text = StripAnsi(text.TrimEnd('\r'));
        lock (onLine) onLine(text);
    }

    private static string StripAnsi(string s) =>
        s.Contains('\u001b') ? System.Text.RegularExpressions.Regex.Replace(s, @"\u001b\[[0-9;?]*[A-Za-z]", "") : s;

    /// <summary>Full path of a program on a PATH value, or null.</summary>
    public static string? FindOnPath(string fileName, string? pathValue)
    {
        foreach (string dir in (pathValue ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            try
            {
                string candidate = Path.Combine(dir.Trim().Trim('"'), fileName);
                if (File.Exists(candidate)) return candidate;
            }
            catch (ArgumentException) { }
        }
        return null;
    }
}
