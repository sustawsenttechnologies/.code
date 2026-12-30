using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using Code18.Branding;
using Code18.IDE.Editor;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace Code18.IDE.Terminal;

/// <summary>
/// The Terminal panel: real shells (PowerShell, Command Prompt, Git Bash) in Windows pseudo consoles, drawn by
/// xterm.js in WebView2, several sessions side by side as tabs. Every session starts with the environment of
/// .code 18 Build Tools, in the folder of the open project.
/// </summary>
public sealed class TerminalPanel : DockPanel
{
    private const string VirtualHost = "code18.terminal";

    private sealed class Session(int id, TerminalShell shell)
    {
        public int Id { get; } = id;
        public TerminalShell Shell { get; } = shell;
        public ToggleButton Tab { get; } = new();
        public TextBlock Title { get; } = new() { VerticalAlignment = VerticalAlignment.Center };
        public PseudoConsole? Console { get; set; }
        public string Directory { get; set; } = "";
        public bool Starting { get; set; }
        public bool Ended { get; set; }
        public short Columns { get; set; } = 120;
        public short Rows { get; set; } = 30;
        public StringBuilder Pending { get; } = new();
    }

    private readonly WebView2 _web = new();
    private readonly StackPanel _tabs = new() { Orientation = Orientation.Horizontal };
    private readonly Dictionary<int, Session> _sessions = [];
    private readonly List<object> _beforeReady = [];
    private readonly DispatcherTimer _flush;
    private readonly IReadOnlyList<TerminalShell> _shells = TerminalShells.Available();
    private readonly Button _addButton, _shellButton, _clearButton;
    private readonly Border _bar = new() { BorderThickness = new Thickness(0, 0, 0, 1) };
    private TerminalShell _defaultShell;
    private Session? _active;
    private bool _ready, _initStarted;
    private string _theme = "dark";

    /// <summary>Folder for new sessions (the open project), or null for the user's folder.</summary>
    public Func<string?>? WorkingDirectory { get; set; }

    /// <summary>Ctrl+` in the terminal: show or hide the panel.</summary>
    public event Action? ToggleRequested;

    /// <summary>
    /// A shortcut the panel leaves to its window: zoomIn, zoomOut, zoomReset (Ctrl+=, Ctrl+-, Ctrl+0 and
    /// Ctrl+wheel). New, close, next and previous tab and duplicate are handled by the panel itself.
    /// </summary>
    public event Action<string>? CommandRequested;

    public TerminalPanel()
    {
        _defaultShell = _shells[0];
        // The bar of the other panels (Output, Error List): the window theme's glass bar and glass tool buttons.
        var bar = _bar;
        bar.SetResourceReference(Border.BackgroundProperty, "Ide.Bar");
        bar.SetResourceReference(Border.BorderBrushProperty, "Ide.BarBorder");
        var row = new DockPanel { Margin = new Thickness(2) };
        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        _addButton = ToolButton("Icon.NewFile", "ide.term.new", (_, _) => Open());
        _shellButton = Tool(DropArrow(), "ide.term.shell", (_, _) => ShowShellMenu());
        _shellButton.MinWidth = 16;
        _clearButton = ToolButton("Icon.Close", "ide.term.clear", (_, _) => { if (_active is not null) Post(new { type = "clear", id = _active.Id }); });
        right.Children.Add(_addButton);
        right.Children.Add(_shellButton);
        var rule = new Border { Width = 1, Margin = new Thickness(4, 4, 4, 4) };
        rule.SetResourceReference(Border.BackgroundProperty, "Ide.BarBorder");
        right.Children.Add(rule);
        right.Children.Add(_clearButton);
        DockPanel.SetDock(right, Dock.Right);
        row.Children.Add(right);
        row.Children.Add(new ScrollViewer
        {
            Content = _tabs, HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
        });
        bar.Child = row;
        SetDock(bar, Dock.Top);
        Children.Add(bar);
        Children.Add(_web);
        ApplyColors();

        _flush = new DispatcherTimer(TimeSpan.FromMilliseconds(16), DispatcherPriority.Background, (_, _) => FlushOutput(), Dispatcher);
        IsVisibleChanged += async (_, _) =>
        {
            if (!IsVisible) return;
            await InitializeAsync();
            if (_sessions.Count == 0) Open();
            FocusTerminal();
        };
        Loc.LanguageChanged += () => Dispatcher.BeginInvoke(RefreshTexts);
    }

    /// <summary>Background behind the terminal page (the editor theme), so no white flash while it loads.</summary>
    private void ApplyColors()
    {
        var bg = _theme == "dark" ? Color.FromRgb(0x1E, 0x1E, 0x1E) : Colors.White;
        Background = new SolidColorBrush(bg);
        _web.DefaultBackgroundColor = System.Drawing.Color.FromArgb(255, bg.R, bg.G, bg.B);
    }

    /// <summary>A glass tool button of the editor (as in the Output panel) with an icon of the editor.</summary>
    private static Button ToolButton(string icon, string tip, RoutedEventHandler click)
    {
        var image = new Image();
        image.SetResourceReference(StyleProperty, "ToolImage");
        image.SetResourceReference(Image.SourceProperty, icon);
        return Tool(image, tip, click);
    }

    private static Button Tool(object content, string tip, RoutedEventHandler click)
    {
        var button = new Button { Content = content, Tag = tip, ToolTip = Loc.T(tip), Focusable = false, VerticalAlignment = VerticalAlignment.Center };
        button.SetResourceReference(StyleProperty, "Glass.ToolButton");
        button.Click += click;
        return button;
    }

    /// <summary>The small arrow of a drop-down, in the text colour of the window theme.</summary>
    private static UIElement DropArrow()
    {
        var arrow = new System.Windows.Shapes.Path { Data = Geometry.Parse("M0,0 L7,0 L3.5,4 Z"), Width = 7, Height = 4, Margin = new Thickness(2, 1, 2, 0) };
        arrow.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "Ide.PanelText");
        return arrow;
    }

    private void ShowShellMenu()
    {
        var menu = new ContextMenu { PlacementTarget = _shellButton, Placement = PlacementMode.Bottom };
        foreach (var shell in _shells)
        {
            var item = new MenuItem { Header = ShellName(shell), IsCheckable = false, IsChecked = shell == _defaultShell };
            item.Click += (_, _) => { _defaultShell = shell; Open(shell: shell); };
            menu.Items.Add(item);
        }
        menu.IsOpen = true;
    }

    private static string ShellName(TerminalShell shell) => shell.Id switch
    {
        "cmd" => Loc.T("ide.term.cmd"),
        _ => shell.Name,
    };

    private void RefreshTexts()
    {
        foreach (var b in new[] { _addButton, _shellButton, _clearButton }) b.ToolTip = Loc.T((string)b.Tag);
        foreach (var s in _sessions.Values) s.Title.Text = TabText(s);
    }

    // ------------------------------------------------------------------ WebView2

    private async Task InitializeAsync()
    {
        if (_initStarted) return;
        _initStarted = true;
        try
        {
            await _web.EnsureCoreWebView2Async(await EditorView.Environment());
        }
        catch (Exception ex)
        {
            Children.Remove(_web);
            Children.Add(new TextBlock { Text = Loc.T("ide.webview.missing") + "\n\n" + ex.Message, Foreground = Brushes.White, Margin = new Thickness(16), TextWrapping = TextWrapping.Wrap });
            return;
        }
        EditorView.ClipSiblings(_web);
        var core = _web.CoreWebView2;
        core.Settings.AreDefaultContextMenusEnabled = false;
        core.Settings.IsStatusBarEnabled = false;
        core.Settings.AreBrowserAcceleratorKeysEnabled = false;
        core.Settings.IsZoomControlEnabled = false;
#if !DEBUG
        core.Settings.AreDevToolsEnabled = false;
#endif
        core.SetVirtualHostNameToFolderMapping(VirtualHost, Path.Combine(AppContext.BaseDirectory, "wwwroot"), CoreWebView2HostResourceAccessKind.DenyCors);
        EditorView.KeepToOwnPage(core, VirtualHost);
        core.WebMessageReceived += OnMessage;
        _web.Source = new Uri($"https://{VirtualHost}/terminal.html");
    }

    private void Post(object message)
    {
        if (!_ready) { _beforeReady.Add(message); return; }
        _web.CoreWebView2?.PostWebMessageAsJson(JsonSerializer.Serialize(message));
    }

    private void OnMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        // What this page sends is typed into a shell.
        if (!EditorView.IsFrom(e.Source, VirtualHost)) return;
        using var doc = JsonDocument.Parse(e.WebMessageAsJson);
        var m = doc.RootElement;
        Session? S() => m.TryGetProperty("id", out var id) && _sessions.TryGetValue(id.GetInt32(), out var s) ? s : null;
        switch (m.GetProperty("type").GetString())
        {
            case "ready":
                _ready = true;
                _web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "build", value = Environment.OSVersion.Version.Build }));
                _web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "theme", name = _theme }));
                foreach (var queued in _beforeReady) _web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(queued));
                _beforeReady.Clear();
                break;
            case "input":
                if (S() is { } input)
                {
                    if (input.Ended) Restart(input);
                    else input.Console?.Write(m.GetProperty("data").GetString() ?? "");
                }
                break;
            case "resize":
                if (S() is { } sized)
                {
                    sized.Columns = (short)Math.Clamp(m.GetProperty("cols").GetInt32(), 2, 2000);
                    sized.Rows = (short)Math.Clamp(m.GetProperty("rows").GetInt32(), 1, 1000);
                    if (sized.Console is null && !sized.Starting && !sized.Ended) _ = StartAsync(sized);
                    else sized.Console?.Resize(sized.Columns, sized.Rows);
                }
                break;
            case "copy":
                if (m.GetProperty("text").GetString() is { Length: > 0 } text)
                    try { Clipboard.SetText(text); } catch (System.Runtime.InteropServices.COMException) { }
                break;
            case "paste":
                if (S() is { } target && Clipboard.ContainsText())
                    Post(new { type = "paste", id = target.Id, text = Clipboard.GetText() });
                break;
            case "link":
                if (Uri.TryCreate(m.GetProperty("url").GetString(), UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https")
                    Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
                break;
            case "command":
                switch (m.GetProperty("name").GetString())
                {
                    case "new": Open(); break;
                    case "toggle": ToggleRequested?.Invoke(); break;
                    case "closeTab": CloseActive(); break;
                    case "next": Cycle(+1); break;
                    case "previous": Cycle(-1); break;
                    case "duplicate": Duplicate(); break;
                    case "pasteKey": if (_active is { } p && Clipboard.ContainsText()) Post(new { type = "paste", id = p.Id, text = Clipboard.GetText() }); break;
                    case { } name when name.StartsWith("tab", StringComparison.Ordinal) && int.TryParse(name[3..], out int n): SelectNumber(n); break;
                    case { } name: CommandRequested?.Invoke(name); break;
                }
                break;
        }
    }

    // ------------------------------------------------------------------ sessions

    /// <summary>Opens a new session (the shell chosen in the panel unless given) in a folder (the project unless given).</summary>
    public void Open(string? directory = null, TerminalShell? shell = null)
    {
        shell ??= _defaultShell;
        // The lowest free number: 1, 2, 3 ... and a closed one is used again (close 2 of 1-3, the next is 2).
        int id = 1;
        while (_sessions.ContainsKey(id)) id++;
        var session = new Session(id, shell) { Directory = ValidDirectory(directory ?? WorkingDirectory?.Invoke()) };
        BuildTab(session);
        _tabs.Children.Insert(_sessions.Keys.Count(k => k < id), session.Tab);
        _sessions[session.Id] = session;
        _ = InitializeAsync();
        Post(new { type = "create", id = session.Id });
        Select(session);
        FocusTerminal();
    }

    /// <summary>A tab: a glass toggle button of the editor with the name and a close button (also middle click).</summary>
    private void BuildTab(Session s)
    {
        s.Title.Text = TabText(s);
        var closeImage = new Image { Width = 10, Height = 10 };
        closeImage.SetResourceReference(Image.SourceProperty, "Icon.Close");
        var close = Tool(closeImage, "ide.term.kill", (_, e) => { e.Handled = true; CloseSession(s); });
        close.MinWidth = 16;
        close.MinHeight = 16;
        close.Padding = new Thickness(2);
        close.Margin = new Thickness(6, 0, -2, 0);
        var content = new StackPanel { Orientation = Orientation.Horizontal };
        content.Children.Add(s.Title);
        content.Children.Add(close);
        s.Tab.Content = content;
        s.Tab.SetResourceReference(StyleProperty, "Glass.ToolButton");
        s.Tab.Padding = new Thickness(8, 1, 4, 1);
        s.Tab.Focusable = false;
        s.Tab.ToolTip = s.Directory;
        s.Tab.Click += (_, _) => { Select(s); FocusTerminal(); };
        s.Tab.MouseUp += (_, e) => { if (e.ChangedButton == System.Windows.Input.MouseButton.Middle) CloseSession(s); };
        s.Tab.MouseEnter += (_, _) => UpdateTab(s);
        s.Tab.MouseLeave += (_, _) => UpdateTab(s);
        UpdateTab(s);
    }

    /// <summary>
    /// The active tab is pressed glass. Pressed and hovered glass is light in both window themes, so its text is the
    /// dark glass text; on the bar itself the text has the colour of the window theme (light on Aero Dark).
    /// </summary>
    private void UpdateTab(Session s)
    {
        s.Tab.IsChecked = s == _active;
        s.Title.SetResourceReference(TextBlock.ForegroundProperty, s == _active || s.Tab.IsMouseOver ? "Glass.Text" : "Ide.PanelText");
    }

    private static string ValidDirectory(string? dir) =>
        !string.IsNullOrEmpty(dir) && Directory.Exists(dir) ? dir : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    private string TabText(Session s) =>
        $"{s.Id}: {ShellName(s.Shell)}" + (s.Ended ? " " + Loc.T("ide.term.ended") : "");

    private void Select(Session session)
    {
        _active = session;
        foreach (var s in _sessions.Values) UpdateTab(s);
        Post(new { type = "select", id = session.Id });
    }

    /// <summary>Closes the active session (Ctrl+Shift+W).</summary>
    public void CloseActive()
    {
        if (_active is { } s) CloseSession(s);
    }

    /// <summary>The next or previous tab, round (Ctrl+Tab, Ctrl+Shift+Tab).</summary>
    public void Cycle(int step)
    {
        var order = _sessions.Values.OrderBy(s => s.Id).ToList();
        if (order.Count == 0) return;
        int i = _active is null ? 0 : order.IndexOf(_active);
        Select(order[((i + step) % order.Count + order.Count) % order.Count]);
        FocusTerminal();
    }

    /// <summary>The tab at a place from the left, 1 to 9 (Ctrl+Alt+1 ... 9); 9 is the last one.</summary>
    public void SelectNumber(int place)
    {
        var order = _sessions.Values.OrderBy(s => s.Id).ToList();
        if (order.Count == 0 || place < 1) return;
        Select(place >= 9 ? order[^1] : order[Math.Min(place, order.Count) - 1]);
        FocusTerminal();
    }

    /// <summary>A new session with the shell and folder of the active one (Ctrl+Shift+D).</summary>
    public void Duplicate()
    {
        if (_active is { } s) Open(s.Directory, s.Shell);
        else Open();
    }

    private async Task StartAsync(Session s)
    {
        s.Starting = true;
        var env = await TerminalShells.EnvironmentAsync();
        Append(s, TerminalShells.Banner(s.Shell));
        try
        {
            var console = PseudoConsole.Start(s.Shell.CommandLine, s.Directory, env, s.Columns, s.Rows);
            s.Console = console;
            console.Output += text => Append(s, text);
            console.Exited += code => Dispatcher.BeginInvoke(() => OnExited(s, console, code));
            console.WatchExit();
        }
        catch (Win32Exception ex)
        {
            Append(s, $"\u001b[31m{ex.Message}\u001b[0m\r\n");
            s.Ended = true;
        }
        finally
        {
            s.Starting = false;
        }
    }

    private void OnExited(Session s, PseudoConsole console, int code)
    {
        if (s.Console != console) return;
        s.Console = null;
        s.Ended = true;
        console.Dispose();
        Append(s, $"\r\n\u001b[90m{Loc.T("ide.term.exited", code)}\u001b[0m\r\n");
        s.Title.Text = TabText(s);
    }

    /// <summary>A key in an ended session starts its shell again in the same folder.</summary>
    private void Restart(Session s)
    {
        s.Ended = false;
        s.Title.Text = TabText(s);
        Post(new { type = "clear", id = s.Id });
        _ = StartAsync(s);
    }

    private void CloseSession(Session s)
    {
        s.Console?.Dispose();
        s.Console = null;
        _sessions.Remove(s.Id);
        _tabs.Children.Remove(s.Tab);
        Post(new { type = "close", id = s.Id });
        if (_active == s)
        {
            _active = null;
            if (_sessions.Values.LastOrDefault() is { } next) Select(next);
        }
        if (_sessions.Count == 0) Open();
    }

    private void Append(Session s, string text)
    {
        lock (s.Pending) s.Pending.Append(text);
        if (!_flush.IsEnabled) Dispatcher.BeginInvoke(() => _flush.Start());
    }

    private void FlushOutput()
    {
        bool any = false;
        foreach (var s in _sessions.Values)
        {
            string text;
            lock (s.Pending)
            {
                if (s.Pending.Length == 0) continue;
                text = s.Pending.ToString();
                s.Pending.Clear();
            }
            any = true;
            Post(new { type = "output", id = s.Id, data = text });
        }
        if (!any) _flush.Stop();
    }

    /// <summary>Moves the keyboard to the active session.</summary>
    public void FocusTerminal() => Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
    {
        _web.Focus();
        Post(new { type = "focus" });
    });

    // ------------------------------------------------------------------ editor settings

    public void SetTheme(string theme)
    {
        _theme = theme == "light" ? "light" : "dark";
        ApplyColors();
        if (_ready) Post(new { type = "theme", name = _theme });
    }

    public void SetFontSize(double size) => Post(new { type = "font", size });

    /// <summary>Ends every shell (the editor is closing).</summary>
    public void Shutdown()
    {
        foreach (var s in _sessions.Values) s.Console?.Dispose();
        _sessions.Clear();
    }
}
