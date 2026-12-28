using System.Text.Json;
using Code18.Toolchains;
using Code18.Toolchains.Extensions;

namespace Code18.Cli;

/// <summary>
/// dotcode extension: making extensions for the .code 18 editor (new, validate, pack), the list the Extensions window
/// shows (index, source) and what is installed. Extensions are installed in the editor, which shows what each may do.
/// </summary>
internal static class ExtensionCommands
{
    public static IEnumerable<Command> All =>
    [
        new("extension", "Extensions", "extension <new | validate | pack | list | source | index> ...",
            "Makes extensions for the .code 18 editor: a new one, checking and packing it.", Run)
        {
            Aliases = ["ext"],
            Flags = ["--first", "--replace"],
            Values = ["-o|--out", "--name"],
            Details = """
                  dotcode extension new <publisher.name> [folder]   a small working extension to start from
                  dotcode extension validate <folder | file>       every problem of an extension
                  dotcode extension pack <folder> [-o <file>]      the .code18ext file the editor installs
                  dotcode extension list                           installed extensions

                Try it: Extensions > Manage Extensions > Install from file. An extension is JavaScript in an isolated page;
                it reaches files, programs and the internet only with the permissions named in its extension.json.
                extensions/README.md in the .code 18 repository describes the format, the API and adding one to the list.

                Lists shown in the Extensions window (community by default):
                  dotcode extension source list
                  dotcode extension source add <name> <https://.../index.json | folder> [--first] [--replace]
                  dotcode extension source remove <name>
                  dotcode extension index <folder> [--name <name>]  index.json from files\*.code18ext and manifests\*.json
                """,
        },
    ];

    private static int Run(Args a)
    {
        string verb = a.Optional(0)?.ToLowerInvariant() ?? "list";
        return verb switch
        {
            "new" or "create" => New(a),
            "validate" or "check" => Validate(a),
            "pack" => Pack(a),
            "list" or "ls" => List(),
            "source" or "sources" => Source(a),
            "index" => Index(a),
            _ => throw new UsageException($"unknown extension command '{verb}'."),
        };
    }

    // ------------------------------------------------------------------ making

    private static int New(Args a)
    {
        string id = a.Arg(1, "extension id (publisher.name)");
        if (!ExtensionRules.IdPattern().IsMatch(id)) throw new UsageException($"'{id}' must be publisher.name with lower-case letters, digits and -.");
        string name = id[(id.IndexOf('.') + 1)..];
        string folder = Path.GetFullPath(a.Optional(2) ?? name);
        if (Directory.Exists(folder) && Directory.EnumerateFileSystemEntries(folder).Any()) throw new UsageException($"{folder} is not empty.");
        Directory.CreateDirectory(folder);
        string title = string.Join(' ', name.Split('-').Select(w => char.ToUpperInvariant(w[0]) + w[1..]));
        var manifest = new ExtensionManifest
        {
            Id = id, Name = title, Version = "1.0.0", Publisher = id[..id.IndexOf('.')], Description = "Counts the words and lines of the open file.",
            Category = "Tools", Tags = ["example"], License = "MIT", Icon = "Info", MinVersion = ExtensionRules.FirstVersion, Main = "main.js", Permissions = ["editor"],
            Contributes = new ExtensionContributes
            {
                Panel = new ExtensionPanel { Title = title, Place = "side" },
                Commands = [new ExtensionCommand { Id = "count", Title = "Count words", Icon = "Info", Menu = ["editor"] }],
            },
        };
        File.WriteAllText(Path.Combine(folder, ExtensionRules.ManifestName), JsonSerializer.Serialize(manifest, ExtensionRules.Json) + "\n");
        File.WriteAllText(Path.Combine(folder, "main.js"), """
            // The page of the extension is its panel; code18 is the API of the editor.
            const list = document.createElement('div');
            list.className = 'pad';
            document.body.append(list);

            async function count() {
                const doc = await code18.editor.getDocument();
                const words = doc ? (doc.text.match(/[\p{L}\p{N}_]+/gu) || []).length : 0;
                const lines = doc ? doc.text.split('\n').length : 0;
                list.textContent = doc ? `${doc.name}: ${words} words, ${lines} lines` : 'No file is open.';
                return list.textContent;
            }

            code18.commands.register('count', async () => code18.ui.message(await count()));
            code18.editor.onDidChange(count);
            code18.editor.onDidActivate(count);
            count();

            """.Replace("\r\n", "\n"));
        Out.Line($"Created {Text.Relative(Environment.CurrentDirectory, folder)}.", ConsoleColor.Green);
        Out.Hint($"dotcode extension pack \"{Text.Relative(Environment.CurrentDirectory, folder)}\" makes the file to install.");
        return 0;
    }

    private static int Validate(Args a)
    {
        string path = Path.GetFullPath(a.Arg(1, "folder or .code18ext file"));
        List<string> problems;
        string name;
        if (Directory.Exists(path))
        {
            string temp = Path.Combine(Path.GetTempPath(), $"code18-extension-{Guid.NewGuid():N}{ExtensionRules.PackageExtension}");
            try { problems = ExtensionRules.Pack(path, temp); }
            finally { File.Delete(temp); }
            name = Path.GetFileName(path);
        }
        else if (File.Exists(path))
        {
            problems = [];
            try { ExtensionRules.Read(path); }
            catch (Exception ex) when (ex is InvalidDataException or JsonException or IOException) { problems.Add(ex.Message); }
            name = Path.GetFileName(path);
        }
        else throw new UsageException($"{path} does not exist.");
        Out.Mark(problems.Count == 0 ? Mark.Ok : Mark.Fail, name, problems.Count == 0 ? "valid" : null);
        foreach (string p in problems) Out.Line("       " + p, ConsoleColor.Red);
        return problems.Count == 0 ? 0 : 1;
    }

    private static int Pack(Args a)
    {
        string folder = Path.GetFullPath(a.Optional(1) ?? ".");
        if (!Directory.Exists(folder)) throw new UsageException($"{folder} does not exist.");
        string temp = Path.Combine(Path.GetTempPath(), $"code18-extension-{Guid.NewGuid():N}{ExtensionRules.PackageExtension}");
        try
        {
            var problems = ExtensionRules.Pack(folder, temp);
            if (problems.Count > 0) return Out.Fail(string.Join("\n  ", problems));
            var package = ExtensionRules.Read(temp);
            string output = Path.GetFullPath(a.Value("-o") ?? $"{package.Manifest.Id}-{package.Manifest.Version}{ExtensionRules.PackageExtension}");
            if (Directory.Exists(output)) output = Path.Combine(output, $"{package.Manifest.Id}-{package.Manifest.Version}{ExtensionRules.PackageExtension}");
            Directory.CreateDirectory(Path.GetDirectoryName(output)!);
            File.Copy(temp, output, overwrite: true);
            Out.Line($"Packed {package.Manifest.Name} {package.Manifest.Version}: {Text.Relative(Environment.CurrentDirectory, output)} ({Out.Size(package.Size)})", ConsoleColor.Green);
            Out.Dim($"SHA-256 {package.Sha256}");
            return 0;
        }
        finally { File.Delete(temp); }
    }

    private static int List()
    {
        var installed = ExtensionStore.Load();
        if (installed.Count == 0)
        {
            Out.Line("No extensions are installed. Open Extensions in the .code 18 editor to see what there is.");
            return 0;
        }
        Out.Table(["id", "name", "version", "state", "source"], installed.Select(e => new[]
        {
            e.Id, e.Name, e.Version, ExtensionStore.ManifestOf(e) is null ? "damaged" : e.Enabled ? "on" : "off", e.Source.Length > 0 ? e.Source : "file",
        }));
        return 0;
    }

    // ------------------------------------------------------------------ lists

    private static int Source(Args a)
    {
        string verb = a.Optional(1) ?? "list";
        var sources = ExtensionStore.Sources();
        switch (verb)
        {
            case "list":
                Out.Table(["name", "location"], sources.Select(s => new[] { s.Name, s.Location }));
                return 0;
            case "add":
            {
                string name = a.Arg(2, "source name"), location = a.Arg(3, "web address or folder");
                if (location.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) throw new UsageException("a source must use https.");
                if (!location.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    location = Path.GetFullPath(location);
                    if (!File.Exists(Path.Combine(location, "index.json"))) throw new UsageException($"{location} has no index.json.");
                }
                if (a.Has("--replace")) sources.RemoveAll(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
                if (sources.Any(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase))) throw new UsageException($"there already is a source '{name}' (--replace replaces it).");
                var source = new ExtensionStore.Source(name, location);
                if (a.Has("--first")) sources.Insert(0, source); else sources.Add(source);
                ExtensionStore.SaveSources(sources);
                Out.Line($"Added source '{name}'.", ConsoleColor.Green);
                return 0;
            }
            case "remove":
            {
                string name = a.Arg(2, "source name");
                if (sources.RemoveAll(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) == 0) throw new UsageException($"no source named '{name}'.");
                ExtensionStore.SaveSources(sources.Count > 0 ? sources : [ExtensionStore.Community]);
                Out.Line($"Removed source '{name}'. Installed extensions stay.", ConsoleColor.Green);
                return 0;
            }
            default: throw new UsageException($"unknown source command '{verb}': list, add or remove.");
        }
    }

    /// <summary>
    /// index.json of a folder: packages in files\ (published there) and manifests\*.json (extensions whose package is
    /// on their author's own https address). Logos go to logos\&lt;id&gt;.png.
    /// </summary>
    private static int Index(Args a)
    {
        string folder = Path.GetFullPath(a.Arg(1, "folder"));
        if (!Directory.Exists(folder)) throw new UsageException($"{folder} does not exist.");
        var entries = new Dictionary<string, ExtensionEntry>();
        var problems = new List<string>();
        string files = Path.Combine(folder, "files");
        var packages = new List<ExtensionPackage>();
        foreach (string file in Directory.Exists(files) ? Directory.EnumerateFiles(files, "*" + ExtensionRules.PackageExtension).Order(StringComparer.Ordinal) : Enumerable.Empty<string>())
        {
            try { packages.Add(ExtensionRules.Read(file)); }
            catch (Exception ex) when (ex is InvalidDataException or JsonException) { problems.Add($"{Path.GetFileName(file)}: {ex.Message}"); }
        }
        foreach (var group in packages.GroupBy(p => p.Manifest.Id))
        {
            var newest = group.OrderByDescending(p => ExtensionRules.Parse(p.Manifest.Version)).First();
            var m = newest.Manifest;
            string? logo = null;
            if (newest.Logo is { } png)
            {
                Directory.CreateDirectory(Path.Combine(folder, "logos"));
                File.WriteAllBytes(Path.Combine(folder, "logos", m.Id + ".png"), png);
                logo = $"logos/{m.Id}.png";
            }
            var texts = newest.Texts.Where(t => t.Key != "en").OrderBy(t => t.Key, StringComparer.Ordinal)
                .Select(t => (t.Key, Value: t.Value.Where(x => x.Key is "name" or "description").ToDictionary(x => x.Key, x => x.Value))).Where(t => t.Value.Count > 0).ToDictionary(t => t.Key, t => t.Value);
            entries[m.Id] = new ExtensionEntry
            {
                Id = m.Id, Name = m.Name, Publisher = m.Publisher, Description = m.Description, Category = m.Category, Tags = m.Tags, License = m.License, Homepage = m.Homepage,
                Logo = logo, Texts = texts.Count > 0 ? texts : null,
                Edition = m.Permissions?.Contains(ExtensionRules.LtsOnly) == true ? Edition.ShortName : null,
                Versions = [.. group.OrderByDescending(p => ExtensionRules.Parse(p.Manifest.Version)).Select(p => new ExtensionRelease
                {
                    Version = p.Manifest.Version, Url = "files/" + Path.GetFileName(p.File), Sha256 = p.Sha256, Size = p.Size, MinVersion = p.Manifest.MinVersion,
                })],
            };
        }
        string manifests = Path.Combine(folder, "manifests");
        foreach (string file in Directory.Exists(manifests) ? Directory.EnumerateFiles(manifests, "*.json", SearchOption.AllDirectories).Order(StringComparer.Ordinal) : Enumerable.Empty<string>())
        {
            string name = Path.GetFileName(file);
            ExtensionEntry? e = null;
            try { e = JsonSerializer.Deserialize<ExtensionEntry>(File.ReadAllText(file), ExtensionRules.Json); }
            catch (JsonException ex) { problems.Add($"{name}: {ex.Message}"); }
            if (e is null) continue;
            int before = problems.Count;
            if (!ExtensionRules.IdPattern().IsMatch(e.Id) || name != e.Id + ".json") problems.Add($"{name}: the file must be named after its id, publisher.name.json");
            if (e.Id.StartsWith("code18.", StringComparison.Ordinal)) problems.Add($"{name}: code18.* is kept for the extensions of .code 18");
            if (entries.ContainsKey(e.Id)) problems.Add($"{name}: '{e.Id}' is in the list already");
            if (e.Name.Trim().Length == 0 || e.Publisher.Trim().Length == 0 || e.Description.Trim().Length is 0 or > 300) problems.Add($"{name}: name, publisher and description (up to 300 characters) are needed");
            if (!ExtensionRules.Categories.Contains(e.Category)) problems.Add($"{name}: category must be one of: {string.Join(", ", ExtensionRules.Categories)}");
            if (e.Logo is not null && (ExtensionRules.Inside(e.Logo) is not { } logo || !File.Exists(Path.Combine(folder, logo)))) problems.Add($"{name}: the logo must be a PNG in logos/");
            if (e.Versions.Count == 0) problems.Add($"{name}: no versions");
            foreach (var v in e.Versions)
            {
                if (!System.Version.TryParse(v.MinVersion, out _)) problems.Add($"{name}: version {v.Version}: minVersion is needed, the oldest .code 18 it works with");
                if (!System.Version.TryParse(v.Version, out _)) problems.Add($"{name}: '{v.Version}' is not a version");
                if (!v.Url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) problems.Add($"{name}: version {v.Version}: url must use https");
                if (v.Sha256.Length != 64 || !v.Sha256.All(char.IsAsciiHexDigit)) problems.Add($"{name}: version {v.Version}: sha256 must have 64 hexadecimal digits");
            }
            if (problems.Count == before) entries[e.Id] = e;
        }
        if (problems.Count > 0) return Out.Fail(string.Join("\n  ", problems));
        var index = new ExtensionIndex { Name = a.Value("--name") ?? "community", Generated = DateTime.UtcNow, Extensions = [.. entries.Values.OrderBy(e => e.Id, StringComparer.Ordinal)] };
        string output = Path.GetFullPath(a.Value("-o") ?? Path.Combine(folder, "index.json"));
        File.WriteAllText(output, JsonSerializer.Serialize(index, ExtensionRules.Json).Replace("\r\n", "\n") + "\n");
        Out.Line($"Wrote {Text.Relative(Environment.CurrentDirectory, output)}: {index.Extensions.Count} extension(s).", ConsoleColor.Green);
        return 0;
    }
}
