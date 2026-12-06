using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;
using Code18.Branding;
using Microsoft.Win32;

namespace Code18.IDE.Views;

/// <summary>
/// Translation editor: every interface text next to its English original. Work is kept as a draft in
/// %APPDATA%\code18\Translations and sent for review as a pull request to languages/&lt;code&gt;.json on GitHub.
/// </summary>
public partial class TranslateWindow : Window
{
    public sealed class Row : INotifyPropertyChanged
    {
        private string _translation = "";
        public required string Key { get; init; }
        public required string English { get; init; }
        public required string Original { get; init; }
        /// <summary>The language is finished: its texts can no longer be changed here.</summary>
        public bool Locked { get; init; }
        public string Translation
        {
            get => _translation;
            set
            {
                if (_translation == value) return;
                _translation = value;
                Warning = CheckPlaceholders(English, value);
                PropertyChanged?.Invoke(this, new(nameof(Translation)));
                PropertyChanged?.Invoke(this, new(nameof(Edited)));
                PropertyChanged?.Invoke(this, new(nameof(Warning)));
                Changed?.Invoke();
            }
        }
        public bool Edited => _translation != Original;
        public string Warning { get; private set; } = "";
        public event PropertyChangedEventHandler? PropertyChanged;
        public event Action? Changed;
    }

    /// <summary>A language of the list: its names, how much of it is translated, and whether it is finished.</summary>
    public sealed record LanguageEntry(LanguageInfo Info, string Percent, bool Locked)
    {
        public string Code => Info.Code;
        public string NativeName => Info.NativeName;
        public string EnglishName => Info.EnglishName;
        public string Status => Locked ? Loc.T("tr.finished") : "";
    }

    private static readonly Regex Placeholder = new(@"\{\d+[^{}]*\}", RegexOptions.Compiled);
    private static readonly string DraftFolder =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "code18", "Translations");

    private static TranslateWindow? _open;

    private readonly string _repository;
    private readonly DispatcherTimer _saveTimer = new() { Interval = TimeSpan.FromSeconds(1.2) };
    private List<Row> _rows = [];
    private LanguageEntry? _language;
    private (IReadOnlyDictionary<string, string> Strings, string? Base, IReadOnlyList<(string From, string To)> Replace) _pack;
    private bool _packExists;

    /// <summary>Opens the editor next to the IDE (one at a time); it can be minimized and maximized like the editor.</summary>
    public static void Open(string repository)
    {
        if (_open is not null)
        {
            if (_open.WindowState == WindowState.Minimized) SystemCommands.RestoreWindow(_open);
            _open.Activate();
            return;
        }
        _open = new TranslateWindow(repository) { Owner = Application.Current.MainWindow };
        _open.Closed += (_, _) => _open = null;
        _open.Show();
    }

    public TranslateWindow(string repository)
    {
        _repository = repository;
        InitializeComponent();
        _saveTimer.Tick += (_, _) => { _saveTimer.Stop(); SaveDraft(); };
        var languages = LanguageCatalog.All.Where(l => l.Code != LanguageCatalog.Default)
            .Select(l =>
            {
                var (done, total) = Progress(l.Code, BuildRows(l, withDraft: false, locked: false));
                return new LanguageEntry(l, (total == 0 ? 0 : done * 100 / total) + " %", total > 0 && done >= total);
            }).ToList();
        LangBox.ItemsSource = languages;
        LangBox.SelectedItem = languages.FirstOrDefault(l => l.Code == Loc.Language) ?? languages.First();
        Closing += (_, _) => { if (_saveTimer.IsEnabled) SaveDraft(); };
    }

    /// <summary>
    /// How much of a language is translated, counted over everything of that language: the interface texts and the
    /// Instructions pages, each weighted by the length of its English text. A language at 100 % is finished and closed
    /// for editing.
    /// </summary>
    private static (long Done, long Total) Progress(string code, List<Row> rows)
    {
        long done = rows.Where(r => r.Translation.Length > 0).Sum(r => (long)Math.Max(1, r.English.Length));
        long total = rows.Sum(r => (long)Math.Max(1, r.English.Length));
        var pages = Docs();
        if (pages.TryGetValue("en", out var english))
        {
            pages.TryGetValue(code.Split('-')[0], out var translated);
            foreach (var (page, size) in english)
            {
                total += size;
                if (translated?.ContainsKey(page) == true) done += size;
            }
        }
        return (done, total);
    }

    private static Dictionary<string, Dictionary<string, long>>? _docs;

    /// <summary>Instructions pages (name and length) per language folder, from the index built with the IDE, so it covers
    /// all languages of the repository and not only the installed ones.</summary>
    private static Dictionary<string, Dictionary<string, long>> Docs()
    {
        if (_docs is not null) return _docs;
        _docs = new(StringComparer.OrdinalIgnoreCase);
        using var stream = typeof(TranslateWindow).Assembly.GetManifestResourceStream("Code18.DocsIndex.txt");
        if (stream is null) return _docs;
        foreach (string line in new StreamReader(stream).ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            int slash = line.IndexOfAny(['\\', '/']), bar = line.LastIndexOf('|');
            if (slash <= 0 || bar <= slash) continue;
            string folder = line[..slash], page = line[(slash + 1)..bar];
            if (!_docs.TryGetValue(folder, out var list)) _docs[folder] = list = new(StringComparer.OrdinalIgnoreCase);
            list[page] = long.TryParse(line[(bar + 1)..], out long size) ? size : 1;
        }
        return _docs;
    }

    // ---------------------------------------------------------------- loading

    private static List<Row> BuildRows(LanguageInfo info, bool withDraft, bool locked)
    {
        var resolved = Resolve(info.Code, 0) ?? new Dictionary<string, string>();
        // A draft continues earlier work on top of the shipped pack.
        var draft = withDraft && !locked && File.Exists(DraftPath(info.Code)) ? Loc.ReadPack(File.ReadAllText(DraftPath(info.Code))).Strings : null;
        var categories = Enumerable.Range(0, 200).Select(n => Loc.PluralCategory(info.Code, n)).ToHashSet();
        var english = Loc.English;
        var rows = new List<Row>();
        foreach (var (key, value) in english)
        {
            if (key.EndsWith(".one") && !categories.Contains("one") && english.ContainsKey(key[..^4] + ".other")) continue;
            rows.Add(MakeRow(key, value));
            if (key.EndsWith(".other"))
                foreach (string c in new[] { "few", "many" })
                    if (categories.Contains(c)) rows.Add(MakeRow(key[..^6] + "." + c, value));
        }
        return rows;

        Row MakeRow(string key, string englishText)
        {
            string original = resolved.TryGetValue(key, out var r) ? r : "";
            return new Row { Key = key, English = englishText, Original = original, Locked = locked,
                             Translation = draft is not null && draft.TryGetValue(key, out var d) ? d : original };
        }
    }

    private void LangBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_saveTimer.IsEnabled) { _saveTimer.Stop(); SaveDraft(); }
        if (LangBox.SelectedItem is not LanguageEntry language) return;
        _language = language;
        var info = language.Info;
        string? json = ReadShipped(info.Code);
        _packExists = json is not null;
        _pack = json is null ? (new Dictionary<string, string>(), info.Base, []) : Loc.ReadPack(json);

        _rows = BuildRows(info, withDraft: true, locked: language.Locked);
        foreach (var row in _rows) row.Changed += OnRowChanged;
        var view = CollectionViewSource.GetDefaultView(_rows);
        view.Filter = Matches;
        Rows.ItemsSource = view;
        TargetHeader.Text = $"{info.NativeName}  ·  {info.Code}";
        UpdateProgress();
        SaveFileButton.IsEnabled = SendButton.IsEnabled = !language.Locked;
        DraftText.Text = language.Locked ? Loc.T("tr.locked")
            : _rows.Any(r => r.Edited) ? Loc.T("tr.draft.restored") : Loc.T("tr.draft.none");
    }

    private static string? ReadShipped(string code)
    {
        using var s = typeof(TranslateWindow).Assembly.GetManifestResourceStream($"Code18.Translate.{code}.json");
        if (s is null) return Loc.FindPack(code);
        using var r = new StreamReader(s);
        return r.ReadToEnd();
    }

    /// <summary>Same rules as Loc: base pack, then the replace list, then the pack's own strings.</summary>
    private static Dictionary<string, string>? Resolve(string code, int depth)
    {
        if (code == LanguageCatalog.Default) return new Dictionary<string, string>(Loc.English);
        if (depth > 3 || ReadShipped(code) is not { } json) return null;
        var pack = Loc.ReadPack(json);
        string? baseCode = pack.Base ?? LanguageCatalog.Get(code)?.Base;
        var result = baseCode is null ? new Dictionary<string, string>() : Resolve(baseCode, depth + 1) ?? new();
        foreach (string key in result.Keys.ToList())
            foreach (var (from, to) in pack.Replace) result[key] = result[key].Replace(from, to, StringComparison.Ordinal);
        foreach (var (k, v) in pack.Strings) result[k] = v;
        return result;
    }

    // ---------------------------------------------------------------- filters and progress

    private bool Matches(object o)
    {
        var row = (Row)o;
        if (FilterMissing.IsChecked == true && row.Translation.Length > 0) return false;
        if (FilterEdited.IsChecked == true && !row.Edited) return false;
        if (FilterWarnings.IsChecked == true && row.Warning.Length == 0) return false;
        string q = SearchBox.Text.Trim();
        return q.Length == 0
            || row.Key.Contains(q, StringComparison.OrdinalIgnoreCase)
            || row.English.Contains(q, StringComparison.OrdinalIgnoreCase)
            || row.Translation.Contains(q, StringComparison.OrdinalIgnoreCase);
    }

    private void Search_TextChanged(object sender, TextChangedEventArgs e) => (Rows?.ItemsSource as ICollectionView)?.Refresh();
    private void Filter_Checked(object sender, RoutedEventArgs e) => (Rows?.ItemsSource as ICollectionView)?.Refresh();

    private void OnRowChanged()
    {
        UpdateProgress();
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    private void UpdateProgress()
    {
        int done = _rows.Count(r => r.Translation.Length > 0);
        int edited = _rows.Count(r => r.Edited);
        ProgressText.Text = edited > 0
            ? Loc.T("tr.progress.edited", done, _rows.Count, edited)
            : Loc.T("tr.progress", done, _rows.Count);
        ProgressTrack.ColumnDefinitions[0].Width = new GridLength(done, GridUnitType.Star);
        ProgressTrack.ColumnDefinitions[1].Width = new GridLength(Math.Max(0, _rows.Count - done), GridUnitType.Star);
    }

    private static string CheckPlaceholders(string english, string translation)
    {
        if (translation.Length == 0) return "";
        var want = Placeholder.Matches(english).Select(m => m.Value).Distinct().OrderBy(s => s).ToList();
        var have = Placeholder.Matches(translation).Select(m => m.Value).Distinct().OrderBy(s => s).ToList();
        return want.SequenceEqual(have) ? "" : Loc.T("tr.warn.placeholders", string.Join(" ", want.DefaultIfEmpty("—")));
    }

    // ---------------------------------------------------------------- output

    private static string DraftPath(string code) => Path.Combine(DraftFolder, code + ".json");

    /// <summary>The pack in the format of languages/&lt;code&gt;.json.</summary>
    private string BuildJson()
    {
        var info = _language!.Info;
        bool overlay = _pack.Base is not null || info.Base is not null;
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms, new JsonWriterOptions { Indented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
        {
            w.WriteStartObject();
            w.WriteStartObject("meta");
            w.WriteString("code", info.Code);
            w.WriteString("name", info.NativeName);
            w.WriteString("englishName", info.EnglishName);
            if (overlay)
            {
                w.WriteString("base", _pack.Base ?? info.Base);
                if (_pack.Replace.Count > 0)
                {
                    w.WriteStartObject("replace");
                    foreach (var (from, to) in _pack.Replace) w.WriteString(from, to);
                    w.WriteEndObject();
                }
            }
            w.WriteEndObject();
            w.WriteStartObject("strings");
            foreach (var row in _rows)
            {
                // An overlay keeps only its own strings and the ones changed here.
                bool write = overlay ? _pack.Strings.ContainsKey(row.Key) || row.Edited : row.Translation.Length > 0;
                if (write && row.Translation.Length > 0) w.WriteString(row.Key, row.Translation);
            }
            w.WriteEndObject();
            w.WriteEndObject();
        }
        return System.Text.Encoding.UTF8.GetString(ms.ToArray()).Replace("\r\n", "\n") + "\n";
    }

    private void SaveDraft()
    {
        if (_language is null || _language.Locked) return;
        try
        {
            if (!_rows.Any(r => r.Edited)) { if (File.Exists(DraftPath(_language.Code))) File.Delete(DraftPath(_language.Code)); return; }
            Directory.CreateDirectory(DraftFolder);
            File.WriteAllText(DraftPath(_language.Code), BuildJson());
            DraftText.Text = Loc.T("tr.draft.saved", DateTime.Now.ToString("t", Loc.Culture));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { DraftText.Text = ex.Message; }
    }

    private void SaveFile_Click(object sender, RoutedEventArgs e)
    {
        if (_language is null || _language.Locked) return;
        var dlg = new SaveFileDialog { FileName = _language.Code + ".json", Filter = "JSON (*.json)|*.json" };
        if (dlg.ShowDialog(this) != true) return;
        try { File.WriteAllText(dlg.FileName, BuildJson()); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { GlassMessageBox.Show(this, ex.Message, Title); }
    }

    private void Send_Click(object sender, RoutedEventArgs e)
    {
        if (_language is null || _language.Locked) return;
        SaveDraft();
        Clipboard.SetText(BuildJson());
        int warnings = _rows.Count(r => r.Warning.Length > 0);
        SendText.Text = Loc.T("tr.send.text", $"languages/{_language.Code}.json")
            + (warnings > 0 ? "\n\n" + Loc.T("tr.send.warnings", warnings) : "");
        SendPanel.Visibility = Visibility.Visible;
    }

    private void SendBack_Click(object sender, RoutedEventArgs e) => SendPanel.Visibility = Visibility.Collapsed;

    private void SendOpen_Click(object sender, RoutedEventArgs e)
    {
        if (_language is null || _language.Locked) return;
        // GitHub forks the repository for the translator and opens a pull request; it is reviewed before release.
        string url = _packExists
            ? $"https://github.com/{_repository}/edit/main/languages/{_language.Code}.json"
            : $"https://github.com/{_repository}/new/main/languages?filename={_language.Code}.json";
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch (System.ComponentModel.Win32Exception) { }
        SendPanel.Visibility = Visibility.Collapsed;
    }
}
