using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Code18.IDE.Services;

/// <summary>
/// Converts the Markdown used by the instruction documents to HTML: headings, paragraphs, fenced code, lists
/// (nested by indentation), block quotes, tables, rules, inline code, emphasis, links and &lt;kbd&gt;.
/// </summary>
public static partial class Markdown
{
    public static string ToHtml(string markdown)
    {
        var lines = markdown.Replace("\r\n", "\n").Split('\n');
        var html = new StringBuilder();
        int i = 0;
        while (i < lines.Length)
        {
            string line = lines[i];
            string trimmed = line.Trim();

            if (trimmed.Length == 0) { i++; continue; }

            if (trimmed.StartsWith("```", StringComparison.Ordinal))
            {
                string lang = trimmed[3..].Trim();
                var code = new StringBuilder();
                i++;
                while (i < lines.Length && !lines[i].Trim().StartsWith("```", StringComparison.Ordinal))
                    code.Append(lines[i++]).Append('\n');
                i++;
                html.Append("<pre><code").Append(lang.Length > 0 ? $" class=\"lang-{Attr(lang)}\"" : "").Append('>')
                    .Append(WebUtility.HtmlEncode(code.ToString().TrimEnd('\n'))).Append("</code></pre>\n");
                continue;
            }

            if (Heading().Match(line) is { Success: true } h)
            {
                int level = h.Groups[1].Length;
                string text = h.Groups[2].Value.Trim();
                html.Append($"<h{level} id=\"{Slug(text)}\">{Inline(text)}</h{level}>\n");
                i++;
                continue;
            }

            if (trimmed is "---" or "***" or "___")
            {
                html.Append("<hr>\n");
                i++;
                continue;
            }

            if (trimmed.StartsWith('>'))
            {
                var quote = new List<string>();
                while (i < lines.Length && lines[i].TrimStart().StartsWith('>'))
                {
                    string q = lines[i].TrimStart()[1..];
                    quote.Add(q.StartsWith(' ') ? q[1..] : q);
                    i++;
                }
                string kind = quote.Count > 0 && NoteKind().Match(quote[0]) is { Success: true } nk ? nk.Groups[1].Value.ToLowerInvariant() : "note";
                html.Append($"<blockquote class=\"{kind}\">").Append(ToHtml(string.Join('\n', quote))).Append("</blockquote>\n");
                continue;
            }

            if (trimmed.StartsWith('|') && i + 1 < lines.Length && TableRule().IsMatch(lines[i + 1].Trim()))
            {
                var header = Cells(trimmed);
                if (header.All(string.IsNullOrWhiteSpace))
                {
                    // "| | |" header: a key/value table without column titles.
                    html.Append("<table class=\"facts\"><tbody>\n");
                }
                else
                {
                    html.Append("<table><thead><tr>");
                    foreach (string c in header) html.Append("<th>").Append(Inline(c)).Append("</th>");
                    html.Append("</tr></thead><tbody>\n");
                }
                i += 2;
                while (i < lines.Length && lines[i].Trim().StartsWith('|'))
                {
                    html.Append("<tr>");
                    foreach (string c in Cells(lines[i].Trim())) html.Append("<td>").Append(Inline(c)).Append("</td>");
                    html.Append("</tr>\n");
                    i++;
                }
                html.Append("</tbody></table>\n");
                continue;
            }

            if (ListItem().IsMatch(line))
            {
                i = List(lines, i, html);
                continue;
            }

            var paragraph = new List<string>();
            while (i < lines.Length && lines[i].Trim().Length > 0 && !StartsBlock(lines, i))
                paragraph.Add(lines[i++].Trim());
            html.Append("<p>").Append(Inline(string.Join(' ', paragraph))).Append("</p>\n");
        }
        return html.ToString();
    }

    private static bool StartsBlock(string[] lines, int i)
    {
        string t = lines[i].Trim();
        return t.StartsWith("```", StringComparison.Ordinal) || Heading().IsMatch(lines[i]) || t.StartsWith('>') || ListItem().IsMatch(lines[i])
               || t is "---" or "***" or "___" || (t.StartsWith('|') && i + 1 < lines.Length && TableRule().IsMatch(lines[i + 1].Trim()));
    }

    /// <summary>Renders a list starting at <paramref name="start"/>; returns the index after it.</summary>
    private static int List(string[] lines, int start, StringBuilder html)
    {
        var first = ListItem().Match(lines[start]);
        int indent = first.Groups[1].Length;
        bool ordered = char.IsDigit(first.Groups[2].Value[0]);
        html.Append(ordered ? "<ol>\n" : "<ul>\n");
        int i = start;
        while (i < lines.Length)
        {
            var m = ListItem().Match(lines[i]);
            if (!m.Success || m.Groups[1].Length != indent) break;
            var text = new StringBuilder(m.Groups[3].Value.Trim());
            i++;
            var nested = new StringBuilder();
            while (i < lines.Length)
            {
                string l = lines[i];
                if (l.Trim().Length == 0)
                {
                    // A blank line ends the list unless the next line continues it.
                    if (i + 1 < lines.Length && (Indent(lines[i + 1]) > indent || ListItem().Match(lines[i + 1]) is { Success: true } n && n.Groups[1].Length == indent))
                    {
                        i++;
                        continue;
                    }
                    break;
                }
                var sub = ListItem().Match(l);
                if (sub.Success && sub.Groups[1].Length > indent)
                {
                    i = List(lines, i, nested);
                    continue;
                }
                if (sub.Success || Indent(l) <= indent) break;
                if (l.Trim().StartsWith("```", StringComparison.Ordinal))
                {
                    // Code block inside a list item: gather it and render it as a block.
                    var block = new StringBuilder();
                    int codeIndent = Indent(l);
                    block.Append(l.Trim()).Append('\n');
                    i++;
                    while (i < lines.Length && !lines[i].Trim().StartsWith("```", StringComparison.Ordinal))
                    {
                        string c = lines[i++];
                        block.Append(c.Length >= codeIndent ? c[codeIndent..] : c.TrimStart()).Append('\n');
                    }
                    block.Append("```\n");
                    i++;
                    nested.Append(ToHtml(block.ToString()));
                    continue;
                }
                text.Append(' ').Append(l.Trim());
                i++;
            }
            html.Append("<li>").Append(Inline(text.ToString())).Append(nested).Append("</li>\n");
        }
        html.Append(ordered ? "</ol>\n" : "</ul>\n");
        return i;
    }

    private static int Indent(string line) => line.Length - line.TrimStart().Length;

    private static List<string> Cells(string row) =>
        row.Trim().Trim('|').Split('|').Select(c => c.Trim()).ToList();

    private static string Inline(string text)
    {
        // Code spans first, so nothing inside them is formatted.
        var spans = new List<string>();
        text = CodeSpan().Replace(text, m =>
        {
            spans.Add("<code>" + WebUtility.HtmlEncode(m.Groups[1].Value) + "</code>");
            return $"\u0001{spans.Count - 1}\u0001";
        });
        text = WebUtility.HtmlEncode(text);
        text = Kbd().Replace(text, "<kbd>$1</kbd>");
        text = Link().Replace(text, m =>
        {
            string url = WebUtility.HtmlDecode(m.Groups[2].Value);
            // Links to pages, places in the text and the editor's own topics; "javascript:" and the like stay text.
            if (!url.StartsWith('#') && !new[] { "https://", "http://", "code18:" }.Any(s => url.StartsWith(s, StringComparison.OrdinalIgnoreCase))) return m.Value;
            return $"<a href=\"{Attr(url)}\">{m.Groups[1].Value}</a>";
        });
        text = Bold().Replace(text, "<strong>$1</strong>");
        text = Italic().Replace(text, "<em>$1</em>");
        return Placeholder().Replace(text, m => spans[int.Parse(m.Groups[1].Value)]);
    }

    private static string Attr(string s) => WebUtility.HtmlEncode(s).Replace("\"", "&quot;");

    public static string Slug(string text) =>
        Regex.Replace(Regex.Replace(text.ToLowerInvariant(), @"[^\p{L}\p{Nd}\s-]", ""), @"\s+", "-").Trim('-');

    [GeneratedRegex(@"^(#{1,4})\s+(.+?)\s*#*\s*$")] private static partial Regex Heading();
    [GeneratedRegex(@"^(\s*)([-*]|\d+[.)])\s+(.*)$")] private static partial Regex ListItem();
    [GeneratedRegex(@"^\|?\s*:?-{3,}:?\s*(\|\s*:?-{3,}:?\s*)*\|?$")] private static partial Regex TableRule();
    [GeneratedRegex(@"^\*\*(Note|Tip|Important|Warning)\*\*", RegexOptions.IgnoreCase)] private static partial Regex NoteKind();
    [GeneratedRegex(@"`([^`]+)`")] private static partial Regex CodeSpan();
    [GeneratedRegex(@"&lt;kbd&gt;(.+?)&lt;/kbd&gt;")] private static partial Regex Kbd();
    [GeneratedRegex(@"\[([^\]]+)\]\(([^)\s]+)\)")] private static partial Regex Link();
    [GeneratedRegex(@"\*\*(.+?)\*\*")] private static partial Regex Bold();
    [GeneratedRegex(@"(?<![\w*])\*(?!\s)(.+?)(?<!\s)\*(?![\w*])")] private static partial Regex Italic();
    [GeneratedRegex("\u0001(\\d+)\u0001")] private static partial Regex Placeholder();
}
