using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace Code18.Format;

/// <summary>Builds a .code / .code18 container in memory and writes it in one sequential pass.</summary>
public sealed class ContainerBuilder
{
    private readonly List<PendingSection> _sections = [];
    private readonly Dictionary<string, int> _byName = new(StringComparer.Ordinal);

    public ContainerProfile Profile { get; set; } = ContainerProfile.Code18;
    public ContainerFlags Flags { get; set; }
    public int EntrySection { get; set; } = -1;

    /// <summary>Sections smaller than this are stored raw (decoding them would cost more than reading them).</summary>
    public int RawThreshold { get; set; } = 192;

    /// <summary>Compressed data is kept only when it is at most this fraction of the raw size.</summary>
    public double MinGainRatio { get; set; } = 0.92;

    public CompressionLevel Level { get; set; } = CompressionLevel.SmallestSize;

    public int Count => _sections.Count;

    public int AddSection(string name, SectionKind kind, ReadOnlyMemory<byte> data, int parent = -1)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        if (_byName.ContainsKey(name))
            throw new ContainerFormatException($"Duplicate section name '{name}'.");
        if (Encoding.UTF8.GetByteCount(name) > ushort.MaxValue)
            throw new ContainerFormatException("Section name too long.");
        int index = _sections.Count;
        _sections.Add(new PendingSection(name, kind, data, parent));
        _byName[name] = index;
        return index;
    }

    public int AddText(string name, SectionKind kind, string text, int parent = -1) =>
        AddSection(name, kind, Encoding.UTF8.GetBytes(text), parent);

    public int IndexOf(string name) => _byName.TryGetValue(name, out int i) ? i : -1;

    public ContainerWriteStats WriteToFile(string path)
    {
        string? dir = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        string tmp = path + ".tmp";
        ContainerWriteStats stats;
        using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16))
            stats = WriteTo(fs);
        File.Move(tmp, path, overwrite: true);
        return stats;
    }

    public ContainerWriteStats WriteTo(Stream output)
    {
        if (_sections.Count == 0) throw new ContainerFormatException("Container has no sections.");
        if (EntrySection < 0 || EntrySection >= _sections.Count)
            throw new ContainerFormatException("Entry section is not set.");

        // 1) Encode payloads (parallel: compression is the only expensive step of a build).
        var encoded = new EncodedSection[_sections.Count];
        Parallel.For(0, _sections.Count, i => encoded[i] = Encode(_sections[i]));

        // 2) String table.
        var strings = new MemoryStream();
        var nameRefs = new (uint Offset, ushort Length)[_sections.Count];
        for (int i = 0; i < _sections.Count; i++)
        {
            byte[] nameBytes = Encoding.UTF8.GetBytes(_sections[i].Name);
            nameRefs[i] = ((uint)strings.Length, (ushort)nameBytes.Length);
            strings.Write(nameBytes);
        }

        ulong tableOffset = ContainerSpec.HeaderSize;
        ulong stringsOffset = tableOffset + (ulong)(_sections.Count * ContainerSpec.EntrySize);
        ulong dataStart = Align(stringsOffset + (ulong)strings.Length);

        // 3) Data layout: entry section first (it is read immediately), then in declaration order.
        var order = Enumerable.Range(0, _sections.Count).OrderBy(i => i == EntrySection ? 0 : 1).ThenBy(i => i).ToArray();
        var offsets = new ulong[_sections.Count];
        ulong cursor = dataStart;
        foreach (int i in order)
        {
            offsets[i] = cursor;
            cursor = Align(cursor + (ulong)encoded[i].Stored.Length);
        }

        // 4) Jump table.
        var table = new byte[_sections.Count * ContainerSpec.EntrySize];
        uint totalRaw = 0;
        for (int i = 0; i < _sections.Count; i++)
        {
            var span = table.AsSpan(i * ContainerSpec.EntrySize, ContainerSpec.EntrySize);
            var s = _sections[i];
            var e = encoded[i];
            BinaryPrimitives.WriteUInt32LittleEndian(span[0..], nameRefs[i].Offset);
            BinaryPrimitives.WriteUInt16LittleEndian(span[4..], nameRefs[i].Length);
            span[6] = (byte)s.Kind;
            span[7] = (byte)e.Codec;
            BinaryPrimitives.WriteUInt64LittleEndian(span[8..], offsets[i]);
            BinaryPrimitives.WriteUInt32LittleEndian(span[16..], (uint)e.Stored.Length);
            BinaryPrimitives.WriteUInt32LittleEndian(span[20..], (uint)s.Data.Length);
            BinaryPrimitives.WriteUInt32LittleEndian(span[24..], s.Parent < 0 ? ContainerSpec.NoParent : (uint)s.Parent);
            BinaryPrimitives.WriteUInt32LittleEndian(span[28..], e.Crc);
            totalRaw += (uint)s.Data.Length;
        }

        byte[] stringBytes = strings.ToArray();
        uint tableCrc = Crc32.Compute(stringBytes, Crc32.Compute(table));

        // 5) Header.
        var header = new byte[ContainerSpec.HeaderSize];
        var h = header.AsSpan();
        ContainerSpec.Magic.CopyTo(h);
        BinaryPrimitives.WriteUInt16LittleEndian(h[4..], ContainerSpec.Version);
        h[6] = (byte)Profile;
        h[7] = (byte)Flags;
        BinaryPrimitives.WriteUInt32LittleEndian(h[8..], (uint)_sections.Count);
        BinaryPrimitives.WriteUInt32LittleEndian(h[12..], (uint)EntrySection);
        BinaryPrimitives.WriteUInt64LittleEndian(h[16..], tableOffset);
        BinaryPrimitives.WriteUInt64LittleEndian(h[24..], stringsOffset);
        BinaryPrimitives.WriteUInt32LittleEndian(h[32..], (uint)stringBytes.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(h[36..], tableCrc);
        BinaryPrimitives.WriteUInt64LittleEndian(h[40..], (ulong)DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        BinaryPrimitives.WriteUInt32LittleEndian(h[48..], totalRaw);

        // 6) Emit.
        output.Write(header);
        output.Write(table);
        output.Write(stringBytes);
        long pos = (long)(stringsOffset + (ulong)stringBytes.Length);
        Span<byte> pad = stackalloc byte[ContainerSpec.DataAlignment];
        foreach (int i in order)
        {
            long target = (long)offsets[i];
            if (target > pos) output.Write(pad[..(int)(target - pos)]);
            output.Write(encoded[i].Stored);
            pos = target + encoded[i].Stored.Length;
        }
        output.Flush();

        return new ContainerWriteStats(_sections.Count, totalRaw, pos, encoded.Count(e => e.Codec != SectionCodec.Raw));
    }

    private EncodedSection Encode(PendingSection s)
    {
        var raw = s.Data.Span;
        uint crc = Crc32.Compute(raw);
        if (raw.Length >= RawThreshold)
        {
            using var ms = new MemoryStream(raw.Length / 2 + 64);
            using (var z = new ZLibStream(ms, Level, leaveOpen: true))
                z.Write(raw);
            if (ms.Length <= raw.Length * MinGainRatio)
                return new EncodedSection(ms.ToArray(), SectionCodec.Zlib, crc);
        }
        return new EncodedSection(raw.ToArray(), SectionCodec.Raw, crc);
    }

    private static ulong Align(ulong v) =>
        (v + (ContainerSpec.DataAlignment - 1)) & ~(ulong)(ContainerSpec.DataAlignment - 1);

    private sealed record PendingSection(string Name, SectionKind Kind, ReadOnlyMemory<byte> Data, int Parent);
    private sealed record EncodedSection(byte[] Stored, SectionCodec Codec, uint Crc);
}

public sealed record ContainerWriteStats(int Sections, uint RawBytes, long FileBytes, int CompressedSections);
