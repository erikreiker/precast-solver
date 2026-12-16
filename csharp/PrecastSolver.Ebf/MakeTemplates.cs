// Port of ebf_api/make_templates.py: rebuild ebf_api/templates/*.json from real Eriksson-written files in
// verification/cases. The C# build embeds those JSON files (EbfTemplates/*.json); Indent is also what
// `ebf decode` uses to pretty-print a file.
//
// Each template is one list item as Eriksson saved it (numbers spelled as in the file). References from inside
// the item to objects outside it are stored as {"$ref": "@<path>"} and re-pointed at the same path of the target
// file when the template is used.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace PrecastSolver.Ebf
{
    public static class MakeTemplates
    {
        /// <summary>template name: (source case, item path, lists it serves)</summary>
        public static readonly IReadOnlyList<(string name, string source, string path, string[] lists)> Sources = new[]
        {
            ("DoubleTStrand", "DT 50ft 750", "Reinforcement.StrandGroups[0]", new[] { "Reinforcement.StrandGroups" }),
            ("StrandGroup", "T-Inverted T", "Reinforcement.StrandGroups[0]", new[] { "Reinforcement.StrandGroups" }),
            ("Debonding", "DT 50ft 750", "Reinforcement.Debonding[0]", new[] { "Reinforcement.Debonding" }),
            ("StrandDraping", "DT 50ft harped 2pt", "Reinforcement.Draping[0]", new[] { "Reinforcement.Draping" }),
            ("Rebar", "DT 50ft rebar", "Reinforcement.Rebar[0]", new[] { "Reinforcement.Rebar" }),
            ("Mesh", "DT 50ft mesh", "Reinforcement.Mesh[0]", new[] { "Reinforcement.Mesh" }),
            ("TransverseReinforcementEntity", "DT 60ft stirrups", "Reinforcement.TransverseReinforcement.TransverseEntity[0]",
             new[] { "Reinforcement.TransverseReinforcement.TransverseEntity" }),
            ("DistributedLoad", "DT 50ft 750", "StructuralModel.DistributedLoads[0]", new[] { "StructuralModel.DistributedLoads" }),
            ("ConcentratedLoad", "DT 50ft point loads", "StructuralModel.ConcentratedLoads[0]",
             new[] { "StructuralModel.ConcentratedLoads", "StructuralModel.PointMoments" }),
            ("LoadCombination", "DT 50ft 750", "DesignCriteria.ServiceCombinations[0]",
             new[] { "DesignCriteria.ServiceCombinations", "DesignCriteria.StrengthCombinations" }),
        };

        /// <summary>Re-indent compact JSON without re-serializing numbers.</summary>
        public static string Indent(string text, int step = 2)
        {
            var out_ = new List<string>();
            int depth = 0;
            bool inStr = false, esc = false;
            string Nl() => "\n" + new string(' ', step * depth);
            foreach (var c in text)
            {
                var ch = c.ToString();
                if (inStr)
                {
                    out_.Add(ch);
                    if (esc) esc = false;
                    else if (c == '\\') esc = true;
                    else if (c == '"') inStr = false;
                }
                else if (c == '"')
                {
                    inStr = true;
                    out_.Add(ch);
                }
                else if (c == '{' || c == '[')
                {
                    depth += 1;
                    out_.Add(ch + Nl());
                }
                else if (c == '}' || c == ']')
                {
                    depth -= 1;
                    if (out_.Count > 0 && (PyStrip(out_[out_.Count - 1]) == "{" || PyStrip(out_[out_.Count - 1]) == "["))
                        out_[out_.Count - 1] = PyStrip(out_[out_.Count - 1]);
                    else
                        out_.Add(Nl());
                    out_.Add(ch);
                }
                else if (c == ',') out_.Add("," + Nl());
                else if (c == ':') out_.Add(": ");
                else out_.Add(ch);
            }
            return string.Concat(out_);
        }

        static string PyStrip(string s) => EbfDocument.PyStrip(s);

        /// <summary>The item at path, with references to objects outside it turned into {"$ref": "@path"}.</summary>
        public static object? Extract(EbfDocument doc, string path)
        {
            var item = doc.Node(path);
            var inner = new HashSet<PyKey>();

            void Collect(object? n)
            {
                if (n is PyDict d)
                {
                    if (d.Has("$id")) inner.Add(new PyKey(d["$id"]));
                    foreach (var kv in d) Collect(kv.Value);
                }
                else if (n is List<object?> l)
                {
                    foreach (var v in l) Collect(v);
                }
            }
            Collect(item);

            object? Fix(object? n)
            {
                if (n is PyDict d)
                {
                    if (d.Has("$ref") && !inner.Contains(new PyKey(d["$ref"])))
                        return PyDict.Of("$ref", "@" + doc.PathOf(doc.Deref(d)));
                    var o = new PyDict();
                    foreach (var kv in d) o[kv.Key] = Fix(kv.Value);
                    return o;
                }
                if (n is List<object?> l) return l.Select(Fix).ToList();
                return n;
            }
            return Fix(item);
        }

        /// <summary>main(): write every template from verification/cases under repoRoot into outDir (default
        /// repoRoot/ebf_api/templates). Returns the names written.</summary>
        public static List<string> Build(string repoRoot, string? outDir = null, TextWriter? log = null)
        {
            var cases = Path.Combine(repoRoot, "verification", "cases");
            outDir ??= Path.Combine(repoRoot, "ebf_api", "templates");
            Directory.CreateDirectory(outDir);
            var written = new List<string>();
            foreach (var (name, source, path, lists) in Sources)
            {
                var doc = EbfDocument.Open(Path.Combine(cases, source + ".ebf"));
                var obj = (PyDict)Extract(doc, path)!;
                if (EbfDocument.ShortType(obj["$type"] as string) != name)
                    throw new InvalidOperationException($"({PyV.ReprStr(name)}, {PyV.Repr(obj["$type"])})");
                var head = PyDict.Of("type", obj["$type"],
                    "lists", lists.Select(p => (object?)EbfDocument.FormatPath(EbfDocument.ParsePath(p))).ToList(),
                    "source", $"verification/cases/{source}.ebf : {path}");
                head["object"] = obj;
                var text = EbfDocument.Dumps(head);
                File.WriteAllText(Path.Combine(outDir, name + ".json"), Indent(text) + "\n", new UTF8Encoding(false));
                EbfDocument.Loads(text);
                log?.WriteLine("wrote " + name);
                written.Add(name);
            }
            return written;
        }
    }
}
