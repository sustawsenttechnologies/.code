using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Windows.Data;
using System.Windows.Markup;
using Microsoft.Win32;

namespace Code18.Branding;

/// <summary>A user-interface language. Overlays (regional variants) store only what differs from their base.</summary>
public sealed record LanguageInfo(string Code, string NativeName, string EnglishName, string? Base = null)
{
    public bool IsOverlay => Base is not null;
    public override string ToString() => NativeName;
}

/// <summary>Every language .code 18 can be displayed in. en-US is built in; the others are language packs.</summary>
public static class LanguageCatalog
{
    public const string Default = "en-US";

    public static IReadOnlyList<LanguageInfo> All { get; } =
    [
        new("en-US", "English (United States)", "English (United States)"),
        new("en-GB", "English (United Kingdom)", "English (United Kingdom)", "en-US"),
        new("pl-PL", "Polski", "Polish"),
        new("de-DE", "Deutsch (Deutschland)", "German (Germany)"),
        new("de-CH", "Deutsch (Schweiz)", "German (Switzerland)", "de-DE"),
        new("fr-FR", "Français (France)", "French (France)"),
        new("fr-CH", "Français (Suisse)", "French (Switzerland)", "fr-FR"),
        new("it-IT", "Italiano (Italia)", "Italian (Italy)"),
        new("it-CH", "Italiano (Svizzera)", "Italian (Switzerland)", "it-IT"),
        new("es-ES", "Español (España)", "Spanish (Spain)"),
        new("es-MX", "Español (México)", "Spanish (Mexico)", "es-ES"),
        new("pt-BR", "Português (Brasil)", "Portuguese (Brazil)"),
        new("pt-PT", "Português (Portugal)", "Portuguese (Portugal)", "pt-BR"),
        new("nl-NL", "Nederlands", "Dutch"),
        new("sv-SE", "Svenska", "Swedish"),
        new("nb-NO", "Norsk bokmål", "Norwegian Bokmål"),
        new("da-DK", "Dansk", "Danish"),
        new("fi-FI", "Suomi", "Finnish"),
        new("cs-CZ", "Čeština", "Czech"),
        new("sk-SK", "Slovenčina", "Slovak"),
        new("hu-HU", "Magyar", "Hungarian"),
        new("ro-RO", "Română", "Romanian"),
        new("lt-LT", "Lietuvių", "Lithuanian"),
        new("ru-RU", "Русский", "Russian"),
        new("uk-UA", "Українська", "Ukrainian"),
        new("tr-TR", "Türkçe", "Turkish"),
        new("ja-JP", "日本語", "Japanese"),
        new("zh-CN", "中文（简体）", "Chinese (Simplified)"),
        new("ko-KR", "한국어", "Korean"),
    ];

    /// <summary>Languages that ship with a pack in this version (the rest of <see cref="All"/> is planned).</summary>
    public static IReadOnlySet<string> Translated { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "en-US", "en-GB", "pl-PL", "de-DE", "de-CH", "fr-FR", "fr-CH", "it-IT", "es-ES", "es-MX",
        "pt-BR", "pt-PT", "nl-NL", "ru-RU", "tr-TR", "ja-JP", "zh-CN", "ko-KR", "sv-SE", "nb-NO", "da-DK",
    };

    /// <summary>Packs that cover the menus, Setup and Settings; the rest of their texts is English.</summary>
    public static IReadOnlySet<string> Partial { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "sv-SE", "nb-NO", "da-DK" };

    public static bool IsTranslated(string code) => Translated.Contains(code);

    public static bool IsPartial(string code) => Partial.Contains(code);

    public static LanguageInfo? Get(string? code) =>
        code is null ? null : All.FirstOrDefault(l => l.Code.Equals(code, StringComparison.OrdinalIgnoreCase));

    /// <summary>The catalogue language closest to a Windows culture (exact, then same language, then en-US).</summary>
    public static string BestMatch(CultureInfo culture, IEnumerable<string> available)
    {
        var list = available.ToList();
        string? exact = list.FirstOrDefault(c => c.Equals(culture.Name, StringComparison.OrdinalIgnoreCase));
        if (exact is not null) return exact;
        string lang = culture.TwoLetterISOLanguageName;
        if (lang == "no" || lang == "nn") lang = "nb";
        // Prefer the full translation of the language over a regional overlay of it.
        return list.Where(c => c.StartsWith(lang + "-", StringComparison.OrdinalIgnoreCase))
                   .OrderBy(c => Get(c)?.IsOverlay == true ? 1 : 0).FirstOrDefault() ?? Default;
    }
}

/// <summary>
/// Localized strings with live switching. XAML binds through <see cref="TrExtension"/> ({b:Tr key}); code calls <see cref="T(string)"/>.
/// Lookup order: the selected pack, its base pack (for regional overlays, with the overlay's spelling rules applied),
/// then the built-in English (United States) table.
/// </summary>
public sealed class Loc : INotifyPropertyChanged
{
    // Static initializers run in declaration order: folders and assemblies, then the master table, then Instance.

    /// <summary>Folders searched for language packs (&lt;code&gt;.json).</summary>
    public static List<string> SearchDirectories { get; } = DefaultDirectories();

    /// <summary>Assemblies that embed packs as "Code18.Strings.&lt;code&gt;.json" (Setup embeds all of them).</summary>
    public static List<Assembly> ResourceAssemblies { get; } = [typeof(Loc).Assembly];

    public static event Action? LanguageChanged;
    public event PropertyChangedEventHandler? PropertyChanged;

    private static readonly IReadOnlyDictionary<string, string> Master = ParsePack(ReadEmbedded(LanguageCatalog.Default) ?? "{}").Strings;
    private IReadOnlyDictionary<string, string> _strings = Master;

    public static Loc Instance { get; } = new();

    public static string Language { get; private set; } = LanguageCatalog.Default;
    public static CultureInfo Culture { get; private set; } = CultureInfo.GetCultureInfo(LanguageCatalog.Default);

    public string this[string key] => _strings.TryGetValue(key, out var s) ? s : Master.TryGetValue(key, out var m) ? m : key;

    public static string T(string key) => Instance[key];

    public static string T(string key, params object?[] args)
    {
        try { return string.Format(Culture, Instance[key], args); }
        catch (FormatException) { return Instance[key]; }
    }

    /// <summary>Count-dependent text: looks up key.one / key.few / key.many / key.other by the language's plural rule.</summary>
    public static string Plural(string key, long n, params object?[] args)
    {
        string category = PluralCategory(Language, n);
        string full = key + "." + category;
        string text = Instance._strings.ContainsKey(full) || Master.ContainsKey(full) ? Instance[full] : Instance[key + ".other"];
        try { return string.Format(Culture, text, [n, .. args]); }
        catch (FormatException) { return text; }
    }

    /// <summary>A date in words in the display language, without the day of the week.</summary>
    public static string LongDate(DateTime date) =>
        date.ToString(System.Text.RegularExpressions.Regex.Replace(Culture.DateTimeFormat.LongDatePattern, @"\s*,?\s*dddd\s*,?\s*", " ").Trim(), Culture);

    /// <summary>"850 MB", "1,6 GB" (decimal separator of the current language).</summary>
    public static string Size(long bytes) => bytes switch
    {
        <= 0 => "0 KB",
        < 1024 * 1024 => string.Format(Culture, "{0:0} KB", Math.Max(1, bytes / 1024.0)),
        < 1024L * 1024 * 1024 => string.Format(Culture, "{0:0} MB", bytes / 1048576.0),
        _ => string.Format(Culture, "{0:0.0} GB", bytes / 1073741824.0),
    };

    public static bool Has(string key) => Instance._strings.ContainsKey(key) || Master.ContainsKey(key);

    public static void SetLanguage(string? code)
    {
        var info = LanguageCatalog.Get(code) ?? LanguageCatalog.Get(LanguageCatalog.Default)!;
        var strings = Resolve(info.Code, depth: 0) ?? new Dictionary<string, string>(Master);
        Language = info.Code;
        try { Culture = CultureInfo.GetCultureInfo(info.Code); }
        catch (CultureNotFoundException) { Culture = CultureInfo.InvariantCulture; }
        Instance._strings = strings;
        Instance.PropertyChanged?.Invoke(Instance, new PropertyChangedEventArgs(Binding.IndexerName));
        LanguageChanged?.Invoke();
    }

    /// <summary>Languages that can be shown right now (en-US plus every pack found).</summary>
    public static IReadOnlyList<LanguageInfo> Available() =>
        LanguageCatalog.All.Where(l => l.Code == LanguageCatalog.Default || FindPack(l.Code) is not null).ToList();

    /// <summary>Raw JSON of a pack from the search folders or embedded resources, or null.</summary>
    public static string? FindPack(string code)
    {
        foreach (string dir in SearchDirectories)
        {
            string path = Path.Combine(dir, code + ".json");
            if (File.Exists(path))
            {
                try { return File.ReadAllText(path); }
                catch (IOException) { }
            }
        }
        return ReadEmbedded(code);
    }

    /// <summary>Size in bytes of the pack as shipped (embedded resource or file), or 0.</summary>
    public static long PackSize(string code)
    {
        foreach (var asm in ResourceAssemblies)
        {
            using var s = asm.GetManifestResourceStream($"Code18.Strings.{code}.json");
            if (s is not null) return s.Length;
        }
        foreach (string dir in SearchDirectories)
        {
            var f = new FileInfo(Path.Combine(dir, code + ".json"));
            if (f.Exists) return f.Length;
        }
        return 0;
    }

    // ---------------------------------------------------------------- persistence

    private const string SettingsKey = Code18.Toolchains.Edition.RegistryPath;

    /// <summary>Language chosen in Setup or in the IDE settings (HKCU\Software\code18-lts\Language), or null.</summary>
    public static string? SavedLanguage
    {
        get
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(SettingsKey);
                return key?.GetValue("Language") as string;
            }
            catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException) { return null; }
        }
        set
        {
            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(SettingsKey);
                if (value is null) key.DeleteValue("Language", throwOnMissingValue: false);
                else key.SetValue("Language", value);
            }
            catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException) { }
        }
    }

    /// <summary>Applies the saved language, or the closest match to the Windows display language.</summary>
    public static void ApplySavedOrSystem()
    {
        string? saved = SavedLanguage;
        if (saved is not null && (saved == LanguageCatalog.Default || FindPack(saved) is not null))
        {
            SetLanguage(saved);
            return;
        }
        SetLanguage(LanguageCatalog.BestMatch(CultureInfo.CurrentUICulture, Available().Select(l => l.Code)));
    }

    // ---------------------------------------------------------------- loading

    private sealed record Pack(IReadOnlyDictionary<string, string> Strings, string? Base, IReadOnlyList<(string From, string To)> Replace);

    private static Dictionary<string, string>? Resolve(string code, int depth)
    {
        if (code == LanguageCatalog.Default) return new Dictionary<string, string>(Master);
        if (depth > 3 || FindPack(code) is not { } json) return null;
        Pack pack;
        try { pack = ParsePack(json); }
        catch (JsonException) { return null; }

        string? baseCode = pack.Base ?? LanguageCatalog.Get(code)?.Base;
        var result = baseCode is null ? new Dictionary<string, string>(Master) : Resolve(baseCode, depth + 1) ?? new Dictionary<string, string>(Master);
        if (pack.Replace.Count > 0)
        {
            foreach (string key in result.Keys.ToList())
            {
                string value = result[key];
                foreach (var (from, to) in pack.Replace) value = value.Replace(from, to, StringComparison.Ordinal);
                result[key] = value;
            }
        }
        // A pack file from an older installed copy lacks newer keys: the embedded pack of the same language fills them
        // in before the file's own strings, so a new Setup never falls back to English for them.
        if (ReadEmbedded(code) is { } embedded && embedded != json)
        {
            try { foreach (var (k, v) in ParsePack(embedded).Strings) result[k] = v; }
            catch (JsonException) { }
        }
        foreach (var (k, v) in pack.Strings) result[k] = v;
        return result;
    }

    private static Pack ParsePack(string json)
    {
        using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        var root = doc.RootElement;
        var strings = new Dictionary<string, string>(StringComparer.Ordinal);
        if (root.TryGetProperty("strings", out var s))
            foreach (var p in s.EnumerateObject())
                if (p.Value.ValueKind == JsonValueKind.String) strings[p.Name] = p.Value.GetString()!;
        string? baseCode = null;
        var replace = new List<(string, string)>();
        if (root.TryGetProperty("meta", out var meta))
        {
            if (meta.TryGetProperty("base", out var b) && b.ValueKind == JsonValueKind.String) baseCode = b.GetString();
            if (meta.TryGetProperty("replace", out var r) && r.ValueKind == JsonValueKind.Object)
                foreach (var p in r.EnumerateObject()) replace.Add((p.Name, p.Value.GetString() ?? ""));
        }
        return new Pack(strings, baseCode, replace);
    }

    private static string? ReadEmbedded(string code)
    {
        foreach (var asm in ResourceAssemblies)
        {
            using var s = asm.GetManifestResourceStream($"Code18.Strings.{code}.json");
            if (s is null) continue;
            using var reader = new StreamReader(s);
            return reader.ReadToEnd();
        }
        return null;
    }

    private static List<string> DefaultDirectories()
    {
        var dirs = new List<string>
        {
            Path.Combine(AppContext.BaseDirectory, "Languages"),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "Languages")),
        };
        foreach (var hive in new[] { Registry.CurrentUser, Registry.LocalMachine })
        {
            try
            {
                using var key = hive.OpenSubKey(Code18.Toolchains.Edition.SetupStatePath);
                if (key?.GetValue("InstallDir") is string dir) dirs.Add(Path.Combine(dir, "Languages"));
            }
            catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException) { }
        }
        return dirs.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    // ---------------------------------------------------------------- plural rules (CLDR, integers only)

    public static string PluralCategory(string language, long n)
    {
        long n10 = n % 10, n100 = n % 100;
        return language[..2] switch
        {
            "pl" => n == 1 ? "one" : n10 is >= 2 and <= 4 && n100 is not (>= 12 and <= 14) ? "few" : "many",
            "ru" or "uk" => n10 == 1 && n100 != 11 ? "one" : n10 is >= 2 and <= 4 && n100 is not (>= 12 and <= 14) ? "few" : "many",
            "cs" or "sk" => n == 1 ? "one" : n is >= 2 and <= 4 ? "few" : "other",
            "lt" => n10 == 1 && n100 is not (>= 11 and <= 19) ? "one" : n10 is >= 2 and <= 9 && n100 is not (>= 11 and <= 19) ? "few" : "other",
            "ro" => n == 1 ? "one" : n == 0 || n100 is >= 2 and <= 19 ? "few" : "other",
            "fr" or "pt" => n is 0 or 1 ? "one" : "other",
            "ja" or "zh" or "ko" => "other",
            _ => n == 1 ? "one" : "other",
        };
    }
}

/// <summary>XAML: Text="{b:Tr setup.install}". Updates when the language changes.</summary>
[MarkupExtensionReturnType(typeof(object))]
public sealed class TrExtension : MarkupExtension
{
    public TrExtension() { }
    public TrExtension(string key) => Key = key;

    [ConstructorArgument("key")]
    public string Key { get; set; } = "";

    public override object ProvideValue(IServiceProvider serviceProvider) =>
        new Binding($"[{Key}]") { Source = Loc.Instance, Mode = BindingMode.OneWay }.ProvideValue(serviceProvider);
}
