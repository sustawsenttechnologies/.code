using System.Text;

namespace Code18.Compiler.Python;

/// <summary>Turns logical lines back into the smallest valid Python text (1-space indentation, minimal spacing).</summary>
public static class PyEmitter
{
    public static string Emit(IReadOnlyList<PyLogicalLine> lines, bool keepLineNumbers = false, int levelOffset = 0)
    {
        var sb = new StringBuilder(lines.Count * 24);
        int outLine = 1;
        bool first = true;
        foreach (var line in lines)
        {
            if (line.Tokens.Count == 0) continue;
            if (keepLineNumbers && !line.Synthetic)
            {
                if (!first) { sb.Append('\n'); outLine++; }
                while (outLine < line.StartLine) { sb.Append('\n'); outLine++; }
            }
            else if (!first)
            {
                sb.Append('\n');
                outLine++;
            }
            first = false;
            sb.Append(' ', Math.Max(0, line.Indent - levelOffset));
            AppendTokens(sb, line.Tokens, ref outLine);
        }
        sb.Append('\n');
        return sb.ToString();
    }

    public static void AppendTokens(StringBuilder sb, List<PyToken> tokens, ref int outLine)
    {
        PyToken prev = default;
        bool hasPrev = false;
        foreach (var t in tokens)
        {
            if (hasPrev && NeedsSpace(prev, t)) sb.Append(' ');
            sb.Append(t.Text);
            if (t.Type == PyTokenType.String)
                foreach (char c in t.Text) if (c == '\n') outLine++;
            prev = t;
            hasPrev = true;
        }
    }

    public static bool NeedsSpace(in PyToken prev, in PyToken next)
    {
        if (prev.IsWord && next.IsWord) return true;

        if (prev.IsWord && next.Type == PyTokenType.String)
        {
            // return + f"x" -> "returnf" (identifier); r + 'x' -> raw-string prefix.
            if (char.IsAsciiLetter(next.Text[0])) return true;
            string l = prev.Text.ToLowerInvariant();
            return prev.Type == PyTokenType.Number || (l.Length <= 2 && l.All(c => c is 'r' or 'b' or 'u' or 'f' or 't'));
        }
        if (prev.Type == PyTokenType.String && next.Type == PyTokenType.String)
        {
            // "" + "x" would read as the start of a triple-quoted string ("""x").
            string p = prev.Text.TrimStart('r', 'R', 'b', 'B', 'u', 'U', 'f', 'F', 't', 'T');
            return p.Length == 2 && next.Text[0] == p[0];
        }

        if (prev.Type == PyTokenType.Number && next.Type == PyTokenType.Op && next.Text[0] == '.') return true;
        if (prev.Type == PyTokenType.Op && next.Type == PyTokenType.Number && prev.Text[^1] == '.' && next.Text[0] != '.') return true;
        if (prev.Type == PyTokenType.Number && next.Type == PyTokenType.String) return true;

        if (prev.Type == PyTokenType.Op && next.Type == PyTokenType.Op)
        {
            // Would the two operators fuse into a different (longer) operator?
            string s = prev.Text + next.Text;
            return LongestOperatorPrefix(s) != prev.Text.Length;
        }
        return false;
    }

    private static int LongestOperatorPrefix(string s)
    {
        for (int len = Math.Min(3, s.Length); len > 0; len--)
            if (PyTokenizer.AllOperators.Contains(s[..len])) return len;
        return 0;
    }
}
