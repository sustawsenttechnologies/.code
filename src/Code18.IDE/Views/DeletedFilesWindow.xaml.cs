using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Code18.Branding;
using Code18.IDE.Models;
using Code18.IDE.Services;

namespace Code18.IDE.Views;

/// <summary>
/// Files deleted from a folder that Local History still keeps: each comes back from its newest version, or from any
/// older one through its history.
/// </summary>
public partial class DeletedFilesWindow : Window
{
    public sealed record Item(DeletedFile File, string Name, string Folder, string When, string Versions, ImageSource? Icon)
    {
        public string Path => File.Path;
    }

    private readonly string _folder;
    private readonly HistoryWindow.IHost _host;

    /// <summary>How many files came back while the window was open.</summary>
    public int Restored { get; private set; }

    public DeletedFilesWindow(string folder, HistoryWindow.IHost host)
    {
        InitializeComponent();
        _folder = folder;
        _host = host;
        Title = Loc.T("del.title") + " - " + System.IO.Path.GetFileName(System.IO.Path.TrimEndingDirectorySeparator(folder));
        Intro.Text = Loc.T("del.intro", folder);
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var files = await Task.Run(() => LocalHistory.Deleted(_folder));
        var items = files.Select(f =>
        {
            string relative = System.IO.Path.GetRelativePath(_folder, System.IO.Path.GetDirectoryName(f.Path) ?? _folder);
            return new Item(f, System.IO.Path.GetFileName(f.Path), relative == "." ? Loc.T("del.inFolder") : relative,
                HistoryWindow.DayLabel(f.Newest.Time) + ", " + f.Newest.Time.ToString("t", Loc.Culture),
                Loc.Plural("del.versions", f.Versions), FileNode.IconFor(f.Path, false));
        }).ToList();
        FileList.ItemsSource = items;
        Header.Subtitle = Loc.Plural("del.subtitle", items.Count);
        bool empty = items.Count == 0;
        EmptyState.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
        FileList.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
        EmptyText.Text = Loc.T(LocalHistory.Enabled ? "del.empty.text" : "hist.off.text");
        if (!empty) FileList.SelectedIndex = 0;
        UpdateButtons();
    }

    private void FileList_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateButtons();

    private void UpdateButtons()
    {
        int n = FileList.SelectedItems.Count;
        RestoreButton.IsEnabled = n > 0;
        HistoryButton.IsEnabled = n == 1;
        RestoreButton.Content = n > 1 ? Loc.T("del.restore.many", n) : Loc.T("del.restore");
    }

    private async void Restore_Click(object sender, RoutedEventArgs e)
    {
        var items = FileList.SelectedItems.Cast<Item>().ToList();
        if (items.Count == 0) return;
        var failed = new List<string>();
        int done = 0;
        foreach (var item in items)
        {
            try
            {
                await Task.Run(() => LocalHistory.WriteToDisk(item.Path, item.File.Newest));
                done++;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                failed.Add(item.Name + ": " + ex.Message);
            }
        }
        Restored += done;
        if (failed.Count > 0)
            GlassMessageBox.Show(this, string.Join("\n", failed), Loc.T("del.title"), MessageBoxButton.OK, MessageBoxImage.Error);
        await LoadAsync();
        Footer.Text = done == 1 ? Loc.T("del.restoredFile", items[0].Name) : Loc.Plural("del.restored", done);
    }

    private async void History_Click(object sender, RoutedEventArgs e) => await ShowHistoryAsync();

    private async void FileList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left && FileList.SelectedItems.Count == 1) await ShowHistoryAsync();
    }

    /// <summary>The history of one deleted file: any of its versions can be compared and restored there.</summary>
    private async Task ShowHistoryAsync()
    {
        if (FileList.SelectedItem is not Item item) return;
        new HistoryWindow(item.Path, _host) { Owner = this }.ShowDialog();
        if (File.Exists(item.Path))
        {
            Restored++;
            await LoadAsync();
            Footer.Text = Loc.T("del.restoredFile", item.Name);
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
