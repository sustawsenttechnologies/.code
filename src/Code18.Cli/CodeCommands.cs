using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Code18.Cli;

/// <summary>Looking at source code: line counts, the folder tree, TODO notes, dependencies and text encodings.</summary>
internal static partial class CodeCommands
{
    public static IEnumerable<Command> All =>
    [
        new("stats", "Code", "stats [folder] [--files] [--top <n>] [--json]", "Counts lines of code, comments and blank lines for every language.", Stats)
        {
            Flags = ["--files", "--json", "--all"], Values = ["--top"],
            Details = """
                Build output, dependencies and hidden folders are left out (--all counts them too).
                --files lists the largest files instead of the languages.
                """,
        },
        new("tree", "Code", "tree [folder] [--depth <n>] [--size] [--dirs] [--all]", "Draws the folder tree of a project without build output.", Tree)
        {
            Flags = ["--size", "--dirs", "--all"], Values = ["--depth"],
        },
        new("todo", "Code", "todo [folder] [--tag <TAG>]", "Lists TODO, FIXME, HACK, XXX and BUG notes in comments.", Todo)
        {
            Values = ["--tag"],
            Details = "--tag can be given more than once (--tag TODO --tag NOTE) and replaces the default tags.",
        },
        new("deps", "Code", "deps [folder] [--json]", "Lists the dependencies declared in every project file of the folder.", Deps)
        {
            Flags = ["--json"],
            Details = """
                Reads *.csproj / *.fsproj / *.vbproj, Directory.Packages.props, Cargo.toml, go.mod, package.json,
                requirements*.txt, pyproject.toml, pubspec.yaml, Package.swift, composer.json, Gemfile, pom.xml,
                build.gradle(.kts) and build.zig.zon.
                """,
        },
        new("encoding", "Code", "encoding <folder | files...> [--to utf8 | utf8-bom] [--eol crlf | lf]", "Shows the encoding and line endings of text files, and converts them.", Encoding_)
        {
            Values = ["--to", "--eol"], Flags = ["--all"],
            Details = """
                Without --to and --eol nothing is changed. Files that are not UTF-8 are read in the Windows code page
                of this computer when they are converted.
                  dotcode encoding src --to utf8 --eol lf
                """,
        },
    ];

    // ------------------------------------------------------------------ stats

    private sealed class Count
    {
        public int Files, Code, Comments, Blank;
        public long Bytes;
        public int Total => Code + Comments + Blank;
    }

    private static int Stats(Args a)
    {
        a.MaxPositional(1);
        string root = a.PathArg();
        int top = a.Int("--top", 20, 1, 100000);
        var byLanguage = new Dictionary<string, Count>();
        var byFile = new List<(string File, string Language, Count Count)>();
        foreach (string file in Workspace.Files(root, a.Has("--all")))
        {
            if (Workspace.LanguageOf(file) is not { } lang || Workspace.IsGenerated(file)) continue;
            long length = new FileInfo(file).Length;
            if (length > 10 * 1024 * 1024 || !Workspace.IsText(file)) continue;
            var c = CountLines(file, lang);
            c.Bytes = length;
            if (!byLanguage.TryGetValue(lang.Name, out var sum)) byLanguage[lang.Name] = sum = new Count();
            sum.Files++; sum.Code += c.Code; sum.Comments += c.Comments; sum.Blank += c.Blank; sum.Bytes += length;
            byFile.Add((file, lang.Name, c));
        }
        if (byLanguage.Count == 0)
        {
            Out.Line("No source files found.");
            return 0;
        }
        var total = new Count
        {
            Files = byLanguage.Values.Sum(c => c.Files), Code = byLanguage.Values.Sum(c => c.Code),
            Comments = byLanguage.Values.Sum(c => c.Comments), Blank = byLanguage.Values.Sum(c => c.Blank), Bytes = byLanguage.Values.Sum(c => c.Bytes),
        };
        if (a.Has("--json"))
        {
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                root,
                languages = byLanguage.OrderByDescending(x => x.Value.Code).Select(x => new { language = x.Key, x.Value.Files, x.Value.Code, x.Value.Comments, x.Value.Blank, x.Value.Bytes }),
                total = new { total.Files, total.Code, total.Comments, total.Blank, total.Bytes },
            }, new JsonSerializerOptions { WriteIndented = true }));
            return 0;
        }
        if (a.Has("--files"))
        {
            Out.Table(["code", "comments", "blank", "language", "file"], byFile.OrderByDescending(f => f.Count.Code).Take(top)
                .Select(f => new[] { f.Count.Code.ToString("N0"), f.Count.Comments.ToString("N0"), f.Count.Blank.ToString("N0"), f.Language, Path.GetRelativePath(root, f.File) }),
                0, 1, 2);
            return 0;
        }
        var rows = byLanguage.OrderByDescending(x => x.Value.Code).Take(top).Select(x => new[]
        {
            x.Key, x.Value.Files.ToString("N0"), x.Value.Code.ToString("N0"), x.Value.Comments.ToString("N0"), x.Value.Blank.ToString("N0"),
            Out.Size(x.Value.Bytes), Out.Bar(total.Code == 0 ? 0 : (double)x.Value.Code / total.Code, 20),
        }).ToList();
        rows.Add(["Total", total.Files.ToString("N0"), total.Code.ToString("N0"), total.Comments.ToString("N0"), total.Blank.ToString("N0"), Out.Size(total.Bytes), ""]);
        Out.Table(["language", "files", "code", "comments", "blank", "size", "share of code"], rows, 1, 2, 3, 4, 5);
        return 0;
    }

    private static Count CountLines(string file, Language lang)
    {
        var c = new Count { Files = 1 };
        string? blockEnd = null;
        foreach (string raw in File.ReadLines(file))
        {
            string line = raw.Trim();
            if (blockEnd is not null)
            {
                c.Comments++;
                int end = line.IndexOf(blockEnd, StringComparison.Ordinal);
                if (end >= 0) blockEnd = null;
                continue;
            }
            if (line.Length == 0) { c.Blank++; continue; }
            if (lang.LineComments.Any(t => line.StartsWith(t, StringComparison.Ordinal))) { c.Comments++; continue; }
            var block = lang.Blocks.FirstOrDefault(b => line.StartsWith(b.Start, StringComparison.Ordinal));
            if (block.Start is not null)
            {
                c.Comments++;
                if (line.IndexOf(block.End, block.Start.Length, StringComparison.Ordinal) < 0) blockEnd = block.End;
                continue;
            }
            c.Code++;
            // A block comment that opens after code on this line and does not close on it.
            foreach (var (start, end) in lang.Blocks)
            {
                if (start == end) continue;   // """ in Python only counts at the start of a line
                int s = line.LastIndexOf(start, StringComparison.Ordinal);
                if (s > 0 && line.IndexOf(end, s + start.Length, StringComparison.Ordinal) < 0) { blockEnd = end; break; }
            }
        }
        return c;
    }

    // ------------------------------------------------------------------ tree

    private static int Tree(Args a)
    {
        a.MaxPositional(1);
        string root = a.PathArg();
        if (!Directory.Exists(root)) throw new UsageException("tree needs a folder.");
        int depth = a.Int("--depth", 4, 1, 64);
        bool sizes = a.Has("--size"), dirsOnly = a.Has("--dirs"), all = a.Has("--all");
        int folders = 0, files = 0;
        Out.Line(Path.GetFileName(Path.TrimEndingDirectorySeparator(root)) + (sizes ? $"  {Out.Size(ProjectCommands.DirectorySize(root))}" : ""), ConsoleColor.Cyan);

        void Walk(string dir, string indent, int level)
        {
            List<string> entries;
            try
            {
                entries = Directory.GetDirectories(dir).Where(d => all || !Workspace.Skip(d)).OrderBy(d => d, StringComparer.OrdinalIgnoreCase)
                    .Concat(dirsOnly ? [] : Directory.GetFiles(dir).OrderBy(f => f, StringComparer.OrdinalIgnoreCase)).ToList();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return; }
            for (int i = 0; i < entries.Count; i++)
            {
                bool last = i == entries.Count - 1;
                string entry = entries[i];
                bool isDir = Directory.Exists(entry);
                Out.Write(indent + (last ? (Out.Unicode ? "└── " : "`-- ") : (Out.Unicode ? "├── " : "|-- ")), ConsoleColor.DarkGray);
                string size = !sizes ? "" : "  " + Out.Size(isDir ? ProjectCommands.DirectorySize(entry) : new FileInfo(entry).Length);
                if (isDir)
                {
                    folders++;
                    Out.Write(Path.GetFileName(entry) + "\\", ConsoleColor.Cyan);
                    Out.Line(size, ConsoleColor.DarkGray);
                    if (level < depth) Walk(entry, indent + (last ? "    " : Out.Unicode ? "│   " : "|   "), level + 1);
                }
                else
                {
                    files++;
                    Out.Write(Path.GetFileName(entry));
                    Out.Line(size, ConsoleColor.DarkGray);
                }
            }
        }
        Walk(root, "", 1);
        Out.Dim($"{folders} folder(s){(dirsOnly ? "" : $", {files} file(s)")}");
        return 0;
    }

    // ------------------------------------------------------------------ todo

    private static int Todo(Args a)
    {
        a.MaxPositional(1);
        string root = a.PathArg();
        string[] tags = a.All("--tag").Count > 0 ? [.. a.All("--tag").Select(t => t.ToUpperInvariant())] : ["TODO", "FIXME", "HACK", "XXX", "BUG"];
        // A note is a tag at the start of a comment, or a tag followed by a colon anywhere in a comment.
        string alt = string.Join('|', tags.Select(Regex.Escape));
        var pattern = new Regex($@"^[\s/*#!;'<>\-]*({alt})\b(?:\([^)]*\))?[\s:\-]*(.*)$|\b({alt})(?:\([^)]*\))?:\s*(.*)$");
        var found = new List<(string File, int Line, string Tag, string Text)>();
        foreach (string file in Workspace.Files(root))
        {
            if (Workspace.LanguageOf(file) is not { } lang || lang.Name is "JSON" or "Text" or "Markdown" || !Workspace.IsText(file)) continue;
            int number = 0;
            bool inBlock = false;
            foreach (string line in File.ReadLines(file))
            {
                number++;
                int comment = inBlock ? 0 : lang.LineComments.Concat(lang.Blocks.Select(b => b.Start))
                    .Select(t => line.IndexOf(t, StringComparison.Ordinal)).Where(i => i >= 0).DefaultIfEmpty(-1).Min();
                if (lang.Blocks.Any(b => b.Start != b.End && line.Contains(b.Start, StringComparison.Ordinal))) inBlock = true;
                if (lang.Blocks.Any(b => line.Contains(b.End, StringComparison.Ordinal) && b.Start != b.End)) inBlock = false;
                if (comment < 0) continue;
                var m = pattern.Match(line[comment..]);
                if (!m.Success) continue;
                bool start = m.Groups[1].Success;
                string tag = m.Groups[start ? 1 : 3].Value;
                string text = m.Groups[start ? 2 : 4].Value.Trim().TrimEnd('*', '/', '-', '>', '#').Trim();
                found.Add((file, number, tag, text.Length > 120 ? text[..117] + "..." : text));
            }
        }
        foreach (var f in found)
        {
            Out.Write($"{Path.GetRelativePath(root, f.File)}:{f.Line}  ", ConsoleColor.DarkGray);
            Out.Write(f.Tag.PadRight(5), f.Tag is "FIXME" or "BUG" ? ConsoleColor.Red : f.Tag is "HACK" or "XXX" ? ConsoleColor.Yellow : ConsoleColor.Cyan);
            Console.WriteLine("  " + f.Text);
        }
        Out.Dim(found.Count == 0 ? "No notes found." : string.Join(", ", found.GroupBy(f => f.Tag).Select(g => $"{g.Count()} {g.Key}")));
        return 0;
    }

    // ------------------------------------------------------------------ deps

    private sealed record Dependency(string Manifest, string Kind, string Name, string Version);

    private static int Deps(Args a)
    {
        a.MaxPositional(1);
        string root = a.PathArg();
        var deps = new List<Dependency>();
        foreach (string file in Workspace.Files(root))
        {
            string name = Path.GetFileName(file);
            string rel = Path.GetRelativePath(root, file);
            string text;
            try
            {
                if (!IsManifest(name)) continue;
                text = File.ReadAllText(file);
            }
            catch (IOException) { continue; }
            deps.AddRange(Parse(name, text).Select(d => d with { Manifest = rel }));
        }
        if (a.Has("--json"))
        {
            Console.WriteLine(JsonSerializer.Serialize(deps, new JsonSerializerOptions { WriteIndented = true }));
            return 0;
        }
        if (deps.Count == 0)
        {
            Out.Line("No declared dependencies found.");
            return 0;
        }
        foreach (var group in deps.GroupBy(d => d.Manifest))
        {
            Out.Heading(group.Key);
            Out.Table(["name", "version", "kind"], group.Select(d => new[] { d.Name, d.Version, d.Kind }));
            Console.WriteLine();
        }
        Out.Dim($"{deps.Count} dependencies in {deps.Select(d => d.Manifest).Distinct().Count()} file(s).");
        return 0;
    }

    private static bool IsManifest(string name) =>
        name.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".fsproj", StringComparison.OrdinalIgnoreCase)
        || name.EndsWith(".vbproj", StringComparison.OrdinalIgnoreCase)
        || (name.StartsWith("requirements", StringComparison.OrdinalIgnoreCase) && name.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
        || name is "Directory.Packages.props" or "Cargo.toml" or "go.mod" or "package.json" or "pyproject.toml" or "pubspec.yaml"
            or "Package.swift" or "composer.json" or "Gemfile" or "pom.xml" or "build.gradle" or "build.gradle.kts" or "build.zig.zon";

    private static IEnumerable<Dependency> Parse(string name, string text)
    {
        if (name.EndsWith("proj", StringComparison.OrdinalIgnoreCase) || name == "Directory.Packages.props")
        {
            foreach (Match m in PackageReference().Matches(text))
            {
                string version = m.Groups["v"].Success ? m.Groups["v"].Value : VersionChild().Match(m.Value) is { Success: true } vc ? vc.Groups[1].Value : "";
                yield return new("", m.Groups["kind"].Value == "PackageVersion" ? "central version" : "package", m.Groups["n"].Value, version);
            }
            foreach (Match m in ProjectReference().Matches(text))
                yield return new("", "project", Path.GetFileNameWithoutExtension(m.Groups[1].Value.Replace('\\', '/')), "");
            yield break;
        }
        switch (name)
        {
            case "Cargo.toml" or "pyproject.toml":
            {
                string section = "";
                bool inArray = false;
                foreach (string raw in text.Split('\n'))
                {
                    string line = raw.Trim();
                    if (line.StartsWith('[') && !inArray) { section = line.Trim('[', ']', ' '); continue; }
                    if (name == "Cargo.toml" && section.EndsWith("dependencies", StringComparison.Ordinal) && TomlKey().Match(line) is { Success: true } k)
                    {
                        string value = k.Groups[2].Value.Trim();
                        string version = value.StartsWith('"') ? value.Trim('"') : TomlVersion().Match(value) is { Success: true } v ? v.Groups[1].Value : value.Contains("path") ? "local" : value.Contains("git") ? "git" : "";
                        yield return new("", section.Replace("dependencies", "").Trim('-', '.') is { Length: > 0 } s ? s : "normal", k.Groups[1].Value, version);
                    }
                    if (name == "pyproject.toml")
                    {
                        if (section == "project" && line.StartsWith("dependencies") && line.Contains('[')) inArray = !line.Contains(']');
                        else if (inArray && line.StartsWith(']')) { inArray = false; continue; }
                        if ((section == "project" && line.StartsWith("dependencies")) || inArray)
                            foreach (Match q in Quoted().Matches(line)) yield return Pep508(q.Groups[1].Value, "normal");
                        if (section.StartsWith("tool.poetry", StringComparison.Ordinal) && section.EndsWith("dependencies", StringComparison.Ordinal) && TomlKey().Match(line) is { Success: true } pk && pk.Groups[1].Value != "python")
                            yield return new("", section.Contains("dev") ? "dev" : "normal", pk.Groups[1].Value, pk.Groups[2].Value.Trim().Trim('"'));
                    }
                }
                break;
            }
            case "go.mod":
                foreach (Match m in GoRequire().Matches(text))
                    yield return new("", m.Groups[3].Success ? "indirect" : "direct", m.Groups[1].Value, m.Groups[2].Value);
                break;
            case "package.json" or "composer.json":
            {
                using var doc = JsonDocument.Parse(text, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
                foreach (var (prop, kind) in new[] { ("dependencies", "normal"), ("devDependencies", "dev"), ("peerDependencies", "peer"), ("optionalDependencies", "optional"), ("require", "normal"), ("require-dev", "dev") })
                    if (doc.RootElement.TryGetProperty(prop, out var list) && list.ValueKind == JsonValueKind.Object)
                        foreach (var p in list.EnumerateObject()) yield return new("", kind, p.Name, p.Value.ToString());
                break;
            }
            case "pubspec.yaml":
            {
                string section = "";
                foreach (string raw in text.Split('\n'))
                {
                    string line = raw.TrimEnd('\r');
                    if (line.Length > 0 && !char.IsWhiteSpace(line[0])) { section = line.TrimEnd(':', ' '); continue; }
                    if (section is "dependencies" or "dev_dependencies" && YamlKey().Match(line) is { Success: true } m)
                        yield return new("", section == "dependencies" ? "normal" : "dev", m.Groups[1].Value, m.Groups[2].Value.Trim().Trim('"', '\'') is { Length: > 0 } v ? v : "(see file)");
                }
                break;
            }
            case "Package.swift":
                foreach (Match m in SwiftPackage().Matches(text)) yield return new("", "package", m.Groups[1].Value.Split('/')[^1].Replace(".git", ""), m.Groups[2].Value);
                break;
            case "Gemfile":
                foreach (Match m in Gem().Matches(text)) yield return new("", "gem", m.Groups[1].Value, m.Groups[2].Value);
                break;
            case "pom.xml":
                foreach (Match m in PomDependency().Matches(text))
                    yield return new("", PomScope().Match(m.Value) is { Success: true } s ? s.Groups[1].Value : "compile", $"{m.Groups[1].Value}:{m.Groups[2].Value}", PomVersion().Match(m.Value) is { Success: true } v ? v.Groups[1].Value : "");
                break;
            case "build.gradle" or "build.gradle.kts":
                foreach (Match m in GradleDependency().Matches(text)) yield return new("", m.Groups[1].Value, m.Groups[2].Value.Contains(':') ? string.Join(':', m.Groups[2].Value.Split(':').Take(2)) : m.Groups[2].Value, m.Groups[2].Value.Split(':').ElementAtOrDefault(2) ?? "");
                break;
            case "build.zig.zon":
                foreach (Match m in ZonDependency().Matches(text)) yield return new("", "package", m.Groups[1].Value, m.Groups[2].Value.Split('/')[^1]);
                break;
            default:
                foreach (string raw in text.Split('\n'))
                {
                    string line = raw.Split('#')[0].Trim();
                    if (line.Length == 0 || line.StartsWith('-')) continue;
                    yield return Pep508(line, "normal");
                }
                break;
        }
    }

    private static Dependency Pep508(string spec, string kind)
    {
        var m = Pep508Name().Match(spec);
        return new("", kind, m.Success ? m.Groups[1].Value : spec, m.Success ? spec[m.Length..].Trim().TrimStart(';').Trim() : "");
    }

    [GeneratedRegex(@"<(?<kind>PackageReference|PackageVersion)\s+(?:Include|Update)=""(?<n>[^""]+)""(?:[^>]*?Version=""(?<v>[^""]*)"")?[^>]*?(?:/>|>[\s\S]*?</(?:PackageReference|PackageVersion)>)")]
    private static partial Regex PackageReference();
    [GeneratedRegex(@"<Version>([^<]+)</Version>")]
    private static partial Regex VersionChild();
    [GeneratedRegex(@"<ProjectReference\s+Include=""([^""]+)""")]
    private static partial Regex ProjectReference();
    [GeneratedRegex(@"^([A-Za-z0-9_.\-]+)\s*=\s*(.+)$")]
    private static partial Regex TomlKey();
    [GeneratedRegex(@"version\s*=\s*""([^""]+)""")]
    private static partial Regex TomlVersion();
    [GeneratedRegex(@"""([^""]+)""")]
    private static partial Regex Quoted();
    [GeneratedRegex(@"^\s*(?:require\s+)?([a-zA-Z0-9.\-_/~]+\.[a-z]{2,}[^\s]*)\s+(v[^\s]+)(\s*//\s*indirect)?\s*$", RegexOptions.Multiline)]
    private static partial Regex GoRequire();
    [GeneratedRegex(@"^\s{2}([A-Za-z0-9_]+):\s*(.*)$")]
    private static partial Regex YamlKey();
    [GeneratedRegex(@"\.package\(\s*(?:name:\s*""[^""]*""\s*,\s*)?url:\s*""([^""]+)""\s*,\s*(?:from:\s*)?""?([^"")]*)""?")]
    private static partial Regex SwiftPackage();
    [GeneratedRegex(@"^\s*gem\s+['""]([^'""]+)['""](?:\s*,\s*['""]([^'""]+)['""])?", RegexOptions.Multiline)]
    private static partial Regex Gem();
    [GeneratedRegex(@"<dependency>\s*<groupId>([^<]+)</groupId>\s*<artifactId>([^<]+)</artifactId>[\s\S]*?</dependency>")]
    private static partial Regex PomDependency();
    [GeneratedRegex(@"<version>([^<]+)</version>")]
    private static partial Regex PomVersion();
    [GeneratedRegex(@"<scope>([^<]+)</scope>")]
    private static partial Regex PomScope();
    [GeneratedRegex(@"\b(implementation|api|compileOnly|runtimeOnly|testImplementation|kapt|ksp)\s*\(?\s*['""]([^'""]+)['""]")]
    private static partial Regex GradleDependency();
    [GeneratedRegex(@"\.([A-Za-z0-9_]+)\s*=\s*\.\{\s*\.url\s*=\s*""([^""]+)""")]
    private static partial Regex ZonDependency();
    [GeneratedRegex(@"^([A-Za-z0-9][A-Za-z0-9._\-]*(?:\[[^\]]*\])?)")]
    private static partial Regex Pep508Name();

    // ------------------------------------------------------------------ encoding

    [DllImport("kernel32.dll")]
    private static extern int GetACP();

    private sealed record TextInfo(string Encoding, string Eol, bool FinalNewline, int BomLength, bool Utf8);

    private static TextInfo Describe(byte[] bytes)
    {
        string enc;
        int bom = 0;
        bool utf8 = false;
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF) { enc = "UTF-8 with BOM"; bom = 3; utf8 = true; }
        else if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE) { enc = "UTF-16 LE"; bom = 2; }
        else if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF) { enc = "UTF-16 BE"; bom = 2; }
        else if (bytes.All(b => b < 0x80)) { enc = "ASCII"; utf8 = true; }
        else
        {
            try { _ = new UTF8Encoding(false, true).GetCharCount(bytes); enc = "UTF-8"; utf8 = true; }
            catch (DecoderFallbackException) { enc = $"ANSI (code page {GetACP()})"; }
        }
        string text = bom == 2 ? (bytes[0] == 0xFF ? Encoding.Unicode : Encoding.BigEndianUnicode).GetString(bytes, 2, bytes.Length - 2) : Encoding.Latin1.GetString(bytes);
        int crlf = 0, lf = 0, cr = 0;
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == '\r') { if (i + 1 < text.Length && text[i + 1] == '\n') { crlf++; i++; } else cr++; }
            else if (text[i] == '\n') lf++;
        }
        string eol = (crlf, lf, cr) switch
        {
            (0, 0, 0) => "none",
            ( > 0, 0, 0) => "CRLF",
            (0, > 0, 0) => "LF",
            (0, 0, > 0) => "CR",
            _ => $"mixed ({crlf} CRLF, {lf} LF{(cr > 0 ? $", {cr} CR" : "")})",
        };
        return new TextInfo(enc, eol, text.EndsWith('\n') || text.EndsWith('\r') || text.Length == 0, bom, utf8);
    }

    private static int Encoding_(Args a)
    {
        string? to = a.Value("--to")?.ToLowerInvariant();
        string? eol = a.Value("--eol")?.ToLowerInvariant();
        if (to is not (null or "utf8" or "utf-8" or "utf8-bom" or "utf-8-bom")) throw new UsageException("--to is utf8 or utf8-bom.");
        if (eol is not (null or "crlf" or "lf")) throw new UsageException("--eol is crlf or lf.");
        var targets = a.Positional.Count == 0 ? [Environment.CurrentDirectory] : a.Positional;
        var files = new List<string>();
        foreach (string t in targets)
        {
            string full = Path.GetFullPath(t);
            if (File.Exists(full)) files.Add(full);
            else if (Directory.Exists(full)) files.AddRange(Workspace.Files(full, a.Has("--all")).Where(f => Workspace.LanguageOf(f) is not null));
            else throw new UsageException($"'{t}' does not exist.");
        }
        string root = Environment.CurrentDirectory;
        int changed = 0;
        var rows = new List<string[]>();
        foreach (string file in files)
        {
            if (!Workspace.IsText(file)) continue;
            byte[] bytes = File.ReadAllBytes(file);
            var info = Describe(bytes);
            if (to is null && eol is null)
            {
                rows.Add([info.Encoding, info.Eol, info.FinalNewline ? "yes" : "no", Path.GetRelativePath(root, file)]);
                continue;
            }
            Encoding source = info.BomLength == 2
                ? (bytes[0] == 0xFF ? Encoding.Unicode : Encoding.BigEndianUnicode)
                : info.Utf8 ? new UTF8Encoding(false) : CodePagesEncodingProvider.Instance.GetEncoding(GetACP()) ?? Encoding.Latin1;
            string text = source.GetString(bytes, info.BomLength, bytes.Length - info.BomLength);
            if (eol is not null) text = text.ReplaceLineEndings(eol == "crlf" ? "\r\n" : "\n");
            bool bom = to is null ? info.BomLength == 3 : to.EndsWith("bom");
            byte[] result = [.. (bom ? new byte[] { 0xEF, 0xBB, 0xBF } : []), .. new UTF8Encoding(false).GetBytes(text)];
            if (result.AsSpan().SequenceEqual(bytes)) continue;
            File.WriteAllBytes(file, result);
            changed++;
            var after = Describe(result);
            Out.Line($"  {Path.GetRelativePath(root, file)}: {info.Encoding}, {info.Eol} -> {after.Encoding}, {after.Eol}");
        }
        if (to is null && eol is null)
        {
            Out.Table(["encoding", "line ends", "final newline", "file"], rows);
            Out.Dim($"{rows.Count} text file(s); {rows.Count(r => r[0].StartsWith("ANSI"))} not UTF-8, {rows.Count(r => r[1].StartsWith("mixed"))} with mixed line ends.");
        }
        else
        {
            Out.Line($"Converted {changed} file(s).", ConsoleColor.Green);
        }
        return 0;
    }
}
