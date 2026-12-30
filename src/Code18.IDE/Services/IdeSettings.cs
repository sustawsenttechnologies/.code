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
    public string DockTheme { get; set; } = "Aero";
    public string EditorTheme { get; set; } = "light";
    /// <summary>Colour theme of an extension on top of <see cref="EditorTheme"/> ("ext:publisher.name/theme"), or null.</summary>
    public string? ExtensionTheme { get; set; }
    /// <summary>Panels of extensions that were open when the IDE was closed (extension ids).</summary>
    public List<string> ExtensionPanels { get; set; } = [];
    public string Configuration { get; set; } = "Release";
    /// <summary>Build output: "native" (normal program files) or a container on top of it (".code18", ".code").</summary>
    public string Output { get; set; } = "native";
    /// <summary>Folder last used in File > New > Project.</summary>
    public string? ProjectLocation { get; set; }
    /// <summary>Store the project's source in .code / .code18 files, so they open as an editable project.</summary>
    public bool IncludeSource { get; set; } = true;
    public bool WordWrap { get; set; }
    public bool Minimap { get; set; } = true;
    public bool AutoSave { get; set; }
    public bool RestoreSession { get; set; } = true;
    public int FontSize { get; set; } = 14;
    /// <summary>Local History: keep a version of a file at every save, for this many days, up to this many megabytes.</summary>
    public bool LocalHistory { get; set; } = true;
    public int HistoryDays { get; set; } = 30;
    public int HistoryMegabytes { get; set; } = 250;
    /// <summary>Files open when the IDE was closed (with <see cref="RestoreSession"/>).</summary>
    public List<string> OpenFiles { get; set; } = [];
    public string? OpenFolder { get; set; }
    /// <summary>Git repositories whose own programs were allowed, each with a fingerprint of these programs.</summary>
    public List<string> TrustedRepositories { get; set; } = [];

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
