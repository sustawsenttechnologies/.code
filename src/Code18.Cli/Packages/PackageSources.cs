using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Code18.Toolchains;

namespace Code18.Cli.Packages;

/// <summary>A place packages come from: a web address of an index.json, or a folder (index.json or manifests).</summary>
internal sealed record PackageSource(string Name, string Location);

/// <summary>The sources (sources.json), their package lists and the cache of those lists.</summary>
internal static class PackageSources
{
    /// <summary>Community packages: manifests in the .code repository, sent in by anyone as pull requests.</summary>
    public static readonly PackageSource Community =
        new("community", "https://raw.githubusercontent.com/sustawsenttechnologies/.code/main/packages/index.json");

    /// <summary>A package list older than this is fetched again.</summary>
    private static readonly TimeSpan MaxAge = TimeSpan.FromHours(6);

    public static List<PackageSource> Load()
    {
        try
        {
            if (File.Exists(PackageStore.SourcesFile))
                return JsonSerializer.Deserialize<List<PackageSource>>(File.ReadAllText(PackageStore.SourcesFile), PackageRules.Json) ?? [Community];
        }
        catch (Exception ex) when (ex is IOException or JsonException) { }
        return [Community];
    }

    public static void Save(List<PackageSource> sources)
    {
        Directory.CreateDirectory(PackageStore.Root);
        File.WriteAllText(PackageStore.SourcesFile, JsonSerializer.Serialize(sources, PackageRules.Json));
    }

    public static PackageSource Get(string name) =>
        Load().FirstOrDefault(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
        ?? throw new UsageException($"no source named '{name}'. dotcode package source list shows them.");

    public static HttpClient CreateClient()
    {
        var http = new HttpClient(new SocketsHttpHandler
        {
            AutomaticDecompression = DecompressionMethods.All,
            ConnectTimeout = TimeSpan.FromSeconds(20),
        })
        { Timeout = Timeout.InfiniteTimeSpan };
        http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("dotcode", BuildTools.ProductVersion));
        return http;
    }

    private static string CacheFile(PackageSource s) => Path.Combine(PackageStore.CacheDirectory, "sources", s.Name.ToLowerInvariant() + ".json");

    private static bool IsFolder(PackageSource s) => !s.Location.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                                                    && !s.Location.StartsWith("https://", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Every package of every source (or of <paramref name="only"/>). Lists are fetched when older than six hours or
    /// with <paramref name="refresh"/>; a source that cannot be reached falls back to its last list, with a warning.
    /// </summary>
    public static List<PackageManifest> All(bool refresh = false, string? only = null, bool quiet = false)
    {
        var sources = only is null ? Load() : [Get(only)];
        var packages = new List<PackageManifest>();
        foreach (var source in sources)
        {
            var index = Index(source, refresh, quiet);
            if (index is null) continue;
            foreach (var p in index.Packages)
            {
                p.Source = source.Name;
                p.BaseLocation ??= IsFolder(source) ? source.Location : source.Location[..(source.Location.LastIndexOf('/') + 1)];
                p.Versions = [.. p.Versions.OrderByDescending(v => v.Version, VersionComparer.Instance)];
                packages.Add(p);
            }
        }
        return packages;
    }

    public static PackageIndex? Index(PackageSource source, bool refresh, bool quiet = false)
    {
        if (IsFolder(source)) return ReadFolder(source.Location);
        string cache = CacheFile(source);
        bool fresh = File.Exists(cache) && DateTime.UtcNow - File.GetLastWriteTimeUtc(cache) < MaxAge;
        if (!refresh && fresh) return ReadCache(cache);
        // A source that could not be reached is not asked again for half an hour (unless asked to refresh).
        string failed = cache + ".failed";
        if (!refresh && File.Exists(failed) && DateTime.UtcNow - File.GetLastWriteTimeUtc(failed) < TimeSpan.FromMinutes(30))
            return File.Exists(cache) ? ReadCache(cache) : null;
        using var spinner = quiet ? null : new Spinner($"Updating the package list of '{source.Name}'");
        try
        {
            using var http = CreateClient();
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            using var response = http.GetAsync(source.Location, cts.Token).GetAwaiter().GetResult();
            if (response.StatusCode == HttpStatusCode.NotFound)
                throw new HttpRequestException($"the list was not found at {source.Location} (404)");
            response.EnsureSuccessStatusCode();
            string text = response.Content.ReadAsStringAsync(cts.Token).GetAwaiter().GetResult();
            var index = JsonSerializer.Deserialize<PackageIndex>(text, PackageRules.Json) ?? new PackageIndex();
            Directory.CreateDirectory(Path.GetDirectoryName(cache)!);
            File.WriteAllText(cache, text);
            if (File.Exists(failed)) File.Delete(failed);
            spinner?.Done($"Package list of '{source.Name}': {index.Packages.Count} package(s)");
            return index;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or IOException)
        {
            string reason = ex is TaskCanceledException ? "no answer in 30 seconds" : ex.Message;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(cache)!);
                File.WriteAllText(failed, reason);
            }
            catch (IOException) { }
            if (File.Exists(cache))
            {
                spinner?.Done($"'{source.Name}' cannot be reached ({reason}); using the list from {File.GetLastWriteTime(cache):yyyy-MM-dd HH:mm}", ok: false);
                return ReadCache(cache);
            }
            spinner?.Done($"'{source.Name}' cannot be reached: {reason}", ok: false);
            return null;
        }
    }

    private static PackageIndex? ReadCache(string file)
    {
        try { return JsonSerializer.Deserialize<PackageIndex>(File.ReadAllText(file), PackageRules.Json); }
        catch (Exception ex) when (ex is IOException or JsonException) { return null; }
    }

    /// <summary>A folder source: its index.json, or every manifest in it (manifests\**\*.json or *.json).</summary>
    public static PackageIndex ReadFolder(string folder)
    {
        if (!Directory.Exists(folder)) throw new UsageException($"the source folder {folder} does not exist.");
        string index = Path.Combine(folder, "index.json");
        if (File.Exists(index))
            return JsonSerializer.Deserialize<PackageIndex>(File.ReadAllText(index), PackageRules.Json) ?? new PackageIndex();
        return new PackageIndex { Packages = ReadManifests(folder).Select(m => m.Manifest).ToList() };
    }

    /// <summary>Every package manifest under a folder, with its file.</summary>
    public static List<(string File, PackageManifest Manifest)> ReadManifests(string folder)
    {
        var list = new List<(string, PackageManifest)>();
        foreach (string file in Directory.EnumerateFiles(folder, "*.json", SearchOption.AllDirectories).Order(StringComparer.OrdinalIgnoreCase))
        {
            if (Path.GetFileName(file).Equals("index.json", StringComparison.OrdinalIgnoreCase)) continue;
            try
            {
                var m = JsonSerializer.Deserialize<PackageManifest>(File.ReadAllText(file), PackageRules.Json);
                if (m is not null && m.Id.Length > 0) list.Add((file, m));
            }
            catch (JsonException ex)
            {
                Out.Line($"  {Path.GetFileName(file)} is not a package manifest: {ex.Message}", ConsoleColor.Yellow);
            }
        }
        return list;
    }

    /// <summary>Where a release is downloaded from: its url, against the location of its source when it is relative.</summary>
    public static string Resolve(PackageManifest m, PackageRelease r)
    {
        if (Uri.TryCreate(r.Url, UriKind.Absolute, out var abs)) return abs.IsFile ? abs.LocalPath : abs.ToString();
        string baseLocation = m.BaseLocation ?? "";
        if (baseLocation.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return new Uri(new Uri(baseLocation), r.Url).ToString();
        return Path.GetFullPath(Path.Combine(baseLocation, r.Url.Replace('/', Path.DirectorySeparatorChar)));
    }
}
