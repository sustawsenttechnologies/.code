using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using Code18.Branding;
using Code18.Toolchains;

namespace Code18.Installer.Engine;

/// <summary>A newer .code 18 Setup published as a GitHub release; <paramref name="PreRelease"/> for releases marked as pre-release.</summary>
public sealed record UpdateRelease(Version Version, string Url, long Size, string? Sha256, string Notes, DateTimeOffset? Published, bool PreRelease = false);

/// <summary>
/// A downloaded Setup that has been checked. The file stays open until this is disposed, so between the check and its
/// start no other program can put another one in its place.
/// </summary>
public sealed class DownloadedSetup : IDisposable
{
    private FileStream? _file;

    /// <summary>Opens the file for reading only by others and checks its size and SHA-256.</summary>
    public bool Hold(string path, UpdateRelease release)
    {
        Dispose();
        var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if ((release.Size <= 0 || file.Length == release.Size) && release.Sha256 is { } expected
            && Convert.ToHexString(SHA256.HashData(file)).Equals(expected, StringComparison.OrdinalIgnoreCase))
        {
            _file = file;
            return true;
        }
        file.Dispose();
        return false;
    }

    public void Dispose()
    {
        _file?.Dispose();
        _file = null;
    }
}

/// <summary>What can be installed over the current version: the newest regular release and a newer pre-release, each when there is one.</summary>
public sealed record UpdateOffer(UpdateRelease? Stable, UpdateRelease? PreRelease)
{
    /// <summary>The newest of the two.</summary>
    public UpdateRelease? Newest => PreRelease is { } p && (Stable is null || p.Version > Stable.Version) ? p : Stable;
}

/// <summary>
/// Updates come from the GitHub releases of the repository set in Directory.Build.props (UpdateRepository): the tag is
/// the version (v18.0.1) and Code18Setup.exe is attached. Releases marked as pre-release on GitHub (the experimental
/// versions of the changelog) are offered too, as such, when they are newer than the latest regular release.
/// </summary>
public static class UpdateFeed
{
    public const string AssetName = "Code18Setup.exe";

    public static string Repository =>
        typeof(UpdateFeed).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == "UpdateRepository")?.Value ?? "";

    public static Version Parse(string? text) =>
        Version.TryParse((text ?? "").Trim().TrimStart('v', 'V').Split('-', '+')[0], out var v) ? v : new Version(0, 0);

    /// <summary>The latest regular release when it is newer than <paramref name="installed"/>, else null.</summary>
    public static async Task<UpdateRelease?> FindNewerAsync(HttpClient http, string installed, CancellationToken ct) =>
        await GetAsync(http, "latest", Parse(installed), ct);

    /// <summary>
    /// The newest regular release and the newest pre-release that are newer than <paramref name="installed"/>. A pre-release
    /// is only offered when it is newer than the regular release too.
    /// </summary>
    public static async Task<UpdateOffer> FindUpdatesAsync(HttpClient http, string installed, CancellationToken ct)
    {
        var current = Parse(installed);
        try
        {
            return await FindUpdatesFromApiAsync(http, current, ct);
        }
        catch (HttpRequestException ex) when (ex.StatusCode is System.Net.HttpStatusCode.Forbidden or System.Net.HttpStatusCode.TooManyRequests)
        {
            // Without the API: the regular release from releases/latest, pre-releases from the release feed.
            var stable = await GetFromWebAsync(http, "latest", current, ct);
            var floor = stable?.Version ?? current;
            Version? newest = null;
            try
            {
                string atom = await http.GetStringAsync($"https://github.com/{Repository}/releases.atom", ct);
                newest = System.Text.RegularExpressions.Regex.Matches(atom, @"/releases/tag/v(\d+\.\d+\.\d+)")
                    .Select(m => Parse(m.Groups[1].Value)).DefaultIfEmpty(new Version(0, 0)).Max();
            }
            catch (HttpRequestException) { }
            UpdateRelease? pre = null;
            if (newest is not null && newest > floor && await GetFromWebAsync(http, "tags/v" + newest.ToString(3), null, ct) is { } found)
                pre = found with { PreRelease = true };
            return new UpdateOffer(stable, pre);
        }
    }

    private static async Task<UpdateOffer> FindUpdatesFromApiAsync(HttpClient http, Version current, CancellationToken ct)
    {
        if (Repository.Length == 0) throw new InstallerException(Loc.T("setup.upd.notConfigured"));
        using var request = new HttpRequestMessage(HttpMethod.Get, $"https://api.github.com/repos/{Repository}/releases?per_page=30");
        request.Headers.Accept.ParseAdd("application/vnd.github+json");
        using var response = await http.SendAsync(request, ct);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return new UpdateOffer(null, null);
        response.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        UpdateRelease? stable = null, pre = null;
        foreach (var release in doc.RootElement.EnumerateArray())
        {
            if (release.TryGetProperty("draft", out var draft) && draft.ValueKind == JsonValueKind.True) continue;
            var version = Parse(release.GetProperty("tag_name").GetString());
            if (version <= current) continue;
            bool isPre = release.TryGetProperty("prerelease", out var p) && p.ValueKind == JsonValueKind.True;
            if (isPre ? pre is not null && pre.Version >= version : stable is not null && stable.Version >= version) continue;
            if (FromJson(release, version) is not { } found) continue;   // a release without Code18Setup.exe
            if (isPre) pre = found with { PreRelease = true };
            else stable = found;
        }
        if (pre is not null && stable is not null && pre.Version <= stable.Version) pre = null;
        return new UpdateOffer(stable, pre);
    }

    private static UpdateRelease? FromJson(JsonElement root, Version version)
    {
        foreach (var asset in root.GetProperty("assets").EnumerateArray())
        {
            if (!string.Equals(asset.GetProperty("name").GetString(), AssetName, StringComparison.OrdinalIgnoreCase)) continue;
            string? digest = asset.TryGetProperty("digest", out var d) && d.GetString() is { } s && s.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) ? s[7..] : null;
            string notes = root.TryGetProperty("body", out var b) && b.ValueKind == JsonValueKind.String ? b.GetString()! : "";
            DateTimeOffset? published = root.TryGetProperty("published_at", out var p) && p.ValueKind == JsonValueKind.String && DateTimeOffset.TryParse(p.GetString(), out var dt) ? dt : null;
            return new UpdateRelease(version, asset.GetProperty("browser_download_url").GetString()!, asset.GetProperty("size").GetInt64(), digest, CleanNotes(notes), published);
        }
        return null;
    }

    /// <summary>The release of exactly this version (used to repair an installation), or null when there is none.</summary>
    public static Task<UpdateRelease?> FindVersionAsync(HttpClient http, string version, CancellationToken ct) =>
        GetAsync(http, "tags/v" + Parse(version).ToString(3), null, ct);

    /// <summary>
    /// The GitHub API answers 403 when too many requests came from one address (60 an hour without signing in).
    /// The release pages and downloads have no such limit, so the release is then read from them instead.
    /// </summary>
    private static async Task<UpdateRelease?> GetAsync(HttpClient http, string which, Version? newerThan, CancellationToken ct)
    {
        try
        {
            return await GetFromApiAsync(http, which, newerThan, ct);
        }
        catch (HttpRequestException ex) when (ex.StatusCode is System.Net.HttpStatusCode.Forbidden or System.Net.HttpStatusCode.TooManyRequests)
        {
            return await GetFromWebAsync(http, which, newerThan, ct);
        }
    }

    private static async Task<UpdateRelease?> GetFromWebAsync(HttpClient http, string which, Version? newerThan, CancellationToken ct)
    {
        Version version;
        if (which == "latest")
        {
            // github.com/<repo>/releases/latest redirects to .../releases/tag/v<version>.
            using var page = await http.GetAsync($"https://github.com/{Repository}/releases/latest", HttpCompletionOption.ResponseHeadersRead, ct);
            if (page.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
            page.EnsureSuccessStatusCode();
            version = Parse(page.RequestMessage?.RequestUri?.Segments.LastOrDefault());
            if (version.Major == 0) return null;
        }
        else version = Parse(which["tags/".Length..]);
        if (newerThan is not null && version <= newerThan) return null;

        string tag = "v" + version.ToString(3);
        string url = $"https://github.com/{Repository}/releases/download/{tag}/{AssetName}";
        using var head = new HttpRequestMessage(HttpMethod.Head, url);
        using var asset = await http.SendAsync(head, ct);
        if (asset.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
        asset.EnsureSuccessStatusCode();
        // The checksum file of the release: the download is checked on this way too.
        string? sha = null;
        using (var sums = await http.GetAsync(url + ".sha256", ct))
            if (sums.IsSuccessStatusCode && System.Text.RegularExpressions.Regex.Match(await sums.Content.ReadAsStringAsync(ct), "[0-9A-Fa-f]{64}") is { Success: true } hash) sha = hash.Value;
        string notes = "";
        try
        {
            string changelog = await http.GetStringAsync($"https://raw.githubusercontent.com/{Repository}/{tag}/CHANGELOG.md", ct);
            notes = System.Text.RegularExpressions.Regex.Match(changelog.Replace("\r", ""),
                $@"(?ms)^## {System.Text.RegularExpressions.Regex.Escape(version.ToString(3))}\b[^\n]*\n(.*?)(?=^## |\z)").Groups[1].Value.Trim();
        }
        catch (HttpRequestException) { }
        return new UpdateRelease(version, url, asset.Content.Headers.ContentLength ?? 0, sha, CleanNotes(notes), null);
    }

    private static async Task<UpdateRelease?> GetFromApiAsync(HttpClient http, string which, Version? newerThan, CancellationToken ct)
    {
        if (Repository.Length == 0) throw new InstallerException(Loc.T("setup.upd.notConfigured"));
        using var request = new HttpRequestMessage(HttpMethod.Get, $"https://api.github.com/repos/{Repository}/releases/{which}");
        request.Headers.Accept.ParseAdd("application/vnd.github+json");
        using var response = await http.SendAsync(request, ct);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null;   // nothing published yet
        response.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        var root = doc.RootElement;
        var version = Parse(root.GetProperty("tag_name").GetString());
        if (newerThan is not null && version <= newerThan) return null;
        bool isPre = root.TryGetProperty("prerelease", out var pre) && pre.ValueKind == JsonValueKind.True;
        return FromJson(root, version) is { } found ? found with { PreRelease = isPre }
            : throw new InstallerException(Loc.T("setup.upd.noAsset", version.ToString(3)));
    }

    /// <summary>
    /// Downloads the new Setup to a new folder in %TEMP%\code18-update and checks its size and SHA-256. A release without a
    /// checksum is not installed. <paramref name="hold"/> keeps the checked file as it is.
    /// </summary>
    public static async Task<string> DownloadAsync(HttpClient http, UpdateRelease release, DownloadedSetup hold, Action<long, long> progress, CancellationToken ct)
    {
        if (release.Sha256 is not { Length: 64 }) throw new InstallerException(Loc.T("setup.upd.corrupt"));
        string dir = Path.Combine(Path.GetTempPath(), "code18-update", Path.GetRandomFileName());
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, $"Code18Setup-{release.Version.ToString(3)}.exe");
        using (var response = await http.GetAsync(release.Url, HttpCompletionOption.ResponseHeadersRead, ct))
        {
            response.EnsureSuccessStatusCode();
            if (!FromGitHub(response.RequestMessage?.RequestUri)) throw new InstallerException(Loc.T("setup.upd.corrupt"));
            long total = response.Content.Headers.ContentLength ?? release.Size;
            using var src = await response.Content.ReadAsStreamAsync(ct);
            using var dst = File.Create(path);
            var buffer = new byte[1 << 16];
            long done = 0;
            int n;
            while ((n = await src.ReadAsync(buffer, ct)) > 0)
            {
                await dst.WriteAsync(buffer.AsMemory(0, n), ct);
                done += n;
                progress(done, Math.Max(total, 1));
            }
        }
        if (!hold.Hold(path, release))
        {
            File.Delete(path);
            throw new InstallerException(Loc.T("setup.upd.corrupt"));
        }
        return path;
    }

    /// <summary>Releases are downloaded from GitHub and the servers it keeps its files on, over https only.</summary>
    private static bool FromGitHub(Uri? address) => address is { Scheme: "https" } && (address.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase)
        || address.Host.EndsWith(".githubusercontent.com", StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// The changelog part of a release body as plain text: the text before the first "---" line, without Markdown marks.
    /// </summary>
    public static string CleanNotes(string markdown)
    {
        var lines = new List<string>();
        foreach (string raw in markdown.Replace("\r", "").Split('\n'))
        {
            string line = raw.TrimEnd();
            if (line.Trim() == "---") break;
            line = System.Text.RegularExpressions.Regex.Replace(line, @"\[([^\]]+)\]\([^)]+\)", "$1");
            line = line.Replace("**", "").Replace("`", "");
            string trimmed = line.TrimStart();
            if (trimmed.StartsWith('#')) line = trimmed.TrimStart('#').Trim();
            else if (trimmed.StartsWith("- ") || trimmed.StartsWith("* ")) line = new string(' ', line.Length - trimmed.Length) + "•  " + trimmed[2..];
            lines.Add(line);
        }
        return string.Join(Environment.NewLine, lines).Trim();
    }

    public static HttpClient CreateClient() => ResolveContext.CreateClient();
}
