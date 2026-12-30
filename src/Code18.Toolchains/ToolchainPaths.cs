using System.Text.Json;
using Microsoft.Win32;

namespace Code18.Toolchains;

/// <summary>Where .code 18 keeps its data and the toolchains it installed.</summary>
public static class ToolchainPaths
{
    public static string DataDirectory { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "code18");

    private static string? _root;

    /// <summary>
    /// Toolchains folder. Order: CODE18_TOOLCHAINS, the installation folder recorded by Setup (per-user first),
    /// languages kept when .code 18 was uninstalled (<see cref="KeptRoot"/>), a "Toolchains" folder next to the
    /// application folder, then %LOCALAPPDATA%\code18\Toolchains.
    /// </summary>
    public static string Root
    {
        get
        {
            if (_root is not null) return _root;
            string? env = Environment.GetEnvironmentVariable("CODE18_TOOLCHAINS");
            if (!string.IsNullOrWhiteSpace(env)) return _root = Path.GetFullPath(env);
            if (InstallDirectory is { } install) return _root = Path.Combine(install, "Toolchains");
            if (KeptRoot is { } kept) return _root = kept;
            string sibling = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "Toolchains"));
            if (Directory.Exists(sibling)) return _root = sibling;
            return _root = Path.Combine(DataDirectory, "Toolchains");
        }
    }

    /// <summary>Used by Setup, which knows the target folder before it is registered.</summary>
    public static void SetRoot(string root) => _root = Path.GetFullPath(root);

    /// <summary>.code 18 installation folder from the registry (written by Setup), or null.</summary>
    public static string? InstallDirectory
    {
        get
        {
            // An entry with "Edition" is the one of .code 18 LTS: Build Tools use it when there is no other .code 18.
            string? lts = null;
            foreach (var hive in new[] { Registry.CurrentUser, Registry.LocalMachine })
            {
                try
                {
                    using var key = hive.OpenSubKey(@"Software\code18\Setup");
                    if (key?.GetValue("InstallDir") is not string dir || !Directory.Exists(dir)) continue;
                    if (key.GetValue("Edition") is null) return dir;
                    lts ??= dir;
                }
                catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException) { }
            }
            return lts;
        }
    }

    // ================================================================== languages kept by an uninstall

    private static readonly string[] KeptMarkers =
    [
        Path.Combine(DataDirectory, "kept-toolchains.json"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "code18", "kept-toolchains.json"),
    ];

    private sealed record KeptNote(string Toolchains, DateTime Kept);

    /// <summary>
    /// Toolchains folder that an uninstall of .code 18 left on the computer ("Keep the languages and tools"), or null.
    /// The next installation takes it over; until then dotcode keeps using it.
    /// </summary>
    public static string? KeptRoot
    {
        get
        {
            foreach (string marker in KeptMarkers)
            {
                try
                {
                    if (!File.Exists(marker)) continue;
                    // The note for all users is in %ProgramData%, where every user can write one: it counts only when an
                    // administrator wrote it, and only for a folder other users cannot change either.
                    bool shared = marker == KeptMarkers[1];
                    if (shared && !ProtectedFolder.IsProtected(marker)) continue;
                    var note = JsonSerializer.Deserialize<KeptNote>(File.ReadAllText(marker));
                    if (note?.Toolchains is { Length: > 0 } dir && File.Exists(Path.Combine(dir, "toolchains.json")) && (!shared || ProtectedFolder.IsProtected(dir))) return dir;
                }
                catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { }
            }
            return null;
        }
    }

    /// <summary>The marker files that point at kept languages (for Setup's repair).</summary>
    public static IReadOnlyList<string> KeptMarkerFiles => KeptMarkers;

    /// <summary>Records that <paramref name="toolchains"/> stays after an uninstall (for all users also in ProgramData).</summary>
    public static void Keep(string toolchains, bool allUsers)
    {
        string text = JsonSerializer.Serialize(new KeptNote(Path.GetFullPath(toolchains), DateTime.UtcNow));
        foreach (string marker in allUsers ? KeptMarkers : KeptMarkers[..1])
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(marker)!);
                File.WriteAllText(marker, text);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    /// <summary>Forgets kept languages (taken over by an installation, or gone).</summary>
    public static void ForgetKept()
    {
        foreach (string marker in KeptMarkers)
        {
            try { File.Delete(marker); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    public static string HomeOf(string id) => Path.Combine(Root, id);
    public static string DownloadsDirectory => Path.Combine(Root, ".downloads");
    public static string StagingDirectory => Path.Combine(Root, ".staging");
    public static string StateFile => Path.Combine(Root, "toolchains.json");
}

/// <summary>toolchains.json: what .code 18 installed, where, and which version.</summary>
public static class ToolchainState
{
    public sealed record Entry(string Id, string Version, string Home, string Executable, DateTime Installed);

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    private static readonly object Gate = new();

    public static List<Entry> Load()
    {
        lock (Gate)
        {
            try
            {
                if (File.Exists(ToolchainPaths.StateFile))
                    return JsonSerializer.Deserialize<List<Entry>>(File.ReadAllText(ToolchainPaths.StateFile)) ?? [];
            }
            catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { }
            return [];
        }
    }

    /// <summary>Another Toolchains folder (the one of the other edition) has this toolchain in its list.</summary>
    public static bool Records(string toolchains, string id)
    {
        try
        {
            string file = Path.Combine(toolchains, "toolchains.json");
            return File.Exists(file) && (JsonSerializer.Deserialize<List<Entry>>(File.ReadAllText(file)) ?? []).Any(e => e.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { return false; }
    }

    public static void Upsert(Entry entry) => Update(list =>
    {
        list.RemoveAll(e => e.Id.Equals(entry.Id, StringComparison.OrdinalIgnoreCase));
        list.Add(entry);
    });

    /// <summary>The toolchains folder moved from <paramref name="oldRoot"/>: every recorded path follows it.</summary>
    public static void Rebase(string oldRoot, string newRoot)
    {
        string from = Path.TrimEndingDirectorySeparator(Path.GetFullPath(oldRoot));
        string to = Path.TrimEndingDirectorySeparator(Path.GetFullPath(newRoot));
        string Move(string path)
        {
            try { path = Path.GetFullPath(path); } catch (Exception ex) when (ex is ArgumentException or NotSupportedException) { return path; }
            return Rebased(path);
        }
        string Rebased(string path) => path.StartsWith(from + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || path.Equals(from, StringComparison.OrdinalIgnoreCase)
            ? to + path[from.Length..] : path;
        Update(list =>
        {
            for (int i = 0; i < list.Count; i++) list[i] = list[i] with { Home = Move(list[i].Home), Executable = Move(list[i].Executable) };
        });
    }

    public static void Remove(string id) => Update(list => list.RemoveAll(e => e.Id.Equals(id, StringComparison.OrdinalIgnoreCase)));

    private static void Update(Action<List<Entry>> change)
    {
        lock (Gate)
        {
            var list = Load();
            change(list);
            Directory.CreateDirectory(ToolchainPaths.Root);
            string tmp = ToolchainPaths.StateFile + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(list.OrderBy(e => e.Id).ToList(), Json));
            File.Move(tmp, ToolchainPaths.StateFile, overwrite: true);
        }
    }
}
