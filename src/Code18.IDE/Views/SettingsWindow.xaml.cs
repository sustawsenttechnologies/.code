using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using Code18.Branding;
using Code18.Toolchains;

namespace Code18.IDE.Views;

/// <summary>Settings. One page for now: product information, licence, updates, licences and about.</summary>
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
        var parts = new List<Part>
        {
            new Part(TryFindResource("Icon.Logo") as System.Windows.Media.ImageSource, ".code 18", Loc.T("set.part.ide")),
            new Part(TryFindResource("Icon.Runtime") as System.Windows.Media.ImageSource, ".code 18 Redistributable", Loc.T("set.part.runtime")),
            new Part(IconFactory.CreateImage(Code18Icon.Setup, 32), ".code 18 Setup", Loc.T("set.part.setup")),
        };
        if (Licensing.Current != Edition.Free)
        {
            parts.Add(new Part(IconFactory.CreateImage(Code18Icon.Collate, 32), "Collate", Loc.T("set.part.collate")));
            parts.Add(new Part(IconFactory.CreateImage(Code18Icon.Vision, 32), ".vision", Loc.T("set.part.vision")));
        }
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
        foreach (var p in new FrameworkElement[] { ProductPage, LicensesPage, AboutPage }) p.Visibility = p == page ? Visibility.Visible : Visibility.Collapsed;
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
