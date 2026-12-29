using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using Code18.Compiler;
using Code18.Compiler.Projects;
using Code18.Format;
using Code18.IDE.Services;
using Code18.Toolchains;

namespace Code18.Cli;

/// <summary>Creating, building, cleaning, watching, testing, formatting and checking projects.</summary>
internal static partial class ProjectCommands
{
    private static readonly string[] BuildFlags = ["--code", "--debug", "--no-source", "--native", "-v|--verbose", "--no-shake", "--keep-docs"];
    private static readonly string[] BuildValues = ["-o|--out", "--include"];

    public static IEnumerable<Command> All =>
    [
        new("new", "Projects", "new [template] [name] [-o <folder>]", "Creates a project from a template; without arguments lists the templates.", New)
        {
            Values = ["-o|--out"], Flags = ["--list"],
            Details = """
                The templates are the ones of File > New Project in the editor. A template is named by its id
                (rust-console), by the start of it (rust) or by its language (Rust) when that is unique.

                  dotcode new                          list every template
                  dotcode new rust "Hello World"       creates .\Hello World with a Rust console app
                  dotcode new python-console Tool -o D:\work\tool
                """,
        },
        new("init", "Projects", "init [folder] [--force]", "Adds a .gitignore and an .editorconfig made for the project's language.", Init)
        {
            Flags = ["--force"],
            Details = "Existing files are kept; --force writes them again.",
        },
        new("build", "Projects", "build [folder | file] [--all] [-o <out>] [--code] [--debug] [--native] [--no-source] [-v]", "Builds a project into a .code18 program (or .code with --code), or every project of a folder with --all.", Build)
        {
            Flags = [.. BuildFlags, "--all", "--changed", "-n|--dry-run"], Values = [.. BuildValues, "-j|--jobs"],
            Details = """
                The language is recognised from the project files (Cargo.toml, *.csproj, go.mod, package.json ...).
                  -o <out>      program file (with --native: the output folder)
                  --code        smallest .code program instead of the fastest-starting .code18
                  --debug       debug build: symbols and line numbers where the language has them
                  --native      only the language's own build: ordinary program files, no container
                  --no-source   leave the project's sources out of the program
                  -v            every line of the compiler's output
                Python only: --no-shake (keep unused code), --keep-docs, --include <module>

                Many projects at once:
                  --all         builds every project in the folder and below it, several at the same time;
                                libraries and tests are left to the projects that use them
                  -j <n>        how many at the same time (half of the processor's threads, at most 4)
                  --changed     leaves out projects whose files have not changed since the last build
                  --dry-run     only lists the projects

                  dotcode build . --all --changed
                """,
        },
        new("rebuild", "Projects", "rebuild [folder | file] [build options]", "Cleans the build output, then builds again.", Rebuild)
        {
            Flags = BuildFlags, Values = BuildValues,
        },
        new("clean", "Projects", "clean [folder] [--dry-run] [--all]", "Removes build output (bin, obj, target, .build, zig-out, __pycache__, programs ...).", Clean)
        {
            Flags = ["-n|--dry-run", "--all"],
            Details = """
                Only folders and files that a build makes are removed, chosen by the project's language.
                  --dry-run   list what would be removed, remove nothing
                  --all       also downloaded dependencies (node_modules, .venv)
                """,
        },
        new("detect", "Projects", "detect [folder | file]", "Shows how a project is recognised: root folder, language, builder and the toolchains it needs.", Detect),
        new("watch", "Projects", "watch [folder | file] [--run] [--delay <ms>] [build options]", "Builds again every time a file of the project changes.", Watch)
        {
            Flags = [.. BuildFlags, "--run"], Values = [.. BuildValues, "--delay"],
            Details = """
                Build output and tool folders are not watched. --run starts the program after every successful
                build (the previous one is stopped). Ctrl+C ends watching.
                """,
        },
        new("test", "Projects", "test [folder] [-- <test runner options>]", "Runs the project's tests with the test runner of its language.", Test)
        {
            Details = """
                dotnet test, cargo test, go test ./..., zig build test, swift test, dart test, deno test, bun test,
                npm test, mvn test / gradlew test, pytest (or unittest), phpunit, rspec / rake test, ctest.
                Everything after -- goes to the test runner:  dotcode test -- --nocapture
                """,
        },
        new("fmt", "Projects", "fmt [folder] [--check]", "Formats the project's sources with the formatter of its language.", a => Tooling(a, Fmt, "format"))
        {
            Flags = ["--check"],
            Details = """
                dotnet format, cargo fmt, gofmt, zig fmt, swift format, dart format, deno fmt, ruff / black,
                prettier (when the project has it), clang-format, rubocop.
                --check changes nothing and fails when a file is not formatted.
                """,
        },
        new("lint", "Projects", "lint [folder]", "Checks the sources for mistakes with the analyser of its language.", a => Tooling(a, Lint, "check"))
        {
            Details = """
                cargo clippy, go vet, dart analyze, deno lint, tsc --noEmit, ruff / pyflakes / compileall,
                dotnet format analyzers, zig ast-check, php -l, ruby -wc, node --check, swiftc -typecheck.
                """,
        },
    ];

    // ------------------------------------------------------------------ new / init

    private static int New(Args a)
    {
        a.MaxPositional(2);
        if (a.Positional.Count == 0 || a.Has("--list"))
        {
            Out.Table(["template", "language", "needs", "installed"], ProjectTemplates.All.Select(t =>
                new[] { t.Id, t.Language, string.Join(" or ", t.Toolchains), t.Toolchains.Any(id => ToolchainLocator.Find(id) is not null) ? "yes" : "-" }));
            Console.WriteLine();
            Out.Dim("dotcode new <template> <name> creates a project.");
            return 0;
        }
        string key = a.Arg(0, "template");
        var template = ProjectTemplates.All.FirstOrDefault(t => t.Id.Equals(key, StringComparison.OrdinalIgnoreCase));
        if (template is null)
        {
            var matches = ProjectTemplates.All.Where(t => t.Id.StartsWith(key + "-", StringComparison.OrdinalIgnoreCase)
                || t.Language.Equals(key, StringComparison.OrdinalIgnoreCase)).ToList();
            if (matches.Count == 1) template = matches[0];
            else if (matches.Count > 1) throw new UsageException($"'{key}' fits {string.Join(", ", matches.Select(m => m.Id))}; name one of them.");
            else throw new UsageException($"no template '{key}'. dotcode new lists them.");
        }
        string name = a.Optional(1) ?? throw new UsageException("missing project name.");
        if (!ProjectTemplates.IsValidName(name)) throw new UsageException($"'{name}' cannot be a project name.");
        string folder = Path.GetFullPath(a.Value("-o") ?? name);
        string open = ProjectTemplates.Create(template, folder, name);
        Out.Line($"Created {template.Id} project '{name}' in {folder}", ConsoleColor.Green);
        foreach (string f in Workspace.Files(folder)) Out.Dim("  " + Path.GetRelativePath(folder, f));
        if (!template.Toolchains.Any(id => ToolchainLocator.Find(id) is not null))
            Out.Line($"It needs {string.Join(" or ", template.Toolchains)}: install it in .code 18 Setup > Languages and tools, or with dotcode toolchains install {template.Toolchains[0]}.", ConsoleColor.Yellow);
        Console.WriteLine();
        Console.WriteLine($"Next:  cd {ToolRunner.Quote(Path.GetRelativePath(Environment.CurrentDirectory, folder))}   then   dotcode build .");
        Out.Dim($"Start with {Path.GetRelativePath(folder, open)}.");
        return 0;
    }

    private static int Init(Args a)
    {
        a.MaxPositional(1);
        string root = a.PathArg();
        if (!Directory.Exists(root)) throw new UsageException("init needs a folder.");
        string builder = ProjectCompiler.DetectBuilder(root) ?? "";
        var files = new (string Name, string Text)[]
        {
            (".gitignore", GitIgnore(builder)),
            (".editorconfig", EditorConfig),
        };
        foreach (var (name, text) in files)
        {
            string path = Path.Combine(root, name);
            if (File.Exists(path) && !a.Has("--force"))
            {
                Out.Mark(Mark.Skip, name, "already there (--force writes it again)");
                continue;
            }
            File.WriteAllText(path, text.ReplaceLineEndings("\n"), new UTF8Encoding(false));
            Out.Mark(Mark.Ok, name, builder.Length > 0 ? $"for {ProjectCompiler.DescribeProject(root) ?? builder}" : "general");
        }
        return 0;
    }

    private static string GitIgnore(string builder)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# .code 18");
        sb.AppendLine("bin/");
        sb.AppendLine("*.code18");
        sb.AppendLine("*.code");
        sb.AppendLine();
        sb.AppendLine("# Editors and the system");
        sb.AppendLine(".vs/\n.vscode/\n.idea/\n*.swp\nThumbs.db\nDesktop.ini\n.DS_Store");
        sb.AppendLine();
        string specific = builder switch
        {
            "dotnet" => "obj/\n*.user\n*.suo\nTestResults/\n*.nupkg",
            "cargo" => "target/\nCargo.lock.bak",
            "go" => "*.exe\n*.test\n*.out\ncoverage.*",
            "zig" => ".zig-cache/\nzig-cache/\nzig-out/",
            "swift" => ".build/\n.swiftpm/\nPackage.resolved",
            "dart" => ".dart_tool/\nbuild/\n.packages",
            "node" or "typescript" or "bun" => "node_modules/\ndist/\nnpm-debug.log*\n*.tsbuildinfo\n.env",
            "deno" => ".deno/\ndist/\n.env",
            "java" or "kotlin" => "out/\nbuild/\ntarget/\n.gradle/\n*.class\n*.jar",
            "cpp" => "build/\nout/\n*.obj\n*.o\n*.pdb\n*.ilk\n*.exe",
            "python" => "__pycache__/\n*.py[cod]\n.venv/\nvenv/\n.pytest_cache/\n.mypy_cache/\n.ruff_cache/\n*.egg-info/\ndist/\nbuild/",
            "php" => "vendor/\n.phpunit.result.cache",
            "ruby" => ".bundle/\nvendor/bundle/\ncoverage/",
            _ => "",
        };
        if (specific.Length > 0)
        {
            sb.AppendLine($"# {ProjectCompiler.ToolchainsFor(builder).FirstOrDefault() ?? builder}");
            sb.AppendLine(specific);
        }
        return sb.ToString();
    }

    private const string EditorConfig = """
        root = true

        [*]
        charset = utf-8
        indent_style = space
        indent_size = 4
        insert_final_newline = true
        trim_trailing_whitespace = true

        [*.{json,yml,yaml,toml,xml,csproj,props,targets,html,css,js,mjs,ts,tsx,jsx,vue,svelte,dart,rb}]
        indent_size = 2

        [*.go]
        indent_style = tab

        [Makefile]
        indent_style = tab

        [*.{cmd,bat}]
        end_of_line = crlf

        [*.md]
        trim_trailing_whitespace = false

        """;

    // ------------------------------------------------------------------ build / rebuild / clean

    private static BuildOptions Options(Args a, out bool verbose)
    {
        var python = new CompileOptions
        {
            KeepLineNumbers = a.Has("--debug"),
            TreeShake = !a.Has("--no-shake"),
            StripDocstrings = !a.Has("--keep-docs"),
            IncludeSource = !a.Has("--no-source"),
        };
        if (a.Has("--code")) python.Profile = ContainerProfile.Code;
        foreach (string module in a.All("--include")) python.ForceInclude.Add(module);
        verbose = a.Has("-v");
        bool native = a.Has("--native");
        return new BuildOptions
        {
            Profile = python.Profile,
            Debug = python.KeepLineNumbers,
            IncludeSource = python.IncludeSource,
            Pack = !native,
            OutputPath = native ? null : a.Value("-o") is { } o ? Path.GetFullPath(o) : null,
            OutputDirectory = native && a.Value("-o") is { } dir ? Path.GetFullPath(dir) : null,
            Python = python,
        };
    }

    private static CompileResult BuildOnce(string path, BuildOptions options, bool verbose)
    {
        var sw = Stopwatch.StartNew();
        CompileResult result;
        using (var spinner = verbose ? null : new Spinner($"Building {Text.Relative(Environment.CurrentDirectory, Path.GetFullPath(path))} ({ProjectCompiler.DescribeProject(path) ?? "project"})"))
            result = ProjectCompiler.BuildAsync(path, options, verbose ? Console.WriteLine : null).GetAwaiter().GetResult();
        foreach (var d in result.Diagnostics)
        {
            var color = d.Severity == DiagnosticSeverity.Error ? ConsoleColor.Red : d.Severity == DiagnosticSeverity.Warning ? ConsoleColor.Yellow : (ConsoleColor?)null;
            if (d.Severity == DiagnosticSeverity.Error && Console.IsErrorRedirected) Console.Error.WriteLine(d);
            else Out.Line(d.ToString(), color);
        }
        if (result.Success)
        {
            string what = result.OutputPath is { } output && File.Exists(output) ? Path.GetFileName(output) : result.AppDirectory ?? "";
            Out.Line($"{what}: {result.Summary}", ConsoleColor.Green);
            Out.Dim($"Built in {Out.Duration(sw.Elapsed)}.");
        }
        else
        {
            Out.Line($"Build failed after {Out.Duration(sw.Elapsed)}.", ConsoleColor.Red);
        }
        return result;
    }

    private static int Build(Args a)
    {
        a.MaxPositional(1);
        // Without a folder: the project in the current folder (as rebuild, clean and watch).
        string path = a.PathArg();
        if (a.Has("--all")) return ProjectSet.Build(path, a);
        foreach (string option in new[] { "--changed", "-n" })
            if (a.Has(option)) throw new UsageException($"{(option == "-n" ? "--dry-run" : option)} belongs to --all.");
        if (a.Value("-j") is not null) throw new UsageException("-j belongs to --all.");
        var options = Options(a, out bool verbose);
        return BuildOnce(path, options, verbose).Success ? 0 : 1;
    }

    private static int Rebuild(Args a)
    {
        a.MaxPositional(1);
        string path = a.PathArg();
        string root = ProjectCompiler.FindProjectRoot(path);
        var (items, bytes) = CleanItems(root, all: false);
        foreach (string item in items) Delete(item);
        Out.Dim($"Cleaned {items.Count} item(s), {Out.Size(bytes)}.");
        var options = Options(a, out bool verbose);
        return BuildOnce(path, options, verbose).Success ? 0 : 1;
    }

    private static int Clean(Args a)
    {
        a.MaxPositional(1);
        string root = ProjectCompiler.FindProjectRoot(a.PathArg());
        var (items, bytes) = CleanItems(root, a.Has("--all"));
        if (items.Count == 0)
        {
            Out.Line($"Nothing to clean in {root}.");
            return 0;
        }
        bool dry = a.Has("-n");
        int failed = 0;
        foreach (string item in items)
        {
            string rel = Path.GetRelativePath(root, item) + (Directory.Exists(item) ? "\\" : "");
            if (dry)
            {
                Out.Line("  would remove " + rel);
                continue;
            }
            if (Delete(item)) Out.Dim("  removed " + rel);
            else { failed++; Out.Line("  could not remove " + rel + " (in use?)", ConsoleColor.Yellow); }
        }
        Out.Line($"{(dry ? "Would free" : "Freed")} {Out.Size(bytes)} in {items.Count - failed} item(s).", ConsoleColor.Green);
        return failed == 0 ? 0 : 1;
    }

    /// <summary>What a build of the project in <paramref name="root"/> leaves behind, chosen by its language.</summary>
    private static (List<string> Items, long Bytes) CleanItems(string root, bool all)
    {
        string builder = ProjectCompiler.DetectBuilder(root) ?? "";
        var names = new List<string> { "bin" };
        names.AddRange(builder switch
        {
            "dotnet" => ["obj", "TestResults"],
            "cargo" => ["target"],
            "zig" => ["zig-out", ".zig-cache", "zig-cache"],
            "swift" => [".build"],
            "dart" => [".dart_tool", "build"],
            "java" or "kotlin" => File.Exists(Path.Combine(root, "pom.xml")) ? ["target", "out"] : ["build", "out"],
            "cpp" => ["build", "out"],
            "python" => [".pytest_cache", ".mypy_cache", ".ruff_cache", "build"],
            "typescript" when TsOutDir(root) is { } outDir => [outDir],
            _ => [],
        });
        if (all) names.AddRange(["node_modules", ".venv", "venv"]);
        var items = names.Select(n => Path.GetFullPath(Path.Combine(root, n)))
            .Where(p => p.StartsWith(root, StringComparison.OrdinalIgnoreCase) && p.Length > root.Length && Directory.Exists(p))
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (builder == "python" || Directory.EnumerateFiles(root, "*.py").Any())
            items.AddRange(Workspace.Files(root).Select(Path.GetDirectoryName).Distinct()
                .Select(d => Path.Combine(d!, "__pycache__")).Where(Directory.Exists));
        // Programs a build wrote next to the project.
        items.AddRange(Directory.EnumerateFiles(root, "*.code18").Concat(Directory.EnumerateFiles(root, "*.code"))
            .Where(ContainerReader.IsContainer));
        long bytes = items.Sum(i => File.Exists(i) ? new FileInfo(i).Length : DirectorySize(i));
        return (items, bytes);
    }

    private static string? TsOutDir(string root)
    {
        string config = Path.Combine(root, "tsconfig.json");
        if (!File.Exists(config)) return null;
        var m = Regex.Match(File.ReadAllText(config), "\"outDir\"\\s*:\\s*\"([^\"]+)\"");
        return m.Success ? m.Groups[1].Value.TrimStart('.', '/', '\\') is { Length: > 0 } dir ? dir : null : null;
    }

    public static long DirectorySize(string dir)
    {
        try
        {
            return new DirectoryInfo(dir).EnumerateFiles("*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint })
                .Sum(f => f.Length);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return 0; }
    }

    private static bool Delete(string item)
    {
        try
        {
            if (Directory.Exists(item))
            {
                foreach (var f in new DirectoryInfo(item).EnumerateFiles("*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint }))
                    if (f.IsReadOnly) f.IsReadOnly = false;
                Directory.Delete(item, recursive: true);
            }
            else
            {
                File.Delete(item);
            }
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    // ------------------------------------------------------------------ detect / watch

    private static int Detect(Args a)
    {
        a.MaxPositional(1);
        string path = a.PathArg();
        string root = ProjectCompiler.FindProjectRoot(path);
        string? builder = ProjectCompiler.DetectBuilder(path);
        Out.Line($"Project root  {root}");
        if (builder is null)
        {
            Out.Line("Language      not recognised", ConsoleColor.Yellow);
            Out.Dim("A project needs a project file (Cargo.toml, *.csproj, go.mod, package.json, pyproject.toml ...) or source files .code 18 can build.");
            return 1;
        }
        Out.Line($"Language      {ProjectCompiler.DescribeProject(path)}");
        Out.Line($"Builder       {builder}");
        Out.Line("Toolchains");
        foreach (string id in ProjectCompiler.ToolchainsFor(builder, root))
        {
            var t = ToolchainLocator.Find(id);
            string name = ToolchainCatalog.Get(id)?.Name ?? id;
            if (t is null) Out.Mark(Mark.Fail, name, $"not installed (dotcode toolchains install {id})");
            else Out.Mark(Mark.Ok, $"{name} {t.Version}", t.Executable);
        }
        var files = Workspace.Files(root).Select(f => Workspace.LanguageOf(f)?.Name).Where(n => n is not null)
            .GroupBy(n => n!).OrderByDescending(g => g.Count()).Take(5).Select(g => $"{g.Key} {g.Count()}");
        Out.Line("Files         " + string.Join(", ", files));
        return 0;
    }

    private static int Watch(Args a)
    {
        a.MaxPositional(1);
        string path = a.PathArg();
        string root = ProjectCompiler.FindProjectRoot(path);
        var options = Options(a, out bool verbose);
        int delay = a.Int("--delay", 400, 50, 60000);
        bool run = a.Has("--run");
        Process? program = null;
        string? output = null;

        void Once()
        {
            Console.WriteLine();
            Out.Heading($"[{DateTime.Now:HH:mm:ss}] building {Text.Relative(Environment.CurrentDirectory, path)}");
            var result = BuildOnce(path, options, verbose);
            output = result.OutputPath;
            if (!run || !result.Success) return;
            Stop(program);
            if (result.OutputPath is { } container && File.Exists(container) && ContainerReader.IsContainer(container))
            {
                var psi = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false };
                psi.ArgumentList.Add("run");
                psi.ArgumentList.Add(container);
                program = Process.Start(psi);
                Out.Dim($"Started {Path.GetFileName(container)} (process {program?.Id}).");
            }
        }

        static void Stop(Process? p)
        {
            if (p is null || p.HasExited) return;
            try { p.Kill(entireProcessTree: true); p.WaitForExit(3000); } catch (InvalidOperationException) { }
        }

        using var changed = new AutoResetEvent(false);
        using var stop = new ManualResetEvent(false);
        using var timer = new Timer(_ => changed.Set());
        using var watcher = new FileSystemWatcher(root)
        {
            IncludeSubdirectories = true,
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite | NotifyFilters.Size,
        };
        void OnChange(string full)
        {
            string rel = Path.GetRelativePath(root, full);
            if (rel.Split(Path.DirectorySeparatorChar).SkipLast(1).Any(part => Workspace.IgnoredFolders.Contains(part) || part.StartsWith('.'))) return;
            if (Workspace.IgnoredFolders.Contains(rel) || (output is not null && full.Equals(output, StringComparison.OrdinalIgnoreCase))) return;
            if (Path.GetExtension(full) is ".code18" or ".code" or ".tmp" || Path.GetFileName(full).StartsWith('~')) return;
            timer.Change(delay, Timeout.Infinite);
        }
        watcher.Changed += (_, e) => OnChange(e.FullPath);
        watcher.Created += (_, e) => OnChange(e.FullPath);
        watcher.Deleted += (_, e) => OnChange(e.FullPath);
        watcher.Renamed += (_, e) => OnChange(e.FullPath);
        watcher.EnableRaisingEvents = true;
        Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Set(); };

        Out.Dim($"Watching {root}. Ctrl+C stops.");
        Once();
        while (WaitHandle.WaitAny([changed, stop]) == 0) Once();
        Stop(program);
        Out.Dim("Stopped watching.");
        return 0;
    }

    // ------------------------------------------------------------------ test / fmt / lint

    private sealed record Step(string Tool, string[] Args, string? Directory = null);

    private static int Test(Args a)
    {
        string path = Path.GetFullPath(a.Optional(0) ?? ".");
        var extra = a.Positional.Skip(1).ToArray();
        if (!Directory.Exists(path) && !File.Exists(path)) { extra = [.. a.Positional]; path = Environment.CurrentDirectory; }
        string root = ProjectCompiler.FindProjectRoot(path);
        string builder = ProjectCompiler.DetectBuilder(root) ?? throw new UsageException($"no project in {root}.");
        var env = ToolRunner.Environment(msvc: builder == "cpp");
        Step? step = builder switch
        {
            "dotnet" => new("dotnet", ["test"]),
            "cargo" => new("cargo", ["test"]),
            "go" => new("go", ["test", "./..."]),
            "zig" => new("zig", ["build", "test"]),
            "swift" => new("swift", ["test"]),
            "dart" => new("dart", ["test"]),
            "deno" => new("deno", ["test", "-A"]),
            "bun" => new("bun", ["test"]),
            "node" or "typescript" => new("npm", ["test"]),
            "java" or "kotlin" => JvmTest(root),
            "python" => PythonTest(root),
            "php" => File.Exists(Path.Combine(root, "vendor", "bin", "phpunit")) ? new("php", [Path.Combine("vendor", "bin", "phpunit")]) : null,
            "ruby" => Directory.Exists(Path.Combine(root, "spec")) ? new("rspec", []) : new("rake", ["test"]),
            "cpp" => Directory.Exists(Path.Combine(root, "build")) ? new("ctest", ["--test-dir", "build", "--output-on-failure"]) : null,
            _ => null,
        };
        if (step is null) return Out.Fail($"test: no test runner found for this {ProjectCompiler.DescribeProject(root) ?? builder} project.");
        var sw = Stopwatch.StartNew();
        int code = ToolRunner.Run(step.Tool, step.Args.Concat(extra), step.Directory ?? root, env);
        Out.Line(code == 0 ? $"Tests passed in {Out.Duration(sw.Elapsed)}." : $"Tests failed (exit code {code}) after {Out.Duration(sw.Elapsed)}.",
            code == 0 ? ConsoleColor.Green : ConsoleColor.Red);
        return code;
    }

    private static Step? JvmTest(string root)
    {
        if (File.Exists(Path.Combine(root, "gradlew.bat"))) return new(Path.Combine(root, "gradlew.bat"), ["test"]);
        if (File.Exists(Path.Combine(root, "pom.xml"))) return new("mvn", ["test"]);
        if (File.Exists(Path.Combine(root, "build.gradle")) || File.Exists(Path.Combine(root, "build.gradle.kts"))) return new("gradle", ["test"]);
        return null;
    }

    private static Step PythonTest(string root)
    {
        string python = ToolchainLocator.Find("python")?.Executable ?? "python";
        bool pytest = ToolRunner.Capture(python, ["-c", "import pytest"], root).Code == 0;
        return pytest ? new(python, ["-m", "pytest"]) : new(python, ["-m", "unittest", "discover", "-v"]);
    }

    private static int Tooling(Args a, Func<string, string, bool, List<Step>?> steps, string verb)
    {
        a.MaxPositional(1);
        string root = ProjectCompiler.FindProjectRoot(a.PathArg());
        string builder = ProjectCompiler.DetectBuilder(root) ?? throw new UsageException($"no project in {root}.");
        var list = steps(root, builder, a.Has("--check"));
        if (list is null || list.Count == 0)
            return Out.Fail($"no tool to {verb} {ProjectCompiler.DescribeProject(root) ?? builder} sources is installed.");
        var env = ToolRunner.Environment();
        int failed = 0;
        foreach (var step in list)
            if (ToolRunner.Run(step.Tool, step.Args, step.Directory ?? root, env) != 0) failed++;
        Out.Line(failed == 0 ? "No problems." : $"{failed} of {list.Count} step(s) reported problems.", failed == 0 ? ConsoleColor.Green : ConsoleColor.Red);
        return failed == 0 ? 0 : 1;
    }

    private static bool Has(string tool) => ToolRunner.Find(tool) is not null;

    private static IEnumerable<string> SourcesOf(string root, params string[] extensions) =>
        Workspace.Files(root).Where(f => extensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase));

    private static List<Step>? Fmt(string root, string builder, bool check)
    {
        string? local(string name) => File.Exists(Path.Combine(root, "node_modules", ".bin", name + ".cmd")) ? Path.Combine(root, "node_modules", ".bin", name + ".cmd") : null;
        return builder switch
        {
            "dotnet" => [new("dotnet", check ? ["format", "--verify-no-changes"] : ["format"])],
            "cargo" => [new("cargo", check ? ["fmt", "--", "--check"] : ["fmt"])],
            "go" => [new("gofmt", check ? ["-l", "-d", "."] : ["-l", "-w", "."])],
            "zig" => [new("zig", check ? ["fmt", "--check", "."] : ["fmt", "."])],
            "swift" => [new("swift", check ? ["format", "lint", "--recursive", "."] : ["format", "--in-place", "--recursive", "."])],
            "dart" => [new("dart", check ? ["format", "--output=none", "--set-exit-if-changed", "."] : ["format", "."])],
            "deno" => [new("deno", check ? ["fmt", "--check"] : ["fmt"])],
            "python" when Has("ruff") => [new("ruff", check ? ["format", "--check", "."] : ["format", "."])],
            "python" when Has("black") => [new("black", check ? ["--check", "."] : ["."])],
            "node" or "typescript" or "bun" when local("prettier") is { } prettier => [new(prettier, check ? ["--check", "."] : ["--write", "."])],
            "cpp" when Has("clang-format") => SourcesOf(root, ".c", ".cpp", ".cc", ".cxx", ".h", ".hpp").Chunk(40)
                .Select(chunk => new Step("clang-format", check ? ["--dry-run", "--Werror", .. chunk] : ["-i", .. chunk])).ToList(),
            "ruby" when Has("rubocop") => [new("rubocop", check ? [] : ["-a"])],
            _ => null,
        };
    }

    private static List<Step>? Lint(string root, string builder, bool check)
    {
        _ = check;
        return builder switch
        {
            "dotnet" => [new("dotnet", ["format", "analyzers", "--verify-no-changes"])],
            "cargo" => [new("cargo", ["clippy"])],
            "go" => [new("go", ["vet", "./..."])],
            "dart" => [new("dart", ["analyze"])],
            "deno" => [new("deno", ["lint"])],
            "typescript" when Has("tsc") => [new("tsc", ["--noEmit", "-p", "."])],
            "zig" => SourcesOf(root, ".zig").Select(f => new Step("zig", ["ast-check", f])).ToList(),
            "python" when Has("ruff") => [new("ruff", ["check", "."])],
            "python" => [new(ToolchainLocator.Find("python")?.Executable ?? "python", ["-m", "compileall", "-q", "-x", @"[\\/](\.venv|venv|node_modules)[\\/]", "."])],
            "php" => SourcesOf(root, ".php").Select(f => new Step("php", ["-l", f])).ToList(),
            "ruby" => SourcesOf(root, ".rb").Select(f => new Step("ruby", ["-wc", f])).ToList(),
            "node" or "bun" => SourcesOf(root, ".js", ".mjs", ".cjs").Select(f => new Step("node", ["--check", f])).ToList(),
            "swift" when !File.Exists(Path.Combine(root, "Package.swift")) => [new("swiftc", ["-typecheck", .. SourcesOf(root, ".swift")])],
            "swift" => [new("swift", ["build"])],
            _ => null,
        };
    }
}
