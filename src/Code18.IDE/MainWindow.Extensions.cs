using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using AvalonDock.Layout;
using Code18.IDE.Services;
using Code18.Branding;
using Code18.IDE.Editor;
using Code18.IDE.Extensions;
using Code18.IDE.Models;
using Code18.IDE.Views;
using Code18.Toolchains.Extensions;

namespace Code18.IDE;

/// <summary>
/// Extensions in the editor: their submenus, shortcuts, panels, status bar texts, colour themes, snippets and languages,
/// and what the isolated scripts may ask the editor for (<see cref="IExtensionShell"/>). Installing, switching off and
/// removing take effect at once, without restarting .code 18.
/// </summary>
public partial class MainWindow : IExtensionShell
{
    /// <summary>An extension that is switched on. Its host starts on first use, or with the editor or a project.</summary>
    private sealed class LoadedExtension
    {
        public required ExtensionStore.Installed Record { get; init; }
        public required ExtensionManifest Manifest { get; init; }
        public required ExtensionTexts Texts { get; init; }
        public ExtensionHost? Host { get; set; }
        public LayoutAnchorable? Pane { get; set; }
        public TextBlock? Status { get; set; }
        public ImageSource? Icon => ExtensionHost.IconFor(Manifest.Icon) ?? (ImageSource)Application.Current.FindResource("Icon.Info");
        public string Title => Texts.All.GetValueOrDefault("name", Manifest.Name);
    }

    private readonly List<LoadedExtension> _extensions = [];
    private readonly Dictionary<string, (LoadedExtension Extension, ExtensionCommand Command)> _extensionKeys = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, LayoutDocument> _diffTabs = [];
    private bool _extensionsLoaded;

    // ================================================================== loading

    private void ShowExtensions()
    {
        new ExtensionsDialog { Owner = this }.ShowDialog();
        LoadExtensions();
    }

    /// <summary>
    /// Brings the editor in line with what is installed and switched on. Extensions that did not change keep running,
    /// unless <paramref name="restart"/> is set.
    /// </summary>
    internal void LoadExtensions(bool restart = false)
    {
        var records = ExtensionStore.Load().Where(e => e.Enabled).ToList();
        var openPanels = _extensionsLoaded ? OpenExtensionPanels() : _settings.ExtensionPanels.ToList();
        foreach (var x in _extensions.ToList())
        {
            if (!restart && records.Any(r => r.Id == x.Record.Id && r.Version == x.Record.Version && r.Sha256 == x.Record.Sha256
                                             && r.InstalledAt == x.Record.InstalledAt && r.Permissions.SequenceEqual(x.Record.Permissions))) continue;
            Unload(x);
            _extensions.Remove(x);
        }
        foreach (var r in records.Where(r => _extensions.All(x => x.Record.Id != r.Id)))
        {
            if (ExtensionStore.ManifestOf(r) is not { } manifest)
            {
                AppendOutput($"[{Loc.T("ide.extensions.title")}] {Loc.T("ide.ext.broken", r.Name)}\n");
                continue;
            }
            _extensions.Add(new LoadedExtension { Record = r, Manifest = manifest, Texts = ExtensionTexts.Load(r.Directory, manifest) });
        }
        _extensions.Sort((a, b) => string.Compare(a.Title, b.Title, StringComparison.CurrentCultureIgnoreCase));
        _extensionsLoaded = true;

        BuildExtensionMenus();
        BuildEditorContributions();
        if (_settings.ExtensionTheme is { } theme) SetEditorTheme(theme);
        else UpdateEditorThemeMenu();
        foreach (var x in _extensions)
        {
            if (x.Manifest.Main is null) continue;
            if (x.Manifest.Startup == "editor" || (x.Manifest.Startup == "project" && _projectRoot is not null)) Start(x);
            if (x.Pane is null && x.Manifest.Contributes.Panel is not null && openPanels.Contains(x.Record.Id)) ShowExtensionPanel(x, activate: false);
        }
    }

    private void Unload(LoadedExtension x)
    {
        if (x.Pane is { } pane)
        {
            pane.Content = null;
            if (pane.IsHidden) Dock.Layout.Hidden.Remove(pane);
            else pane.Parent?.RemoveChild(pane);
            x.Pane = null;
        }
        StopHost(x);
    }

    private void StopHost(LoadedExtension x)
    {
        if (x.Status is { } status) ExtensionStatus.Children.Remove(status);
        x.Status = null;
        if (x.Host is not { } host) return;
        (host.View.Parent as Panel)?.Children.Remove(host.View);
        host.Dispose();
        x.Host = null;
    }

    private void StopExtensions()
    {
        _projectWatcher?.Dispose();
        foreach (var x in _extensions) StopHost(x);
    }

    /// <summary>The running host of an extension: started when it is not running yet, started again after a crash.</summary>
    private ExtensionHost? Start(LoadedExtension x)
    {
        if (x.Manifest.Main is null) return null;
        if (x.Host is { Failed: true }) StopHost(x);
        if (x.Host is { } running) return running;
        var host = new ExtensionHost(x.Record, x.Manifest, x.Texts, this);
        x.Host = host;
        if (x.Pane?.Content is Grid panel) panel.Children.Add(host.View);
        else ExtensionParking.Children.Add(host.View);
        return host;
    }

    private void SendToExtensions(string @event, object? data, string permission)
    {
        foreach (var x in _extensions)
            if (x.Host is { } host && x.Record.Permissions.Contains(permission)) host.Send(@event, data);
    }

    // ================================================================== menus and shortcuts

    /// <summary>Shortcuts the editor and its code engine use themselves; an extension cannot take them over.</summary>
    private static readonly HashSet<string> ReservedKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "Ctrl+X", "Ctrl+C", "Ctrl+V", "Ctrl+A", "Ctrl+D", "Ctrl+G", "Ctrl+K", "Ctrl+L", "Ctrl+I", "Ctrl+Enter", "Ctrl+Shift+K", "Ctrl+Shift+L",
        "Ctrl+F4", "Ctrl+Shift+Z", "Ctrl+Shift+Enter", "Alt+F4", "F3", "Shift+F3", "F8", "Shift+F8",
    };

    private static bool IsReserved(string key)
    {
        if (ReservedKeys.Contains(key)) return true;
        return typeof(IdeCommands).GetFields().Select(f => f.GetValue(null)).OfType<RoutedUICommand>()
            .SelectMany(c => c.InputGestures.OfType<KeyGesture>()).Any(g => KeyName(g.Key, g.Modifiers) is { } name && name.Equals(key, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>"Ctrl+Shift+G" for a key press, in the order the manifest uses; null for keys no shortcut can have.</summary>
    private static string? KeyName(Key key, ModifierKeys modifiers)
    {
        string? name = key switch
        {
            >= Key.A and <= Key.Z => key.ToString(),
            >= Key.D0 and <= Key.D9 => ((char)('0' + (key - Key.D0))).ToString(),
            >= Key.F1 and <= Key.F12 => key.ToString(),
            Key.Enter => "Enter",
            _ => null,
        };
        return name is null || modifiers.HasFlag(ModifierKeys.Windows) ? null
            : (modifiers.HasFlag(ModifierKeys.Control) ? "Ctrl+" : "") + (modifiers.HasFlag(ModifierKeys.Shift) ? "Shift+" : "")
              + (modifiers.HasFlag(ModifierKeys.Alt) ? "Alt+" : "") + name;
    }

    /// <summary>Modifiers in one order, so "Alt+Ctrl+G" and "Ctrl+Alt+G" are the same shortcut.</summary>
    private static string NormalKey(string key)
    {
        var parts = key.Split('+');
        return string.Concat(new[] { "Ctrl", "Shift", "Alt" }.Where(m => parts[..^1].Contains(m)).Select(m => m + "+")) + parts[^1];
    }

    private void BuildExtensionMenus()
    {
        while (ExtensionsMenu.Items.Count > 1) ExtensionsMenu.Items.RemoveAt(1);
        if (ResetLayoutMenu.Parent is MenuItem view)
            foreach (var old in view.Items.OfType<MenuItem>().Where(i => i.Tag is LoadedExtension).ToList()) view.Items.Remove(old);

        _extensionKeys.Clear();
        foreach (var x in _extensions)
            foreach (var c in x.Manifest.Contributes.Commands)
                if (c.Key is { } key && !IsReserved(NormalKey(key))) _extensionKeys.TryAdd(NormalKey(key), (x, c));

        var withMenu = _extensions.Where(x => x.Manifest.Contributes.Commands.Length > 0 || x.Manifest.Contributes.Panel is not null).ToList();
        if (withMenu.Count > 0) ExtensionsMenu.Items.Add(new Separator());
        foreach (var x in withMenu)
        {
            var sub = new MenuItem { Header = Escape(x.Title), Icon = new Image { Source = x.Icon } };
            if (x.Manifest.Contributes.Panel is { } panel)
            {
                sub.Items.Add(PanelItem(x, panel));
                if (x.Manifest.Contributes.Commands.Length > 0) sub.Items.Add(new Separator());
                if (ResetLayoutMenu.Parent is MenuItem viewMenu) viewMenu.Items.Insert(viewMenu.Items.IndexOf(ResetLayoutMenu), PanelItem(x, panel));
            }
            foreach (var c in x.Manifest.Contributes.Commands) sub.Items.Add(CommandItem(x, c, null));
            ExtensionsMenu.Items.Add(sub);
        }
    }

    private static string Escape(string text) => text.Replace("_", "__");

    private MenuItem PanelItem(LoadedExtension x, ExtensionPanel panel)
    {
        var item = new MenuItem { Header = Escape(x.Texts.Get(panel.Title)), Icon = new Image { Source = x.Icon }, Tag = x };
        item.Click += (_, _) => ShowExtensionPanel(x);
        return item;
    }

    private MenuItem CommandItem(LoadedExtension x, ExtensionCommand c, object? args)
    {
        var item = new MenuItem { Header = Escape(x.Texts.Get(c.Title)), Tag = x };
        if (ExtensionHost.IconFor(c.Icon) is { } icon) item.Icon = new Image { Source = icon };
        if (c.Key is { } key && _extensionKeys.TryGetValue(NormalKey(key), out var owner) && owner.Command == c) item.InputGestureText = NormalKey(key);
        item.Click += (_, _) => RunExtensionCommand(x, c, args);
        return item;
    }

    private void RunExtensionCommand(LoadedExtension x, ExtensionCommand c, object? args)
    {
        if (Start(x) is { } host) _ = host.RunCommandAsync(c.Id, args);
    }

    /// <summary>The commands of extensions at the end of a right-click menu, for this kind of file.</summary>
    private void AddExtensionItems(ContextMenu menu, string place, string? file, object args, bool folder = false)
    {
        foreach (var old in menu.Items.OfType<FrameworkElement>().Where(i => i.Tag is LoadedExtension or "ext").ToList()) menu.Items.Remove(old);
        bool first = true;
        foreach (var x in _extensions)
            foreach (var c in x.Manifest.Contributes.Commands.Where(c => c.Menu?.Contains(place) == true))
            {
                if (c.When is { Length: > 0 } when && (folder || !when.Any(w => w.StartsWith('.')
                        ? w.Equals(Path.GetExtension(file ?? ""), StringComparison.OrdinalIgnoreCase) : w.Equals(LanguageFor(file), StringComparison.OrdinalIgnoreCase)))) continue;
                if (first) menu.Items.Add(new Separator { Tag = "ext" });
                first = false;
                menu.Items.Add(CommandItem(x, c, args));
            }
    }

    private void EditorMenu_Opened(object sender, RoutedEventArgs e)
    {
        if (sender is ContextMenu menu) AddExtensionItems(menu, "editor", _activeDoc?.FilePath, new { path = _activeDoc?.FilePath });
    }

    private (string Name, long At) _lastShortcut;

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Handled || _extensionKeys.Count == 0) return;
        // AltGr is Ctrl+Alt for Windows: with it people type letters (Polish and other layouts), not shortcuts.
        if (e.KeyboardDevice.IsKeyDown(Key.RightAlt)) return;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (KeyName(key, Keyboard.Modifiers) is not { } name || !_extensionKeys.ContainsKey(name)) return;
        e.Handled = true;
        RunExtensionShortcut("ext:" + name);
    }

    /// <summary>A shortcut pressed in the window or in the code; the code reports it too when both see the same key.</summary>
    private void RunExtensionShortcut(string name)
    {
        name = name["ext:".Length..];
        if (_lastShortcut.Name == name && Environment.TickCount64 - _lastShortcut.At < 120) return;
        _lastShortcut = (name, Environment.TickCount64);
        if (_extensionKeys.TryGetValue(name, out var hit)) RunExtensionCommand(hit.Extension, hit.Command, new { path = _activeDoc?.FilePath });
    }

    // ================================================================== languages, snippets, themes

    private static readonly Dictionary<string, string> _extensionLanguages = new(StringComparer.OrdinalIgnoreCase);

    private static string? ExtensionLanguageFor(string? path) =>
        path is not null && _extensionLanguages.TryGetValue(Path.GetExtension(path), out var id) ? id : null;

    private JsonNode? ReadPart(LoadedExtension x, string file)
    {
        try
        {
            string path = Path.Combine(x.Record.Directory, ExtensionRules.Inside(file)!.Replace('/', Path.DirectorySeparatorChar));
            return JsonNode.Parse(File.ReadAllText(path), documentOptions: new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            AppendOutput($"[{x.Title}] {file}: {ex.Message}\n");
            return null;
        }
    }

    private void BuildEditorContributions()
    {
        var languages = new JsonArray();
        var snippets = new JsonObject();
        var keys = new JsonObject();
        _extensionLanguages.Clear();
        foreach (var x in _extensions)
        {
            foreach (var l in x.Manifest.Contributes.Languages)
            {
                if (ReadPart(x, l.File) is not JsonObject data) continue;
                foreach (string ext in l.Extensions) _extensionLanguages.TryAdd(ext, l.Id);
                languages.Add(new JsonObject
                {
                    ["id"] = l.Id, ["extensions"] = new JsonArray([.. l.Extensions.Select(e => (JsonNode)e!)]), ["data"] = data,
                });
            }
            foreach (var s in x.Manifest.Contributes.Snippets)
            {
                // The format of Visual Studio Code: { "name": { "prefix": ..., "body": [lines], "description": ... } }.
                if (ReadPart(x, s.File) is not JsonObject file) continue;
                if (snippets[s.Language] is not JsonArray list) snippets[s.Language] = list = [];
                foreach (var (name, value) in file)
                {
                    if (value is not JsonObject item) continue;
                    string body = item["body"] is JsonArray lines ? string.Join('\n', lines.Select(v => v?.ToString())) : item["body"]?.ToString() ?? "";
                    foreach (string? prefix in item["prefix"] is JsonArray many ? many.Select(v => v?.ToString()) : [item["prefix"]?.ToString()])
                        if (prefix is { Length: > 0 } && body.Length > 0)
                            list.Add(new JsonObject { ["name"] = name, ["prefix"] = prefix, ["body"] = body, ["description"] = item["description"]?.ToString() ?? name });
                }
            }
        }
        foreach (string key in _extensionKeys.Keys)
        {
            var parts = key.Split('+');
            string code = parts[^1] is { Length: 1 } one ? (char.IsAsciiDigit(one[0]) ? "Digit" : "Key") + one : parts[^1];
            keys[string.Concat(parts[..^1].Select(m => m.ToLowerInvariant() + "+")) + code] = "ext:" + key;
        }
        EditorView.ExtensionsJson = new JsonObject { ["languages"] = languages, ["snippets"] = snippets, ["keys"] = keys }.ToJsonString();
        foreach (var doc in _docs)
        {
            _ = doc.View.ApplyExtensionsAsync();
            _ = doc.View.SetLanguageAsync(LanguageFor(doc.FilePath));
        }
    }

    private void UpdateEditorThemeMenu()
    {
        foreach (var old in EditorThemeMenu.Items.OfType<FrameworkElement>().Where(i => i is Separator || i.Tag is string t && t.StartsWith("ext:", StringComparison.Ordinal)).ToList())
            EditorThemeMenu.Items.Remove(old);
        var themes = _extensions.SelectMany(x => x.Manifest.Contributes.Themes.Select(t => (x, t))).ToList();
        if (themes.Count > 0) EditorThemeMenu.Items.Add(new Separator());
        foreach (var (x, t) in themes)
        {
            var item = new MenuItem { Header = Escape(x.Texts.Get(t.Name)), InputGestureText = x.Title, Tag = $"ext:{x.Record.Id}/{t.Id}" };
            item.Click += EditorTheme_Click;
            EditorThemeMenu.Items.Add(item);
        }
        string current = _settings.ExtensionTheme ?? _settings.EditorTheme;
        foreach (var item in EditorThemeMenu.Items.OfType<MenuItem>()) item.IsChecked = (string)item.Tag == current;
    }

    /// <summary>
    /// Takes "dark", "light" or "ext:&lt;extension&gt;/&lt;theme&gt;" and returns the base it stands for. A theme whose
    /// extension is gone or switched off falls back to the base it was used with.
    /// </summary>
    private string UseExtensionTheme(string theme)
    {
        _settings.ExtensionTheme = null;
        EditorView.ExtensionTheme = null;
        if (!theme.StartsWith("ext:", StringComparison.Ordinal)) return theme;
        string[] parts = theme["ext:".Length..].Split('/');
        var x = _extensions.FirstOrDefault(e => e.Record.Id == parts[0]);
        var t = x?.Manifest.Contributes.Themes.FirstOrDefault(i => i.Id == parts.ElementAtOrDefault(1));
        if (x is null || t is null || ReadPart(x, t.File) is not JsonObject data) return _settings.EditorTheme;
        Color background = t.Base == "light" ? Colors.White : Color.FromRgb(0x1E, 0x1E, 0x1E);
        try
        {
            if (data["colors"]?["editor.background"]?.ToString() is { } hex && ColorConverter.ConvertFromString(hex) is Color c) background = c;
        }
        catch (Exception ex) when (ex is FormatException or InvalidOperationException) { }
        _settings.ExtensionTheme = theme;
        EditorView.ExtensionTheme = (t.Base, data.ToJsonString(), background);
        return t.Base;
    }

    private void ThemeChangedForExtensions()
    {
        foreach (var tab in _diffTabs.Values) if (tab.Content is EditorView view) _ = view.SetThemeAsync(_settings.EditorTheme);
        foreach (var x in _extensions)
        {
            x.Host?.ApplyBackground();
            x.Host?.Send("theme", ((IExtensionShell)this).Theme);
        }
    }

    // ================================================================== panels and status bar

    private IEnumerable<LayoutAnchorable> ExtensionPanes(string place) =>
        _extensions.Where(x => x.Pane is not null && x.Manifest.Contributes.Panel?.Place == place).Select(x => x.Pane!);

    private List<string> OpenExtensionPanels() => _extensions.Where(x => x.Pane is { IsHidden: false }).Select(x => x.Record.Id).ToList();

    private void ShowExtensionPanel(LoadedExtension x, bool activate = true)
    {
        if (x.Manifest.Contributes.Panel is not { } panel || Start(x) is not { } host) return;
        if (x.Pane is null)
        {
            ExtensionParking.Children.Remove(host.View);
            var content = new Grid();
            content.SetResourceReference(System.Windows.Controls.Panel.BackgroundProperty, "Ide.Panel");
            content.Children.Add(host.View);
            var pane = new LayoutAnchorable
            {
                Title = x.Texts.Get(panel.Title), ContentId = "ext:" + x.Record.Id, IconSource = x.Icon,
                CanClose = false, CanHide = true, CanAutoHide = false, Content = content,
            };
            x.Pane = pane;
            WatchToolWindow(pane);
            // A new window counts as neither docked nor hidden: RestorePane puts it at its place in its bar.
        }
        RestorePane(x.Pane, activate);
        host.Send("panel.shown", null);
    }

    void IExtensionShell.ShowPanel(ExtensionHost host)
    {
        if (_extensions.FirstOrDefault(x => x.Host == host) is { } x) ShowExtensionPanel(x);
    }

    void IExtensionShell.SetStatusBar(ExtensionHost host, string text, string tooltip, string command)
    {
        if (_extensions.FirstOrDefault(x => x.Host == host) is not { } x) return;
        if (text.Length == 0)
        {
            if (x.Status is { } old) ExtensionStatus.Children.Remove(old);
            x.Status = null;
            return;
        }
        if (x.Status is null)
        {
            x.Status = new TextBlock { Style = (Style)FindResource("Glass.StatusText"), MaxWidth = 260, TextTrimming = TextTrimming.CharacterEllipsis };
            var owner = x;
            x.Status.MouseLeftButtonUp += (s, _) =>
            {
                string id = (string)((TextBlock)s).Tag;
                if (owner.Manifest.Contributes.Commands.FirstOrDefault(c => c.Id == id) is { } c) RunExtensionCommand(owner, c, null);
                else ShowExtensionPanel(owner);
            };
            ExtensionStatus.Children.Add(x.Status);
        }
        x.Status.Text = text.Length > 80 ? text[..80] : text;
        x.Status.ToolTip = tooltip.Length > 0 ? tooltip : x.Title;
        x.Status.Tag = command;
        x.Status.Cursor = command.Length > 0 || x.Manifest.Contributes.Panel is not null ? Cursors.Hand : null;
    }

    // ================================================================== documents

    private void OnActiveDocumentChanged()
    {
        if (_extensionsLoaded) SendToExtensions("editor.activated", new { path = _activeDoc?.FilePath }, "editor");
    }

    private async Task<string> FormatOnSaveAsync(EditorDocument doc, string path, string text)
    {
        foreach (var host in _extensions.Select(x => x.Host).OfType<ExtensionHost>().Where(h => h.WantsWillSave).ToList())
        {
            string? formatted = await host.WillSaveAsync(new ExtensionDocument(path, Relative(path), Path.GetFileName(path), LanguageFor(path), text, "", doc.View.Line, doc.View.Column));
            if (formatted is null || formatted == text) continue;
            await doc.View.ReplaceAllAsync(formatted);
            text = formatted;
        }
        return text;
    }

    private string? Relative(string? path)
    {
        if (path is null || _projectRoot is null) return null;
        string rel = Path.GetRelativePath(_projectRoot, path);
        return rel.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(rel) ? null : rel.Replace('\\', '/');
    }

    string? IExtensionShell.ProjectRoot => _projectRoot;
    object IExtensionShell.Theme => new { window = _settings.DockTheme == "Aero Dark" ? "dark" : "light", editor = _settings.EditorTheme };

    async Task<ExtensionDocument?> IExtensionShell.DocumentAsync()
    {
        if (_activeDoc is not { } doc) return null;
        string text = await doc.View.GetTextAsync(), selection = await doc.View.GetSelectionAsync();
        return new ExtensionDocument(doc.FilePath, Relative(doc.FilePath), doc.DisplayName, LanguageFor(doc.FilePath), text, selection, doc.View.Line, doc.View.Column);
    }

    private EditorDocument NeedDocument() => _activeDoc ?? throw new InvalidOperationException("no document is open");
    private EditorDocument NeedEditable() => NeedDocument() is { ReadOnly: false } doc ? doc : throw new InvalidOperationException("the document is read-only");
    Task IExtensionShell.SetDocumentTextAsync(string text) => NeedEditable().View.ReplaceAllAsync(text);
    Task IExtensionShell.ReplaceSelectionAsync(string text) => NeedEditable().View.ReplaceSelectionAsync(text);

    async Task IExtensionShell.OpenAsync(string path, int line, int column)
    {
        if (!File.Exists(path)) throw new FileNotFoundException(path);
        OpenFile(path);
        if (line > 0 && DocumentFor(path) is { } doc) await doc.View.RevealLineAsync(line, Math.Max(1, column));
    }

    void IExtensionShell.OpenText(string text, string language)
    {
        var doc = NewDocument(null, "");
        _ = doc.View.SetTextAsync(text, language.Length > 0 ? language : "plaintext");
    }

    async Task IExtensionShell.ReloadDocumentsAsync()
    {
        foreach (var doc in _docs.Where(d => d is { IsDirty: false, ReadOnly: false, FilePath: not null }).ToList())
        {
            try
            {
                if (!File.Exists(doc.FilePath)) continue;
                var file = await Task.Run(() => TextFile.Read(doc.FilePath!));
                if (file.ReadOnly) continue;
                string disk = file.Text;
                (doc.Encoding, doc.CrLf) = (file.Encoding, file.CrLf);
                if (!doc.View.Ready.IsCompleted)
                {
                    // A tab that was not in front yet has not started its editor: it gets the new text when it does.
                    _ = doc.View.SetTextAsync(disk, LanguageFor(doc.FilePath));
                    continue;
                }
                string shown = await doc.View.GetTextAsync();
                if (!doc.IsDirty && disk.Replace("\r\n", "\n") != shown.Replace("\r\n", "\n")) await doc.View.ReloadTextAsync(disk);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    /// <summary>A comparison in a document tab, in the colours of the editor; the same key uses the same tab again.</summary>
    void IExtensionShell.ShowDiff(string key, string title, string left, string right, string language)
    {
        if (!_diffTabs.TryGetValue(key, out var tab))
        {
            tab = new LayoutDocument { ContentId = "diff:" + key, IconSource = (ImageSource)FindResource("Icon.Copy"), Content = new EditorView(diff: true) };
            _diffTabs[key] = tab;
            DocumentHost().Children.Add(tab);
            UpdateStartPageClose();
        }
        tab.Title = title;
        var view = (EditorView)tab.Content;
        tab.IsActive = true;
        _ = view.SetThemeAsync(_settings.EditorTheme);
        _ = view.SetDiffAsync(left, right, language.StartsWith('.') || language.Contains('/') || language.Contains('\\') ? LanguageFor(language) : language.Length > 0 ? language : "plaintext");
    }

    private LayoutDocument? DiffTabOf(EditorView view) => _diffTabs.Values.FirstOrDefault(t => t.Content == view);

    private void CloseDiffTab(LayoutDocument tab)
    {
        foreach (string key in _diffTabs.Where(t => t.Value == tab).Select(t => t.Key).ToList()) _diffTabs.Remove(key);
        if (tab.Content is EditorView view && _docs.All(d => d.View != view)) view.DisposeWebView();
    }

    // ================================================================== project

    private FileSystemWatcher? _projectWatcher;
    private DispatcherTimer? _projectChanged;
    private bool _watchProject;

    private void OnProjectOpened()
    {
        if (!_extensionsLoaded) return;
        if (_watchProject) WatchProjectFolder();
        foreach (var x in _extensions)
        {
            if (x.Manifest.Startup == "project") Start(x);
            if (x.Host is { SeesProject: true } host) host.Send("project.opened", new { root = _projectRoot });
        }
    }

    /// <summary>Files of the project as the project tree shows them: without build output, packages and the .git folder.</summary>
    IReadOnlyList<string> IExtensionShell.ProjectFiles()
    {
        var files = new List<string>();
        if (_projectRoot is not { } root) return files;
        var pending = new Queue<string>([root]);
        while (pending.TryDequeue(out string? dir) && files.Count < 20_000)
        {
            try
            {
                files.AddRange(Directory.EnumerateFiles(dir).Select(f => Path.GetRelativePath(root, f).Replace('\\', '/')).Order(StringComparer.OrdinalIgnoreCase));
                foreach (string sub in Directory.EnumerateDirectories(dir))
                    if (!FileNode.IsHidden(Path.GetFileName(sub)) && (File.GetAttributes(sub) & FileAttributes.ReparsePoint) == 0 && Path.GetFileName(sub) is not "bin") pending.Enqueue(sub);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        return files;
    }

    void IExtensionShell.WatchProject()
    {
        if (_watchProject) return;
        _watchProject = true;
        WatchProjectFolder();
    }

    private void WatchProjectFolder()
    {
        _projectWatcher?.Dispose();
        _projectWatcher = null;
        if (_projectRoot is not { } root) return;
        _projectChanged ??= new DispatcherTimer(TimeSpan.FromMilliseconds(500), DispatcherPriority.Background, (s, _) =>
        {
            ((DispatcherTimer)s!).Stop();
            SendToExtensions("project.changed", null, "project.read");
        }, Dispatcher) { IsEnabled = false };
        try
        {
            var watcher = new FileSystemWatcher(root) { IncludeSubdirectories = true, InternalBufferSize = 64 * 1024 };
            void Changed(object s, FileSystemEventArgs e)
            {
                // Build output and the object store of Git change by the thousand and mean nothing to extensions.
                string[] parts = (e.Name ?? "").Split(Path.DirectorySeparatorChar);
                if (parts.Any(p => p is "node_modules" or "bin" or "obj" or "target" or "__pycache__") || (parts[0] == ".git" && (parts.Contains("objects") || e.Name!.EndsWith(".lock", StringComparison.Ordinal)))) return;
                Dispatcher.BeginInvoke(() => { _projectChanged.Stop(); _projectChanged.Start(); });
            }
            watcher.Changed += Changed;
            watcher.Created += Changed;
            watcher.Deleted += Changed;
            watcher.Renamed += (s, e) => Changed(s, e);
            watcher.EnableRaisingEvents = true;
            _projectWatcher = watcher;
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException) { }
    }

    // ================================================================== messages

    void IExtensionShell.Status(string text) => SetStatus(text.Length > 200 ? text[..200] : text, StatusKind.Ready);
    void IExtensionShell.Output(string text) => AppendOutput(text);

    bool IExtensionShell.Confirm(string title, string text) =>
        GlassMessageBox.Show(this, text, title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    void IExtensionShell.Message(string title, string text, string kind) =>
        GlassMessageBox.Show(this, text, title, MessageBoxButton.OK,
            kind switch { "error" => MessageBoxImage.Error, "warning" => MessageBoxImage.Warning, _ => MessageBoxImage.Information });

    /// <summary>Repositories the user said No to: not asked again until the editor starts again.</summary>
    private readonly HashSet<string> _refusedRepositories = new(StringComparer.OrdinalIgnoreCase);

    bool IExtensionShell.TrustRepository(string title, string repository, IReadOnlyList<string> programs)
    {
        string fingerprint = RepositoryTrust.Fingerprint(programs), key = repository + "|" + fingerprint;
        if (_settings.TrustedRepositories.Contains(key, StringComparer.OrdinalIgnoreCase)) return true;
        if (_refusedRepositories.Contains(key)) return false;
        string list = string.Join("\n", programs.Take(8).Select(p => p.Length > 120 ? p[..120] + "..." : p)) + (programs.Count > 8 ? "\n..." : "");
        bool yes = GlassMessageBox.Show(this, Loc.T("ide.ext.gitTrust", Path.GetDirectoryName(repository) ?? repository, list), title, MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;
        if (!yes) { _refusedRepositories.Add(key); return false; }
        _settings.TrustedRepositories.Add(key);
        if (_settings.TrustedRepositories.Count > 200) _settings.TrustedRepositories.RemoveAt(0);
        _settings.Save();
        return true;
    }

    bool IExtensionShell.ConfirmLink(string title, Uri uri) =>
        GlassMessageBox.Show(this, Loc.T("ide.ext.openLink", title) + "\n\n" + uri.AbsoluteUri, title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
}
