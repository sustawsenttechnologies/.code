using System.Diagnostics;
using Microsoft.Win32;

namespace Code18.Toolchains;

public sealed record PythonInstallation(string Executable, Version Version, string Source);

/// <summary>
/// Finds a CPython 3.8+ interpreter. Order: CODE18_PYTHON env var, a bundled "python\python.exe" next to the
/// runtime, the copy installed by .code 18 Setup, a cached path, the PEP 514 registry entries, the "py" launcher, then PATH.
/// The result is cached in %LOCALAPPDATA%\code18 so later starts cost a single File.Exists.
/// </summary>
public static class PythonLocator
{
    private static readonly Version Minimum = new(3, 8);
    private static PythonInstallation? _cached;

    public static string CacheFile => Path.Combine(ToolchainPaths.DataDirectory, "python.path");

    public static PythonInstallation? Find(bool refresh = false)
    {
        if (!refresh && _cached is not null && File.Exists(_cached.Executable)) return _cached;

        string? env = Environment.GetEnvironmentVariable("CODE18_PYTHON");
        if (!string.IsNullOrWhiteSpace(env) && File.Exists(env))
            return _cached = new PythonInstallation(env, new Version(3, 0), "CODE18_PYTHON");

        string bundled = Path.Combine(AppContext.BaseDirectory, "python", "python.exe");
        if (File.Exists(bundled))
            return _cached = new PythonInstallation(bundled, new Version(3, 0), "bundled");

        // Installed by .code 18 Setup (Toolchains\python).
        var managed = ToolchainState.Load().FirstOrDefault(e => e.Id == "python");
        if (managed is not null && File.Exists(managed.Executable))
            return _cached = new PythonInstallation(managed.Executable,
                Version.TryParse(managed.Version, out var mv) ? mv : new Version(3, 0), ".code 18");

        if (!refresh && TryReadCache() is { } fromCache) return _cached = fromCache;

        var found = FromRegistry().Concat(FromPyLauncher()).Concat(FromPath())
            .Where(p => p.Version >= Minimum)
            .OrderByDescending(p => p.Version)
            .FirstOrDefault();
        if (found is not null)
        {
            _cached = found;
            TryWriteCache(found);
        }
        return found;
    }

    private static PythonInstallation? TryReadCache()
    {
        try
        {
            if (!File.Exists(CacheFile)) return null;
            var parts = File.ReadAllText(CacheFile).Split('|');
            if (parts.Length == 2 && File.Exists(parts[0]) && Version.TryParse(parts[1], out var v))
                return new PythonInstallation(parts[0], v, "cache");
        }
        catch (IOException) { }
        return null;
    }

    private static void TryWriteCache(PythonInstallation p)
    {
        try
        {
            Directory.CreateDirectory(ToolchainPaths.DataDirectory);
            File.WriteAllText(CacheFile, p.Executable + "|" + p.Version);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private static IEnumerable<PythonInstallation> FromRegistry()
    {
        var hives = new[]
        {
            (Registry.CurrentUser, RegistryView.Default),
            (Registry.LocalMachine, RegistryView.Registry64),
            (Registry.LocalMachine, RegistryView.Registry32),
        };
        foreach (var (hive, view) in hives)
        {
            RegistryKey? core = null;
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(hive == Registry.CurrentUser ? RegistryHive.CurrentUser : RegistryHive.LocalMachine, view);
                core = baseKey.OpenSubKey(@"Software\Python\PythonCore");
            }
            catch (Exception) { }
            if (core is null) continue;
            using (core)
            {
                foreach (string tag in core.GetSubKeyNames())
                {
                    using var install = core.OpenSubKey(tag + @"\InstallPath");
                    if (install is null) continue;
                    string? exe = install.GetValue("ExecutablePath") as string;
                    if (string.IsNullOrEmpty(exe))
                    {
                        string? dir = install.GetValue(null) as string;
                        if (!string.IsNullOrEmpty(dir)) exe = Path.Combine(dir, "python.exe");
                    }
                    if (exe is null || !File.Exists(exe)) continue;
                    string versionText = new string(tag.TakeWhile(c => char.IsDigit(c) || c == '.').ToArray());
                    if (Version.TryParse(versionText, out var v))
                        yield return new PythonInstallation(exe, v, "registry");
                }
            }
        }
    }

    private static IEnumerable<PythonInstallation> FromPyLauncher()
    {
        string launcher = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "py.exe");
        if (!File.Exists(launcher))
            launcher = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Python", "Launcher", "py.exe");
        if (!File.Exists(launcher)) yield break;
        var probe = Probe(launcher, "-3");
        if (probe is not null) yield return probe with { Source = "py launcher" };
    }

    private static IEnumerable<PythonInstallation> FromPath()
    {
        string path = Environment.GetEnvironmentVariable("PATH") ?? "";
        foreach (string dir in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            string exe;
            try { exe = Path.Combine(dir.Trim('"'), "python.exe"); }
            catch (ArgumentException) { continue; }
            if (!File.Exists(exe)) continue;
            // The Microsoft Store alias is a zero-byte reparse point that opens the Store when Python is absent.
            if (exe.Contains("WindowsApps", StringComparison.OrdinalIgnoreCase) && new FileInfo(exe).Length == 0)
            {
                var probe = Probe(exe, null);
                if (probe is not null) yield return probe with { Source = "PATH (Store)" };
                continue;
            }
            var p = Probe(exe, null);
            if (p is not null) yield return p with { Source = "PATH" };
        }
    }

    /// <summary>Runs the interpreter once to learn its real path and version.</summary>
    private static PythonInstallation? Probe(string exe, string? extraArg)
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
            if (extraArg is not null) psi.ArgumentList.Add(extraArg);
            psi.ArgumentList.Add("-c");
            psi.ArgumentList.Add("import sys;print(sys.executable);print('%d.%d.%d'%sys.version_info[:3])");
            using var p = Process.Start(psi);
            if (p is null) return null;
            if (!p.WaitForExit(4000)) { try { p.Kill(); } catch { } return null; }
            var lines = p.StandardOutput.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (p.ExitCode != 0 || lines.Length < 2) return null;
            return File.Exists(lines[0]) && Version.TryParse(lines[1], out var v) ? new PythonInstallation(lines[0], v, "probe") : null;
        }
        catch (Exception) { return null; }
    }
}
