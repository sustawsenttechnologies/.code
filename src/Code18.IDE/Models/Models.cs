using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using AvalonDock.Layout;
using Code18.Format;
using Code18.IDE.Editor;

namespace Code18.IDE.Models;

public abstract class Observable : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        return true;
    }
}

/// <summary>An open source document (one Monaco editor in one AvalonDock tab).</summary>
public sealed class EditorDocument(EditorView view, LayoutDocument layout)
{
    private static int _untitled;

    public EditorView View { get; } = view;
    public LayoutDocument Layout { get; } = layout;
    public string? FilePath { get; set; }
    public bool IsDirty { get; set; }
    public string UntitledName { get; } = Code18.Branding.Loc.T("ide.untitled", ++_untitled);

    public string DisplayName => FilePath is null ? UntitledName : Path.GetFileName(FilePath);

    public void UpdateTitle()
    {
        Layout.Title = DisplayName + (IsDirty ? " *" : "");
        Layout.ToolTip = FilePath ?? UntitledName;
    }
}

/// <summary>Node of the Solution Explorer tree (children are loaded lazily).</summary>
public sealed class FileNode : Observable
{
    private static readonly HashSet<string> Hidden = new(StringComparer.OrdinalIgnoreCase)
        { ".git", ".vs", "__pycache__", "node_modules", ".venv", "venv", ".idea", ".mypy_cache", ".pytest_cache",
          "obj", "target", ".zig-cache", "zig-out", ".dart_tool", ".gradle" };

    private bool _isExpanded;
    private bool _loaded;

    public FileNode(string path, bool isDirectory, bool isRoot = false)
    {
        Path = path;
        IsDirectory = isDirectory;
        Name = isRoot ? System.IO.Path.GetFileName(path.TrimEnd('\\', '/')) : System.IO.Path.GetFileName(path);
        if (string.IsNullOrEmpty(Name)) Name = path;
        Icon = IconFor(path, isDirectory);
        if (isDirectory) Children.Add(Placeholder);
    }

    private FileNode() { Path = ""; Name = "…"; }

    private static readonly FileNode Placeholder = new();

    public string Path { get; }
    public string Name { get; }
    public bool IsDirectory { get; }
    public ImageSource? Icon { get; }
    public ObservableCollection<FileNode> Children { get; } = [];

    public bool IsExpanded
    {
        get => _isExpanded;
        set
        {
            if (Set(ref _isExpanded, value) && value) LoadChildren();
        }
    }

    public void LoadChildren(bool force = false)
    {
        if (!IsDirectory || (_loaded && !force)) return;
        _loaded = true;
        Children.Clear();
        try
        {
            var dirs = Directory.EnumerateDirectories(Path)
                .Where(d => !Hidden.Contains(System.IO.Path.GetFileName(d)))
                .OrderBy(d => d, StringComparer.OrdinalIgnoreCase);
            var files = Directory.EnumerateFiles(Path).Where(f => !f.EndsWith(".code18origin", StringComparison.OrdinalIgnoreCase)).OrderBy(f => f, StringComparer.OrdinalIgnoreCase);
            foreach (var d in dirs) Children.Add(new FileNode(d, true));
            foreach (var f in files) Children.Add(new FileNode(f, false));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    public static ImageSource? IconFor(string path, bool isDirectory)
    {
        if (!isDirectory && Code18.Branding.Logos.KeyForFile(path) is { } logo && Code18.Branding.Logos.Get(logo) is { } image) return image;
        string key = isDirectory ? "Icon.Folder" : System.IO.Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".code" => "Icon.CodeFile",
            ".code18" => "Icon.Code18File",
            _ => "Icon.TextFile",
        };
        return Application.Current.TryFindResource(key) as ImageSource;
    }
}

public enum ErrorSeverity { Error, Warning, Message }

public sealed class ErrorItem
{
    public required ErrorSeverity Severity { get; init; }
    public required string Description { get; init; }
    public string? File { get; init; }
    public int Line { get; init; }
    public int Column { get; init; }
    public string? Code { get; init; }
    public string Source { get; init; } = "";
    public string FileName => File is null ? "" : System.IO.Path.GetFileName(File);
    public string LineText => Line > 0 ? Line.ToString() : "";

    public ImageSource? Icon => Application.Current.TryFindResource(Severity switch
    {
        ErrorSeverity.Error => "Icon.Error",
        ErrorSeverity.Warning => "Icon.Warning",
        _ => "Icon.Info",
    }) as ImageSource;
}

public sealed class SectionRow(SectionInfo s, bool isEntry)
{
    public SectionInfo Info { get; } = s;
    public int Index => Info.Index;
    public string Name => Info.Name + (isEntry ? "  (" + Code18.Branding.Loc.T("ide.inspector.entry") + ")" : "");
    public string Kind => Info.Kind.ToString();
    public string Codec => Info.Codec.ToString();
    public string Offset => "0x" + Info.DataOffset.ToString("X6");
    public string Stored => Info.StoredSize.ToString("N0");
    public string Raw => Info.RawSize.ToString("N0");
    public string Ratio => (Info.Ratio * 100).ToString("0") + "%";

    public ImageSource? Icon => Info.Kind switch
    {
        SectionKind.Module or SectionKind.Function => Code18.Branding.Logos.Get("python"),
        SectionKind.File when Code18.Branding.Logos.KeyForFile(Info.Name) is { } key => Code18.Branding.Logos.Get(key),
        _ => Application.Current.TryFindResource(Info.Kind switch
        {
            SectionKind.Package => "Icon.Folder",
            SectionKind.Manifest => "Icon.Settings",
            _ => "Icon.TextFile",
        }) as ImageSource,
    };
}
