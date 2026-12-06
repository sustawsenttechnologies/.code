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
        if (ToolchainPaths.InstallDirectory is { } install) candidates.Add(Path.Combine(install, "Setup", "Code18Setup.exe"));
        string baseDir = AppContext.BaseDirectory;
        candidates.Add(Path.GetFullPath(Path.Combine(baseDir, "..", "Setup", "Code18Setup.exe")));
        // Development layout: src\<app>\bin\<cfg>\<tfm> -> src\Code18.Installer\bin\<cfg>\<tfm>
        var dir = new DirectoryInfo(baseDir.TrimEnd('\\'));
        if (dir.Parent?.Parent?.Parent?.Parent is { } src)
            candidates.Add(Path.Combine(src.FullName, "Code18.Installer", "bin", dir.Parent!.Name, dir.Name, "Code18Setup.exe"));
        return candidates.FirstOrDefault(File.Exists);
    }

    /// <param name="select">Toolchains to preselect (Setup /select=a,b).</param>
    /// <param name="languages">Open the display language page instead of the toolchain list.</param>
    /// <returns>False when Setup was not found or could not start.</returns>
    /// <param name="repair">Check and repair the installed files (Setup /repair).</param>
    /// <param name="update">Look for a newer release of .code 18 (Setup /update).</param>
    public static bool Open(IEnumerable<string>? select = null, bool languages = false, bool update = false, bool repair = false)
    {
        string? setup = FindSetup();
        if (setup is null) return false;
        var psi = new ProcessStartInfo(setup) { UseShellExecute = true };
        psi.ArgumentList.Add(repair ? "/repair" : update ? "/update" : languages ? "/langpage" : "/modify");
        var ids = select?.ToList() ?? [];
        if (ids.Count > 0) psi.ArgumentList.Add("/select=" + string.Join(',', ids));
        try
        {
            var process = Process.Start(psi);
            if (process is null) return false;
            var context = SynchronizationContext.Current;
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
        catch (Win32Exception)
        {
            return false;
        }
    }
}
