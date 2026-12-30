using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Code18.Toolchains.Extensions;

/// <summary>
/// extension.json of an extension for the .code 18 editor. A package (.code18ext) is a zip with this file, a PNG logo
/// and what the extension adds: a script (main), themes, snippets, languages. The script runs in an isolated page and
/// reaches the editor only through the API, within the permissions listed here.
/// </summary>
public sealed class ExtensionManifest
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Version { get; set; } = "";
    public string Publisher { get; set; } = "";
    public string Description { get; set; } = "";
    public string Category { get; set; } = "";
    public string[]? Tags { get; set; }
    public string? License { get; set; }
    public string? Homepage { get; set; }
    /// <summary>PNG in the package, shown in the Extensions window.</summary>
    public string? Logo { get; set; }
    /// <summary>Icon of the editor's own set used in menus and on the panel tab ("Save", "Run", "SolutionExplorer" ...).</summary>
    public string? Icon { get; set; }
    /// <summary>Oldest .code 18 the extension works with.</summary>
    public string? MinVersion { get; set; }
    public string? Main { get; set; }
    /// <summary>"editor": the script starts with .code 18; "project": when a folder is open; otherwise on first use.</summary>
    public string? Startup { get; set; }
    public string[]? Permissions { get; set; }
    /// <summary>Folder with &lt;language&gt;.json files; "%key%" in this manifest and t('key') in the script use them.</summary>
    public string? L10n { get; set; }
    public ExtensionContributes Contributes { get; set; } = new();
}

public sealed class ExtensionContributes
{
    public ExtensionCommand[] Commands { get; set; } = [];
    public ExtensionPanel? Panel { get; set; }
    public ExtensionTheme[] Themes { get; set; } = [];
    public ExtensionSnippets[] Snippets { get; set; } = [];
    public ExtensionLanguage[] Languages { get; set; } = [];
}

public sealed class ExtensionCommand
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string? Icon { get; set; }
    /// <summary>Shortcut such as "Ctrl+Shift+G"; a shortcut the editor uses itself stays with the editor.</summary>
    public string? Key { get; set; }
    /// <summary>Also in "editor" (right-click in the code) and "explorer" (right-click on a file); always in Extensions.</summary>
    public string[]? Menu { get; set; }
    /// <summary>Editor languages or file extensions (".md") the right-click menus show it for; null: all.</summary>
    public string[]? When { get; set; }
}

public sealed class ExtensionPanel
{
    public string Title { get; set; } = "";
    /// <summary>"side" (next to Solution Explorer) or "bottom" (next to Output).</summary>
    public string Place { get; set; } = "side";
}

public sealed class ExtensionTheme
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>"dark" or "light": what the theme starts from and how the panels around the code look.</summary>
    public string Base { get; set; } = "dark";
    public string File { get; set; } = "";
}

public sealed class ExtensionSnippets
{
    public string Language { get; set; } = "";
    public string File { get; set; } = "";
}

public sealed class ExtensionLanguage
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string[] Extensions { get; set; } = [];
    /// <summary>JSON with "grammar" (Monarch rules of Monaco) and "configuration" (comments, brackets).</summary>
    public string File { get; set; } = "";
}

/// <summary>An extension in the list of a source: what the Extensions window shows, and its downloads.</summary>
public sealed class ExtensionEntry
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Publisher { get; set; } = "";
    public string Description { get; set; } = "";
    public string Category { get; set; } = "";
    public string[]? Tags { get; set; }
    public string? License { get; set; }
    public string? Homepage { get; set; }
    /// <summary>PNG: a path next to the list or an https address.</summary>
    public string? Logo { get; set; }
    /// <summary>"LTS" for an extension that is only for .code 18 LTS (its package has <see cref="ExtensionRules.LtsOnly"/>).</summary>
    public string? Edition { get; set; }
    /// <summary>Name and description in other languages: { "pl": { "name": ..., "description": ... } }.</summary>
    public Dictionary<string, Dictionary<string, string>>? Texts { get; set; }
    public List<ExtensionRelease> Versions { get; set; } = [];

    [JsonIgnore] public string Source { get; set; } = "";
    [JsonIgnore] public string BaseLocation { get; set; } = "";
    /// <summary>
    /// The newest version this .code 18 supports; null when it supports none. An older .code 18 so keeps the last version
    /// made for it when an extension moves on, and does not see extensions that need a newer one.
    /// </summary>
    [JsonIgnore] public ExtensionRelease? Latest => Versions
        .Where(v => ExtensionRules.Supports(v.MinVersion)).OrderByDescending(v => ExtensionRules.Parse(v.Version)).FirstOrDefault();
}

public sealed class ExtensionRelease
{
    public string Version { get; set; } = "";
    public string Url { get; set; } = "";
    public string Sha256 { get; set; } = "";
    public long? Size { get; set; }
    public string? MinVersion { get; set; }
    public string? Released { get; set; }
}

public sealed class ExtensionIndex
{
    public int Format { get; set; } = 1;
    public string? Name { get; set; }
    public DateTime? Generated { get; set; }
    public List<ExtensionEntry> Extensions { get; set; } = [];
}

/// <summary>A read and checked .code18ext file.</summary>
public sealed record ExtensionPackage(string File, ExtensionManifest Manifest, byte[]? Logo, string Sha256, long Size,
                                      IReadOnlyDictionary<string, Dictionary<string, string>> Texts);

public static partial class ExtensionRules
{
    /// <summary>The first .code 18 with extensions: what a new extension supports unless it uses something newer.</summary>
    public const string FirstVersion = "18.1.22";
    /// <summary>
    /// The mark of an extension that is only for .code 18 LTS, among its permissions: the regular .code 18 does not know
    /// it and refuses to install the extension, also from a file. It is not a right, so it is not listed as one.
    /// </summary>
    public const string LtsOnly = "edition:lts";
    public const string PackageExtension = ".code18ext";
    public const string ManifestName = "extension.json";
    public const long MaxPackage = 20L * 1024 * 1024;
    public const long MaxUnpacked = 60L * 1024 * 1024;
    public const int MaxFiles = 2000;
    public const int MaxLogo = 512 * 1024;

    public static readonly string[] Categories = ["Source control", "Security", "Tools", "Languages", "Themes", "Snippets", "Formatting", "Web", "Documents", "Other"];

    public static JsonSerializerOptions Json { get; } = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    // Two parts, so an id also is a host name: every extension gets an origin of its own in the browser engine.
    [GeneratedRegex(@"^[a-z0-9]([a-z0-9-]{0,38}[a-z0-9])?\.[a-z0-9]([a-z0-9-]{0,48}[a-z0-9])?$")]
    public static partial Regex IdPattern();
    [GeneratedRegex(@"^\d{1,5}\.\d{1,5}\.\d{1,5}$")]
    private static partial Regex VersionPattern();
    [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9-]{0,40}$")]
    private static partial Regex NamePattern();
    [GeneratedRegex(@"^(editor|project\.read|project\.write|clipboard|network:(\*|[a-z0-9.-]+|\*\.[a-z0-9.-]+)|edition:lts|run:[A-Za-z0-9][A-Za-z0-9._+-]{0,40})$")]
    private static partial Regex PermissionPattern();
    [GeneratedRegex(@"^(?:(?:Ctrl|Shift|Alt)\+){0,3}(?:[A-Z]|[0-9]|F(?:[1-9]|1[0-2])|Enter)$")]
    private static partial Regex KeyPattern();

    /// <summary>Programs and scripts of Windows have no place in an extension: its code is the isolated JavaScript.</summary>
    private static readonly HashSet<string> Forbidden = new(StringComparer.OrdinalIgnoreCase)
        { ".exe", ".dll", ".com", ".scr", ".bat", ".cmd", ".ps1", ".psm1", ".vbs", ".vbe", ".jse", ".wsf", ".wsh", ".msi", ".lnk", ".hta", ".cpl", ".sys", ".reg" };

    /// <summary>Names that are devices of Windows in every folder.</summary>
    private static readonly HashSet<string> Devices = new(StringComparer.OrdinalIgnoreCase)
        { "CON", "PRN", "AUX", "NUL", "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9", "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9" };

    /// <summary>This .code 18 is new enough for an extension that names <paramref name="minVersion"/>.</summary>
    public static bool Supports(string? minVersion) => Edition.Parse(minVersion) <= Edition.Parse(BuildTools.ProductVersion);

    /// <summary>Reads a list entry by entry: one that a newer .code 18 may understand does not take the others away.</summary>
    public static ExtensionIndex ReadIndex(string text)
    {
        var index = new ExtensionIndex();
        using var json = JsonDocument.Parse(text);
        if (json.RootElement.ValueKind != JsonValueKind.Object || !json.RootElement.TryGetProperty("extensions", out var list) || list.ValueKind != JsonValueKind.Array)
            throw new JsonException("the list has no extensions");
        foreach (var item in list.EnumerateArray())
        {
            try { if (item.Deserialize<ExtensionEntry>(Json) is { } entry) index.Extensions.Add(entry); }
            catch (JsonException) { }
        }
        return index;
    }

    public static Version Parse(string? text) => System.Version.TryParse(text, out var v) ? v : new Version(0, 0);

    /// <summary>A path inside the package, with forward slashes; null when it leaves the package or is not a plain path.</summary>
    public static string? Inside(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        path = path.Replace('\\', '/');
        if (path.StartsWith("./", StringComparison.Ordinal)) path = path[2..];
        var parts = path.Split('/');
        return path.Contains(':') || parts.Any(p => p.Length == 0 || Devices.Contains(p.Split('.')[0].TrimEnd()) || p is "." or ".." || p.EndsWith('.') || p.EndsWith(' ')
                                                    || p.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) ? null : path;
    }

    /// <summary>What is wrong with a manifest; <paramref name="exists"/> tells whether a file is in the package.</summary>
    /// <param name="strict">For authors (validate, pack, the list). Installing is lenient where a newer .code 18 may know more.</param>
    public static List<string> Validate(ExtensionManifest m, Func<string, bool> exists, bool strict = false)
    {
        var problems = new List<string>();
        void Need(bool ok, string problem) { if (!ok) problems.Add(problem); }
        void NeedFile(string? file, string what) => Need(Inside(file) is { } p && exists(p), $"{what}: the package has no '{file}'");

        Need(IdPattern().IsMatch(m.Id), $"id '{m.Id}' must look like publisher.name (lower-case letters, digits and -)");
        Need(m.Name.Trim().Length is > 0 and <= 60, "name is missing or longer than 60 characters");
        Need(VersionPattern().IsMatch(m.Version), $"version '{m.Version}' must be like 1.0.0");
        Need(m.Publisher.Trim().Length is > 0 and <= 60, "publisher is missing or longer than 60 characters");
        Need(m.Description.Trim().Length is > 0 and <= 300, "description is missing or longer than 300 characters");
        Need(!strict || Categories.Contains(m.Category), $"category '{m.Category}' must be one of: {string.Join(", ", Categories)}");
        Need(m.Homepage is null || m.Homepage.StartsWith("https://", StringComparison.OrdinalIgnoreCase), "homepage must be an https address");
        Need(m.MinVersion is null || System.Version.TryParse(m.MinVersion, out _), $"minVersion '{m.MinVersion}' is not a version");
        Need(!strict || m.MinVersion is not null, "minVersion is missing: the oldest .code 18 the extension works with (older ones are not offered it)");
        Need(m.Startup is null or "editor" or "project", $"startup '{m.Startup}' must be editor or project");
        if (m.Logo is not null)
        {
            NeedFile(m.Logo, "logo");
            Need(m.Logo.EndsWith(".png", StringComparison.OrdinalIgnoreCase), "logo must be a PNG");
        }
        if (m.Main is not null)
        {
            NeedFile(m.Main, "main");
            Need(m.Main.EndsWith(".js", StringComparison.OrdinalIgnoreCase), "main must be a .js file");
        }
        foreach (string p in m.Permissions ?? []) Need(PermissionPattern().IsMatch(p), $"permission '{p}' is not known");

        var c = m.Contributes;
        Need(m.Main is not null || (c.Commands.Length == 0 && c.Panel is null && m.Startup is null && m.Permissions is not { Length: > 0 }),
            "commands, a panel, startup and permissions need a script (main)");
        Need(m.Main is not null || c.Themes.Length + c.Snippets.Length + c.Languages.Length > 0, "the extension adds nothing");
        Need(c.Commands.Select(x => x.Id).Distinct().Count() == c.Commands.Length, "a command id is used twice");
        foreach (var x in c.Commands)
        {
            Need(NamePattern().IsMatch(x.Id), $"command id '{x.Id}' is not valid");
            Need(x.Title.Trim().Length > 0, $"command '{x.Id}' has no title");
            Need(x.Key is null || KeyPattern().IsMatch(x.Key), $"command '{x.Id}': shortcut '{x.Key}' must be like Ctrl+Shift+G");
            Need(x.Key is null || x.Key.Contains("Ctrl+") || x.Key.Contains("Alt+") || x.Key.StartsWith('F') || x.Key.StartsWith("Shift+F", StringComparison.Ordinal),
                $"command '{x.Id}': shortcut '{x.Key}' needs Ctrl or Alt");
            foreach (string menu in x.Menu ?? []) Need(menu is "editor" or "explorer", $"command '{x.Id}': menu '{menu}' must be editor or explorer");
        }
        if (c.Panel is { } panel)
        {
            Need(panel.Title.Trim().Length > 0, "the panel has no title");
            Need(panel.Place is "side" or "bottom", $"panel place '{panel.Place}' must be side or bottom");
        }
        foreach (var x in c.Themes)
        {
            Need(NamePattern().IsMatch(x.Id), $"theme id '{x.Id}' is not valid");
            Need(x.Name.Trim().Length > 0, $"theme '{x.Id}' has no name");
            Need(x.Base is "dark" or "light", $"theme '{x.Id}': base must be dark or light");
            NeedFile(x.File, $"theme '{x.Id}'");
        }
        foreach (var x in c.Snippets)
        {
            Need(x.Language.Length > 0, "snippets need a language");
            NeedFile(x.File, $"snippets for '{x.Language}'");
        }
        foreach (var x in c.Languages)
        {
            Need(NamePattern().IsMatch(x.Id), $"language id '{x.Id}' is not valid");
            Need(x.Extensions.Length > 0 && x.Extensions.All(e => e.StartsWith('.') && e.Length > 1), $"language '{x.Id}': extensions must be like .abc");
            NeedFile(x.File, $"language '{x.Id}'");
        }
        return problems;
    }

    /// <summary>Reads a package without unpacking it; throws <see cref="InvalidDataException"/> with every problem found.</summary>
    public static ExtensionPackage Read(string file)
    {
        long size = new FileInfo(file).Length;
        if (size > MaxPackage) throw new InvalidDataException($"the package is larger than {MaxPackage / 1024 / 1024} MB");
        string sha;
        using (var s = File.OpenRead(file)) sha = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(s)).ToLowerInvariant();
        using var zip = ZipFile.OpenRead(file);
        var files = CheckEntries(zip);
        if (!files.TryGetValue(ManifestName, out var manifestEntry)) throw new InvalidDataException($"the package has no {ManifestName}");
        var manifest = JsonSerializer.Deserialize<ExtensionManifest>(Bytes(manifestEntry, 1024 * 1024), Json)
                       ?? throw new InvalidDataException($"{ManifestName} is empty");
        var problems = Validate(manifest, files.ContainsKey);
        if (problems.Count > 0) throw new InvalidDataException(string.Join("; ", problems));
        byte[]? logo = manifest.Logo is null ? null : Bytes(files[Inside(manifest.Logo)!], MaxLogo);
        var texts = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        if (Inside(manifest.L10n) is { } folder)
            foreach (var (path, entry) in files.Where(f => f.Key.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase) && f.Key.EndsWith(".json", StringComparison.OrdinalIgnoreCase)))
                texts[Path.GetFileNameWithoutExtension(path)] = JsonSerializer.Deserialize<Dictionary<string, string>>(Bytes(entry, 1024 * 1024), Json) ?? [];
        return new ExtensionPackage(file, manifest, logo, sha, size, texts);
    }

    /// <summary>The files of a package by path; refuses paths outside it, programs and archives that unpack to far too much.</summary>
    internal static Dictionary<string, ZipArchiveEntry> CheckEntries(ZipArchive zip)
    {
        var files = new Dictionary<string, ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
        long total = 0;
        foreach (var e in zip.Entries)
        {
            if (e.FullName.EndsWith('/')) continue;
            string path = Inside(e.FullName) ?? throw new InvalidDataException($"the package has a file with a path that is not allowed ({e.FullName})");
            if (Forbidden.Contains(Path.GetExtension(path))) throw new InvalidDataException($"programs are not allowed in an extension ({path})");
            if (!files.TryAdd(path, e)) throw new InvalidDataException($"the package has '{path}' twice");
            total += e.Length;
        }
        if (files.Count > MaxFiles) throw new InvalidDataException($"the package has more than {MaxFiles} files");
        if (total > MaxUnpacked) throw new InvalidDataException($"the package unpacks to more than {MaxUnpacked / 1024 / 1024} MB");
        return files;
    }

    /// <summary>The content of an entry, never more than <paramref name="max"/> whatever its header says.</summary>
    internal static byte[] Bytes(ZipArchiveEntry entry, long max)
    {
        using var s = entry.Open();
        using var ms = new MemoryStream();
        var buffer = new byte[81920];
        int n;
        while ((n = s.Read(buffer)) > 0)
        {
            ms.Write(buffer, 0, n);
            if (ms.Length > max) throw new InvalidDataException($"'{entry.FullName}' is too large");
        }
        return ms.ToArray();
    }

    /// <summary>
    /// Packs a folder into a .code18ext that is the same byte for byte for the same files (order, dates), so its SHA-256
    /// in a list stays right. Returns the problems, empty when the package was written.
    /// </summary>
    public static List<string> Pack(string folder, string output)
    {
        string manifestFile = Path.Combine(folder, ManifestName);
        if (!File.Exists(manifestFile)) return [$"{folder} has no {ManifestName}"];
        ExtensionManifest manifest;
        try { manifest = JsonSerializer.Deserialize<ExtensionManifest>(File.ReadAllText(manifestFile), Json) ?? new(); }
        catch (JsonException ex) { return [$"{ManifestName}: {ex.Message}"]; }
        var files = Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(folder, f).Replace('\\', '/'))
            .Where(f => !f.Split('/').Any(p => p.StartsWith('.') || p == "node_modules") && !f.EndsWith(PackageExtension, StringComparison.OrdinalIgnoreCase))
            .Order(StringComparer.Ordinal).ToList();
        var problems = Validate(manifest, p => files.Contains(p, StringComparer.OrdinalIgnoreCase), strict: true);
        if (problems.Count > 0) return problems;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output))!);
        string temp = output + ".tmp";
        using (var zip = new ZipArchive(File.Create(temp), ZipArchiveMode.Create))
            foreach (string f in files)
            {
                var entry = zip.CreateEntry(f, CompressionLevel.Optimal);
                entry.LastWriteTime = new DateTimeOffset(2018, 1, 1, 0, 0, 0, TimeSpan.Zero);
                byte[] bytes = File.ReadAllBytes(Path.Combine(folder, f));
                // Text with one kind of line end, whatever git made of it on this computer.
                if (Path.GetExtension(f).ToLowerInvariant() is ".js" or ".json" or ".css" or ".md" or ".txt" or ".html" or ".svg")
                    bytes = System.Text.Encoding.UTF8.GetBytes(System.Text.Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF').Replace("\r\n", "\n"));
                using var s = entry.Open();
                s.Write(bytes);
            }
        try { Read(temp); }
        catch (Exception ex) when (ex is InvalidDataException or JsonException) { File.Delete(temp); return [ex.Message]; }
        File.Move(temp, output, overwrite: true);
        return [];
    }
}
