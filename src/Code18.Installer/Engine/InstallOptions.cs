using System.IO;
using System.Security.Principal;
using Code18.Toolchains;

namespace Code18.Installer.Engine;

public enum InstallMode
{
    /// <summary>IDE + Redistributable runtime.</summary>
    Full,
    /// <summary>Only the Redistributable runtime (no editor).</summary>
    Redistributable,
}

/// <summary>
/// Command line of Code18LTSSetup.exe. Both "/flag" and "--flag" spellings are accepted.
/// <code>
///   /redist        install only the Redistributable, immediately (no mode choice)
///   /ide           install the full IDE immediately
///   /quiet         no UI at all (exit code 0 = success); implies immediate install
///   /passive       progress UI only, no questions; the result page stays open until it is closed
///   /autoclose     with /passive: the result page closes by itself and Setup exits with the result code (winget)
///   /allusers      install to Program Files for every user (asks for UAC elevation)
///   /dir PATH      custom installation folder (also /dir=PATH)
///   /nodesktop     do not create a Desktop shortcut
///   /uninstall     remove .code 18 (used by "Apps &amp; features")
///   /keeplanguages with /uninstall: keep the languages and tools .code 18 installed, ready for the next installation
///   /modify        add languages, tools and language packs to an existing installation
///   /select a,b    with /modify: preselect these toolchains
///   /components=a,b   toolchains to download and install after the program (e.g. rust,python)
///   /lang=pl-PL       display language
///   /langpacks=a,b    additional language packs ("all" for every language)
///   /update           search GitHub for updates of the installed version of LTS and install them
///   /repair           check the installed files against the release of the installed version and fix them
///   /relaunch         start the IDE when the installation has finished (used after a licence change)
/// </code>
/// </summary>
public sealed class InstallOptions
{
    public InstallMode? Mode { get; set; }
    public bool Quiet { get; set; }
    public bool Passive { get; set; }
    public bool AllUsers { get; set; }
    public bool Uninstall { get; set; }
    public bool Modify { get; set; }
    public bool DesktopShortcut { get; set; } = true;
    public string? Directory { get; set; }
    public bool Elevated { get; set; }
    public List<string> Components { get; } = [];
    public List<string> Select { get; } = [];
    public string? Language { get; set; }
    public List<string> LanguagePacks { get; } = [];
    /// <summary>/langpage: modify only the display language and language packs.</summary>
    public bool LanguagePage { get; set; }
    public bool Relaunch { get; set; }
    public bool AutoClose { get; set; }
    /// <summary>/update: look for updates of the installed version of LTS and install them.</summary>
    public bool Update { get; set; }
    /// <summary>/removesetups: with /uninstall, also delete .code 18 Setup copies and older versions.</summary>
    public bool RemoveSetups { get; set; }
    /// <summary>/keeplanguages: with /uninstall, leave the toolchains folder for the next installation.</summary>
    public bool KeepLanguages { get; set; }
    /// <summary>/repair: check every file of the installation against its release and put back what is missing or changed.</summary>
    public bool Repair { get; set; }

    /// <summary>The install starts right away without asking for the mode (command-line installs).</summary>
    public bool Immediate => Mode is not null || Quiet || Passive;

    public InstallMode EffectiveMode => Mode ?? InstallMode.Full;

    public string InstallDirectory => Directory ?? DefaultDirectory(AllUsers);

    public static string DefaultDirectory(bool allUsers) => allUsers
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Edition.Id)
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", Edition.Id);

    public static InstallOptions Parse(IReadOnlyList<string> args)
    {
        var o = new InstallOptions();
        for (int i = 0; i < args.Count; i++)
        {
            string body = args[i].TrimStart('/', '-');
            int eq = body.IndexOfAny(['=', ':']);
            string a = (eq > 0 ? body[..eq] : body).ToLowerInvariant();
            string? inlineValue = eq > 0 ? body[(eq + 1)..] : null;
            switch (a)
            {
                case "redist" or "redistributable" or "runtime": o.Mode = InstallMode.Full; break;   // the Redistributable is only installed with .code 18
                case "ide" or "full": o.Mode = InstallMode.Full; break;
                case "quiet" or "q" or "silent" or "s": o.Quiet = true; break;
                case "passive": o.Passive = true; break;
                case "allusers" or "machine": o.AllUsers = true; break;
                case "uninstall" or "remove" or "x": o.Uninstall = true; break;
                case "nodesktop": o.DesktopShortcut = false; break;
                case "elevated": o.Elevated = true; break;
                case "relaunch": o.Relaunch = true; break;
                case "autoclose" or "norestart": o.AutoClose = true; break;
                case "update" or "checkupdates": o.Update = true; break;
                case "removesetups": o.RemoveSetups = true; break;
                case "keeplanguages" or "keeptools": o.KeepLanguages = true; break;
                case "repair" or "fix": o.Repair = true; break;
                case "modify" or "change": o.Modify = true; break;
                case "langpage": o.Modify = true; o.LanguagePage = true; break;
                case "dir" or "d" or "installdir" or "targetdir":
                    string? value = inlineValue ?? (i + 1 < args.Count ? args[++i] : null);
                    if (!string.IsNullOrWhiteSpace(value)) o.Directory = Path.GetFullPath(Environment.ExpandEnvironmentVariables(value.Trim('"')));
                    break;
                case "components" or "tools":
                    o.Components.AddRange(List(inlineValue ?? (i + 1 < args.Count ? args[++i] : null)));
                    break;
                case "select":
                    o.Select.AddRange(List(inlineValue ?? (i + 1 < args.Count ? args[++i] : null)));
                    break;
                case "lang" or "language":
                    o.Language = (inlineValue ?? (i + 1 < args.Count ? args[++i] : null))?.Trim();
                    break;
                case "langpacks" or "languages":
                    o.LanguagePacks.AddRange(List(inlineValue ?? (i + 1 < args.Count ? args[++i] : null)));
                    break;
            }
        }
        return o;
    }

    private static IEnumerable<string> List(string? value) =>
        (value ?? "").Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>Rebuilds the command line (used when relaunching elevated).</summary>
    public string ToArguments()
    {
        var parts = new List<string>();
        if (Mode == InstallMode.Redistributable) parts.Add("/redist");
        if (Mode == InstallMode.Full) parts.Add("/ide");
        if (Quiet) parts.Add("/quiet");
        if (Passive) parts.Add("/passive");
        if (AllUsers) parts.Add("/allusers");
        if (Uninstall) parts.Add("/uninstall");
        if (Modify) parts.Add(LanguagePage ? "/langpage" : "/modify");
        if (!DesktopShortcut) parts.Add("/nodesktop");
        if (Relaunch) parts.Add("/relaunch");
        if (AutoClose) parts.Add("/autoclose");
        if (Update) parts.Add("/update");
        if (RemoveSetups) parts.Add("/removesetups");
        if (KeepLanguages) parts.Add("/keeplanguages");
        if (Repair) parts.Add("/repair");
        if (Directory is not null) parts.Add($"/dir \"{Directory}\"");
        if (Components.Count > 0) parts.Add("/components=" + string.Join(',', Components));
        if (Select.Count > 0) parts.Add("/select=" + string.Join(',', Select));
        if (Language is not null) parts.Add("/lang=" + Language);
        if (LanguagePacks.Count > 0) parts.Add("/langpacks=" + string.Join(',', LanguagePacks));
        parts.Add("/elevated");
        return string.Join(' ', parts);
    }

    public static bool IsAdministrator()
    {
        using var id = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
    }
}
