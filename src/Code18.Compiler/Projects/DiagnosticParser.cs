using System.Text.RegularExpressions;

namespace Code18.Compiler.Projects;

/// <summary>
/// Turns compiler output lines into diagnostics. Covers the canonical MSBuild form (csc, fsc, vbc, cl, tsc) and the
/// GNU form (gcc, clang, rustc --message-format=short, go, zig, javac, kotlinc, dart), plus PHP's lint output.
/// </summary>
public static partial class DiagnosticParser
{
    // src\Program.cs(12,5): error CS0103: The name 'x' does not exist [C:\p\app.csproj]
    // main.cpp(7): error C2065: 'y': undeclared identifier
    [GeneratedRegex(@"^\s*(?<file>[^\s(][^(]*?)\((?<line>\d+)(?:,(?<col>\d+))?(?:,\d+,\d+)?\)\s*:\s*(?<sev>fatal error|error|warning)\s*(?<code>[A-Za-z]{1,4}\d+)?\s*:\s*(?<msg>.*?)(?:\s+\[[^\]]+\])?\s*$",
        RegexOptions.IgnoreCase)]
    private static partial Regex Canonical();

    // src/main.rs:2:5: error[E0425]: cannot find value `x`     main.go:5:2: undefined: x     Main.java:5: error: ';' expected
    [GeneratedRegex(@"^(?<file>(?:[A-Za-z]:)?[^:*?""<>|\s][^:*?""<>|]*?\.[A-Za-z0-9]+):(?<line>\d+):(?:(?<col>\d+):)?\s*(?:(?<sev>fatal error|error|warning|note|Error|Warning)(?:\[(?<code>[\w-]+)\])?\s*:)?\s*(?<msg>.+)$")]
    private static partial Regex Gnu();

    // PHP Parse error:  syntax error, unexpected token "}" in C:\p\index.php on line 3
    [GeneratedRegex(@"(?<sev>Parse error|Fatal error|Warning|Deprecated):\s*(?<msg>.+?) in (?<file>.+?) on line (?<line>\d+)", RegexOptions.IgnoreCase)]
    private static partial Regex Php();

    public static CompileDiagnostic? Parse(string line, string workingDirectory)
    {
        if (line.Length is < 6 or > 4000) return null;
        var m = Canonical().Match(line);
        if (!m.Success) m = Gnu().Match(line);
        if (!m.Success) m = Php().Match(line);
        if (!m.Success) return null;

        string file = m.Groups["file"].Value.Trim();
        if (file.StartsWith("file:///", StringComparison.OrdinalIgnoreCase)) file = new Uri(file).LocalPath;
        // Ignore matches that are not file references (URLs, "Compiling foo v1.0 (C:\x)", stack frames).
        if (file.Contains("://") || file.StartsWith("at ", StringComparison.Ordinal) || file.Contains("  ")) return null;
        try
        {
            if (!Path.IsPathRooted(file)) file = Path.GetFullPath(Path.Combine(workingDirectory, file));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException) { return null; }

        string sev = m.Groups["sev"].Value.ToLowerInvariant();
        var severity = sev switch
        {
            "warning" or "deprecated" => DiagnosticSeverity.Warning,
            "note" => DiagnosticSeverity.Info,
            _ => DiagnosticSeverity.Error,   // includes Go and Ruby, which print no severity for errors
        };
        if (sev.Length == 0 && m.Groups["msg"].Value.StartsWith("warning:", StringComparison.OrdinalIgnoreCase))
            severity = DiagnosticSeverity.Warning;
        int.TryParse(m.Groups["line"].Value, out int ln);
        int.TryParse(m.Groups["col"].Value, out int col);
        string code = m.Groups["code"].Value;
        return new CompileDiagnostic(severity, m.Groups["msg"].Value.Trim(), file, ln, col, code.Length == 0 ? null : code);
    }
}
