using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using Code18.Branding;
using Code18.IDE.Editor;
using Code18.IDE.Models;
using Code18.IDE.Services;
using Code18.Toolchains;
using Microsoft.Web.WebView2.Core;

namespace Code18.IDE.Views;

/// <summary>One entry of the Instructions list: the overview or a toolchain.</summary>
public sealed class InstructionTopic
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Group { get; init; }
    public ImageSource? Logo { get; init; }
    public ToolchainDef? Definition { get; init; }
    public InstalledToolchain? Installed { get; init; }
    public string Status { get; init; } = "";
    public bool IsInstalled { get; init; }
}

/// <summary>
/// The Instructions tab: official-style guides for every language and tool .code 18 supports. Documents are
/// Markdown files in Instructions\&lt;language&gt;\&lt;id&gt;.md (English is the fallback), rendered in WebView2.
/// </summary>
public partial class InstructionsView : UserControl
{
    public const string OverviewId = "overview";
    public const string ExtensionsId = "extensions";

    private readonly MainWindow _main;
    private InstructionTopic? _current;
    private bool _webReady;
    private string? _pendingHtml;

    public InstructionsView(MainWindow main)
    {
        _main = main;
        InitializeComponent();
        SetPageBackground();
        Loaded += async (_, _) =>
        {
            EditorView.ClipSiblings(Doc);
            await InitializeWebAsync();
        };
        Loc.LanguageChanged += OnLanguageChanged;
        SetupLauncher.SetupClosed += Reload;
        _ = ReloadAsync(refresh: false);
    }

    /// <summary>Rebuilds the list (after Setup installed or removed toolchains, or the language changed).</summary>
    /// <summary>Detects the toolchains again (after Setup or Tools > Detect Installed Tools Again) and rebuilds the list.</summary>
    public void Reload() => _ = ReloadAsync(refresh: true);

    private int _reloadVersion;

    private async Task ReloadAsync(bool refresh)
    {
        int version = ++_reloadVersion;
        // Version probes start the tools: keep them off the UI thread.
        var found = await Task.Run(() =>
        {
            if (refresh) ToolchainLocator.Refresh();
            return ToolchainCatalog.All.Where(d => d.ForIde).ToDictionary(d => d.Id, d => ToolchainLocator.Find(d.Id));
        });
        if (version != _reloadVersion) return;
        string? selected = _requested ?? _current?.Id;
        var topics = new List<InstructionTopic>
        {
            new()
            {
                Id = OverviewId, Name = Loc.T("ide.instr.overview"), Group = Loc.T("ide.instr.group.start"),
                Logo = Application.Current.TryFindResource("Icon.Logo") as ImageSource, Status = Code18.Toolchains.Edition.Product,
            },
            new()
            {
                Id = ExtensionsId, Name = Loc.T("ide.extensions.title"), Group = Loc.T("ide.instr.group.start"),
                Logo = Application.Current.TryFindResource("Icon.Settings") as ImageSource, Status = Code18.Toolchains.Edition.Product,
            },
        };
        foreach (var def in ToolchainCatalog.All.Where(d => d.ForIde))
        {
            var installed = found[def.Id];
            topics.Add(new InstructionTopic
            {
                Id = def.Id,
                Name = def.Name,
                Group = Loc.T("group." + GroupKey(def.Group)),
                Logo = FileIcons.Picture(def.Logo),
                Definition = def,
                Installed = installed,
                Status = installed is null ? Loc.T("ide.instr.notInstalled") : Loc.T("ide.instr.installedVersion", installed.Version),
                IsInstalled = installed is not null,
            });
        }
        var view = new ListCollectionView(topics);
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(InstructionTopic.Group)));
        TopicList.ItemsSource = view;
        _current = null;
        _requested = null;
        TopicList.SelectedItem = topics.FirstOrDefault(t => t.Id == selected) ?? topics[0];
    }

    /// <summary>Topic asked for before the list was loaded.</summary>
    private string? _requested;

    public static string GroupKey(ToolchainGroup g) => g switch
    {
        ToolchainGroup.Desktop => "desktop",
        ToolchainGroup.Native => "native",
        ToolchainGroup.Web => "web",
        ToolchainGroup.Scripting => "scripting",
        ToolchainGroup.Jvm => "jvm",
        _ => "cross",
    };

    public void Show(string? id)
    {
        if (id is null) return;
        if (TopicList.ItemsSource is not ListCollectionView view)
        {
            _requested = id;
            return;
        }
        var topic = view.SourceCollection.Cast<InstructionTopic>().FirstOrDefault(t => t.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
        if (topic is not null)
        {
            TopicList.SelectedItem = topic;
            TopicList.ScrollIntoView(topic);
        }
    }

    private void OnLanguageChanged() => _ = ReloadAsync(refresh: false);

    /// <summary>After the window theme changed: the logos and the document in the colours of the theme.</summary>
    public void RefreshTheme()
    {
        SetPageBackground();
        _ = ReloadAsync(refresh: false);
    }

    private void SetPageBackground() =>
        Doc.DefaultBackgroundColor = FileIcons.Dark ? System.Drawing.Color.FromArgb(0x13, 0x26, 0x3D) : System.Drawing.Color.White;

    private void TopicList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (TopicList.SelectedItem is not InstructionTopic topic) return;
        _current = topic;
        HeaderLogo.Source = topic.Logo;
        HeaderTitle.Text = topic.Name;
        if (topic.Definition is { } def)
        {
            HeaderStatus.Text = topic.Installed is { } i
                ? Loc.T(i.Managed ? "ide.instr.header.managed" : "ide.instr.header.system", i.Version, i.Home)
                : Loc.T("ide.instr.header.missing", def.Publisher, Loc.Size(def.DownloadBytes));
            InstallButton.Visibility = topic.Installed is null ? Visibility.Visible : Visibility.Collapsed;
            HomepageButton.Visibility = Visibility.Visible;
            NewProjectButton.Visibility = ProjectTemplates.All.Any(t => t.Toolchains.Contains(def.Id)) ? Visibility.Visible : Visibility.Collapsed;
        }
        else
        {
            HeaderStatus.Text = Loc.T(topic.Id == ExtensionsId ? "ide.extensions.subtitle" : "ide.instr.header.overview");
            InstallButton.Visibility = Visibility.Collapsed;
            HomepageButton.Visibility = Visibility.Collapsed;
            NewProjectButton.Visibility = topic.Id == ExtensionsId ? Visibility.Collapsed : Visibility.Visible;
        }
        Render(topic);
    }

    // ------------------------------------------------------------------ documents

    /// <summary>Folders with the instruction documents for the current language, most specific first.</summary>
    private static IEnumerable<string> DocumentFolders()
    {
        string root = Path.Combine(AppContext.BaseDirectory, "Instructions");
        string language = Loc.Language;
        var names = new List<string> { language };
        if (LanguageCatalog.Get(language)?.Base is { } baseCode) names.Add(baseCode);
        names.Add(language.Split('-')[0]);
        names.Add("en");
        return names.Distinct(StringComparer.OrdinalIgnoreCase).Select(n => Path.Combine(root, n));
    }

    public static string? FindDocument(string id) =>
        DocumentFolders().Select(d => Path.Combine(d, id + ".md")).FirstOrDefault(File.Exists);

    private void Render(InstructionTopic topic)
    {
        string? path = FindDocument(topic.Id);
        string markdown;
        try
        {
            markdown = path is null ? Loc.T("ide.instr.noDocument") : File.ReadAllText(path);
        }
        catch (IOException ex)
        {
            markdown = ex.Message;
        }
        markdown = Expand(markdown, topic);
        // The title is shown above the document.
        var lines = markdown.Replace("\r\n", "\n").Split('\n').ToList();
        int first = lines.FindIndex(l => l.Trim().Length > 0);
        if (first >= 0 && lines[first].StartsWith("# ", StringComparison.Ordinal)) lines.RemoveAt(first);
        string body = Markdown.ToHtml(string.Join('\n', lines));
        ShowHtml(Page(body));
    }

    private static string Expand(string markdown, InstructionTopic topic)
    {
        var i = topic.Installed;
        return markdown
            .Replace("{{version}}", i?.Version ?? Loc.T("ide.instr.notInstalled"))
            .Replace("{{path}}", i?.Home ?? ToolchainPaths.HomeOf(topic.Id))
            .Replace("{{exe}}", i?.Executable ?? "")
            .Replace("{{toolchains}}", ToolchainPaths.Root);
    }

    private static string Page(string body)
    {
        string copy = JsonSerializer.Serialize(Loc.T("ide.instr.copy"));
        string copied = JsonSerializer.Serialize(Loc.T("ide.instr.copied"));
        string nonce = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16));
        return $$"""
            <!DOCTYPE html>
            <html lang="{{WebUtility.HtmlEncode(Loc.Language)}}" class="{{(FileIcons.Dark ? "dark" : "light")}}">
            <head>
            <meta charset="utf-8">
            <meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'unsafe-inline'; script-src 'nonce-{{nonce}}'; img-src data:; base-uri 'none'; form-action 'none'">
            <style>
            html { background: #fff; }
            body { font: 14px/1.6 "Segoe UI", system-ui, sans-serif; color: #1e2a36; margin: 0; padding: 14px 32px 56px; max-width: 900px; }
            h2 { font-size: 19px; font-weight: 600; margin: 30px 0 8px; padding-bottom: 5px; border-bottom: 1px solid #e3e8ef; color: #1b3a60; }
            h3 { font-size: 15.5px; font-weight: 600; margin: 22px 0 6px; color: #1b3a60; }
            h4 { font-size: 14px; font-weight: 600; margin: 18px 0 4px; }
            p { margin: 8px 0; }
            a { color: #1a66c2; text-decoration: none; }
            a:hover { text-decoration: underline; }
            code { font-family: "Cascadia Mono", Consolas, monospace; font-size: 12.5px; background: #f0f3f7; border-radius: 3px; padding: 1px 4px; }
            pre { position: relative; background: #1e1e1e; color: #dcdcdc; border-radius: 4px; padding: 12px 14px; overflow: auto; margin: 10px 0; }
            pre code { background: none; padding: 0; color: inherit; font-size: 12.5px; line-height: 1.5; }
            pre button { position: absolute; top: 6px; right: 6px; display: none; font: 12px "Segoe UI", sans-serif; color: #dcdcdc;
                         background: #3a3d41; border: 1px solid #555; border-radius: 3px; padding: 2px 10px; cursor: pointer; }
            pre:hover button { display: block; }
            pre button:hover { background: #45494e; }
            ul, ol { padding-left: 24px; margin: 8px 0; }
            li { margin: 3px 0; }
            table { border-collapse: collapse; margin: 12px 0; }
            th, td { border: 1px solid #dde3ea; padding: 5px 10px; text-align: left; vertical-align: top; }
            th { background: #f4f7fa; font-weight: 600; }
            table.facts td:first-child { background: #f4f7fa; color: #4a5868; width: 110px; }
            blockquote { margin: 12px 0; padding: 6px 14px; border-left: 4px solid #2b7cd3; background: #eef5fd; }
            blockquote.warning, blockquote.important { border-color: #c77c02; background: #fff6e5; }
            blockquote.tip { border-color: #2e7d32; background: #edf7ee; }
            blockquote p { margin: 4px 0; }
            kbd { font: 12px "Segoe UI", sans-serif; border: 1px solid #c8d0da; border-bottom-width: 2px; border-radius: 3px; padding: 0 5px; background: #fafbfc; }
            hr { border: 0; border-top: 1px solid #e3e8ef; margin: 24px 0; }
            /* Aero Dark: the deep blue of the editor panels */
            html.dark { background: #13263d; }
            .dark body { color: #dce6f2; }
            .dark h2 { color: #e3edf8; border-bottom-color: #2a4d78; }
            .dark h3 { color: #e3edf8; }
            .dark a { color: #72b6f2; }
            .dark code { background: #1b3859; color: #e6eef8; }
            .dark pre { background: #0d1f35; border: 1px solid #23446b; }
            .dark pre code { background: none; }
            .dark th, .dark td { border-color: #2a4d78; }
            .dark th, .dark table.facts td:first-child { background: #1b3a5e; color: #c3d3e6; }
            .dark blockquote { background: #17365a; border-left-color: #3b8edb; }
            .dark blockquote.warning, .dark blockquote.important { background: #3a2f17; border-left-color: #d9962a; }
            .dark blockquote.tip { background: #173a26; border-left-color: #5fbf6e; }
            .dark kbd { background: #1b3859; border-color: #35598a; color: #e6eef8; }
            .dark hr { border-top-color: #2a4d78; }
            .dark ::-webkit-scrollbar { width: 12px; height: 12px; background: #0f2239; }
            .dark ::-webkit-scrollbar-thumb { background: #35597f; border-radius: 4px; border: 2px solid #0f2239; }
            </style>
            </head>
            <body>
            {{body}}
            <script nonce="{{nonce}}">
            const COPY = {{copy}}, COPIED = {{copied}};
            document.querySelectorAll('pre').forEach(pre => {
              const button = document.createElement('button');
              button.textContent = COPY;
              button.addEventListener('click', () => {
                window.chrome.webview.postMessage({ copy: pre.querySelector('code').innerText });
                button.textContent = COPIED;
                setTimeout(() => button.textContent = COPY, 1500);
              });
              pre.appendChild(button);
            });
            </script>
            </body>
            </html>
            """;
    }

    // ------------------------------------------------------------------ WebView2

    private async Task InitializeWebAsync()
    {
        if (Doc.CoreWebView2 is not null) return;
        try
        {
            await Doc.EnsureCoreWebView2Async(await EditorView.Environment());
        }
        catch (Exception ex) when (ex is WebView2RuntimeNotFoundException or InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            ShowMessage(Loc.T("ide.webview.missing"));
            return;
        }
        if (Doc.CoreWebView2 is not { } core) return;
        EditorView.ClipSiblings(Doc);
        core.Settings.AreDefaultContextMenusEnabled = true;
        core.Settings.IsStatusBarEnabled = false;
        core.Settings.AreDevToolsEnabled = false;
        core.Settings.IsZoomControlEnabled = true;
        core.NavigationStarting += OnNavigationStarting;
        core.NewWindowRequested += (_, e) =>
        {
            e.Handled = true;
            OpenLink(e.Uri);
        };
        core.WebMessageReceived += (_, e) =>
        {
            try
            {
                using var json = JsonDocument.Parse(e.WebMessageAsJson);
                if (json.RootElement.TryGetProperty("copy", out var text)) Clipboard.SetText(text.GetString() ?? "");
            }
            catch (Exception ex) when (ex is JsonException or System.Runtime.InteropServices.ExternalException) { }
        };
        _webReady = true;
        if (_pendingHtml is not null)
        {
            core.NavigateToString(_pendingHtml);
            _pendingHtml = null;
        }
    }

    private void ShowHtml(string html)
    {
        DocMessage.Visibility = Visibility.Collapsed;
        Doc.Visibility = Visibility.Visible;
        if (_webReady && Doc.CoreWebView2 is { } core) core.NavigateToString(html);
        else _pendingHtml = html;
    }

    private void ShowMessage(string text)
    {
        Doc.Visibility = Visibility.Collapsed;
        DocMessage.Text = text;
        DocMessage.Visibility = Visibility.Visible;
    }

    private void OnNavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
    {
        string uri = e.Uri;
        if (uri.StartsWith("data:", StringComparison.OrdinalIgnoreCase) || uri.StartsWith("about:", StringComparison.OrdinalIgnoreCase)) return;
        e.Cancel = true;
        OpenLink(uri);
    }

    /// <summary>http(s) links open in the browser; code18:topic/&lt;id&gt; and code18:new/&lt;template&gt; stay in the IDE.</summary>
    private void OpenLink(string uri)
    {
        if (uri.StartsWith("code18:", StringComparison.OrdinalIgnoreCase))
        {
            string target = uri["code18:".Length..].TrimStart('/');
            if (target.StartsWith("topic/", StringComparison.OrdinalIgnoreCase)) Dispatcher.BeginInvoke(() => Show(target[6..]));
            else if (target.StartsWith("new/", StringComparison.OrdinalIgnoreCase)) Dispatcher.BeginInvoke(() => _main.ShowNewProject(target[4..]));
            else if (target.Equals("tools", StringComparison.OrdinalIgnoreCase)) Dispatcher.BeginInvoke(() => _main.OpenLanguagesAndTools(null));
            return;
        }
        if (uri.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || uri.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
        {
            try { Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true }); }
            catch (Win32Exception) { }
        }
    }

    // ------------------------------------------------------------------ buttons

    private void Install_Click(object sender, RoutedEventArgs e)
    {
        if (_current?.Definition is { } def) _main.OpenLanguagesAndTools([def.Id]);
    }

    private void NewProject_Click(object sender, RoutedEventArgs e)
    {
        string? template = _current?.Definition is { } def ? ProjectTemplates.All.FirstOrDefault(t => t.Toolchains.Contains(def.Id))?.Id : null;
        _main.ShowNewProject(template);
    }

    private void Homepage_Click(object sender, RoutedEventArgs e)
    {
        if (_current?.Definition is { } def) OpenLink(def.Homepage);
    }

    private void ManageTools_Click(object sender, RoutedEventArgs e) => _main.OpenLanguagesAndTools(null);

    public void Detach()
    {
        Loc.LanguageChanged -= OnLanguageChanged;
        SetupLauncher.SetupClosed -= Reload;
        Doc.Dispose();
    }
}
