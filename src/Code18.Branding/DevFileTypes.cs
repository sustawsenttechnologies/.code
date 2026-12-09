using System.IO;

namespace Code18.Branding;

/// <summary>Developer file types known to .code 18 (the list is in DevFileTypes.g.cs, made by tools/gen-filetypes.py).</summary>
public static partial class DevFileTypes
{
    // Built on first use: static fields of the two partial files are initialised in an order C# does not define.
    private static Dictionary<string, (string Language, string Editor)>? _byExtension;
    private static Dictionary<string, (string Language, string Editor)> ByExtension =>
        _byExtension ??= All.ToDictionary(t => t.Ext, t => (t.Language, t.Editor), StringComparer.OrdinalIgnoreCase);

    private static Dictionary<string, string>? _logoByExtension;

    /// <summary>Logo key of a file's Explorer icon (assets/logos), or null.</summary>
    public static string? LogoFor(string path) =>
        (_logoByExtension ??= Logos.ToDictionary(l => l.Ext, l => l.Logo, StringComparer.OrdinalIgnoreCase))
            .TryGetValue(Path.GetExtension(path), out var key) ? key : null;

    /// <summary>Editor (Monaco) language of a file, or null when its extension is not in the list.</summary>
    public static string? EditorFor(string path) =>
        ByExtension.TryGetValue(Path.GetExtension(path), out var t) ? t.Editor : null;

    /// <summary>Language name of a file (as GitHub names it), or null.</summary>
    public static string? LanguageFor(string path) =>
        ByExtension.TryGetValue(Path.GetExtension(path), out var t) ? t.Language : null;
}
