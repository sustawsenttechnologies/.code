using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Code18.Branding;
using Code18.IDE.Models;
using Code18.IDE.Services;
using Code18.Toolchains;

namespace Code18.IDE.Views;

public sealed record StartTemplate(string Id, string Name, string Language, string Description, ImageSource? Logo);

public sealed record RecentProject(string Name, string Path);

public sealed record StartTool(string Id, string Name, string Version, string Home, ImageSource? Logo);

public partial class StartPage : UserControl
{
    /// <summary>Templates shown as tiles; the rest are in the New Project dialog.</summary>
    private static readonly string[] Featured =
        ["csharp-console", "csharp-winforms", "csharp-wpf", "cpp-console", "rust-console", "go-console", "python-console", "node-console", "electron-app"];

    private readonly MainWindow _main;
    private readonly IReadOnlyList<string> _recent;

    public StartPage(MainWindow main, IEnumerable<string> recent)
    {
        _main = main;
        _recent = recent.ToList();
        InitializeComponent();
        SampleLogo.Source = FileIcons.Picture("python");
        SampleLink.Visibility = Directory.Exists(SamplePath) ? Visibility.Visible : Visibility.Collapsed;
        // AvalonDock unloads inactive tabs, so subscriptions follow Loaded / Unloaded.
        Loaded += async (_, _) =>
        {
            Loc.LanguageChanged += RefreshTemplates;
            SetupLauncher.SetupClosed += OnSetupClosed;
            await RefreshAsync();
        };
        Unloaded += (_, _) =>
        {
            Loc.LanguageChanged -= RefreshTemplates;
            SetupLauncher.SetupClosed -= OnSetupClosed;
        };
    }

    private static string SamplePath => Path.Combine(AppContext.BaseDirectory, "Samples", "HelloGlass");

    private void OnSetupClosed() => _ = RefreshAsync();

    private async Task RefreshAsync()
    {
        var recent = _recent.Where(Directory.Exists).ToList();
        RecentList.ItemsSource = recent.Select(p => new RecentProject(Path.GetFileName(Path.TrimEndingDirectorySeparator(p)), p)).ToList();
        NoRecent.Visibility = recent.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        RefreshTemplates();

        ToolsInfo.Text = Loc.T("ide.start.checking");
        var found = await Task.Run(() => ToolchainCatalog.All.Where(d => d.ForIde)
            .Select(d => (Def: d, Tool: ToolchainLocator.Find(d.Id))).Where(x => x.Tool is not null).ToList());
        ToolList.ItemsSource = found.Select(x => new StartTool(x.Def.Id, x.Def.Name, x.Tool!.Version, x.Tool.Home, FileIcons.Picture(x.Def.Logo))).ToList();
        ToolsInfo.Text = found.Count == 0 ? Loc.T("ide.start.noTools") : "";
        ToolsInfo.Visibility = found.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void RefreshTemplates()
    {
        TemplateTiles.ItemsSource = Featured
            .Select(id => ProjectTemplates.All.First(t => t.Id == id))
            .Select(t => new StartTemplate(t.Id, Loc.T(t.NameKey), t.Language, Loc.T(t.DescriptionKey), FileIcons.Picture(t.Logo)))
            .ToList();
    }

    /// <summary>Logos again after the window theme changed (black logos are drawn light on Aero Dark).</summary>
    public void RefreshLogos()
    {
        SampleLogo.Source = FileIcons.Picture("python");
        RefreshTemplates();
        if (ToolList.ItemsSource is IEnumerable<StartTool> tools)
            ToolList.ItemsSource = tools.Select(t => t with
            {
                Logo = ToolchainCatalog.All.FirstOrDefault(d => d.Id == t.Id) is { } def ? FileIcons.Picture(def.Logo) : t.Logo,
            }).ToList();
    }

    private void NewProject_Click(object sender, RoutedEventArgs e) => _main.ShowNewProject(null);
    private void OpenFolder_Click(object sender, RoutedEventArgs e) => _main.BrowseFolder();
    private void OpenFile_Click(object sender, RoutedEventArgs e) => _main.BrowseFile();
    private void Instructions_Click(object sender, RoutedEventArgs e) => _main.ShowInstructions(null);
    private void Tools_Click(object sender, RoutedEventArgs e) => _main.OpenLanguagesAndTools(null);

    private void Template_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string id }) _main.ShowNewProject(id);
    }

    private void Tool_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string id }) _main.ShowInstructions(id);
    }

    private void OpenSample_Click(object sender, RoutedEventArgs e)
    {
        // Work on a copy in Documents so the installed sample stays pristine.
        string target = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), ".code 18", "HelloGlass");
        if (!Directory.Exists(target)) CopyDirectory(SamplePath, target);
        _main.OpenFolder(target);
        _main.OpenFile(Path.Combine(target, "main.py"));
    }

    private void Recent_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string path }) _main.OpenProject(path);
    }

    private static void CopyDirectory(string source, string target)
    {
        Directory.CreateDirectory(target);
        foreach (string file in Directory.GetFiles(source))
            File.Copy(file, Path.Combine(target, Path.GetFileName(file)), overwrite: false);
        foreach (string dir in Directory.GetDirectories(source))
            CopyDirectory(dir, Path.Combine(target, Path.GetFileName(dir)));
    }
}
