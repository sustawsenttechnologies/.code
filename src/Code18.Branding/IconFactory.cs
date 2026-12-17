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
    /// <summary>Document icon for .txt18 text files (the .code 18 text format).</summary>
    Txt18File,
    /// <summary>.code 18 Build Tools: the mark with a second slash, in orange.</summary>
    BuildTools,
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
        [Code18Icon.Txt18File] = "txt18.ico",
        [Code18Icon.BuildTools] = "buildtools.ico",
    };

    /// <summary>Language logos that get a source-file icon (file name: source-&lt;key&gt;.ico).</summary>
    public static readonly string[] SourceLogos =
        new[] { "python", "csharp", "fsharp", "vb", "c", "cplusplus", "rust", "go", "zig", "javascript", "typescript", "java", "kotlin", "php", "ruby", "dart", "swift", "visualstudio" }
            .Concat(DevFileTypes.Logos.Select(l => l.Logo)).Distinct().ToArray();

    public static string SourceIconName(string logoKey) => $"source-{logoKey}.ico";

    /// <summary>Writes all icons into a directory (ide.ico, code.ico, code18.ico, setup.ico, source-&lt;language&gt;.ico ...).</summary>
    public static void WriteAll(string directory)
    {
        Directory.CreateDirectory(directory);
        foreach (var (kind, file) in FileNames)
            WriteIco(kind, Path.Combine(directory, file));
        foreach (string key in SourceLogos)
            File.WriteAllBytes(Path.Combine(directory, SourceIconName(key)), CreateSourceIco(key));
    }

    public static void WriteIco(Code18Icon kind, string path) => File.WriteAllBytes(path, CreateIco(kind));

    public static byte[] CreateIco(Code18Icon kind) => OnSta(() => Pack(Sizes.Select(s => RenderPng(BuildDrawing(kind, s), s)).ToList()));

    /// <summary>Source-file icon: a page with the .code 18 mark and the language logo in the lower right corner.</summary>
    public static byte[] CreateSourceIco(string logoKey) => OnSta(() =>
    {
        var logo = Logos.Get(logoKey);
        return Pack(Sizes.Select(s => RenderPng(BuildSourceDrawing(logo, s), s)).ToList());
    });

    public static ImageSource CreateSourceImage(string logoKey, int size)
    {
        var img = new DrawingImage(BuildSourceDrawing(Logos.Get(logoKey), size));
        img.Freeze();
        return img;
    }

    private static byte[] Pack(List<byte[]> frames)
    {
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
    }

    /// <summary>A frozen ImageSource of the icon for use inside WPF windows.</summary>
    public static ImageSource CreateImage(Code18Icon kind, int size)
    {
        var img = new DrawingImage(BuildDrawing(kind, size));
        img.Freeze();
        return img;
    }

    public static byte[] RenderPng(Code18Icon kind, int size) => OnSta(() => RenderPng(BuildDrawing(kind, size), size));

    private static byte[] RenderPng(Drawing drawing, int size)
    {
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
            dc.DrawDrawing(drawing);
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
                // The extension sits in the corner plate where other source files show their language logo.
                case Code18Icon.Txt18File: DrawSourcePage(dc, detailed, null, ShellIntegration.TextExtension); break;
                case Code18Icon.BuildTools: DrawBuildToolsMark(dc); break;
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
    private static void DrawMark(DrawingContext dc, bool teal = false)
    {
        if (teal)
        {
            // The same mark in the teal of .code files (compact programs).
            Fill(dc, "M9.25,14 H12 L15,2 H12.25 Z", Span(14, 2, ("#FF0B5E57", 0), ("#FF15968A", 0.55), ("#FF3CCBB8", 1)));
            Fill(dc, "M1,8 H4.5 L10.5,14 H7 Z", Span(8, 14, ("#FF12857A", 0), ("#FF1EA898", 1)));
            Fill(dc, "M7,2 H10.5 L4.5,8 H1 Z", Span(2, 8, ("#FF6FE3D2", 0), ("#FF2DBBA9", 1)));
            return;
        }
        Fill(dc, "M9.25,14 H12 L15,2 H12.25 Z", Span(14, 2, ("#FF0D3A94", 0), ("#FF1F68D6", 0.55), ("#FF3A93F5", 1)));
        Fill(dc, "M1,8 H4.5 L10.5,14 H7 Z", Span(8, 14, ("#FF1A5CC8", 0), ("#FF2676E2", 1)));
        Fill(dc, "M7,2 H10.5 L4.5,8 H1 Z", Span(2, 8, ("#FF4FA8FF", 0), ("#FF3189F0", 1)));
    }

    /// <summary>
    /// The .code 18 Build Tools mark: the .code 18 ribbon "&lt;/" with a second slash next to the first, "&lt;//", in
    /// orange. The parts keep the shading of the blue mark: the slashes run dark at the bottom to light at the top,
    /// the upper arm is the lightest part and the lower arm sits in its shade. Drawn on a wider grid (1..18.6) and
    /// scaled into the 16-unit square, centred.
    /// </summary>
    private static void DrawBuildToolsMark(DrawingContext dc)
    {
        const double k = 14.6 / 17.6;
        dc.PushTransform(new TransformGroup
        {
            Children = { new ScaleTransform(k, k), new TranslateTransform(0.7 - 1 * k, 8 - 8 * k) },
        });
        Fill(dc, "M12.85,14 H15.6 L18.6,2 H15.85 Z", Span(14, 2, ("#FF8A3304", 0), ("#FFD9650C", 0.55), ("#FFFFA24A", 1)));
        Fill(dc, "M9.25,14 H12 L15,2 H12.25 Z", Span(14, 2, ("#FFA2410A", 0), ("#FFEA7716", 0.55), ("#FFFFB25E", 1)));
        Fill(dc, "M1,8 H4.5 L10.5,14 H7 Z", Span(8, 14, ("#FFDC6A10", 0), ("#FFF28423", 1)));
        Fill(dc, "M7,2 H10.5 L4.5,8 H1 Z", Span(2, 8, ("#FFFFBE6E", 0), ("#FFF99A3A", 1)));
        dc.Pop();
    }

    /// <summary>Page with the .code 18 mark; the language logo sits on a white glass plate in the lower right corner.</summary>
    private static Drawing BuildSourceDrawing(ImageSource? logo, int size)
    {
        var g = new DrawingGroup();
        using (var dc = g.Open())
        {
            dc.PushTransform(new ScaleTransform(size / 16.0, size / 16.0));
            RenderOptions.SetBitmapScalingMode(g, BitmapScalingMode.HighQuality);
            DrawSourcePage(dc, size >= 48, logo, null);
            dc.Pop();
        }
        g.Freeze();
        return g;
    }

    /// <summary>
    /// Page with the .code 18 mark and either a white glass plate in the lower right corner that holds a language
    /// logo or, for the .code 18 text format, a flat label with the extension.
    /// </summary>
    private static void DrawSourcePage(DrawingContext dc, bool detailed, ImageSource? logo, string? label)
    {
        DrawPage(dc, detailed);
        double s = detailed ? 0.5 : 0.52;
        dc.PushTransform(new TransformGroup { Children = { new ScaleTransform(s, s), new TranslateTransform(detailed ? 3.1 : 2.4, detailed ? 2.6 : 1.6) } });
        DrawMark(dc);
        dc.Pop();
        if (logo is null && label is null) return;

        var plate = detailed ? new Rect(7.6, 7.6, 8.0, 8.0) : new Rect(6.6, 6.6, 9.2, 9.2);
        dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(0x40, 0, 0, 0)), null, new Rect(plate.X + 0.3, plate.Y + 0.4, plate.Width, plate.Height), 1.8, 1.8);
        dc.DrawRoundedRectangle(Vertical("#FFFFFFFF", "#FFF3F7FB", "#FFE1E9F2"), new Pen(Hex("#FF8FA3BC"), detailed ? 0.25 : 0.4), plate, 1.8, 1.8);
        var inner = Rect.Inflate(plate, detailed ? -1.0 : -0.9, detailed ? -1.0 : -0.9);
        if (logo is not null) dc.DrawImage(logo, inner);
        else DrawExtensionFrame(dc, detailed, label!, inner);
    }

    /// <summary>
    /// The extension inside the frame of the Markdown mark (208 x 128 with a rounded outline), in the Aero
    /// blue of .code 18 and written in JetBrains Mono Bold.
    /// </summary>
    private static void DrawExtensionFrame(DrawingContext dc, bool detailed, string label, Rect area)
    {
        double w = area.Width, h = w * 128 / 208;
        var blue = Span(area.Y + area.Height / 2 + h / 2, area.Y + area.Height / 2 - h / 2, ("#FF0D3A94", 0), ("#FF1F68D6", 0.55), ("#FF3A93F5", 1));
        double stroke = detailed ? w * 16 / 208 : 0.7;
        var frame = new Rect(area.X + stroke / 2, area.Y + (area.Height - h) / 2 + stroke / 2, w - stroke, h - stroke);
        dc.DrawRoundedRectangle(Brushes.White, new Pen(blue, stroke), frame, w * 14 / 208, w * 14 / 208);
        var inner = Rect.Inflate(frame, -w * 16 / 208, -h * 24 / 128);

        var ft = new FormattedText(label, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, MonoTypeface.Value, 10, Hex("#FF1A5CC8"), 1.0);
        // Fit the text into the frame by its ink, so it is centred optically and never touches the edge.
        var ink = ft.BuildGeometry(new Point(0, 0)).Bounds;
        double k = Math.Min(inner.Width / ink.Width, inner.Height / ink.Height);
        dc.PushTransform(new TransformGroup
        {
            Children =
            {
                new TranslateTransform(-ink.X - ink.Width / 2, -ink.Y - ink.Height / 2),
                new ScaleTransform(k, k),
                new TranslateTransform(inner.X + inner.Width / 2, inner.Y + inner.Height / 2),
            },
        });
        dc.DrawText(ft, new Point(0, 0));
        dc.Pop();
    }

    /// <summary>JetBrains Mono Bold, built into this library (assets/fonts, SIL OFL 1.1); Consolas if it cannot load.</summary>
    private static readonly Lazy<Typeface> MonoTypeface = new(() =>
    {
        try
        {
            var family = new FontFamily(new Uri("pack://application:,,,/Code18.Branding;component/"), "./Fonts/#JetBrains Mono");
            var typeface = new Typeface(family, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
            if (typeface.TryGetGlyphTypeface(out _)) return typeface;
        }
        catch (Exception) { }
        return new Typeface(new FontFamily("Consolas"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
    });

    private static void DrawPage(DrawingContext dc, bool detailed)
    {
        var paperPen = new Pen(Hex("#FF7F93AC"), detailed ? 0.28 : 0.5);
        Fill(dc, "M3.3,1.3 H10.3 L13.8,4.8 V15.3 H3.3 Z", new SolidColorBrush(Color.FromArgb(0x38, 0, 0, 0)));
        dc.DrawGeometry(Gradient(45, "#FFFFFFFF", "#FFDCE5F0"), paperPen, Geometry.Parse("M2.5,0.5 H9.5 L13,4 V14.5 H2.5 Z"));
        dc.DrawGeometry(Gradient(45, "#FFE9EFF6", "#FFAFC0D4"), paperPen, Geometry.Parse("M9.5,0.5 V4 H13 Z"));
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
        DrawPage(dc, detailed);
        if (detailed)
        {
            var line = new Pen(Hex("#FF9DB0C8"), 0.4);
            dc.DrawGeometry(null, line, Geometry.Parse("M4,2.6 H8.5 M4,3.9 H8.5"));
            Text(dc, label, 1.75, new Point(3.0, 13.6), Hex("#FF33475F"), FontWeights.Bold);
        }

        // Badge sits higher on large sizes so the extension label stays readable.
        double dy = detailed ? -1.6 : 0;
        // The .code 18 mark on the page: blue for .code18 (fast start), teal for .code (smallest size).
        double s = detailed ? 0.55 : 0.65;
        dc.PushTransform(new TransformGroup
        {
            Children =
            {
                new ScaleTransform(s, s),
                new TranslateTransform(detailed ? 4.3 : 3.2, 4.6 + dy),
            },
        });
        DrawMark(dc, teal: !code18);
        dc.Pop();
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
