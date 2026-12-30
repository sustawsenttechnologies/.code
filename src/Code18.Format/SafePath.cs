namespace Code18.Format;

/// <summary>Turns the path a container gives a file into a place inside a folder; containers come from anywhere.</summary>
public static class SafePath
{
    private static readonly HashSet<string> Devices = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL", "CONIN$", "CONOUT$", "COM0", "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT0", "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    /// <summary>
    /// The full path of <paramref name="relative"/> in <paramref name="folder"/>, or null when it is not a plain path that
    /// stays inside: no "..", drive, second stream of a file (name:stream), device of Windows (NUL, COM1), or name that
    /// Windows would shorten to another one ("name.", "name ").
    /// </summary>
    public static string? Combine(string folder, string relative)
    {
        string[] parts = relative.Replace('\\', '/').Split('/').Where(p => p != ".").ToArray();   // "./index.js" is an ordinary entry of package.json
        if (parts.Length == 0 || parts.Any(p => p.Length == 0 || p[^1] is '.' or ' ' || p.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || Devices.Contains(p.Split('.')[0].TrimEnd()))) return null;
        string root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)) + Path.DirectorySeparatorChar;
        string full = Path.GetFullPath(Path.Combine(root, string.Join(Path.DirectorySeparatorChar, parts)));
        return full.StartsWith(root, StringComparison.OrdinalIgnoreCase) ? full : null;
    }
}
