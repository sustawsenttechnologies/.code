using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;

namespace Collate;

public partial class MainWindow : Window
{
    public static readonly RoutedCommand CompareCommand = new(), NextCommand = new(), PrevCommand = new();

    private List<Row> _rows = [];
    private (string Left, string Right)? _folders;
    private CancellationTokenSource? _work;

    public MainWindow()
    {
        InitializeComponent();
        CommandBindings.Add(new CommandBinding(CompareCommand, async (_, _) => await RunAsync(LeftBox.Text.Trim('"', ' '), RightBox.Text.Trim('"', ' '))));
        CommandBindings.Add(new CommandBinding(NextCommand, (_, _) => Jump(+1), (_, e) => e.CanExecute = FileView.IsVisible));
        CommandBindings.Add(new CommandBinding(PrevCommand, (_, _) => Jump(-1), (_, e) => e.CanExecute = FileView.IsVisible));
        ShowHistory(History.Load());
        // Collate.exe <left> <right> compares at once.
        var args = Environment.GetCommandLineArgs();
        if (args.Length == 3) Loaded += async (_, _) => await RunAsync(args[1], args[2]);
    }

    // ---------------------------------------------------------------- choosing the sides

    private TextBox Box(object sender) => (string)((FrameworkElement)sender).Tag == "L" ? LeftBox : RightBox;

    private void PickFile_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog();
        if (dlg.ShowDialog(this) == true) Box(sender).Text = dlg.FileName;
    }

    private void PickFolder_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog();
        if (dlg.ShowDialog(this) == true) Box(sender).Text = dlg.FolderName;
    }

    private void Box_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void Box_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] { Length: > 0 } paths) return;
        ((TextBox)sender).Text = paths[0];
        // Two items dropped at once fill both sides.
        if (paths.Length > 1) (sender == LeftBox ? RightBox : LeftBox).Text = paths[1];
    }

    private void Swap_Click(object sender, RoutedEventArgs e) => (LeftBox.Text, RightBox.Text) = (RightBox.Text, LeftBox.Text);

    private async void Option_Click(object sender, RoutedEventArgs e)
    {
        if (FileView.IsVisible) await RunAsync(LeftBox.Text, RightBox.Text, record: false);
    }

    // ---------------------------------------------------------------- comparing

    private async Task RunAsync(string left, string right, bool record = true)
    {
        LeftBox.Text = left;
        RightBox.Text = right;
        bool files = File.Exists(left) && File.Exists(right), folders = Directory.Exists(left) && Directory.Exists(right);
        if (!files && !folders)
        {
            Status.Text = Text.T("err.pick");
            return;
        }
        _work?.Cancel();
        var work = _work = new CancellationTokenSource();
        Status.Text = Text.T("working");
        Cursor = Cursors.AppStarting;
        try
        {
            string result = files ? await CompareFilesAsync(left, right, work.Token) : await CompareFoldersAsync(left, right, work.Token);
            Status.Text = result;
            if (record) ShowHistory(History.Add(new HistoryItem(DateTime.Now, left, right, folders, result)));
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Status.Text = Text.T("err.read", ex.Message);
        }
        finally
        {
            if (work == _work) Cursor = null;
        }
    }

    private async Task<string> CompareFilesAsync(string left, string right, CancellationToken ct, bool fromFolder = false)
    {
        bool ignore = IgnoreWs.IsChecked == true;
        var (rows, summary) = await Task.Run(() =>
        {
            if (new FileInfo(left).Length > Compare.MaxTextBytes || new FileInfo(right).Length > Compare.MaxTextBytes) return (new List<Row>(), Text.T("err.large"));
            if (Compare.IsBinary(left) || Compare.IsBinary(right))
                return (new List<Row>(), Text.T(File.ReadAllBytes(left).AsSpan().SequenceEqual(File.ReadAllBytes(right)) ? "sum.binarySame" : "sum.binaryDiff"));
            var r = Compare.Lines(Compare.ReadLines(left), Compare.ReadLines(right), ignore);
            int changed = r.Count(x => x.Kind == RowKind.Changed), removed = r.Count(x => x.Kind == RowKind.Removed), added = r.Count(x => x.Kind == RowKind.Added);
            return (r, changed + removed + added == 0 ? Text.T("sum.same") : Text.T("sum.files", changed, removed, added));
        }, ct);
        ct.ThrowIfCancellationRequested();
        _rows = rows;
        if (!fromFolder) _folders = null;
        LeftTitle.Text = left;
        RightTitle.Text = right;
        RowList.ItemsSource = rows;
        Show(FileView);
        Jump(+1);
        return summary;
    }

    private async Task<string> CompareFoldersAsync(string left, string right, CancellationToken ct)
    {
        var entries = await Task.Run(() => Compare.Folders(left, right, ct), ct);
        _folders = (left, right);
        FolderList.ItemsSource = entries;
        Show(FolderList);
        return Text.T("sum.folders", entries.Count, entries.Count(e => e.State == EntryState.Different),
            entries.Count(e => e.State == EntryState.LeftOnly), entries.Count(e => e.State == EntryState.RightOnly));
    }

    private async void FolderList_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (FolderList.SelectedItem is not FolderEntry { State: EntryState.Different or EntryState.Identical } entry || _folders is not { } f) return;
        try
        {
            Status.Text = await CompareFilesAsync(Path.Combine(f.Left, entry.Path), Path.Combine(f.Right, entry.Path), CancellationToken.None, fromFolder: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Status.Text = Text.T("err.read", ex.Message); }
    }

    // ---------------------------------------------------------------- views

    private void Show(FrameworkElement view)
    {
        foreach (var v in new FrameworkElement[] { StartView, FileView, FolderList }) v.Visibility = v == view ? Visibility.Visible : Visibility.Collapsed;
        BackButton.Visibility = view == FileView && _folders is not null ? Visibility.Visible : Visibility.Collapsed;
        PrevButton.Visibility = NextButton.Visibility = view == FileView ? Visibility.Visible : Visibility.Collapsed;
        CommandManager.InvalidateRequerySuggested();
    }

    private void ShowHistory(List<HistoryItem> items)
    {
        HistoryList.ItemsSource = items;
        HistoryList.Visibility = items.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        EmptyText.Visibility = items.Count > 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private void Home_Click(object sender, RoutedEventArgs e)
    {
        _folders = null;
        Status.Text = "";
        Show(StartView);
    }

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        if (_folders is { } f) LeftBox.Text = f.Left;
        if (_folders is { } g) RightBox.Text = g.Right;
        Show(FolderList);
    }

    private async void HistoryList_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (HistoryList.SelectedItem is HistoryItem h) await RunAsync(h.Left, h.Right);
    }

    /// <summary>Selects the first line of the next (or previous) block of differences.</summary>
    private void Jump(int direction)
    {
        if (_rows.Count == 0) return;
        int i = RowList.SelectedIndex;
        if (direction > 0)
        {
            while (i >= 0 && i < _rows.Count && _rows[i].IsDifference) i++;
            i = _rows.FindIndex(Math.Max(i, 0), r => r.IsDifference);
        }
        else
        {
            while (i > 0 && _rows[i - 1].IsDifference) i--;
            i = i <= 0 ? -1 : _rows.FindLastIndex(i - 1, r => r.IsDifference);
            while (i > 0 && _rows[i - 1].IsDifference) i--;
        }
        if (i < 0) return;
        RowList.SelectedIndex = i;
        RowList.ScrollIntoView(_rows[Math.Min(i + 8, _rows.Count - 1)]);
        RowList.ScrollIntoView(_rows[Math.Max(i - 3, 0)]);
    }
}
