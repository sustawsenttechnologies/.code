using System.IO;
using Code18.Branding;

// Usage: Code18.IconGen [outputDir] [--png]
// Renders ide.ico, runtime.ico, code.ico, code18.ico and setup.ico (16..256 px glass frames).
internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        string dir = args.FirstOrDefault(a => !a.StartsWith("--"))
                     ?? Path.Combine(AppContext.BaseDirectory, "icons");
        IconFactory.WriteAll(dir);
        if (args.Contains("--png"))
            foreach (var (kind, file) in IconFactory.FileNames)
                File.WriteAllBytes(Path.Combine(dir, Path.ChangeExtension(file, ".png")), IconFactory.RenderPng(kind, 256));
        foreach (var f in Directory.GetFiles(dir, "*.ico"))
            Console.WriteLine($"{Path.GetFileName(f),-12} {new FileInfo(f).Length,8:N0} B");
        return 0;
    }
}
