using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using Code18.Branding;
using Code18.Toolchains;

namespace Code18.Installer.Engine;

/// <summary>A .code 18 LTS Setup published as a GitHub release.</summary>
public sealed record UpdateRelease(Version Version, string Url, long Size, string? Sha256, string Notes, DateTimeOffset? Published);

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

/// <summary>
/// What can be installed over the current version. <paramref name="Update"/> has the security updates and minor fixes of
/// the installed version of LTS (18.1.23.2 for 18.1.23.1). <paramref name="NewVersion"/> is a newer version of LTS
/// (18.2.10), which is optional: the installed one keeps its own updates until its support ends.
/// </summary>
public sealed record UpdateOffer(UpdateRelease? Update, UpdateRelease? NewVersion, IReadOnlyDictionary<Version, DateTime> SupportDates);

/// <summary>
/// Updates of .code 18 LTS (Long-Term Support) come only from its own releases in the GitHub repository set in
/// Directory.Build.props (UpdateRepository): the tag is lts-&lt;version&gt; (lts-18.1.23, lts-18.1.23.1) and
/// Code18LTSSetup.exe is attached. The releases of the regular .code 18 (v&lt;version&gt;) and "latest" are never read.
/// Every version of LTS (the first three numbers) is updated on its own; a newer one never arrives as an update.
/// </summary>
public static class UpdateFeed
{
    public const string AssetName = Edition.SetupFile;

    public static string Repository =>
        typeof(UpdateFeed).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == "UpdateRepository")?.Value ?? "";

    /// <summary>Where updates come from, as Setup shows it.</summary>
    public static string Source => $"{Repository}, {Edition.ShortName}";

    public static Version Parse(string? text) => Edition.Parse(text);

    /// <summary>The newest update of the installed version of LTS, else null. A newer version of LTS is not one.</summary>
    public static async Task<UpdateRelease?> FindUpdateAsync(HttpClient http, string installed, CancellationToken ct)
    {
        if (Repository.Length == 0) throw new InstallerException(Loc.T("setup.upd.notConfigured"));
        return await NewestAsync(http, UpdatesOf(Parse(installed), await VersionsAsync(http, ct)), ct);
    }

    /// <summary>The newest update of the installed version of LTS, and the newest version of LTS after it.</summary>
    public static async Task<UpdateOffer> FindUpdatesAsync(HttpClient http, string installed, CancellationToken ct)
    {
        if (Repository.Length == 0) throw new InstallerException(Loc.T("setup.upd.notConfigured"));
        var current = Parse(installed);
        var versions = await VersionsAsync(http, ct);
        var update = await NewestAsync(http, UpdatesOf(current, versions), ct);
        var next = await NewestAsync(http, versions.Where(v => Edition.LineOf(v) > Edition.LineOf(current)), ct);
        // What is new in LTS 18.2.10 is told by its first release, not by its latest update (18.2.10.3).
        if (next is not null && next.Version != Edition.LineOf(next.Version) && await GetAsync(http, Edition.LineOf(next.Version), ct) is { Notes.Length: > 0 } first)
            next = next with { Notes = first.Notes };
        return new(update, next, await SupportDatesAsync(http, ct));
    }

    private static IEnumerable<Version> UpdatesOf(Version current, IEnumerable<Version> versions) =>
        versions.Where(v => v > current && Edition.LineOf(v) == Edition.LineOf(current));

    private static async Task<UpdateRelease?> NewestAsync(HttpClient http, IEnumerable<Version> versions, CancellationToken ct)
    {
        foreach (var version in versions.Distinct().OrderDescending())
            if (await GetAsync(http, version, ct) is { } release) return release;
        return null;
    }

    /// <summary>
    /// The support dates of every version of LTS as they are now: a date can be moved after a version was released, and
    /// this Setup does not know the versions that came after it. Without them, the dates this Setup was built with are used.
    /// </summary>
    private static async Task<IReadOnlyDictionary<Version, DateTime>> SupportDatesAsync(HttpClient http, CancellationToken ct)
    {
        try
        {
            return Edition.ReadSupport(await http.GetStringAsync($"https://raw.githubusercontent.com/{Repository}/{Edition.Branch}/lts-support.json", ct));
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException || ex is TaskCanceledException && !ct.IsCancellationRequested)
        {
            return Edition.SupportDates;
        }
    }

    /// <summary>
    /// Every published LTS version, from the tags of the repository that start with lts-. The list of releases is not
    /// used: the many regular releases would push the LTS ones off its first page. Without the API (its limit of requests is
    /// used up) the versions come from the changelog of the LTS branch; one that has no release yet is skipped later.
    /// </summary>
    private static async Task<List<Version>> VersionsAsync(HttpClient http, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"https://api.github.com/repos/{Repository}/git/matching-refs/tags/{Edition.TagPrefix}");
            request.Headers.Accept.ParseAdd("application/vnd.github+json");
            using var response = await http.SendAsync(request, ct);
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return [];
            response.EnsureSuccessStatusCode();
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            return doc.RootElement.EnumerateArray().Select(r => Parse(r.GetProperty("ref").GetString()?.Split('/')[^1])).Where(v => v.Major > 0).ToList();
        }
        catch (HttpRequestException ex) when (LimitReached(ex))
        {
            using var response = await http.GetAsync($"https://raw.githubusercontent.com/{Repository}/{Edition.Branch}/CHANGELOG.md", ct);
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return [];
            response.EnsureSuccessStatusCode();
            string changelog = await response.Content.ReadAsStringAsync(ct);
            return System.Text.RegularExpressions.Regex.Matches(changelog, $@"(?m)^## (\d+\.\d+\.\d+(?:\.\d+)?) {Edition.ShortName}\b")
                .Select(m => Parse(m.Groups[1].Value)).Where(v => v.Major > 0).ToList();
        }
    }

    private static bool LimitReached(HttpRequestException ex) =>
        ex.StatusCode is System.Net.HttpStatusCode.Forbidden or System.Net.HttpStatusCode.TooManyRequests;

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

    /// <summary>The LTS release of exactly this version (used to repair an installation), or null when there is none.</summary>
    public static Task<UpdateRelease?> FindVersionAsync(HttpClient http, string version, CancellationToken ct) => GetAsync(http, Parse(version), ct);

    /// <summary>
    /// The GitHub API answers 403 when too many requests came from one address (60 an hour without signing in).
    /// The release pages and downloads have no such limit, so the release is then read from them instead.
    /// </summary>
    private static async Task<UpdateRelease?> GetAsync(HttpClient http, Version version, CancellationToken ct)
    {
        if (Repository.Length == 0) throw new InstallerException(Loc.T("setup.upd.notConfigured"));
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"https://api.github.com/repos/{Repository}/releases/tags/{Edition.Tag(version)}");
            request.Headers.Accept.ParseAdd("application/vnd.github+json");
            using var response = await http.SendAsync(request, ct);
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null;   // a tag without a release
            response.EnsureSuccessStatusCode();
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            return FromJson(doc.RootElement, version);
        }
        catch (HttpRequestException ex) when (LimitReached(ex))
        {
            return await GetFromWebAsync(http, version, ct);
        }
    }

    private static async Task<UpdateRelease?> GetFromWebAsync(HttpClient http, Version version, CancellationToken ct)
    {
        string tag = Edition.Tag(version), text = Edition.Text(version);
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
                $@"(?ms)^## {System.Text.RegularExpressions.Regex.Escape(text)} {Edition.ShortName}\b[^\n]*\n(.*?)(?=^## |\z)").Groups[1].Value.Trim();
        }
        catch (HttpRequestException) { }
        return new UpdateRelease(version, url, asset.Content.Headers.ContentLength ?? 0, sha, CleanNotes(notes), null);
    }

    /// <summary>
    /// Downloads the new Setup to a new folder in %TEMP%\code18-lts-update and checks its size and SHA-256. A release
    /// without a checksum is not installed. <paramref name="hold"/> keeps the checked file as it is.
    /// </summary>
    public static async Task<string> DownloadAsync(HttpClient http, UpdateRelease release, DownloadedSetup hold, Action<long, long> progress, CancellationToken ct)
    {
        if (release.Sha256 is not { Length: 64 }) throw new InstallerException(Loc.T("setup.upd.corrupt"));
        string dir = Path.Combine(Path.GetTempPath(), Edition.Id + "-update", Path.GetRandomFileName());
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, $"Code18LTSSetup-{Edition.Text(release.Version)}.exe");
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
