using System.IO.Compression;

namespace Code18.Format;

/// <summary>
/// Packs a built application folder into a container: one File section per file, the entry file first so it is
/// at the front of the data area, and the manifest last. .code favours size (strongest compression), .code18 favours
/// start-up time (fast codec).
/// </summary>
public static class ContainerPacker
{
    /// <summary>Files that are never useful at run time.</summary>
    private static readonly string[] SkippedExtensions = [".pdb", ".ilk", ".exp", ".lib", ".obj", ".o", ".iobj", ".ipdb", ".tsbuildinfo"];

    public sealed record PackStats(int Files, long RawBytes, long ContainerBytes);

    public static PackStats Pack(string appDirectory, string outputPath, ContainerProfile profile, ContainerManifest manifest, bool keepDebugSymbols = false,
        string? sourceRoot = null)
    {
        string root = Path.GetFullPath(appDirectory);
        if (!Directory.Exists(root)) throw new DirectoryNotFoundException($"Build output folder not found: {root}");
        if (string.IsNullOrEmpty(manifest.Entry)) throw new ContainerFormatException("The manifest has no entry file.");
        string entry = manifest.Entry.Replace('\\', '/');

        var files = Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Select(f => (Full: f, Rel: Path.GetRelativePath(root, f).Replace('\\', '/')))
            .Where(f => keepDebugSymbols || !SkippedExtensions.Contains(Path.GetExtension(f.Rel), StringComparer.OrdinalIgnoreCase))
            .OrderBy(f => f.Rel.Equals(entry, StringComparison.OrdinalIgnoreCase) ? 0 : 1)
            .ThenBy(f => f.Rel, StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (!files.Any(f => f.Rel.Equals(entry, StringComparison.OrdinalIgnoreCase)) && !Directory.Exists(Path.Combine(root, entry)))
            throw new ContainerFormatException($"The entry file '{entry}' is not in the build output.");

        var builder = new ContainerBuilder
        {
            Profile = profile,
            Flags = ContainerFlags.AppTree | (manifest.Debug ? ContainerFlags.DebugLines : 0),
            Level = profile == ContainerProfile.Code ? CompressionLevel.SmallestSize : CompressionLevel.Fastest,
            // Executables and archives are often already compressed; keep them raw unless zlib really helps.
            MinGainRatio = 0.9,
        };

        long raw = 0;
        foreach (var (full, rel) in files)
        {
            var info = new FileInfo(full);
            if (info.Length > uint.MaxValue) throw new ContainerFormatException($"'{rel}' is larger than 4 GB.");
            byte[] data = File.ReadAllBytes(full);
            raw += data.Length;
            int index = builder.AddSection(rel, SectionKind.File, data);
            if (rel.Equals(entry, StringComparison.OrdinalIgnoreCase)) builder.EntrySection = index;
        }

        manifest.Profile = profile == ContainerProfile.Code18 ? "code18" : "code";
        manifest.Files = files.Count;
        manifest.Built ??= DateTimeOffset.UtcNow.ToString("O");
        int manifestIndex = builder.AddSection(ContainerSpec.ManifestSectionName, SectionKind.Manifest, manifest.ToUtf8());
        // An entry that is a folder (Electron app root) is described by the manifest alone.
        if (builder.EntrySection < 0) builder.EntrySection = manifestIndex;
        // The project's source, so .code 18 can open the container as a project again.
        if (sourceRoot is not null) SourceBundle.Add(builder, sourceRoot);

        var stats = builder.WriteToFile(outputPath);
        return new PackStats(files.Count, raw, stats.FileBytes);
    }
}
