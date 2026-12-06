using System.Security.Cryptography;
using Code18.Toolchains;

namespace Code18.Runtime.Core;

public static class RuntimePaths
{
    public static string DataDirectory => ToolchainPaths.DataDirectory;

    /// <summary>Extraction cache for containers that run as real files (native, .NET, Node, Java, ...).</summary>
    public static string AppsDirectory => Path.Combine(DataDirectory, "apps");

    private static string? _bootstrapPath;

    /// <summary>
    /// Writes the embedded Python bootstrap to a content-addressed file once; later calls only check that it exists.
    /// </summary>
    public static string EnsureBootstrap()
    {
        if (_bootstrapPath is not null && File.Exists(_bootstrapPath)) return _bootstrapPath;
        using var stream = typeof(RuntimePaths).Assembly.GetManifestResourceStream("Code18.bootstrap.py")
                           ?? throw new InvalidOperationException("Embedded bootstrap.py is missing.");
        var bytes = new byte[stream.Length];
        stream.ReadExactly(bytes);
        string hash = Convert.ToHexString(SHA256.HashData(bytes))[..12].ToLowerInvariant();
        string dir = Path.Combine(DataDirectory, "runtime");
        string path = Path.Combine(dir, $"c18boot_{hash}.py");
        if (!File.Exists(path))
        {
            Directory.CreateDirectory(dir);
            string tmp = path + "." + Environment.ProcessId + ".tmp";
            File.WriteAllBytes(tmp, bytes);
            try { File.Move(tmp, path, overwrite: true); }
            catch (IOException) { File.Delete(tmp); }
        }
        return _bootstrapPath = path;
    }
}
