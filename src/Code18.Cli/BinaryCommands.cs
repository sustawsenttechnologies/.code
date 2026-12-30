using System.Diagnostics;
using System.Globalization;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json.Nodes;
using Code18.Toolchains;

namespace Code18.Cli;

/// <summary>Looking into EXE and DLL files, and explaining error codes of Windows.</summary>
internal static partial class BinaryCommands
{
    public static IEnumerable<Command> All =>
    [
        new("binary", "Tools", "binary <file.exe | file.dll> [--imports] [--exports] [--sections] [--check] [--json]", "Shows what is inside an EXE or DLL: processor, protection, and the DLLs it needs and cannot find.", Binary)
        {
            Aliases = ["dumpbin"], Flags = ["--imports", "--exports", "--sections", "--check", "--json"],
            Details = """
                Works without the MSVC tools, also for programs of other compilers.
                  --imports    every function it takes from other DLLs
                  --exports    every function it offers
                  --sections   the sections of the file with their sizes
                  --check      only the verdict, for scripts: exit code 1 when a DLL is missing
                  --json       everything, for other programs

                  dotcode binary app.exe
                  dotcode binary plugin.dll --exports
                """,
        },
        new("error", "Tools", "error <code>", "Explains an error code of Windows or the exit code of a crashed program.", Error)
        {
            Aliases = ["errlook"],
            Details = """
                Takes what a program or a log shows: 5, 0x80070005, -1073741819, C0000135.

                  dotcode error 0xC0000135
                """,
        },
    ];

    // ------------------------------------------------------------------ binary

    private sealed record Import(string Dll, bool Delayed, List<string> Functions);

    /// <summary>A DLL a program loads, and where Windows finds it. <see cref="By"/> is the file that asks for it.</summary>
    private sealed record Dependency(string Name, string? Path, bool Windows, bool Delayed, string By);

    private static int Binary(Args a)
    {
        a.MaxPositional(1);
        string path = Path.GetFullPath(a.Arg(0, "file"));
        if (!File.Exists(path)) throw new UsageException($"'{a.Arg(0, "file")}' does not exist.");
        byte[] bytes = File.ReadAllBytes(path);
        using var pe = new PEReader(new MemoryStream(bytes));
        try
        {
            if (pe.PEHeaders.PEHeader is null) return Out.Fail($"binary: {Path.GetFileName(path)} is not an EXE or DLL.");
        }
        catch (BadImageFormatException) { return Out.Fail($"binary: {Path.GetFileName(path)} is not an EXE or DLL."); }

        var header = pe.PEHeaders.PEHeader!;
        // A .NET file names only mscoree.dll, which Windows does not even load any more: its real references are in .NET.
        var imports = pe.PEHeaders.CorHeader is { } cor && (cor.Flags & CorFlags.ILOnly) != 0 ? [] : Imports(pe);
        var dependencies = Dependencies(path, pe, imports);
        var missing = dependencies.Where(d => d.Path is null && !d.Windows && !d.Delayed).ToList();
        if (a.Has("--check"))
        {
            foreach (var d in missing) Out.Line($"{d.Name} is missing (needed by {d.By})", ConsoleColor.Red);
            if (missing.Count == 0) Out.Line($"{Path.GetFileName(path)}: every DLL was found.", ConsoleColor.Green);
            return missing.Count == 0 ? 0 : 1;
        }
        var exports = Exports(pe);
        var protection = Protection(pe, header);
        string? net = Net(pe);
        var version = FileVersionInfo.GetVersionInfo(path);
        string? signer = Signer(path, header);
        if (a.Has("--json"))
        {
            Console.WriteLine(new JsonObject
            {
                ["file"] = path, ["size"] = bytes.LongLength, ["processor"] = Processor(pe), ["kind"] = Kind(pe, header), ["version"] = version.FileVersion, ["product"] = version.ProductName,
                ["net"] = net, ["signedBy"] = signer,
                ["protection"] = new JsonObject(protection.Select(p => KeyValuePair.Create(p.Key, (JsonNode?)p.On))),
                ["sections"] = new JsonArray([.. pe.PEHeaders.SectionHeaders.Select(s => (JsonNode)new JsonObject { ["name"] = s.Name, ["size"] = s.SizeOfRawData, ["access"] = Access(s) })]),
                ["dlls"] = new JsonArray([.. dependencies.Select(d => (JsonNode)new JsonObject { ["name"] = d.Name, ["path"] = d.Path, ["found"] = d.Path is not null || d.Windows, ["delayed"] = d.Delayed, ["neededBy"] = d.By })]),
                ["imports"] = new JsonObject(imports.Select(i => KeyValuePair.Create(i.Dll, (JsonNode?)new JsonArray([.. i.Functions.Select(f => (JsonNode)f)])))),
                ["exports"] = new JsonArray([.. exports.Select(e => (JsonNode)e)]),
            }.ToJsonString(Out.Json));
            return 0;
        }

        Out.Write(Path.GetFileName(path), ConsoleColor.White);
        Out.Line($"  {Processor(pe)} {Kind(pe, header)}, {Out.Size(bytes.LongLength)}");
        void Fact(string name, string? value) { if (!string.IsNullOrWhiteSpace(value)) Out.Line($"  {name,-10} {value.Trim()}"); }
        Fact("Version", string.Join("  ", new[] { version.FileVersion, version.ProductName, version.CompanyName }.Where(s => !string.IsNullOrWhiteSpace(s))));
        Fact(".NET", net);
        Fact("Signature", signer is null ? "none in the file" : $"by {signer} (its validity is not checked)");

        Console.WriteLine();
        Out.Heading("Protection");
        foreach (var p in protection) Out.Mark(p.On ? Mark.Ok : p.Matters ? Mark.Warn : Mark.Skip, p.Name, p.On ? null : p.Hint);

        if (dependencies.Count > 0)
        {
            Console.WriteLine();
            Out.Heading("DLLs");
            foreach (var d in dependencies.OrderBy(d => d.Path is null && !d.Windows ? 0 : d.Windows ? 2 : 1))
            {
                string note = d.Delayed ? "loaded only when it is used" : "";
                if (d.Windows) Out.Mark(Mark.Ok, d.Name, string.Join(", ", new[] { "Windows", note }.Where(s => s.Length > 0)));
                else if (d.Path is null) Out.Mark(d.Delayed ? Mark.Warn : Mark.Fail, d.Name, $"not found, needed by {d.By}. {Origin(d.Name) ?? note}".TrimEnd());
                else Out.Mark(IsDebugRuntime(d.Name) ? Mark.Warn : Mark.Ok, d.Name, IsDebugRuntime(d.Name) ? "debug runtime, only on computers with Visual Studio: make a release build" : d.Path);
            }
        }
        if (a.Has("--sections"))
        {
            Console.WriteLine();
            Out.Heading("Sections");
            Out.Table(["name", "size", "access"], pe.PEHeaders.SectionHeaders.Select(s => new[] { s.Name, Out.Size(s.SizeOfRawData), Access(s) }), 1);
        }
        if (a.Has("--imports"))
        {
            Console.WriteLine();
            Out.Heading("Imports");
            foreach (var i in imports)
            {
                Out.Line("  " + i.Dll, ConsoleColor.White);
                foreach (string f in i.Functions) Out.Line("    " + f);
            }
        }
        if (a.Has("--exports"))
        {
            Console.WriteLine();
            Out.Heading("Exports");
            if (exports.Count == 0) Out.Dim("  none");
            foreach (string e in exports) Out.Line("  " + e);
        }
        if (missing.Count > 0)
        {
            Console.WriteLine();
            Out.Line($"It does not start here: {missing.Count} DLL(s) missing.", ConsoleColor.Red);
        }
        return 0;
    }

    private static string Processor(PEReader pe)
    {
        var machine = pe.PEHeaders.CoffHeader.Machine;
        if (machine == Machine.I386 && pe.PEHeaders.CorHeader is { } cor && (cor.Flags & CorFlags.ILOnly) != 0 && (cor.Flags & CorFlags.Requires32Bit) == 0) return "any processor";
        return machine switch { Machine.Amd64 => "x64", Machine.I386 => "x86", Machine.Arm64 => "arm64", Machine.Arm or Machine.ArmThumb2 => "arm", _ => $"0x{(ushort)machine:X4}" };
    }

    private static string Kind(PEReader pe, PEHeader header) =>
        pe.PEHeaders.IsDll ? "library" : header.Subsystem switch
        {
            Subsystem.WindowsGui => "window program", Subsystem.WindowsCui => "console program", Subsystem.Native => "driver or system program",
            Subsystem.EfiApplication or Subsystem.EfiBootServiceDriver or Subsystem.EfiRuntimeDriver => "EFI program", _ => "program",
        };

    private static List<(string Key, string Name, bool On, bool Matters, string Hint)> Protection(PEReader pe, PEHeader header)
    {
        var flags = (int)header.DllCharacteristics;
        bool wide = header.Magic == PEMagic.PE32Plus;
        var list = new List<(string, string, bool, bool, string)>
        {
            ("aslr", "random addresses (ASLR)", (flags & 0x40) != 0, true, "link with /DYNAMICBASE"),
            ("dep", "data is never run as code (DEP)", (flags & 0x100) != 0, true, "link with /NXCOMPAT"),
        };
        if (wide) list.Add(("highEntropyAslr", "64-bit random addresses", (flags & 0x20) != 0, false, "link with /HIGHENTROPYVA"));
        if (pe.PEHeaders.CorHeader is null) list.Add(("controlFlowGuard", "Control Flow Guard", (flags & 0x4000) != 0, false, "compile and link with /guard:cf"));
        return list;
    }

    private static string? Net(PEReader pe)
    {
        if (!pe.HasMetadata) return null;
        var md = pe.GetMetadataReader();
        if (!md.IsAssembly) return "module";
        var assembly = md.GetAssemblyDefinition();
        string text = $"{md.GetString(assembly.Name)} {assembly.Version}";
        foreach (var handle in assembly.GetCustomAttributes())
        {
            var attribute = md.GetCustomAttribute(handle);
            if (attribute.Constructor.Kind != HandleKind.MemberReference || md.GetMemberReference((MemberReferenceHandle)attribute.Constructor).Parent is not { Kind: HandleKind.TypeReference } parent) continue;
            if (md.GetString(md.GetTypeReference((TypeReferenceHandle)parent).Name) != "TargetFrameworkAttribute") continue;
            var blob = md.GetBlobReader(attribute.Value);
            if (blob.ReadUInt16() == 1 && blob.ReadSerializedString() is { } target) text += ", " + target.Replace(",Version=v", " ");
        }
        return text;
    }

    private static string? Signer(string path, PEHeader header)
    {
        if (header.CertificateTableDirectory.Size == 0) return null;
        try
        {
            using var certificate = X509Certificate.CreateFromSignedFile(path);
            using var full = new X509Certificate2(certificate);
            return full.GetNameInfo(X509NameType.SimpleName, false);
        }
        catch (CryptographicException) { return "an unreadable certificate"; }
    }

    private static string Access(SectionHeader s)
    {
        var c = s.SectionCharacteristics;
        return string.Join(" ", new[]
        {
            (c & SectionCharacteristics.MemRead) != 0 ? "read" : "", (c & SectionCharacteristics.MemWrite) != 0 ? "write" : "", (c & SectionCharacteristics.MemExecute) != 0 ? "run" : "",
        }.Where(x => x.Length > 0));
    }

    // Import table: 20-byte entries ended by an empty one; delay-load table: 32-byte entries.
    // More than any real program has: a made-up file must not keep dotcode busy or fill the memory.
    private const int MaxDlls = 2000, MaxFunctions = 100_000;

    private static List<Import> Imports(PEReader pe)
    {
        var header = pe.PEHeaders.PEHeader!;
        bool wide = header.Magic == PEMagic.PE32Plus;
        var list = new List<Import>();
        try
        {
            if (header.ImportTableDirectory.Size > 0)
            {
                for (int at = header.ImportTableDirectory.RelativeVirtualAddress; list.Count < MaxDlls; at += 20)
                {
                    var r = pe.GetSectionData(at).GetReader();
                    int names = r.ReadInt32();
                    r.Offset = 12;
                    int name = r.ReadInt32(), addresses = r.ReadInt32();
                    if (name == 0) break;
                    list.Add(new(Text(pe, name), false, Functions(pe, names != 0 ? names : addresses, wide, list)));
                }
            }
            if (header.DelayImportTableDirectory.Size > 0)
            {
                for (int at = header.DelayImportTableDirectory.RelativeVirtualAddress; list.Count < MaxDlls; at += 32)
                {
                    var r = pe.GetSectionData(at).GetReader();
                    int attributes = r.ReadInt32(), name = r.ReadInt32();
                    r.Offset = 16;
                    int names = r.ReadInt32();
                    if (name == 0 || (attributes & 1) == 0) break;   // very old files use addresses instead of offsets
                    list.Add(new(Text(pe, name), true, Functions(pe, names, wide, list)));
                }
            }
        }
        catch (BadImageFormatException) { }
        return list;
    }

    private static List<string> Functions(PEReader pe, int table, bool wide, List<Import> before)
    {
        int left = MaxFunctions - before.Sum(i => i.Functions.Count);
        var list = new List<string>();
        var r = pe.GetSectionData(table).GetReader();
        while (r.RemainingBytes >= (wide ? 8 : 4) && list.Count < left)
        {
            ulong value = wide ? r.ReadUInt64() : r.ReadUInt32();
            if (value == 0) break;
            bool byNumber = wide ? value >> 63 != 0 : value >> 31 != 0;
            list.Add(byNumber ? $"#{value & 0xFFFF}" : Text(pe, (int)(value & 0x7FFFFFFF) + 2));
        }
        return list;
    }

    private static string Text(PEReader pe, int rva)
    {
        var r = pe.GetSectionData(rva).GetReader();
        int length = r.IndexOf(0);
        return length < 0 ? throw new BadImageFormatException() : r.ReadUTF8(length);
    }

    private static List<string> Exports(PEReader pe)
    {
        var directory = pe.PEHeaders.PEHeader!.ExportTableDirectory;
        var list = new List<string>();
        if (directory.Size == 0) return list;
        try
        {
            var r = pe.GetSectionData(directory.RelativeVirtualAddress).GetReader();
            r.Offset = 24;
            int count = r.ReadInt32();
            r.Offset = 32;
            var names = pe.GetSectionData(r.ReadInt32()).GetReader();
            for (int i = 0; i < count && i < MaxFunctions; i++) list.Add(Text(pe, names.ReadInt32()));
        }
        catch (BadImageFormatException) { }
        return list;
    }

    // ------------------------------------------------------------------ the DLLs of a program

    /// <summary>The DLLs of a file and of the DLLs next to it, looked up the way Windows does when the program starts.</summary>
    private static List<Dependency> Dependencies(string file, PEReader pe, List<Import> imports)
    {
        string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        bool x86 = pe.PEHeaders.CoffHeader.Machine == Machine.I386 && pe.PEHeaders.CorHeader is null;
        string system = Path.Combine(windows, x86 && Environment.Is64BitOperatingSystem ? "SysWOW64" : "System32");
        string own = Path.GetDirectoryName(file)!;
        var folders = new List<string> { own, system, windows };
        folders.AddRange((Environment.GetEnvironmentVariable("PATH") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(p => p.Trim().Trim('"')).Where(Path.IsPathRooted));

        var found = new Dictionary<string, Dependency>(StringComparer.OrdinalIgnoreCase);
        var queue = new Queue<(string By, List<Import> Imports, bool Delayed)>([(Path.GetFileName(file), imports, false)]);
        while (queue.Count > 0)
        {
            var (by, list, delayed) = queue.Dequeue();
            foreach (var i in list)
            {
                if (found.TryGetValue(i.Dll, out var known) && (!known.Delayed || i.Delayed || delayed)) continue;
                // API sets are names Windows resolves by itself; there is no such file.
                bool apiSet = i.Dll.StartsWith("api-ms-", StringComparison.OrdinalIgnoreCase) || i.Dll.StartsWith("ext-ms-", StringComparison.OrdinalIgnoreCase);
                string? path = apiSet ? null : folders.Select(f => Path.Combine(f, i.Dll)).FirstOrDefault(File.Exists);
                bool isWindows = apiSet || path is not null && path.StartsWith(windows + "\\", StringComparison.OrdinalIgnoreCase) && Origin(i.Dll) is null;
                found[i.Dll] = new(i.Dll, path, isWindows, i.Delayed || delayed, by);
                if (path is null || isWindows || path.StartsWith(windows + "\\", StringComparison.OrdinalIgnoreCase)) continue;
                try
                {
                    using var next = new PEReader(new MemoryStream(File.ReadAllBytes(path)));
                    if (next.PEHeaders.PEHeader is not null) queue.Enqueue((i.Dll, Imports(next), i.Delayed || delayed));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or BadImageFormatException) { }
            }
        }
        return [.. found.Values];
    }

    private static bool IsDebugRuntime(string dll) =>
        dll.ToLowerInvariant() is "ucrtbased.dll" or "vcruntime140d.dll" or "vcruntime140_1d.dll" or "msvcp140d.dll" or "concrt140d.dll" or "mfc140ud.dll";

    /// <summary>Where a DLL that is not a part of Windows comes from.</summary>
    private static string? Origin(string dll)
    {
        string n = dll.ToLowerInvariant();
        if (IsDebugRuntime(n)) return "It belongs to a debug build: make a release build.";
        if (n.StartsWith("vcruntime") || n.StartsWith("msvcp") || n.StartsWith("concrt") || n.StartsWith("vcomp") || n.StartsWith("mfc1")) return "Install the Microsoft Visual C++ Redistributable, or ship the DLL with the program.";
        if (n.StartsWith("libstdc++") || n.StartsWith("libgcc_s") || n.StartsWith("libwinpthread")) return "It belongs to MinGW: link with -static, or ship the DLL with the program.";
        if (n is "libc++.dll" or "libunwind.dll") return "It belongs to LLVM (MinGW): link with -static, or ship the DLL with the program.";
        if (n.StartsWith("python3")) return "It belongs to Python.";
        if (n.StartsWith("swift") || n == "foundation.dll") return "It belongs to the Swift runtime.";
        return null;
    }

    // ------------------------------------------------------------------ error

    /// <summary>Codes a crashed or unstartable program ends with, and what to do about them.</summary>
    private static readonly Dictionary<uint, (string Name, string Advice)> Known = new()
    {
        [2] = ("ERROR_FILE_NOT_FOUND", "Check the path and the current folder."),
        [3] = ("ERROR_PATH_NOT_FOUND", "A folder in the path does not exist."),
        [5] = ("ERROR_ACCESS_DENIED", "The file is read-only, belongs to another user, or needs administrator rights."),
        [32] = ("ERROR_SHARING_VIOLATION", "Another program has the file open. Close it, often the program you are building."),
        [112] = ("ERROR_DISK_FULL", "Free some space: dotcode clean removes build output."),
        [126] = ("ERROR_MOD_NOT_FOUND", "A DLL, or one it needs, is missing. dotcode binary <file> shows which."),
        [127] = ("ERROR_PROC_NOT_FOUND", "A DLL was found, but it is another version without the function the program needs."),
        [193] = ("ERROR_BAD_EXE_FORMAT", "32-bit and 64-bit files are mixed, or the file is damaged. dotcode binary <file> shows the processor."),
        [206] = ("ERROR_FILENAME_EXCED_RANGE", "The path is too long. Enable long paths in Windows (dotcode doctor) or use a shorter folder."),
        [740] = ("ERROR_ELEVATION_REQUIRED", "The program has to be started as administrator."),
        [1223] = ("ERROR_CANCELLED", "The prompt for administrator rights was declined."),
        [1618] = ("ERROR_INSTALL_ALREADY_RUNNING", "Another installation is running. Wait until it has finished."),
        [3010] = ("ERROR_SUCCESS_REBOOT_REQUIRED", "It worked. Restart the computer to finish."),
        [9009] = ("command not found (cmd.exe)", "The command is not on PATH. dotcode which <tool> looks for it."),
        [14001] = ("ERROR_SXS_CANT_GEN_ACTCTX", "A runtime the program was made with is missing, often an old Visual C++ Redistributable."),
        [0x80000003] = ("STATUS_BREAKPOINT", "A breakpoint or a failed assertion, and no debugger was there."),
        [0xC0000005] = ("STATUS_ACCESS_VIOLATION", "The program used memory that is not its own: a null or freed pointer, or an index out of range."),
        [0xC0000006] = ("STATUS_IN_PAGE_ERROR", "A part of the program could not be read again, for example from a network drive that is gone."),
        [0xC000001D] = ("STATUS_ILLEGAL_INSTRUCTION", "The processor does not know an instruction (built for a newer one, such as AVX), or the program stopped itself on purpose."),
        [0xC000007B] = ("STATUS_INVALID_IMAGE_FORMAT", "32-bit and 64-bit files are mixed. dotcode binary <program> shows the processor and where its DLLs are."),
        [0xC0000094] = ("STATUS_INTEGER_DIVIDE_BY_ZERO", "The program divided a whole number by zero."),
        [0xC00000FD] = ("STATUS_STACK_OVERFLOW", "Endless recursion, or very large local variables."),
        [0xC0000135] = ("STATUS_DLL_NOT_FOUND", "A DLL the program needs is missing. dotcode binary <program> shows which."),
        [0xC0000139] = ("STATUS_ENTRYPOINT_NOT_FOUND", "A DLL was found, but it is another version without the function the program needs."),
        [0xC000013A] = ("STATUS_CONTROL_C_EXIT", "The program was stopped with Ctrl+C, or its window was closed."),
        [0xC0000142] = ("STATUS_DLL_INIT_FAILED", "A DLL was found, but it could not start."),
        [0xC0000374] = ("STATUS_HEAP_CORRUPTION", "The program wrote outside of a block of memory or freed it twice. Find the place with /fsanitize=address."),
        [0xC0000409] = ("STATUS_STACK_BUFFER_OVERRUN", "The program ended itself: abort(), a failed check, or a local array was written past its end."),
        [0xE0434352] = (".NET exception", "A .NET program ended with an exception nobody caught. The Windows event log (Application) has its text."),
        [0xE06D7363] = ("C++ exception", "A C++ program ended with an exception nobody caught."),
    };

    private static int Error(Args a)
    {
        a.MaxPositional(1);
        string text = a.Arg(0, "code").Trim();
        if (!TryCode(text, out uint code)) throw new UsageException($"'{text}' is not a code: a number such as 5, -1073741819 or 0x80070005.");
        // 0x8007xxxx wraps an ordinary Windows error.
        uint inner = (code & 0xFFFF0000) == 0x80070000 ? code & 0xFFFF : code;
        bool known = Known.TryGetValue(inner, out var k);
        string? message = Message(inner);
        Out.Write($"0x{code:X8}", ConsoleColor.White);
        Out.Line($"  {unchecked((int)code)}{(inner != code ? $"  (Windows error {inner})" : "")}{(known ? "  " + k.Name : "")}");
        if (message is not null) Out.Line("  " + message);
        if (known) Out.Line("  " + k.Advice, ConsoleColor.Cyan);
        if (message is null && !known)
        {
            Out.Line("  Windows has no text for this code. Small numbers are often the program's own.", ConsoleColor.Yellow);
            return 1;
        }
        return 0;
    }

    private static bool TryCode(string text, out uint code)
    {
        code = 0;
        if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) return uint.TryParse(text.AsSpan(2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out code);
        if (long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long n) && n is >= int.MinValue and <= uint.MaxValue)
        {
            // 80070005 without 0x is far more often the hexadecimal code a dialog showed.
            if (text.Length == 8 && text[0] == '8') return uint.TryParse(text, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out code);
            code = unchecked((uint)n);
            return true;
        }
        return text.Length <= 8 && uint.TryParse(text, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out code);
    }

    private static string? Message(uint code)
    {
        const uint ignoreInserts = 0x200, fromModule = 0x800, fromSystem = 0x1000;
        bool status = code >> 30 == 3 || code >> 30 == 2 && (code & 0x0FFF0000) == 0;   // NTSTATUS texts are in ntdll.dll
        var buffer = new char[2048];
        foreach (uint language in new uint[] { 0x409, 0 })
        {
            int length = status ? FormatMessage(ignoreInserts | fromModule, GetModuleHandle("ntdll.dll"), code, language, buffer, buffer.Length, 0) : 0;
            if (length == 0) length = FormatMessage(ignoreInserts | fromSystem, 0, code, language, buffer, buffer.Length, 0);
            if (length == 0) continue;
            string text = string.Join(" ", new string(buffer, 0, length).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            // "{Bad Image} %hs is either not ...": the title, and gaps Windows fills only for the program that failed.
            if (text.StartsWith('{') && text.IndexOf('}') is > 0 and var end) text = text[(end + 1)..].TrimStart();
            return Gap().IsMatch(text) ? Known.ContainsKey(code) ? null : Gap().Replace(text, "...") : text;
        }
        return null;
    }

    [System.Text.RegularExpressions.GeneratedRegex(@"(0x)?%(\d+|[a-zA-Z]+)")]
    private static partial System.Text.RegularExpressions.Regex Gap();

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "FormatMessageW", SetLastError = true)]
    private static extern int FormatMessage(uint flags, nint source, uint messageId, uint languageId, char[] buffer, int size, nint arguments);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetModuleHandleW")]
    private static extern nint GetModuleHandle(string name);
}
