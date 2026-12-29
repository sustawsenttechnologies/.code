using System.Security.Cryptography;
using System.Text.Json;

namespace Code18.Toolchains;

/// <summary>
/// A folder with downloaded toolchains, for computers without the internet: layout.json names every package with its
/// version and SHA-256, the packages are in a folder for each toolchain. dotcode toolchains download makes it,
/// dotcode toolchains install --from reads it.
/// </summary>
public sealed class ToolchainLayout
{
    public const string FileName = "layout.json";

    public sealed record Package(string File, string Version, long Size, string Sha256);
    public sealed record Entry(string Id, string Version, DateTime Downloaded, List<Package> Packages);
    private sealed record Document(int Format, List<Entry> Toolchains);

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public string Folder { get; }
    public List<Entry> Entries { get; }

    private ToolchainLayout(string folder, List<Entry> entries)
    {
        Folder = folder;
        Entries = entries;
    }

    /// <summary>These need the internet while they are installed: their download is only a small installer that fetches the rest.</summary>
    public static bool IsOffline(ToolchainDef def) => def.Kind is InstallKind.Zip or InstallKind.NuGet or InstallKind.Tgz or InstallKind.RunInstaller or InstallKind.UserBundle;

    /// <summary>The layout in <paramref name="folder"/>; an empty one when the folder has none yet and <paramref name="create"/> is set.</summary>
    public static ToolchainLayout Open(string folder, bool create = false)
    {
        folder = Path.GetFullPath(folder);
        string file = Path.Combine(folder, FileName);
        if (!File.Exists(file)) return create ? new(folder, []) : throw new ToolchainException($"{folder} has no {FileName}. Make it on a computer with the internet: dotcode toolchains download <id>... -o <folder>");
        var document = JsonSerializer.Deserialize<Document>(File.ReadAllText(file), Json);
        if (document is not { Format: 1, Toolchains: not null }) throw new ToolchainException($"{file} was made by a newer version of dotcode.");
        return new(folder, document.Toolchains);
    }

    /// <summary>Records what was downloaded for one toolchain and removes the packages of its older version.</summary>
    public void Add(ToolchainDef def, ResolvedPackage package)
    {
        var packages = new List<Package>();
        foreach (var p in new[] { package }.Concat(package.Extras))
        {
            string path = PathOf(def.Id, p.FileName);
            using var stream = File.OpenRead(path);
            packages.Add(new(p.FileName, p.Version, stream.Length, Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant()));
        }
        var old = Entries.FirstOrDefault(e => e.Id.Equals(def.Id, StringComparison.OrdinalIgnoreCase));
        foreach (var p in old?.Packages ?? [])
            if (!packages.Any(n => n.File.Equals(p.File, StringComparison.OrdinalIgnoreCase)))
                try { File.Delete(PathOf(def.Id, p.File)); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        if (old is not null) Entries.Remove(old);
        Entries.Add(new(def.Id, package.Version, DateTime.UtcNow, packages));
        File.WriteAllText(Path.Combine(Folder, FileName), JsonSerializer.Serialize(new Document(1, [.. Entries.OrderBy(e => e.Id, StringComparer.Ordinal)]), Json));
    }

    /// <summary>The packages of a toolchain as downloads from this folder; each is checked against its SHA-256 like any other.</summary>
    public ResolvedPackage Resolve(ToolchainDef def)
    {
        var entry = Entries.FirstOrDefault(e => e.Id.Equals(def.Id, StringComparison.OrdinalIgnoreCase))
                    ?? throw new ToolchainException($"{def.Name} is not in {Folder}.");
        var packages = entry.Packages.Select(p =>
        {
            string path = PathOf(def.Id, p.File);
            if (!File.Exists(path)) throw new ToolchainException($"{path} is missing.");
            return new ResolvedPackage(p.Version, new Uri(path), p.File, p.Size, HashKind.Sha256Hex, p.Sha256);
        }).ToList();
        if (packages.Count == 0) throw new ToolchainException($"{def.Name} has no packages in {Folder}.");
        return packages[0] with { Extras = packages[1..] };
    }

    private string PathOf(string id, string file)
    {
        // layout.json may come from anywhere: a name in it never leads out of the folder.
        if (file.Length == 0 || file != Path.GetFileName(file)) throw new ToolchainException($"'{file}' in {FileName} is not a file name.");
        return Path.Combine(Folder, id, file);
    }
}
