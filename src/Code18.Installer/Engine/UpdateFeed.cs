using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using Code18.Branding;
using Code18.Toolchains;

namespace Code18.Installer.Engine;

/// <summary>A newer .code 18 Setup published as a GitHub release.</summary>
public sealed record UpdateRelease(Version Version, string Url, long Size, string? Sha256, string Notes, DateTimeOffset? Published);

/// <summary>
/// Updates come from the latest GitHub release of the repository set in Directory.Build.props (UpdateRepository):
/// its tag is the version (v18.0.1) and Code18Setup.exe is attached to it.
/// </summary>
public static class UpdateFeed
{
    public const string AssetName = "Code18Setup.exe";

    public static string Repository =>
        typeof(UpdateFeed).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == "UpdateRepository")?.Value ?? "";

    public static Version Parse(string? text) =>
        Version.TryParse((text ?? "").Trim().TrimStart('v', 'V').Split('-', '+')[0], out var v) ? v : new Version(0, 0);

    /// <summary>The latest release when it is newer than <paramref name="installed"/>, else null.</summary>
    public static async Task<UpdateRelease?> FindNewerAsync(HttpClient http, string installed, CancellationToken ct) =>
        await GetAsync(http, "latest", Parse(installed), ct);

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
        string notes = "";
        try
        {
            string changelog = await http.GetStringAsync($"https://raw.githubusercontent.com/{Repository}/{tag}/CHANGELOG.md", ct);
            notes = System.Text.RegularExpressions.Regex.Match(changelog.Replace("\r", ""),
                $@"(?ms)^## {System.Text.RegularExpressions.Regex.Escape(version.ToString(3))}\b[^\n]*\n(.*?)(?=^## |\z)").Groups[1].Value.Trim();
        }
        catch (HttpRequestException) { }
        return new UpdateRelease(version, url, asset.Content.Headers.ContentLength ?? 0, null, CleanNotes(notes), null);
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
        foreach (var asset in root.GetProperty("assets").EnumerateArray())
        {
            if (!string.Equals(asset.GetProperty("name").GetString(), AssetName, StringComparison.OrdinalIgnoreCase)) continue;
            string? digest = asset.TryGetProperty("digest", out var d) && d.GetString() is { } s && s.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) ? s[7..] : null;
            string notes = root.TryGetProperty("body", out var b) && b.ValueKind == JsonValueKind.String ? b.GetString()! : "";
            DateTimeOffset? published = root.TryGetProperty("published_at", out var p) && p.ValueKind == JsonValueKind.String && DateTimeOffset.TryParse(p.GetString(), out var dt) ? dt : null;
            return new UpdateRelease(version, asset.GetProperty("browser_download_url").GetString()!, asset.GetProperty("size").GetInt64(), digest, CleanNotes(notes), published);
        }
        throw new InstallerException(Loc.T("setup.upd.noAsset", version.ToString(3)));
    }

    /// <summary>Downloads the new Setup to %TEMP%\code18-update and checks its size and SHA-256.</summary>
    public static async Task<string> DownloadAsync(HttpClient http, UpdateRelease release, Action<long, long> progress, CancellationToken ct)
    {
        string dir = Path.Combine(Path.GetTempPath(), "code18-update");
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, $"Code18Setup-{release.Version.ToString(3)}.exe");
        using (var response = await http.GetAsync(release.Url, HttpCompletionOption.ResponseHeadersRead, ct))
        {
            response.EnsureSuccessStatusCode();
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
        bool ok = release.Size <= 0 || new FileInfo(path).Length == release.Size;
        if (ok && release.Sha256 is { } expected)
        {
            using var f = File.OpenRead(path);
            ok = Convert.ToHexString(SHA256.HashData(f)).Equals(expected, StringComparison.OrdinalIgnoreCase);
        }
        if (!ok)
        {
            File.Delete(path);
            throw new InstallerException(Loc.T("setup.upd.corrupt"));
        }
        return path;
    }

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
