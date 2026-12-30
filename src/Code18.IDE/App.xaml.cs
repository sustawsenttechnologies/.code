﻿using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Windows;
using System.Windows.Threading;
using Code18.Branding;
using Code18.IDE.Views;

namespace Code18.IDE;

public partial class App : Application
{
    /// <summary>Files sent by "Open in .code 18" or "Open with" go to the window that is already open (one per user session).</summary>
    private static readonly string PipeName = $"Code18LTS.IDE.Open.{Environment.UserName}.{Process.GetCurrentProcess().SessionId}";

    /// <summary>Opened with a double-click, the editor starts in the folder of the file: no DLL is taken from there.</summary>
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void SearchLibrariesInOwnFoldersOnly() => Code18.Toolchains.LibrarySearch.ProgramAndWindows();

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnUnhandled;

        // Only files are handed over; a folder opens in a window of its own, as a new project.
        var files = e.Args.Where(File.Exists).Select(Path.GetFullPath).ToList();
        if (files.Count > 0 && files.Count == e.Args.Length && SendToRunning(files))
        {
            Shutdown();
            return;
        }

        // The language chosen in Setup or in Tools > Display Language; otherwise the closest match to Windows.
        Loc.ApplySavedOrSystem();
        // Tool tips of the docking panels (Auto Hide, Close, Window Position) in the display language, where
        // AvalonDock has a translation; the panel and tab menus come from the .code 18 language packs.
        AvalonDock.Properties.Resources.Culture = Loc.Culture;
        var window = new MainWindow();
        MainWindow = window;
        window.Show();
        foreach (string arg in e.Args)
        {
            if (Directory.Exists(arg)) window.OpenFolder(arg);
            else if (File.Exists(arg)) window.OpenFile(arg);
        }
        _ = ListenAsync(window);

        // "Open in .code 18" in Explorer follows the display language (it changes when .code 18 starts again).
        // An installed IDE also puts the Explorer commands back when they are missing.
        string? exe = Environment.ProcessPath;
        string language = Loc.Language;
        string description = Loc.T("setup.reg.source");
        string textDescription = Loc.T("setup.reg.txt18");
        if (exe is not null)
            _ = Task.Run(() =>
            {
                // Build Tools find the languages of LTS again after a regular .code 18 was removed.
                try
                {
                    using var state = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(Code18.Toolchains.Edition.SetupStatePath);
                    if (state?.GetValue("InstallDir") is string dir && Directory.Exists(dir)) Code18.Toolchains.Edition.LinkBuildTools(Microsoft.Win32.Registry.CurrentUser, dir);
                }
                catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or System.Security.SecurityException) { }
                try { ShellIntegration.EnsureForCurrentUser(exe, language, description, textDescription); }
                catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or System.Security.SecurityException) { }
            });
    }

    private static bool SendToRunning(IReadOnlyList<string> files)
    {
        try
        {
            using var client = new NamedPipeClientStream(".", PipeName, PipeDirection.Out, PipeOptions.CurrentUserOnly);
            client.Connect(400);
            AllowSetForegroundWindow(-1);   // this process was started by Explorer: let the open window come to the front
            byte[] data = Encoding.UTF8.GetBytes(string.Join("\n", files));
            client.Write(data);
            client.Flush();
            return true;
        }
        catch (Exception ex) when (ex is TimeoutException or IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Receives the files of later starts and opens them in this window. Only the first window listens.</summary>
    private async Task ListenAsync(MainWindow window)
    {
        while (true)
        {
            NamedPipeServerStream server;
            try { server = new NamedPipeServerStream(PipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly); }
            catch (IOException) { return; }   // another window already listens
            using (server)
            {
                string text;
                try
                {
                    await server.WaitForConnectionAsync();
                    using var reader = new StreamReader(server, Encoding.UTF8);
                    text = await reader.ReadToEndAsync();
                }
                catch (IOException) { continue; }
                var paths = text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(File.Exists).ToList();
                if (paths.Count == 0) continue;
                await Dispatcher.InvokeAsync(() =>
                {
                    foreach (string path in paths) window.OpenFile(path);
                    if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
                    window.Activate();
                    window.Topmost = true;
                    window.Topmost = false;
                    window.Focus();
                });
            }
        }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool AllowSetForegroundWindow(int processId);

    private static void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        GlassMessageBox.Show(e.Exception.Message, Code18.Toolchains.Edition.Product, MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
