using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Code18.IDE.Services;

/// <summary>
/// A file as the editor shows it. Every file opens, whatever its extension: text in its own encoding, anything else
/// (and files too large to edit) as read-only text, because saving that text would destroy the file.
/// </summary>
/// <param name="CrLf">Lines end with CR LF; the editor works with LF and the file gets its own line ends back.</param>
/// <param name="Binary">Not a text file.</param>
/// <param name="Partial">Only the beginning is in <paramref name="Text"/>.</param>
public sealed record TextFile(string Text, Encoding Encoding, bool CrLf, bool Binary, bool Partial)
{
    /// <summary>Larger files are shown, not edited.</summary>
    public const long MaxEditable = 20 * 1024 * 1024;

    /// <summary>How much of a file that cannot be edited is shown.</summary>
    public const int Preview = 1024 * 1024;

    public static readonly Encoding Utf8 = new UTF8Encoding(false);

    public bool ReadOnly => Binary || Partial;

    public static TextFile Read(string path)
    {
        // Also files another program has open for writing (logs).
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        byte[] head = ReadUpTo(file, 8000);
        bool binary = LooksBinary(head);
        bool whole = file.Length <= (binary ? Preview : MaxEditable);
        byte[] bytes = [.. head, .. ReadUpTo(file, (int)(whole ? MaxEditable : Preview) - head.Length)];
        // The beginning of a text ends with a whole line, not inside a character.
        if (!whole && !binary && Array.LastIndexOf(bytes, (byte)'\n') is > 0 and var end) bytes = bytes[..(end + 1)];

        var (encoding, skip) = binary ? (Ansi, 0) : Detect(bytes);
        string text = encoding.GetString(bytes, skip, bytes.Length - skip);
        int lines = text.AsSpan().Count('\n');
        return new TextFile(text, encoding, lines > 0 && text.AsSpan().Count("\r\n") * 2 > lines, binary, !whole);
    }

    /// <summary>The bytes to save: the encoding and the line ends of the file, or UTF-8 when it cannot hold the text.</summary>
    public static byte[] Encode(string text, Encoding encoding, bool crLf)
    {
        if (crLf) text = text.Replace("\r\n", "\n").Replace("\n", "\r\n");
        byte[] bytes = encoding.GetBytes(text);
        if (encoding.GetString(bytes) != text) (encoding, bytes) = (Utf8, Utf8.GetBytes(text));
        return [.. encoding.GetPreamble(), .. bytes];
    }

    /// <summary>Text of a file's bytes: UTF-8 (with or without BOM), UTF-16 with BOM, otherwise the ANSI code page.</summary>
    public static string Decode(byte[] bytes)
    {
        var (encoding, skip) = Detect(bytes);
        return encoding.GetString(bytes, skip, bytes.Length - skip);
    }

    private static (Encoding Encoding, int Skip) Detect(byte[] bytes)
    {
        if (bytes is [0xEF, 0xBB, 0xBF, ..]) return (new UTF8Encoding(true), 3);
        if (bytes is [0xFF, 0xFE, ..]) return (Encoding.Unicode, 2);
        if (bytes is [0xFE, 0xFF, ..]) return (Encoding.BigEndianUnicode, 2);
        return (System.Text.Unicode.Utf8.IsValid(bytes) ? Utf8 : Ansi, 0);
    }

    /// <summary>A zero byte near the beginning, except in UTF-16 text.</summary>
    public static bool LooksBinary(ReadOnlySpan<byte> content) =>
        content is not ([0xFF, 0xFE, ..] or [0xFE, 0xFF, ..]) && content[..Math.Min(content.Length, 8000)].Contains((byte)0);

    private static Encoding Ansi { get; } = CodePagesEncodingProvider.Instance.GetEncoding((int)GetACP()) is { CodePage: not 65001 } acp ? acp : Encoding.Latin1;

    private static byte[] ReadUpTo(Stream stream, int count)
    {
        var buffer = new byte[(int)Math.Min(count, Math.Max(0, stream.Length - stream.Position))];
        return buffer[..stream.ReadAtLeast(buffer, buffer.Length, throwOnEndOfStream: false)];
    }

    [DllImport("kernel32.dll")]
    private static extern uint GetACP();
}
