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
    /// a "Toolchains" folder next to the application folder, then %LOCALAPPDATA%\code18\Toolchains.
    /// </summary>
    public static string Root
    {
        get
        {
            if (_root is not null) return _root;
            string? env = Environment.GetEnvironmentVariable("CODE18_TOOLCHAINS");
            if (!string.IsNullOrWhiteSpace(env)) return _root = Path.GetFullPath(env);
            if (InstallDirectory is { } install) return _root = Path.Combine(install, "Toolchains");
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
            foreach (var hive in new[] { Registry.CurrentUser, Registry.LocalMachine })
            {
                try
                {
                    using var key = hive.OpenSubKey(@"Software\code18\Setup");
                    if (key?.GetValue("InstallDir") is string dir && Directory.Exists(dir)) return dir;
                }
                catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException) { }
            }
            return null;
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

    public static void Upsert(Entry entry) => Update(list =>
    {
        list.RemoveAll(e => e.Id.Equals(entry.Id, StringComparison.OrdinalIgnoreCase));
        list.Add(entry);
    });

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
