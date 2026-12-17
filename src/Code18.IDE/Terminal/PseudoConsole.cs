using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Code18.IDE.Terminal;

/// <summary>
/// A shell running in a Windows pseudo console (ConPTY, Windows 10 1809 and later): the same console host Windows
/// Terminal uses, so colours, cursor movement, full-screen programs and Ctrl+C behave as in a real console window.
/// Output arrives as UTF-8 text with VT sequences; input is written as the keys the terminal sends.
/// </summary>
public sealed class PseudoConsole : IDisposable
{
    private readonly IntPtr _console;
    private readonly SafeFileHandle _process;
    private readonly FileStream _input;
    private readonly FileStream _output;
    private readonly Thread _reader;
    private int _disposed;

    /// <summary>Output text (UTF-8 decoded, VT sequences included). Raised on a background thread.</summary>
    public event Action<string>? Output;

    /// <summary>The shell ended; the argument is its exit code. Raised on a background thread.</summary>
    public event Action<int>? Exited;

    public int ProcessId { get; }

    private PseudoConsole(IntPtr console, SafeFileHandle process, int pid, FileStream input, FileStream output)
    {
        _console = console;
        _process = process;
        ProcessId = pid;
        _input = input;
        _output = output;
        _reader = new Thread(ReadLoop) { IsBackground = true, Name = "Terminal output" };
    }

    /// <summary>Starts <paramref name="commandLine"/> in a new pseudo console of the given size.</summary>
    public static PseudoConsole Start(string commandLine, string workingDirectory, IReadOnlyDictionary<string, string> environment, short columns, short rows)
    {
        if (!CreatePipe(out var inputRead, out var inputWrite, IntPtr.Zero, 0)) throw new Win32Exception();
        if (!CreatePipe(out var outputRead, out var outputWrite, IntPtr.Zero, 0)) throw new Win32Exception();

        // Inherit the cursor: the console continues below the lines already shown (the banner) instead of clearing them.
        int hr = CreatePseudoConsole(new Coord(Math.Max((short)2, columns), Math.Max((short)1, rows)), inputRead, outputWrite, InheritCursor, out IntPtr console);
        // The console host owns its ends of the pipes now.
        inputRead.Dispose();
        outputWrite.Dispose();
        if (hr != 0) throw new Win32Exception(hr);

        IntPtr attributes = IntPtr.Zero;
        try
        {
            IntPtr size = IntPtr.Zero;
            InitializeProcThreadAttributeList(IntPtr.Zero, 1, 0, ref size);
            attributes = Marshal.AllocHGlobal(size);
            if (!InitializeProcThreadAttributeList(attributes, 1, 0, ref size)) throw new Win32Exception();
            if (!UpdateProcThreadAttribute(attributes, 0, (IntPtr)ProcThreadAttributePseudoConsole, console, IntPtr.Size, IntPtr.Zero, IntPtr.Zero))
                throw new Win32Exception();

            var startup = new StartupInfoEx { StartupInfo = { cb = Marshal.SizeOf<StartupInfoEx>() }, AttributeList = attributes };
            string block = string.Concat(environment.OrderBy(e => e.Key, StringComparer.OrdinalIgnoreCase).Select(e => $"{e.Key}={e.Value}\0")) + "\0";
            IntPtr env = Marshal.StringToHGlobalUni(block);
            try
            {
                var cmd = new StringBuilder(commandLine);
                if (!CreateProcess(null, cmd, IntPtr.Zero, IntPtr.Zero, false, ExtendedStartupInfoPresent | CreateUnicodeEnvironment,
                                   env, workingDirectory, ref startup, out var info))
                {
                    int error = Marshal.GetLastWin32Error();
                    ClosePseudoConsole(console);
                    throw new Win32Exception(error);
                }
                CloseHandle(info.hThread);
                var terminal = new PseudoConsole(console, new SafeFileHandle(info.hProcess, true), info.dwProcessId,
                    new FileStream(inputWrite, FileAccess.Write, 1), new FileStream(outputRead, FileAccess.Read, 1 << 14));
                terminal._reader.Start();
                return terminal;
            }
            finally
            {
                Marshal.FreeHGlobal(env);
            }
        }
        finally
        {
            if (attributes != IntPtr.Zero)
            {
                DeleteProcThreadAttributeList(attributes);
                Marshal.FreeHGlobal(attributes);
            }
        }
    }

    public void Write(string text)
    {
        if (_disposed != 0 || text.Length == 0) return;
        try
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            _input.Write(bytes, 0, bytes.Length);
            _input.Flush();
        }
        catch (IOException) { }
        catch (ObjectDisposedException) { }
    }

    public void Resize(short columns, short rows)
    {
        if (_disposed != 0) return;
        ResizePseudoConsole(_console, new Coord(Math.Max((short)2, columns), Math.Max((short)1, rows)));
    }

    private void ReadLoop()
    {
        var decoder = Encoding.UTF8.GetDecoder();
        var bytes = new byte[1 << 14];
        var chars = new char[(1 << 14) + 4];
        try
        {
            int n;
            while ((n = _output.Read(bytes, 0, bytes.Length)) > 0)
            {
                int count = decoder.GetChars(bytes, 0, n, chars, 0);
                if (count > 0) Output?.Invoke(new string(chars, 0, count));
            }
        }
        catch (IOException) { }
        catch (ObjectDisposedException) { }
    }

    /// <summary>Waits for the shell in the background and reports its end.</summary>
    public void WatchExit() => Task.Run(() =>
    {
        WaitForSingleObject(_process.DangerousGetHandle(), Infinite);
        GetExitCodeProcess(_process.DangerousGetHandle(), out int code);
        Exited?.Invoke(code);
    });

    /// <summary>Ends the console: Windows closes the shell and every program it started in this console.</summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        // The shell and every program started in it end with the tab, also ones that ignore the console closing.
        try
        {
            using var shell = System.Diagnostics.Process.GetProcessById(ProcessId);
            shell.Kill(entireProcessTree: true);
        }
        catch (ArgumentException) { }
        catch (InvalidOperationException) { }
        catch (Win32Exception) { }
        try { _input.Dispose(); } catch (IOException) { }
        // ClosePseudoConsole waits until the output is read; the reader thread keeps reading until the pipe closes.
        var console = _console;
        Task.Run(() =>
        {
            ClosePseudoConsole(console);
            try { _output.Dispose(); } catch (IOException) { }
            _process.Dispose();
        });
    }

    // ------------------------------------------------------------------ Win32

    private const uint ExtendedStartupInfoPresent = 0x00080000;
    private const uint InheritCursor = 0x1;
    private const uint CreateUnicodeEnvironment = 0x00000400;
    private const int ProcThreadAttributePseudoConsole = 0x00020016;
    private const uint Infinite = 0xFFFFFFFF;

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct Coord(short x, short y)
    {
        public readonly short X = x;
        public readonly short Y = y;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct StartupInfo
    {
        public int cb;
        public string lpReserved, lpDesktop, lpTitle;
        public int dwX, dwY, dwXSize, dwYSize, dwXCountChars, dwYCountChars, dwFillAttribute, dwFlags;
        public short wShowWindow, cbReserved2;
        public IntPtr lpReserved2, hStdInput, hStdOutput, hStdError;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct StartupInfoEx
    {
        public StartupInfo StartupInfo;
        public IntPtr AttributeList;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessInformation
    {
        public IntPtr hProcess, hThread;
        public int dwProcessId, dwThreadId;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CreatePipe(out SafeFileHandle read, out SafeFileHandle write, IntPtr attributes, int size);

    [DllImport("kernel32.dll")]
    private static extern int CreatePseudoConsole(Coord size, SafeFileHandle input, SafeFileHandle output, uint flags, out IntPtr console);

    [DllImport("kernel32.dll")]
    private static extern int ResizePseudoConsole(IntPtr console, Coord size);

    [DllImport("kernel32.dll")]
    private static extern void ClosePseudoConsole(IntPtr console);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool InitializeProcThreadAttributeList(IntPtr list, int count, int flags, ref IntPtr size);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool UpdateProcThreadAttribute(IntPtr list, uint flags, IntPtr attribute, IntPtr value, IntPtr size, IntPtr previous, IntPtr returnSize);

    [DllImport("kernel32.dll")]
    private static extern void DeleteProcThreadAttributeList(IntPtr list);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode, EntryPoint = "CreateProcessW")]
    private static extern bool CreateProcess(string? application, StringBuilder commandLine, IntPtr processAttributes, IntPtr threadAttributes,
        bool inheritHandles, uint flags, IntPtr environment, string currentDirectory, ref StartupInfoEx startup, out ProcessInformation info);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(IntPtr handle);

    [DllImport("kernel32.dll")]
    private static extern uint WaitForSingleObject(IntPtr handle, uint milliseconds);

    [DllImport("kernel32.dll")]
    private static extern bool GetExitCodeProcess(IntPtr process, out int code);
}
