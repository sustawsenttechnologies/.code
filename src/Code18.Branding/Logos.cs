using System.Collections.Concurrent;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Code18.Branding;

/// <summary>
/// Official language and toolchain logos (128 px PNG, transparent), embedded as WPF resources under Logos/.
/// Keys match assets/logos: python, rust, cplusplus, csharp, dotnet, go, java, ...
/// </summary>
public static class Logos
{
    private static readonly ConcurrentDictionary<string, ImageSource?> Cache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Logo key of .code 18 Build Tools (no PNG: <see cref="IconFactory"/> draws it).</summary>
    public const string BuildTools = "code18-buildtools";

    public static ImageSource? Get(string? key)
    {
        if (string.IsNullOrEmpty(key)) return null;
        return Cache.GetOrAdd(key, static k =>
        {
            // .code 18's own products are drawn in code, like the application icons.
            if (k.Equals(BuildTools, StringComparison.OrdinalIgnoreCase)) return IconFactory.CreateImage(Code18Icon.BuildTools, 128);
            try
            {
                var image = new BitmapImage();
                image.BeginInit();
                image.UriSource = new Uri($"pack://application:,,,/Code18.Branding;component/Logos/{k.ToLowerInvariant()}.png", UriKind.Absolute);
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.EndInit();
                image.Freeze();
                return image;
            }
            catch (IOException)
            {
                return null;
            }
        });
    }

    /// <summary>
    /// Logo of a file's icon (Explorer, project tree): the language of a source file .code 18 builds, otherwise the
    /// logo of its file type (Markdown, JSON, YAML, Docker ...), or null.
    /// </summary>
    public static string? IconKeyFor(string path) => KeyForFile(path) ?? DevFileTypes.LogoFor(path);

    /// <summary>Logo key for a source file, by extension (null when there is no specific logo).</summary>
    public static string? KeyForFile(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".py" or ".pyw" => "python",
        ".cs" or ".csproj" => "csharp",
        ".fs" or ".fsx" or ".fsproj" => "fsharp",
        ".vb" or ".vbproj" => "vb",
        ".sln" or ".slnx" => "visualstudio",
        ".c" or ".h" => "c",
        ".cpp" or ".cc" or ".cxx" or ".hpp" or ".hh" or ".hxx" => "cplusplus",
        ".rs" => "rust",
        ".go" => "go",
        ".zig" => "zig",
        ".js" or ".mjs" or ".cjs" => "javascript",
        ".ts" or ".mts" or ".cts" or ".tsx" => "typescript",
        ".java" or ".jar" => "java",
        ".kt" or ".kts" => "kotlin",
        ".php" => "php",
        ".rb" => "ruby",
        ".dart" => "dart",
        ".swift" => "swift",
        _ => Path.GetFileName(path).ToLowerInvariant() switch
        {
            "cargo.toml" => "rust",
            "go.mod" => "go",
            "build.zig" => "zig",
            "package.json" => "nodejs",
            "deno.json" or "deno.jsonc" => "deno",
            "bunfig.toml" => "bun",
            "pubspec.yaml" => "dart",
            "package.swift" => "swift",
            _ => null,
        },
    };
}
