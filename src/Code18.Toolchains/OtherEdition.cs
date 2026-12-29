using Microsoft.Win32;

namespace Code18.Toolchains;

/// <summary>
/// .code 18 LTS next to this .code 18. The two are separate products with their own folders, settings, extensions, file
/// types and updates; neither is turned into the other. They share .code 18 Build Tools, and a language that has its own
/// installer (Swift) exists once for both.
/// </summary>
public static class OtherEdition
{
    private const string Path18 = @"Software\code18\Setup";

    /// <summary>The installation folders of .code 18 LTS, for this user and for all users.</summary>
    private static IEnumerable<string> Folders()
    {
        foreach (var hive in new[] { Registry.CurrentUser, Registry.LocalMachine })
            if (Folder(hive) is { } dir) yield return dir;
    }

    private static string? Folder(RegistryKey hive)
    {
        try
        {
            using var key = hive.OpenSubKey(@"Software\code18-lts\Setup");
            return key?.GetValue("InstallDir") is string dir && key.GetValue("Uninstalling") is null
                   && File.Exists(Path.Combine(dir, "IDE", "Code18LTS.IDE.exe")) ? dir : null;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException or ArgumentException) { return null; }
    }

    /// <summary>LTS has this language too, so its shared installation stays when this .code 18 removes it.</summary>
    public static bool Uses(string toolchain) => Folders().Any(dir => ToolchainState.Records(Path.Combine(dir, "Toolchains"), toolchain));

    /// <summary>
    /// After this .code 18 is uninstalled: Build Tools (dotcode) find the languages of LTS, which they look for in the
    /// folder recorded here. LTS writes the same entry when it is installed without this .code 18.
    /// </summary>
    public static void LinkBuildTools(RegistryKey root)
    {
        if (Folder(root) is not { } dir) return;
        using var link = root.CreateSubKey(Path18);
        link.SetValue("InstallDir", dir);
        link.SetValue("Edition", "LTS (Long-Term Support)");
    }
}
