using Code18.Format;

namespace Code18.Compiler;

public sealed class CompileOptions
{
    public ContainerProfile Profile { get; set; } = ContainerProfile.Code18;

    /// <summary>Remove docstrings and other bare string statements (auto-disabled when __doc__ / click / typer / argparse-from-doc are used).</summary>
    public bool StripDocstrings { get; set; } = true;

    /// <summary>Drop unreachable project modules and unreferenced top-level functions.</summary>
    public bool TreeShake { get; set; } = true;

    /// <summary>Debug build: keep original line numbers (tracebacks point at real source lines). Disables function splitting.</summary>
    public bool KeepLineNumbers { get; set; }

    /// <summary>Store the project's source files in the container, so .code 18 can open it as a project again.</summary>
    public bool IncludeSource { get; set; } = true;

    /// <summary>Only .code18: top-level functions whose minified body is at least this large get their own lazily loaded section.</summary>
    public int MinSplitBytes { get; set; } = 64;

    /// <summary>Project root (module search root). Defaults to the entry file's directory.</summary>
    public string? ProjectRoot { get; set; }

    /// <summary>Extra project modules to always include (e.g. ones imported dynamically).</summary>
    public List<string> ForceInclude { get; } = [];

    public static readonly string[] DefaultExcludedDirectories =
    [
        ".git", ".hg", ".svn", ".vs", ".idea", ".vscode", "__pycache__", "venv", ".venv", "env", ".env",
        "node_modules", "bin", "obj", "build", "dist", "site-packages", ".mypy_cache", ".pytest_cache", ".tox",
    ];
}

public enum DiagnosticSeverity { Info, Warning, Error }

public sealed record CompileDiagnostic(DiagnosticSeverity Severity, string Message, string? File = null, int Line = 0, int Column = 0, string? Code = null)
{
    public override string ToString() =>
        File is null ? $"{Severity.ToString().ToLowerInvariant()}{(Code is null ? "" : " " + Code)}: {Message}"
                     : $"{File}({Line},{Column}): {Severity.ToString().ToLowerInvariant()}{(Code is null ? "" : " " + Code)}: {Message}";
}

public sealed class CompileResult
{
    public bool Success => !Cancelled && !Diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error);
    public bool Cancelled { get; set; }
    public string? OutputPath { get; init; }
    public List<CompileDiagnostic> Diagnostics { get; } = [];

    /// <summary>Native build: the folder holding the program's files and how to start it (no container).</summary>
    public string? AppDirectory { get; init; }
    public Code18.Format.ContainerManifest? Manifest { get; init; }

    /// <summary>Builder that produced the container ("python", "dotnet", "cargo", ...).</summary>
    public string? Builder { get; set; }
    public string? Language { get; set; }
    public string? Runtime { get; set; }

    /// <summary>Toolchain that has to be installed before this project can be built (set when it is missing).</summary>
    public string? MissingToolchain { get; set; }

    /// <summary>Files packed (application containers).</summary>
    public int FilesPacked { get; set; }
    public long RawBytes { get; set; }

    /// <summary>Set by non-Python builders; Python builds describe their slimming statistics instead.</summary>
    public string? CustomSummary { get; set; }
    public int ModulesIncluded { get; set; }
    public int ModulesDropped { get; set; }
    public int FunctionsRemoved { get; set; }
    public int FunctionsSplit { get; set; }
    public int DocstringsRemoved { get; set; }
    public long SourceBytes { get; set; }
    public long MinifiedBytes { get; set; }
    public long ContainerBytes { get; set; }
    public double ElapsedMilliseconds { get; set; }

    public string Summary => CustomSummary ??
        $"{ModulesIncluded} module(s), {FunctionsSplit} lazy function section(s), " +
        $"{FunctionsRemoved} unused function(s) and {ModulesDropped} unreachable module(s) removed; " +
        $"{SourceBytes:N0} B source -> {MinifiedBytes:N0} B minified -> {ContainerBytes:N0} B container " +
        $"({(SourceBytes == 0 ? 0 : 100.0 * ContainerBytes / SourceBytes):0.#}%) in {ElapsedMilliseconds:0.##} ms";
}
