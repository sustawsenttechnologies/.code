using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Code18.Branding;

namespace Code18.IDE.Views;

/// <summary>Message box in the frame of the editor (replaces the Windows MessageBox in .code 18).</summary>
public static class GlassMessageBox
{
    public static MessageBoxResult Show(string text, string caption, MessageBoxButton buttons = MessageBoxButton.OK,
                                        MessageBoxImage image = MessageBoxImage.None) =>
        Show(Application.Current?.MainWindow is { IsVisible: true } w ? w : null, text, caption, buttons, image);

    public static MessageBoxResult Show(Window? owner, string text, string caption, MessageBoxButton buttons = MessageBoxButton.OK,
                                        MessageBoxImage image = MessageBoxImage.None, MessageBoxResult defaultResult = MessageBoxResult.None)
    {
        var result = buttons is MessageBoxButton.OK ? MessageBoxResult.OK
            : buttons is MessageBoxButton.YesNo ? MessageBoxResult.No : MessageBoxResult.Cancel;
        var window = new Window
        {
            Title = caption,
            Owner = owner,
            WindowStartupLocation = owner is null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner,
            ShowInTaskbar = owner is null,
            ResizeMode = ResizeMode.NoResize,
            SizeToContent = SizeToContent.WidthAndHeight,
            MinWidth = 380,
            MaxWidth = 560,
            Background = Brushes.White,
            FontFamily = (FontFamily)Application.Current!.FindResource("Glass.UiFont"),
            FontSize = 13,
            UseLayoutRounding = true,
            SnapsToDevicePixels = true,
        };
        TextOptions.SetTextFormattingMode(window, TextFormattingMode.Display);

        // The glossy icons of the editor (error list, toolbar), at the size of the Windows message box icons.
        string? iconKey = image switch
        {
            MessageBoxImage.Error => "Icon.Error",
            MessageBoxImage.Warning => "Icon.Warning",
            MessageBoxImage.Question => "Icon.Help",
            MessageBoxImage.Information => "Icon.Info",
            _ => null,
        };

        var message = new DockPanel { Margin = new Thickness(24, 22, 30, 24) };
        if (iconKey is not null && Application.Current.TryFindResource(iconKey) is ImageSource source)
        {
            var icon = new Image { Source = source, Width = 32, Height = 32, Margin = new Thickness(0, 0, 18, 0), VerticalAlignment = VerticalAlignment.Center };
            RenderOptions.SetBitmapScalingMode(icon, BitmapScalingMode.HighQuality);
            DockPanel.SetDock(icon, Dock.Left);
            message.Children.Add(icon);
        }        message.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Foreground = new SolidColorBrush(Color.FromRgb(0x2B, 0x33, 0x40)), LineHeight = 20, VerticalAlignment = VerticalAlignment.Center });

        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var choices = buttons switch
        {
            MessageBoxButton.OKCancel => new[] { (MessageBoxResult.OK, "dlg.ok"), (MessageBoxResult.Cancel, "ide.cancel") },
            MessageBoxButton.YesNo => new[] { (MessageBoxResult.Yes, "dlg.yes"), (MessageBoxResult.No, "dlg.no") },
            MessageBoxButton.YesNoCancel => new[] { (MessageBoxResult.Yes, "dlg.yes"), (MessageBoxResult.No, "dlg.no"), (MessageBoxResult.Cancel, "ide.cancel") },
            _ => new[] { (MessageBoxResult.OK, "dlg.ok") },
        };
        var preferred = defaultResult != MessageBoxResult.None ? defaultResult : choices[0].Item1;
        foreach (var (value, key) in choices)
        {
            bool isDefault = value == preferred;
            var b = new Button
            {
                Content = Loc.T(key),
                MinWidth = 96,
                Margin = new Thickness(8, 0, 0, 0),
                Style = (Style)Application.Current.FindResource(isDefault ? "Glass.AccentButton" : "Glass.Button"),
                IsDefault = isDefault,
                IsCancel = value is MessageBoxResult.Cancel || (buttons is MessageBoxButton.OK or MessageBoxButton.YesNo && value == choices[^1].Item1),
            };
            b.Click += (_, _) => { result = value; window.Close(); };
            row.Children.Add(b);
        }
        var footer = new Border { Background = new SolidColorBrush(Color.FromRgb(0xF0, 0xF3, 0xF7)), BorderBrush = new SolidColorBrush(Color.FromRgb(0xDC, 0xE4, 0xEE)), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(24, 12, 24, 12), Child = row };

        var layout = new DockPanel();
        DockPanel.SetDock(footer, Dock.Bottom);
        layout.Children.Add(footer);
        layout.Children.Add(message);
        window.Content = layout;
        GlassChrome.Apply(window);
        window.ShowDialog();
        return result;
    }
}
