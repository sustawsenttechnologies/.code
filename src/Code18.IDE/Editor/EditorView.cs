using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace Code18.IDE.Editor;

/// <summary>Monaco Editor (the editor engine of VS Code) hosted in WebView2.</summary>
public sealed class EditorView : Border
{
    private const string VirtualHost = "code18.editor";
    private static Task<CoreWebView2Environment>? _environment;

    private readonly WebView2 _web = new();
    private readonly TaskCompletionSource _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private string _theme = "dark";
    private readonly bool _diff;

    /// <summary>Languages, snippets and shortcuts of the extensions that are on (JSON for setExtensions).</summary>
    public static string? ExtensionsJson { get; set; }
    /// <summary>The colour theme of an extension in use: its base (light or dark), JSON (rules, colors) and background.</summary>
    public static (string Base, string Json, Color Background)? ExtensionTheme { get; set; }

    public int Line { get; private set; } = 1;
    public int Column { get; private set; } = 1;

    public event Action<bool>? DirtyChanged;
    /// <summary>The text changed (reported once typing pauses for a moment).</summary>
    public event Action? TextChanged;
    /// <summary>A theme, snippet or language of an extension could not be used.</summary>
    public event Action<string>? ExtensionError;
    public event Action<int, int>? CaretMoved;
    public event Action<string>? CommandRequested;
    public event Action? EditorFocused;
    public event Action? ContextMenuRequested;
    /// <summary>Diff mode: the comparison was computed; the argument is the number of changed blocks.</summary>
    public event Action<int>? DiffUpdated;

    public Task Ready => _ready.Task;

    public EditorView() : this(false) { }

    /// <param name="diff">A read-only comparison of two texts (Local History) instead of the editor; starts in the light theme.</param>
    public EditorView(bool diff)
    {
        _diff = diff;
        if (diff) _theme = "light";
        Background = diff ? Brushes.White : new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x1E));
        _web.DefaultBackgroundColor = diff ? System.Drawing.Color.White : System.Drawing.Color.FromArgb(255, 0x1E, 0x1E, 0x1E);
        Child = _web;
        Loaded += async (_, _) =>
        {
            ClipSiblings(_web);
            await InitializeAsync();
        };
    }

    /// <summary>
    /// The browser window of WebView2 painted over other child windows of .code 18 that lie above it, such as a panel
    /// sliding out with Auto Hide; with WS_CLIPSIBLINGS it leaves them visible.
    /// </summary>
    internal static void ClipSiblings(WebView2 web)
    {
        const int Style = -16, WsClipSiblings = 0x04000000;
        if (web.Handle == IntPtr.Zero) return;
        int style = GetWindowLong(web.Handle, Style);
        if ((style & WsClipSiblings) == 0) SetWindowLong(web.Handle, Style, style | WsClipSiblings);
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hwnd, int index);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hwnd, int index, int value);

    internal static Task<CoreWebView2Environment> Environment()
    {
        string userData = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData), "code18", "WebView2");
        return _environment ??= CoreWebView2Environment.CreateAsync(null, userData);
    }

    private bool _initStarted;

    private async Task InitializeAsync()
    {
        if (_initStarted) return;
        _initStarted = true;
        try
        {
            await _web.EnsureCoreWebView2Async(await Environment());
        }
        catch (WebView2RuntimeNotFoundException)
        {
            ShowRuntimeMissing();
            return;
        }
        catch (Exception ex)
        {
            ShowRuntimeMissing(ex.Message);
            return;
        }

        ClipSiblings(_web);
        var core = _web.CoreWebView2;
        core.Settings.AreDefaultContextMenusEnabled = true;
        core.Settings.IsStatusBarEnabled = false;
        core.Settings.AreBrowserAcceleratorKeysEnabled = false;
        core.Settings.IsZoomControlEnabled = false;
#if !DEBUG
        core.Settings.AreDevToolsEnabled = false;
#endif
        string wwwroot = Path.Combine(AppContext.BaseDirectory, "wwwroot");
        core.SetVirtualHostNameToFolderMapping(VirtualHost, wwwroot, CoreWebView2HostResourceAccessKind.DenyCors);
        KeepToOwnPage(core, VirtualHost);
        core.WebMessageReceived += OnMessage;
        _web.Source = new Uri($"https://{VirtualHost}/editor.html{(_diff ? "?diff=1" : "")}");
    }

    /// <summary>
    /// A page of the editor stays the page it is: a link or a file dropped on it does not open there, and it gets no
    /// windows, downloads or rights. Whatever page is in the view can send messages the editor acts on.
    /// </summary>
    internal static void KeepToOwnPage(CoreWebView2 core, string host)
    {
        core.NavigationStarting += (_, e) => { if (!IsFrom(e.Uri, host)) e.Cancel = true; };
        core.FrameNavigationStarting += (_, e) => { if (!IsFrom(e.Uri, host) && e.Uri != "about:blank") e.Cancel = true; };
        core.NewWindowRequested += (_, e) => e.Handled = true;
        core.DownloadStarting += (_, e) => e.Cancel = true;
        // The clipboard is what the editor itself needs (paste from its own menu).
        core.PermissionRequested += (_, e) => { if (e.PermissionKind != CoreWebView2PermissionKind.ClipboardRead || !IsFrom(e.Uri, host)) { e.State = CoreWebView2PermissionState.Deny; e.Handled = true; } };
        core.Settings.AreHostObjectsAllowed = false;
        core.Settings.IsGeneralAutofillEnabled = false;
        core.Settings.IsPasswordAutosaveEnabled = false;
    }

    internal static bool IsFrom(string uri, string host) => uri.StartsWith($"https://{host}/", StringComparison.OrdinalIgnoreCase);

    private void ShowRuntimeMissing(string? detail = null)
    {
        Child = new TextBlock
        {
            Text = Code18.Branding.Loc.T("ide.webview.missing") + "\nhttps://developer.microsoft.com/microsoft-edge/webview2/" + (detail is null ? "" : "\n\n" + detail),
            Foreground = Brushes.White,
            Margin = new Thickness(24),
            TextWrapping = TextWrapping.Wrap,
        };
        _ready.TrySetException(new InvalidOperationException("WebView2 runtime not available."));
    }

    private void OnMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (!IsFrom(e.Source, VirtualHost)) return;
        using var doc = JsonDocument.Parse(e.WebMessageAsJson);
        var root = doc.RootElement;
        switch (root.GetProperty("type").GetString())
        {
            case "ready":
                if (!_diff && ExtensionsJson is { } extensions) _ = Exec($"window.code18.setExtensions({extensions})");
                _ = Exec(ThemeScript());
                _ready.TrySetResult();
                break;
            case "dirty":
                DirtyChanged?.Invoke(root.GetProperty("value").GetBoolean());
                break;
            case "cursor":
                Line = root.GetProperty("line").GetInt32();
                Column = root.GetProperty("column").GetInt32();
                CaretMoved?.Invoke(Line, Column);
                break;
            case "changed":
                TextChanged?.Invoke();
                break;
            case "extensionError":
                ExtensionError?.Invoke(root.GetProperty("message").GetString() ?? "");
                break;
            case "command":
                CommandRequested?.Invoke(root.GetProperty("name").GetString() ?? "");
                break;
            case "focus":
                EditorFocused?.Invoke();
                break;
            case "contextmenu":
                ContextMenuRequested?.Invoke();
                break;
            case "diff":
                DiffUpdated?.Invoke(root.GetProperty("changes").GetInt32());
                break;
        }
    }

    private Task<string> Exec(string script) => _web.CoreWebView2 is { } core ? core.ExecuteScriptAsync(script) : Task.FromResult("null");

    private static string Json(string s) => JsonSerializer.Serialize(s);

    public async Task SetTextAsync(string text, string language = "plaintext")
    {
        await Ready;
        await Exec($"window.code18.setText({Json(text)}, {Json(language)})");
    }

    /// <summary>The text cannot be changed; typing shows <paramref name="message"/>.</summary>
    public async Task SetReadOnlyAsync(string message)
    {
        await Ready;
        await Exec($"window.code18.setReadOnly(true, {Json(message)})");
    }

    public async Task SetLanguageAsync(string language)
    {
        await Ready;
        await Exec($"window.code18.setLanguage({Json(language)})");
    }

    public async Task<string> GetTextAsync()
    {
        await Ready;
        string json = await Exec("window.code18.getText()");
        return JsonSerializer.Deserialize<string>(json) ?? "";
    }

    public async Task<string> GetSelectionAsync()
    {
        if (!Ready.IsCompletedSuccessfully) return "";
        string json = await Exec("window.code18.getSelection()");
        return JsonSerializer.Deserialize<string>(json) ?? "";
    }

    /// <summary>Replaces the whole text as one undoable edit.</summary>
    public async Task ReplaceAllAsync(string text)
    {
        await Ready;
        await Exec($"window.code18.replaceAll({Json(text)})");
    }

    public async Task SetDiffAsync(string original, string modified, string language)
    {
        await Ready;
        await Exec($"window.code18.setDiff({Json(original)}, {Json(modified)}, {Json(language)})");
    }

    public async Task SetDiffOptionsAsync(bool sideBySide, bool onlyChanges)
    {
        await Ready;
        await Exec($"window.code18.setDiffOptions({JsonSerializer.Serialize(new { sideBySide, onlyChanges })})");
    }

    public async Task GoToDiffAsync(bool next)
    {
        if (!Ready.IsCompletedSuccessfully) return;
        await Exec($"window.code18.goToDiff({(next ? "true" : "false")})");
    }

    public async Task MarkSavedAsync()
    {
        await Ready;
        await Exec("window.code18.markSaved()");
    }

    public async Task RevealLineAsync(int line, int column = 1)
    {
        await Ready;
        await Exec($"window.code18.revealLine({line}, {column})");
    }

    public async Task ActionAsync(string id)
    {
        if (!Ready.IsCompletedSuccessfully) return;
        // The page may not use the clipboard for a command it did not get from the keyboard, so cut, copy and
        // paste from the menus go through the Windows clipboard.
        switch (id)
        {
            case "editor.action.clipboardCopyAction":
            case "editor.action.clipboardCutAction":
                string json = await Exec($"window.code18.takeSelection({(id.Contains("Cut") ? "true" : "false")})");
                string text = JsonSerializer.Deserialize<string>(json) ?? "";
                if (text.Length > 0) try { Clipboard.SetText(text); } catch (System.Runtime.InteropServices.ExternalException) { }
                return;
            case "editor.action.clipboardPasteAction":
                string paste;
                try { paste = Clipboard.ContainsText() ? Clipboard.GetText() : ""; }
                catch (System.Runtime.InteropServices.ExternalException) { paste = ""; }
                if (paste.Length > 0) await Exec($"window.code18.paste({Json(paste)})");
                return;
        }
        await Exec($"window.code18.action({Json(id)})");
    }

    public async Task SetThemeAsync(string theme)
    {
        _theme = theme;
        Background = ExtensionTheme is { } x && x.Base == theme ? new SolidColorBrush(x.Background)
            : theme == "light" ? Brushes.White : new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x1E));
        if (Ready.IsCompletedSuccessfully) await Exec(ThemeScript());
    }

    private string ThemeScript() =>
        $"window.code18.setTheme({Json(_theme)}, {(ExtensionTheme is { } x && x.Base == _theme ? x.Json : "null")})";

    /// <summary>Extensions were installed, removed or switched: takes over what they add.</summary>
    public async Task ApplyExtensionsAsync()
    {
        if (Ready.IsCompletedSuccessfully && !_diff) await Exec($"window.code18.setExtensions({ExtensionsJson ?? "{}"})");
    }

    public async Task ReplaceSelectionAsync(string text)
    {
        await Ready;
        await Exec($"window.code18.replaceSelection({Json(text)})");
    }

    /// <summary>The text of the file after it changed on disk; the place in the file stays.</summary>
    public async Task ReloadTextAsync(string text)
    {
        await Ready;
        await Exec($"window.code18.reload({Json(text)})");
    }

    public async Task SetOptionsAsync(bool wordWrap, bool minimap, int fontSize)
    {
        await Ready;
        await Exec($"window.code18.setOptions({JsonSerializer.Serialize(new { wordWrap, minimap, fontSize })})");
    }

    public void FocusEditor()
    {
        _web.Focus();
        if (Ready.IsCompletedSuccessfully) _ = Exec("window.code18.focus()");
    }

    /// <summary>Closes the context menu and hovers of the editor, e.g. after a click elsewhere in the window.</summary>
    public void Dismiss()
    {
        if (Ready.IsCompletedSuccessfully) _ = Exec("window.code18.dismiss()");
    }

    public void DisposeWebView() => _web.Dispose();
}
