using System.Text.Json;
using Code18.Format;
using Code18.Runtime.Core;

namespace Code18.Cli;

/// <summary>Running and examining .code and .code18 programs.</summary>
internal static class ProgramCommands
{
    public static IEnumerable<Command> All =>
    [
        new("run", "Programs", "run <program.code18> [args...]", "Runs a .code or .code18 program; its input and output stay in this console.", Run)
        {
            PassThrough = true,
        },
        new("info", "Programs", "info <program> [--dump <section>] [--verify]", "Lists the header and every section of a program.", Info)
        {
            Flags = ["--verify"], Values = ["--dump"],
        },
        new("inspect", "Programs", "inspect <program> [--json] [--top <n>]", "Describes a program: language, entry, how it starts, what takes the space.", Inspect)
        {
            Flags = ["--json"], Values = ["--top"],
        },
        new("unpack", "Programs", "unpack <program> [-o <folder>] [--force]", "Writes the files, modules and manifest of a program into a folder.", Unpack)
        {
            Flags = ["--force"], Values = ["-o|--out"],
            Details = "Built applications come out as their files, Python programs as their modules, plus manifest.json.",
        },
        new("verify", "Programs", "verify <program> [more programs...]", "Checks every section of programs against its checksum.", Verify),
        new("diff", "Programs", "diff <old program> <new program>", "Compares two builds: sections added, removed and changed, and the size difference.", Diff),
    ];

    private static ContainerReader Open(string path)
    {
        if (!File.Exists(path)) throw new UsageException($"'{path}' does not exist.");
        if (!ContainerReader.IsContainer(path)) throw new UsageException($"'{path}' is not a .code or .code18 program.");
        return ContainerReader.Open(path);
    }

    private static int Run(Args a)
    {
        if (a.Positional.Count == 0) throw new UsageException("missing program.");
        string program = a.Positional[0];
        if (!File.Exists(program)) throw new UsageException($"'{program}' does not exist.");
        using var session = new RunSession();
        var done = new ManualResetEventSlim();
        int exitCode = 0;
        session.Output += (text, isError) => (isError ? Console.Error : Console.Out).Write(text);
        session.Exited += (code, _) => { exitCode = code; done.Set(); };
        session.Start(program, a.Positional.Skip(1).ToArray(), Environment.CurrentDirectory);
        _ = Task.Run(() =>
        {
            string? line;
            while ((line = Console.In.ReadLine()) is not null) session.WriteInput(line);
            session.CloseInput();
        });
        done.Wait();
        return exitCode;
    }

    private static int Info(Args a)
    {
        a.MaxPositional(1);
        using var r = Open(a.Arg(0, "program"));
        var h = r.Header;
        Console.WriteLine($"{Path.GetFileName(r.Path)}  v{h.Version}  profile={h.Profile}  flags={h.Flags}  {r.FileLength:N0} B  entry='{r.EntrySection.Name}'");
        Out.Table(["#", "kind", "codec", "offset", "stored", "raw", "name"],
            r.Sections.Select(s => new[] { s.Index.ToString(), s.Kind.ToString(), s.Codec.ToString(), s.DataOffset.ToString(), s.StoredSize.ToString(), s.RawSize.ToString(), s.Name }),
            0, 3, 4, 5);
        if (a.Value("--dump") is { } name)
        {
            int idx = r.Find(name);
            if (idx < 0) return Out.Fail($"no section named '{name}'.");
            Console.WriteLine(r.ReadSectionText(idx));
        }
        if (a.Has("--verify"))
        {
            var problems = r.VerifyAll();
            Out.Line(problems.Count == 0 ? "verify: OK" : string.Join(Environment.NewLine, problems), problems.Count == 0 ? ConsoleColor.Green : ConsoleColor.Red);
            if (problems.Count > 0) return 1;
        }
        return 0;
    }

    private static int Inspect(Args a)
    {
        a.MaxPositional(1);
        int top = a.Int("--top", 10, 0, 1000);
        using var r = Open(a.Arg(0, "program"));
        var h = r.Header;
        ContainerManifest? m = null;
        try { m = r.Manifest; } catch (ContainerFormatException) { }
        var byKind = r.Sections.GroupBy(s => s.Kind)
            .Select(g => (Kind: g.Key, Count: g.Count(), Stored: g.Sum(s => (long)s.StoredSize), Raw: g.Sum(s => (long)s.RawSize)))
            .OrderByDescending(x => x.Stored).ToList();
        long stored = r.Sections.Sum(s => (long)s.StoredSize), raw = r.Sections.Sum(s => (long)s.RawSize);
        var largest = r.Sections.OrderByDescending(s => s.StoredSize).Take(top).ToList();
        DateTime built = DateTimeOffset.FromUnixTimeMilliseconds((long)h.BuildUnixMs).LocalDateTime;

        if (a.Has("--json"))
        {
            var json = new
            {
                file = r.Path, size = r.FileLength, format = h.Version, profile = h.Profile.ToString(), flags = h.Flags.ToString(),
                built = built.ToString("O"), sections = r.Sections.Count, stored, raw,
                manifest = m, kinds = byKind.Select(k => new { kind = k.Kind.ToString(), k.Count, k.Stored, k.Raw }),
                largest = largest.Select(s => new { s.Name, kind = s.Kind.ToString(), stored = s.StoredSize, raw = s.RawSize }),
            };
            Console.WriteLine(JsonSerializer.Serialize(json, new JsonSerializerOptions { WriteIndented = true }));
            return 0;
        }

        Out.Line(Path.GetFileName(r.Path), ConsoleColor.White);
        void Row(string label, string? value) { if (!string.IsNullOrEmpty(value)) { Out.Write($"  {label,-12}", ConsoleColor.DarkGray); Console.WriteLine(value); } }
        Row("Program", m?.Name);
        Row("Language", m?.Language);
        Row("Runtime", m?.Runtime);
        Row("Entry", m?.Entry);
        Row("Window", m is null ? null : m.IsGui ? "desktop (no console)" : "console");
        Row("Profile", h.Profile == ContainerProfile.Code ? ".code (smallest)" : ".code18 (fastest start)");
        Row("Built", $"{built:yyyy-MM-dd HH:mm:ss}{(m?.Compiler is { } c ? "  by " + c : "")}{(m?.Debug == true ? "  debug" : "")}");
        Row("Needs", m?.Requires is { Length: > 0 } req ? string.Join(", ", req) : null);
        Row("Options", h.Flags == ContainerFlags.None ? null : h.Flags.ToString());
        Row("Size", $"{Out.Size(r.FileLength)} on disk, {Out.Size(raw)} unpacked ({(raw == 0 ? 0 : 100.0 * stored / raw):0}% after compression)");
        Console.WriteLine();
        Out.Heading("By kind");
        Out.Table(["kind", "sections", "stored", "unpacked", "share"], byKind.Select(k => new[]
        {
            k.Kind.ToString(), k.Count.ToString(), Out.Size(k.Stored), Out.Size(k.Raw), Out.Bar(stored == 0 ? 0 : (double)k.Stored / stored, 16),
        }), 1, 2, 3);
        if (top > 0)
        {
            Console.WriteLine();
            Out.Heading($"Largest {largest.Count}");
            Out.Table(["stored", "unpacked", "name"], largest.Select(s => new[] { Out.Size(s.StoredSize), Out.Size(s.RawSize), s.Name }), 0, 1);
        }
        return 0;
    }

    private static int Unpack(Args a)
    {
        a.MaxPositional(1);
        string program = a.Arg(0, "program");
        using var r = Open(program);
        string folder = Path.GetFullPath(a.Value("-o") ?? Path.GetFileNameWithoutExtension(program));
        if (Directory.Exists(folder) && Directory.EnumerateFileSystemEntries(folder).Any() && !a.Has("--force"))
            throw new UsageException($"{folder} is not empty (--force writes into it).");
        Directory.CreateDirectory(folder);
        int files = 0;
        long bytes = 0;
        foreach (var s in r.Sections)
        {
            string? rel = s.Kind switch
            {
                SectionKind.File => s.Name,
                SectionKind.Module => s.Name.Replace('.', '/') + ".py",
                SectionKind.Package => s.Name.Replace('.', '/') + "/__init__.py",
                SectionKind.Manifest => "manifest.json",
                SectionKind.Resource => s.Name.StartsWith("$src/") ? "source/" + s.Name[5..] : "resources/" + s.Name.TrimStart('$'),
                _ => null,   // function bodies of .code18 Python programs live inside their modules
            };
            if (rel is null) continue;
            string target = Path.GetFullPath(Path.Combine(folder, rel.Replace('/', Path.DirectorySeparatorChar)));
            if (!target.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            {
                Out.Line($"  skipped {s.Name}: points outside the folder", ConsoleColor.Yellow);
                continue;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            byte[] data = r.ReadSection(s.Index);
            File.WriteAllBytes(target, data);
            files++;
            bytes += data.Length;
        }
        Out.Line($"Unpacked {files} file(s), {Out.Size(bytes)}, into {folder}", ConsoleColor.Green);
        return 0;
    }

    private static int Verify(Args a)
    {
        if (a.Positional.Count == 0) throw new UsageException("missing program.");
        int bad = 0;
        foreach (string file in a.Positional)
        {
            try
            {
                using var r = Open(file);
                var problems = r.VerifyAll();
                if (problems.Count == 0) Out.Mark(Mark.Ok, file, $"{r.Sections.Count} sections");
                else
                {
                    bad++;
                    Out.Mark(Mark.Fail, file, $"{problems.Count} problem(s)");
                    foreach (string p in problems) Out.Dim("      " + p);
                }
            }
            catch (Exception ex) when (ex is ContainerFormatException or UsageException or IOException)
            {
                bad++;
                Out.Mark(Mark.Fail, file, ex.Message);
            }
        }
        return bad == 0 ? 0 : 1;
    }

    private static int Diff(Args a)
    {
        a.MaxPositional(2);
        using var oldR = Open(a.Arg(0, "old program"));
        using var newR = Open(a.Arg(1, "new program"));
        static string Key(SectionInfo s) => $"{s.Kind}:{s.Name}";
        var before = oldR.Sections.ToDictionary(Key);
        var after = newR.Sections.ToDictionary(Key);
        var added = after.Keys.Except(before.Keys).OrderBy(k => k).ToList();
        var removed = before.Keys.Except(after.Keys).OrderBy(k => k).ToList();
        var changed = before.Keys.Intersect(after.Keys).Where(k => before[k].Crc32 != after[k].Crc32 || before[k].RawSize != after[k].RawSize)
            .OrderByDescending(k => Math.Abs((long)after[k].StoredSize - before[k].StoredSize)).ToList();
        int same = before.Count - removed.Count - changed.Count;

        string Delta(long d) => d == 0 ? "0" : (d > 0 ? "+" : "-") + Out.Size(Math.Abs(d));
        Out.Line($"{Path.GetFileName(oldR.Path)} -> {Path.GetFileName(newR.Path)}: {Delta(newR.FileLength - oldR.FileLength)} ({Out.Size(oldR.FileLength)} -> {Out.Size(newR.FileLength)})", ConsoleColor.White);
        Out.Dim($"{same} unchanged, {changed.Count} changed, {added.Count} added, {removed.Count} removed");
        foreach (string k in added) Out.Line($"  + {k}  {Out.Size(after[k].StoredSize)}", ConsoleColor.Green);
        foreach (string k in removed) Out.Line($"  - {k}  {Out.Size(before[k].StoredSize)}", ConsoleColor.Red);
        foreach (string k in changed) Out.Line($"  ~ {k}  {Delta((long)after[k].StoredSize - before[k].StoredSize)}", ConsoleColor.Yellow);

        try
        {
            var mOld = JsonSerializer.SerializeToElement(oldR.Manifest);
            var mNew = JsonSerializer.SerializeToElement(newR.Manifest);
            foreach (var p in mNew.EnumerateObject())
            {
                if (p.Name is "built" or "compiler") continue;
                string was = mOld.TryGetProperty(p.Name, out var v) ? v.ToString() : "";
                if (was != p.Value.ToString()) Out.Line($"  manifest {p.Name}: {was} -> {p.Value}", ConsoleColor.Yellow);
            }
        }
        catch (ContainerFormatException) { }
        return 0;
    }
}
