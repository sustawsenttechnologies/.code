using System.IO;
using System.Windows;
using System.Windows.Threading;
using Code18.Branding;

namespace Code18.IDE;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnUnhandled;
        // The language chosen in Setup or in Tools > Display Language; otherwise the closest match to Windows.
        Loc.ApplySavedOrSystem();
        // After a licence change: Setup adds or removes Collate before .code 18 can be used again.
        if (Views.EditionDialog.Pending(out string install, out bool add))
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            new Views.EditionDialog(install, add).ShowDialog();
            Shutdown();
            return;
        }
        var window = new MainWindow();
        MainWindow = window;
        window.Show();
        foreach (string arg in e.Args)
        {
            if (Directory.Exists(arg)) window.OpenFolder(arg);
            else if (File.Exists(arg)) window.OpenFile(arg);
        }
    }

    private static void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(e.Exception.Message, ".code 18", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
