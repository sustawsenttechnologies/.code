using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using Code18.Branding;
using Code18.Toolchains;
using Microsoft.Win32;

namespace Code18.IDE.Views;

/// <summary>
/// Shown at start-up when the installation does not match the licence: Professional editions need Collate and .vision,
/// Free must not have them. It cannot be dismissed; Setup reinstalls .code 18 (with or without them) and starts it again.
/// </summary>
public partial class EditionDialog : Window
{
    private readonly string _install;
    private bool _started;

    public EditionDialog(string install, bool add)
    {
        InitializeComponent();
        _install = install;
        CollateArt.Source = IconFactory.CreateImage(Code18Icon.Collate, 40);
        VisionArt.Source = IconFactory.CreateImage(Code18Icon.Vision, 40);
        Heading.Text = Loc.T(add ? "ed.add.title" : "ed.remove.title");
        Body.Text = add ? Loc.T("ed.add.text", Licensing.LongName(Licensing.Current)) : Loc.T("ed.remove.text");
        Go.Content = Loc.T(add ? "ed.add" : "ed.remove");
    }

    /// <summary>True when the installed applications do not match the licence.</summary>
    public static bool Pending(out string install, out bool add)
    {
        install = ToolchainPaths.InstallDirectory ?? "";
        add = Licensing.Current != Edition.Free;
        if (install.Length == 0) return false;
        // Only an installed .code 18 is brought in line (not a development build).
        string ideFolder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.Combine(install, "IDE"))) + Path.DirectorySeparatorChar;
        if (!AppContext.BaseDirectory.StartsWith(ideFolder, StringComparison.OrdinalIgnoreCase)) return false;
        if (!File.Exists(Path.Combine(install, "Setup", "Code18Setup.exe"))) return false;
        bool collate = File.Exists(Path.Combine(install, "Collate", "Collate.exe")), vision = File.Exists(Path.Combine(install, "Vision", "Vision.exe"));
        return add ? !(collate && vision) : collate || vision;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        e.Cancel = !_started;   // there is no way around it
        base.OnClosing(e);
    }

    private void Go_Click(object sender, RoutedEventArgs e)
    {
        var psi = new ProcessStartInfo(Path.Combine(_install, "Setup", "Code18Setup.exe")) { UseShellExecute = true, WorkingDirectory = Path.GetTempPath() };
        foreach (string a in new[] { "/ide", "/passive", "/relaunch", "/lang=" + Loc.Language, "/dir", _install }) psi.ArgumentList.Add(a);
        if (!new[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.CommonDesktopDirectory }
                .Any(f => File.Exists(Path.Combine(Environment.GetFolderPath(f), ".code 18.lnk")))) psi.ArgumentList.Add("/nodesktop");
        using (var machine = Registry.LocalMachine.OpenSubKey(@"Software\code18\Setup"))
            if (machine?.GetValue("InstallDir") is string d && string.Equals(d, _install, StringComparison.OrdinalIgnoreCase)) psi.ArgumentList.Add("/allusers");
        try
        {
            Process.Start(psi);
        }
        catch (Win32Exception ex)
        {
            MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }
        _started = true;
        DialogResult = true;
    }
}
