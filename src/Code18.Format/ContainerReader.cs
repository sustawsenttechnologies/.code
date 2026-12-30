using System.Buffers.Binary;
using System.IO.Compression;
using System.IO.MemoryMappedFiles;
using System.Text;

namespace Code18.Format;

/// <summary>
/// Zero-copy reader for .code / .code18 containers. The file is memory-mapped; opening only
/// parses the 64-byte header and the jump table. Section bytes are decoded on demand.
/// </summary>
public sealed unsafe class ContainerReader : IDisposable
{
    private readonly MemoryMappedFile _map;
    private readonly MemoryMappedViewAccessor _view;
    private readonly byte* _base;
    private readonly long _length;
    private readonly SectionInfo[] _sections;
    private Dictionary<string, int>? _byName;
    private bool _disposed;

    public string Path { get; }
    public ContainerHeader Header { get; }
    public IReadOnlyList<SectionInfo> Sections => _sections;
    public long FileLength => _length;
    public SectionInfo EntrySection => _sections[Header.EntrySection];

    private ContainerReader(string path)
    {
        Path = System.IO.Path.GetFullPath(path);
        var fs = new FileStream(Path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, 1, FileOptions.RandomAccess);
        _length = fs.Length;
        if (_length < ContainerSpec.HeaderSize)
        {
            fs.Dispose();
            throw new ContainerFormatException("File is too small to be a .code/.code18 container.");
        }
        _map = MemoryMappedFile.CreateFromFile(fs, null, 0, MemoryMappedFileAccess.Read, HandleInheritability.None, leaveOpen: false);
        _view = _map.CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read);
        byte* p = null;
        _view.SafeMemoryMappedViewHandle.AcquirePointer(ref p);
        _base = p + _view.PointerOffset;

        try
        {
            Header = ParseHeader(Span(0, ContainerSpec.HeaderSize));
            _sections = ParseTable();
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public static ContainerReader Open(string path) => new(path);

    /// <summary>Fast check (reads 4 bytes) whether a file looks like a container.</summary>
    public static bool IsContainer(string path)
    {
        try
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1);
            Span<byte> m = stackalloc byte[4];
            return fs.Read(m) == 4 && m.SequenceEqual(ContainerSpec.Magic);
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    public int Find(string name)
    {
        if (_byName is null)
        {
            var names = new Dictionary<string, int>(_sections.Length, StringComparer.Ordinal);
            foreach (var s in _sections)
                if (!names.TryAdd(s.Name, s.Index)) throw new ContainerFormatException($"Section '{s.Name}' is there twice.");
            _byName = names;
        }
        return _byName.TryGetValue(name, out int i) ? i : -1;
    }

    /// <summary>Raw stored bytes, straight from the mapped view (no copy).</summary>
    public ReadOnlySpan<byte> GetStoredSpan(int index)
    {
        var s = _sections[index];
        return Span((long)s.DataOffset, (int)s.StoredSize);
    }

    public byte[] ReadSection(int index, bool verify = true)
    {
        var s = _sections[index];
        var stored = GetStoredSpan(index);
        byte[] raw;
        switch (s.Codec)
        {
            case SectionCodec.Raw:
                raw = stored.ToArray();
                break;
            case SectionCodec.Zlib:
                // Deflate makes data at most about 1032 times smaller: a larger claim is made up, and would take memory
                // for nothing before the first byte is read.
                if (s.RawSize > Array.MaxLength || s.RawSize > s.StoredSize * 1040L + 64) throw new ContainerFormatException($"Section '{s.Name}' has an impossible size.");
                raw = new byte[s.RawSize];
                using (var src = new UnmanagedMemoryStream(_base + (long)s.DataOffset, s.StoredSize))
                using (var z = new ZLibStream(src, CompressionMode.Decompress))
                {
                    int read = 0;
                    while (read < raw.Length)
                    {
                        int n = z.Read(raw, read, raw.Length - read);
                        if (n == 0) break;
                        read += n;
                    }
                    if (read != raw.Length) throw new ContainerFormatException($"Section '{s.Name}' is truncated.");
                }
                break;
            default:
                throw new ContainerFormatException($"Section '{s.Name}' uses unknown codec {(byte)s.Codec}.");
        }
        if (verify && Crc32.Compute(raw) != s.Crc32)
            throw new ContainerFormatException($"Section '{s.Name}' failed CRC check (file is corrupted).");
        return raw;
    }

    public string ReadSectionText(int index) => Encoding.UTF8.GetString(ReadSection(index));

    private ContainerManifest? _manifest;

    /// <summary>The $manifest section (an empty Python manifest when the container has none).</summary>
    public ContainerManifest Manifest
    {
        get
        {
            if (_manifest is not null) return _manifest;
            int i = Find(ContainerSpec.ManifestSectionName);
            return _manifest = i < 0 ? new ContainerManifest() : ContainerManifest.Parse(ReadSection(i));
        }
    }

    /// <summary>Full integrity check of every section (used by tools; the runtime verifies lazily).</summary>
    public IReadOnlyList<string> VerifyAll()
    {
        var problems = new List<string>();
        foreach (var s in _sections)
        {
            try { ReadSection(s.Index); }
            catch (Exception ex) { problems.Add(ex.Message); }
        }
        return problems;
    }

    private ReadOnlySpan<byte> Span(long offset, int length)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (offset < 0 || length < 0 || offset > _length - length)   // a sum could overflow and pass
            throw new ContainerFormatException("Section points outside of the file.");
        return new ReadOnlySpan<byte>(_base + offset, length);
    }

    private static ContainerHeader ParseHeader(ReadOnlySpan<byte> h)
    {
        if (!h[..4].SequenceEqual(ContainerSpec.Magic))
            throw new ContainerFormatException("Not a .code/.code18 container (bad magic).");
        ushort version = BinaryPrimitives.ReadUInt16LittleEndian(h[4..]);
        if (version != ContainerSpec.Version)
            throw new ContainerFormatException($"Unsupported container version {version} (this runtime reads v{ContainerSpec.Version}).");
        return new ContainerHeader(
            version,
            (ContainerProfile)h[6],
            (ContainerFlags)h[7],
            BinaryPrimitives.ReadUInt32LittleEndian(h[8..]),
            BinaryPrimitives.ReadUInt32LittleEndian(h[12..]),
            BinaryPrimitives.ReadUInt64LittleEndian(h[16..]),
            BinaryPrimitives.ReadUInt64LittleEndian(h[24..]),
            BinaryPrimitives.ReadUInt32LittleEndian(h[32..]),
            BinaryPrimitives.ReadUInt32LittleEndian(h[36..]),
            BinaryPrimitives.ReadUInt64LittleEndian(h[40..]),
            BinaryPrimitives.ReadUInt32LittleEndian(h[48..]));
    }

    private SectionInfo[] ParseTable()
    {
        var hd = Header;
        if (hd.SectionCount == 0 || hd.SectionCount > 1_000_000)
            throw new ContainerFormatException("Invalid section count.");
        if (hd.EntrySection >= hd.SectionCount)
            throw new ContainerFormatException("Entry section index is out of range.");

        var table = Span((long)hd.TableOffset, checked((int)hd.SectionCount * ContainerSpec.EntrySize));
        var strings = Span((long)hd.StringsOffset, (int)hd.StringsSize);
        if (Crc32.Compute(strings, Crc32.Compute(table)) != hd.TableCrc)
            throw new ContainerFormatException("Jump table failed CRC check (file is corrupted).");

        var result = new SectionInfo[hd.SectionCount];
        for (int i = 0; i < result.Length; i++)
        {
            var e = table.Slice(i * ContainerSpec.EntrySize, ContainerSpec.EntrySize);
            uint nameOff = BinaryPrimitives.ReadUInt32LittleEndian(e);
            ushort nameLen = BinaryPrimitives.ReadUInt16LittleEndian(e[4..]);
            if ((long)nameOff + nameLen > strings.Length) throw new ContainerFormatException("Corrupted string table.");
            uint parent = BinaryPrimitives.ReadUInt32LittleEndian(e[24..]);
            if (parent != ContainerSpec.NoParent && parent >= hd.SectionCount) throw new ContainerFormatException("A section belongs to one that does not exist.");
            var info = new SectionInfo(
                i,
                Encoding.UTF8.GetString(strings.Slice((int)nameOff, nameLen)),
                (SectionKind)e[6],
                (SectionCodec)e[7],
                BinaryPrimitives.ReadUInt64LittleEndian(e[8..]),
                BinaryPrimitives.ReadUInt32LittleEndian(e[16..]),
                BinaryPrimitives.ReadUInt32LittleEndian(e[20..]),
                parent == ContainerSpec.NoParent ? -1 : (int)parent,
                BinaryPrimitives.ReadUInt32LittleEndian(e[28..]));
            if (info.DataOffset > (ulong)_length || info.StoredSize > (ulong)_length - info.DataOffset)
                throw new ContainerFormatException($"Section '{info.Name}' points outside of the file.");
            result[i] = info;
        }
        return result;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_base != null) _view.SafeMemoryMappedViewHandle.ReleasePointer();
        _view.Dispose();
        _map.Dispose();
    }
}
