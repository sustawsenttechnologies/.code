using System.Runtime.InteropServices;

namespace Code18.Toolchains;

/// <summary>
/// Where Windows looks for a DLL that is loaded by name. Without this, the current folder and PATH are searched too, and
/// the current folder of the editor is often a project somebody else made.
/// </summary>
public static class LibrarySearch
{
    private const uint ApplicationFolder = 0x200, AddedFolders = 0x400, System32 = 0x800;

    /// <summary>Windows only, not even the folder of the program (Setup, which runs from the downloads folder).</summary>
    public static void WindowsOnly() => SetDefaultDllDirectories(System32 | AddedFolders);

    /// <summary>The folder of the program and Windows (the editor, which is installed in a folder of its own).</summary>
    public static void ProgramAndWindows() => SetDefaultDllDirectories(ApplicationFolder | System32 | AddedFolders);

    [DllImport("kernel32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool SetDefaultDllDirectories(uint flags);
}
