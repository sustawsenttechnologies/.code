namespace Code18.Format;

/// <summary>
/// The project's source files stored inside a container as Resource sections named "$src/&lt;relative path&gt;".
/// Programs never read them; they let .code 18 open a .code / .code18 file as an editable project again.
/// </summary>
public static class SourceBundle
{
    public const string Prefix = "$src/";

    private const long MaxFileBytes = 4L * 1024 * 1024;
    private const long MaxTotalBytes = 64L * 1024 * 1024;

    /// <summary>Build output, caches and dependencies: they are recreated by a build.</summary>
    private static readonly HashSet<string> SkippedFolders = new(StringComparer.OrdinalIgnoreCase)
    {
        "bin", "obj", "node_modules", "target", "dist", "build", "out", "zig-out", "zig-cache", "__pycache__", "venv", "packages",
    };

    private const int MaxFiles = 2000;

    /// <summary>Source, project and resource files. Anything else (binaries, archives, .env secrets) stays out.</summary>
    private static readonly HashSet<string> IncludedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".py", ".pyw", ".pyi", ".cs", ".csx", ".fs", ".fsx", ".fsi", ".vb", ".c", ".h", ".cpp", ".cc", ".cxx", ".hpp", ".hh", ".hxx",
        ".ixx", ".rs", ".go", ".zig", ".zon", ".js", ".mjs", ".cjs", ".jsx", ".ts", ".mts", ".cts", ".tsx", ".java", ".kt", ".kts",
        ".php", ".rb", ".dart", ".swift",
        ".sln", ".slnx", ".csproj", ".fsproj", ".vbproj", ".vcxproj", ".filters", ".props", ".targets", ".json", ".jsonc", ".toml",
        ".yaml", ".yml", ".xml", ".xaml", ".resx", ".config", ".settings", ".manifest", ".gradle", ".properties", ".mod", ".sum",
        ".lock", ".txt", ".md", ".cfg", ".ini", ".html", ".htm", ".css", ".scss", ".svg", ".sql", ".ps1", ".bat", ".cmd", ".sh",
        ".cmake", ".mk", ".editorconfig", ".gitignore",
        ".png", ".ico", ".jpg", ".jpeg", ".gif", ".bmp", ".wav", ".ttf",
    };

    private static readonly HashSet<string> IncludedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Makefile", "Dockerfile", "Gemfile", "Rakefile", "LICENSE", "README",
    };

    private static bool Included(string file) =>
        IncludedExtensions.Contains(Path.GetExtension(file)) || IncludedNames.Contains(Path.GetFileName(file));

    /// <summary>Source files of a project folder, as (full path, relative path with forward slashes).</summary>
    /// <param name="every">Every file, also those that are not source and large ones (Quick Launch opens them all).</param>
    public static List<(string Full, string Rel)> Collect(string root, bool every = false)
    {
        root = Path.GetFullPath(root);
        var result = new List<(string, string)>();
        long total = 0;
        var pending = new Stack<string>();
        pending.Push(root);
        while (pending.Count > 0)
        {
            string dir = pending.Pop();
            IEnumerable<string> files, dirs;
            try
            {
                files = Directory.EnumerateFiles(dir).OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList();
                dirs = Directory.EnumerateDirectories(dir).ToList();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { continue; }
            foreach (string sub in dirs)
            {
                string name = Path.GetFileName(sub);
                if (name.StartsWith('.') || SkippedFolders.Contains(name)) continue;
                if ((File.GetAttributes(sub) & FileAttributes.ReparsePoint) != 0) continue;
                pending.Push(sub);
            }
            foreach (string file in files)
            {
                if (!every && !Included(file)) continue;
                if (result.Count >= MaxFiles) return result;
                long length = every ? 0 : new FileInfo(file).Length;
                if (length > MaxFileBytes || total + length > MaxTotalBytes) continue;
                total += length;
                result.Add((file, Path.GetRelativePath(root, file).Replace('\\', '/')));
            }
        }
        return result;
    }

    /// <summary>Adds the source files of <paramref name="root"/> to a container; returns how many were added.</summary>
    public static int Add(ContainerBuilder builder, string root) => Add(builder, root, Collect(root).Select(f => f.Full));

    /// <summary>Adds the given files (inside <paramref name="root"/>) to a container; returns how many were added.</summary>
    public static int Add(ContainerBuilder builder, string root, IEnumerable<string> files)
    {
        root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root)) + Path.DirectorySeparatorChar;
        int count = 0;
        long total = 0;
        foreach (string file in files.Select(Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!file.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !File.Exists(file)) continue;
            string name = Prefix + Path.GetRelativePath(root, file).Replace('\\', '/');
            if (builder.IndexOf(name) >= 0 || count >= MaxFiles) continue;
            try
            {
                byte[] data = File.ReadAllBytes(file);
                if (data.Length > MaxFileBytes || total + data.Length > MaxTotalBytes) continue;
                builder.AddSection(name, SectionKind.Resource, data);
                total += data.Length;
                count++;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        return count;
    }

    /// <summary>Project files directly in <paramref name="root"/> (requirements.txt, pyproject.toml, README.md, ...).</summary>
    public static IEnumerable<string> TopLevel(string root)
    {
        try { return Directory.EnumerateFiles(root).Where(Included).ToList(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return []; }
    }

    public static bool Has(ContainerReader reader) => reader.Sections.Any(IsSource);

    public static bool IsSource(SectionInfo s) => s.Kind == SectionKind.Resource && s.Name.StartsWith(Prefix, StringComparison.Ordinal);

    private static readonly HashSet<string> ScriptExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".py", ".js", ".mjs", ".cjs", ".ts", ".php", ".rb", ".json", ".html", ".css", ".txt", ".md", ".toml", ".yaml", ".yml", ".xml",
    };

    /// <summary>
    /// For containers without stored source (built before 18.1.12, or with it turned off): rebuilds what the program itself
    /// carries. Python modules come back minified, with their lazily loaded functions put back in place; script files of
    /// other programs (JavaScript, PHP, Ruby ...) are written as they are. Returns how many files were written.
    /// </summary>
    public static int Recover(ContainerReader reader, string destination)
    {
        int count = 0;
        long total = 0;
        void Write(string rel, byte[] data)
        {
            if (Target(destination, rel) is not { } full || count >= MaxFiles || (total += data.Length) > MaxTotalBytes) return;
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllBytes(full, data);
            count++;
        }

        var functions = reader.Sections.Where(s => s.Kind == SectionKind.Function)
            .ToDictionary(s => s.Name, s => s.Index, StringComparer.Ordinal);
        foreach (var s in reader.Sections)
        {
            if (s.Kind is SectionKind.Module or SectionKind.Package)
            {
                string text = reader.ReadSectionText(s.Index);
                // name=__c18_lazy__('name') stands for a function stored in its own section ("module:name").
                text = System.Text.RegularExpressions.Regex.Replace(text, @"(?m)^(\s*)([A-Za-z_]\w*)=__c18_lazy__\('\2'\)\s*$", m =>
                    functions.TryGetValue(s.Name + ":" + m.Groups[2].Value, out int f)
                        ? Indent(reader.ReadSectionText(f).TrimEnd('\n'), m.Groups[1].Value)
                        : m.Value);
                string rel = s.Name.Replace('.', '/') + (s.Kind == SectionKind.Package ? "/__init__.py" : ".py");
                Write(rel, System.Text.Encoding.UTF8.GetBytes(text));
            }
            else if (s.Kind == SectionKind.File && ScriptExtensions.Contains(Path.GetExtension(s.Name))
                     && !s.Name.Contains("node_modules/", StringComparison.OrdinalIgnoreCase))
            {
                Write(s.Name, reader.ReadSection(s.Index));
            }
        }
        return count;
    }

    /// <summary>
    /// Where a stored file goes, or null when it is left out. Folders that start with a dot are never stored by .code 18;
    /// a .git folder in a container could make Git run a program as soon as the project is open.
    /// </summary>
    private static string? Target(string destination, string relative) =>
        relative.Replace('\\', '/').Split('/').SkipLast(1).Any(p => p.StartsWith('.')) || relative.StartsWith(".git", StringComparison.OrdinalIgnoreCase) && !relative.Equals(".gitignore", StringComparison.OrdinalIgnoreCase)
            ? null : SafePath.Combine(destination, relative);

    private static string Indent(string text, string indent) =>
        indent.Length == 0 ? text : string.Join('\n', text.Split('\n').Select(l => l.Length == 0 ? l : indent + l));

    /// <summary>Writes the stored source files into <paramref name="destination"/>; returns how many were written.</summary>
    public static int Extract(ContainerReader reader, string destination)
    {
        int count = 0;
        long total = 0;
        foreach (var s in reader.Sections.Where(IsSource))
        {
            // Never write outside the destination folder, and never more than .code 18 itself stores.
            if (Target(destination, s.Name[Prefix.Length..]) is not { } full || s.RawSize > MaxFileBytes || count >= MaxFiles || (total += s.RawSize) > MaxTotalBytes) continue;
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllBytes(full, reader.ReadSection(s.Index));
            count++;
        }
        return count;
    }
}
