using System.IO.Compression;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;

namespace Code18.Toolchains.Extensions;

/// <summary>
/// Extensions of the LTS editor, installed for this user: %LOCALAPPDATA%\code18-lts\Extensions.
/// <code>
///   installed\&lt;id&gt;\&lt;version&gt;\   the unpacked files
///   installed.json              what is installed, whether it is on, and the permissions that were accepted
///   sources.json                where the list comes from (community by default)
///   data\&lt;id&gt;.json              what an extension stored itself
///   cache\                      lists, logos and downloads
/// </code>
/// Shared by the editor, dotcode extension and Setup's repair.
/// </summary>
public static class ExtensionStore
{
    public static string Root { get; } = Path.Combine(Edition.LocalData, "Extensions");
    public static string InstalledDirectory => Path.Combine(Root, "installed");
    public static string DataDirectory => Path.Combine(Root, "data");
    public static string CacheDirectory => Path.Combine(Root, "cache");
    public static string InstalledFile => Path.Combine(Root, "installed.json");
    public static string SourcesFile => Path.Combine(Root, "sources.json");

    public sealed record Installed(string Id, string Name, string Version, bool Enabled, string Source, string Sha256,
                                   string[] Permissions, DateTime InstalledAt)
    {
        [System.Text.Json.Serialization.JsonIgnore] public string Directory => Path.Combine(InstalledDirectory, Id, Version);
    }

    public sealed record Source(string Name, string Location)
    {
        public bool IsFolder => !Location.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The list of the LTS branch: the extensions of .code 18 in the versions checked for LTS, and the ones only LTS has.</summary>
    public static Source Community { get; } =
        new("community", $"https://raw.githubusercontent.com/sustawsenttechnologies/.code/{Edition.Branch}/extensions/index.json");

    private static readonly TimeSpan MaxAge = TimeSpan.FromHours(6);
    private static readonly object Gate = new();

    // ================================================================== installed

    public static List<Installed> Load()
    {
        lock (Gate)
        {
            try
            {
                if (File.Exists(InstalledFile))
                    return (JsonSerializer.Deserialize<List<Installed>>(File.ReadAllText(InstalledFile), ExtensionRules.Json) ?? [])
                        .Where(e => e is { Id: not null, Version: not null } && ExtensionRules.IdPattern().IsMatch(e.Id) && System.Version.TryParse(e.Version, out _)).ToList();
            }
            catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { }
            return [];
        }
    }

    public static Installed? Find(string id) => Load().FirstOrDefault(e => e.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    private static void Update(Action<List<Installed>> change)
    {
        lock (Gate)
        {
            var list = Load();
            change(list);
            Directory.CreateDirectory(Root);
            WriteFile(InstalledFile, JsonSerializer.Serialize(list.OrderBy(e => e.Id, StringComparer.Ordinal), ExtensionRules.Json));
        }
    }

    private static void WriteFile(string file, string text)
    {
        string temp = file + ".tmp";
        File.WriteAllText(temp, text);
        File.Move(temp, file, overwrite: true);
    }

    public static void SetEnabled(string id, bool enabled) => Update(list =>
    {
        int i = list.FindIndex(e => e.Id == id);
        if (i >= 0) list[i] = list[i] with { Enabled = enabled };
    });

    /// <summary>The user accepted these permissions of an installed extension.</summary>
    public static void Accept(string id, string[] permissions) => Update(list =>
    {
        int i = list.FindIndex(e => e.Id == id);
        if (i >= 0) list[i] = list[i] with { Permissions = permissions };
    });

    /// <summary>The manifest of an installed extension, or null when its files are gone or damaged.</summary>
    public static ExtensionManifest? ManifestOf(Installed e)
    {
        try
        {
            var m = JsonSerializer.Deserialize<ExtensionManifest>(File.ReadAllText(Path.Combine(e.Directory, ExtensionRules.ManifestName)), ExtensionRules.Json);
            return m is not null && m.Id == e.Id
                   && ExtensionRules.Validate(m, p => File.Exists(Path.Combine(e.Directory, p.Replace('/', Path.DirectorySeparatorChar)))).Count == 0 ? m : null;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>
    /// Unpacks a checked package and records it as on, with the permissions the user accepted. Other versions of the
    /// extension are removed; what it stored in data\ stays.
    /// </summary>
    public static Installed Install(ExtensionPackage package, string source)
    {
        var m = package.Manifest;
        if (!ExtensionRules.Supports(m.MinVersion))
            throw new InvalidDataException($"{m.Name} needs {Edition.Product} {m.MinVersion} or newer");
        var record = new Installed(m.Id, m.Name, m.Version, true, source, package.Sha256, m.Permissions ?? [], DateTime.UtcNow);
        string staging = record.Directory + ".installing";
        if (Directory.Exists(staging)) Directory.Delete(staging, true);
        Directory.CreateDirectory(staging);
        try
        {
            using (var stream = File.OpenRead(package.File))
            {
                // The file that was checked and accepted is the file that is unpacked.
                if (Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant() != package.Sha256)
                    throw new InvalidDataException("the package changed after it was checked");
                stream.Position = 0;
                using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
                long left = ExtensionRules.MaxUnpacked;
                foreach (var (path, entry) in ExtensionRules.CheckEntries(zip))
                {
                    byte[] bytes = ExtensionRules.Bytes(entry, left);
                    left -= bytes.Length;
                    string target = Path.Combine(staging, path.Replace('/', Path.DirectorySeparatorChar));
                    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                    File.WriteAllBytes(target, bytes);
                }
            }
            // A virus scanner can hold files that were just written for a moment: moving them is tried again.
            Retry(() => { if (Directory.Exists(record.Directory)) Directory.Delete(record.Directory, true); });
            Retry(() => Directory.Move(staging, record.Directory));
        }
        catch
        {
            TryDelete(staging);
            throw;
        }
        Update(list => { list.RemoveAll(e => e.Id == m.Id); list.Add(record); });
        foreach (string other in Directory.EnumerateDirectories(Path.Combine(InstalledDirectory, m.Id)).Where(d => !d.Equals(record.Directory, StringComparison.OrdinalIgnoreCase)))
            TryDelete(other);
        return record;
    }

    private static void Retry(Action work)
    {
        for (int i = 0; ; i++)
        {
            try { work(); return; }
            catch (Exception ex) when (i < 15 && (ex is IOException or UnauthorizedAccessException)) { Thread.Sleep(200); }
        }
    }

    /// <summary>Removes an extension with its files and what it stored.</summary>
    public static void Uninstall(string id)
    {
        if (!ExtensionRules.IdPattern().IsMatch(id)) return;
        Update(list => list.RemoveAll(e => e.Id == id));
        try { Retry(() => { if (Directory.Exists(Path.Combine(InstalledDirectory, id))) Directory.Delete(Path.Combine(InstalledDirectory, id), true); }); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }   // Setup's repair removes leftovers
        try { File.Delete(Path.Combine(DataDirectory, id + ".json")); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private static void TryDelete(string folder)
    {
        try { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    // ================================================================== sources

    public static List<Source> Sources()
    {
        try
        {
            if (File.Exists(SourcesFile) && JsonSerializer.Deserialize<List<Source>>(File.ReadAllText(SourcesFile), ExtensionRules.Json) is { Count: > 0 } list)
                return list.Where(s => s is { Name: not null, Location: not null }).ToList();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { }
        return [Community];
    }

    public static void SaveSources(List<Source> sources)
    {
        Directory.CreateDirectory(Root);
        WriteFile(SourcesFile, JsonSerializer.Serialize(sources, ExtensionRules.Json));
    }

    public static HttpClient CreateClient()
    {
        var http = new HttpClient(new SocketsHttpHandler { AutomaticDecompression = System.Net.DecompressionMethods.All, ConnectTimeout = TimeSpan.FromSeconds(20) })
        { Timeout = TimeSpan.FromMinutes(5) };
        http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("code18", BuildTools.ProductVersion));
        return http;
    }

    /// <summary>
    /// Every extension of every source that this .code 18 supports (the first source that has an id wins). A list is asked for again after six
    /// hours or with <paramref name="refresh"/>; one that cannot be reached falls back to its last copy and is named in Failed.
    /// </summary>
    public static async Task<(List<ExtensionEntry> Entries, List<string> Failed)> ListAsync(HttpClient http, bool refresh, CancellationToken ct)
    {
        var entries = new List<ExtensionEntry>();
        var failed = new List<string>();
        foreach (var source in Sources())
        {
            ExtensionIndex? index = null;
            try { index = await IndexAsync(http, source, refresh, ct).ConfigureAwait(false); }
            catch (Exception ex) when (ex is HttpRequestException or IOException or JsonException or UnauthorizedAccessException
                                           || (ex is TaskCanceledException && !ct.IsCancellationRequested))
            {
                failed.Add(source.Name);
                index = ReadCache(CacheFile(source));
            }
            foreach (var e in index?.Extensions ?? [])
            {
                if (!ExtensionRules.IdPattern().IsMatch(e.Id) || e.Latest is null || entries.Any(x => x.Id == e.Id)) continue;
                e.Source = source.Name;
                e.BaseLocation = source.IsFolder ? source.Location : source.Location[..(source.Location.LastIndexOf('/') + 1)];
                entries.Add(e);
            }
        }
        return (entries, failed);
    }

    private static string CacheFile(Source s) => Path.Combine(CacheDirectory, "lists", string.Concat(s.Name.Where(char.IsLetterOrDigit)).ToLowerInvariant() + ".json");

    private static ExtensionIndex? ReadCache(string file)
    {
        try { return File.Exists(file) ? ExtensionRules.ReadIndex(File.ReadAllText(file)) : null; }
        catch (Exception ex) when (ex is IOException or JsonException) { return null; }
    }

    private static async Task<ExtensionIndex?> IndexAsync(HttpClient http, Source source, bool refresh, CancellationToken ct)
    {
        if (source.IsFolder)
            return ExtensionRules.ReadIndex(await File.ReadAllTextAsync(Path.Combine(source.Location, "index.json"), ct).ConfigureAwait(false));
        string cache = CacheFile(source);
        if (!refresh && File.Exists(cache) && DateTime.UtcNow - File.GetLastWriteTimeUtc(cache) < MaxAge && ReadCache(cache) is { } kept) return kept;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        string text = System.Text.Encoding.UTF8.GetString(await DownloadAsync(http, source.Location, 5 * 1024 * 1024, null, timeout.Token).ConfigureAwait(false));
        var index = ExtensionRules.ReadIndex(text);
        Directory.CreateDirectory(Path.GetDirectoryName(cache)!);
        WriteFile(cache, text);
        return index;
    }

    /// <summary>A path of a list entry against the place of its list: an https address or a file of a folder source.</summary>
    private static string Resolve(ExtensionEntry e, string path)
    {
        if (path.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return path;
        string inside = ExtensionRules.Inside(path) ?? throw new InvalidDataException($"'{path}' is not a path in the list");
        return e.BaseLocation.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            ? new Uri(new Uri(e.BaseLocation), inside).ToString()
            : Path.Combine(e.BaseLocation, inside.Replace('/', Path.DirectorySeparatorChar));
    }

    private static async Task<byte[]> DownloadAsync(HttpClient http, string url, long max, Action<double>? progress, CancellationToken ct)
    {
        using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        if (response.RequestMessage?.RequestUri?.Scheme != "https") throw new HttpRequestException("the download left https");
        long? total = response.Content.Headers.ContentLength;
        using var ms = new MemoryStream();
        await using var s = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        var buffer = new byte[81920];
        int n;
        while ((n = await s.ReadAsync(buffer, ct).ConfigureAwait(false)) > 0)
        {
            ms.Write(buffer, 0, n);
            if (ms.Length > max) throw new HttpRequestException("the download is larger than allowed");
            if (total > 0) progress?.Invoke((double)ms.Length / total.Value);
        }
        return ms.ToArray();
    }

    /// <summary>The logo of a list entry (kept in cache\logos under its version), or null.</summary>
    public static async Task<byte[]?> LogoAsync(HttpClient http, ExtensionEntry e, CancellationToken ct)
    {
        if (e.Logo is null || e.Latest is not { } latest) return null;
        try
        {
            string from = Resolve(e, e.Logo);
            if (!from.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                return new FileInfo(from) is { Exists: true, Length: <= ExtensionRules.MaxLogo } ? await File.ReadAllBytesAsync(from, ct).ConfigureAwait(false) : null;
            string key = latest.Sha256.Length >= 12 ? latest.Sha256[..12] : latest.Version;
            string cache = Path.Combine(CacheDirectory, "logos", $"{e.Id}-{string.Concat(key.Where(char.IsLetterOrDigit))}.png");
            if (File.Exists(cache)) return await File.ReadAllBytesAsync(cache, ct).ConfigureAwait(false);
            byte[] bytes = await DownloadAsync(http, from, ExtensionRules.MaxLogo, null, ct).ConfigureAwait(false);
            Directory.CreateDirectory(Path.GetDirectoryName(cache)!);
            await File.WriteAllBytesAsync(cache, bytes, ct).ConfigureAwait(false);
            return bytes;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or InvalidDataException or UnauthorizedAccessException or TaskCanceledException) { return null; }
    }

    /// <summary>Downloads the newest release of a list entry and checks its SHA-256, id and version.</summary>
    public static async Task<ExtensionPackage> FetchAsync(HttpClient http, ExtensionEntry e, Action<double>? progress, CancellationToken ct)
    {
        var r = e.Latest ?? throw new InvalidDataException("the list has no version of it");
        string from = Resolve(e, r.Url);
        byte[] bytes = from.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            ? await DownloadAsync(http, from, ExtensionRules.MaxPackage, progress, ct).ConfigureAwait(false)
            : await File.ReadAllBytesAsync(from, ct).ConfigureAwait(false);
        string sha = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        if (!sha.Equals(r.Sha256, StringComparison.OrdinalIgnoreCase))
            throw new CryptographicException($"the SHA-256 of the download is {sha}, the list says {r.Sha256}");
        string file = Path.Combine(CacheDirectory, "downloads", $"{e.Id}-{sha[..12]}{ExtensionRules.PackageExtension}");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        await File.WriteAllBytesAsync(file, bytes, ct).ConfigureAwait(false);
        var package = ExtensionRules.Read(file);
        if (package.Manifest.Id != e.Id || package.Manifest.Version != r.Version)
            throw new InvalidDataException($"the package is {package.Manifest.Id} {package.Manifest.Version}, not {e.Id} {r.Version}");
        return package;
    }

    /// <summary>The newer release (or a new build of the same version in the same source) of an installed extension, or null.</summary>
    public static ExtensionRelease? UpdateFor(Installed i, ExtensionEntry? e)
    {
        if (e?.Latest is not { } r) return null;
        int c = ExtensionRules.Parse(r.Version).CompareTo(ExtensionRules.Parse(i.Version));
        return c > 0 || (c == 0 && e.Source == i.Source && !r.Sha256.Equals(i.Sha256, StringComparison.OrdinalIgnoreCase)) ? r : null;
    }

    // ================================================================== repair

    /// <summary>
    /// For Setup's repair: extensions whose files are gone or damaged, and leftovers (unfinished installs, folders no
    /// record names), which are removed when <paramref name="clean"/> is set. Returns the number of leftovers.
    /// </summary>
    public static (List<Installed> Broken, int Leftovers) Check(bool clean)
    {
        var installed = Load();
        var broken = installed.Where(e => ManifestOf(e) is null).ToList();
        int leftovers = 0;
        // A record file that cannot be read must not make every folder look like a leftover.
        bool readable = !File.Exists(InstalledFile) || installed.Count > 0 || ReadsAsList();
        if (readable && Directory.Exists(InstalledDirectory))
            foreach (string id in Directory.EnumerateDirectories(InstalledDirectory).ToList())
                foreach (string version in Directory.EnumerateDirectories(id).ToList())
                {
                    if (installed.Any(e => e.Directory.Equals(version, StringComparison.OrdinalIgnoreCase))) continue;
                    leftovers++;
                    if (clean) TryDelete(version);
                }
        if (clean && readable && Directory.Exists(InstalledDirectory))
            foreach (string id in Directory.EnumerateDirectories(InstalledDirectory).Where(d => !Directory.EnumerateFileSystemEntries(d).Any()).ToList()) TryDelete(id);
        return (broken, leftovers);
    }

    private static bool ReadsAsList()
    {
        try { return JsonSerializer.Deserialize<List<Installed>>(File.ReadAllText(InstalledFile), ExtensionRules.Json) is not null; }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { return false; }
    }

    /// <summary>
    /// Writes installed.json again from the installed folders when it cannot be read. The extensions come back switched
    /// off and without accepted permissions: turning one on asks for them again.
    /// </summary>
    public static bool RebuildRecords()
    {
        if (!Directory.Exists(InstalledDirectory) || (File.Exists(InstalledFile) && ReadsAsList())) return false;
        var list = new List<Installed>();
        foreach (string id in Directory.EnumerateDirectories(InstalledDirectory))
            foreach (string version in Directory.EnumerateDirectories(id))
            {
                var e = new Installed(Path.GetFileName(id), Path.GetFileName(id), Path.GetFileName(version), false, "", "", [], DateTime.UtcNow);
                if (ManifestOf(e) is { } m) list.Add(e with { Name = m.Name });
            }
        if (list.Count == 0 && !File.Exists(InstalledFile)) return false;
        WriteFile(InstalledFile, JsonSerializer.Serialize(list, ExtensionRules.Json));
        return true;
    }
}
