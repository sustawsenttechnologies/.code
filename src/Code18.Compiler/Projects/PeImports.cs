using System.Text;

namespace Code18.Compiler.Projects;

/// <summary>
/// Reads the DLLs a Windows program loads (its import and delay-load tables), so a program can be shipped together
/// with the libraries of its language's runtime that are not part of Windows.
/// </summary>
public static class PeImports
{
    /// <summary>Names of the DLLs that <paramref name="file"/> imports (normal and delay-loaded), or none when it is not a PE file.</summary>
    public static IReadOnlyList<string> Of(string file)
    {
        try
        {
            byte[] pe = File.ReadAllBytes(file);
            return Read(pe);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentOutOfRangeException or IndexOutOfRangeException)
        {
            return [];
        }
    }

    /// <summary>
    /// Every DLL found in <paramref name="searchDirectories"/> that <paramref name="exe"/> needs, directly or through
    /// another of those DLLs (full paths, each once).
    /// </summary>
    public static IReadOnlyList<string> Closure(string exe, IReadOnlyList<string> searchDirectories)
    {
        var found = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var queue = new Queue<string>([exe]);
        while (queue.Count > 0)
        {
            foreach (string name in Of(queue.Dequeue()))
            {
                if (found.ContainsKey(name)) continue;
                string? path = searchDirectories.Select(d => Path.Combine(d, name)).FirstOrDefault(File.Exists);
                if (path is null) continue;                 // a Windows DLL (or one that is next to the program already)
                found[name] = path;
                queue.Enqueue(path);
            }
        }
        return found.Values.ToList();
    }

    private static List<string> Read(byte[] pe)
    {
        var names = new List<string>();
        if (pe.Length < 0x40 || pe[0] != 'M' || pe[1] != 'Z') return names;
        int nt = BitConverter.ToInt32(pe, 0x3C);
        if (nt <= 0 || nt + 24 > pe.Length || BitConverter.ToUInt32(pe, nt) != 0x00004550) return names;   // "PE\0\0"
        int coff = nt + 4;
        int sections = BitConverter.ToUInt16(pe, coff + 2);
        int optionalSize = BitConverter.ToUInt16(pe, coff + 16);
        int optional = coff + 20;
        bool pe64 = BitConverter.ToUInt16(pe, optional) == 0x20B;
        ulong imageBase = pe64 ? BitConverter.ToUInt64(pe, optional + 24) : BitConverter.ToUInt32(pe, optional + 28);
        int directories = optional + (pe64 ? 112 : 96);
        int sectionTable = optional + optionalSize;

        int Offset(long rva)
        {
            for (int i = 0; i < sections; i++)
            {
                int s = sectionTable + i * 40;
                uint virtualSize = BitConverter.ToUInt32(pe, s + 8), virtualAddress = BitConverter.ToUInt32(pe, s + 12);
                uint rawSize = BitConverter.ToUInt32(pe, s + 16), rawPointer = BitConverter.ToUInt32(pe, s + 20);
                if (rva >= virtualAddress && rva < virtualAddress + Math.Max(virtualSize, rawSize))
                    return (int)(rva - virtualAddress + rawPointer);
            }
            return -1;
        }

        string? Name(long rva)
        {
            int at = Offset(rva);
            if (at < 0 || at >= pe.Length) return null;
            int end = Array.IndexOf(pe, (byte)0, at);
            return end > at ? Encoding.ASCII.GetString(pe, at, end - at) : null;
        }

        // Import table (directory 1): 20-byte descriptors, the name RVA at +12, ended by an empty one.
        uint imports = BitConverter.ToUInt32(pe, directories + 1 * 8);
        if (imports != 0 && Offset(imports) is var at and >= 0)
        {
            for (int d = at; d + 20 <= pe.Length; d += 20)
            {
                uint nameRva = BitConverter.ToUInt32(pe, d + 12);
                if (nameRva == 0) break;
                if (Name(nameRva) is { } n) names.Add(n);
            }
        }

        // Delay-load table (directory 13): 32-byte descriptors, the name at +4 (an RVA, or a VA in very old files).
        uint delay = BitConverter.ToUInt32(pe, directories + 13 * 8);
        if (delay != 0 && Offset(delay) is var dat and >= 0)
        {
            for (int d = dat; d + 32 <= pe.Length; d += 32)
            {
                uint attributes = BitConverter.ToUInt32(pe, d), nameRef = BitConverter.ToUInt32(pe, d + 4);
                if (nameRef == 0) break;
                long rva = (attributes & 1) != 0 ? nameRef : (long)(nameRef - imageBase);
                if (Name(rva) is { } n) names.Add(n);
            }
        }
        return names.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }
}
