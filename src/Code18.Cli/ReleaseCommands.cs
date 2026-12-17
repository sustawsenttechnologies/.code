using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Code18.Cli;

/// <summary>Getting a project ready to give away: archives, checksums, version numbers and release notes.</summary>
internal static partial class ReleaseCommands
{
    public static IEnumerable<Command> All =>
    [
        new("pack", "Release", "pack [folder] [-o <file.zip>] [--all]", "Packs a project into a zip that is the same byte for byte every time.", Pack)
        {
            Values = ["-o|--out"], Flags = ["--all"],
            Details = """
                Build output, dependencies and hidden folders are left out (--all keeps them). Files are stored in
                name order with one fixed time (SOURCE_DATE_EPOCH when it is set), so the same sources give the same zip.
                """,
        },
        new("checksum", "Release", "checksum <files...> [--algo sha256|sha512|sha384|sha1|md5] [--write] [--check <list>]", "Computes checksums of files, writes them to a list or checks files against one.", Checksum)
        {
            Aliases = ["hash"], Values = ["-a|--algo", "--check"], Flags = ["-w|--write"],
            Details = """
                  dotcode checksum app.code18                    SHA-256 of a file
                  dotcode checksum dist\* --write                 also writes SHA256SUMS next to the files
                  dotcode checksum --check dist\SHA256SUMS       checks every file of the list
                The list has the format of sha256sum: "<hash>  <file name>".
                """,
        },
        new("version", "Release", "version [folder] [bump major|minor|patch | set <x.y.z>] [--dry-run]", "Shows the version of a project, or changes it in every manifest at once.", Version)
        {
            Flags = ["-n|--dry-run"],
            Details = """
                Reads and writes Directory.Build.props, *.csproj, Cargo.toml, package.json, pyproject.toml,
                pubspec.yaml, composer.json and build.zig.zon.
                  dotcode version                 show
                  dotcode version bump patch      1.4.2 -> 1.4.3
                  dotcode version set 2.0.0
                """,
        },
        new("changelog", "Release", "changelog [file | folder] [--version <x>] [--list]", "Prints the notes of one version from CHANGELOG.md (the newest by default).", Changelog)
        {
            Values = ["--version"], Flags = ["--list"],
        },
    ];

    // ------------------------------------------------------------------ pack

    private static int Pack(Args a)
    {
        a.MaxPositional(1);
        string root = a.PathArg();
        if (!Directory.Exists(root)) throw new UsageException("pack needs a folder.");
        string name = Path.GetFileName(Path.TrimEndingDirectorySeparator(root));
        string output = Path.GetFullPath(a.Value("-o") ?? name + ".zip");
        var stamp = Environment.GetEnvironmentVariable("SOURCE_DATE_EPOCH") is { } epoch && long.TryParse(epoch, out long seconds)
            ? DateTimeOffset.FromUnixTimeSeconds(Math.Max(seconds, 315532800)).UtcDateTime
            : new DateTime(2018, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var files = Workspace.Files(root, a.Has("--all"))
            .Where(f => !f.Equals(output, StringComparison.OrdinalIgnoreCase))
            .Select(f => (Full: f, Entry: Path.GetRelativePath(root, f).Replace('\\', '/')))
            .OrderBy(f => f.Entry, StringComparer.Ordinal).ToList();
        long raw = 0;
        string temp = output + ".tmp";
        using (var stream = File.Create(temp))
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create))
        {
            foreach (var (full, entryName) in files)
            {
                var entry = zip.CreateEntry(entryName, CompressionLevel.SmallestSize);
                entry.LastWriteTime = new DateTimeOffset(stamp);
                using var input = File.OpenRead(full);
                using var target = entry.Open();
                input.CopyTo(target);
                raw += input.Length;
            }
        }
        File.Move(temp, output, overwrite: true);
        string hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(output))).ToLowerInvariant();
        Out.Line($"{Path.GetFileName(output)}: {files.Count} file(s), {Out.Size(raw)} -> {Out.Size(new FileInfo(output).Length)}", ConsoleColor.Green);
        Out.Dim($"SHA-256 {hash}");
        return 0;
    }

    // ------------------------------------------------------------------ checksum

    private static HashAlgorithm Algorithm(string name) => name.ToLowerInvariant().Replace("-", "") switch
    {
        "sha256" => SHA256.Create(),
        "sha512" => SHA512.Create(),
        "sha384" => SHA384.Create(),
        "sha1" => SHA1.Create(),
        "md5" => MD5.Create(),
        _ => throw new UsageException($"unknown algorithm '{name}': sha256, sha512, sha384, sha1 or md5."),
    };

    private static string Hash(string file, string algo)
    {
        using var h = Algorithm(algo);
        using var s = File.OpenRead(file);
        return Convert.ToHexString(h.ComputeHash(s)).ToLowerInvariant();
    }

    private static IEnumerable<string> Expand(string pattern)
    {
        if (File.Exists(pattern)) return [Path.GetFullPath(pattern)];
        if (Directory.Exists(pattern)) return Directory.EnumerateFiles(pattern).Order(StringComparer.OrdinalIgnoreCase);
        string dir = Path.GetDirectoryName(pattern) is { Length: > 0 } d ? d : ".";
        string mask = Path.GetFileName(pattern);
        if (mask.IndexOfAny(['*', '?']) >= 0 && Directory.Exists(dir))
            return Directory.EnumerateFiles(dir, mask).Select(Path.GetFullPath).Order(StringComparer.OrdinalIgnoreCase);
        throw new UsageException($"'{pattern}' does not exist.");
    }

    private static int Checksum(Args a)
    {
        string algo = a.Value("-a") ?? "sha256";
        using (Algorithm(algo)) { }
        if (a.Value("--check") is { } list)
        {
            if (!File.Exists(list)) throw new UsageException($"'{list}' does not exist.");
            string dir = Path.GetDirectoryName(Path.GetFullPath(list))!;
            int bad = 0, count = 0;
            foreach (string raw in File.ReadLines(list))
            {
                var m = SumLine().Match(raw.Trim());
                if (!m.Success) continue;
                count++;
                string expected = m.Groups[1].Value.ToLowerInvariant();
                string file = Path.Combine(dir, m.Groups[2].Value);
                string kind = expected.Length switch { 32 => "md5", 40 => "sha1", 96 => "sha384", 128 => "sha512", _ => "sha256" };
                if (!File.Exists(file)) { bad++; Out.Mark(Mark.Fail, m.Groups[2].Value, "missing"); continue; }
                bool ok = Hash(file, kind) == expected;
                if (!ok) bad++;
                Out.Mark(ok ? Mark.Ok : Mark.Fail, m.Groups[2].Value, ok ? null : "checksum does not match");
            }
            Out.Line(bad == 0 ? $"All {count} file(s) match." : $"{bad} of {count} file(s) do not match.", bad == 0 ? ConsoleColor.Green : ConsoleColor.Red);
            return bad == 0 ? 0 : 1;
        }
        if (a.Positional.Count == 0) throw new UsageException("name at least one file.");
        var files = a.Positional.SelectMany(Expand).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        string sumsName = algo.ToUpperInvariant().Replace("-", "") + "SUMS";
        files.RemoveAll(f => Path.GetFileName(f).Equals(sumsName, StringComparison.OrdinalIgnoreCase));
        var lines = new List<(string Dir, string Line)>();
        foreach (string file in files)
        {
            string hash = Hash(file, algo);
            Console.WriteLine($"{hash}  {Text.Relative(Environment.CurrentDirectory, file)}");
            lines.Add((Path.GetDirectoryName(file)!, $"{hash}  {Path.GetFileName(file)}"));
        }
        if (a.Has("-w"))
        {
            foreach (var group in lines.GroupBy(l => l.Dir, StringComparer.OrdinalIgnoreCase))
            {
                string target = Path.Combine(group.Key, sumsName);
                File.WriteAllText(target, string.Join("\n", group.Select(g => g.Line)) + "\n", new UTF8Encoding(false));
                Out.Dim($"Wrote {Text.Relative(Environment.CurrentDirectory, target)}");
            }
        }
        return 0;
    }

    [GeneratedRegex(@"^([0-9a-fA-F]{32,128})\s+\*?(.+)$")]
    private static partial Regex SumLine();

    // ------------------------------------------------------------------ version

    private sealed record VersionSpot(string File, string Version, Func<string, string, string> Replace);

    private static IEnumerable<VersionSpot> FindVersions(string root)
    {
        foreach (string file in Workspace.Files(root).Where(f => Path.GetRelativePath(root, f).Count(c => c == '\\') <= 3))
        {
            string name = Path.GetFileName(file);
            Regex? regex = name switch
            {
                "Directory.Build.props" => XmlVersion(),
                _ when name.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".fsproj", StringComparison.OrdinalIgnoreCase) => XmlVersion(),
                "Cargo.toml" or "pyproject.toml" => TomlVersion(),
                "package.json" or "composer.json" => JsonVersion(),
                "pubspec.yaml" => YamlVersion(),
                "build.zig.zon" => ZonVersion(),
                _ => null,
            };
            if (regex is null) continue;
            string text = File.ReadAllText(file);
            var m = regex.Match(text);
            if (!m.Success) continue;
            var g = m.Groups["v"];
            yield return new VersionSpot(file, g.Value, (content, version) => content[..g.Index] + version + content[(g.Index + g.Length)..]);
        }
    }

    // Only a version written as numbers is changed; $(VersionPrefix) and similar stay as they are.
    [GeneratedRegex(@"<Version>(?<v>\d+(?:\.\d+){1,3}(?:-[0-9A-Za-z.\-]+)?)</Version>")]
    private static partial Regex XmlVersion();
    [GeneratedRegex(@"(?m)^\[(?:package|project|tool\.poetry)\][^\[]*?^version\s*=\s*""(?<v>[^""]+)""")]
    private static partial Regex TomlVersion();
    [GeneratedRegex(@"^\{[^{}]*?""version""\s*:\s*""(?<v>[^""]+)""", RegexOptions.Singleline)]
    private static partial Regex JsonVersion();
    [GeneratedRegex(@"(?m)^version:\s*(?<v>[0-9][^\s#]*)")]
    private static partial Regex YamlVersion();
    [GeneratedRegex(@"\.version\s*=\s*""(?<v>[^""]+)""")]
    private static partial Regex ZonVersion();

    private static int Version(Args a)
    {
        string root = Environment.CurrentDirectory;
        var words = a.Positional.ToList();
        if (words.Count > 0 && (Directory.Exists(words[0]) && words[0] is not ("bump" or "set")))
        {
            root = Path.GetFullPath(words[0]);
            words.RemoveAt(0);
        }
        var spots = FindVersions(root).ToList();
        if (spots.Count == 0) return Out.Fail($"no version found in the project files of {root}.");
        if (words.Count == 0)
        {
            Out.Table(["version", "file"], spots.Select(s => new[] { s.Version, Path.GetRelativePath(root, s.File) }));
            if (spots.Select(s => s.Version).Distinct().Count() > 1) Out.Line("The files do not agree; dotcode version set <x.y.z> makes them equal.", ConsoleColor.Yellow);
            return 0;
        }
        string current = spots.GroupBy(s => s.Version).OrderByDescending(g => g.Count()).First().Key;
        string next = words[0] switch
        {
            "bump" when words.Count == 2 => Bump(current, words[1]),
            "set" when words.Count == 2 => SemVer().IsMatch(words[1]) ? words[1] : throw new UsageException($"'{words[1]}' is not a version like 1.2.3."),
            _ => throw new UsageException("use 'bump major|minor|patch' or 'set <x.y.z>'."),
        };
        bool dry = a.Has("-n");
        foreach (var s in spots)
        {
            if (!dry)
            {
                byte[] bytes = File.ReadAllBytes(s.File);
                bool bom = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF;
                string text = File.ReadAllText(s.File);
                File.WriteAllText(s.File, s.Replace(text, next), new UTF8Encoding(bom));
            }
            Out.Line($"  {Path.GetRelativePath(root, s.File)}: {s.Version} -> {next}");
        }
        Out.Line(dry ? "Nothing written (--dry-run)." : $"Version is now {next}.", ConsoleColor.Green);
        return 0;
    }

    private static string Bump(string version, string part)
    {
        var m = SemVer().Match(version);
        if (!m.Success) throw new UsageException($"'{version}' is not a version like 1.2.3.");
        int major = int.Parse(m.Groups[1].Value), minor = int.Parse(m.Groups[2].Value), patch = m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 0;
        return part switch
        {
            "major" => $"{major + 1}.0.0",
            "minor" => $"{major}.{minor + 1}.0",
            "patch" => $"{major}.{minor}.{patch + 1}",
            _ => throw new UsageException($"bump major, minor or patch, not '{part}'."),
        };
    }

    [GeneratedRegex(@"^(\d+)\.(\d+)(?:\.(\d+))?(?:\.\d+)?(?:-[0-9A-Za-z.\-]+)?$")]
    private static partial Regex SemVer();

    // ------------------------------------------------------------------ changelog

    private static int Changelog(Args a)
    {
        a.MaxPositional(1);
        string path = a.PathArg();
        if (Directory.Exists(path)) path = Path.Combine(path, "CHANGELOG.md");
        if (!File.Exists(path)) return Out.Fail($"no CHANGELOG.md in {Path.GetDirectoryName(path)}.");
        var sections = new List<(string Title, List<string> Lines)>();
        foreach (string line in File.ReadLines(path))
        {
            if (line.StartsWith("## ")) sections.Add((line[3..].Trim(), []));
            else if (sections.Count > 0) sections[^1].Lines.Add(line);
        }
        if (sections.Count == 0) return Out.Fail("the changelog has no '## <version>' headings.");
        if (a.Has("--list"))
        {
            foreach (var s in sections) Console.WriteLine($"{s.Title,-30} {s.Lines.Count(l => l.TrimStart().StartsWith("- ")),4} change(s)");
            return 0;
        }
        var wanted = a.Value("--version") is { } v
            ? sections.FirstOrDefault(s => s.Title.Split(' ', '(')[0].Trim('[', ']', 'v').Equals(v.TrimStart('v'), StringComparison.OrdinalIgnoreCase))
            : sections.FirstOrDefault(s => s.Lines.Any(l => l.Trim().Length > 0));
        if (wanted.Title is null) return Out.Fail($"version '{a.Value("--version")}' is not in the changelog.");
        Out.Heading(wanted.Title);
        var lines = wanted.Lines.SkipWhile(string.IsNullOrWhiteSpace).Reverse().SkipWhile(string.IsNullOrWhiteSpace).Reverse();
        foreach (string line in lines) Console.WriteLine(line);
        return 0;
    }
}
