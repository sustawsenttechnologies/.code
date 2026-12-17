using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Code18.Format;
using Code18.Toolchains;

namespace Code18.Compiler.Projects;

/// <summary>Builds one kind of project into the staging folder and fills in the container manifest.</summary>
public abstract class ProjectBuilder
{
    /// <summary>Short id ("dotnet", "cargo", ...).</summary>
    public abstract string Id { get; }

    /// <summary>How well this builder fits the folder (and the file the build was started from). 0 = not at all.</summary>
    public abstract int Detect(string root, string? file);

    public abstract Task BuildAsync(BuildContext ctx);

    protected static bool Has(string root, string pattern) =>
        Directory.Exists(root) && Directory.EnumerateFiles(root, pattern).Any();

    protected static bool Ext(string? file, params string[] extensions) =>
        file is not null && extensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase);

    protected static string Rel(BuildContext ctx, string path) => Path.GetRelativePath(ctx.Staging, path).Replace('\\', '/');

    /// <summary>First file that exists among candidates relative to root.</summary>
    protected static string? FirstExisting(string root, params string[] candidates) =>
        candidates.Select(c => Path.Combine(root, c)).FirstOrDefault(File.Exists);
}

// ======================================================================== .NET (C#, F#, Visual Basic)

public sealed class DotnetBuilder : ProjectBuilder
{
    public override string Id => "dotnet";

    public override int Detect(string root, string? file)
    {
        bool project = Has(root, "*.csproj") || Has(root, "*.fsproj") || Has(root, "*.vbproj");
        if (!project) return 0;
        return Ext(file, ".cs", ".fs", ".vb", ".csproj", ".fsproj", ".vbproj", ".xaml", ".resx") ? 150 : 100;
    }

    public override async Task BuildAsync(BuildContext ctx)
    {
        string project = Directory.EnumerateFiles(ctx.Root, "*.*proj")
            .Where(p => p.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase) || p.EndsWith(".fsproj", StringComparison.OrdinalIgnoreCase) ||
                        p.EndsWith(".vbproj", StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => p).First();
        var sdk = ctx.Require("dotnet");
        if (sdk is null) return;

        var props = ReadProperties(project);
        string assembly = props.GetValueOrDefault("AssemblyName") ?? Path.GetFileNameWithoutExtension(project);
        string outputType = props.GetValueOrDefault("OutputType") ?? "Exe";
        bool winForms = props.GetValueOrDefault("UseWindowsForms")?.Equals("true", StringComparison.OrdinalIgnoreCase) == true;
        bool wpf = props.GetValueOrDefault("UseWPF")?.Equals("true", StringComparison.OrdinalIgnoreCase) == true;
        if (outputType.Equals("Library", StringComparison.OrdinalIgnoreCase))
        {
            ctx.Error("This project is a class library (OutputType Library). Only applications can be packed into a container.", project);
            return;
        }

        string language = Path.GetExtension(project).ToLowerInvariant() switch { ".fsproj" => "F#", ".vbproj" => "Visual Basic", _ => "C#" };
        ctx.Manifest.Language = winForms ? $"{language} (Windows Forms)" : wpf ? $"{language} (WPF)" : language;
        ctx.Manifest.Name = assembly;

        int code = await ctx.RunAsync(sdk.Executable,
        [
            "publish", project, "-c", ctx.Options.Debug ? "Debug" : "Release", "-o", ctx.Staging, "--nologo",
            "--self-contained", "false", "-p:UseAppHost=true", "-p:RollForward=LatestMajor",
            "-p:GenerateDocumentationFile=false", "-p:SatelliteResourceLanguages=en",
            ctx.Options.Debug ? "-p:DebugType=embedded" : "-p:DebugType=none", "-clp:NoSummary",
        ], environment: ToolchainEnvironment.For("dotnet"));
        ctx.FailIfNoErrors(code, "dotnet publish");
        if (code != 0) return;

        string exe = Path.Combine(ctx.Staging, assembly + ".exe");
        if (!File.Exists(exe))
        {
            ctx.Error($"dotnet publish did not produce {assembly}.exe.");
            return;
        }
        ctx.Manifest.Runtime = ContainerRuntimes.Dotnet;
        ctx.Manifest.Entry = assembly + ".exe";
        ctx.Manifest.Subsystem = outputType.Equals("WinExe", StringComparison.OrdinalIgnoreCase) ? "gui" : "console";
        ctx.Manifest.Requires = ["dotnet-runtime|dotnet"];
    }

    private static Dictionary<string, string> ReadProperties(string project)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var doc = XDocument.Load(project);
            foreach (var group in doc.Root?.Elements().Where(e => e.Name.LocalName == "PropertyGroup") ?? [])
                foreach (var p in group.Elements())
                    map.TryAdd(p.Name.LocalName, p.Value.Trim());
        }
        catch (Exception ex) when (ex is System.Xml.XmlException or IOException) { }
        return map;
    }
}

// ======================================================================== Rust

public sealed partial class CargoBuilder : ProjectBuilder
{
    public override string Id => "cargo";

    public override int Detect(string root, string? file) =>
        File.Exists(Path.Combine(root, "Cargo.toml")) ? (Ext(file, ".rs", ".toml") ? 150 : 100) : Ext(file, ".rs") ? 60 : 0;

    public override async Task BuildAsync(BuildContext ctx)
    {
        var rust = ctx.Require("rust");
        if (rust is null) return;
        var env = ToolchainEnvironment.For("rust");
        string cargoToml = Path.Combine(ctx.Root, "Cargo.toml");
        string release = ctx.Options.Debug ? "debug" : "release";
        ctx.Manifest.Language = "Rust";

        if (!File.Exists(cargoToml))
        {
            // Single file: rustc directly.
            string rustc = Path.Combine(Path.GetDirectoryName(rust.Executable)!, "rustc.exe");
            string name = Path.GetFileNameWithoutExtension(ctx.File!);
            ctx.Manifest.Name = name;
            int rc = await ctx.RunAsync(rustc, [ctx.File!, "--error-format=short", "--edition=2024",
                ctx.Options.Debug ? "-g" : "-O", "-o", Path.Combine(ctx.Staging, name + ".exe")], environment: env);
            ctx.FailIfNoErrors(rc, "rustc");
            if (rc == 0) Finish(ctx, name + ".exe", File.ReadAllText(ctx.File!));
            return;
        }

        string toml = File.ReadAllText(cargoToml);
        string? bin = BinName().Match(toml) is { Success: true } b ? b.Groups[1].Value
                    : PackageName().Match(toml) is { Success: true } p ? p.Groups[1].Value : null;
        if (bin is null)
        {
            ctx.Error("Cargo.toml has no [package] name.", cargoToml);
            return;
        }
        ctx.Manifest.Name = bin;
        var args = new List<string> { "build", "--message-format=short" };
        if (!ctx.Options.Debug) args.Add("--release");
        int code = await ctx.RunAsync(rust.Executable, args, environment: env);
        ctx.FailIfNoErrors(code, "cargo build");
        if (code != 0) return;

        string outDir = Path.Combine(ctx.Root, "target", release);
        string exe = Path.Combine(outDir, bin + ".exe");
        if (!File.Exists(exe))
        {
            ctx.Error($"cargo did not produce {bin}.exe in target\\{release}.");
            return;
        }
        File.Copy(exe, Path.Combine(ctx.Staging, bin + ".exe"), true);
        foreach (string dll in Directory.EnumerateFiles(outDir, "*.dll"))
            File.Copy(dll, Path.Combine(ctx.Staging, Path.GetFileName(dll)), true);
        string mainRs = Path.Combine(ctx.Root, "src", "main.rs");
        Finish(ctx, bin + ".exe", File.Exists(mainRs) ? File.ReadAllText(mainRs) : "");
    }

    private static void Finish(BuildContext ctx, string exe, string mainSource)
    {
        ctx.Manifest.Runtime = ContainerRuntimes.Native;
        ctx.Manifest.Entry = exe;
        ctx.Manifest.Subsystem = mainSource.Contains("windows_subsystem = \"windows\"") ? "gui" : "console";
    }

    [GeneratedRegex(@"(?ms)^\[\[bin\]\][^\[]*?^name\s*=\s*""([^""]+)""")]
    private static partial Regex BinName();

    [GeneratedRegex(@"(?ms)^\[package\][^\[]*?^name\s*=\s*""([^""]+)""")]
    private static partial Regex PackageName();
}

// ======================================================================== Go

public sealed class GoBuilder : ProjectBuilder
{
    public override string Id => "go";

    public override int Detect(string root, string? file) =>
        File.Exists(Path.Combine(root, "go.mod")) ? (Ext(file, ".go", ".mod") ? 150 : 100) : Ext(file, ".go") ? 60 : 0;

    public override async Task BuildAsync(BuildContext ctx)
    {
        var go = ctx.Require("go");
        if (go is null) return;
        string goMod = Path.Combine(ctx.Root, "go.mod");
        string name = File.Exists(goMod)
            ? File.ReadLines(goMod).Select(l => l.Trim()).FirstOrDefault(l => l.StartsWith("module ", StringComparison.Ordinal))?[7..].Trim().Split('/').Last() ?? ctx.Name
            : Path.GetFileNameWithoutExtension(ctx.File!);
        ctx.Manifest.Name = name;
        ctx.Manifest.Language = "Go";
        string output = Path.Combine(ctx.Staging, name + ".exe");
        var args = new List<string> { "build", "-trimpath", "-o", output };
        if (!ctx.Options.Debug) args.Add("-ldflags=-s -w");
        args.Add(File.Exists(goMod) ? "." : ctx.File!);
        var env = new Dictionary<string, string>(ToolchainEnvironment.For("go")) { ["CGO_ENABLED"] = "0" };
        int code = await ctx.RunAsync(go.Executable, args, environment: env);
        ctx.FailIfNoErrors(code, "go build");
        if (code != 0) return;
        ctx.Manifest.Runtime = ContainerRuntimes.Native;
        ctx.Manifest.Entry = name + ".exe";
    }
}

// ======================================================================== Zig

public sealed class ZigBuilder : ProjectBuilder
{
    public override string Id => "zig";

    public override int Detect(string root, string? file) =>
        File.Exists(Path.Combine(root, "build.zig")) ? 110 : Ext(file, ".zig") ? 70
        : File.Exists(Path.Combine(root, "main.zig")) || File.Exists(Path.Combine(root, "src", "main.zig")) ? 55 : 0;

    public override async Task BuildAsync(BuildContext ctx)
    {
        var zig = ctx.Require("zig");
        if (zig is null) return;
        ctx.Manifest.Language = "Zig";
        string optimize = ctx.Options.Debug ? "Debug" : "ReleaseSmall";
        if (File.Exists(Path.Combine(ctx.Root, "build.zig")))
        {
            int code = await ctx.RunAsync(zig.Executable, ["build", "-Doptimize=" + optimize, "--prefix", ctx.Staging]);
            ctx.FailIfNoErrors(code, "zig build");
            if (code != 0) return;
            string? exe = Directory.EnumerateFiles(Path.Combine(ctx.Staging, "bin"), "*.exe").FirstOrDefault();
            if (exe is null)
            {
                ctx.Error("zig build did not install an executable (add b.installArtifact(exe) to build.zig).");
                return;
            }
            ctx.Manifest.Name = Path.GetFileNameWithoutExtension(exe);
            ctx.Manifest.Entry = Rel(ctx, exe);
        }
        else
        {
            string file = ctx.File ?? FirstExisting(ctx.Root, "main.zig", @"src\main.zig")!;
            string name = Path.GetFileNameWithoutExtension(file) == "main" ? ctx.Name : Path.GetFileNameWithoutExtension(file);
            ctx.Manifest.Name = name;
            int code = await ctx.RunAsync(zig.Executable, ["build-exe", file, "-O", optimize, "-femit-bin=" + Path.Combine(ctx.Staging, name + ".exe")]);
            ctx.FailIfNoErrors(code, "zig build-exe");
            if (code != 0) return;
            ctx.Manifest.Entry = name + ".exe";
            foreach (string pdb in Directory.EnumerateFiles(ctx.Staging, "*.pdb")) File.Delete(pdb);
        }
        ctx.Manifest.Runtime = ContainerRuntimes.Native;
    }
}

// ======================================================================== Swift

public sealed partial class SwiftBuilder : ProjectBuilder
{
    public override string Id => "swift";

    public override int Detect(string root, string? file) =>
        File.Exists(Path.Combine(root, "Package.swift")) ? (Ext(file, ".swift") ? 150 : 115)
        : Ext(file, ".swift") ? 85
        : ProjectFiles.Sources(root, ".swift").Any() ? 45 : 0;

    [GeneratedRegex(@"\.executable(?:Target)?\s*\(\s*name\s*:\s*""(?<name>[^""]+)""")]
    private static partial Regex ExecutableName();

    [GeneratedRegex(@"Package\s*\(\s*name\s*:\s*""(?<name>[^""]+)""")]
    private static partial Regex PackageName();

    [GeneratedRegex(@"^\s*@main\b", RegexOptions.Multiline)]
    private static partial Regex MainAttribute();

    public override async Task BuildAsync(BuildContext ctx)
    {
        var swift = ctx.Require("swift");
        if (swift is null) return;
        ctx.Manifest.Language = "Swift";
        // PATH with the compiler and the Swift runtime, and SDKROOT (the Windows platform of the toolchain).
        var env = new Dictionary<string, string>(ToolchainEnvironment.For("swift"), StringComparer.OrdinalIgnoreCase);
        string exe = File.Exists(Path.Combine(ctx.Root, "Package.swift"))
            ? await BuildPackageAsync(ctx, swift, env) ?? ""
            : await BuildFilesAsync(ctx, swift, env) ?? "";
        if (exe.Length == 0) return;

        // Swift programs load the Swift runtime (swiftCore.dll, Foundation.dll ...): they travel with the program, so it
        // also runs on a computer without Swift.
        if (SwiftLayout.RuntimeBin(swift.Home, swift.Executable) is { } runtime)
        {
            foreach (string dll in PeImports.Closure(exe, [runtime, ctx.Staging]))
            {
                string target = Path.Combine(ctx.Staging, Path.GetFileName(dll));
                if (!string.Equals(Path.GetDirectoryName(dll), ctx.Staging.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase) && !File.Exists(target))
                    File.Copy(dll, target);
            }
        }
        foreach (string pattern in new[] { "*.exp", "*.lib", "*.ilk" })
            foreach (string f in Directory.EnumerateFiles(ctx.Staging, pattern)) File.Delete(f);
        if (!ctx.Options.Debug)
            foreach (string f in Directory.EnumerateFiles(ctx.Staging, "*.pdb")) File.Delete(f);

        ctx.Manifest.Name = Path.GetFileNameWithoutExtension(exe);
        ctx.Manifest.Runtime = ContainerRuntimes.Native;
        ctx.Manifest.Entry = Path.GetFileName(exe);
        ctx.Manifest.Subsystem = "console";
    }

    /// <summary>Swift Package Manager: swift build, then the executable product and its libraries and resources.</summary>
    private static async Task<string?> BuildPackageAsync(BuildContext ctx, InstalledToolchain swift, Dictionary<string, string> env)
    {
        string config = ctx.Options.Debug ? "debug" : "release";
        // The linker step of Swift's build system fails in folders whose path has letters outside ASCII (a Windows user
        // name such as "Paweł"). The 8.3 short form of the path avoids them; without one, the older build system is used.
        string package = ctx.Root;
        var extra = new List<string>();
        if (!package.All(char.IsAscii))
        {
            if (ShortPath(package) is { } shortPath && shortPath.All(char.IsAscii)) package = shortPath;
            else extra.AddRange(["--build-system", "native"]);
        }
        var args = new List<string> { "build", "-c", config, "--package-path", package };
        args.AddRange(extra);
        int code = await ctx.RunAsync(swift.Executable, args, package, env);
        ctx.FailIfNoErrors(code, "swift build");
        if (code != 0) return null;

        // Where this build system put the products (.build\out\Products\Release-windows-x86_64 or .build\...\release).
        var lines = new List<string>();
        int shown = await ToolRunner.RunAsync(swift.Executable, [.. args, "--show-bin-path"], package, env, l => lines.Add(l), ctx.Cancellation);
        string? bin = shown == 0 ? lines.Select(l => l.Trim()).LastOrDefault(l => l.Length > 0 && Directory.Exists(l)) : null;
        if (bin is null)
        {
            ctx.Error("swift build finished, but its output folder (.build) was not found.");
            return null;
        }

        string manifest = File.ReadAllText(Path.Combine(ctx.Root, "Package.swift"));
        string? product = ExecutableName().Match(manifest) is { Success: true } m ? m.Groups["name"].Value
            : PackageName().Match(manifest) is { Success: true } p ? p.Groups["name"].Value : null;
        var programs = Directory.EnumerateFiles(bin, "*.exe")
            .Where(f => !Path.GetFileName(f).Contains("PackageTests", StringComparison.OrdinalIgnoreCase)
                        && !Path.GetFileName(f).Contains("-test-runner", StringComparison.OrdinalIgnoreCase)).ToList();
        string? built = programs.FirstOrDefault(f => product is not null && Path.GetFileNameWithoutExtension(f).Equals(product, StringComparison.OrdinalIgnoreCase))
                        ?? programs.OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
        if (built is null)
        {
            ctx.Error("The package has no executable product. Add .executableTarget(name: ...) to Package.swift.", Path.Combine(ctx.Root, "Package.swift"));
            return null;
        }
        string exe = Path.Combine(ctx.Staging, Path.GetFileName(built));
        File.Copy(built, exe, true);
        // Libraries built from the package and the resource bundles of its targets.
        foreach (string dll in Directory.EnumerateFiles(bin, "*.dll")) File.Copy(dll, Path.Combine(ctx.Staging, Path.GetFileName(dll)), true);
        foreach (string resources in Directory.EnumerateDirectories(bin, "*.resources")) CopyDirectory(resources, Path.Combine(ctx.Staging, Path.GetFileName(resources)));
        return exe;
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, EntryPoint = "GetShortPathNameW")]
    private static extern uint GetShortPathName(string longPath, System.Text.StringBuilder shortPath, uint size);

    /// <summary>The 8.3 form of an existing path, or null when the volume has no short names.</summary>
    private static string? ShortPath(string path)
    {
        var buffer = new System.Text.StringBuilder(1024);
        uint n = GetShortPathName(path, buffer, (uint)buffer.Capacity);
        return n == 0 || n > buffer.Capacity ? null : buffer.ToString();
    }

    /// <summary>Swift files without a package: swiftc compiles all of them into one program.</summary>
    private static async Task<string?> BuildFilesAsync(BuildContext ctx, InstalledToolchain swift, Dictionary<string, string> env)
    {
        var sources = ProjectFiles.Sources(ctx.Root, ".swift").ToList();
        if (ctx.File is { } file && Ext(file, ".swift") && !sources.Contains(file, StringComparer.OrdinalIgnoreCase)) sources.Add(file);
        if (sources.Count == 0)
        {
            ctx.Error("No Swift source files were found.");
            return null;
        }
        bool mainFile = sources.Any(s => Path.GetFileName(s).Equals("main.swift", StringComparison.OrdinalIgnoreCase));
        bool mainAttribute = sources.Any(s => MainAttribute().IsMatch(File.ReadAllText(s)));
        if (!mainFile && !mainAttribute && sources.Count > 1)
        {
            ctx.Error("Several Swift files and none of them starts the program. Add main.swift, or mark a type with @main.");
            return null;
        }
        string stem = Path.GetFileNameWithoutExtension(sources[0]);
        string name = sources.Count == 1 && !stem.Equals("main", StringComparison.OrdinalIgnoreCase) ? stem : ctx.Name;
        string exe = Path.Combine(ctx.Staging, name + ".exe");

        string swiftc = Path.Combine(Path.GetDirectoryName(swift.Executable)!, "swiftc.exe");
        var args = new List<string> { ctx.Options.Debug ? "-Onone" : "-O" };
        if (ctx.Options.Debug) args.Add("-g");
        // With @main and no main.swift, the files contain declarations only.
        if (!mainFile && mainAttribute) args.Add("-parse-as-library");
        args.AddRange(["-module-name", ModuleName(name), "-o", exe]);
        args.AddRange(sources);
        int code = await ctx.RunAsync(File.Exists(swiftc) ? swiftc : swift.Executable, args, ctx.Root, env);
        ctx.FailIfNoErrors(code, "swiftc");
        return code == 0 && File.Exists(exe) ? exe : null;
    }

    /// <summary>A valid Swift module name from the program name ("Hello World 2" -> "Hello_World_2").</summary>
    private static string ModuleName(string name)
    {
        var chars = name.Select(c => char.IsLetterOrDigit(c) && c < 128 ? c : '_').ToArray();
        string module = new(chars);
        return module.Length == 0 || char.IsDigit(module[0]) ? "App" + module : module;
    }

    private static void CopyDirectory(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (string f in Directory.EnumerateFiles(from)) File.Copy(f, Path.Combine(to, Path.GetFileName(f)), true);
        foreach (string d in Directory.EnumerateDirectories(from)) CopyDirectory(d, Path.Combine(to, Path.GetFileName(d)));
    }
}

// ======================================================================== Dart

public sealed class DartBuilder : ProjectBuilder
{
    public override string Id => "dart";

    public override int Detect(string root, string? file) =>
        File.Exists(Path.Combine(root, "pubspec.yaml")) ? 100 : Ext(file, ".dart") ? 60 : 0;

    public override async Task BuildAsync(BuildContext ctx)
    {
        var dart = ctx.Require("dart");
        if (dart is null) return;
        ctx.Manifest.Language = "Dart";
        var env = ToolchainEnvironment.For("dart");
        string pubspec = Path.Combine(ctx.Root, "pubspec.yaml");
        string name = ctx.Name;
        if (File.Exists(pubspec))
        {
            name = File.ReadLines(pubspec).FirstOrDefault(l => l.StartsWith("name:", StringComparison.Ordinal))?[5..].Trim() ?? name;
            int pub = await ctx.RunAsync(dart.Executable, ["pub", "get"], environment: env);
            ctx.FailIfNoErrors(pub, "dart pub get");
            if (pub != 0) return;
        }
        string? entry = ctx.File is not null && Ext(ctx.File, ".dart") && File.ReadAllText(ctx.File).Contains("main(")
            ? ctx.File
            : FirstExisting(ctx.Root, $@"bin\{name}.dart", @"bin\main.dart", "main.dart");
        if (entry is null)
        {
            ctx.Error("No entry point found. Expected bin\\main.dart or a file with a main() function.");
            return;
        }
        ctx.Manifest.Name = name;
        int code = await ctx.RunAsync(dart.Executable, ["compile", "exe", entry, "-o", Path.Combine(ctx.Staging, name + ".exe")], environment: env);
        ctx.FailIfNoErrors(code, "dart compile");
        if (code != 0) return;
        ctx.Manifest.Runtime = ContainerRuntimes.Native;
        ctx.Manifest.Entry = name + ".exe";
    }
}

// ======================================================================== C and C++

public sealed class NativeCppBuilder : ProjectBuilder
{
    public override string Id => "cpp";

    private static readonly string[] CppExt = [".cpp", ".cc", ".cxx", ".c++"];
    private static readonly string[] CExt = [".c"];
    private static readonly string[] GuiLibs = ["user32", "gdi32", "comctl32", "comdlg32", "shell32", "ole32", "advapi32", "uuid"];

    public override int Detect(string root, string? file)
    {
        if (Ext(file, ".c", ".cpp", ".cc", ".cxx", ".h", ".hpp")) return 90;
        return ProjectFiles.Sources(root, [.. CppExt, .. CExt]).Any() ? 40 : 0;
    }

    public override async Task BuildAsync(BuildContext ctx)
    {
        var sources = ProjectFiles.Sources(ctx.Root, [.. CppExt, .. CExt]).ToList();
        if (sources.Count == 0)
        {
            ctx.Error("No C or C++ source files were found.");
            return;
        }
        bool cpp = sources.Any(s => CppExt.Contains(Path.GetExtension(s), StringComparer.OrdinalIgnoreCase));
        string all = string.Concat(sources.Select(File.ReadAllText));
        bool gui = all.Contains("WinMain(") || all.Contains("wWinMain(");
        bool unicodeEntry = all.Contains("wWinMain(") || all.Contains("wmain(");
        string name = ctx.Name;
        ctx.Manifest.Name = name;
        ctx.Manifest.Language = cpp ? (gui ? "C++ (Win32)" : "C++") : (gui ? "C (Win32)" : "C");
        string exe = Path.Combine(ctx.Staging, name + ".exe");

        int code;
        if (ToolchainLocator.FindVcVars() is { } vcvars)
        {
            var env = await VcEnvironmentAsync(vcvars, ctx.Cancellation);
            string cl = ToolRunner.FindOnPath("cl.exe", env.GetValueOrDefault("PATH")) ?? "cl.exe";
            string objDir = Path.Combine(Path.GetTempPath(), "code18-obj-" + Guid.NewGuid().ToString("N")[..8]) + Path.DirectorySeparatorChar;
            Directory.CreateDirectory(objDir);
            var args = new List<string> { "/nologo", "/utf-8", "/W3", "/EHsc", cpp ? "/std:c++20" : "/std:c17",
                ctx.Options.Debug ? "/Od" : "/O2", ctx.Options.Debug ? "/Zi" : "/DNDEBUG", "/MT", "/Fe:" + exe, "/Fo:" + objDir, "/Fd:" + objDir };
            if (unicodeEntry) args.AddRange(["/DUNICODE", "/D_UNICODE"]);
            args.AddRange(sources);
            args.Add("/link");
            args.Add(gui ? "/SUBSYSTEM:WINDOWS" : "/SUBSYSTEM:CONSOLE");
            args.AddRange(GuiLibs.Select(l => l + ".lib"));
            code = await ctx.RunAsync(cl, args, environment: env);
            try { Directory.Delete(objDir, true); } catch (IOException) { }
            ctx.FailIfNoErrors(code, "cl");
        }
        else if (ToolchainLocator.Find("llvm-mingw") is { } llvm)
        {
            string compiler = Path.Combine(llvm.Home, "bin", cpp ? "clang++.exe" : "clang.exe");
            code = await ctx.RunAsync(compiler, GnuArgs(ctx, sources, exe, cpp, gui, unicodeEntry), environment: ToolchainEnvironment.For("llvm-mingw"));
            ctx.FailIfNoErrors(code, Path.GetFileNameWithoutExtension(compiler));
        }
        else if (ToolchainLocator.Find("zig") is { } zig)
        {
            var args = new List<string> { cpp ? "c++" : "cc", "-target", "x86_64-windows-gnu" };
            args.AddRange(GnuArgs(ctx, sources, exe, cpp, gui, unicodeEntry).Where(a => a != "-static"));
            code = await ctx.RunAsync(zig.Executable, args);
            ctx.FailIfNoErrors(code, "zig " + (cpp ? "c++" : "cc"));
        }
        else
        {
            ctx.Result.MissingToolchain = "msvc";
            ctx.Error("No C/C++ compiler is installed. Install MSVC Build Tools or LLVM / Clang (MinGW) from Tools > Languages and tools.");
            return;
        }
        if (code != 0) return;
        ctx.Manifest.Runtime = ContainerRuntimes.Native;
        ctx.Manifest.Entry = name + ".exe";
        ctx.Manifest.Subsystem = gui ? "gui" : "console";
    }

    private static List<string> GnuArgs(BuildContext ctx, List<string> sources, string exe, bool cpp, bool gui, bool unicode)
    {
        var args = new List<string> { cpp ? "-std=c++20" : "-std=c17", ctx.Options.Debug ? "-g" : "-O2", "-Wall", "-static", "-fdiagnostics-color=never" };
        if (gui) args.Add("-mwindows");
        if (unicode) args.AddRange(["-municode", "-DUNICODE", "-D_UNICODE"]);
        args.AddRange(sources);
        args.AddRange(["-o", exe]);
        args.AddRange(GuiLibs.Select(l => "-l" + l));
        return args;
    }

    private static Dictionary<string, string>? _vcEnv;

    /// <summary>Environment that vcvars64.bat sets up (captured once per process).</summary>
    private static async Task<Dictionary<string, string>> VcEnvironmentAsync(string vcvars, CancellationToken ct)
    {
        if (_vcEnv is not null) return _vcEnv;
        var env = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var lines = new List<string>();
        string script = Path.Combine(Path.GetTempPath(), $"code18-vcvars-{Environment.ProcessId}.cmd");
        await File.WriteAllTextAsync(script, $"@echo off\r\ncall \"{vcvars}\" >nul\r\nset\r\n", ct);
        try
        {
            await ToolRunner.RunAsync(Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe", ["/d", "/c", script],
                Path.GetTempPath(), null, l => lines.Add(l), ct);
        }
        finally { File.Delete(script); }
        foreach (string l in lines)
        {
            int eq = l.IndexOf('=');
            if (eq > 0) env[l[..eq]] = l[(eq + 1)..];
        }
        return _vcEnv = env;
    }
}

// ======================================================================== Node.js and Electron

public sealed class NodeBuilder : ProjectBuilder
{
    public override string Id => "node";

    public override int Detect(string root, string? file)
    {
        if (File.Exists(Path.Combine(root, "package.json")))
        {
            if (File.Exists(Path.Combine(root, "bunfig.toml")) || File.Exists(Path.Combine(root, "bun.lockb")) || File.Exists(Path.Combine(root, "bun.lock")))
                return 0;
            return IsElectron(root) ? 120 : Ext(file, ".js", ".mjs", ".cjs", ".json", ".ts") ? 110 : 90;
        }
        return Ext(file, ".js", ".mjs", ".cjs") ? 60 : 0;
    }

    internal static bool IsElectron(string root)
    {
        var pkg = ReadPackage(root);
        return pkg is not null && (HasDependency(pkg.Value, "dependencies", "electron") || HasDependency(pkg.Value, "devDependencies", "electron"));
    }

    internal static JsonElement? ReadPackage(string root)
    {
        string path = Path.Combine(root, "package.json");
        if (!File.Exists(path)) return null;
        try { return JsonDocument.Parse(File.ReadAllText(path), new JsonDocumentOptions { AllowTrailingCommas = true }).RootElement.Clone(); }
        catch (JsonException) { return null; }
    }

    internal static bool HasDependency(JsonElement pkg, string section, string name) =>
        pkg.TryGetProperty(section, out var deps) && deps.ValueKind == JsonValueKind.Object && deps.TryGetProperty(name, out _);

    internal static string? Text(JsonElement pkg, string property) =>
        pkg.TryGetProperty(property, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    public override async Task BuildAsync(BuildContext ctx)
    {
        bool electron = IsElectron(ctx.Root);
        var node = ctx.Require("node");
        if (node is null) return;
        if (electron && ctx.Require("electron") is null) return;
        var env = new Dictionary<string, string>(ToolchainEnvironment.For("node"))
        {
            // Electron itself comes from the .code 18 toolchain; npm must not download another copy.
            ["ELECTRON_SKIP_BINARY_DOWNLOAD"] = "1",
        };
        string npm = Path.Combine(Path.GetDirectoryName(node.Executable)!, "npm.cmd");
        var pkg = ReadPackage(ctx.Root);
        ctx.Manifest.Language = electron ? "JavaScript (Electron)" : "JavaScript";

        if (pkg is { } p)
        {
            ctx.Manifest.Name = Text(p, "productName") ?? Text(p, "name") ?? ctx.Name;
            bool hasBuild = p.TryGetProperty("scripts", out var scripts) && scripts.ValueKind == JsonValueKind.Object && scripts.TryGetProperty("build", out _);
            if (hasBuild)
            {
                if (!Directory.Exists(Path.Combine(ctx.Root, "node_modules")))
                {
                    int install = await ctx.RunAsync(npm, ["install", "--no-audit"], environment: env);
                    ctx.FailIfNoErrors(install, "npm install");
                    if (install != 0) return;
                }
                int build = await ctx.RunAsync(npm, ["run", "build"], environment: env);
                ctx.FailIfNoErrors(build, "npm run build");
                if (build != 0) return;
            }
        }

        await CheckSyntaxAsync(ctx, node.Executable);
        if (!ctx.Result.Success) return;

        ctx.CopySources(allow: new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "dist", "build", "out" });
        if (pkg is { } pk && pk.TryGetProperty("dependencies", out var deps) && deps.ValueKind == JsonValueKind.Object && deps.EnumerateObject().Any())
        {
            int prod = await ctx.RunAsync(npm, ["install", "--omit=dev", "--no-audit", "--no-package-lock"], ctx.Staging, env);
            ctx.FailIfNoErrors(prod, "npm install");
            if (prod != 0) return;
        }

        if (electron)
        {
            ctx.Manifest.Runtime = ContainerRuntimes.Electron;
            ctx.Manifest.Entry = "package.json";
            ctx.Manifest.Subsystem = "gui";
            ctx.Manifest.Requires = ["electron"];
        }
        else
        {
            string main = pkg is { } pm ? Text(pm, "main") ?? "index.js" : Path.GetRelativePath(ctx.Root, ctx.File!);
            if (!File.Exists(Path.Combine(ctx.Staging, main)) && ctx.File is not null) main = Path.GetRelativePath(ctx.Root, ctx.File);
            ctx.Manifest.Runtime = ContainerRuntimes.Node;
            ctx.Manifest.Entry = main.Replace('\\', '/');
            ctx.Manifest.Requires = ["node"];
        }
    }

    /// <summary>node --check on every project script; reports the first syntax error of each file.</summary>
    private static async Task CheckSyntaxAsync(BuildContext ctx, string node)
    {
        foreach (string file in ProjectFiles.Sources(ctx.Root, ".js", ".cjs", ".mjs").Take(300))
        {
            var lines = new List<string>();
            int code = await ToolRunner.RunAsync(node, ["--check", file], ctx.Root, null, lines.Add, ctx.Cancellation);
            if (code == 0) continue;
            // Output: "<file>:<line>", source excerpt, caret, blank, "SyntaxError: message".
            int line = 0;
            var first = lines.FirstOrDefault(l => l.StartsWith(file, StringComparison.OrdinalIgnoreCase));
            if (first is not null) int.TryParse(first[(first.LastIndexOf(':') + 1)..], out line);
            string message = lines.FirstOrDefault(l => l.Contains("Error:", StringComparison.Ordinal)) ?? "Syntax error";
            foreach (string l in lines) ctx.Log(l);
            ctx.Error(message.Trim(), file, line);
        }
    }
}

// ======================================================================== TypeScript (native tsc, runs on Node.js)

public sealed class TypeScriptBuilder : ProjectBuilder
{
    public override string Id => "typescript";

    public override int Detect(string root, string? file)
    {
        if (File.Exists(Path.Combine(root, "deno.json")) || File.Exists(Path.Combine(root, "deno.jsonc"))) return 0;
        if (File.Exists(Path.Combine(root, "package.json"))) return 0;   // Node builder runs the project's own build script
        if (File.Exists(Path.Combine(root, "tsconfig.json"))) return 100;
        return Ext(file, ".ts", ".mts", ".cts") ? 65 : 0;
    }

    public override async Task BuildAsync(BuildContext ctx)
    {
        var tsc = ctx.Require("typescript");
        if (tsc is null) return;
        if (ctx.Require("node") is null) return;
        ctx.Manifest.Language = "TypeScript";
        string tsconfig = Path.Combine(ctx.Root, "tsconfig.json");
        int code;
        string? entryTs;
        if (File.Exists(tsconfig))
        {
            code = await ctx.RunAsync(tsc.Executable, ["-p", tsconfig, "--outDir", ctx.Staging, "--pretty", "false"]);
            entryTs = ctx.File is not null && Ext(ctx.File, ".ts", ".mts") ? ctx.File : FirstExisting(ctx.Root, @"src\main.ts", @"src\index.ts", "main.ts", "index.ts");
        }
        else
        {
            entryTs = ctx.File!;
            code = await ctx.RunAsync(tsc.Executable, [entryTs, "--outDir", ctx.Staging, "--target", "es2022", "--module", "nodenext",
                "--moduleResolution", "nodenext", "--strict", "--skipLibCheck", "--pretty", "false"]);
        }
        ctx.FailIfNoErrors(code, "tsc");
        if (code != 0) return;
        string stem = Path.GetFileNameWithoutExtension(entryTs ?? "main");
        string? js = Directory.EnumerateFiles(ctx.Staging, stem + ".*js", SearchOption.AllDirectories).OrderBy(f => f.Length).FirstOrDefault();
        if (js is null)
        {
            ctx.Error($"tsc did not produce {stem}.js.");
            return;
        }
        ctx.Manifest.Name = stem == "main" || stem == "index" ? ctx.Name : stem;
        ctx.Manifest.Runtime = ContainerRuntimes.Node;
        ctx.Manifest.Entry = Rel(ctx, js);
        ctx.Manifest.Requires = ["node"];
    }
}

// ======================================================================== Deno and Bun

public sealed partial class DenoBuilder : ProjectBuilder
{
    public override string Id => "deno";

    public override int Detect(string root, string? file) =>
        File.Exists(Path.Combine(root, "deno.json")) || File.Exists(Path.Combine(root, "deno.jsonc")) ? 130 : 0;

    public override async Task BuildAsync(BuildContext ctx)
    {
        var deno = ctx.Require("deno");
        if (deno is null) return;
        ctx.Manifest.Language = "TypeScript (Deno)";
        string? entry = ctx.File is not null && Ext(ctx.File, ".ts", ".tsx", ".js") ? ctx.File : FirstExisting(ctx.Root, "main.ts", "mod.ts", @"src\main.ts", "main.js");
        if (entry is null)
        {
            ctx.Error("No entry point found. Expected main.ts.");
            return;
        }
        string? message = null;
        int code = await ctx.RunAsync(deno.Executable, ["check", entry], parser: line =>
        {
            // "TS2322 [ERROR]: Type 'string' is not assignable ..." followed by "    at file:///C:/p/main.ts:3:7"
            if (line.Contains("[ERROR]:", StringComparison.Ordinal)) message = line;
            var m = DenoLocation().Match(line);
            if (!m.Success || message is null) return null;
            var d = new CompileDiagnostic(DiagnosticSeverity.Error, message[(message.IndexOf("[ERROR]:", StringComparison.Ordinal) + 8)..].Trim(),
                new Uri(m.Groups[1].Value).LocalPath, int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value), message.Split(' ')[0]);
            message = null;
            return d;
        });
        ctx.FailIfNoErrors(code, "deno check");
        if (code != 0) return;
        ctx.CopySources();
        ctx.Manifest.Name = ctx.Name;
        ctx.Manifest.Runtime = ContainerRuntimes.Deno;
        ctx.Manifest.Entry = Path.GetRelativePath(ctx.Root, entry).Replace('\\', '/');
        ctx.Manifest.Requires = ["deno"];
    }

    [GeneratedRegex(@"at (file:///.+?):(\d+):(\d+)\s*$")]
    private static partial Regex DenoLocation();
}

public sealed class BunBuilder : ProjectBuilder
{
    public override string Id => "bun";

    public override int Detect(string root, string? file) =>
        File.Exists(Path.Combine(root, "bunfig.toml")) || File.Exists(Path.Combine(root, "bun.lockb")) || File.Exists(Path.Combine(root, "bun.lock")) ? 125 : 0;

    public override async Task BuildAsync(BuildContext ctx)
    {
        var bun = ctx.Require("bun");
        if (bun is null) return;
        ctx.Manifest.Language = "TypeScript (Bun)";
        var pkg = NodeBuilder.ReadPackage(ctx.Root);
        string? entry = ctx.File is not null && Ext(ctx.File, ".ts", ".tsx", ".js") ? ctx.File
            : pkg is { } p && (NodeBuilder.Text(p, "module") ?? NodeBuilder.Text(p, "main")) is { } m ? Path.Combine(ctx.Root, m)
            : FirstExisting(ctx.Root, "index.ts", "main.ts", @"src\index.ts");
        if (entry is null)
        {
            ctx.Error("No entry point found. Expected index.ts or a \"module\" field in package.json.");
            return;
        }
        // Bundle-check: bun build reports syntax and resolution errors without writing anything we keep.
        string check = Path.Combine(Path.GetTempPath(), "code18-bun-" + Guid.NewGuid().ToString("N")[..8]);
        int code = await ctx.RunAsync(bun.Executable, ["build", entry, "--target=bun", "--outdir", check]);
        try { Directory.Delete(check, true); } catch (IOException) { }
        ctx.FailIfNoErrors(code, "bun build");
        if (code != 0) return;
        ctx.CopySources();
        if (pkg is { } pk && pk.TryGetProperty("dependencies", out var deps) && deps.ValueKind == JsonValueKind.Object && deps.EnumerateObject().Any())
        {
            int install = await ctx.RunAsync(bun.Executable, ["install", "--production"], ctx.Staging);
            ctx.FailIfNoErrors(install, "bun install");
            if (install != 0) return;
        }
        ctx.Manifest.Name = pkg is { } pn ? NodeBuilder.Text(pn, "name") ?? ctx.Name : ctx.Name;
        ctx.Manifest.Runtime = ContainerRuntimes.Bun;
        ctx.Manifest.Entry = Path.GetRelativePath(ctx.Root, entry).Replace('\\', '/');
        ctx.Manifest.Requires = ["bun"];
    }
}

// ======================================================================== Java and Kotlin

public sealed partial class JavaBuilder : ProjectBuilder
{
    public override string Id => "java";

    public override int Detect(string root, string? file) =>
        Ext(file, ".java") ? 95 : ProjectFiles.Sources(root, ".java").Any() ? 80 : 0;

    public override async Task BuildAsync(BuildContext ctx)
    {
        var jdk = ctx.Require("java");
        if (jdk is null) return;
        var sources = ProjectFiles.Sources(ctx.Root, ".java").ToList();
        string? mainFile = sources.FirstOrDefault(f => f == ctx.File && MainMethod().IsMatch(File.ReadAllText(f)))
                           ?? sources.FirstOrDefault(f => MainMethod().IsMatch(File.ReadAllText(f)));
        if (mainFile is null)
        {
            ctx.Error("No class with a main method was found.");
            return;
        }
        string text = File.ReadAllText(mainFile);
        string? package = PackageDecl().Match(text) is { Success: true } pm ? pm.Groups[1].Value : null;
        string mainClass = (package is null ? "" : package + ".") + Path.GetFileNameWithoutExtension(mainFile);
        bool gui = sources.Any(f => File.ReadAllText(f) is var s && (s.Contains("javax.swing") || s.Contains("java.awt")));
        ctx.Manifest.Name = ctx.Name;
        ctx.Manifest.Language = gui ? "Java (Swing)" : "Java";

        string bin = Path.GetDirectoryName(jdk.Executable)!;
        string classes = Path.Combine(Path.GetTempPath(), "code18-classes-" + Guid.NewGuid().ToString("N")[..8]);
        string argFile = classes + ".txt";
        Directory.CreateDirectory(classes);
        try
        {
            await File.WriteAllLinesAsync(argFile, sources.Select(s => "\"" + s.Replace("\\", "/") + "\""));
            var env = ToolchainEnvironment.For("java");
            int code = await ctx.RunAsync(Path.Combine(bin, "javac.exe"),
                ["-d", classes, "-encoding", "UTF-8", "-J-Dstdout.encoding=UTF-8", "-J-Dstderr.encoding=UTF-8", ctx.Options.Debug ? "-g" : "-g:none", "@" + argFile],
                environment: env);
            ctx.FailIfNoErrors(code, "javac");
            if (code != 0) return;
            var jarArgs = new List<string> { "--create", "--file", Path.Combine(ctx.Staging, ctx.Name + ".jar"), "--main-class", mainClass, "-C", classes, "." };
            string resources = Path.Combine(ctx.Root, "src", "main", "resources");
            if (Directory.Exists(resources)) jarArgs.AddRange(["-C", resources, "."]);
            code = await ctx.RunAsync(Path.Combine(bin, "jar.exe"), jarArgs, environment: env);
            ctx.FailIfNoErrors(code, "jar");
            if (code != 0) return;
        }
        finally
        {
            try { Directory.Delete(classes, true); File.Delete(argFile); } catch (IOException) { }
        }
        ctx.Manifest.Runtime = ContainerRuntimes.Java;
        ctx.Manifest.Entry = ctx.Name + ".jar";
        ctx.Manifest.Subsystem = gui ? "gui" : "console";
        ctx.Manifest.Requires = ["java-runtime|java"];
    }

    [GeneratedRegex(@"\bvoid\s+main\s*\(")]
    private static partial Regex MainMethod();

    [GeneratedRegex(@"^\s*package\s+([\w.]+)\s*;", RegexOptions.Multiline)]
    private static partial Regex PackageDecl();
}

public sealed class KotlinBuilder : ProjectBuilder
{
    public override string Id => "kotlin";

    public override int Detect(string root, string? file) =>
        Ext(file, ".kt") ? 95 : ProjectFiles.Sources(root, ".kt").Any() ? 85 : 0;

    public override async Task BuildAsync(BuildContext ctx)
    {
        var kotlin = ctx.Require("kotlin");
        if (kotlin is null) return;
        if (ctx.Require("java") is null) return;
        var sources = ProjectFiles.Sources(ctx.Root, ".kt").ToList();
        ctx.Manifest.Name = ctx.Name;
        ctx.Manifest.Language = "Kotlin";
        int code = await ctx.RunAsync(kotlin.Executable, [.. sources, "-include-runtime", "-d", Path.Combine(ctx.Staging, ctx.Name + ".jar")],
            environment: ToolchainEnvironment.For("kotlin"));
        ctx.FailIfNoErrors(code, "kotlinc");
        if (code != 0) return;
        ctx.Manifest.Runtime = ContainerRuntimes.Java;
        ctx.Manifest.Entry = ctx.Name + ".jar";
        ctx.Manifest.Requires = ["java-runtime|java"];
    }
}

// ======================================================================== PHP and Ruby (interpreted, syntax-checked)

public sealed class ScriptBuilder(string id, string toolchain, string runtime, string language, string[] extensions, string[] entries, string[] lintArgs)
    : ProjectBuilder
{
    public static ScriptBuilder Php() => new("php", "php", ContainerRuntimes.Php, "PHP", [".php"], ["index.php", "main.php"], ["-l"]);
    public static ScriptBuilder Ruby() => new("ruby", "ruby", ContainerRuntimes.Ruby, "Ruby", [".rb"], ["main.rb", "app.rb"], ["-wc"]);

    public override string Id => id;

    public override int Detect(string root, string? file) =>
        Ext(file, extensions) ? 70 : ProjectFiles.Sources(root, extensions).Any() ? 30 : 0;

    public override async Task BuildAsync(BuildContext ctx)
    {
        var tool = ctx.Require(toolchain);
        if (tool is null) return;
        ctx.Manifest.Language = language;
        foreach (string file in ProjectFiles.Sources(ctx.Root, extensions).Take(500))
        {
            int code = await ctx.RunAsync(tool.Executable, [.. lintArgs, file], environment: ToolchainEnvironment.For(toolchain));
            ctx.FailIfNoErrors(code, $"{language} syntax check of {Path.GetFileName(file)}");
        }
        if (!ctx.Result.Success) return;
        string? entry = ctx.File is not null && Ext(ctx.File, extensions) ? ctx.File : FirstExisting(ctx.Root, entries);
        if (entry is null)
        {
            ctx.Error($"No entry point found. Expected {string.Join(" or ", entries)}.");
            return;
        }
        ctx.CopySources();
        ctx.Manifest.Name = ctx.Name;
        ctx.Manifest.Runtime = runtime;
        ctx.Manifest.Entry = Path.GetRelativePath(ctx.Root, entry).Replace('\\', '/');
        ctx.Manifest.Requires = [toolchain];
    }
}
