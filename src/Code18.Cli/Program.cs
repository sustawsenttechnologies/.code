using Code18.Compiler;
using Code18.Format;
using Code18.Runtime.Core;
using Code18.Toolchains;

// dotcode: .code 18 command-line tool

// "dotcode" and ".code" run the newest version installed on this computer; "dotcode18" and ".code18" run this one.
if (VersionSelector.Forward(args) is { } forwarded) return forwarded;

if (args.Length == 0 || args[0] is "-h" or "--help" or "help")
{
    Console.WriteLine("""
        dotcode - .code 18 compiler

          dotcode, .code          the newest .code version installed on this computer
          dotcode18, .code18      exactly .code 18 (when a newer version is installed too)

          dotcode build <project folder | source file> [-o <out>] [--code] [--debug] [--no-source] [-v]
                     Python only: [--no-shake] [--keep-docs] [--include <module>]
          dotcode run   <program.code18> [args...]
          dotcode info  <program.code18> [--dump <section>] [--verify]

          dotcode toolchains list                 installed and available toolchains
          dotcode toolchains resolve [id|all]     latest version and download URL, no download
          dotcode toolchains install <id> [...]   download, verify and install
          dotcode toolchains remove <id>          remove a toolchain installed by .code 18

          dotcode env [--cmd | --vcvars | --banner]
                     variables for building with every installed toolchain (used by dotcodevars.cmd / dotcodevars.ps1)
          dotcode buildtools uninstall [--quiet]  remove .code 18 Build Tools from this computer
          dotcode --version
        """);
    return 0;
}

if (args[0] is "--version" or "-V" or "version")
{
    Console.WriteLine($"dotcode {BuildTools.ProductVersion}");
    return 0;
}

try
{
    return args[0] switch
    {
        "build" => Build(args[1..]),
        "run" => Run(args[1..]),
        "info" => Info(args[1..]),
        "toolchains" or "tc" => Toolchains(args[1..]),
        "env" => Env(args[1..]),
        "buildtools" when args.Length > 1 && args[1] == "uninstall" => BuildTools.Uninstall(args[2..], Console.Out),
        "buildtools" => Fail("buildtools: the only command is 'uninstall'."),
        "minify-dir" => MinifyDir(args[1..]),
        _ => Fail($"Unknown command '{args[0]}'."),
    };
}
catch (Exception ex) when (ex is ContainerFormatException or PythonNotFoundException or IOException or ToolchainException)
{
    return Fail(ex.Message);
}

static int Toolchains(string[] a)
{
    string verb = a.Length > 0 ? a[0] : "list";
    switch (verb)
    {
        case "list":
        {
            Console.WriteLine($"Toolchains folder: {ToolchainPaths.Root}");
            Console.WriteLine($"{"id",-15} {"name",-34} {"download",9} {"disk",9}  installed");
            foreach (var d in ToolchainCatalog.All)
            {
                var t = ToolchainLocator.Find(d.Id);
                string state = t is null ? "-" : $"{t.Version} ({(t.Managed ? "managed" : "system")}) {t.Executable}";
                Console.WriteLine($"{d.Id,-15} {d.Name,-34} {FormatSize(d.DownloadBytes),9} {FormatSize(d.DiskBytes),9}  {state}");
            }
            return 0;
        }
        case "resolve":
        {
            var ids = a.Length < 2 || a[1] == "all" ? ToolchainCatalog.All.Select(d => d.Id).ToList() : a[1..].ToList();
            using var http = ResolveContext.CreateClient();
            var ctx = new ResolveContext(http, CancellationToken.None);
            int failed = 0;
            var tasks = ids.Select(id => (id, task: ToolchainCatalog.Get(id) is { } def
                ? def.Resolve(ctx)
                : Task.FromException<ResolvedPackage>(new ToolchainException($"unknown toolchain '{id}'")))).ToList();
            foreach (var (id, task) in tasks)
            {
                try
                {
                    var p = task.GetAwaiter().GetResult();
                    string size = p.Size is > 0 ? FormatSize(p.Size.Value) : "?";
                    string h = p.Hash ?? "";
                    string hash = p.HashKind == HashKind.None ? "no checksum" : $"{p.HashKind} {h[..Math.Min(16, h.Length)]}...";
                    Console.WriteLine($"{id,-15} {p.Version,-14} {size,9}  {hash,-30} {p.Url}");
                }
                catch (Exception ex)
                {
                    failed++;
                    Console.WriteLine($"{id,-15} FAILED: {ex.GetBaseException().Message}");
                }
            }
            return failed == 0 ? 0 : 1;
        }
        case "install":
        {
            if (a.Length < 2) return Fail("toolchains install: name at least one toolchain.");
            var installed = ToolchainState.Load().Select(e => e.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var defs = ToolchainCatalog.WithDependencies(a[1..], id => installed.Contains(id) || ToolchainLocator.Find(id) is not null);
            using var http = ResolveContext.CreateClient();
            var installer = new ToolchainInstaller(http);
            string last = "";
            installer.Progress += p =>
            {
                string line = p.Phase switch
                {
                    ToolchainPhase.Downloading when p.TotalBytes > 0 => $"{p.Id}: downloading {p.Fraction:P0} of {FormatSize(p.TotalBytes)}",
                    _ => $"{p.Id}: {p.Phase.ToString().ToLowerInvariant()}{(string.IsNullOrEmpty(p.Message) ? "" : " - " + p.Message)}",
                };
                if (line != last) { Console.WriteLine(line); last = line; }
            };
            var results = installer.InstallAsync(defs, CancellationToken.None).GetAwaiter().GetResult();
            foreach (var r in results)
                Console.WriteLine(r.Installed is { } t ? $"{r.Definition.Id}: installed {t.Version} in {t.Home}" : $"{r.Definition.Id}: FAILED - {r.Error}");
            return results.All(r => r.Installed is not null) ? 0 : 1;
        }
        case "remove":
            if (a.Length < 2) return Fail("toolchains remove: name a toolchain.");
            ToolchainInstaller.Uninstall(a[1]);
            Console.WriteLine($"{a[1]}: removed");
            return 0;
        default:
            return Fail($"toolchains: unknown command '{verb}'.");
    }
}

static string FormatSize(long bytes) => bytes switch
{
    <= 0 => "-",
    < 1024 * 1024 => $"{bytes / 1024.0:0} KB",
    < 1024L * 1024 * 1024 => $"{bytes / 1024.0 / 1024:0} MB",
    _ => $"{bytes / 1024.0 / 1024 / 1024:0.0} GB",
};

// Environment of the .code 18 Build Tools command line: every installed toolchain on PATH (with its own variables),
// dotcode itself first. --cmd prints NAME=VALUE lines, --vcvars the vcvars64.bat of MSVC (when the C++ tools are
// installed), --banner the header of the command line.
static int Env(string[] a)
{
    string mode = a.Length > 0 ? a[0] : "--cmd";
    switch (mode)
    {
        case "--vcvars":
            if (ToolchainLocator.FindVcVars() is { } vcvars) Console.WriteLine(vcvars);
            return 0;
        case "--banner":
        {
            string line = new('*', 76);
            Console.WriteLine(line);
            Console.WriteLine($"** {BuildTools.DisplayName} {BuildTools.ProductVersion}");
            Console.WriteLine($"** Copyright (c) {DateTime.Now.Year} .code 18 Authors");
            Console.WriteLine(line);
            var found = ToolchainLocator.FindAll().Where(t => t.Id != BuildTools.Id).ToList();
            if (found.Count == 0)
            {
                Console.WriteLine("No languages are installed yet. Add them in .code 18 Setup > Languages and tools.");
            }
            else
            {
                Console.WriteLine("Languages and tools on this command line:");
                foreach (var t in found)
                    Console.WriteLine($"  {ToolchainCatalog.Get(t.Id)?.Name ?? t.Id,-30} {t.Version}");
            }
            Console.WriteLine();
            Console.WriteLine("Build a project:  dotcode build <folder>      Run it:  dotcode run <program.code18>      Help:  dotcode help");
            return 0;
        }
        case "--cmd":
        {
            var ids = ToolchainLocator.FindAll().Select(t => t.Id).Where(id => id is not ("msvc" or BuildTools.Id)).ToArray();
            var env = ToolchainEnvironment.For(ids);
            string bin = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);
            string path = env.TryGetValue("PATH", out var p) ? p : Environment.GetEnvironmentVariable("PATH") ?? "";
            env["PATH"] = bin + Path.PathSeparator + path;
            foreach (var (name, value) in env.OrderBy(e => e.Key, StringComparer.OrdinalIgnoreCase))
                Console.WriteLine($"{name}={value}");
            return 0;
        }
        default:
            return Fail($"env: unknown option '{mode}'.");
    }
}

static int Fail(string message)
{
    Console.Error.WriteLine("dotcode: " + message);
    return 1;
}

static int Build(string[] a)
{
    if (a.Length == 0) return Fail("build: missing entry file.");
    string entry = a[0];
    var options = new CompileOptions();
    string? output = null;
    for (int i = 1; i < a.Length; i++)
    {
        switch (a[i])
        {
            case "-o": output = a[++i]; break;
            case "--code": options.Profile = ContainerProfile.Code; break;
            case "--debug": options.KeepLineNumbers = true; break;
            case "--no-shake": options.TreeShake = false; break;
            case "--keep-docs": options.StripDocstrings = false; break;
            case "--include": options.ForceInclude.Add(a[++i]); break;
            case "--no-source": options.IncludeSource = false; break;
            case "-v" or "--verbose": break;
            default: return Fail($"build: unknown option '{a[i]}'.");
        }
    }
    var build = new Code18.Compiler.Projects.BuildOptions
    {
        Profile = options.Profile,
        Debug = options.KeepLineNumbers,
        IncludeSource = options.IncludeSource,
        OutputPath = output,
        Python = options,
    };
    bool verbose = a.Contains("-v") || a.Contains("--verbose");
    var result = Code18.Compiler.Projects.ProjectCompiler.BuildAsync(entry, build, verbose ? Console.WriteLine : null)
        .GetAwaiter().GetResult();
    foreach (var d in result.Diagnostics)
        (d.Severity == DiagnosticSeverity.Error ? Console.Error : Console.Out).WriteLine(d);
    if (!result.Success) return 1;
    Console.WriteLine($"{Path.GetFileName(result.OutputPath)}: {result.Summary}");
    return 0;
}

static int Run(string[] a)
{
    if (a.Length == 0) return Fail("run: missing container file.");
    using var session = new RunSession();
    var done = new ManualResetEventSlim();
    int exitCode = 0;
    session.Output += (text, isError) => (isError ? Console.Error : Console.Out).Write(text);
    session.Exited += (code, _) => { exitCode = code; done.Set(); };
    session.Start(a[0], a[1..], Environment.CurrentDirectory);
    _ = Task.Run(() =>
    {
        string? line;
        while ((line = Console.In.ReadLine()) is not null) session.WriteInput(line);
        session.CloseInput();
    });
    done.Wait();
    return exitCode;
}

// Developer self-test: minify every .py under <src> into <dst> (mirrored tree) so the output can be
// compared AST-for-AST with the original by tools/verify_minifier.py.
static int MinifyDir(string[] a)
{
    if (a.Length < 2) return Fail("minify-dir <src> <dst> [--strip-docs]");
    bool strip = a.Contains("--strip-docs");
    int ok = 0, failed = 0;
    long inBytes = 0, outBytes = 0;
    var sw = System.Diagnostics.Stopwatch.StartNew();
    foreach (string file in Directory.EnumerateFiles(a[0], "*.py", SearchOption.AllDirectories))
    {
        string rel = Path.GetRelativePath(a[0], file);
        string dst = Path.Combine(a[1], rel);
        try
        {
            string src = Code18.Compiler.Python.PySource.ReadFile(file);
            string min = Code18Compiler.MinifySource(src, strip);
            Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
            File.WriteAllText(dst, min);
            inBytes += src.Length;
            outBytes += min.Length;
            ok++;
        }
        catch (Code18.Compiler.Python.PySyntaxException ex)
        {
            Console.WriteLine($"{rel}({ex.Line}): tokenizer: {ex.Message}");
            failed++;
        }
    }
    Console.WriteLine($"minified {ok} file(s), {failed} tokenizer failure(s), {inBytes:N0} -> {outBytes:N0} chars in {sw.ElapsedMilliseconds} ms");
    return failed == 0 ? 0 : 1;
}

static int Info(string[] a)
{
    if (a.Length == 0) return Fail("info: missing container file.");
    using var r = ContainerReader.Open(a[0]);
    var h = r.Header;
    Console.WriteLine($"{Path.GetFileName(r.Path)}  v{h.Version}  profile={h.Profile}  flags={h.Flags}  {r.FileLength:N0} B  entry='{r.EntrySection.Name}'");
    Console.WriteLine($"{"#",4}  {"kind",-9} {"codec",-5} {"offset",9} {"stored",8} {"raw",8}  name");
    foreach (var s in r.Sections)
        Console.WriteLine($"{s.Index,4}  {s.Kind,-9} {s.Codec,-5} {s.DataOffset,9} {s.StoredSize,8} {s.RawSize,8}  {s.Name}");
    for (int i = 1; i < a.Length; i++)
    {
        if (a[i] == "--verify")
        {
            var problems = r.VerifyAll();
            Console.WriteLine(problems.Count == 0 ? "verify: OK" : string.Join(Environment.NewLine, problems));
            if (problems.Count > 0) return 1;
        }
        else if (a[i] == "--dump" && i + 1 < a.Length)
        {
            int idx = r.Find(a[++i]);
            if (idx < 0) return Fail($"no section named '{a[i]}'.");
            Console.WriteLine(r.ReadSectionText(idx));
        }
    }
    return 0;
}
