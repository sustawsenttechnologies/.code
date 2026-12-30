using System.Text;
using Code18.Compiler;
using Code18.Format;
using Code18.Runtime.Core;
using Code18.Toolchains;

namespace Code18.Cli;

internal delegate int CommandHandler(Args a);

/// <summary>
/// One dotcode command. <see cref="Flags"/> are options without a value, <see cref="Values"/> options that take one;
/// "-o|--out" names an option and its alias (the first name is the one the handler asks for).
/// </summary>
internal sealed record Command(string Name, string Group, string Usage, string Summary, CommandHandler Run)
{
    public string[] Aliases { get; init; } = [];
    public string[] Flags { get; init; } = [];
    public string[] Values { get; init; } = [];
    /// <summary>Longer help: what the command does, with examples. Shown by "dotcode help &lt;command&gt;".</summary>
    public string? Details { get; init; }
    /// <summary>Every argument goes to the handler as it is (exec, shell): nothing is read as an option.</summary>
    public bool PassThrough { get; init; }
    public bool Hidden { get; init; }
}

/// <summary>A wrong command line: the message is shown with the usage of the command.</summary>
internal sealed class UsageException(string message) : Exception(message);

internal static class CommandLine
{
    public static readonly string[] Groups = ["Projects", "Programs", "Extensions", "Code", "Environment", "Release", "Tools"];

    public static IReadOnlyList<Command> All { get; } =
    [
        .. ProjectCommands.All, .. ProgramCommands.All, .. ExtensionCommands.All, .. CodeCommands.All,
        .. ToolchainCommands.All, .. EnvironmentCommands.All, .. BinaryCommands.All, .. ReleaseCommands.All, .. ToolCommands.All,
    ];

    public static Command? Find(string name) =>
        All.FirstOrDefault(c => c.Name.Equals(name, StringComparison.OrdinalIgnoreCase)
            || c.Aliases.Contains(name, StringComparer.OrdinalIgnoreCase));

    public static int Run(string[] args)
    {
        Out.Prepare();
        if (args.Length == 0 || args[0] is "-h" or "--help" or "-?" or "/?") return Help.Overview();
        if (args[0] is "--version" or "-V") return Help.Version();

        var command = Find(args[0]);
        if (command is null)
        {
            var close = All.Where(c => !c.Hidden).Select(c => c.Name)
                .Select(n => (Name: n, Distance: Text.Distance(n, args[0].ToLowerInvariant())))
                .Where(x => x.Distance <= Math.Max(2, args[0].Length / 3)).OrderBy(x => x.Distance).Select(x => x.Name).ToList();
            Out.Fail($"unknown command '{args[0]}'.");
            if (close.Count > 0) Out.Hint("Did you mean: " + string.Join(", ", close.Take(3)) + "?");
            Out.Hint("All commands: dotcode help");
            return 2;
        }

        string[] rest = args[1..];
        if (!command.PassThrough && rest.Length == 1 && rest[0] is "-h" or "--help" or "-?") return Help.For(command);
        try
        {
            return command.Run(Args.Parse(command, rest));
        }
        catch (UsageException ex)
        {
            Out.Fail($"{command.Name}: {ex.Message}");
            Out.Hint($"usage: dotcode {command.Usage}");
            return 2;
        }
        catch (OperationCanceledException)
        {
            Out.Fail($"{command.Name}: cancelled.");
            return 130;
        }
        catch (Exception ex) when (ex is ContainerFormatException or PythonNotFoundException or IOException or ToolchainException
            or UnauthorizedAccessException or InvalidDataException or HttpRequestException or System.Text.Json.JsonException or System.ComponentModel.Win32Exception)
        {
            return Out.Fail($"{command.Name}: {ex.Message}");
        }
    }
}

/// <summary>The arguments of one command: positional values and options, checked against the command's options.</summary>
internal sealed class Args
{
    private readonly Dictionary<string, List<string>> _options = new(StringComparer.Ordinal);

    public List<string> Positional { get; } = [];

    public static Args Parse(Command command, string[] raw)
    {
        var a = new Args();
        if (command.PassThrough)
        {
            a.Positional.AddRange(raw);
            return a;
        }
        var flags = Names(command.Flags);
        var values = Names(command.Values);
        for (int i = 0; i < raw.Length; i++)
        {
            string token = raw[i];
            if (token == "--")
            {
                a.Positional.AddRange(raw[(i + 1)..]);
                break;
            }
            if (token.Length < 2 || token[0] != '-' || double.TryParse(token, out _))
            {
                a.Positional.Add(token);
                continue;
            }
            string name = token;
            string? value = null;
            int eq = token.IndexOf('=');
            if (token.StartsWith("--") && eq > 2) { name = token[..eq]; value = token[(eq + 1)..]; }
            if (values.TryGetValue(name, out string? canonical))
            {
                if (value is null)
                {
                    if (i + 1 >= raw.Length) throw new UsageException($"{name} needs a value.");
                    value = raw[++i];
                }
                a.Add(canonical, value);
            }
            else if (flags.TryGetValue(name, out canonical) && value is null)
            {
                a.Add(canonical, "");
            }
            else
            {
                throw new UsageException($"unknown option '{name}'.");
            }
        }
        return a;
    }

    private static Dictionary<string, string> Names(string[] specs)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string spec in specs)
        {
            string[] names = spec.Split('|');
            foreach (string n in names) map[n] = names[0];
        }
        return map;
    }

    private void Add(string name, string value)
    {
        if (!_options.TryGetValue(name, out var list)) _options[name] = list = [];
        list.Add(value);
    }

    public bool Has(string name) => _options.ContainsKey(name);

    public string? Value(string name) => _options.TryGetValue(name, out var list) ? list[^1] : null;

    public IReadOnlyList<string> All(string name) => _options.TryGetValue(name, out var list) ? list : [];

    public int Int(string name, int fallback, int min = int.MinValue, int max = int.MaxValue)
    {
        string? v = Value(name);
        if (v is null) return fallback;
        if (!int.TryParse(v, out int n) || n < min || n > max)
            throw new UsageException($"{name} must be a whole number{(min > int.MinValue ? $" from {min}" : "")}{(max < int.MaxValue ? $" to {max}" : "")}.");
        return n;
    }

    public string Arg(int index, string what) =>
        index < Positional.Count ? Positional[index] : throw new UsageException($"missing {what}.");

    public string? Optional(int index) => index < Positional.Count ? Positional[index] : null;

    /// <summary>The folder or file a command works on: the first positional argument, or the current folder.</summary>
    public string PathArg(int index = 0)
    {
        string path = Path.GetFullPath(Optional(index) ?? ".");
        if (!Directory.Exists(path) && !File.Exists(path)) throw new UsageException($"'{Optional(index)}' does not exist.");
        return path;
    }

    public void MaxPositional(int count)
    {
        if (Positional.Count > count) throw new UsageException($"unexpected argument '{Positional[count]}'.");
    }
}

/// <summary>Console output: colours only on a real console (not when redirected, not with NO_COLOR).</summary>
internal static class Out
{
    /// <summary>The console as it is, for the output of a program that was started (dotcode run).</summary>
    public static TextWriter Raw { get; private set; } = Console.Out;
    public static TextWriter RawError { get; private set; } = Console.Error;

    /// <summary>Every --json output: indented, with letters of all languages as they are.</summary>
    public static readonly System.Text.Json.JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static bool Color { get; private set; }

    /// <summary>Box-drawing characters only on a real console; redirected output stays ASCII.</summary>
    public static bool Unicode { get; private set; }

    public static void Prepare()
    {
        Color = !Console.IsOutputRedirected && Environment.GetEnvironmentVariable("NO_COLOR") is null;
        Unicode = !Console.IsOutputRedirected;
        // DOTCODE_OUTPUT=utf-8: dotcode build --all reads the output of the builds it starts.
        if (!Console.IsOutputRedirected || Environment.GetEnvironmentVariable("DOTCODE_OUTPUT") == "utf-8")
        {
            try { Console.OutputEncoding = new UTF8Encoding(false); } catch (IOException) { }
        }
        Raw = Console.Out;
        RawError = Console.Error;
        if (!Console.IsOutputRedirected) Console.SetOut(new PlainWriter(Console.Out));
        if (!Console.IsErrorRedirected) Console.SetError(new PlainWriter(Console.Error));
    }

    public static void Write(string text, ConsoleColor? color = null)
    {
        if (color is { } c && Color)
        {
            var old = Console.ForegroundColor;
            Console.ForegroundColor = c;
            Console.Write(text);
            Console.ForegroundColor = old;
        }
        else
        {
            Console.Write(text);
        }
    }

    public static void Line(string text = "", ConsoleColor? color = null)
    {
        Write(text, color);
        Console.WriteLine();
    }

    public static void Heading(string text) => Line(text, ConsoleColor.Cyan);

    public static void Dim(string text) => Line(text, ConsoleColor.DarkGray);

    /// <summary>"  [ ok ] text" and the other states of doctor and verify.</summary>
    public static void Mark(Mark mark, string text, string? detail = null)
    {
        var (label, color) = mark switch
        {
            Cli.Mark.Ok => (" ok ", ConsoleColor.Green),
            Cli.Mark.Warn => ("warn", ConsoleColor.Yellow),
            Cli.Mark.Fail => ("fail", ConsoleColor.Red),
            _ => (" -- ", ConsoleColor.DarkGray),
        };
        Write("  [");
        Write(label, color);
        Write("] ");
        Write(text);
        if (detail is not null) Write("  " + detail, ConsoleColor.DarkGray);
        Console.WriteLine();
    }

    public static int Fail(string message)
    {
        if (Color && !Console.IsErrorRedirected)
        {
            var old = Console.ForegroundColor;
            Console.ForegroundColor = ConsoleColor.Red;
            Console.Error.WriteLine("dotcode: " + message);
            Console.ForegroundColor = old;
        }
        else
        {
            Console.Error.WriteLine("dotcode: " + message);
        }
        return 1;
    }

    public static void Hint(string message) => Console.Error.WriteLine("  " + message);

    /// <summary>A table with a header line; columns in <paramref name="right"/> are aligned to the right.</summary>
    public static void Table(string[] headers, IEnumerable<string[]> rows, params int[] right)
    {
        var list = rows.ToList();
        int[] widths = headers.Select((h, i) => Math.Max(h.Length, list.Count == 0 ? 0 : list.Max(r => i < r.Length ? r[i].Length : 0))).ToArray();
        string Format(string[] row) => string.Join("  ", row.Select((cell, i) =>
            i == row.Length - 1 && !right.Contains(i) ? cell : right.Contains(i) ? cell.PadLeft(widths[i]) : cell.PadRight(widths[i])));
        Line(Format(headers).TrimEnd(), ConsoleColor.DarkGray);
        foreach (var row in list) Line(Format(row).TrimEnd());
    }

    public static string Size(long bytes) => bytes switch
    {
        < 0 => "-",
        < 1024 => $"{bytes} B",
        < 1024 * 1024 => $"{bytes / 1024.0:0.#} KB",
        < 1024L * 1024 * 1024 => $"{bytes / 1024.0 / 1024:0.#} MB",
        _ => $"{bytes / 1024.0 / 1024 / 1024:0.##} GB",
    };

    public static string Duration(TimeSpan t) =>
        t.TotalSeconds < 1 ? $"{t.TotalMilliseconds:0} ms" : t.TotalMinutes < 1 ? $"{t.TotalSeconds:0.00} s" : $"{(int)t.TotalMinutes} min {t.Seconds} s";

    public static string Bar(double fraction, int width = 20)
    {
        int full = (int)Math.Round(Math.Clamp(fraction, 0, 1) * width);
        return new string('#', full) + new string('.', width - full);
    }
}

/// <summary>
/// The console without control characters: names and texts dotcode shows can come from files of others, and escape
/// sequences in them could change what is on the screen, the title of the window or the clipboard.
/// </summary>
internal sealed class PlainWriter(TextWriter console) : TextWriter
{
    public override Encoding Encoding => console.Encoding;

    public override void Write(char value) => console.Write(Plain(value) ? value : '\uFFFD');

    public override void Write(string? value)
    {
        if (value is not null) console.Write(value.All(Plain) ? value : string.Concat(value.Select(c => Plain(c) ? c : '\uFFFD')));
    }

    public override void Write(char[] buffer, int index, int count) => Write(new string(buffer, index, count));

    public override void WriteLine(string? value) => Write(value + "\r\n");
    public override void WriteLine() => console.WriteLine();
    public override void Flush() => console.Flush();

    private static bool Plain(char c) => c is '\r' or '\n' or '\t' or '\b' || !char.IsControl(c);
}

internal enum Mark { Ok, Warn, Fail, Skip }

internal static class Text
{
    /// <summary>Edit distance, for "did you mean".</summary>
    public static int Distance(string a, string b)
    {
        var d = new int[a.Length + 1, b.Length + 1];
        for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
        for (int j = 0; j <= b.Length; j++) d[0, j] = j;
        for (int i = 1; i <= a.Length; i++)
            for (int j = 1; j <= b.Length; j++)
                d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
        return d[a.Length, b.Length];
    }

    /// <summary>A path relative to <paramref name="root"/> for display.</summary>
    public static string Relative(string root, string path)
    {
        string rel = Path.GetRelativePath(root, path);
        return rel == "." ? Path.GetFileName(Path.TrimEndingDirectorySeparator(path)) : rel;
    }
}
