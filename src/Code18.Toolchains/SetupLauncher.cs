using System.ComponentModel;
using System.Diagnostics;
using System.IO;

namespace Code18.Toolchains;

/// <summary>Opens .code 18 Setup on its "Languages and tools" page (Setup /modify).</summary>
public static class SetupLauncher
{
    /// <summary>Raised on the UI thread's caller context after Setup closes (toolchains may have changed).</summary>
    public static event Action? SetupClosed;

    public static string? FindSetup()
    {
        var candidates = new List<string>();
        if (ToolchainPaths.InstallDirectory is { } install) candidates.Add(Path.Combine(install, "Setup", Edition.SetupFile));
        string baseDir = AppContext.BaseDirectory;
        candidates.Add(Path.GetFullPath(Path.Combine(baseDir, "..", "Setup", Edition.SetupFile)));
        // The second copy Setup keeps outside the installation (Setup repairs .code 18, so it must not get lost).
        candidates.Add(BackupPath(false));
        // In %ProgramData% every user can put a file: only one that an administrator put there is Setup.
        if (ProtectedFolder.IsProtected(BackupPath(true)) && ProtectedFolder.IsProtected(Path.GetDirectoryName(BackupPath(true))!)) candidates.Add(BackupPath(true));
        // Development layout: src\<app>\bin\<cfg>\<tfm> -> src\Code18.Installer\bin\<cfg>\<tfm>
        var dir = new DirectoryInfo(baseDir.TrimEnd('\\'));
        if (dir.Parent?.Parent?.Parent?.Parent is { } src)
            candidates.Add(Path.Combine(src.FullName, "Code18.Installer", "bin", dir.Parent!.Name, dir.Name, Edition.SetupFile));
        return candidates.FirstOrDefault(File.Exists);
    }

    /// <param name="select">Toolchains to preselect (Setup /select=a,b).</param>
    /// <param name="languages">Open the display language page instead of the toolchain list.</param>
    /// <returns>False when Setup was not found or could not start.</returns>
    /// <param name="repair">Check and repair the installed files (Setup /repair).</param>
    /// <param name="update">Look for a newer release of .code 18 (Setup /update).</param>
    public static bool Open(IEnumerable<string>? select = null, bool languages = false, bool update = false, bool repair = false)
    {
        var args = new List<string> { repair ? "/repair" : update ? "/update" : languages ? "/langpage" : "/modify" };
        var ids = select?.ToList() ?? [];
        if (ids.Count > 0) args.Add("/select=" + string.Join(',', ids));
        var context = SynchronizationContext.Current;
        if (FindSetup() is { } setup) return Start(setup, args, context);

        // Setup is gone from the installation and from its backup: get the Setup of this version from GitHub again.
        _ = Task.Run(async () =>
        {
            string? restored = await DownloadAsync();
            void Run()
            {
                if (restored is null || !Start(restored, args, context)) OpenReleases();
            }
            if (context is not null) context.Post(_ => Run(), null);
            else Run();
        });
        return true;
    }

    private static string BackupPath(bool allUsers) => Path.Combine(
        Environment.GetFolderPath(allUsers ? Environment.SpecialFolder.CommonApplicationData : Environment.SpecialFolder.LocalApplicationData),
        Edition.Id, "Setup", Edition.SetupFile);

    private static string Repository =>
        System.Reflection.Assembly.GetEntryAssembly()?.GetCustomAttributes(typeof(System.Reflection.AssemblyMetadataAttribute), false)
            .OfType<System.Reflection.AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == "UpdateRepository")?.Value is { Length: > 0 } r
            ? r : "sustawsenttechnologies/.code";

    /// <summary>
    /// Downloads the LTS Setup of the running version into the backup place and checks it against the checksum of its
    /// release; null when it is not available or not the published file.
    /// </summary>
    private static async Task<string?> DownloadAsync()
    {
        try
        {
            var version = System.Reflection.Assembly.GetEntryAssembly()?.GetName().Version ?? new Version(18, 0, 0);
            string url = $"https://github.com/{Repository}/releases/download/{Edition.Tag(version)}/{Edition.SetupFile}";
            string target = BackupPath(false);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            using var http = ResolveContext.CreateClient();
            string? expected = await new ResolveContext(http, CancellationToken.None).Sha256FromFileAsync(url + ".sha256");
            if (expected is null) return null;
            using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
            response.EnsureSuccessStatusCode();
            string part = target + ".part";
            await using (var file = File.Create(part)) await response.Content.CopyToAsync(file);
            string actual;
            await using (var file = File.OpenRead(part)) actual = Convert.ToHexString(await System.Security.Cryptography.SHA256.HashDataAsync(file));
            if (!actual.Equals(expected, StringComparison.OrdinalIgnoreCase))
            {
                File.Delete(part);
                return null;
            }
            File.Move(part, target, overwrite: true);
            return target;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or UnauthorizedAccessException or TaskCanceledException)
        {
            return null;
        }
    }

    private static void OpenReleases()
    {
        try { Process.Start(new ProcessStartInfo($"https://github.com/{Repository}/releases/tag/{Edition.TagPrefix}{BuildTools.ProductVersion}") { UseShellExecute = true })?.Dispose(); }
        catch (Win32Exception) { }
    }

    private static bool Start(string setup, List<string> args, SynchronizationContext? context)
    {
        var psi = new ProcessStartInfo(setup) { UseShellExecute = true };
        foreach (string a in args) psi.ArgumentList.Add(a);
        try
        {
            var process = Process.Start(psi);
            if (process is null) return false;
            _ = Task.Run(async () =>
            {
                await process.WaitForExitAsync();
                process.Dispose();
                ToolchainLocator.Refresh();
                if (context is not null) context.Post(_ => SetupClosed?.Invoke(), null);
                else SetupClosed?.Invoke();
            });
            return true;
        }
        catch (Win32Exception ex)
        {
            // 1223: the user answered No when Windows asked for administrator rights; nothing to report.
            return ex.NativeErrorCode == 1223;
        }
    }
}
