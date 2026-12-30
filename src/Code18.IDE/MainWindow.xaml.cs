using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using AvalonDock;
using AvalonDock.Layout;
using AvalonDock.Themes;
using Code18.Branding;
using Code18.Compiler;
using Code18.Compiler.Projects;
using Code18.Format;
using Code18.IDE.Editor;
using Code18.IDE.Models;
using Code18.IDE.Services;
using Code18.IDE.Views;
using Code18.Runtime.Core;
using Code18.Toolchains;
using Microsoft.Win32;
using WindowBackdrop = Wpf.Ui.Controls.WindowBackdrop;
using WindowBackdropType = Wpf.Ui.Controls.WindowBackdropType;

namespace Code18.IDE;

public partial class MainWindow : Window, HistoryWindow.IHost
{
    private enum StatusKind { Ready, Building, Running, Error }

    private readonly IdeSettings _settings = IdeSettings.Load();
    private readonly List<EditorDocument> _docs = [];
    private readonly ConcurrentQueue<string> _pendingOutput = new();
    private readonly DispatcherTimer _outputTimer;
    private readonly DispatcherTimer _autoSaveTimer;
    private bool _autoSaving;
    private readonly StringBuilder _stderr = new();

    private EditorDocument? _active;
    private EditorDocument? _activeDoc
    {
        get => _active;
        set
        {
            if (_active == value) return;
            _active = value;
            OnActiveDocumentChanged();
        }
    }
    private LayoutDocument? _startPage;
    private LayoutDocument? _instructionsDoc;
    private InstructionsView? _instructions;
    private string? _projectRoot;
    private string? _entryOverride;

    // Last successful build.
    private string? _lastContainer;
    private string? _lastRoot;

    // Project detected for the status bar.
    private string? _projectLanguage;
    private string? _projectToolchain;

    private RunSession? _session;
    private CancellationTokenSource? _buildCts;
    private bool _forceClose;
    private string _statusKey = "ide.status.ready";

    public MainWindow()
    {
        InitializeComponent();
        WatchToolWindows();

        Bind(IdeCommands.NewProject, (_, _) => ShowNewProject(null));
        Bind(IdeCommands.NewFile, (_, _) => NewDocument());
        Bind(IdeCommands.OpenFile, (_, _) => BrowseFile());
        Bind(IdeCommands.OpenFolder, (_, _) => BrowseFolder());
        Bind(IdeCommands.Save, async (_, _) => { if (_activeDoc is not null) await SaveAsync(_activeDoc); }, HasDocument);
        Bind(IdeCommands.SaveAs, async (_, _) => { if (_activeDoc is not null) await SaveAsync(_activeDoc, saveAs: true); }, HasDocument);
        Bind(IdeCommands.SaveAll, async (_, _) => await SaveAllAsync(), (_, e) => e.CanExecute = _docs.Count > 0);
        Bind(IdeCommands.CloseDocument, (_, _) => CloseActiveDocument());
        Bind(IdeCommands.Exit, (_, _) => Close());
        Bind(IdeCommands.LocalHistory, (_, _) => { if (_activeDoc?.FilePath is { } p) ShowLocalHistory(p); },
            (_, e) => e.CanExecute = _activeDoc?.FilePath is not null);
        Bind(IdeCommands.Undo, (_, _) => EditorAction("undo"), HasDocument);
        Bind(IdeCommands.Redo, (_, _) => EditorAction("redo"), HasDocument);
        Bind(IdeCommands.Find, (_, _) => EditorAction("actions.find"), HasDocument);
        Bind(IdeCommands.Replace, (_, _) => EditorAction("editor.action.startFindReplaceAction"), HasDocument);
        Bind(IdeCommands.CommandPalette, (_, _) => EditorAction("editor.action.quickCommand"), HasDocument);
        Bind(IdeCommands.BuildRun, async (_, _) => await BuildAndRunAsync(), (_, e) => e.CanExecute = _buildCts is null);
        Bind(IdeCommands.Build, async (_, _) => await BuildAsync(), (_, e) => e.CanExecute = _buildCts is null);
        Bind(IdeCommands.Stop, (_, _) => StopAll(), (_, e) => e.CanExecute = _session?.IsRunning == true || _buildCts is not null);
        Bind(IdeCommands.Instructions, (_, _) => ShowInstructions(_projectToolchain));
        Bind(IdeCommands.QuickLaunch, (_, _) => { QuickLaunchBox.Focus(); QuickLaunchBox.SelectAll(); });
        Bind(IdeCommands.FindInFiles, async (_, _) => await ShowFindInFilesAsync());
        Bind(IdeCommands.WordWrap, (_, _) => { _settings.WordWrap = !_settings.WordWrap; ApplyEditorOptions(); });
        Bind(IdeCommands.ZoomIn, (_, _) => Zoom(+1));
        Bind(IdeCommands.ZoomOut, (_, _) => Zoom(-1));
        Bind(IdeCommands.ZoomReset, (_, _) => Zoom(0));
        Bind(IdeCommands.Terminal, (_, _) => ToggleTerminal());
        Bind(IdeCommands.Extensions, (_, _) => ShowExtensions());

        // Terminal: real shells in the folder of the open project, with every installed language on PATH.
        Terminal.WorkingDirectory = () => _projectRoot;
        Terminal.ToggleRequested += ToggleTerminal;
        // Ctrl+=, Ctrl+-, Ctrl+0 and Ctrl+wheel in the terminal zoom like the editor (the same font size).
        Terminal.CommandRequested += command => { if (command is "zoomIn") Zoom(+1); else if (command is "zoomOut") Zoom(-1); else if (command is "zoomReset") Zoom(0); };

        ConfigCombo.SelectedIndex = _settings.Configuration == "Debug" ? 0 : 1;
        ProfileCombo.SelectedIndex = _settings.Output switch { ".code18" => 1, ".code" => 2, _ => 0 };
        ApplyDockTheme(_settings.DockTheme);
        ApplyConsoleTheme(_settings.EditorTheme);
        Terminal.SetTheme(_settings.EditorTheme);
        ApplyHistorySettings();

        _outputTimer = new DispatcherTimer(TimeSpan.FromMilliseconds(30), DispatcherPriority.Background, (_, _) => FlushOutput(), Dispatcher);
        _outputTimer.Start();
        _autoSaveTimer = new DispatcherTimer(TimeSpan.FromSeconds(2), DispatcherPriority.Background, async (_, _) => await AutoSaveAsync(), Dispatcher);
        _autoSaveTimer.Start();
        UpdateViewMenu();

        Loc.LanguageChanged += RefreshTexts;
        SetupLauncher.SetupClosed += OnSetupClosed;
        RefreshTexts();

        SourceInitialized += (_, _) => ApplyGlass();
        StateChanged += (_, _) => OnStateChanged();
        Loaded += OnLoaded;
        Closing += OnClosing;
    }

    // ================================================================== window chrome / glass

    private void ApplyGlass()
    {
        bool applied = false;
        Background = Brushes.Transparent;
        if (GlassEffect.SupportsSystemBackdrop && GlassEffect.TransparencyEnabled())
        {
            if (HwndSource.FromHwnd(new WindowInteropHelper(this).Handle) is { CompositionTarget: { } target })
                target.BackgroundColor = Colors.Transparent;
            // Windows 11: native Acrylic through WPF UI.
            applied = WindowBackdrop.ApplyBackdrop(this, WindowBackdropType.Acrylic);
        }
        if (!applied) applied = GlassEffect.Apply(this, Color.FromArgb(0x70, 0x12, 0x33, 0x5A));
        if (!applied) Background = new SolidColorBrush(Color.FromRgb(0x17, 0x37, 0x5C));
    }

    private void OnStateChanged()
    {
        RootBorder.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
        MaxGlyph.Data = (Geometry)FindResource(WindowState == WindowState.Maximized ? "Glass.Glyph.Restore" : "Glass.Glyph.Maximize");
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(this);

    private void Maximize_Click(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Maximized) SystemCommands.RestoreWindow(this);
        else SystemCommands.MaximizeWindow(this);
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ShowStartPage();
        RefreshRecentMenu();
        LoadExtensions();
        RestoreSession();
        // Programs of the retired "dotcode package" command (first builds of 18.1.22) go from the account of every user.
        _ = Task.Run(() => { if (RetiredPackages.Present) RetiredPackages.Remove(); });
        _ = UpdateProjectStatusAsync();
    }

    private async void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_forceClose) { Shutdown(); return; }
        var dirty = _docs.Where(d => d.IsDirty).ToList();
        if (dirty.Count > 0)
        {
            var answer = GlassMessageBox.Show(this,
                Loc.T("ide.save.promptMany") + "\n\n" + string.Join("\n", dirty.Select(d => d.DisplayName)),
                Edition.Product, MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            if (answer == MessageBoxResult.Cancel) { e.Cancel = true; return; }
            if (answer == MessageBoxResult.Yes)
            {
                e.Cancel = true;
                if (await SaveAllAsync()) { _forceClose = true; Close(); }
                return;
            }
        }
        Shutdown();
    }

    private void Shutdown()
    {
        _buildCts?.Cancel();
        _session?.Dispose();
        Terminal.Shutdown();
        _instructions?.Detach();
        RememberSession();
        StopExtensions();
        Loc.LanguageChanged -= RefreshTexts;
        SetupLauncher.SetupClosed -= OnSetupClosed;
        _settings.Save();
    }

    // ================================================================== language

    /// <summary>Texts set from code (pane titles, status bar); XAML text follows the language through bindings.</summary>
    private void RefreshTexts()
    {
        IdeCommands.Relocalize();
        ExplorerPane.Title = Loc.T("ide.pane.explorer");
        InspectorPane.Title = Loc.T("ide.pane.inspector");
        OutputPane.Title = Loc.T("ide.pane.output");
        ErrorPane.Title = Loc.T("ide.pane.errors");
        FindPane.Title = Loc.T("ide.pane.find");
        TerminalPane.Title = Loc.T("ide.pane.terminal");
        if (_startPage is not null) _startPage.Title = Loc.T("ide.start.tab");
        if (_instructionsDoc is not null) _instructionsDoc.Title = Loc.T("ide.instr.tab");
        foreach (var doc in _docs) doc.UpdateTitle();
        if (_statusKey.Length > 0) StatusText.Text = Loc.T(_statusKey);
        UpdateConfigText();
        UpdateEntryText();
        if (IsLoaded) _ = UpdateProjectStatusAsync();
        // Extensions show their texts in the display language too: they start again in the new one.
        if (IsLoaded) LoadExtensions(restart: true);
    }

    private void DisplayLanguageMenu_SubmenuOpened(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource != DisplayLanguageMenu) return;
        DisplayLanguageMenu.Items.Clear();
        foreach (var language in Loc.Available().OrderBy(l => l.NativeName, StringComparer.CurrentCulture))
        {
            var item = new MenuItem
            {
                Header = language.NativeName,
                InputGestureText = language.EnglishName == language.NativeName ? "" : language.EnglishName,
                IsCheckable = true,
                IsChecked = language.Code == Loc.Language,
            };
            string code = language.Code;
            item.Click += (_, _) =>
            {
                Loc.SetLanguage(code);
                Loc.SavedLanguage = code;
            };
            DisplayLanguageMenu.Items.Add(item);
        }
        DisplayLanguageMenu.Items.Add(new Separator());
        var more = new MenuItem { Header = Loc.T("ide.menu.moreLanguages") };
        more.Click += (_, _) =>
        {
            if (!SetupLauncher.Open(languages: true)) ShowSetupMissing();
        };
        DisplayLanguageMenu.Items.Add(more);
    }

    // ================================================================== commands

    private void Bind(ICommand command, ExecutedRoutedEventHandler execute, CanExecuteRoutedEventHandler? canExecute = null) =>
        CommandBindings.Add(new CommandBinding(command, execute, canExecute ?? ((_, e) => e.CanExecute = true)));

    private void HasDocument(object sender, CanExecuteRoutedEventArgs e) => e.CanExecute = _activeDoc is not null;

    private void EditorAction(string id) => _ = _activeDoc?.View.ActionAsync(id);

    private void EditorAction_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string id }) EditorAction(id);
    }

    private void OnEditorCommand(string name)
    {
        if (name.StartsWith("ext:", StringComparison.Ordinal)) { RunExtensionShortcut(name); return; }
        ICommand? cmd = name switch
        {
            "run" => IdeCommands.BuildRun,
            "build" => IdeCommands.Build,
            "stop" => IdeCommands.Stop,
            "save" => IdeCommands.Save,
            "saveAll" => IdeCommands.SaveAll,
            "new" => IdeCommands.NewFile,
            "newProject" => IdeCommands.NewProject,
            "open" => IdeCommands.OpenFile,
            "openFolder" => IdeCommands.OpenFolder,
            "close" => IdeCommands.CloseDocument,
            "quickLaunch" => IdeCommands.QuickLaunch,
            "instructions" => IdeCommands.Instructions,
            "findInFiles" => IdeCommands.FindInFiles,
            "wordWrap" => IdeCommands.WordWrap,
            "zoomIn" => IdeCommands.ZoomIn,
            "zoomOut" => IdeCommands.ZoomOut,
            "zoomReset" => IdeCommands.ZoomReset,
            "extensions" => IdeCommands.Extensions,
            _ => null,
        };
        if (cmd is RoutedCommand routed && routed.CanExecute(null, this)) routed.Execute(null, this);
    }

    private static string HeaderText(MenuItem m) =>
        (m.Header as string ?? (m.Command as RoutedUICommand)?.Text ?? "").Replace("_", "");

    // ================================================================== documents

    public EditorDocument NewDocument(string? path = null, string text = "")
    {
        var view = new EditorView();
        var layout = new LayoutDocument
        {
            Content = view,
            IconSource = FileNode.IconFor(path ?? "untitled.txt", false),
            ContentId = path ?? Guid.NewGuid().ToString("N"),
        };
        var doc = new EditorDocument(view, layout) { FilePath = path };
        doc.UpdateTitle();
        view.DirtyChanged += dirty => { doc.IsDirty = dirty; doc.UpdateTitle(); };
        view.CaretMoved += (line, col) => { if (_activeDoc == doc) CaretText.Text = Loc.T("ide.status.caret", line, col); };
        view.CommandRequested += OnEditorCommand;
        view.EditorFocused += () => _activeDoc = doc;
        view.TextChanged += () => { if (_activeDoc == doc) SendToExtensions("editor.changed", null, "editor"); };
        view.ExtensionError += message => AppendOutput($"[{Loc.T("ide.extensions.title")}] {message}\n");
        view.ContextMenuRequested += () =>
        {
            _activeDoc = doc;
            ShowEditorMenu(view);
        };
        _docs.Add(doc);
        DocumentHost().Children.Add(layout);
        layout.IsActive = true;
        _activeDoc = doc;
        UpdateStartPageClose();
        _ = view.SetThemeAsync(_settings.EditorTheme);
        _ = view.SetOptionsAsync(WrapFor(path), _settings.Minimap, _settings.FontSize);
        _ = view.SetTextAsync(text, LanguageFor(path));
        return doc;
    }

    /// <summary>.txt18 text documents always wrap long lines; code follows the Word Wrap setting.</summary>
    private bool WrapFor(string? path) => _settings.WordWrap || IsText18(path);

    private static bool IsText18(string? path) => string.Equals(Path.GetExtension(path), ".txt18", StringComparison.OrdinalIgnoreCase);

    /// <summary>Monaco language id for a file.</summary>
    private static string LanguageFor(string? path) => Path.GetExtension(path ?? "").ToLowerInvariant() switch
    {
        ".py" or ".pyw" => "python",
        ".cs" or ".csx" => "csharp",
        ".fs" or ".fsx" or ".fsi" => "fsharp",
        ".vb" => "vb",
        ".c" or ".h" => "c",
        ".cpp" or ".cc" or ".cxx" or ".hpp" or ".hh" or ".hxx" or ".ixx" => "cpp",
        ".rs" => "rust",
        ".go" => "go",
        ".js" or ".mjs" or ".cjs" or ".jsx" => "javascript",
        ".ts" or ".mts" or ".cts" or ".tsx" => "typescript",
        ".java" => "java",
        ".kt" or ".kts" => "kotlin",
        ".php" => "php",
        ".rb" => "ruby",
        ".dart" => "dart",
        ".swift" => "swift",
        ".json" or ".jsonc" => "json",
        ".md" => "markdown",
        ".xml" or ".xaml" or ".csproj" or ".fsproj" or ".vbproj" or ".props" or ".targets" or ".resx" or ".config" => "xml",
        ".html" or ".htm" => "html",
        ".css" => "css",
        ".scss" => "scss",
        ".ini" or ".cfg" or ".toml" or ".editorconfig" => "ini",
        ".yml" or ".yaml" => "yaml",
        ".ps1" or ".psm1" => "powershell",
        ".bat" or ".cmd" => "bat",
        ".sh" => "shell",
        ".sql" => "sql",
        ".txt18" or ".txt" => "plaintext",
        // Every other developer file type .code 18 knows (GitHub Linguist list): its editor language, else plain text.
        _ => ExtensionLanguageFor(path) ?? DevFileTypes.EditorFor(path ?? "") ?? "plaintext",
    };

    public void OpenFile(string path)
    {
        path = Path.GetFullPath(path);
        // A file with this extension that is not a .code 18 program opens like every other file.
        if ((path.EndsWith(".code", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".code18", StringComparison.OrdinalIgnoreCase))
            && ContainerReader.IsContainer(path))
        {
            OpenContainer(path);
            return;
        }
        var existing = _docs.FirstOrDefault(d => string.Equals(d.FilePath, path, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            existing.Layout.IsActive = true;
            _activeDoc = existing;
            return;
        }
        TextFile file;
        try { file = TextFile.Read(path); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            GlassMessageBox.Show(this, ex.Message, Edition.Product, MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }
        var doc = NewDocument(path, file.Text);
        (doc.Encoding, doc.CrLf, doc.ReadOnly) = (file.Encoding, file.CrLf, file.ReadOnly);
        if (file.ReadOnly)
        {
            string why = Loc.T(file.Binary ? "ide.open.binary" : "ide.open.large", Path.GetFileName(path));
            _ = doc.View.SetReadOnlyAsync(why);
            SetStatus(why, StatusKind.Ready);
        }
        // Local History: the state the file was in when it was opened (kept only when it differs from the newest version).
        _ = LocalHistory.RecordFromDiskAsync(path, HistoryEntry.External);
        _settings.Remember(_settings.RecentFiles, path);
        if (_projectRoot is null) _ = UpdateProjectStatusAsync();
    }

    /// <summary>
    /// Opens a .code / .code18 file: its stored source becomes a project folder (in the projects location) that can be
    /// edited and built again; the Inspector shows the container itself. Opening the same file again reuses the folder.
    /// </summary>
    public void OpenContainer(string path)
    {
        ShowInspector(path, activate: false);
        // Built by .code 18 into <project>\bin\<configuration>: the project itself is right there.
        if (ProjectOfBuildOutput(path) is { } project)
        {
            _settings.Remember(_settings.RecentFiles, path);
            OpenProject(project);
            SetStatus(Loc.T("ide.container.project", Path.GetFileName(path), project), StatusKind.Ready);
            return;
        }
        string target;
        int count;
        string? entry;
        bool stored;
        try
        {
            using var reader = ContainerReader.Open(path);
            stored = SourceBundle.Has(reader);
            var manifest = reader.Manifest;
            string origin = path + "|" + reader.Header.BuildUnixMs;
            string name = string.Concat(Path.GetFileNameWithoutExtension(path)
                .Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
            string location = _settings.ProjectLocation is { Length: > 0 } loc ? loc : NewProjectDialog.DefaultLocation;
            target = Path.Combine(location, name);
            for (int i = 2; Directory.Exists(target) && !IsOrigin(target, origin); i++) target = Path.Combine(location, $"{name} ({i})");
            if (Directory.Exists(target))
            {
                // Opened before: keep the changes made since then.
                count = Directory.EnumerateFiles(target, "*", SearchOption.AllDirectories).Count() - 1;
            }
            else
            {
                // Older containers have no stored source: recover what the program carries (Python modules, scripts).
                count = stored ? SourceBundle.Extract(reader, target) : SourceBundle.Recover(reader, target);
                if (count == 0)
                {
                    if (Directory.Exists(target)) Directory.Delete(target, recursive: true);
                    InspectorPane.IsActive = true;
                    GlassMessageBox.Show(this, Loc.T("ide.container.noSource", Path.GetFileName(path)), Edition.Product, MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                File.WriteAllText(Path.Combine(target, OriginFile), origin);
                File.SetAttributes(Path.Combine(target, OriginFile), FileAttributes.Hidden);
            }
            entry = EntryFile(target, manifest);
        }
        catch (Exception ex) when (ex is ContainerFormatException or IOException or UnauthorizedAccessException)
        {
            GlassMessageBox.Show(this, ex.Message, Edition.Product, MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }
        _settings.Remember(_settings.RecentFiles, path);
        OpenFolder(target);
        if (entry is not null) OpenFile(entry);
        SetStatus(Loc.T(stored ? "ide.container.opened" : "ide.container.recovered", Path.GetFileName(path), count, target), StatusKind.Ready);
    }

    private static string? ProjectOfBuildOutput(string container)
    {
        for (var dir = new DirectoryInfo(Path.GetDirectoryName(container)!); dir?.Parent is { } parent; dir = parent)
        {
            if (!dir.Name.Equals("bin", StringComparison.OrdinalIgnoreCase)) continue;
            try
            {
                return parent.EnumerateFiles().Any(f => !f.Name.StartsWith('.')) ? parent.FullName : null;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
        }
        return null;
    }

    /// <summary>Hidden file in a project unpacked from a container: which container (and build) it came from.</summary>
    private const string OriginFile = ".code18origin";

    private void OpenContainer_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = Loc.T("ide.filter.containers") + "|*.code;*.code18", InitialDirectory = _projectRoot ?? "" };
        if (dlg.ShowDialog(this) == true) OpenContainer(dlg.FileName);
    }

    private static bool IsOrigin(string folder, string origin)
    {
        try { return File.ReadAllText(Path.Combine(folder, OriginFile)) == origin; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    /// <summary>The file to show first in an unpacked project: the Python entry module or the usual main file.</summary>
    private static string? EntryFile(string root, ContainerManifest manifest)
    {
        if (manifest.IsPython && manifest.Entry is { Length: > 0 } module)
        {
            string py = Path.Combine(root, module.Replace('.', '\\') + ".py");
            if (File.Exists(py)) return py;
        }
        string[] usual =
        [
            "main.py", "__main__.py", "app.py", "Program.cs", "Program.fs", "Program.vb", @"src\main.rs", "main.go", @"src\main.zig",
            "main.c", "main.cpp", @"src\main.c", @"src\main.cpp", "index.js", "main.js", "index.ts", "main.ts", @"src\index.ts",
            @"src\main\java\Main.java", "Main.java", @"src\main\kotlin\Main.kt", "Main.kt", @"bin\main.dart", @"lib\main.dart",
            "index.php", "main.php", "main.rb", "main.swift",
        ];
        foreach (string rel in usual)
            if (File.Exists(Path.Combine(root, rel))) return Path.Combine(root, rel);
        return Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories).FirstOrDefault(f => Logos.KeyForFile(f) is not null && !f.EndsWith("proj", StringComparison.OrdinalIgnoreCase));
    }

    private static string SourceFilter =>
        // All files first: the dialog starts with it, and every file opens.
        Loc.T("ide.filter.all") + "|*.*|" +
        Loc.T("ide.filter.source") + "|*.cs;*.fs;*.vb;*.c;*.cpp;*.h;*.hpp;*.rs;*.go;*.zig;*.js;*.mjs;*.ts;*.py;*.java;*.kt;*.php;*.rb;*.dart;*.swift;*.xaml;*.html;*.css|" +
        Loc.T("ide.filter.txt18") + "|*.txt18|" +
        Loc.T("ide.filter.containers") + "|*.code;*.code18";

    public void BrowseFile()
    {
        var dlg = new OpenFileDialog { Filter = SourceFilter, InitialDirectory = _projectRoot ?? "" };
        if (dlg.ShowDialog(this) == true) OpenFile(dlg.FileName);
    }

    public void BrowseFolder()
    {
        var dlg = new OpenFolderDialog { Title = Loc.T("ide.cmd.openFolder"), InitialDirectory = _projectRoot ?? "" };
        if (dlg.ShowDialog(this) == true) OpenFolder(dlg.FolderName);
    }

    public void OpenFolder(string path)
    {
        if (!Directory.Exists(path)) return;
        _projectRoot = Path.GetFullPath(path);
        _entryOverride = null;
        var root = new FileNode(_projectRoot, true, isRoot: true);
        ProjectTree.ItemsSource = new[] { root };
        root.IsExpanded = true;
        _settings.Remember(_settings.RecentFolders, _projectRoot);
        RefreshRecentMenu();
        TitleText.Text = $"{Path.GetFileName(_projectRoot)} - {Edition.Product}";
        ExplorerPane.Show();
        ExplorerPane.IsSelected = true;
        _ = UpdateProjectStatusAsync();
        OnProjectOpened();
    }

    /// <summary>Recent projects on the start page: opens the folder and its main file in a tab next to the start page.</summary>
    public void OpenProject(string folder)
    {
        if (!Directory.Exists(folder)) return;
        OpenFolder(folder);
        string? main;
        try { main = EntryFile(folder, new ContainerManifest()); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { main = null; }
        if (main is not null) OpenFile(main);
    }

    public void ShowNewProject(string? templateId)
    {
        var dialog = new NewProjectDialog(_settings, templateId) { Owner = this };
        bool created = dialog.ShowDialog() == true;
        if (created && dialog.ProjectFolder is { } folder)
        {
            OpenFolder(folder);
            if (dialog.FileToOpen is { } file && File.Exists(file)) OpenFile(file);
            SetStatus(Loc.T("ide.status.projectCreated", Path.GetFileName(folder)), StatusKind.Ready);
        }
        else if (dialog.InstallRequested is { } id) OpenLanguagesAndTools([id]);
    }

    private async Task<bool> SaveAsync(EditorDocument doc, bool saveAs = false)
    {
        string? path = doc.FilePath;
        if (doc.ReadOnly && !saveAs) return true;   // nothing to save: its text is only a view of the file
        if (path is null || saveAs)
        {
            var dlg = new SaveFileDialog
            {
                Filter = Loc.T("ide.filter.all") + "|*.*|" + Loc.T("ide.filter.source") + "|*.cs;*.cpp;*.c;*.rs;*.go;*.js;*.ts;*.py;*.java;*.kt;*.php;*.rb;*.dart;*.swift|" +
                         Loc.T("ide.filter.txt18") + "|*.txt18",
                FileName = doc.DisplayName,
                InitialDirectory = _projectRoot ?? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            };
            if (dlg.ShowDialog(this) != true) return false;
            path = dlg.FileName;
        }
        if (doc.ReadOnly)
        {
            // Save As of a file that is only shown: a copy of the file itself.
            try
            {
                if (!string.Equals(Path.GetFullPath(path), doc.FilePath, StringComparison.OrdinalIgnoreCase)) File.Copy(doc.FilePath!, path, overwrite: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                GlassMessageBox.Show(this, ex.Message, Edition.Product, MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
            SetStatus(Loc.T("ide.status.saved", Path.GetFileName(path)), StatusKind.Ready);
            return true;
        }
        try
        {
            string text = await doc.View.GetTextAsync();
            if (!_autoSaving) text = await FormatOnSaveAsync(doc, path, text);
            byte[] bytes = TextFile.Encode(text, doc.Encoding, doc.CrLf);
            // Local History: what was on disk (when it changed outside .code 18) and what is saved now.
            // Saved under a new name: the new file starts with the history of the one it came from.
            if (doc.FilePath is { } from && !File.Exists(path)) await LocalHistory.CopyHistoryAsync(from, path);
            await LocalHistory.RecordFromDiskAsync(path, HistoryEntry.External);
            await File.WriteAllBytesAsync(path, bytes);
            // Auto Save writes every few seconds: its versions are merged into one per few minutes.
            TimeSpan merge = _autoSaving ? TimeSpan.FromMinutes(3) : TimeSpan.Zero;
            _ = LocalHistory.RecordAsync(path, bytes, HistoryEntry.Saved, merge);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            GlassMessageBox.Show(this, ex.Message, Edition.Product, MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }
        bool renamed = doc.FilePath != path;
        doc.FilePath = path;
        doc.Layout.ContentId = path;
        doc.IsDirty = false;
        doc.UpdateTitle();
        await doc.View.MarkSavedAsync();
        if (renamed)
        {
            doc.Layout.IconSource = FileNode.IconFor(path, false);
            _ = doc.View.SetLanguageAsync(LanguageFor(path));
            _ = doc.View.SetOptionsAsync(WrapFor(path), _settings.Minimap, _settings.FontSize);
        }
        SetStatus(Loc.T("ide.status.saved", Path.GetFileName(path)), StatusKind.Ready);
        SendToExtensions("editor.saved", new { path }, "editor");
        return true;
    }

    private async Task<bool> SaveAllAsync()
    {
        foreach (var doc in _docs.Where(d => d.IsDirty).ToList())
            if (!await SaveAsync(doc)) return false;
        return true;
    }

    private void CloseActiveDocument()
    {
        if (Dock.ActiveContent is EditorView view)
            (_docs.FirstOrDefault(d => d.View == view)?.Layout ?? DiffTabOf(view))?.Close();
        else if (Dock.ActiveContent is InstructionsView) _instructionsDoc?.Close();
        else if (_activeDoc is not null) _activeDoc.Layout.Close();
        else if (_startPage is { CanClose: true }) _startPage.Close();
    }

    private readonly HashSet<LayoutDocument> _closingConfirmed = [];

    private async void Dock_DocumentClosing(object? sender, DocumentClosingEventArgs e)
    {
        var doc = _docs.FirstOrDefault(d => d.Layout == e.Document);
        if (doc is null || !doc.IsDirty || _closingConfirmed.Remove(e.Document)) return;
        var answer = GlassMessageBox.Show(this, Loc.T("ide.save.promptOne", doc.DisplayName), Edition.Product,
            MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
        if (answer == MessageBoxResult.No) return;
        e.Cancel = true;
        if (answer == MessageBoxResult.Yes && await SaveAsync(doc))
        {
            _closingConfirmed.Add(doc.Layout);
            doc.Layout.Close();
        }
    }

    private void Dock_DocumentClosed(object? sender, DocumentClosedEventArgs e)
    {
        if (e.Document == _startPage) { _startPage = null; return; }
        if (e.Document == _instructionsDoc)
        {
            _instructions?.Detach();
            _instructions = null;
            _instructionsDoc = null;
        }
        else if (_docs.FirstOrDefault(d => d.Layout == e.Document) is { } doc)
        {
            _docs.Remove(doc);
            doc.View.DisposeWebView();
            if (_activeDoc == doc) _activeDoc = _docs.LastOrDefault();
        }
        else CloseDiffTab(e.Document);
        // The last tab closed: the start page comes back (and cannot be closed while it is alone).
        if (!Dock.Layout.Descendents().OfType<LayoutDocument>().Any()) ShowStartPage();
        UpdateStartPageClose();
    }

    private void Dock_ActiveContentChanged(object? sender, EventArgs e)
    {
        if (Dock.ActiveContent is EditorView view && _docs.FirstOrDefault(d => d.View == view) is { } doc)
        {
            bool changed = _activeDoc != doc;
            _activeDoc = doc;
            if (changed && _projectRoot is null) _ = UpdateProjectStatusAsync();
            CommandManager.InvalidateRequerySuggested();
        }
    }

    // ================================================================== start page / instructions / panes / themes

    private void ShowStartPage()
    {
        if (_startPage is null)
        {
            _startPage = new LayoutDocument
            {
                Title = Loc.T("ide.start.tab"),
                ContentId = "start",
                IconSource = (ImageSource)FindResource("Icon.Logo"),
                Content = new StartPage(this, _settings.RecentFolders),
            };
            DocumentHost().Children.Insert(0, _startPage);
        }
        _startPage.IsActive = true;
        UpdateStartPageClose();
    }

    /// <summary>The start page can be closed only while another tab is open (its close button is hidden otherwise).</summary>
    private void UpdateStartPageClose()
    {
        if (_startPage is null) return;
        _startPage.CanClose = Dock.Layout.Descendents().OfType<LayoutDocument>().Any(d => d != _startPage);
    }

    private void ShowStartPage_Click(object sender, RoutedEventArgs e) => ShowStartPage();

    /// <summary>Opens the Instructions tab, on the page of <paramref name="toolchainId"/> when given.</summary>
    public void ShowInstructions(string? toolchainId)
    {
        if (_instructionsDoc is null)
        {
            _instructions = new InstructionsView(this);
            _instructionsDoc = new LayoutDocument
            {
                Title = Loc.T("ide.instr.tab"),
                ContentId = "instructions",
                IconSource = (ImageSource)FindResource("Icon.Help"),
                Content = _instructions,
            };
            DocumentHost().Children.Add(_instructionsDoc);
            UpdateStartPageClose();
        }
        _instructionsDoc.IsActive = true;
        _instructions!.Show(toolchainId ?? InstructionsView.OverviewId);
    }

    private void ShowPane_Click(object sender, RoutedEventArgs e)
    {
        LayoutAnchorable? pane = (sender as FrameworkElement)?.Tag switch
        {
            "explorer" => ExplorerPane,
            "inspector" => InspectorPane,
            "output" => OutputPane,
            "errors" => ErrorPane,
            "find" => FindPane,
            "terminal" => TerminalPane,
            _ => null,
        };
        if (pane is null) return;
        RestorePane(pane);
    }

    private void DockTheme_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { Tag: string name }) ApplyDockTheme(name);
    }

    public string DockThemeName => _settings.DockTheme;
    public string EditorThemeName => _settings.EditorTheme;

    public void ApplyDockTheme(string name)
    {
        // Window themes: Aero (light Liquid Glass) and Aero Dark. Older names (VS2013 themes) fall back to Aero.
        if (name != "Aero Dark") name = "Aero";
        bool dark = name == "Aero Dark";
        Dock.Theme = dark ? new Themes.AeroDarkTheme() : new AeroTheme();
        ApplyAeroDarkTabs(dark);
        // File logos: light versions of the black ones on the dark theme, in the tree, the tabs and the document list.
        if (FileIcons.Dark != dark)
        {
            FileIcons.Dark = dark;
            if (ProjectTree.ItemsSource is IEnumerable<FileNode> roots) foreach (var root in roots) root.RefreshIcons();
            foreach (var doc in _docs) if (doc.FilePath is { } file) doc.Layout.IconSource = FileNode.IconFor(file, false);
            if (_startPage?.Content is StartPage start) start.RefreshLogos();
            _instructions?.RefreshTheme();
        }
        Resources.MergedDictionaries[0] = new ResourceDictionary
        {
            Source = new Uri($"/Code18LTS.IDE;component/Themes/{(dark ? "IdeDark" : "IdeLight")}.xaml", UriKind.Relative),
        };
        _settings.DockTheme = name;
        foreach (MenuItem item in DockThemeMenu.Items) item.IsChecked = (string)item.Tag == name;
        UpdateEditorThemeMenu();
        ThemeChangedForExtensions();
        _settings.Save();
    }

    /// <summary>
    /// Aero Dark keeps the docking layout of the VS2013 dark theme but takes two things from Aero: the curved document
    /// tabs (in deep-blue glass) and the icons on the panel tabs. Aero gets the values of its own theme back.
    /// </summary>
    private void ApplyAeroDarkTabs(bool dark)
    {
        Dock.ClearValue(DockingManager.DocumentPaneControlStyleProperty);
        Dock.ClearValue(DockingManager.AnchorableHeaderTemplateProperty);
        if (!dark) return;
        var themeStyle = Dock.TryFindResource(typeof(DockingManager)) as Style;
        var paneStyle = themeStyle?.Setters.OfType<Setter>()
            .FirstOrDefault(s => s.Property == DockingManager.DocumentPaneControlStyleProperty)?.Value as Style;
        if (Dock.TryFindResource("AeroDark.DocumentTab") is Style tabStyle && paneStyle is not null)
        {
            var style = new Style(typeof(AvalonDock.Controls.LayoutDocumentPaneControl), paneStyle);
            style.Setters.Add(new Setter(ItemsControl.ItemContainerStyleProperty, tabStyle));
            if (Dock.TryFindResource("AeroDark.DocumentPaneTemplate") is ControlTemplate frame)
                style.Setters.Add(new Setter(Control.TemplateProperty, frame));
            Dock.DocumentPaneControlStyle = style;
        }
        if (Dock.TryFindResource("AeroDark.AnchorableHeader") is DataTemplate header) Dock.AnchorableHeaderTemplate = header;
    }

    private void EditorTheme_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { Tag: string theme }) SetEditorTheme(theme);
    }

    public void SetEditorTheme(string theme)
    {
        // "ext:<extension>/<theme>": a colour theme of an extension, based on the light or the dark one.
        theme = UseExtensionTheme(theme);
        _settings.EditorTheme = theme;
        UpdateEditorThemeMenu();
        foreach (var doc in _docs) _ = doc.View.SetThemeAsync(theme);
        ThemeChangedForExtensions();
        ApplyConsoleTheme(theme);
        Terminal.SetTheme(theme);
        _settings.Save();
    }

    /// <summary>
    /// Output, stdin and the section preview of the Container Inspector follow the editor theme: white with dark text
    /// for the light editor, the dark console colours for the dark one.
    /// </summary>
    private void ApplyConsoleTheme(string theme)
    {
        bool dark = theme == "dark";
        static System.Windows.Media.SolidColorBrush B(uint argb)
        {
            var brush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(
                (byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb));
            brush.Freeze();
            return brush;
        }
        Resources["Console.Background"] = B(dark ? 0xFF1E1E1E : 0xFFFFFFFF);
        Resources["Console.Text"] = B(dark ? 0xFFDCDCDC : 0xFF1E1E1E);
        Resources["Console.Selection"] = B(dark ? 0xFF264F78 : 0xFFADD6FF);
        Resources["Console.Input"] = B(dark ? 0xFF252526 : 0xFFF3F6FA);
        Resources["Console.Border"] = B(dark ? 0xFF3F3F46 : 0xFFD5DFEA);
        Resources["Console.Prompt"] = B(dark ? 0xFF7CF08A : 0xFF1C6FB5);
    }

    private void RefreshRecentMenu()
    {
        RecentMenu.Items.Clear();
        foreach (string folder in _settings.RecentFolders.Where(Directory.Exists))
        {
            var item = new MenuItem { Header = folder.Replace("_", "__") };
            item.Click += (_, _) => OpenFolder(folder);
            RecentMenu.Items.Add(item);
        }
        RecentMenu.IsEnabled = RecentMenu.Items.Count > 0;
    }

    // ================================================================== project explorer

    private void ProjectTree_MouseDoubleClick(object sender, MouseButtonEventArgs e) => OpenSelectedNode();

    private void ProjectTree_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) OpenSelectedNode();
    }

    private void OpenSelectedNode()
    {
        if (ProjectTree.SelectedItem is FileNode { IsDirectory: false } node) OpenFile(node.Path);
    }

    private void RefreshTree_Click(object sender, RoutedEventArgs e)
    {
        if (_projectRoot is not null) OpenFolder(_projectRoot);
    }

    private void SetEntry_Click(object sender, RoutedEventArgs e)
    {
        if (ProjectTree.SelectedItem is not FileNode { IsDirectory: false } node) return;
        _entryOverride = string.Equals(_entryOverride, node.Path, StringComparison.OrdinalIgnoreCase) ? null : node.Path;
        UpdateEntryText();
        _ = UpdateProjectStatusAsync();
    }

    private void UpdateEntryText()
    {
        if (EntryText is null) return;
        if (_entryOverride is not null)
        {
            EntryText.Text = Loc.T("ide.explorer.startup", Path.GetFileName(_entryOverride));
            EntryText.ToolTip = _entryOverride;
        }
        else
        {
            EntryText.Text = _projectLanguage is null ? "" : Loc.T("ide.explorer.project", _projectLanguage);
            EntryText.ToolTip = _projectRoot;
        }
    }

    // ================================================================== toolchain status

    /// <summary>
    /// What a build starts from: the startup file chosen in the explorer, the open folder when it holds a project
    /// .code 18 recognises, otherwise the active file.
    /// </summary>
    private static string? ResolveBuildTarget(string? entryOverride, string? activeFile, string? projectRoot)
    {
        if (entryOverride is not null && File.Exists(entryOverride)) return entryOverride;
        if (projectRoot is not null && ProjectCompiler.DetectBuilder(projectRoot) is not null) return projectRoot;
        if (activeFile is not null && File.Exists(activeFile)) return activeFile;
        return projectRoot;
    }

    private int _statusVersion;

    /// <summary>Detects the project language and its toolchain for the status bar (in the background).</summary>
    private async Task UpdateProjectStatusAsync()
    {
        int version = ++_statusVersion;
        string? entry = _entryOverride, active = _activeDoc?.FilePath, root = _projectRoot;
        var (language, toolchains, tool) = await Task.Run<(string? Language, string[] Ids, InstalledToolchain? Tool)>(() =>
        {
            string? target = ResolveBuildTarget(entry, active, root);
            if (target is null) return (null, [], null);
            string? builder = ProjectCompiler.DetectBuilder(target);
            if (builder is null) return (null, [], null);
            string[] ids = ProjectCompiler.ToolchainsFor(builder, ProjectCompiler.FindProjectRoot(target));
            return (ProjectCompiler.DescribeProject(target), ids, ToolchainLocator.FindAny(ids));
        });
        if (version != _statusVersion) return;
        _projectLanguage = language;
        _projectToolchain = tool?.Id ?? toolchains.FirstOrDefault();
        if (language is null || toolchains.Length == 0)
        {
            ToolchainText.Text = "";
            ToolchainText.ToolTip = null;
        }
        else if (tool is not null)
        {
            ToolchainText.Text = Loc.T("ide.status.toolchain", language, ToolchainCatalog.Get(tool.Id)?.Name ?? tool.Id, tool.Version);
            ToolchainText.ToolTip = Loc.T("ide.status.toolchainTip", tool.Home);
        }
        else
        {
            ToolchainText.Text = Loc.T("ide.status.toolchainMissing", language, ToolchainCatalog.Get(toolchains[0])?.Name ?? toolchains[0]);
            ToolchainText.ToolTip = Loc.T("ide.status.toolchainMissingTip");
        }
        UpdateEntryText();
    }

    private void ToolchainText_Click(object sender, MouseButtonEventArgs e) => ShowInstructions(_projectToolchain);

    /// <summary>Opens .code 18 Setup on the Languages and tools page, with <paramref name="select"/> preselected.</summary>
    public void OpenLanguagesAndTools(IEnumerable<string>? select)
    {
        if (SetupLauncher.Open(select)) SetStatus(Loc.T("ide.status.setupOpened"), StatusKind.Ready);
        else ShowSetupMissing();
    }

    private void CheckUpdates_Click(object sender, RoutedEventArgs e)
    {
        if (!SetupLauncher.Open(update: true)) ShowSetupMissing();
    }

    private void ShowSetupMissing() =>
        GlassMessageBox.Show(this, Loc.T("ide.setup.missing"), Edition.Product, MessageBoxButton.OK, MessageBoxImage.Information);

    private void LanguagesAndTools_Click(object sender, RoutedEventArgs e) => OpenLanguagesAndTools(null);

    private async void RefreshToolchains_Click(object sender, RoutedEventArgs e)
    {
        await Task.Run(() =>
        {
            ToolchainLocator.Refresh();
            PythonLocator.Find(refresh: true);
        });
        await UpdateProjectStatusAsync();
        _instructions?.Reload();
        SetStatus(Loc.T("ide.status.toolsRefreshed"), StatusKind.Ready);
    }

    private void OnSetupClosed()
    {
        PythonLocator.Find(refresh: true);
        _ = UpdateProjectStatusAsync();
        SetStatus(Loc.T("ide.status.toolsRefreshed"), StatusKind.Ready);
    }

    /// <summary>Asks whether to install a missing toolchain and opens Setup with it selected.</summary>
    private void OfferInstall(string toolchainId)
    {
        string name = ToolchainCatalog.Get(toolchainId)?.Name ?? toolchainId;
        var answer = GlassMessageBox.Show(this, Loc.T("ide.install.prompt", name), Edition.Product, MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer == MessageBoxResult.Yes) OpenLanguagesAndTools([toolchainId]);
    }

    // ================================================================== build & run

    private string Configuration => ConfigCombo.SelectedIndex == 0 ? "Debug" : "Release";
    /// <summary>Container packed on top of the build, or null for a native build (program files only).</summary>
    private ContainerProfile? Profile => ProfileCombo.SelectedIndex switch { 1 => ContainerProfile.Code18, 2 => ContainerProfile.Code, _ => null };
    private string OutputLabel => Profile is { } p ? ContainerSpec.ExtensionFor(p) : Loc.T("ide.profile.native");

    /// <summary>The last native build: where its files are and how to start it (null after a container build).</summary>
    private (string Directory, ContainerManifest Manifest)? _lastNative;

    private void Config_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsInitialized || ConfigCombo is null || ProfileCombo is null) return;
        _settings.Configuration = Configuration;
        _settings.Output = Profile is { } p ? ContainerSpec.ExtensionFor(p) : "native";
        _settings.Save();
        UpdateConfigText();
    }

    private void UpdateConfigText()
    {
        if (ConfigText is not null && ConfigCombo is not null && ProfileCombo is not null)
            ConfigText.Text = $"{Configuration} | {OutputLabel}";
    }

    private void StopAll()
    {
        _buildCts?.Cancel();
        _session?.Stop();
    }

    /// <summary>F6: build the project with its language toolchain and pack the .code / .code18 container.</summary>
    private async Task<string?> BuildAsync()
    {
        if (_buildCts is not null) return null;
        if (_activeDoc is { FilePath: null, IsDirty: true } untitled && _projectRoot is null)
        {
            if (!await SaveAsync(untitled)) return null;
        }
        if (!await SaveAllAsync()) return null;

        string? entry = _entryOverride, active = _activeDoc?.FilePath, root = _projectRoot;
        string? target = await Task.Run(() => ResolveBuildTarget(entry, active, root));
        if (target is null)
        {
            SetStatus(Loc.T("ide.build.noTarget"), StatusKind.Error);
            return null;
        }

        var profile = Profile;
        string config = Configuration;
        bool debug = config == "Debug";
        string projectRoot = await Task.Run(() => ProjectCompiler.FindProjectRoot(target));
        var options = new BuildOptions
        {
            Profile = profile ?? ContainerProfile.Code18,
            Pack = profile is not null,
            Debug = debug,
            IncludeSource = _settings.IncludeSource,
            OutputDirectory = Path.Combine(projectRoot, "bin", config),
            Python = new CompileOptions { KeepLineNumbers = debug },
        };

        ErrorList.ItemsSource = null;
        ClearOutput();
        string targetName = Path.GetFileName(target.TrimEnd('\\'));
        AppendOutput($"------ {Loc.T("ide.build.started", targetName, config, OutputLabel)} ------\n");
        SetStatus(Loc.T("ide.status.building"), StatusKind.Building);
        OutputPane.Show();

        var cts = new CancellationTokenSource();
        _buildCts = cts;
        CommandManager.InvalidateRequerySuggested();
        CompileResult result;
        try
        {
            result = await ProjectCompiler.BuildAsync(target, options, line => AppendOutput(line + "\n"), cts.Token);
        }
        finally
        {
            _buildCts = null;
            cts.Dispose();
            CommandManager.InvalidateRequerySuggested();
        }

        string source = result.Language ?? result.Builder ?? "";
        var errors = result.Diagnostics.Select(d => new ErrorItem
        {
            Severity = d.Severity switch
            {
                DiagnosticSeverity.Error => ErrorSeverity.Error,
                DiagnosticSeverity.Warning => ErrorSeverity.Warning,
                _ => ErrorSeverity.Message,
            },
            Description = d.Message,
            File = d.File,
            Line = d.Line,
            Column = d.Column,
            Code = d.Code,
            Source = source,
        }).ToList();
        ErrorList.ItemsSource = errors;
        // Tool output is already in the log; messages from .code 18 itself are not.
        foreach (var d in result.Diagnostics.Where(d => result.Builder == "python" || d.File is null)) AppendOutput(d + "\n");

        if (result.Cancelled)
        {
            AppendOutput($"========== {Loc.T("ide.build.cancelled")} ==========\n");
            SetStatus(Loc.T("ide.build.cancelled"), StatusKind.Ready);
            return null;
        }
        if (!result.Success)
        {
            int count = errors.Count(e => e.Severity == ErrorSeverity.Error);
            AppendOutput($"========== {Loc.T("ide.build.failed")} ==========\n");
            SetStatus(Loc.Plural("ide.status.buildFailed", count), StatusKind.Error);
            ErrorPane.Show();
            ErrorPane.IsActive = true;
            if (result.MissingToolchain is { } missing) OfferInstall(missing);
            return null;
        }

        string output = result.OutputPath!;
        AppendOutput($"{targetName} -> {output}\n{result.Summary}\n");
        AppendOutput($"========== {Loc.T("ide.build.succeeded")} ==========\n");
        SetStatus(Loc.T("ide.status.built", Path.GetFileName(output), (result.ElapsedMilliseconds / 1000).ToString("0.0", Loc.Culture)), StatusKind.Ready);
        _lastContainer = output;
        _lastRoot = projectRoot;
        _lastNative = result.Manifest is { } manifest ? (result.AppDirectory!, manifest) : null;
        if (_lastNative is null) ShowInspector(output, activate: false);
        return output;
    }

    /// <summary>F5: build, then run the program with its output in the Output window.</summary>
    private async Task BuildAndRunAsync()
    {
        if (_session?.IsRunning == true)
        {
            _session.Stop();
            await Task.Delay(100);
        }
        string? container = await BuildAsync();
        if (container is null) return;
        StartRun(container);
    }

    private void StartRun(string container)
    {
        _session?.Dispose();
        lock (_stderr) _stderr.Clear();
        var session = new RunSession();
        _session = session;
        session.Output += (text, isError) =>
        {
            if (isError) lock (_stderr) _stderr.Append(text);
            _pendingOutput.Enqueue(text);
        };
        session.Preparing += () => Dispatcher.BeginInvoke(() => SetStatus(Loc.T("ide.status.preparing"), StatusKind.Running));
        session.Exited += (code, elapsed) => Dispatcher.BeginInvoke(() => OnRunExited(session, code, elapsed));
        try
        {
            if (_lastNative is { } native && container == _lastContainer) session.StartNative(native.Directory, native.Manifest, [], _lastRoot ?? _projectRoot);
            else session.Start(container, [], _lastRoot ?? _projectRoot);
        }
        catch (RuntimeNotFoundException ex)
        {
            string name = RuntimeLauncher.DisplayName(ex.Runtime);
            AppendOutput("\n" + Loc.T("ide.run.missingRuntime", name) + "\n");
            SetStatus(Loc.T("ide.run.missingRuntime", name), StatusKind.Error);
            if (ex.Toolchains.Count > 0) OfferInstall(ex.Toolchains[0]);
            return;
        }
        catch (Exception ex) when (ex is ContainerFormatException or InvalidOperationException or Win32Exception or IOException or UnauthorizedAccessException)
        {
            AppendOutput("\n" + ex.Message + "\n");
            SetStatus(ex.Message, StatusKind.Error);
            return;
        }
        var c = session.Container!;
        AppendOutput("\n" + Loc.T("ide.run.started", Path.GetFileName(container), c.Language ?? RuntimeLauncher.DisplayName(c.Runtime)) + "\n");
        if (c.IsGui) AppendOutput(Loc.T("ide.run.gui") + "\n");
        AppendOutput("\n");
        SetStatus(Loc.T("ide.status.running", Path.GetFileName(container)), StatusKind.Running);
        if (!c.IsGui) InputBox.Focus();
        CommandManager.InvalidateRequerySuggested();
    }

    private void OnRunExited(RunSession session, int code, TimeSpan elapsed)
    {
        if (session != _session) return;
        FlushOutput();
        AppendOutput("\n" + Loc.T("ide.run.exited", code, "0x" + code.ToString("X"), elapsed.TotalMilliseconds.ToString("0", Loc.Culture)) + "\n");
        string stderr;
        lock (_stderr) stderr = _stderr.ToString();
        var c = session.Container;
        if (code != 0 && c is not null && RuntimeErrors.ToErrorItem(stderr, c.Runtime, c.Language, _lastRoot ?? _projectRoot) is { } error)
        {
            var list = (ErrorList.ItemsSource as IEnumerable<ErrorItem> ?? []).ToList();
            list.Insert(0, error);
            ErrorList.ItemsSource = list;
            SetStatus(Loc.T("ide.status.runtimeError", error.Description), StatusKind.Error);
        }
        else if (code == 0) SetStatus(Loc.T("ide.status.ready"), StatusKind.Ready, "ide.status.ready");
        else SetStatus(Loc.T("ide.status.exitCode", code), StatusKind.Error);
        CommandManager.InvalidateRequerySuggested();
    }

    // ================================================================== output window

    private void AppendOutput(string text) => _pendingOutput.Enqueue(text);

    private void FlushOutput()
    {
        if (_pendingOutput.IsEmpty) return;
        var sb = new StringBuilder();
        while (_pendingOutput.TryDequeue(out var chunk)) sb.Append(chunk);
        OutputBox.AppendText(sb.Replace("\r\n", "\n").ToString());
        if (OutputBox.Text.Length > 600_000) OutputBox.Text = OutputBox.Text[^300_000..];
        OutputBox.ScrollToEnd();
    }

    private void ClearOutput()
    {
        _pendingOutput.Clear();
        OutputBox.Clear();
    }

    private void ClearOutput_Click(object sender, RoutedEventArgs e) => ClearOutput();

    private void InputBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) SendInput();
    }

    private void SendInput_Click(object sender, RoutedEventArgs e) => SendInput();

    private void SendInput()
    {
        if (_session?.IsRunning != true) return;
        string line = InputBox.Text;
        InputBox.Clear();
        AppendOutput(line + "\n");
        _session.WriteInput(line);
    }

    // ================================================================== error list

    private async void ErrorList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ErrorList.SelectedItem is not ErrorItem { File: { } file } item || !File.Exists(file)) return;
        OpenFile(file);
        var doc = _docs.FirstOrDefault(d => string.Equals(d.FilePath, Path.GetFullPath(file), StringComparison.OrdinalIgnoreCase));
        if (doc is not null && item.Line > 0) await doc.View.RevealLineAsync(item.Line, Math.Max(1, item.Column));
    }

    // ================================================================== container inspector

    private string? _inspectedPath;

    private void ShowInspector(string path, bool activate)
    {
        try
        {
            using var reader = ContainerReader.Open(path);
            var h = reader.Header;
            var m = reader.Manifest;
            string built = DateTimeOffset.FromUnixTimeMilliseconds((long)h.BuildUnixMs).LocalDateTime.ToString("g", Loc.Culture);
            InspectorHeader.Text =
                Loc.T("ide.inspector.header", Path.GetFileName(path), h.Version, h.Profile, reader.FileLength.ToString("N0", Loc.Culture)) + "\n" +
                Loc.T("ide.inspector.program", m.Language ?? m.Runtime, RuntimeLauncher.DisplayName(m.Runtime), m.Entry ?? reader.EntrySection.Name) + "\n" +
                Loc.T("ide.inspector.details", h.Flags, h.SectionCount, built);
            SectionList.ItemsSource = reader.Sections.Select(s => new SectionRow(s, s.Index == h.EntrySection)).ToList();
            SectionPreview.Clear();
            _inspectedPath = path;
            // Show the entry section right away instead of an empty preview.
            SectionList.SelectedIndex = (int)h.EntrySection;
        }
        catch (Exception ex) when (ex is ContainerFormatException or IOException or UnauthorizedAccessException)
        {
            InspectorHeader.Text = $"{Path.GetFileName(path)}: {ex.Message}";
            SectionList.ItemsSource = null;
            _inspectedPath = null;
        }
        InspectorPane.Show();
        if (activate) InspectorPane.IsActive = true;
    }

    private void SectionList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SectionList.SelectedItem is not SectionRow row || _inspectedPath is null) return;
        try
        {
            using var reader = ContainerReader.Open(_inspectedPath);
            var sw = Stopwatch.StartNew();
            string text;
            if (row.Info.Kind == SectionKind.File && !LooksLikeText(row.Info.Name))
            {
                text = Loc.T("ide.inspector.binary");
            }
            else
            {
                text = reader.ReadSectionText(row.Index);
                if (text.Length > 200_000) text = text[..200_000] + "\n...";
            }
            sw.Stop();
            SectionPreview.Text = "# " + Loc.T("ide.inspector.preview", row.Info.Name, row.Info.Kind, row.Info.Codec,
                                      row.Info.StoredSize.ToString("N0", Loc.Culture), row.Info.RawSize.ToString("N0", Loc.Culture),
                                      sw.Elapsed.TotalMilliseconds.ToString("0.###", Loc.Culture))
                                  + "\n\n" + text.Replace("\n", Environment.NewLine);
        }
        catch (Exception ex) when (ex is ContainerFormatException or IOException)
        {
            SectionPreview.Text = ex.Message;
        }
    }

    private static bool LooksLikeText(string name) => Path.GetExtension(name).ToLowerInvariant() is
        ".json" or ".js" or ".mjs" or ".cjs" or ".ts" or ".html" or ".css" or ".txt" or ".md" or ".xml" or ".config" or ".php" or ".rb"
        or ".py" or ".yaml" or ".yml" or ".toml" or ".ini" or ".csv" or ".svg" or ".map";

    private void InspectContainer_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = Loc.T("ide.filter.containers") + "|*.code;*.code18" };
        if (dlg.ShowDialog(this) == true) ShowInspector(dlg.FileName, activate: true);
    }

    // ================================================================== tools / help

    private void OpenOutputFolder_Click(object sender, RoutedEventArgs e)
    {
        // Explorer with the built file selected, so the exact path is visible.
        if (_lastContainer is not null && File.Exists(_lastContainer))
        {
            Process.Start(new ProcessStartInfo(SystemPrograms.Explorer) { ArgumentList = { "/select,", _lastContainer } });
            return;
        }
        string? dir = _projectRoot is not null ? Path.Combine(_projectRoot, "bin", Configuration) : null;
        if (dir is not null && Directory.Exists(dir)) Shell(dir);
        else SetStatus(Loc.T("ide.status.noOutput"), StatusKind.Ready);
    }

    private void OpenDataFolder_Click(object sender, RoutedEventArgs e)
    {
        Directory.CreateDirectory(Edition.LocalData);
        Shell(Edition.LocalData);
    }

    private void OpenLegal_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: string file }) return;
        string? path = new[] { AppContext.BaseDirectory, Path.Combine(AppContext.BaseDirectory, "..") }
            .Select(d => Path.GetFullPath(Path.Combine(d, file))).FirstOrDefault(File.Exists);
        if (path is not null) Shell(path);
    }

    private void Settings_Click(object sender, RoutedEventArgs e) => new Views.SettingsWindow { Owner = this }.ShowDialog();

    private void Extensions_Click(object sender, RoutedEventArgs e) => ShowExtensions();

    private void About_Click(object sender, RoutedEventArgs e)
    {
        var settings = new Views.SettingsWindow { Owner = this };
        settings.ShowAbout();
        settings.ShowDialog();
    }

    private static void Shell(string path)
    {
        try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); }
        catch (Exception ex) when (ex is Win32Exception or FileNotFoundException) { }
    }

    // ================================================================== status bar

    /// <param name="key">Set when the text is a plain localized string, so it follows a language change.</param>
    private void SetStatus(string text, StatusKind kind, string? key = null)
    {
        _statusKey = key ?? "";
        StatusText.Text = text;
        StatusBar.Background = kind switch
        {
            StatusKind.Building => new SolidColorBrush(Color.FromRgb(0x68, 0x21, 0x7A)),
            StatusKind.Running => (Brush)FindResource("Glass.Running"),
            StatusKind.Error => new SolidColorBrush(Color.FromRgb(0xB4, 0x26, 0x2C)),
            _ => (Brush)FindResource("Glass.Accent"),
        };
    }
}
