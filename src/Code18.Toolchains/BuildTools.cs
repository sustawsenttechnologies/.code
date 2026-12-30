using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text.Json;
using Microsoft.Win32;

namespace Code18.Toolchains;

/// <summary>
/// .code 18 Build Tools: the .code 18 compiler (dotcode) with a prepared command line, for building .code 18 projects
/// without the editor (build servers, CI, scripts). Installed for all users into Program Files, like MSVC Build Tools,
/// with its own entry in Windows' installed apps and its own uninstaller (dotcode buildtools uninstall).
/// The package is published to GitHub Packages (ghcr.io/&lt;owner&gt;/code18-buildtools), apart from the releases of
/// .code 18, so it is only downloaded when Setup installs it.
/// <para>
/// Every version has its own folder (versions\&lt;version&gt;-&lt;first 8 hex digits of the package SHA-256&gt;). An update
/// unpacks the new version next to the current one and then switches to it: PATH, DOTCODE_BUILDTOOLS, the shortcuts and
/// the uninstall entry point at the new folder. Nothing in use is replaced, so command lines and programs that are open
/// keep working with the version they started with; new windows get the new one. The previous version stays for
/// dotcode buildtools use; older ones are removed once nothing uses them. A republished package of the same version has
/// another digest, so it is found as an update too.
/// </para>
/// </summary>
public static class BuildTools
{
    public const string Id = "buildtools";
    public const string DisplayName = ".code 18 Build Tools";
    public const string PackageName = "code18-buildtools";
    public const string Publisher = ".code 18 Authors";

    private const string KeyPath = @"SOFTWARE\code18\BuildTools";
    private const string UninstallKeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\code18-buildtools";
    private const string ManifestTypes = "application/vnd.oci.image.manifest.v1+json, application/vnd.docker.distribution.manifest.v2+json";

    /// <summary>GitHub repository (owner/name) the package belongs to. Setup sets it from its own update source.</summary>
    public static string Repository { get; set; } = "sustawsenttechnologies/.code";

    /// <summary>Translated texts by key (Setup passes its translations); null or unset gives the English text.</summary>
    public static Func<string, string?>? Text { get; set; }

    /// <summary>Folder used for a first installation: C:\Program Files\.code 18 Build Tools.</summary>
    public static string DefaultDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), DisplayName);

    /// <summary>Start menu folder for all users with the command line shortcuts.</summary>
    public static string StartMenuFolder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), DisplayName);

    /// <summary>The image on ghcr.io: owner in lower case (registry names are lower case) and the package name.</summary>
    public static string Image => $"{Repository.Split('/')[0].ToLowerInvariant()}/{PackageName}";

    /// <summary>Version of this build of .code 18 (three parts): the Build Tools of the same version are installed.</summary>
    public static string ProductVersion =>
        (typeof(BuildTools).Assembly.GetName().Version ?? new Version(18, 0, 0)).ToString(3);

    public static bool IsAdministrator
    {
        get
        {
            using var identity = WindowsIdentity.GetCurrent();
            return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        }
    }

    /// <summary>
    /// Installation folder (the one with versions\ in it), or null when Build Tools are not on this computer. Found by
    /// <see cref="Locate"/>: the registry first, then every other place an installation can be seen from.
    /// </summary>
    public static string? InstallDirectory => Locate().Root;

    /// <summary>Version in use: from the registry when it describes the folder found, else from that folder.</summary>
    public static string? InstalledVersion
    {
        get
        {
            if (Locate().Home is not { } home) return null;
            if (SameFolder(ReadValue("Current"), home) || SameFolder(ReadValue("InstallDir"), home))
                if (ReadValue("Version") is { Length: > 0 } registered) return registered;
            return VersionOf(home);
        }
    }

    /// <summary>SHA-256 of the installed package (hex), or null for an installation made before versions had folders.</summary>
    public static string? InstalledDigest => ReadValue("Digest") ?? (Locate().Home is { } home ? ReadStamp(home).Digest : null);

    /// <summary>
    /// Folder of the version in use (with bin\dotcode.exe and dotcodevars): versions\&lt;name&gt;, or the installation
    /// folder itself for an installation made before versions had folders. Null when Build Tools are not installed.
    /// </summary>
    public static string? HomeDirectory => Locate().Home;

    /// <summary>
    /// Full search for installed Build Tools, so an installation is found even when one record of it is missing or
    /// out of date: the registry (64-bit and 32-bit view, the version in use and the installation folder), the entry
    /// in installed apps, DOTCODE_BUILDTOOLS, every PATH (this process, the system and the user) and the default
    /// folders. In an installation folder the version in use comes first, then the newest folder in versions\.
    /// </summary>
    public static (string? Root, string? Home) Locate()
    {
        foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
        {
            string? current = ReadValue("Current", view), root = ReadValue("InstallDir", view);
            if (IsHome(current)) return (Directory.Exists(root) ? root : RootOf(current!), current);
            if (Directory.Exists(root) && HomeIn(root!) is { } home) return (root, home);
        }

        foreach (string candidate in Candidates())
        {
            string root = RootOf(candidate);
            if (IsHome(candidate)) return (root, candidate);
            if (Directory.Exists(root) && HomeIn(root) is { } home) return (root, home);
        }
        return (null, null);
    }

    // Folders an installation may be seen from when the registry does not describe it.
    private static IEnumerable<string> Candidates()
    {
        foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
        {
            string? location = null;
            try
            {
                using var key = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view).OpenSubKey(UninstallKeyPath);
                location = key?.GetValue("InstallLocation") as string;
            }
            catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException) { }
            if (!string.IsNullOrWhiteSpace(location)) yield return location.Trim().Trim('"');
        }

        foreach (var target in new[] { EnvironmentVariableTarget.Process, EnvironmentVariableTarget.Machine, EnvironmentVariableTarget.User })
            if (Environment.GetEnvironmentVariable("DOTCODE_BUILDTOOLS", target) is { Length: > 0 } env) yield return env.Trim().Trim('"');

        foreach (var target in new[] { EnvironmentVariableTarget.Process, EnvironmentVariableTarget.Machine, EnvironmentVariableTarget.User })
            foreach (string entry in (Environment.GetEnvironmentVariable("PATH", target) ?? "").Split(Path.PathSeparator))
            {
                string bin = Environment.ExpandEnvironmentVariables(entry.Trim().Trim('"'));
                if (bin.Length == 0 || !Path.GetFileName(Path.TrimEndingDirectorySeparator(bin)).Equals("bin", StringComparison.OrdinalIgnoreCase)) continue;
                string? home = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(bin));
                if (home is not null && File.Exists(Path.Combine(home, "dotcodevars.cmd"))) yield return home;
            }

        yield return DefaultDirectory;
        string x86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        if (x86.Length > 0) yield return Path.Combine(x86, DisplayName);
        yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", DisplayName);
    }

    private static bool IsHome(string? dir)
    {
        try { return !string.IsNullOrWhiteSpace(dir) && File.Exists(Path.Combine(dir, "bin", "dotcode.exe")); }
        catch (ArgumentException) { return false; }
    }

    // The installation folder of a version folder (versions\<name> -> the folder above versions), else the folder itself.
    private static string RootOf(string dir)
    {
        string trimmed = Path.TrimEndingDirectorySeparator(dir);
        string? parent = Path.GetDirectoryName(trimmed);
        return parent is not null && Path.GetFileName(parent).Equals("versions", StringComparison.OrdinalIgnoreCase)
            ? Path.GetDirectoryName(parent) ?? trimmed
            : trimmed;
    }

    // The version to use inside an installation folder: its own bin (installed before versions had folders), else the
    // newest folder in versions\ with dotcode in it.
    private static string? HomeIn(string root)
    {
        if (IsHome(root)) return root;
        string versions = Path.Combine(root, "versions");
        if (!Directory.Exists(versions)) return null;
        try
        {
            return Directory.EnumerateDirectories(versions)
                .Where(d => !Path.GetFileName(d).StartsWith('.') && IsHome(d))
                .OrderByDescending(d => Version.TryParse(VersionOf(d), out var v) ? v : new Version())
                .ThenByDescending(Directory.GetCreationTimeUtc)
                .FirstOrDefault();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }

    // Version of a version folder: its .package stamp, else the start of its name (18.1.22-49a7eeee).
    private static string VersionOf(string home) =>
        ReadStamp(home).Version ?? Path.GetFileName(Path.TrimEndingDirectorySeparator(home)).Split('-')[0];

    private static bool SameFolder(string? a, string? b) =>
        a is not null && b is not null
        && Path.TrimEndingDirectorySeparator(a).Equals(Path.TrimEndingDirectorySeparator(b), StringComparison.OrdinalIgnoreCase);

    /// <summary>dotcode.exe of the installed Build Tools, or null.</summary>
    public static string? Executable => HomeDirectory is { } home ? Path.Combine(home, "bin", "dotcode.exe") : null;

    /// <summary>One installed version: its folder name, folder, version, package digest and whether it is in use.</summary>
    public sealed record InstalledBuild(string Name, string Directory, string Version, string? Digest, bool Current);

    /// <summary>Every version in versions\ of the installation, newest first.</summary>
    public static List<InstalledBuild> Versions()
    {
        var list = new List<InstalledBuild>();
        if (InstallDirectory is not { } root || !Directory.Exists(Path.Combine(root, "versions"))) return list;
        string? current = HomeDirectory;
        foreach (string dir in Directory.EnumerateDirectories(Path.Combine(root, "versions")))
        {
            string name = Path.GetFileName(dir);
            if (name.StartsWith('.') || !File.Exists(Path.Combine(dir, "bin", "dotcode.exe"))) continue;
            var (version, digest) = ReadStamp(dir);
            list.Add(new(name, dir, version ?? name.Split('-')[0], digest,
                         current is not null && Path.TrimEndingDirectorySeparator(current).Equals(dir, StringComparison.OrdinalIgnoreCase)));
        }
        return list.OrderByDescending(b => Version.TryParse(b.Version, out var v) ? v : new Version())
                   .ThenByDescending(b => Directory.GetCreationTimeUtc(b.Directory)).ToList();
    }

    /// <summary>
    /// The package is an update of the installed Build Tools, so Setup, the editor and dotcode all offer the same thing:
    /// a newer version; or the same version published again after the installed one was installed. The same version
    /// from another source (a development package or ghcr.io) that is not newer is the installed one, and an older
    /// version is never offered. With <paramref name="requested"/> (dotcode buildtools update --version) any other
    /// package counts.
    /// </summary>
    public static bool IsNewPackage(ResolvedPackage package, bool requested = false)
    {
        if (InstalledVersion is not { } installed) return true;
        bool same = InstalledDigest is { } digest && package.Hash is { } hash && digest.Equals(hash, StringComparison.OrdinalIgnoreCase);
        if (same) return false;
        if (requested) return true;
        if (Version.TryParse(package.Version, out var offered) && Version.TryParse(installed, out var current) && offered != current)
            return offered > current;
        // An installation made before versions had folders has no digest: the package moves it into versions\.
        if (InstalledDigest is null) return true;
        return package.Published is { } published && InstalledAt is { } at && published > at;
    }

    /// <summary>When the version in use was installed: its folder is made when the package is unpacked.</summary>
    public static DateTime? InstalledAt
    {
        get
        {
            try { return HomeDirectory is { } home ? Directory.GetCreationTimeUtc(home) : null; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
        }
    }

    private static string? ReadValue(string name, RegistryView view = RegistryView.Registry64)
    {
        try
        {
            using var key = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view).OpenSubKey(KeyPath);
            return key?.GetValue(name) as string;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            return null;
        }
    }

    private static string T(string key, string english) => Text?.Invoke(key) is { Length: > 0 } text ? text : english;

    // ================================================================== package

    /// <summary>
    /// The package of this version on ghcr.io (the "latest" tag when this version has none), with the SHA-256 digest
    /// the registry gives for it. A development build of Setup takes the package Build.cmd put next to it instead.
    /// </summary>
    public static async Task<ResolvedPackage> ResolveAsync(ResolveContext ctx)
    {
        if (LocalPackage() is { } local)
        {
            await using var fs = File.OpenRead(local);
            string sha = Convert.ToHexString(await SHA256.HashDataAsync(fs, ctx.Cancellation));
            return new ResolvedPackage(ProductVersion, new Uri(local), Path.GetFileName(local), fs.Length, HashKind.Sha256Hex, sha)
            {
                Published = File.GetLastWriteTimeUtc(local),
            };
        }

        return await FindAsync(ctx.Http, [ProductVersion, "latest"], ctx.Cancellation);
    }

    /// <summary>
    /// The package with the first of <paramref name="tags"/> that exists on ghcr.io ("latest" is the newest regular
    /// version; a version number is that version), with its size and SHA-256.
    /// </summary>
    public static async Task<ResolvedPackage> FindAsync(HttpClient http, IEnumerable<string> tags, CancellationToken ct)
    {
        var ctx = new ResolveContext(http, ct);
        string token = await PullTokenAsync(ctx);
        var tried = tags.Distinct().ToList();
        foreach (string tag in tried)
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, $"https://ghcr.io/v2/{Image}/manifests/{tag}");
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            req.Headers.Accept.ParseAdd(ManifestTypes);
            using var resp = await ctx.Http.SendAsync(req, ctx.Cancellation);
            if (resp.StatusCode == HttpStatusCode.NotFound) continue;
            if (!resp.IsSuccessStatusCode) throw NotAvailable($"ghcr.io answered {(int)resp.StatusCode}");
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ctx.Cancellation));
            var root = doc.RootElement;
            var layer = root.GetProperty("layers").EnumerateArray().FirstOrDefault();
            if (layer.ValueKind != JsonValueKind.Object) throw NotAvailable("the package has no files");
            string digest = layer.GetProperty("digest").GetString() ?? "";
            if (!digest.StartsWith("sha256:", StringComparison.Ordinal)) throw NotAvailable($"unexpected digest {digest}");
            long size = layer.TryGetProperty("size", out var s) ? s.GetInt64() : 0;
            string version = Annotation(root, "org.opencontainers.image.version") ?? tag;
            DateTime? published = DateTime.TryParse(Annotation(root, "org.opencontainers.image.created"), System.Globalization.CultureInfo.InvariantCulture,
                                                    System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out var created)
                ? created : null;
            string file = Annotation(layer, "org.opencontainers.image.title") ?? $"{PackageName}-{version}.zip";
            return new ResolvedPackage(version, new Uri($"https://ghcr.io/v2/{Image}/blobs/{digest}"), Path.GetFileName(file), size,
                                       HashKind.Sha256Hex, digest["sha256:".Length..])
            {
                Headers = new Dictionary<string, string> { ["Authorization"] = $"Bearer {token}" },
                Published = published,
            };
        }
        throw NotAvailable($"no version {string.Join(" and no ", tried.Select(t => t == "latest" ? "\"latest\" tag" : t))}");
    }

    /// <summary>Anonymous read token of ghcr.io for the public package.</summary>
    private static async Task<string> PullTokenAsync(ResolveContext ctx)
    {
        using var resp = await ctx.Http.GetAsync($"https://ghcr.io/token?scope=repository:{Image}:pull&service=ghcr.io", ctx.Cancellation);
        if (!resp.IsSuccessStatusCode) throw NotAvailable($"ghcr.io answered {(int)resp.StatusCode}");
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ctx.Cancellation));
        return doc.RootElement.TryGetProperty("token", out var t) && t.GetString() is { Length: > 0 } token
            ? token
            : throw NotAvailable("ghcr.io gave no access token");
    }

    private static ToolchainException NotAvailable(string why) =>
        new($"{DisplayName} could not be found on GitHub Packages (ghcr.io/{Image}): {why}.");

    private static string? Annotation(JsonElement e, string name) =>
        e.TryGetProperty("annotations", out var a) && a.ValueKind == JsonValueKind.Object && a.TryGetProperty(name, out var v) ? v.GetString() : null;

    /// <summary>
    /// code18-buildtools-&lt;version&gt;.zip next to a development build of Setup (builds\Code18Setup-*-dev-*.exe), so a
    /// change can be tested before it is published. Never used by a released Setup.
    /// </summary>
    private static string? LocalPackage()
    {
        string? setup = Environment.ProcessPath;
        if (setup is null || !Path.GetFileName(setup).Contains("-dev-", StringComparison.OrdinalIgnoreCase)) return null;
        string file = Path.Combine(Path.GetDirectoryName(setup)!, $"{PackageName}-{ProductVersion}.zip");
        return File.Exists(file) ? file : null;
    }

    // ================================================================== install

    /// <summary>
    /// Unpacks the package into its own folder in Program Files (versions\&lt;version&gt;-&lt;digest&gt;; the files get the
    /// folder's permissions: only administrators can change them), switches to it and registers Build Tools with Windows.
    /// Files in use are never replaced. Needs administrator rights. Returns bin\dotcode.exe of the new version.
    /// </summary>
    public static string Install(string package, string version, string? digest, Action<double>? progress, CancellationToken ct)
    {
        if (!IsAdministrator)
            throw new ToolchainException($"{DisplayName} are installed for all users and need administrator rights. Install them in Setup > Languages and tools.");
        // Its bin goes on the PATH of every user: only a folder that administrators alone can change is used again, never one
        // that was merely found through a variable of the user.
        if (!Version.TryParse(version, out _)) throw new ToolchainException($"'{version}' is not a version of {DisplayName}.");
        // The package is checked here, with administrator rights, and stays open until it is unpacked: no other program can
        // exchange it between the check and its use.
        using var held = new FileStream(package, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (digest is null || !Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(held)).Equals(digest, StringComparison.OrdinalIgnoreCase))
            throw new ToolchainException("The package is not the one that was checked. Nothing was installed.");
        held.Position = 0;
        string root = InstallDirectory is { } found && ProtectedFolder.IsProtected(found) ? found : DefaultDirectory;
        string versions = Path.Combine(root, "versions");
        string name = string.Concat(version.Split(Path.GetInvalidFileNameChars())) + (digest is { Length: >= 8 } ? "-" + digest[..8].ToLowerInvariant() : "");
        string target = Path.Combine(versions, name);
        string fresh = Path.Combine(versions, $".new-{Guid.NewGuid():N}"[..13]);
        try
        {
            Directory.CreateDirectory(fresh);
            string fullFresh = Path.GetFullPath(fresh) + Path.DirectorySeparatorChar;
            using (var zip = new ZipArchive(held, ZipArchiveMode.Read, leaveOpen: true))
            {
                int count = zip.Entries.Count, i = 0;
                foreach (var entry in zip.Entries)
                {
                    ct.ThrowIfCancellationRequested();
                    string file = Path.GetFullPath(Path.Combine(fresh, entry.FullName));
                    if (!file.StartsWith(fullFresh, StringComparison.OrdinalIgnoreCase)) throw new ToolchainException("The package contains an unsafe path.");
                    if (entry.FullName.EndsWith('/') || entry.FullName.EndsWith('\\')) { Directory.CreateDirectory(file); continue; }
                    Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                    entry.ExtractToFile(file, overwrite: true);
                    if (++i % 50 == 0) progress?.Invoke((double)i / count);
                }
            }
            if (!File.Exists(Path.Combine(fresh, "bin", "dotcode.exe"))) throw new ToolchainException($"{DisplayName}: bin\\dotcode.exe is missing in the package.");
            File.WriteAllText(Path.Combine(fresh, StampFile), $"{version}\n{digest}\n");

            // The same version and package again (a reinstall): the folder is replaced when nothing uses it; when it is in
            // use, it already holds these files and stays.
            if (Directory.Exists(target) && !DeleteDirectory(target, attempts: 4)) DeleteDirectory(fresh);
            else Directory.Move(fresh, target);
        }
        catch
        {
            DeleteDirectory(fresh);
            throw;
        }

        // The previous version stays to switch back to, unless its dotcode still has the retired package command.
        string? previous = HomeDirectory is { } home && !RetiredPackages.HasCommand(home) && !Path.TrimEndingDirectorySeparator(home).Equals(Path.TrimEndingDirectorySeparator(root), StringComparison.OrdinalIgnoreCase) ? home : null;
        Register(root, target, version, digest);
        RemoveOldVersions(root, keep: [target, previous]);
        return Path.Combine(target, "bin", "dotcode.exe");
    }

    /// <summary>Switches to another installed version (dotcode buildtools use). Needs administrator rights.</summary>
    public static void Use(InstalledBuild build)
    {
        if (!IsAdministrator) throw new ToolchainException("Switching the version needs administrator rights.");
        if (InstallDirectory is not { } root) throw new ToolchainException($"{DisplayName} are not installed.");
        Register(root, build.Directory, build.Version, build.Digest);
    }

    /// <summary>
    /// Removes the versions whose dotcode still has the retired package command. When the version in use is one of them,
    /// the newest one without it takes over first; it stays only when there is no other (then Build Tools need an update).
    /// </summary>
    public static int RemoveRetiredVersions()
    {
        var versions = Versions();
        var retired = versions.Where(v => RetiredPackages.HasCommand(v.Directory)).ToList();
        if (retired.Count == 0) return 0;
        try
        {
            if (retired.Any(v => v.Current))
            {
                if (versions.Except(retired).FirstOrDefault() is not { } clean) retired.RemoveAll(v => v.Current);
                else Use(clean);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ToolchainException or System.Runtime.InteropServices.COMException) { retired.RemoveAll(v => v.Current); }
        foreach (var v in retired) RemoveVersion(v.Directory);
        return retired.Count;
    }

    /// <summary>
    /// Deletes a version folder also while its dotcode runs: Windows lets a running program be renamed, so its commands
    /// are gone at once, and what is still in use is deleted later, at the latest when Windows starts again.
    /// </summary>
    internal static void RemoveVersion(string dir)
    {
        if (DeleteDirectory(dir, attempts: 2)) return;
        string bin = Path.Combine(dir, "bin");
        if (Directory.Exists(bin))
            foreach (string exe in Directory.EnumerateFiles(bin, "*.exe").ToList())
            {
                try { File.Delete(exe); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    try { File.Move(exe, exe + "." + Guid.NewGuid().ToString("N")[..8] + ".removed"); }
                    catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
                }
            }
        DeleteDirectory(dir, attempts: 1);
        if (!Directory.Exists(dir)) return;
        DeleteAfterExit([dir]);
        // Needs administrator rights; without them the next update or repair deletes the rest.
        foreach (string file in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories)) MoveFileEx(file, null, 4);
        foreach (string sub in Directory.EnumerateDirectories(dir, "*", SearchOption.AllDirectories).OrderByDescending(d => d.Length)) MoveFileEx(sub, null, 4);
        MoveFileEx(dir, null, 4);
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool MoveFileEx(string existing, string? replacement, uint flags);

    private const string StampFile = ".package";

    private static (string? Version, string? Digest) ReadStamp(string dir)
    {
        try
        {
            string[] lines = File.ReadAllLines(Path.Combine(dir, StampFile));
            return (lines.ElementAtOrDefault(0) is { Length: > 0 } v ? v : null, lines.ElementAtOrDefault(1) is { Length: > 0 } d ? d : null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return (null, null); }
    }

    /// <summary>
    /// Removes versions other than <paramref name="keep"/> and the files of an installation made before versions had
    /// folders. What a running program still uses is removed when this process has ended, or at the next update.
    /// </summary>
    private static void RemoveOldVersions(string root, IEnumerable<string?> keep)
    {
        var kept = keep.OfType<string>().Select(Path.TrimEndingDirectorySeparator).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var later = new List<string>();
        string versions = Path.Combine(root, "versions");
        foreach (string dir in Directory.EnumerateDirectories(versions))
        {
            if (kept.Contains(dir)) continue;
            if (!DeleteDirectory(dir, attempts: 1)) later.Add(dir);
        }
        // Before versions had folders, bin\ and dotcodevars were right in the installation folder: they go once a version
        // folder is in use (that installation cannot be switched back to).
        {
            foreach (string entry in Directory.EnumerateFileSystemEntries(root))
            {
                if (Path.GetFileName(entry).Equals("versions", StringComparison.OrdinalIgnoreCase)) continue;
                try
                {
                    if (Directory.Exists(entry)) { if (!DeleteDirectory(entry, attempts: 1)) later.Add(entry); }
                    else { File.SetAttributes(entry, FileAttributes.Normal); File.Delete(entry); }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { later.Add(entry); }
            }
        }
        if (later.Count > 0) DeleteAfterExit(later);
    }

    /// <summary>Deletes files and folders a few seconds after this process (and the dotcode that started it) ended.</summary>
    private static void DeleteAfterExit(IEnumerable<string> paths)
    {
        var commands = paths.Select(p => Directory.Exists(p) ? $"rd /s /q \"{p}\"" : $"del /f /q \"{p}\"");
        var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"))
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = Environment.SystemDirectory,
            Arguments = $"/d /c {SystemPrograms.Ping} -n 6 127.0.0.1 >nul & {string.Join(" & ", commands)}",
        };
        try { Process.Start(psi)?.Dispose(); }
        catch (System.ComponentModel.Win32Exception) { }
    }

    /// <summary>Writes the registry entries, the shortcuts and PATH again for the version in use (Repair).</summary>
    public static void RegisterAgain()
    {
        if (InstallDirectory is { } root && HomeDirectory is { } home && InstalledVersion is { } version)
            Register(root, home, version, InstalledDigest);
    }

    /// <summary>
    /// Makes <paramref name="home"/> the version in use: registry entries (own key and Windows' installed apps), the
    /// Start menu shortcuts and the system PATH.
    /// </summary>
    public static void Register(string root, string home, string version, string? digest)
    {
        string exe = Path.Combine(home, "bin", "dotcode.exe");
        var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        using (var key = hklm.CreateSubKey(KeyPath))
        {
            key.SetValue("InstallDir", root);
            key.SetValue("Current", home);
            key.SetValue("Version", version);
            if (digest is { Length: > 0 }) key.SetValue("Digest", digest.ToLowerInvariant());
            else key.DeleteValue("Digest", throwOnMissingValue: false);
        }
        long kb = new DirectoryInfo(root).EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length) / 1024;
        using (var key = hklm.CreateSubKey(UninstallKeyPath))
        {
            key.SetValue("DisplayName", DisplayName);
            key.SetValue("DisplayVersion", version);
            key.SetValue("Publisher", Publisher);
            key.SetValue("DisplayIcon", $"\"{exe}\",0");
            key.SetValue("InstallLocation", root);
            key.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
            key.SetValue("URLInfoAbout", $"https://github.com/{Repository}");
            key.SetValue("UninstallString", $"\"{exe}\" buildtools uninstall");
            key.SetValue("QuietUninstallString", $"\"{exe}\" buildtools uninstall --quiet");
            key.SetValue("EstimatedSize", (int)Math.Min(int.MaxValue, kb), RegistryValueKind.DWord);
            key.SetValue("NoModify", 1, RegistryValueKind.DWord);
            key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }
        CreateShortcuts(home);
        SetSystemPath(home);
    }

    // ------------------------------------------------------------------ system PATH

    private const string EnvironmentKeyPath = @"SYSTEM\CurrentControlSet\Control\Session Manager\Environment";
    private const string HomeVariable = "DOTCODE_BUILDTOOLS";

    /// <summary>
    /// Puts bin of Build Tools on the system PATH and DOTCODE_BUILDTOOLS in the system variables (or takes them off when
    /// <paramref name="home"/> is null), so dotcode, .code, dotcode18 and .code18 work in every PowerShell and Command
    /// Prompt window. Windows is told at once; windows that were already open keep their old PATH.
    /// </summary>
    public static void SetSystemPath(string? home)
    {
        using var key = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64).OpenSubKey(EnvironmentKeyPath, writable: true);
        if (key is null) return;
        string path = key.GetValue("Path", "", RegistryValueOptions.DoNotExpandEnvironmentNames) as string ?? "";
        var kind = key.GetValueNames().Contains("Path", StringComparer.OrdinalIgnoreCase) ? key.GetValueKind("Path") : RegistryValueKind.ExpandString;
        // Every earlier Build Tools folder goes, also one from another installation folder.
        var parts = path.Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Where(p => !IsBuildToolsBin(p))
            .ToList();
        if (home is not null) parts.Add(Path.Combine(home, "bin"));
        string updated = string.Join(';', parts);
        if (!updated.Equals(path, StringComparison.Ordinal)) key.SetValue("Path", updated, kind);
        if (home is not null) key.SetValue(HomeVariable, home, RegistryValueKind.String);
        else key.DeleteValue(HomeVariable, throwOnMissingValue: false);
        SendMessageTimeout(new IntPtr(0xFFFF), 0x001A, IntPtr.Zero, "Environment", 0x0002, 5000, out _);
    }

    /// <summary>bin of Build Tools is on the system PATH.</summary>
    public static bool OnSystemPath(string home)
    {
        using var key = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64).OpenSubKey(EnvironmentKeyPath);
        string path = key?.GetValue("Path", "", RegistryValueOptions.DoNotExpandEnvironmentNames) as string ?? "";
        string bin = Path.TrimEndingDirectorySeparator(Path.Combine(home, "bin"));
        return path.Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Any(p => Path.TrimEndingDirectorySeparator(p.Trim()).Equals(bin, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// A PATH entry of Build Tools: a bin folder inside a ".code 18 Build Tools" folder or inside the registered
    /// installation (bin of the installation itself, or of one of its versions).
    /// </summary>
    private static bool IsBuildToolsBin(string entry)
    {
        string p = Path.TrimEndingDirectorySeparator(entry.Trim().Trim('"'));
        if (!Path.GetFileName(p).Equals("bin", StringComparison.OrdinalIgnoreCase)) return false;
        if (p.Contains(Path.DirectorySeparatorChar + DisplayName + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return true;
        return ReadValue("InstallDir") is { } dir && p.StartsWith(Path.TrimEndingDirectorySeparator(dir) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint msg, IntPtr wParam, string lParam, uint flags, uint timeout, out IntPtr result);

    /// <summary>The two command lines in the Start menu: Command Prompt and PowerShell, both prepared by dotcodevars.</summary>
    public static void CreateShortcuts(string home)
    {
        string exe = Path.Combine(home, "bin", "dotcode.exe");
        string folder = StartMenuFolder;
        if (Directory.Exists(folder))
            foreach (string old in Directory.EnumerateFiles(folder, "*.lnk")) File.Delete(old);
        string system = Environment.SystemDirectory;
        string cmd = Path.Combine(system, "cmd.exe");
        string powershell = Path.Combine(system, "WindowsPowerShell", "v1.0", "powershell.exe");
        string description = T("buildtools.lnk.desc", "Command line for building .code 18 projects with all installed languages.");
        ShellLink.Create(Path.Combine(folder, ShortcutName("buildtools.lnk.cmd", $"{DisplayName} Command Prompt") + ".lnk"), cmd,
            $"/k \"{Path.Combine(home, "dotcodevars.cmd")}\" /prompt", exe, description, home);
        ShellLink.Create(Path.Combine(folder, ShortcutName("buildtools.lnk.ps", $"{DisplayName} PowerShell") + ".lnk"), powershell,
            $"-NoExit -NoLogo -ExecutionPolicy Bypass -File \"{Path.Combine(home, "dotcodevars.ps1")}\" -Prompt", exe, description, home);
    }

    private static string ShortcutName(string key, string english) =>
        string.Concat(T(key, english).Split(Path.GetInvalidFileNameChars()));

    /// <summary>Removes the registry entries and the Start menu folder (the files are removed by the caller).</summary>
    public static void Unregister()
    {
        SetSystemPath(null);
        var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        hklm.DeleteSubKeyTree(UninstallKeyPath, throwOnMissingSubKey: false);
        hklm.DeleteSubKeyTree(KeyPath, throwOnMissingSubKey: false);
        using (var parent = hklm.OpenSubKey(@"SOFTWARE\code18", writable: true))
            if (parent is not null && parent.SubKeyCount == 0 && parent.ValueCount == 0) hklm.DeleteSubKey(@"SOFTWARE\code18", throwOnMissingSubKey: false);
        DeleteDirectory(StartMenuFolder);
    }

    /// <summary>
    /// Problems of an installation: the folder or dotcode.exe gone while the registry still lists Build Tools, a missing
    /// uninstall entry or missing shortcuts. Empty when everything is in place or Build Tools are not installed.
    /// </summary>
    public static List<string> Check()
    {
        var problems = new List<string>();
        if (ReadValue("InstallDir") is null) return problems;
        // The version in use is gone but another one is installed: Repair switches to it.
        if (HomeDirectory is not { } dir) { problems.Add(Versions().Count > 0 ? "current" : "files"); return problems; }
        using (var key = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64).OpenSubKey(UninstallKeyPath))
            if (key?.GetValue("UninstallString") is not string) problems.Add("uninstall");
        if (!Directory.Exists(StartMenuFolder) || !Directory.EnumerateFiles(StartMenuFolder, "*.lnk").Any()) problems.Add("shortcuts");
        if (!OnSystemPath(dir)) problems.Add("path");
        return problems;
    }

    /// <summary>Deletes a folder with read-only files, retrying while a program still holds a file.</summary>
    public static bool DeleteDirectory(string dir, int attempts = 20)
    {
        for (int attempt = 0; attempt < attempts && Directory.Exists(dir); attempt++)
        {
            try
            {
                foreach (var f in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
                    File.SetAttributes(f, FileAttributes.Normal);
                Directory.Delete(dir, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                if (attempt + 1 < attempts) Thread.Sleep(500);
            }
        }
        return !Directory.Exists(dir);
    }

    // ================================================================== uninstall (dotcode buildtools uninstall)

    /// <summary>
    /// Removes Build Tools: asks Windows for administrator rights when needed, continues from a copy in %TEMP% (the
    /// running dotcode.exe cannot delete itself), removes the files, the registry entries and the shortcuts, and lets the
    /// copy delete itself. Returns the process exit code.
    /// </summary>
    public static int Uninstall(IReadOnlyList<string> args, TextWriter output)
    {
        string self = Environment.ProcessPath ?? throw new InvalidOperationException("Unknown process path.");
        bool quiet = args.Contains("--quiet");
        string? fromTemp = args.SkipWhile(a => a != "--temp").Skip(1).FirstOrDefault();

        if (!IsAdministrator)
        {
            var psi = new ProcessStartInfo(self) { UseShellExecute = true, Verb = "runas", WindowStyle = quiet ? ProcessWindowStyle.Hidden : ProcessWindowStyle.Normal };
            foreach (string a in new[] { "buildtools", "uninstall" }.Concat(args)) psi.ArgumentList.Add(a);
            try
            {
                using var p = Process.Start(psi)!;
                p.WaitForExit();
                return p.ExitCode;
            }
            catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223)
            {
                output.WriteLine("Administrator rights were not granted. Nothing was removed.");
                return 1602;
            }
        }

        string? home = ReadValue("InstallDir");
        string bin = Path.GetDirectoryName(self)!;
        if (fromTemp is null && home is not null && bin.StartsWith(Path.TrimEndingDirectorySeparator(home) + "\\", StringComparison.OrdinalIgnoreCase))
        {
            // Continue from a copy of bin in %TEMP%: the files of this folder are in use while this process runs.
            string temp = Path.Combine(Path.GetTempPath(), $"code18-buildtools-uninstall-{Guid.NewGuid():N}"[..^24]);
            foreach (string f in Directory.EnumerateFiles(bin, "*", SearchOption.AllDirectories))
            {
                string target = Path.Combine(temp, Path.GetRelativePath(bin, f));
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(f, target);
            }
            var psi = new ProcessStartInfo(Path.Combine(temp, Path.GetFileName(self))) { UseShellExecute = false };
            foreach (string a in new[] { "buildtools", "uninstall", "--temp", temp }.Concat(quiet ? ["--quiet"] : Array.Empty<string>())) psi.ArgumentList.Add(a);
            psi.Environment["DOTCODE_UNINSTALL_PARENT"] = Environment.ProcessId.ToString();
            // Not waited for: this process holds bin\dotcode.exe until it ends. The copy keeps this console window.
            Process.Start(psi)?.Dispose();
            return 0;
        }

        // The dotcode that started this copy (and the one that asked for administrator rights) end right away.
        if (int.TryParse(Environment.GetEnvironmentVariable("DOTCODE_UNINSTALL_PARENT"), out int parent))
        {
            try { using var p = Process.GetProcessById(parent); p.WaitForExit(10_000); }
            catch (ArgumentException) { }
        }

        int code = 0;
        if (home is null)
        {
            output.WriteLine($"{DisplayName} are not installed.");
        }
        else
        {
            output.WriteLine($"Removing {DisplayName} {InstalledVersion} from {home}");
            Unregister();
            if (!DeleteDirectory(home))
            {
                output.WriteLine($"Some files could not be removed. Delete {home} after closing the programs that use it.");
                code = 1;
            }
            else output.WriteLine("Removed.");
        }
        if (fromTemp is not null) DeleteLater(fromTemp);
        return code;
    }

    /// <summary>Deletes the %TEMP% copy of dotcode a few seconds after this process has ended.</summary>
    private static void DeleteLater(string dir)
    {
        if (!Path.GetFileName(dir).StartsWith("code18-buildtools-uninstall-", StringComparison.OrdinalIgnoreCase)) return;
        var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"))
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = Environment.SystemDirectory,
            Arguments = $"/d /c {SystemPrograms.Ping} -n 4 127.0.0.1 >nul & rd /s /q \"{dir}\"",
        };
        Process.Start(psi)?.Dispose();
    }
}
