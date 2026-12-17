using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using Code18.Branding;
using Code18.IDE.Editor;
using Code18.IDE.Models;
using Code18.IDE.Services;
using Microsoft.Win32;

namespace Code18.IDE.Views;

/// <summary>
/// Local History of one file: the versions kept at every save, compared with the current text (or with the version
/// before them) in Monaco's diff view, searched, named and restored with one click.
/// </summary>
public partial class HistoryWindow : Window
{
    /// <summary>A row of the version list: the current text (first) or a stored version.</summary>
    public sealed class Row : Observable
    {
        private HistoryEntry? _entry;
        private string _title = "", _note = "", _tip = "", _addedText = "", _removedText = "", _editText = "";
        private bool _isEditing, _isNamed;

        public HistoryEntry? Entry
        {
            get => _entry;
            set { Set(ref _entry, value); IsNamed = value?.Label is not null; }
        }

        public string Day { get; init; } = "";
        public string Title { get => _title; set => Set(ref _title, value); }
        public string Note { get => _note; set => Set(ref _note, value); }
        public string Tip { get => _tip; set => Set(ref _tip, value); }
        public string AddedText { get => _addedText; set => Set(ref _addedText, value); }
        public string RemovedText { get => _removedText; set => Set(ref _removedText, value); }
        public bool IsNamed { get => _isNamed; private set => Set(ref _isNamed, value); }
        public bool IsEditing { get => _isEditing; set => Set(ref _isEditing, value); }
        public string EditText { get => _editText; set => Set(ref _editText, value); }
    }

    /// <summary>Where the window reads the current text and how it restores a version.</summary>
    public interface IHost
    {
        /// <summary>Text in the editor when the file is open there, otherwise null.</summary>
        Task<string?> EditorTextAsync(string path);
        /// <summary>Puts the text into the open editor (one undoable edit) and saves the file; false when the file is not open.</summary>
        Task<bool> RestoreInEditorAsync(string path, string text);
        string LanguageFor(string path);
    }

    private readonly string _path;
    private readonly IHost _host;
    private readonly EditorView _diff = new(diff: true);
    private readonly DispatcherTimer _searchTimer;
    private List<Row> _rows = [];
    private ListCollectionView? _view;
    private string _current = "";
    private bool _currentFromEditor;
    private readonly Dictionary<string, string> _texts = [];
    private int _compareVersion, _searchVersion;

    public HistoryWindow(string path, IHost host)
    {
        InitializeComponent();
        _path = path;
        _host = host;
        DiffHost.Child = _diff;
        _diff.DiffUpdated += changes => ChangesText.Text = changes == 0 ? Loc.T("hist.noChanges") : Loc.T("hist.changes", changes);
        Title = Loc.T("hist.title") + " - " + Path.GetFileName(path);
        Footer.Text = LocalHistory.Enabled ? Loc.T("hist.footer", LocalHistory.KeepDays) : Loc.T("hist.footer.off");
        _searchTimer = new DispatcherTimer(TimeSpan.FromMilliseconds(220), DispatcherPriority.Background, async (_, _) => await SearchAsync(), Dispatcher);
        _searchTimer.Stop();
        Loaded += async (_, _) => await LoadAsync(select: 1);
    }

    /// <summary>Reads the versions again and selects the row at <paramref name="select"/> (clamped to the list).</summary>
    private async Task LoadAsync(int select)
    {
        string? editorText = await _host.EditorTextAsync(_path);
        _currentFromEditor = editorText is not null;
        bool exists = File.Exists(_path);
        _current = editorText ?? (exists ? await Task.Run(() => LocalHistory.Decode(File.ReadAllBytes(_path))) : "");
        lock (_texts) _texts.Clear();

        var entries = await Task.Run(() => LocalHistory.List(_path));
        var rows = new List<Row>
        {
            new()
            {
                Day = DayLabel(DateTime.Now),
                Title = Loc.T("hist.current"),
                Note = Loc.T(_currentFromEditor ? "hist.current.editor" : exists ? "hist.current.disk" : "hist.current.deleted"),
                Tip = _path,
            },
        };
        foreach (var e in entries)
        {
            var row = new Row { Entry = e, Day = DayLabel(e.Time) };
            Describe(row);
            rows.Add(row);
        }
        _rows = rows;

        _view = new ListCollectionView(_rows);
        _view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Day)));
        VersionList.ItemsSource = _view;

        Header.Subtitle = Loc.T("hist.subtitle", Path.GetFileName(_path), entries.Count);
        bool empty = entries.Count == 0;
        EmptyState.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
        DiffHost.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
        EmptyTitle.Text = Loc.T(LocalHistory.Enabled ? "hist.empty.title" : "hist.off.title");
        EmptyText.Text = Loc.T(LocalHistory.Enabled ? "hist.empty.text" : "hist.off.text");
        foreach (var c in new Control[] { WithCurrent, WithPrevious, SideBySide, Inline, OnlyChanges, PrevChange, NextChange, CopyButton, SearchBox })
            c.IsEnabled = !empty;
        LeftLabel.Text = RightLabel.Text = ChangesText.Text = "";

        VersionList.SelectedIndex = empty ? 0 : Math.Clamp(select, 0, _rows.Count - 1);
        if (SearchBox.Text.Length > 0) await SearchAsync();
        _ = FillDeltasAsync(entries);
    }

    /// <summary>Title and note of a version: its name when it has one, otherwise the time it was kept.</summary>
    private static void Describe(Row row)
    {
        var e = row.Entry!;
        string time = e.Time.ToString("T", Loc.Culture), kind = Loc.T("hist.kind." + e.Kind);
        row.Title = e.Label ?? time;
        row.Note = e.Label is null ? kind : time + "  ·  " + kind;
        row.Tip = Loc.T("hist.tip", e.Time.ToString("F", Loc.Culture), e.Lines, Size(e.Size)) + (e.Label is null ? "" : "\n" + Loc.T("hist.tip.named"));
    }

    /// <summary>"+12 −3" of every version against the one before it: kept with the version, counted here only for older ones.</summary>
    private async Task FillDeltasAsync(IReadOnlyList<HistoryEntry> entries)
    {
        var rows = _rows;
        for (int i = 0; i < entries.Count; i++)
        {
            var newer = entries[i];
            var older = i + 1 < entries.Count ? entries[i + 1] : null;
            var row = rows[i + 1];
            if (older is null) { row.AddedText = row.RemovedText = ""; continue; }
            (int added, int removed) = (newer.Added, newer.Removed);
            if (added < 0)
            {
                try { (added, removed) = await Task.Run(() => LineDiff.Count(TextOf(older), TextOf(newer))); }
                catch (Exception ex) when (ex is IOException or InvalidDataException) { continue; }
            }
            if (rows != _rows) return;
            row.AddedText = added > 0 ? "+" + added : "";
            row.RemovedText = removed > 0 ? " −" + removed : "";
        }
    }

    private string TextOf(HistoryEntry entry)
    {
        lock (_texts)
        {
            if (_texts.TryGetValue(entry.Id, out var t)) return t;
        }
        string text = LocalHistory.ReadText(_path, entry);
        lock (_texts) _texts[entry.Id] = text;
        return text;
    }

    // ================================================================== comparison

    private Row? Selected => VersionList.SelectedItem as Row;

    private async void VersionList_SelectionChanged(object sender, SelectionChangedEventArgs e) => await CompareAsync();

    private async void Compare_Changed(object sender, RoutedEventArgs e)
    {
        if (IsLoaded) await CompareAsync();
    }

    private async Task CompareAsync()
    {
        if (Selected is not { } row || _rows.Count < 2) return;
        int version = ++_compareVersion;
        int index = _rows.IndexOf(row);
        RestoreButton.IsEnabled = row.Entry is not null;

        // Left: the older text; right: the newer one.
        Row left, right;
        if (row.Entry is null) { left = _rows[1]; right = row; }                       // current vs newest version
        else if (WithPrevious.IsChecked == true)
        {
            if (index + 1 >= _rows.Count) { left = row; right = row; }                  // the oldest version has no previous one
            else { left = _rows[index + 1]; right = row; }
        }
        else { left = row; right = _rows[0]; }

        string leftText, rightText;
        try { leftText = await TextAsync(left); rightText = await TextAsync(right); }
        catch (Exception ex) when (ex is IOException or InvalidDataException)
        {
            Footer.Text = ex.Message;
            return;
        }
        if (version != _compareVersion) return;
        LeftLabel.Text = Label(left);
        RightLabel.Text = Label(right);
        ChangesText.Text = "";
        if (left == right) ChangesText.Text = Loc.T("hist.oldest");
        await Diff(() => _diff.SetDiffAsync(leftText, rightText, _host.LanguageFor(_path)));
    }

    private Task<string> TextAsync(Row row) => row.Entry is null ? Task.FromResult(_current) : Task.Run(() => TextOf(row.Entry));

    private static string Label(Row row) => row.Entry is null
        ? Loc.T("hist.current")
        : row.Entry.Label is { } name
            ? name + "  (" + row.Entry.Time.ToString("g", Loc.Culture) + ")"
            : Loc.T("hist.versionFrom", row.Entry.Time.ToString("g", Loc.Culture));

    private async void Options_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        bool sideBySide = SideBySide.IsChecked == true;
        // Inline: both names on the left, one after the other.
        LabelBar.ColumnDefinitions[0].Width = sideBySide ? new GridLength(1, GridUnitType.Star) : GridLength.Auto;
        await Diff(() => _diff.SetDiffOptionsAsync(sideBySide, OnlyChanges.IsChecked == true));
    }

    private async void PrevChange_Click(object sender, RoutedEventArgs e) => await Diff(() => _diff.GoToDiffAsync(next: false));

    private async void NextChange_Click(object sender, RoutedEventArgs e) => await Diff(() => _diff.GoToDiffAsync(next: true));

    /// <summary>Without the WebView2 runtime the comparison area shows its own message; the window keeps working.</summary>
    private static async Task Diff(Func<Task> call)
    {
        try { await call(); }
        catch (InvalidOperationException) { }
    }

    // ================================================================== search

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        bool any = SearchBox.Text.Length > 0;
        SearchHint.Visibility = any ? Visibility.Collapsed : Visibility.Visible;
        SearchClear.Visibility = any ? Visibility.Visible : Visibility.Collapsed;
        _searchTimer.Stop();
        _searchTimer.Start();
    }

    private void SearchClear_Click(object sender, RoutedEventArgs e)
    {
        SearchBox.Clear();
        SearchBox.Focus();
    }

    /// <summary>Shows only the versions whose text contains the search (the text of every version is read once).</summary>
    private async Task SearchAsync()
    {
        _searchTimer.Stop();
        if (_view is null) return;
        int version = ++_searchVersion;
        string query = SearchBox.Text;
        if (query.Length == 0)
        {
            _view.Filter = null;
            SearchResult.Visibility = Visibility.Collapsed;
            return;
        }
        var rows = _rows;
        string current = _current;
        HashSet<Row> found;
        try
        {
            found = await Task.Run(() => rows
                .Where(r => (r.Entry is null ? current : TextOf(r.Entry)).Contains(query, StringComparison.CurrentCultureIgnoreCase))
                .ToHashSet());
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException) { return; }
        if (version != _searchVersion || rows != _rows) return;

        var selected = Selected;
        _view.Filter = o => found.Contains((Row)o);
        int versions = found.Count(r => r.Entry is not null);
        SearchResult.Text = versions == 0 ? Loc.T("hist.search.none") : Loc.Plural("hist.search.found", versions);
        SearchResult.Visibility = Visibility.Visible;
        if (selected is not null && found.Contains(selected)) VersionList.SelectedItem = selected;
        else if (rows.FirstOrDefault(r => r.Entry is not null && found.Contains(r)) is { } first) VersionList.SelectedItem = first;
    }

    // ================================================================== naming

    private void Name_Click(object sender, RoutedEventArgs e) => StartNaming();

    private void StartNaming()
    {
        if (Selected is not { Entry: { } entry } row) return;
        foreach (var r in _rows) r.IsEditing = false;
        row.EditText = entry.Label ?? "";
        row.IsEditing = true;
    }

    private void NameBox_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is TextBox { IsVisible: true } box)
            Dispatcher.BeginInvoke(() => { box.Focus(); box.SelectAll(); }, DispatcherPriority.Input);
    }

    private void NameBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (sender is not TextBox { DataContext: Row row }) return;
        if (e.Key == Key.Enter) { e.Handled = true; FinishNaming(row, keep: true); }
        else if (e.Key == Key.Escape) { e.Handled = true; FinishNaming(row, keep: false); }
    }

    private void NameBox_LostFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is TextBox { DataContext: Row { IsEditing: true } row }) FinishNaming(row, keep: true);
    }

    private void FinishNaming(Row row, bool keep)
    {
        if (!row.IsEditing) return;
        row.IsEditing = false;
        if (keep && row.Entry is { } entry)
        {
            string? label = string.IsNullOrWhiteSpace(row.EditText) ? null : row.EditText.Trim();
            if (label != entry.Label && LocalHistory.SetLabel(_path, entry.Id, label))
            {
                row.Entry = entry with { Label = label };
                Describe(row);
                Footer.Text = label is null ? Loc.T("hist.named.off") : Loc.T("hist.named", label);
                if (Selected == row) _ = CompareAsync();
            }
        }
        FocusList();
    }

    private void FocusList()
    {
        if (VersionList.ItemContainerGenerator.ContainerFromItem(VersionList.SelectedItem) is ListBoxItem item) item.Focus();
        else VersionList.Focus();
    }

    // ================================================================== actions

    private void VersionList_ContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        if (Selected is not { } row) { e.Handled = true; return; }
        MenuName.IsEnabled = MenuDelete.IsEnabled = row.Entry is not null;
        MenuName.Header = Loc.T(row.IsNamed ? "hist.menu.rename" : "hist.menu.name");
    }

    private async void Restore_Click(object sender, RoutedEventArgs e)
    {
        if (Selected?.Entry is not { } entry) return;
        string when = entry.Label ?? entry.Time.ToString("g", Loc.Culture);
        if (GlassMessageBox.Show(this, Loc.T("hist.restore.ask", when, Path.GetFileName(_path)), Loc.T("hist.title"),
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        try
        {
            // The text that is replaced stays in the history.
            string? editorText = await _host.EditorTextAsync(_path);
            if (editorText is not null)
            {
                byte[] bytes = await Task.Run(() => LocalHistory.ReadBytes(_path, entry));
                await LocalHistory.RecordAsync(_path, new UTF8Encoding(false).GetBytes(editorText), HistoryEntry.BeforeRestore);
                if (!await _host.RestoreInEditorAsync(_path, LocalHistory.Decode(bytes))) return;
            }
            else await Task.Run(() => LocalHistory.WriteToDisk(_path, entry));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            GlassMessageBox.Show(this, ex.Message, Loc.T("hist.title"), MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }
        Footer.Text = Loc.T("hist.restored", when);
        await LoadAsync(select: 0);
    }

    private async void Copy_Click(object sender, RoutedEventArgs e) => await CopyAsync();

    private async Task CopyAsync()
    {
        if (Selected is not { } row) return;
        string text;
        try { text = await TextAsync(row); }
        catch (Exception ex) when (ex is IOException or InvalidDataException) { Footer.Text = ex.Message; return; }
        try { Clipboard.SetText(text); } catch (System.Runtime.InteropServices.ExternalException) { return; }
        Footer.Text = Loc.T("hist.copied", Label(row));
    }

    /// <summary>Saves the selected version as a separate file; the file itself stays as it is.</summary>
    private async void Export_Click(object sender, RoutedEventArgs e)
    {
        if (Selected is not { } row) return;
        string name = Path.GetFileNameWithoutExtension(_path), ext = Path.GetExtension(_path);
        var when = row.Entry?.Time ?? DateTime.Now;
        string? dir = Path.GetDirectoryName(_path);
        var dlg = new SaveFileDialog
        {
            FileName = $"{name} ({when:yyyy-MM-dd HH.mm}){ext}",
            InitialDirectory = dir is not null && Directory.Exists(dir) ? dir : "",
            Filter = Loc.T("ide.filter.all") + "|*.*",
        };
        if (dlg.ShowDialog(this) != true) return;
        try
        {
            byte[] bytes = row.Entry is { } entry
                ? await Task.Run(() => LocalHistory.ReadBytes(_path, entry))
                : new UTF8Encoding(false).GetBytes(_current);
            await File.WriteAllBytesAsync(dlg.FileName, bytes);
            Footer.Text = Loc.T("hist.exported", Path.GetFileName(dlg.FileName));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            GlassMessageBox.Show(this, ex.Message, Loc.T("hist.title"), MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void Delete_Click(object sender, RoutedEventArgs e) => await DeleteAsync();

    private async Task DeleteAsync()
    {
        if (Selected is not { Entry: { } entry } row) return;
        string what = entry.Label ?? entry.Time.ToString("g", Loc.Culture);
        if (GlassMessageBox.Show(this, Loc.T("hist.delete.ask", what), Loc.T("hist.title"),
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        int index = _rows.IndexOf(row);
        if (!await Task.Run(() => LocalHistory.Delete(_path, entry.Id))) return;
        Footer.Text = Loc.T("hist.deleted", what);
        await LoadAsync(select: index);
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        bool typing = Keyboard.FocusedElement is TextBox;
        var mods = Keyboard.Modifiers;
        if (e.Key == Key.F7) { e.Handled = true; _ = Diff(() => _diff.GoToDiffAsync(next: mods != ModifierKeys.Shift)); }
        else if (e.Key == Key.F && mods == ModifierKeys.Control) { e.Handled = true; SearchBox.Focus(); SearchBox.SelectAll(); }
        else if (e.Key == Key.Escape && Keyboard.FocusedElement == SearchBox && SearchBox.Text.Length > 0) { e.Handled = true; SearchBox.Clear(); }
        else if (typing) return;
        else if (e.Key == Key.F2) { e.Handled = true; StartNaming(); }
        else if (e.Key == Key.Delete) { e.Handled = true; _ = DeleteAsync(); }
        else if (e.Key == Key.C && mods == ModifierKeys.Control) { e.Handled = true; _ = CopyAsync(); }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    protected override void OnClosed(EventArgs e)
    {
        _searchTimer.Stop();
        _diff.DisposeWebView();
        base.OnClosed(e);
    }

    // ================================================================== helpers

    internal static string DayLabel(DateTime time)
    {
        var day = time.Date;
        if (day == DateTime.Today) return Loc.T("hist.today");
        if (day == DateTime.Today.AddDays(-1)) return Loc.T("hist.yesterday");
        string text = day.ToString("D", Loc.Culture);
        return text.Length > 0 ? char.ToUpper(text[0], Loc.Culture) + text[1..] : text;
    }

    internal static string Size(long bytes) => bytes < 1024
        ? bytes + " B"
        : bytes < 1024 * 1024 ? (bytes / 1024.0).ToString("0.#", Loc.Culture) + " KB" : (bytes / 1048576.0).ToString("0.#", Loc.Culture) + " MB";
}
