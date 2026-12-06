using System.Text.RegularExpressions;

namespace Code18.Compiler.Python;

/// <summary>A top-level function definition: line range [Start, End) in the module's logical lines.</summary>
public sealed class PyTopLevelDef
{
    public required string Name { get; init; }
    public required int Start { get; init; }
    public required int End { get; init; }
    public required bool Decorated { get; init; }
    public required bool SimpleSignature { get; init; }
    public bool Keep { get; set; }
    public bool NoSplit { get; set; }
    public bool Removed { get; set; }
}

public sealed record PyImport(string Module, int Level, IReadOnlyList<string> Names);

/// <summary>Parsed project module: tokens, logical lines and the facts the compiler needs.</summary>
public sealed partial class PyModuleInfo
{
    public required string Name { get; init; }
    public required string FilePath { get; init; }
    public required string RelativePath { get; init; }
    public required bool IsPackage { get; init; }
    public required long SourceBytes { get; init; }
    public required List<PyLogicalLine> Lines { get; init; }
    public required Dictionary<int, string> Comments { get; init; }

    public List<PyImport> Imports { get; } = [];
    public List<PyTopLevelDef> Defs { get; } = [];
    public List<string> StringLiterals { get; } = [];
    public HashSet<string> NamesUsed { get; } = new(StringComparer.Ordinal);
    public bool HasFutureImport { get; private set; }
    public bool UsesReflection { get; private set; }
    public bool NoShakePragma { get; private set; }

    public static PyModuleInfo Parse(string name, string filePath, string relativePath, bool isPackage, string source)
    {
        string normalized = source.Replace("\r\n", "\n").Replace('\r', '\n');
        var tokens = PyTokenizer.Tokenize(normalized, out var comments);
        var lines = PyLogicalLine.Split(tokens);
        var info = new PyModuleInfo
        {
            Name = name,
            FilePath = filePath,
            RelativePath = relativePath,
            IsPackage = isPackage,
            SourceBytes = System.Text.Encoding.UTF8.GetByteCount(source),
            Lines = lines,
            Comments = comments,
        };
        info.Analyze();
        return info;
    }

    private static readonly HashSet<string> ReflectionNames =
        ["globals", "vars", "locals", "__getattr__", "__dir__", "dir", "__dict__", "eval", "exec"];

    private void Analyze()
    {
        foreach (var c in Comments.Values)
            if (PragmaRegex().IsMatch(c) && c.Contains("no-shake", StringComparison.OrdinalIgnoreCase))
                NoShakePragma = true;

        for (int li = 0; li < Lines.Count; li++)
        {
            var toks = Lines[li].Tokens;
            for (int i = 0; i < toks.Count; i++)
            {
                var t = toks[i];
                if (t.Type == PyTokenType.Name)
                {
                    NamesUsed.Add(t.Text);
                    if (ReflectionNames.Contains(t.Text)) UsesReflection = true;
                    bool stmtStart = i == 0 || toks[i - 1].Is(";") || toks[i - 1].Is(":");
                    if (stmtStart && t.Text == "import") ParseImport(toks, i + 1);
                    else if (stmtStart && t.Text == "from") ParseFromImport(toks, i + 1);
                }
                else if (t.Type == PyTokenType.String)
                {
                    StringLiterals.Add(StringContent(t.Text));
                }
            }
        }

        // Top-level function definitions.
        for (int li = 0; li < Lines.Count; li++)
        {
            var line = Lines[li];
            if (line.Indent != 0) continue;
            string? def = line.DefName;
            if (def is null) continue;
            int end = li + 1;
            while (end < Lines.Count && Lines[end].Indent > 0) end++;
            bool decorated = li > 0 && Lines[li - 1].Indent == 0 && Lines[li - 1].IsDecorator;
            var d = new PyTopLevelDef
            {
                Name = def,
                Start = li,
                End = end,
                Decorated = decorated,
                SimpleSignature = HasSimpleSignature(line),
            };
            if (HasPragma(line.StartLine, "keep") || HasPragma(line.StartLine - 1, "keep")) d.Keep = true;
            if (HasPragma(line.StartLine, "no-split") || HasPragma(line.StartLine - 1, "no-split")) d.NoSplit = true;
            Defs.Add(d);
        }

        // Names defined more than once at top level are never split or removed.
        foreach (var dup in Defs.GroupBy(d => d.Name).Where(g => g.Count() > 1).SelectMany(g => g))
        {
            dup.Keep = true;
            dup.NoSplit = true;
        }
    }

    private bool HasPragma(int line, string word) =>
        Comments.TryGetValue(line, out var c) && PragmaRegex().IsMatch(c) && c.Contains(word, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// True when evaluating the "def" header has no observable effect: no default values or annotations that
    /// reference names (they are evaluated at definition time, so deferring the definition could change them).
    /// </summary>
    private static bool HasSimpleSignature(PyLogicalLine line)
    {
        var t = line.Tokens;
        int i = 0;
        while (i < t.Count && !t[i].Is("(")) i++;
        int depth = 0;
        bool inValue = false;
        for (; i < t.Count; i++)
        {
            var tok = t[i];
            if (tok.Type == PyTokenType.Op)
            {
                switch (tok.Text)
                {
                    case "(" or "[" or "{": depth++; break;
                    case ")" or "]" or "}": depth--; break;
                    case "," when depth == 1: inValue = false; break;
                    case "=" or ":" when depth == 1: inValue = true; break;
                    case "->" when depth == 0: inValue = true; break;
                    case ":" when depth == 0: return true; // end of header
                }
                continue;
            }
            if (inValue && tok.Type == PyTokenType.Name && tok.Text is not ("True" or "False" or "None"))
                return false;
            if (inValue && tok.Type == PyTokenType.String && tok.Text.TrimStart('r', 'R', 'b', 'B', 'u', 'U').StartsWith('f'))
                return false;
        }
        return true;
    }

    private void ParseImport(List<PyToken> t, int i)
    {
        // import a.b.c [as x], d
        while (i < t.Count)
        {
            var (name, next) = ReadDotted(t, i);
            if (name.Length == 0) return;
            Imports.Add(new PyImport(name, 0, []));
            i = next;
            if (i < t.Count && t[i].IsName("as")) i += 2;
            if (i < t.Count && t[i].Is(",")) { i++; continue; }
            return;
        }
    }

    private void ParseFromImport(List<PyToken> t, int i)
    {
        int level = 0;
        while (i < t.Count && t[i].Type == PyTokenType.Op && (t[i].Text == "." || t[i].Text == "..."))
        {
            level += t[i].Text.Length;
            i++;
        }
        var (module, next) = ReadDotted(t, i);
        i = next;
        if (i >= t.Count || !t[i].IsName("import")) return;
        if (module == "__future__") HasFutureImport = true;
        i++;
        var names = new List<string>();
        for (; i < t.Count; i++)
        {
            if (t[i].Is(";")) break;
            if (t[i].Type == PyTokenType.Name && t[i].Text != "as" && !(i > 0 && t[i - 1].IsName("as")))
                names.Add(t[i].Text);
            if (t[i].Is("*")) names.Add("*");
        }
        Imports.Add(new PyImport(module, level, names));
    }

    private static (string Name, int Next) ReadDotted(List<PyToken> t, int i)
    {
        var parts = new List<string>();
        while (i < t.Count && t[i].Type == PyTokenType.Name && t[i].Text != "import")
        {
            parts.Add(t[i].Text);
            i++;
            if (i < t.Count && t[i].Is(".")) { i++; continue; }
            break;
        }
        return (string.Join('.', parts), i);
    }

    /// <summary>Best-effort literal content of a string token (prefix and quotes removed, escapes kept).</summary>
    public static string StringContent(string token)
    {
        int q = token.IndexOfAny(['\'', '"']);
        if (q < 0) return token;
        string body = token[q..];
        int quoteLen = body.Length >= 6 && (body.StartsWith("\"\"\"") || body.StartsWith("'''")) ? 3 : 1;
        return body.Length >= 2 * quoteLen ? body[quoteLen..^quoteLen] : "";
    }

    [GeneratedRegex(@"#\s*c18\s*:", RegexOptions.IgnoreCase)]
    private static partial Regex PragmaRegex();
}
