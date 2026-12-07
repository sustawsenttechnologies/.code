using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using Code18.Branding;
using Code18.Toolchains;

namespace Code18.IDE.Views;

/// <summary>Settings: product information (with licences and about), display language and updates.</summary>
public partial class SettingsWindow : Window
{
    private sealed record LicenseEntry(string Name, string Kind, string Text);
    private sealed record Fact(string Key, string Value);
    private sealed record Tool(string Name, System.Windows.Media.ImageSource? Logo);

    private static Version AppVersion => typeof(SettingsWindow).Assembly.GetName().Version ?? new Version(18, 0);

    private sealed record Part(System.Windows.Media.ImageSource? Icon, string Name, string Desc);

    public SettingsWindow()
    {
        InitializeComponent();
        GlassChrome.Apply(this);
        var parts = new List<Part>
        {
            new Part(TryFindResource("Icon.Logo") as System.Windows.Media.ImageSource, ".code 18", Loc.T("set.part.ide")),
            new Part(IconFactory.CreateImage(Code18Icon.Setup, 32), ".code 18 Setup", Loc.T("set.part.setup")),
        };
        ProgramsList.ItemsSource = parts;
        Refresh();
    }

    private void Refresh()
    {
        var edition = Licensing.Current;
        var ends = Licensing.SupportEnds(edition);
        LicenseLine.Text = Loc.T("set.license", Licensing.LongName(edition));
        FactsList.ItemsSource = new List<Fact>
        {
            new(Loc.T("set.fact.version"), $"{AppVersion.ToString(3)} ({BuildDate.ToString("d", Loc.Culture)})"),
            new(Loc.T("set.fact.support"), ends is { } d ? d.ToString("d MMMM yyyy", Loc.Culture) : Loc.T("set.lic.supportFree")),
            new(Loc.T("set.fact.status"), Loc.T(Licensing.IsActive ? "set.status.active" : "set.status.inactive")),
        };
    }

    private static DateTime BuildDate => File.GetLastWriteTime(typeof(SettingsWindow).Assembly.Location);

    // ---------------------------------------------------------------- licence

    private void Activate_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new ActivateDialog { Owner = this };
        if (dlg.ShowDialog() != true) return;
        // The new edition is loaded when the application starts again.
        if (Owner is { } main) { Close(); Licensing.Restart(main); }
        else Refresh();
    }

    // ---------------------------------------------------------------- pages

    private void ShowPage(FrameworkElement page)
    {
        foreach (var p in new FrameworkElement[] { ProductPage, LicensesPage, AboutPage, LanguagePage, ThemesPage, UpdatesPage }) p.Visibility = p == page ? Visibility.Visible : Visibility.Collapsed;
    }

    // ---------------------------------------------------------------- themes

    private bool _fillingThemes;

    private void FillThemes()
    {
        if (Owner is not MainWindow main) return;
        _fillingThemes = true;
        foreach (RadioButton r in WindowThemes.Children) r.IsChecked = r.Uid == main.DockThemeName;
        foreach (RadioButton r in EditorThemes.Children) r.IsChecked = r.Uid == main.EditorThemeName;
        _fillingThemes = false;
    }

    private void WindowTheme_Checked(object sender, RoutedEventArgs e)
    {
        if (!_fillingThemes && Owner is MainWindow main && sender is RadioButton r) main.ApplyDockTheme(r.Uid);
    }

    private void EditorTheme_Checked(object sender, RoutedEventArgs e)
    {
        if (!_fillingThemes && Owner is MainWindow main && sender is RadioButton r) main.SetEditorTheme(r.Uid);
    }

    private void Nav_Checked(object sender, RoutedEventArgs e)
    {
        if (ProductPage is null) return;   // raised while the window is still being built
        if (sender == NavLanguage) { FillLanguage(); ShowPage(LanguagePage); }
        else if (sender == NavThemes) { FillThemes(); ShowPage(ThemesPage); }
        else if (sender == NavUpdates) { FillUpdates(); ShowPage(UpdatesPage); }
        else ShowPage(ProductPage);
    }

    // ---------------------------------------------------------------- language

    private sealed record LangChip(string Name, string English, string State, System.Windows.Media.Brush StateColor, System.Windows.Media.Brush Border);

    private void FillLanguage()
    {
        var current = LanguageCatalog.Get(Loc.Language) ?? LanguageCatalog.Get(LanguageCatalog.Default)!;
        LangName.Text = current.NativeName;
        LangEnglish.Text = current.EnglishName;
        var installed = Loc.Available().Select(l => l.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
        int ready = LanguageCatalog.All.Count(l => LanguageCatalog.IsTranslated(l.Code));
        LangSummary.Text = Loc.T("set.lang.summary", installed.Count, ready, LanguageCatalog.All.Count);

        System.Windows.Media.Brush Brush(string hex) => (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString(hex)!;
        var brand = Brush("#FF1C6FB5");
        var line = Brush("#FFD6D6D6");
        LangList.ItemsSource = LanguageCatalog.All
            .OrderBy(l => installed.Contains(l.Code) ? 0 : LanguageCatalog.IsTranslated(l.Code) ? 1 : 2)
            .Select(l =>
            {
                bool isCurrent = l.Code == current.Code;
                var (state, color) = isCurrent ? (Loc.T("set.lang.state.current"), brand)
                    : installed.Contains(l.Code) ? (Loc.T("set.lang.state.installed"), Brush("#FF2E7D32"))
                    : LanguageCatalog.IsTranslated(l.Code) ? (Loc.T("set.lang.state.setup"), Brush("#FF5A5A5A"))
                    : (Loc.T("set.lang.state.planned"), Brush("#FF9A9A9A"));
                return new LangChip(l.NativeName, l.EnglishName + "  ·  " + l.Code, state, color, isCurrent ? brand : line);
            }).ToList();
    }

    private void LanguagePage_Click(object sender, RoutedEventArgs e) => OpenSetup(languages: true);

    /// <summary>Translations are made on GitHub: the guide lists every language with its progress and edit links.</summary>
    private void Translate_Click(object sender, RoutedEventArgs e) => OpenUrl($"https://github.com/{Repository}/blob/main/TRANSLATING.md");

    // ---------------------------------------------------------------- updates

    private static string Repository =>
        typeof(SettingsWindow).Assembly.GetCustomAttributes(typeof(System.Reflection.AssemblyMetadataAttribute), false)
            .OfType<System.Reflection.AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == "UpdateRepository")?.Value is { Length: > 0 } r ? r : "sustawsenttechnologies/.code";

    private void FillUpdates()
    {
        UpdVersion.Text = Loc.T("set.version", AppVersion.ToString(3), BuildDate.ToString("d", Loc.Culture));
        UpdFacts.ItemsSource = new List<Fact>
        {
            new(Loc.T("set.upd.fact.installed"), AppVersion.ToString(3)),
            new(Loc.T("set.upd.fact.source"), "github.com/" + Repository),
            new(Loc.T("set.upd.fact.setup"), SetupLauncher.FindSetup() is { } s ? s : Loc.T("set.upd.setupMissing")),
        };
    }

    private void CheckUpdates_Click(object sender, RoutedEventArgs e) => OpenSetup(update: true);

    /// <summary>"Change installation": a small chooser like the one of Windows, with two ways to change .code 18.</summary>
    private void Modify_Click(object sender, RoutedEventArgs e)
    {
        var window = new Window
        {
            Title = Loc.T("set.upd.modify"),
            Owner = this,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ShowInTaskbar = false,
            ResizeMode = ResizeMode.NoResize,
            SizeToContent = SizeToContent.WidthAndHeight,
            Background = System.Windows.Media.Brushes.White,
            FontFamily = (System.Windows.Media.FontFamily)FindResource("Glass.UiFont"),
            FontSize = 13,
            UseLayoutRounding = true,
            SnapsToDevicePixels = true,
        };
        System.Windows.Media.TextOptions.SetTextFormattingMode(window, System.Windows.Media.TextFormattingMode.Display);
        int choice = 0;
        var tiles = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 18, 0, 0) };
        void Add(int value, string glyph, string title, string desc)
        {
            var tile = new Button { Style = (Style)FindResource("Tile"), Tag = glyph, Width = 190, Height = 130,
                                    Content = new TextBlock { Text = Loc.T(title), TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center } };
            tile.Click += (_, _) => { choice = value; window.Close(); };
            var column = new StackPanel { Width = 190, Margin = new Thickness(0, 0, value == 1 ? 20 : 0, 0) };
            column.Children.Add(tile);
            column.Children.Add(new TextBlock { Style = (Style)FindResource("TileDesc"), Text = Loc.T(desc) });
            tiles.Children.Add(column);
        }
        Add(1, "", "set.change.tools", "set.change.tools.desc");
        Add(2, "", "set.change.repair", "set.change.repair.desc");

        var body = new StackPanel { Margin = new Thickness(28, 22, 28, 24) };
        body.Children.Add(new TextBlock { Text = Loc.T("set.change.title"), FontSize = 20, FontWeight = FontWeights.Light, Foreground = (System.Windows.Media.Brush)FindResource("Ink") });
        body.Children.Add(new TextBlock { Text = Loc.T("set.change.subtitle"), Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x76, 0x76, 0x76)), Margin = new Thickness(0, 4, 0, 0), TextWrapping = TextWrapping.Wrap, MaxWidth = 400, HorizontalAlignment = HorizontalAlignment.Left });
        body.Children.Add(tiles);
        var cancel = new Button { Content = Loc.T("ide.cancel"), MinWidth = 96, IsCancel = true, HorizontalAlignment = HorizontalAlignment.Right, Style = (Style)FindResource("Glass.Button") };
        cancel.Click += (_, _) => window.Close();
        var footer = new Border { Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xF0, 0xF3, 0xF7)), BorderBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xDC, 0xE4, 0xEE)), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(24, 12, 24, 12), Child = cancel };
        var layout = new DockPanel();
        DockPanel.SetDock(footer, Dock.Bottom);
        layout.Children.Add(footer);
        layout.Children.Add(body);
        window.Content = layout;
        GlassChrome.Apply(window);
        window.ShowDialog();
        if (choice == 1) OpenSetup();
        else if (choice == 2) OpenSetup(repair: true);
    }

    private void ReleaseNotes_Click(object sender, RoutedEventArgs e) => new ChangelogWindow { Owner = this }.ShowDialog();

    private void OpenSetup(bool languages = false, bool update = false, bool repair = false)
    {
        if (!SetupLauncher.Open(languages: languages, update: update, repair: repair))
            GlassMessageBox.Show(this, Loc.T("ide.setup.missing"), ".code 18", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private static void OpenUrl(string url)
    {
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true }); }
        catch (System.ComponentModel.Win32Exception) { }
    }

    private void Back_Click(object sender, RoutedEventArgs e) => ShowPage(ProductPage);

    private void Licenses_Click(object sender, RoutedEventArgs e)
    {
        if (LicenseList.Items.Count == 0)
        {
            var list = new List<LicenseEntry>();
            var edition = Licensing.Current;
            list.Add(new LicenseEntry(Loc.T("set.lic.yours"), Licensing.Name(edition), YourLicense(edition)));
            if (ReadLegal("LICENSE.txt") is { } mit) list.Add(new LicenseEntry(".code 18 (2018)", "MIT License", mit));
            if (ReadLegal("THIRD-PARTY-NOTICES.txt") is { } notices) list.AddRange(ParseNotices(notices));
            LicenseList.ItemsSource = list;
            LicenseList.SelectedIndex = 0;
        }
        ShowPage(LicensesPage);
    }

    private void LicenseList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        LicenseText.Text = (LicenseList.SelectedItem as LicenseEntry)?.Text ?? "";
        LicenseText.ScrollToHome();
    }

    private static string YourLicense(Edition edition)
    {
        var ends = Licensing.SupportEnds(edition);
        var lines = new List<string>
        {
            ".code 18 (2018) " + Licensing.Name(edition),
            "",
            Loc.T("set.lic.edition", Licensing.Name(edition)),
            Loc.T("set.lic.key", Licensing.ActiveKey is { } k ? Licensing.Mask(k) : Loc.T("set.lic.noKey")),
            Loc.T("set.lic.status", Loc.T(Licensing.IsActive ? "set.status.active" : "set.status.inactive")),
            Loc.T("set.lic.support", ends is { } d ? d.ToString("d MMMM yyyy", Loc.Culture) : Loc.T("set.lic.supportFree")),
            Loc.T("set.lic.only"),
            "",
            Loc.T("set.lic.owned"),
        };
        lines.AddRange(Licensing.OwnedKeys.Select(key => Licensing.Mask(key) + "  " + Licensing.Name(Licensing.Check(key)!.Value)));
        if (Licensing.OwnedKeys.Count == 0) lines.Add("  -");
        lines.Add("");
        lines.Add(Loc.T("set.lic.terms"));
        return string.Join(Environment.NewLine, lines);
    }

    private static string? ReadLegal(string file) =>
        new[] { AppContext.BaseDirectory, Path.Combine(AppContext.BaseDirectory, ".."), Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..") }
            .Select(d => Path.GetFullPath(Path.Combine(d, file))).Where(File.Exists).Select(File.ReadAllText).FirstOrDefault();

    /// <summary>THIRD-PARTY-NOTICES.txt: an overview, then sections framed by "=====" lines (name, version, licence).</summary>
    private static IEnumerable<LicenseEntry> ParseNotices(string text)
    {
        var lines = text.Replace("\r\n", "\n").Split('\n');
        var rules = Enumerable.Range(0, lines.Length).Where(i => lines[i].StartsWith("=====", StringComparison.Ordinal)).ToList();
        if (rules.Count < 2) { yield return new LicenseEntry(Loc.T("set.lic.thirdParty"), "", text); yield break; }
        yield return new LicenseEntry(Loc.T("set.lic.thirdParty"), Loc.T("set.lic.overview"), string.Join('\n', lines[..rules[0]]).Trim());
        for (int r = 0; r + 1 < rules.Count; r += 2)
        {
            var header = lines[(rules[r] + 1)..rules[r + 1]];
            // An appendix quotes other notices verbatim (with their own rules): it runs to the end.
            bool appendix = header.FirstOrDefault()?.StartsWith("APPENDIX", StringComparison.Ordinal) == true;
            int end = !appendix && r + 2 < rules.Count ? rules[r + 2] : lines.Length;
            string kind = header.FirstOrDefault(h => h.StartsWith("License:", StringComparison.Ordinal))?[8..].Split(" - ")[0].Split(" — ")[0].Split(" (package")[0].Trim() ?? "";
            yield return new LicenseEntry(header.FirstOrDefault()?.Trim() ?? "", kind,
                string.Join('\n', header) + "\n\n" + string.Join('\n', lines[(rules[r + 1] + 1)..end]).Trim());
            if (appendix) yield break;
        }
    }

    public void ShowAbout() => About_Click(this, new RoutedEventArgs());

    private void About_Click(object sender, RoutedEventArgs e)
    {
        if (AboutFacts.Items.Count == 0)
        {
            var edition = Licensing.Current;
            AboutEdition.Text = Loc.T("set.version", AppVersion.ToString(3), BuildDate.ToString("d", Loc.Culture)) + "   ·   " + Licensing.Name(edition);
            AboutFacts.ItemsSource = new List<Fact>
            {
                new(Loc.T("set.fact.edition"), Licensing.Name(edition)),
                new(Loc.T("set.fact.version"), typeof(SettingsWindow).Assembly.GetName().Version?.ToString() ?? ""),
                new(Loc.T("set.fact.built"), BuildDate.ToString("f", Loc.Culture)),
                new(Loc.T("set.fact.runtime"), RuntimeInformation.FrameworkDescription),
                new(Loc.T("set.fact.os"), RuntimeInformation.OSDescription + " (" + RuntimeInformation.OSArchitecture + ")"),
                new(Loc.T("set.fact.display"), LanguageCatalog.Get(Loc.Language)?.NativeName ?? Loc.Language),
                new(Loc.T("set.fact.folder"), AppContext.BaseDirectory.TrimEnd('\\')),
                new(Loc.T("set.fact.tools"), ToolchainPaths.Root),
            };
            AboutTools.ItemsSource = ToolchainCatalog.All.Where(t => t.ForIde).Select(t => new Tool(t.Name, Logos.Get(t.Logo))).ToList();
            CopyrightText.Text = Loc.T("set.about.copyright");
        }
        ShowPage(AboutPage);
    }
}
