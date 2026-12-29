using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Code18.Compiler.Projects;
using Code18.Toolchains;

namespace Code18.Cli;

/// <summary>A project found under a folder. <see cref="Skip"/> says why it makes no program (a library, a workspace).</summary>
internal sealed record FoundProject(string Root, string Name, string Builder, string? Skip);

/// <summary>Finding every project under a folder and building them at the same time (dotcode build --all).</summary>
internal static partial class ProjectSet
{
    /// <summary>Output, dependencies and version control: neither projects nor sources of one.</summary>
    private static readonly HashSet<string> OutputFolders = new(StringComparer.OrdinalIgnoreCase)
    {
        ".git", ".hg", ".svn", ".vs", ".idea", "bin", "obj", "target", "node_modules", "__pycache__", ".venv", "venv", ".zig-cache", "zig-cache",
        "zig-out", ".build", ".dart_tool", ".gradle", ".pytest_cache", ".mypy_cache", ".ruff_cache", ".tox", ".next", ".nuxt", "TestResults",
    };

    /// <summary>
    /// Every folder with a project file, and folders with sources that can be built without one (as the templates for
    /// Python and Zig make them) unless they are a part of another project.
    /// </summary>
    public static List<FoundProject> Find(string folder)
    {
        folder = Path.GetFullPath(folder);
        var found = new List<FoundProject>();
        var stack = new Stack<string>([folder]);
        while (stack.Count > 0)
        {
            string dir = stack.Pop();
            string[] dirs;
            bool project;
            try
            {
                dirs = Directory.GetDirectories(dir);
                project = ProjectCompiler.HasProjectFile(dir) || !found.Any(f => f.Skip != "workspace" && Inside(f.Root, dir)) && ProjectCompiler.HasBuildableSources(dir);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { continue; }
            // CMake: a CMakeLists.txt below another one is a part of that project.
            bool part = project && File.Exists(Path.Combine(dir, "CMakeLists.txt")) && found.Any(f => f.Builder == "cpp" && Inside(f.Root, dir));
            if (project && !part && ProjectCompiler.DetectBuilder(dir) is { } builder)
                found.Add(new(dir, dir == folder ? Path.GetFileName(Path.TrimEndingDirectorySeparator(dir)) : Path.GetRelativePath(folder, dir), builder, WhyNot(dir, builder)));
            foreach (string d in dirs.OrderByDescending(d => d, StringComparer.OrdinalIgnoreCase))
                if (!Workspace.Skip(d)) stack.Push(d);
        }
        return found;
    }

    private static bool Inside(string root, string dir) => dir.StartsWith(Path.TrimEndingDirectorySeparator(root) + "\\", StringComparison.OrdinalIgnoreCase);

    /// <summary>Projects that never make a program of their own; whatever is not certain is built.</summary>
    private static string? WhyNot(string root, string builder)
    {
        try
        {
            switch (builder)
            {
                case "dotnet":
                {
                    string text = File.ReadAllText(Directory.EnumerateFiles(root, "*.*proj").Where(p => Path.GetExtension(p).ToLowerInvariant() is ".csproj" or ".fsproj" or ".vbproj").Order().First());
                    if (text.Contains("Microsoft.NET.Test.Sdk", StringComparison.OrdinalIgnoreCase)) return "tests";
                    if (OutputType().Match(text) is { Success: true } type) return type.Groups[1].Value.Trim().Equals("Library", StringComparison.OrdinalIgnoreCase) ? "library" : null;
                    // Without OutputType the plain SDK makes a library, unless a Directory.Build.props above says otherwise.
                    return text.Contains("Sdk=\"Microsoft.NET.Sdk\"", StringComparison.OrdinalIgnoreCase)
                           && !Above(root, "Directory.Build.props").Any(f => OutputType().IsMatch(File.ReadAllText(f))) ? "library" : null;
                }
                case "cargo":
                {
                    string text = File.ReadAllText(Path.Combine(root, "Cargo.toml"));
                    if (!Regex.IsMatch(text, @"(?m)^\s*\[package\]")) return "workspace";
                    return File.Exists(Path.Combine(root, "src", "main.rs")) || Directory.Exists(Path.Combine(root, "src", "bin")) || Regex.IsMatch(text, @"(?m)^\s*\[\[bin\]\]") ? null : "library";
                }
                case "node" or "typescript" or "bun" when File.Exists(Path.Combine(root, "package.json")):
                    return Regex.IsMatch(File.ReadAllText(Path.Combine(root, "package.json")), "\"workspaces\"\\s*:") ? "workspace" : null;
                default: return null;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException) { return null; }
    }

    [GeneratedRegex(@"<OutputType>([^<]*)</OutputType>", RegexOptions.IgnoreCase)]
    private static partial Regex OutputType();

    private static IEnumerable<string> Above(string root, params string[] names)
    {
        for (var dir = Directory.GetParent(root); dir is not null; dir = dir.Parent)
            foreach (string name in names)
                if (Path.Combine(dir.FullName, name) is var file && File.Exists(file)) yield return file;
    }

    // ------------------------------------------------------------------ building

    public static int Build(string folder, Args a)
    {
        if (File.Exists(folder)) throw new UsageException("--all needs a folder.");
        if (a.Value("-o") is not null) throw new UsageException("-o cannot be used with --all: every project keeps its own output.");
        int jobs = a.Int("-j", Math.Clamp(Environment.ProcessorCount / 2, 1, 4), 1, 64);
        bool changedOnly = a.Has("--changed"), verbose = a.Has("-v");
        string[] options = [.. new[] { "--code", "--debug", "--no-source", "--native", "--no-shake", "--keep-docs" }.Where(a.Has), .. a.All("--include").SelectMany(m => new[] { "--include", m })];

        var projects = Find(folder);
        if (projects.Count == 0) return Out.Fail($"build: no project was found in {Path.GetFullPath(folder)}.");
        int width = projects.Max(p => p.Name.Length);
        string Label(FoundProject p) => $"{p.Name.PadRight(width)}  {ProjectCompiler.DescribeProject(p.Root) ?? p.Builder}";
        foreach (var p in projects.Where(p => p.Skip is not null)) Out.Mark(Mark.Skip, Label(p), p.Skip + ", makes no program");
        var work = projects.Where(p => p.Skip is null).ToList();
        if (a.Has("-n"))
        {
            foreach (var p in work) Out.Mark(Mark.Ok, Label(p), changedOnly && IsUnchanged(p, options) ? "unchanged" : "would be built");
            return 0;
        }

        var time = Stopwatch.StartNew();
        var gate = new object();
        int built = 0, failed = 0, unchanged = 0, running = 0;
        using var line = new LiveLine();
        void Show() { if (running > 0) line.Update($"  Building {running} of {work.Count - built - failed - unchanged} left ({built + failed + unchanged}/{work.Count} done)"); }

        // Projects that use files of others (ProjectReference, path = "../lib") would build the same dependency twice at
        // the same moment and fight over its output: those of one language are built one after another.
        var lanes = work.GroupBy(p => ReachesOutside(p.Root) ? p.Builder : p.Root).Select(g => g.ToList()).OrderByDescending(g => g.Count).ToList();
        Parallel.ForEach(System.Collections.Concurrent.Partitioner.Create(lanes, System.Collections.Concurrent.EnumerablePartitionerOptions.NoBuffering), new ParallelOptions { MaxDegreeOfParallelism = jobs }, lane =>
        {
            foreach (var p in lane)
            {
                if (changedOnly && IsUnchanged(p, options))
                {
                    lock (gate) { unchanged++; line.Print($"  - {Label(p)}  unchanged", ConsoleColor.DarkGray); Show(); }
                    continue;
                }
                lock (gate) { running++; Show(); }
                // The state is read before the build: a file saved while it runs is seen as a change next time.
                string? state = Fingerprint(p, options);
                var one = Stopwatch.StartNew();
                var (code, output) = BuildOne(p.Root, options, verbose);
                lock (gate)
                {
                    running--;
                    if (code == 0)
                    {
                        built++;
                        Remember(p, state);
                        line.Print($"  {ProgressBar.Ok} {Label(p)}  {Out.Duration(one.Elapsed)}", ConsoleColor.Green);
                        if (verbose) Print(output);
                    }
                    else
                    {
                        failed++;
                        line.Print($"  {ProgressBar.No} {Label(p)}  failed after {Out.Duration(one.Elapsed)}", ConsoleColor.Red);
                        Print(output);
                    }
                    Show();
                }
            }
        });
        line.Clear();
        var parts = new List<string> { $"{built} built" };
        if (unchanged > 0) parts.Add($"{unchanged} unchanged");
        if (failed > 0) parts.Add($"{failed} failed");
        Out.Line($"{string.Join(", ", parts)} in {Out.Duration(time.Elapsed)}.", failed > 0 ? ConsoleColor.Red : ConsoleColor.Green);
        return failed > 0 ? 1 : 0;
    }

    private static void Print(string output)
    {
        foreach (string l in output.Split('\n', StringSplitOptions.RemoveEmptyEntries)) Out.Line("      " + l.TrimEnd('\r'));
    }

    /// <summary>Every build is a dotcode of its own: compilers and their output never mix, and one that crashes stops only itself.</summary>
    private static (int Code, string Output) BuildOne(string root, string[] options, bool verbose)
    {
        var psi = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false, CreateNoWindow = false, RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = root, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
        foreach (string arg in new[] { "build", root }.Concat(options)) psi.ArgumentList.Add(arg);
        if (verbose) psi.ArgumentList.Add("-v");
        psi.Environment["DOTCODE_OUTPUT"] = "utf-8";
        using var p = Process.Start(psi)!;
        var output = new StringBuilder();
        void Add(string? s) { if (s is not null) lock (output) output.Append(s).Append('\n'); }
        p.OutputDataReceived += (_, e) => Add(e.Data);
        p.ErrorDataReceived += (_, e) => Add(e.Data);
        p.BeginOutputReadLine();
        p.BeginErrorReadLine();
        p.WaitForExit();
        return (p.ExitCode, output.ToString());
    }

    // ------------------------------------------------------------------ --changed

    // What a successful build was made from is kept in bin, which "dotcode clean" removes together with the programs.
    private static string StateFile(FoundProject p) => Path.Combine(p.Root, "bin", ".dotcode-build");

    private static bool IsUnchanged(FoundProject p, string[] options)
    {
        try
        {
            string file = StateFile(p);
            if (!File.Exists(file)) return false;
            string[] lines = File.ReadAllLines(file);
            return lines.Length > 1 && Fingerprint(p, options) is { } now && lines[0] == now && lines.Skip(1).SequenceEqual(Results(p));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    private static void Remember(FoundProject p, string? fingerprint)
    {
        try
        {
            var results = Results(p);
            if (File.Exists(StateFile(p))) File.Delete(StateFile(p));
            if (fingerprint is null || results.Count == 0) return;
            Directory.CreateDirectory(Path.GetDirectoryName(StateFile(p))!);
            File.WriteAllLines(StateFile(p), [fingerprint, .. results]);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>
    /// What a build left: the program next to the project and the files in bin, with size and time. A result that is gone
    /// or was replaced is built again.
    /// </summary>
    private static List<string> Results(FoundProject p)
    {
        var bin = new DirectoryInfo(Path.Combine(p.Root, "bin"));
        return new DirectoryInfo(p.Root).EnumerateFiles().Where(f => IsProgram(f.Name)).Concat(bin.Exists ? bin.EnumerateFiles("*", SearchOption.AllDirectories).Where(f => f.Name != ".dotcode-build") : [])
            .Select(f => $"{Path.GetRelativePath(p.Root, f.FullName)}|{f.Length}|{f.LastWriteTimeUtc.Ticks}").Order(StringComparer.Ordinal).ToList();
    }

    private static bool IsProgram(string name) => Path.GetExtension(name).ToLowerInvariant() is ".code18" or ".code";

    /// <summary>
    /// Everything the result of a build depends on: the files of the project, settings files above it, the versions of its
    /// tools, dotcode and the options. Null when files outside the project take part, because their changes cannot be
    /// seen here; such a project is always built.
    /// </summary>
    private static string? Fingerprint(FoundProject p, string[] options)
    {
        if (ReachesOutside(p.Root)) return null;
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        void Add(string s) => hash.AppendData(Encoding.UTF8.GetBytes(s + "\n"));
        void AddFile(string name, string path)
        {
            var info = new FileInfo(path);
            Add($"{name}|{info.Length}|{info.LastWriteTimeUtc.Ticks}");
        }
        Add($"{BuildTools.ProductVersion}|{File.GetLastWriteTimeUtc(typeof(ProjectSet).Assembly.Location).Ticks}|{string.Join(' ', options)}");
        foreach (string id in ProjectCompiler.ToolchainsFor(p.Builder, p.Root))
            if (ToolchainLocator.Find(id) is { } t) Add($"{t.Id}|{t.Version}|{t.Executable}|{File.GetLastWriteTimeUtc(t.Executable).Ticks}");
        foreach (string f in Sources(p.Root)) AddFile(Path.GetRelativePath(p.Root, f), f);
        foreach (string f in Above(p.Root, "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props", "global.json", "nuget.config", "Cargo.toml", "Cargo.lock",
                     @".cargo\config.toml", "rust-toolchain.toml", "go.work", "package.json", "package-lock.json", "pnpm-lock.yaml", "yarn.lock", "tsconfig.json", "tsconfig.base.json")) AddFile(f, f);
        return Convert.ToHexString(hash.GetHashAndReset());
    }

    private static IEnumerable<string> Sources(string root)
    {
        var stack = new Stack<string>([root]);
        while (stack.Count > 0)
        {
            string dir = stack.Pop();
            foreach (string f in Directory.EnumerateFiles(dir).Where(f => !IsProgram(f)).Order(StringComparer.OrdinalIgnoreCase)) yield return f;
            foreach (string d in Directory.EnumerateDirectories(dir).OrderDescending(StringComparer.OrdinalIgnoreCase))
                if (!OutputFolders.Contains(Path.GetFileName(d))) stack.Push(d);
        }
    }

    /// <summary>A source or project file of the project names a path that leads out of the project's folder.</summary>
    private static bool ReachesOutside(string root)
    {
        try
        {
            foreach (string f in Sources(root))
            {
                if (Workspace.LanguageOf(f) is null || new FileInfo(f).Length > 1024 * 1024) continue;
                int depth = Path.GetRelativePath(root, f).Count(c => c == '\\');
                foreach (Match m in Upwards().Matches(File.ReadAllText(f)))
                    if (m.Value.Count(c => c == '.') / 2 > depth) return true;
            }
            return false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return true; }
    }

    [GeneratedRegex(@"(?<![.\w])(?:\.\.[\\/])*\.\.(?=[\\/""'\s<;)]|$)")]
    private static partial Regex Upwards();
}
