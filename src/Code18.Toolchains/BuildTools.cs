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

    /// <summary>Installation folder recorded in the registry, or null when Build Tools are not installed.</summary>
    public static string? InstallDirectory => ReadValue("InstallDir") is { } dir && Directory.Exists(dir) ? dir : null;

    /// <summary>Installed version from the registry, or null.</summary>
    public static string? InstalledVersion => ReadValue("Version");

    /// <summary>dotcode.exe of the installed Build Tools, or null.</summary>
    public static string? Executable =>
        InstallDirectory is { } dir && Path.Combine(dir, "bin", "dotcode.exe") is var exe && File.Exists(exe) ? exe : null;

    private static string? ReadValue(string name)
    {
        try
        {
            using var key = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64).OpenSubKey(KeyPath);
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
            return new ResolvedPackage(ProductVersion, new Uri(local), Path.GetFileName(local), fs.Length, HashKind.Sha256Hex, sha);
        }

        string token = await PullTokenAsync(ctx);
        foreach (string tag in new[] { ProductVersion, "latest" }.Distinct())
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
            string file = Annotation(layer, "org.opencontainers.image.title") ?? $"{PackageName}-{version}.zip";
            return new ResolvedPackage(version, new Uri($"https://ghcr.io/v2/{Image}/blobs/{digest}"), Path.GetFileName(file), size,
                                       HashKind.Sha256Hex, digest["sha256:".Length..])
            {
                Headers = new Dictionary<string, string> { ["Authorization"] = $"Bearer {token}" },
            };
        }
        throw NotAvailable($"no version {ProductVersion} and no \"latest\" tag");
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
    /// Puts the package into Program Files (the files get the folder's permissions: only administrators can change
    /// them), replaces an older version and registers Build Tools with Windows. Needs administrator rights.
    /// </summary>
    public static string Install(string package, string version, Action<double>? progress, CancellationToken ct)
    {
        if (!IsAdministrator)
            throw new ToolchainException($"{DisplayName} are installed for all users and need administrator rights. Install them in Setup > Languages and tools.");
        string home = InstallDirectory ?? DefaultDirectory;
        string parent = Path.GetDirectoryName(home)!;
        string fresh = Path.Combine(parent, $"{Path.GetFileName(home)}.new-{Guid.NewGuid():N}"[..^24]);
        string old = Path.Combine(parent, $"{Path.GetFileName(home)}.old-{Guid.NewGuid():N}"[..^24]);
        try
        {
            Directory.CreateDirectory(fresh);
            string root = Path.GetFullPath(fresh) + Path.DirectorySeparatorChar;
            using (var zip = ZipFile.OpenRead(package))
            {
                int count = zip.Entries.Count, i = 0;
                foreach (var entry in zip.Entries)
                {
                    ct.ThrowIfCancellationRequested();
                    string target = Path.GetFullPath(Path.Combine(fresh, entry.FullName));
                    if (!target.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new ToolchainException("The package contains an unsafe path.");
                    if (entry.FullName.EndsWith('/') || entry.FullName.EndsWith('\\')) { Directory.CreateDirectory(target); continue; }
                    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                    entry.ExtractToFile(target, overwrite: true);
                    if (++i % 50 == 0) progress?.Invoke((double)i / count);
                }
            }
            if (!File.Exists(Path.Combine(fresh, "bin", "dotcode.exe"))) throw new ToolchainException($"{DisplayName}: bin\\dotcode.exe is missing in the package.");

            if (Directory.Exists(home))
            {
                try { Directory.Move(home, old); }
                catch (IOException)
                {
                    throw new ToolchainException($"{DisplayName} are in use. Close the command lines and programs that use them, then try again.");
                }
            }
            Directory.Move(fresh, home);
        }
        catch
        {
            DeleteDirectory(fresh);
            throw;
        }
        DeleteDirectory(old);
        Register(home, version);
        return Path.Combine(home, "bin", "dotcode.exe");
    }

    /// <summary>Registry entries (own key and Windows' installed apps) and the Start menu shortcuts.</summary>
    public static void Register(string home, string version)
    {
        string exe = Path.Combine(home, "bin", "dotcode.exe");
        var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        using (var key = hklm.CreateSubKey(KeyPath))
        {
            key.SetValue("InstallDir", home);
            key.SetValue("Version", version);
        }
        long kb = new DirectoryInfo(home).EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length) / 1024;
        using (var key = hklm.CreateSubKey(UninstallKeyPath))
        {
            key.SetValue("DisplayName", DisplayName);
            key.SetValue("DisplayVersion", version);
            key.SetValue("Publisher", Publisher);
            key.SetValue("DisplayIcon", $"\"{exe}\",0");
            key.SetValue("InstallLocation", home);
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

    /// <summary>A PATH entry of Build Tools: bin in a ".code 18 Build Tools" folder or in the registered installation.</summary>
    private static bool IsBuildToolsBin(string entry)
    {
        string p = Path.TrimEndingDirectorySeparator(entry.Trim().Trim('"'));
        if (!Path.GetFileName(p).Equals("bin", StringComparison.OrdinalIgnoreCase)) return false;
        string parent = Path.GetDirectoryName(p) ?? "";
        return Path.GetFileName(parent).Equals(DisplayName, StringComparison.OrdinalIgnoreCase)
            || (ReadValue("InstallDir") is { } dir && Path.TrimEndingDirectorySeparator(dir).Equals(parent, StringComparison.OrdinalIgnoreCase));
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
        string? dir = ReadValue("InstallDir");
        if (dir is null) return problems;
        if (!File.Exists(Path.Combine(dir, "bin", "dotcode.exe"))) { problems.Add("files"); return problems; }
        using (var key = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64).OpenSubKey(UninstallKeyPath))
            if (key?.GetValue("UninstallString") is not string) problems.Add("uninstall");
        if (!Directory.Exists(StartMenuFolder) || !Directory.EnumerateFiles(StartMenuFolder, "*.lnk").Any()) problems.Add("shortcuts");
        if (!OnSystemPath(dir)) problems.Add("path");
        return problems;
    }

    /// <summary>Deletes a folder with read-only files, retrying while a program still holds a file.</summary>
    public static bool DeleteDirectory(string dir)
    {
        for (int attempt = 0; attempt < 20 && Directory.Exists(dir); attempt++)
        {
            try
            {
                foreach (var f in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
                    File.SetAttributes(f, FileAttributes.Normal);
                Directory.Delete(dir, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Thread.Sleep(500);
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
            WorkingDirectory = Path.GetTempPath(),
            Arguments = $"/d /c ping -n 4 127.0.0.1 >nul & rd /s /q \"{dir}\"",
        };
        Process.Start(psi)?.Dispose();
    }
}
