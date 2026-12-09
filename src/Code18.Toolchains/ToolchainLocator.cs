using System.Collections.Concurrent;
using System.Diagnostics;

namespace Code18.Toolchains;

/// <summary>
/// Finds toolchains: first the ones .code 18 installed (toolchains.json), then well-known system locations
/// (PATH, JAVA_HOME, %USERPROFILE%\.cargo, Program Files, Visual Studio via vswhere).
/// </summary>
public static class ToolchainLocator
{
    private static readonly ConcurrentDictionary<string, InstalledToolchain?> Cache = new(StringComparer.OrdinalIgnoreCase);

    public static void Refresh() => Cache.Clear();

    public static InstalledToolchain? Find(string id) => Cache.GetOrAdd(id, FindCore);

    /// <summary>First available toolchain of the given ids.</summary>
    public static InstalledToolchain? FindAny(params string[] ids) => ids.Select(Find).FirstOrDefault(t => t is not null);

    public static IReadOnlyList<InstalledToolchain> FindAll() =>
        ToolchainCatalog.All.Select(d => Find(d.Id)).Where(t => t is not null).Select(t => t!).ToList();

    public static bool IsManaged(string id) => ToolchainState.Load().Any(e => e.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    private static InstalledToolchain? FindCore(string id)
    {
        var managed = ToolchainState.Load().FirstOrDefault(e => e.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
        if (managed is not null && File.Exists(managed.Executable))
        {
            string version = managed.Version;
            // Older builds could record a tool's error message as its version; check the tool again and correct it.
            if (!IsVersion(version))
            {
                version = ProbeVersion(managed.Id, managed.Executable, managed.Home) ?? "";
                if (version.Length > 0) ToolchainState.Upsert(managed with { Version = version });
            }
            return new InstalledToolchain(managed.Id, version, managed.Home, managed.Executable, Managed: true);
        }

        string? exe = SystemCandidates(id).FirstOrDefault(File.Exists);
        if (exe is null) return null;
        string home = HomeFromExecutable(id, exe);
        return new InstalledToolchain(id, ProbeVersion(id, exe) ?? "", home, exe, Managed: false);
    }

    private static string HomeFromExecutable(string id, string exe)
    {
        string dir = Path.GetDirectoryName(exe)!;
        if (id == "msvc") return Path.GetFullPath(Path.Combine(dir, "..", "..", ".."));
        return Path.GetFileName(dir).Equals("bin", StringComparison.OrdinalIgnoreCase) ? Path.GetDirectoryName(dir)! : dir;
    }

    private static IEnumerable<string> SystemCandidates(string id)
    {
        string user = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        string? javaHome = Environment.GetEnvironmentVariable("JAVA_HOME");
        switch (id)
        {
            case "python":
                if (PythonLocator.Find() is { } py) yield return py.Executable;
                break;
            case "node": foreach (var p in OnPath("node.exe")) yield return p; yield return Path.Combine(pf, "nodejs", "node.exe"); break;
            case "typescript": foreach (var p in OnPath("tsc.exe")) yield return p; break;
            case "deno": foreach (var p in OnPath("deno.exe")) yield return p; yield return Path.Combine(user, ".deno", "bin", "deno.exe"); break;
            case "bun": foreach (var p in OnPath("bun.exe")) yield return p; yield return Path.Combine(user, ".bun", "bin", "bun.exe"); break;
            case "dotnet":
                string sdkRoot = Path.Combine(pf, "dotnet");
                if (Directory.Exists(Path.Combine(sdkRoot, "sdk")) && Directory.EnumerateDirectories(Path.Combine(sdkRoot, "sdk")).Any())
                    yield return Path.Combine(sdkRoot, "dotnet.exe");
                break;
            case "dotnet-runtime":
                if (Directory.Exists(Path.Combine(pf, "dotnet", "shared", "Microsoft.WindowsDesktop.App")))
                    yield return Path.Combine(pf, "dotnet", "dotnet.exe");
                break;
            case "msvc":
                if (FindVcVars() is { } vcvars) yield return vcvars;
                break;
            case "llvm-mingw": foreach (var p in OnPath("clang++.exe").Concat(OnPath("g++.exe"))) yield return p; break;
            case "rust": yield return Path.Combine(user, ".cargo", "bin", "cargo.exe"); foreach (var p in OnPath("cargo.exe")) yield return p; break;
            case "go": foreach (var p in OnPath("go.exe")) yield return p; yield return Path.Combine(pf, "Go", "bin", "go.exe"); break;
            case "zig": foreach (var p in OnPath("zig.exe")) yield return p; break;
            case "java":
                if (javaHome is not null) yield return Path.Combine(javaHome, "bin", "javac.exe");
                foreach (var p in OnPath("javac.exe")) yield return p;
                break;
            case "java-runtime":
                if (Find("java") is { } jdk) yield return Path.Combine(jdk.Home, "bin", "java.exe");
                if (javaHome is not null) yield return Path.Combine(javaHome, "bin", "java.exe");
                foreach (var p in OnPath("java.exe")) yield return p;
                break;
            case "kotlin": foreach (var p in OnPath("kotlinc.bat")) yield return p; break;
            case "php": foreach (var p in OnPath("php.exe")) yield return p; break;
            case "ruby": foreach (var p in OnPath("ruby.exe")) yield return p; break;
            case "dart": foreach (var p in OnPath("dart.exe")) yield return p; break;
        }
    }

    public static IEnumerable<string> OnPath(string fileName)
    {
        string path = Environment.GetEnvironmentVariable("PATH") ?? "";
        foreach (string dir in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            string candidate;
            try { candidate = Path.Combine(dir.Trim().Trim('"'), fileName); }
            catch (ArgumentException) { continue; }
            // Microsoft Store aliases are zero-byte placeholders that open the Store.
            if (File.Exists(candidate) && !(candidate.Contains("WindowsApps", StringComparison.OrdinalIgnoreCase) && new FileInfo(candidate).Length == 0))
                yield return candidate;
        }
    }

    /// <summary>vcvars64.bat of the newest Visual Studio / Build Tools that has the x64 C++ tools.</summary>
    public static string? FindVcVars()
    {
        string vswhere = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Microsoft Visual Studio", "Installer", "vswhere.exe");
        if (!File.Exists(vswhere)) return null;
        string? path = RunCapture(vswhere, ["-latest", "-products", "*", "-requires", "Microsoft.VisualStudio.Component.VC.Tools.x86.x64",
                                            "-property", "installationPath"], 10000);
        if (string.IsNullOrWhiteSpace(path)) return null;
        string vcvars = Path.Combine(path.Trim(), "VC", "Auxiliary", "Build", "vcvars64.bat");
        return File.Exists(vcvars) ? vcvars : null;
    }

    /// <summary>Version reported by the tool, or null when it does not start or reports no version.</summary>
    /// <param name="home">Toolchain folder; its own settings (RUSTUP_HOME, JAVA_HOME, ...) are used for the check.</param>
    public static string? ProbeVersion(string id, string exe, string? home = null) => Check(id, exe, home, out _);

    /// <summary>
    /// Runs the tool's version command with the toolchain's own environment. Returns the version, or null with a
    /// readable reason when the tool does not start.
    /// </summary>
    public static string? Check(string id, string exe, string? home, out string? problem, int timeoutMs = 15000)
    {
        problem = null;
        if (!File.Exists(exe)) { problem = $"{Path.GetFileName(exe)} is missing."; return null; }
        string? version = ProbeCore(id, exe, home, timeoutMs, out int exitCode, out string? output);
        if (version is not null) return version;
        problem = exitCode switch
        {
            // STATUS_DLL_NOT_FOUND / STATUS_INVALID_IMAGE_FORMAT: a Windows library the tool needs is not installed.
            -1073741515 or -1073741701 => "a required Windows component is missing. Install the latest Microsoft Visual C++ Redistributable (x64) and try again.",
            int.MinValue => "it did not respond.",
            _ => FirstLine(output) is { Length: > 0 } line ? line : $"it exited with code {exitCode}.",
        };
        return null;
    }

    private static string? FirstLine(string? text) =>
        text?.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault();

    /// <summary>True for "1.2", "1.2.3", "25.0.5.1+2", "20261202"; false for messages and empty text.</summary>
    public static bool IsVersion(string? text) =>
        !string.IsNullOrWhiteSpace(text) && System.Text.RegularExpressions.Regex.IsMatch(text, @"^v?\d+([.\-+][\w.+\-]*)?$");

    private static string? ProbeCore(string id, string exe, string? home, int timeoutMs, out int exitCode, out string? output)
    {
        exitCode = 0; output = null;
        var def = ToolchainCatalog.Get(id);
        if (id == "msvc")
        {
            string vswhere = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Microsoft Visual Studio", "Installer", "vswhere.exe");
            string? vs = RunCapture(vswhere, ["-latest", "-products", "*", "-property", "catalog_productDisplayVersion"], 10000)?.Trim();
            return IsVersion(vs) ? vs : null;
        }
        if (id == "python" && PythonLocator.Find() is { } py && py.Executable == exe) return py.Version.ToString();
        output = RunCapture(exe, def?.VersionArguments ?? ["--version"], timeoutMs, ToolchainEnvironment.ForHome(id, home ?? HomeFromExecutable(id, exe), exe), out exitCode);
        if (output is null) { exitCode = int.MinValue; return null; }
        return exitCode == 0 ? ExtractVersion(output) : null;
    }

    /// <summary>First version-looking token ("1.2.3") of a tool's version banner; null when there is none.</summary>
    public static string? ExtractVersion(string text)
    {
        // Error lines ("error: ...") never count, even when they mention a version.
        foreach (string line in text.Split('\n'))
        {
            if (line.TrimStart().StartsWith("error", StringComparison.OrdinalIgnoreCase)) continue;
            var m = System.Text.RegularExpressions.Regex.Match(line, @"\d+\.\d+(\.\d+)?([.\-+][\w.]+)?");
            if (m.Success) return m.Value;
        }
        return null;
    }

    /// <summary>Runs a tool and returns stdout + stderr (null when it cannot be started or times out).</summary>
    public static string? RunCapture(string exe, IEnumerable<string> args, int timeoutMs, IReadOnlyDictionary<string, string>? env = null) =>
        RunCapture(exe, args, timeoutMs, env, out _);

    /// <summary>Same as <see cref="RunCapture(string, IEnumerable{string}, int, IReadOnlyDictionary{string, string}?)"/>, with the exit code.</summary>
    public static string? RunCapture(string exe, IEnumerable<string> args, int timeoutMs, IReadOnlyDictionary<string, string>? env, out int exitCode)
    {
        exitCode = -1;
        try
        {
            var psi = new ProcessStartInfo(exe)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };
            foreach (var a in args) psi.ArgumentList.Add(a);
            if (env is not null) foreach (var (k, v) in env) psi.Environment[k] = v;
            using var p = Process.Start(psi);
            if (p is null) return null;
            var stdout = p.StandardOutput.ReadToEndAsync();
            var stderr = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(timeoutMs))
            {
                try { p.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
                return null;
            }
            exitCode = p.ExitCode;
            return (stdout.Result + "\n" + stderr.Result).Trim();
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
        {
            return null;
        }
    }
}

/// <summary>Environment variables that make a toolchain (and the ones it depends on) usable from a child process.</summary>
public static class ToolchainEnvironment
{
    /// <summary>Directories that hold the executables of an installed toolchain.</summary>
    public static IEnumerable<string> BinDirectories(InstalledToolchain t)
    {
        yield return Path.GetDirectoryName(t.Executable)!;
        switch (t.Id)
        {
            case "python": yield return Path.Combine(t.Home, "Scripts"); break;
            case "rust": yield return Path.Combine(t.Home, "cargo", "bin"); break;
            case "java" or "java-runtime" or "kotlin" or "dart" or "ruby" or "llvm-mingw" or "go": yield return Path.Combine(t.Home, "bin"); break;
        }
    }

    /// <summary>Variables for running tools of <paramref name="ids"/> (PATH entries are prepended).</summary>
    public static Dictionary<string, string> For(params string[] ids)
    {
        var env = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var paths = new List<string>();
        var wanted = new List<string>(ids);
        // Kotlin and Java tooling need a JDK; TypeScript projects usually run on Node.
        if (wanted.Contains("kotlin") && !wanted.Contains("java")) wanted.Add("java");
        foreach (string id in wanted.Distinct())
        {
            // Avoid recursion while the locator itself probes versions.
            var t = ToolchainState.Load().FirstOrDefault(e => e.Id == id) is { } m
                ? new InstalledToolchain(m.Id, m.Version, m.Home, m.Executable, true)
                : null;
            if (t is not null) Add(t, env, paths);
        }
        return Finish(env, paths);
    }

    /// <summary>
    /// Variables for running the toolchain in <paramref name="home"/> itself, also before it is recorded (right after
    /// installation) and for copies found on the system. Required toolchains (a JDK for Kotlin) come from the records.
    /// </summary>
    public static Dictionary<string, string> ForHome(string id, string home, string exe)
    {
        var env = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var paths = new List<string>();
        // Only the toolchain's own layout: a system Rust in %USERPROFILE%\.cargo keeps rustup's default folders.
        if (!(id == "rust" && !Directory.Exists(Path.Combine(home, "rustup"))))
            Add(new InstalledToolchain(id, "", home, exe, true), env, paths);
        var requires = (ToolchainCatalog.Get(id)?.Requires ?? []).Concat(id == "kotlin" ? ["java"] : Array.Empty<string>());
        foreach (string dep in requires.Distinct())
            if (!env.ContainsKey(dep) && ToolchainState.Load().FirstOrDefault(e => e.Id == dep) is { } m)
                Add(new InstalledToolchain(m.Id, m.Version, m.Home, m.Executable, true), env, paths);
        return Finish(env, paths);
    }

    private static void Add(InstalledToolchain t, Dictionary<string, string> env, List<string> paths)
    {
        paths.AddRange(BinDirectories(t).Where(Directory.Exists));
        switch (t.Id)
        {
            case "rust":
                env["RUSTUP_HOME"] = Path.Combine(t.Home, "rustup");
                env["CARGO_HOME"] = Path.Combine(t.Home, "cargo");
                break;
            case "java":
                env["JAVA_HOME"] = t.Home;
                break;
            case "dotnet" or "dotnet-runtime":
                env["DOTNET_ROOT"] = t.Home;
                env["DOTNET_MULTILEVEL_LOOKUP"] = "0";
                break;
        }
    }

    private static Dictionary<string, string> Finish(Dictionary<string, string> env, List<string> paths)
    {
        env["DOTNET_NOLOGO"] = "1";
        if (paths.Count > 0)
            env["PATH"] = string.Join(Path.PathSeparator, paths.Distinct(StringComparer.OrdinalIgnoreCase)) + Path.PathSeparator +
                          (Environment.GetEnvironmentVariable("PATH") ?? "");
        return env;
    }
}
