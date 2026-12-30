using System.Diagnostics;
using System.Text.RegularExpressions;
using Code18.Toolchains;

/// <summary>
/// Picks the version of .code that runs a command. Every version ships its command under four names: dotcode and .code
/// (whatever is newest) and dotcode&lt;major&gt; and .code&lt;major&gt; (that version only), e.g. dotcode18 and .code18.
/// When this copy was started as dotcode or .code and a newer major version is installed (its dotcode19.exe is on PATH
/// or in its Build Tools), the call is handed to it, so dotcode always means the newest and dotcode18 stays on 18.
/// </summary>
internal static partial class VersionSelector
{
    [GeneratedRegex(@"^(dotcode|\.code)(\d+)$", RegexOptions.IgnoreCase)]
    private static partial Regex Versioned();

    [GeneratedRegex(@"^dotcode(\d+)\.exe$", RegexOptions.IgnoreCase)]
    private static partial Regex VersionedFile();

    public static int Major => Version.TryParse(BuildTools.ProductVersion, out var v) ? v.Major : 0;

    /// <summary>The exit code of the newer version that ran the command, or null to run it here.</summary>
    public static int? Forward(string[] args)
    {
        string name = Path.GetFileNameWithoutExtension(Environment.ProcessPath ?? "dotcode");
        if (Versioned().IsMatch(name) || Environment.GetEnvironmentVariable("DOTCODE_FORWARDED") == "1") return null;

        var (major, exe) = Installed().Where(i => i.Major > Major).OrderByDescending(i => i.Major).FirstOrDefault();
        if (exe is null) return null;

        var start = new ProcessStartInfo(exe) { UseShellExecute = false };
        foreach (var a in args) start.ArgumentList.Add(a);
        start.Environment["DOTCODE_FORWARDED"] = "1";
        try
        {
            using var process = Process.Start(start)!;
            process.WaitForExit();
            return process.ExitCode;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }

    /// <summary>dotcode&lt;major&gt;.exe of every version found on PATH, next to this one and in Build Tools.</summary>
    private static IEnumerable<(int Major, string Path)> Installed()
    {
        var folders = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Append(AppContext.BaseDirectory)
            .Append(BuildTools.Executable is { } bt ? Path.GetDirectoryName(bt)! : "");
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string folder in folders)
        {
            string dir;
            // "." on PATH is the current folder, often a project somebody else made.
            try { dir = folder.Trim().Trim('"'); if (!Path.IsPathFullyQualified(dir)) continue; dir = Path.GetFullPath(dir); } catch (Exception) { continue; }
            if (dir.Length == 0 || !seen.Add(dir) || !Directory.Exists(dir)) continue;
            IEnumerable<string> files;
            try { files = Directory.EnumerateFiles(dir, "dotcode*.exe"); } catch (Exception) { continue; }
            foreach (string file in files)
                if (VersionedFile().Match(Path.GetFileName(file)) is { Success: true } m && int.TryParse(m.Groups[1].Value, out int major))
                    yield return (major, file);
        }
    }
}
