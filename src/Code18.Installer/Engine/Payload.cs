using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text.Json;

namespace Code18.Installer.Engine;

public sealed record PayloadInfo(string Version, bool SelfContained);

/// <summary>
/// The files to install. Looked up in this order: embedded resource "Code18.payload.zip" (release Setup.exe),
/// "payload.zip" next to the installer, or a "payload" folder next to the installer (development).
/// Layout inside: IDE\*, Runtime\*, payload.json.
/// </summary>
public sealed class Payload : IDisposable
{
    private readonly ZipArchive? _zip;
    private readonly string? _folder;

    public sealed record Entry(string RelativePath, long Length, Func<Stream> Open);

    public IReadOnlyList<Entry> Entries { get; }
    public PayloadInfo Info { get; }
    public string Source { get; }

    private Payload(ZipArchive zip, string source)
    {
        _zip = zip;
        Source = source;
        Entries = zip.Entries.Where(e => !string.IsNullOrEmpty(e.Name))
            .Select(e => new Entry(e.FullName.Replace('/', '\\'), e.Length, e.Open)).ToList();
        Info = ReadInfo();
    }

    private Payload(string folder)
    {
        _folder = folder;
        Source = folder;
        Entries = Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
            .Select(f => new Entry(Path.GetRelativePath(folder, f), new FileInfo(f).Length, () => File.OpenRead(f))).ToList();
        Info = ReadInfo();
    }

    public static Payload? TryOpen()
    {
        var asm = Assembly.GetExecutingAssembly();
        var embedded = asm.GetManifestResourceStream("Code18.payload.zip");
        if (embedded is not null) return new Payload(new ZipArchive(embedded, ZipArchiveMode.Read), "embedded");

        string dir = AppContext.BaseDirectory;
        string zipPath = Path.Combine(dir, "payload.zip");
        if (File.Exists(zipPath)) return new Payload(ZipFile.OpenRead(zipPath), zipPath);
        string folder = Path.Combine(dir, "payload");
        if (Directory.Exists(folder)) return new Payload(folder);
        return null;
    }

    /// <summary>
    /// The payload embedded in another Code18LTSSetup.exe (a single-file bundle that stores its resources uncompressed):
    /// the zip is found by its end-of-central-directory record and must contain payload.json.
    /// </summary>
    public static Payload? FromSetup(string setupExe)
    {
        byte[] data = File.ReadAllBytes(setupExe);
        for (int i = data.Length - 22; i >= 0; i--)
        {
            if (data[i] != 0x50 || data[i + 1] != 0x4B || data[i + 2] != 0x05 || data[i + 3] != 0x06) continue;
            long cdSize = BitConverter.ToUInt32(data, i + 12), cdOffset = BitConverter.ToUInt32(data, i + 16);
            int comment = BitConverter.ToUInt16(data, i + 20);
            long start = i - cdSize - cdOffset;
            if (start < 0 || i + 22 + comment > data.Length) continue;
            try
            {
                var zip = new ZipArchive(new MemoryStream(data, (int)start, i + 22 + comment - (int)start, writable: false), ZipArchiveMode.Read);
                if (zip.GetEntry("payload.json") is not null) return new Payload(zip, setupExe);
                zip.Dispose();
            }
            catch (InvalidDataException) { }
        }
        return null;
    }

    public IEnumerable<Entry> Select(bool ide) =>
        Entries.Where(e => e.RelativePath.StartsWith(@"Runtime\", StringComparison.OrdinalIgnoreCase) ||
                           (ide && e.RelativePath.StartsWith(@"IDE\", StringComparison.OrdinalIgnoreCase)));

    private PayloadInfo ReadInfo()
    {
        var entry = Entries.FirstOrDefault(e => e.RelativePath.Equals("payload.json", StringComparison.OrdinalIgnoreCase));
        if (entry is null) return new PayloadInfo("18.0.0", false);
        using var s = entry.Open();
        return JsonSerializer.Deserialize<PayloadInfo>(s, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
               ?? new PayloadInfo("18.0.0", false);
    }

    public void Dispose() => _zip?.Dispose();
}
