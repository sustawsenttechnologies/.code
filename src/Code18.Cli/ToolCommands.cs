using System.Diagnostics;
using System.Net;
using System.Text;
using Code18.Compiler;
using Code18.IDE.Services;

namespace Code18.Cli;

/// <summary>Helpers around the work: a local web server, timing commands, Local History and shell completion.</summary>
internal static class ToolCommands
{
    public static IEnumerable<Command> All =>
    [
        new("serve", "Tools", "serve [folder] [-p <port>] [--open]", "Serves a folder on http://localhost (for web pages, wasm and docs).", Serve)
        {
            Values = ["-p|--port"], Flags = ["--open"],
            Details = "Only this computer can open the pages. Folders without index.html show their files. Ctrl+C stops.",
        },
        new("bench", "Tools", "bench [-n <runs>] [--warmup <runs>] <command> [args...]", "Runs a command many times and shows how long it takes (min, median, mean, max).", Bench)
        {
            PassThrough = true,
            Details = """
                  dotcode bench -n 20 dotcode run app.code18
                  dotcode bench --warmup 2 python main.py
                The command's output is hidden; a run that fails stops the measurement.
                """,
        },
        new("history", "Tools", "history [file] [--show <n>] [--restore <n> [-o <file>]] [--deleted [folder]] [--stats]", "Reads the versions Local History of the editor kept for a file.", History)
        {
            Values = ["--show", "--restore", "-o|--out"], Flags = ["--deleted", "--stats"],
            Details = """
                  dotcode history src\main.rs             versions of a file, 1 is the newest
                  dotcode history src\main.rs --show 3    prints version 3
                  dotcode history src\main.rs --restore 3 -o old.rs
                  dotcode history --deleted src          files deleted from a folder that still have versions
                Without -o, --restore writes over the file; its content before that stays in the history.
                """,
        },
        new("completion", "Tools", "completion [powershell]", "Prints a PowerShell script that completes dotcode commands and options with Tab.", Completion)
        {
            Details = """
                Add it to your profile:
                  dotcode completion powershell | Out-String | Invoke-Expression
                or for every window:
                  dotcode completion powershell >> $PROFILE
                """,
        },
        Help.Command,
        new("minify-dir", "Tools", "minify-dir <src> <dst> [--strip-docs]", "Minifies every Python file of a folder.", MinifyDir)
        {
            Flags = ["--strip-docs"], Hidden = true,
        },
    ];

    // ------------------------------------------------------------------ serve

    private static readonly Dictionary<string, string> ContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".html"] = "text/html; charset=utf-8", [".htm"] = "text/html; charset=utf-8", [".css"] = "text/css; charset=utf-8",
        [".js"] = "text/javascript; charset=utf-8", [".mjs"] = "text/javascript; charset=utf-8", [".json"] = "application/json; charset=utf-8",
        [".map"] = "application/json; charset=utf-8", [".wasm"] = "application/wasm", [".svg"] = "image/svg+xml", [".png"] = "image/png",
        [".jpg"] = "image/jpeg", [".jpeg"] = "image/jpeg", [".gif"] = "image/gif", [".webp"] = "image/webp", [".avif"] = "image/avif",
        [".ico"] = "image/x-icon", [".txt"] = "text/plain; charset=utf-8", [".md"] = "text/markdown; charset=utf-8",
        [".xml"] = "application/xml; charset=utf-8", [".pdf"] = "application/pdf", [".woff"] = "font/woff", [".woff2"] = "font/woff2",
        [".ttf"] = "font/ttf", [".otf"] = "font/otf", [".mp4"] = "video/mp4", [".webm"] = "video/webm", [".mp3"] = "audio/mpeg",
        [".wav"] = "audio/wav", [".ogg"] = "audio/ogg", [".zip"] = "application/zip",
    };

    private static int Serve(Args a)
    {
        a.MaxPositional(1);
        string root = a.PathArg();
        if (!Directory.Exists(root)) throw new UsageException("serve needs a folder.");
        int port = a.Int("-p", 8018, 1, 65535);
        var listener = new HttpListener();
        string prefix = $"http://localhost:{port}/";
        listener.Prefixes.Add(prefix);
        try { listener.Start(); }
        catch (HttpListenerException ex) { return Out.Fail($"serve: port {port} cannot be used ({ex.Message}). Choose another with -p."); }
        Out.Line($"Serving {root}", ConsoleColor.White);
        Out.Line($"  {prefix}", ConsoleColor.Cyan);
        Out.Dim("Ctrl+C stops.");
        if (a.Has("--open")) Process.Start(new ProcessStartInfo(prefix) { UseShellExecute = true });
        Console.CancelKeyPress += (_, e) => { e.Cancel = true; listener.Stop(); };
        while (listener.IsListening)
        {
            HttpListenerContext ctx;
            try { ctx = listener.GetContext(); }
            catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException or InvalidOperationException) { break; }
            _ = Task.Run(() => Answer(ctx, root));
        }
        Out.Dim("Stopped.");
        return 0;
    }

    private static void Answer(HttpListenerContext ctx, string root)
    {
        var sw = Stopwatch.StartNew();
        var response = ctx.Response;
        string method = ctx.Request.HttpMethod;
        string rel = Uri.UnescapeDataString(ctx.Request.Url?.AbsolutePath ?? "/").TrimStart('/');
        int status = 200;
        try
        {
            response.AddHeader("Cache-Control", "no-store");
            response.AddHeader("Cross-Origin-Opener-Policy", "same-origin");
            response.AddHeader("Cross-Origin-Embedder-Policy", "require-corp");
            // Any website open in the browser can ask localhost for files: it does not get to use them.
            response.AddHeader("Cross-Origin-Resource-Policy", "same-origin");
            response.AddHeader("X-Content-Type-Options", "nosniff");
            string full = Path.GetFullPath(Path.Combine(root, rel.Replace('/', Path.DirectorySeparatorChar)));
            string rootPrefix = Path.TrimEndingDirectorySeparator(root);
            if (!full.Equals(rootPrefix, StringComparison.OrdinalIgnoreCase) && !full.StartsWith(rootPrefix + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            {
                status = 403;
            }
            else if (rel.Split('/', '\\').Any(p => p.Equals(".git", StringComparison.OrdinalIgnoreCase) || p.StartsWith(".env", StringComparison.OrdinalIgnoreCase)) || full.AsSpan(rootPrefix.Length).Contains(':'))
            {
                status = 403;   // the history of a project and its secrets are not a part of the page
            }
            else if (Directory.Exists(full))
            {
                if (rel.Length > 0 && !rel.EndsWith('/'))
                {
                    status = 301;
                    response.Redirect("/" + rel + "/");
                }
                else if (File.Exists(Path.Combine(full, "index.html")))
                {
                    SendFile(response, Path.Combine(full, "index.html"));
                }
                else
                {
                    SendText(response, Listing(full, rel), "text/html; charset=utf-8");
                }
            }
            else if (File.Exists(full))
            {
                SendFile(response, full);
            }
            else
            {
                status = 404;
            }
            if (status is 403 or 404)
            {
                response.StatusCode = status;
                SendText(response, status == 404 ? "404 Not Found" : "403 Forbidden", "text/plain; charset=utf-8");
            }
        }
        catch (Exception ex) when (ex is IOException or HttpListenerException or UnauthorizedAccessException or ArgumentException)
        {
            status = 500;
        }
        finally
        {
            try { response.Close(); } catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException) { }
        }
        lock (ContentTypes)
        {
            Out.Write($"{DateTime.Now:HH:mm:ss}  ", ConsoleColor.DarkGray);
            Out.Write(status.ToString(), status < 300 ? ConsoleColor.Green : status < 400 ? ConsoleColor.Cyan : ConsoleColor.Red);
            Out.Line($"  {method} /{rel}  {sw.ElapsedMilliseconds} ms");
        }
    }

    private static void SendFile(HttpListenerResponse response, string file)
    {
        response.ContentType = ContentTypes.TryGetValue(Path.GetExtension(file), out var type) ? type : "application/octet-stream";
        using var s = File.OpenRead(file);
        response.ContentLength64 = s.Length;
        s.CopyTo(response.OutputStream);
    }

    private static void SendText(HttpListenerResponse response, string text, string type)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(text);
        response.ContentType = type;
        response.ContentLength64 = bytes.Length;
        response.OutputStream.Write(bytes);
    }

    private static string Listing(string dir, string rel)
    {
        var sb = new StringBuilder();
        string title = WebUtility.HtmlEncode("/" + rel);
        sb.Append($"<!DOCTYPE html><meta charset=utf-8><title>{title}</title>");
        sb.Append("<style>body{font:14px Segoe UI,sans-serif;margin:24px;color:#222}a{color:#0b62c4;text-decoration:none}a:hover{text-decoration:underline}td{padding:2px 16px 2px 0}.s{color:#777;text-align:right}</style>");
        sb.Append($"<h3>{title}</h3><table>");
        if (rel.Length > 0) sb.Append("<tr><td><a href=\"../\">..</a></td></tr>");
        foreach (string d in Directory.GetDirectories(dir).Order(StringComparer.OrdinalIgnoreCase))
        {
            string n = Path.GetFileName(d);
            sb.Append($"<tr><td><a href=\"{Uri.EscapeDataString(n)}/\">{WebUtility.HtmlEncode(n)}/</a></td><td></td></tr>");
        }
        foreach (string f in Directory.GetFiles(dir).Order(StringComparer.OrdinalIgnoreCase))
        {
            string n = Path.GetFileName(f);
            sb.Append($"<tr><td><a href=\"{Uri.EscapeDataString(n)}\">{WebUtility.HtmlEncode(n)}</a></td><td class=s>{Out.Size(new FileInfo(f).Length)}</td></tr>");
        }
        sb.Append("</table>");
        return sb.ToString();
    }

    // ------------------------------------------------------------------ bench

    private static int Bench(Args a)
    {
        var list = a.Positional.ToList();
        int runs = 10, warmup = 1;
        while (list.Count > 1 && list[0] is "-n" or "--runs" or "--warmup")
        {
            if (!int.TryParse(list[1], out int n) || n < 0 || n > 100000) throw new UsageException($"{list[0]} needs a number.");
            if (list[0] == "--warmup") warmup = n; else runs = Math.Max(1, n);
            list.RemoveRange(0, 2);
        }
        if (list.Count == 0) throw new UsageException("missing command.");
        var env = ToolRunner.Environment();
        string exe = ToolRunner.Find(list[0], env) ?? (File.Exists(list[0]) ? Path.GetFullPath(list[0]) : throw new UsageException($"'{list[0]}' was not found."));
        var args = list.Skip(1).ToArray();
        Out.Dim($"{runs} run(s) of {string.Join(' ', list.Select(ToolRunner.Quote))}{(warmup > 0 ? $" after {warmup} warm-up run(s)" : "")}");
        for (int i = 0; i < warmup; i++)
            if (ToolRunner.Run(exe, args, Environment.CurrentDirectory, env, echo: false, quiet: true) is int c && c != 0)
                return Out.Fail($"bench: the command failed with exit code {c}.");
        var times = new List<double>();
        for (int i = 0; i < runs; i++)
        {
            var sw = Stopwatch.StartNew();
            int code = ToolRunner.Run(exe, args, Environment.CurrentDirectory, env, echo: false, quiet: true);
            sw.Stop();
            if (code != 0) return Out.Fail($"bench: run {i + 1} failed with exit code {code}.");
            times.Add(sw.Elapsed.TotalMilliseconds);
            if (!Console.IsOutputRedirected) Console.Write($"\r  run {i + 1}/{runs}  {sw.Elapsed.TotalMilliseconds,8:0.0} ms");
        }
        if (!Console.IsOutputRedirected) Console.Write("\r" + new string(' ', 40) + "\r");
        times.Sort();
        double mean = times.Average();
        double sd = Math.Sqrt(times.Sum(t => (t - mean) * (t - mean)) / times.Count);
        double median = times.Count % 2 == 1 ? times[times.Count / 2] : (times[times.Count / 2 - 1] + times[times.Count / 2]) / 2;
        Out.Table(["min", "median", "mean", "max", "spread"], [[$"{times[0]:0.0} ms", $"{median:0.0} ms", $"{mean:0.0} ms", $"{times[^1]:0.0} ms", $"{(Out.Unicode ? "±" : "+/-")} {sd:0.0} ms"]], 0, 1, 2, 3, 4);
        return 0;
    }

    // ------------------------------------------------------------------ history

    private static int History(Args a)
    {
        a.MaxPositional(1);
        if (a.Has("--stats"))
        {
            var (files, versions, bytes) = LocalHistory.Stats();
            Out.Line($"{versions} version(s) of {files} file(s), {Out.Size(bytes)}");
            Out.Dim(LocalHistory.Root);
            return 0;
        }
        if (a.Has("--deleted"))
        {
            string folder = Path.GetFullPath(a.Optional(0) ?? ".");
            var deleted = LocalHistory.Deleted(folder);
            if (deleted.Count == 0) { Out.Line("No deleted files with versions in this folder."); return 0; }
            Out.Table(["last version", "versions", "file"], deleted.Select(d => new[] { d.Newest.Time.ToLocalTime().ToString("yyyy-MM-dd HH:mm"), d.Versions.ToString(), Path.GetRelativePath(folder, d.Path) }), 1);
            Out.Dim("dotcode history <file> --restore 1 brings a file back.");
            return 0;
        }
        string file = Path.GetFullPath(a.Arg(0, "file"));
        var entries = LocalHistory.List(file).OrderByDescending(e => e.Time).ToList();
        if (entries.Count == 0) { Out.Line("No versions of this file in Local History."); return 0; }
        HistoryEntry Pick(string option)
        {
            int n = a.Int(option, 1, 1, entries.Count);
            return entries[n - 1];
        }
        if (a.Value("--show") is not null)
        {
            Console.Write(LocalHistory.ReadText(file, Pick("--show")));
            return 0;
        }
        if (a.Value("--restore") is not null)
        {
            var entry = Pick("--restore");
            if (a.Value("-o") is { } output)
            {
                File.WriteAllBytes(output, LocalHistory.ReadBytes(file, entry));
                Out.Line($"Wrote the version of {entry.Time.ToLocalTime():yyyy-MM-dd HH:mm:ss} to {output}", ConsoleColor.Green);
            }
            else
            {
                LocalHistory.WriteToDisk(file, entry);
                Out.Line($"Restored {Path.GetFileName(file)} to the version of {entry.Time.ToLocalTime():yyyy-MM-dd HH:mm:ss}.", ConsoleColor.Green);
            }
            return 0;
        }
        Out.Table(["#", "time", "kind", "lines", "change", "size", "name"], entries.Select((e, i) => new[]
        {
            (i + 1).ToString(), e.Time.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"), e.Kind, e.Lines.ToString(),
            e.Added < 0 ? "" : $"+{e.Added} -{e.Removed}", Out.Size(e.Size), e.Label ?? "",
        }), 0, 3, 5);
        return 0;
    }

    // ------------------------------------------------------------------ completion

    private static int Completion(Args a)
    {
        a.MaxPositional(1);
        if (a.Optional(0) is { } shell && shell is not ("powershell" or "pwsh"))
            throw new UsageException("only PowerShell is supported: dotcode completion powershell.");
        var sb = new StringBuilder();
        sb.AppendLine("# dotcode completion for PowerShell");
        sb.AppendLine("$__dotcodeCommands = @{");
        foreach (var c in CommandLine.All.Where(c => !c.Hidden))
        {
            var options = c.Flags.Concat(c.Values).SelectMany(s => s.Split('|')).Where(o => o.StartsWith("--")).Append("--help");
            foreach (string name in c.Aliases.Prepend(c.Name))
                sb.AppendLine($"    '{name}' = @({string.Join(", ", options.Select(o => $"'{o}'"))})");
        }
        sb.AppendLine("}");
        sb.AppendLine("""
            Register-ArgumentCompleter -Native -CommandName dotcode, dotcode18, .code, .code18, dotcode.exe, dotcode18.exe -ScriptBlock {
                param($wordToComplete, $commandAst, $cursorPosition)
                $words = @($commandAst.CommandElements | Select-Object -Skip 1 | ForEach-Object { $_.ToString() })
                if ($words.Count -eq 0 -or ($words.Count -eq 1 -and $wordToComplete)) {
                    $candidates = $__dotcodeCommands.Keys | Sort-Object
                } elseif ($wordToComplete.StartsWith('-')) {
                    $candidates = $__dotcodeCommands[$words[0]]
                } else {
                    return
                }
                $candidates | Where-Object { $_ -like "$wordToComplete*" } | ForEach-Object {
                    [System.Management.Automation.CompletionResult]::new($_, $_, 'ParameterValue', $_)
                }
            }
            """);
        Console.Write(sb.ToString());
        return 0;
    }

    // ------------------------------------------------------------------ minify-dir (used to test the Python minifier)

    private static int MinifyDir(Args a)
    {
        a.MaxPositional(2);
        string source = a.Arg(0, "source folder"), target = a.Arg(1, "target folder");
        bool strip = a.Has("--strip-docs");
        int ok = 0, failed = 0;
        long inBytes = 0, outBytes = 0;
        var sw = Stopwatch.StartNew();
        foreach (string file in Directory.EnumerateFiles(source, "*.py", SearchOption.AllDirectories))
        {
            string rel = Path.GetRelativePath(source, file);
            string dst = Path.Combine(target, rel);
            try
            {
                string src = Code18.Compiler.Python.PySource.ReadFile(file);
                string min = Code18Compiler.MinifySource(src, strip);
                Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
                File.WriteAllText(dst, min);
                inBytes += src.Length;
                outBytes += min.Length;
                ok++;
            }
            catch (Code18.Compiler.Python.PySyntaxException ex)
            {
                Console.WriteLine($"{rel}({ex.Line}): tokenizer: {ex.Message}");
                failed++;
            }
        }
        Console.WriteLine($"minified {ok} file(s), {failed} tokenizer failure(s), {inBytes:N0} -> {outBytes:N0} chars in {sw.ElapsedMilliseconds} ms");
        return failed == 0 ? 0 : 1;
    }
}
