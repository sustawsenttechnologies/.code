using System.IO;
using System.Text.RegularExpressions;
using Code18.Format;
using Code18.IDE.Models;

namespace Code18.IDE.Services;

/// <summary>
/// Finds the error message and source location in the standard error output of a program that failed:
/// Python tracebacks, .NET unhandled exceptions, Rust panics, Go panics, Node.js, Deno and Bun errors,
/// Java and Kotlin exceptions, PHP fatal errors, Ruby exceptions and Swift fatal errors.
/// </summary>
public static partial class RuntimeErrors
{
    public sealed record Found(string Message, string? File, int Line, int Column);

    public static Found? Parse(string stderr, string runtime)
    {
        if (string.IsNullOrWhiteSpace(stderr)) return null;
        var lines = stderr.Replace("\r\n", "\n").Split('\n');
        return runtime switch
        {
            ContainerRuntimes.Python => Python(stderr, lines),
            ContainerRuntimes.Dotnet => Dotnet(lines),
            ContainerRuntimes.Java => Java(lines),
            ContainerRuntimes.Php => Php(lines),
            ContainerRuntimes.Ruby => Ruby(lines),
            ContainerRuntimes.Node or ContainerRuntimes.Electron or ContainerRuntimes.Deno or ContainerRuntimes.Bun => Script(lines),
            _ => Native(lines),
        };
    }

    /// <summary>
    /// Maps a path inside the app cache or a build folder back to the project: the longest trailing part of
    /// the path that exists under the project folder wins.
    /// </summary>
    public static string? MapToProject(string? file, string? projectRoot)
    {
        if (file is null) return null;
        if (file.StartsWith("file:///", StringComparison.OrdinalIgnoreCase)) file = new Uri(file).LocalPath;
        file = file.Replace('/', Path.DirectorySeparatorChar);
        if (File.Exists(file) && (projectRoot is null || file.StartsWith(projectRoot, StringComparison.OrdinalIgnoreCase))) return file;
        if (projectRoot is null) return File.Exists(file) ? file : null;
        var parts = file.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
        for (int skip = 0; skip < parts.Length; skip++)
        {
            string candidate = Path.Combine(projectRoot, Path.Combine(parts[skip..]));
            if (File.Exists(candidate)) return candidate;
        }
        // Java stack frames carry only the file name.
        if (parts.Length == 1)
        {
            try
            {
                return Directory.EnumerateFiles(projectRoot, parts[0], SearchOption.AllDirectories)
                    .FirstOrDefault(f => !f.Contains(@"\bin\", StringComparison.OrdinalIgnoreCase) && !f.Contains(@"\node_modules\", StringComparison.OrdinalIgnoreCase));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        return File.Exists(file) ? file : null;
    }

    public static ErrorItem? ToErrorItem(string stderr, string runtime, string? language, string? projectRoot)
    {
        if (Parse(stderr, runtime) is not { } f) return null;
        return new ErrorItem
        {
            Severity = ErrorSeverity.Error,
            Description = f.Message,
            File = MapToProject(f.File, projectRoot),
            Line = f.Line,
            Column = f.Column,
            Source = language ?? runtime,
        };
    }

    // ------------------------------------------------------------------ languages

    private static Found? Python(string stderr, string[] lines)
    {
        var frame = PyFrame().Matches(stderr).Where(m => !m.Groups["f"].Value.Contains("c18boot_") && !m.Groups["f"].Value.StartsWith('<')).LastOrDefault();
        string? message = lines.Select(l => l.Trim()).LastOrDefault(l => PyException().IsMatch(l));
        return message is null ? null : new Found(message, frame?.Groups["f"].Value, frame is null ? 0 : int.Parse(frame.Groups["l"].Value), 0);
    }

    private static Found? Dotnet(string[] lines)
    {
        int start = Array.FindIndex(lines, l => l.StartsWith("Unhandled exception.", StringComparison.Ordinal));
        if (start < 0) return null;
        string message = lines[start]["Unhandled exception.".Length..].Trim();
        var frame = lines.Skip(start + 1).Select(l => DotnetFrame().Match(l)).FirstOrDefault(m => m.Success);
        return new Found(message, frame?.Groups["f"].Value, frame is null ? 0 : int.Parse(frame.Groups["l"].Value), 0);
    }

    private static Found? Java(string[] lines)
    {
        int start = Array.FindIndex(lines, l => l.StartsWith("Exception in thread", StringComparison.Ordinal) || l.StartsWith("Caused by:", StringComparison.Ordinal));
        if (start < 0) return null;
        string message = JavaHead().Replace(lines[start], "").Trim();
        var frame = lines.Skip(start + 1).Select(l => JavaFrame().Match(l)).FirstOrDefault(m => m.Success);
        return new Found(message, frame?.Groups["f"].Value, frame is null ? 0 : int.Parse(frame.Groups["l"].Value), 0);
    }

    private static Found? Php(string[] lines)
    {
        var m = lines.Select(l => PhpError().Match(l)).FirstOrDefault(x => x.Success);
        return m is null ? null : new Found(m.Groups["m"].Value.Trim(), m.Groups["f"].Value, int.Parse(m.Groups["l"].Value), 0);
    }

    private static Found? Ruby(string[] lines)
    {
        var m = lines.Select(l => RubyError().Match(l)).FirstOrDefault(x => x.Success);
        return m is null ? null : new Found(m.Groups["m"].Value.Trim(), m.Groups["f"].Value, int.Parse(m.Groups["l"].Value), 0);
    }

    private static Found? Script(string[] lines)
    {
        // Node.js: "C:\app\index.js:12" ... "TypeError: message"; Deno / Bun: "error: Uncaught ..." with "at file:///...:12:5".
        string? message = lines.Select(l => l.Trim()).FirstOrDefault(l => JsError().IsMatch(l));
        if (message is null) return null;
        message = Regex.Replace(message, @"^error:\s*(Uncaught\s*(\(in promise\)\s*)?)?", "", RegexOptions.IgnoreCase);
        var location = lines.Select(l => JsLocation().Match(l)).FirstOrDefault(m => m.Success && !m.Groups["f"].Value.Contains("node:", StringComparison.Ordinal));
        return new Found(message, location?.Groups["f"].Value,
            location is null ? 0 : int.Parse(location.Groups["l"].Value),
            location is { Groups: var g } && g["c"].Success ? int.Parse(g["c"].Value) : 0);
    }

    private static Found? Native(string[] lines)
    {
        // Rust: "thread 'main' panicked at src\main.rs:4:5:" followed by the message.
        int rust = Array.FindIndex(lines, l => RustPanic().IsMatch(l));
        if (rust >= 0)
        {
            var m = RustPanic().Match(lines[rust]);
            string message = m.Groups["m"].Success && m.Groups["m"].Value.Length > 0 ? m.Groups["m"].Value
                : rust + 1 < lines.Length ? lines[rust + 1].Trim() : "panic";
            return new Found(message, m.Groups["f"].Value, int.Parse(m.Groups["l"].Value), int.Parse(m.Groups["c"].Value));
        }
        // Go: "panic: message" ... "\tC:/p/main.go:12 +0x1d"
        int go = Array.FindIndex(lines, l => l.StartsWith("panic: ", StringComparison.Ordinal));
        if (go >= 0)
        {
            var frame = lines.Skip(go).Select(l => GoFrame().Match(l)).FirstOrDefault(m => m.Success && !m.Groups["f"].Value.Contains("/src/runtime/"));
            return new Found(lines[go][7..].Trim(), frame?.Groups["f"].Value, frame is null ? 0 : int.Parse(frame.Groups["l"].Value), 0);
        }
        // Swift: "Swift/Array.swift:695: Fatal error: Index out of range", then a backtrace whose first frame in a
        // project file reads "... main + 384 in app.exe at C:\p\main.swift:4:12".
        int swift = Array.FindIndex(lines, l => SwiftFatal().IsMatch(l));
        if (swift >= 0)
        {
            var m = SwiftFatal().Match(lines[swift]);
            string message = m.Groups["m"].Value.Trim();
            var frame = SwiftFrames(lines.Skip(swift)).Select(l => SwiftFrame().Match(l)).FirstOrDefault(f => f.Success);
            if (frame is not null)
                return new Found(message, frame.Groups["f"].Value, int.Parse(frame.Groups["l"].Value), int.Parse(frame.Groups["c"].Value));
            // Without a backtrace the fatal error line itself may name the file ("app/main.swift:1"), but not the
            // standard library ("Swift/Array.swift").
            string file = m.Groups["f"].Value;
            return file.StartsWith("Swift/", StringComparison.Ordinal) ? new Found(message, null, 0, 0)
                : new Found(message, file, int.Parse(m.Groups["l"].Value), 0);
        }
        return null;
    }

    /// <summary>
    /// The frames of a Swift backtrace, one per item. The backtracer wraps long frames at the console width, so a
    /// line that does not start a new frame ("12 [ra] 0x...") continues the previous one.
    /// </summary>
    private static IEnumerable<string> SwiftFrames(IEnumerable<string> lines)
    {
        string? frame = null;
        foreach (string raw in lines)
        {
            string line = raw.TrimEnd('\r');
            if (SwiftFrameStart().IsMatch(line) || line.Length == 0 || line.StartsWith("***", StringComparison.Ordinal))
            {
                if (frame is not null) yield return frame;
                frame = line;
            }
            else frame = frame is null ? line : frame + line;
        }
        if (frame is not null) yield return frame;
    }

    [GeneratedRegex("File \"(?<f>[^\"]+)\", line (?<l>\\d+)")] private static partial Regex PyFrame();
    [GeneratedRegex(@"^[A-Za-z_][\w.]*(Error|Exception|Exit|Interrupt|Warning)\b")] private static partial Regex PyException();
    [GeneratedRegex(@"\sin (?<f>.+):line (?<l>\d+)\s*$")] private static partial Regex DotnetFrame();
    [GeneratedRegex(@"^(Exception in thread ""[^""]*""|Caused by:)")] private static partial Regex JavaHead();
    [GeneratedRegex(@"\bat .+\((?<f>[\w$]+\.(java|kt)):(?<l>\d+)\)")] private static partial Regex JavaFrame();
    [GeneratedRegex(@"(PHP )?(Fatal error|Parse error|Warning):\s+(?<m>.+?) in (?<f>.+?)(:| on line )(?<l>\d+)")] private static partial Regex PhpError();
    [GeneratedRegex(@"^(?<f>(?:[A-Za-z]:)?[^:]+\.rb):(?<l>\d+):in .+?: (?<m>.+)$")] private static partial Regex RubyError();
    [GeneratedRegex(@"^(error:\s*)?(Uncaught\s*)?(\(in promise\)\s*)?[A-Z]\w*(Error|Exception)\b|^error: ")] private static partial Regex JsError();
    [GeneratedRegex(@"(?<f>(?:file:///)?[A-Za-z]:[\\/][^:()]+?\.(?:[cm]?js|[cm]?ts|tsx|jsx)):(?<l>\d+)(?::(?<c>\d+))?")] private static partial Regex JsLocation();
    [GeneratedRegex(@"panicked at (?<f>[^:]+(?::\\[^:]+)?):(?<l>\d+):(?<c>\d+):?\s*(?<m>.*)$")] private static partial Regex RustPanic();
    [GeneratedRegex(@"^\s+(?<f>(?:[A-Za-z]:)?[^\s:]+\.go):(?<l>\d+)")] private static partial Regex GoFrame();
    [GeneratedRegex(@"^(?<f>[^:]+\.swift):(?<l>\d+): Fatal error: ?(?<m>.*)$")] private static partial Regex SwiftFatal();
    [GeneratedRegex(@"^\d+\s+(\[\w+\]\s+)?0x[0-9a-fA-F]+\s")] private static partial Regex SwiftFrameStart();
    [GeneratedRegex(@" at (?<f>(?:[A-Za-z]:)?[^:*?""<>|]+\.swift):(?<l>\d+):(?<c>\d+)\s*$")] private static partial Regex SwiftFrame();
}
