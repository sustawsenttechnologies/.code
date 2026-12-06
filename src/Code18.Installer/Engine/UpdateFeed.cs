using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using Code18.Branding;
using Code18.Toolchains;

namespace Code18.Installer.Engine;

/// <summary>A newer .code 18 Setup published as a GitHub release.</summary>
public sealed record UpdateRelease(Version Version, string Url, long Size, string? Sha256);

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
    public static async Task<UpdateRelease?> FindNewerAsync(HttpClient http, string installed, CancellationToken ct)
    {
        if (Repository.Length == 0) throw new InstallerException(Loc.T("setup.upd.notConfigured"));
        using var request = new HttpRequestMessage(HttpMethod.Get, $"https://api.github.com/repos/{Repository}/releases/latest");
        request.Headers.Accept.ParseAdd("application/vnd.github+json");
        using var response = await http.SendAsync(request, ct);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null;   // nothing published yet
        response.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        var root = doc.RootElement;
        var version = Parse(root.GetProperty("tag_name").GetString());
        if (version <= Parse(installed)) return null;
        foreach (var asset in root.GetProperty("assets").EnumerateArray())
        {
            if (!string.Equals(asset.GetProperty("name").GetString(), AssetName, StringComparison.OrdinalIgnoreCase)) continue;
            string? digest = asset.TryGetProperty("digest", out var d) && d.GetString() is { } s && s.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) ? s[7..] : null;
            return new UpdateRelease(version, asset.GetProperty("browser_download_url").GetString()!, asset.GetProperty("size").GetInt64(), digest);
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
        bool ok = new FileInfo(path).Length == release.Size;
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

    public static HttpClient CreateClient() => ResolveContext.CreateClient();
}
