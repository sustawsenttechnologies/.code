using System.Globalization;
using System.Text.Json;
using Microsoft.Win32;

namespace Code18.Toolchains;

/// <summary>
/// .code 18 LTS (Long-Term Support) is a product of its own, like an edition of Windows: it has its own folder, registry
/// entries, file types, settings, extensions and releases, it is never updated from the regular .code 18, and neither
/// edition is turned into the other. Both can be installed on one computer at the same time.
/// Shared with the regular edition on purpose: .code 18 Build Tools (there is only one), the file formats, Local History
/// and languages kept by an uninstall.
/// </summary>
public static class Edition
{
    public const string ShortName = "LTS";
    /// <summary>
    /// The full name of the edition. Shown once in each of these places: the start page, Settings, and the header of Setup
    /// (installation, update, uninstall) or the product line of Repair. Everywhere else it is just LTS.
    /// </summary>
    public const string Name = "LTS (Long-Term Support)";
    public const string Product = ".code 18 LTS";
    public const string FullProduct = ".code 18 LTS (Long-Term Support)";

    /// <summary>Folder name under Programs, Program Files, %LOCALAPPDATA% and %APPDATA%; also the uninstall entry.</summary>
    public const string Id = "code18-lts";
    public const string RegistryPath = @"Software\code18-lts";
    public const string SetupStatePath = RegistryPath + @"\Setup";

    public const string IdeFile = "Code18LTS.IDE.exe";
    public const string SetupFile = "Code18LTSSetup.exe";

    /// <summary>
    /// Branch with the newest version of LTS, the changelog and support dates of all its versions, and the extension list.
    /// An older version that is still supported gets its updates from the branch servicing/&lt;version&gt;.
    /// </summary>
    public const string Branch = "lts";
    /// <summary>Releases of this edition are tagged lts-18.1.23; the tags of the regular edition (v18.1.23) are never read.</summary>
    public const string TagPrefix = "lts-";

    /// <summary>Data of this edition for this user: %LOCALAPPDATA%\code18-lts (extensions, the browser engine, the Setup copy).</summary>
    public static string LocalData { get; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Id);
    /// <summary>Settings of this edition for this user: %APPDATA%\code18-lts.</summary>
    public static string RoamingData { get; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Id);

    // ================================================================== versions

    /// <summary>A version with four parts, so 18.1.23 and 18.1.23.0 are the same; 0.0.0.0 when the text is not a version.</summary>
    public static Version Parse(string? text)
    {
        string t = (text ?? "").Trim();
        if (t.StartsWith(TagPrefix, StringComparison.OrdinalIgnoreCase)) t = t[TagPrefix.Length..];
        return Version.TryParse(t.Split('-', '+', ' ')[0], out var v)
            ? new Version(v.Major, v.Minor, Math.Max(v.Build, 0), Math.Max(v.Revision, 0)) : new Version(0, 0, 0, 0);
    }

    /// <summary>
    /// 18.1.23 for a version of LTS, 18.1.23.1 for its first update (security updates and minor fixes): the fourth number
    /// counts them, the first three are the ones of the regular version it is based on.
    /// </summary>
    public static string Text(Version v) => v.Revision > 0 ? v.ToString(4) : v.ToString(3);

    /// <summary>Version of the program that asks.</summary>
    public static string TextOf(System.Reflection.Assembly assembly) => Text(assembly.GetName().Version ?? new Version(18, 0, 0));

    public static string Tag(Version v) => TagPrefix + Text(v);

    /// <summary>
    /// The version of LTS an update belongs to: 18.1.23 for 18.1.23.4. Each one is serviced on its own and has its own
    /// support period. An installation is only updated within it; moving to a newer one is offered separately.
    /// </summary>
    public static Version LineOf(Version v) => new(v.Major, v.Minor, Math.Max(v.Build, 0), 0);

    public static string LineText(Version v) => v.ToString(3);

    // ================================================================== support periods

    /// <summary>lts-support.json as it was when this program was built; Setup also reads the current one from GitHub.</summary>
    public static IReadOnlyDictionary<Version, DateTime> SupportDates { get; } = BuiltInSupport();

    /// <summary>Last day the version of LTS that <paramref name="v"/> belongs to is supported; null when the date is not known.</summary>
    public static DateTime? SupportedUntil(Version v, IReadOnlyDictionary<Version, DateTime>? dates = null) =>
        dates is not null && dates.TryGetValue(LineOf(v), out var current) ? current
        : SupportDates.TryGetValue(LineOf(v), out var known) ? known : null;

    public static bool HasEnded(DateTime supportedUntil) => DateTime.Today > supportedUntil.Date;

    /// <summary>Reads lts-support.json: the last supported day of every version of LTS.</summary>
    /// <exception cref="JsonException">The text is not such a list.</exception>
    public static IReadOnlyDictionary<Version, DateTime> ReadSupport(string json)
    {
        var dates = new Dictionary<Version, DateTime>();
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Object || !doc.RootElement.TryGetProperty("versions", out var versions) || versions.ValueKind != JsonValueKind.Array)
            throw new JsonException("No list of versions.");
        foreach (var entry in versions.EnumerateArray())
        {
            if (entry.ValueKind != JsonValueKind.Object || !entry.TryGetProperty("version", out var version) || version.ValueKind != JsonValueKind.String
                || !entry.TryGetProperty("supportedUntil", out var until) || until.ValueKind != JsonValueKind.String) continue;
            var line = LineOf(Parse(version.GetString()));
            if (line.Major > 0 && DateTime.TryParseExact(until.GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)) dates[line] = day;
        }
        return dates;
    }

    private static IReadOnlyDictionary<Version, DateTime> BuiltInSupport()
    {
        using var stream = typeof(Edition).Assembly.GetManifestResourceStream("Code18.lts-support.json")!;
        using var reader = new StreamReader(stream);
        return ReadSupport(reader.ReadToEnd());
    }

    // ================================================================== the regular edition on this computer

    /// <summary>An installed regular .code 18: its folder, version, scope and Setup.</summary>
    public sealed record Other(string Directory, string Version, bool AllUsers, string? Setup);

    /// <summary>The regular .code 18 when it is installed for this user or for all users, next to LTS.</summary>
    public static Other? FindRegular()
    {
        foreach (bool allUsers in new[] { false, true })
        {
            try
            {
                using var key = (allUsers ? Registry.LocalMachine : Registry.CurrentUser).OpenSubKey(@"Software\code18\Setup");
                if (key?.GetValue("InstallDir") is not string dir || key.GetValue("Uninstalling") is not null) continue;
                string setup = Path.Combine(dir, "Setup", "Code18Setup.exe");
                bool hasSetup = File.Exists(setup);
                if (!hasSetup && !File.Exists(Path.Combine(dir, "IDE", "Code18.IDE.exe"))) continue;
                return new Other(dir, key.GetValue("Version") as string ?? "?", allUsers, hasSetup ? setup : null);
            }
            catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException or ArgumentException) { }
        }
        return null;
    }

    /// <summary>
    /// The shared Build Tools (dotcode) look for the installed languages in the folder recorded in Software\code18\Setup.
    /// Without a regular .code 18, LTS records its folder there under the name of the edition; the regular Setup does not
    /// take it for its own installation, because the folder has none of its programs. With a regular .code 18 on the
    /// computer the entry is that one's. True when something had to be written.
    /// </summary>
    public static bool LinkBuildTools(RegistryKey root, string directory)
    {
        const string Path18 = @"Software\code18\Setup";
        if (FindRegular() is not null)
        {
            UnlinkBuildTools(root);
            return false;
        }
        if (IsLinked(root, directory)) return false;
        root.DeleteSubKeyTree(Path18, false);
        using var link = root.CreateSubKey(Path18);
        link.SetValue("InstallDir", directory);
        link.SetValue("Edition", Name);
        return true;
    }

    /// <summary>The regular .code 18 has this language too, so its shared installation stays when LTS removes it.</summary>
    public static bool RegularUses(string toolchain) => FindRegular() is { } other && ToolchainState.Records(Path.Combine(other.Directory, "Toolchains"), toolchain);

    private static bool IsLinked(RegistryKey root, string directory)
    {
        using var key = root.OpenSubKey(@"Software\code18\Setup");
        return key?.GetValue("InstallDir") is string dir && key.GetValue("Edition") as string == Name && key.GetValue("Uninstalling") is null
               && Path.TrimEndingDirectorySeparator(dir).Equals(Path.TrimEndingDirectorySeparator(directory), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Takes back what <see cref="LinkBuildTools"/> wrote, and only that.</summary>
    public static void UnlinkBuildTools(RegistryKey root)
    {
        using (var key = root.OpenSubKey(@"Software\code18\Setup"))
            if (key?.GetValue("Edition") as string != Name) return;
        root.DeleteSubKeyTree(@"Software\code18\Setup", false);
        using (var parent = root.OpenSubKey(@"Software\code18"))
            if (parent is null || parent.SubKeyCount > 0 || parent.ValueCount > 0) return;
        root.DeleteSubKey(@"Software\code18", false);
    }
}
