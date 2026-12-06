namespace Code18.Format;

/// <summary>
/// Binary layout of a .code / .code18 container (all integers little-endian).
///
///   [Header 64 B] [Jump table: SectionCount x 32 B] [String table] [Data blocks, 8-byte aligned]
///
/// Header (64 B, Python struct "&lt;4sHBBIIQQIIQIIQ"):
///   0  magic "C18\x1A"      4  u16 version        6  u8 profile     7  u8 flags
///   8  u32 sectionCount     12 u32 entrySection   16 u64 tableOffset 24 u64 stringsOffset
///   32 u32 stringsSize      36 u32 tableCrc32     40 u64 buildUnixMs 48 u32 totalRawSize
///   52 u32 reserved         56 u64 reserved
///
/// Jump-table entry (32 B, Python struct "&lt;IHBBQIIII"):
///   0 u32 nameOffset  4 u16 nameLength  6 u8 kind  7 u8 codec
///   8 u64 dataOffset  16 u32 storedSize 20 u32 rawSize 24 u32 parent 28 u32 crc32(raw)
///
/// The header, jump table and names always live in the first bytes of the file, so a single
/// mapped page is enough to locate any section. Section payloads are only touched (and
/// decompressed) at the moment they are executed.
/// </summary>
public static class ContainerSpec
{
    public static ReadOnlySpan<byte> Magic => "C18\u001A"u8;
    public const ushort Version = 1;
    public const int HeaderSize = 64;
    public const int EntrySize = 32;
    public const int DataAlignment = 8;
    public const uint NoParent = uint.MaxValue;

    public const string ManifestSectionName = "$manifest";
    public const string SourceRootSectionName = "$root";

    public static string ExtensionFor(ContainerProfile profile) =>
        profile == ContainerProfile.Code18 ? ".code18" : ".code";
}

/// <summary>.code = compact profile (module-level sections), .code18 = extended profile (function-level jump table).</summary>
public enum ContainerProfile : byte
{
    Code = 0,
    Code18 = 1,
}

[Flags]
public enum ContainerFlags : byte
{
    None = 0,
    FunctionSections = 1,
    DebugLines = 2,
    TreeShaken = 4,
    Minified = 8,
    /// <summary>The container holds a built application as File sections (compiled languages, Node, Java, ...).</summary>
    AppTree = 16,
}

public enum SectionKind : byte
{
    /// <summary>Python module source (Python containers).</summary>
    Module = 0,
    /// <summary>Python package __init__ source.</summary>
    Package = 1,
    /// <summary>Lazily loaded Python function body (.code18 profile).</summary>
    Function = 2,
    Resource = 3,
    Manifest = 4,
    /// <summary>A file of a built application; the section name is its relative path with forward slashes.</summary>
    File = 5,
}

public enum SectionCodec : byte
{
    /// <summary>Stored as-is: zero decode cost (used for tiny sections).</summary>
    Raw = 0,
    /// <summary>zlib/Deflate: decodable straight from the memory map by .NET and by Python's built-in zlib.</summary>
    Zlib = 1,
}

public readonly record struct ContainerHeader(
    ushort Version,
    ContainerProfile Profile,
    ContainerFlags Flags,
    uint SectionCount,
    uint EntrySection,
    ulong TableOffset,
    ulong StringsOffset,
    uint StringsSize,
    uint TableCrc,
    ulong BuildUnixMs,
    uint TotalRawSize);

public sealed record SectionInfo(
    int Index,
    string Name,
    SectionKind Kind,
    SectionCodec Codec,
    ulong DataOffset,
    uint StoredSize,
    uint RawSize,
    int Parent,
    uint Crc32)
{
    public double Ratio => RawSize == 0 ? 1 : (double)StoredSize / RawSize;
}

public sealed class ContainerFormatException(string message) : Exception(message);
