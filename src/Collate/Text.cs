using System.IO;
using System.Text.Json;

namespace Collate;

/// <summary>Interface text (collate.* in the .code 18 language packs).</summary>
public static class Text
{
    public static string T(string key, params object[] args) => Shared.Packs.T("collate." + key, args);
}

/// <summary>XAML: Text="{c:T key}".</summary>
public sealed class TExtension(string key) : System.Windows.Markup.MarkupExtension
{
    public override object ProvideValue(IServiceProvider serviceProvider) => Text.T(key);
}

/// <summary>A finished comparison, kept in %LOCALAPPDATA%\Collate\history.json (it stays when Collate is removed).</summary>
public sealed record HistoryItem(DateTime Time, string Left, string Right, bool Folder, string Result)
{
    public string TimeText => Time.ToString("g");
    public string KindText => Text.T(Folder ? "kind.folder" : "kind.file");
}

public static class History
{
    private static readonly string FilePath =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Collate", "history.json");

    public static List<HistoryItem> Load()
    {
        try { return File.Exists(FilePath) ? JsonSerializer.Deserialize<List<HistoryItem>>(File.ReadAllText(FilePath)) ?? [] : []; }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { return []; }
    }

    public static List<HistoryItem> Add(HistoryItem item)
    {
        var list = Load();
        list.RemoveAll(h => h.Left.Equals(item.Left, StringComparison.OrdinalIgnoreCase) && h.Right.Equals(item.Right, StringComparison.OrdinalIgnoreCase));
        list.Insert(0, item);
        if (list.Count > 200) list.RemoveRange(200, list.Count - 200);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(list));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return list;
    }
}
