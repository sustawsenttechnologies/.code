using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Shell;
using Code18.Branding;

namespace Code18.IDE.Views;

/// <summary>
/// Gives a window the frame of the editor: the same WindowChrome (so Windows animates opening, closing, minimizing and
/// maximizing the same way), the glass title bar with logo and title, and the editor's caption buttons at the top edge.
/// The window's own content is placed under the title bar.
/// </summary>
public static class GlassChrome
{
    public static void Apply(Window window)
    {
        bool resizable = window.ResizeMode is ResizeMode.CanResize or ResizeMode.CanResizeWithGrip;
        if (window.ResizeMode == ResizeMode.CanResizeWithGrip) window.ResizeMode = ResizeMode.CanResize;
        WindowChrome.SetWindowChrome(window, new WindowChrome
        {
            CaptionHeight = 30,
            ResizeBorderThickness = new Thickness(resizable ? 6 : 0),
            GlassFrameThickness = new Thickness(-1),
            CornerRadius = new CornerRadius(0),
            UseAeroCaptionButtons = false,
        });

        var content = (UIElement)window.Content;
        var contentBackground = window.Background;
        window.Content = null;
        window.Background = (Brush)window.FindResource("Glass.TitleEdge");

        // ---- title bar (as in MainWindow.xaml)
        var bar = new Border { Background = (Brush)window.FindResource("Glass.TitleBackground"), Height = 30 };
        var barGrid = new Grid();
        barGrid.Children.Add(new Border { Background = (Brush)window.FindResource("Glass.TitleShine"), Height = 14, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false });
        barGrid.Children.Add(new Border { BorderBrush = (Brush)window.FindResource("Glass.TitleRim"), BorderThickness = new Thickness(0, 1, 0, 0), IsHitTestVisible = false });
        var dock = new DockPanel { LastChildFill = true };
        var logo = new Image { Source = window.TryFindResource("Icon.Logo") as ImageSource, Width = 18, Height = 18, Margin = new Thickness(9, 0, 7, 0), VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(logo, Dock.Left);
        dock.Children.Add(logo);

        var plate = new Border { Background = new SolidColorBrush(Color.FromRgb(0x17, 0x3A, 0x63)), Padding = new Thickness(0, 0, 6, 0) };
        WindowChrome.SetIsHitTestVisibleInChrome(plate, true);
        DockPanel.SetDock(plate, Dock.Right);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top };
        Path? maxGlyph = null;
        if (window.ResizeMode != ResizeMode.NoResize)
        {
            buttons.Children.Add(Caption(window, "Glass.CaptionButton", "Glass.Glyph.Minimize", "ide.window.minimize", () =>
            {
                // A dialog minimizes the whole program: its owner (and with it every owned window).
                Window top = window;
                while (top.Owner is not null) top = top.Owner;
                SystemCommands.MinimizeWindow(top);
            }, out _));
            if (resizable)
                buttons.Children.Add(Caption(window, "Glass.CaptionButton", "Glass.Glyph.Maximize", "ide.window.maximize", () =>
                {
                    if (window.WindowState == WindowState.Maximized) SystemCommands.RestoreWindow(window);
                    else SystemCommands.MaximizeWindow(window);
                }, out maxGlyph));
        }
        buttons.Children.Add(Caption(window, "Glass.CaptionCloseButton", "Glass.Glyph.Close", "ide.window.close", window.Close, out _));
        plate.Child = buttons;
        dock.Children.Add(plate);

        var title = new TextBlock { Foreground = Brushes.White, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Effect = (System.Windows.Media.Effects.Effect)window.FindResource("Glass.TextGlow") };
        title.SetBinding(TextBlock.TextProperty, new Binding(nameof(Window.Title)) { Source = window });
        dock.Children.Add(title);
        barGrid.Children.Add(dock);
        bar.Child = barGrid;

        // ---- frame
        var body = new Border { Background = contentBackground ?? Brushes.White, Child = content };
        var layout = new DockPanel();
        DockPanel.SetDock(bar, Dock.Top);
        layout.Children.Add(bar);
        layout.Children.Add(body);
        var root = new Border { BorderBrush = (Brush)window.FindResource("Glass.TitleEdge"), BorderThickness = new Thickness(1), Child = layout };
        window.Content = root;

        // A window that sizes to its content was measured with the standard Windows frame; without remeasuring,
        // that frame stays as empty white bars at the right and bottom once WindowChrome removes it.
        if (window.SizeToContent != SizeToContent.Manual)
        {
            var mode = window.SizeToContent;
            window.SourceInitialized += (_, _) =>
            {
                window.SizeToContent = SizeToContent.Manual;
                window.SizeToContent = mode;
            };
            window.ContentRendered += (_, _) => window.InvalidateMeasure();
        }

        window.StateChanged += (_, _) =>
        {
            bool max = window.WindowState == WindowState.Maximized;
            root.Margin = max ? new Thickness(7) : new Thickness(0);
            if (maxGlyph is not null) maxGlyph.Data = (Geometry)window.FindResource(max ? "Glass.Glyph.Restore" : "Glass.Glyph.Maximize");
        };
    }

    private static Button Caption(Window window, string style, string glyph, string tip, Action click, out Path path)
    {
        path = new Path { Data = (Geometry)window.FindResource(glyph), Fill = Brushes.White };
        var button = new Button { Style = (Style)window.FindResource(style), Content = path, ToolTip = Loc.T(tip) };
        button.Click += (_, _) => click();
        return button;
    }
}
