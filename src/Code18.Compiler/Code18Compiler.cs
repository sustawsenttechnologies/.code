using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Code18.Compiler.Python;
using Code18.Format;

namespace Code18.Compiler;

/// <summary>
/// "Fast Build": Python project -> .code / .code18 container.
/// Pipeline: discover -> tokenize reachable modules (import graph) -> tree-shake -> strip comments/docstrings/
/// whitespace -> split top-level functions into lazily loaded sections (.code18) -> build jump table -> compress.
/// </summary>
public static partial class Code18Compiler
{
    public const string CompilerVersion = "18.0.0";
    public const string LazyFactoryName = "__c18_lazy__";

    /// <summary>Libraries that read docstrings at runtime; when imported, docstrings are preserved.</summary>
    private static readonly HashSet<string> DocstringConsumers =
        ["click", "typer", "fire", "docopt", "inspect", "pydoc", "doctest", "argh", "plac", "invoke", "sphinx", "typing_extensions_doc"];

    public static CompileResult Compile(string entryFile, string outputPath, CompileOptions? options = null)
    {
        var sw = Stopwatch.StartNew();
        options ??= new CompileOptions();
        var result = new CompileResult { OutputPath = Path.GetFullPath(outputPath) };

        string entry = Path.GetFullPath(entryFile);
        if (!File.Exists(entry))
        {
            result.Diagnostics.Add(new(DiagnosticSeverity.Error, $"Entry file not found: {entry}"));
            return result;
        }
        string root = Path.GetFullPath(options.ProjectRoot ?? Path.GetDirectoryName(entry)!);

        // 1) Discover project modules (cheap directory walk, no file reads).
        var files = DiscoverModules(root);
        string? entryName = ModuleNameFor(root, entry, out bool entryIsPackage, allowNonIdentifiers: true);
        if (entryName is null)
        {
            result.Diagnostics.Add(new(DiagnosticSeverity.Error, $"Entry file must be inside the project root '{root}'.", entry));
            return result;
        }
        files[entryName] = (entry, entryIsPackage);

        // 2) Walk the import graph from the entry point.
        var modules = new Dictionary<string, PyModuleInfo>(StringComparer.Ordinal);
        var queue = new Queue<string>();
        var queued = new HashSet<string>(StringComparer.Ordinal);

        void Enqueue(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            // Parent packages are imported implicitly.
            int dot = -1;
            while ((dot = name.IndexOf('.', dot + 1)) > 0)
            {
                string parent = name[..dot];
                if (files.ContainsKey(parent) && queued.Add(parent)) queue.Enqueue(parent);
            }
            if (files.ContainsKey(name) && queued.Add(name)) queue.Enqueue(name);
        }

        Enqueue(entryName);
        foreach (var forced in options.ForceInclude) Enqueue(forced);

        while (queue.Count > 0)
        {
            string name = queue.Dequeue();
            var (path, isPackage) = files[name];
            PyModuleInfo info;
            try
            {
                string text = PySource.ReadFile(path);
                info = PyModuleInfo.Parse(name, path, Path.GetRelativePath(root, path), isPackage, text);
            }
            catch (PySyntaxException ex)
            {
                result.Diagnostics.Add(new(DiagnosticSeverity.Error, ex.Message, path, ex.Line, ex.Column));
                continue;
            }
            catch (IOException ex)
            {
                result.Diagnostics.Add(new(DiagnosticSeverity.Error, ex.Message, path));
                continue;
            }
            modules[name] = info;

            foreach (var imp in info.Imports)
                foreach (string candidate in ResolveImport(info, imp))
                    Enqueue(candidate);
            foreach (string lit in info.StringLiterals)
                if (lit.Length > 0 && files.ContainsKey(lit)) Enqueue(lit);
            if (info.NamesUsed.Contains("__import__") || info.NamesUsed.Contains("import_module"))
                result.Diagnostics.Add(new(DiagnosticSeverity.Info,
                    "Dynamic import detected: only modules named by string literals are bundled (use ForceInclude for others).", path));
        }

        if (!result.Success) return Finish(result, sw);

        result.ModulesIncluded = modules.Count;
        result.ModulesDropped = options.TreeShake ? files.Count - modules.Count : 0;
        result.SourceBytes = modules.Values.Sum(m => m.SourceBytes);

        // When tree shaking is disabled, every project module is bundled.
        if (!options.TreeShake)
        {
            foreach (var (name, (path, isPackage)) in files.Where(f => !modules.ContainsKey(f.Key)))
            {
                try
                {
                    modules[name] = PyModuleInfo.Parse(name, path, Path.GetRelativePath(root, path), isPackage, PySource.ReadFile(path));
                }
                catch (PySyntaxException ex)
                {
                    result.Diagnostics.Add(new(DiagnosticSeverity.Warning, "Skipped (syntax error): " + ex.Message, path, ex.Line, ex.Column));
                }
            }
            result.ModulesIncluded = modules.Count;
            result.SourceBytes = modules.Values.Sum(m => m.SourceBytes);
        }

        bool keepDocs = !options.StripDocstrings || modules.Values.Any(m =>
            m.NamesUsed.Contains("__doc__") || m.Imports.Any(i => DocstringConsumers.Contains(i.Module.Split('.')[0])));

        // 3) Function-level tree shaking.
        if (options.TreeShake) result.FunctionsRemoved = ShakeFunctions(modules.Values);

        // 4) Emit + 5) assemble the container.
        bool split = options.Profile == ContainerProfile.Code18 && !options.KeepLineNumbers;
        var builder = new ContainerBuilder
        {
            Profile = options.Profile,
            Flags = ContainerFlags.Minified
                    | (options.TreeShake ? ContainerFlags.TreeShaken : 0)
                    | (options.KeepLineNumbers ? ContainerFlags.DebugLines : 0)
                    | (split ? ContainerFlags.FunctionSections : 0),
        };

        var ordered = modules.Values.OrderBy(m => m.Name == entryName ? 0 : 1).ThenBy(m => m.Name, StringComparer.Ordinal).ToList();
        foreach (var module in ordered)
        {
            var (moduleText, functions, docs) = EmitModule(module, keepDocs, options, split);
            result.DocstringsRemoved += docs;
            var moduleBytes = Encoding.UTF8.GetBytes(moduleText);
            result.MinifiedBytes += moduleBytes.Length;
            int index = builder.AddSection(module.Name, module.IsPackage ? SectionKind.Package : SectionKind.Module, moduleBytes);
            if (module.Name == entryName) builder.EntrySection = index;
            foreach (var (fname, ftext) in functions)
            {
                var fbytes = Encoding.UTF8.GetBytes(ftext);
                result.MinifiedBytes += fbytes.Length;
                builder.AddSection(module.Name + ":" + fname, SectionKind.Function, fbytes, index);
                result.FunctionsSplit++;
            }
        }

        var manifest = new ContainerManifest
        {
            Compiler = CompilerVersion,
            Profile = options.Profile == ContainerProfile.Code18 ? "code18" : "code",
            Name = Path.GetFileNameWithoutExtension(entry),
            Runtime = ContainerRuntimes.Python,
            Language = "Python",
            Entry = entryName,
            Python = ">=3.8",
            Requires = ["python"],
            Debug = options.KeepLineNumbers,
            Built = DateTimeOffset.UtcNow.ToString("O"),
            Modules = ordered.Select(m => m.Name).ToArray(),
        };
        builder.AddSection(ContainerSpec.ManifestSectionName, SectionKind.Manifest, manifest.ToUtf8());
        if (options.KeepLineNumbers)
            builder.AddText(ContainerSpec.SourceRootSectionName, SectionKind.Resource, root);
        if (options.IncludeSource)
            SourceBundle.Add(builder, root, files.Values.Select(f => f.Path).Concat(SourceBundle.TopLevel(root)));

        try
        {
            var stats = builder.WriteToFile(result.OutputPath!);
            result.ContainerBytes = stats.FileBytes;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ContainerFormatException)
        {
            result.Diagnostics.Add(new(DiagnosticSeverity.Error, "Cannot write container: " + ex.Message, result.OutputPath));
        }
        return Finish(result, sw);
    }

    /// <summary>Minifies a single Python source file (no tree shaking, no function splitting).</summary>
    /// <exception cref="PySyntaxException">The source cannot be tokenized.</exception>
    public static string MinifySource(string source, bool stripDocstrings = true, bool keepLineNumbers = false)
    {
        var info = PyModuleInfo.Parse("__main__", "<memory>", "<memory>", false, source);
        var options = new CompileOptions { KeepLineNumbers = keepLineNumbers, StripDocstrings = stripDocstrings };
        return EmitModule(info, keepDocs: !stripDocstrings, options, split: false).Module;
    }

    private static CompileResult Finish(CompileResult r, Stopwatch sw)
    {
        r.ElapsedMilliseconds = sw.Elapsed.TotalMilliseconds;
        return r;
    }

    // ---------------------------------------------------------------- discovery

    public static Dictionary<string, (string Path, bool IsPackage)> DiscoverModules(string root)
    {
        var map = new Dictionary<string, (string, bool)>(StringComparer.Ordinal);
        var excluded = new HashSet<string>(CompileOptions.DefaultExcludedDirectories, StringComparer.OrdinalIgnoreCase);
        var stack = new Stack<string>();
        stack.Push(root);
        int budget = 50_000;
        while (stack.Count > 0 && budget > 0)
        {
            string dir = stack.Pop();
            IEnumerable<string> entries;
            try { entries = Directory.EnumerateFileSystemEntries(dir); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { continue; }
            foreach (string e in entries)
            {
                if (--budget <= 0) break;
                string name = Path.GetFileName(e);
                if (Directory.Exists(e))
                {
                    if (!excluded.Contains(name) && !name.StartsWith('.') && IsIdentifier(name)) stack.Push(e);
                    continue;
                }
                if (!name.EndsWith(".py", StringComparison.OrdinalIgnoreCase)) continue;
                string? module = ModuleNameFor(root, e, out bool isPackage, allowNonIdentifiers: false);
                if (module is not null) map[module] = (e, isPackage);
            }
        }
        return map;
    }

    public static string? ModuleNameFor(string root, string file, out bool isPackage, bool allowNonIdentifiers)
    {
        isPackage = false;
        string rel = Path.GetRelativePath(root, file);
        if (rel.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(rel)) return null;
        var parts = rel[..^Path.GetExtension(rel).Length].Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).ToList();
        if (parts.Count > 1 && parts[^1] == "__init__")
        {
            parts.RemoveAt(parts.Count - 1);
            isPackage = true;
        }
        else if (parts.Count == 1 && parts[0] == "__init__")
        {
            return allowNonIdentifiers ? "__init__" : null;
        }
        if (!allowNonIdentifiers && !parts.All(IsIdentifier)) return null;
        return string.Join('.', parts);
    }

    private static bool IsIdentifier(string s) => IdentifierRegex().IsMatch(s);

    private static IEnumerable<string> ResolveImport(PyModuleInfo m, PyImport imp)
    {
        string baseName;
        if (imp.Level == 0)
        {
            baseName = imp.Module;
        }
        else
        {
            string pkg = m.IsPackage ? m.Name : (m.Name.Contains('.') ? m.Name[..m.Name.LastIndexOf('.')] : "");
            for (int k = 1; k < imp.Level; k++)
                pkg = pkg.Contains('.') ? pkg[..pkg.LastIndexOf('.')] : "";
            baseName = imp.Module.Length == 0 ? pkg : (pkg.Length > 0 ? pkg + "." + imp.Module : imp.Module);
        }
        if (baseName.Length > 0) yield return baseName;
        foreach (string n in imp.Names)
            if (n != "*") yield return baseName.Length > 0 ? baseName + "." + n : n;
    }

    // ---------------------------------------------------------------- tree shaking

    private static int ShakeFunctions(IEnumerable<PyModuleInfo> modules)
    {
        var all = modules.ToList();
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        var stringWords = new HashSet<string>(StringComparer.Ordinal);
        foreach (var m in all)
        {
            foreach (var line in m.Lines)
                foreach (var t in line.Tokens)
                    if (t.Type == PyTokenType.Name)
                        counts[t.Text] = counts.GetValueOrDefault(t.Text) + 1;
            foreach (var s in m.StringLiterals)
                foreach (Match w in WordRegex().Matches(s))
                    stringWords.Add(w.Value);
        }

        int removed = 0;
        bool changed = true;
        while (changed)
        {
            changed = false;
            foreach (var m in all)
            {
                if (m.UsesReflection || m.NoShakePragma) continue;
                foreach (var d in m.Defs)
                {
                    if (d.Removed || d.Keep || d.Decorated || IsDunder(d.Name)) continue;
                    if (counts.GetValueOrDefault(d.Name) > 1 || stringWords.Contains(d.Name)) continue;
                    d.Removed = true;
                    removed++;
                    changed = true;
                    for (int i = d.Start; i < d.End; i++)
                        foreach (var t in m.Lines[i].Tokens)
                            if (t.Type == PyTokenType.Name) counts[t.Text] = counts.GetValueOrDefault(t.Text) - 1;
                }
            }
        }
        return removed;
    }

    private static bool IsDunder(string name) => name.Length > 4 && name.StartsWith("__") && name.EndsWith("__");

    // ---------------------------------------------------------------- emission

    private static (string Module, List<(string Name, string Text)> Functions, int Docstrings) EmitModule(
        PyModuleInfo m, bool keepDocs, CompileOptions options, bool split)
    {
        var removedLines = new HashSet<int>();
        foreach (var d in m.Defs.Where(d => d.Removed))
            for (int i = d.Start; i < d.End; i++) removedLines.Add(i);

        var defByStart = m.Defs.Where(d => !d.Removed).ToDictionary(d => m.Lines[d.Start]);

        // Filter: drop removed functions and bare string statements (docstrings / no-op strings).
        int docs = 0;
        var filtered = new List<PyLogicalLine>(m.Lines.Count);
        for (int i = 0; i < m.Lines.Count; i++)
        {
            if (removedLines.Contains(i)) continue;
            var line = m.Lines[i];
            if (!keepDocs && line.IsBareStringStatement)
            {
                docs++;
                continue;
            }
            filtered.Add(line);
        }
        FixEmptyBlocks(filtered);

        var functions = new List<(string, string)>();
        if (!split || m.HasFutureImport)
            return (PyEmitter.Emit(filtered, options.KeepLineNumbers), functions, docs);

        var moduleLines = new List<PyLogicalLine>(filtered.Count);
        for (int i = 0; i < filtered.Count; i++)
        {
            var line = filtered[i];
            if (line.Indent == 0 && defByStart.TryGetValue(line, out var def) &&
                !def.Decorated && !def.NoSplit && !def.Keep && def.SimpleSignature && !IsDunder(def.Name))
            {
                int end = i + 1;
                while (end < filtered.Count && filtered[end].Indent > 0) end++;
                var body = filtered.GetRange(i, end - i);
                string text = PyEmitter.Emit(body);
                if (Encoding.UTF8.GetByteCount(text) >= options.MinSplitBytes)
                {
                    functions.Add((def.Name, text));
                    moduleLines.Add(StubLine(def.Name, line.StartLine));
                    i = end - 1;
                    continue;
                }
            }
            moduleLines.Add(line);
        }
        return (PyEmitter.Emit(moduleLines), functions, docs);
    }

    /// <summary>name=__c18_lazy__('name') — the jump-table stub that loads the real function on first call.</summary>
    private static PyLogicalLine StubLine(string name, int line) =>
        new(0,
        [
            new PyToken(PyTokenType.Name, name, line, 0),
            new PyToken(PyTokenType.Op, "=", line, 0),
            new PyToken(PyTokenType.Name, LazyFactoryName, line, 0),
            new PyToken(PyTokenType.Op, "(", line, 0),
            new PyToken(PyTokenType.String, "'" + name + "'", line, 0),
            new PyToken(PyTokenType.Op, ")", line, 0),
        ]);

    /// <summary>A block whose only statements were removed gets a "0" placeholder statement.</summary>
    private static void FixEmptyBlocks(List<PyLogicalLine> lines)
    {
        for (int i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            if (!line.EndsWithColon) continue;
            bool empty = i + 1 >= lines.Count || lines[i + 1].Indent <= line.Indent;
            if (empty)
                lines.Insert(i + 1, new PyLogicalLine(line.Indent + 1, [new PyToken(PyTokenType.Number, "0", line.StartLine, 0)]) { Synthetic = true });
        }
    }

    [GeneratedRegex(@"^[A-Za-z_\p{L}][A-Za-z0-9_\p{L}\p{Nd}]*$")]
    private static partial Regex IdentifierRegex();

    [GeneratedRegex(@"[A-Za-z_][A-Za-z0-9_]*")]
    private static partial Regex WordRegex();
}
