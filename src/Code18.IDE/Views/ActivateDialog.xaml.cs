using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Code18.Branding;

namespace Code18.IDE.Views;

/// <summary>Enter a 25-character product key, or switch to a licence already activated on this computer (or Free).</summary>
public partial class ActivateDialog : Window
{
    public sealed class Owned(string? key) : INotifyPropertyChanged
    {
        private bool _selected;
        public string? Key { get; } = key;
        public Edition Edition { get; } = Licensing.Check(key) ?? Edition.Free;
        public string Name => Licensing.Name(Edition);
        public string Masked => Key is null ? "" : Licensing.Mask(Key);
        public string Note => Key == Licensing.ActiveKey ? Loc.T("act.inUse") : "";
        public bool Selected { get => _selected; set { _selected = value; PropertyChanged?.Invoke(this, new(nameof(Selected))); } }
        public event PropertyChangedEventHandler? PropertyChanged;
    }

    private readonly List<Owned> _owned;
    private bool _formatting;

    public ActivateDialog()
    {
        InitializeComponent();
        GlassChrome.Apply(this);
        _owned = [new Owned(null), .. Licensing.OwnedKeys.Select(k => new Owned(k))];
        OwnedList.ItemsSource = _owned;
        Loaded += (_, _) => KeyBox.Focus();
    }

    /// <summary>The choice: a valid typed key, else the selected owned licence; null when nothing usable is chosen.</summary>
    private (string? Key, Edition Edition)? Choice =>
        Licensing.Check(KeyBox.Text) is { } typed ? (Licensing.Format(KeyBox.Text), typed)
        : _owned.FirstOrDefault(o => o.Selected) is { } o ? (o.Key, o.Edition) : null;

    private void KeyBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_formatting) return;
        _formatting = true;
        // Groups of five, separated by hyphens, as the key is typed or pasted.
        string raw = Licensing.Normalize(KeyBox.Text);
        if (raw.Length > 25) raw = raw[..25];
        string formatted = Licensing.Format(raw);
        if (formatted != KeyBox.Text)
        {
            KeyBox.Text = formatted;
            KeyBox.CaretIndex = formatted.Length;
        }
        _formatting = false;

        KeyHint.Visibility = raw.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (raw.Length > 0) foreach (var o in _owned) o.Selected = false;
        if (raw.Length < 25)
        {
            KeyStatus.Text = raw.Length == 0 ? "" : Loc.T("act.count", raw.Length);
            KeyStatus.Foreground = Brushes.Gray;
        }
        else if (Licensing.Check(raw) is { } edition)
        {
            KeyStatus.Text = Loc.T("act.valid", Licensing.Name(edition));
            KeyStatus.Foreground = new SolidColorBrush(Color.FromRgb(0x2E, 0x7D, 0x32));
        }
        else
        {
            KeyStatus.Text = Loc.T("act.invalid");
            KeyStatus.Foreground = new SolidColorBrush(Color.FromRgb(0xB4, 0x26, 0x2C));
        }
        OkButton.IsEnabled = Choice is not null;
    }

    private void Owned_Checked(object sender, RoutedEventArgs e)
    {
        if (KeyBox.Text.Length > 0) KeyBox.Clear();
        OkButton.IsEnabled = Choice is not null;
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (Choice is not { } choice) return;
        if (choice.Key == Licensing.ActiveKey)
        {
            DialogResult = false;
            return;
        }
        string from = Licensing.Name(Licensing.Current), to = Licensing.Name(choice.Edition);
        if (GlassMessageBox.Show(this, Loc.T("act.confirm", from, to), Title, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
            return;
        Licensing.Activate(choice.Key);
        DialogResult = true;
    }
}
