using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace Code18.Branding;

/// <summary>
/// Real window glass behind WPF content.
///   Windows 11 22H2+ : DWM system backdrop (Acrylic), dark frame.
///   Windows 10       : Aero-style blur behind (SetWindowCompositionAttribute) tinted with the given colour.
/// The window's own gradients stay semi-opaque, so the UI still looks right where glass is unavailable
/// (Remote Desktop, transparency effects disabled, high-contrast).
/// </summary>
public static class GlassEffect
{
    public static int OsBuild => Environment.OSVersion.Version.Build;
    public static bool SupportsSystemBackdrop => OsBuild >= 22621;

    /// <summary>Call from SourceInitialized (or later). Returns true if a glass effect was applied.</summary>
    public static bool Apply(Window window, Color tint, bool darkFrame = true)
    {
        var hwnd = new WindowInteropHelper(window).EnsureHandle();
        if (hwnd == IntPtr.Zero || !TransparencyEnabled()) return false;
        try
        {
            if (HwndSource.FromHwnd(hwnd) is { CompositionTarget: { } target } && !window.AllowsTransparency)
                target.BackgroundColor = Colors.Transparent;

            if (darkFrame && OsBuild >= 18985)
            {
                int on = 1;
                DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref on, sizeof(int));
            }

            if (SupportsSystemBackdrop)
            {
                var margins = new Margins { Left = -1, Right = -1, Top = -1, Bottom = -1 };
                DwmExtendFrameIntoClientArea(hwnd, ref margins);
                int backdrop = DWMSBT_TRANSIENTWINDOW;
                return DwmSetWindowAttribute(hwnd, DWMWA_SYSTEMBACKDROP_TYPE, ref backdrop, sizeof(int)) == 0;
            }

            if (!window.AllowsTransparency)
            {
                var margins = new Margins { Left = -1, Right = -1, Top = -1, Bottom = -1 };
                DwmExtendFrameIntoClientArea(hwnd, ref margins);
            }
            return EnableBlurBehind(hwnd, tint);
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or COMException)
        {
            return false;
        }
    }

    /// <summary>Applies glass automatically once the window handle exists.</summary>
    public static void AttachOnLoad(Window window, Color tint, bool darkFrame = true)
    {
        if (new WindowInteropHelper(window).Handle != IntPtr.Zero) Apply(window, tint, darkFrame);
        else window.SourceInitialized += (_, _) => Apply(window, tint, darkFrame);
    }

    private static bool EnableBlurBehind(IntPtr hwnd, Color tint)
    {
        var accent = new AccentPolicy
        {
            AccentState = ACCENT_ENABLE_BLURBEHIND,
            AccentFlags = 2,
            GradientColor = (uint)(tint.A << 24 | tint.B << 16 | tint.G << 8 | tint.R),
        };
        int size = Marshal.SizeOf<AccentPolicy>();
        IntPtr ptr = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.StructureToPtr(accent, ptr, false);
            var data = new WindowCompositionAttributeData { Attribute = WCA_ACCENT_POLICY, Data = ptr, SizeOfData = size };
            return SetWindowCompositionAttribute(hwnd, ref data) != 0;
        }
        finally
        {
            Marshal.FreeHGlobal(ptr);
        }
    }

    /// <summary>Respects "Settings > Personalization > Colors > Transparency effects".</summary>
    public static bool TransparencyEnabled()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("EnableTransparency") is not int v || v != 0;
        }
        catch (Exception) { return true; }
    }

    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;
    private const int DWMSBT_TRANSIENTWINDOW = 3;
    private const int WCA_ACCENT_POLICY = 19;
    private const int ACCENT_ENABLE_BLURBEHIND = 3;

    [StructLayout(LayoutKind.Sequential)]
    private struct Margins { public int Left, Right, Top, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct AccentPolicy
    {
        public int AccentState;
        public int AccentFlags;
        public uint GradientColor;
        public int AnimationId;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowCompositionAttributeData
    {
        public int Attribute;
        public IntPtr Data;
        public int SizeOfData;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    [DllImport("dwmapi.dll")]
    private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref Margins margins);

    [DllImport("user32.dll")]
    private static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);
}
