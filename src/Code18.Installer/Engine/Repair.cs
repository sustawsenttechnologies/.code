using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using Code18.Branding;

namespace Code18.Installer.Engine;

/// <summary>
/// What a repair found: files checked, the ones put back (missing) or replaced (changed), system entries written again
/// (registry, shortcuts, Setup copy, settings) and problems Repair cannot solve itself (a removed toolchain).
/// </summary>
public sealed record RepairReport(int Checked, IReadOnlyList<string> Restored, IReadOnlyList<string> Replaced,
                                  IReadOnlyList<string> Fixed, IReadOnlyList<string> Problems);

/// <summary>
/// Repairs an installation without reinstalling it: every product file is compared with the release of the
/// installed version (downloaded from GitHub) and only missing or changed files are written again.
/// Everything else .code 18 puts on the computer is checked as well: the Setup copy, file types, "Open with" and the
/// "Open in .code 18" commands in Explorer, App Paths, Start menu
/// shortcut, Apps &amp; features entry, the sample project in Documents, the settings file and installed toolchains.
/// Projects and settings are never overwritten. Any new place .code 18 writes to must be added here too.
/// </summary>
public static class Repair
{
    /// <summary>Size of the installation by part, largest first (IDE, Toolchains, Setup, Languages, Icons, other).</summary>
    public static List<(string Part, long Bytes)> Breakdown(string dir)
    {
        var parts = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        foreach (var f in new DirectoryInfo(dir).EnumerateFiles("*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true }))
        {
            string rel = Path.GetRelativePath(dir, f.FullName);
            int slash = rel.IndexOf('\\');
            string part = slash > 0 ? rel[..slash] : "";
            if (part is not ("IDE" or "Toolchains" or "Setup" or "Languages" or "Icons")) part = "";
            parts[part] = parts.GetValueOrDefault(part) + f.Length;
        }
        return parts.Select(p => (p.Key, p.Value)).OrderByDescending(p => p.Value).ToList();
    }

    public static RepairReport Run(InstalledProduct product, IProgress<InstallProgress> progress, CancellationToken ct)
    {
        string dir = product.Directory;
        string version = UpdateFeed.Parse(product.Version).ToString(3);

        // ---- 1. scan (0 .. 0.1)
        var installed = Directory.EnumerateFiles(dir, "*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true })
            .Where(f => !Path.GetRelativePath(dir, f).StartsWith(@"Toolchains\", StringComparison.OrdinalIgnoreCase)).ToList();
        for (int i = 0; i < installed.Count; i++)
            if (i % 25 == 0) progress.Report(new(0.1 * i / Math.Max(1, installed.Count), Loc.T("setup.fix.scanning"), Path.GetRelativePath(dir, installed[i])));
        foreach (string old in installed.Where(f => f.EndsWith(".repair-old", StringComparison.OrdinalIgnoreCase)))
            try { File.Delete(old); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }

        // ---- 2. the release of the installed version (0.1 .. 0.5)
        progress.Report(new(0.1, Loc.T("setup.fix.finding", version), Loc.T("setup.upd.source", UpdateFeed.Repository)));
        string setup;
        using (var http = UpdateFeed.CreateClient())
        {
            var release = UpdateFeed.FindVersionAsync(http, version, ct).GetAwaiter().GetResult()
                          ?? throw new InstallerException(Loc.T("setup.fix.noRelease", version));
            setup = UpdateFeed.DownloadAsync(http, release,
                (done, total) => progress.Report(new(0.1 + 0.4 * done / total, Loc.T("setup.fix.downloading", version), $"{Loc.Size(done)} / {Loc.Size(total)}")),
                ct).GetAwaiter().GetResult();
        }
        using var payload = Payload.FromSetup(setup) ?? throw new InstallerException(Loc.T("setup.upd.corrupt"));

        // ---- 3. compare and repair (0.5 .. 0.95)
        var restored = new List<string>();
        var replaced = new List<string>();
        int checkedCount = 0;
        void Check(string rel, Func<Stream> open, long length)
        {
            ct.ThrowIfCancellationRequested();
            checkedCount++;
            string target = Path.GetFullPath(Path.Combine(dir, rel));
            if (!target.StartsWith(Path.TrimEndingDirectorySeparator(Path.GetFullPath(dir)) + "\\", StringComparison.OrdinalIgnoreCase)) return;
            bool exists = File.Exists(target);
            if (exists && new FileInfo(target).Length == length && SameHash(target, open)) return;
            Write(target, open);
            (exists ? replaced : restored).Add(rel);
        }

        var files = payload.Select(product.Mode == InstallMode.Full)
            .Where(e => !e.RelativePath.StartsWith(@"Runtime\", StringComparison.OrdinalIgnoreCase)).ToList();
        for (int i = 0; i < files.Count; i++)
        {
            progress.Report(new(0.5 + 0.4 * i / Math.Max(1, files.Count), Loc.T("setup.fix.checking"), files[i].RelativePath));
            Check(files[i].RelativePath, files[i].Open, files[i].Length);
        }

        progress.Report(new(0.9, Loc.T("setup.fix.checking"), "LICENSE.txt, THIRD-PARTY-NOTICES.txt, PRIVACY.txt, Setup"));
        var asm = Assembly.GetExecutingAssembly();
        bool sameVersion = UpdateFeed.Parse(InstallerEngine.Version) == UpdateFeed.Parse(version);
        if (sameVersion && Resource(asm, "Code18.LICENSE.txt") is { } license) Check("LICENSE.txt", () => new MemoryStream(license), license.Length);
        if (sameVersion && Resource(asm, "Code18.PRIVACY.txt") is { } privacy) Check("PRIVACY.txt", () => new MemoryStream(privacy), privacy.Length);
        if (payload.Entries.FirstOrDefault(e => e.RelativePath.Equals(@"IDE\THIRD-PARTY-NOTICES.txt", StringComparison.OrdinalIgnoreCase)) is { } notices)
            Check("THIRD-PARTY-NOTICES.txt", notices.Open, notices.Length);
        Check(InstallerEngine.SetupExe, () => File.OpenRead(setup), new FileInfo(setup).Length);

        // Language packs and icons come from this Setup: only when it is the installed version.
        if (sameVersion)
        {
            foreach (string code in InstallerEngine.InstalledLanguagePacks(dir))
                if (Resource(asm, $"Code18.Strings.{code}.json") is { } pack)
                    Check(Path.Combine("Languages", code + ".json"), () => new MemoryStream(pack), pack.Length);
        }
        progress.Report(new(0.95, Loc.T("setup.fix.checking"), @"Icons\*.ico"));
        string fresh = Path.Combine(Path.GetTempPath(), "code18-repair-icons");
        Directory.CreateDirectory(fresh);
        IconFactory.WriteAll(fresh);
        foreach (string ico in Directory.EnumerateFiles(fresh))
            Check(Path.Combine("Icons", Path.GetFileName(ico)), () => File.OpenRead(ico), new FileInfo(ico).Length);
        try { Directory.Delete(fresh, true); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }

        // ---- 4. everything outside the installation folder (0.96 .. 1)
        var fixedItems = new List<string>();
        var problems = new List<string>();

        // Setup repairs .code 18, so it is kept twice: in the installation and in the user's application data.
        progress.Report(new(0.96, Loc.T("setup.fix.system"), InstallerEngine.SetupBackupPath(product.AllUsers)));
        string backup = InstallerEngine.SetupBackupPath(product.AllUsers);
        checkedCount++;
        if (!File.Exists(backup) || new FileInfo(backup).Length != new FileInfo(setup).Length || !SameHash(backup, () => File.OpenRead(setup)))
        {
            Write(backup, () => File.OpenRead(setup));
            fixedItems.Add(Loc.T("setup.fix.item.backup"));
        }

        // File types, Explorer commands, App Paths, Start menu shortcut, Apps & features entry.
        progress.Report(new(0.97, Loc.T("setup.fix.system"), Loc.T("setup.fix.item.registry")));
        checkedCount += 5;
        fixedItems.AddRange(new InstallerEngine(new InstallOptions { AllUsers = product.AllUsers, DesktopShortcut = false })
            .RepairSystem(product, Breakdown(dir).Sum(p => p.Bytes)));

        // The sample project in Documents: missing files come back, files the user changed stay as they are.
        string sample = Path.Combine(dir, "IDE", "Samples", "HelloGlass");
        string copy = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), ".code 18", "HelloGlass");
        if (Directory.Exists(sample) && Directory.Exists(copy))
        {
            progress.Report(new(0.98, Loc.T("setup.fix.system"), copy));
            foreach (string f in Directory.EnumerateFiles(sample, "*", SearchOption.AllDirectories))
            {
                string rel = Path.GetRelativePath(sample, f);
                string target = Path.Combine(copy, rel);
                checkedCount++;
                if (File.Exists(target)) continue;
                Write(target, () => File.OpenRead(f));
                restored.Add(Path.Combine(@"Documents\.code 18\HelloGlass", rel));
            }
        }

        // Settings: a file that is no longer valid JSON is kept as ide.json.broken; the IDE then starts with defaults.
        string settings = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "code18", "ide.json");
        if (File.Exists(settings))
        {
            checkedCount++;
            try
            {
                using var s = File.OpenRead(settings);
                System.Text.Json.JsonDocument.Parse(s).Dispose();
            }
            catch (System.Text.Json.JsonException)
            {
                File.Move(settings, settings + ".broken", overwrite: true);
                fixedItems.Add(Loc.T("setup.fix.item.settings"));
            }
        }

        // Languages and tools installed by .code 18: their folders must still exist (reinstalling is done in Setup).
        Code18.Toolchains.ToolchainPaths.SetRoot(Path.Combine(dir, "Toolchains"));
        foreach (var t in Code18.Toolchains.ToolchainState.Load())
        {
            checkedCount++;
            if (!File.Exists(t.Executable) && !Directory.Exists(t.Home))
                problems.Add(Loc.T("setup.fix.item.tool", Code18.Toolchains.ToolchainCatalog.Get(t.Id)?.Name ?? t.Id));
        }

        progress.Report(new(1.0, "", ""));
        return new RepairReport(checkedCount, restored, replaced, fixedItems, problems);
    }

    private static byte[]? Resource(Assembly asm, string name)
    {
        using var s = asm.GetManifestResourceStream(name);
        if (s is null) return null;
        using var m = new MemoryStream();
        s.CopyTo(m);
        return m.ToArray();
    }

    private static bool SameHash(string file, Func<Stream> open)
    {
        using var a = File.OpenRead(file);
        using var b = open();
        return SHA256.HashData(a).AsSpan().SequenceEqual(SHA256.HashData(b));
    }

    /// <summary>
    /// Writes a file; a file in use (the running IDE or this Setup) is renamed aside first, which Windows allows,
    /// and removed by the next repair.
    /// </summary>
    private static void Write(string target, Func<Stream> open)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        try
        {
            WriteFile(target, open);
        }
        catch (IOException)
        {
            string aside = target + "." + Guid.NewGuid().ToString("N")[..8] + ".repair-old";
            File.Move(target, aside);
            WriteFile(target, open);
            try { File.Delete(aside); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    private static void WriteFile(string target, Func<Stream> open)
    {
        using var src = open();
        using var dst = new FileStream(target, FileMode.Create, FileAccess.Write, FileShare.None);
        src.CopyTo(dst);
    }
}
