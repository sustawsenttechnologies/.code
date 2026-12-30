using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using Code18.Branding;
using Code18.Installer.Engine;
using Code18.Toolchains;

namespace Code18.Installer;

/// <summary>
/// Code18LTSSetup.exe — see <see cref="InstallOptions"/> for the command line.
/// Exit codes: 0 success, 1 failure, 1602 cancelled by the user (UAC declined).
/// </summary>
public partial class App : Application
{
    public const int ExitOk = 0, ExitFailed = 1, ExitCancelled = 1602;

    /// <summary>
    /// Before anything else: Setup is started from the downloads folder and may get administrator rights, so a DLL lying
    /// next to it must never be loaded in place of the one of Windows.
    /// </summary>
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void SearchLibrariesInWindowsOnly() => LibrarySearch.WindowsOnly();

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // A folder that is some process's current directory cannot be deleted: never hold one of ours.
        Environment.CurrentDirectory = Path.GetTempPath();
        DispatcherUnhandledException += (_, ex) =>
        {
            ex.Handled = true;
            Log("UNHANDLED: " + ex.Exception);
            MessageBox.Show(ex.Exception.Message, Loc.T("setup.title"), MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(ExitFailed);
        };
        var options = InstallOptions.Parse(e.Args);
        // .code 18 Build Tools: shortcut names in the chosen language; the package comes from this Setup's repository.
        BuildTools.Text = key => Loc.Has(key) ? Loc.T(key) : null;
        if (UpdateFeed.Repository.Length > 0) BuildTools.Repository = UpdateFeed.Repository;

        // Every language pack is embedded in Setup. A new installation always starts in English; the language page
        // switches the rest of setup. Modify and uninstall use the language chosen earlier.
        Loc.ResourceAssemblies.Add(typeof(App).Assembly);
        if (options.Modify || options.Uninstall) Loc.ApplySavedOrSystem();
        else Loc.SetLanguage(options.Passive || options.Quiet ? options.Language : LanguageCatalog.Default);

        // Modifying an all-users installation writes to Program Files.
        if (options.Modify && !options.AllUsers && InstallerEngine.FindInstalled() is { AllUsers: true } && InstallerEngine.FindInstalled(false) is null)
            options.AllUsers = true;

        // "All users" writes to Program Files / HKLM: relaunch elevated with the same command line.
        if (options.AllUsers && !InstallOptions.IsAdministrator())
        {
            Shutdown(RelaunchElevated(options) is { } code ? code : ExitCancelled);
            return;
        }

        if (options.Quiet)
        {
            Shutdown(RunQuiet(options));
            return;
        }

        var window = new SetupWindow(options);
        MainWindow = window;
        window.Show();
    }

    public static void Log(string line)
    {
        try { File.AppendAllText(Path.Combine(Path.GetTempPath(), Edition.Id + "-setup.log"), $"{DateTime.Now:s} {line}{Environment.NewLine}"); }
        catch (IOException) { }
    }

    /// <summary>Starts an elevated copy and waits for it; returns its exit code, or null when UAC was declined.</summary>
    public static int? RelaunchElevated(InstallOptions options)
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo(Environment.ProcessPath!, options.ToArguments())
            {
                UseShellExecute = true,
                Verb = "runas",
            });
            if (p is null) return ExitFailed;
            p.WaitForExit();
            return p.ExitCode;
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223) // ERROR_CANCELLED
        {
            return null;
        }
    }

    /// <summary>/quiet: no UI. Errors go to %TEMP%\code18-lts-setup.log.</summary>
    private static int RunQuiet(InstallOptions options)
    {
        string log = Path.Combine(Path.GetTempPath(), Edition.Id + "-setup.log");
        var lines = new List<string> { $"{DateTime.Now:s} Code18LTSSetup {string.Join(' ', Environment.GetCommandLineArgs().Skip(1))}" };
        var progress = new Progress<InstallProgress>(_ => { });
        try
        {
            var engine = new InstallerEngine(options);
            if (options.Uninstall)
            {
                engine.Uninstall(progress);
                lines.Add("Uninstalled.");
            }
            else
            {
                InstalledProduct result;
                if (options.Modify)
                {
                    result = InstallerEngine.FindInstalled() ?? throw new InstallerException(Loc.T("setup.err.notInstalled.user"));
                    if (options.Language is not null || options.LanguagePacks.Count > 0)
                        InstallerEngine.InstallLanguagePacks(result.Directory, options.Language, options.LanguagePacks);
                }
                else
                {
                    using var payload = Payload.TryOpen() ?? throw new InstallerException(Loc.T("setup.result.missing.title"));
                    InstallerEngine.CloseRunning(options.InstallDirectory);
                    result = engine.Install(payload, progress, CancellationToken.None);
                    lines.Add($"Installed {result.Mode} {result.Version} to {result.Directory}");
                    if (BuildToolsRefresh.Needed && !options.Components.Contains(BuildTools.Id, StringComparer.OrdinalIgnoreCase))
                        BuildToolsRefresh.Run(result.Directory, (_, _) => { }, CancellationToken.None);
                }
                if (options.Components.Count > 0)
                {
                    ToolchainPaths.SetRoot(Path.Combine(result.Directory, "Toolchains"));
                    using var http = ResolveContext.CreateClient();
                    var installer = new ToolchainInstaller(http);
                    installer.Progress += p => { if (p.Phase is ToolchainPhase.Done or ToolchainPhase.Failed or ToolchainPhase.Skipped) lines.Add($"{p.Id}: {p.Phase} {p.Version} {p.Message}"); };
                    var defs = ToolchainCatalog.WithDependencies(options.Components, id => ToolchainLocator.Find(id) is not null);
                    var results = installer.InstallAsync(defs, CancellationToken.None).GetAwaiter().GetResult();
                    if (results.Any(r => !r.Success)) return ExitFailed;
                }
            }
            return ExitOk;
        }
        catch (Exception ex)
        {
            lines.Add("ERROR: " + ex);
            return ExitFailed;
        }
        finally
        {
            try { File.AppendAllLines(log, lines); } catch (IOException) { }
        }
    }
}
