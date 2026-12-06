using System.Globalization;
using System.IO;
using System.Text.Json;
using Microsoft.Win32;

namespace Shared;

/// <summary>
/// Interface text from the language packs installed with .code 18 (Languages\&lt;code&gt;.json), in the language
/// chosen there (HKCU\Software\code18\Language), else the Windows display language. English is built in.
/// </summary>
public static class Packs
{
    private static readonly Dictionary<string, string> Strings = Load();

    public static string T(string key, params object[] args)
    {
        string s = Strings.TryGetValue(key, out var v) ? v : key;
        try { return args.Length == 0 ? s : string.Format(CultureInfo.CurrentCulture, s, args); }
        catch (FormatException) { return s; }
    }

    private static Dictionary<string, string> Load()
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        using (var s = typeof(Packs).Assembly.GetManifestResourceStream("en-US.json"))
            if (s is not null) Merge(result, new StreamReader(s).ReadToEnd(), 0);
        string code = Saved() ?? CultureInfo.CurrentUICulture.Name;
        if (Find(code) is null)
            code = Folders().Where(Directory.Exists)
                       .SelectMany(d => Directory.EnumerateFiles(d, CultureInfo.CurrentUICulture.TwoLetterISOLanguageName + "-*.json"))
                       .Select(Path.GetFileNameWithoutExtension).FirstOrDefault() ?? "en-US";
        if (code != "en-US" && Find(code) is { } json) Merge(result, json, 0);
        try { CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(code); }
        catch (CultureNotFoundException) { }
        return result;
    }

    /// <summary>A pack on top of its base pack (regional variants), with the variant's spelling rules applied.</summary>
    private static void Merge(Dictionary<string, string> into, string json, int depth)
    {
        try
        {
            using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            var root = doc.RootElement;
            if (root.TryGetProperty("meta", out var meta))
            {
                if (depth < 3 && meta.TryGetProperty("base", out var b) && b.GetString() is { } baseCode && baseCode != "en-US" && Find(baseCode) is { } baseJson)
                    Merge(into, baseJson, depth + 1);
                if (meta.TryGetProperty("replace", out var r) && r.ValueKind == JsonValueKind.Object)
                    foreach (var p in r.EnumerateObject())
                        foreach (string k in into.Keys.ToList()) into[k] = into[k].Replace(p.Name, p.Value.GetString() ?? "", StringComparison.Ordinal);
            }
            if (root.TryGetProperty("strings", out var strings))
                foreach (var p in strings.EnumerateObject())
                    if (p.Value.ValueKind == JsonValueKind.String) into[p.Name] = p.Value.GetString()!;
        }
        catch (JsonException) { }
    }

    private static string? Saved()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\code18");
            return key?.GetValue("Language") as string;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException) { return null; }
    }

    private static IEnumerable<string> Folders()
    {
        yield return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "Languages"));
        yield return Path.Combine(AppContext.BaseDirectory, "Languages");
        foreach (var hive in new[] { Registry.CurrentUser, Registry.LocalMachine })
        {
            string? dir = null;
            try
            {
                using var key = hive.OpenSubKey(@"Software\code18\Setup");
                dir = key?.GetValue("InstallDir") as string;
            }
            catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException) { }
            if (dir is not null) yield return Path.Combine(dir, "Languages");
        }
    }

    private static string? Find(string code)
    {
        foreach (string dir in Folders())
        {
            string path = Path.Combine(dir, code + ".json");
            try { if (File.Exists(path)) return File.ReadAllText(path); }
            catch (IOException) { }
        }
        return null;
    }
}
