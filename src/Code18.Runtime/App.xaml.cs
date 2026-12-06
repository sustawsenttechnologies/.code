using System.Diagnostics;
using System.IO;
using System.Windows;
using Code18.Branding;
using Code18.Runtime.Core;

namespace Code18.Runtime;

/// <summary>
/// .code 18 Redistributable.
///   Code18.Runtime.exe program.code18 [args...]   run a program (the interpreter starts before the window is drawn)
///   Code18.Runtime.exe                            show the window with an "open / drop a file" prompt
/// </summary>
public partial class App : Application
{
    /// <summary>Milliseconds since the OS created this process (includes .NET host start-up).</summary>
    public static double ProcessUptimeMs
    {
        get
        {
            using var p = Process.GetCurrentProcess();
            return (DateTime.Now - p.StartTime).TotalMilliseconds;
        }
    }

    /// <summary>Process uptime at the moment the interpreter was launched.</summary>
    public static double LaunchedAtMs { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Loc.ApplySavedOrSystem();
        string? file = e.Args.FirstOrDefault(a => !a.StartsWith("--"));
        string[] programArgs = file is null ? [] : e.Args.SkipWhile(a => a != file).Skip(1).ToArray();

        RunSession? session = null;
        Exception? startError = null;
        if (file is not null)
        {
            // Start the program first; the window attaches to the already-running session.
            session = new RunSession();
            var early = new EarlyOutput(session);
            try
            {
                session.Start(Path.GetFullPath(file), programArgs, Path.GetDirectoryName(Path.GetFullPath(file)));
                LaunchedAtMs = ProcessUptimeMs;
            }
            catch (Exception ex) { startError = ex; }
            var window = new RuntimeWindow(session, file, programArgs, early, startError);
            MainWindow = window;
            // A window program shows its own UI; this window appears only if the program fails.
            if (!window.StartedHidden) window.Show();
            return;
        }

        var idle = new RuntimeWindow(null, null, [], null, null);
        MainWindow = idle;
        idle.Show();
    }
}

/// <summary>Buffers output produced before the window subscribed (the process can print in the first milliseconds).</summary>
public sealed class EarlyOutput
{
    private readonly List<(string Text, bool IsError)> _items = [];
    private readonly object _gate = new();
    private Action<string, bool>? _sink;
    private (int Code, TimeSpan Time)? _exit;
    private Action<int, TimeSpan>? _exitSink;

    public EarlyOutput(RunSession session)
    {
        session.Output += (t, err) =>
        {
            lock (_gate)
            {
                if (_sink is null) _items.Add((t, err));
                else _sink(t, err);
            }
        };
        session.Exited += (c, t) =>
        {
            lock (_gate)
            {
                if (_exitSink is null) _exit = (c, t);
                else _exitSink(c, t);
            }
        };
    }

    public void Attach(Action<string, bool> sink, Action<int, TimeSpan> exitSink)
    {
        lock (_gate)
        {
            foreach (var (t, e) in _items) sink(t, e);
            _items.Clear();
            _sink = sink;
            if (_exit is { } x) exitSink(x.Code, x.Time);
            _exitSink = exitSink;
        }
    }
}
