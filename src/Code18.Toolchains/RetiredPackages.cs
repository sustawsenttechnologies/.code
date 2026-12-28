using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Win32;

namespace Code18.Toolchains;

/// <summary>
/// The first builds of 18.1.22 had "dotcode package", which installed command-line programs into
/// %LOCALAPPDATA%\code18\Packages and put its bin folder on the user's PATH. The command is retired for good, and every
/// later version removes what is left of it, always and without asking: Setup when it installs, updates, repairs or
/// uninstalls (<see cref="RemoveEverywhere"/> and, when the Build Tools in use still have the command, an update of
/// them), dotcode and the editor when they start (<see cref="Remove()"/>, the programs of the user).
/// </summary>
public static class RetiredPackages
{
    /// <summary>Removes the programs, their Start menu shortcuts and the PATH entry; false when there was nothing.</summary>
    public static bool Remove() => Remove(StoreOfUser, Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Environment");

    private static string StoreOfUser => Path.Combine(ToolchainPaths.DataDirectory, "Packages");

    /// <summary>Something of it is on this computer for this user. Quick: dotcode asks at every start.</summary>
    public static bool Present => Directory.Exists(StoreOfUser)
        || (Environment.GetEnvironmentVariable("PATH") ?? "").Contains(Path.Combine(StoreOfUser, "bin"), StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Everything of the command on this computer: the programs of this user and, with administrator rights, those of the
    /// other users and the Build Tools versions that still have the command. Returns what was removed (for Repair).
    /// The Build Tools in use are not touched when no version without the command is there; see <see cref="BuildToolsHaveIt"/>.
    /// </summary>
    public static (bool Packages, int Versions) RemoveEverywhere()
    {
        bool packages = Remove();
        if (!BuildTools.IsAdministrator) return (packages, 0);
        packages |= RemoveOfOtherUsers();
        return (packages, BuildTools.RemoveRetiredVersions());
    }

    private static bool RemoveOfOtherUsers()
    {
        bool found = false;
        try
        {
            using var profiles = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList");
            foreach (string sid in profiles?.GetSubKeyNames() ?? [])
            {
                if (!sid.StartsWith("S-1-5-21-", StringComparison.Ordinal) && !sid.StartsWith("S-1-12-1-", StringComparison.Ordinal)) continue;
                using var profile = profiles!.OpenSubKey(sid);
                if (profile?.GetValue("ProfileImagePath") is not string home || !Path.IsPathFullyQualified(home)) continue;
                string store = Path.Combine(home, "AppData", "Local", "code18", "Packages");
                if (!Directory.Exists(store) || ThroughLink(store, home)) continue;
                // The PATH of a user who is not signed in is not loaded; their dotcode or editor removes that entry.
                found |= Remove(store, Path.Combine(home, "AppData", "Roaming", "Microsoft", "Windows", "Start Menu", "Programs"), sid + @"\Environment", Registry.Users);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException) { }
        return found;
    }

    /// <summary>A folder on the way is a link: with administrator rights nothing is deleted through what a user can redirect.</summary>
    private static bool ThroughLink(string path, string stop)
    {
        for (string? at = path; at is not null && at.Length > stop.Length; at = Path.GetDirectoryName(at))
            if (File.GetAttributes(at).HasFlag(FileAttributes.ReparsePoint)) return true;
        return false;
    }

    /// <summary>The Build Tools in use still have the command: they have to be updated.</summary>
    public static bool BuildToolsHaveIt => BuildTools.HomeDirectory is { } home && HasCommand(home);

    /// <summary>A Build Tools folder whose dotcode has the package command (its class is named in dotcode.dll).</summary>
    public static bool HasCommand(string home)
    {
        try
        {
            string dll = Path.Combine(home, "bin", "dotcode.dll");
            return File.Exists(dll) && File.ReadAllBytes(dll).AsSpan().IndexOf("PackageCommands"u8) >= 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    /// <summary>The same with other places: the store, the Start menu and the registry key that holds Path.</summary>
    public static bool Remove(string store, string startMenu, string environmentKey, RegistryKey? hive = null)
    {
        bool found = RemoveFromPath(Path.Combine(store, "bin"), environmentKey, hive ?? Registry.CurrentUser);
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

    private static bool RemoveFromPath(string bin, string environmentKey, RegistryKey hive)
    {
        try
        {
            using var key = hive.OpenSubKey(environmentKey, writable: true);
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
