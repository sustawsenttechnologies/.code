using System.Diagnostics;
using Code18.Format;

namespace Code18.Compiler.Projects;

/// <summary>
/// Builds any supported project into a .code / .code18 container. The project kind is detected from the folder
/// (project files such as *.csproj, Cargo.toml, go.mod, package.json) and from the file the build was started from.
/// </summary>
public static class ProjectCompiler
{
    /// <summary>Files that mark the root of a project.</summary>
    private static readonly string[] RootMarkers =
    [
        "*.csproj", "*.fsproj", "*.vbproj", "Cargo.toml", "go.mod", "build.zig", "pubspec.yaml", "package.json",
        "deno.json", "deno.jsonc", "bunfig.toml", "tsconfig.json", "pyproject.toml", "CMakeLists.txt", "Package.swift",
    ];

    public static IReadOnlyList<ProjectBuilder> Builders { get; } =
    [
        new DotnetBuilder(), new CargoBuilder(), new GoBuilder(), new ZigBuilder(), new SwiftBuilder(), new DartBuilder(),
        new DenoBuilder(), new BunBuilder(), new NodeBuilder(), new TypeScriptBuilder(),
        new JavaBuilder(), new KotlinBuilder(), new NativeCppBuilder(), ScriptBuilder.Php(), ScriptBuilder.Ruby(),
    ];

    /// <summary>Source extensions each project file can build; a file is only attributed to a project of its kind.</summary>
    private static readonly (string Marker, string[] Extensions)[] MarkerLanguages =
    [
        ("*.csproj", [".cs", ".xaml", ".resx", ".razor", ".cshtml"]),
        ("*.fsproj", [".fs", ".fsi", ".fsx"]),
        ("*.vbproj", [".vb", ".xaml", ".resx"]),
        ("Cargo.toml", [".rs"]),
        ("go.mod", [".go"]),
        ("build.zig", [".zig", ".c", ".cpp", ".h"]),
        ("pubspec.yaml", [".dart"]),
        ("package.json", [".js", ".mjs", ".cjs", ".jsx", ".ts", ".mts", ".cts", ".tsx", ".html", ".css", ".vue", ".svelte"]),
        ("deno.json", [".ts", ".tsx", ".js", ".jsx", ".mts"]),
        ("deno.jsonc", [".ts", ".tsx", ".js", ".jsx", ".mts"]),
        ("bunfig.toml", [".ts", ".tsx", ".js", ".jsx"]),
        ("tsconfig.json", [".ts", ".tsx", ".mts", ".cts"]),
        ("pyproject.toml", [".py", ".pyw"]),
        ("CMakeLists.txt", [".c", ".cpp", ".cc", ".cxx", ".h", ".hpp"]),
        ("Package.swift", [".swift"]),
    ];

    private static readonly HashSet<string> KnownSourceExtensions =
        MarkerLanguages.SelectMany(m => m.Extensions).ToHashSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The folder a build of <paramref name="path"/> starts from. A folder is its own root when it holds a project
    /// file or sources .code 18 can build. From a file, the nearest folder with a project file of the same language
    /// (Cargo.toml for .rs, *.csproj for .cs, ...) is the root; without one, the file's own folder.
    /// </summary>
    public static string FindProjectRoot(string path)
    {
        string full = Path.GetFullPath(path);
        bool isDirectory = Directory.Exists(full);
        string start = isDirectory ? full : Path.GetDirectoryName(full)!;
        if (isDirectory && (RootMarkers.Any(m => SafeAny(start, m)) || HasBuildableSources(start))) return start;

        string ext = isDirectory ? "" : Path.GetExtension(full);
        bool typed = KnownSourceExtensions.Contains(ext);
        var dir = new DirectoryInfo(start);
        for (int depth = 0; dir is not null && depth < 6; depth++, dir = dir.Parent)
        {
            foreach (var (marker, extensions) in MarkerLanguages)
            {
                if (!SafeAny(dir.FullName, marker)) continue;
                if (!typed || extensions.Contains(ext, StringComparer.OrdinalIgnoreCase)) return dir.FullName;
            }
        }
        return start;
    }

    /// <summary>The folder has a project file (Cargo.toml, *.csproj, package.json ...), not only loose sources.</summary>
    public static bool HasProjectFile(string dir) => RootMarkers.Any(m => SafeAny(dir, m));

    /// <summary>The folder has sources .code 18 can build without a project file (main.py, main.zig ...).</summary>
    public static bool HasBuildableSources(string dir)
    {
        try
        {
            return PythonScore(dir, null) > 0 || Builders.Any(b => b.Detect(dir, null) > 0);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    private static bool SafeAny(string dir, string pattern)
    {
        try { return Directory.EnumerateFiles(dir, pattern).Any(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    /// <summary>Builder chosen for a project, or null when the project is Python or not recognised.</summary>
    public static ProjectBuilder? SelectBuilder(string root, string? file, out bool python)
    {
        var best = Builders.Select(b => (Builder: b, Score: b.Detect(root, file))).Where(x => x.Score > 0).OrderByDescending(x => x.Score).FirstOrDefault();
        int pythonScore = PythonScore(root, file);
        python = pythonScore > 0 && pythonScore >= best.Score;
        return python ? null : best.Builder;
    }

    private static int PythonScore(string root, string? file)
    {
        if (file is not null && (file.EndsWith(".py", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".pyw", StringComparison.OrdinalIgnoreCase))) return 140;
        if (File.Exists(Path.Combine(root, "pyproject.toml"))) return 95;
        return File.Exists(Path.Combine(root, "main.py")) || File.Exists(Path.Combine(root, "__main__.py")) || File.Exists(Path.Combine(root, "app.py")) ? 50 : 0;
    }

    /// <summary>Language name for display ("Rust", "C# (Windows Forms)" is only known after a build), or null.</summary>
    public static string? DescribeProject(string path)
    {
        string root = FindProjectRoot(path);
        string? file = File.Exists(path) ? path : null;
        var builder = SelectBuilder(root, file, out bool python);
        if (python) return "Python";
        return builder?.Id switch
        {
            "dotnet" => ".NET", "cargo" => "Rust", "go" => "Go", "zig" => "Zig", "swift" => "Swift", "dart" => "Dart", "deno" => "Deno", "bun" => "Bun",
            "node" => NodeBuilder.IsElectron(root) ? "Electron" : "Node.js", "typescript" => "TypeScript", "java" => "Java",
            "kotlin" => "Kotlin", "cpp" => "C/C++", "php" => "PHP", "ruby" => "Ruby", _ => null,
        };
    }

    /// <summary>Builder id ("python", "dotnet", "cargo", ...) for a folder or file, or null when nothing is recognised.</summary>
    public static string? DetectBuilder(string path)
    {
        string root = FindProjectRoot(path);
        var builder = SelectBuilder(root, File.Exists(path) ? path : null, out bool python);
        return python ? "python" : builder?.Id;
    }

    /// <summary>Toolchains that can build projects of a builder, in order of preference.</summary>
    public static string[] ToolchainsFor(string builderId, string? root = null) => builderId switch
    {
        "python" => ["python"],
        "dotnet" => ["dotnet"],
        "cargo" => ["rust"],
        "go" => ["go"],
        "zig" => ["zig"],
        "swift" => ["swift"],
        "dart" => ["dart"],
        "deno" => ["deno"],
        "bun" => ["bun"],
        "node" => root is not null && NodeBuilder.IsElectron(root) ? ["electron", "node"] : ["node"],
        "typescript" => ["typescript", "node"],
        "java" => ["java"],
        "kotlin" => ["kotlin", "java"],
        "cpp" => ["msvc", "llvm-mingw", "zig"],
        "php" => ["php"],
        "ruby" => ["ruby"],
        _ => [],
    };

    /// <param name="path">A project folder or a source file inside one.</param>
    /// <param name="log">Receives every line of tool output (for the Output window).</param>
    public static async Task<CompileResult> BuildAsync(string path, BuildOptions? options = null, Action<string>? log = null, CancellationToken ct = default)
    {
        options ??= new BuildOptions();
        log ??= _ => { };
        var sw = Stopwatch.StartNew();
        string root = FindProjectRoot(path);
        string? file = File.Exists(path) ? Path.GetFullPath(path) : null;
        var builder = SelectBuilder(root, file, out bool python);

        if (python)
        {
            string? entry = file is not null && Path.GetExtension(file).StartsWith(".py", StringComparison.OrdinalIgnoreCase) ? file
                : new[] { "__main__.py", "main.py", "app.py" }.Select(n => Path.Combine(root, n)).FirstOrDefault(File.Exists);
            if (entry is null)
            {
                var r = new CompileResult();
                r.Diagnostics.Add(new(DiagnosticSeverity.Error, "No Python entry file found (open the file to run, or add main.py)."));
                return r;
            }
            // main.py, __main__.py and app.py name the program after its folder.
            string stem = Path.GetFileNameWithoutExtension(entry);
            if (stem is "main" or "__main__" or "app") stem = Path.GetFileName(Path.GetDirectoryName(entry)!.TrimEnd('\\', '/'));
            if (!options.Pack)
            {
                // Python is not compiled: the program runs from its own .py files, in the project folder.
                log($"Python: {Path.GetFileName(entry)} runs from its source files (no container).");
                return Done(new CompileResult
                {
                    OutputPath = entry, AppDirectory = root, Builder = "python", Language = "Python", Runtime = ContainerRuntimes.Python,
                    Manifest = new ContainerManifest { Name = stem, Language = "Python", Runtime = ContainerRuntimes.Python, Entry = Path.GetRelativePath(root, entry) },
                    CustomSummary = $"Python: {Path.GetRelativePath(root, entry)}",
                }, sw);
            }
            string output = options.OutputPath
                ?? (options.OutputDirectory is { } outDir
                    ? Path.Combine(outDir, stem + ContainerSpec.ExtensionFor(options.Profile))
                    : Path.ChangeExtension(entry, ContainerSpec.ExtensionFor(options.Profile)));
            if (Path.GetDirectoryName(Path.GetFullPath(output)) is { } parent) Directory.CreateDirectory(parent);
            var py = options.Python;
            py.Profile = options.Profile;
            py.KeepLineNumbers = options.Debug || py.KeepLineNumbers;
            py.IncludeSource = options.IncludeSource;
            log($"Python: {Path.GetFileName(entry)}");
            var result = await Task.Run(() => Code18Compiler.Compile(entry, output, py), ct).ConfigureAwait(false);
            result.Builder = "python";
            result.Language = "Python";
            result.Runtime = ContainerRuntimes.Python;
            return result;
        }

        if (builder is null)
        {
            var r = new CompileResult();
            r.Diagnostics.Add(new(DiagnosticSeverity.Error, $"No supported project was found in {root}. Open a source file or create a project from File > New Project."));
            return r;
        }

        // Native builds write straight into the output folder; packed builds stage in a temporary one.
        string staging = options.Pack
            ? Path.Combine(Path.GetTempPath(), "code18-build", Guid.NewGuid().ToString("N")[..12])
            : Path.GetFullPath(options.OutputDirectory ?? Path.Combine(root, "bin"));
        Directory.CreateDirectory(staging);
        var ctxResult = new CompileResult { Builder = builder.Id };
        var ctx = new BuildContext
        {
            Root = root,
            File = file,
            Options = options,
            Result = ctxResult,
            Log = log,
            Cancellation = ct,
            Staging = staging,
        };
        try
        {
            await builder.BuildAsync(ctx).ConfigureAwait(false);
            ctxResult.Language = ctx.Manifest.Language;
            ctxResult.Runtime = ctx.Manifest.Runtime;
            if (!ctxResult.Success) return Done(ctxResult, sw);
            if (!options.Pack)
            {
                var native = new CompileResult
                {
                    OutputPath = Path.Combine(staging, (ctx.Manifest.Entry ?? "").Replace('/', '\\')), AppDirectory = staging, Manifest = ctx.Manifest,
                    Builder = builder.Id, Language = ctx.Manifest.Language, Runtime = ctx.Manifest.Runtime,
                    CustomSummary = $"{ctx.Manifest.Language}: {ctx.Manifest.Entry} in {staging}",
                };
                native.Diagnostics.AddRange(ctxResult.Diagnostics);
                return Done(native, sw);
            }

            string outputPath = options.OutputPath ?? Path.Combine(options.OutputDirectory ?? root, ctx.Name + ContainerSpec.ExtensionFor(options.Profile));
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath))!);
            ctx.Manifest.Debug = options.Debug;
            var stats = await Task.Run(() => ContainerPacker.Pack(staging, outputPath, options.Profile, ctx.Manifest,
                sourceRoot: options.IncludeSource ? root : null), ct).ConfigureAwait(false);
            var final = new CompileResult
            {
                OutputPath = Path.GetFullPath(outputPath),
                Builder = builder.Id,
                Language = ctx.Manifest.Language,
                Runtime = ctx.Manifest.Runtime,
                FilesPacked = stats.Files,
                RawBytes = stats.RawBytes,
                ContainerBytes = stats.ContainerBytes,
            };
            final.Diagnostics.AddRange(ctxResult.Diagnostics);
            final.CustomSummary =
                $"{ctx.Manifest.Language}: {stats.Files} file(s), {stats.RawBytes:N0} B -> {stats.ContainerBytes:N0} B container " +
                $"({(stats.RawBytes == 0 ? 0 : 100.0 * stats.ContainerBytes / stats.RawBytes):0.#}%), runtime {ctx.Manifest.Runtime}";
            return Done(final, sw);
        }
        catch (OperationCanceledException)
        {
            ctxResult.Cancelled = true;
            return Done(ctxResult, sw);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ContainerFormatException or InvalidOperationException)
        {
            ctxResult.Diagnostics.Add(new(DiagnosticSeverity.Error, ex.Message));
            return Done(ctxResult, sw);
        }
        finally
        {
            try { if (options.Pack) Directory.Delete(staging, recursive: true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    private static CompileResult Done(CompileResult r, Stopwatch sw)
    {
        r.ElapsedMilliseconds = sw.Elapsed.TotalMilliseconds;
        if (r.CustomSummary is not null) r.CustomSummary += $" in {sw.Elapsed.TotalSeconds:0.0} s";
        return r;
    }
}
