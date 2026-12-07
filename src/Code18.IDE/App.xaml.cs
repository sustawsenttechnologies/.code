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
    private static readonly string PipeName = $"Code18.IDE.Open.{Environment.UserName}.{Process.GetCurrentProcess().SessionId}";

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
        string? exe = Environment.ProcessPath;
        string language = Loc.Language;
        if (exe is not null)
            _ = Task.Run(() =>
            {
                try { ShellIntegration.UpdateLanguage(exe, language); }
                catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or System.Security.SecurityException) { }
            });
    }

    private static bool SendToRunning(IReadOnlyList<string> files)
    {
        try
        {
            using var client = new NamedPipeClientStream(".", PipeName, PipeDirection.Out);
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
            try { server = new NamedPipeServerStream(PipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous); }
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
        GlassMessageBox.Show(e.Exception.Message, ".code 18", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
