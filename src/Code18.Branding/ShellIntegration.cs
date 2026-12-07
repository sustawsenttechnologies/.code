using Microsoft.Win32;

namespace Code18.Branding;

/// <summary>
/// .code 18 in Windows Explorer: "Open with" for every developer file type (<see cref="DevFileTypes"/>) and the
/// "Open in .code 18" command, with the .code 18 icon, on those files, on folders and on the background of a folder.
/// Nothing here becomes the default program of a file type; Setup writes it, the IDE keeps the command text in the
/// display language, and Repair puts it back when something is missing.
/// </summary>
public static class ShellIntegration
{
    /// <summary>One file type for every developer file: shown in "Open with", never set as the default.</summary>
    public const string ProgId = "Code18.DevFile";
    private const string Verb = "Code18.Open";
    private const string StateKey = @"Software\code18\Shell";
    private static readonly string[] FolderKeys = [@"Directory\shell\", @"Directory\Background\shell\"];

    /// <summary>"Open in .code 18" in every language of <see cref="LanguageCatalog"/>, the planned ones included.</summary>
    private static readonly Dictionary<string, string> OpenIn = new(StringComparer.OrdinalIgnoreCase)
    {
        ["en"] = "Open in .code 18",
        ["pl"] = "Otwórz w .code 18",
        ["de"] = "In .code 18 öffnen",
        ["fr"] = "Ouvrir dans .code 18",
        ["it"] = "Apri in .code 18",
        ["es"] = "Abrir en .code 18",
        ["pt"] = "Abrir no .code 18",
        ["nl"] = "Openen in .code 18",
        ["sv"] = "Öppna i .code 18",
        ["nb"] = "Åpne i .code 18",
        ["da"] = "Åbn i .code 18",
        ["fi"] = "Avaa sovelluksessa .code 18",
        ["cs"] = "Otevřít v .code 18",
        ["sk"] = "Otvoriť v .code 18",
        ["hu"] = "Megnyitás ezzel: .code 18",
        ["ro"] = "Deschide în .code 18",
        ["lt"] = "Atidaryti su .code 18",
        ["ru"] = "Открыть в .code 18",
        ["uk"] = "Відкрити в .code 18",
        ["tr"] = ".code 18 ile aç",
        ["ja"] = ".code 18 で開く",
        ["zh"] = "在 .code 18 中打开",
        ["ko"] = ".code 18에서 열기",
    };

    /// <summary>The command text in a language (regional variants use their language, unknown ones English).</summary>
    public static string OpenInText(string? language)
    {
        string code = (language ?? "en").Split('-')[0];
        return OpenIn.TryGetValue(code, out var text) ? text : OpenIn["en"];
    }

    /// <summary>Types without their own .code 18 type (those with a language logo are registered by Setup itself).</summary>
    private static IEnumerable<(string Ext, string Language, string Editor, string Kind)> OpenWithTypes() =>
        DevFileTypes.All.Where(t => Logos.KeyForFile("x" + t.Ext) is null);

    private static IEnumerable<string> VerbKeys() =>
        FolderKeys.Select(k => k + Verb).Concat(DevFileTypes.All.Select(t => $@"SystemFileAssociations\{t.Ext}\shell\{Verb}"));

    /// <summary>Writes everything under <paramref name="root"/>\Software\Classes (HKCU or HKLM).</summary>
    public static void Register(RegistryKey root, string ideExe, string language, string description)
    {
        using var classes = root.CreateSubKey(@"Software\Classes");
        using (var p = classes.CreateSubKey(ProgId))
        {
            p.SetValue("", description);
            p.SetValue("FriendlyTypeName", description);
            using (var icon = p.CreateSubKey("DefaultIcon")) icon.SetValue("", $"\"{ideExe}\",0");
            using (var app = p.CreateSubKey("Application")) app.SetValue("ApplicationName", ".code 18");
            using var cmd = p.CreateSubKey(@"shell\open\command");
            cmd.SetValue("", $"\"{ideExe}\" \"%1\"");
        }
        foreach (var t in OpenWithTypes())
        {
            using var owp = classes.CreateSubKey(t.Ext + @"\OpenWithProgids");
            owp.SetValue(ProgId, Array.Empty<byte>(), RegistryValueKind.None);
        }
        using (var app = classes.CreateSubKey(@"Applications\Code18.IDE.exe\SupportedTypes"))
            foreach (var t in DevFileTypes.All) app.SetValue(t.Ext, "");
        WriteVerbs(classes, ideExe, OpenInText(language));
        SaveLanguage(root, language);
    }

    private static void WriteVerbs(RegistryKey classes, string ideExe, string text)
    {
        foreach (string key in VerbKeys())
        {
            bool background = key.StartsWith(@"Directory\Background", StringComparison.Ordinal);
            using var verb = classes.CreateSubKey(key);
            verb.SetValue("MUIVerb", text);
            verb.SetValue("Icon", $"\"{ideExe}\",0");
            using var cmd = verb.CreateSubKey("command");
            cmd.SetValue("", $"\"{ideExe}\" \"{(background ? "%V" : "%1")}\"");
        }
    }

    /// <summary>True when the folder commands, the file commands and "Open with" all point to <paramref name="ideExe"/>.</summary>
    public static bool IsRegistered(RegistryKey root, string ideExe)
    {
        using var classes = root.OpenSubKey(@"Software\Classes");
        if (classes is null) return false;
        using (var p = classes.OpenSubKey(ProgId + @"\shell\open\command"))
            if (p?.GetValue("") is not string open || !open.Contains(ideExe, StringComparison.OrdinalIgnoreCase)) return false;
        foreach (string key in VerbKeys())
        {
            using var cmd = classes.OpenSubKey(key + @"\command");
            if (cmd?.GetValue("") is not string c || !c.Contains(ideExe, StringComparison.OrdinalIgnoreCase)) return false;
        }
        foreach (var t in OpenWithTypes())
        {
            using var owp = classes.OpenSubKey(t.Ext + @"\OpenWithProgids");
            if (owp is null || !owp.GetValueNames().Contains(ProgId)) return false;
        }
        return true;
    }

    /// <summary>
    /// Called by the IDE at start-up: when the display language changed, the command text follows it. A per-user
    /// installation is updated in place; for an installation for all users the text is written for this user (HKCU).
    /// </summary>
    public static void UpdateLanguage(string ideExe, string language)
    {
        using (var state = Registry.CurrentUser.OpenSubKey(StateKey))
            if (state?.GetValue("Language") is string saved && saved.Equals(language, StringComparison.OrdinalIgnoreCase)) return;
        using (var machine = Registry.LocalMachine.OpenSubKey($@"Software\Classes\{FolderKeys[0]}{Verb}\command"))
        using (var user = Registry.CurrentUser.OpenSubKey($@"Software\Classes\{FolderKeys[0]}{Verb}\command"))
            if (machine is null && user is null) return;   // not registered (development build or the Redistributable)
        using var classes = Registry.CurrentUser.CreateSubKey(@"Software\Classes");
        WriteVerbs(classes, ideExe, OpenInText(language));
        SaveLanguage(Registry.CurrentUser, language);
    }

    private static void SaveLanguage(RegistryKey root, string language)
    {
        if (root != Registry.CurrentUser) return;
        using var state = root.CreateSubKey(StateKey);
        state.SetValue("Language", language);
    }

    /// <summary>Removes everything <see cref="Register"/> and <see cref="UpdateLanguage"/> wrote under <paramref name="root"/>.</summary>
    public static void Unregister(RegistryKey root)
    {
        using var classes = root.OpenSubKey(@"Software\Classes", writable: true);
        if (classes is null) return;
        foreach (string key in VerbKeys()) classes.DeleteSubKeyTree(key, false);
        foreach (var t in DevFileTypes.All)
        {
            using (var owp = classes.OpenSubKey(t.Ext + @"\OpenWithProgids", writable: true)) owp?.DeleteValue(ProgId, false);
            using (var e = classes.OpenSubKey(t.Ext, writable: true))
                if (e?.GetValue("") is string current && current == ProgId) e.DeleteValue("", false);
            DeleteIfEmpty(classes, t.Ext + @"\OpenWithProgids");
            DeleteIfEmpty(classes, t.Ext);
            DeleteIfEmpty(classes, $@"SystemFileAssociations\{t.Ext}\shell");
            DeleteIfEmpty(classes, $@"SystemFileAssociations\{t.Ext}");
        }
        foreach (string parent in new[] { @"Directory\Background\shell", @"Directory\Background", @"Directory\shell", "Directory", "SystemFileAssociations" })
            DeleteIfEmpty(classes, parent);
        classes.DeleteSubKeyTree(ProgId, false);
        root.DeleteSubKeyTree(StateKey, false);
    }

    private static void DeleteIfEmpty(RegistryKey classes, string key)
    {
        using (var k = classes.OpenSubKey(key))
            if (k is null || k.SubKeyCount > 0 || k.ValueCount > 0) return;
        try { classes.DeleteSubKey(key, false); }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or InvalidOperationException) { }
    }
}
