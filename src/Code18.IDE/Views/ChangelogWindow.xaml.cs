using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;
using Code18.Branding;

namespace Code18.IDE.Views;

/// <summary>Every release of .code 18 LTS and the regular versions it is based on, read from the CHANGELOG.md built into the IDE.</summary>
public partial class ChangelogWindow : Window
{
    public sealed record Entry(string Version, string Note, FrameworkElement Target);

    private static readonly Brush Ink = Brushes.Black;
    private static readonly Brush Heading = new SolidColorBrush(Color.FromRgb(0x1B, 0x3A, 0x60));
    private static readonly Brush Muted = new SolidColorBrush(Color.FromRgb(0x5A, 0x7F, 0xA8));
    private static readonly Brush Rule = new SolidColorBrush(Color.FromRgb(0xDC, 0xE4, 0xEE));
    private static readonly Brush CodeBack = new SolidColorBrush(Color.FromRgb(0xEA, 0xF0, 0xF7));

    public ChangelogWindow()
    {
        InitializeComponent();
        string current = Code18.Toolchains.Edition.TextOf(typeof(ChangelogWindow).Assembly);

        var entries = new List<Entry>();
        int bullets = 0;
        StackPanel? body = null;
        foreach (string raw in ReadChangelog().Split('\n'))
        {
            string line = raw.TrimEnd('\r');
            if (line.StartsWith("## "))
            {
                string version = line[3..].Trim();
                // "18.1.23 LTS"; the regular versions LTS is based on follow without LTS ("18.1.23").
                bool lts = version.Contains(' ' + Code18.Toolchains.Edition.ShortName, StringComparison.Ordinal);
                bool installed = lts && version.Split(' ')[0] == current;
                var section = new StackPanel { Margin = new Thickness(0, 22, 0, 0) };
                var head = new DockPanel { LastChildFill = false };
                head.Children.Add(new TextBlock { Text = version, FontSize = 22, FontWeight = FontWeights.Light, Foreground = Heading });
                if (installed)
                    head.Children.Add(new TextBlock { Text = Loc.T("chg.installed"), Foreground = Muted, Margin = new Thickness(14, 0, 0, 3), VerticalAlignment = VerticalAlignment.Bottom });
                section.Children.Add(head);
                section.Children.Add(new Border { Height = 1, Background = Rule, Margin = new Thickness(0, 8, 0, 6) });
                body = new StackPanel();
                section.Children.Add(body);
                Sections.Children.Add(section);
                entries.Add(new Entry(version, installed ? Loc.T("chg.installed") : "", section));
            }
            else if (body is not null && line.StartsWith("- "))
            {
                body.Children.Add(Bullet(line[2..].Trim()));
                bullets++;
            }
        }

        VersionList.ItemsSource = entries;
        VersionList.SelectedIndex = 0;
        Header.Subtitle = Loc.T("chg.subtitle", entries.Count, bullets);
        Footer.Text = Loc.T("chg.footer", $"{current} {Code18.Toolchains.Edition.ShortName}");
    }

    private static FrameworkElement Bullet(string text)
    {
        var grid = new Grid { Margin = new Thickness(0, 6, 0, 0) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(20) });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.Children.Add(new Ellipse { Width = 6, Height = 6, Fill = Ink, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(2, 7, 0, 0), HorizontalAlignment = HorizontalAlignment.Left });
        var tb = new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = Ink, LineHeight = 20 };
        // `code` spans keep their monospace look.
        foreach (var (part, i) in Regex.Split(text, "`").Select((p, i) => (p, i)))
        {
            if (part.Length == 0) continue;
            tb.Inlines.Add(i % 2 == 1
                ? new Run(part) { FontFamily = new FontFamily("Consolas"), Background = CodeBack }
                : new Run(part));
        }
        Grid.SetColumn(tb, 1);
        grid.Children.Add(tb);
        return grid;
    }

    private static string ReadChangelog()
    {
        using var s = typeof(ChangelogWindow).Assembly.GetManifestResourceStream("Code18.Changelog.md");
        if (s is null) return "";
        using var r = new StreamReader(s);
        return r.ReadToEnd();
    }

    private bool _syncing;
    private List<Entry> Entries => (List<Entry>)VersionList.ItemsSource;

    private void VersionList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_syncing || VersionList.SelectedItem is not Entry entry) return;
        var p = entry.Target.TransformToAncestor(Sections).Transform(new Point(0, 0));
        _syncing = true;
        Scroller.ScrollToVerticalOffset(p.Y);
        Dispatcher.BeginInvoke(() => _syncing = false, System.Windows.Threading.DispatcherPriority.Background);
    }

    /// <summary>The marker follows the version at the top of the visible text.</summary>
    private void Scroller_ScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (_syncing || VersionList.ItemsSource is null || !IsLoaded) return;
        Entry? current = null;
        foreach (var entry in Entries)
        {
            double y = entry.Target.TransformToAncestor(Sections).Transform(new Point(0, 0)).Y;
            if (y <= Scroller.VerticalOffset + 40) current = entry; else break;
        }
        current ??= Entries.FirstOrDefault();
        if (Scroller.VerticalOffset >= Scroller.ScrollableHeight - 1 && Scroller.ScrollableHeight > 0 && VersionList.SelectedItem is Entry sel
            && Entries.IndexOf(sel) > Entries.IndexOf(current!)) return;   // a short last section cannot reach the top
        _syncing = true;
        VersionList.SelectedItem = current;
        _syncing = false;
    }
}
