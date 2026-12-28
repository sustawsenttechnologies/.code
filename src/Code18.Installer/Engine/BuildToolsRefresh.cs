using System.IO;
using Code18.Branding;
using Code18.Toolchains;

namespace Code18.Installer.Engine;

/// <summary>
/// Build Tools that still have the retired "dotcode package" command are brought to this version by every installation
/// and every repair, without a choice: the update removes the old version. A passive update already updates them.
/// </summary>
public static class BuildToolsRefresh
{
    public static bool Needed => BuildTools.IsAdministrator && RetiredPackages.BuildToolsHaveIt;

    /// <summary>Downloads and installs them; the reason when that failed (no connection), and the next run tries again.</summary>
    public static string? Run(string installDirectory, Action<double, string> progress, CancellationToken ct)
    {
        try
        {
            ToolchainPaths.SetRoot(Path.Combine(installDirectory, "Toolchains"));
            using var http = ResolveContext.CreateClient();
            var installer = new ToolchainInstaller(http);
            installer.Progress += p => progress(p.Phase is ToolchainPhase.Done ? 1 : (p.Phase is ToolchainPhase.Installing ? 0.7 + 0.3 * p.Fraction : 0.7 * p.Fraction), Loc.T("setup.status.buildTools"));
            var result = installer.InstallAsync([ToolchainCatalog.Get(BuildTools.Id)!], ct).GetAwaiter().GetResult().FirstOrDefault();
            string? problem = result?.Error?.Message ?? (RetiredPackages.BuildToolsHaveIt ? "the old version is still in use" : null);
            App.Log(problem is null ? $"Build Tools updated to {BuildTools.InstalledVersion} (retired package command removed)" : $"Build Tools were not updated: {problem}");
            return problem;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            App.Log($"Build Tools were not updated: {ex.Message}");
            return ex.Message;
        }
    }
}
