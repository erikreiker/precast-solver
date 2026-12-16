using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PrecastSolver;
using PrecastSolver.Api;
using Xunit;

namespace PrecastSolver.Tests
{
    /// <summary>Replays csharp/golden/out/*.json (the Python GUI API's answers over 104 designs, from make_golden.py)
    /// through PrecastSolver.Api.ApiService and requires the same answers.
    /// Filter one design: dotnet test --filter "DisplayName~case_dt01"</summary>
    public class GoldenTests
    {
        static string ThisFile([System.Runtime.CompilerServices.CallerFilePath] string p = "") => p;

        public static string Root
        {
            get
            {
                // the source tree first (builds may put the binaries anywhere, e.g. --artifacts-path)
                var src = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(ThisFile())!, "..", "golden"));
                if (Directory.Exists(Path.Combine(src, "out"))) return src;
                var d = new DirectoryInfo(AppContext.BaseDirectory);
                while (d != null && !Directory.Exists(Path.Combine(d.FullName, "golden", "out"))) d = d.Parent;
                if (d == null) throw new DirectoryNotFoundException("csharp/golden/out not found: run python csharp\\golden\\make_golden.py");
                return Path.Combine(d.FullName, "golden");
            }
        }
        public static string RepoRoot => Path.GetDirectoryName(Path.GetDirectoryName(Root)!)!;

        public static IEnumerable<object[]> Designs() =>
            Directory.GetFiles(Path.Combine(Root, "out"), "*.json")
                     .Select(Path.GetFileNameWithoutExtension)
                     .Where(n => !n!.StartsWith("_"))
                     .OrderBy(n => n, StringComparer.Ordinal)
                     .Select(n => new object[] { n! });

        /// <summary>The input file a golden record was made from.</summary>
        static string InputPath(string name, string input)
        {
            if (name.StartsWith("case_")) return Path.Combine(RepoRoot, "verification", "cases", input);
            if (name.StartsWith("tmpl_")) return Path.Combine(RepoRoot, "verification", "templates", input);
            if (name.StartsWith("sample_")) return Path.Combine(RepoRoot, "samples", input);
            return "";   // product_<key>: the product template, built from GET /api/products data
        }

        static object? Call(Func<object?> f)
        {
            try { return f(); }
            catch (PyException e) { return PyDict.Of("error", e.PyMessage); }
            catch (Exception e) { return PyDict.Of("error", "C#-" + e.GetType().Name + ": " + e.Message, "trace", e.StackTrace); }
        }

        public static GoldenCompare Run(string name, params string[] parts)
        {
            var rec = PyJson.LoadsDict(File.ReadAllText(Path.Combine(Root, "out", name + ".json")));
            var input = rec.S("input");
            byte[] raw;
            if (name.StartsWith("product_"))
            {
                var prods = PyJson.LoadsDict(File.ReadAllText(Path.Combine(Root, "out", "_products.json")));
                raw = System.Text.Encoding.UTF8.GetBytes(PyJson.Dumps(prods.Dict("template")[name.Substring("product_".Length)]));
            }
            else raw = File.ReadAllBytes(InputPath(name, input));

            var cmp = new GoldenCompare();
            var want = parts.Length == 0 ? new[] { "open", "validate", "preview", "analyze", "loadtable" } : parts;
            var open = Call(() => ApiService.OpenFile(raw, input));
            if (want.Contains("open")) cmp.Compare(rec["open"], open, "open");
            // later endpoints run on the PYTHON's opened model, so one difference does not cascade
            var model = (rec["open"] as PyDict)?.DictOrNull("model");
            if (model == null) return cmp;
            if (want.Contains("validate") && rec.Has("validate")) cmp.Compare(rec["validate"], Call(() => ApiService.ValidateModel(model.DeepCopy())), "validate");
            if (want.Contains("preview") && rec.Has("preview")) cmp.Compare(rec["preview"], Call(() => ApiService.Preview(model.DeepCopy())), "preview");
            if (want.Contains("analyze") && rec.Has("analyze")) cmp.Compare(rec["analyze"], Call(() => ApiService.Analyze(model.DeepCopy())), "analyze");
            if (want.Contains("loadtable") && rec.Has("loadtable"))
                cmp.Compare(rec["loadtable"], Call(() => ApiService.LoadTable(PyDict.Of("model", model.DeepCopy(), "spans",
                    new List<object?> { 30L, 40L, 50L }, "sdl_plf", null))), "loadtable");
            return cmp;
        }

        [Theory]
        [MemberData(nameof(Designs))]
        public void MatchesPython(string name)
        {
            var cmp = Run(name);
            Assert.True(cmp.Ok, $"{name}: {cmp.Diffs.Count}{(cmp.Diffs.Count >= cmp.MaxDiffs ? "+" : "")} differences\n" + string.Join("\n", cmp.Diffs));
        }

        [Fact]
        public void ProductsListSchemaTemplate()
        {
            var want = PyJson.LoadsDict(File.ReadAllText(Path.Combine(Root, "out", "_products.json")));
            var cmp = new GoldenCompare();
            cmp.Compare(want["list"], ApiService.ListProducts(), "list");
            foreach (var key in want.Dict("schema").Keys)
            {
                cmp.Compare(want.Dict("schema")[key], ApiService.ProductSchema(key), "schema." + key);
                cmp.Compare(want.Dict("template")[key], ApiService.ProductTemplate(key), "template." + key);
            }
            Assert.True(cmp.Ok, string.Join("\n", cmp.Diffs));
        }
    }
}
