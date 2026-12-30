using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Code18.Toolchains;

/// <summary>Checks the digital signature of a downloaded program whose publisher gives no checksum for it.</summary>
public static class Authenticode
{
    /// <summary>The signature is valid, Windows trusts it, and its certificate was issued to <paramref name="organization"/>.</summary>
    public static bool IsSignedBy(string file, string organization)
    {
        if (!IsValid(file)) return false;
        try
        {
#pragma warning disable SYSLIB0057 // the only way .NET has to read the certificate of a signed file
            using var certificate = new X509Certificate2(X509Certificate.CreateFromSignedFile(file));
#pragma warning restore SYSLIB0057
            foreach (var part in certificate.SubjectName.EnumerateRelativeDistinguishedNames())
                if (!part.HasMultipleElements && part.GetSingleElementType().Value == "2.5.4.10" && part.GetSingleElementValue() == organization) return true;
            return false;
        }
        catch (CryptographicException) { return false; }
    }

    private static bool IsValid(string file)
    {
        IntPtr path = Marshal.StringToCoTaskMemUni(file), info = Marshal.AllocCoTaskMem(Marshal.SizeOf<FileInfoData>());
        try
        {
            Marshal.StructureToPtr(new FileInfoData { Size = (uint)Marshal.SizeOf<FileInfoData>(), Path = path }, info, false);
            // No window, the whole chain with its revocation, one file; the state is closed right after.
            var data = new TrustData { Size = (uint)Marshal.SizeOf<TrustData>(), Interface = 2, Revocation = 1, Kind = 1, File = info, Action = 1, Flags = 0x80 };
            var action = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");
            int result = WinVerifyTrust(new IntPtr(-1), ref action, ref data);
            data.Action = 2;
            WinVerifyTrust(new IntPtr(-1), ref action, ref data);
            return result == 0;
        }
        finally
        {
            Marshal.FreeCoTaskMem(info);
            Marshal.FreeCoTaskMem(path);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FileInfoData
    {
        public uint Size;
        public IntPtr Path, Handle, KnownSubject;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct TrustData
    {
        public uint Size;
        public IntPtr PolicyData, SipData;
        public uint Interface, Revocation, Kind;
        public IntPtr File;
        public uint Action;
        public IntPtr State, Url;
        public uint Flags, Context;
        public IntPtr Signature;
    }

    [DllImport("wintrust.dll", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int WinVerifyTrust(IntPtr window, ref Guid action, ref TrustData data);
}
