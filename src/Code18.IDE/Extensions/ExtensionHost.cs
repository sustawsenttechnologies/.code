using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Code18.Branding;
using Code18.IDE.Editor;
using Code18.IDE.Terminal;
using Code18.Toolchains.Extensions;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace Code18.IDE.Extensions;

/// <summary>A document as extensions see it.</summary>
public sealed record ExtensionDocument(string? Path, string? Relative, string Name, string Language, string Text, string Selection, int Line, int Column);

/// <summary>What the editor offers to the extensions that run in it (implemented by the main window).</summary>
internal interface IExtensionShell
{
    string? ProjectRoot { get; }
    object Theme { get; }
    Task<ExtensionDocument?> DocumentAsync();
    Task SetDocumentTextAsync(string text);
    Task ReplaceSelectionAsync(string text);
    Task OpenAsync(string path, int line, int column);
    void OpenText(string text, string language);
    void ShowDiff(string key, string title, string left, string right, string language);
    Task ReloadDocumentsAsync();
    IReadOnlyList<string> ProjectFiles();
    void WatchProject();
    void ShowPanel(ExtensionHost host);
    void SetStatusBar(ExtensionHost host, string text, string tooltip, string command);
    void Status(string text);
    void Output(string text);
    bool Confirm(string title, string text);
    void Message(string title, string text, string kind);
    bool ConfirmLink(string title, Uri uri);
    bool TrustRepository(string title, string repository, IReadOnlyList<string> programs);
}

/// <summary>
/// One running extension: its script in a WebView2 page with an origin of its own. The page gets only the files of the
/// extension (every other request is refused and a content security policy blocks the network), and each call to the
/// editor is checked against the permissions that were accepted when the extension was installed. The same page is
/// the panel of the extension, so it also works while the panel is closed.
/// </summary>
internal sealed class ExtensionHost : IDisposable
{
    private const int MaxFile = 5 * 1024 * 1024;
    private static readonly HttpClient Http = new(new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        AutomaticDecompression = System.Net.DecompressionMethods.All,
        ConnectTimeout = TimeSpan.FromSeconds(20),
    })
    { Timeout = Timeout.InfiniteTimeSpan };

    private readonly IExtensionShell _shell;
    private readonly HashSet<string> _permissions;
    private readonly TaskCompletionSource _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Dictionary<int, TaskCompletionSource<string?>> _answers = [];
    private readonly CancellationTokenSource _stop = new();
    private readonly string _origin;
    private int _request;
    private JsonObject? _data;

    public ExtensionStore.Installed Record { get; }
    public ExtensionManifest Manifest { get; }
    public ExtensionTexts Texts { get; }
    public WebView2 View { get; } = new();
    public bool SeesProject => _permissions.Contains("project.read");
    public bool WantsWillSave { get; private set; }
    public bool Failed { get; private set; }
    public string Title => Texts.All.GetValueOrDefault("name", Manifest.Name);

    public ExtensionHost(ExtensionStore.Installed record, ExtensionManifest manifest, ExtensionTexts texts, IExtensionShell shell)
    {
        Record = record;
        Manifest = manifest;
        Texts = texts;
        _shell = shell;
        // Only what the user accepted and the manifest still asks for.
        _permissions = (manifest.Permissions ?? []).Intersect(record.Permissions).ToHashSet(StringComparer.OrdinalIgnoreCase);
        _origin = $"https://{manifest.Id}.code18ext";
        ApplyBackground();
        _ = InitializeAsync();
    }

    public void ApplyBackground() =>
        View.DefaultBackgroundColor = Models.FileIcons.Dark ? System.Drawing.Color.FromArgb(0x13, 0x26, 0x3D) : System.Drawing.Color.White;

    // ================================================================== page

    private async Task InitializeAsync()
    {
        try
        {
            await View.EnsureCoreWebView2Async(await EditorView.Environment());
        }
        catch (Exception ex)
        {
            Fail(ex is WebView2RuntimeNotFoundException ? Loc.T("ide.webview.missing") : ex.Message);
            return;
        }
        if (_stop.IsCancellationRequested) return;
        EditorView.ClipSiblings(View);
        var core = View.CoreWebView2;
        core.Settings.AreDefaultContextMenusEnabled = false;
        core.Settings.IsStatusBarEnabled = false;
        core.Settings.AreBrowserAcceleratorKeysEnabled = false;
        core.Settings.IsZoomControlEnabled = false;
        core.Settings.AreDefaultScriptDialogsEnabled = false;
        core.Settings.AreHostObjectsAllowed = false;
        core.Settings.IsGeneralAutofillEnabled = false;
        core.Settings.IsPasswordAutosaveEnabled = false;
#if !DEBUG
        core.Settings.AreDevToolsEnabled = false;
#endif
        core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
        core.WebResourceRequested += OnResource;
        core.NavigationStarting += (_, e) => { if (!IsOwn(e.Uri)) e.Cancel = true; };
        core.FrameNavigationStarting += (_, e) => { if (!IsOwn(e.Uri) && e.Uri != "about:blank" && e.Uri != "about:srcdoc") e.Cancel = true; };
        core.NewWindowRequested += (_, e) => e.Handled = true;
        core.DownloadStarting += (_, e) => e.Cancel = true;
        core.PermissionRequested += (_, e) => { e.State = CoreWebView2PermissionState.Deny; e.Handled = true; };
        core.WebMessageReceived += OnMessage;
        core.ProcessFailed += (_, _) => Fail(Loc.T("ide.ext.crashed"));
        // WebRTC is the one way to the network a content security policy does not cover.
        await core.AddScriptToExecuteOnDocumentCreatedAsync(
            "for (const k of ['RTCPeerConnection', 'webkitRTCPeerConnection', 'RTCDataChannel', 'WebTransport']) { try { Object.defineProperty(window, k, { value: undefined, writable: false, configurable: false }); } catch { } }");
        core.Navigate(_origin + "/@code18/page.html");
    }

    private bool IsOwn(string uri) => uri.StartsWith(_origin + "/", StringComparison.OrdinalIgnoreCase);

    private void Fail(string reason)
    {
        if (Failed || _stop.IsCancellationRequested) return;
        Failed = true;
        _ready.TrySetException(new InvalidOperationException(reason));
        _ = _ready.Task.Exception;
        foreach (var a in _answers.Values.ToList()) a.TrySetException(new InvalidOperationException(reason));
        _shell.Output($"[{Title}] {reason}\n");
        _shell.Status(Loc.T("ide.ext.failed", Title));
    }

    private void OnResource(object? sender, CoreWebView2WebResourceRequestedEventArgs e)
    {
        var env = View.CoreWebView2.Environment;
        byte[]? body = null;
        string type = "text/plain; charset=utf-8";
        if (IsOwn(e.Request.Uri))
        {
            string path = Uri.UnescapeDataString(new Uri(e.Request.Uri).AbsolutePath.TrimStart('/'));
            try { (body, type) = Resource(path); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        const string Policy = "default-src 'none'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; font-src 'self' data:; "
                              + "media-src 'self' data: blob:; connect-src 'self'; frame-src 'self' blob:; form-action 'none'; base-uri 'none'";
        e.Response = body is null
            ? env.CreateWebResourceResponse(null, IsOwn(e.Request.Uri) ? 404 : 403, "Blocked", "")
            : env.CreateWebResourceResponse(new MemoryStream(body), 200, "OK",
                $"Content-Type: {type}\r\nContent-Security-Policy: {Policy}\r\nX-Content-Type-Options: nosniff\r\nCache-Control: no-store");
    }

    private (byte[]?, string) Resource(string path)
    {
        static byte[] Utf8(string s) => Encoding.UTF8.GetBytes(s);
        string www = Path.Combine(AppContext.BaseDirectory, "wwwroot", "extension");
        switch (path)
        {
            case "@code18/page.html":
                return (Utf8($"""
                    <!DOCTYPE html><html><head><meta charset="utf-8"><title>{System.Net.WebUtility.HtmlEncode(Title)}</title>
                    <link rel="stylesheet" href="/@code18/style.css"><script src="/@code18/boot.js"></script><script src="/@code18/api.js"></script>
                    </head><body><script type="module" src="/{Uri.EscapeDataString(ExtensionRules.Inside(Manifest.Main)!).Replace("%2F", "/")}"></script></body></html>
                    """), "text/html; charset=utf-8");
            case "@code18/boot.js":
                return (Utf8("window.__code18 = " + JsonSerializer.Serialize(new
                {
                    id = Manifest.Id, version = Manifest.Version, language = Loc.Language, theme = _shell.Theme, texts = Texts.All, root = SeesProject ? _shell.ProjectRoot : null,
                }) + ";"), "text/javascript; charset=utf-8");
            case "@code18/api.js": return (File.ReadAllBytes(Path.Combine(www, "api.js")), "text/javascript; charset=utf-8");
            case "@code18/style.css": return (File.ReadAllBytes(Path.Combine(www, "style.css")), "text/css; charset=utf-8");
        }
        if (path.StartsWith("@code18/icon/", StringComparison.Ordinal))
            return (IconPng(Path.GetFileNameWithoutExtension(path)), "image/png");
        if (ExtensionRules.Inside(path) is not { } inside) return (null, "");
        string file = Path.Combine(Record.Directory, inside.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(file)) return (null, "");
        return (File.ReadAllBytes(file), Path.GetExtension(file).ToLowerInvariant() switch
        {
            ".js" or ".mjs" => "text/javascript; charset=utf-8",
            ".css" => "text/css; charset=utf-8",
            ".html" => "text/html; charset=utf-8",
            ".json" => "application/json; charset=utf-8",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".gif" => "image/gif",
            ".svg" => "image/svg+xml",
            ".woff2" => "font/woff2",
            ".wasm" => "application/wasm",
            _ => "text/plain; charset=utf-8",
        });
    }

    private static readonly Dictionary<string, byte[]?> Icons = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>An icon of the menus and bars as PNG (48 px, sharp up to 300 %).</summary>
    private static byte[]? IconPng(string name)
    {
        if (Icons.TryGetValue(name, out var png)) return png;
        if (IconFor(name) is { } image)
        {
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen()) dc.DrawImage(image, new Rect(0, 0, 48, 48));
            var bitmap = new RenderTargetBitmap(48, 48, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var ms = new MemoryStream();
            encoder.Save(ms);
            png = ms.ToArray();
        }
        return Icons[name] = png;
    }

    public static ImageSource? IconFor(string? name) =>
        string.IsNullOrEmpty(name) ? null : Application.Current.TryFindResource("Icon." + name) as ImageSource;

    // ================================================================== editor -> page

    public void Send(string @event, object? data)
    {
        if (!_ready.Task.IsCompletedSuccessfully) { if (!Failed) _early.Add((@event, data)); return; }
        if (!_stop.IsCancellationRequested && View.CoreWebView2 is { } core)
            core.PostWebMessageAsJson(JsonSerializer.Serialize(new { @event, data }));
    }

    /// <summary>Events from before the page was ready, for example the project that opened meanwhile.</summary>
    private readonly List<(string Event, object? Data)> _early = [];

    /// <summary>Runs a command of the extension (starting it first when needed); its error is shown to the user.</summary>
    public async Task RunCommandAsync(string id, object? args)
    {
        try
        {
            await _ready.Task.WaitAsync(TimeSpan.FromSeconds(20));
            await AskAsync("command", req => new { name = id, args = args ?? new { }, req }, Timeout.InfiniteTimeSpan);
        }
        catch (Exception ex) when (ex is InvalidOperationException or TimeoutException)
        {
            if (!_stop.IsCancellationRequested && !Failed) _shell.Status($"{Title}: {ex.Message}");
        }
        catch (OperationCanceledException) { }
    }

    /// <summary>A formatter gets the text that is about to be saved and may return another one.</summary>
    public async Task<string?> WillSaveAsync(ExtensionDocument document)
    {
        if (!WantsWillSave || !_ready.Task.IsCompletedSuccessfully) return null;
        try { return await AskAsync("willSave", req => new { document = Shape(document), req }, TimeSpan.FromSeconds(5)); }
        catch (Exception ex) when (ex is InvalidOperationException or TimeoutException or OperationCanceledException) { return null; }
    }

    private async Task<string?> AskAsync(string @event, Func<int, object> data, TimeSpan timeout)
    {
        int req = ++_request;
        var answer = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        _answers[req] = answer;
        try
        {
            Send(@event, data(req));
            return await answer.Task.WaitAsync(timeout, _stop.Token);
        }
        finally { _answers.Remove(req); }
    }

    private static object Shape(ExtensionDocument d) =>
        new { path = d.Path, relative = d.Relative, name = d.Name, language = d.Language, text = d.Text, selection = d.Selection, line = d.Line, column = d.Column };

    // ================================================================== page -> editor

    private async void OnMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (!IsOwn(e.Source)) return;
        int id = 0;
        object reply;
        try
        {
            using var doc = JsonDocument.Parse(e.WebMessageAsJson);
            var root = doc.RootElement;
            id = root.GetProperty("id").GetInt32();
            reply = new { id, ok = true, r = await CallAsync(root.GetProperty("m").GetString() ?? "", root.GetProperty("p")) };
        }
        catch (OperationCanceledException) when (_stop.IsCancellationRequested) { return; }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // Whatever an extension sends, the editor keeps running: the extension gets the error.
            reply = new { id, ok = false, error = ex is OperationCanceledException ? "timed out" : ex.Message };
        }
        if (_stop.IsCancellationRequested || View.CoreWebView2 is not { } core) return;
        try { core.PostWebMessageAsJson(JsonSerializer.Serialize(reply)); }
        catch (Exception ex) when (ex is InvalidOperationException or System.Runtime.InteropServices.COMException) { }
    }

    private void Need(string permission)
    {
        if (!_permissions.Contains(permission)) throw new UnauthorizedAccessException($"the extension has no permission '{permission}'");
    }

    private static string Str(JsonElement p, string name) =>
        p.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : "";
    private static int Int(JsonElement p, string name, int fallback) =>
        p.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out int i) ? i : fallback;

    private async Task<object?> CallAsync(string method, JsonElement p)
    {
        switch (method)
        {
            case "ready":
                _ready.TrySetResult();
                foreach (var (name, data) in _early) Send(name, data);
                _early.Clear();
                return null;
            case "answer":
                if (_answers.TryGetValue(Int(p, "req", 0), out var answer))
                {
                    if (Str(p, "error") is { Length: > 0 } error) answer.TrySetException(new InvalidOperationException(error));
                    else answer.TrySetResult(p.TryGetProperty("value", out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null);
                }
                return null;
            case "log":
                _shell.Output($"[{Title}] {Str(p, "text")}\n");
                return null;

            // ---- editor
            case "editor.get":
                Need("editor");
                return await _shell.DocumentAsync() is { } d ? Shape(d) : null;
            case "editor.setText":
                Need("editor");
                await _shell.SetDocumentTextAsync(Str(p, "text"));
                return null;
            case "editor.replaceSelection":
                Need("editor");
                await _shell.ReplaceSelectionAsync(Str(p, "text"));
                return null;
            case "editor.willSave":
                Need("editor");
                WantsWillSave = true;
                return null;
            case "editor.open":
                Need("project.read");
                await _shell.OpenAsync(ProjectPath(Str(p, "path")), Int(p, "line", 0), Int(p, "column", 1));
                return null;
            case "editor.openText":
                _shell.OpenText(Str(p, "text"), Str(p, "language"));
                return null;
            case "editor.diff":
                _shell.ShowDiff(Manifest.Id + ":" + Str(p, "key"), Str(p, "title"), Str(p, "left"), Str(p, "right"), Str(p, "language"));
                return null;
            case "editor.reload":
                Need("project.read");
                await _shell.ReloadDocumentsAsync();
                return null;

            // ---- project
            case "project.files":
                Need("project.read");
                return await Task.Run(_shell.ProjectFiles);
            case "project.watch":
                Need("project.read");
                _shell.WatchProject();
                return null;
            case "project.read":
            {
                Need("project.read");
                string file = ProjectPath(Str(p, "path"));
                if (new FileInfo(file).Length > MaxFile) throw new IOException("the file is larger than 5 MB");
                return Str(p, "as") == "base64" ? Convert.ToBase64String(await File.ReadAllBytesAsync(file, _stop.Token)) : await File.ReadAllTextAsync(file, _stop.Token);
            }
            case "project.write":
            {
                Need("project.write");
                string file = ProjectPath(Str(p, "path"));
                if (file.Split(Path.DirectorySeparatorChar).Contains(".git", StringComparer.OrdinalIgnoreCase)) throw new UnauthorizedAccessException("the .git folder is not written to");
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                await File.WriteAllTextAsync(file, Str(p, "text"), new UTF8Encoding(false), _stop.Token);
                await _shell.ReloadDocumentsAsync();
                return null;
            }

            case "process.run": return await RunProcessAsync(p);
            case "http.request": return await RequestAsync(p);

            // ---- storage (Extensions\data\<id>.json)
            case "storage.get":
                return Data()[Str(p, "key")]?.DeepClone();
            case "storage.set":
            {
                var data = Data();
                data[Str(p, "key")] = p.TryGetProperty("value", out var value) ? JsonNode.Parse(value.GetRawText()) : null;
                string text = data.ToJsonString();
                if (text.Length > MaxFile) throw new IOException("an extension can store up to 5 MB");
                Directory.CreateDirectory(ExtensionStore.DataDirectory);
                await File.WriteAllTextAsync(DataFile, text, _stop.Token);
                return null;
            }
            case "clipboard.write":
                Need("clipboard");
                Clipboard.SetText(Str(p, "text"));
                return null;

            // ---- user interface
            case "ui.message": _shell.Message(Title, Str(p, "text"), Str(p, "kind")); return null;
            case "ui.confirm": return _shell.Confirm(Title, Str(p, "text"));
            case "ui.status": _shell.Status(Str(p, "text")); return null;
            case "ui.statusBar": _shell.SetStatusBar(this, Str(p, "text"), Str(p, "tooltip"), Str(p, "command")); return null;
            case "ui.output": _shell.Output(Str(p, "text")); return null;
            case "ui.openLink":
                if (!Uri.TryCreate(Str(p, "url"), UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https")) throw new ArgumentException("only http and https links open");
                if (_shell.ConfirmLink(Title, uri)) Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true })?.Dispose();
                return null;
            case "panel.show": _shell.ShowPanel(this); return null;
            default: throw new NotSupportedException($"'{method}' is not part of the API");
        }
    }

    // ================================================================== files

    /// <summary>A file of the open project; paths outside it, and links that lead out of it, are refused.</summary>
    private string ProjectPath(string path)
    {
        string root = Path.TrimEndingDirectorySeparator(_shell.ProjectRoot ?? throw new InvalidOperationException("no folder is open"));
        string full = Path.GetFullPath(Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar)));
        if (!full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new UnauthorizedAccessException("the file is not in the open project");
        // "file:stream" is another file than its name says. (The short name of .git, GIT~1, is already written out here.)
        if (full.AsSpan(root.Length).Contains(':')) throw new UnauthorizedAccessException("the path is not a plain path");
        for (string? at = full; at is not null && at.Length > root.Length; at = Path.GetDirectoryName(at))
            if ((File.Exists(at) || Directory.Exists(at)) && File.GetAttributes(at).HasFlag(FileAttributes.ReparsePoint)
                && (File.Exists(at) ? new FileInfo(at).LinkTarget : new DirectoryInfo(at).LinkTarget) is not null)
                throw new UnauthorizedAccessException("the path goes through a link");
        return full;
    }

    private string DataFile => Path.Combine(ExtensionStore.DataDirectory, Manifest.Id + ".json");

    private JsonObject Data()
    {
        if (_data is not null) return _data;
        try { _data = File.Exists(DataFile) ? JsonNode.Parse(File.ReadAllText(DataFile)) as JsonObject : null; }
        catch (Exception ex) when (ex is IOException or JsonException) { }
        return _data ??= [];
    }

    // ================================================================== programs

    /// <summary>
    /// Runs a program the extension has permission for, in the project folder. It is looked for on PATH and in the
    /// installed languages, never in the project: a program lying in a downloaded project cannot take its place.
    /// </summary>
    private async Task<object> RunProcessAsync(JsonElement p)
    {
        string program = Str(p, "program");
        Need("run:" + program);
        string root = _shell.ProjectRoot ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        Dictionary<string, string>? env = null;
        string? exe = Find(program, Environment.GetEnvironmentVariable("PATH"), root);
        if (exe is null)
        {
            env = await TerminalShells.EnvironmentAsync();
            exe = Find(program, env.GetValueOrDefault("PATH"), root);
        }
        if (exe is null) return new { found = false, code = -1, stdout = "", stderr = $"{program} was not found" };
        string cwd = Str(p, "cwd") is { Length: > 0 } sub ? ProjectPath(sub) : root;
        if (Path.GetFileNameWithoutExtension(exe).Equals("git", StringComparison.OrdinalIgnoreCase))
        {
            string[] words = p.TryGetProperty("args", out var list) && list.ValueKind == JsonValueKind.Array ? list.EnumerateArray().Select(a => a.ValueKind == JsonValueKind.String ? a.GetString()! : a.GetRawText()).ToArray() : [];
            var programs = RepositoryTrust.Programs(cwd, words, out string repository);
            if (programs.Count > 0 && !_shell.TrustRepository(Title, repository, programs)) return new { found = true, code = 1, stdout = "", stderr = Loc.T("ide.ext.gitRefused") };
        }
        var psi = new ProcessStartInfo(exe)
        {
            WorkingDirectory = cwd, UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(false), StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8,
        };
        if (env is not null) foreach (var (key, value) in env) psi.Environment[key] = value;
        psi.Environment["GIT_TERMINAL_PROMPT"] = "0";   // no console to answer in: Git asks in a window or fails
        if (p.TryGetProperty("args", out var args) && args.ValueKind == JsonValueKind.Array)
            foreach (var a in args.EnumerateArray()) psi.ArgumentList.Add(a.ValueKind == JsonValueKind.String ? a.GetString()! : a.GetRawText());

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token);
        limit.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(Int(p, "timeout", 60), 1, 600)));
        using var process = Process.Start(psi) ?? throw new InvalidOperationException($"{program} did not start");
        try
        {
            string input = Str(p, "input");
            var output = ReadAsync(process.StandardOutput, limit.Token);
            var errors = ReadAsync(process.StandardError, limit.Token);
            try
            {
                if (input.Length > 0) await process.StandardInput.WriteAsync(input.AsMemory(), limit.Token);
                process.StandardInput.Close();
            }
            catch (IOException) { }   // it ended without reading its input
            string stdout = await output, stderr = await errors;
            await process.WaitForExitAsync(limit.Token);
            return new { found = true, code = process.ExitCode, stdout, stderr };
        }
        catch (OperationCanceledException)
        {
            try { process.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
            if (_stop.IsCancellationRequested) throw;
            throw new TimeoutException($"{program} took too long and was stopped");
        }
    }

    private static async Task<string> ReadAsync(StreamReader reader, CancellationToken ct)
    {
        const int Max = 20 * 1024 * 1024;
        var text = new StringBuilder();
        var buffer = new char[32768];
        int n;
        while ((n = await reader.ReadAsync(buffer.AsMemory(), ct)) > 0)
            if (text.Length < Max) text.Append(buffer, 0, n);   // the rest is read and dropped, so the program can end
        return text.ToString();
    }

    private static string? Find(string program, string? path, string project)
    {
        string inside = Path.TrimEndingDirectorySeparator(Path.GetFullPath(project)) + Path.DirectorySeparatorChar;
        string file = program.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? program : program + ".exe";
        foreach (string dir in (path ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            try
            {
                string folder = dir.Trim('"');
                if (!Path.IsPathFullyQualified(folder)) continue;
                string candidate = Path.GetFullPath(Path.Combine(folder, file));
                if (!candidate.StartsWith(inside, StringComparison.OrdinalIgnoreCase) && File.Exists(candidate)) return candidate;
            }
            catch (ArgumentException) { }
        }
        return null;
    }

    // ================================================================== network

    private void NeedHost(Uri uri)
    {
        if (uri.Scheme is not ("http" or "https")) throw new ArgumentException("only http and https addresses");
        bool allowed = _permissions.Where(x => x.StartsWith("network:", StringComparison.OrdinalIgnoreCase)).Select(x => x["network:".Length..])
            .Any(h => h == "*" || h.Equals(uri.Host, StringComparison.OrdinalIgnoreCase)
                      || (h.StartsWith("*.", StringComparison.Ordinal) && uri.Host.EndsWith(h[1..], StringComparison.OrdinalIgnoreCase)));
        if (!allowed) throw new UnauthorizedAccessException($"the extension has no permission 'network:{uri.Host}'");
    }

    private async Task<object> RequestAsync(JsonElement p)
    {
        if (!Uri.TryCreate(Str(p, "url"), UriKind.Absolute, out var uri)) throw new ArgumentException("the address is not valid");
        string method = Str(p, "method") is { Length: > 0 } m ? m.ToUpperInvariant() : "GET";
        string body = Str(p, "body");
        var headers = p.TryGetProperty("headers", out var h) && h.ValueKind == JsonValueKind.Object
            ? h.EnumerateObject().Select(x => (x.Name, Value: x.Value.ToString())).ToList() : [];
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token);
        limit.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(Int(p, "timeout", 30), 1, 300)));
        var watch = Stopwatch.StartNew();
        try
        {
            for (int redirects = 0; ; redirects++)
            {
                NeedHost(uri);
                using var request = new HttpRequestMessage(new HttpMethod(method), uri);
                if (body.Length > 0) request.Content = new ByteArrayContent(Encoding.UTF8.GetBytes(body));
                foreach (var (name, value) in headers)
                    if (!request.Headers.TryAddWithoutValidation(name, value) && request.Content is { } content)
                    {
                        content.Headers.Remove(name);
                        content.Headers.TryAddWithoutValidation(name, value);
                    }
                using var response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limit.Token);
                int status = (int)response.StatusCode;
                if (status is 301 or 302 or 303 or 307 or 308 && response.Headers.Location is { } location && redirects < 10)
                {
                    var target = new Uri(uri, location);
                    // Secrets stay with the server they were meant for.
                    if (target.Host != uri.Host || target.Port != uri.Port || target.Scheme != uri.Scheme)
                        headers.RemoveAll(x => x.Name.Equals("Authorization", StringComparison.OrdinalIgnoreCase) || x.Name.Equals("Cookie", StringComparison.OrdinalIgnoreCase));
                    if (status == 303 || (status is 301 or 302 && method == "POST")) { method = "GET"; body = ""; }
                    uri = target;
                    continue;
                }
                byte[] bytes = await ReadBodyAsync(response, limit.Token);
                string? charset = response.Content.Headers.ContentType?.CharSet?.Trim('"');
                bool binary = bytes.AsSpan(0, Math.Min(bytes.Length, 8000)).Contains((byte)0);
                Encoding encoding = Encoding.UTF8;
                try { if (charset is not null) encoding = Encoding.GetEncoding(charset); } catch (ArgumentException) { }
                return new
                {
                    status, statusText = response.ReasonPhrase ?? "", url = uri.ToString(), ms = watch.ElapsedMilliseconds, size = bytes.Length,
                    headers = response.Headers.Concat(response.Content.Headers).Select(x => new[] { x.Key, string.Join(", ", x.Value) }).ToArray(),
                    binary, body = binary ? Convert.ToBase64String(bytes) : encoding.GetString(bytes),
                };
            }
        }
        catch (OperationCanceledException) when (!_stop.IsCancellationRequested) { throw new TimeoutException(Loc.T("ide.ext.httpTimeout")); }
        catch (HttpRequestException ex) { throw new InvalidOperationException(ex.InnerException?.Message ?? ex.Message); }
    }

    private static async Task<byte[]> ReadBodyAsync(HttpResponseMessage response, CancellationToken ct)
    {
        const int Max = 10 * 1024 * 1024;
        await using var s = await response.Content.ReadAsStreamAsync(ct);
        using var ms = new MemoryStream();
        var buffer = new byte[81920];
        int n;
        while ((n = await s.ReadAsync(buffer, ct)) > 0)
        {
            ms.Write(buffer, 0, n);
            if (ms.Length > Max) throw new InvalidOperationException("the answer is larger than 10 MB");
        }
        return ms.ToArray();
    }

    public void Dispose()
    {
        if (_stop.IsCancellationRequested) return;
        _stop.Cancel();
        View.Dispose();
    }
}

/// <summary>Texts of an extension in the display language, then its base language, then English ("%key%" in the manifest).</summary>
internal sealed class ExtensionTexts
{
    public Dictionary<string, string> All { get; } = [];

    public static ExtensionTexts Load(string folder, ExtensionManifest m)
    {
        var texts = new ExtensionTexts();
        if (ExtensionRules.Inside(m.L10n) is not { } l10n) return texts;
        var names = new List<string> { "en", Loc.Language.Split('-')[0] };
        if (LanguageCatalog.Get(Loc.Language)?.Base is { } b) names.Add(b);
        names.Add(Loc.Language);
        foreach (string name in names.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                string file = Path.Combine(folder, l10n.Replace('/', Path.DirectorySeparatorChar), name + ".json");
                if (!File.Exists(file)) continue;
                foreach (var (key, value) in JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(file), ExtensionRules.Json) ?? []) texts.All[key] = value;
            }
            catch (Exception ex) when (ex is IOException or JsonException) { }
        }
        return texts;
    }

    public string Get(string text) => text.Length > 2 && text[0] == '%' && text[^1] == '%' && All.TryGetValue(text[1..^1], out var t) ? t : text;
}
