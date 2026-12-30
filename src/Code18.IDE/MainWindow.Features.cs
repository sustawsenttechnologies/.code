using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using AvalonDock.Layout;
using Code18.Branding;
using Code18.Toolchains;
using Code18.Format;
using Code18.IDE.Models;
using Code18.IDE.Services;
using Code18.IDE.Views;

namespace Code18.IDE;

/// <summary>A line found by Find in Files or the Task List.</summary>
public sealed record FindHit(string File, string RelativePath, int Line, int Column, string Text)
{
    public ImageSource? Icon => FileNode.IconFor(File, false);
    public string LineText => Line.ToString(Loc.Culture);
}

/// <summary>A Quick Launch result: a menu command, a file of the open project, a recent project or "go to line".</summary>
public sealed record QuickItem(string Title, string Detail, string Gesture, ImageSource? Icon, Action Run, int Rank);

/// <summary>Editor view options, auto save, session restore, Find in Files, Task List and the explorer context menu.</summary>
public partial class MainWindow
{
    private const int DefaultFontSize = 14;
    private CancellationTokenSource? _findCts;

    // ================================================================== view options

    private void ApplyEditorOptions()
    {
        foreach (var doc in _docs) _ = doc.View.SetOptionsAsync(WrapFor(doc.FilePath), _settings.Minimap, _settings.FontSize);
        UpdateViewMenu();
        _settings.Save();
    }

    private void Zoom(int step)
    {
        _settings.FontSize = step == 0 ? DefaultFontSize : Math.Clamp(_settings.FontSize + step, 8, 40);
        ApplyEditorOptions();
        SetStatus(Loc.T("ide.status.zoom", Math.Round(_settings.FontSize * 100.0 / DefaultFontSize)), StatusKind.Ready);
    }

    private void UpdateViewMenu()
    {
        WordWrapMenu.IsChecked = _settings.WordWrap;
        MinimapMenu.IsChecked = _settings.Minimap;
        AutoSaveMenu.IsChecked = _settings.AutoSave;
        RestoreSessionMenu.IsChecked = _settings.RestoreSession;
        IncludeSourceMenu.IsChecked = _settings.IncludeSource;
    }

    private void Option_Click(object sender, RoutedEventArgs e)
    {
        switch ((sender as FrameworkElement)?.Tag)
        {
            case "minimap": _settings.Minimap = !_settings.Minimap; break;
            case "autoSave": _settings.AutoSave = !_settings.AutoSave; break;
            case "restoreSession": _settings.RestoreSession = !_settings.RestoreSession; break;
            case "includeSource": _settings.IncludeSource = !_settings.IncludeSource; break;
        }
        ApplyEditorOptions();
    }

    // ================================================================== auto save and session

    /// <summary>Auto save: every 2 seconds, saves changed files that already have a name.</summary>
    private async Task AutoSaveAsync()
    {
        if (!_settings.AutoSave || _autoSaving) return;
        _autoSaving = true;
        try
        {
            foreach (var doc in _docs.Where(d => d is { IsDirty: true, FilePath: not null }).ToList())
                await SaveAsync(doc);
        }
        finally { _autoSaving = false; }
    }

    private void RememberSession()
    {
        _settings.OpenFiles = _docs.Select(d => d.FilePath).OfType<string>().ToList();
        _settings.OpenFolder = _projectRoot;
        _settings.ExtensionPanels = OpenExtensionPanels();
    }

    /// <summary>Reopens the folder and files of the last session (unless the IDE was started with a file or folder).</summary>
    private void RestoreSession()
    {
        if (!_settings.RestoreSession || _docs.Count > 0 || _projectRoot is not null) return;
        if (_settings.OpenFolder is { } folder && Directory.Exists(folder)) OpenFolder(folder);
        foreach (string file in _settings.OpenFiles.Where(File.Exists).ToList()) OpenFile(file);
    }

    // ================================================================== find in files / task list

    private async Task ShowFindInFilesAsync()
    {
        FindPane.Show();
        FindPane.IsActive = true;
        if (_activeDoc is not null && await _activeDoc.View.GetSelectionAsync() is { Length: > 0 and < 200 } selected && !selected.Contains('\n'))
            FindBox.Text = selected;
        FindBox.Focus();
        FindBox.SelectAll();
    }

    private void FindBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) _ = SearchAsync(FindBox.Text, FindCase.IsChecked == true, regex: false);
    }

    private void FindSearch_Click(object sender, RoutedEventArgs e) => _ = SearchAsync(FindBox.Text, FindCase.IsChecked == true, regex: false);

    private void TaskList_Click(object sender, RoutedEventArgs e)
    {
        FindPane.Show();
        FindPane.IsActive = true;
        FindBox.Clear();
        _ = SearchAsync(@"\b(TODO|FIXME|HACK|BUG|NOTE)\b", matchCase: true, regex: true, title: Loc.T("ide.menu.taskList") + " (TODO, FIXME, HACK, BUG, NOTE): ");
    }

    private async Task SearchAsync(string query, bool matchCase, bool regex, string title = "")
    {
        if (query.Length == 0) return;
        if (_projectRoot is not { } root)
        {
            FindSummary.Text = Loc.T("ide.find.noFolder");
            return;
        }
        _findCts?.Cancel();
        var cts = new CancellationTokenSource();
        _findCts = cts;
        FindSummary.Text = Loc.T("ide.find.searching");
        Regex pattern = new(regex ? query : Regex.Escape(query), (matchCase ? RegexOptions.None : RegexOptions.IgnoreCase) | RegexOptions.CultureInvariant);
        List<FindHit> hits;
        try
        {
            hits = await Task.Run(() => Search(root, pattern, cts.Token), cts.Token);
        }
        catch (OperationCanceledException) { return; }
        if (cts != _findCts) return;
        FindList.ItemsSource = hits;
        FindSummary.Text = title + Loc.T("ide.find.summary", hits.Count, hits.Select(h => h.File).Distinct().Count());
    }

    private static readonly HashSet<string> BinaryAssets = new(StringComparer.OrdinalIgnoreCase)
        { ".png", ".ico", ".jpg", ".jpeg", ".gif", ".bmp", ".wav", ".ttf" };

    private static List<FindHit> Search(string root, Regex pattern, CancellationToken ct)
    {
        var hits = new List<FindHit>();
        foreach (var (full, rel) in SourceBundle.Collect(root))
        {
            ct.ThrowIfCancellationRequested();
            if (BinaryAssets.Contains(Path.GetExtension(full))) continue;
            string[] lines;
            try { lines = File.ReadAllLines(full); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { continue; }
            for (int i = 0; i < lines.Length; i++)
            {
                var m = pattern.Match(lines[i]);
                if (!m.Success) continue;
                string text = lines[i].Trim();
                hits.Add(new FindHit(full, rel, i + 1, m.Index + 1, text.Length > 240 ? text[..240] + "..." : text));
                if (hits.Count >= 5000) return hits;
            }
        }
        return hits;
    }

    private async void FindList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (FindList.SelectedItem is not FindHit hit || !File.Exists(hit.File)) return;
        OpenFile(hit.File);
        var doc = _docs.FirstOrDefault(d => string.Equals(d.FilePath, hit.File, StringComparison.OrdinalIgnoreCase));
        if (doc is not null) await doc.View.RevealLineAsync(hit.Line, hit.Column);
    }

    // ================================================================== quick launch (Ctrl+Q)

    private List<(string Full, string Rel)>? _projectFiles;
    private string? _projectFilesRoot;

    private void QuickLaunch_TextChanged(object sender, TextChangedEventArgs e)
    {
        string query = QuickLaunchBox.Text.Trim();
        if (query.Length == 0) { QuickLaunchPopup.IsOpen = false; return; }
        if (!QuickLaunchPopup.IsOpen) _projectFilesRoot = null; // a new search sees new files
        var items = QuickResults(query);
        QuickLaunchList.ItemsSource = items;
        QuickLaunchList.SelectedIndex = items.Count > 0 ? 0 : -1;
        QuickLaunchPopup.IsOpen = true;
    }

    private void QuickLaunch_KeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape:
                QuickLaunchBox.Clear();
                _activeDoc?.View.FocusEditor();
                e.Handled = true;
                break;
            case Key.Down or Key.Up when QuickLaunchList.Items.Count > 0:
                int i = QuickLaunchList.SelectedIndex + (e.Key == Key.Down ? 1 : -1);
                QuickLaunchList.SelectedIndex = Math.Clamp(i, 0, QuickLaunchList.Items.Count - 1);
                QuickLaunchList.ScrollIntoView(QuickLaunchList.SelectedItem);
                e.Handled = true;
                break;
            case Key.Enter:
                RunQuickItem(QuickLaunchList.SelectedItem as QuickItem);
                e.Handled = true;
                break;
        }
    }

    private void QuickLaunchList_Click(object sender, MouseButtonEventArgs e)
    {
        var source = e.OriginalSource as DependencyObject;
        while (source is not null and not ListBoxItem) source = VisualTreeHelper.GetParent(source);
        if (source is ListBoxItem { DataContext: QuickItem item }) RunQuickItem(item);
    }

    private void RunQuickItem(QuickItem? item)
    {
        if (item is null)
        {
            if (QuickLaunchBox.Text.Trim() is { Length: > 0 } q) SetStatus(Loc.T("ide.quickLaunch.none", q), StatusKind.Ready);
            return;
        }
        QuickLaunchPopup.IsOpen = false;
        QuickLaunchBox.Clear();
        item.Run();
    }

    private List<QuickItem> QuickResults(string query)
    {
        var results = new List<QuickItem>();
        int Score(string title, string detail) =>
            title.StartsWith(query, StringComparison.CurrentCultureIgnoreCase) ? 0
            : title.Contains(query, StringComparison.CurrentCultureIgnoreCase) ? 1
            : detail.Contains(query, StringComparison.CurrentCultureIgnoreCase) ? 2 : -1;

        // ":42" jumps to a line of the open file.
        if (query.StartsWith(':') && int.TryParse(query[1..], out int line) && line > 0 && _activeDoc is { } doc)
            results.Add(new QuickItem(Loc.T("ide.ql.gotoLine", line), doc.DisplayName, "Ctrl+G", (ImageSource)FindResource("Icon.Find"),
                () => _ = doc.View.RevealLineAsync(line), -1));

        // Menu commands, with their place in the menu and their shortcut.
        void Walk(ItemsControl parent, string path)
        {
            foreach (var m in parent.Items.OfType<MenuItem>())
            {
                string header = HeaderText(m);
                string place = path.Length == 0 ? header : path + " > " + header;
                if (m.Items.OfType<MenuItem>().Any()) { Walk(m, place); continue; }
                if (!m.IsEnabled || header.Length == 0 || header == "...") continue;
                if (m.Command is RoutedCommand rc && !rc.CanExecute(null, this)) continue;
                int s = Score(header, path);
                if (s < 0) continue;
                var item = m;
                string gesture = m.InputGestureText is { Length: > 0 } g ? g
                    : (m.Command as RoutedUICommand)?.InputGestures.OfType<KeyGesture>().FirstOrDefault()?.GetDisplayStringForCulture(Loc.Culture) ?? "";
                results.Add(new QuickItem(header, path, gesture, (m.Icon as Image)?.Source, () =>
                {
                    if (item.IsCheckable && item.Command is null) item.IsChecked = !item.IsChecked;
                    if (item.Command is RoutedCommand cmd) cmd.Execute(null, this);
                    else item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                }, s));
            }
        }
        Walk(MainMenu, "");

        // Files of the open project.
        if (_projectRoot is { } root)
        {
            if (_projectFilesRoot != root)
            {
                _projectFiles = SourceBundle.Collect(root, every: true);
                _projectFilesRoot = root;
            }
            foreach (var (full, rel) in _projectFiles!)
            {
                int s = Score(Path.GetFileName(full), rel);
                if (s >= 0) results.Add(new QuickItem(Path.GetFileName(full), rel, "", FileNode.IconFor(full, false), () => OpenFile(full), 10 + s));
            }
        }

        // Recent projects.
        foreach (string folder in _settings.RecentFolders.Where(Directory.Exists))
        {
            string name = Path.GetFileName(Path.TrimEndingDirectorySeparator(folder));
            int s = Score(name, folder);
            if (s >= 0) results.Add(new QuickItem(name, Loc.T("ide.ql.recent") + " - " + folder, "", (ImageSource)FindResource("Icon.Folder"), () => OpenProject(folder), 20 + s));
        }
        return results.OrderBy(r => r.Rank).Take(40).ToList();
    }

    // ================================================================== explorer context menu

    private void ProjectTree_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        var source = e.OriginalSource as DependencyObject;
        while (source is not null and not TreeViewItem) source = VisualTreeHelper.GetParent(source);
        if (source is TreeViewItem item) item.IsSelected = true;
    }

    private void ProjectTree_ContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        if (ProjectTree.SelectedItem is not FileNode node) { e.Handled = true; return; }
        TreeHistoryItem.Visibility = node.IsDirectory ? Visibility.Collapsed : Visibility.Visible;
        TreeDeletedItem.Visibility = node.IsDirectory ? Visibility.Visible : Visibility.Collapsed;
        if (ProjectTree.ContextMenu is { } menu) AddExtensionItems(menu, "explorer", node.IsDirectory ? null : node.Path, new { path = node.Path, isFolder = node.IsDirectory }, node.IsDirectory);
    }

    // ================================================================== Local History

    /// <summary>Applies the Local History options of the settings and removes expired versions in the background.</summary>
    public void ApplyHistorySettings()
    {
        LocalHistory.Enabled = _settings.LocalHistory;
        LocalHistory.KeepDays = _settings.HistoryDays;
        LocalHistory.MaxMegabytes = _settings.HistoryMegabytes;
        _ = Task.Run(LocalHistory.Prune);
    }

    internal IdeSettings Settings => _settings;

    public void ShowLocalHistory(string path)
    {
        new HistoryWindow(path, this) { Owner = this }.ShowDialog();
    }

    private void TreeHistory_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedNode is { IsDirectory: false } node) ShowLocalHistory(node.Path);
    }

    /// <summary>Files deleted from a folder that Local History still has, restored from their newest version.</summary>
    private void TreeDeleted_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedNode is not { IsDirectory: true } node) return;
        var window = new DeletedFilesWindow(node.Path, this) { Owner = this };
        window.ShowDialog();
        if (window.Restored > 0 && _projectRoot is not null) OpenFolder(_projectRoot);
    }

    private void EditorHistory_Click(object sender, RoutedEventArgs e)
    {
        if (_activeDoc?.FilePath is { } path) ShowLocalHistory(path);
    }

    private EditorDocument? DocumentFor(string path) =>
        _docs.FirstOrDefault(d => d.FilePath is { } p && string.Equals(Path.GetFullPath(p), Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase));

    async Task<string?> HistoryWindow.IHost.EditorTextAsync(string path) =>
        DocumentFor(path) is { } doc ? await doc.View.GetTextAsync() : null;

    async Task<bool> HistoryWindow.IHost.RestoreInEditorAsync(string path, string text)
    {
        if (DocumentFor(path) is not { } doc) return false;
        await doc.View.ReplaceAllAsync(text);
        return await SaveAsync(doc);
    }

    string HistoryWindow.IHost.LanguageFor(string path) => LanguageFor(path);

    private FileNode? SelectedNode => ProjectTree.SelectedItem as FileNode;

    // The editor runs in its own browser window, which does not see clicks in the rest of .code 18: its context menu
    // would stay open. A click anywhere else in the window, or switching to another program, closes it.
    private void Window_PreviewMouseDown(object sender, MouseButtonEventArgs e) => DismissEditorPopups();
    private void Window_Deactivated(object? sender, EventArgs e) => DismissEditorPopups();

    private void DismissEditorPopups()
    {
        foreach (var doc in _docs) doc.View.Dismiss();
    }

    // ================================================================== tab bar menu

    /// <summary>
    /// Right-click on the free part of a document tab bar: the tab bar menu. Tabs keep their own menu, and the
    /// documents below the bar and the tool panels are left alone.
    /// </summary>
    private void Dock_PreviewMouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        for (var d = e.OriginalSource as DependencyObject; d is not null; d = ParentOf(d))
        {
            if (d is AvalonDock.Controls.LayoutDocumentTabItem or AvalonDock.Controls.LayoutAnchorableControl
                or AvalonDock.Controls.LayoutAnchorablePaneControl or MenuItem) return;
            if (d is AvalonDock.Controls.DocumentPaneTabPanel) { ShowTabStripMenu(e); return; }
            if (d is AvalonDock.Controls.LayoutDocumentPaneControl pane)
            {
                // Outside the tab panel itself: only the strip at the height of the tabs counts, not the document.
                if (FindDescendant<AvalonDock.Controls.DocumentPaneTabPanel>(pane) is { IsVisible: true } strip
                    && e.GetPosition(pane).Y <= strip.TranslatePoint(new Point(0, strip.ActualHeight), pane).Y)
                    ShowTabStripMenu(e);
                return;
            }
        }
    }

    private void ShowTabStripMenu(MouseButtonEventArgs e)
    {
        if (TryFindResource("TabStripContextMenu") is not ContextMenu menu) return;
        e.Handled = true;
        menu.PlacementTarget = Dock;
        menu.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint;
        menu.IsOpen = true;
    }

    private void TabStripMenu_Opened(object sender, RoutedEventArgs e)
    {
        // "Close all" only when there is something to close besides the start page, which then stays open by itself.
        if (sender is ContextMenu menu && menu.Items.OfType<MenuItem>().FirstOrDefault(i => i.Name == "TabStripCloseAll") is { } closeAll)
            closeAll.IsEnabled = Dock.Layout.Descendents().OfType<AvalonDock.Layout.LayoutDocument>().Any(d => d != _startPage);
    }

    /// <summary>Same as "Close all" on a tab: unsaved files are asked about one by one.</summary>
    private void TabStripCloseAll_Click(object sender, RoutedEventArgs e)
    {
        var any = Dock.Layout.Descendents().OfType<AvalonDock.Layout.LayoutDocument>().FirstOrDefault();
        if (any is not null && Dock.GetLayoutItemFromModel(any) is AvalonDock.Controls.LayoutDocumentItem item && item.CloseAllCommand.CanExecute(null))
            item.CloseAllCommand.Execute(null);
    }

    private static DependencyObject? ParentOf(DependencyObject d) =>
        d is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(d) ?? LogicalTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d);

    private static T? FindDescendant<T>(DependencyObject root) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T found) return found;
            if (FindDescendant<T>(child) is { } deeper) return deeper;
        }
        return null;
    }

    /// <summary>Right-click in the code: the editor menu of .code 18 instead of the English one of Monaco.</summary>
    private void ShowEditorMenu(FrameworkElement view)
    {
        if (TryFindResource("EditorContextMenu") is not ContextMenu menu) return;
        menu.PlacementTarget = view;
        menu.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint;
        menu.IsOpen = true;
    }

    private void TreeOpen_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedNode is { } node)
        {
            if (node.IsDirectory) node.IsExpanded = !node.IsExpanded;
            else OpenFile(node.Path);
        }
    }

    private void TreeReveal_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedNode is not { } node) return;
        string args = node.IsDirectory ? $"\"{node.Path}\"" : $"/select,\"{node.Path}\"";
        Process.Start(new ProcessStartInfo(SystemPrograms.Explorer, args));
    }

    private void TreeTerminal_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedNode is not { } node) return;
        string dir = node.IsDirectory ? node.Path : Path.GetDirectoryName(node.Path)!;
        RestorePane(TerminalPane);
        Terminal.Open(dir);
    }

    // ------------------------------------------------------------------ window layout

    private LayoutAnchorable[] SidePanes => [ExplorerPane, InspectorPane, .. ExtensionPanes("side")];
    private LayoutAnchorable[] BottomPanes => [OutputPane, ErrorPane, FindPane, TerminalPane, .. ExtensionPanes("bottom")];

    /// <summary>The fixed order of the tool windows in their bar.</summary>
    private int Order(LayoutAnchorable pane) => Array.IndexOf(SidePanes.Concat(BottomPanes).ToArray(), pane);

    /// <summary>
    /// Brings a tool window back to its bar whatever happened to it (hidden, floating, docked as a document), at its
    /// own place in the fixed order. AvalonDock removes a bar that became empty; a window shown again into a removed
    /// bar would never appear, so the bar is made again where it belongs.
    /// </summary>
    private void RestorePane(LayoutAnchorable pane, bool activate = true)
    {
        if (pane.IsAutoHidden) pane.ToggleAutoHide();
        bool bottom = BottomPanes.Contains(pane);
        bool docked = !pane.IsHidden && pane.Root == Dock.Layout && pane.Parent is LayoutAnchorablePane p
            && p.FindParent<LayoutFloatingWindow>() is null;
        if (!docked)
        {
            if (pane.IsHidden) Dock.Layout.Hidden.Remove(pane);
            else pane.Parent?.RemoveChild(pane);
            var home = HomePane(bottom ? BottomPanes : SidePanes, pane) ?? NewHomePane(bottom);
            if (home is null) { ResetLayout(); home = (LayoutAnchorablePane)pane.Parent!; }
            else
            {
                int index = home.Children.OfType<LayoutAnchorable>().Count(c => Order(c) >= 0 && Order(c) < Order(pane));
                home.Children.Insert(Math.Min(index, home.Children.Count), pane);
            }
        }
        if (!activate) return;
        pane.IsSelected = true;
        pane.IsActive = true;
    }

    /// <summary>The docked bar (in the main window) that holds one of the given windows.</summary>
    private LayoutAnchorablePane? HomePane(IEnumerable<LayoutAnchorable> siblings, LayoutAnchorable except) =>
        siblings.Where(s => s != except && !s.IsHidden && !s.IsAutoHidden)
            .Select(s => s.Parent as LayoutAnchorablePane)
            .FirstOrDefault(p => p is not null && p.Root == Dock.Layout && p.FindParent<LayoutFloatingWindow>() is null);

    /// <summary>Makes the bottom bar or the right-hand bar again after AvalonDock removed it.</summary>
    private LayoutAnchorablePane? NewHomePane(bool bottom)
    {
        var pane = new LayoutAnchorablePane();
        if (bottom)
        {
            if (Dock.Layout.RootPanel is not { Orientation: Orientation.Vertical } root)
            {
                if (Dock.Layout.RootPanel is not { } old) return null;
                root = new LayoutPanel { Orientation = Orientation.Vertical };
                Dock.Layout.RootPanel = root;
                root.Children.Add(old);
            }
            root.Children.Add(new LayoutAnchorablePaneGroup(pane) { DockHeight = new GridLength(230) });
            return pane;
        }
        var row = DocumentHost().FindParent<LayoutPanel>();
        while (row is not null && row.Orientation != Orientation.Horizontal) row = row.FindParent<LayoutPanel>();
        if (row is null) return null;
        row.Children.Add(new LayoutAnchorablePaneGroup(pane) { Orientation = Orientation.Vertical, DockWidth = new GridLength(310) });
        return pane;
    }

    /// <summary>
    /// A tool window that is closed while it floats or is docked as a document goes back to its bar, at its place, with
    /// the same content; only Hide on a docked window hides it.
    /// </summary>
    private void WatchToolWindows()
    {
        foreach (var pane in SidePanes.Concat(BottomPanes)) WatchToolWindow(pane);
    }

    private void WatchToolWindow(LayoutAnchorable pane)
    {
        bool goHome = false;
        pane.Hiding += (_, _) => goHome = pane.FindParent<LayoutFloatingWindow>() is not null || pane.Parent is LayoutDocumentPane;
        pane.IsVisibleChanged += (_, _) =>
        {
            if (!pane.IsHidden || !goHome) return;
            goHome = false;
            Dispatcher.BeginInvoke(() => RestorePane(pane, activate: false));
        };
    }

    /// <summary>Dock is offered only for a window that is not in its bar (floating or docked as a document).</summary>
    private void AnchorableMenu_Opened(object sender, RoutedEventArgs e)
    {
        if (sender is not ContextMenu menu) return;
        var pane = menu.DataContext switch
        {
            AvalonDock.Controls.LayoutAnchorableItem item => item.LayoutElement as LayoutAnchorable,
            LayoutAnchorable model => model,
            _ => null,
        };
        bool inBar = pane is null || (pane.Parent is LayoutAnchorablePane && !IsFloating(pane));
        foreach (var item in menu.Items.OfType<MenuItem>().Where(i => "dock".Equals(i.Tag)))
            item.Visibility = inBar ? Visibility.Collapsed : Visibility.Visible;
    }

    private bool IsFloating(LayoutAnchorable pane) =>
        pane.FindParent<LayoutFloatingWindow>() is not null
        || Dock.Layout.FloatingWindows.Any(w => w.Descendents().OfType<LayoutAnchorable>().Contains(pane));

    /// <summary>Dock in the menu of a tool window: back to its own bar and place.</summary>
    private void DockPane_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is AvalonDock.Controls.LayoutAnchorableItem { LayoutElement: LayoutAnchorable pane })
            RestorePane(pane);
    }

    /// <summary>The pane new documents open in: the main document pane, or another one when it was removed.</summary>
    private LayoutDocumentPane DocumentHost()
    {
        if (DocumentPane.Root == Dock.Layout && DocumentPane.FindParent<LayoutFloatingWindow>() is null) return DocumentPane;
        var other = Dock.Layout.Descendents().OfType<LayoutDocumentPane>()
            .FirstOrDefault(p => p.FindParent<LayoutFloatingWindow>() is null);
        if (other is not null) return other;
        ResetLayout();
        return DocumentPane;
    }

    /// <summary>
    /// View > Reset window layout: every tool window and document back in the main window as when .code 18 starts:
    /// documents in the middle, Project Explorer and Container Inspector on the right, Output, Error List, Find Results
    /// and Terminal at the bottom. Floating windows are closed into it; open documents stay open.
    /// </summary>
    private void ResetLayout()
    {
        var active = Dock.ActiveContent;
        var docs = Dock.Layout.Descendents().OfType<LayoutDocument>().ToList();
        var shown = docs.FirstOrDefault(d => d.IsActive) ?? docs.FirstOrDefault(d => d.IsSelected && d.Parent == DocumentPane)
            ?? docs.FirstOrDefault(d => d.IsSelected);
        foreach (var tool in SidePanes.Concat(BottomPanes))
        {
            if (tool.IsAutoHidden) tool.ToggleAutoHide();
            if (tool.IsHidden) Dock.Layout.Hidden.Remove(tool);
            else tool.Parent?.RemoveChild(tool);
        }
        foreach (var doc in docs) doc.Parent?.RemoveChild(doc);

        var documents = new LayoutDocumentPane();
        foreach (var doc in docs) documents.Children.Add(doc);
        var side = new LayoutAnchorablePane();
        foreach (var tool in SidePanes) side.Children.Add(tool);
        var bottom = new LayoutAnchorablePane();
        foreach (var tool in BottomPanes) bottom.Children.Add(tool);

        var row = new LayoutPanel(new LayoutDocumentPaneGroup(documents)) { Orientation = Orientation.Horizontal };
        row.Children.Add(new LayoutAnchorablePaneGroup(side) { Orientation = Orientation.Vertical, DockWidth = new GridLength(310) });
        var root = new LayoutPanel(row) { Orientation = Orientation.Vertical };
        root.Children.Add(new LayoutAnchorablePaneGroup(bottom) { DockHeight = new GridLength(230) });
        Dock.Layout = new LayoutRoot { RootPanel = root };
        DocumentPane = documents;

        ExplorerPane.IsSelected = true;
        OutputPane.IsSelected = true;
        if (shown is not null) shown.IsSelected = true;
        if (active is not null) Dock.ActiveContent = active;
    }

    private void ResetLayout_Click(object sender, RoutedEventArgs e) => ResetLayout();

    /// <summary>Ctrl+`: shows the Terminal panel (a new session when it has none), or hides it when it is in front.</summary>
    private void ToggleTerminal()
    {
        if (TerminalPane.IsVisible && TerminalPane.IsActive && TerminalPane.IsSelected)
        {
            TerminalPane.Hide();
            return;
        }
        RestorePane(TerminalPane);
        Terminal.FocusTerminal();
    }

    private void TreeCopyPath_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedNode is { } node) Clipboard.SetText(node.Path);
    }
}
