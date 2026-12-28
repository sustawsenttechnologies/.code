using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Code18.Branding;
using Code18.IDE.Extensions;
using Code18.IDE.Models;
using Code18.Toolchains;
using Code18.Toolchains.Extensions;
using Microsoft.Win32;

namespace Code18.IDE.Views;

/// <summary>One row: an extension of the list, an installed one, or both.</summary>
public sealed class ExtensionItem : Observable
{
    private ImageSource? _logo;
    private string _status = "";
    private Brush _statusBrush = Brushes.Gray;

    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Description { get; init; }
    public required string Publisher { get; init; }
    public required string Category { get; init; }
    public required IReadOnlyList<string> Tags { get; init; }
    /// <summary>Made only for .code 18 LTS.</summary>
    public bool LtsOnly { get; init; }
    public ExtensionEntry? Entry { get; init; }
    public ExtensionStore.Installed? Installed { get; init; }
    public ExtensionRelease? Update { get; init; }
    public string PublisherText => "  " + Publisher;
    public ImageSource? Logo { get => _logo; set => Set(ref _logo, value); }
    public string Status { get => _status; set => Set(ref _status, value); }
    public Brush StatusBrush { get => _statusBrush; set => Set(ref _statusBrush, value); }
}

/// <summary>
/// Extensions (menu bar, or Ctrl+Shift+X): the extensions of the community list and the installed ones, with search and
/// filters. Installs from the list (SHA-256 checked) or from a file after showing what the extension may do.
/// </summary>
public partial class ExtensionsDialog : Window
{
    private static readonly HttpClient Http = ExtensionStore.CreateClient();
    private static readonly Brush Good = Frozen(0x2E, 0x7D, 0x32), Attention = Frozen(0x8A, 0x5A, 0x00), Quiet = Frozen(0x6B, 0x7A, 0x8C);

    private readonly CancellationTokenSource _closing = new();
    private List<ExtensionEntry> _entries = [];
    private List<ExtensionItem> _items = [];
    private List<string> _categories = [];
    private bool _busy;
    private bool _filling;

    public ExtensionsDialog()
    {
        InitializeComponent();
        GlassChrome.Apply(this);
        _filling = true;
        Filter.ItemsSource = new[] { "all", "installed", "updates", "available" }.Select(k => Loc.T("ide.extensions." + k)).Append(Loc.T("ide.lts.ext.only")).ToList();
        Filter.SelectedIndex = 0;
        CategoryFilter.ItemsSource = new[] { Loc.T("ide.ext.allCategories") };
        CategoryFilter.SelectedIndex = 0;
        _filling = false;
        Loaded += async (_, _) =>
        {
            SearchBox.Focus();
            Rebuild(null);          // what is installed shows at once, the list follows
            await RefreshAsync(false);
        };
        Closed += (_, _) => _closing.Cancel();
    }

    private static Brush Frozen(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }

    // ================================================================== list

    private async Task RefreshAsync(bool refresh)
    {
        CountText.Text = Loc.T("ide.ext.loading");
        try
        {
            var (entries, failed) = await ExtensionStore.ListAsync(Http, refresh, _closing.Token);
            _entries = entries;
            Rebuild((ExtensionList.SelectedItem as ExtensionItem)?.Id);
            if (failed.Count == ExtensionStore.Sources().Count) CountText.Text = Loc.T("ide.ext.offline");
        }
        catch (OperationCanceledException) { }
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e)
    {
        if (!_busy) await RefreshAsync(true);
    }

    /// <summary>Name or description of a list entry in the display language, its base language, then English.</summary>
    private static string Localized(ExtensionEntry e, string key, string fallback)
    {
        foreach (string name in new[] { Loc.Language, LanguageCatalog.Get(Loc.Language)?.Base ?? "", Loc.Language.Split('-')[0] })
            if (e.Texts?.FirstOrDefault(t => t.Key.Equals(name, StringComparison.OrdinalIgnoreCase)).Value is { } texts && texts.TryGetValue(key, out var text) && text.Length > 0) return text;
        return fallback;
    }

    private static string CategoryText(string category) =>
        ExtensionRules.Categories.Contains(category) ? Loc.T("ide.ext.category." + category.ToLowerInvariant().Replace(' ', '-')) : Loc.T("ide.ext.category.other");

    private static bool IsLtsOnly(ExtensionManifest? m) => m?.Permissions?.Contains(ExtensionRules.LtsOnly) == true;

    private static List<string> TagsOf(bool ltsOnly, string category, string[]? tags) =>
        [.. ltsOnly ? new[] { Loc.T("ide.lts.ext.only") } : [], CategoryText(category), .. tags ?? []];

    private void Rebuild(string? select)
    {
        var installed = ExtensionStore.Load();
        var logos = _items.Where(i => i.Logo is not null).GroupBy(i => i.Id).ToDictionary(g => g.Key, g => g.First().Logo);
        var items = new List<ExtensionItem>();
        foreach (string id in _entries.Select(e => e.Id).Concat(installed.Select(i => i.Id)).Distinct())
        {
            var entry = _entries.FirstOrDefault(e => e.Id == id);
            var record = installed.FirstOrDefault(i => i.Id == id);
            var manifest = record is null ? null : ExtensionStore.ManifestOf(record);
            ExtensionItem item;
            if (entry is not null)
            {
                item = new ExtensionItem
                {
                    Id = id, Entry = entry, Installed = record, Update = record is null ? null : ExtensionStore.UpdateFor(record, entry),
                    Name = Localized(entry, "name", entry.Name), Description = Localized(entry, "description", entry.Description), Publisher = entry.Publisher,
                    Category = entry.Category, LtsOnly = entry.Edition == Edition.ShortName, Tags = TagsOf(entry.Edition == Edition.ShortName, entry.Category, entry.Tags),
                };
            }
            else
            {
                var texts = manifest is null ? new ExtensionTexts() : ExtensionTexts.Load(record!.Directory, manifest);
                item = new ExtensionItem
                {
                    Id = id, Installed = record, Name = texts.All.GetValueOrDefault("name", manifest?.Name ?? record!.Name), Publisher = manifest?.Publisher ?? "",
                    Description = manifest is null ? Loc.T("ide.ext.broken", record!.Name) : texts.All.GetValueOrDefault("description", manifest.Description),
                    Category = manifest?.Category ?? "Other", LtsOnly = IsLtsOnly(manifest), Tags = TagsOf(IsLtsOnly(manifest), manifest?.Category ?? "Other", manifest?.Tags),
                };
            }
            (item.Status, item.StatusBrush) = record is null ? (Loc.T("ide.ext.notInstalled"), Quiet)
                : manifest is null ? (Loc.T("ide.ext.damaged"), Attention)
                : item.Update is { } u ? (Loc.T("ide.ext.updateTo", u.Version), Attention)
                : record.Enabled ? (Loc.T("ide.ext.on", record.Version), Good) : (Loc.T("ide.ext.off", record.Version), Quiet);
            item.Logo = logos.GetValueOrDefault(id);
            if (item.Logo is null) _ = LoadLogoAsync(item, manifest);
            items.Add(item);
        }
        _items = [.. items.OrderBy(i => i.Name, StringComparer.CurrentCultureIgnoreCase)];

        _filling = true;
        string? kept = CategoryFilter.SelectedIndex > 0 ? _categories.ElementAtOrDefault(CategoryFilter.SelectedIndex - 1) : null;
        _categories = [.. _items.Select(i => i.Category).Distinct().OrderBy(CategoryText, StringComparer.CurrentCulture)];
        CategoryFilter.ItemsSource = _categories.Select(CategoryText).Prepend(Loc.T("ide.ext.allCategories")).ToList();
        CategoryFilter.SelectedIndex = kept is null ? 0 : _categories.IndexOf(kept) + 1;
        _filling = false;
        ApplyFilter(select);
        CountText.Text = Loc.T("ide.extensions.count", installed.Count);
    }

    private async Task LoadLogoAsync(ExtensionItem item, ExtensionManifest? manifest)
    {
        item.Logo = (ImageSource)FindResource("Icon.Settings");
        byte[]? bytes = null;
        try
        {
            if (item.Installed is { } i && ExtensionRules.Inside(manifest?.Logo) is { } logo)
                bytes = await File.ReadAllBytesAsync(Path.Combine(i.Directory, logo.Replace('/', Path.DirectorySeparatorChar)), _closing.Token);
            else if (item.Entry is { } entry) bytes = await ExtensionStore.LogoAsync(Http, entry, _closing.Token);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or OperationCanceledException) { }
        if (Picture(bytes) is { } picture) item.Logo = picture;
    }

    private static ImageSource? Picture(byte[]? bytes)
    {
        if (bytes is null || bytes.Length > ExtensionRules.MaxLogo) return null;
        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.StreamSource = new MemoryStream(bytes);
            image.DecodePixelWidth = 128;
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception ex) when (ex is NotSupportedException or IOException or FileFormatException or ArgumentException or OverflowException) { return null; }
    }

    private void Filter_Changed(object sender, EventArgs e)
    {
        if (IsInitialized && !_filling) ApplyFilter((ExtensionList.SelectedItem as ExtensionItem)?.Id);
    }

    private void ApplyFilter(string? select)
    {
        string[] words = SearchBox.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        string? category = CategoryFilter.SelectedIndex > 0 ? _categories.ElementAtOrDefault(CategoryFilter.SelectedIndex - 1) : null;
        var visible = _items.Where(i =>
            (category is null || i.Category == category)
            && Filter.SelectedIndex switch { 1 => i.Installed is not null, 2 => i.Update is not null, 3 => i.Installed is null, 4 => i.LtsOnly, _ => true }
            && words.All(w => i.Name.Contains(w, StringComparison.CurrentCultureIgnoreCase) || i.Description.Contains(w, StringComparison.CurrentCultureIgnoreCase)
                              || i.Publisher.Contains(w, StringComparison.CurrentCultureIgnoreCase) || i.Tags.Any(t => t.Contains(w, StringComparison.CurrentCultureIgnoreCase)))).ToList();
        ExtensionList.ItemsSource = visible;
        ExtensionList.SelectedItem = visible.FirstOrDefault(i => i.Id == select) ?? visible.FirstOrDefault();
        EmptyPanel.Visibility = visible.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        EmptyTitle.Text = Loc.T(_items.Count == 0 ? "ide.extensions.empty" : "ide.ext.noResults");
        EmptyNote.Text = _items.Count == 0 ? Loc.T("ide.extensions.emptyNote") : "";
        UpdateButtons();
    }

    private void List_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateButtons();

    private void UpdateButtons()
    {
        var item = ExtensionList.SelectedItem as ExtensionItem;
        static Visibility Show(bool on) => on ? Visibility.Visible : Visibility.Collapsed;
        InstallButton.Visibility = Show(item is { Installed: null } or { Update: not null });
        InstallButton.Content = Loc.T(item?.Update is null ? "ide.ext.install" : "ide.ext.update");
        RemoveButton.Visibility = Show(item?.Installed is not null);
        ToggleButton.Visibility = Show(item?.Installed is not null);
        ToggleButton.Content = Loc.T(item?.Installed?.Enabled == true ? "ide.ext.turnOff" : "ide.ext.turnOn");
        foreach (var b in new[] { InstallButton, RemoveButton, ToggleButton, FileButton }) b.IsEnabled = !_busy;
    }

    // ================================================================== installing

    /// <summary>What the extension may do, in words; every line is something it cannot do without it.</summary>
    private static string Describe(ExtensionManifest m)
    {
        var lines = new List<string>();
        var permissions = m.Permissions ?? [];
        foreach (string p in new[] { "editor", "project.read", "project.write", "clipboard" })
            if (permissions.Contains(p)) lines.Add(Loc.T("ide.ext.perm." + p));
        var hosts = permissions.Where(p => p.StartsWith("network:", StringComparison.Ordinal)).Select(p => p["network:".Length..]).ToList();
        if (hosts.Contains("*")) lines.Add(Loc.T("ide.ext.perm.network"));
        else if (hosts.Count > 0) lines.Add(Loc.T("ide.ext.perm.networkHosts", string.Join(", ", hosts)));
        var programs = permissions.Where(p => p.StartsWith("run:", StringComparison.Ordinal)).Select(p => p["run:".Length..]).ToList();
        if (programs.Count > 0) lines.Add(Loc.T("ide.ext.perm.run", string.Join(", ", programs)));
        return lines.Count == 0 ? Loc.T("ide.ext.perm.none") : Loc.T("ide.ext.perm.title") + "\n\n" + string.Join("\n", lines.Select(l => "- " + l));
    }

    private static string NameOf(ExtensionPackage p)
    {
        foreach (string name in new[] { Loc.Language, LanguageCatalog.Get(Loc.Language)?.Base ?? "", Loc.Language.Split('-')[0], "en" })
            if (p.Texts.FirstOrDefault(t => t.Key.Equals(name, StringComparison.OrdinalIgnoreCase)).Value?.GetValueOrDefault("name") is { Length: > 0 } text) return text;
        return p.Manifest.Name;
    }

    /// <summary>
    /// Installs a checked package once the user agreed. An update is installed without a question when it asks for
    /// nothing the installed version was not already allowed.
    /// </summary>
    private async Task InstallPackageAsync(ExtensionPackage package, string source)
    {
        var m = package.Manifest;
        var before = ExtensionStore.Find(m.Id);
        bool sameRights = before is not null && before.Source == source && (m.Permissions ?? []).All(p => before.Permissions.Contains(p));
        if (!sameRights)
        {
            string text = Loc.T("ide.ext.confirm", NameOf(package), m.Version, m.Publisher) + "\n\n" + Describe(m)
                          + (source.Length == 0 ? "\n\n" + Loc.T("ide.ext.fileWarning") : "");
            if (GlassMessageBox.Show(this, text, Loc.T("ide.extensions.title"), MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        }
        var record = await Task.Run(() => ExtensionStore.Install(package, source));
        if (before is { Enabled: false } && sameRights) ExtensionStore.SetEnabled(record.Id, false);
    }

    private async Task DoAsync(string id, Func<Task> work)
    {
        if (_busy) return;
        _busy = true;
        UpdateButtons();
        string? problem = null;
        try { await work(); }
        catch (OperationCanceledException) when (_closing.IsCancellationRequested) { return; }
        catch (Exception ex) when (ex is HttpRequestException or IOException or InvalidDataException or JsonException or UnauthorizedAccessException or CryptographicException or OperationCanceledException)
        {
            problem = ex.Message;
        }
        finally { _busy = false; }
        // The menus and panels of the window behind follow at once.
        (Owner as MainWindow)?.LoadExtensions();
        Rebuild(id);
        if (problem is not null)
            GlassMessageBox.Show(this, Loc.T("ide.ext.installFailed") + "\n\n" + problem, Loc.T("ide.extensions.title"), MessageBoxButton.OK, MessageBoxImage.Error);
    }

    private async void Install_Click(object sender, RoutedEventArgs e)
    {
        if (ExtensionList.SelectedItem is not ExtensionItem { Entry: { } entry } item) return;
        await DoAsync(item.Id, async () =>
        {
            CountText.Text = Loc.T("ide.ext.downloading", item.Name);
            var package = await ExtensionStore.FetchAsync(Http, entry, null, _closing.Token);
            try { await InstallPackageAsync(package, entry.Source); }
            finally { File.Delete(package.File); }
        });
    }

    private async void File_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = Loc.T("ide.ext.fileType") + "|*" + ExtensionRules.PackageExtension };
        if (dlg.ShowDialog(this) != true) return;
        string id = "";
        await DoAsync(id, async () =>
        {
            var package = await Task.Run(() => ExtensionRules.Read(dlg.FileName), _closing.Token);
            id = package.Manifest.Id;
            await InstallPackageAsync(package, "");
        });
        if (_items.FirstOrDefault(i => i.Id == id) is { } item) ExtensionList.SelectedItem = item;
    }

    private async void Toggle_Click(object sender, RoutedEventArgs e)
    {
        if (ExtensionList.SelectedItem is not ExtensionItem { Installed: { } record } item) return;
        await DoAsync(item.Id, () =>
        {
            if (!record.Enabled && ExtensionStore.ManifestOf(record) is { } m && (m.Permissions ?? []).Any(p => !record.Permissions.Contains(p)))
            {
                // Its record was rebuilt by Setup's repair: what it may do is asked again.
                if (GlassMessageBox.Show(this, Loc.T("ide.ext.confirm", item.Name, m.Version, m.Publisher) + "\n\n" + Describe(m), Loc.T("ide.extensions.title"),
                        MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return Task.CompletedTask;
                ExtensionStore.Accept(record.Id, m.Permissions ?? []);
            }
            ExtensionStore.SetEnabled(record.Id, !record.Enabled);
            return Task.CompletedTask;
        });
    }

    private async void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (ExtensionList.SelectedItem is not ExtensionItem { Installed: { } record } item) return;
        if (GlassMessageBox.Show(this, Loc.T("ide.ext.removeConfirm", item.Name), Loc.T("ide.extensions.title"), MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        await DoAsync(item.Id, () => { ExtensionStore.Uninstall(record.Id); return Task.CompletedTask; });
    }
}
