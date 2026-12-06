using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Code18.Branding;

public enum Code18Icon
{
    /// <summary>.code 18 IDE application icon.</summary>
    Ide,
    /// <summary>.code 18 Redistributable (runtime) application icon.</summary>
    Runtime,
    /// <summary>Document icon for .code files.</summary>
    CodeFile,
    /// <summary>Document icon for .code18 files.</summary>
    Code18File,
    /// <summary>Installer icon.</summary>
    Setup,
}

/// <summary>
/// Generates the glass .ico files (16–256 px, 32-bit PNG frames) entirely in code with WPF vector rendering:
/// gradient body, light inner rim, specular top highlight and a soft drop shadow.
/// </summary>
public static class IconFactory
{
    public static readonly int[] Sizes = [16, 20, 24, 32, 40, 48, 64, 96, 128, 256];

    public static readonly IReadOnlyDictionary<Code18Icon, string> FileNames = new Dictionary<Code18Icon, string>
    {
        [Code18Icon.Ide] = "ide.ico",
        [Code18Icon.Runtime] = "runtime.ico",
        [Code18Icon.CodeFile] = "code.ico",
        [Code18Icon.Code18File] = "code18.ico",
        [Code18Icon.Setup] = "setup.ico",
    };

    /// <summary>Writes all icons into a directory (ide.ico, runtime.ico, code.ico, code18.ico, setup.ico).</summary>
    public static void WriteAll(string directory)
    {
        Directory.CreateDirectory(directory);
        foreach (var (kind, file) in FileNames)
            WriteIco(kind, Path.Combine(directory, file));
    }

    public static void WriteIco(Code18Icon kind, string path) => File.WriteAllBytes(path, CreateIco(kind));

    public static byte[] CreateIco(Code18Icon kind) => OnSta(() =>
    {
        var frames = Sizes.Select(s => RenderPng(kind, s)).ToList();
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms);
        w.Write((ushort)0);            // reserved
        w.Write((ushort)1);            // type: icon
        w.Write((ushort)frames.Count); // image count
        int offset = 6 + 16 * frames.Count;
        for (int i = 0; i < frames.Count; i++)
        {
            int s = Sizes[i];
            w.Write((byte)(s >= 256 ? 0 : s)); // width (0 = 256)
            w.Write((byte)(s >= 256 ? 0 : s)); // height
            w.Write((byte)0);                  // palette colours
            w.Write((byte)0);                  // reserved
            w.Write((ushort)1);                // colour planes
            w.Write((ushort)32);               // bits per pixel
            w.Write(frames[i].Length);         // bytes in resource
            w.Write(offset);                   // data offset
            offset += frames[i].Length;
        }
        foreach (var f in frames) w.Write(f);
        w.Flush();
        return ms.ToArray();
    });

    /// <summary>A frozen ImageSource of the icon for use inside WPF windows.</summary>
    public static ImageSource CreateImage(Code18Icon kind, int size)
    {
        var img = new DrawingImage(BuildDrawing(kind, size));
        img.Freeze();
        return img;
    }

    public static byte[] RenderPng(Code18Icon kind, int size)
    {
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
            dc.DrawDrawing(BuildDrawing(kind, size));
        var bmp = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(visual);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bmp));
        using var ms = new MemoryStream();
        encoder.Save(ms);
        return ms.ToArray();
    }

    // ------------------------------------------------------------------ artwork (16-unit design grid)

    private static Drawing BuildDrawing(Code18Icon kind, int size)
    {
        var g = new DrawingGroup();
        using (var dc = g.Open())
        {
            dc.PushTransform(new ScaleTransform(size / 16.0, size / 16.0));
            bool detailed = size >= 48;
            switch (kind)
            {
                case Code18Icon.Ide: DrawMark(dc); break;
                case Code18Icon.Runtime: DrawTile(dc, RuntimeBrush(), "#FF0D4A5A", detailed); Fill(dc, "M5.2,3.6 L12.6,8 L5.2,12.4 Z", Brushes.White); Gloss(dc); break;
                case Code18Icon.Setup: DrawMark(dc); DrawSetupBadge(dc); break;
                case Code18Icon.CodeFile: DrawDocument(dc, detailed, ".code", code18: false); break;
                case Code18Icon.Code18File: DrawDocument(dc, detailed, ".code18", code18: true); break;
            }
            dc.Pop();
        }
        g.Freeze();
        return g;
    }

    private static void DrawTile(DrawingContext dc, Brush fill, string edge, bool shadow)
    {
        if (shadow) dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(0x40, 0, 0, 0)), null, new Rect(0.9, 1.1, 14.6, 14.6), 3.4, 3.4);
        var r = shadow ? new Rect(0.5, 0.5, 14.6, 14.6) : new Rect(0.5, 0.5, 15, 15);
        dc.DrawRoundedRectangle(fill, new Pen(Hex(edge), 0.5), r, 3.4, 3.4);
        dc.DrawRoundedRectangle(null, new Pen(new SolidColorBrush(Color.FromArgb(0x90, 255, 255, 255)), 0.5), Rect.Inflate(r, -0.7, -0.7), 2.8, 2.8);
    }

    /// <summary>The .code 18 mark: one ribbon folded into "&lt;/". The slash runs under the lower arm.</summary>
    private static void DrawMark(DrawingContext dc)
    {
        Fill(dc, "M9.25,14 H12 L15,2 H12.25 Z", Span(14, 2, ("#FF0D3A94", 0), ("#FF1F68D6", 0.55), ("#FF3A93F5", 1)));
        Fill(dc, "M1,8 H4.5 L10.5,14 H7 Z", Span(8, 14, ("#FF1A5CC8", 0), ("#FF2676E2", 1)));
        Fill(dc, "M7,2 H10.5 L4.5,8 H1 Z", Span(2, 8, ("#FF4FA8FF", 0), ("#FF3189F0", 1)));
    }

    private static void DrawSetupBadge(DrawingContext dc)
    {
        dc.DrawEllipse(Hex("#FFFFFFFF"), null, new Point(12.2, 12.2), 3.8, 3.8);
        dc.DrawEllipse(Hex("#FF1F68D6"), null, new Point(12.2, 12.2), 3.1, 3.1);
        Fill(dc, "M11.6,10 H12.8 V12.2 H14 L12.2,14.2 L10.4,12.2 H11.6 Z", Brushes.White);
    }

    private static Brush Span(double y1, double y2, params (string Color, double Offset)[] stops) => Freeze(new LinearGradientBrush(
        new GradientStopCollection(stops.Select(s => new GradientStop(C(s.Color), s.Offset))), new Point(0, y1), new Point(0, y2)) { MappingMode = BrushMappingMode.Absolute });

    private static void DrawDocument(DrawingContext dc, bool detailed, string label, bool code18)
    {
        var paperPen = new Pen(Hex("#FF7F93AC"), detailed ? 0.28 : 0.5);
        Fill(dc, "M3.3,1.3 H10.3 L13.8,4.8 V15.3 H3.3 Z", new SolidColorBrush(Color.FromArgb(0x38, 0, 0, 0)));
        dc.DrawGeometry(Gradient(45, "#FFFFFFFF", "#FFDCE5F0"), paperPen, Geometry.Parse("M2.5,0.5 H9.5 L13,4 V14.5 H2.5 Z"));
        dc.DrawGeometry(Gradient(45, "#FFE9EFF6", "#FFAFC0D4"), paperPen, Geometry.Parse("M9.5,0.5 V4 H13 Z"));
        if (detailed)
        {
            var line = new Pen(Hex("#FF9DB0C8"), 0.4);
            dc.DrawGeometry(null, line, Geometry.Parse("M4,2.6 H8.5 M4,3.9 H8.5"));
            Text(dc, label, 1.75, new Point(3.0, 13.6), Hex("#FF33475F"), FontWeights.Bold);
        }

        // Badge sits higher on large sizes so the extension label stays readable.
        double dy = detailed ? -1.6 : 0;
        if (code18)
        {
            double r = detailed ? 4.3 : 5;
            var center = new Point(detailed ? 10.4 : 10, 9.3 + dy);
            dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(0x38, 0, 0, 0)), null, new Point(center.X + 0.3, center.Y + 0.5), r, r);
            dc.DrawEllipse(Vertical("#FFD3B2F7", "#FF8E55DA", "#FF5A27A6"), new Pen(Hex("#FF451C82"), 0.3), center, r, r);
            dc.PushTransform(new TransformGroup
            {
                Children =
                {
                    new TranslateTransform(-10, -9.3),
                    new ScaleTransform(r / 5, r / 5),
                    new TranslateTransform(center.X, center.Y),
                },
            });
            Fill(dc, "M10.9,5.6 L8.1,9.9 H10 L9.2,13 L12.2,8.6 H10.3 L11.3,5.6 Z", Brushes.White);
            Fill(dc, "M6.2,8.3 C6.6,6.1 8.2,4.9 10,4.9 C11.8,4.9 13.4,6.1 13.8,8.3 C11.3,7.5 8.7,7.5 6.2,8.3 Z", GlossBrush());
            dc.Pop();
        }
        else
        {
            dc.PushTransform(new TranslateTransform(detailed ? 0.4 : 0, dy));
            dc.DrawRoundedRectangle(Vertical("#FF9CF0E6", "#FF27B3A4", "#FF127A70"), new Pen(Hex("#FF0D5F57"), 0.3), new Rect(4.6, 5.4, 10, 7.4), 1.8, 1.8);
            var pen = new Pen(Brushes.White, 1.1) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
            dc.DrawGeometry(null, pen, Geometry.Parse("M7.8,7.1 L6.3,9.1 L7.8,11.1 M11.4,7.1 L12.9,9.1 L11.4,11.1"));
            Fill(dc, "M5.2,6 H14 V7.8 C11,8.3 8,8.7 5.2,9.4 Z", GlossBrush());
            dc.Pop();
        }
    }

    private static void Gloss(DrawingContext dc) =>
        Fill(dc, "M1,4 C1,2.1 2.1,1 4,1 H11.6 C13.5,1 14.6,2.1 14.6,4 V6.2 C10.2,8 5.6,8 1,7.2 Z", GlossBrush());

    private static void Fill(DrawingContext dc, string path, Brush brush) => dc.DrawGeometry(brush, null, Geometry.Parse(path));

    private static void Text(DrawingContext dc, string text, double em, Point origin, Brush brush, FontWeight weight)
    {
        var ft = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, weight, FontStretches.Normal), em, brush, 1.0);
        dc.DrawText(ft, new Point(origin.X, origin.Y - ft.Baseline));
    }

    private static Brush RuntimeBrush() => Diagonal("#FF5FE0C8", "#FF16968C", "#FF1A5FB0");

    private static Brush GlossBrush() => Freeze(new LinearGradientBrush(Color.FromArgb(0xE6, 255, 255, 255), Color.FromArgb(0x0F, 255, 255, 255), 90));

    private static Brush Diagonal(string a, string b, string c) => Freeze(new LinearGradientBrush(
        [new GradientStop(C(a), 0), new GradientStop(C(b), 0.55), new GradientStop(C(c), 1)], new Point(0, 0), new Point(1, 1)));

    private static Brush Vertical(string a, string b, string c) => Freeze(new LinearGradientBrush(
        [new GradientStop(C(a), 0), new GradientStop(C(b), 0.5), new GradientStop(C(c), 1)], new Point(0, 0), new Point(0, 1)));

    private static Brush Gradient(double angle, string a, string b) => Freeze(new LinearGradientBrush(C(a), C(b), angle));

    private static SolidColorBrush Hex(string c) => (SolidColorBrush)Freeze(new SolidColorBrush(C(c)));

    private static Color C(string hex) => (Color)ColorConverter.ConvertFromString(hex);

    private static Brush Freeze(Brush b)
    {
        b.Freeze();
        return b;
    }

    private static T OnSta<T>(Func<T> work)
    {
        if (Thread.CurrentThread.GetApartmentState() == ApartmentState.STA) return work();
        T result = default!;
        Exception? error = null;
        var t = new Thread(() =>
        {
            try { result = work(); }
            catch (Exception ex) { error = ex; }
        });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        t.Join();
        if (error is not null) throw new InvalidOperationException("Icon rendering failed.", error);
        return result;
    }
}
