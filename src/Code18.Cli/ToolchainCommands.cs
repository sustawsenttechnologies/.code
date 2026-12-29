using System.Text.Json;
using System.Text.Json.Nodes;
using Code18.Compiler.Projects;
using Code18.Toolchains;

namespace Code18.Cli;

/// <summary>Installing, updating and downloading languages, and the .dotcodeconfig file that lists the ones a project needs.</summary>
internal static class ToolchainCommands
{
    public static IEnumerable<Command> All =>
    [
        new("toolchains", "Environment", "toolchains [list | resolve | install | update | download | remove] [<id>...]", "Lists, installs, updates and removes the languages .code 18 manages.", Toolchains)
        {
            Aliases = ["tc"], Flags = ["--check", "--json"], Values = ["--from", "-o|--out"],
            Details = """
                  dotcode toolchains list [--json]        installed and available toolchains
                  dotcode toolchains resolve [id|all]     latest version and download URL, no download
                  dotcode toolchains install <id>...      download, verify and install (with what it needs)
                  dotcode toolchains update [id...]       update the installed ones; --check only reports
                                                          (exit code 1: an update is available)
                  dotcode toolchains remove <id>          remove a toolchain installed by .code 18

                For a computer without the internet, download on one that has it and take the folder along:
                  dotcode toolchains download go node -o D:\layout      or all
                  dotcode toolchains install go node --from D:\layout   without names: everything in the folder

                An update keeps packages of pip, php.ini and what rustup and cargo installed.
                """,
        },
        new("config", "Environment", "config <export | check | install> [file] [--project <folder>] [--from <folder>]", "Saves the installed languages to a file and sets up another computer from it.", Config)
        {
            Flags = ["--force"], Values = ["--project", "--from"],
            Details = """
                .dotcodeconfig lists languages with the oldest version that is good enough. Keep it with the project:
                everyone who builds it, and the build server, gets the same tools with one command.

                  dotcode config export                     every installed language, to .\.dotcodeconfig
                  dotcode config export --project .         only the languages the project needs
                  dotcode config check                      what is missing or too old here (exit code 1)
                  dotcode config install                    install and update until everything fits
                  dotcode config install --from D:\layout   the same without the internet

                Without a file name, check and install use the .dotcodeconfig of this folder or of a folder above it.
                """,
        },
    ];

    // ------------------------------------------------------------------ toolchains

    private static int Toolchains(Args a)
    {
        string verb = a.Optional(0) ?? "list";
        var ids = a.Positional.Skip(1).ToList();
        if (a.Has("--check") && verb != "update") throw new UsageException("--check belongs to update.");
        if (a.Has("--json") && verb != "list") throw new UsageException("--json belongs to list.");
        if (a.Value("--from") is not null && verb != "install") throw new UsageException("--from belongs to install.");
        if (a.Value("-o") is not null && verb != "download") throw new UsageException("-o belongs to download.");
        return verb switch
        {
            "list" => List(a.Has("--json")),
            "resolve" => Resolve(ids),
            "install" => Install(ids, a.Value("--from")),
            "update" => Update(ids, a.Has("--check")),
            "download" => Download(ids, a.Value("-o") ?? throw new UsageException("name the folder: -o <folder>.")),
            "remove" => Remove(ids),
            _ => throw new UsageException($"unknown command '{verb}'."),
        };
    }

    private static int List(bool json)
    {
        var rows = ToolchainCatalog.All.Select(d => (Definition: d, Installed: ToolchainLocator.Find(d.Id))).ToList();
        if (json)
        {
            Console.WriteLine(new JsonObject
            {
                ["folder"] = ToolchainPaths.Root,
                ["toolchains"] = new JsonArray([.. rows.Select(r => (JsonNode)new JsonObject
                {
                    ["id"] = r.Definition.Id, ["name"] = r.Definition.Name, ["version"] = r.Installed?.Version, ["managed"] = r.Installed?.Managed,
                    ["home"] = r.Installed?.Home, ["executable"] = r.Installed?.Executable,
                })]),
            }.ToJsonString(Out.Json));
            return 0;
        }
        Out.Dim($"Toolchains folder: {ToolchainPaths.Root}");
        Out.Table(["id", "name", "download", "disk", "installed"], rows.Select(r => new[]
        {
            r.Definition.Id, r.Definition.Name, Out.Size(r.Definition.DownloadBytes), Out.Size(r.Definition.DiskBytes),
            r.Installed is not { } t ? "-" : $"{t.Version} ({(t.Managed ? "managed" : "system")}) {t.Executable}",
        }), 2, 3);
        return 0;
    }

    private static int Resolve(List<string> names)
    {
        var ids = names.Count == 0 || names[0] == "all" ? ToolchainCatalog.All.Select(d => d.Id).ToList() : names;
        using var http = ResolveContext.CreateClient();
        var ctx = new ResolveContext(http, CancellationToken.None);
        int failed = 0;
        var tasks = ids.Select(id => (id, task: ToolchainCatalog.Get(id) is { } def
            ? def.Resolve(ctx)
            : Task.FromException<ResolvedPackage>(new ToolchainException($"unknown toolchain '{id}'")))).ToList();
        foreach (var (id, task) in tasks)
        {
            try
            {
                var p = task.GetAwaiter().GetResult();
                string size = p.Size is > 0 ? Out.Size(p.Size.Value) : "?";
                string h = p.Hash ?? "";
                string hash = p.HashKind == HashKind.None ? "no checksum" : $"{p.HashKind} {h[..Math.Min(16, h.Length)]}...";
                Console.WriteLine($"{id,-15} {p.Version,-14} {size,9}  {hash,-30} {p.Url}");
            }
            catch (Exception ex)
            {
                failed++;
                Out.Line($"{id,-15} FAILED: {ex.GetBaseException().Message}", ConsoleColor.Red);
            }
        }
        return failed == 0 ? 0 : 1;
    }

    private static int Remove(List<string> ids)
    {
        if (ids.Count == 0) throw new UsageException("name a toolchain.");
        foreach (string id in ids)
        {
            ToolchainInstaller.Uninstall(id);
            Console.WriteLine($"{id}: removed");
        }
        return 0;
    }

    private static int Install(List<string> ids, string? from)
    {
        var layout = from is null ? null : ToolchainLayout.Open(from);
        if (ids.Count == 0) ids = layout?.Entries.Select(e => e.Id).ToList() ?? throw new UsageException("name at least one toolchain.");
        if (ids.Count == 0) throw new UsageException($"{from} has no toolchains.");
        var installed = ToolchainState.Load().Select(e => e.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var defs = ToolchainCatalog.WithDependencies(ids, id => installed.Contains(id) || ToolchainLocator.Find(id) is not null);
        using var http = ResolveContext.CreateClient();
        var installer = new ToolchainInstaller(http) { Layout = layout };
        Out.Line($"Installing {string.Join(", ", defs.Select(d => d.Name))}", ConsoleColor.White);
        var results = WithProgress(installer, "installed", () => installer.InstallAsync(defs, CancellationToken.None));
        int ok = results.Count(r => r.Installed is not null);
        foreach (var r in results.Where(r => r.Installed is not null))
            Out.Dim($"  {r.Definition.Id}: {r.Installed!.Home}");
        Out.Line(ok == results.Count ? $"Installed {ok} toolchain(s)." : $"{results.Count - ok} of {results.Count} toolchain(s) failed.",
            ok == results.Count ? ConsoleColor.Green : ConsoleColor.Red);
        return ok == results.Count ? 0 : 1;
    }

    private static int Download(List<string> ids, string folder)
    {
        if (ids.Count == 0) throw new UsageException("name at least one toolchain, or all.");
        bool all = ids is ["all"];
        var defs = all ? ToolchainCatalog.All.Where(ToolchainLayout.IsOffline).ToList() : ToolchainCatalog.WithDependencies(ids);
        foreach (var def in defs.Where(d => !ToolchainLayout.IsOffline(d)).ToList())
        {
            defs.Remove(def);
            Out.Mark(Mark.Skip, def.Name, def.Kind switch
            {
                InstallKind.VisualStudio => "Microsoft's installer makes its own offline folder: vs_buildtools.exe --layout <folder>",
                InstallKind.Code18BuildTools => "take the package along and run: dotcode buildtools update --from <zip>",
                _ => "it is downloaded while it is installed and needs the internet",
            });
        }
        if (defs.Count == 0) return Out.Fail("toolchains: nothing to download.");
        var layout = ToolchainLayout.Open(folder, create: true);
        using var http = ResolveContext.CreateClient();
        var installer = new ToolchainInstaller(http);
        Out.Line($"Downloading {string.Join(", ", defs.Select(d => d.Name))} to {layout.Folder}", ConsoleColor.White);
        int failed = 0;
        foreach (var def in defs)
        {
            try { WithProgress(installer, "downloaded", () => installer.DownloadAsync(def, layout, CancellationToken.None)); }
            catch (Exception ex) when (ex is ToolchainException or HttpRequestException or IOException)
            {
                failed++;
                Out.Line($"  {ProgressBar.No} {def.Name}: {ex.Message}", ConsoleColor.Red);
            }
        }
        long size = layout.Entries.Sum(e => e.Packages.Sum(p => p.Size));
        Out.Line($"{layout.Entries.Count} toolchain(s) in the folder, {Out.Size(size)}.", failed == 0 ? ConsoleColor.Green : ConsoleColor.Yellow);
        Out.Dim($"On the other computer: dotcode toolchains install --from {ToolRunner.Quote(layout.Folder)}");
        return failed == 0 ? 0 : 1;
    }

    private static int Update(List<string> ids, bool checkOnly)
    {
        if (ids is ["all"]) ids = [];
        foreach (string id in ids)
        {
            if (ToolchainCatalog.Get(id) is null) throw new UsageException($"unknown toolchain '{id}'.");
            if (!ToolchainState.Load().Any(e => e.Id.Equals(id, StringComparison.OrdinalIgnoreCase)))
                throw new UsageException(ToolchainLocator.Find(id) is null ? $"{id} is not installed." : $"{id} was not installed by .code 18: update it with its own installer.");
        }
        using var http = ResolveContext.CreateClient();
        IReadOnlyList<ToolchainUpdate> found;
        using (new Spinner("Looking for new versions")) found = ToolchainUpdater.CheckAsync(http, ids.Count == 0 ? null : ids, CancellationToken.None).GetAwaiter().GetResult();
        if (found.Count == 0)
        {
            Out.Line("No languages are installed by .code 18.");
            return 0;
        }
        Out.Table(["language", "installed", "newest", ""], found.OrderBy(u => u.Definition.Name).Select(u => new[]
        {
            u.Definition.Name, u.Installed, u.Latest ?? "?",
            u.Error ?? (!u.Available ? "up to date" : ToolchainUpdater.Blocker(u.Definition) is { } b ? $"update by hand: {b}" : "update available"),
        }));
        var updates = found.Where(u => u.Available).ToList();
        int errors = found.Count(u => u.Error is not null);
        if (checkOnly) return updates.Count > 0 || errors > 0 ? 1 : 0;
        Console.WriteLine();
        return Apply(http, updates, null) && errors == 0 ? 0 : 1;
    }

    /// <summary>Installs the updates one after another; false when one failed or has to be made by hand.</summary>
    private static bool Apply(HttpClient http, IReadOnlyList<ToolchainUpdate> updates, ToolchainLayout? layout)
    {
        int done = 0, failed = 0, skipped = 0;
        var installer = new ToolchainInstaller(http) { Layout = layout };
        foreach (var u in updates)
        {
            if (ToolchainUpdater.Blocker(u.Definition) is { } blocker)
            {
                skipped++;
                Out.Mark(Mark.Skip, $"{u.Definition.Name} {u.Latest}", $"{blocker}. To replace it anyway: dotcode toolchains install {u.Definition.Id}");
                continue;
            }
            try
            {
                string? note = WithProgress(installer, "installed", () => ToolchainUpdater.UpdateAsync(installer, u.Definition, CancellationToken.None));
                done++;
                if (u.Definition.Id == "rust") Out.Line($"  {ProgressBar.Ok} {u.Definition.Name} {ToolchainLocator.Find("rust")?.Version} installed", ConsoleColor.Green);
                if (note is not null) Out.Dim("    " + note);
            }
            catch (ToolchainException ex)
            {
                failed++;
                Out.Line($"  {ProgressBar.No} {ex.Message}", ConsoleColor.Red);
            }
        }
        if (updates.Count == 0) Out.Line("Everything is up to date.", ConsoleColor.Green);
        else Out.Line($"Updated {done} of {updates.Count}.", failed > 0 ? ConsoleColor.Red : skipped > 0 ? ConsoleColor.Yellow : ConsoleColor.Green);
        return failed == 0 && skipped == 0;
    }

    /// <summary>Shows the progress of an installer on one live line, and a finished line for every toolchain.</summary>
    private static T WithProgress<T>(ToolchainInstaller installer, string done, Func<Task<T>> work)
    {
        using var line = new LiveLine();
        var state = new Dictionary<string, ToolchainProgress>();
        var gate = new object();
        var frames = new[] { '|', '/', '-', '\\' };
        int frame = 0;
        void Redraw()
        {
            var active = state.Values.Where(p => p.Phase is ToolchainPhase.Resolving or ToolchainPhase.Downloading or ToolchainPhase.Verifying or ToolchainPhase.Installing)
                .OrderBy(p => p.Phase == ToolchainPhase.Downloading ? 1 : 0).ThenByDescending(p => p.Fraction).ToList();
            if (active.Count == 0) return;
            var p = active[0];
            string name = ToolchainCatalog.Get(p.Id)?.Name ?? p.Id;
            string more = active.Count > 1 ? $"  (+{active.Count - 1} more)" : "";
            string text = p.Phase == ToolchainPhase.Downloading && p.TotalBytes > 0
                ? $"  {name}  [{ProgressBar.Bar(p.Fraction)}] {p.Fraction * 100,3:0}%  {Out.Size(p.Bytes)} / {Out.Size(p.TotalBytes)}{(p.BytesPerSecond > 0 ? $"  {Out.Size((long)p.BytesPerSecond)}/s" : "")}{more}"
                : $"  {frames[frame++ % frames.Length]} {name}: {p.Phase switch
                {
                    ToolchainPhase.Resolving => "finding the latest version",
                    ToolchainPhase.Downloading => $"downloading {Out.Size(p.Bytes)}",
                    ToolchainPhase.Verifying => "verifying the checksum",
                    _ => "installing",
                }}{(string.IsNullOrEmpty(p.Message) ? "" : " - " + p.Message)}{more}";
            line.Update(text);
        }
        void Report(ToolchainProgress p)
        {
            lock (gate)
            {
                state[p.Id] = p;
                string name = ToolchainCatalog.Get(p.Id)?.Name ?? p.Id;
                if (p.Phase == ToolchainPhase.Done) line.Print($"  {ProgressBar.Ok} {name} {p.Version}".TrimEnd() + " " + done, ConsoleColor.Green);
                else if (p.Phase == ToolchainPhase.Failed) line.Print($"  {ProgressBar.No} {name}: {p.Message}", ConsoleColor.Red);
                else if (p.Phase == ToolchainPhase.Skipped) line.Print($"  - {name}: {p.Message}", ConsoleColor.Yellow);
                Redraw();
            }
        }
        installer.Progress += Report;
        try
        {
            using var ticker = LiveLine.Live ? new Timer(_ => { lock (gate) Redraw(); }, null, 100, 100) : null;
            return work().GetAwaiter().GetResult();
        }
        finally
        {
            installer.Progress -= Report;
            line.Clear();
        }
    }

    // ------------------------------------------------------------------ config

    public const string ConfigFile = ".dotcodeconfig";

    private static int Config(Args a)
    {
        a.MaxPositional(2);
        string verb = a.Arg(0, "command: export, check or install");
        if (a.Value("--project") is not null && verb != "export") throw new UsageException("--project belongs to export.");
        if (a.Value("--from") is not null && verb != "install") throw new UsageException("--from belongs to install.");
        switch (verb)
        {
            case "export": return Export(a.Optional(1), a.Value("--project"), a.Has("--force"));
            case "check": return Check(FindConfig(a.Optional(1)), out _) ? 0 : 1;
            case "install": return Restore(FindConfig(a.Optional(1)), a.Value("--from"));
            default: throw new UsageException($"unknown command '{verb}'.");
        }
    }

    private static int Export(string? file, string? project, bool force)
    {
        string path = Path.GetFullPath(file ?? Path.Combine(project ?? ".", ConfigFile));
        if (File.Exists(path) && !force) throw new UsageException($"{path} is already there (--force replaces it).");
        List<InstalledToolchain> found;
        if (project is null)
        {
            found = ToolchainLocator.FindAll().Where(t => t.Id != BuildTools.Id).ToList();
        }
        else
        {
            if (!Directory.Exists(project)) throw new UsageException($"'{project}' does not exist.");
            var projects = ProjectSet.Find(project);
            if (projects.Count == 0) return Out.Fail($"config: no project was found in {Path.GetFullPath(project)}.");
            var needed = new List<InstalledToolchain>();
            foreach (var p in projects)
            {
                var ids = ProjectCompiler.ToolchainsFor(p.Builder, p.Root);
                if (ids.Length == 0) continue;
                // The first one that is installed is the one that builds the project.
                if (ids.Select(ToolchainLocator.Find).FirstOrDefault(t => t is not null) is { } t) needed.Add(t);
                else return Out.Fail($"config: {p.Name} needs {string.Join(" or ", ids)}, which is not installed. Install it, then export again.");
            }
            found = needed.DistinctBy(t => t.Id).ToList();
        }
        if (found.Count == 0) return Out.Fail("config: no languages are installed.");
        var toolchains = new JsonObject();
        foreach (var t in found.OrderBy(t => t.Id, StringComparer.Ordinal)) toolchains[t.Id] = t.Version.Length > 0 ? t.Version : "*";
        File.WriteAllText(path, new JsonObject { ["dotcodeconfig"] = 1, ["toolchains"] = toolchains }.ToJsonString(Out.Json) + "\n");
        foreach (var t in found.OrderBy(t => t.Id, StringComparer.Ordinal)) Out.Mark(Mark.Ok, ToolchainCatalog.Get(t.Id)?.Name ?? t.Id, t.Version);
        Out.Line($"Saved {path}", ConsoleColor.Green);
        Out.Dim("On another computer: dotcode config install");
        return 0;
    }

    private static string FindConfig(string? file)
    {
        if (file is not null)
        {
            string path = Path.GetFullPath(file);
            if (Directory.Exists(path)) path = Path.Combine(path, ConfigFile);
            return File.Exists(path) ? path : throw new UsageException($"'{file}' does not exist.");
        }
        for (var dir = new DirectoryInfo(Environment.CurrentDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, ConfigFile))) return Path.Combine(dir.FullName, ConfigFile);
        throw new UsageException($"no {ConfigFile} in this folder or above it. dotcode config export makes one.");
    }

    private static List<(ToolchainDef Definition, string Version)> ReadConfig(string path)
    {
        var root = JsonNode.Parse(File.ReadAllText(path), documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }) as JsonObject;
        if (root?["toolchains"] is not JsonObject toolchains) throw new ToolchainException($"{path} has no list of toolchains.");
        if (root["dotcodeconfig"] is not JsonValue format || !format.TryGetValue(out int n) || n != 1) throw new ToolchainException($"{path} was made for another version of dotcode.");
        return toolchains.Select(t => (ToolchainCatalog.Get(t.Key) ?? throw new ToolchainException($"{path}: unknown toolchain '{t.Key}'."),
            t.Value is JsonValue v && v.TryGetValue(out string? s) ? s : throw new ToolchainException($"{path}: the version of '{t.Key}' must be text."))).ToList();
    }

    /// <summary>Compares this computer with the file; the wrong ones come back in <paramref name="wrong"/>.</summary>
    private static bool Check(string path, out List<(ToolchainDef Definition, string Wanted, InstalledToolchain? Installed)> wrong)
    {
        Out.Dim(path);
        wrong = [];
        foreach (var (def, wanted) in ReadConfig(path))
        {
            var t = ToolchainLocator.Find(def.Id);
            string atLeast = wanted == "*" ? "" : wanted;
            if (t is null) Out.Mark(Mark.Fail, $"{def.Name} {atLeast}".TrimEnd(), "not installed");
            else if (!ToolchainUpdater.Satisfies(t.Version, wanted)) Out.Mark(Mark.Fail, $"{def.Name} {atLeast}", $"{t.Version} is older");
            else { Out.Mark(Mark.Ok, $"{def.Name} {t.Version}"); continue; }
            wrong.Add((def, wanted, t));
        }
        if (wrong.Count == 0) Out.Line("This computer has everything.", ConsoleColor.Green);
        else Out.Line($"{wrong.Count} to install or update.", ConsoleColor.Yellow);
        return wrong.Count == 0;
    }

    private static int Restore(string path, string? from)
    {
        if (Check(path, out var wrong)) return 0;
        Console.WriteLine();
        bool ok = true;
        foreach (var w in wrong.Where(w => w.Installed is { Managed: false }).ToList())
        {
            // Installing a second copy next to it would not help: the one on the computer may still be found first.
            wrong.Remove(w);
            ok = false;
            Out.Mark(Mark.Fail, w.Definition.Name, "it was not installed by .code 18: update it with its own installer");
        }
        var missing = wrong.Where(w => w.Installed is null).Select(w => w.Definition.Id).ToList();
        if (missing.Count > 0) ok &= Install(missing, from) == 0;
        var old = wrong.Where(w => w.Installed is not null).Select(w => new ToolchainUpdate(w.Definition, w.Installed!.Version, "", null)).ToList();
        if (old.Count > 0)
        {
            using var http = ResolveContext.CreateClient();
            ok &= Apply(http, old, from is null ? null : ToolchainLayout.Open(from));
        }
        Console.WriteLine();
        ToolchainLocator.Refresh();
        return Check(path, out _) && ok ? 0 : 1;
    }
}
