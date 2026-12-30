using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Code18.Branding;
using Code18.Toolchains;
using Microsoft.Win32;

namespace Code18.Installer.Engine;

public sealed record InstallProgress(double Fraction, string Status, string? Detail = null);

public sealed record InstalledProduct(string Directory, InstallMode Mode, string Version, bool AllUsers);

public sealed class InstallerException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>
/// Does the actual work: copies files, writes icons, registers .code/.code18, creates shortcuts and the
/// "Apps &amp; features" entry — and the reverse for uninstall. UI-agnostic; reports progress through <see cref="IProgress{T}"/>.
/// </summary>
public sealed class InstallerEngine(InstallOptions options)
{
    public const string ProductName = Edition.Product;
    public const string RedistName = ".code 18 Redistributable";
    private const string UninstallKeyName = Edition.Id;
    private const string StateKey = Edition.SetupStatePath;
    /// <summary>Set in the state while an uninstall runs; it stays when the uninstall is cut off.</summary>
    private const string UninstallingValue = "Uninstalling";
    public const string IdeExe = @"IDE\" + Edition.IdeFile;
    private const string AppPath = @"Software\Microsoft\Windows\CurrentVersion\App Paths\" + Edition.IdeFile;
    private const string RuntimeExe = @"Runtime\Code18.Runtime.exe";
    public const string SetupExe = @"Setup\" + Edition.SetupFile;

    private static readonly (string Ext, string ProgId, string Description, Code18Icon Icon)[] FileTypes =
    [
        (".code", FileTypeOwner.Prefix + "Code.1", "setup.reg.code", Code18Icon.CodeFile),
        (".code18", FileTypeOwner.Prefix + "Code18.1", "setup.reg.code18", Code18Icon.Code18File),
    ];

    private RegistryKey Root => options.AllUsers ? Registry.LocalMachine : Registry.CurrentUser;

    // ================================================================== queries

    /// <summary>
    /// The installed .code 18 of this user or of all users. What an uninstall that was cut off left behind, and an entry
    /// whose folder has neither the program nor Setup, are not an installed .code 18; the uninstall itself still finds
    /// them with <paramref name="unfinished"/>.
    /// </summary>
    public static InstalledProduct? FindInstalled(bool allUsers, bool unfinished = false)
    {
        using var key = (allUsers ? Registry.LocalMachine : Registry.CurrentUser).OpenSubKey(StateKey);
        if (key?.GetValue("InstallDir") is not string dir) return null;
        if (!unfinished && (key.GetValue(UninstallingValue) is not null || !(File.Exists(Path.Combine(dir, IdeExe)) || File.Exists(Path.Combine(dir, SetupExe))))) return null;
        var mode = Enum.TryParse<InstallMode>(key.GetValue("Mode") as string, out var m) ? m : InstallMode.Full;
        return new InstalledProduct(dir, mode, key.GetValue("Version") as string ?? "?", allUsers);
    }

    public static InstalledProduct? FindInstalled() => FindInstalled(false) ?? FindInstalled(true);

    public static string Version =>
        Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0]
        ?? "18.0.0";

    /// <summary>.code 18 processes running from <paramref name="directory"/> (they would lock files).</summary>
    public static List<Process> FindRunning(string directory)
    {
        var result = new List<Process>();
        string prefix = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory)) + Path.DirectorySeparatorChar;
        foreach (var name in new[] { Path.GetFileNameWithoutExtension(Edition.IdeFile), "Code18.Runtime" })
        foreach (var p in Process.GetProcessesByName(name))
        {
            try
            {
                if (p.MainModule?.FileName is { } f && f.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) { result.Add(p); continue; }
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException) { }
            p.Dispose();
        }
        return result;
    }

    public static void CloseRunning(string directory)
    {
        foreach (var p in FindRunning(directory))
        {
            using (p)
            {
                try
                {
                    if (!p.CloseMainWindow() || !p.WaitForExit(3000)) p.Kill(entireProcessTree: true);
                    p.WaitForExit(5000);
                }
                catch (InvalidOperationException) { }
            }
        }
    }

    // ================================================================== install

    public InstalledProduct Install(Payload payload, IProgress<InstallProgress> progress, CancellationToken ct)
    {
        string dir = options.InstallDirectory;
        var previous = FindInstalled(options.AllUsers);
        // Installing the Redistributable over a full install keeps the IDE (it is just refreshed).
        // Only the full product is installed; the Redistributable comes with it (InstallRuntime).
        bool ide = true;
        var mode = ide ? InstallMode.Full : InstallMode.Redistributable;

        progress.Report(new(0.01, Loc.T("setup.status.files"), dir));
        var files = payload.Select(ide).ToList();
        if (files.Count == 0)
            throw new InstallerException(Loc.T("setup.err.incomplete"));
        if (ide && !files.Any(f => f.RelativePath.Equals(IdeExe, StringComparison.OrdinalIgnoreCase)))
            throw new InstallerException(Loc.T("setup.err.noIde"));

        long total = files.Where(f => !IsRuntime(f)).Sum(f => f.Length);
        CheckDiskSpace(dir, total);
        if (FindRunning(dir) is { Count: > 0 } running)
        {
            running.ForEach(p => p.Dispose());
            throw new InstallerException(Loc.T("setup.err.running"));
        }

        CancelDeleteLater();
        Directory.CreateDirectory(dir);
        // The previous binaries are moved aside (so stale DLLs never linger) and put back if anything fails:
        // a failed installation leaves the previous one working, shortcuts included.
        var aside = new List<(string Live, string Old)>();
        try
        {
            // "Runtime" holds the retired Redistributable of earlier versions: it is moved aside and removed.
            foreach (var part in new[] { "IDE", "Runtime" })
            {
                string live = Path.Combine(dir, part), old = live + ".old";
                TryDeleteDirectory(old);
                if (!Directory.Exists(live)) continue;
                MoveDirectory(live, old);
                aside.Add((live, old));
            }
            var result = InstallFiles(payload, dir, ide, mode, files, total, progress, ct);
            AdoptKeptLanguages(dir, progress);
            foreach (var (_, old) in aside)
                try { Directory.Delete(old, recursive: true); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            return result;
        }
        catch
        {
            foreach (var (live, old) in aside)
            {
                try
                {
                    if (Directory.Exists(live)) Directory.Delete(live, recursive: true);
                    Directory.Move(old, live);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
            throw;
        }
    }

    /// <summary>
    /// Languages and tools kept by an earlier uninstall ("Keep the languages and tools") become part of this
    /// installation: the folder moves into it (when it is somewhere else) and every recorded path follows.
    /// When this installation already has languages of its own, the kept ones stay where they are.
    /// </summary>
    public static bool AdoptKeptLanguages(string dir, IProgress<InstallProgress>? progress = null)
    {
        if (ToolchainPaths.KeptRoot is not { } kept) return false;
        string target = Path.Combine(dir, "Toolchains");
        try
        {
            if (!string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(kept)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(target)), StringComparison.OrdinalIgnoreCase))
            {
                if (Directory.Exists(target) && Directory.EnumerateFileSystemEntries(target).Any()) return false;
                progress?.Report(new(0.99, Loc.T("setup.status.keptTools"), kept));
                if (Directory.Exists(target)) Directory.Delete(target);
                try
                {
                    Directory.Move(kept, target);
                }
                catch (IOException)
                {
                    // Another drive: copy, then remove the old folder.
                    CopyDirectory(kept, target);
                    TryDeleteDirectory(kept);
                }
                ToolchainPaths.SetRoot(target);
                ToolchainState.Rebase(kept, target);
                RebaseUninstallEntries(kept, target);
                // The folder of the old installation is empty now.
                if (Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(kept)) is { } oldDir && Directory.Exists(oldDir)
                    && !Directory.EnumerateFileSystemEntries(oldDir).Any())
                    TryDeleteDirectory(oldDir);
            }
            ToolchainPaths.ForgetKept();
            ToolchainLocator.Refresh();
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;   // they stay kept; the next installation or a repair tries again
        }
    }

    private static void CopyDirectory(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (string d in Directory.EnumerateDirectories(from, "*", SearchOption.AllDirectories))
            Directory.CreateDirectory(Path.Combine(to, Path.GetRelativePath(from, d)));
        foreach (string f in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
            File.Copy(f, Path.Combine(to, Path.GetRelativePath(from, f)), overwrite: true);
    }

    /// <summary>Toolchains that ran their own installer (RubyInstaller) have an Apps &amp; features entry that points into the folder.</summary>
    private static void RebaseUninstallEntries(string from, string to)
    {
        from = Path.TrimEndingDirectorySeparator(Path.GetFullPath(from));
        to = Path.TrimEndingDirectorySeparator(Path.GetFullPath(to));
        foreach (var hive in new[] { Registry.CurrentUser, Registry.LocalMachine })
        {
            try
            {
                using var root = hive.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall", writable: true);
                if (root is null) continue;
                foreach (string name in root.GetSubKeyNames())
                {
                    using var app = root.OpenSubKey(name, writable: true);
                    if (app?.GetValue("InstallLocation") is not string location
                        || !location.StartsWith(from, StringComparison.OrdinalIgnoreCase)) continue;
                    foreach (string value in new[] { "InstallLocation", "UninstallString", "QuietUninstallString", "DisplayIcon", "ModifyPath" })
                        if (app.GetValue(value) is string text)
                            app.SetValue(value, text.Replace(from, to, StringComparison.OrdinalIgnoreCase));
                }
            }
            catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException) { }
        }
    }

    private static void MoveDirectory(string from, string to)
    {
        for (int attempt = 0; ; attempt++)
        {
            try { Directory.Move(from, to); return; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                if (attempt == 9) throw new InstallerException(Loc.T("setup.err.delete", from, ex.Message), ex);
                Thread.Sleep(500);
            }
        }
    }

    private InstalledProduct InstallFiles(Payload payload, string dir, bool ide, InstallMode mode, List<Payload.Entry> files, long total,
                                          IProgress<InstallProgress> progress, CancellationToken ct)
    {
        // ---- files (0.02 .. 0.80)
        long done = 0;
        var buffer = new byte[1 << 17];
        foreach (var f in files.Where(f => !IsRuntime(f)))
        {
            ct.ThrowIfCancellationRequested();
            string target = SafeCombine(dir, f.RelativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            using (var src = f.Open())
            using (var dst = new FileStream(target, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16))
            {
                int n;
                while ((n = src.Read(buffer, 0, buffer.Length)) > 0)
                {
                    dst.Write(buffer, 0, n);
                    done += n;
                }
            }
            progress.Report(new(0.02 + 0.78 * (total == 0 ? 1 : (double)done / total), Loc.T("setup.status.files"), f.RelativePath));
        }

        // ---- legal files, icons, setup copy (0.80 .. 0.88)
        ct.ThrowIfCancellationRequested();
        progress.Report(new(0.81, Loc.T("setup.status.legal"), "LICENSE.txt, THIRD-PARTY-NOTICES.txt, PRIVACY.txt"));
        WriteLegalFiles(dir);
        progress.Report(new(0.84, Loc.T("setup.status.icons"), "Icons\\*.ico"));
        string icons = Path.Combine(dir, "Icons");
        Directory.CreateDirectory(icons);
        IconFactory.WriteAll(icons);
        CopySetup(dir);
        BackupSetup(Path.Combine(dir, SetupExe), options.AllUsers);
        progress.Report(new(0.86, Loc.T("setup.status.languages"), "Languages\\*.json"));
        // Language packs already in the folder are written again: an update brings their new texts too.
        InstallLanguagePacks(dir, options.Language, options.LanguagePacks.Concat(InstalledLanguagePacks(dir)));

        // ---- registry (0.88 .. 0.95)
        ct.ThrowIfCancellationRequested();
        progress.Report(new(0.88, Loc.T("setup.status.register"), ".code, .code18, .txt18"));
        RegisterFileTypes(dir, ide);
        RegisterApplication(dir, ide);
        RegisterShell(dir, ide);
        WriteUninstallEntry(dir, ide, total);
        WriteState(dir, mode);
        SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_IDLIST, IntPtr.Zero, IntPtr.Zero);

        // ---- shortcuts (0.95 .. 1.0)
        progress.Report(new(0.95, Loc.T("setup.status.shortcuts"), StartMenuFolder));
        CreateShortcuts(dir, ide);
        RemoveRetiredApps(dir);
        RetiredPackages.RemoveEverywhere();
        RefreshIconCache(dir);

        progress.Report(new(1.0, "", ""));
        return new InstalledProduct(dir, mode, Version, options.AllUsers);
    }

    private static void CheckDiskSpace(string dir, long bytes)
    {
        try
        {
            var drive = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(dir))!);
            long needed = bytes + 16L * 1024 * 1024;
            if (drive.IsReady && drive.AvailableFreeSpace < needed)
                throw new InstallerException(Loc.T("setup.err.disk", drive.Name, (needed / 1048576.0).ToString("0"), (drive.AvailableFreeSpace / 1048576.0).ToString("0")));
        }
        catch (ArgumentException) { /* UNC path etc. */ }
    }

    /// <summary>Zip-slip guard: entries may never escape the installation folder.</summary>
    private static string SafeCombine(string dir, string relative)
    {
        string root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(dir)) + Path.DirectorySeparatorChar;
        string full = Path.GetFullPath(Path.Combine(root, relative));
        if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            throw new InstallerException(Loc.T("setup.err.path", relative));
        return full;
    }

    /// <summary>LICENSE.txt, THIRD-PARTY-NOTICES.txt and PRIVACY.txt are embedded in Setup.exe and always land in the install root.</summary>
    public static readonly string[] LegalFiles = ["LICENSE.txt", "THIRD-PARTY-NOTICES.txt", "PRIVACY.txt"];

    public static void WriteLegalFiles(string dir)
    {
        var asm = Assembly.GetExecutingAssembly();
        foreach (var name in LegalFiles)
        {
            using var s = asm.GetManifestResourceStream("Code18." + name)
                          ?? throw new InstallerException(Loc.T("setup.err.embedded", name));
            using var f = File.Create(Path.Combine(dir, name));
            s.CopyTo(f);
        }
    }

    /// <summary>
    /// Copies the display language and the selected packs (with the base pack of every regional variant) from
    /// Setup into &lt;dir&gt;\Languages and records the display language. English (United States) is built in.
    /// </summary>
    public static void InstallLanguagePacks(string dir, string? displayLanguage, IEnumerable<string> packs)
    {
        var wanted = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Add(string? code)
        {
            var info = LanguageCatalog.Get(code);
            if (info is null || info.Code == LanguageCatalog.Default || !wanted.Add(info.Code)) return;
            Add(info.Base);
        }
        var list = packs.ToList();
        if (list.Any(p => p.Equals("all", StringComparison.OrdinalIgnoreCase))) list = LanguageCatalog.All.Select(l => l.Code).ToList();
        foreach (string p in list) Add(p);
        Add(displayLanguage);

        string target = Path.Combine(dir, "Languages");
        Directory.CreateDirectory(target);
        var asm = Assembly.GetExecutingAssembly();
        foreach (string code in wanted)
        {
            using var s = asm.GetManifestResourceStream($"Code18.Strings.{code}.json");
            if (s is null) continue;
            using var f = File.Create(Path.Combine(target, code + ".json"));
            s.CopyTo(f);
        }
        if (displayLanguage is not null && LanguageCatalog.Get(displayLanguage) is { } chosen) Loc.SavedLanguage = chosen.Code;
    }

    /// <summary>Language packs present in an installation folder.</summary>
    public static IReadOnlyList<string> InstalledLanguagePacks(string dir)
    {
        string folder = Path.Combine(dir, "Languages");
        return Directory.Exists(folder)
            ? Directory.EnumerateFiles(folder, "*.json").Select(Path.GetFileNameWithoutExtension).OfType<string>().ToList()
            : [];
    }

    /// <summary>
    /// A second copy of Setup outside the installation folder: Setup is what repairs .code 18, so it must survive
    /// when the installation folder is damaged. The IDE falls back to it, and downloads Setup when both are gone.
    /// </summary>
    public static string SetupBackupPath(bool allUsers) => Path.Combine(
        Environment.GetFolderPath(allUsers ? Environment.SpecialFolder.CommonApplicationData : Environment.SpecialFolder.LocalApplicationData),
        Edition.Id, "Setup", Edition.SetupFile);

    /// <summary>For all users the copy is in %ProgramData%, where every user may write: its folder is only for administrators.</summary>
    public static void PrepareBackupFolder(bool allUsers)
    {
        string folder = Path.GetDirectoryName(SetupBackupPath(allUsers))!;
        if (allUsers) ProtectedFolder.Create(folder);
        else Directory.CreateDirectory(folder);
    }

    public static void BackupSetup(string setup, bool allUsers)
    {
        try
        {
            string backup = SetupBackupPath(allUsers);
            if (!File.Exists(setup) || string.Equals(Path.GetFullPath(setup), backup, StringComparison.OrdinalIgnoreCase)) return;
            PrepareBackupFolder(allUsers);
            File.Copy(setup, backup, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException) { }
    }

    /// <summary>
    /// Repair outside the installation folder: file types, App Paths, the Start menu shortcut and the Apps &amp; features
    /// entry. Only what is missing or points elsewhere is written again; returns what was put back.
    /// </summary>
    public List<string> RepairSystem(InstalledProduct product, long bytes)
    {
        var done = new List<string>();
        string dir = product.Directory;
        bool ide = product.Mode == InstallMode.Full;
        string ideExe = Path.Combine(dir, IdeExe);
        string setup = Path.Combine(dir, SetupExe);
        bool Has(string key, string name, Func<string, bool> ok)
        {
            using var k = Root.OpenSubKey(key);
            return k?.GetValue(name) is string v && ok(v);
        }
        bool PointsToIde(string v) => v.Contains(ideExe, StringComparison.OrdinalIgnoreCase);

        if (ide)
        {
            bool types = FileTypes.All(t => HasOwner(t.Ext, t.ProgId)
                                         && Has($@"Software\Classes\{t.ProgId}\shell\open\command", "", PointsToIde)
                                         && Has($@"Software\Classes\{t.ProgId}\DefaultIcon", "", v => v.Contains(IconFactory.FileNames[t.Icon], StringComparison.OrdinalIgnoreCase))
                                         && File.Exists(Path.Combine(dir, "Icons", IconFactory.FileNames[t.Icon])))
                         && ShellIntegration.IsTextTypeRegistered(Root, ideExe)
                         && IconExtensions.All(ext => Logos.IconKeyFor("x" + ext) is not { } key || HasIconType(ext, key));
            bool HasOwner(string ext, string progId)
            {
                using var classes = Root.OpenSubKey(@"Software\Classes");
                return classes is not null && FileTypeOwner.HasOwner(classes, ext, progId);
            }
            bool HasIconType(string ext, string key)
            {
                using var owp = Root.OpenSubKey($@"Software\Classes\{ext}\OpenWithProgids");
                return owp?.GetValueNames().Contains(SourceProgIdFor(key)) == true
                       && Has($@"Software\Classes\{SourceProgIdFor(key)}\shell\open\command", "", PointsToIde)
                       && File.Exists(Path.Combine(dir, "Icons", IconFactory.SourceIconName(key)));
            }
            if (!types)
            {
                RegisterFileTypes(dir, ide);
                done.Add(Loc.T("setup.fix.item.types"));
            }
            if (!Has(AppPath, "", PointsToIde))
            {
                RegisterApplication(dir, ide);
                RegisterShell(dir, ide);
                done.Add(Loc.T("setup.fix.item.appPath"));
            }
            if (!ShellIntegration.IsRegistered(Root, ideExe))
            {
                RegisterShell(dir, ide);
                done.Add(Loc.T("setup.fix.item.shell"));
            }
            string link = Path.Combine(StartMenuFolder, ShortcutNames[0]);
            if (!File.Exists(link))
            {
                Directory.CreateDirectory(StartMenuFolder);
                ShellLink.Create(link, ideExe, iconPath: ideExe, description: Loc.T("setup.lnk.ide"));
                done.Add(Loc.T("setup.fix.item.startMenu"));
            }
        }
        if (!Has(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + UninstallKeyName, "UninstallString", v => v.Contains(setup, StringComparison.OrdinalIgnoreCase)))
        {
            WriteUninstallEntry(dir, ide, bytes, product.Version);
            done.Add(Loc.T("setup.fix.item.uninstall"));
        }
        if (File.Exists(setup) && !File.Exists(Path.Combine(StartMenuFolder, SetupShortcutName)))
        {
            CreateSetupShortcut(dir);
            done.Add(Loc.T("setup.fix.item.setupShortcut"));
        }
        // The folder of the installed languages as Build Tools (dotcode) look for it.
        if (Edition.LinkBuildTools(Root, dir)) done.Add(Loc.T("setup.lts.fix.link"));
        if (done.Count > 0) SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_IDLIST, IntPtr.Zero, IntPtr.Zero);
        return done;
    }

    private static void CopySetup(string dir)
    {
        string? self = Environment.ProcessPath;
        string target = Path.Combine(dir, SetupExe);
        if (self is null || string.Equals(Path.GetFullPath(self), target, StringComparison.OrdinalIgnoreCase)) return;
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Copy(self, target, overwrite: true);
        // Framework-dependent (non single-file) builds need their companion files too.
        string selfDir = Path.GetDirectoryName(self)!;
        foreach (var companion in Directory.EnumerateFiles(selfDir, "Code18LTSSetup.*").Concat(Directory.EnumerateFiles(selfDir, "Code18.*.dll")))
        {
            if (string.Equals(companion, self, StringComparison.OrdinalIgnoreCase)) continue;
            File.Copy(companion, Path.Combine(Path.GetDirectoryName(target)!, Path.GetFileName(companion)), overwrite: true);
        }
    }

    // ================================================================== registry

    private void RegisterFileTypes(string dir, bool ide)
    {
        using var classes = Root.CreateSubKey(@"Software\Classes");
        string ideExe = Path.Combine(dir, IdeExe);
        string icons = Path.Combine(dir, "Icons");
        RemoveFormerNames(classes);
        if (!ide) return;

        // .code / .code18 belong to .code 18: the IDE opens them as a project (their stored source) with the Inspector.
        // .txt18 is the .code 18 text format: the IDE opens it as a document.
        foreach (var (ext, progId, description, icon) in FileTypes)
        {
            Register(classes, progId, Loc.T(description), Path.Combine(icons, IconFactory.FileNames[icon]), ideExe);
            FileTypeOwner.Claim(classes, ext, progId);
        }
        // .txt18: the same type the IDE puts back by itself, with the New menu, search and preview handlers.
        ShellIntegration.RegisterTextType(classes, ideExe, Loc.T("setup.reg.txt18"));

        // Source files of every supported language and developer files with a logo (Markdown, JSON, YAML, Docker ...):
        // one type per logo with its own icon (the .code 18 page with the logo). The type is always offered in
        // "Open with"; it becomes the default only where no program is set, so only then Explorer shows the icon.
        var registered = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string ext in IconExtensions)
        {
            if (Logos.IconKeyFor("x" + ext) is not { } key) continue;
            string progId = SourceProgIdFor(key);
            if (registered.Add(progId))
                Register(classes, progId, Loc.T("setup.reg.source"), Path.Combine(icons, IconFactory.SourceIconName(key)), ideExe);
            using var e = classes.CreateSubKey(ext);
            using (var owp = e.CreateSubKey("OpenWithProgids")) owp.SetValue(progId, Array.Empty<byte>(), RegistryValueKind.None);
            bool hasDefault;
            using (var merged = Registry.ClassesRoot.OpenSubKey(ext)) hasDefault = merged?.GetValue("") is string { Length: > 0 } current && current != progId;
            if (!hasDefault) e.SetValue("", progId);
        }
    }

    private static void Register(RegistryKey classes, string progId, string description, string icon, string ideExe)
    {
        classes.DeleteSubKeyTree(progId, false);
        using var key = classes.CreateSubKey(progId);
        key.SetValue("", description);
        using (var di = key.CreateSubKey("DefaultIcon")) di.SetValue("", $"\"{icon}\",0");
        using var cmd = key.CreateSubKey(@"shell\open\command");
        cmd.SetValue("", $"\"{ideExe}\" \"%1\"");
    }

    private static string SourceProgIdFor(string logoKey) => FileTypeOwner.Prefix + "Source." + logoKey;

    /// <summary>Extensions with a logo icon: the languages .code 18 builds and the developer file types with a logo.</summary>
    private static IEnumerable<string> IconExtensions =>
        SourceExtensions.Concat(DevFileTypes.Logos.Select(l => l.Ext)).Distinct(StringComparer.OrdinalIgnoreCase);

    /// <summary>Removes the per-language source types (and makes Windows forget them as the default).</summary>
    private static void RemoveLanguageTypes(RegistryKey classes)
    {
        foreach (string ext in IconExtensions)
        {
            if (Logos.IconKeyFor("x" + ext) is not { } key) continue;
            string progId = SourceProgIdFor(key);
            Guarded(ext, () =>
            {
                using var e = classes.OpenSubKey(ext, writable: true);
                if (e?.GetValue("") is string current && current == progId && !FileTypeOwner.Release(classes, ext, progId)) e.DeleteValue("", false);
            });
            RemoveSourceAssociation(classes, progId, [ext]);
        }
    }

    /// <summary>
    /// Removes the .code / .code18 / .txt18 registrations (earlier versions let the Redistributable open the programs);
    /// an extension key that belongs to .code 18 goes with its New menu entry and text handlers.
    /// </summary>
    private static void RemoveContainerTypes(RegistryKey classes)
    {
        foreach (var (ext, progId, _, _) in FileTypes)
        {
            classes.DeleteSubKeyTree(progId, false);
            if (FileTypeOwner.Release(classes, ext, progId)) continue;   // the other edition opens these files now
            using var e = classes.OpenSubKey(ext, writable: true);
            if (e is null) continue;
            bool ours = string.Equals(e.GetValue("") as string, progId, StringComparison.Ordinal);
            if (ours) { e.Close(); classes.DeleteSubKeyTree(ext, false); }
        }
        ShellIntegration.UnregisterTextType(classes);
    }

    /// <summary>
    /// The first builds of LTS 18.1.23 used the names of the regular .code 18 for their file types and Explorer commands.
    /// The ones that still open LTS are removed; the ones of an installed regular .code 18 are left alone.
    /// </summary>
    private static void RemoveFormerNames(RegistryKey classes)
    {
        bool OpensLts(string key)
        {
            using var k = classes.OpenSubKey(key);
            return k?.GetValue("") is string command && command.Contains(Edition.IdeFile, StringComparison.OrdinalIgnoreCase);
        }
        foreach (string progId in classes.GetSubKeyNames().Where(n => n.StartsWith("Code18.", StringComparison.OrdinalIgnoreCase)).ToList())
        {
            if (!OpensLts(progId + @"\shell\open\command")) continue;
            foreach (string ext in IconExtensions.Concat(DevFileTypes.All.Select(t => t.Ext)).Concat([".code", ".code18", ShellIntegration.TextExtension]).Distinct(StringComparer.OrdinalIgnoreCase))
                Guarded(ext, () =>
                {
                    using (var owp = classes.OpenSubKey(ext + @"\OpenWithProgids", writable: true)) owp?.DeleteValue(progId, false);
                    using var e = classes.OpenSubKey(ext, writable: true);
                    if (e?.GetValue("") as string == progId) e.DeleteValue("", false);
                });
            Guarded(progId, () => classes.DeleteSubKeyTree(progId, false));
        }
        var parents = new List<string> { @"Directory\shell", @"Directory\Background\shell" };
        using (var types = classes.OpenSubKey("SystemFileAssociations"))
            if (types is not null) parents.AddRange(types.GetSubKeyNames().Select(n => $@"SystemFileAssociations\{n}\shell"));
        foreach (string parent in parents)
            if (OpensLts(parent + @"\Code18.Open\command")) Guarded(parent, () => classes.DeleteSubKeyTree(parent + @"\Code18.Open", false));
    }

    /// <summary>Source files offered in "Open with" (project files included).</summary>
    public static readonly string[] SourceExtensions =
    [
        ".py", ".pyw", ".cs", ".fs", ".vb", ".csproj", ".fsproj", ".vbproj", ".c", ".h", ".cpp", ".hpp", ".cc", ".rs", ".go", ".zig",
        ".js", ".mjs", ".ts", ".java", ".kt", ".php", ".rb", ".dart", ".fsx", ".cxx", ".hh", ".hxx", ".cjs", ".mts", ".cts", ".tsx",
        ".kts", ".sln", ".swift",
    ];

    private static void RemoveSourceAssociation(RegistryKey classes, string progId, IEnumerable<string> extensions)
    {
        Guarded(progId, () => classes.DeleteSubKeyTree(progId, false));
        foreach (string ext in extensions) Guarded(ext, () => RemoveSourceAssociation(classes, progId, ext));
    }

    private static void RemoveSourceAssociation(RegistryKey classes, string progId, string ext)
    {
        bool empty;
        using (var owp = classes.OpenSubKey(ext + @"\OpenWithProgids", writable: true))
        {
            if (owp is null) return;
            owp.DeleteValue(progId, false);
            empty = owp is { ValueCount: 0, SubKeyCount: 0 };
        }
        if (empty) classes.DeleteSubKey(ext + @"\OpenWithProgids", false);
        bool extEmpty;
        using (var e = classes.OpenSubKey(ext))
            extEmpty = e is { ValueCount: 0, SubKeyCount: 0 };
        if (extEmpty) classes.DeleteSubKey(ext, false);
    }

    /// <summary>
    /// One file type. Other programs protect keys of their types against deletion (Unity does it for .unity): such a key
    /// stays, without the entry of .code 18, and neither an installation nor an uninstall stops because of it.
    /// </summary>
    private static void Guarded(string what, Action work)
    {
        try { work(); }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException or InvalidOperationException)
        {
            App.Log($"  file type {what}: {ex.GetType().Name}: {ex.Message}");
        }
    }

    private void RegisterApplication(string dir, bool ide)
    {
        using var classes = Root.CreateSubKey(@"Software\Classes\Applications");
        classes.DeleteSubKeyTree("Code18.Runtime.exe", false);
        Root.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\App Paths\Code18.Runtime.exe", false);
        if (!ide) return;
        classes.DeleteSubKeyTree(Edition.IdeFile, false);
        using (var app = classes.CreateSubKey(Edition.IdeFile))
        {
            app.SetValue("FriendlyAppName", ProductName);
            using var st = app.CreateSubKey("SupportedTypes");
            foreach (var t in SourceExtensions) st.SetValue(t, "");
        }
        using (var paths = Root.CreateSubKey(AppPath))
        {
            paths.SetValue("", Path.Combine(dir, IdeExe));
            paths.SetValue("Path", Path.Combine(dir, "IDE"));
        }
    }

    /// <summary>"Open with" for every developer file type and "Open in .code 18" on those files and on folders.</summary>
    private void RegisterShell(string dir, bool ide)
    {
        ShellIntegration.Unregister(Root);
        if (ide) ShellIntegration.Register(Root, Path.Combine(dir, IdeExe), Loc.Language, Loc.T("setup.reg.source"));
    }

    private void WriteUninstallEntry(string dir, bool ide, long bytes, string? version = null)
    {
        using var key = Root.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + UninstallKeyName);
        string setup = Path.Combine(dir, SetupExe);
        string scope = options.AllUsers ? " /allusers" : "";
        key.SetValue("DisplayName", ide ? ProductName : RedistName);
        key.SetValue("DisplayVersion", version ?? Version);
        key.SetValue("Publisher", ".code 18");
        key.SetValue("DisplayIcon", $"\"{Path.Combine(dir, "Icons", IconFactory.FileNames[ide ? Code18Icon.Ide : Code18Icon.Runtime])}\"");
        key.SetValue("InstallLocation", dir);
        key.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
        key.SetValue("UninstallString", $"\"{setup}\" /uninstall{scope}");
        key.SetValue("QuietUninstallString", $"\"{setup}\" /uninstall /quiet{scope}");
        key.SetValue("EstimatedSize", (int)Math.Min(int.MaxValue, bytes / 1024), RegistryValueKind.DWord);
        // "Modify" in Apps & features opens Setup on the Languages and tools page.
        key.SetValue("ModifyPath", $"\"{setup}\" /modify{scope}");
        key.SetValue("NoModify", 0, RegistryValueKind.DWord);
        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
    }

    private void WriteState(string dir, InstallMode mode)
    {
        using var key = Root.CreateSubKey(StateKey);
        key.SetValue("InstallDir", dir);
        key.SetValue("Mode", mode.ToString());
        key.SetValue("Version", Version);
        key.SetValue("Edition", Edition.Name);
        key.DeleteValue(UninstallingValue, false);
        Edition.LinkBuildTools(Root, dir);
    }

    // ================================================================== shortcuts

    private string StartMenuFolder => Path.Combine(
        Environment.GetFolderPath(options.AllUsers ? Environment.SpecialFolder.CommonPrograms : Environment.SpecialFolder.Programs), ProductName);

    private string DesktopFolder => Environment.GetFolderPath(
        options.AllUsers ? Environment.SpecialFolder.CommonDesktopDirectory : Environment.SpecialFolder.DesktopDirectory);

    private static readonly string[] ShortcutNames = [ProductName + ".lnk", RedistName + ".lnk"];

    /// <summary>Start menu shortcut of the installed Setup copy, so that Windows Search finds Setup.</summary>
    private const string SetupShortcutName = ProductName + " Setup.lnk";

    private void CreateSetupShortcut(string dir)
    {
        string setup = Path.Combine(dir, SetupExe);
        if (!File.Exists(setup)) return;
        Directory.CreateDirectory(StartMenuFolder);
        string link = Path.Combine(StartMenuFolder, SetupShortcutName);
        TryDeleteFile(link);
        ShellLink.Create(link, setup, iconPath: setup, description: Loc.T("setup.lnk.setup"));
    }

    /// <summary>True when the user still has the .code 18 desktop shortcut (an update keeps that choice).</summary>
    public static bool HasDesktopShortcut() =>
        new[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.CommonDesktopDirectory }
            .Any(f => File.Exists(Path.Combine(Environment.GetFolderPath(f), ShortcutNames[0])));

    private void CreateShortcuts(string dir, bool ide)
    {
        string ideExe = Path.Combine(dir, IdeExe);
        string icons = Path.Combine(dir, "Icons");
        // The icon comes from the program itself (Windows Search kept the old picture cached for the old ide.ico
        // path), and the shortcuts are recreated so that the cache entry of the old file is not reused.
        TryDeleteFile(Path.Combine(StartMenuFolder, ShortcutNames[0]));
        if (ide)
            ShellLink.Create(Path.Combine(StartMenuFolder, ShortcutNames[0]), ideExe,
                iconPath: ideExe, description: Loc.T("setup.lnk.ide"));
        CreateSetupShortcut(dir);
        // The Redistributable is a set of libraries: it has no shortcuts (earlier versions had them).
        TryDeleteFile(Path.Combine(StartMenuFolder, ShortcutNames[1]));
        TryDeleteFile(Path.Combine(DesktopFolder, ShortcutNames[1]));

        if (options.DesktopShortcut && ide)
        {
            TryDeleteFile(Path.Combine(DesktopFolder, ShortcutNames[0]));
            ShellLink.Create(Path.Combine(DesktopFolder, ShortcutNames[0]), ideExe, iconPath: ideExe, description: Loc.T("setup.lnk.ide"));
        }
    }

    private static bool IsRuntime(Payload.Entry e) => e.RelativePath.StartsWith(@"Runtime\", StringComparison.OrdinalIgnoreCase);

    // ================================================================== uninstall

    /// <summary>Earlier versions installed Collate and .vision; an update removes them (user data stays).</summary>
    private void RemoveRetiredApps(string dir)
    {
        foreach (var (folder, link) in new[] { ("Collate", "Collate.lnk"), ("Vision", ".vision.lnk") })
        {
            foreach (var programs in new[] { Environment.SpecialFolder.Programs, Environment.SpecialFolder.CommonPrograms })
                TryDeleteFile(Path.Combine(Environment.GetFolderPath(programs), link));
            TryDeleteDirectory(Path.Combine(dir, folder));
        }
    }

    /// <summary>What a program still used when .code 18 was removed; it is deleted in the background right after.</summary>
    public List<string> Leftovers { get; } = [];

    /// <summary>
    /// Removes .code 18. Nothing stops it halfway: a file or folder another program holds for a moment is deleted later,
    /// a registry key that cannot be changed is skipped, and both are written to %TEMP%\code18-lts-setup.log. The program
    /// files go first and the entry in the installed apps last, so an uninstall that is cut off (power, Task Manager) can
    /// be started again; until then Setup does not take what is left for an installed .code 18.
    /// </summary>
    public void Uninstall(IProgress<InstallProgress> progress)
    {
        var installed = FindInstalled(options.AllUsers, unfinished: true)
                        ?? throw new InstallerException(Loc.T(options.AllUsers ? "setup.err.notInstalled.allusers" : "setup.err.notInstalled.user"));
        string dir = installed.Directory;
        App.Log($"Uninstall {installed.Version} from {dir}");

        progress.Report(new(0.02, Loc.T("setup.status.closing"), dir));
        Step("mark", () =>
        {
            using var key = Root.CreateSubKey(StateKey);
            key.SetValue(UninstallingValue, 1, RegistryValueKind.DWord);
        });
        Step("close", () => CloseRunning(dir));

        // ---- program files; the languages folder and the folder this Setup runs from come later
        string toolchains = Path.Combine(dir, "Toolchains");
        string? self = Environment.ProcessPath is { } p ? Path.GetFullPath(p) : null;
        string root = Path.TrimEndingDirectorySeparator(dir) + Path.DirectorySeparatorChar;
        bool runningFromInside = self is not null && self.StartsWith(root, StringComparison.OrdinalIgnoreCase);
        progress.Report(new(0.05, Loc.T("setup.status.removeFiles"), dir));
        var entries = new List<string>();
        Step("list", () => entries.AddRange(Directory.EnumerateFileSystemEntries(dir).Where(e => !string.Equals(e, toolchains, StringComparison.OrdinalIgnoreCase))));
        string? holdsSelf = null;
        for (int i = 0; i < entries.Count; i++)
        {
            string e = entries[i];
            if (runningFromInside && (self!.StartsWith(e + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                                      || string.Equals(self, e, StringComparison.OrdinalIgnoreCase)))
            {
                holdsSelf = e;
                continue;
            }
            if (!Remove(e)) Leftovers.Add(e);
            progress.Report(new(0.05 + 0.35 * (i + 1) / entries.Count, Loc.T("setup.status.removeFiles"), e));
        }

        // ---- "Keep the languages and tools": the toolchains folder stays for the next installation (its download cache goes).
        ToolchainPaths.SetRoot(toolchains);
        bool keep = options.KeepLanguages && ToolchainState.Load().Count > 0;
        if (keep)
        {
            progress.Report(new(0.45, Loc.T("setup.status.keepTools"), toolchains));
            TryDeleteDirectory(ToolchainPaths.DownloadsDirectory);
            TryDeleteDirectory(ToolchainPaths.StagingDirectory);
        }
        else
        {
            // Toolchains that ran their own installer (RubyInstaller) have an uninstaller and an Apps & features entry.
            progress.Report(new(0.45, Loc.T("setup.status.removeTools"), toolchains));
            foreach (var t in ToolchainState.Load()) Step("toolchain " + t.Id, () => ToolchainInstaller.Uninstall(t.Id));
            if (!Remove(toolchains)) Leftovers.Add(toolchains);
        }

        // ---- shortcuts and registry
        progress.Report(new(0.80, Loc.T("setup.status.removeShortcuts"), StartMenuFolder));
        if (!Remove(StartMenuFolder)) Leftovers.Add(StartMenuFolder);
        foreach (var name in ShortcutNames) TryDeleteFile(Path.Combine(DesktopFolder, name));
        Step("retired apps", () => RemoveRetiredApps(dir));
        Step("retired packages", () => RetiredPackages.RemoveEverywhere());

        progress.Report(new(0.86, Loc.T("setup.status.unregister"), null));
        Step("file types", () =>
        {
            using var classes = Root.OpenSubKey(@"Software\Classes", writable: true);
            if (classes is null) return;
            Step("container types", () => RemoveContainerTypes(classes));
            Step("former names", () => RemoveFormerNames(classes));
            Step("language types", () => RemoveLanguageTypes(classes));
            Step("applications", () => classes.DeleteSubKeyTree(@"Applications\Code18.Runtime.exe", false));
            Step("applications", () => classes.DeleteSubKeyTree(@"Applications\" + Edition.IdeFile, false));
        });
        Step("shell", () => ShellIntegration.Unregister(Root));
        // The IDE keeps the command text in the display language for this user, also for an installation for all users.
        if (Root != Registry.CurrentUser) Step("shell of the user", () => ShellIntegration.Unregister(Registry.CurrentUser));
        Step("app paths", () => Root.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\App Paths\Code18.Runtime.exe", false));
        Step("app paths", () => Root.DeleteSubKeyTree(AppPath, false));
        string backup = Path.GetDirectoryName(SetupBackupPath(options.AllUsers))!;
        if (!Remove(backup)) Leftovers.Add(backup);

        if (keep) Step("keep", () => ToolchainPaths.Keep(toolchains, options.AllUsers));
        else if (ToolchainPaths.KeptRoot is { } kept && kept.StartsWith(root, StringComparison.OrdinalIgnoreCase)) Step("forget", ToolchainPaths.ForgetKept);

        // The state and the entry in the installed apps: from here on .code 18 is not installed any more.
        Step("state", () => Root.DeleteSubKeyTree(Edition.RegistryPath, false));
        Step("build tools link", () => Edition.UnlinkBuildTools(Root));
        Step("installed apps", () => Root.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + UninstallKeyName, false));
        SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_IDLIST, IntPtr.Zero, IntPtr.Zero);

        // ---- what is still in use, and the folder this Setup runs from: deleted once this process has ended
        var later = new List<string>(Leftovers);
        if (keep) { if (holdsSelf is not null) later.Add(holdsSelf); }
        else if (runningFromInside || !Remove(dir)) later.Add(dir);

        if (options.RemoveSetups)
        {
            var copies = FindSetupCopies();
            for (int i = 0; i < copies.Count; i++)
            {
                progress.Report(new(0.96 + 0.04 * (i + 1) / copies.Count, Loc.T("setup.status.removeSetups"), copies[i]));
                if (string.Equals(copies[i], self, StringComparison.OrdinalIgnoreCase)) later.Add(copies[i]);
                else TryDeleteFile(copies[i]);
            }
        }
        if (later.Count > 0) Step("later", () => DeleteLater(later));
        foreach (string left in Leftovers) App.Log($"  in use, deleted later: {left}");
        App.Log("Uninstalled.");
        progress.Report(new(1.0, "", null));
    }

    /// <summary>One part of the uninstall: when it fails, the reason goes to the log and the rest goes on.</summary>
    private static void Step(string name, Action work)
    {
        try { work(); }
        catch (Exception ex) when (ex is not OutOfMemoryException) { App.Log($"  {name}: {ex.GetType().Name}: {ex.Message}"); }
    }

    private static bool Remove(string path)
    {
        if (Directory.Exists(path)) return TryDeleteDirectory(path);
        TryDeleteFile(path);
        return !File.Exists(path);
    }

    /// <summary>
    /// LTS Setup files outside the installation: downloads, copies and older versions in the usual places (Downloads,
    /// Desktop, Documents and the update cache). Only files that really are .code 18 LTS Setup are listed; the Setup of the
    /// regular .code 18 belongs to another product and stays.
    /// </summary>
    public static List<string> FindSetupCopies()
    {
        string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var places = new[]
        {
            (Path.Combine(profile, "Downloads"), 3),
            (Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), 3),
            (Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), 3),
            (Path.Combine(Path.GetTempPath(), Edition.Id + "-update"), 2),
            (Path.GetTempPath(), 1),
        };
        var found = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (folder, depth) in places)
        {
            if (!Directory.Exists(folder)) continue;
            var options = new EnumerationOptions { RecurseSubdirectories = depth > 1, MaxRecursionDepth = depth - 1, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.System };
            try
            {
                foreach (string file in Directory.EnumerateFiles(folder, "Code18LTSSetup*.exe", options))
                    if (IsCode18Setup(file)) found.Add(Path.GetFullPath(file));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        return [.. found];
    }

    private static bool IsCode18Setup(string file)
    {
        try
        {
            var info = FileVersionInfo.GetVersionInfo(file);
            return (info.ProductName ?? "").Contains(Edition.Product, StringComparison.OrdinalIgnoreCase)
                   || (info.OriginalFilename ?? "").StartsWith("Code18LTSSetup", StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    /// <summary>
    /// The icon files keep their paths between versions, so Windows (Start, search, taskbar) would keep showing the
    /// cached old picture: rebuild the shell icon cache.
    /// </summary>
    private static void RefreshIconCache(string dir)
    {
        // Windows 10/11 search keeps its own PNG copy of every app icon, named after the program path
        // (C:\Users\...\Code18LTS.IDE.exe -> C__Users_..._Code18LTS_IDE_exe). It is never refreshed, so remove ours.
        try
        {
            string prefix = dir.TrimEnd('\\').Replace(':', '_').Replace('\\', '_').Replace('.', '_').Replace(' ', '_');
            foreach (string package in new[] { "Microsoft.Windows.Search_cw5n1h2txyewy", "Microsoft.Windows.Cortana_cw5n1h2txyewy" })
            {
                string cache = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Packages", package, "LocalState", "AppIconCache");
                if (!Directory.Exists(cache)) continue;
                foreach (string file in Directory.EnumerateFiles(cache, "*", SearchOption.AllDirectories))
                    if (Path.GetFileName(file).StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                        TryDeleteFile(file);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        try
        {
            string tool = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "ie4uinit.exe");
            if (File.Exists(tool))
                using (var p = Process.Start(new ProcessStartInfo(tool, "-show") { CreateNoWindow = true, UseShellExecute = false }))
                    p?.WaitForExit(15000);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException) { }
        SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_IDLIST, IntPtr.Zero, IntPtr.Zero);
        // Windows 10 search keeps its own icon cache in these shell processes; they restart by themselves.
        foreach (string name in new[] { "SearchApp", "SearchUI", "SearchHost", "StartMenuExperienceHost" })
            foreach (var p in Process.GetProcessesByName(name))
                try { p.Kill(); } catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException) { } finally { p.Dispose(); }
    }

    /// <summary>Present while something of an uninstall is still to be deleted; a new installation removes it first.</summary>
    private static string LaterMark => Path.Combine(Path.GetTempPath(), Edition.Id + "-uninstall.pending");

    /// <summary>
    /// Deletes files and folders after this process has ended (the uninstaller lives in the folder it deletes) and when
    /// the programs that use them let go: a hidden cmd tries for about two minutes, and stops as soon as .code 18 is
    /// installed again.
    /// </summary>
    private static void DeleteLater(IEnumerable<string> paths)
    {
        File.WriteAllText(LaterMark, "");
        foreach (string path in paths.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            string delete = Directory.Exists(path) ? $"rd /s /q \"{path}\"" : $"del /f /q \"{path}\"";
            string command = $"for /l %i in (1,1,40) do @if exist \"{LaterMark}\" if exist \"{path}\" ({SystemPrograms.Ping} 127.0.0.1 -n 4 >nul & if exist \"{LaterMark}\" {delete} 2>nul)";
            Process.Start(new ProcessStartInfo(SystemPrograms.Cmd, $"/d /s /c \"{command}\"")
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                WorkingDirectory = Environment.SystemDirectory,
            })?.Dispose();
        }
    }

    private static void CancelDeleteLater() => TryDeleteFile(LaterMark);

    /// <summary>
    /// Deletes a folder. Explorer, the Start menu or a virus scanner can hold it for a moment, so it is tried for about
    /// three seconds; false when it is still there. Never throws: what cannot be deleted now must not stop the work.
    /// </summary>
    private static bool TryDeleteDirectory(string path)
    {
        for (int attempt = 0; ; attempt++)
        {
            try
            {
                if (Directory.Exists(path)) Directory.Delete(path, recursive: true);
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                if (!Directory.Exists(path)) return true;
                if (attempt == 9) return false;
                if (attempt == 0) ClearReadOnly(path);
                Thread.Sleep(300);
            }
        }
    }

    private static void ClearReadOnly(string folder)
    {
        try
        {
            foreach (var f in new DirectoryInfo(folder).EnumerateFiles("*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint }))
                if (f.IsReadOnly) f.IsReadOnly = false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private static void TryDeleteFile(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    // ================================================================== shell notify

    private const int SHCNE_ASSOCCHANGED = 0x08000000;
    private const int SHCNF_IDLIST = 0;

    [DllImport("shell32.dll")]
    private static extern void SHChangeNotify(int wEventId, int uFlags, IntPtr dwItem1, IntPtr dwItem2);
}
