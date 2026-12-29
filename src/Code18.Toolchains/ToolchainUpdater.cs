using System.Text.RegularExpressions;

namespace Code18.Toolchains;

/// <summary>An installed toolchain and the newest version of its publisher.</summary>
public sealed record ToolchainUpdate(ToolchainDef Definition, string Installed, string? Latest, string? Error)
{
    public bool Available => Latest is not null && ToolchainUpdater.Compare(Latest, Installed) > 0;
}

/// <summary>
/// Updates the toolchains .code 18 installed. A new version replaces the folder of the old one, so what the user added
/// to it is carried over (packages of pip, php.ini) or, where that is not possible, the toolchain is left alone.
/// </summary>
public static partial class ToolchainUpdater
{
    public static async Task<IReadOnlyList<ToolchainUpdate>> CheckAsync(HttpClient http, IReadOnlyCollection<string>? ids, CancellationToken ct)
    {
        var installed = ToolchainState.Load().Where(e => File.Exists(e.Executable) && ToolchainCatalog.Get(e.Id) is not null && (ids is null || ids.Contains(e.Id, StringComparer.OrdinalIgnoreCase)));
        var context = new ResolveContext(http, ct);
        return await Task.WhenAll(installed.Select(async e =>
        {
            var def = ToolchainCatalog.Get(e.Id)!;
            try { return new ToolchainUpdate(def, e.Version, def.Id == "rust" ? await Task.Run(() => NewestRust(e.Version), ct).ConfigureAwait(false) : (await def.Resolve(context).ConfigureAwait(false)).Version, null); }
            catch (Exception ex) when (ex is ToolchainException or HttpRequestException or System.Text.Json.JsonException or KeyNotFoundException || ex is TaskCanceledException && !ct.IsCancellationRequested)
            {
                return new ToolchainUpdate(def, e.Version, null, ex.GetBaseException().Message);
            }
        })).ConfigureAwait(false);
    }

    /// <summary>Compares the numbers of two versions in order: 1.9 is older than 1.10, 25.0.1+8 newer than 25.0.1.</summary>
    public static int Compare(string a, string b)
    {
        var x = Numbers(a);
        var y = Numbers(b);
        for (int i = 0; i < Math.Max(x.Count, y.Count); i++)
        {
            int c = (i < x.Count ? x[i] : 0).CompareTo(i < y.Count ? y[i] : 0);
            if (c != 0) return c;
        }
        return 0;
    }

    /// <summary>
    /// True when <paramref name="installed"/> is at least <paramref name="wanted"/>. Only the numbers both have are
    /// compared: some tools report 25.0.1 where the publisher's package is called 25.0.1+8.
    /// </summary>
    public static bool Satisfies(string installed, string wanted)
    {
        var have = Numbers(installed);
        var want = Numbers(wanted);
        for (int i = 0; i < Math.Min(have.Count, want.Count); i++)
            if (have[i] != want[i]) return have[i] > want[i];
        return true;
    }

    private static List<long> Numbers(string version) =>
        Number().Matches(version).Select(m => long.TryParse(m.Value, out long n) ? n : long.MaxValue).ToList();

    [GeneratedRegex(@"\d+")]
    private static partial Regex Number();

    /// <summary>What an update would remove and cannot bring back, or null when it is safe.</summary>
    public static string? Blocker(ToolchainDef def)
    {
        string home = ToolchainPaths.HomeOf(def.Id);
        return def.Id switch
        {
            "ruby" when HasOwnGems(home) => "its gems would be removed",
            "dotnet" when Directory.Exists(Path.Combine(home, "metadata", "workloads")) => "its workloads would be removed",
            _ => null,
        };
    }

    /// <summary>Gems the user installed have a cached package; the ones that come with Ruby do not.</summary>
    private static bool HasOwnGems(string home)
    {
        string gems = Path.Combine(home, "lib", "ruby", "gems");
        try { return Directory.Exists(gems) && Directory.EnumerateDirectories(gems).Any(d => Directory.Exists(Path.Combine(d, "cache")) && Directory.EnumerateFiles(Path.Combine(d, "cache"), "*.gem").Any()); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return true; }
    }

    /// <summary>Updates one toolchain. Returns a note for the user, or null; throws when it could not be updated.</summary>
    public static async Task<string?> UpdateAsync(ToolchainInstaller installer, ToolchainDef def, CancellationToken ct)
    {
        if (Blocker(def) is { } blocker) throw new ToolchainException($"{def.Name}: {blocker}.");
        if (def.Id == "rust") return UpdateRust(def);

        string home = ToolchainPaths.HomeOf(def.Id);
        // Windows would let the folder of a running program be replaced, and the program would go on with files of both versions.
        if (Running(home) is { } program) throw new ToolchainException($"{def.Name} is in use ({program}). Close it and try again.");
        string? packages = def.Id == "python" ? PipPackages(home) : null;
        string ini = Path.Combine(home, "php.ini");
        byte[]? phpIni = def.Id == "php" && File.Exists(ini) ? await File.ReadAllBytesAsync(ini, ct).ConfigureAwait(false) : null;

        var result = (await installer.InstallAsync([def], ct).ConfigureAwait(false))[0];
        if (result.Error is { } error) throw error as ToolchainException ?? new ToolchainException($"{def.Name}: {error.Message}", error);
        if (phpIni is not null && !File.Exists(ini)) await File.WriteAllBytesAsync(ini, phpIni, ct).ConfigureAwait(false);
        if (packages is null) return null;

        // The list stays on the disk until every package is back.
        string list = Path.Combine(ToolchainPaths.Root, "python-packages.txt");
        await File.WriteAllTextAsync(list, packages, ct).ConfigureAwait(false);
        int count = packages.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length;
        if (Run(result.Installed!.Executable, ["-m", "pip", "install", "--disable-pip-version-check", "-r", list], null, 900_000, out _) != 0)
            return $"not every package of pip could be installed again. Their list is in {list}";
        File.Delete(list);
        return $"{count} package(s) of pip installed again";
    }

    /// <summary>The name of a program that runs from <paramref name="home"/>, or null.</summary>
    private static string? Running(string home)
    {
        string folder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(home)) + "\\";
        foreach (var p in System.Diagnostics.Process.GetProcesses())
        {
            using (p)
            {
                try { if (p.MainModule?.FileName is { } file && file.StartsWith(folder, StringComparison.OrdinalIgnoreCase)) return Path.GetFileName(file); }
                catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or NotSupportedException) { }   // of another user, or already ended
            }
        }
        return null;
    }

    private static int Rustup(string[] args, int timeoutMs, out string output)
    {
        string home = ToolchainPaths.HomeOf("rust"), cargo = Path.Combine(home, "cargo");
        string rustup = Path.Combine(cargo, "bin", "rustup.exe");
        if (!File.Exists(rustup)) throw new ToolchainException("Rust: rustup.exe is missing. Install it again: dotcode toolchains install rust");
        return Run(rustup, args, new() { ["RUSTUP_HOME"] = Path.Combine(home, "rustup"), ["CARGO_HOME"] = cargo }, timeoutMs, out output);
    }

    /// <summary>"stable-x86_64-pc-windows-msvc - update available: 1.100.0 (...) -> 1.101.0 (...)"; the package itself is only called "stable".</summary>
    private static string NewestRust(string installed)
    {
        Rustup(["check"], 60_000, out string output);   // its exit code also says whether there is an update
        string line = output.Split('\n').FirstOrDefault(l => l.StartsWith("stable", StringComparison.Ordinal)) ?? throw new ToolchainException("rustup could not look for a new version.");
        int arrow = line.IndexOf("->", StringComparison.Ordinal);
        return arrow < 0 ? installed : RustVersion().Match(line, arrow) is { Success: true } m ? m.Value : throw new ToolchainException("rustup could not look for a new version.");
    }

    [GeneratedRegex(@"\d+\.\d+\.\d+")]
    private static partial Regex RustVersion();

    /// <summary>rustup updates Rust in place: other toolchains, targets and programs of cargo install stay.</summary>
    private static string? UpdateRust(ToolchainDef def)
    {
        string home = ToolchainPaths.HomeOf(def.Id);
        if (Rustup(["update", "stable"], 1_800_000, out string output) != 0)
            throw new ToolchainException($"{def.Name}: rustup could not update it. {output.Split('\n').LastOrDefault(l => l.Trim().Length > 0)?.Trim()}");
        ToolchainLocator.Refresh();
        string executable = Path.Combine(home, def.MainExecutable);
        string version = ToolchainLocator.ProbeVersion(def.Id, executable, home) ?? throw new ToolchainException($"{def.Name} was updated, but it does not start.");
        ToolchainState.Upsert(new ToolchainState.Entry(def.Id, version, home, executable, DateTime.UtcNow));
        ToolchainLocator.Refresh();
        return null;
    }

    /// <summary>The packages pip installed, one per line; null when there are none besides pip itself.</summary>
    private static string? PipPackages(string home)
    {
        string python = Path.Combine(home, "python.exe");
        if (!File.Exists(python)) return null;
        if (Run(python, ["-m", "pip", "freeze", "--disable-pip-version-check"], null, 60_000, out string output) != 0)
            throw new ToolchainException("Python: the installed packages could not be listed, so it was not updated.");
        return output.Trim() is { Length: > 0 } list ? list.ReplaceLineEndings("\n") + "\n" : null;
    }

    private static int Run(string exe, string[] args, Dictionary<string, string>? env, int timeoutMs, out string output)
    {
        var psi = new System.Diagnostics.ProcessStartInfo(exe) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (string a in args) psi.ArgumentList.Add(a);
        foreach (var (name, value) in env ?? []) psi.Environment[name] = value;
        using var p = System.Diagnostics.Process.Start(psi) ?? throw new ToolchainException($"{Path.GetFileName(exe)} could not be started.");
        var text = p.StandardOutput.ReadToEndAsync();
        var errors = p.StandardError.ReadToEndAsync();
        if (!p.WaitForExit(timeoutMs))
        {
            try { p.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
            output = "";
            return -1;
        }
        p.WaitForExit();
        output = p.ExitCode == 0 ? text.Result : text.Result + "\n" + errors.Result;
        return p.ExitCode;
    }
}
