using System.IO;
using System.Text.Json;

namespace Code18.IDE.Services;

/// <summary>Per-user IDE preferences (%APPDATA%\code18\ide.json).</summary>
public sealed class IdeSettings
{
    private static readonly string FilePath =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "code18", "ide.json");

    public List<string> RecentFolders { get; set; } = [];
    public List<string> RecentFiles { get; set; } = [];
    public string DockTheme { get; set; } = "VS2013 Blue";
    public string EditorTheme { get; set; } = "dark";
    public string Configuration { get; set; } = "Release";
    /// <summary>Build output: "native" (normal program files) or a container on top of it (".code18", ".code").</summary>
    public string Output { get; set; } = "native";
    /// <summary>Folder last used in File > New > Project.</summary>
    public string? ProjectLocation { get; set; }

    public static IdeSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<IdeSettings>(File.ReadAllText(FilePath)) ?? new IdeSettings();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { }
        return new IdeSettings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    public void Remember(List<string> list, string path)
    {
        list.RemoveAll(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase));
        list.Insert(0, path);
        if (list.Count > 10) list.RemoveRange(10, list.Count - 10);
        Save();
    }
}
