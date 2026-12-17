using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Code18.Cli.Packages;

/// <summary>
/// The package list of a source (index.json): every package with its releases. A community source is a folder of
/// manifests (one .json per package) in a repository; "dotcode package index" turns the folder into index.json.
/// </summary>
internal sealed class PackageIndex
{
    public int Format { get; set; } = 1;
    public string? Name { get; set; }
    public DateTime? Generated { get; set; }
    public List<PackageManifest> Packages { get; set; } = [];
}

/// <summary>One package: who makes it, what it is, and its releases (newest first after loading).</summary>
internal sealed class PackageManifest
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Publisher { get; set; } = "";
    public string? Description { get; set; }
    public string? Homepage { get; set; }
    public string? License { get; set; }
    public string[]? Tags { get; set; }
    public List<PackageRelease> Versions { get; set; } = [];

    [JsonIgnore] public string Source { get; set; } = "";
    [JsonIgnore] public string? BaseLocation { get; set; }

    [JsonIgnore] public PackageRelease? Latest => Versions.OrderByDescending(v => v.Version, VersionComparer.Instance).FirstOrDefault();

    public PackageRelease? Find(string version) =>
        Versions.FirstOrDefault(v => v.Version.Equals(version.TrimStart('v'), StringComparison.OrdinalIgnoreCase)
                                     || v.Version.Equals(version, StringComparison.OrdinalIgnoreCase));
}

/// <summary>One release of a package: the file to download and how it is installed.</summary>
internal sealed class PackageRelease
{
    public string Version { get; set; } = "";
    /// <summary>zip (an archive with programs), exe (one program file), code18 / code (a .code 18 program).</summary>
    public string Type { get; set; } = "zip";
    public string Url { get; set; } = "";
    public string Sha256 { get; set; } = "";
    public long? Size { get; set; }
    /// <summary>
    /// Commands the package puts on PATH: a path inside the archive ("bin/tool.exe"), only a file name ("tool.exe",
    /// found anywhere in the archive), or "name=path" for a different command name.
    /// </summary>
    public string[]? Bin { get; set; }
    public string? Released { get; set; }
    public string? Notes { get; set; }
}

internal static partial class PackageRules
{
    public static readonly string[] Types = ["zip", "exe", "code18", "code"];

    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9\-_]*\.[A-Za-z0-9][A-Za-z0-9.\-_]*$")]
    public static partial Regex Id();

    [GeneratedRegex(@"^[0-9A-Za-z][0-9A-Za-z.\-+_]*$")]
    public static partial Regex Version();

    [GeneratedRegex(@"^[0-9a-fA-F]{64}$")]
    public static partial Regex Sha256();

    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9.\-_]*$")]
    public static partial Regex CommandName();

    public static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    /// <summary>Everything wrong with a manifest (empty: it is fine).</summary>
    public static List<string> Validate(PackageManifest m)
    {
        var problems = new List<string>();
        if (!Id().IsMatch(m.Id)) problems.Add($"id '{m.Id}' must be Publisher.Name (letters, digits, '-', '_' and '.')");
        if (string.IsNullOrWhiteSpace(m.Name)) problems.Add("name is missing");
        if (string.IsNullOrWhiteSpace(m.Publisher)) problems.Add("publisher is missing");
        if (m.Description is { Length: > 300 }) problems.Add("description is longer than 300 characters");
        if (m.Homepage is { } home && !Uri.TryCreate(home, UriKind.Absolute, out _)) problems.Add($"homepage '{home}' is not a web address");
        if (m.Versions.Count == 0) problems.Add("there is no version");
        foreach (var v in m.Versions)
        {
            string where = $"version {v.Version}";
            if (!Version().IsMatch(v.Version)) problems.Add($"{where}: '{v.Version}' is not a version");
            if (!Types.Contains(v.Type)) problems.Add($"{where}: type '{v.Type}' must be one of {string.Join(", ", Types)}");
            if (string.IsNullOrWhiteSpace(v.Url)) problems.Add($"{where}: url is missing");
            else if (Uri.TryCreate(v.Url, UriKind.Absolute, out var uri) && uri.Scheme is not ("https" or "file"))
                problems.Add($"{where}: url must use https");
            if (!Sha256().IsMatch(v.Sha256)) problems.Add($"{where}: sha256 must be 64 hexadecimal characters");
            if (v.Type == "zip" && (v.Bin is null || v.Bin.Length == 0)) problems.Add($"{where}: a zip needs at least one entry in bin");
            foreach (string b in v.Bin ?? [])
            {
                var (name, path) = SplitBin(b);
                if (!CommandName().IsMatch(name)) problems.Add($"{where}: '{name}' cannot be a command name");
                if (path.Contains("..") || Path.IsPathRooted(path)) problems.Add($"{where}: bin '{path}' must be a path inside the package");
            }
        }
        if (m.Versions.GroupBy(v => v.Version, StringComparer.OrdinalIgnoreCase).Any(g => g.Count() > 1)) problems.Add("a version is listed twice");
        return problems;
    }

    /// <summary>"rg=bin/rg.exe" gives (rg, bin/rg.exe); "bin/rg.exe" gives (rg, bin/rg.exe).</summary>
    public static (string Name, string Path) SplitBin(string entry)
    {
        int eq = entry.IndexOf('=');
        if (eq > 0) return (entry[..eq].Trim(), entry[(eq + 1)..].Trim().Replace('\\', '/'));
        string path = entry.Trim().Replace('\\', '/');
        return (System.IO.Path.GetFileNameWithoutExtension(path), path);
    }
}

/// <summary>Orders versions the way people read them: 1.10 after 1.9, 2.0.0-beta before 2.0.0.</summary>
internal sealed partial class VersionComparer : IComparer<string>
{
    public static readonly VersionComparer Instance = new();

    public int Compare(string? x, string? y)
    {
        x = (x ?? "").TrimStart('v', 'V');
        y = (y ?? "").TrimStart('v', 'V');
        string[] a = x.Split('-', 2), b = y.Split('-', 2);
        var pa = Parts().Matches(a[0]).Select(m => m.Value).ToArray();
        var pb = Parts().Matches(b[0]).Select(m => m.Value).ToArray();
        for (int i = 0; i < Math.Max(pa.Length, pb.Length); i++)
        {
            string sa = i < pa.Length ? pa[i] : "0", sb = i < pb.Length ? pb[i] : "0";
            int c = long.TryParse(sa, out long na) && long.TryParse(sb, out long nb) ? na.CompareTo(nb) : string.Compare(sa, sb, StringComparison.OrdinalIgnoreCase);
            if (c != 0) return c;
        }
        // A release without a suffix is newer than its pre-releases.
        if (a.Length != b.Length) return a.Length < b.Length ? 1 : -1;
        return a.Length == 2 ? string.Compare(a[1], b[1], StringComparison.OrdinalIgnoreCase) : 0;
    }

    [GeneratedRegex(@"\d+|[A-Za-z]+")]
    private static partial Regex Parts();
}
