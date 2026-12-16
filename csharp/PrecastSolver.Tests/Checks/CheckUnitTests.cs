// Tests of PrecastSolver.Checks (dt_solver/checks) that need no solver: module-level functions replayed against
// csharp/golden/checks/checks_unit.json (python csharp\golden\checks\make_checks_golden.py), plus the solver-free
// parts of verification/test_dap.py.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PrecastSolver;
using PrecastSolver.Checks;
using Xunit;

namespace PrecastSolver.Tests.Checks
{
    public static class ChecksGolden
    {
        public static string Dir
        {
            get
            {
                // the source tree (as GoldenTests.Root), else the test binaries under csharp\ or PRECAST_CSHARP_DIR
                var src = Path.Combine(GoldenTests.Root, "checks");
                if (File.Exists(Path.Combine(src, "checks_unit.json"))) return src;
                var d = new DirectoryInfo(Environment.GetEnvironmentVariable("PRECAST_CSHARP_DIR") ?? AppContext.BaseDirectory);
                while (d != null && !File.Exists(Path.Combine(d.FullName, "golden", "checks", "checks_unit.json"))) d = d.Parent;
                if (d == null) throw new DirectoryNotFoundException("csharp/golden/checks not found: run python csharp\\golden\\checks\\make_checks_golden.py");
                return Path.Combine(d.FullName, "golden", "checks");
            }
        }
        public static string RepoRoot => Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(Dir)!)!)!;

        static PyDict? _unit;
        public static PyDict Unit => _unit ??= PyJson.LoadsDict(File.ReadAllText(Path.Combine(Dir, "checks_unit.json")));

        /// <summary>The value as Python's json.dumps(clean(x)) would give it back (inf -> null, tuples -> lists).</summary>
        public static object? Norm(object? x) => PyJson.Loads(PyJson.Dumps(x));

        public static List<PyDict> Rows(IEnumerable<CheckRow> rows) => rows.Select(r => r.AsDict()).ToList();

        /// <summary>fn() or {"error": "Type: message"} as make_checks_golden.call records it.</summary>
        public static object? Call(Func<object?> fn)
        {
            try { return Norm(fn()); }
            catch (PyException e) { return PyDict.Of("error", e.PyMessage); }
        }

        public static void Same(object? want, object? got, string what)
        {
            var c = new GoldenCompare();
            c.Compare(want, Norm(got));
            Assert.True(c.Ok, what + ":\n" + string.Join("\n", c.Diffs));
        }
    }

    public class CheckUnitTests
    {
        static PyDict U(string mod) => ChecksGolden.Unit.Dict(mod);
        static IEnumerable<PyDict> Recs(string mod, string key) => U(mod).List(key).Cast<PyDict>();
        static List<double> L(object? o) => ((List<object?>)o!).Select(Py.ToDouble).ToList();

        [Fact]
        public void Registry()
        {
            Assert.Equal(new[] { "dap", "bearing", "shortening" }, CheckModules.Modules().Select(m => m.Name).ToArray());
            Assert.Same(DapCheck.Instance, CheckModules.Module("dap"));
            Assert.Equal("Dapped ends (PCI dapped-end design)", CheckModules.Get("dap").Title);
            Assert.Null(CheckModules.Get("bearing").AppliesTo);
            Assert.Throws<PyKeyError>(() => CheckModules.Module("vibration"));
            Assert.False(CheckModules.Has("vibration"));
        }

        [Fact]
        public void Fields()
        {
            ChecksGolden.Same(U("dap")["fields"], DapCheck.Fields, "dap FIELDS");
            ChecksGolden.Same(U("dap")["defaults"], DapCheck.Defaults, "dap DEFAULTS");
            ChecksGolden.Same(U("bearing")["fields"], BearingCheck.Fields, "bearing FIELDS");
            ChecksGolden.Same(U("shortening")["fields"], ShorteningCheck.Fields, "shortening FIELDS");
        }

        [Fact]
        public void FromDictToDict()
        {
            foreach (var mod in new[] { "dap", "bearing", "shortening" })
            {
                var m = CheckModules.Module(mod);
                foreach (var r in Recs(mod, "from_dict"))
                {
                    var got = ChecksGolden.Call(() => m.ToDict(m.FromDict(r["in"])));
                    ChecksGolden.Same(r["to_dict"], got, $"{mod} from_dict({PyJson.Dumps(r["in"])})");
                    // round trip: from_dict(to_dict(o)) gives the same options
                    if (!(got is PyDict gd) || gd.Has("error")) continue;
                    ChecksGolden.Same(got, m.ToDict(m.FromDict(gd)), $"{mod} round trip");
                }
            }
        }

        [Fact]
        public void DapFunctions()
        {
            foreach (List<object?> r in U("dap").List("mue_cap"))
                Assert.Equal(Py.ToDouble(r[2]), DapCheck.MueCap(Py.ToDouble(r[0]), Py.ToDouble(r[1])), 12);
            foreach (List<object?> r in U("dap").List("hook_ldh"))
                Assert.Equal(Py.ToDouble(r[4]), DapCheck.HookLdh(Py.ToDouble(r[0]), Py.ToDouble(r[1]), Py.ToDouble(r[2]), Py.ToDouble(r[3])), 10);
            foreach (List<object?> r in U("dap").List("straight_ld"))
                Assert.Equal(Py.ToDouble(r[4]), DapCheck.StraightLd(Py.ToDouble(r[0]), Py.ToDouble(r[1]), Py.ToDouble(r[2]), Py.ToDouble(r[3])), 10);
            foreach (List<object?> r in U("dap").List("shear_friction_limit"))
                Assert.Equal(Py.ToDouble(r[3]), DapCheck.ShearFrictionLimit(Py.ToDouble(r[0]), Py.ToDouble(r[1]), Py.ToDouble(r[2])), 8);
        }

        [Fact]
        public void DapDesignEndChecksReport()
        {
            int i = 0;
            foreach (var rec in Recs("dap", "design_end"))
            {
                var o = DapCheck.FromDict(rec["opts"]);
                var g = L(rec["geo"]);
                var geo = (g[0], g[1], g[2], g[3], g[4]);
                PyDict Design() => DapCheck.DesignEnd(o.Start, o, rec.D("Vu"), rec.D("Nu"), geo, rec.D("fc"), rec.D("fy"), rec.D("lam"), rec.D("support"));
                var what = $"design_end #{i++} {PyJson.Dumps(rec["opts"])} Vu {rec.D("Vu")}";
                ChecksGolden.Same(rec["out"], ChecksGolden.Call(() => Design()), what);
                if (!rec.Has("checks")) continue;
                var runOut = PyDict.Of("webs", 2, "ends", PyDict.Of("start", Design()), "warnings", new List<string> { "w1" },
                                       "eriksson", o.Eriksson, "design", o.Design, "ok", true,
                                       "no_shear_zones", o.ThinWebbed ? new List<(double, double)> { (-1e-9, 50.0) } : new List<(double, double)>());
                ChecksGolden.Same(rec["checks"], ChecksGolden.Rows(DapCheck.Checks(runOut)), what + " checks");
                ChecksGolden.Same(rec["report"], DapCheck.Report(runOut), what + " report");
            }
        }

        [Fact]
        public void BearingDesign()
        {
            int i = 0;
            foreach (var rec in Recs("bearing", "design"))
            {
                var o = BearingCheck.FromDict(rec["opts"]);
                var got = ChecksGolden.Call(() => BearingCheck.Design(o, o.Start, rec.D("Vu"), rec.D("VuSus"), rec.D("Vs"), rec.D("fc"),
                                                                       rec.D("b"), rec.D("h"), "1.2D + 1.6L"));
                ChecksGolden.Same(rec["out"], got, $"bearing design #{i++} {PyJson.Dumps(rec["opts"])}");
            }
        }

        [Fact]
        public void BearingChecksReport()
        {
            foreach (var rec in Recs("bearing", "checks"))
            {
                var output = rec.Dict("out");
                ChecksGolden.Same(rec["checks"], ChecksGolden.Rows(BearingCheck.Checks(output)), "bearing checks");
                ChecksGolden.Same(rec["report"], BearingCheck.Report(output), "bearing report");
            }
        }

        [Fact]
        public void ShorteningFunctions()
        {
            foreach (List<object?> r in U("shortening").List("factors"))
            {
                double H = Py.ToDouble(r[0]);
                Assert.Equal(Py.ToDouble(r[1]), ShorteningCheck.CreepRh(H), 12);
                Assert.Equal(Py.ToDouble(r[2]), ShorteningCheck.ShrinkRh(H), 12);
            }
            foreach (List<object?> r in U("shortening").List("vs_factors"))
            {
                double vs = Py.ToDouble(r[0]);
                Assert.Equal(Py.ToDouble(r[1]), ShorteningCheck.CreepVs(vs), 12);
                Assert.Equal(Py.ToDouble(r[2]), ShorteningCheck.ShrinkVs(vs), 12);
            }
            foreach (var rec in Recs("shortening", "checks"))
            {
                ChecksGolden.Same(rec["checks"], ChecksGolden.Rows(ShorteningCheck.Checks(rec.Dict("out"))), "shortening checks");
                ChecksGolden.Same(rec["report"], ShorteningCheck.Report(rec.Dict("out")), "shortening report");
            }
        }

        // ---------------------------------------------------------------- verification/test_dap.py (solver-free parts)

        [Fact]
        public void DapUplift()
        {
            var geo = (32.0, 2.0, 30.0, 7.75, 5.75);
            var o = new DapCheck.Options { Start = new DapCheck.DapEnd(true, 14.0, 8.0) };
            var r = DapCheck.DesignEnd(o.Start, o, -5000.0, 0.0, geo, 5000.0, 60000.0, 1.0);
            Assert.True(r.B("no_demand") && r.B("uplift") && !r.B("ok") && !r.Has("As_req"));
            r = DapCheck.DesignEnd(o.Start, o, 0.0, 0.0, geo, 5000.0, 60000.0, 1.0);
            Assert.True(r.B("no_demand") && r.B("ok"));
            var rows = DapCheck.Checks(PyDict.Of("ends", PyDict.Of("start", r)));
            Assert.Single(rows);
            Assert.True(rows[0].Ok);
        }

        [Fact]
        public void DapRoundTripAndNullSafe()
        {
            var o = DapCheck.FromDict(PyJson.LoadsDict(
                "{\"start\": {\"dapped\": true, \"height_in\": 12.0, \"length_in\": 6.0}, \"end\": {\"dapped\": false}," +
                " \"bars\": {\"As\": {\"size\": \"#6\", \"qty\": 2, \"legs\": 2}, \"Av\": {\"size\": \"#4\", \"qty\": 3}}," +
                " \"load_eccentricity_in\": 1.5, \"design\": \"auto\"}"));
            var d = PyJson.LoadsDict(PyJson.Dumps(DapCheck.ToDict(o)));
            Assert.Equal(PyJson.Dumps(DapCheck.ToDict(o)), PyJson.Dumps(DapCheck.ToDict(DapCheck.FromDict(d))));
            Assert.Equal(2L, d.Dict("bars").Dict("As")["legs"]);
            Assert.Equal(1L, d.Dict("bars").Dict("Av")["legs"]);
            var empty = PyJson.Dumps(DapCheck.ToDict(DapCheck.FromDict(new PyDict())));
            Assert.Equal(empty, PyJson.Dumps(DapCheck.ToDict(DapCheck.FromDict(null))));
            Assert.Equal(empty, PyJson.Dumps(DapCheck.ToDict(DapCheck.FromDict(PyJson.LoadsDict("{\"bars\": null, \"nu_vu\": null, \"start\": null}")))));
            // FIELDS defaults are what from_dict fills in
            var defaults = DapCheck.ToDict(DapCheck.FromDict(new PyDict()));
            foreach (var f in DapCheck.Fields)
            {
                object? cur = defaults;
                foreach (var part in f.S("key").Split('.')) cur = ((PyDict)cur!)[part];
                var c = new GoldenCompare();
                c.Compare(ChecksGolden.Norm(f["default"]), ChecksGolden.Norm(cur));
                Assert.True(c.Ok, f.S("key"));
            }
            var e = Assert.Throws<PyValueError>(() => DapCheck.FromDict(PyJson.LoadsDict("{\"bars\": {\"As\": {\"size\": \"#2\"}}}")));
            Assert.Contains("unknown bar size", e.Message);
        }
    }
}
