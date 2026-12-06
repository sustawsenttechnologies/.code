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
            return new InstalledToolchain(managed.Id, managed.Version, managed.Home, managed.Executable, Managed: true);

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

    public static string? ProbeVersion(string id, string exe)
    {
        var def = ToolchainCatalog.Get(id);
        if (id == "msvc")
        {
            string vswhere = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Microsoft Visual Studio", "Installer", "vswhere.exe");
            return RunCapture(vswhere, ["-latest", "-products", "*", "-property", "catalog_productDisplayVersion"], 10000)?.Trim();
        }
        if (id == "python" && PythonLocator.Find() is { } py && py.Executable == exe) return py.Version.ToString();
        string? text = RunCapture(exe, def?.VersionArguments ?? ["--version"], 15000, ToolchainEnvironment.For(id));
        return text is null ? null : ExtractVersion(text);
    }

    /// <summary>First version-looking token ("1.2.3") of a tool's version banner.</summary>
    public static string? ExtractVersion(string text)
    {
        var m = System.Text.RegularExpressions.Regex.Match(text, @"\d+\.\d+(\.\d+)?([.\-+][\w.]+)?");
        return m.Success ? m.Value : text.Split('\n').FirstOrDefault()?.Trim();
    }

    /// <summary>Runs a tool and returns stdout + stderr (null when it cannot be started or times out).</summary>
    public static string? RunCapture(string exe, IEnumerable<string> args, int timeoutMs, IReadOnlyDictionary<string, string>? env = null)
    {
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
            if (t is null) continue;
            paths.AddRange(BinDirectories(t).Where(Directory.Exists));
            switch (id)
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
        env["DOTNET_NOLOGO"] = "1";
        if (paths.Count > 0)
            env["PATH"] = string.Join(Path.PathSeparator, paths.Distinct(StringComparer.OrdinalIgnoreCase)) + Path.PathSeparator +
                          (Environment.GetEnvironmentVariable("PATH") ?? "");
        return env;
    }
}
