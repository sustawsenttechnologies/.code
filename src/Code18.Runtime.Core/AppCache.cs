using Code18.Format;

namespace Code18.Runtime.Core;

/// <summary>
/// Application containers (compiled languages, .NET, Node, Java, ...) run as real files. They are extracted once per
/// build into %LOCALAPPDATA%\code18\apps\&lt;name&gt;-&lt;table crc&gt;-&lt;build time&gt; and reused while the container is unchanged.
/// </summary>
public static class AppCache
{
    private const string CompleteMarker = ".code18-complete";

    public static string Extract(ContainerReader reader)
    {
        var m = reader.Manifest;
        string name = Sanitize(m.Name ?? Path.GetFileNameWithoutExtension(reader.Path));
        string key = $"{name}-{reader.Header.TableCrc:x8}-{reader.Header.BuildUnixMs}";
        string dir = Path.Combine(RuntimePaths.AppsDirectory, key);
        if (File.Exists(Path.Combine(dir, CompleteMarker))) return dir;

        Directory.CreateDirectory(RuntimePaths.AppsDirectory);
        string staging = dir + ".tmp-" + Environment.ProcessId;
        if (Directory.Exists(staging)) Directory.Delete(staging, recursive: true);
        Directory.CreateDirectory(staging);
        string stagingFull = Path.GetFullPath(staging) + Path.DirectorySeparatorChar;

        foreach (var s in reader.Sections)
        {
            if (s.Kind != SectionKind.File) continue;
            string rel = s.Name.Replace('/', Path.DirectorySeparatorChar);
            string target = Path.GetFullPath(Path.Combine(staging, rel));
            // Never write outside the extraction folder, whatever the section name says.
            if (Path.IsPathRooted(rel) || !target.StartsWith(stagingFull, StringComparison.OrdinalIgnoreCase))
                throw new ContainerFormatException($"Section '{s.Name}' has an invalid path.");
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.WriteAllBytes(target, reader.ReadSection(s.Index));
        }
        File.WriteAllText(Path.Combine(staging, CompleteMarker), reader.Path);

        try
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
            Directory.Move(staging, dir);
        }
        catch (IOException)
        {
            // Another instance finished first: use its copy.
            TryDelete(staging);
            if (!File.Exists(Path.Combine(dir, CompleteMarker))) throw;
        }
        PruneOlderBuilds(name, key);
        return dir;
    }

    /// <summary>Removes earlier extractions of the same program (ignores ones that are still running).</summary>
    private static void PruneOlderBuilds(string name, string currentKey)
    {
        try
        {
            foreach (string d in Directory.EnumerateDirectories(RuntimePaths.AppsDirectory, name + "-*"))
            {
                string leaf = Path.GetFileName(d);
                if (leaf == currentKey) continue;
                // Only "<name>-<8 hex>-<digits>": never another program whose name merely starts the same way.
                if (!System.Text.RegularExpressions.Regex.IsMatch(leaf[(name.Length + 1)..], "^[0-9a-f]{8}-[0-9]+$")) continue;
                TryDelete(d);
            }
        }
        catch (IOException) { }
    }

    private static void TryDelete(string dir)
    {
        try { Directory.Delete(dir, recursive: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private static string Sanitize(string name)
    {
        var chars = name.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' or '.' ? c : '_').ToArray();
        string s = new string(chars).Trim('.');
        return s.Length == 0 ? "app" : s.Length > 40 ? s[..40] : s;
    }
}
