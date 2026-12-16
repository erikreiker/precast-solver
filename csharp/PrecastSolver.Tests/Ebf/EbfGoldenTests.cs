// Replays csharp/golden/ebf/ebf_golden.json (written by make_ebf_golden.py from the Python ebf_api): every
// scenario's apply() results / error texts and file hashes step by step, then summary(), check() and strands();
// schema(); net_double(); parse_path / format_path; flatten / get / validate / diff of a few files. Also the
// byte-identical round trip of every verification/cases and verification/templates file.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using PrecastSolver.Ebf;
using Xunit;

namespace PrecastSolver.Tests.Ebf
{
    public class EbfGoldenTests
    {
        static readonly Lazy<PyDict> Golden = new Lazy<PyDict>(() =>
            PyJson.LoadsDict(File.ReadAllText(Path.Combine(EbfTestPaths.Root, "csharp", "golden", "ebf", "ebf_golden.json"))));

        static string Sha(byte[] data)
        {
            using var h = SHA256.Create();
            return string.Concat(h.ComputeHash(data).Select(b => b.ToString("x2")));
        }

        /// <summary>json.dumps(obj, default=str)</summary>
        static string Dumps(object? o) => PyJson.Dumps(PyV.Norm(o), clean: false);

        public static IEnumerable<object[]> ScenarioNames() =>
            ((PyDict)PyJson.LoadsDict(File.ReadAllText(Path.Combine(EbfTestPaths.Root, "csharp", "golden", "ebf", "ebf_golden.json")))["scenarios"]!)
                .Keys.Select(k => new object[] { k });

        [Theory]
        [MemberData(nameof(ScenarioNames))]
        public void Scenario(string name)
        {
            var sc = (PyDict)((PyDict)Golden.Value["scenarios"]!)[name]!;
            var b = BeamFile.Open(EbfTestPaths.Case((string)sc["case"]!));
            int n = 0;
            foreach (PyDict step in (List<object?>)sc["steps"]!)
            {
                var where = $"{name} step {n++}: {Dumps(step["ops"])}";
                string? error = null;
                List<object?>? result = null;
                try
                {
                    result = b.Apply(step["ops"]);
                }
                catch (EbfError e)
                {
                    error = e.Message;
                }
                if (step.Has("error"))
                    Assert.True((string)step["error"]! == error, $"{where}\n expected error {step["error"]}\n got {(error ?? "result " + Dumps(result))}");
                else
                {
                    Assert.True(error == null, $"{where}\n unexpected error {error}");
                    Assert.Equal(Dumps(step["result"]), Dumps(result));
                }
                Assert.True((string)step["sha"]! == Sha(b.ToBytes()), $"{where}\n file bytes differ");
            }
            Assert.Equal((string)sc["summary"]!, Dumps(b.Summary()));
            Assert.Equal((string)sc["check"]!, Dumps(b.Check()));
            Assert.Equal((string)sc["strands"]!, Dumps(b.Strands()));
        }

        [Fact]
        public void Schema() => Assert.Equal((string)Golden.Value["schema"]!, Dumps(Beam.Schema()));

        [Fact]
        public void EveryOpIsCovered()
        {
            Assert.Equal(53, Beam.Ops.Count);
            var used = new HashSet<string>();
            foreach (var kv in (PyDict)Golden.Value["scenarios"]!)
                foreach (PyDict step in (List<object?>)((PyDict)kv.Value!)["steps"]!)
                    foreach (var o in (List<object?>)step["ops"]!)
                        if (o is PyDict d && d.Get("op") is string s) used.Add(s);
            Assert.Empty(Beam.Ops.Select(o => o.Name).Where(x => !used.Contains(x)));
        }

        [Fact]
        public void NetDouble()
        {
            int n = 0;
            foreach (List<object?> pair in (List<object?>)Golden.Value["net_double"]!)
            {
                Assert.True(Py.TryParseFloat((string)pair[0]!, out var x));   // correctly rounded on .NET Framework too
                Assert.True((string)pair[1]! == EbfNum.NetDouble(x), $"{pair[0]}: expected {pair[1]}, got {EbfNum.NetDouble(x)}");
                n++;
            }
            Assert.True(n > 2000);
        }

        static string PyReprParts(List<object> parts) =>
            "[" + string.Join(", ", parts.Select(p => p is ValueTuple<string, string> t
                ? "(" + PyV.ReprStr(t.Item1) + ", " + PyV.ReprStr(t.Item2) + ")"
                : PyV.Repr(p is int i ? (object)(long)i : p))) + "]";

        [Fact]
        public void Paths()
        {
            foreach (List<object?> row in (List<object?>)Golden.Value["paths"]!)
            {
                var parts = EbfDocument.ParsePath((string)row[0]!);
                Assert.Equal((string)row[1]!, PyReprParts(parts));
                Assert.Equal((string)row[2]!, EbfDocument.FormatPath(parts));
            }
        }

        [Fact]
        public void Documents()
        {
            foreach (var kv in (PyDict)Golden.Value["documents"]!)
            {
                var g = (PyDict)kv.Value!;
                var d = EbfDocument.Open(EbfTestPaths.Case(kv.Key));
                Assert.Equal((string)g["flatten"]!, Sha(Encoding.UTF8.GetBytes(Dumps(d.Flatten()))));
                Assert.Equal((string)g["get_root"]!, Sha(Encoding.UTF8.GetBytes(Dumps(d.Get("")))));
                Assert.Equal((string)g["get_strands"]!, Dumps(d.Get("Reinforcement.StrandGroups")));
                Assert.Equal(Dumps(g["validate"]), Dumps(d.Validate()));
            }
            var a = EbfDocument.Open(EbfTestPaths.Case("DT 50ft 750"));
            var b = EbfDocument.Open(EbfTestPaths.Case("DT 60ft"));
            Assert.Equal((string)Golden.Value["diff_750_60"]!, Dumps(a.Diff(b)));
        }

        public static IEnumerable<object[]> AllFiles()
        {
            foreach (var dir in new[] { Path.Combine("verification", "cases"), Path.Combine("verification", "templates"), "samples" })
            {
                var full = Path.Combine(EbfTestPaths.Root, dir);
                if (!Directory.Exists(full)) continue;
                foreach (var f in Directory.GetFiles(full, "*.ebf").OrderBy(x => x, StringComparer.Ordinal))
                    yield return new object[] { Path.Combine(dir, Path.GetFileName(f)) };
            }
        }

        [Theory]
        [MemberData(nameof(AllFiles))]
        public void RoundTripIsByteIdentical(string file)
        {
            var raw = File.ReadAllBytes(Path.Combine(EbfTestPaths.Root, file));
            var d = EbfDocument.FromBytes(raw);
            Assert.True(raw.SequenceEqual(d.ToBytes()), file);
            Assert.False(d.Modified);
            // and through the high-level wrapper and a JSON text round trip
            Assert.True(raw.SequenceEqual(BeamFile.FromBytes(raw).ToBytes()), file);
            Assert.True(raw.SequenceEqual(EbfDocument.FromJsonText(d.ToJsonText()).ToBytes()), file);
        }

        [Fact]
        public void TemplatesRebuildIdentically()
        {
            var tmp = Path.Combine(Path.GetTempPath(), "ebf_templates_" + Guid.NewGuid().ToString("N"));
            try
            {
                var names = MakeTemplates.Build(EbfTestPaths.Root, tmp);
                Assert.Equal(10, names.Count);
                foreach (var name in names)
                {
                    var want = File.ReadAllBytes(Path.Combine(EbfTestPaths.Root, "ebf_api", "templates", name + ".json"));
                    Assert.True(want.SequenceEqual(File.ReadAllBytes(Path.Combine(tmp, name + ".json"))), name);
                }
            }
            finally
            {
                if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
            }
        }
    }
}
