using System.Collections;
using System.IO;
using Code18.Toolchains;

namespace Code18.IDE.Terminal;

/// <summary>A shell the Terminal panel can open.</summary>
public sealed record TerminalShell(string Id, string Name, string CommandLine);

/// <summary>
/// Shells for the Terminal panel and the environment every session starts with: every installed language on PATH
/// with its own variables and the MSVC C++ tools when they are installed, so a project builds in the terminal exactly
/// as it does in the editor. dotcode is there only when the user installed .code 18 Build Tools; the editor brings none.
/// </summary>
public static class TerminalShells
{
    private static Task<Dictionary<string, string>>? _environment;

    /// <summary>PowerShell 7 when installed, else Windows PowerShell; Command Prompt; Git Bash when installed.</summary>
    public static IReadOnlyList<TerminalShell> Available()
    {
        var list = new List<TerminalShell>();
        string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        string? pwsh = ToolchainLocator.OnPath("pwsh.exe").FirstOrDefault()
                       ?? new[] { Path.Combine(pf, "PowerShell", "7", "pwsh.exe") }.FirstOrDefault(File.Exists);
        list.Add(pwsh is not null
            ? new TerminalShell("pwsh", "PowerShell", $"\"{pwsh}\" -NoLogo")
            : new TerminalShell("powershell", "PowerShell", $"\"{Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe")}\" -NoLogo"));
        list.Add(new TerminalShell("cmd", "Command Prompt", $"\"{Path.Combine(Environment.SystemDirectory, "cmd.exe")}\""));
        string bash = Path.Combine(pf, "Git", "bin", "bash.exe");
        if (File.Exists(bash)) list.Add(new TerminalShell("bash", "Git Bash", $"\"{bash}\" --login -i"));
        return list;
    }

    /// <summary>Forget the prepared environment (after languages were installed or removed).</summary>
    public static void Refresh() => _environment = null;

    /// <summary>The environment for new sessions, prepared once in the background (MSVC's vcvars takes a moment).</summary>
    public static Task<Dictionary<string, string>> EnvironmentAsync()
    {
        // Build Tools installed or removed since: prepare it again (dotcode comes or goes).
        if (_builtFor != BuildTools.HomeDirectory) { _environment = null; _builtFor = BuildTools.HomeDirectory; }
        return _environment ??= Task.Run(Build);
    }

    private static string? _builtFor = BuildTools.HomeDirectory;

    private static Dictionary<string, string> Build()
    {
        var env = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (DictionaryEntry e in Environment.GetEnvironmentVariables()) env[(string)e.Key] = (string?)e.Value ?? "";

        // MSVC: the variables vcvars64.bat sets (cl, link, INCLUDE, LIB ...).
        if (ToolchainLocator.FindVcVars() is { } vcvars)
        {
            string script = Path.Combine(Path.GetTempPath(), $"code18-terminal-{Environment.ProcessId}.cmd");
            try
            {
                File.WriteAllText(script, $"@echo off\r\ncall \"{vcvars}\" >nul 2>&1\r\nset\r\n");
                string? output = ToolchainLocator.RunCapture(Path.Combine(Environment.SystemDirectory, "cmd.exe"), ["/d", "/c", script], 60_000);
                foreach (string line in (output ?? "").Split('\n'))
                {
                    int i = line.IndexOf('=');
                    if (i > 0) env[line[..i].Trim()] = line[(i + 1)..].TrimEnd('\r');
                }
            }
            catch (IOException) { }
            finally
            {
                try { File.Delete(script); } catch (IOException) { }
            }
        }

        // Every language .code 18 installed, with its own variables (JAVA_HOME, CARGO_HOME, SDKROOT ...).
        var ids = ToolchainLocator.FindAll().Select(t => t.Id).Where(id => id is not ("msvc" or BuildTools.Id)).ToArray();
        string basePath = env.TryGetValue("PATH", out var p) ? p : "";
        string processPath = Environment.GetEnvironmentVariable("PATH") ?? "";
        foreach (var (key, value) in ToolchainEnvironment.For(ids))
        {
            // The toolchain folders go in front of the PATH prepared above (with MSVC), not of the editor's own.
            env[key] = key.Equals("PATH", StringComparison.OrdinalIgnoreCase) && value.EndsWith(processPath, StringComparison.OrdinalIgnoreCase)
                ? value[..^processPath.Length] + basePath
                : value;
        }

        // dotcode, .code, dotcode18 and .code18: only from .code 18 Build Tools, and only when the user installed them.
        // Their bin is on the system PATH too; it is added here for an editor that was open while they were installed.
        if (BuildTools.Executable is { } exe && File.Exists(exe) && BuildTools.HomeDirectory is { } home)
        {
            env["DOTCODE_BUILDTOOLS"] = home;
            string bin = Path.GetDirectoryName(exe)!;
            string current = env.TryGetValue("PATH", out var path) ? path : "";
            if (!current.Split(Path.PathSeparator).Any(p => p.Trim().Equals(bin, StringComparison.OrdinalIgnoreCase)))
                env["PATH"] = bin + Path.PathSeparator + current;
        }
        else
        {
            env.Remove("DOTCODE_BUILDTOOLS");
        }
        env["TERM_PROGRAM"] = "code18";
        env["COLORTERM"] = "truecolor";
        return env;
    }

    /// <summary>
    /// The first line of a session: .code 18 and its version, the shell and the languages ready in it. The same in
    /// PowerShell, Command Prompt and Git Bash; Build Tools are not named here (dotcode works in the session when they
    /// are installed).
    /// </summary>
    public static string Banner(TerminalShell shell)
    {
        const string orange = "\u001b[38;2;242;132;35m", muted = "\u001b[90m", reset = "\u001b[0m";
        string title = $"{Edition.Product} {BuildTools.ProductVersion}";
        var languages = ToolchainLocator.FindAll()
            .Where(t => t.Id is not (BuildTools.Id or "dotnet-runtime" or "java-runtime"))
            .Select(t => $"{ToolchainCatalog.Get(t.Id)?.Name ?? t.Id} {t.Version}".Trim())
            .ToList();
        string line = $"{orange}{title}{reset}{muted}  {shell.Name}";
        if (languages.Count > 0) line += "  |  " + string.Join("  ", languages);
        return line + reset + "\r\n";
    }
}
