using System.IO;
using System.Windows;
using System.Windows.Threading;
using Code18.Branding;
using Code18.IDE.Views;

namespace Code18.IDE;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnUnhandled;
        // The language chosen in Setup or in Tools > Display Language; otherwise the closest match to Windows.
        Loc.ApplySavedOrSystem();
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
        GlassMessageBox.Show(e.Exception.Message, ".code 18", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
