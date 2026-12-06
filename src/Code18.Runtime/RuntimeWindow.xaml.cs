using System.Collections.Concurrent;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Code18.Branding;
using Code18.Format;
using Code18.Runtime.Core;
using Code18.Toolchains;
using Microsoft.Win32;

namespace Code18.Runtime;

public partial class RuntimeWindow : Window
{
    private readonly ConcurrentQueue<string> _pending = new();
    private readonly DispatcherTimer _flush;
    private RunSession? _session;
    private string? _file;
    private string[] _args;
    private RuntimeNotFoundException? _missing;

    /// <summary>
    /// Window programs (Windows Forms, WPF, Electron) start without this window. It stays hidden while the program
    /// runs and appears only if the program fails, so its error output is not lost.
    /// </summary>
    public bool StartedHidden { get; private set; }

    public RuntimeWindow(RunSession? session, string? file, string[] args, EarlyOutput? early, Exception? startError)
    {
        InitializeComponent();
        _args = args;
        _flush = new DispatcherTimer(TimeSpan.FromMilliseconds(25), DispatcherPriority.Background, (_, _) => Flush(), Dispatcher);
        _flush.Start();
        SourceInitialized += (_, _) =>
        {
            if (GlassEffect.Apply(this, Color.FromArgb(0x70, 0x12, 0x33, 0x5A))) Background = Brushes.Transparent;
        };
        StateChanged += (_, _) => RootBorder.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
        SetupLauncher.SetupClosed += OnSetupClosed;
        Closed += (_, _) =>
        {
            SetupLauncher.SetupClosed -= OnSetupClosed;
            _session?.Dispose();
        };

        if (file is null)
        {
            SetIdle();
            return;
        }
        _file = Path.GetFullPath(file);
        ShowProgram(_file);
        if (startError is not null)
        {
            ShowStartError(startError);
            return;
        }
        _session = session;
        StartedHidden = session?.Container?.IsGui == true;
        early?.Attach(OnOutput, OnExited);
        MarkRunning();
    }

    // ------------------------------------------------------------------ states

    private void SetIdle()
    {
        DropHint.Visibility = Visibility.Visible;
        DetailText.Text = Loc.T("runtime.idle.detail");
        SetStatus(Loc.T("runtime.state.ready"), "#FF2E7D32");
        StopButton.IsEnabled = false;
        RestartButton.IsEnabled = false;
        TimingText.Text = Loc.T("runtime.idle.timing", App.ProcessUptimeMs.ToString("0"));
    }

    private void ShowProgram(string path)
    {
        DropHint.Visibility = Visibility.Collapsed;
        MissingPanel.Visibility = Visibility.Collapsed;
        ProgramText.Text = Path.GetFileName(path);
        Title = Path.GetFileNameWithoutExtension(path) + " - " + Loc.T("runtime.title");
        try
        {
            var info = RunSession.Inspect(path);
            string what = info.Language ?? RuntimeLauncher.DisplayName(info.Runtime);
            DetailText.Text = Loc.T(info.IsGui ? "runtime.detail.window" : "runtime.detail", what, info.Entry, Loc.Size(info.Bytes));
        }
        catch (Exception ex) when (ex is ContainerFormatException or IOException)
        {
            DetailText.Text = ex.Message;
        }
    }

    private void MarkRunning(bool initial = true)
    {
        SetStatus(Loc.T("runtime.state.running"), "#FFCA5100");
        StopButton.IsEnabled = true;
        RestartButton.IsEnabled = true;
        TimingText.Text = initial && App.LaunchedAtMs > 0
            ? Loc.T("runtime.timing.launched", App.LaunchedAtMs.ToString("0"))
            : Loc.T("runtime.timing.started");
        if (_session?.Container?.IsGui == true) _pending.Enqueue(Loc.T("runtime.gui") + "\n");
        InputBox.Focus();
    }

    private void ShowStartError(Exception ex)
    {
        StopButton.IsEnabled = false;
        if (ex is RuntimeNotFoundException missing)
        {
            ShowMissing(missing);
            return;
        }
        SetStatus(Loc.T("runtime.state.error"), "#FFB4262C");
        _pending.Enqueue(ex.Message + "\n");
    }

    private void ShowMissing(RuntimeNotFoundException ex, bool stillMissing = false)
    {
        _missing = ex;
        var tool = ex.Toolchains.Count > 0 ? ToolchainCatalog.Get(ex.Toolchains[0]) : null;
        string name = tool?.Name ?? RuntimeLauncher.DisplayName(ex.Runtime);
        SetStatus(Loc.T("runtime.state.missing"), "#FFB4262C");
        MissingLogo.Source = Logos.Get(tool?.Logo);
        MissingLogo.Visibility = MissingLogo.Source is null ? Visibility.Collapsed : Visibility.Visible;
        MissingTitle.Text = stillMissing ? Loc.T("runtime.missing.stillMissing", name) : Loc.T("runtime.missing.text", name);
        bool canInstall = SetupLauncher.FindSetup() is not null && ex.Toolchains.Count > 0;
        MissingHelp.Text = canInstall ? Loc.T("runtime.missing.help", name) : Loc.T("runtime.missing.noSetup");
        InstallButton.Content = Loc.T("runtime.install", name);
        InstallButton.Visibility = canInstall ? Visibility.Visible : Visibility.Collapsed;
        InstallButton.IsEnabled = true;
        MissingPanel.Visibility = Visibility.Visible;
        TimingText.Text = "";
    }

    private void SetStatus(string text, string color)
    {
        StatusText.Text = text;
        StatusPill.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
    }

    // ------------------------------------------------------------------ session events

    private void OnOutput(string text, bool isError) => _pending.Enqueue(text);

    private void OnExited(int code, TimeSpan elapsed) => Dispatcher.BeginInvoke(() =>
    {
        Flush();
        _pending.Enqueue("\n" + Loc.T("runtime.exited", code, elapsed.TotalMilliseconds.ToString("0")) + "\n");
        Flush();
        SetStatus(code == 0 ? Loc.T("runtime.state.finished") : Loc.T("runtime.state.exitCode", code), code == 0 ? "#FF2E7D32" : "#FFB4262C");
        StopButton.IsEnabled = false;
        if (StartedHidden && !IsVisible)
        {
            // A window program that ended normally needs nothing from us; one that failed shows what it printed.
            if (code == 0) Close();
            else Show();
        }
    });

    private void Flush()
    {
        if (_pending.IsEmpty) return;
        var sb = new StringBuilder();
        while (_pending.TryDequeue(out var s)) sb.Append(s);
        ConsoleBox.AppendText(sb.Replace("\r\n", "\n").ToString());
        if (ConsoleBox.Text.Length > 400_000) ConsoleBox.Text = ConsoleBox.Text[^200_000..];
        ConsoleBox.ScrollToEnd();
    }

    // ------------------------------------------------------------------ actions

    private void Start(string path)
    {
        _session?.Dispose();
        _session = null;
        _missing = null;
        ConsoleBox.Clear();
        _file = Path.GetFullPath(path);
        ShowProgram(_file);
        var session = new RunSession();
        session.Output += OnOutput;
        session.Exited += OnExited;
        session.Preparing += () =>
        {
            SetStatus(Loc.T("runtime.state.preparing"), "#FFCA5100");
            TimingText.Text = Loc.T("runtime.preparing");
        };
        try
        {
            session.Start(_file, _args, Path.GetDirectoryName(_file));
        }
        catch (Exception ex)
        {
            session.Dispose();
            ShowStartError(ex);
            return;
        }
        _session = session;
        MarkRunning(initial: false);
    }

    private void Install_Click(object sender, RoutedEventArgs e)
    {
        if (_missing is not { Toolchains.Count: > 0 } missing) return;
        if (SetupLauncher.Open(select: [missing.Toolchains[0]]))
        {
            InstallButton.IsEnabled = false;
            return;
        }
        MissingHelp.Text = Loc.T("runtime.missing.noSetup");
        InstallButton.Visibility = Visibility.Collapsed;
    }

    private void OnSetupClosed()
    {
        if (_missing is not { } missing || _file is null) return;
        if (ToolchainLocator.FindAny(missing.Toolchains.ToArray()) is not null) Start(_file);
        else ShowMissing(missing, stillMissing: true);
    }

    private void Open_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = Loc.T("runtime.filter") + " (*.code;*.code18)|*.code;*.code18" };
        if (dlg.ShowDialog(this) == true)
        {
            _args = [];
            Start(dlg.FileName);
        }
    }

    private void Restart_Click(object sender, RoutedEventArgs e)
    {
        if (_file is not null) Start(_file);
    }

    private void Stop_Click(object sender, RoutedEventArgs e) => _session?.Stop();

    private void Copy_Click(object sender, RoutedEventArgs e)
    {
        try { Clipboard.SetText(ConsoleBox.Text); } catch (System.Runtime.InteropServices.COMException) { }
    }

    private void InputBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || _session?.IsRunning != true) return;
        _pending.Enqueue(InputBox.Text + "\n");
        _session.WriteInput(InputBox.Text);
        InputBox.Clear();
    }

    private void Window_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = TryGetDroppedFile(e) is not null ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void Window_Drop(object sender, DragEventArgs e)
    {
        if (TryGetDroppedFile(e) is { } file)
        {
            _args = [];
            Start(file);
        }
    }

    private static string? TryGetDroppedFile(DragEventArgs e) =>
        e.Data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } files && ContainerReader.IsContainer(files[0]) ? files[0] : null;

    private void Minimize_Click(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(this);

    private void Maximize_Click(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Maximized) SystemCommands.RestoreWindow(this);
        else SystemCommands.MaximizeWindow(this);
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
