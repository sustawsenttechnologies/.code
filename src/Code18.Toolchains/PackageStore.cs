using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Win32;

namespace Code18.Toolchains;

/// <summary>
/// Packages installed with "dotcode package install" (community projects): %LOCALAPPDATA%\code18\Packages.
/// <code>
///   apps\&lt;id&gt;\&lt;version&gt;\   the files of a package
///   bin\                      one .cmd per command of a package; this folder is on the user's PATH
///   cache\                    package lists of the sources and downloads
///   installed.json            what is installed
///   sources.json              where packages come from (community by default)
/// </code>
/// Shared with Setup, whose repair checks the store, the commands and the PATH entry.
/// </summary>
public static class PackageStore
{
    public static string Root { get; } = Path.Combine(ToolchainPaths.DataDirectory, "Packages");
    public static string AppsDirectory => Path.Combine(Root, "apps");
    public static string BinDirectory => Path.Combine(Root, "bin");
    public static string CacheDirectory => Path.Combine(Root, "cache");
    public static string InstalledFile => Path.Combine(Root, "installed.json");
    public static string SourcesFile => Path.Combine(Root, "sources.json");

    /// <summary>A command a package puts on PATH: its name and the file it runs.</summary>
    public sealed record Shim(string Name, string Target, bool Program = false);

    public sealed record Installed(string Id, string Name, string Version, string Source, string Kind, string Directory,
        IReadOnlyList<Shim> Commands, DateTime InstalledAt, string? Sha256 = null);

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };
    private static readonly object Gate = new();

    public static List<Installed> Load()
    {
        lock (Gate)
        {
            try
            {
                if (File.Exists(InstalledFile))
                    return JsonSerializer.Deserialize<List<Installed>>(File.ReadAllText(InstalledFile), Json) ?? [];
            }
            catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { }
            return [];
        }
    }

    public static Installed? Find(string id) => Load().FirstOrDefault(p => p.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    public static void Save(Installed package) => Update(list =>
    {
        list.RemoveAll(p => p.Id.Equals(package.Id, StringComparison.OrdinalIgnoreCase));
        list.Add(package);
    });

    public static void Remove(string id) => Update(list => list.RemoveAll(p => p.Id.Equals(id, StringComparison.OrdinalIgnoreCase)));

    private static void Update(Action<List<Installed>> change)
    {
        lock (Gate)
        {
            var list = Load();
            change(list);
            Directory.CreateDirectory(Root);
            string tmp = InstalledFile + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(list.OrderBy(p => p.Id, StringComparer.OrdinalIgnoreCase).ToList(), Json));
            File.Move(tmp, InstalledFile, overwrite: true);
        }
    }

    // ================================================================== commands (bin\*.cmd)

    public static string ShimPath(string name) => Path.Combine(BinDirectory, name + ".cmd");

    /// <summary>
    /// Writes the .cmd of a command. A program file runs itself; a .code or .code18 program runs with dotcode18
    /// (<paramref name="runner"/>).
    /// </summary>
    public static void WriteShim(Shim shim, string? runner)
    {
        Directory.CreateDirectory(BinDirectory);
        var sb = new StringBuilder();
        sb.Append("@echo off\r\n");
        sb.Append("rem .code 18 package command. Made by dotcode package install; dotcode package uninstall removes it.\r\n");
        // cmd reads a batch file in the OEM code page: paths are written relative to the .cmd (%~dp0), so a user name
        // with letters outside ASCII does not matter.
        string target = Relative(shim.Target);
        if (shim.Program)
        {
            string run = runner is not null && runner.All(c => c < 128) ? runner : "dotcode18";
            sb.Append($"\"{run}\" run \"{target}\" %*\r\n");
        }
        else
        {
            sb.Append($"\"{target}\" %*\r\n");
        }
        File.WriteAllText(ShimPath(shim.Name), sb.ToString(), new UTF8Encoding(false));
    }

    private static string Relative(string target)
    {
        string full = Path.GetFullPath(target);
        string root = Path.TrimEndingDirectorySeparator(Root) + Path.DirectorySeparatorChar;
        return full.StartsWith(root, StringComparison.OrdinalIgnoreCase) ? "%~dp0..\\" + full[root.Length..] : full;
    }

    /// <summary>The program dotcode18 that runs .code18 packages: Build Tools when installed.</summary>
    public static string? Runner => BuildTools.InstallDirectory is { } home && File.Exists(Path.Combine(home, "bin", "dotcode18.exe"))
        ? Path.Combine(home, "bin", "dotcode18.exe")
        : null;

    public static void DeleteShim(string name)
    {
        try { File.Delete(ShimPath(name)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>Which package owns a command name (null: none).</summary>
    public static Installed? OwnerOf(string command) =>
        Load().FirstOrDefault(p => p.Commands.Any(c => c.Name.Equals(command, StringComparison.OrdinalIgnoreCase)));

    // ================================================================== PATH

    /// <summary>bin\ is on the user's PATH (as Windows stores it, not this process).</summary>
    public static bool OnUserPath()
    {
        using var key = Registry.CurrentUser.OpenSubKey("Environment");
        string path = key?.GetValue("Path", "", RegistryValueOptions.DoNotExpandEnvironmentNames) as string ?? "";
        return path.Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Any(p => string.Equals(Path.TrimEndingDirectorySeparator(Environment.ExpandEnvironmentVariables(p.Trim().Trim('"'))),
                BinDirectory, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Puts bin\ at the end of the user's PATH (new windows see it at once). Returns false when it was there.</summary>
    public static bool AddToUserPath()
    {
        if (OnUserPath()) return false;
        using var key = Registry.CurrentUser.CreateSubKey("Environment", writable: true);
        string path = key.GetValue("Path", "", RegistryValueOptions.DoNotExpandEnvironmentNames) as string ?? "";
        var kind = path.Length == 0 ? RegistryValueKind.ExpandString : key.GetValueKind("Path");
        string value = path.TrimEnd(';') is { Length: > 0 } p ? p + ";" + BinDirectory : BinDirectory;
        key.SetValue("Path", value, kind == RegistryValueKind.String ? RegistryValueKind.String : RegistryValueKind.ExpandString);
        Broadcast();
        return true;
    }

    /// <summary>Takes bin\ off the user's PATH (when the last package is gone).</summary>
    public static void RemoveFromUserPath()
    {
        using var key = Registry.CurrentUser.OpenSubKey("Environment", writable: true);
        if (key?.GetValue("Path", "", RegistryValueOptions.DoNotExpandEnvironmentNames) is not string path) return;
        var kept = path.Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Where(p => !string.Equals(Path.TrimEndingDirectorySeparator(Environment.ExpandEnvironmentVariables(p.Trim().Trim('"'))), BinDirectory, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (kept.Count == path.Split(';', StringSplitOptions.RemoveEmptyEntries).Length) return;
        key.SetValue("Path", string.Join(';', kept), key.GetValueKind("Path"));
        Broadcast();
    }

    private static void Broadcast() =>
        SendMessageTimeout(new IntPtr(0xFFFF), 0x001A, IntPtr.Zero, "Environment", 0x0002, 5000, out _);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint msg, IntPtr wParam, string lParam, uint flags, uint timeout, out IntPtr result);

    // ================================================================== checks (dotcode doctor, Setup repair)

    /// <summary>What is wrong with the store: packages whose files are gone, and commands whose .cmd is missing.</summary>
    public static (List<Installed> Broken, List<(Installed Package, Shim Command)> MissingCommands) Check()
    {
        var broken = new List<Installed>();
        var missing = new List<(Installed, Shim)>();
        foreach (var p in Load())
        {
            if (!Directory.Exists(p.Directory) || p.Commands.Any(c => !File.Exists(c.Target)))
            {
                broken.Add(p);
                continue;
            }
            foreach (var c in p.Commands)
                if (!File.Exists(ShimPath(c.Name))) missing.Add((p, c));
        }
        return (broken, missing);
    }
}
