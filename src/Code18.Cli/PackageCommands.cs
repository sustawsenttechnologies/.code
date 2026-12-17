using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Code18.Cli.Packages;
using Code18.Format;
using Code18.Toolchains;

namespace Code18.Cli;

/// <summary>
/// dotcode package: programs and tools from community sources, installed for this user with their commands on PATH.
/// </summary>
internal static class PackageCommands
{
    public static IEnumerable<Command> All =>
    [
        new("package", "Packages", "package <search | show | install | list | upgrade | uninstall | update | source | new | validate | index> ...",
            "Finds, installs, upgrades and removes community packages; their commands work in every window.", Package)
        {
            Aliases = ["pkg"],
            Flags = ["--force", "--all", "--json", "--refresh"],
            Values = ["--version", "-s|--source", "-o|--out", "--url", "--name", "--publisher", "--description", "--homepage", "--license", "--bin", "--type", "--tag"],
            Details = """
                  dotcode package search [text]              packages whose id, name, description or tags match
                  dotcode package show <id>                  everything about a package and its versions
                  dotcode package install <id>[@version]     download, verify and install (--force installs again)
                  dotcode package list                       installed packages and the updates for them
                  dotcode package upgrade [<id> | --all]     newer versions of installed packages
                  dotcode package uninstall <id>             remove a package and its commands
                  dotcode package update                     fetch the package lists again

                Sources (community by default):
                  dotcode package source list
                  dotcode package source add <name> <https://.../index.json | folder>
                  dotcode package source remove <name>
                  dotcode package source reset

                Publishing a package to the community list:
                  dotcode package new Publisher.Tool --url <download> --version 1.0.0 --bin tool.exe -o Tool.json
                  dotcode package validate <manifest.json | folder>
                  dotcode package index <manifests folder> -o index.json

                Packages are installed in %LOCALAPPDATA%\code18\Packages; their commands go to its bin folder,
                which is put on your PATH. Every download is checked against its SHA-256 before anything is installed.
                """,
        },
    ];

    private static int Package(Args a)
    {
        string verb = a.Optional(0) ?? throw new UsageException("name what to do: search, show, install, list, upgrade, uninstall, update, source, new, validate or index.");
        return verb.ToLowerInvariant() switch
        {
            "search" or "find" => Search(a),
            "show" or "info" => Show(a),
            "install" or "add" or "i" => Install(a),
            "list" or "ls" => List(a),
            "upgrade" => Upgrade(a),
            "uninstall" or "remove" or "rm" => Uninstall(a),
            "update" or "refresh" => Update(a),
            "source" or "sources" => Source(a),
            "new" => New(a),
            "validate" or "check" => Validate(a),
            "index" => Index(a),
            _ => throw new UsageException($"unknown package command '{verb}'."),
        };
    }

    // ------------------------------------------------------------------ finding packages

    private static List<PackageManifest> Packages(Args a) => PackageSources.All(a.Has("--refresh"), a.Value("-s"));

    private static PackageManifest Find(Args a, string id)
    {
        var all = Packages(a);
        var exact = all.Where(p => p.Id.Equals(id, StringComparison.OrdinalIgnoreCase)).ToList();
        if (exact.Count > 0) return exact[0];
        var byName = all.Where(p => p.Name.Equals(id, StringComparison.OrdinalIgnoreCase) || p.Id.EndsWith("." + id, StringComparison.OrdinalIgnoreCase)).ToList();
        if (byName.Count == 1) return byName[0];
        if (byName.Count > 1) throw new UsageException($"'{id}' fits {string.Join(", ", byName.Select(p => p.Id))}; name one of them.");
        var close = all.Where(p => p.Id.Contains(id, StringComparison.OrdinalIgnoreCase) || p.Name.Contains(id, StringComparison.OrdinalIgnoreCase)).Take(5).ToList();
        throw new UsageException($"no package '{id}'." + (close.Count > 0 ? $" Did you mean: {string.Join(", ", close.Select(p => p.Id))}?" : " dotcode package search lists them."));
    }

    private static int Search(Args a)
    {
        string query = string.Join(' ', a.Positional.Skip(1));
        var all = Packages(a);
        var found = all.Select(p => (Package: p, Score: Score(p, query))).Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score).ThenBy(x => x.Package.Id, StringComparer.OrdinalIgnoreCase).Select(x => x.Package).ToList();
        if (a.Has("--json"))
        {
            Console.WriteLine(JsonSerializer.Serialize(found.Select(p => new { p.Id, p.Name, p.Publisher, version = p.Latest?.Version, p.Description, p.Source }), PackageRules.Json));
            return 0;
        }
        if (found.Count == 0)
        {
            Out.Line(all.Count == 0 ? "No package lists are available." : $"No package matches '{query}'.");
            return all.Count == 0 ? 1 : 0;
        }
        var installed = PackageStore.Load().ToDictionary(p => p.Id, p => p.Version, StringComparer.OrdinalIgnoreCase);
        Out.Table(["id", "name", "version", "installed", "description"], found.Select(p => new[]
        {
            p.Id, p.Name, p.Latest?.Version ?? "", installed.TryGetValue(p.Id, out var v) ? v : "", Short(p.Description, 60),
        }));
        Out.Dim($"{found.Count} package(s). dotcode package install <id> installs one.");
        return 0;
    }

    private static int Score(PackageManifest p, string query)
    {
        if (query.Length == 0) return 1;
        int score = 0;
        foreach (string word in query.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            int s = p.Id.Equals(word, StringComparison.OrdinalIgnoreCase) || p.Name.Equals(word, StringComparison.OrdinalIgnoreCase) ? 100
                : p.Name.Contains(word, StringComparison.OrdinalIgnoreCase) || p.Id.Contains(word, StringComparison.OrdinalIgnoreCase) ? 50
                : p.Tags?.Any(t => t.Equals(word, StringComparison.OrdinalIgnoreCase)) == true ? 30
                : p.Description?.Contains(word, StringComparison.OrdinalIgnoreCase) == true || p.Publisher.Contains(word, StringComparison.OrdinalIgnoreCase) ? 10
                : 0;
            if (s == 0) return 0;
            score += s;
        }
        return score;
    }

    private static string Short(string? text, int max) =>
        string.IsNullOrEmpty(text) ? "" : text.Length <= max ? text : text[..(max - 3)].TrimEnd() + "...";

    private static int Show(Args a)
    {
        var p = Find(a, a.Arg(1, "package id"));
        if (a.Has("--json"))
        {
            Console.WriteLine(JsonSerializer.Serialize(p, PackageRules.Json));
            return 0;
        }
        var installed = PackageStore.Find(p.Id);
        Out.Line($"{p.Name}  {p.Latest?.Version}", ConsoleColor.White);
        void Row(string label, string? value) { if (!string.IsNullOrEmpty(value)) { Out.Write($"  {label,-12}", ConsoleColor.DarkGray); Console.WriteLine(value); } }
        Row("Id", p.Id);
        Row("Publisher", p.Publisher);
        Row("Description", p.Description);
        Row("Homepage", p.Homepage);
        Row("License", p.License);
        Row("Tags", p.Tags is { Length: > 0 } t ? string.Join(", ", t) : null);
        Row("Source", p.Source);
        Row("Installed", installed is null ? "no" : $"{installed.Version} in {installed.Directory}");
        if (p.Latest is { } r)
        {
            Row("Type", r.Type);
            Row("Commands", string.Join(", ", (r.Bin ?? []).Select(b => PackageRules.SplitBin(b).Name).DefaultIfEmpty(DefaultCommand(p, r))));
            Row("Download", PackageSources.Resolve(p, r) + (r.Size is > 0 ? $" ({Out.Size(r.Size.Value)})" : ""));
            Row("SHA-256", r.Sha256.ToLowerInvariant());
        }
        Console.WriteLine();
        Out.Heading("Versions");
        Out.Table(["version", "released", "size", "notes"], p.Versions.Select(v => new[]
        {
            v.Version, v.Released is { } d && DateTime.TryParse(d, out var date) ? date.ToString("yyyy-MM-dd") : v.Released ?? "", v.Size is > 0 ? Out.Size(v.Size.Value) : "", Short(v.Notes, 60),
        }), 2);
        return 0;
    }

    // ------------------------------------------------------------------ installing

    private static int Install(Args a)
    {
        if (a.Positional.Count < 2) throw new UsageException("name at least one package.");
        int failed = 0;
        foreach (string spec in a.Positional.Skip(1))
        {
            string id = spec, version = a.Value("--version") ?? "";
            int at = spec.IndexOf('@');
            if (at > 0) { id = spec[..at]; version = spec[(at + 1)..]; }
            var p = Find(a, id);
            var release = version.Length > 0
                ? p.Find(version) ?? throw new UsageException($"{p.Id} has no version {version}. Versions: {string.Join(", ", p.Versions.Select(v => v.Version))}.")
                : p.Latest ?? throw new UsageException($"{p.Id} has no versions.");
            var current = PackageStore.Find(p.Id);
            if (current is not null && current.Version == release.Version && !a.Has("--force") && Directory.Exists(current.Directory))
            {
                Out.Line($"{p.Name} {release.Version} is already installed. --force installs it again.");
                continue;
            }
            if (!InstallRelease(p, release, a.Has("--force"))) failed++;
        }
        return failed == 0 ? 0 : 1;
    }

    /// <summary>The command of a package without a bin list: the last part of its id ("jqlang.jq" gives jq).</summary>
    private static string DefaultCommand(PackageManifest p, PackageRelease r) => p.Id[(p.Id.LastIndexOf('.') + 1)..].ToLowerInvariant();

    /// <summary>Downloads, verifies and installs one release; the previous version is removed when it worked.</summary>
    private static bool InstallRelease(PackageManifest p, PackageRelease r, bool force)
    {
        var problems = PackageRules.Validate(new PackageManifest { Id = p.Id, Name = p.Name, Publisher = p.Publisher, Versions = [r] });
        if (problems.Count > 0)
        {
            Out.Fail($"{p.Id} {r.Version}: the manifest is not valid: {string.Join("; ", problems)}.");
            return false;
        }
        var previous = PackageStore.Find(p.Id);
        string what = previous is null ? $"Installing {p.Name} {r.Version}"
            : previous.Version == r.Version ? $"Reinstalling {p.Name} {r.Version}"
            : $"{(VersionComparer.Instance.Compare(r.Version, previous.Version) > 0 ? "Upgrading" : "Changing")} {p.Name} {previous.Version} -> {r.Version}";
        Out.Line($"{what} ({p.Id}) from {p.Source}", ConsoleColor.White);

        string target = Path.Combine(PackageStore.AppsDirectory, p.Id, r.Version);
        string staging = target + ".installing";
        string? download = null;
        try
        {
            // 1. Download (or copy from a folder source), checking the SHA-256 on the way.
            download = Fetch(p, r);

            // 2. Unpack into a staging folder; it becomes the package folder only when everything is in place.
            if (Directory.Exists(staging)) Directory.Delete(staging, true);
            Directory.CreateDirectory(staging);
            string fileName = FileNameOf(PackageSources.Resolve(p, r), p, r);
            if (r.Type == "zip")
            {
                using var spinner = new Spinner("Extracting");
                int files = Extract(download, staging);
                spinner.Done($"Extracted {files} file(s)");
            }
            else
            {
                File.Copy(download, Path.Combine(staging, fileName), overwrite: true);
                if (r.Type is "code18" or "code" && !ContainerReader.IsContainer(Path.Combine(staging, fileName)))
                    throw new InvalidDataException($"{fileName} is not a .code or .code18 program.");
            }

            // 3. Commands: every bin entry must exist in the package.
            var commands = new List<PackageStore.Shim>();
            var entries = r.Bin is { Length: > 0 } bin ? bin : [$"{DefaultCommand(p, r)}={fileName}"];
            foreach (string entry in entries)
            {
                var (name, path) = PackageRules.SplitBin(entry);
                string? file = Locate(staging, path) ?? throw new InvalidDataException($"the package has no '{path}' for the command '{name}'.");
                string final = Path.Combine(target, Path.GetRelativePath(staging, file));
                commands.Add(new PackageStore.Shim(name, final, Program: r.Type is "code18" or "code"));
            }
            foreach (var c in commands)
                if (PackageStore.OwnerOf(c.Name) is { } owner && !owner.Id.Equals(p.Id, StringComparison.OrdinalIgnoreCase) && !force)
                    throw new InvalidDataException($"the command '{c.Name}' belongs to {owner.Id}. --force takes it over.");

            // 4. Swap in the new folder, write the commands, record it.
            if (Directory.Exists(target)) Directory.Delete(target, true);
            Directory.Move(staging, target);
            if (previous is not null)
                foreach (var old in previous.Commands.Where(o => !commands.Any(c => c.Name.Equals(o.Name, StringComparison.OrdinalIgnoreCase))))
                    PackageStore.DeleteShim(old.Name);
            foreach (var c in commands)
            {
                PackageStore.WriteShim(c, PackageStore.Runner ?? (c.Program ? Environment.ProcessPath : null));
                foreach (var other in PackageStore.Load().Where(o => !o.Id.Equals(p.Id, StringComparison.OrdinalIgnoreCase)))
                    if (other.Commands.Any(x => x.Name.Equals(c.Name, StringComparison.OrdinalIgnoreCase)))
                        PackageStore.Save(other with { Commands = other.Commands.Where(x => !x.Name.Equals(c.Name, StringComparison.OrdinalIgnoreCase)).ToList() });
            }
            PackageStore.Save(new PackageStore.Installed(p.Id, p.Name, r.Version, p.Source, r.Type, target, commands, DateTime.UtcNow, r.Sha256.ToLowerInvariant()));
            if (previous is not null && !previous.Directory.Equals(target, StringComparison.OrdinalIgnoreCase)) TryDelete(previous.Directory);
            Out.Line($"  {ProgressBar.Ok} Command{(commands.Count == 1 ? "" : "s")}: {string.Join(", ", commands.Select(c => c.Name))}", ConsoleColor.Green);

            bool added = PackageStore.AddToUserPath();
            Out.Line($"Installed {p.Name} {r.Version}.", ConsoleColor.Green);
            if (added) Out.Dim($"{PackageStore.BinDirectory} is now on your PATH: open a new window to use the command{(commands.Count == 1 ? "" : "s")}.");
            else if (!(Environment.GetEnvironmentVariable("PATH") ?? "").Contains(PackageStore.BinDirectory, StringComparison.OrdinalIgnoreCase))
                Out.Dim("Open a new window to use it.");
            return true;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or HttpRequestException or TaskCanceledException
                                       or UnauthorizedAccessException or CryptographicException or ContainerFormatException)
        {
            TryDelete(staging);
            Out.Fail($"{p.Id} {r.Version}: {(ex is TaskCanceledException ? "the download stopped answering" : ex.Message)}");
            if (previous is not null) Out.Hint($"{p.Name} {previous.Version} is still installed.");
            return false;
        }
        finally
        {
            if (download is not null && download.StartsWith(PackageStore.CacheDirectory, StringComparison.OrdinalIgnoreCase)) TryDeleteFile(download);
        }
    }

    private static string FileNameOf(string location, PackageManifest p, PackageRelease r)
    {
        string name = location.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? Path.GetFileName(new Uri(location).AbsolutePath) : Path.GetFileName(location);
        name = Uri.UnescapeDataString(name);
        if (name.Length == 0 || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) name = p.Id + (r.Type == "zip" ? ".zip" : "." + r.Type);
        return name;
    }

    /// <summary>Downloads a release with a progress bar into the cache (a folder source is read in place) and checks its SHA-256.</summary>
    private static string Fetch(PackageManifest p, PackageRelease r)
    {
        string location = PackageSources.Resolve(p, r);
        string name = FileNameOf(location, p, r);
        string expected = r.Sha256.ToLowerInvariant();
        string file;
        if (!location.StartsWith("http", StringComparison.OrdinalIgnoreCase))
        {
            if (!File.Exists(location)) throw new IOException($"{location} does not exist.");
            file = location;
            using var bar = new ProgressBar(name, new FileInfo(file).Length);
            string hash = HashFile(file, bar);
            bar.Done();
            Check(hash, expected);
            return file;
        }

        Directory.CreateDirectory(Path.Combine(PackageStore.CacheDirectory, "downloads"));
        file = Path.Combine(PackageStore.CacheDirectory, "downloads", $"{expected[..16]}-{name}");
        using var http = PackageSources.CreateClient();
        using var response = http.GetAsync(location, HttpCompletionOption.ResponseHeadersRead).GetAwaiter().GetResult();
        if (!response.IsSuccessStatusCode) throw new HttpRequestException($"the download answered {(int)response.StatusCode} {response.ReasonPhrase} ({location})");
        long total = response.Content.Headers.ContentLength ?? r.Size ?? -1;
        using (var progress = new ProgressBar(name, total))
        using (var input = response.Content.ReadAsStream())
        using (var output = File.Create(file))
        using (var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
        {
            var buffer = new byte[81920];
            long done = 0;
            int n;
            using var timeout = new CancellationTokenSource();
            while ((n = ReadWithTimeout(input, buffer, timeout)) > 0)
            {
                output.Write(buffer, 0, n);
                sha.AppendData(buffer, 0, n);
                done += n;
                progress.Report(done);
            }
            if (total > 0 && done != total) throw new IOException($"the download ended after {Out.Size(done)} of {Out.Size(total)}.");
            progress.Done();
            output.Close();
            Check(Convert.ToHexString(sha.GetHashAndReset()).ToLowerInvariant(), expected);
        }
        return file;
    }

    private static int ReadWithTimeout(Stream input, byte[] buffer, CancellationTokenSource cts)
    {
        cts.CancelAfter(TimeSpan.FromSeconds(60));
        try { return input.ReadAsync(buffer, cts.Token).AsTask().GetAwaiter().GetResult(); }
        catch (OperationCanceledException) { throw new TaskCanceledException(); }
    }

    private static string HashFile(string file, ProgressBar bar)
    {
        using var s = File.OpenRead(file);
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[1 << 20];
        long done = 0;
        int n;
        while ((n = s.Read(buffer)) > 0)
        {
            sha.AppendData(buffer, 0, n);
            done += n;
            bar.Report(done);
        }
        return Convert.ToHexString(sha.GetHashAndReset()).ToLowerInvariant();
    }

    private static void Check(string actual, string expected)
    {
        if (actual != expected)
            throw new CryptographicException($"the SHA-256 of the download is {actual}, the package list says {expected}. Nothing was installed.");
        Out.Line($"  {ProgressBar.Ok} SHA-256 verified", ConsoleColor.Green);
    }

    /// <summary>Extracts a zip; entries that would land outside the folder are refused.</summary>
    private static int Extract(string zip, string folder)
    {
        string root = Path.GetFullPath(folder) + Path.DirectorySeparatorChar;
        int count = 0;
        using var archive = ZipFile.OpenRead(zip);
        foreach (var entry in archive.Entries)
        {
            string path = Path.GetFullPath(Path.Combine(root, entry.FullName.Replace('/', Path.DirectorySeparatorChar)));
            if (!path.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"the archive has an entry outside its folder ({entry.FullName}).");
            if (entry.FullName.EndsWith('/') || entry.FullName.EndsWith('\\'))
            {
                Directory.CreateDirectory(path);
                continue;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            entry.ExtractToFile(path, overwrite: true);
            count++;
        }
        return count;
    }

    /// <summary>A bin entry: its exact path, or a file of that name anywhere in the package (the shallowest one).</summary>
    private static string? Locate(string folder, string path)
    {
        string exact = Path.GetFullPath(Path.Combine(folder, path.Replace('/', Path.DirectorySeparatorChar)));
        if (File.Exists(exact) && exact.StartsWith(Path.GetFullPath(folder), StringComparison.OrdinalIgnoreCase)) return exact;
        string name = Path.GetFileName(path);
        return Directory.EnumerateFiles(folder, name, SearchOption.AllDirectories)
            .OrderBy(f => f.Count(c => c == Path.DirectorySeparatorChar)).FirstOrDefault();
    }

    private static void TryDelete(string dir)
    {
        try { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private static void TryDeleteFile(string file)
    {
        try { File.Delete(file); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    // ------------------------------------------------------------------ installed packages

    private static int List(Args a)
    {
        var installed = PackageStore.Load();
        if (installed.Count == 0)
        {
            Out.Line("No packages are installed. dotcode package search shows what there is.");
            return 0;
        }
        var available = PackageSources.All(a.Has("--refresh"), quiet: true).GroupBy(p => p.Id, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var rows = installed.Select(p =>
        {
            string newer = available.TryGetValue(p.Id, out var m) && m.Latest is { } l && VersionComparer.Instance.Compare(l.Version, p.Version) > 0 ? l.Version : "";
            return new[] { p.Id, p.Name, p.Version, newer, string.Join(", ", p.Commands.Select(c => c.Name)), p.Source };
        }).ToList();
        if (a.Has("--json"))
        {
            Console.WriteLine(JsonSerializer.Serialize(installed, PackageRules.Json));
            return 0;
        }
        Out.Table(["id", "name", "version", "available", "commands", "source"], rows);
        int updates = rows.Count(r => r[3].Length > 0);
        Out.Dim($"{installed.Count} package(s){(updates > 0 ? $", {updates} update(s): dotcode package upgrade --all" : "")}.");
        return 0;
    }

    private static int Upgrade(Args a)
    {
        var installed = PackageStore.Load();
        var names = a.Positional.Skip(1).ToList();
        if (names.Count == 0 && !a.Has("--all"))
        {
            names = [];
            Out.Line("Name a package, or upgrade every one with --all.");
        }
        var wanted = a.Has("--all") ? installed : installed.Where(p => names.Any(n => p.Id.Equals(n, StringComparison.OrdinalIgnoreCase) || p.Name.Equals(n, StringComparison.OrdinalIgnoreCase))).ToList();
        foreach (string n in names.Where(n => !installed.Any(p => p.Id.Equals(n, StringComparison.OrdinalIgnoreCase) || p.Name.Equals(n, StringComparison.OrdinalIgnoreCase))))
            Out.Line($"{n} is not installed.", ConsoleColor.Yellow);
        if (wanted.Count == 0) return names.Count == 0 && !a.Has("--all") ? 2 : 0;
        var available = PackageSources.All(refresh: true).GroupBy(p => p.Id, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        int upgraded = 0, failed = 0;
        foreach (var p in wanted)
        {
            if (!available.TryGetValue(p.Id, out var m) || m.Latest is not { } latest)
            {
                Out.Line($"{p.Name}: not in any source any more; {p.Version} stays.", ConsoleColor.Yellow);
                continue;
            }
            if (VersionComparer.Instance.Compare(latest.Version, p.Version) <= 0)
            {
                Out.Line($"{p.Name} {p.Version} is up to date.");
                continue;
            }
            if (InstallRelease(m, latest, force: false)) upgraded++; else failed++;
        }
        if (upgraded + failed > 0) Out.Line($"{upgraded} upgraded{(failed > 0 ? $", {failed} failed" : "")}.", failed > 0 ? ConsoleColor.Red : ConsoleColor.Green);
        return failed == 0 ? 0 : 1;
    }

    private static int Uninstall(Args a)
    {
        if (a.Positional.Count < 2) throw new UsageException("name a package.");
        int failed = 0;
        foreach (string id in a.Positional.Skip(1))
        {
            var p = PackageStore.Load().FirstOrDefault(x => x.Id.Equals(id, StringComparison.OrdinalIgnoreCase) || x.Name.Equals(id, StringComparison.OrdinalIgnoreCase));
            if (p is null)
            {
                Out.Fail($"{id} is not installed.");
                failed++;
                continue;
            }
            using var spinner = new Spinner($"Removing {p.Name} {p.Version}");
            foreach (var c in p.Commands) PackageStore.DeleteShim(c.Name);
            string package = Path.Combine(PackageStore.AppsDirectory, p.Id);
            try
            {
                if (Directory.Exists(package)) Directory.Delete(package, true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                spinner.Done($"{p.Name}: its files are in use ({ex.Message}). Close it and try again.", ok: false);
                foreach (var c in p.Commands) PackageStore.WriteShim(c, PackageStore.Runner ?? (c.Program ? Environment.ProcessPath : null));
                failed++;
                continue;
            }
            PackageStore.Remove(p.Id);
            spinner.Done($"Removed {p.Name} {p.Version}{(p.Commands.Count > 0 ? $" and {string.Join(", ", p.Commands.Select(c => c.Name))}" : "")}");
        }
        if (PackageStore.Load().Count == 0) PackageStore.RemoveFromUserPath();
        return failed == 0 ? 0 : 1;
    }

    private static int Update(Args a)
    {
        int ok = 0;
        foreach (var s in a.Value("-s") is { } only ? [PackageSources.Get(only)] : PackageSources.Load())
            if (PackageSources.Index(s, refresh: true) is not null) ok++;
        return ok > 0 ? 0 : 1;
    }

    // ------------------------------------------------------------------ sources

    private static int Source(Args a)
    {
        string verb = a.Optional(1) ?? "list";
        var sources = PackageSources.Load();
        switch (verb)
        {
            case "list":
                Out.Table(["name", "location"], sources.Select(s => new[] { s.Name, s.Location }));
                return 0;
            case "add":
            {
                string name = a.Arg(2, "source name");
                string location = a.Arg(3, "web address or folder");
                if (!PackageRules.CommandName().IsMatch(name)) throw new UsageException($"'{name}' cannot be a source name.");
                if (sources.Any(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase))) throw new UsageException($"there already is a source '{name}'.");
                if (location.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) throw new UsageException("a source must use https.");
                if (!location.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    location = Path.GetFullPath(location);
                    if (!Directory.Exists(location)) throw new UsageException($"{location} does not exist.");
                }
                var source = new PackageSource(name, location);
                var index = PackageSources.Index(source, refresh: true);
                if (index is null) return Out.Fail($"source '{name}' was not added.");
                sources.Add(source);
                PackageSources.Save(sources);
                Out.Line($"Added source '{name}' with {index.Packages.Count} package(s).", ConsoleColor.Green);
                return 0;
            }
            case "remove":
            {
                string name = a.Arg(2, "source name");
                if (sources.RemoveAll(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) == 0) throw new UsageException($"no source named '{name}'.");
                PackageSources.Save(sources);
                Out.Line($"Removed source '{name}'. Installed packages stay.", ConsoleColor.Green);
                return 0;
            }
            case "reset":
                PackageSources.Save([PackageSources.Community]);
                Out.Line("Sources reset to community.", ConsoleColor.Green);
                return 0;
            default:
                throw new UsageException($"unknown source command '{verb}': list, add, remove or reset.");
        }
    }

    // ------------------------------------------------------------------ publishing

    private static int New(Args a)
    {
        string id = a.Arg(1, "package id (Publisher.Name)");
        if (!PackageRules.Id().IsMatch(id)) throw new UsageException($"'{id}' must be Publisher.Name.");
        string url = a.Value("--url") ?? throw new UsageException("--url is needed: where the release is downloaded from.");
        string version = a.Value("--version") ?? throw new UsageException("--version is needed.");
        string type = a.Value("--type") ?? (url.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) ? "zip"
            : url.EndsWith(".code18", StringComparison.OrdinalIgnoreCase) ? "code18"
            : url.EndsWith(".code", StringComparison.OrdinalIgnoreCase) ? "code" : "exe");

        // The SHA-256 and size come from the file itself.
        string hash;
        long size;
        if (url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            var temp = new PackageManifest { Id = id, Name = id, Publisher = id, BaseLocation = "" };
            var release = new PackageRelease { Version = version, Type = type, Url = url, Sha256 = new string('0', 64) };
            string file = Path.Combine(PackageStore.CacheDirectory, "downloads", $"new-{Guid.NewGuid():N}");
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            try
            {
                using var http = PackageSources.CreateClient();
                using var response = http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead).GetAwaiter().GetResult();
                response.EnsureSuccessStatusCode();
                using (var bar = new ProgressBar(FileNameOf(url, temp, release), response.Content.Headers.ContentLength ?? -1))
                using (var input = response.Content.ReadAsStream())
                using (var stream = File.Create(file))
                {
                    var buffer = new byte[81920];
                    long done = 0;
                    int n;
                    while ((n = input.Read(buffer)) > 0) { stream.Write(buffer, 0, n); done += n; bar.Report(done); }
                    bar.Done();
                }
                (hash, size) = (HashOnly(file), new FileInfo(file).Length);
            }
            finally { TryDeleteFile(file); }
        }
        else if (File.Exists(url))
        {
            (hash, size) = (HashOnly(url), new FileInfo(url).Length);
            url = a.Value("-o") is { } outFile ? Path.GetRelativePath(Path.GetDirectoryName(Path.GetFullPath(outFile))!, Path.GetFullPath(url)).Replace('\\', '/') : Path.GetFullPath(url);
        }
        else throw new UsageException($"--url must be an https address or a file ('{url}' is neither).");

        var manifest = new PackageManifest
        {
            Id = id,
            Name = a.Value("--name") ?? id[(id.IndexOf('.') + 1)..],
            Publisher = a.Value("--publisher") ?? id[..id.IndexOf('.')],
            Description = a.Value("--description"),
            Homepage = a.Value("--homepage"),
            License = a.Value("--license"),
            Tags = a.All("--tag").Count > 0 ? [.. a.All("--tag")] : null,
            Versions = [new PackageRelease
            {
                Version = version, Type = type, Url = url, Sha256 = hash, Size = size,
                Bin = a.All("--bin").Count > 0 ? [.. a.All("--bin")] : null,
                Released = DateTime.UtcNow.ToString("yyyy-MM-dd"),
            }],
        };
        var problems = PackageRules.Validate(manifest);
        string json = JsonSerializer.Serialize(manifest, PackageRules.Json);
        if (a.Value("-o") is { } output)
        {
            // A manifest that exists already gets the new version added to it.
            if (File.Exists(output) && JsonSerializer.Deserialize<PackageManifest>(File.ReadAllText(output), PackageRules.Json) is { } existing && existing.Id == id)
            {
                existing.Versions.RemoveAll(v => v.Version == version);
                existing.Versions.Insert(0, manifest.Versions[0]);
                json = JsonSerializer.Serialize(existing, PackageRules.Json);
            }
            File.WriteAllText(output, json + "\n");
            Out.Line($"Wrote {output} ({id} {version}, SHA-256 {hash[..16]}...).", ConsoleColor.Green);
        }
        else
        {
            Console.WriteLine(json);
        }
        foreach (string p in problems) Out.Line("  " + p, ConsoleColor.Yellow);
        return problems.Count == 0 ? 0 : 1;
    }

    private static string HashOnly(string file)
    {
        using var s = File.OpenRead(file);
        return Convert.ToHexString(SHA256.HashData(s)).ToLowerInvariant();
    }

    private static int Validate(Args a)
    {
        string path = Path.GetFullPath(a.Arg(1, "manifest file or folder"));
        var manifests = Directory.Exists(path) ? PackageSources.ReadManifests(path)
            : File.Exists(path) ? [(path, JsonSerializer.Deserialize<PackageManifest>(File.ReadAllText(path), PackageRules.Json) ?? new PackageManifest())]
            : throw new UsageException($"'{path}' does not exist.");
        int bad = 0;
        foreach (var (file, m) in manifests)
        {
            var problems = PackageRules.Validate(m);
            string expected = m.Id.Length > 0 ? m.Id + ".json" : "";
            if (expected.Length > 0 && !Path.GetFileName(file).Equals(expected, StringComparison.OrdinalIgnoreCase))
                problems.Add($"the file must be called {expected}");
            if (problems.Count == 0) Out.Mark(Mark.Ok, m.Id, $"{m.Versions.Count} version(s)");
            else
            {
                bad++;
                Out.Mark(Mark.Fail, m.Id.Length > 0 ? m.Id : Path.GetFileName(file), Path.GetRelativePath(Environment.CurrentDirectory, file));
                foreach (string p in problems) Out.Dim("      " + p);
            }
        }
        foreach (var dup in manifests.GroupBy(m => m.Manifest.Id, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1))
        {
            bad++;
            Out.Mark(Mark.Fail, dup.Key, "is in more than one file");
        }
        Out.Line(bad == 0 ? $"{manifests.Count} manifest(s) are valid." : $"{bad} manifest(s) have problems.", bad == 0 ? ConsoleColor.Green : ConsoleColor.Red);
        return bad == 0 ? 0 : 1;
    }

    private static int Index(Args a)
    {
        string folder = Path.GetFullPath(a.Arg(1, "manifests folder"));
        if (!Directory.Exists(folder)) throw new UsageException($"'{folder}' does not exist.");
        var manifests = PackageSources.ReadManifests(folder);
        var invalid = manifests.Where(m => PackageRules.Validate(m.Manifest).Count > 0).Select(m => m.Manifest.Id).ToList();
        if (invalid.Count > 0) return Out.Fail($"not valid: {string.Join(", ", invalid)}. dotcode package validate shows why.");
        var index = new PackageIndex
        {
            Name = a.Value("--name") ?? Path.GetFileName(Path.GetDirectoryName(folder)) ?? "packages",
            Generated = DateTime.UtcNow,
            Packages = [.. manifests.Select(m => m.Manifest).OrderBy(m => m.Id, StringComparer.OrdinalIgnoreCase)],
        };
        foreach (var m in index.Packages)
            m.Versions = [.. m.Versions.OrderByDescending(v => v.Version, VersionComparer.Instance)];
        string output = Path.GetFullPath(a.Value("-o") ?? Path.Combine(folder, "index.json"));
        // Relative download paths of folder manifests stay relative to the index.
        foreach (var (file, m) in manifests)
            foreach (var v in m.Versions.Where(v => !Uri.TryCreate(v.Url, UriKind.Absolute, out _)))
                v.Url = Path.GetRelativePath(Path.GetDirectoryName(output)!, Path.Combine(Path.GetDirectoryName(file)!, v.Url)).Replace('\\', '/');
        File.WriteAllText(output, JsonSerializer.Serialize(index, PackageRules.Json) + "\n");
        Out.Line($"Wrote {Text.Relative(Environment.CurrentDirectory, output)}: {index.Packages.Count} package(s), {index.Packages.Sum(p => p.Versions.Count)} version(s).", ConsoleColor.Green);
        return 0;
    }
}
