using System.IO;
using Microsoft.Win32;

namespace Code18.Branding;

/// <summary>
/// .code 18 and .code 18 LTS can be installed on one computer. Each has file types of its own (Code18.* and Code18LTS.*), both are
/// in "Open with", and the one that was there first stays the default program of a file. Neither takes it from the other;
/// when the default one is uninstalled, the other edition takes over.
/// </summary>
public static class FileTypeOwner
{
    /// <summary>Start of the names of every file type and Explorer command of this edition.</summary>
    public const string Prefix = "Code18.";
    private const string OtherPrefix = "Code18LTS.";
    private const string OtherProgram = "Code18LTS.IDE.exe";

    private static string? Default(RegistryKey classes, string ext)
    {
        using (var e = classes.OpenSubKey(ext))
            if (e?.GetValue("") is string { Length: > 0 } own) return own;
        using var merged = Registry.ClassesRoot.OpenSubKey(ext);
        return merged?.GetValue("") as string;
    }

    /// <summary>The type opens files with the editor of the other edition, and that editor is on this computer.</summary>
    private static bool IsOther(RegistryKey classes, string? progId)
    {
        if (progId is null || !progId.StartsWith(OtherPrefix, StringComparison.OrdinalIgnoreCase)) return false;
        string key = progId + @"\shell\open\command";
        using var own = classes.OpenSubKey(key);
        using var merged = own is null ? Registry.ClassesRoot.OpenSubKey(key) : null;
        return (own ?? merged)?.GetValue("") is string command && command.Split('"') is { Length: > 1 } parts
               && Path.GetFileName(parts[1]).Equals(OtherProgram, StringComparison.OrdinalIgnoreCase) && File.Exists(parts[1]);
    }

    /// <summary>The files open in this edition, or in the other one, which was there first.</summary>
    public static bool HasOwner(RegistryKey classes, string ext, string progId) =>
        Default(classes, ext) is { } current && (current == progId || IsOther(classes, current));

    /// <summary>Offers the type in "Open with" and makes it the default, unless the files belong to the other edition.</summary>
    public static void Claim(RegistryKey classes, string ext, string progId)
    {
        bool other = IsOther(classes, Default(classes, ext));
        using var e = classes.CreateSubKey(ext);
        if (!other) e.SetValue("", progId);
        using var owp = e.CreateSubKey("OpenWithProgids");
        owp.SetValue(progId, Array.Empty<byte>(), RegistryValueKind.None);
    }

    /// <summary>
    /// Takes a type of this edition off an extension (its own key is deleted by the caller). The files go to the same type of
    /// the other edition when it is installed. Returns true when the extension still belongs to one of the two.
    /// </summary>
    public static bool Release(RegistryKey classes, string ext, string progId)
    {
        using var e = classes.OpenSubKey(ext, writable: true);
        if (e is null) return false;
        using (var owp = e.OpenSubKey("OpenWithProgids", writable: true)) owp?.DeleteValue(progId, false);
        string? current = e.GetValue("") as string;
        if (current != progId) return IsOther(classes, current);
        string heir = OtherPrefix + progId[Prefix.Length..];
        if (!IsOther(classes, heir)) return false;
        e.SetValue("", heir);
        return true;
    }

    /// <summary>
    /// For the editor at start-up: an extension of .code 18 that belongs to nobody any more (an older Setup of the other
    /// edition removed it) comes back to this one. Programs the user chose are left alone.
    /// </summary>
    public static bool Reclaim(RegistryKey classes, string ext, string progId)
    {
        using (var own = classes.OpenSubKey(progId) ?? Registry.ClassesRoot.OpenSubKey(progId))
            if (own is null) return false;
        string? current = Default(classes, ext);
        if (HasOwner(classes, ext, progId)) return false;
        if (current is { Length: > 0 } && !current.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase) && !current.StartsWith(OtherPrefix, StringComparison.OrdinalIgnoreCase)) return false;
        Claim(classes, ext, progId);
        return true;
    }
}
