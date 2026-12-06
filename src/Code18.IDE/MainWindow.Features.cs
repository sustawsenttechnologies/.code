using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Code18.Branding;
using Code18.Format;
using Code18.IDE.Models;
using Code18.IDE.Views;

namespace Code18.IDE;

/// <summary>A line found by Find in Files or the Task List.</summary>
public sealed record FindHit(string File, string RelativePath, int Line, int Column, string Text)
{
    public ImageSource? Icon => FileNode.IconFor(File, false);
    public string LineText => Line.ToString(Loc.Culture);
}

/// <summary>Editor view options, auto save, session restore, Find in Files, Task List and the explorer context menu.</summary>
public partial class MainWindow
{
    private const int DefaultFontSize = 14;
    private CancellationTokenSource? _findCts;

    // ================================================================== view options

    private void ApplyEditorOptions()
    {
        foreach (var doc in _docs) _ = doc.View.SetOptionsAsync(_settings.WordWrap, _settings.Minimap, _settings.FontSize);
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

    // ================================================================== explorer context menu

    private void ProjectTree_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        var source = e.OriginalSource as DependencyObject;
        while (source is not null and not TreeViewItem) source = VisualTreeHelper.GetParent(source);
        if (source is TreeViewItem item) item.IsSelected = true;
    }

    private void ProjectTree_ContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        if (ProjectTree.SelectedItem is not FileNode) e.Handled = true;
    }

    private FileNode? SelectedNode => ProjectTree.SelectedItem as FileNode;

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
        Process.Start(new ProcessStartInfo("explorer.exe", args) { UseShellExecute = true });
    }

    private void TreeTerminal_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedNode is not { } node) return;
        string dir = node.IsDirectory ? node.Path : Path.GetDirectoryName(node.Path)!;
        try
        {
            Process.Start(new ProcessStartInfo("wt.exe") { ArgumentList = { "-d", dir }, UseShellExecute = false });
        }
        catch (Win32Exception)
        {
            Process.Start(new ProcessStartInfo("powershell.exe") { WorkingDirectory = dir, UseShellExecute = true });
        }
    }

    private void TreeCopyPath_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedNode is { } node) Clipboard.SetText(node.Path);
    }
}
