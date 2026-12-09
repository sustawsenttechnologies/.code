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
        var package = await def.Resolve(new ResolveContext(http, ct)).ConfigureAwait(false);
        // Keep the publisher's file name: some installers (rustup-init) choose what to do from their own name.
        string downloads = Path.Combine(ToolchainPaths.DownloadsDirectory, def.Id);
        Directory.CreateDirectory(downloads);
        string file = Path.Combine(downloads, package.FileName);

        using var response = await http.GetAsync(package.Url, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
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
        return (package, file);
    }

    // ================================================================== install

    private InstalledToolchain Install(ToolchainDef def, ResolvedPackage package, string file, CancellationToken ct)
    {
        string home = ToolchainPaths.HomeOf(def.Id);
        string executable;
        switch (def.Kind)
        {
            case InstallKind.Zip or InstallKind.NuGet or InstallKind.Tgz:
                ExtractToHome(def, file, home, ct);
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
                RunProcess(def, file, def.InstallerArgs, null, elevate: true, ct);
                ToolchainLocator.Refresh();
                executable = ToolchainLocator.FindVcVars()
                             ?? throw new ToolchainException("Visual Studio Build Tools finished, but the C++ tools were not found.");
                home = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(executable)!, "..", "..", ".."));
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

    private void ExtractToHome(ToolchainDef def, string file, string home, CancellationToken ct)
    {
        string staging = Path.Combine(ToolchainPaths.StagingDirectory, def.Id);
        TryDeleteDirectory(staging);
        Directory.CreateDirectory(staging);
        Report(new(def.Id, ToolchainPhase.Installing, 0.1));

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

        Report(new(def.Id, ToolchainPhase.Installing, 0.92));
        TryDeleteDirectory(home);
        Directory.CreateDirectory(Path.GetDirectoryName(home)!);
        Directory.Move(content, home);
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

    private void RunProcess(ToolchainDef def, string exe, IEnumerable<string> args, IReadOnlyDictionary<string, string>? env, bool elevate, CancellationToken ct)
    {
        var psi = new ProcessStartInfo(exe) { UseShellExecute = elevate, CreateNoWindow = !elevate };
        foreach (var a in args) psi.ArgumentList.Add(a);
        if (!elevate)
        {
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            if (env is not null) foreach (var (k, v) in env) psi.Environment[k] = v;
        }
        using var p = Process.Start(psi) ?? throw new ToolchainException($"{def.Name}: the installer could not be started.");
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
            throw new ToolchainException($"{def.Name}: the installer exited with code {p.ExitCode}.");
    }

    // ================================================================== uninstall

    /// <summary>Removes a toolchain installed by .code 18. System-wide ones must be removed with their own installer.</summary>
    public static void Uninstall(string id)
    {
        var def = ToolchainCatalog.Get(id) ?? throw new ToolchainException($"Unknown toolchain '{id}'.");
        if (def.SystemWide) throw new ToolchainException($"{def.Name} is installed system-wide. Remove it with the Visual Studio Installer.");
        string home = ToolchainPaths.HomeOf(id);
        string uninstaller = Path.Combine(home, "unins000.exe");
        if (File.Exists(uninstaller))
            ToolchainLocator.RunCapture(uninstaller, ["/verysilent", "/norestart", "/suppressmsgboxes"], 300_000);
        TryDeleteDirectory(home);
        if (Directory.Exists(home)) throw new ToolchainException($"{def.Name} is in use. Close programs that use it and try again.");
        ToolchainState.Remove(id);
        ToolchainLocator.Refresh();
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
