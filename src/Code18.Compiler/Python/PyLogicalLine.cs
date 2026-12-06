namespace Code18.Compiler.Python;

/// <summary>One Python logical line (a statement or compound-statement header) with its block level.</summary>
public sealed class PyLogicalLine(int indent, List<PyToken> tokens)
{
    public int Indent { get; set; } = indent;
    public List<PyToken> Tokens { get; } = tokens;
    public int StartLine => Tokens.Count > 0 ? Tokens[0].Line : 0;
    public bool Synthetic { get; init; }

    public PyToken First => Tokens[0];
    public PyToken Last => Tokens[^1];
    public bool EndsWithColon => Tokens.Count > 0 && Last.Is(":");

    public bool StartsWithKeyword(string kw) => Tokens.Count > 0 && Tokens[0].IsName(kw);

    public bool IsDecorator => Tokens.Count > 0 && Tokens[0].Is("@");

    /// <summary>"def name" or "async def name" at the start of the line; returns the function name.</summary>
    public string? DefName
    {
        get
        {
            int i = 0;
            if (Tokens.Count > 2 && Tokens[0].IsName("async")) i = 1;
            if (Tokens.Count > i + 1 && Tokens[i].IsName("def") && Tokens[i + 1].Type == PyTokenType.Name)
                return Tokens[i + 1].Text;
            return null;
        }
    }

    /// <summary>A statement made only of (implicitly concatenated) plain string literals: a docstring or a no-op.</summary>
    public bool IsBareStringStatement
    {
        get
        {
            if (Tokens.Count == 0) return false;
            foreach (var t in Tokens)
            {
                if (t.Type != PyTokenType.String) return false;
                int q = t.Text.IndexOfAny(['\'', '"']);
                string prefix = t.Text[..q].ToLowerInvariant();
                if (prefix.Contains('f') || prefix.Contains('t')) return false; // f-strings may have side effects
            }
            return true;
        }
    }

    public static List<PyLogicalLine> Split(List<PyToken> tokens)
    {
        var lines = new List<PyLogicalLine>();
        int level = 0;
        var current = new List<PyToken>();
        foreach (var t in tokens)
        {
            switch (t.Type)
            {
                case PyTokenType.Indent:
                    level++;
                    break;
                case PyTokenType.Dedent:
                    level--;
                    break;
                case PyTokenType.Newline:
                case PyTokenType.EndMarker:
                    if (current.Count > 0)
                    {
                        lines.Add(new PyLogicalLine(level, current));
                        current = [];
                    }
                    break;
                default:
                    current.Add(t);
                    break;
            }
        }
        if (current.Count > 0) lines.Add(new PyLogicalLine(level, current));
        return lines;
    }
}
