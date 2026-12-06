using System.Text;
using System.Text.RegularExpressions;

namespace Code18.Compiler.Python;

/// <summary>Reads Python source files honouring a UTF-8 BOM and PEP 263 coding declarations.</summary>
public static partial class PySource
{
    static PySource() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    public static string ReadFile(string path) => Decode(File.ReadAllBytes(path));

    public static string Decode(byte[] bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);

        // The declaration may only appear on line 1 or 2 (ASCII-compatible encodings only).
        int end = 0, newlines = 0;
        while (end < bytes.Length && end < 400 && newlines < 2)
            if (bytes[end++] == (byte)'\n') newlines++;
        string head = Encoding.Latin1.GetString(bytes, 0, end);
        foreach (string line in head.Split('\n'))
        {
            var m = CodingRegex().Match(line);
            if (!m.Success) continue;
            string name = m.Groups[1].Value.ToLowerInvariant().Replace('_', '-');
            if (name is "utf-8" or "utf8" or "utf-8-sig") break;
            try { return Encoding.GetEncoding(name switch { "latin-1" => "iso-8859-1", "euc-jp" => "euc-jp", _ => name }).GetString(bytes); }
            catch (ArgumentException) { break; }
        }
        return Encoding.UTF8.GetString(bytes);
    }

    [GeneratedRegex(@"^[ \t\f]*#.*?coding[:=][ \t]*([-\w.]+)")]
    private static partial Regex CodingRegex();
}
