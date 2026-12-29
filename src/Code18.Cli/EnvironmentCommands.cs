using System.Diagnostics;
using Code18.Toolchains;
using Microsoft.Win32;

namespace Code18.Cli;

/// <summary>Installed languages, the environment of the Build Tools command line and its health.</summary>
internal static class EnvironmentCommands
{
    public static IEnumerable<Command> All =>
    [
        new("versions", "Environment", "versions [--json]", "Shows every installed language with its version in one short table.", Versions) { Flags = ["--json"] },
        new("doctor", "Environment", "doctor", "Checks Build Tools, every language, PATH and Windows settings, and says what to fix.", Doctor),
        new("which", "Environment", "which <tool> [--all]", "Shows which file a command runs on the Build Tools command line, and its version.", Which)
        {
            Flags = ["-a|--all"],
            Details = "  dotcode which python      dotcode which cl --all",
        },
        new("path", "Environment", "path [--system]", "Lists the PATH entries in order and marks missing and duplicate folders.", PathCommand)
        {
            Flags = ["--system"],
            Details = "Without options: the PATH of the Build Tools command line. --system: the PATH of this window as it is.",
        },
        new("exec", "Environment", "exec [--msvc | --arch <cpu>] <command> [args...]", "Runs a command with every installed language ready (as in the Build Tools command line).", Exec)
        {
            PassThrough = true,
            Details = """
                  dotcode exec cargo build --release
                  dotcode exec --msvc cl /EHsc main.cpp           with the MSVC C++ tools too
                  dotcode exec --arch arm64 cl /EHsc main.cpp     the MSVC tools for x64, x86 or arm64 programs
                """,
        },
        new("shell", "Environment", "shell [cmd | powershell | pwsh] [--msvc | --arch <cpu>]", "Opens a command line in this window with every installed language ready.", Shell)
        {
            PassThrough = true,
            Details = "exit returns to this window. --msvc adds the MSVC C++ tools (takes a few seconds), --arch x86 or arm64 the ones\nthat make programs for another processor.",
        },
        new("env", "Environment", "env [--cmd | --vcvars | --banner]", "Prints the variables of the Build Tools command line (used by dotcodevars).", Env)
        {
            Flags = ["--cmd", "--vcvars", "--banner"],
        },
        new("buildtools", "Environment", "buildtools [status | update [--check] [--version <v>] [--from <zip>] | versions | use <version> | uninstall [--quiet]]",
            "Updates .code 18 Build Tools, switches between installed versions or removes them.", a => BuildToolsCommands.Run(a.Positional))
        {
            PassThrough = true,
            Details = "update downloads the newest version from GitHub Packages (SHA-256 checked) and installs it next to the one in use:\n"
                    + "open windows keep their version, new windows get the new one. Windows asks once for administrator rights;\n"
                    + "an administrator command line (CI) updates in place. --check only reports (exit code 1: an update is available).\n"
                    + "The previous version stays: versions lists them and use <version> switches back.\n"
                    + "--from <zip> installs a package that is not published (Build.cmd makes builds\\code18-buildtools-<version>.zip):\n"
                    + "a new build of the installed version counts as an update.\n\n"
                    + "  dotcode buildtools update\n  dotcode buildtools update --check\n  dotcode buildtools versions\n  dotcode buildtools use 18.1.22",
        },
    ];

    // ------------------------------------------------------------------ versions

    private static int Versions(Args a)
    {
        a.MaxPositional(0);
        var found = ToolchainLocator.FindAll().Where(t => t.Id != BuildTools.Id).ToList();
        if (a.Has("--json"))
        {
            Console.WriteLine(new System.Text.Json.Nodes.JsonObject
            {
                ["dotcode"] = BuildTools.ProductVersion,
                ["buildTools"] = BuildTools.InstallDirectory,
                ["languages"] = new System.Text.Json.Nodes.JsonArray([.. found.Select(t => (System.Text.Json.Nodes.JsonNode)new System.Text.Json.Nodes.JsonObject
                {
                    ["id"] = t.Id, ["name"] = ToolchainCatalog.Get(t.Id)?.Name ?? t.Id, ["version"] = t.Version, ["managed"] = t.Managed, ["home"] = t.Home, ["executable"] = t.Executable,
                })]),
            }.ToJsonString(Out.Json));
            return 0;
        }
        Out.Line($"dotcode {BuildTools.ProductVersion}" + (BuildTools.InstallDirectory is { } dir ? $"  ({BuildTools.DisplayName} in {dir})" : ""), ConsoleColor.White);
        if (found.Count == 0)
        {
            Out.Line("No languages are installed yet. Add them in .code 18 Setup > Languages and tools, or with dotcode toolchains install <id>.");
            return 0;
        }
        Out.Table(["language", "version", "kind"], found.Select(t => new[] { ToolchainCatalog.Get(t.Id)?.Name ?? t.Id, t.Version, t.Managed ? "managed by .code 18" : "on this computer" }));
        return 0;
    }

    // ------------------------------------------------------------------ doctor

    private static int Doctor(Args a)
    {
        a.MaxPositional(0);
        int warnings = 0, failures = 0;
        void Report(Mark mark, string text, string? detail = null)
        {
            if (mark == Mark.Warn) warnings++;
            if (mark == Mark.Fail) failures++;
            Out.Mark(mark, text, detail);
        }

        Out.Heading(BuildTools.DisplayName);
        if (BuildTools.InstallDirectory is { } home)
        {
            Report(Mark.Ok, $"installed {BuildTools.InstalledVersion}", home);
            var problems = BuildTools.Check();
            foreach (string p in problems)
                Report(Mark.Fail, p switch
                {
                    "files" => "program files are missing",
                    "uninstall" => "the entry in Windows' installed apps is missing",
                    "shortcuts" => "the Start menu shortcuts are missing",
                    "path" => "bin is not on the system PATH: dotcode works only in this folder",
                    _ => p,
                }, "repair them with .code 18 Setup > Repair");
            if (problems.Count == 0) Report(Mark.Ok, "files, entries, shortcuts and system PATH");
        }
        else
        {
            Report(Mark.Warn, "not installed", $"this dotcode runs from {AppContext.BaseDirectory}");
        }
        var onPath = ToolRunner.FindAll("dotcode", SystemEnvironment()).ToList();
        if (onPath.Count == 0) Report(Mark.Warn, "dotcode is not on PATH in new windows");
        else
        {
            Report(Mark.Ok, "dotcode on PATH", onPath[0]);
            foreach (string other in onPath.Skip(1)) Report(Mark.Warn, "another dotcode later on PATH", other);
        }

        Console.WriteLine();
        Out.Heading("Languages");
        foreach (var def in ToolchainCatalog.All.Where(d => d.ForIde && d.Id != BuildTools.Id))
        {
            var t = ToolchainLocator.Find(def.Id);
            if (t is null) { Out.Mark(Mark.Skip, def.Name, "not installed"); continue; }
            if (!File.Exists(t.Executable)) Report(Mark.Fail, $"{def.Name} {t.Version}", $"{t.Executable} is missing: install it again");
            else if (def.Id == "msvc" && ToolchainLocator.FindVcVars() is null) Report(Mark.Warn, $"{def.Name} {t.Version}", "vcvars64.bat not found: add the C++ workload in the Visual Studio Installer");
            else Report(Mark.Ok, $"{def.Name} {t.Version}", t.Managed ? "managed by .code 18" : t.Executable);
        }

        Console.WriteLine();
        Out.Heading("PATH of new windows");
        var entries = SystemEnvironment()["PATH"].Split(';', StringSplitOptions.RemoveEmptyEntries).Select(p => p.Trim()).ToList();
        var missing = entries.Where(p => !Directory.Exists(Environment.ExpandEnvironmentVariables(p.Trim('"')))).ToList();
        var duplicates = entries.GroupBy(p => Path.TrimEndingDirectorySeparator(p.Trim('"')), StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        Report(Mark.Ok, $"{entries.Count} folders, {string.Join(';', entries).Length} characters");
        foreach (string m in missing) Report(Mark.Warn, "folder does not exist", m);
        foreach (string d in duplicates) Report(Mark.Warn, "folder is on PATH more than once", d);
        foreach (string q in entries.Where(p => p.Contains('"'))) Report(Mark.Warn, "entry in quotes (some tools do not understand it)", q);

        Console.WriteLine();
        Out.Heading("Windows");
        using (var fs = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\FileSystem"))
        {
            if (fs?.GetValue("LongPathsEnabled") is int lp && lp == 1) Report(Mark.Ok, "long paths are enabled");
            else Report(Mark.Warn, "long paths are off", "deep node_modules and Rust/Swift builds can fail over 260 characters");
        }
        using (var dev = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock"))
        {
            if (dev?.GetValue("AllowDevelopmentWithoutDevLicense") is int dm && dm == 1) Report(Mark.Ok, "Developer Mode is on", "symbolic links without administrator rights");
            else Out.Mark(Mark.Skip, "Developer Mode is off", "only needed for symbolic links without administrator rights");
        }
        try
        {
            string toolRoot = Path.GetPathRoot(ToolchainPaths.Root) ?? "C:\\";
            var drive = new DriveInfo(toolRoot);
            long free = drive.AvailableFreeSpace;
            Report(free < 5L * 1024 * 1024 * 1024 ? Mark.Warn : Mark.Ok, $"{Out.Size(free)} free on {drive.Name}", "where toolchains are installed");
        }
        catch (Exception ex) when (ex is IOException or ArgumentException) { }
        try
        {
            string probe = Path.Combine(Path.GetTempPath(), $"dotcode-doctor-{Environment.ProcessId}.tmp");
            File.WriteAllText(probe, "ok");
            File.Delete(probe);
            Report(Mark.Ok, "the temporary folder is writable", Path.GetTempPath());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Report(Mark.Fail, "the temporary folder is not writable", ex.Message);
        }

        Console.WriteLine();
        Out.Line(failures > 0 ? $"{failures} problem(s) and {warnings} warning(s)." : warnings > 0 ? $"No problems, {warnings} warning(s)." : "Everything is fine.",
            failures > 0 ? ConsoleColor.Red : warnings > 0 ? ConsoleColor.Yellow : ConsoleColor.Green);
        return failures > 0 ? 1 : 0;
    }

    /// <summary>PATH and PATHEXT of a new window: the machine and user variables as Windows stores them.</summary>
    private static Dictionary<string, string> SystemEnvironment()
    {
        string machine = Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.Machine) ?? "";
        string user = Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.User) ?? "";
        return new(StringComparer.OrdinalIgnoreCase)
        {
            ["PATH"] = Environment.ExpandEnvironmentVariables(machine + ";" + user),
            ["PATHEXT"] = Environment.GetEnvironmentVariable("PATHEXT") ?? ".COM;.EXE;.BAT;.CMD",
        };
    }

    // ------------------------------------------------------------------ which / path

    private static int Which(Args a)
    {
        a.MaxPositional(1);
        string name = a.Arg(0, "tool name");
        var matches = ToolRunner.FindAll(name).ToList();
        if (matches.Count == 0) return Out.Fail($"'{name}' is not on the Build Tools command line.");
        var installed = ToolchainLocator.FindAll();
        foreach (string file in a.Has("-a") ? matches : matches.Take(1))
        {
            string? owner = installed.OrderByDescending(t => t.Home.Length).FirstOrDefault(t => file.StartsWith(Path.TrimEndingDirectorySeparator(t.Home) + "\\", StringComparison.OrdinalIgnoreCase)) is { } t
                ? ToolchainCatalog.Get(t.Id)?.Name ?? t.Id : null;
            string version = "";
            try { version = FileVersionInfo.GetVersionInfo(file).ProductVersion ?? ""; } catch (FileNotFoundException) { }
            Out.Write(file, file == matches[0] ? ConsoleColor.White : null);
            Out.Line($"{(version.Length > 0 ? "  " + version.Split('+', ' ')[0] : "")}{(owner is null ? "" : "  (" + owner + ")")}", ConsoleColor.DarkGray);
        }
        if (!a.Has("-a") && matches.Count > 1) Out.Dim($"{matches.Count - 1} more later on PATH (--all lists them).");
        return 0;
    }

    private static int PathCommand(Args a)
    {
        a.MaxPositional(0);
        string path = a.Has("--system") ? Environment.GetEnvironmentVariable("PATH") ?? "" : ToolRunner.Environment()["PATH"];
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var installed = ToolchainLocator.FindAll();
        int i = 0;
        foreach (string raw in path.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            i++;
            string entry = Path.TrimEndingDirectorySeparator(Environment.ExpandEnvironmentVariables(raw.Trim().Trim('"')));
            bool exists = Directory.Exists(entry);
            bool duplicate = !seen.Add(entry);
            string? owner = installed.OrderByDescending(t => t.Home.Length).FirstOrDefault(t => entry.StartsWith(Path.TrimEndingDirectorySeparator(t.Home), StringComparison.OrdinalIgnoreCase)) is { } t
                ? ToolchainCatalog.Get(t.Id)?.Name ?? t.Id
                : entry.Equals(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory), StringComparison.OrdinalIgnoreCase) ? "dotcode" : null;
            Out.Write($"{i,3}  ", ConsoleColor.DarkGray);
            Out.Write(raw.Trim(), !exists ? ConsoleColor.Red : duplicate ? ConsoleColor.Yellow : null);
            Out.Line((!exists ? "  missing" : duplicate ? "  duplicate" : "") + (owner is null ? "" : $"  ({owner})"), ConsoleColor.DarkGray);
        }
        return 0;
    }

    // ------------------------------------------------------------------ exec / shell / env

    private static int Exec(Args a)
    {
        var list = a.Positional.ToList();
        // Only the options before the command are dotcode's.
        bool msvc = false;
        string? arch = null;
        while (list.Count > 0 && list[0] is "--msvc" or "--arch") msvc |= TakeMsvc(list, 0, ref arch);
        if (list.Count == 0) throw new UsageException("missing command.");
        var env = ToolRunner.Environment(msvc, arch);
        return ToolRunner.Run(list[0], list.Skip(1), Environment.CurrentDirectory, env, echo: false);
    }

    /// <summary>Takes "--msvc" or "--arch &lt;cpu&gt;" (which asks for the MSVC tools too) out of the arguments.</summary>
    private static bool TakeMsvc(List<string> list, int at, ref string? arch)
    {
        bool named = list[at] == "--arch";
        list.RemoveAt(at);
        if (!named) return true;
        if (at >= list.Count) throw new UsageException("--arch needs a value: x64, x86 or arm64.");
        arch = list[at].ToLowerInvariant();
        list.RemoveAt(at);
        if (arch is not ("x64" or "x86" or "arm64")) throw new UsageException($"unknown processor '{arch}': x64, x86 or arm64.");
        return true;
    }

    private static int Shell(Args a)
    {
        var list = a.Positional.ToList();
        bool msvc = false;
        string? arch = null;
        for (int i = 0; i < list.Count;)
            if (list[i] is "--msvc" or "--arch") msvc |= TakeMsvc(list, i, ref arch);
            else i++;
        string kind = list.FirstOrDefault()?.ToLowerInvariant() ?? (ToolRunner.Find("pwsh") is not null ? "pwsh" : "powershell");
        var env = ToolRunner.Environment(msvc, arch);
        env["DOTCODE_SHELL"] = "1";
        Env(new Args(), banner: true);
        return kind switch
        {
            "cmd" => ToolRunner.Run(Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe", ["/k"], Environment.CurrentDirectory, env, echo: false),
            "pwsh" or "powershell" => ToolRunner.Run(kind == "pwsh" ? "pwsh" : "powershell", ["-NoLogo"], Environment.CurrentDirectory, env, echo: false),
            _ => throw new UsageException($"unknown shell '{kind}': cmd, powershell or pwsh."),
        };
    }

    // Environment of the .code 18 Build Tools command line: every installed toolchain on PATH (with its own variables),
    // dotcode itself first. --cmd prints NAME=VALUE lines, --vcvars the vcvars64.bat of MSVC (when the C++ tools are
    // installed), --banner the header of the command line.
    private static int Env(Args a) => Env(a, banner: a.Has("--banner"));

    private static int Env(Args a, bool banner)
    {
        if (a.Has("--vcvars"))
        {
            if (ToolchainLocator.FindVcVars() is { } vcvars) Console.WriteLine(vcvars);
            return 0;
        }
        if (banner)
        {
            string line = new('*', 76);
            Console.WriteLine(line);
            Console.WriteLine($"** {BuildTools.DisplayName} {BuildTools.ProductVersion}");
            Console.WriteLine($"** Copyright (c) {DateTime.Now.Year} .code 18 Authors");
            Console.WriteLine(line);
            var found = ToolchainLocator.FindAll().Where(t => t.Id != BuildTools.Id).ToList();
            if (found.Count == 0)
            {
                Console.WriteLine("No languages are installed yet. Add them in .code 18 Setup > Languages and tools.");
            }
            else
            {
                Console.WriteLine("Languages and tools on this command line:");
                foreach (var t in found)
                    Console.WriteLine($"  {ToolchainCatalog.Get(t.Id)?.Name ?? t.Id,-30} {t.Version}");
            }
            Console.WriteLine();
            Console.WriteLine("Build a project:  dotcode build [folder]      Check this computer:  dotcode doctor      All commands:  dotcode help");
            return 0;
        }
        var ids = ToolchainLocator.FindAll().Select(t => t.Id).Where(id => id is not ("msvc" or BuildTools.Id)).ToArray();
        var env = ToolchainEnvironment.For(ids);
        string bin = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);
        string path = env.TryGetValue("PATH", out var p) ? p : Environment.GetEnvironmentVariable("PATH") ?? "";
        env["PATH"] = bin + Path.PathSeparator + path;
        foreach (var (name, value) in env.OrderBy(e => e.Key, StringComparer.OrdinalIgnoreCase))
            Console.WriteLine($"{name}={value}");
        return 0;
    }
}
