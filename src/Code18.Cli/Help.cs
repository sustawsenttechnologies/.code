using Code18.Toolchains;

namespace Code18.Cli;

internal static class Help
{
    private static readonly Dictionary<string, string> GroupTitles = new()
    {
        ["Projects"] = "Projects",
        ["Programs"] = ".code and .code18 programs",
        ["Extensions"] = "Extensions for the editor",
        ["Code"] = "Source code",
        ["Environment"] = "Languages and environment",
        ["Release"] = "Releases",
        ["Tools"] = "Tools",
    };

    public static int Version()
    {
        Console.WriteLine($"dotcode {BuildTools.ProductVersion}");
        return 0;
    }

    public static int Overview()
    {
        Out.Line($"dotcode {BuildTools.ProductVersion}", ConsoleColor.White);
        Out.Dim(".code 18 Build Tools command line. dotcode and .code run the newest .code version installed; dotcode18 and .code18 run exactly 18.");
        int width = CommandLine.All.Where(c => !c.Hidden).Max(c => c.Name.Length);
        foreach (string group in CommandLine.Groups)
        {
            var commands = CommandLine.All.Where(c => c.Group == group && !c.Hidden).ToList();
            if (commands.Count == 0) continue;
            Console.WriteLine();
            Out.Heading(GroupTitles[group]);
            foreach (var c in commands)
            {
                Out.Write("  " + c.Name.PadRight(width + 2), ConsoleColor.White);
                Out.Line(c.Summary);
            }
        }
        Console.WriteLine();
        Out.Dim("dotcode help <command> shows the options and examples of a command. dotcode --version prints the version.");
        return 0;
    }

    public static int For(Command c)
    {
        Out.Line("dotcode " + c.Usage, ConsoleColor.White);
        Console.WriteLine();
        Console.WriteLine(c.Summary);
        if (c.Aliases.Length > 0) Out.Dim("Also: " + string.Join(", ", c.Aliases));
        if (c.Details is not null)
        {
            Console.WriteLine();
            foreach (string line in c.Details.Split('\n')) Console.WriteLine(line.TrimEnd('\r'));
        }
        return 0;
    }

    public static Command Command => new("help", "Tools", "help [command]", "Lists every command, or shows the options and examples of one.", a =>
    {
        a.MaxPositional(1);
        if (a.Optional(0) is not { } name) return Overview();
        return CommandLine.Find(name) is { } c ? For(c) : Out.Fail($"help: unknown command '{name}'.");
    });
}
