using System.Diagnostics;

namespace Code18.Cli;

/// <summary>
/// One line of the console that is drawn again in place (progress bars, spinners). On a redirected output nothing is
/// animated: only the final text of each line is written.
/// </summary>
internal sealed class LiveLine : IDisposable
{
    private static readonly object Gate = new();
    private int _shown;
    private bool _closed;

    public static bool Live => !Console.IsOutputRedirected && Environment.GetEnvironmentVariable("CI") is null;

    public static int Width
    {
        get
        {
            try { return Math.Clamp(Console.WindowWidth - 1, 40, 160); }
            catch (IOException) { return 100; }
        }
    }

    /// <summary>Draws <paramref name="text"/> over the line (only on a live console).</summary>
    public void Update(string text, ConsoleColor? color = null)
    {
        if (!Live) return;
        lock (Gate)
        {
            if (_closed) return;
            if (text.Length > Width) text = text[..(Width - 3)] + "...";
            Console.Write('\r');
            Out.Write(text, color);
            if (_shown > text.Length) Console.Write(new string(' ', _shown - text.Length) + "\r" + text);
            _shown = text.Length;
        }
    }

    /// <summary>Replaces the line with its final text and moves on to the next line.</summary>
    public void Commit(string text, ConsoleColor? color = null)
    {
        lock (Gate)
        {
            if (_closed) return;
            _closed = true;
            if (Live && _shown > 0) Console.Write("\r" + new string(' ', _shown) + "\r");
            Out.Line(text, color);
        }
    }

    /// <summary>Writes a finished line above the live one; the live line is drawn again by the next update.</summary>
    public void Print(string text, ConsoleColor? color = null)
    {
        lock (Gate)
        {
            if (Live && _shown > 0) Console.Write("\r" + new string(' ', _shown) + "\r");
            _shown = 0;
            Out.Line(text, color);
        }
    }

    /// <summary>Clears the line without writing anything.</summary>
    public void Clear()
    {
        lock (Gate)
        {
            if (_closed) return;
            _closed = true;
            if (Live && _shown > 0) Console.Write("\r" + new string(' ', _shown) + "\r");
        }
    }

    public void Dispose() => Clear();
}

/// <summary>"/ text", "- text", "\ text", "| text": something is happening and its length is not known.</summary>
internal sealed class Spinner : IDisposable
{
    private static readonly char[] Frames = ['|', '/', '-', '\\'];
    private readonly LiveLine _line = new();
    private readonly Timer? _timer;
    private readonly Stopwatch _time = Stopwatch.StartNew();
    private int _frame;
    private volatile string _text;

    public Spinner(string text)
    {
        _text = text;
        if (LiveLine.Live) _timer = new Timer(_ => Draw(), null, 0, 100);
    }

    public string Text { get => _text; set { _text = value; Draw(); } }

    public TimeSpan Elapsed => _time.Elapsed;

    private void Draw()
    {
        int f = Interlocked.Increment(ref _frame);
        _line.Update($"  {Frames[f % Frames.Length]} {_text}", null);
    }

    /// <summary>Stops the animation and writes the result, marked ok or failed.</summary>
    public void Done(string text, bool ok = true)
    {
        _timer?.Dispose();
        _line.Commit($"  {(ok ? ProgressBar.Ok : ProgressBar.No)} {text}", ok ? ConsoleColor.Green : ConsoleColor.Red);
    }

    public void Dispose()
    {
        _timer?.Dispose();
        _line.Clear();
    }
}

/// <summary>
/// A download or other work of a known size:
/// "  ripgrep  [██████████░░░░░░░░░░]  52%  1.2 MB / 2.3 MB  3.4 MB/s  1s left".
/// Without a known size it spins and counts the bytes.
/// </summary>
internal sealed class ProgressBar : IDisposable
{
    private static readonly char[] Frames = ['|', '/', '-', '\\'];
    private readonly LiveLine _line = new();
    private readonly Stopwatch _time = Stopwatch.StartNew();
    private readonly string _label;
    private readonly bool _bytes;
    private long _total, _done;
    private long _lastDraw = -1000;
    private int _frame;

    public ProgressBar(string label, long total, bool bytes = true)
    {
        _label = label;
        _total = total;
        _bytes = bytes;
        Draw(force: true);
    }

    public long Total { get => _total; set => _total = value; }

    public void Report(long done)
    {
        _done = done;
        Draw(force: false);
    }

    public void Fraction(double fraction)
    {
        _total = 1000;
        Report((long)(Math.Clamp(fraction, 0, 1) * 1000));
    }

    /// <summary>The bar itself: "██████░░░░" (or "######...." where the console cannot show blocks).</summary>
    public static string Bar(double fraction, int width = 24)
    {
        int full = (int)Math.Round(Math.Clamp(fraction, 0, 1) * width);
        return Out.Unicode ? new string('█', full) + new string('░', width - full) : new string('#', full) + new string('.', width - full);
    }

    public static string Ok => Out.Unicode ? "✓" : "+";
    public static string No => Out.Unicode ? "✗" : "x";

    private string Amount(long value) => _bytes ? Out.Size(value) : value.ToString("N0");

    private void Draw(bool force)
    {
        long now = _time.ElapsedMilliseconds;
        if (!force && now - _lastDraw < 80) return;
        _lastDraw = now;
        _line.Update(Render(final: false));
    }

    private string Render(bool final)
    {
        double seconds = Math.Max(0.001, _time.Elapsed.TotalSeconds);
        double rate = _done / seconds;
        string speed = _bytes && _done > 0 && !final ? $"  {Out.Size((long)rate)}/s" : "";
        if (_total <= 0)
            return $"  {Frames[_frame++ % Frames.Length]} {_label}  {Amount(_done)}{speed}";
        double fraction = Math.Clamp((double)_done / _total, 0, 1);
        string bar = Bar(fraction);
        string amount = _bytes ? $"  {Out.Size(_done)} / {Out.Size(_total)}" : _total == 1000 ? "" : $"  {_done:N0} / {_total:N0}";
        string left = "";
        if (!final && rate > 0 && fraction is > 0.02 and < 1)
        {
            double remaining = (_total - _done) / rate;
            left = remaining < 1 ? "" : remaining < 60 ? $"  {remaining:0}s left" : $"  {remaining / 60:0}m {remaining % 60:00}s left";
        }
        return $"  {_label}  [{bar}] {fraction * 100,3:0}%{amount}{speed}{left}";
    }

    /// <summary>Finishes the bar: the full bar (or a failure text) stays on the screen.</summary>
    public void Done(string? text = null, bool ok = true)
    {
        if (ok && _total > 0) _done = _total;
        string line = text ?? Render(final: true) + (_bytes ? $"  in {Out.Duration(_time.Elapsed)}" : "");
        _line.Commit(line, ok ? null : ConsoleColor.Red);
    }

    public void Dispose() => _line.Clear();
}
