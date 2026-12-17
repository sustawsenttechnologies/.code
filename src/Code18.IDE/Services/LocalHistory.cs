using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Code18.IDE.Services;

/// <summary>One stored version of a file.</summary>
/// <param name="Added">Lines added against the version before it (-1: not counted yet).</param>
/// <param name="Removed">Lines removed against the version before it (-1: not counted yet).</param>
/// <param name="Label">Name given by the user; named versions are never removed by the clean-up.</param>
public sealed record HistoryEntry(string Id, DateTime Time, string Kind, long Size, string Sha256, int Lines,
    int Added = -1, int Removed = -1, string? Label = null)
{
    /// <summary>Saved from .code 18.</summary>
    public const string Saved = "saved";
    /// <summary>The file changed outside .code 18 (seen when it was opened or saved over).</summary>
    public const string External = "external";
    /// <summary>The state just before an older version was restored.</summary>
    public const string BeforeRestore = "restore";
    /// <summary>The first state of the file that .code 18 saw.</summary>
    public const string Original = "original";
}

/// <summary>A file that is gone from the disk but still has versions in the history.</summary>
public sealed record DeletedFile(string Path, HistoryEntry Newest, int Versions);

/// <summary>
/// Local History: every save keeps the version of the file, on this computer only, in
/// %LOCALAPPDATA%\code18\History\&lt;key&gt;\ (index.json + one gzip file per version). Versions older than the
/// chosen number of days are removed, and the oldest ones go first when the store grows past its size limit;
/// versions with a name stay.
/// </summary>
/// <remarks>
/// Writes go through one queue, so versions are kept in the order the saves happened, and every change of an index
/// holds a lock shared by all running copies of .code 18.
/// </remarks>
public static class LocalHistory
{
    public static readonly string Root =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "code18", "History");

    /// <summary>Files larger than this (and binary files) are not kept.</summary>
    public const long MaxFileSize = 5 * 1024 * 1024;

    public static bool Enabled { get; set; } = true;
    public static int KeepDays { get; set; } = 30;
    public static int MaxMegabytes { get; set; } = 250;

    private static readonly object Gate = new();
    private static readonly Mutex Shared = new(false, @"Local\code18.LocalHistory");
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    private static readonly object QueueGate = new();
    private static Task _queue = Task.CompletedTask;
    private static DateTime _lastPrune = DateTime.MinValue;

    private sealed class Index
    {
        public string Path { get; set; } = "";
        public List<HistoryEntry> Entries { get; set; } = [];
    }

    public static string FolderFor(string path)
    {
        string key = System.IO.Path.GetFullPath(path).ToLowerInvariant();
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(key));
        return System.IO.Path.Combine(Root, Convert.ToHexString(hash, 0, 10).ToLowerInvariant());
    }

    // ================================================================== queue (keeps the order of saves)

    /// <summary>Keeps a version in the background, after every version queued before it.</summary>
    public static Task<bool> RecordAsync(string path, byte[] content, string kind, TimeSpan mergeWithin = default) =>
        Enqueue(() => Record(path, content, kind, mergeWithin));

    /// <summary>Keeps the file as it is on disk now, after every version queued before it.</summary>
    public static Task<bool> RecordFromDiskAsync(string path, string kind) => Enqueue(() => RecordFromDisk(path, kind));

    /// <summary>Gives a file saved under a new name the history of the file it was saved from.</summary>
    public static Task<bool> CopyHistoryAsync(string from, string to) => Enqueue(() => CopyHistory(from, to));

    private static Task<T> Enqueue<T>(Func<T> work)
    {
        lock (QueueGate)
        {
            var task = _queue.ContinueWith(_ => work(), CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
            _queue = task;
            return task;
        }
    }

    // ================================================================== recording

    /// <summary>Keeps <paramref name="content"/> as a version of <paramref name="path"/> unless it equals the newest one.</summary>
    /// <param name="mergeWithin">When the newest version was also saved by .code 18 less than this long ago, it is replaced instead of adding one (Auto Save).</param>
    public static bool Record(string path, byte[] content, string kind, TimeSpan mergeWithin = default)
    {
        if (!Enabled || content.LongLength > MaxFileSize || LooksBinary(content)) return false;
        string sha = Convert.ToHexString(SHA256.HashData(content));
        bool added;
        try
        {
            added = Locked(() =>
            {
                string folder = FolderFor(path);
                var index = ReadIndex(folder) ?? new Index();
                index.Path = System.IO.Path.GetFullPath(path);
                if (index.Entries.LastOrDefault() is { } last && last.Sha256 == sha) return false;
                // The first version kept of a file is the state .code 18 found it in.
                if (kind == HistoryEntry.External && index.Entries.Count == 0) kind = HistoryEntry.Original;

                Directory.CreateDirectory(folder);
                var now = DateTime.Now;
                if (mergeWithin > TimeSpan.Zero && kind == HistoryEntry.Saved && index.Entries.Count > 1
                    && index.Entries[^1] is { Kind: HistoryEntry.Saved, Label: null } recent && now - recent.Time < mergeWithin)
                {
                    index.Entries.RemoveAt(index.Entries.Count - 1);
                    TryDelete(System.IO.Path.Combine(folder, recent.Id + ".gz"));
                }

                // Lines added and removed against the version before, counted once here instead of at every look.
                int plus = -1, minus = -1;
                if (index.Entries.LastOrDefault() is { } previous)
                {
                    try { (plus, minus) = LineDiff.Count(Decode(ReadFile(folder, previous.Id)), Decode(content)); }
                    catch (Exception ex) when (ex is IOException or InvalidDataException) { }
                }

                string id = now.ToString("yyyyMMdd-HHmmss-fff");
                while (index.Entries.Any(e => e.Id == id)) id += "x";
                using (var file = File.Create(System.IO.Path.Combine(folder, id + ".gz")))
                using (var gz = new GZipStream(file, CompressionLevel.SmallestSize))
                    gz.Write(content);
                index.Entries.Add(new HistoryEntry(id, now, kind, content.LongLength, sha, CountLines(content), plus, minus));
                WriteIndex(folder, index);
                return true;
            });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }

        // The clean-up also runs while .code 18 stays open for days, at most every half hour.
        if (added && DateTime.UtcNow - _lastPrune > TimeSpan.FromMinutes(30)) Prune();
        return added;
    }

    /// <summary>Records the file as it is on disk now (used when it is opened and before .code 18 overwrites it).</summary>
    public static bool RecordFromDisk(string path, string kind)
    {
        try
        {
            var info = new FileInfo(path);
            if (!info.Exists || info.Length > MaxFileSize) return false;
            return Record(path, File.ReadAllBytes(path), kind);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    /// <summary>Copies the versions of <paramref name="from"/> to <paramref name="to"/> when <paramref name="to"/> has none yet.</summary>
    public static bool CopyHistory(string from, string to)
    {
        if (!Enabled || string.Equals(System.IO.Path.GetFullPath(from), System.IO.Path.GetFullPath(to), StringComparison.OrdinalIgnoreCase)) return false;
        try
        {
            return Locked(() =>
            {
                string source = FolderFor(from), target = FolderFor(to);
                if (ReadIndex(source) is not { Entries.Count: > 0 } index) return false;
                if (ReadIndex(target) is { Entries.Count: > 0 }) return false;
                Directory.CreateDirectory(target);
                foreach (var e in index.Entries)
                {
                    string file = System.IO.Path.Combine(source, e.Id + ".gz");
                    if (File.Exists(file)) File.Copy(file, System.IO.Path.Combine(target, e.Id + ".gz"), true);
                }
                index.Path = System.IO.Path.GetFullPath(to);
                WriteIndex(target, index);
                return true;
            });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    // ================================================================== reading

    /// <summary>The versions of a file, newest first.</summary>
    public static IReadOnlyList<HistoryEntry> List(string path) => Locked(() =>
    {
        string folder = FolderFor(path);
        var index = ReadIndex(folder);
        if (index is null) return (IReadOnlyList<HistoryEntry>)[];
        return index.Entries.Where(e => File.Exists(System.IO.Path.Combine(folder, e.Id + ".gz")))
            .OrderByDescending(e => e.Time).ToList();
    });

    public static byte[] ReadBytes(string path, HistoryEntry entry) => ReadFile(FolderFor(path), entry.Id);

    public static string ReadText(string path, HistoryEntry entry) => Decode(ReadBytes(path, entry));

    /// <summary>Text of a file's bytes: UTF-8 (with or without BOM), UTF-16 with BOM, otherwise the ANSI code page.</summary>
    public static string Decode(byte[] bytes)
    {
        using var reader = new StreamReader(new MemoryStream(bytes), new UTF8Encoding(false, true), detectEncodingFromByteOrderMarks: true);
        try { return reader.ReadToEnd(); }
        catch (DecoderFallbackException) { return Encoding.Latin1.GetString(bytes); }
    }

    /// <summary>Files inside <paramref name="folder"/> that no longer exist but still have versions, newest change first.</summary>
    public static IReadOnlyList<DeletedFile> Deleted(string folder)
    {
        if (!Directory.Exists(Root)) return [];
        string prefix = System.IO.Path.TrimEndingDirectorySeparator(System.IO.Path.GetFullPath(folder)) + System.IO.Path.DirectorySeparatorChar;
        var found = new List<DeletedFile>();
        Locked(() =>
        {
            foreach (string dir in Directory.EnumerateDirectories(Root))
            {
                var index = ReadIndex(dir);
                if (index is null || index.Path.Length == 0 || index.Entries.Count == 0) continue;
                if (!index.Path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || File.Exists(index.Path)) continue;
                var kept = index.Entries.Where(e => File.Exists(System.IO.Path.Combine(dir, e.Id + ".gz"))).ToList();
                if (kept.Count > 0) found.Add(new DeletedFile(index.Path, kept.MaxBy(e => e.Time)!, kept.Count));
            }
            return true;
        });
        return found.OrderByDescending(d => d.Newest.Time).ToList();
    }

    // ================================================================== changing versions

    /// <summary>Names a version (null or blank removes the name).</summary>
    public static bool SetLabel(string path, string id, string? label) => Change(path, index =>
    {
        int i = index.Entries.FindIndex(e => e.Id == id);
        if (i < 0) return false;
        index.Entries[i] = index.Entries[i] with { Label = string.IsNullOrWhiteSpace(label) ? null : label.Trim() };
        return true;
    });

    /// <summary>Deletes one version; the version after it is counted again against the one before.</summary>
    public static bool Delete(string path, string id) => Change(path, index =>
    {
        int i = index.Entries.FindIndex(e => e.Id == id);
        if (i < 0) return false;
        string folder = FolderFor(path);
        index.Entries.RemoveAt(i);
        TryDelete(System.IO.Path.Combine(folder, id + ".gz"));
        if (i < index.Entries.Count)
        {
            var next = index.Entries[i];
            int plus = -1, minus = -1;
            if (i > 0)
            {
                try { (plus, minus) = LineDiff.Count(Decode(ReadFile(folder, index.Entries[i - 1].Id)), Decode(ReadFile(folder, next.Id))); }
                catch (Exception ex) when (ex is IOException or InvalidDataException) { }
            }
            index.Entries[i] = next with { Added = plus, Removed = minus };
        }
        return true;
    });

    /// <summary>Writes a version back to the disk (also when the file or its folder was deleted); the replaced content stays in the history.</summary>
    public static void WriteToDisk(string path, HistoryEntry entry)
    {
        byte[] bytes = ReadBytes(path, entry);
        RecordFromDisk(path, HistoryEntry.BeforeRestore);
        if (System.IO.Path.GetDirectoryName(path) is { Length: > 0 } dir) Directory.CreateDirectory(dir);
        File.WriteAllBytes(path, bytes);
    }

    private static bool Change(string path, Func<Index, bool> change)
    {
        try
        {
            return Locked(() =>
            {
                string folder = FolderFor(path);
                if (ReadIndex(folder) is not { } index || !change(index)) return false;
                if (index.Entries.Count == 0) { try { Directory.Delete(folder, true); } catch (IOException) { } }
                else WriteIndex(folder, index);
                return true;
            });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    // ================================================================== clean-up

    /// <summary>Removes versions older than <see cref="KeepDays"/>, then the oldest ones while the store is above its size limit. Named versions stay.</summary>
    public static void Prune()
    {
        _lastPrune = DateTime.UtcNow;
        if (!Directory.Exists(Root)) return;
        try
        {
            Locked(() =>
            {
                var cutoff = DateTime.Now.AddDays(-Math.Max(1, KeepDays));
                var all = new List<(string Folder, Index Index, HistoryEntry Entry, long Bytes)>();
                long total = 0;
                foreach (string folder in Directory.EnumerateDirectories(Root))
                {
                    var index = ReadIndex(folder);
                    if (index is null) continue;
                    foreach (var e in index.Entries.Where(e => e.Time < cutoff && e.Label is null).ToList()) Remove(folder, index, e);
                    foreach (var e in index.Entries)
                    {
                        var f = new FileInfo(System.IO.Path.Combine(folder, e.Id + ".gz"));
                        long bytes = f.Exists ? f.Length : 0;
                        total += bytes;
                        if (e.Label is null) all.Add((folder, index, e, bytes));
                    }
                    Save(folder, index);
                }

                long limit = (long)Math.Max(10, MaxMegabytes) * 1024 * 1024;
                var touched = new Dictionary<string, Index>();
                foreach (var a in all.OrderBy(a => a.Entry.Time))
                {
                    if (total <= limit) break;
                    Remove(a.Folder, a.Index, a.Entry);
                    total -= a.Bytes;
                    touched[a.Folder] = a.Index;
                }
                foreach (var (folder, index) in touched) Save(folder, index);
                return true;
            });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }

        static void Remove(string folder, Index index, HistoryEntry e)
        {
            index.Entries.Remove(e);
            TryDelete(System.IO.Path.Combine(folder, e.Id + ".gz"));
        }

        static void Save(string folder, Index index)
        {
            if (index.Entries.Count == 0) { try { Directory.Delete(folder, true); } catch (IOException) { } }
            else WriteIndex(folder, index);
        }
    }

    public static (int Files, int Versions, long Bytes) Stats()
    {
        if (!Directory.Exists(Root)) return (0, 0, 0);
        return Locked(() =>
        {
            int files = 0, versions = 0;
            long bytes = 0;
            foreach (string folder in Directory.EnumerateDirectories(Root))
            {
                var index = ReadIndex(folder);
                if (index is null || index.Entries.Count == 0) continue;
                files++;
                versions += index.Entries.Count;
            }
            foreach (var f in new DirectoryInfo(Root).EnumerateFiles("*", SearchOption.AllDirectories)) bytes += f.Length;
            return (files, versions, bytes);
        });
    }

    /// <summary>Deletes every stored version.</summary>
    public static void Clear() => Locked(() =>
    {
        if (Directory.Exists(Root)) Directory.Delete(Root, true);
        return true;
    });

    // ================================================================== helpers

    /// <summary>Runs <paramref name="work"/> while no other thread or copy of .code 18 changes the history.</summary>
    private static T Locked<T>(Func<T> work)
    {
        lock (Gate)
        {
            bool owned;
            try { owned = Shared.WaitOne(TimeSpan.FromSeconds(10)); }
            catch (AbandonedMutexException) { owned = true; }   // the other copy ended while holding it
            try { return work(); }
            finally { if (owned) Shared.ReleaseMutex(); }
        }
    }

    private static byte[] ReadFile(string folder, string id)
    {
        using var file = File.OpenRead(System.IO.Path.Combine(folder, id + ".gz"));
        using var gz = new GZipStream(file, CompressionMode.Decompress);
        using var ms = new MemoryStream();
        gz.CopyTo(ms);
        return ms.ToArray();
    }

    private static Index? ReadIndex(string folder)
    {
        string file = System.IO.Path.Combine(folder, "index.json");
        try { return File.Exists(file) ? JsonSerializer.Deserialize<Index>(File.ReadAllText(file)) : null; }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { return null; }
    }

    private static void WriteIndex(string folder, Index index)
    {
        string file = System.IO.Path.Combine(folder, "index.json");
        string temp = file + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(index, Json));
        File.Move(temp, file, true);
    }

    private static void TryDelete(string file)
    {
        try { File.Delete(file); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private static bool LooksBinary(byte[] content)
    {
        int n = (int)Math.Min(content.LongLength, 8000);
        bool utf16 = n >= 2 && ((content[0] == 0xFF && content[1] == 0xFE) || (content[0] == 0xFE && content[1] == 0xFF));
        if (utf16) return false;
        for (int i = 0; i < n; i++) if (content[i] == 0) return true;
        return false;
    }

    private static int CountLines(byte[] content)
    {
        if (content.Length == 0) return 0;
        int lines = 1;
        foreach (byte b in content) if (b == (byte)'\n') lines++;
        return lines;
    }
}

/// <summary>Counts of added and removed lines between two texts (Myers' diff).</summary>
public static class LineDiff
{
    public static (int Added, int Removed) Count(string oldText, string newText)
    {
        string[] a = Split(oldText), b = Split(newText);
        // Common prefix and suffix are not part of the edit script.
        int start = 0;
        while (start < a.Length && start < b.Length && a[start] == b[start]) start++;
        int endA = a.Length, endB = b.Length;
        while (endA > start && endB > start && a[endA - 1] == b[endB - 1]) { endA--; endB--; }
        int n = endA - start, m = endB - start;
        if (n == 0 || m == 0) return (m, n);
        if ((long)n * m > 40_000_000) return (m, n);   // very large rewrite: report it as replaced

        int max = n + m, offset = max;
        var v = new int[2 * max + 2];
        for (int d = 0; d <= max; d++)
        {
            for (int k = -d; k <= d; k += 2)
            {
                int x = k == -d || (k != d && v[offset + k - 1] < v[offset + k + 1]) ? v[offset + k + 1] : v[offset + k - 1] + 1;
                int y = x - k;
                while (x < n && y < m && a[start + x] == b[start + y]) { x++; y++; }
                v[offset + k] = x;
                if (x >= n && y >= m)
                {
                    // d = inserted + deleted, and m - n = inserted - deleted.
                    int added = (d + m - n) / 2;
                    return (added, d - added);
                }
            }
        }
        return (m, n);
    }

    private static string[] Split(string text) => text.Length == 0 ? [] : text.Replace("\r\n", "\n").Split('\n');
}
