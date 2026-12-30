using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using Code18.Toolchains;

namespace Code18.Cli;

/// <summary>
/// dotcode buildtools: the state of .code 18 Build Tools, their update from GitHub Packages, the installed versions,
/// switching between them and removing them. Updates unpack the new version next to the one in use (nothing in use
/// is replaced) and need administrator rights once: Windows asks for them in its own window.
/// </summary>
internal static class BuildToolsCommands
{
    public static int Run(IReadOnlyList<string> args)
    {
        string verb = args.Count > 0 ? args[0].ToLowerInvariant() : "status";
        var rest = args.Skip(1).ToList();
        return verb switch
        {
            "status" or "info" => Status(),
            "update" or "upgrade" => Update(rest),
            "versions" or "list" or "ls" => Versions(),
            "use" or "switch" => Use(rest),
            "uninstall" or "remove" => BuildTools.Uninstall(rest, Console.Out),
            "apply" => Apply(rest),
            "clean" => Clean(),
            _ => throw new UsageException($"unknown command '{args[0]}': use status, update, versions, use or uninstall."),
        };
    }

    private static string? Option(List<string> args, string name)
    {
        int i = args.FindIndex(a => a.Equals(name, StringComparison.OrdinalIgnoreCase));
        return i >= 0 && i + 1 < args.Count ? args[i + 1] : null;
    }

    private static HttpClient CreateClient()
    {
        var http = new HttpClient(new SocketsHttpHandler { AutomaticDecompression = DecompressionMethods.All, ConnectTimeout = TimeSpan.FromSeconds(20) })
        { Timeout = Timeout.InfiniteTimeSpan };
        http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("dotcode", BuildTools.ProductVersion));
        return http;
    }

    private static string Short(string? digest) => digest is { Length: >= 12 } ? digest[..12] : digest ?? "unknown";

    // ------------------------------------------------------------------ status

    private static int Status()
    {
        if (BuildTools.InstalledVersion is not { } version || BuildTools.HomeDirectory is not { } home)
        {
            Out.Line($"{BuildTools.DisplayName} are not installed on this computer. Install them in Setup > Languages and tools.");
            return 1;
        }
        Out.Line($"{BuildTools.DisplayName} {version}", ConsoleColor.White);
        Out.Line($"  Folder    {home}");
        Out.Line($"  Package   SHA-256 {Short(BuildTools.InstalledDigest)}");
        Out.Line($"  Versions  {BuildTools.Versions().Count} installed (dotcode buildtools versions)");
        var problems = BuildTools.Check();
        Out.Mark(problems.Count == 0 ? Mark.Ok : Mark.Warn, problems.Count == 0 ? "everything is in place" : "needs repair: " + string.Join(", ", problems),
                 problems.Count == 0 ? null : "Setup > Repair puts it right");
        Out.Dim("dotcode buildtools update looks for a newer version.");
        return 0;
    }

    // ------------------------------------------------------------------ update

    private static int Update(List<string> args)
    {
        bool check = args.Contains("--check", StringComparer.OrdinalIgnoreCase);
        string tag = Option(args, "--version") ?? "latest";
        string? from = Option(args, "--from");
        if (BuildTools.InstalledVersion is null)
            return Out.Fail($"{BuildTools.DisplayName} are not installed on this computer. Install them in Setup > Languages and tools.");

        using var http = CreateClient();
        ResolvedPackage package;
        if (from is not null)
        {
            // A package that is not published (Build.cmd: builds\code18-buildtools-<version>.zip): a new build of the
            // same version is an update when it was made after the installed one.
            try { package = LocalPackage(Path.GetFullPath(from)); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or System.Text.Json.JsonException)
            {
                return Out.Fail($"{from} is not a {BuildTools.DisplayName} package: {ex.Message}");
            }
            Out.Line($"Package {package.FileName}: {package.Version} (SHA-256 {Short(package.Hash)}, not published)");
        }
        else
        using (var spinner = new Spinner($"Looking for {BuildTools.DisplayName} on GitHub Packages"))
        {
            try { package = BuildTools.FindAsync(http, [tag], CancellationToken.None).GetAwaiter().GetResult(); }
            catch (Exception ex) when (ex is ToolchainException or HttpRequestException or TaskCanceledException)
            {
                spinner.Done(ex.Message, ok: false);
                return 1;
            }
            spinner.Done($"Found {package.Version} (SHA-256 {Short(package.Hash)})");
        }

        if (!BuildTools.IsNewPackage(package, requested: Option(args, "--version") is not null))
        {
            Out.Mark(Mark.Ok, $"{BuildTools.DisplayName} {BuildTools.InstalledVersion} are up to date.");
            return check || !BuildTools.Versions().Any(v => RetiredPackages.HasCommand(v.Directory)) ? 0 : CleanElevated();
        }
        bool sameVersion = package.Version == BuildTools.InstalledVersion;
        Out.Line(sameVersion
            ? $"A new build of {package.Version} is available (installed: {BuildTools.InstalledVersion}, SHA-256 {Short(BuildTools.InstalledDigest)})."
            : $"{BuildTools.DisplayName} {package.Version} is available (installed: {BuildTools.InstalledVersion}).", ConsoleColor.White);
        if (check)
        {
            Out.Dim("dotcode buildtools update installs it.");
            return 1;
        }

        string? folder = from is null ? Directory.CreateTempSubdirectory("code18-buildtools-update-").FullName : null;
        string file = folder is not null ? Path.Combine(folder, package.FileName) : package.Url.LocalPath;
        try
        {
            if (from is null) Download(http, package, file);
            if (BuildTools.IsAdministrator) return Install(file, package.Version, package.Hash!, pause: false);

            // Program Files and the system PATH: Windows asks for administrator rights; the update runs in that window.
            Out.Line("Windows asks for administrator rights: Build Tools are installed for all users.");
            var psi = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = true, Verb = "runas" };
            foreach (string a in new[] { "buildtools", "apply", file, "--version", package.Version, "--digest", package.Hash!, "--pause" })
                psi.ArgumentList.Add(a);
            int code;
            try
            {
                using var p = Process.Start(psi)!;
                p.WaitForExit();
                code = p.ExitCode;
            }
            catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223)
            {
                Out.Fail("administrator rights were not granted. Nothing was changed.");
                return 1602;
            }
            if (code == 0) Updated(package.Version);
            else Out.Fail($"the update did not finish (exit code {code}). The version in use did not change.");
            return code;
        }
        finally
        {
            if (folder is not null)
            {
                try { Directory.Delete(folder, recursive: true); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
        }
    }

    /// <summary>A Build Tools package on this computer: its version from buildtools.json inside, its SHA-256 and date.</summary>
    private static ResolvedPackage LocalPackage(string file)
    {
        string version;
        using (var zip = System.IO.Compression.ZipFile.OpenRead(file))
        {
            var entry = zip.GetEntry("buildtools.json") ?? throw new InvalidDataException("it has no buildtools.json");
            using var json = System.Text.Json.JsonDocument.Parse(entry.Open());
            version = json.RootElement.GetProperty("version").GetString() is { Length: > 0 } v ? v : throw new InvalidDataException("it names no version");
        }
        using var stream = File.OpenRead(file);
        string sha = Convert.ToHexString(SHA256.HashData(stream));
        return new ResolvedPackage(version, new Uri(file), Path.GetFileName(file), stream.Length, HashKind.Sha256Hex, sha)
        {
            Published = File.GetLastWriteTimeUtc(file),
        };
    }

    /// <summary>Hidden: removes the versions that still have the retired package command (needs administrator rights).</summary>
    private static int Clean()
    {
        var (_, versions) = RetiredPackages.RemoveEverywhere();
        Out.Line($"Removed {versions} version(s) with the retired package command.");
        return 0;
    }

    private static int CleanElevated()
    {
        if (BuildTools.IsAdministrator) return Clean();
        Out.Line("An older version still has the retired package command. Windows asks for administrator rights to remove it.");
        var psi = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden };
        psi.ArgumentList.Add("buildtools");
        psi.ArgumentList.Add("clean");
        try
        {
            using var p = Process.Start(psi)!;
            p.WaitForExit();
            if (p.ExitCode == 0) Out.Mark(Mark.Ok, "The older version was removed.");
            return p.ExitCode;
        }
        catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            Out.Line("Administrator rights were not granted: it stays until the next update or Setup.");
            return 0;
        }
    }

    private static void Updated(string version)
    {
        Out.Mark(Mark.Ok, $"{BuildTools.DisplayName} {version} are now in use.");
        Out.Dim("New windows use it; windows that are open keep the version they started with.");
    }

    /// <summary>Downloads the package with a progress bar and checks its SHA-256.</summary>
    private static void Download(HttpClient http, ResolvedPackage package, string file)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, package.Url);
        foreach (var (name, value) in package.Headers) request.Headers.TryAddWithoutValidation(name, value);
        using var response = http.Send(request, HttpCompletionOption.ResponseHeadersRead);
        if (!response.IsSuccessStatusCode) throw new HttpRequestException($"the download answered {(int)response.StatusCode} {response.ReasonPhrase}");
        long total = response.Content.Headers.ContentLength ?? package.Size ?? -1;
        using var bar = new ProgressBar(package.FileName, total);
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        using (var input = response.Content.ReadAsStream())
        using (var output = File.Create(file))
        {
            var buffer = new byte[81920];
            long done = 0;
            while (true)
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
                int n = input.ReadAsync(buffer, timeout.Token).AsTask().GetAwaiter().GetResult();
                if (n == 0) break;
                output.Write(buffer, 0, n);
                sha.AppendData(buffer, 0, n);
                done += n;
                bar.Report(done);
            }
            if (total > 0 && done != total) throw new IOException($"the download ended after {Out.Size(done)} of {Out.Size(total)}.");
        }
        bar.Done();
        string actual = Convert.ToHexString(sha.GetHashAndReset());
        if (!actual.Equals(package.Hash, StringComparison.OrdinalIgnoreCase))
            throw new IOException($"the SHA-256 of the download is {actual.ToLowerInvariant()}, GitHub Packages says {package.Hash}. Nothing was installed.");
        Out.Mark(Mark.Ok, "SHA-256 verified");
    }

    /// <summary>Hidden: the part that needs administrator rights (started by update through Windows' prompt).</summary>
    private static int Apply(List<string> args)
    {
        bool pause = args.Contains("--pause", StringComparer.OrdinalIgnoreCase);
        string? file = args.FirstOrDefault(a => !a.StartsWith("--", StringComparison.Ordinal) && File.Exists(a));
        string? version = Option(args, "--version"), digest = Option(args, "--digest");
        if (file is null || version is null || digest is null) throw new UsageException("apply needs the package, --version and --digest.");
        Out.Line($"Updating {BuildTools.DisplayName} to {version}", ConsoleColor.White);
        using (var stream = File.OpenRead(file))
        {
            if (!Convert.ToHexString(SHA256.HashData(stream)).Equals(digest, StringComparison.OrdinalIgnoreCase))
                return Finish(Out.Fail("the package changed after it was downloaded. Nothing was installed."), pause);
        }
        return Install(file, version, digest, pause);
    }

    private static int Install(string file, string version, string digest, bool pause)
    {
        int code;
        try
        {
            using (var bar = new ProgressBar("Installing", 1000, bytes: false))
            {
                BuildTools.Install(file, version, digest, f => bar.Fraction(f), CancellationToken.None);
                bar.Done();
            }
            Updated(version);
            code = 0;
        }
        catch (Exception ex) when (ex is ToolchainException or IOException or UnauthorizedAccessException or InvalidDataException)
        {
            code = Out.Fail(ex.Message);
        }
        return Finish(code, pause);
    }

    /// <summary>The window Windows opened for administrator rights stays a moment (until a key on an error).</summary>
    private static int Finish(int code, bool pause)
    {
        if (!pause) return code;
        if (code == 0) Thread.Sleep(1500);
        else
        {
            Console.WriteLine("Press Enter to close this window.");
            Console.ReadLine();
        }
        return code;
    }

    // ------------------------------------------------------------------ versions

    private static int Versions()
    {
        var builds = BuildTools.Versions();
        if (builds.Count == 0)
        {
            Out.Line(BuildTools.HomeDirectory is { } home
                ? $"{BuildTools.DisplayName} {BuildTools.InstalledVersion} in {home} (one version; dotcode buildtools update keeps the previous one next to the new one)."
                : $"{BuildTools.DisplayName} are not installed on this computer.");
            return 0;
        }
        Out.Table(["", "version", "package", "folder"],
            builds.Select(b => new[] { b.Current ? "*" : "", b.Version, Short(b.Digest), b.Directory }));
        Out.Dim("* in use. dotcode buildtools use <version> switches to another one.");
        return 0;
    }

    private static int Use(List<string> args)
    {
        bool pause = args.Contains("--pause", StringComparer.OrdinalIgnoreCase);
        string want = args.FirstOrDefault(a => !a.StartsWith("--", StringComparison.Ordinal))
                      ?? throw new UsageException("which version? dotcode buildtools versions lists them.");
        var builds = BuildTools.Versions();
        var build = builds.FirstOrDefault(b => b.Name.Equals(want, StringComparison.OrdinalIgnoreCase))
                    ?? builds.FirstOrDefault(b => b.Version.Equals(want, StringComparison.OrdinalIgnoreCase));
        if (build is null) return Out.Fail($"version {want} is not installed. dotcode buildtools versions lists the installed ones.");
        if (build.Current)
        {
            Out.Mark(Mark.Ok, $"{build.Version} is already in use.");
            return 0;
        }
        if (!BuildTools.IsAdministrator)
        {
            Out.Line("Windows asks for administrator rights: Build Tools are installed for all users.");
            var psi = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = true, Verb = "runas" };
            foreach (string a in new[] { "buildtools", "use", build.Name, "--pause" }) psi.ArgumentList.Add(a);
            try
            {
                using var p = Process.Start(psi)!;
                p.WaitForExit();
                if (p.ExitCode == 0) Updated(build.Version);
                return p.ExitCode;
            }
            catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223)
            {
                Out.Fail("administrator rights were not granted. Nothing was changed.");
                return 1602;
            }
        }
        try
        {
            BuildTools.Use(build);
            Updated(build.Version);
            return Finish(0, pause);
        }
        catch (Exception ex) when (ex is ToolchainException or IOException or UnauthorizedAccessException)
        {
            return Finish(Out.Fail(ex.Message), pause);
        }
    }
}
