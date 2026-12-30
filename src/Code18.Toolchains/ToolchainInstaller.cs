using System.Diagnostics;
using System.Formats.Tar;
using System.IO.Compression;
using System.Security.Cryptography;

namespace Code18.Toolchains;

public sealed record ToolchainResult(ToolchainDef Definition, InstalledToolchain? Installed, Exception? Error)
{
    public bool Success => Error is null && Installed is not null;
}

/// <summary>
/// Downloads (two at a time) and installs (one at a time, dependencies first) the selected toolchains.
/// Every download is checked against the vendor checksum when the vendor publishes one.
/// </summary>
public sealed class ToolchainInstaller(HttpClient http)
{
    public event Action<ToolchainProgress>? Progress;

    /// <summary>Packages downloaded earlier (dotcode toolchains install --from): nothing is looked up on the internet.</summary>
    public ToolchainLayout? Layout { get; init; }

    public async Task<IReadOnlyList<ToolchainResult>> InstallAsync(IReadOnlyList<ToolchainDef> items, CancellationToken ct)
    {
        Directory.CreateDirectory(ToolchainPaths.Root);
        foreach (var d in items) Report(new(d.Id, ToolchainPhase.Waiting, 0));

        var downloadGate = new SemaphoreSlim(2);
        var downloads = items.ToDictionary(d => d.Id, d => Task.Run(async () =>
        {
            await downloadGate.WaitAsync(ct).ConfigureAwait(false);
            try { return await ResolveAndDownloadAsync(d, ct).ConfigureAwait(false); }
            finally { downloadGate.Release(); }
        }, ct));

        var results = new List<ToolchainResult>();
        foreach (var def in items)
        {
            ct.ThrowIfCancellationRequested();
            var failedDependency = def.Requires.FirstOrDefault(r => results.Any(x => x.Definition.Id == r && !x.Success));
            if (failedDependency is not null)
            {
                var error = new ToolchainException($"Requires {ToolchainCatalog.Get(failedDependency)?.Name ?? failedDependency}, which failed to install.");
                Report(new(def.Id, ToolchainPhase.Skipped, 0, Message: error.Message));
                results.Add(new(def, null, error));
                continue;
            }
            try
            {
                var (package, file) = await downloads[def.Id].ConfigureAwait(false);
                Report(new(def.Id, ToolchainPhase.Installing, 0.0, Message: null, Version: package.Version));
                var installed = await Task.Run(() => Install(def, package, file, ct), ct).ConfigureAwait(false);
                TryDelete(file);
                foreach (var extra in package.Extras) TryDelete(DownloadPath(def, extra));
                ToolchainLocator.Refresh();
                Report(new(def.Id, ToolchainPhase.Done, 1, Version: installed.Version));
                results.Add(new(def, installed, null));
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                Report(new(def.Id, ToolchainPhase.Failed, 0, Message: ex is ToolchainException ? ex.Message : $"{ex.GetType().Name}: {ex.Message}"));
                results.Add(new(def, null, ex));
            }
        }
        TryDeleteDirectory(ToolchainPaths.StagingDirectory);
        return results;
    }

    private void Report(ToolchainProgress p) => Progress?.Invoke(p);

    // ================================================================== download

    private async Task<(ResolvedPackage, string)> ResolveAndDownloadAsync(ToolchainDef def, CancellationToken ct)
    {
        Report(new(def.Id, ToolchainPhase.Resolving, 0));
        var package = Layout is not null ? Layout.Resolve(def) : await def.Resolve(new ResolveContext(http, ct)).ConfigureAwait(false);
        string file = await DownloadAsync(def, package, DownloadPath(def, package), ct).ConfigureAwait(false);
        foreach (var extra in package.Extras) await DownloadAsync(def, extra, DownloadPath(def, extra), ct).ConfigureAwait(false);
        return (package, file);
    }

    /// <summary>Downloads the newest version of a toolchain into a layout, without installing it.</summary>
    public async Task<ResolvedPackage> DownloadAsync(ToolchainDef def, ToolchainLayout layout, CancellationToken ct)
    {
        Report(new(def.Id, ToolchainPhase.Resolving, 0));
        var package = await def.Resolve(new ResolveContext(http, ct)).ConfigureAwait(false);
        foreach (var p in new[] { package }.Concat(package.Extras))
            await DownloadAsync(def, p, Path.Combine(layout.Folder, def.Id, p.FileName), ct).ConfigureAwait(false);
        layout.Add(def, package);
        Report(new(def.Id, ToolchainPhase.Done, 1, Version: package.Version));
        return package;
    }

    /// <summary>Where a package of a toolchain is downloaded, under the publisher's own file name.</summary>
    private static string DownloadPath(ToolchainDef def, ResolvedPackage package) =>
        Path.Combine(ToolchainPaths.DownloadsDirectory, def.Id, package.FileName);

    /// <param name="file">Has the publisher's file name: some installers (rustup-init) choose what to do from their own name.</param>
    private async Task<string> DownloadAsync(ToolchainDef def, ResolvedPackage package, string file, CancellationToken ct)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);

        using var request = new HttpRequestMessage(HttpMethod.Get, package.Url);
        foreach (var (name, value) in package.Headers) request.Headers.TryAddWithoutValidation(name, value);
        // A package on this computer (a development build of .code 18 Build Tools) is read like a download.
        using var response = package.Url.IsFile
            ? new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new StreamContent(File.OpenRead(package.Url.LocalPath)) }
            : await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
        if (package.Url.IsFile) response.Content.Headers.ContentLength = new FileInfo(package.Url.LocalPath).Length;
        response.EnsureSuccessStatusCode();
        if (!package.Url.IsFile && response.RequestMessage?.RequestUri?.Scheme != "https") throw new ToolchainException($"{def.Name}: the download left https and was stopped.");
        long total = response.Content.Headers.ContentLength ?? package.Size ?? def.DownloadBytes;
        using var hash = package.HashKind switch
        {
            HashKind.Sha256Hex => IncrementalHash.CreateHash(HashAlgorithmName.SHA256),
            HashKind.Sha512Hex or HashKind.Sha512Base64 => IncrementalHash.CreateHash(HashAlgorithmName.SHA512),
            _ => null,
        };

        var clock = Stopwatch.StartNew();
        long done = 0, lastBytes = 0;
        double lastTime = 0, speed = 0;
        await using (var src = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false))
        await using (var dst = new FileStream(file, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16, useAsync: true))
        {
            var buffer = new byte[1 << 16];
            int n;
            while ((n = await src.ReadAsync(buffer, ct).ConfigureAwait(false)) > 0)
            {
                await dst.WriteAsync(buffer.AsMemory(0, n), ct).ConfigureAwait(false);
                hash?.AppendData(buffer, 0, n);
                done += n;
                double now = clock.Elapsed.TotalSeconds;
                if (now - lastTime >= 0.25)
                {
                    double instant = (done - lastBytes) / (now - lastTime);
                    speed = speed == 0 ? instant : speed * 0.7 + instant * 0.3;
                    lastBytes = done;
                    lastTime = now;
                    Report(new(def.Id, ToolchainPhase.Downloading, total > 0 ? Math.Min(1, (double)done / total) : 0, done, total, speed, Version: package.Version));
                }
            }
        }
        Report(new(def.Id, ToolchainPhase.Downloading, 1, done, done, speed, Version: package.Version));

        if (hash is not null && package.Hash is not null)
        {
            Report(new(def.Id, ToolchainPhase.Verifying, 1, done, done, Version: package.Version));
            byte[] actual = hash.GetHashAndReset();
            byte[] expected = package.HashKind == HashKind.Sha512Base64
                ? Convert.FromBase64String(package.Hash)
                : Convert.FromHexString(package.Hash);
            if (!actual.AsSpan().SequenceEqual(expected))
            {
                TryDelete(file);
                throw new ToolchainException($"Checksum mismatch for {package.FileName}. The download was discarded.");
            }
        }
        return file;
    }

    // ================================================================== install

    private InstalledToolchain Install(ToolchainDef def, ResolvedPackage package, string file, CancellationToken ct)
    {
        string home = ToolchainPaths.HomeOf(def.Id);
        string executable;
        switch (def.Kind)
        {
            case InstallKind.Zip or InstallKind.NuGet or InstallKind.Tgz:
                ExtractToHome(def, [file, .. package.Extras.Select(e => DownloadPath(def, e))], home, ct);
                executable = Path.Combine(home, def.MainExecutable);
                if (!File.Exists(executable))
                    executable = Directory.EnumerateFiles(home, Path.GetFileName(def.MainExecutable), SearchOption.AllDirectories).FirstOrDefault()
                                 ?? throw new ToolchainException($"{def.Name}: {def.MainExecutable} was not found in the package.");
                break;

            case InstallKind.RunInstaller:
                TryDeleteDirectory(home);
                RunProcess(def, file, def.InstallerArgs.Select(a => a.Replace("{dir}", home)), null, elevate: false, ct);
                executable = Path.Combine(home, def.MainExecutable);
                break;

            case InstallKind.Rustup:
                InstallRust(def, file, home, ct);
                executable = Path.Combine(home, def.MainExecutable);
                break;

            case InstallKind.VisualStudio:
                // It gets administrator rights, and Microsoft publishes no checksum for it: its signature is checked.
                if (!Authenticode.IsSignedBy(file, "Microsoft Corporation"))
                    throw new ToolchainException($"{def.Name}: the download is not signed by Microsoft and was discarded.");
                if (ToolchainLocator.FindBuildToolsInstance() is { } instance)
                    UpdateBuildTools(def, file, instance, ct);
                else
                    RunProcess(def, file, def.InstallerArgs, null, elevate: true, ct);
                ToolchainLocator.Refresh();
                executable = ToolchainLocator.FindVcVars()
                             ?? throw new ToolchainException("Visual Studio Build Tools finished, but the C++ tools were not found.");
                home = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(executable)!, "..", "..", ".."));
                break;

            case InstallKind.Code18BuildTools:
                executable = BuildTools.Install(file, package.Version, package.Hash, f => Report(new(def.Id, ToolchainPhase.Installing, 0.1 + 0.8 * f)), ct);
                home = Path.GetDirectoryName(Path.GetDirectoryName(executable)!)!;
                ToolchainLocator.Refresh();
                break;

            case InstallKind.UserBundle:
                // The vendor's installer puts the toolchain into its own folder (for this user, no elevation). swift.org gives
                // no checksum for it; it is signed by Apple. The checksum in a layout only says that the copy is complete.
                if ((package.HashKind == HashKind.None || Layout is not null) && !Authenticode.IsSignedBy(file, "Apple Inc."))
                    throw new ToolchainException($"{def.Name}: the download is not signed by its publisher and was discarded.");
                Report(new(def.Id, ToolchainPhase.Installing, 0.3, Message: def.Name));
                RunProcess(def, file, def.InstallerArgs, null, elevate: false, ct);
                ToolchainLocator.Refresh();
                executable = ToolchainLocator.FindSystemExecutable(def.Id)
                             ?? throw new ToolchainException($"{def.Name}: the installer finished, but {Path.GetFileName(def.MainExecutable)} was not found.");
                home = ToolchainLocator.HomeOf(def.Id, executable);
                break;

            default:
                throw new ToolchainException($"Unsupported install kind {def.Kind}.");
        }

        if (!File.Exists(executable)) throw new ToolchainException($"{def.Name}: installation finished but {executable} is missing.");
        PostInstall(def, home, executable);

        // The toolchain must start before it is recorded: a broken install is reported, never shown as installed.
        string? probed = null;
        if (def.VerifyAfterInstall)
        {
            Report(new(def.Id, ToolchainPhase.Installing, 0.98));
            probed = ToolchainLocator.Check(def.Id, executable, def.SystemWide ? null : home, out string? problem, timeoutMs: 120_000);
            if (probed is null) throw new ToolchainException($"{def.Name} was installed, but it does not start: {problem}");
        }
        string version = ToolchainLocator.IsVersion(package.Version) ? package.Version : probed ?? "";
        if (!def.SystemWide)
            ToolchainState.Upsert(new ToolchainState.Entry(def.Id, version, home, executable, DateTime.UtcNow));
        return new InstalledToolchain(def.Id, version, home, executable, Managed: !def.SystemWide);
    }

    private void ExtractToHome(ToolchainDef def, IReadOnlyList<string> files, string home, CancellationToken ct)
    {
        string staging = Path.Combine(ToolchainPaths.StagingDirectory, def.Id);
        TryDeleteDirectory(staging);
        Directory.CreateDirectory(staging);
        Report(new(def.Id, ToolchainPhase.Installing, 0.1));

        // Every archive goes into the same folder; later ones add to it.
        foreach (string file in files)
        if (def.Kind == InstallKind.Tgz)
        {
            using var fs = File.OpenRead(file);
            using var gz = new GZipStream(fs, CompressionMode.Decompress);
            TarFile.ExtractToDirectory(gz, staging, overwriteFiles: true);
        }
        else
        {
            using var zip = ZipFile.OpenRead(file);
            int count = zip.Entries.Count, i = 0;
            string root = Path.GetFullPath(staging) + Path.DirectorySeparatorChar;
            foreach (var entry in zip.Entries)
            {
                ct.ThrowIfCancellationRequested();
                string target = Path.GetFullPath(Path.Combine(staging, entry.FullName));
                if (!target.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new ToolchainException("Archive contains an unsafe path.");
                if (entry.FullName.EndsWith('/') || entry.FullName.EndsWith('\\')) { Directory.CreateDirectory(target); continue; }
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                entry.ExtractToFile(target, overwrite: true);
                if (++i % 200 == 0) Report(new(def.Id, ToolchainPhase.Installing, 0.1 + 0.8 * i / count));
            }
        }

        string content = staging;
        if (def.ArchiveSubfolder is not null) content = Path.Combine(staging, def.ArchiveSubfolder);
        else
        {
            // Flatten "node-v22-win-x64\..." style archives.
            var dirs = Directory.GetDirectories(content);
            if (dirs.Length == 1 && Directory.GetFiles(content).Length == 0) content = dirs[0];
        }
        if (!Directory.Exists(content)) throw new ToolchainException($"{def.Name}: unexpected package layout.");

        // The old version is moved away in one step before the new one takes its place. Windows refuses that while a
        // program of it is running, and then nothing has been changed; deleting it file by file would leave half of it.
        Report(new(def.Id, ToolchainPhase.Installing, 0.92));
        Directory.CreateDirectory(Path.GetDirectoryName(home)!);
        string old = Path.Combine(ToolchainPaths.StagingDirectory, def.Id + "-old");
        TryDeleteDirectory(old);
        bool replaced = Directory.Exists(home);
        if (replaced)
        {
            try { Directory.Move(home, old); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw new ToolchainException($"{def.Name} is in use. Close programs that use it and try again.", ex);
            }
        }
        try { Directory.Move(content, home); }
        catch (Exception ex) when (replaced && ex is IOException or UnauthorizedAccessException)
        {
            if (!Directory.Exists(home)) Directory.Move(old, home);
            throw;
        }
        TryDeleteDirectory(old);
        TryDeleteDirectory(staging);
    }

    private void InstallRust(ToolchainDef def, string rustupInit, string home, CancellationToken ct)
    {
        TryDeleteDirectory(home);
        Directory.CreateDirectory(home);
        // MSVC host when the Visual C++ linker is available, otherwise the self-contained GNU toolchain.
        string host = ToolchainLocator.FindVcVars() is not null ? "x86_64-pc-windows-msvc" : "x86_64-pc-windows-gnu";
        var env = new Dictionary<string, string>
        {
            ["RUSTUP_HOME"] = Path.Combine(home, "rustup"),
            ["CARGO_HOME"] = Path.Combine(home, "cargo"),
            ["RUSTUP_INIT_SKIP_PATH_CHECK"] = "yes",
        };
        RunProcess(def, rustupInit, ["-y", "--no-modify-path", "--profile", "minimal", "--default-toolchain", "stable", "--default-host", host], env, elevate: false, ct);
    }

    private void PostInstall(ToolchainDef def, string home, string executable)
    {
        if (def.Id == "python" && !Directory.Exists(Path.Combine(home, "Lib", "site-packages", "pip")))
        {
            Report(new(def.Id, ToolchainPhase.Installing, 0.95, Message: "pip"));
            ToolchainLocator.RunCapture(executable, ["-m", "ensurepip", "--default-pip"], 180_000);
        }
    }

    /// <summary>
    /// Visual Studio Build Tools are installed already (with or without the C++ tools). The installer refuses a second
    /// "install" of the same product (exit code 1), so the existing instance is updated and the C++ workload is added
    /// to it. Both steps run from one script, so Windows asks for administrator rights once.
    /// </summary>
    private void UpdateBuildTools(ToolchainDef def, string bootstrapper, string installPath, CancellationToken ct)
    {
        Report(new(def.Id, ToolchainPhase.Installing, 0.2, Message: installPath));
        string[] add = [.. def.InstallerArgs.Where(a => a is not ("--passive" or "--wait" or "--norestart" or "--nocache"))];
        string script = Path.Combine(ToolchainPaths.StagingDirectory, "msvc-update.cmd");
        Directory.CreateDirectory(ToolchainPaths.StagingDirectory);
        // Paths come in as arguments (%~1, %~2): the script itself stays ASCII whatever the user name is.
        File.WriteAllText(script, string.Join("\r\n",
        [
            "@echo off",
            "call \"%~1\" update --installPath \"%~2\" --passive --wait --norestart",
            "set \"CODE=%errorlevel%\"",
            "if not \"%CODE%\"==\"0\" if not \"%CODE%\"==\"3010\" exit /b %CODE%",
            // The installer returns before its own update has finished (it keeps working for a while in the
            // background); a modify started then fails with -1. Wait until no Visual Studio Installer process runs.
            "powershell -NoProfile -ExecutionPolicy Bypass -Command \"$d = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\\Installer';"
                + " for ($i = 0; $i -lt 900; $i++) { if (-not (Get-Process -ErrorAction SilentlyContinue | Where-Object { $_.Path -and $_.Path.StartsWith($d, 'OrdinalIgnoreCase') })) { break }; Start-Sleep 2 }\"",
            // The C++ tools are there already (only the update was needed): done.
            "\"%ProgramFiles(x86)%\\Microsoft Visual Studio\\Installer\\vswhere.exe\" -all -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath | findstr /i /x /c:\"%~2\" >nul && exit /b %CODE%",
            $"call \"%~1\" modify --installPath \"%~2\" {string.Join(' ', add)} --passive --wait --norestart",
            "exit /b %errorlevel%",
            "",
        ]), System.Text.Encoding.ASCII);
        // Started through cmd.exe /S /C with the whole command in one more pair of quotes: Windows' own "runas" verb
        // for scripts uses cmd /C "%1" %*, which drops the first and last quote when there are more than two.
        string cmd = Path.Combine(Environment.SystemDirectory, "cmd.exe");
        try { RunProcess(def, cmd, [], null, elevate: true, ct, hidden: true, rawArguments: $"/S /C \"\"{script}\" \"{bootstrapper}\" \"{installPath}\"\""); }
        finally { TryDelete(script); }
    }

    /// <summary>What an exit code of the Visual Studio installer means (learn.microsoft.com, "Use command-line parameters").</summary>
    private static string? VisualStudioExitReason(int code) => code switch
    {
        740 => "it needs administrator rights.",
        1001 => "the Visual Studio Installer is already running. Close it and try again.",
        1003 => "Visual Studio is in use. Close it and try again.",
        1602 or 5004 => "the installation was cancelled.",
        1618 => "another installation is running. Wait until it finishes and try again.",
        5003 => "the Visual Studio Installer could not be downloaded. Check the internet connection.",
        5007 => "the operation was blocked. Open the Visual Studio Installer and check for a pending update or restart.",
        8006 => "Visual Studio processes are running. Close Visual Studio and the Developer Command Prompt and try again.",
        8010 => "this version of Windows is not supported.",
        -1073720687 => "there is no connection to the Visual Studio download servers.",
        _ => null,
    };

    private void RunProcess(ToolchainDef def, string exe, IEnumerable<string> args, IReadOnlyDictionary<string, string>? env, bool elevate,
                            CancellationToken ct, bool hidden = false, string? rawArguments = null)
    {
        // "runas" asks for administrator rights also for programs that do not request them themselves (a script);
        // hidden keeps the console window of a script off the screen.
        var psi = new ProcessStartInfo(exe)
        {
            UseShellExecute = elevate, CreateNoWindow = !elevate, Verb = elevate ? "runas" : "",
            WindowStyle = hidden ? ProcessWindowStyle.Hidden : ProcessWindowStyle.Normal,
        };
        if (rawArguments is not null) psi.Arguments = rawArguments;
        else foreach (var a in args) psi.ArgumentList.Add(a);
        if (!elevate)
        {
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            if (env is not null) foreach (var (k, v) in env) psi.Environment[k] = v;
        }
        Process? started;
        try { started = Process.Start(psi); }
        catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            throw new ToolchainException($"{def.Name}: administrator rights were not granted, so nothing was installed.");
        }
        using var p = started ?? throw new ToolchainException($"{def.Name}: the installer could not be started.");
        if (!elevate)
        {
            void Line(string? s)
            {
                if (!string.IsNullOrWhiteSpace(s)) Report(new(def.Id, ToolchainPhase.Installing, 0.5, Message: s.Trim()));
            }
            p.OutputDataReceived += (_, e) => Line(e.Data);
            p.ErrorDataReceived += (_, e) => Line(e.Data);
            p.BeginOutputReadLine();
            p.BeginErrorReadLine();
        }
        using (ct.Register(() => { try { p.Kill(entireProcessTree: true); } catch (InvalidOperationException) { } }))
            p.WaitForExit();
        ct.ThrowIfCancellationRequested();
        if (!def.SuccessExitCodes.Contains(p.ExitCode))
            throw new ToolchainException(def.Kind == InstallKind.VisualStudio && VisualStudioExitReason(p.ExitCode) is { } reason
                ? $"{def.Name}: {reason} (code {p.ExitCode})"
                : def.Kind == InstallKind.VisualStudio
                    ? $"{def.Name}: the Visual Studio Installer exited with code {p.ExitCode}. Its log is dd_installer_*.log in %TEMP%."
                    : $"{def.Name}: the installer exited with code {p.ExitCode}.");
    }

    // ================================================================== uninstall

    /// <summary>Removes a toolchain installed by .code 18. System-wide ones must be removed with their own installer.</summary>
    public static void Uninstall(string id)
    {
        var def = ToolchainCatalog.Get(id) ?? throw new ToolchainException($"Unknown toolchain '{id}'.");
        if (def.SystemWide)
            throw new ToolchainException(def.Kind == InstallKind.Code18BuildTools
                ? $"{def.Name} are installed for all users. Remove them in Windows Settings > Apps, or run: dotcode buildtools uninstall"
                : $"{def.Name} is installed system-wide. Remove it with the Visual Studio Installer.");
        if (def.Kind == InstallKind.UserBundle)
        {
            // Installed once for both editions: it goes with the last one that uses it.
            if (!OtherEdition.Uses(id)) UninstallBundle(def);
            ToolchainState.Remove(id);
            ToolchainLocator.Refresh();
            return;
        }
        string home = ToolchainPaths.HomeOf(id);
        string uninstaller = Path.Combine(home, "unins000.exe");
        if (File.Exists(uninstaller))
            ToolchainLocator.RunCapture(uninstaller, ["/verysilent", "/norestart", "/suppressmsgboxes"], 300_000);
        TryDeleteDirectory(home);
        if (Directory.Exists(home)) throw new ToolchainException($"{def.Name} is in use. Close programs that use it and try again.");
        ToolchainState.Remove(id);
        ToolchainLocator.Refresh();
    }

    /// <summary>Runs the vendor's own uninstaller of a <see cref="InstallKind.UserBundle"/> toolchain, without its window.</summary>
    private static void UninstallBundle(ToolchainDef def)
    {
        const string uninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall";
        var commands = new List<string>();
        foreach (var hive in new[] { Microsoft.Win32.Registry.CurrentUser, Microsoft.Win32.Registry.LocalMachine })
        {
            using var root = hive.OpenSubKey(uninstallKey);
            if (root is null) continue;
            foreach (string name in root.GetSubKeyNames())
            {
                using var app = root.OpenSubKey(name);
                if (app?.GetValue("DisplayName") is not string display || def.UninstallDisplayName is null
                    || !display.StartsWith(def.UninstallDisplayName, StringComparison.OrdinalIgnoreCase)) continue;
                // A WiX bundle: its own entry has the quiet command; the packages inside it are removed with it.
                if (app.GetValue("BundleCachePath") is null && app.GetValue("QuietUninstallString") is null) continue;
                if (app.GetValue("QuietUninstallString") is string quiet) commands.Add(quiet);
                else if (app.GetValue("UninstallString") is string loud) commands.Add(loud + " /quiet");
            }
        }
        if (commands.Count == 0) throw new ToolchainException($"{def.Name} was not found in the installed apps of Windows. Remove it in Settings > Apps.");
        foreach (string command in commands)
        {
            // "C:\...\installer.exe" /uninstall /quiet
            string exe, args;
            if (command.StartsWith('"')) { int end = command.IndexOf('"', 1); exe = command[1..end]; args = command[(end + 1)..].Trim(); }
            else { int space = command.IndexOf(' '); exe = space < 0 ? command : command[..space]; args = space < 0 ? "" : command[(space + 1)..]; }
            if (!File.Exists(exe)) continue;
            using var p = Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true })
                          ?? throw new ToolchainException($"{def.Name}: the uninstaller could not be started.");
            p.WaitForExit();
            if (p.ExitCode is not (0 or 3010 or 1605))
                throw new ToolchainException($"{def.Name}: the uninstaller exited with code {p.ExitCode}.");
        }
    }

    private static void TryDelete(string file)
    {
        try { File.Delete(file); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private static void TryDeleteDirectory(string dir)
    {
        for (int attempt = 0; attempt < 3 && Directory.Exists(dir); attempt++)
        {
            try
            {
                foreach (var f in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
                    File.SetAttributes(f, FileAttributes.Normal);
                Directory.Delete(dir, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Thread.Sleep(400);
            }
        }
    }
}
