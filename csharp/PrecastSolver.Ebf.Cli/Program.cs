// Port of ebf_api/cli.py: the `ebf` command line (same commands, arguments, JSON output and exit codes).
//
//   ebf get FILE [PATH]                 value at a path (JSON)
//   ebf set FILE PATH VALUE (-o OUT | --in-place)   set one value
//   ebf summary FILE                    key inputs (JSON)
//   ebf strands FILE                    every strand: id, x, y, group, debonded, draped
//   ebf diff A B                        differences (JSON lines: path, a, b)
//   ebf apply FILE EDITS.json (-o OUT | --in-place)   run a list of operations
//   ebf ops FILE '[{"op": ...}]' (-o OUT | --in-place)  same, operations inline
//   ebf schema                          every high-level operation and its parameters
//   ebf check FILE                      validation warnings
//   ebf decode FILE [OUT.json]          readable JSON (numbers kept as written)
//
// Output is written as Python writes it on Windows (text mode: "\n" becomes "\r\n").
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace PrecastSolver.Ebf.Cli
{
    /// <summary>Python's OSError, with its message ("[Errno 2] No such file or directory: 'x'").</summary>
    sealed class OsError : Exception
    {
        public OsError(string message) : base(message) { }
    }

    /// <summary>argparse's error: usage + "prog cmd: error: ..." on stderr, exit 2.</summary>
    sealed class UsageError : Exception
    {
        public string Usage { get; }
        public UsageError(string usage, string message) : base(message) { Usage = usage; }
    }

    sealed class Args
    {
        public string Cmd = "";
        public Dictionary<string, string?> Pos = new Dictionary<string, string?>();
        public string? Output;
        public bool InPlace, DryRun, Backup;
        public string? File => Pos.TryGetValue("file", out var f) ? f : null;
    }

    public static class Program
    {
        const string Prog = "ebf";

        const string Doc = @"Command line for ebf_api.

  ebf get FILE [PATH]                 value at a path (JSON)
  ebf set FILE PATH VALUE (-o OUT | --in-place)   set one value
  ebf summary FILE                    key inputs (JSON)
  ebf strands FILE                    every strand: id, x, y, group, debonded, draped
  ebf diff A B                        differences (JSON lines: path, a, b)
  ebf apply FILE EDITS.json (-o OUT | --in-place)   run a list of operations
  ebf ops FILE '[{""op"": ...}]' (-o OUT | --in-place)  same, operations inline
  ebf schema                          every high-level operation and its parameters
  ebf check FILE                      validation warnings
  ebf decode FILE [OUT.json]          readable JSON (numbers kept as written)

Writing commands (set, apply, ops) need -o OUT or --in-place; --dry-run instead prints the changes
(JSON) and writes nothing; --backup keeps FILE.bak when writing in place. Edits are all or
nothing: on any error nothing is written and the exit code is 2.

EDITS may be ""-"" to read the JSON from stdin, which avoids shell quoting. In PowerShell:
    '[{""op"": ""set_span_ft"", ""value"": 60}]' | ebf ops in.ebf - -o out.ebf
    Get-Content edits.json -Raw | ebf apply in.ebf - -o out.ebf
(inline JSON as an argument needs the inner quotes escaped in Windows PowerShell 5.1:
 '[{\""op\"": \""set_span_ft\"", \""value\"": 60}]'). For `set`, VALUE is parsed as JSON for number /
true-false / list fields; a text field takes VALUE as raw text.
";

        // command -> (positionals (name, optional), writer options)
        static readonly Dictionary<string, ((string name, bool optional)[] pos, bool writer)> Commands =
            new Dictionary<string, ((string, bool)[], bool)>
            {
                ["get"] = (new[] { ("file", false), ("path", true) }, false),
                ["set"] = (new[] { ("file", false), ("path", false), ("value", false) }, true),
                ["summary"] = (new[] { ("file", false) }, false),
                ["strands"] = (new[] { ("file", false) }, false),
                ["diff"] = (new[] { ("a", false), ("b", false) }, false),
                ["apply"] = (new[] { ("file", false), ("edits", false) }, true),
                ["ops"] = (new[] { ("file", false), ("ops", false) }, true),
                ["schema"] = (new (string, bool)[0], false),
                ["check"] = (new[] { ("file", false) }, false),
                ["decode"] = (new[] { ("file", false), ("out", true) }, false),
            };

        static readonly string[] CommandOrder = { "get", "set", "summary", "strands", "diff", "apply", "ops", "schema", "check", "decode" };

        static TextWriter _stdout = Console.Out, _stderr = Console.Error;

        public static int Main(string[] argv)
        {
            var enc = new UTF8Encoding(false);
            _stdout = new StreamWriter(Console.OpenStandardOutput(), enc) { AutoFlush = true };
            _stderr = new StreamWriter(Console.OpenStandardError(), enc) { AutoFlush = true };
            return Run(argv, _stdout, _stderr, null);
        }

        /// <summary>main(argv) with the streams given (stdin: null = the console's).</summary>
        public static int Run(string[] argv, TextWriter stdout, TextWriter stderr, TextReader? stdin)
        {
            _stdout = stdout;
            _stderr = stderr;
            Args args;
            try
            {
                args = Parse(argv);
            }
            catch (UsageError e)
            {
                Err(e.Usage + "\n" + e.Message + "\n");
                return 2;
            }
            catch (HelpShown)
            {
                return 0;
            }

            try
            {
                switch (args.Cmd)
                {
                    case "schema":
                        Out(Beam.Schema());
                        break;
                    case "get":
                        Out(OpenDoc(args.File!).Get(args.Pos["path"] ?? ""));
                        break;
                    case "summary":
                        Out(OpenBeam(args.File!).Summary());
                        break;
                    case "strands":
                        Out(OpenBeam(args.File!).Strands());
                        break;
                    case "check":
                        Out(OpenBeam(args.File!).Check());
                        break;
                    case "diff":
                        foreach (var row in OpenDoc(args.Pos["a"]!).Diff(OpenDoc(args.Pos["b"]!)))
                            Write(_stdout, PyJson.Dumps(row, clean: false) + "\n");
                        break;
                    case "decode":
                    {
                        var text = MakeTemplates.Indent(OpenDoc(args.File!).ToJsonText()) + "\n";
                        var outPath = args.Pos["out"];
                        if (!string.IsNullOrEmpty(outPath))
                            OsCall(outPath!, () => System.IO.File.WriteAllBytes(outPath!, SurrogatePassUtf8(text)));
                        else
                            Write(_stdout, text);
                        break;
                    }
                    case "set":
                    {
                        var target = Target(args);
                        var b = OpenBeam(args.File!);
                        var path = args.Pos["path"]!;
                        var cur = b.Doc.Get(path);
                        var raw = args.Pos["value"]!;
                        b.Apply(new List<object?> { PyDict.Of("op", "set", "path", path, "value", cur is string ? raw : JsonValue(raw)) });
                        WriteResult(b, args, target);
                        break;
                    }
                    case "apply":
                    case "ops":
                    {
                        var target = Target(args);
                        var ops = ReadEdits(args.Cmd == "apply" ? args.Pos["edits"]! : args.Pos["ops"]!, args.Cmd == "ops", stdin);
                        var b = OpenBeam(args.File!);
                        var results = b.Apply(ops);
                        if (results.Any(r => r != null))
                            Write(_stderr, "results: " + PyJson.Dumps(results, clean: false) + "\n");
                        WriteResult(b, args, target);
                        break;
                    }
                }
            }
            catch (PyKeyError e)
            {
                Err($"error: missing key {e.Message}\n");
                return 2;
            }
            catch (PyException e) when (e is EbfError || e.PyType == "ValueError" || e.PyType == "TypeError"
                                        || e.PyType == "AttributeError" || e.PyType == "JSONDecodeError")
            {
                Err($"error: {e.Message}\n");
                return 2;
            }
            catch (OsError e)
            {
                Err($"error: {e.Message}\n");
                return 2;
            }
            catch (InvalidCastException e)          // Python: TypeError
            {
                Err($"error: {e.Message}\n");
                return 2;
            }
            return 0;
        }

        // ---------------------------------------------------------------- output

        static void Write(TextWriter w, string text) => w.Write(text.Replace("\n", Environment.NewLine));

        static void Err(string text) => Write(_stderr, text);

        /// <summary>_out: json.dumps(obj, indent=2, default=str) + "\n"</summary>
        static void Out(object? obj) => Write(_stdout, PyJson.Dumps(PyV.Norm(obj), indent: 2, clean: false) + "\n");

        static byte[] SurrogatePassUtf8(string s)
        {
            var ms = new MemoryStream();
            for (int i = 0; i < s.Length; i++)
            {
                int cp = s[i];
                if (char.IsHighSurrogate(s[i]) && i + 1 < s.Length && char.IsLowSurrogate(s[i + 1]))
                {
                    cp = char.ConvertToUtf32(s[i], s[i + 1]);
                    i++;
                }
                if (cp < 0x80) ms.WriteByte((byte)cp);
                else if (cp < 0x800)
                {
                    ms.WriteByte((byte)(0xC0 | (cp >> 6)));
                    ms.WriteByte((byte)(0x80 | (cp & 0x3F)));
                }
                else if (cp < 0x10000)
                {
                    ms.WriteByte((byte)(0xE0 | (cp >> 12)));
                    ms.WriteByte((byte)(0x80 | ((cp >> 6) & 0x3F)));
                    ms.WriteByte((byte)(0x80 | (cp & 0x3F)));
                }
                else
                {
                    ms.WriteByte((byte)(0xF0 | (cp >> 18)));
                    ms.WriteByte((byte)(0x80 | ((cp >> 12) & 0x3F)));
                    ms.WriteByte((byte)(0x80 | ((cp >> 6) & 0x3F)));
                    ms.WriteByte((byte)(0x80 | (cp & 0x3F)));
                }
            }
            return ms.ToArray();
        }

        // ---------------------------------------------------------------- files (Python's OSError messages)

        static T OsCall<T>(string path, Func<T> f)
        {
            try
            {
                return f();
            }
            catch (FileNotFoundException) { throw new OsError($"[Errno 2] No such file or directory: {PyV.ReprStr(path)}"); }
            catch (DirectoryNotFoundException) { throw new OsError($"[Errno 2] No such file or directory: {PyV.ReprStr(path)}"); }
            catch (UnauthorizedAccessException) { throw new OsError($"[Errno 13] Permission denied: {PyV.ReprStr(path)}"); }
            catch (IOException e) { throw new OsError($"{e.Message}: {PyV.ReprStr(path)}"); }
        }

        static void OsCall(string path, Action f) => OsCall(path, () => { f(); return 0; });

        static EbfDocument OpenDoc(string path) => OsCall(path, () => EbfDocument.Open(path));

        static BeamFile OpenBeam(string path) => new BeamFile(OpenDoc(path));

        // ---------------------------------------------------------------- cli.py helpers

        /// <summary>Python's json.loads result (plain floats, not the file's RawFloat).</summary>
        static object? PlainJson(string text) => Unraw(EbfDocument.Loads(text));

        static object? Unraw(object? v)
        {
            switch (v)
            {
                case RawFloat r: return r.Value;
                case PyDict d:
                {
                    var o = new PyDict();
                    foreach (var kv in d) o[kv.Key] = Unraw(kv.Value);
                    return o;
                }
                case List<object?> l: return l.Select(Unraw).ToList();
                default: return v;
            }
        }

        /// <summary>_value: JSON if it parses, else the text.</summary>
        static object? JsonValue(string text)
        {
            try
            {
                return PlainJson(text);
            }
            catch (PyValueError)
            {
                return text;
            }
        }

        static string? Target(Args args)
        {
            if (!string.IsNullOrEmpty(args.Output) && args.InPlace) throw new EbfError("give -o OUT or --in-place, not both");
            var target = !string.IsNullOrEmpty(args.Output) ? args.Output : (args.InPlace ? args.File : null);
            if (string.IsNullOrEmpty(target) && !args.DryRun)
                throw new EbfError("nothing would be written: give -o OUT, --in-place, or --dry-run to preview");
            return target;
        }

        static void WriteResult(BeamFile b, Args args, string? target)
        {
            var problems = b.Check();
            if (!string.IsNullOrEmpty(target) && !args.DryRun)
            {
                if (args.Backup && Path.GetFullPath(target!) == Path.GetFullPath(args.File!))
                    OsCall(args.File!, () => System.IO.File.Copy(args.File!, args.File + ".bak", true));
                var path = OsCall(target!, () => b.Save(target));
                Out(PyDict.Of("written", path, "warnings", problems));
            }
            else
            {
                Out(PyDict.Of("written", null, "note", "dry run: nothing written", "warnings", problems,
                              "changes (a = before, b = after)", OpenDoc(args.File!).Diff(b.Doc)));
            }
        }

        static object? ReadEdits(string src, bool inline, TextReader? stdin)
        {
            string text;
            if (src == "-")
            {
                text = stdin != null ? stdin.ReadToEnd()
                    : new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false)).ReadToEnd();
            }
            else if (inline) text = src;
            else
            {
                var data = OsCall(src, () => System.IO.File.ReadAllBytes(src));
                text = new UTF8Encoding(false, true).GetString(data);
                if (text.Length > 0 && text[0] == (char)0xFEFF) text = text.Substring(1);     // utf-8-sig
            }
            text = EbfDocument.PyStrip(text.TrimStart((char)0xFEFF));
            object? ops;
            try
            {
                ops = PlainJson(text);
            }
            catch (PyValueError e)
            {
                throw new EbfError($"edits are not valid JSON ({e.Message}); in PowerShell pipe them in with '-' "
                                   + "(see python -m ebf_api -h)");
            }
            if (ops is PyDict d) ops = d.Has("ops") ? d["ops"] : new List<object?> { d };
            return ops;
        }

        // ---------------------------------------------------------------- argparse

        sealed class HelpShown : Exception { }

        static string MainUsage => $"usage: {Prog} [-h]\n           {{{string.Join(",", CommandOrder)}}} ...";

        static string SubUsage(string cmd)
        {
            var (pos, writer) = Commands[cmd];
            var parts = new List<string> { $"usage: {Prog} {cmd} [-h]" };
            if (writer) parts.Add("[-o OUTPUT] [--in-place] [--dry-run] [--backup]");
            foreach (var (n, opt) in pos) parts.Add(opt ? $"[{n}]" : n);
            return string.Join(" ", parts);
        }

        static readonly Regex NegNumber = new Regex(@"^-\d+$|^-\d*\.\d+$", RegexOptions.CultureInvariant);

        static Args Parse(string[] argv)
        {
            if (argv.Length == 0)
                throw new UsageError(MainUsage, $"{Prog}: error: the following arguments are required: cmd");
            var first = argv[0];
            if (first == "-h" || first == "--help")
            {
                Write(_stdout, MainUsage + "\n\n" + Doc + "\npositional arguments:\n  {" + string.Join(",", CommandOrder)
                               + "}\n\noptions:\n  -h, --help            show this help message and exit\n");
                throw new HelpShown();
            }
            if (!Commands.ContainsKey(first))
            {
                if (first.StartsWith("-", StringComparison.Ordinal) && first != "-")
                    throw new UsageError(MainUsage, $"{Prog}: error: the following arguments are required: cmd");
                throw new UsageError(MainUsage, $"{Prog}: error: argument cmd: invalid choice: {PyV.ReprStr(first)} "
                                                + $"(choose from {string.Join(", ", CommandOrder)})");   // Python 3.13: choices unquoted
            }
            var args = new Args { Cmd = first };
            var (pos, writer) = Commands[first];
            var usage = SubUsage(first);
            var longOpts = writer ? new[] { "--output", "--in-place", "--dry-run", "--backup", "--help" } : new[] { "--help" };
            var positional = new List<string>();
            var unrecognized = new List<string>();
            bool onlyPositional = false;
            for (int i = 1; i < argv.Length; i++)
            {
                var a = argv[i];
                if (onlyPositional || a == "-" || !a.StartsWith("-", StringComparison.Ordinal) || NegNumber.IsMatch(a))
                {
                    positional.Add(a);
                    continue;
                }
                if (a == "--")
                {
                    onlyPositional = true;
                    continue;
                }
                if (a == "-h")
                {
                    Write(_stdout, usage + "\n\npositional arguments:\n" + string.Concat(pos.Select(p => "  " + p.name + "\n"))
                                   + "\noptions:\n  -h, --help            show this help message and exit\n");
                    throw new HelpShown();
                }
                if (writer && a.StartsWith("-o", StringComparison.Ordinal) && !a.StartsWith("--", StringComparison.Ordinal))
                {
                    if (a.Length > 2) args.Output = a.Substring(2).TrimStart('=');
                    else if (i + 1 < argv.Length && !(argv[i + 1].StartsWith("-", StringComparison.Ordinal) && argv[i + 1] != "-"))
                        args.Output = argv[++i];
                    else throw new UsageError(usage, $"{Prog} {first}: error: argument -o/--output: expected one argument");
                    continue;
                }
                if (a.StartsWith("--", StringComparison.Ordinal))
                {
                    var name = a;
                    string? inlineValue = null;
                    int eq = a.IndexOf('=');
                    if (eq > 0)
                    {
                        name = a.Substring(0, eq);
                        inlineValue = a.Substring(eq + 1);
                    }
                    var matches = longOpts.Where(o => o == name).ToList();
                    if (matches.Count == 0) matches = longOpts.Where(o => o.StartsWith(name, StringComparison.Ordinal)).ToList();
                    if (matches.Count > 1)
                        throw new UsageError(usage, $"{Prog} {first}: error: ambiguous option: {name} could match {string.Join(", ", matches)}");
                    if (matches.Count == 1)
                    {
                        var opt = matches[0];
                        if (opt == "--help")
                        {
                            Write(_stdout, usage + "\n");
                            throw new HelpShown();
                        }
                        if (opt == "--output")
                        {
                            if (inlineValue != null) args.Output = inlineValue;
                            else if (i + 1 < argv.Length && !(argv[i + 1].StartsWith("-", StringComparison.Ordinal) && argv[i + 1] != "-"))
                                args.Output = argv[++i];
                            else throw new UsageError(usage, $"{Prog} {first}: error: argument -o/--output: expected one argument");
                            continue;
                        }
                        if (inlineValue != null)
                            throw new UsageError(usage, $"{Prog} {first}: error: argument {opt}: ignored explicit argument {PyV.ReprStr(inlineValue)}");
                        if (opt == "--in-place") args.InPlace = true;
                        else if (opt == "--dry-run") args.DryRun = true;
                        else if (opt == "--backup") args.Backup = true;
                        continue;
                    }
                }
                unrecognized.Add(a);
            }
            int required = pos.Count(p => !p.optional);
            if (positional.Count < required)
            {
                var missing = pos.Skip(positional.Count).Where(p => !p.optional).Select(p => p.name);
                throw new UsageError(usage, $"{Prog} {first}: error: the following arguments are required: {string.Join(", ", missing)}");
            }
            for (int k = 0; k < pos.Length; k++)
                args.Pos[pos[k].name] = k < positional.Count ? positional[k] : null;
            unrecognized.AddRange(positional.Skip(pos.Length));
            if (unrecognized.Count > 0)
                throw new UsageError(MainUsage, $"{Prog}: error: unrecognized arguments: {string.Join(" ", unrecognized)}");
            return args;
        }
    }
}
