using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using Code18.Branding;

namespace Code18.Installer.Engine;

/// <summary>What a repair found: files checked, and the ones put back (missing) or replaced (changed).</summary>
public sealed record RepairReport(int Checked, IReadOnlyList<string> Restored, IReadOnlyList<string> Replaced);

/// <summary>
/// Repairs an installation without reinstalling it: every product file is compared with the release of the
/// installed version (downloaded from GitHub) and only missing or changed files are written again.
/// User data (%APPDATA%\code18, projects, settings) and installed toolchains are never touched.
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

        progress.Report(new(0.9, Loc.T("setup.fix.checking"), "LICENSE.txt, THIRD-PARTY-NOTICES.txt, Setup"));
        var asm = Assembly.GetExecutingAssembly();
        bool sameVersion = UpdateFeed.Parse(InstallerEngine.Version) == UpdateFeed.Parse(version);
        if (sameVersion && Resource(asm, "Code18.LICENSE.txt") is { } license) Check("LICENSE.txt", () => new MemoryStream(license), license.Length);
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

        progress.Report(new(1.0, "", ""));
        return new RepairReport(checkedCount, restored, replaced);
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
