using System.Diagnostics;
using Code18.Toolchains;

namespace Code18.Cli;

/// <summary>Walking a project: the folders every command skips, text detection and the languages of files.</summary>
internal static class Workspace
{
    /// <summary>Build output, dependencies and tool folders: never source code.</summary>
    public static readonly HashSet<string> IgnoredFolders = new(StringComparer.OrdinalIgnoreCase)
    {
        ".git", ".hg", ".svn", ".vs", ".vscode", ".idea", ".code18", "bin", "obj", "target", "node_modules", "__pycache__",
        ".venv", "venv", ".zig-cache", "zig-cache", "zig-out", ".build", ".swiftpm", ".dart_tool", ".gradle", ".pytest_cache",
        ".mypy_cache", ".ruff_cache", ".tox", ".next", ".nuxt", ".parcel-cache", "packages", "vendor", ".terraform",
    };

    /// <summary>Every file under <paramref name="root"/>, without ignored and hidden folders (unless <paramref name="all"/>).</summary>
    public static IEnumerable<string> Files(string root, bool all = false)
    {
        if (File.Exists(root))
        {
            yield return Path.GetFullPath(root);
            yield break;
        }
        var stack = new Stack<string>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            string dir = stack.Pop();
            string[] files, dirs;
            try
            {
                files = Directory.GetFiles(dir);
                dirs = Directory.GetDirectories(dir);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                continue;
            }
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            foreach (string f in files) yield return f;
            Array.Sort(dirs, StringComparer.OrdinalIgnoreCase);
            for (int i = dirs.Length - 1; i >= 0; i--)
                if (all || !Skip(dirs[i])) stack.Push(dirs[i]);
        }
    }

    public static bool Skip(string dir)
    {
        string name = Path.GetFileName(dir);
        if (IgnoredFolders.Contains(name)) return true;
        if (name.StartsWith('.') && name.Length > 1) return true;
        try { return (File.GetAttributes(dir) & (FileAttributes.Hidden | FileAttributes.ReparsePoint)) != 0; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return true; }
    }

    /// <summary>Minified and bundled files: made by tools, not written by people.</summary>
    public static bool IsGenerated(string file)
    {
        string name = Path.GetFileName(file);
        return name.Contains(".min.", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".bundle.js", StringComparison.OrdinalIgnoreCase)
            || name.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".designer.cs", StringComparison.OrdinalIgnoreCase)
            || name is "package-lock.json" or "yarn.lock" or "pnpm-lock.yaml" or "Cargo.lock" or "composer.lock" or "go.sum";
    }

    /// <summary>A file is text when its first 8 KB hold no NUL byte (UTF-16 files are recognised by their BOM).</summary>
    public static bool IsText(string file)
    {
        try
        {
            using var s = File.OpenRead(file);
            Span<byte> buffer = stackalloc byte[8192];
            int n = s.Read(buffer);
            if (n >= 2 && ((buffer[0] == 0xFF && buffer[1] == 0xFE) || (buffer[0] == 0xFE && buffer[1] == 0xFF))) return true;
            return buffer[..n].IndexOf((byte)0) < 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Language of a file by its name, with its comment syntax.</summary>
    public static Language? LanguageOf(string file)
    {
        string name = Path.GetFileName(file);
        if (Languages.ByName.TryGetValue(name, out var byName)) return byName;
        return Languages.ByExtension.TryGetValue(Path.GetExtension(name), out var lang) ? lang : null;
    }
}

/// <summary>A language for stats and todo: its line comment and block comment markers.</summary>
internal sealed record Language(string Name, string[] LineComments, (string Start, string End)[] Blocks);

internal static class Languages
{
    private static readonly string[] Slash = ["//"];
    private static readonly string[] Hash = ["#"];
    private static readonly (string, string)[] CBlock = [("/*", "*/")];
    private static readonly (string, string)[] None = [];

    public static readonly Dictionary<string, Language> ByExtension = new(StringComparer.OrdinalIgnoreCase);
    public static readonly Dictionary<string, Language> ByName = new(StringComparer.OrdinalIgnoreCase);

    static Languages()
    {
        void Add(Language lang, params string[] extensions)
        {
            foreach (string e in extensions)
            {
                if (e.StartsWith('.')) ByExtension[e] = lang;
                else ByName[e] = lang;
            }
        }
        Add(new("C#", Slash, CBlock), ".cs", ".csx");
        Add(new("F#", Slash, [("(*", "*)")]), ".fs", ".fsi", ".fsx");
        Add(new("Visual Basic", ["'"], None), ".vb");
        Add(new("C", Slash, CBlock), ".c", ".h");
        Add(new("C++", Slash, CBlock), ".cpp", ".cc", ".cxx", ".hpp", ".hh", ".hxx", ".ixx", ".cppm", ".inl");
        Add(new("Rust", Slash, CBlock), ".rs");
        Add(new("Go", Slash, CBlock), ".go");
        Add(new("Zig", Slash, None), ".zig", ".zon");
        Add(new("Swift", Slash, CBlock), ".swift");
        Add(new("Dart", Slash, CBlock), ".dart");
        Add(new("JavaScript", Slash, CBlock), ".js", ".mjs", ".cjs", ".jsx");
        Add(new("TypeScript", Slash, CBlock), ".ts", ".mts", ".cts", ".tsx");
        Add(new("Python", Hash, [("\"\"\"", "\"\"\""), ("'''", "'''")]), ".py", ".pyw", ".pyi");
        Add(new("Java", Slash, CBlock), ".java");
        Add(new("Kotlin", Slash, CBlock), ".kt", ".kts");
        Add(new("PHP", ["//", "#"], CBlock), ".php", ".phtml");
        Add(new("Ruby", Hash, [("=begin", "=end")]), ".rb", ".rake", ".gemspec", "Gemfile", "Rakefile");
        Add(new("Lua", ["--"], [("--[[", "]]")]), ".lua");
        Add(new("PowerShell", Hash, [("<#", "#>")]), ".ps1", ".psm1", ".psd1");
        Add(new("Batch", ["::", "rem ", "REM ", "@rem ", "@REM "], None), ".cmd", ".bat");
        Add(new("Shell", Hash, None), ".sh", ".bash", ".zsh");
        Add(new("HTML", [], [("<!--", "-->")]), ".html", ".htm", ".xhtml");
        Add(new("CSS", [], CBlock), ".css");
        Add(new("SCSS", Slash, CBlock), ".scss", ".sass", ".less");
        Add(new("Vue", Slash, [("<!--", "-->"), ("/*", "*/")]), ".vue");
        Add(new("Svelte", Slash, [("<!--", "-->"), ("/*", "*/")]), ".svelte");
        Add(new("XAML", [], [("<!--", "-->")]), ".xaml", ".axaml");
        Add(new("XML", [], [("<!--", "-->")]), ".xml", ".csproj", ".fsproj", ".vbproj", ".props", ".targets", ".resx", ".config", ".manifest", ".plist", ".svg");
        Add(new("JSON", [], None), ".json", ".jsonc", ".json5");
        Add(new("YAML", Hash, None), ".yml", ".yaml");
        Add(new("TOML", Hash, None), ".toml");
        Add(new("INI", [";", "#"], None), ".ini", ".cfg", ".editorconfig", ".gitignore", ".gitattributes");
        Add(new("SQL", ["--"], CBlock), ".sql");
        Add(new("Markdown", [], [("<!--", "-->")]), ".md", ".markdown");
        Add(new("Text", [], None), ".txt", ".txt18", ".rst");
        Add(new("CMake", Hash, None), ".cmake", "CMakeLists.txt");
        Add(new("Makefile", Hash, None), ".mk", "Makefile", "makefile", "GNUmakefile");
        Add(new("Dockerfile", Hash, None), "Dockerfile", ".dockerfile");
        Add(new("Gradle", Slash, CBlock), ".gradle");
        Add(new("Groovy", Slash, CBlock), ".groovy");
        Add(new("Scala", Slash, CBlock), ".scala", ".sc");
        Add(new("Haskell", ["--"], [("{-", "-}")]), ".hs");
        Add(new("Elixir", Hash, None), ".ex", ".exs");
        Add(new("Erlang", ["%"], None), ".erl", ".hrl");
        Add(new("Julia", Hash, [("#=", "=#")]), ".jl");
        Add(new("R", Hash, None), ".r", ".R");
        Add(new("Perl", Hash, None), ".pl", ".pm");
        Add(new("Nim", Hash, [("#[", "]#")]), ".nim");
        Add(new("OCaml", [], [("(*", "*)")]), ".ml", ".mli");
        Add(new("Objective-C", Slash, CBlock), ".m", ".mm");
        Add(new("Assembly", [";", "#"], None), ".asm", ".s", ".S");
        Add(new("GLSL", Slash, CBlock), ".glsl", ".vert", ".frag", ".comp", ".hlsl");
        Add(new("Protocol Buffers", Slash, CBlock), ".proto");
        Add(new("GraphQL", Hash, None), ".graphql", ".gql");
        Add(new("Razor", Slash, [("@*", "*@"), ("<!--", "-->")]), ".razor", ".cshtml");
    }
}

/// <summary>Running the tools of installed languages with the environment of the Build Tools command line.</summary>
internal static class ToolRunner
{
    private static Dictionary<string, string>? _environment;

    /// <summary>
    /// The process environment plus every installed toolchain (managed ones are put on PATH with their own variables)
    /// and dotcode itself; with <paramref name="msvc"/> also the variables of the MSVC C++ tools (vcvars64.bat).
    /// </summary>
    /// <param name="arch">With <paramref name="msvc"/>: the processor the programs are for (x64, x86, arm64).</param>
    public static Dictionary<string, string> Environment(bool msvc = false, string? arch = null)
    {
        if (_environment is not null && !msvc) return _environment;
        var env = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (System.Collections.DictionaryEntry e in System.Environment.GetEnvironmentVariables())
            env[(string)e.Key] = (string?)e.Value ?? "";
        if (arch is not null and not "x64")
        {
            string all = ToolchainLocator.FindVcVarsAll() ?? throw new ToolchainException("the MSVC C++ tools are not installed: dotcode toolchains install msvc");
            foreach (var (name, value) in VcVars(all, "x64_" + arch)) env[name] = value;
            // Without the tools of that processor the script only prints an error, and cl would be another one or none.
            if (!env.TryGetValue("VSCMD_ARG_TGT_ARCH", out var target) || target != arch || !FindAll("cl", env).Any(f => f.Contains($"\\{arch}\\", StringComparison.OrdinalIgnoreCase)))
                throw new ToolchainException($"the MSVC C++ tools for {arch} are not installed. Add \"MSVC C++ {(arch == "arm64" ? "ARM64/ARM64EC" : "x64/x86")} build tools\" in the Visual Studio Installer.");
        }
        else if (msvc && ToolchainLocator.FindVcVars() is { } vcvars)
        {
            foreach (var (name, value) in VcVars(vcvars)) env[name] = value;
        }
        var ids = ToolchainLocator.FindAll().Select(t => t.Id).Where(id => id is not ("msvc" or BuildTools.Id)).ToArray();
        foreach (var (name, value) in ToolchainEnvironment.For(ids))
        {
            if (name.Equals("PATH", StringComparison.OrdinalIgnoreCase)) continue;
            env[name] = value;
        }
        var path = new List<string> { Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory) };
        foreach (string id in ids)
            if (ToolchainLocator.Find(id) is { } t) path.AddRange(ToolchainEnvironment.BinDirectories(t));
        path.AddRange((env.TryGetValue("PATH", out var p) ? p : "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries));
        env["PATH"] = string.Join(Path.PathSeparator, path.Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase));
        if (!msvc) _environment = env;
        return env;
    }

    private static IEnumerable<(string, string)> VcVars(string vcvars, string arguments = "")
    {
        string folder = Directory.CreateTempSubdirectory("dotcode-vcvars-").FullName, script = Path.Combine(folder, "vcvars.cmd");
        File.WriteAllText(script, $"@call \"{vcvars}\" {arguments} >nul 2>&1\r\n@set\r\n");
        try
        {
            var psi = new ProcessStartInfo(SystemPrograms.Cmd) { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true };
            psi.ArgumentList.Add("/d");
            psi.ArgumentList.Add("/c");
            psi.ArgumentList.Add(script);
            using var p = Process.Start(psi)!;
            string output = p.StandardOutput.ReadToEnd();
            p.WaitForExit();
            var list = new List<(string, string)>();
            foreach (string line in output.Split('\n'))
            {
                int eq = line.IndexOf('=');
                if (eq > 0) list.Add((line[..eq], line[(eq + 1)..].TrimEnd('\r')));
            }
            return list;
        }
        finally
        {
            try { Directory.Delete(folder, recursive: true); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    /// <summary>Every file called <paramref name="name"/> (with the extensions of PATHEXT) on the PATH of <paramref name="env"/>.</summary>
    public static IEnumerable<string> FindAll(string name, IReadOnlyDictionary<string, string>? env = null)
    {
        env ??= Environment();
        string path = env.TryGetValue("PATH", out var p) ? p : "";
        string[] extensions = Path.HasExtension(name)
            ? [""]
            : ["", .. (env.TryGetValue("PATHEXT", out var pe) ? pe : ".COM;.EXE;.BAT;.CMD").Split(';', StringSplitOptions.RemoveEmptyEntries)];
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string dir in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            foreach (string ext in extensions)
            {
                if (ext == "" && !Path.HasExtension(name)) continue;
                string candidate;
                if (!Path.IsPathFullyQualified(dir.Trim().Trim('"'))) continue;   // "." is the folder of the project
                try { candidate = Path.Combine(dir.Trim().Trim('"'), name + ext); }
                catch (ArgumentException) { continue; }
                if (File.Exists(candidate) && seen.Add(candidate)) yield return candidate;
            }
        }
    }

    public static string? Find(string name, IReadOnlyDictionary<string, string>? env = null) => FindAll(name, env).FirstOrDefault();

    /// <summary>Starts a tool in the same console (its output goes straight to the terminal) and waits for it.</summary>
    public static int Run(string tool, IEnumerable<string> args, string directory, IReadOnlyDictionary<string, string>? env = null,
        bool echo = true, bool quiet = false)
    {
        env ??= Environment();
        string exe = Path.IsPathRooted(tool) ? tool : Find(tool, env) ?? throw new ToolchainException($"'{tool}' was not found. Install its language in .code 18 Setup > Languages and tools.");
        var list = args.ToList();
        if (echo) Out.Dim($"> {Path.GetFileNameWithoutExtension(exe)} {string.Join(' ', list.Select(Quote))}");
        var psi = new ProcessStartInfo { UseShellExecute = false, WorkingDirectory = directory };
        if (Path.GetExtension(exe) is ".cmd" or ".bat")
        {
            psi.FileName = System.Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe";
            psi.Arguments = "/d /s /c \"" + string.Join(' ', new[] { Quote(exe) }.Concat(list.Select(Quote))) + "\"";
        }
        else
        {
            psi.FileName = exe;
            foreach (string a in list) psi.ArgumentList.Add(a);
        }
        if (quiet)
        {
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
        }
        psi.Environment.Clear();
        foreach (var (name, value) in env) psi.Environment[name] = value;
        using var p = Process.Start(psi)!;
        if (quiet)
        {
            p.OutputDataReceived += (_, _) => { };
            p.ErrorDataReceived += (_, _) => { };
            p.BeginOutputReadLine();
            p.BeginErrorReadLine();
        }
        p.WaitForExit();
        return p.ExitCode;
    }

    /// <summary>Runs a tool and returns what it printed (for versions and checks).</summary>
    public static (int Code, string Output) Capture(string exe, IEnumerable<string> args, string? directory = null, int timeoutMs = 15000)
    {
        var psi = new ProcessStartInfo(exe)
        {
            UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true,
            WorkingDirectory = directory ?? System.Environment.CurrentDirectory,
        };
        foreach (string a in args) psi.ArgumentList.Add(a);
        foreach (var (name, value) in Environment()) psi.Environment[name] = value;
        using var p = Process.Start(psi)!;
        var stdout = p.StandardOutput.ReadToEndAsync();
        var stderr = p.StandardError.ReadToEndAsync();
        if (!p.WaitForExit(timeoutMs))
        {
            try { p.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
            return (-1, "");
        }
        return (p.ExitCode, (stdout.Result + stderr.Result).Trim());
    }

    public static string Quote(string arg) =>
        arg.Length > 0 && arg.IndexOfAny([' ', '\t', '"', '&', '|', '<', '>', '^']) < 0 ? arg : "\"" + arg.Replace("\"", "\\\"") + "\"";
}
