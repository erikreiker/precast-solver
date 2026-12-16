using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using PrecastSolver;
using Xunit;

namespace PrecastSolver.Tests.Foundation
{
    /// <summary>The foundation modules (shapes, section, model, statics, cracked, validate, json_input, ebf_import, codec)
    /// against csharp/golden/foundation/foundation_golden.json, made by make_foundation_golden.py from the Python.
    /// Filter: dotnet test --filter "FullyQualifiedName~Foundation"</summary>
    public class FoundationTests
    {
        static string GoldenDir
        {
            get
            {
                DirectoryInfo? d = null;
                foreach (var start in new[] { Path.GetDirectoryName(ThisFile()) ?? "", AppContext.BaseDirectory })
                {
                    d = new DirectoryInfo(start);
                    while (d != null && !File.Exists(Path.Combine(d.FullName, "golden", "foundation", "foundation_golden.json"))) d = d.Parent;
                    if (d != null) break;
                }
                if (d == null) throw new DirectoryNotFoundException("csharp/golden/foundation/foundation_golden.json not found: run make_foundation_golden.py");
                return Path.Combine(d.FullName, "golden", "foundation");
            }
        }
        static string ThisFile([System.Runtime.CompilerServices.CallerFilePath] string path = "") => path;
        static string RepoRoot => Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(GoldenDir)!)!)!;

        static PyDict? _golden;
        static readonly object Lock = new object();
        static PyDict Golden
        {
            get
            {
                lock (Lock)
                {
                    return _golden ??= PyJson.LoadsDict(File.ReadAllText(Path.Combine(GoldenDir, "foundation_golden.json")));
                }
            }
        }

        public static IEnumerable<object[]> Cases() =>
            PyJson.LoadsDict(File.ReadAllText(Path.Combine(GoldenDir, "foundation_golden.json")))
                  .List("cases").Cast<PyDict>().Select(c => new object[] { c.S("name") });

        public static IEnumerable<object[]> Inputs() =>
            PyJson.LoadsDict(File.ReadAllText(Path.Combine(GoldenDir, "foundation_golden.json")))
                  .List("inputs").Cast<PyDict>().Select(c => new object[] { c.S("name") });

        /// <summary>Python-like tree (inf/nan -> null, tuples -> lists), as the golden file was cleaned.</summary>
        static object? Clean(object? o) => PyJson.Loads(PyJson.Dumps(o));

        static object? Call(Func<object?> f)
        {
            try { return Clean(f()); }
            catch (PyException e) { return PyDict.Of("error", e.PyMessage); }
            catch (Exception e) { return PyDict.Of("error", "C#-" + e.GetType().Name + ": " + e.Message + " @ " + e.StackTrace); }
        }

        static void Check(GoldenCompare cmp)
        {
            Assert.True(cmp.Ok, string.Join("\n", cmp.Diffs));
        }

        // ------------------------------------------------------------------ probes (mirror make_foundation_golden.py)

        static PyDict PropsDict(Props p)
        {
            var o = PyDict.Of("A", p.A, "yb", p.Yb, "I", p.I, "H", p.H, "Sb", p.Sb, "St", p.St, "yt", p.Yt);
            var u = p.U;
            if (u != null)
                o["u"] = PyDict.Of("A", u.A, "xc", u.Xc, "yc", u.Yc, "Izz", u.Izz, "Iyy", u.Iyy, "Izy", u.Izy, "D", u.D,
                                   "sigma", u.Sigma(1000.0, u.Xc + 1.0, u.Yc - 2.0, 5e5, kp: 0.9),
                                   "curv", u.Curvature(1000.0, u.Xc + 1.0, u.Yc - 2.0, 5e5, 4e6));
            return o;
        }

        static List<object?> Pts(IEnumerable<(double, double)> pts) => pts.Select(p => (object?)new List<object?> { p.Item1, p.Item2 }).ToList();

        static PyDict GeomProbe(DoubleTee dt)
        {
            var sh = dt.Shape;
            var g = sh.Geometry();
            double H = g.Ymax - g.Ymin;
            var band = g.Band(g.Ymin + H * 0.2, g.Ymin + H * 0.7);
            var hp = Shapes.Halfplane(g.Solids[0], 0.3, 0.95, 0.5 * (g.Ymin + g.Ymax));
            var o = PyDict.Of("describe", sh.Describe(), "height", sh.Height, "kind", sh.Kind,
                              "xmin", g.Xmin, "xmax", g.Xmax, "ymin", g.Ymin, "ymax", g.Ymax, "H", g.H,
                              "area", g.Area(), "perimeter", g.Perimeter(),
                              "n_solid_pts", g.Solids.Select(p => (object?)(long)p.Count).ToList(), "n_voids", (long)g.Voids.Count,
                              "n_shear", (long)g.Shear.Count,
                              "band", new List<object?> { band.A, band.Q },
                              "shear_area_above", g.ShearAreaAbove(H * 0.6),
                              "halfplane", new List<object?> { hp.A, hp.Cx, hp.Cy },
                              "props", PropsDict(g.Section().Props()),
                              "props_unsym", PropsDict(g.Section().PropsUnsymmetric()),
                              "topping_polys", g.ToppingPolys(dt.Topping).Select(poly => (object?)Pts(poly)).ToList());
            var s = g.Section();
            double Ec = dt.Concrete.EcValue();
            foreach (var st in dt.Strands) s.AddPoint(st.YAt(dt.Length / 2), st.Area, dt.StrandSteel.Eps / Ec - 1.0, st.X);
            foreach (var b in dt.Bars) s.AddPoint(b.Y, b.Area, 29e6 / Ec - 1.0, b.X);
            foreach (var p in g.ToppingPolys(dt.Topping)) s.AddPolygon(p, 0.8);
            o["props_transformed"] = PropsDict(s.Props());
            o["props_transformed_unsym"] = PropsDict(s.PropsUnsymmetric());
            if (sh is DoubleTeeShape ds && (sh.Kind == "double tee" || sh.Kind == "single tee" || sh.Kind == "multi-stem tee"))
            {
                o["stem_centres"] = ds.StemCentres();
                o["web_area_above"] = Section.WebAreaAbove(ds, H * 0.5);
                o["stem_width_at"] = new[] { 0.0, H * 0.3, H }.Select(y => (object?)Section.StemWidthAt(ds, y)).ToList();
                o["outline"] = Pts(Section.DoubleTeeOutline(ds));
            }
            var sy = new List<object?>();
            foreach (var st in dt.Strands.Take(6))
                foreach (var x in new[] { 0.0, dt.Length * 0.25, dt.Length * 0.5 })
                    sy.Add(new List<object?> { st.YAt(x), st.SlopeAt(x), st.SlopeAt(x, -1) });
            o["strand_y_at"] = sy;
            return o;
        }

        static PyDict StaticsProbe(DoubleTee dt)
        {
            double L = dt.Length;
            var ld = new Loading();
            ld.AddUniform(0.0, L, 10.0);
            ld.AddUniform(L * 0.2, L * 0.6, 5.0, 15.0);
            ld.AddPoint(L / 3, 1000.0);
            ld.AddMoment(L / 2, 5000.0);
            var ld2 = ld.Scaled(1.4) + ld.Clip(L * 0.25, L * 0.75) + ld.Clip(L * 0.25, L * 0.75, inside: false);
            var b = new SimpleBeam(L, dt.BearingStart, L - dt.BearingEnd);
            var xs = new[] { 0.0, dt.BearingStart, L * 0.25, L / 3, L / 2, L * 0.8, L };
            double EI = 4e6 * 1e5;
            Func<double, double> curv = x => b.VM(ld2, x).M / EI;
            var tot = ld2.Total(L);
            var re = b.Reactions(ld2);
            return PyDict.Of("total", new List<object?> { tot.F, tot.Mx }, "reactions", new List<object?> { re.Ra, re.Rb },
                             "vm", xs.Select(x =>
                             {
                                 var a = b.VM(ld2, x); var c = b.VM(ld2, x, -1);
                                 return (object?)new List<object?> { a.V, a.M, c.V, c.M };
                             }).ToList(),
                             "defl_mid", b.Deflection(curv, L / 2), "defl_pts", b.Deflection(curv, new List<double> { 0.0, L / 2, L }));
        }

        static PyDict FibreProbe(DoubleTee dt)
        {
            var g = dt.Shape.Geometry();
            var top = g.ToppingPolys(dt.Topping);
            double Ec = dt.Concrete.EcValue();
            var fs = new FibreSection(g, top, 0.8, dt.Strands, Ec, dt.StrandSteel.Eps);
            double H = g.Ymax;
            Func<double, double> sig = y => -800.0 + 30.0 * y;
            var o = PyDict.Of("n_fibres", (long)fs.Fibres.Count, "Htot", fs.Htot);
            foreach (var (Mc, cracked) in new[] { (2e5, false), (3e6, true) })
            {
                var r = fs.Response(sig, Enumerable.Repeat(150000.0, dt.Strands.Count), Mc, cracked, H,
                                    strandYs: dt.Strands.Select(s => s.YAt(dt.Length / 2)).ToList(),
                                    bars: dt.Bars.Select(b => (b.Y, b.Area, 29e6, 0.0)).ToList());
                o["M" + ((long)Mc).ToString(System.Globalization.CultureInfo.InvariantCulture)] = PyDict.Of(
                    "kappa", r.Kappa, "eps0", r.Eps0, "fs", r.Fs, "bars", fs.LastBarStresses,
                    "props", new List<object?> { fs.LastProps.A, fs.LastProps.Cy, fs.LastProps.I });
            }
            return o;
        }

        // ------------------------------------------------------------------ tests

        [Theory]
        [MemberData(nameof(Cases))]
        public void Case(string name)
        {
            var rec = Golden.List("cases").Cast<PyDict>().First(c => c.S("name") == name);
            string path = Path.Combine(RepoRoot, rec.S("path").Replace('/', Path.DirectorySeparatorChar));
            var cmp = new GoldenCompare();
            DoubleTee? dt = null;
            var model = Call(() =>
            {
                dt = rec.S("kind") == "json" ? JsonInput.LoadJson(path) : EbfImport.LoadEbf(path);
                return JsonInput.ToDict(dt);
            });
            cmp.Compare(rec["model"], model, "$.model");
            if (model is PyDict md && md.Has("error") && !((PyDict)rec["model"]!).Has("error")) cmp.Diffs.Insert(0, "C# error: " + md["error"]);
            if (dt != null)
            {
                cmp.Compare(rec["warnings"], Clean(dt.Warnings), "$.warnings");
                var d = dt;
                cmp.Compare(rec["geom"], Call(() => GeomProbe(d)), "$.geom");
                cmp.Compare(rec["statics"], Call(() => StaticsProbe(d)), "$.statics");
                cmp.Compare(rec["fibre"], Call(() => FibreProbe(d)), "$.fibre");
                cmp.Compare(rec["validate"], Call(() => Validation.Validate(d)), "$.validate");
                var rt = Call(() =>
                {
                    var m1 = Clean(JsonInput.ToDict(d));
                    var m2 = Clean(JsonInput.ToDict(JsonInput.FromDict((PyDict)Clean(m1)!)));
                    var c2 = new GoldenCompare { Rel = 0, Abs = 0 };
                    c2.Compare(m1, m2);
                    return c2.Ok;
                });
                cmp.Compare(rec["roundtrip"], rt, "$.roundtrip");
            }
            Check(cmp);
        }

        [Theory]
        [MemberData(nameof(Inputs))]
        public void Input(string name)
        {
            var rec = Golden.List("inputs").Cast<PyDict>().First(c => c.S("name") == name);
            var cmp = new GoldenCompare();
            DoubleTee? dt = null;
            var model = Call(() =>
            {
                dt = JsonInput.FromDict(((PyDict)rec["input"]!).DeepCopy());
                return JsonInput.ToDict(dt);
            });
            cmp.Compare(rec["model"], model, "$.model");
            if (dt != null && rec.Has("validate"))
            {
                var d = dt;
                cmp.Compare(rec["validate"], Call(() => Validation.Validate(d)), "$.validate");
            }
            Check(cmp);
        }

        static string Sha(string s)
        {
            using var h = SHA256.Create();
            return string.Concat(h.ComputeHash(EbfCodec.EncodeUtf8SurrogatePass(s)).Select(b => b.ToString("x2")));
        }

        [Fact]
        public void Codec()
        {
            var c = Golden.Dict("codec");
            string text = EbfCodec.ReadJsonText(Path.Combine(RepoRoot, c.S("path").Replace('/', Path.DirectorySeparatorChar)));
            Assert.Equal(c.S("text_sha"), Sha(text));
            Assert.Equal(c.S("pretty_sha"), Sha(EbfCodec.Reformat(text, 2)));
            Assert.Equal(c.S("encoded_sha"), Sha(EbfCodec.Shift(EbfCodec.Reformat(text), EbfCodec.JsonShift)));
            Assert.Equal(c.S("small"), EbfCodec.Reformat("{\"a\": [1, {}, [], {\"b\": \"x, y: {z}\"}], \"c\": 6E-06}", 2));
            Assert.Equal(c.S("small_min"), EbfCodec.Reformat("{ \"a\" : [ 1 , { } ] }"));
            Assert.Equal(c.S("shift"), EbfCodec.Shift("{\"A\":1}", 14));
            // encode -> decode round trip
            var enc = EbfCodec.EncodeText(text);
            Assert.Equal(EbfCodec.Reformat(text), EbfCodec.ReadJsonTextBytes(EbfCodec.EncodeUtf8SurrogatePass(enc), "x"));
        }

        [Fact]
        public void CloneIsDeep()
        {
            var dt = JsonInput.LoadJson(Path.Combine(RepoRoot, "samples", "Double tee 12DT32 50ft.json"));
            var c = dt.Clone();
            c.Strands[0].Y += 1; c.Criteria.StrengthCombos[0].Factors["D"] = 9.0; c.LineLoads[0].WStart["L"] = 0.0;
            ((DoubleTeeShape)c.Shape).FlangeWidth = 1; c.Topping.Concrete.Fc = 1;
            var cmp = new GoldenCompare();
            cmp.Compare(Clean(JsonInput.ToDict(JsonInput.LoadJson(Path.Combine(RepoRoot, "samples", "Double tee 12DT32 50ft.json")))),
                        Clean(JsonInput.ToDict(dt)));
            Check(cmp);
        }
    }
}
