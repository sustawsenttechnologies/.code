using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Code18.Toolchains;

/// <summary>HTTP helpers shared by the resolvers. Every request goes to the vendor's official endpoint over HTTPS.</summary>
public sealed partial class ResolveContext(HttpClient http, CancellationToken cancellation)
{
    public HttpClient Http { get; } = http;
    public CancellationToken Cancellation { get; } = cancellation;

    public static HttpClient CreateClient()
    {
        var handler = new SocketsHttpHandler
        {
            AutomaticDecompression = System.Net.DecompressionMethods.All,
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            ConnectTimeout = TimeSpan.FromSeconds(20),
        };
        var http = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("code18-setup", "18.1"));
        return http;
    }

    public async Task<JsonDocument> JsonAsync(string url, bool github = false)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        if (github)
        {
            req.Headers.Accept.ParseAdd("application/vnd.github+json");
            req.Headers.Add("X-GitHub-Api-Version", "2022-11-28");
        }
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(Cancellation);
        cts.CancelAfter(TimeSpan.FromSeconds(45));
        using var res = await Http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, cts.Token).ConfigureAwait(false);
        if (github && res.StatusCode is System.Net.HttpStatusCode.Forbidden or System.Net.HttpStatusCode.TooManyRequests)
            throw new GitHubLimitException();
        res.EnsureSuccessStatusCode();
        await using var s = await res.Content.ReadAsStreamAsync(cts.Token).ConfigureAwait(false);
        return await JsonDocument.ParseAsync(s, default, cts.Token).ConfigureAwait(false);
    }

    public async Task<string> TextAsync(string url)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(Cancellation);
        cts.CancelAfter(TimeSpan.FromSeconds(45));
        return await Http.GetStringAsync(url, cts.Token).ConfigureAwait(false);
    }

    /// <summary>First 64-hex-digit token of a checksum file ("hash  name", "hash *name" or PowerShell format).</summary>
    public async Task<string?> Sha256FromFileAsync(string url, string? fileName = null)
    {
        string text;
        try { text = await TextAsync(url).ConfigureAwait(false); }
        catch (HttpRequestException) { return null; }
        // Multi-file lists (SHASUMS256.txt): take the line that names our file; single-file checksums: the only hash.
        // PowerShell's Format-List output puts the hash and the path on separate lines, so fall back to the whole text.
        string? line = fileName is null ? null
            : text.Split('\n').FirstOrDefault(l => l.Contains(fileName, StringComparison.OrdinalIgnoreCase) && Sha256Regex().IsMatch(l));
        var m = Sha256Regex().Match(line ?? text);
        return m.Success ? m.Value.ToLowerInvariant() : null;
    }

    /// <summary>
    /// A checksum the publisher gives with every release. When its file cannot be read, the download is not taken
    /// unchecked: that would make the check useless against exactly the ones it is for.
    /// </summary>
    public async Task<string> RequiredSha256Async(string url, string? fileName = null) =>
        await Sha256FromFileAsync(url, fileName).ConfigureAwait(false) ?? throw new ToolchainException($"The checksum of the download could not be read ({new Uri(url).Host}). Try again later.");

    /// <param name="Sha256">What GitHub computed when the file was uploaded; null for old files and without the API.</param>
    public sealed record GitHubAsset(string Name, string Url, long Size, string? Sha256 = null);
    public sealed record GitHubRelease(string Tag, IReadOnlyList<GitHubAsset> Assets);

    /// <summary>Thrown when the GitHub API refuses more requests (60 an hour from one address without signing in).</summary>
    private sealed class GitHubLimitException() : ToolchainException("GitHub API rate limit reached. Try again in a few minutes.");

    /// <summary>Latest releases already read, so opening Setup and installing do not ask GitHub twice.</summary>
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, (DateTime Time, GitHubRelease Release)> Releases = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The latest release of a GitHub repository. The API gives exact sizes; when its hourly limit is reached, the
    /// release pages, which have no such limit, give the tag and the file names instead.
    /// </summary>
    public async Task<GitHubRelease> GitHubLatestAsync(string repo)
    {
        if (Releases.TryGetValue(repo, out var cached) && DateTime.UtcNow - cached.Time < TimeSpan.FromMinutes(15)) return cached.Release;
        GitHubRelease release;
        try
        {
            using var doc = await JsonAsync($"https://api.github.com/repos/{repo}/releases/latest", github: true).ConfigureAwait(false);
            var root = doc.RootElement;
            var assets = root.GetProperty("assets").EnumerateArray()
                .Select(a => new GitHubAsset(a.GetProperty("name").GetString()!, a.GetProperty("browser_download_url").GetString()!, a.GetProperty("size").GetInt64(),
                    a.TryGetProperty("digest", out var d) && d.GetString() is { } digest && digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) ? digest[7..] : null))
                .ToList();
            release = new GitHubRelease(root.GetProperty("tag_name").GetString()!, assets);
        }
        catch (GitHubLimitException)
        {
            release = await GitHubLatestFromWebAsync(repo).ConfigureAwait(false);
        }
        Releases[repo] = (DateTime.UtcNow, release);
        return release;
    }

    private async Task<GitHubRelease> GitHubLatestFromWebAsync(string repo)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(Cancellation);
        cts.CancelAfter(TimeSpan.FromSeconds(45));
        // github.com/<repo>/releases/latest redirects to .../releases/tag/<tag>.
        string tag;
        using (var page = await Http.GetAsync($"https://github.com/{repo}/releases/latest", HttpCompletionOption.ResponseHeadersRead, cts.Token).ConfigureAwait(false))
        {
            page.EnsureSuccessStatusCode();
            tag = Uri.UnescapeDataString(page.RequestMessage?.RequestUri?.Segments.LastOrDefault()?.TrimEnd('/') ?? "");
        }
        if (tag.Length == 0 || tag == "latest") throw new ToolchainException($"The latest release of {repo} was not found.");
        string html = await Http.GetStringAsync($"https://github.com/{repo}/releases/expanded_assets/{Uri.EscapeDataString(tag)}", cts.Token).ConfigureAwait(false);
        string prefix = $"/{repo}/releases/download/";
        var assets = AssetLink().Matches(html)
            .Select(m => System.Net.WebUtility.HtmlDecode(m.Groups["href"].Value))
            .Where(h => h.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.Ordinal)
            .Select(h => new GitHubAsset(Uri.UnescapeDataString(h[(h.LastIndexOf('/') + 1)..]), "https://github.com" + h, 0))
            .ToList();
        if (assets.Count == 0) throw new ToolchainException($"The files of {repo} {tag} could not be read from GitHub.");
        return new GitHubRelease(tag, assets);
    }

    [GeneratedRegex("href=\"(?<href>/[^\"]+/releases/download/[^\"]+)\"")]
    private static partial Regex AssetLink();

    public static GitHubAsset Asset(GitHubRelease release, Func<string, bool> match, string what) =>
        release.Assets.FirstOrDefault(a => match(a.Name))
        ?? throw new ToolchainException($"The latest release ({release.Tag}) has no {what} package.");

    [GeneratedRegex("\\b[0-9a-fA-F]{64}\\b")]
    private static partial Regex Sha256Regex();
}
