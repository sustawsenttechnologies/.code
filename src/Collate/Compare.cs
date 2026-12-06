using System.IO;
using System.Text;

namespace Collate;

public enum RowKind { Same, Changed, Removed, Added }

/// <summary>One aligned line pair of a file comparison. A missing side has no number and no text.</summary>
public sealed record Row(int? LeftNo, string LeftText, int? RightNo, string RightText, RowKind Kind)
{
    public bool IsDifference => Kind != RowKind.Same;
}

public enum EntryState { Identical, Different, LeftOnly, RightOnly }

/// <summary>One file of a folder comparison (path relative to both folders).</summary>
public sealed record FolderEntry(string Path, EntryState State, long? LeftSize, long? RightSize, DateTime? LeftTime, DateTime? RightTime)
{
    public string StateText => Text.T("state." + State);
    public string LeftSizeText => Size(LeftSize);
    public string RightSizeText => Size(RightSize);
    public string LeftTimeText => LeftTime?.ToString("g") ?? "";
    public string RightTimeText => RightTime?.ToString("g") ?? "";
    private static string Size(long? b) => b is null ? "" : b < 1024 ? $"{b} B" : b < 1 << 20 ? $"{b / 1024.0:0.#} KB" : $"{b / 1048576.0:0.#} MB";
}

public static class Compare
{
    public const long MaxTextBytes = 64L << 20;

    /// <summary>True when the start of the file holds a NUL byte (not text).</summary>
    public static bool IsBinary(string path)
    {
        using var s = File.OpenRead(path);
        var buf = new byte[8192];
        int n = s.Read(buf, 0, buf.Length);
        return Array.IndexOf(buf, (byte)0, 0, n) >= 0;
    }

    public static string[] ReadLines(string path)
    {
        using var r = new StreamReader(path, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        string text = r.ReadToEnd().Replace("\r\n", "\n").Replace('\r', '\n');
        if (text.EndsWith('\n')) text = text[..^1];
        return text.Length == 0 ? [] : text.Split('\n');
    }

    /// <summary>Aligns two texts line by line (Myers' algorithm, linear space).</summary>
    public static List<Row> Lines(string[] left, string[] right, bool ignoreWhitespace)
    {
        var ids = new Dictionary<string, int>();
        int Id(string s) { if (ignoreWhitespace) s = string.Join(' ', s.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)); return ids.TryGetValue(s, out int v) ? v : ids[s] = ids.Count; }
        int[] a = left.Select(Id).ToArray(), b = right.Select(Id).ToArray();
        var removed = new bool[a.Length];
        var added = new bool[b.Length];
        Diff(a, 0, a.Length, b, 0, b.Length, removed, added);

        var rows = new List<Row>(Math.Max(a.Length, b.Length));
        int i = 0, j = 0;
        while (i < a.Length || j < b.Length)
        {
            if (i < a.Length && j < b.Length && !removed[i] && !added[j])
            {
                rows.Add(new Row(i + 1, left[i], j + 1, right[j], RowKind.Same));
                i++; j++;
                continue;
            }
            // A block of removed lines next to a block of added lines is shown as changed lines side by side.
            int i0 = i, j0 = j;
            while (i < a.Length && removed[i]) i++;
            while (j < b.Length && added[j]) j++;
            int pairs = Math.Min(i - i0, j - j0);
            for (int k = 0; k < Math.Max(i - i0, j - j0); k++)
            {
                if (k < pairs) rows.Add(new Row(i0 + k + 1, left[i0 + k], j0 + k + 1, right[j0 + k], RowKind.Changed));
                else if (i0 + k < i) rows.Add(new Row(i0 + k + 1, left[i0 + k], null, "", RowKind.Removed));
                else rows.Add(new Row(null, "", j0 + k + 1, right[j0 + k], RowKind.Added));
            }
        }
        return rows;
    }

    private static void Diff(int[] a, int aLo, int aHi, int[] b, int bLo, int bHi, bool[] removed, bool[] added)
    {
        while (aLo < aHi && bLo < bHi && a[aLo] == b[bLo]) { aLo++; bLo++; }
        while (aLo < aHi && bLo < bHi && a[aHi - 1] == b[bHi - 1]) { aHi--; bHi--; }
        if (aLo == aHi) { for (int j = bLo; j < bHi; j++) added[j] = true; return; }
        if (bLo == bHi) { for (int i = aLo; i < aHi; i++) removed[i] = true; return; }

        if (Split(a, aLo, aHi, b, bLo, bHi) is { } s)
        {
            Diff(a, aLo, aLo + s.X, b, bLo, bLo + s.Y, removed, added);
            Diff(a, aLo + s.X, aHi, b, bLo + s.Y, bHi, removed, added);
            return;
        }
        for (int i = aLo; i < aHi; i++) removed[i] = true;
        for (int j = bLo; j < bHi; j++) added[j] = true;
    }

    /// <summary>The middle snake of the shortest edit script: where to split the problem in two.</summary>
    private static (int X, int Y)? Split(int[] a, int aLo, int aHi, int[] b, int bLo, int bHi)
    {
        int n = aHi - aLo, m = bHi - bLo, max = (n + m + 1) / 2, off = max, len = 2 * max + 2;
        var v1 = new int[len];
        var v2 = new int[len];
        Array.Fill(v1, -1);
        Array.Fill(v2, -1);
        v1[off + 1] = 0;
        v2[off + 1] = 0;
        int delta = n - m;
        bool front = (delta & 1) != 0;
        int k1Start = 0, k1End = 0, k2Start = 0, k2End = 0;
        for (int d = 0; d < max; d++)
        {
            for (int k1 = -d + k1Start; k1 <= d - k1End; k1 += 2)
            {
                int o1 = off + k1;
                int x1 = k1 == -d || (k1 != d && v1[o1 - 1] < v1[o1 + 1]) ? v1[o1 + 1] : v1[o1 - 1] + 1;
                int y1 = x1 - k1;
                while (x1 < n && y1 < m && a[aLo + x1] == b[bLo + y1]) { x1++; y1++; }
                v1[o1] = x1;
                if (x1 > n) k1End += 2;
                else if (y1 > m) k1Start += 2;
                else if (front)
                {
                    int o2 = off + delta - k1;
                    if (o2 >= 0 && o2 < len && v2[o2] != -1 && x1 >= n - v2[o2]) return (x1, y1);
                }
            }
            for (int k2 = -d + k2Start; k2 <= d - k2End; k2 += 2)
            {
                int o2 = off + k2;
                int x2 = k2 == -d || (k2 != d && v2[o2 - 1] < v2[o2 + 1]) ? v2[o2 + 1] : v2[o2 - 1] + 1;
                int y2 = x2 - k2;
                while (x2 < n && y2 < m && a[aHi - x2 - 1] == b[bHi - y2 - 1]) { x2++; y2++; }
                v2[o2] = x2;
                if (x2 > n) k2End += 2;
                else if (y2 > m) k2Start += 2;
                else if (!front)
                {
                    int o1 = off + delta - k2;
                    if (o1 >= 0 && o1 < len && v1[o1] != -1)
                    {
                        int x1 = v1[o1], y1 = off + x1 - o1;
                        if (x1 >= n - x2) return (x1, y1);
                    }
                }
            }
        }
        return null;
    }

    /// <summary>Compares two folders recursively: by size first, then byte by byte.</summary>
    public static List<FolderEntry> Folders(string left, string right, CancellationToken ct)
    {
        static Dictionary<string, FileInfo> Scan(string root) =>
            new DirectoryInfo(root).EnumerateFiles("*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint })
                .ToDictionary(f => System.IO.Path.GetRelativePath(root, f.FullName), StringComparer.OrdinalIgnoreCase);
        var l = Scan(left);
        var r = Scan(right);
        var result = new List<FolderEntry>();
        foreach (string path in l.Keys.Union(r.Keys, StringComparer.OrdinalIgnoreCase).OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
        {
            ct.ThrowIfCancellationRequested();
            l.TryGetValue(path, out var lf);
            r.TryGetValue(path, out var rf);
            var state = lf is null ? EntryState.RightOnly : rf is null ? EntryState.LeftOnly
                      : SameBytes(lf, rf) ? EntryState.Identical : EntryState.Different;
            result.Add(new FolderEntry(path, state, lf?.Length, rf?.Length, lf?.LastWriteTime, rf?.LastWriteTime));
        }
        return result;
    }

    private static bool SameBytes(FileInfo a, FileInfo b)
    {
        if (a.Length != b.Length) return false;
        using var sa = a.OpenRead();
        using var sb = b.OpenRead();
        var ba = new byte[1 << 16];
        var bb = new byte[1 << 16];
        int n;
        while ((n = sa.Read(ba, 0, ba.Length)) > 0)
        {
            sb.ReadExactly(bb, 0, n);
            if (!ba.AsSpan(0, n).SequenceEqual(bb.AsSpan(0, n))) return false;
        }
        return true;
    }
}
