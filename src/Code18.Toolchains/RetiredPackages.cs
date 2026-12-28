using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Win32;

namespace Code18.Toolchains;

/// <summary>
/// The first builds of 18.1.22 had "dotcode package", which installed command-line programs into
/// %LOCALAPPDATA%\code18\Packages and put its bin folder on the user's PATH. The command is gone and nothing could
/// update or remove these programs any more, so Setup removes them when it installs, updates, repairs or uninstalls.
/// </summary>
public static class RetiredPackages
{
    /// <summary>Removes the programs, their Start menu shortcuts and the PATH entry; false when there was nothing.</summary>
    public static bool Remove() => Remove(Path.Combine(ToolchainPaths.DataDirectory, "Packages"),
        Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Environment");

    /// <summary>The same with other places, for tests: the store, the Start menu and the registry key that holds Path.</summary>
    public static bool Remove(string store, string startMenu, string environmentKey)
    {
        bool found = RemoveFromPath(Path.Combine(store, "bin"), environmentKey);
        if (!Directory.Exists(store)) return found;
        foreach (string name in Shortcuts(store))
        {
            string link = Path.Combine(startMenu, string.Concat(name.Split(Path.GetInvalidFileNameChars())) + ".lnk");
            try { File.Delete(link); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        // A program that is running keeps its file; the rest goes now and the leftover with the next repair or update.
        DeleteTree(new DirectoryInfo(store));
        return true;
    }

    /// <summary>Names of the Start menu shortcuts that installed.json lists for programs inside the store.</summary>
    private static List<string> Shortcuts(string store)
    {
        var names = new List<string>();
        try
        {
            using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(store, "installed.json")));
            string inside = Path.GetFullPath(store) + Path.DirectorySeparatorChar;
            foreach (var package in json.RootElement.EnumerateArray())
                if (package.TryGetProperty("Shortcuts", out var shortcuts) && shortcuts.ValueKind == JsonValueKind.Array)
                    foreach (var s in shortcuts.EnumerateArray())
                        if (s.GetProperty("Name").GetString() is { Length: > 0 } name
                            && Path.GetFullPath(s.GetProperty("Target").GetString() ?? "").StartsWith(inside, StringComparison.OrdinalIgnoreCase)) names.Add(name);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or KeyNotFoundException or ArgumentException) { }
        return names;
    }

    private static void DeleteTree(DirectoryInfo folder)
    {
        try
        {
            if (!folder.Attributes.HasFlag(FileAttributes.ReparsePoint))
                foreach (var entry in folder.EnumerateFileSystemInfos())
                {
                    if (entry is DirectoryInfo sub) { DeleteTree(sub); continue; }
                    try
                    {
                        entry.Attributes = FileAttributes.Normal;
                        entry.Delete();
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
                }
            folder.Delete();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private static bool RemoveFromPath(string bin, string environmentKey)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(environmentKey, writable: true);
            if (key?.GetValue("Path", "", RegistryValueOptions.DoNotExpandEnvironmentNames) is not string path) return false;
            var entries = path.Split(';');
            var kept = entries.Where(p => !string.Equals(Path.TrimEndingDirectorySeparator(Environment.ExpandEnvironmentVariables(p.Trim().Trim('"'))), bin,
                StringComparison.OrdinalIgnoreCase)).ToList();
            if (kept.Count == entries.Length) return false;
            key.SetValue("Path", string.Join(';', kept), key.GetValueKind("Path"));
            SendMessageTimeout(new IntPtr(0xFFFF), 0x001A, IntPtr.Zero, "Environment", 0x0002, 5000, out _);   // new windows see it
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException) { return false; }
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint msg, IntPtr wParam, string lParam, uint flags, uint timeout, out IntPtr result);
}
