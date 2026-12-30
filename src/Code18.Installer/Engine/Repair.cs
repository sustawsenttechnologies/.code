using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using Code18.Branding;
using Code18.Toolchains;

namespace Code18.Installer.Engine;

/// <summary>
/// What a repair found: files checked, the ones put back (missing) or replaced (changed), system entries written again
/// (registry, shortcuts, Setup copy, settings) and problems Repair cannot solve itself (a removed toolchain).
/// </summary>
public sealed record RepairReport(int Checked, IReadOnlyList<string> Restored, IReadOnlyList<string> Replaced,
                                  IReadOnlyList<string> Fixed, IReadOnlyList<string> Problems);

/// <summary>
/// Repairs an installation without reinstalling it: every product file is compared with the LTS release of the
/// installed version (downloaded from GitHub, never a regular release) and only missing or changed files are written again.
/// Everything else .code 18 puts on the computer is checked as well: the Setup copy, file types, "Open with" and the
/// "Open in .code 18" commands in Explorer, App Paths, Start menu
/// shortcut, Apps &amp; features entry, the sample project in Documents, the settings file, the Local History store,
/// installed toolchains, languages kept by an uninstall, .code 18 Build Tools with their link to the installed languages
/// (<see cref="Edition.LinkBuildTools"/>) and the extensions of the editor.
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
        string version = Edition.Text(UpdateFeed.Parse(product.Version));

        // ---- 1. scan (0 .. 0.1)
        var installed = Directory.EnumerateFiles(dir, "*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true })
            .Where(f => !Path.GetRelativePath(dir, f).StartsWith(@"Toolchains\", StringComparison.OrdinalIgnoreCase)).ToList();
        for (int i = 0; i < installed.Count; i++)
            if (i % 25 == 0) progress.Report(new(0.1 * i / Math.Max(1, installed.Count), Loc.T("setup.fix.scanning"), Path.GetRelativePath(dir, installed[i])));
        foreach (string old in installed.Where(f => f.EndsWith(".repair-old", StringComparison.OrdinalIgnoreCase)))
            try { File.Delete(old); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }

        // ---- 2. the files of the installed version (0.1 .. 0.5): this Setup when it is that version (its files are the
        // ones that belong here, and no connection is needed), otherwise the release on GitHub.
        string? setup = null;
        using var download = new DownloadedSetup();   // nobody can change the file while its content is used
        Payload? own = null;
        if (UpdateFeed.Parse(InstallerEngine.Version) == UpdateFeed.Parse(version) && Environment.ProcessPath is { } self)
        {
            try { own = Payload.FromSetup(self); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            if (own is not null) setup = self;
        }
        if (setup is null)
        {
            progress.Report(new(0.1, Loc.T("setup.fix.finding", version), Loc.T("setup.upd.source", UpdateFeed.Source)));
            using (var http = UpdateFeed.CreateClient())
            {
                var release = UpdateFeed.FindVersionAsync(http, version, ct).GetAwaiter().GetResult()
                              ?? throw new InstallerException(Loc.T("setup.fix.noRelease", version));
                setup = UpdateFeed.DownloadAsync(http, release, download,
                    (done, total) => progress.Report(new(0.1 + 0.4 * done / total, Loc.T("setup.fix.downloading", version), $"{Loc.Size(done)} / {Loc.Size(total)}")),
                    ct).GetAwaiter().GetResult();
            }
        }
        using var payload = own ?? Payload.FromSetup(setup) ?? throw new InstallerException(Loc.T("setup.upd.corrupt"));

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
        string fresh = Directory.CreateTempSubdirectory(Edition.Id + "-icons-").FullName;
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
        if (product.AllUsers && !ProtectedFolder.IsProtected(Path.GetDirectoryName(backup)!)) InstallerEngine.PrepareBackupFolder(true);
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
        string settings = Path.Combine(Edition.RoamingData, "ide.json");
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

        // Local History (%LOCALAPPDATA%\code18\History): an index that is broken or lists versions that are gone is
        // rebuilt from the version files that exist; no version is ever deleted here.
        string history = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "code18", "History");
        if (Directory.Exists(history))
        {
            progress.Report(new(0.99, Loc.T("setup.fix.system"), history));
            foreach (string folder in Directory.EnumerateDirectories(history))
            {
                checkedCount++;
                foreach (string tmp in Directory.EnumerateFiles(folder, "*.tmp"))
                    try { File.Delete(tmp); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
                if (RepairHistoryIndex(folder)) fixedItems.Add(Loc.T("setup.fix.item.history", Path.GetFileName(folder)));
            }
        }

        // Languages kept by an uninstall ("Keep the languages and tools"): taken into this installation, or the note
        // that points at them is removed when they are gone.
        foreach (string note in Code18.Toolchains.ToolchainPaths.KeptMarkerFiles.Where(File.Exists))
        {
            checkedCount++;
            if (Code18.Toolchains.ToolchainPaths.KeptRoot is null)
            {
                try { File.Delete(note); fixedItems.Add(Loc.T("setup.fix.item.keptGone")); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
            else if (InstallerEngine.AdoptKeptLanguages(dir))
            {
                fixedItems.Add(Loc.T("setup.fix.item.kept"));
            }
            break;
        }

        // Languages and tools installed by .code 18: their folders must still exist (reinstalling is done in Setup).
        Code18.Toolchains.ToolchainPaths.SetRoot(Path.Combine(dir, "Toolchains"));
        foreach (var t in Code18.Toolchains.ToolchainState.Load())
        {
            checkedCount++;
            var def = Code18.Toolchains.ToolchainCatalog.Get(t.Id);
            // A toolchain with its own installer (Swift, in %LocalAppData%\Programs\Swift) may have been updated or
            // removed outside .code 18: follow the newer version, or report it when none is left.
            if (Code18.Toolchains.ToolchainLocator.Relocate(t) is { } moved)
                fixedItems.Add(Loc.T("setup.fix.item.toolMoved", def?.Name ?? t.Id, moved.Version));
            else if (def?.Kind == Code18.Toolchains.InstallKind.UserBundle ? !File.Exists(t.Executable) : !File.Exists(t.Executable) && !Directory.Exists(t.Home))
                problems.Add(Loc.T("setup.fix.item.tool", def?.Name ?? t.Id));
        }

        // .code 18 Build Tools (Program Files, for all users): with their files in place, the Apps & features entry and
        // the Start menu shortcuts are written again; files that are gone are reported (reinstall in Languages and tools).
        if (Code18.Toolchains.BuildTools.InstalledVersion is not null)
        {
            checkedCount++;
            var buildTools = Code18.Toolchains.BuildTools.Check();
            if (buildTools.Contains("files"))
                problems.Add(Loc.T("setup.fix.item.tool", Code18.Toolchains.BuildTools.DisplayName));
            else if (buildTools.Contains("current"))
            {
                // The version in use was deleted: the newest one still installed takes over.
                var newest = Code18.Toolchains.BuildTools.Versions()[0];
                Code18.Toolchains.BuildTools.Use(newest);
                fixedItems.Add(Loc.T("setup.fix.item.buildtoolsVersion", newest.Version));
            }
            else if (buildTools.Count > 0)
            {
                Code18.Toolchains.BuildTools.RegisterAgain();
                fixedItems.Add(Loc.T("setup.fix.item.buildtools"));
            }
        }

        // "dotcode package", which .code 18 no longer has: its programs with their PATH entry, and the Build Tools versions
        // that still have the command (updated first when the one in use is such a version).
        if (BuildToolsRefresh.Needed)
        {
            string? failed = BuildToolsRefresh.Run(dir, (f, status) => progress.Report(new(0.98, status, null)), ct);
            if (failed is null) fixedItems.Add(Loc.T("setup.fix.item.retiredBuildTools"));
            else problems.Add(Loc.T("setup.fix.item.retiredBuildToolsFailed", failed));
        }
        var retired = Code18.Toolchains.RetiredPackages.RemoveEverywhere();
        if (retired.Packages) fixedItems.Add(Loc.T("setup.fix.item.retiredPackages"));
        if (retired.Versions > 0 && !fixedItems.Contains(Loc.T("setup.fix.item.retiredBuildTools"))) fixedItems.Add(Loc.T("setup.fix.item.retiredBuildTools"));

        // Extensions of the editor (%LOCALAPPDATA%\code18-lts\Extensions): a damaged list is written again from the installed
        // folders (switched off, so what they may do is accepted again), leftovers of unfinished installs are removed,
        // and extensions whose files are gone are reported.
        if (Directory.Exists(Code18.Toolchains.Extensions.ExtensionStore.Root))
        {
            try
            {
                if (Code18.Toolchains.Extensions.ExtensionStore.RebuildRecords()) fixedItems.Add(Loc.T("setup.fix.item.extensionRecords"));
                checkedCount += Code18.Toolchains.Extensions.ExtensionStore.Load().Count;
                var (damaged, leftovers) = Code18.Toolchains.Extensions.ExtensionStore.Check(clean: true);
                foreach (var e in damaged) problems.Add(Loc.T("setup.fix.item.extension", e.Name));
                if (leftovers > 0) fixedItems.Add(Loc.T("setup.fix.item.extensionLeftovers", leftovers));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }

        progress.Report(new(1.0, "", ""));
        return new RepairReport(checkedCount, restored, replaced, fixedItems, problems);
    }

    /// <summary>
    /// Checks one file's Local History index (index.json: Path and Entries with Id, Time, Kind, Size, Sha256, Lines, and the
    /// optional Added, Removed and Label, which are kept as they are);
    /// when it cannot be read or does not match the version files, it is written again from those files.
    /// Returns true when it was rebuilt.
    /// </summary>
    private static bool RepairHistoryIndex(string folder)
    {
        string indexFile = Path.Combine(folder, "index.json");
        var versions = Directory.EnumerateFiles(folder, "*.gz").Select(f => Path.GetFileNameWithoutExtension(f)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        string path = "";
        var keep = new List<System.Text.Json.Nodes.JsonNode>();
        bool broken = false;
        try
        {
            var root = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(indexFile))!.AsObject();
            path = (string?)root["Path"] ?? "";
            foreach (var e in root["Entries"]!.AsArray())
            {
                string? id = (string?)e!["Id"];
                if (id is not null && versions.Remove(id)) keep.Add(e.DeepClone());
                else broken = true;
            }
            if (versions.Count > 0) broken = true;          // version files the index does not know
        }
        catch (Exception ex) when (ex is IOException or System.Text.Json.JsonException or InvalidOperationException or NullReferenceException or UnauthorizedAccessException)
        {
            broken = true;
            keep.Clear();
            versions = Directory.EnumerateFiles(folder, "*.gz").Select(f => Path.GetFileNameWithoutExtension(f)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        }
        if (!broken) return false;

        // Versions without an entry: their entry is made again from the file itself.
        foreach (string id in versions)
        {
            try
            {
                byte[] content;
                using (var gz = new System.IO.Compression.GZipStream(File.OpenRead(Path.Combine(folder, id + ".gz")), System.IO.Compression.CompressionMode.Decompress))
                using (var ms = new MemoryStream()) { gz.CopyTo(ms); content = ms.ToArray(); }
                DateTime time = DateTime.TryParseExact(id[..Math.Min(19, id.Length)], "yyyyMMdd-HHmmss-fff",
                    System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var t)
                    ? t : File.GetLastWriteTime(Path.Combine(folder, id + ".gz"));
                keep.Add(new System.Text.Json.Nodes.JsonObject
                {
                    ["Id"] = id,
                    ["Time"] = time,
                    ["Kind"] = "saved",
                    ["Size"] = content.LongLength,
                    ["Sha256"] = Convert.ToHexString(SHA256.HashData(content)),
                    ["Lines"] = content.Length == 0 ? 0 : content.Count(b => b == (byte)'\n') + 1,
                });
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException) { }
        }
        var sorted = new System.Text.Json.Nodes.JsonArray(keep.OrderBy(e => (DateTime)e["Time"]!).Select(e => e.DeepClone()).ToArray());
        var index = new System.Text.Json.Nodes.JsonObject { ["Path"] = path, ["Entries"] = sorted };
        try
        {
            if (File.Exists(indexFile)) File.Copy(indexFile, indexFile + ".broken", overwrite: true);
            File.WriteAllText(indexFile, index.ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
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
