using System.Text.Json;
using System.Text.Json.Serialization;

namespace Code18.Format;

/// <summary>Runtimes a container can target. The value is stored in the manifest as lower-case text.</summary>
public static class ContainerRuntimes
{
    public const string Python = "python";
    public const string Native = "native";
    public const string Dotnet = "dotnet";
    public const string Node = "node";
    public const string Electron = "electron";
    public const string Deno = "deno";
    public const string Bun = "bun";
    public const string Java = "java";
    public const string Php = "php";
    public const string Ruby = "ruby";

    public static readonly string[] All = [Python, Native, Dotnet, Node, Electron, Deno, Bun, Java, Php, Ruby];
}

/// <summary>
/// The $manifest section. Python containers written before runtimes existed have no "runtime" key and are read as Python.
/// </summary>
public sealed class ContainerManifest
{
    [JsonPropertyName("format")] public int Format { get; set; } = ContainerSpec.Version;
    [JsonPropertyName("compiler")] public string? Compiler { get; set; }
    [JsonPropertyName("profile")] public string? Profile { get; set; }
    [JsonPropertyName("name")] public string? Name { get; set; }

    /// <summary>python | native | dotnet | node | electron | deno | bun | java | php | ruby.</summary>
    [JsonPropertyName("runtime")] public string Runtime { get; set; } = ContainerRuntimes.Python;

    /// <summary>Source language for display ("C#", "Rust", "C++", ...).</summary>
    [JsonPropertyName("language")] public string? Language { get; set; }

    /// <summary>Python: entry module name. Other runtimes: entry file, relative to the application root.</summary>
    [JsonPropertyName("entry")] public string? Entry { get; set; }

    /// <summary>Arguments placed before the user's arguments.</summary>
    [JsonPropertyName("args")] public string[]? Args { get; set; }

    /// <summary>console or gui.</summary>
    [JsonPropertyName("subsystem")] public string Subsystem { get; set; } = "console";

    /// <summary>Toolchain ids the target machine needs; any one of an "a|b" alternative is enough.</summary>
    [JsonPropertyName("requires")] public string[]? Requires { get; set; }

    [JsonPropertyName("python")] public string? Python { get; set; }
    [JsonPropertyName("debug")] public bool Debug { get; set; }
    [JsonPropertyName("built")] public string? Built { get; set; }
    [JsonPropertyName("modules")] public string[]? Modules { get; set; }
    [JsonPropertyName("files")] public int Files { get; set; }

    [JsonIgnore] public bool IsGui => string.Equals(Subsystem, "gui", StringComparison.OrdinalIgnoreCase);
    [JsonIgnore] public bool IsPython => string.Equals(Runtime, ContainerRuntimes.Python, StringComparison.OrdinalIgnoreCase);

    private static readonly JsonSerializerOptions Options = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNameCaseInsensitive = true,
    };

    public byte[] ToUtf8() => JsonSerializer.SerializeToUtf8Bytes(this, Options);

    public static ContainerManifest Parse(ReadOnlySpan<byte> utf8)
    {
        try
        {
            var m = JsonSerializer.Deserialize<ContainerManifest>(utf8, Options) ?? new ContainerManifest();
            if (string.IsNullOrWhiteSpace(m.Runtime)) m.Runtime = ContainerRuntimes.Python;
            m.Runtime = m.Runtime.ToLowerInvariant();
            return m;
        }
        catch (JsonException ex)
        {
            throw new ContainerFormatException("The manifest is not valid JSON: " + ex.Message);
        }
    }
}
