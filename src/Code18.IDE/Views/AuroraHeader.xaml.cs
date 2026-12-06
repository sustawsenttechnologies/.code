using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Code18.IDE.Views;

/// <summary>
/// Header of the glass pop-up windows: the moving lights of Setup, an icon, a title and the caption buttons of the
/// editor window (same place, size and spacing). The window uses the same WindowChrome as the editor, so opening,
/// closing, minimizing and maximizing are animated by Windows exactly like the editor.
/// </summary>
public partial class AuroraHeader : UserControl
{
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(nameof(Title), typeof(string), typeof(AuroraHeader));
    public static readonly DependencyProperty SubtitleProperty = DependencyProperty.Register(nameof(Subtitle), typeof(string), typeof(AuroraHeader));
    public static readonly DependencyProperty GlyphProperty = DependencyProperty.Register(nameof(Glyph), typeof(string), typeof(AuroraHeader));

    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string Subtitle { get => (string)GetValue(SubtitleProperty); set => SetValue(SubtitleProperty, value); }
    public string Glyph { get => (string)GetValue(GlyphProperty); set => SetValue(GlyphProperty, value); }

    /// <summary>Shows the minimize and maximize buttons (windows that can be resized).</summary>
    public bool CanMaximize
    {
        get => MaxButton.Visibility == Visibility.Visible;
        set => MinButton.Visibility = MaxButton.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
    }

    private Window? _window;

    public AuroraHeader()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            ((Storyboard)Resources["Aurora"]).Begin(this, true);
            _window = Window.GetWindow(this);
            if (_window is null) return;
            _window.StateChanged += (_, _) => OnStateChanged();
            OnStateChanged();
        };
    }

    private void OnStateChanged()
    {
        if (_window is null) return;
        bool max = _window.WindowState == WindowState.Maximized;
        // A maximized WindowChrome window reaches past the screen by its resize border (as in the editor).
        if (_window.Content is FrameworkElement root) root.Margin = max ? new Thickness(7) : new Thickness(0);
        MaxGlyph.Data = (Geometry)FindResource(max ? "Glass.Glyph.Restore" : "Glass.Glyph.Maximize");
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) { if (_window is not null) SystemCommands.MinimizeWindow(_window); }

    private void Maximize_Click(object sender, RoutedEventArgs e)
    {
        if (_window is null) return;
        if (_window.WindowState == WindowState.Maximized) SystemCommands.RestoreWindow(_window);
        else SystemCommands.MaximizeWindow(_window);
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Window.GetWindow(this)?.Close();
}
