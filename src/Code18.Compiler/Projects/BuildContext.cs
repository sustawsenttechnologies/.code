using Code18.Format;
using Code18.Toolchains;

namespace Code18.Compiler.Projects;

public sealed class BuildOptions
{
    public ContainerProfile Profile { get; set; } = ContainerProfile.Code18;

    /// <summary>
    /// False: a native build. The program stays as normal files (.exe, .dll, .js, .py ...) in
    /// <see cref="OutputDirectory"/>; Python runs from its sources. True: the files are also packed into a container.
    /// </summary>
    public bool Pack { get; set; } = true;

    /// <summary>Debug build: debug configuration / symbols where the language has them.</summary>
    public bool Debug { get; set; }

    /// <summary>Store the project's source files in the container (opened again as a project by .code 18).</summary>
    public bool IncludeSource { get; set; } = true;

    /// <summary>Output container; defaults to &lt;project folder&gt;\&lt;name&gt;.code18 (or next to the entry file for single files).</summary>
    public string? OutputPath { get; set; }

    /// <summary>When <see cref="OutputPath"/> is not set: folder for &lt;name&gt;.code18 (the IDE uses &lt;project&gt;\bin\&lt;configuration&gt;).</summary>
    public string? OutputDirectory { get; set; }

    /// <summary>Settings of the Python slimming pipeline.</summary>
    public CompileOptions Python { get; set; } = new();
}

/// <summary>State shared by a builder during one build.</summary>
public sealed class BuildContext
{
    public required string Root { get; init; }
    /// <summary>File the build was started from (the active editor document), if any.</summary>
    public string? File { get; init; }
    public required BuildOptions Options { get; init; }
    public required CompileResult Result { get; init; }
    public required Action<string> Log { get; init; }
    public CancellationToken Cancellation { get; init; }

    /// <summary>Empty folder the builder fills with the application files to pack.</summary>
    public required string Staging { get; init; }

    /// <summary>Manifest of the container; the builder sets runtime, entry, language and requirements.</summary>
    public ContainerManifest Manifest { get; } = new() { Compiler = Code18Compiler.CompilerVersion };

    public string Name => Manifest.Name ?? Path.GetFileName(Root.TrimEnd('\\', '/'));

    public void Error(string message, string? file = null, int line = 0, int column = 0) =>
        Result.Diagnostics.Add(new CompileDiagnostic(DiagnosticSeverity.Error, message, file, line, column));

    public void Info(string message) => Result.Diagnostics.Add(new CompileDiagnostic(DiagnosticSeverity.Info, message));

    /// <summary>The first installed toolchain of <paramref name="ids"/>; records an error naming the first one when none is.</summary>
    public InstalledToolchain? Require(params string[] ids)
    {
        if (ToolchainLocator.FindAny(ids) is { } t) return t;
        string id = ids[0];
        Result.MissingToolchain = id;
        string name = ToolchainCatalog.Get(id)?.Name ?? id;
        Error($"{name} is not installed. Install it from Tools > Languages and tools, then build again.");
        return null;
    }

    /// <summary>Runs a tool, echoes its output to the build log and collects diagnostics from it.</summary>
    public async Task<int> RunAsync(string exe, IEnumerable<string> args, string? workingDirectory = null,
        IReadOnlyDictionary<string, string>? environment = null, Func<string, CompileDiagnostic?>? parser = null)
    {
        string cwd = workingDirectory ?? Root;
        var argList = args.ToList();
        Log("> " + Path.GetFileName(exe) + " " + string.Join(' ', argList.Select(Quote)));
        var seen = new HashSet<string>();
        int code = await ToolRunner.RunAsync(exe, argList, cwd, environment, line =>
        {
            Log(line);
            var d = parser is null ? DiagnosticParser.Parse(line, cwd) : parser(line);
            // MSBuild prints each error twice (inline and in the summary); keep one.
            if (d is not null && seen.Add(d.ToString())) Result.Diagnostics.Add(d);
        }, Cancellation).ConfigureAwait(false);
        return code;
    }

    /// <summary>Records a generic error when a tool failed without printing a recognisable diagnostic.</summary>
    public void FailIfNoErrors(int exitCode, string tool)
    {
        if (exitCode != 0 && !Result.Diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error))
            Error($"{tool} exited with code {exitCode}. See the Output window for details.");
    }

    public static string Quote(string a) => a.Length == 0 || a.Any(char.IsWhiteSpace) ? "\"" + a + "\"" : a;

    /// <summary>Copies the project folder into the staging folder, skipping build output and tool folders.</summary>
    public void CopySources(string? from = null, ISet<string>? extraExcludes = null, ISet<string>? allow = null)
    {
        string src = from ?? Root;
        foreach (string file in ProjectFiles.Enumerate(src, extraExcludes, allow: allow))
        {
            string rel = Path.GetRelativePath(src, file);
            string dst = Path.Combine(Staging, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
            System.IO.File.Copy(file, dst, overwrite: true);
        }
    }
}

public static class ProjectFiles
{
    /// <summary>Folders that never belong in a container: VCS data, IDE state, build output and dependency caches.</summary>
    public static readonly HashSet<string> ExcludedDirectories = new(StringComparer.OrdinalIgnoreCase)
    {
        ".git", ".hg", ".svn", ".vs", ".vscode", ".idea", "__pycache__", ".venv", "venv", "node_modules", "bin", "obj",
        "target", "build", "out", "dist", "zig-out", ".zig-cache", "zig-cache", ".dart_tool", ".gradle", ".code18", ".build", ".swiftpm",
    };

    public static IEnumerable<string> Enumerate(string root, ISet<string>? extraExcludes = null, string pattern = "*", ISet<string>? allow = null)
    {
        var stack = new Stack<string>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            string dir = stack.Pop();
            IEnumerable<string> files, dirs;
            try
            {
                files = Directory.EnumerateFiles(dir, pattern).ToList();
                dirs = Directory.EnumerateDirectories(dir).ToList();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { continue; }
            foreach (string f in files)
            {
                string ext = Path.GetExtension(f);
                if (ext.Equals(".code", StringComparison.OrdinalIgnoreCase) || ext.Equals(".code18", StringComparison.OrdinalIgnoreCase)) continue;
                yield return f;
            }
            foreach (string d in dirs)
            {
                string leaf = Path.GetFileName(d);
                bool allowed = allow?.Contains(leaf) == true && dir == root;
                if (!allowed && (ExcludedDirectories.Contains(leaf) || extraExcludes?.Contains(leaf) == true)) continue;
                stack.Push(d);
            }
        }
    }

    public static IEnumerable<string> Sources(string root, params string[] extensions) =>
        Enumerate(root).Where(f => extensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase));
}
