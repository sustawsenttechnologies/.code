using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Code18.IDE.Extensions;

/// <summary>
/// The settings of a Git repository can name programs that Git starts: filters already when it only looks for changes,
/// hooks and others with a commit or a pull. A cloned repository has none, but one that came as a folder, an archive or
/// a .code18 file can have any. The user is asked once before Git works in such a repository.
/// </summary>
internal static partial class RepositoryTrust
{
    /// <summary>Commands that only read; hooks and the programs of remotes, credentials and signing do not run with them.</summary>
    private static readonly HashSet<string> Reading = new(StringComparer.Ordinal)
        { "rev-parse", "status", "show", "log", "diff", "diff-tree", "diff-index", "diff-files", "for-each-ref", "ls-files", "ls-tree", "cat-file", "config", "init", "version", "help" };

    /// <summary>
    /// What the repository at or above <paramref name="folder"/> would start for this command, one line each; empty when
    /// there is nothing. <paramref name="repository"/> is its .git folder.
    /// </summary>
    public static List<string> Programs(string folder, IReadOnlyList<string> args, out string repository)
    {
        repository = "";
        var found = new List<string>();
        int i = 0;
        for (; i < args.Count && args[i].StartsWith('-'); i++)
        {
            if (args[i] == "-C" && i + 1 < args.Count) folder = Path.GetFullPath(Path.Combine(folder, args[++i]));
            else if (args[i] == "-c") i++;
        }
        bool reads = i < args.Count && Reading.Contains(args[i]);
        if (Find(folder) is not { } git) return found;
        repository = git;
        string common = git;
        try
        {
            if (File.Exists(Path.Combine(git, "commondir"))) common = Path.GetFullPath(Path.Combine(git, File.ReadAllText(Path.Combine(git, "commondir")).Trim()));
            foreach (string file in new[] { Path.Combine(common, "config"), Path.Combine(git, "config.worktree") }.Where(File.Exists))
                foreach (var (section, name, key, value) in Settings(File.ReadAllText(file)))
                    if (Starts(section, name, key, value, reads)) found.Add($"{section}{(name.Length > 0 ? "." + name : "")}.{key} = {value}");
            string hooks = Path.Combine(common, "hooks");
            if (!reads && Directory.Exists(hooks))
                found.AddRange(Directory.EnumerateFiles(hooks).Select(h => Path.GetFileName(h)!).Where(h => !h.EndsWith(".sample", StringComparison.OrdinalIgnoreCase)).Order(StringComparer.Ordinal).Select(h => "hooks/" + h));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { found.Add(ex.Message); }   // what cannot be read is not trusted
        return found;
    }

    /// <summary>Changes with every setting and hook the user was asked about.</summary>
    public static string Fingerprint(IEnumerable<string> programs) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', programs))));

    /// <summary>The .git folder Git would use: here or above, as a folder, a file that points to one, or a bare repository.</summary>
    private static string? Find(string folder)
    {
        for (var dir = new DirectoryInfo(folder); dir is not null; dir = dir.Parent)
        {
            string git = Path.Combine(dir.FullName, ".git");
            if (Directory.Exists(git)) return git;
            if (File.Exists(git))
            {
                string text = File.ReadAllText(git).Trim();
                return text.StartsWith("gitdir:", StringComparison.Ordinal) ? Path.GetFullPath(Path.Combine(dir.FullName, text[7..].Trim())) : null;
            }
            if (File.Exists(Path.Combine(dir.FullName, "HEAD")) && Directory.Exists(Path.Combine(dir.FullName, "objects")) && Directory.Exists(Path.Combine(dir.FullName, "refs"))) return dir.FullName;
        }
        return null;
    }

    private static bool Starts(string section, string name, string key, string value, bool reads)
    {
        switch (section)
        {
            case "include" or "includeif": return true;   // settings from another file
            case "filter": return key is "clean" or "smudge" or "process" && !(name == "lfs" && Lfs().IsMatch(value));
            case "diff": return key is "external" or "command" or "textconv";
            case "pager": return value is not ("true" or "false" or "");
            case "core" when key == "fsmonitor": return value is not ("true" or "false" or "");
            case "core" when key == "pager": return true;
        }
        if (reads) return false;
        return section switch
        {
            "core" => key is "sshcommand" or "hookspath" or "editor" or "askpass" or "gitproxy" or "alternaterefscommand",
            "merge" => key == "driver",
            "credential" => key == "helper" && value.Length > 0,
            "gpg" => key == "program",
            "sequence" => key == "editor",
            "remote" => key is "uploadpack" or "receivepack" or "vcs" || key == "url" && value.StartsWith("ext::", StringComparison.OrdinalIgnoreCase),
            "submodule" => key == "update" && value.StartsWith('!'),
            "protocol" => key == "allow",
            _ => false,
        };
    }

    /// <summary>The settings of a config file: section and key in lower case, the name in quotes as it is.</summary>
    private static IEnumerable<(string Section, string Name, string Key, string Value)> Settings(string text)
    {
        string section = "", name = "";
        foreach (string raw in text.Replace("\r\n", "\n").Replace("\\\n", " ").Split('\n'))
        {
            string line = raw.Trim().TrimStart('\uFEFF');
            if (Header().Match(line) is { Success: true } h)
            {
                string[] parts = h.Groups[1].Value.Split('.', 2);   // [section "name"] and the old [section.name]
                section = parts[0].ToLowerInvariant();
                name = h.Groups[2].Success ? h.Groups[2].Value : parts.Length > 1 ? parts[1] : "";
                line = line[h.Length..].Trim();                     // a setting may follow in the same line
            }
            if (line.Length == 0 || line[0] is '#' or ';') continue;
            int eq = line.IndexOf('=');
            yield return (section, name, (eq < 0 ? line : line[..eq]).Trim().ToLowerInvariant(), eq < 0 ? "true" : line[(eq + 1)..].Trim().Trim('"'));
        }
    }

    [GeneratedRegex("""^\[\s*([A-Za-z0-9.-]+)\s*(?:"((?:[^"\\]|\\.)*)")?\s*\]""")]
    private static partial Regex Header();

    /// <summary>What "git lfs install --local" writes.</summary>
    [GeneratedRegex(@"^git-lfs (clean|smudge|filter-process)( --skip)?( -- %f)?$")]
    private static partial Regex Lfs();
}
