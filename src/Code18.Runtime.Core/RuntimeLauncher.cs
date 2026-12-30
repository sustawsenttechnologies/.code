using Code18.Format;
using Code18.Toolchains;

namespace Code18.Runtime.Core;

/// <summary>How to start an extracted application: program, leading arguments and extra environment.</summary>
public sealed record LaunchPlan(string Executable, IReadOnlyList<string> Arguments, IReadOnlyDictionary<string, string> Environment);

/// <summary>Maps a container runtime to the toolchain that runs it.</summary>
public static class RuntimeLauncher
{
    /// <summary>Toolchains that can run a runtime, in order of preference.</summary>
    public static string[] ToolchainsFor(string runtime) => runtime switch
    {
        ContainerRuntimes.Python => ["python"],
        ContainerRuntimes.Dotnet => ["dotnet-runtime", "dotnet"],
        ContainerRuntimes.Node => ["node"],
        ContainerRuntimes.Electron => ["electron"],
        ContainerRuntimes.Deno => ["deno"],
        ContainerRuntimes.Bun => ["bun"],
        ContainerRuntimes.Java => ["java-runtime", "java"],
        ContainerRuntimes.Php => ["php"],
        ContainerRuntimes.Ruby => ["ruby"],
        _ => [],
    };

    /// <summary>Display name of what a runtime needs (".NET Desktop Runtime", "Node.js", ...).</summary>
    public static string DisplayName(string runtime) =>
        ToolchainsFor(runtime).Select(ToolchainCatalog.Get).FirstOrDefault()?.Name ?? runtime;

    /// <exception cref="RuntimeNotFoundException">The runtime the program needs is not installed.</exception>
    public static LaunchPlan Plan(ContainerManifest m, string appDirectory)
    {
        // The program that starts is one of the container's own files, never another one of this computer.
        string entry = m.Runtime == ContainerRuntimes.Electron ? appDirectory
            : SafePath.Combine(appDirectory, m.Entry ?? "") ?? throw new ContainerFormatException($"'{m.Entry}' is not a file of the container.");
        var leading = new List<string>();
        string[] ids = ToolchainsFor(m.Runtime);
        InstalledToolchain? tool = ids.Length == 0 ? null : ToolchainLocator.FindAny(ids);
        if (ids.Length > 0 && tool is null && m.Runtime != ContainerRuntimes.Dotnet)
            throw new RuntimeNotFoundException(m.Runtime, ids);

        string exe;
        switch (m.Runtime)
        {
            case ContainerRuntimes.Native:
                exe = entry;
                break;
            case ContainerRuntimes.Dotnet:
                // Framework-dependent apphost: finds the shared runtime through DOTNET_ROOT or the system install.
                if (tool is null) throw new RuntimeNotFoundException(m.Runtime, ids);
                exe = entry;
                break;
            case ContainerRuntimes.Electron:
                exe = tool!.Executable;
                leading.Add(appDirectory);
                break;
            case ContainerRuntimes.Deno:
                exe = tool!.Executable;
                leading.AddRange(["run", "-A", entry]);
                break;
            case ContainerRuntimes.Bun:
                exe = tool!.Executable;
                leading.AddRange(["run", entry]);
                break;
            case ContainerRuntimes.Java:
                exe = Path.Combine(tool!.Home, "bin", "java.exe");
                if (!File.Exists(exe)) exe = tool.Executable;
                // UTF-8 console output as java options of this run: through JAVA_TOOL_OPTIONS the JVM would print
                // "Picked up JAVA_TOOL_OPTIONS: ..." in front of every program's output.
                leading.AddRange(["-Dstdout.encoding=UTF-8", "-Dstderr.encoding=UTF-8", "-jar", entry]);
                break;
            case ContainerRuntimes.Node or ContainerRuntimes.Php or ContainerRuntimes.Ruby:
                exe = tool!.Executable;
                leading.Add(entry);
                break;
            default:
                throw new ContainerFormatException($"Unknown runtime '{m.Runtime}'. A newer version of .code 18 may be required.");
        }
        if (!File.Exists(exe)) throw new ContainerFormatException($"The program file '{m.Entry}' is missing from the container.");
        leading.AddRange(m.Args ?? []);
        var env = ToolchainEnvironment.For(ids.Where(id => ToolchainLocator.IsManaged(id)).ToArray());
        return new LaunchPlan(exe, leading, env);
    }
}

/// <summary>A program needs a language runtime that is not installed.</summary>
public class RuntimeNotFoundException(string runtime, IReadOnlyList<string> toolchains, string? message = null)
    : Exception(message ?? $"This program needs {RuntimeLauncher.DisplayName(runtime)}, which is not installed. " +
                           "Install it with .code 18 Setup (Languages and tools).")
{
    public string Runtime { get; } = runtime;
    /// <summary>Toolchain ids that would satisfy the requirement; the first is the recommended one.</summary>
    public IReadOnlyList<string> Toolchains { get; } = toolchains;
}

public sealed class PythonNotFoundException()
    : RuntimeNotFoundException(ContainerRuntimes.Python, ["python"],
        "Python 3.8 or later was not found. Install it with .code 18 Setup (Languages and tools), or set CODE18_PYTHON to python.exe.");
