using System.Collections.Concurrent;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Code18.IDE.Models;

/// <summary>
/// File logos for the project tree, tabs and the document list: always 16 px (the logos are 128 px images, and a
/// list that does not size its icons would show them that large), and in Aero Dark the black and grey logos
/// (Markdown, Rust, JSON, Bash ...) are drawn light so they stay visible on the dark background.
/// </summary>
public static class FileIcons
{
    private static readonly ConcurrentDictionary<(string Key, bool Dark), ImageSource?> Cache = new();
    private static readonly ConcurrentDictionary<(string Key, bool Dark), ImageSource?> Pictures = new();

    /// <summary>True while the Aero Dark window theme is on (set by the main window).</summary>
    public static bool Dark { get; set; }

    /// <summary>
    /// The full-size logo for the current window theme (start page tiles and lists). .code 18's own marks (Build Tools)
    /// are drawn, not pictures, and look the same on both backgrounds.
    /// </summary>
    public static ImageSource? Picture(string key) => Pictures.GetOrAdd((key, Dark), static k =>
        Code18.Branding.Logos.Get(k.Key) switch
        {
            BitmapSource logo => k.Dark ? ForDarkBackground(logo) : logo,
            { } drawn => drawn,
            null => null,
        });

    /// <summary>The logo as a 16 px icon for the current window theme (tree, tabs, lists).</summary>
    public static ImageSource? Logo(string key) => Cache.GetOrAdd((key, Dark), static k =>
    {
        if (Picture(k.Key) is not { } source) return null;
        var image = new DrawingImage(new ImageDrawing(source, new Rect(0, 0, 16, 16)));
        image.Freeze();
        return image;
    });

    /// <summary>
    /// A logo made mostly of black or grey gets its greys inverted (Markdown, Rust, Bash); a dark or dull coloured logo
    /// (Lua, NuGet, Gradle, Electron) is lifted towards white. Bright, colourful logos stay as they are.
    /// </summary>
    private static BitmapSource ForDarkBackground(BitmapSource logo)
    {
        var bgra = new FormatConvertedBitmap(logo, PixelFormats.Bgra32, null, 0);
        int w = bgra.PixelWidth, h = bgra.PixelHeight, stride = w * 4;
        var px = new byte[stride * h];
        bgra.CopyPixels(px, stride, 0);

        int opaque = 0, darkGrey = 0;
        double lum = 0, sat = 0;
        for (int i = 0; i < px.Length; i += 4)
        {
            if (px[i + 3] < 60) continue;
            opaque++;
            byte b = px[i], g = px[i + 1], r = px[i + 2];
            int max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
            if (max - min < 40 && max < 110) darkGrey++;
            lum += (r * 30 + g * 59 + b * 11) / 100.0;
            sat += max == 0 ? 0 : (max - min) / (double)max;
        }
        if (opaque == 0) return logo;
        lum /= opaque;
        sat /= opaque;

        if (darkGrey >= opaque * 0.45)
        {
            // Premultiplied-free BGRA: invert only the grey pixels, so coloured details keep their colour.
            for (int i = 0; i < px.Length; i += 4)
            {
                if (px[i + 3] == 0) continue;
                byte b = px[i], g = px[i + 1], r = px[i + 2];
                int max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
                if (max - min >= 40) continue;
                int light = Math.Clamp(235 - (r * 30 + g * 59 + b * 11) / 100, 40, 235);
                px[i] = px[i + 1] = px[i + 2] = (byte)light;
            }
        }
        else if (lum < 60 || (lum < 120 && sat < 0.6))
        {
            double k = Math.Clamp((165 - lum) / (255 - lum), 0.25, 0.7);
            for (int i = 0; i < px.Length; i += 4)
            {
                if (px[i + 3] == 0) continue;
                for (int c = 0; c < 3; c++) px[i + c] = (byte)(px[i + c] + (255 - px[i + c]) * k);
            }
        }
        else return logo;

        var result = BitmapSource.Create(w, h, logo.DpiX, logo.DpiY, PixelFormats.Bgra32, null, px, stride);
        result.Freeze();
        return result;
    }
}
