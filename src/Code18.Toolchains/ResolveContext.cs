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
        if (github && res.StatusCode == System.Net.HttpStatusCode.Forbidden)
            throw new ToolchainException("GitHub API rate limit reached. Try again in a few minutes.");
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

    public sealed record GitHubAsset(string Name, string Url, long Size);
    public sealed record GitHubRelease(string Tag, IReadOnlyList<GitHubAsset> Assets);

    public async Task<GitHubRelease> GitHubLatestAsync(string repo)
    {
        using var doc = await JsonAsync($"https://api.github.com/repos/{repo}/releases/latest", github: true).ConfigureAwait(false);
        var root = doc.RootElement;
        var assets = root.GetProperty("assets").EnumerateArray()
            .Select(a => new GitHubAsset(a.GetProperty("name").GetString()!, a.GetProperty("browser_download_url").GetString()!, a.GetProperty("size").GetInt64()))
            .ToList();
        return new GitHubRelease(root.GetProperty("tag_name").GetString()!, assets);
    }

    public static GitHubAsset Asset(GitHubRelease release, Func<string, bool> match, string what) =>
        release.Assets.FirstOrDefault(a => match(a.Name))
        ?? throw new ToolchainException($"The latest release ({release.Tag}) has no {what} package.");

    [GeneratedRegex("\\b[0-9a-fA-F]{64}\\b")]
    private static partial Regex Sha256Regex();
}
