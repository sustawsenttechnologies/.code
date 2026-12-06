using System.ComponentModel;
using System.IO;
using System.Windows;
using Code18.Branding;
using Code18.Installer.Engine;

namespace Code18.Installer;

/// <summary>
/// .code 18 Redistributable (x64): the Runtime libraries, installed by full Setup as its own step with a licence page,
/// progress and result. In passive mode it only shows progress and closes by itself.
/// </summary>
public partial class RedistWindow : Window
{
    private readonly Payload _payload;
    private readonly string _dir;
    private readonly bool _passive;
    private bool _busy, _done;

    public RedistWindow(Payload payload, string dir, bool passive)
    {
        InitializeComponent();
        _payload = payload;
        _dir = dir;
        _passive = passive;
        string name = Loc.T("redist.name", InstallerEngine.Version);
        Title = Loc.T("redist.window", name);
        ProductText.Text = name;
        Logo.Source = IconFactory.CreateImage(Code18Icon.Runtime, 40);
        using (var s = typeof(RedistWindow).Assembly.GetManifestResourceStream("Code18.LICENSE.txt"))
            if (s is not null) LicenseBox.Text = new StreamReader(s).ReadToEnd();
        if (passive) Loaded += (_, _) => Start();
    }

    /// <summary>Shows the window; true when the libraries were installed.</summary>
    public static bool Run(Window owner, Payload payload, string dir, bool passive)
    {
        var w = new RedistWindow(payload, dir, passive);
        if (owner.IsVisible) w.Owner = owner; else w.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        w.ShowDialog();
        return w._done;
    }

    private void Agree_Changed(object sender, RoutedEventArgs e) => InstallButton.IsEnabled = AgreeBox.IsChecked == true;

    private void Install_Click(object sender, RoutedEventArgs e) => Start();

    private async void Start()
    {
        _busy = true;
        InstallButton.Visibility = Visibility.Collapsed;
        CloseButton.IsEnabled = false;
        LicensePage.Visibility = Visibility.Collapsed;
        ProgressPage.Visibility = Visibility.Visible;
        var progress = new Progress<(double Value, string File)>(p => { Bar.Value = p.Value; FileText.Text = p.File; });
        Exception? error = null;
        try { await Task.Run(() => InstallerEngine.InstallRuntime(_payload, _dir, progress, CancellationToken.None)); }
        catch (Exception ex) { error = ex; }
        _busy = false;
        _done = error is null;
        if (_done && _passive) { Close(); return; }
        ProgressPage.Visibility = Visibility.Collapsed;
        ResultPage.Visibility = Visibility.Visible;
        ResultTitle.Text = Loc.T(_done ? "redist.done" : "redist.failed");
        ResultText.Text = error?.Message ?? "";
        CloseButton.IsEnabled = true;
        CloseButton.Focus();
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    protected override void OnClosing(CancelEventArgs e)
    {
        e.Cancel = _busy;
        base.OnClosing(e);
    }
}
