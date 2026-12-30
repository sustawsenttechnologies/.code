using System.Text.Json;

namespace Code18.Toolchains;

/// <summary>
/// Every language toolchain / runtime .code 18 can install. Versions are never hard-coded: each resolver asks the
/// vendor's official release feed for the latest stable build at install time, together with its checksum.
/// </summary>
public static class ToolchainCatalog
{
    private const long MB = 1024L * 1024, GB = 1024 * MB;

    public static IReadOnlyList<ToolchainDef> All { get; } =
    [
        // ------------------------------------------------------------------ .code 18
        new()
        {
            Id = BuildTools.Id, Name = BuildTools.DisplayName, Logo = "code18-buildtools", Group = ToolchainGroup.Code18, Publisher = BuildTools.Publisher,
            Languages = ["dotcode", "Command line", "CI"], License = "MIT",
            Homepage = "https://github.com/sustawsenttechnologies/.code", DownloadBytes = 33 * MB, DiskBytes = 75 * MB,
            Kind = InstallKind.Code18BuildTools, SystemWide = true, NeedsElevation = true, MainExecutable = @"bin\dotcode.exe",
            Resolve = BuildTools.ResolveAsync,
        },

        // ------------------------------------------------------------------ desktop / Windows
        new()
        {
            Id = "dotnet", Name = ".NET SDK", Logo = "dotnet", Group = ToolchainGroup.Desktop, Publisher = "Microsoft · .NET Foundation",
            Languages = ["C#", "F#", "Visual Basic", "Windows Forms", "WPF", "Console"], License = "MIT",
            Homepage = "https://dotnet.microsoft.com", DownloadBytes = 290 * MB, DiskBytes = 850 * MB,
            Kind = InstallKind.Zip, MainExecutable = "dotnet.exe",
            Resolve = c => ResolveDotnet(c, sdk: true),
        },
        new()
        {
            Id = "dotnet-runtime", Name = ".NET Desktop Runtime", Logo = "dotnet", Group = ToolchainGroup.Desktop, Publisher = "Microsoft · .NET Foundation",
            Languages = ["C#", "F#", "Visual Basic", "Windows Forms", "WPF"], License = "MIT",
            Homepage = "https://dotnet.microsoft.com", DownloadBytes = 60 * MB, DiskBytes = 190 * MB,
            Kind = InstallKind.Zip, MainExecutable = "dotnet.exe", VersionArguments = ["--list-runtimes"],
            ForIde = false, ForRedistributable = true,
            Resolve = c => ResolveDotnet(c, sdk: false),
        },
        new()
        {
            Id = "msvc", Name = "MSVC Build Tools", Logo = "visualstudio", Group = ToolchainGroup.Desktop, Publisher = "Microsoft",
            Languages = ["C++", "C", "Win32", "CMake"], License = "Microsoft Software License",
            Homepage = "https://visualstudio.microsoft.com/visual-cpp-build-tools/", DownloadBytes = 2600 * MB, DiskBytes = 7 * GB,
            Kind = InstallKind.VisualStudio, SystemWide = true, NeedsElevation = true, MainExecutable = "cl.exe",
            InstallerArgs = ["--passive", "--wait", "--norestart", "--nocache",
                             "--add", "Microsoft.VisualStudio.Workload.VCTools", "--includeRecommended"],
            SuccessExitCodes = [0, 3010],
            Resolve = ResolveVisualStudio,
        },

        // ------------------------------------------------------------------ native / systems
        new()
        {
            Id = "rust", Name = "Rust", Logo = "rust", Group = ToolchainGroup.Native, Publisher = "Rust Foundation · rustup",
            Languages = ["Rust", "Cargo"], License = "MIT / Apache-2.0",
            Homepage = "https://www.rust-lang.org", DownloadBytes = 260 * MB, DiskBytes = 950 * MB,
            Kind = InstallKind.Rustup, MainExecutable = @"cargo\bin\cargo.exe",
            Resolve = ResolveRustup,
        },
        new()
        {
            Id = "llvm-mingw", Name = "LLVM / Clang (MinGW)", Logo = "llvm", Group = ToolchainGroup.Native, Publisher = "LLVM Project · llvm-mingw",
            Languages = ["C", "C++", "Win32"], License = "Apache-2.0 WITH LLVM-exception",
            Homepage = "https://github.com/mstorsjo/llvm-mingw", DownloadBytes = 175 * MB, DiskBytes = 1100 * MB,
            Kind = InstallKind.Zip, MainExecutable = @"bin\clang++.exe",
            Resolve = ResolveLlvmMingw,
        },
        new()
        {
            Id = "go", Name = "Go", Logo = "go", Group = ToolchainGroup.Native, Publisher = "Google · The Go Authors",
            Languages = ["Go"], License = "BSD-3-Clause",
            Homepage = "https://go.dev", DownloadBytes = 80 * MB, DiskBytes = 260 * MB,
            Kind = InstallKind.Zip, MainExecutable = @"bin\go.exe", VersionArguments = ["version"],
            Resolve = ResolveGo,
        },
        new()
        {
            Id = "swift", Name = "Swift", Logo = "swift", Group = ToolchainGroup.Native, Publisher = "Swift.org · Apple",
            Languages = ["Swift", "Swift Package Manager", "Foundation"], License = "Apache-2.0",
            Homepage = "https://www.swift.org", DownloadBytes = 2000 * MB, DiskBytes = 5 * GB,
            Kind = InstallKind.UserBundle, MainExecutable = @"usr\bin\swift.exe", Requires = ["msvc"],
            // Swift's own installer: for this user only, into %LOCALAPPDATA%\Programs\Swift, no restart.
            InstallerArgs = ["/quiet", "/norestart"], SuccessExitCodes = [0, 3010],
            UninstallDisplayName = "Swift Developer Toolkit",
            Resolve = ResolveSwift,
        },
        new()
        {
            Id = "zig", Name = "Zig", Logo = "zig", Group = ToolchainGroup.Native, Publisher = "Zig Software Foundation",
            Languages = ["Zig", "C", "C++"], License = "MIT",
            Homepage = "https://ziglang.org", DownloadBytes = 95 * MB, DiskBytes = 420 * MB,
            Kind = InstallKind.Zip, MainExecutable = "zig.exe", VersionArguments = ["version"],
            Resolve = ResolveZig,
        },

        // ------------------------------------------------------------------ web / JavaScript
        new()
        {
            Id = "node", Name = "Node.js", Logo = "nodejs", Group = ToolchainGroup.Web, Publisher = "OpenJS Foundation",
            Languages = ["JavaScript", "npm"], License = "MIT",
            Homepage = "https://nodejs.org", DownloadBytes = 34 * MB, DiskBytes = 110 * MB,
            Kind = InstallKind.Zip, MainExecutable = "node.exe", ForRedistributable = true,
            Resolve = ResolveNode,
        },
        new()
        {
            Id = "electron", Name = "Electron", Logo = "electron", Group = ToolchainGroup.Web, Publisher = "OpenJS Foundation",
            Languages = ["JavaScript", "HTML", "CSS", "Desktop"], License = "MIT",
            Homepage = "https://www.electronjs.org", DownloadBytes = 115 * MB, DiskBytes = 310 * MB,
            Kind = InstallKind.Zip, MainExecutable = "electron.exe", ForRedistributable = true,
            // electron.exe opens a window instead of printing a version; the package version is used.
            VerifyAfterInstall = false,
            Resolve = ResolveElectron,
        },
        new()
        {
            Id = "typescript", Name = "TypeScript", Logo = "typescript", Group = ToolchainGroup.Web, Publisher = "Microsoft",
            Languages = ["TypeScript"], License = "Apache-2.0",
            Homepage = "https://www.typescriptlang.org", DownloadBytes = 12 * MB, DiskBytes = 35 * MB,
            Kind = InstallKind.Tgz, MainExecutable = "tsc.exe", VersionArguments = ["--version"], Requires = ["node"],
            Resolve = ResolveTypeScript,
        },
        new()
        {
            Id = "deno", Name = "Deno", Logo = "deno", Group = ToolchainGroup.Web, Publisher = "Deno Land",
            Languages = ["TypeScript", "JavaScript"], License = "MIT",
            Homepage = "https://deno.com", DownloadBytes = 45 * MB, DiskBytes = 125 * MB,
            Kind = InstallKind.Zip, MainExecutable = "deno.exe", ForRedistributable = true,
            Resolve = c => ResolveGitHubZip(c, "denoland/deno", n => n == "deno-x86_64-pc-windows-msvc.zip", "Windows x64", n => n + ".sha256sum"),
        },
        new()
        {
            Id = "bun", Name = "Bun", Logo = "bun", Group = ToolchainGroup.Web, Publisher = "Oven",
            Languages = ["TypeScript", "JavaScript"], License = "MIT",
            Homepage = "https://bun.sh", DownloadBytes = 45 * MB, DiskBytes = 115 * MB,
            Kind = InstallKind.Zip, MainExecutable = "bun.exe", ForRedistributable = true,
            Resolve = c => ResolveGitHubZip(c, "oven-sh/bun", n => n == "bun-windows-x64.zip", "Windows x64", _ => "SHASUMS256.txt"),
        },

        // ------------------------------------------------------------------ scripting
        new()
        {
            Id = "python", Name = "Python", Logo = "python", Group = ToolchainGroup.Scripting, Publisher = "Python Software Foundation",
            Languages = ["Python", "pip"], License = "PSF-2.0",
            Homepage = "https://www.python.org", DownloadBytes = 22 * MB, DiskBytes = 95 * MB,
            Kind = InstallKind.NuGet, ArchiveSubfolder = "tools", MainExecutable = "python.exe", ForRedistributable = true,
            Resolve = ResolvePython,
        },
        new()
        {
            Id = "php", Name = "PHP", Logo = "php", Group = ToolchainGroup.Scripting, Publisher = "The PHP Group",
            Languages = ["PHP"], License = "PHP-3.01",
            Homepage = "https://www.php.net", DownloadBytes = 32 * MB, DiskBytes = 110 * MB,
            Kind = InstallKind.Zip, MainExecutable = "php.exe", ForRedistributable = true,
            Resolve = ResolvePhp,
        },
        new()
        {
            Id = "ruby", Name = "Ruby", Logo = "ruby", Group = ToolchainGroup.Scripting, Publisher = "RubyInstaller · Ruby Association",
            Languages = ["Ruby", "RubyGems"], License = "BSD-2-Clause / Ruby",
            Homepage = "https://rubyinstaller.org", DownloadBytes = 20 * MB, DiskBytes = 130 * MB,
            Kind = InstallKind.RunInstaller, MainExecutable = @"bin\ruby.exe", ForRedistributable = true,
            InstallerArgs = ["/verysilent", "/currentuser", "/norestart", "/suppressmsgboxes", "/tasks=", "/dir={dir}"],
            Resolve = c => ResolveGitHubZip(c, "oneclick/rubyinstaller2",
                n => n.StartsWith("rubyinstaller-", StringComparison.Ordinal) && !n.Contains("devkit") && n.EndsWith("-x64.exe", StringComparison.Ordinal),
                "Windows x64 installer", null),
        },

        // ------------------------------------------------------------------ JVM
        new()
        {
            Id = "java", Name = "Java (Eclipse Temurin JDK)", Logo = "java", Group = ToolchainGroup.Jvm, Publisher = "Eclipse Adoptium",
            Languages = ["Java", "Swing"], License = "GPL-2.0 WITH Classpath-exception",
            Homepage = "https://adoptium.net", DownloadBytes = 200 * MB, DiskBytes = 340 * MB,
            Kind = InstallKind.Zip, MainExecutable = @"bin\javac.exe", VersionArguments = ["-version"],
            Resolve = c => ResolveTemurin(c, "jdk"),
        },
        new()
        {
            Id = "java-runtime", Name = "Java Runtime (Eclipse Temurin JRE)", Logo = "java", Group = ToolchainGroup.Jvm, Publisher = "Eclipse Adoptium",
            Languages = ["Java", "Kotlin"], License = "GPL-2.0 WITH Classpath-exception",
            Homepage = "https://adoptium.net", DownloadBytes = 50 * MB, DiskBytes = 160 * MB,
            Kind = InstallKind.Zip, MainExecutable = @"bin\java.exe", VersionArguments = ["-version"],
            ForIde = false, ForRedistributable = true,
            Resolve = c => ResolveTemurin(c, "jre"),
        },
        new()
        {
            Id = "kotlin", Name = "Kotlin", Logo = "kotlin", Group = ToolchainGroup.Jvm, Publisher = "JetBrains · Kotlin Foundation",
            Languages = ["Kotlin"], License = "Apache-2.0",
            Homepage = "https://kotlinlang.org", DownloadBytes = 92 * MB, DiskBytes = 110 * MB,
            Kind = InstallKind.Zip, MainExecutable = @"bin\kotlinc.bat", VersionArguments = ["-version"], Requires = ["java"],
            Resolve = c => ResolveGitHubZip(c, "JetBrains/kotlin",
                n => n.StartsWith("kotlin-compiler-", StringComparison.Ordinal) && n.EndsWith(".zip", StringComparison.Ordinal) && !n.Contains("native"),
                "compiler", n => n + ".sha256"),
        },

        // ------------------------------------------------------------------ cross-platform
        new()
        {
            Id = "dart", Name = "Dart SDK", Logo = "dart", Group = ToolchainGroup.CrossPlatform, Publisher = "Google",
            Languages = ["Dart"], License = "BSD-3-Clause",
            Homepage = "https://dart.dev", DownloadBytes = 215 * MB, DiskBytes = 640 * MB,
            Kind = InstallKind.Zip, MainExecutable = @"bin\dart.exe",
            Resolve = ResolveDart,
        },
    ];

    public static ToolchainDef? Get(string id) => All.FirstOrDefault(t => string.Equals(t.Id, id, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Adds missing dependencies and orders the list so requirements are installed first, also when a requirement
    /// is on the computer already and was selected again to reinstall it.
    /// </summary>
    public static List<ToolchainDef> WithDependencies(IEnumerable<string> ids, Func<string, bool>? alreadyInstalled = null)
    {
        var requested = new HashSet<string>(ids, StringComparer.OrdinalIgnoreCase);
        var result = new List<ToolchainDef>();
        void Add(string id)
        {
            var def = Get(id) ?? throw new ToolchainException($"Unknown toolchain '{id}'.");
            if (result.Contains(def)) return;
            foreach (var dep in def.Requires)
                if (requested.Contains(dep) || alreadyInstalled?.Invoke(dep) != true) Add(dep);
            result.Add(def);
        }
        foreach (var id in requested) Add(id);
        return result;
    }

    // ================================================================== resolvers

    private static async Task<ResolvedPackage> ResolveDotnet(ResolveContext c, bool sdk)
    {
        using var index = await c.JsonAsync("https://dotnetcli.blob.core.windows.net/dotnet/release-metadata/releases-index.json");
        var channel = index.RootElement.GetProperty("releases-index").EnumerateArray()
            .Where(r => r.GetProperty("release-type").GetString() == "lts" && r.GetProperty("support-phase").GetString() is "active" or "maintenance")
            .OrderByDescending(r => Version.Parse(r.GetProperty("channel-version").GetString()!))
            .Select(r => r.GetProperty("releases.json").GetString()!)
            .FirstOrDefault() ?? throw new ToolchainException("No supported .NET LTS channel was found.");
        using var releases = await c.JsonAsync(channel);
        var latest = releases.RootElement.GetProperty("releases")[0];
        if (sdk) return DotnetFile(latest, "sdk", "dotnet-sdk-win-x64.zip");
        // The Desktop Runtime archive holds only Microsoft.WindowsDesktop.App; dotnet.exe, hostfxr and
        // Microsoft.NETCore.App come in the .NET Runtime archive of the same release, extracted into the same folder.
        return DotnetFile(latest, "windowsdesktop", "windowsdesktop-runtime-win-x64.zip") with
        {
            Extras = [DotnetFile(latest, "runtime", "dotnet-runtime-win-x64.zip")],
        };
    }

    private static ResolvedPackage DotnetFile(JsonElement release, string part, string wanted)
    {
        var section = release.GetProperty(part);
        var file = section.GetProperty("files").EnumerateArray().FirstOrDefault(f => f.GetProperty("name").GetString() == wanted);
        if (file.ValueKind != JsonValueKind.Object) throw new ToolchainException($".NET release has no {wanted}.");
        string url = file.GetProperty("url").GetString()!;
        return new ResolvedPackage(section.GetProperty("version").GetString()!, new Uri(url), Path.GetFileName(new Uri(url).LocalPath),
            null, HashKind.Sha512Hex, file.GetProperty("hash").GetString());
    }

    private static async Task<ResolvedPackage> ResolveVisualStudio(ResolveContext c)
    {
        // aka.ms redirects to the current stable bootstrapper on download.visualstudio.microsoft.com.
        using var req = new HttpRequestMessage(HttpMethod.Head, "https://aka.ms/vs/stable/vs_BuildTools.exe");
        using var res = await c.Http.SendAsync(req, c.Cancellation);
        res.EnsureSuccessStatusCode();
        var final = res.RequestMessage!.RequestUri!;
        if (!final.Host.EndsWith(".microsoft.com", StringComparison.OrdinalIgnoreCase))
            throw new ToolchainException("The Visual Studio download link did not resolve to microsoft.com.");
        return new ResolvedPackage("stable", final, "vs_BuildTools.exe", res.Content.Headers.ContentLength);
    }

    private static async Task<ResolvedPackage> ResolveRustup(ResolveContext c)
    {
        const string url = "https://static.rust-lang.org/rustup/dist/x86_64-pc-windows-msvc/rustup-init.exe";
        return new ResolvedPackage("stable", new Uri(url), "rustup-init.exe", null, HashKind.Sha256Hex, await c.RequiredSha256Async(url + ".sha256"));
    }

    private static async Task<ResolvedPackage> ResolveLlvmMingw(ResolveContext c)
    {
        var rel = await c.GitHubLatestAsync("mstorsjo/llvm-mingw");
        var asset = ResolveContext.Asset(rel, n => n.EndsWith("-ucrt-x86_64.zip", StringComparison.Ordinal), "UCRT x86_64");
        return new ResolvedPackage(rel.Tag, new Uri(asset.Url), asset.Name, asset.Size > 0 ? asset.Size : null, asset.Sha256 is null ? HashKind.None : HashKind.Sha256Hex, asset.Sha256);
    }

    private static async Task<ResolvedPackage> ResolveGo(ResolveContext c)
    {
        using var doc = await c.JsonAsync("https://go.dev/dl/?mode=json");
        var release = doc.RootElement.EnumerateArray().First(r => r.GetProperty("stable").GetBoolean());
        var file = release.GetProperty("files").EnumerateArray().First(f =>
            f.GetProperty("os").GetString() == "windows" && f.GetProperty("arch").GetString() == "amd64" && f.GetProperty("kind").GetString() == "archive");
        string name = file.GetProperty("filename").GetString()!;
        return new ResolvedPackage(release.GetProperty("version").GetString()!.TrimStart('g', 'o'), new Uri("https://go.dev/dl/" + name), name,
            file.GetProperty("size").GetInt64(), HashKind.Sha256Hex, file.GetProperty("sha256").GetString());
    }

    private static async Task<ResolvedPackage> ResolveZig(ResolveContext c)
    {
        using var doc = await c.JsonAsync("https://ziglang.org/download/index.json");
        var (version, element) = doc.RootElement.EnumerateObject()
            .Where(p => p.Name != "master" && Version.TryParse(p.Name, out _) && p.Value.TryGetProperty("x86_64-windows", out _))
            .Select(p => (Version.Parse(p.Name), p.Value.GetProperty("x86_64-windows")))
            .OrderByDescending(p => p.Item1).First();
        string url = element.GetProperty("tarball").GetString()!;
        return new ResolvedPackage(version.ToString(), new Uri(url), Path.GetFileName(new Uri(url).LocalPath),
            long.TryParse(element.GetProperty("size").ToString(), out long size) ? size : null, HashKind.Sha256Hex, element.GetProperty("shasum").GetString());
    }

    private static async Task<ResolvedPackage> ResolveSwift(ResolveContext c)
    {
        // swift.org's own list of releases, oldest first; the newest one with a Windows x64 toolchain is installed.
        using var doc = await c.JsonAsync("https://www.swift.org/api/v1/install/releases.json");
        var release = doc.RootElement.EnumerateArray().Reverse().FirstOrDefault(r =>
            r.TryGetProperty("platforms", out var platforms) && platforms.EnumerateArray().Any(p =>
                p.GetProperty("platform").GetString() == "Windows" &&
                p.TryGetProperty("archs", out var archs) && archs.EnumerateArray().Any(a => a.GetString() == "x86_64")));
        if (release.ValueKind != JsonValueKind.Object) throw new ToolchainException("swift.org lists no Swift release for Windows.");
        string tag = release.GetProperty("tag").GetString()!;                   // swift-6.4.3-RELEASE
        string version = release.GetProperty("name").GetString()!;               // 6.4.3
        string name = tag + "-windows10.exe";
        var url = new Uri($"https://download.swift.org/{tag.ToLowerInvariant()}/windows10/{tag}/{name}");
        return new ResolvedPackage(version, url, name);
    }

    private static async Task<ResolvedPackage> ResolveNode(ResolveContext c)
    {
        using var doc = await c.JsonAsync("https://nodejs.org/dist/index.json");
        var release = doc.RootElement.EnumerateArray().First(r =>
            r.GetProperty("lts").ValueKind == JsonValueKind.String &&
            r.GetProperty("files").EnumerateArray().Any(f => f.GetString() == "win-x64-zip"));
        string v = release.GetProperty("version").GetString()!;
        string name = $"node-{v}-win-x64.zip";
        return new ResolvedPackage(v.TrimStart('v'), new Uri($"https://nodejs.org/dist/{v}/{name}"), name, null,
            HashKind.Sha256Hex, await c.RequiredSha256Async($"https://nodejs.org/dist/{v}/SHASUMS256.txt", name));
    }

    private static async Task<ResolvedPackage> ResolveElectron(ResolveContext c)
    {
        var rel = await c.GitHubLatestAsync("electron/electron");
        var asset = ResolveContext.Asset(rel, n => n == $"electron-{rel.Tag}-win32-x64.zip", "Windows x64");
        var sums = rel.Assets.FirstOrDefault(a => a.Name == "SHASUMS256.txt");
        string? sha = asset.Sha256 ?? (sums is null ? null : await c.RequiredSha256Async(sums.Url, asset.Name));
        return new ResolvedPackage(rel.Tag.TrimStart('v'), new Uri(asset.Url), asset.Name, asset.Size > 0 ? asset.Size : null, sha is null ? HashKind.None : HashKind.Sha256Hex, sha);
    }

    private static async Task<ResolvedPackage> ResolveTypeScript(ResolveContext c)
    {
        // TypeScript 7+ ships a native compiler per platform; the Windows x64 build needs no Node.js.
        using var doc = await c.JsonAsync("https://registry.npmjs.org/@typescript%2ftypescript-win32-x64/latest");
        var dist = doc.RootElement.GetProperty("dist");
        string url = dist.GetProperty("tarball").GetString()!;
        string? integrity = dist.TryGetProperty("integrity", out var i) ? i.GetString() : null;
        bool sri = integrity?.StartsWith("sha512-", StringComparison.Ordinal) == true;
        return new ResolvedPackage(doc.RootElement.GetProperty("version").GetString()!, new Uri(url), Path.GetFileName(new Uri(url).LocalPath),
            null, sri ? HashKind.Sha512Base64 : HashKind.None, sri ? integrity![7..] : null);
    }

    private static async Task<ResolvedPackage> ResolvePython(ResolveContext c)
    {
        using var doc = await c.JsonAsync("https://api.nuget.org/v3-flatcontainer/python/index.json");
        string v = doc.RootElement.GetProperty("versions").EnumerateArray()
            .Select(e => e.GetString()!).Where(s => !s.Contains('-') && Version.TryParse(s, out _))
            .OrderByDescending(Version.Parse).First();
        // The catalog of nuget.org has the SHA-512 of every package.
        using var registration = await c.JsonAsync($"https://api.nuget.org/v3/registration5-gz-semver2/python/{v}.json");
        using var entry = await c.JsonAsync(registration.RootElement.GetProperty("catalogEntry").GetString()!);
        if (entry.RootElement.GetProperty("packageHashAlgorithm").GetString() != "SHA512") throw new ToolchainException("nuget.org gives no SHA-512 for the Python package.");
        return new ResolvedPackage(v, new Uri($"https://api.nuget.org/v3-flatcontainer/python/{v}/python.{v}.nupkg"), $"python.{v}.nupkg", null,
            HashKind.Sha512Base64, entry.RootElement.GetProperty("packageHash").GetString());
    }

    private static async Task<ResolvedPackage> ResolvePhp(ResolveContext c)
    {
        using var doc = await c.JsonAsync("https://windows.php.net/downloads/releases/releases.json");
        var branch = doc.RootElement.EnumerateObject()
            .Where(p => Version.TryParse(p.Name, out _))
            .OrderByDescending(p => Version.Parse(p.Name)).First().Value;
        var build = branch.EnumerateObject().First(p => p.Name.StartsWith("nts-", StringComparison.Ordinal) && p.Name.EndsWith("-x64", StringComparison.Ordinal)).Value;
        var zip = build.GetProperty("zip");
        string path = zip.GetProperty("path").GetString()!;
        return new ResolvedPackage(branch.GetProperty("version").GetString()!, new Uri("https://windows.php.net/downloads/releases/" + path), path, null,
            HashKind.Sha256Hex, zip.GetProperty("sha256").GetString());
    }

    private static async Task<ResolvedPackage> ResolveTemurin(ResolveContext c, string image)
    {
        using var info = await c.JsonAsync("https://api.adoptium.net/v3/info/available_releases");
        int lts = info.RootElement.GetProperty("most_recent_lts").GetInt32();
        using var doc = await c.JsonAsync($"https://api.adoptium.net/v3/assets/latest/{lts}/hotspot?architecture=x64&image_type={image}&os=windows&vendor=eclipse");
        var first = doc.RootElement[0];
        var pkg = first.GetProperty("binary").GetProperty("package");
        string url = pkg.GetProperty("link").GetString()!;
        // release_name is the vendor's label ("jdk-25.0.5.1+2"); semver carries build metadata nobody recognises.
        string version = first.TryGetProperty("release_name", out var rn) && rn.GetString() is { } name
            ? name.Replace("jdk-", "", StringComparison.Ordinal)
            : first.GetProperty("version").GetProperty("openjdk_version").GetString()!;
        return new ResolvedPackage(version, new Uri(url), pkg.GetProperty("name").GetString()!,
            pkg.GetProperty("size").GetInt64(), HashKind.Sha256Hex, pkg.GetProperty("checksum").GetString());
    }

    private static async Task<ResolvedPackage> ResolveDart(ResolveContext c)
    {
        using var doc = await c.JsonAsync("https://storage.googleapis.com/dart-archive/channels/stable/release/latest/VERSION");
        string v = doc.RootElement.GetProperty("version").GetString()!;
        string url = $"https://storage.googleapis.com/dart-archive/channels/stable/release/{v}/sdk/dartsdk-windows-x64-release.zip";
        return new ResolvedPackage(v, new Uri(url), "dartsdk-windows-x64-release.zip", null, HashKind.Sha256Hex, await c.RequiredSha256Async(url + ".sha256sum"));
    }

    private static async Task<ResolvedPackage> ResolveGitHubZip(ResolveContext c, string repo, Func<string, bool> match, string what, Func<string, string>? checksumAsset)
    {
        var rel = await c.GitHubLatestAsync(repo);
        var asset = ResolveContext.Asset(rel, match, what);
        string? sha = asset.Sha256;
        if (sha is null && checksumAsset is not null && rel.Assets.FirstOrDefault(a => a.Name == checksumAsset(asset.Name)) is { } sums)
            sha = await c.RequiredSha256Async(sums.Url, asset.Name);
        string version = rel.Tag.Split('-').Select(p => p.TrimStart('v')).FirstOrDefault(p => p.Length > 0 && char.IsDigit(p[0])) ?? rel.Tag;
        return new ResolvedPackage(version, new Uri(asset.Url), asset.Name, asset.Size > 0 ? asset.Size : null, sha is null ? HashKind.None : HashKind.Sha256Hex, sha);
    }
}
