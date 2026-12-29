using System.IO;
using Code18.Toolchains;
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
    public const string ProgId = FileTypeOwner.Prefix + "DevFile";
    private const string Verb = FileTypeOwner.Prefix + "Open";
    private const string StateKey = Edition.RegistryPath + @"\Shell";
    private const string AppTypes = @"Applications\" + Edition.IdeFile + @"\SupportedTypes";
    private static readonly string[] FolderKeys = [@"Directory\shell\", @"Directory\Background\shell\"];

    /// <summary>"Open in .code 18" in every language of <see cref="LanguageCatalog"/>, the planned ones included.</summary>
    private static readonly Dictionary<string, string> OpenIn = new(StringComparer.OrdinalIgnoreCase)
    {
        ["en"] = "Open in .code 18 LTS",
        ["pl"] = "Otwórz w .code 18 LTS",
        ["de"] = "In .code 18 LTS öffnen",
        ["fr"] = "Ouvrir dans .code 18 LTS",
        ["it"] = "Apri in .code 18 LTS",
        ["es"] = "Abrir en .code 18 LTS",
        ["pt"] = "Abrir no .code 18 LTS",
        ["nl"] = "Openen in .code 18 LTS",
        ["sv"] = "Öppna i .code 18 LTS",
        ["nb"] = "Åpne i .code 18 LTS",
        ["da"] = "Åbn i .code 18 LTS",
        ["fi"] = "Avaa sovelluksessa .code 18 LTS",
        ["cs"] = "Otevřít v .code 18 LTS",
        ["sk"] = "Otvoriť v .code 18 LTS",
        ["hu"] = "Megnyitás ezzel: .code 18 LTS",
        ["ro"] = "Deschide în .code 18 LTS",
        ["lt"] = "Atidaryti su .code 18 LTS",
        ["ru"] = "Открыть в .code 18 LTS",
        ["uk"] = "Відкрити в .code 18 LTS",
        ["tr"] = ".code 18 LTS ile aç",
        ["ja"] = ".code 18 LTS で開く",
        ["zh"] = "在 .code 18 LTS 中打开",
        ["ko"] = ".code 18 LTS에서 열기",
    };

    /// <summary>The command text in a language (regional variants use their language, unknown ones English).</summary>
    public static string OpenInText(string? language)
    {
        string code = (language ?? "en").Split('-')[0];
        return OpenIn.TryGetValue(code, out var text) ? text : OpenIn["en"];
    }

    /// <summary>Types without their own .code 18 type (those with a logo icon are registered by Setup itself).</summary>
    private static IEnumerable<(string Ext, string Language, string Editor, string Kind)> OpenWithTypes() =>
        DevFileTypes.All.Where(t => Logos.IconKeyFor("x" + t.Ext) is null);

    /// <summary>Extensions that get "Open in .code 18": every developer file type and the .code 18 text format.</summary>
    private static IEnumerable<string> VerbExtensions() => DevFileTypes.All.Select(t => t.Ext).Append(TextExtension);

    private static IEnumerable<string> VerbKeys() =>
        FolderKeys.Select(k => k + Verb).Concat(VerbExtensions().Select(ext => $@"SystemFileAssociations\{ext}\shell\{Verb}"));

    // ------------------------------------------------------------------ .txt18, the .code 18 text format

    public const string TextExtension = ".txt18";
    public const string TextProgId = FileTypeOwner.Prefix + "Txt18.1";

    // Windows' own plain-text handlers, so .txt18 files are searched by content and shown in the preview pane.
    private const string PlainTextFilter = "{5e941d80-bf96-11cd-b579-08002b30bfeb}";
    private const string PreviewHandlerSlot = "{8895b1c6-b41f-4c1c-a562-0d564250836f}";
    private const string PlainTextPreview = "{1531d583-8375-4d3f-b5fb-d23bbd169f22}";
    private static readonly string[] TextExtras = ["ShellNew", "PersistentHandler", $@"ShellEx\{PreviewHandlerSlot}"];

    /// <summary>The icon of .txt18 files next to the IDE: &lt;installation&gt;\Icons\txt18.ico.</summary>
    public static string TextIconPath(string ideExe) =>
        Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(ideExe)!)!, "Icons", IconFactory.FileNames[Code18Icon.Txt18File]);

    /// <summary>
    /// .txt18 belongs to .code 18: its own type with the .txt18 icon, opened by the IDE with a double-click, first in
    /// "Open with", in Explorer's New menu, searched by content and shown in the preview pane like .txt files.
    /// </summary>
    public static void RegisterTextType(RegistryKey classes, string ideExe, string description)
    {
        string icon = TextIconPath(ideExe);
        if (!File.Exists(icon))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(icon)!);
            IconFactory.WriteIco(Code18Icon.Txt18File, icon);
        }
        classes.DeleteSubKeyTree(TextProgId, false);
        // The type name carries the extension, so Explorer's New menu reads ".code 18 text document (.txt18)";
        // ItemName keeps new files named without it ("New .code 18 text document.txt18").
        string typeName = TypeNameWithExtension(description);
        using (var p = classes.CreateSubKey(TextProgId))
        {
            p.SetValue("", typeName);
            p.SetValue("FriendlyTypeName", typeName);
            using (var di = p.CreateSubKey("DefaultIcon")) di.SetValue("", $"\"{icon}\",0");
            using (var app = p.CreateSubKey("Application")) app.SetValue("ApplicationName", Edition.Product);
            using var cmd = p.CreateSubKey(@"shell\open\command");
            cmd.SetValue("", $"\"{ideExe}\" \"%1\"");
        }
        FileTypeOwner.Claim(classes, TextExtension, TextProgId);
        using var e = classes.CreateSubKey(TextExtension);
        e.SetValue("PerceivedType", "text");
        e.SetValue("Content Type", "text/plain");
        using (var shellNew = e.CreateSubKey("ShellNew"))
        {
            shellNew.SetValue("NullFile", "");
            shellNew.SetValue("ItemName", description);
        }
        using (var filter = e.CreateSubKey("PersistentHandler")) filter.SetValue("", PlainTextFilter);
        using (var preview = e.CreateSubKey(TextExtras[2])) preview.SetValue("", PlainTextPreview);
        using (var types = classes.CreateSubKey(AppTypes)) types.SetValue(TextExtension, "");
    }

    private static string TypeNameWithExtension(string description) => $"{description} ({TextExtension})";

    /// <summary>True when every part of <see cref="RegisterTextType"/> is in place and points to <paramref name="ideExe"/>.</summary>
    public static bool IsTextTypeRegistered(RegistryKey root, string ideExe)
    {
        using var classes = root.OpenSubKey(@"Software\Classes");
        if (classes is null || !File.Exists(TextIconPath(ideExe))) return false;
        bool Has(string key, string name, Func<string, bool> ok)
        {
            using var k = classes.OpenSubKey(key);
            return k?.GetValue(name) is string v && ok(v);
        }
        bool Exists(string key)
        {
            using var k = classes.OpenSubKey(key);
            return k is not null;
        }
        string ext = TextExtension;
        return FileTypeOwner.HasOwner(classes, ext, TextProgId)
               && Has(ext, "PerceivedType", v => v == "text")
               && Has($@"{ext}\ShellNew", "NullFile", _ => true)
               && Has($@"{ext}\ShellNew", "ItemName", _ => true)
               && Has(TextProgId, "FriendlyTypeName", v => v.EndsWith($"({ext})", StringComparison.Ordinal))
               && Has($@"{ext}\PersistentHandler", "", v => v == PlainTextFilter)
               && Has($@"{ext}\{TextExtras[2]}", "", v => v == PlainTextPreview)
               && Exists($@"{ext}\OpenWithProgids") && OpenWithHas(classes, ext, TextProgId)
               && Has($@"{TextProgId}\shell\open\command", "", v => v.Contains(ideExe, StringComparison.OrdinalIgnoreCase))
               && Has($@"{TextProgId}\DefaultIcon", "", v => v.Contains(TextIconPath(ideExe), StringComparison.OrdinalIgnoreCase))
               && Has(AppTypes, ext, _ => true);
    }

    private static bool OpenWithHas(RegistryKey classes, string ext, string progId)
    {
        using var owp = classes.OpenSubKey(ext + @"\OpenWithProgids");
        return owp?.GetValueNames().Contains(progId) == true;
    }

    /// <summary>
    /// Removes the .txt18 type. The extension key goes when .code 18 is its default; otherwise only the parts
    /// .code 18 added (New menu, search and preview handlers, "Open with" entry) are removed.
    /// </summary>
    public static void UnregisterTextType(RegistryKey classes)
    {
        classes.DeleteSubKeyTree(TextProgId, false);
        using (var types = classes.OpenSubKey(AppTypes, writable: true)) types?.DeleteValue(TextExtension, false);
        if (FileTypeOwner.Release(classes, TextExtension, TextProgId)) return;   // the other edition keeps the type and its handlers
        bool ours;
        using (var e = classes.OpenSubKey(TextExtension, writable: true))
        {
            if (e is null) return;
            ours = string.Equals(e.GetValue("") as string, TextProgId, StringComparison.Ordinal);
            if (!ours)
                foreach (string sub in TextExtras) e.DeleteSubKeyTree(sub, false);
        }
        if (ours) classes.DeleteSubKeyTree(TextExtension, false);
    }

    /// <summary>Writes everything under <paramref name="root"/>\Software\Classes (HKCU or HKLM).</summary>
    public static void Register(RegistryKey root, string ideExe, string language, string description)
    {
        using var classes = root.CreateSubKey(@"Software\Classes");
        using (var p = classes.CreateSubKey(ProgId))
        {
            p.SetValue("", description);
            p.SetValue("FriendlyTypeName", description);
            using (var icon = p.CreateSubKey("DefaultIcon")) icon.SetValue("", $"\"{ideExe}\",0");
            using (var app = p.CreateSubKey("Application")) app.SetValue("ApplicationName", Edition.Product);
            using var cmd = p.CreateSubKey(@"shell\open\command");
            cmd.SetValue("", $"\"{ideExe}\" \"%1\"");
        }
        foreach (var t in OpenWithTypes())
        {
            using var owp = classes.CreateSubKey(t.Ext + @"\OpenWithProgids");
            owp.SetValue(ProgId, Array.Empty<byte>(), RegistryValueKind.None);
        }
        using (var app = classes.CreateSubKey(AppTypes))
            foreach (string ext in VerbExtensions()) app.SetValue(ext, "");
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

    /// <summary>
    /// Called by the IDE at start-up. An installed IDE (the one App Paths points to) puts back "Open with" and
    /// "Open in .code 18" for this user when they are missing, for example after an update by an older Setup;
    /// otherwise the command text follows the display language. Development builds change nothing.
    /// </summary>
    public static void EnsureForCurrentUser(string ideExe, string language, string description, string textDescription)
    {
        if (!IsInstalledIde(ideExe)) return;
        // .txt18 files: their type, icon, New menu entry and handlers come back when any part is missing.
        if (!IsTextTypeRegistered(Registry.CurrentUser, ideExe) && !IsTextTypeRegistered(Registry.LocalMachine, ideExe))
        {
            using (var classes = Registry.CurrentUser.CreateSubKey(@"Software\Classes"))
                RegisterTextType(classes, ideExe, textDescription);
            NotifyChanged();
        }
        using (var classes = Registry.CurrentUser.CreateSubKey(@"Software\Classes"))
            if (FileTypeOwner.Reclaim(classes, ".code", FileTypeOwner.Prefix + "Code.1") | FileTypeOwner.Reclaim(classes, ".code18", FileTypeOwner.Prefix + "Code18.1")) NotifyChanged();
        if (!IsRegistered(Registry.CurrentUser, ideExe) && !IsRegistered(Registry.LocalMachine, ideExe))
        {
            Unregister(Registry.CurrentUser);
            Register(Registry.CurrentUser, ideExe, language, description);
            NotifyChanged();
            return;
        }
        UpdateLanguage(ideExe, language);
    }

    private static bool IsInstalledIde(string ideExe)
    {
        foreach (var root in new[] { Registry.CurrentUser, Registry.LocalMachine })
        {
            using var key = root.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\App Paths\" + Edition.IdeFile);
            if (key?.GetValue("") is string path &&
                string.Equals(Path.GetFullPath(path.Trim('"')), Path.GetFullPath(ideExe), StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    /// <summary>Tells Explorer that file associations changed, so menus and "Open with" refresh at once.</summary>
    public static void NotifyChanged() => SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);

    [System.Runtime.InteropServices.DllImport("shell32.dll")]
    private static extern void SHChangeNotify(int eventId, int flags, IntPtr item1, IntPtr item2);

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
        DeleteIfEmpty(classes, $@"SystemFileAssociations\{TextExtension}\shell");
        DeleteIfEmpty(classes, $@"SystemFileAssociations\{TextExtension}");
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
