using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Code18.Branding;
using Code18.IDE.Services;
using Code18.Toolchains;
using Microsoft.Win32;

namespace Code18.IDE.Views;

public sealed class TemplateItem
{
    public required ProjectTemplate Template { get; init; }
    public ImageSource? Logo { get; init; }
    public string Name => Loc.T(Template.NameKey);
    public string Description => Loc.T(Template.DescriptionKey);
    public IReadOnlyList<string> Tags => [Template.Language, .. Template.Tags];
    public string Status { get; set; } = "";
    public Brush StatusBrush { get; set; } = Brushes.Gray;
    public InstalledToolchain? Toolchain { get; set; }
    /// <summary>First toolchain the project still needs, or null.</summary>
    public string? Missing { get; set; }
    public bool Checked { get; set; }
}

/// <summary>File > New > Project: pick a template, a name and a folder.</summary>
public partial class NewProjectDialog : Window
{
    private static readonly Brush ReadyBrush = Frozen(0x2E, 0x7D, 0x32);
    private static readonly Brush MissingBrush = Frozen(0x8A, 0x5A, 0x00);

    private readonly List<TemplateItem> _items;
    private readonly IdeSettings _settings;
    private bool _nameEdited;
    private bool _settingName;

    /// <summary>Folder of the created project and the file to open.</summary>
    public string? ProjectFolder { get; private set; }
    public string? FileToOpen { get; private set; }

    /// <summary>Set when the user chose to install the missing toolchain instead.</summary>
    public string? InstallRequested { get; private set; }

    public NewProjectDialog(IdeSettings settings, string? templateId = null)
    {
        _settings = settings;
        InitializeComponent();
        GlassChrome.Apply(this);
        _items = ProjectTemplates.All.Select(t => new TemplateItem { Template = t, Logo = Logos.Get(t.Logo) }).ToList();

        string all = Loc.T("ide.newProject.allLanguages");
        LanguageFilter.ItemsSource = new[] { all }.Concat(_items.Select(i => i.Template.Language).Distinct().Order(StringComparer.CurrentCulture)).ToList();
        LanguageFilter.SelectedIndex = 0;

        LocationBox.Text = settings.ProjectLocation is { Length: > 0 } loc ? loc : DefaultLocation;
        ApplyFilter();
        TemplateList.SelectedItem = _items.FirstOrDefault(i => i.Template.Id == templateId) ?? _items[0];
        TemplateList.ScrollIntoView(TemplateList.SelectedItem);
        Loaded += async (_, _) =>
        {
            SearchBox.Focus();
            await CheckToolchainsAsync();
        };
    }

    public static string DefaultLocation =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), ".code 18", "Projects");

    private static Brush Frozen(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }

    private async Task CheckToolchainsAsync()
    {
        var ids = _items.SelectMany(i => i.Template.Toolchains).Distinct().ToList();
        var found = await Task.Run(() => ids.ToDictionary(id => id, ToolchainLocator.Find));
        foreach (var item in _items)
        {
            var t = item.Template;
            item.Toolchain = t.Toolchains.Select(id => found[id]).FirstOrDefault(x => x is not null);
            // C and C++ build with any one of their compilers; other templates need every listed toolchain
            // (Kotlin needs the JDK, TypeScript and Electron need Node.js).
            item.Missing = IsAlternative(t) ? (item.Toolchain is null ? t.Toolchains[0] : null) : t.Toolchains.FirstOrDefault(id => found[id] is null);
            item.Status = item.Missing is null ? Loc.T("ide.newProject.ready") : Loc.T("ide.newProject.needs", ToolchainName(item.Missing));
            item.StatusBrush = item.Missing is null ? ReadyBrush : MissingBrush;
            item.Checked = true;
        }
        TemplateList.Items.Refresh();
        UpdateNote();
    }

    /// <summary>C and C++ build with any one of their compilers; other templates need the first toolchain.</summary>
    private static bool IsAlternative(ProjectTemplate t) => t.Toolchains.SequenceEqual(["msvc", "llvm-mingw", "zig"]);

    private static string ToolchainName(string id) => ToolchainCatalog.Get(id)?.Name ?? id;

    private TemplateItem? Selected => TemplateList.SelectedItem as TemplateItem;

    // ------------------------------------------------------------------ filtering

    private void Filter_Changed(object sender, EventArgs e)
    {
        if (!IsInitialized) return;
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        string query = SearchBox.Text.Trim();
        string? language = LanguageFilter.SelectedIndex > 0 ? LanguageFilter.SelectedItem as string : null;
        var visible = _items.Where(i =>
            (language is null || i.Template.Language == language) &&
            (query.Length == 0 || i.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase)
                               || i.Description.Contains(query, StringComparison.CurrentCultureIgnoreCase)
                               || i.Tags.Any(t => t.Contains(query, StringComparison.CurrentCultureIgnoreCase)))).ToList();
        var keep = Selected;
        TemplateList.ItemsSource = visible;
        NoResults.Visibility = visible.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        TemplateList.SelectedItem = keep is not null && visible.Contains(keep) ? keep : visible.FirstOrDefault();
    }

    private void TemplateList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_nameEdited && Selected is { } item) SuggestName(item.Template);
        UpdateNote();
        UpdateTarget();
    }

    private void TemplateList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (Selected is not null) Create_Click(sender, e);
    }

    private void SuggestName(ProjectTemplate t)
    {
        string prefix = t.Id switch
        {
            "csharp-winforms" or "vb-winforms" => "WinFormsApp",
            "csharp-wpf" => "WpfApp",
            "cpp-win32" => "DesktopApp",
            "electron-app" => "ElectronApp",
            "java-swing" => "SwingApp",
            _ when t.Id.EndsWith("-console", StringComparison.Ordinal) => "ConsoleApp",
            _ => "App",
        };
        string location = LocationBox.Text.Trim();
        int n = 1;
        while (n < 1000 && Directory.Exists(Path.Combine(location, prefix + n))) n++;
        _settingName = true;
        NameBox.Text = prefix + n;
        _settingName = false;
    }

    private void Fields_Changed(object sender, TextChangedEventArgs e)
    {
        if (!IsInitialized) return;
        if (sender == NameBox && !_settingName) _nameEdited = true;
        UpdateTarget();
    }

    private void UpdateTarget()
    {
        string name = NameBox.Text.Trim();
        string location = LocationBox.Text.Trim();
        string? error = null;
        if (Selected is null) error = Loc.T("ide.newProject.pickTemplate");
        else if (!ProjectTemplates.IsValidName(name)) error = Loc.T("ide.newProject.badName");
        else if (location.Length == 0 || !Path.IsPathFullyQualified(location)) error = Loc.T("ide.newProject.badLocation");
        else if (Directory.Exists(Path.Combine(location, name)) && Directory.EnumerateFileSystemEntries(Path.Combine(location, name)).Any())
            error = Loc.T("ide.newProject.exists");
        TargetText.Text = error ?? Loc.T("ide.newProject.target", Path.Combine(location, name));
        TargetText.Foreground = error is null ? new SolidColorBrush(Color.FromRgb(0x6B, 0x7A, 0x8C)) : new SolidColorBrush(Color.FromRgb(0xB4, 0x26, 0x2C));
        CreateButton.IsEnabled = error is null;
    }

    private void UpdateNote()
    {
        if (Selected is { Checked: true, Missing: { } missing })
        {
            ToolchainNoteText.Text = Loc.T("ide.newProject.missingNote", ToolchainName(missing)) + " ";
            ToolchainNote.Visibility = Visibility.Visible;
        }
        else ToolchainNote.Visibility = Visibility.Collapsed;
    }

    // ------------------------------------------------------------------ actions

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog { Title = Loc.T("ide.newProject.location"), InitialDirectory = Directory.Exists(LocationBox.Text) ? LocationBox.Text : "" };
        if (dlg.ShowDialog(this) == true) LocationBox.Text = dlg.FolderName;
    }

    private void InstallToolchain_Click(object sender, RoutedEventArgs e)
    {
        if (Selected is not { Missing: { } missing }) return;
        InstallRequested = missing;
        DialogResult = false;
    }

    private void Create_Click(object sender, RoutedEventArgs e)
    {
        if (Selected is not { } item || !CreateButton.IsEnabled) return;
        string location = LocationBox.Text.Trim();
        string folder = Path.Combine(location, NameBox.Text.Trim());
        try
        {
            FileToOpen = ProjectTemplates.Create(item.Template, folder, NameBox.Text.Trim());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            GlassMessageBox.Show(this, ex.Message, Loc.T("ide.newProject.title"), MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }
        ProjectFolder = folder;
        _settings.ProjectLocation = location;
        _settings.Save();
        DialogResult = true;
    }
}
