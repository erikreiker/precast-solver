// Whole runs of the check modules: every verification .ebf case (and the design-tool variants of
// verification/test_dap.py) through EbfImport + DoubleTeeSolver.Run(), compared with
// csharp/golden/checks/checks_cases.json (python csharp\golden\checks\make_checks_golden.py): the extras results,
// the check rows, the report lines and checks.to_dict(member). The Python verification against Eriksson
// (check_dap.py, check_bearing.py, check_shortening.py) stays in Python: these replay its answers.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PrecastSolver;
using PrecastSolver.Checks;
using Xunit;

namespace PrecastSolver.Tests.Checks
{
    public class CheckCaseTests
    {
        static List<PyDict>? _cases;
        static List<PyDict> Cases => _cases ??= ((List<object?>)PyJson.Loads(File.ReadAllText(Path.Combine(ChecksGolden.Dir, "checks_cases.json")))!)
                                                .Cast<PyDict>().ToList();

        public static IEnumerable<object[]> Names() => Cases.Select(c => new object[] { c.S("name") });

        static PyDict Rec(string name) => Cases.First(c => c.S("name") == name);

        static string CasePath(string name) => Path.Combine(ChecksGolden.RepoRoot, "verification", "cases", name + ".ebf");

        [Theory]
        [MemberData(nameof(Names))]
        public void Case(string name)
        {
            var rec = Rec(name);
            var got = new PyDict { ["name"] = name };
            try
            {
                var dt = EbfImport.LoadEbf(CasePath(rec.Has("case") ? rec.S("case") : name));
                if (rec.Has("extras_in"))
                {
                    foreach (var kv in rec.Dict("extras_in"))
                    {
                        dt.Extras.Remove(kv.Key);
                        if (kv.Value != null)
                            dt.Extras[kv.Key] = CheckModules.Module(kv.Key).FromDict(kv.Value);
                    }
                    got["case"] = rec["case"];
                    got["extras_in"] = rec["extras_in"];
                }
                got["to_dict"] = CheckModules.ToDict(dt);
                var res = new DoubleTeeSolver(dt).Run();
                got["extras"] = res.Get("extras") ?? new PyDict();
                got["rows"] = ChecksGolden.Rows(CheckModules.CheckRows(res));
                got["report"] = CheckModules.ReportLines(res);
            }
            catch (PyException e)
            {
                got["error"] = e.PyMessage;
            }
            ChecksGolden.Same(rec, got, name);
        }

        // ---------------------------------------------------------------- verification/test_dap.py (solver parts)

        static DoubleTee Member(string name, DapCheck.Options? opts = null)
        {
            var dt = EbfImport.LoadEbf(CasePath(name));
            dt.Extras.Remove("dap");
            if (opts != null) dt.Extras["dap"] = opts;
            return dt;
        }

        [Fact]
        public void DapValidation()
        {
            foreach (var (spec, text) in new[]
            {
                ("{\"height_in\": 30.0}", "leaves no nib"), ("{\"height_in\": 31.5}", "leaves no nib"),
                ("{\"height_in\": 0.0}", "height must be > 0"), ("{\"length_in\": 0.0}", "length must be > 0"),
                ("{\"length_in\": 400.0}", "exceeds half the member length"),
            })
            {
                var start = PyDict.Of("dapped", true, "height_in", 14.0, "length_in", 8.0).Update(PyJson.LoadsDict(spec));
                var o = DapCheck.FromDict(PyDict.Of("start", start, "end", PyDict.Of("dapped", false)));
                var e = Assert.Throws<PyValueError>(() => new DoubleTeeSolver(Member("DT 50ft 750", o)));
                Assert.Contains(text, e.Message);
            }
        }

        [Fact]
        public void DapProvidedDesignAndGeometricA()
        {
            var o = DapCheck.FromDict(PyJson.LoadsDict("{\"start\": {\"dapped\": true, \"height_in\": 14.0, \"length_in\": 8.0}, \"end\": {\"dapped\": false}}"));
            Assert.True(o.Design == "provided" && o.LoadEccentricity == null && !o.Eriksson);
            var res = new DoubleTeeSolver(Member("DT 50ft 750", o)).Run().Dict("extras").Dict("dap");
            var r = res.Dict("ends").Dict("start");
            double pv = 0.75 * ((r.D("Av_prov") + r.D("Ah_prov")) * r.D("fy") + r.D("Vc_term"));
            Assert.True(Math.Abs(r.D("phiVn") - pv) < 1e-6);
            Assert.True(Math.Abs(r.D("a") - 8.0) < 1e-9);    // reaction at the member end (support 0): a = dap length
            Assert.True(res.D("webs") == 2 && !res.Dict("ends").Has("end"));
            var names = DapCheck.Checks(res).Select(c => c.Name).ToList();
            Assert.Contains(names, n => n.Contains("direct shear limit") && n.Contains("not in Eriksson"));
            Assert.Contains(names, n => n.Contains("a/d"));
        }

        [Fact]
        public void DapSingleTee()
        {
            var o = DapCheck.FromDict(PyJson.LoadsDict("{\"start\": {\"dapped\": true}, \"end\": {\"dapped\": true}}"));
            var s = new DoubleTeeSolver(Member("Single tee 50ft", o));
            var r = s.Run().Dict("extras").Dict("dap");
            double full = DapCheck.Reactions(s, o)["start"].Total;
            Assert.True(r.D("webs") == 1 && Math.Abs(r.Dict("ends").Dict("start").D("Vu") - full) < 1e-6);
            var oe = o.Clone();
            oe.Eriksson = true;
            var r2 = new DoubleTeeSolver(Member("Single tee 50ft", oe)).Run().Dict("extras").Dict("dap");
            Assert.True(r2.D("webs") == 2);
            Assert.Contains(CheckUtilStrings(r2["warnings"]), w => w.Contains("single tee"));
        }

        [Fact]
        public void DapNotApplicableSection()
        {
            var o = DapCheck.FromDict(new PyDict());
            var r = new DoubleTeeSolver(Member("T-Hollow Core Slab", o)).Run().Dict("extras").Dict("dap");
            Assert.Empty(r.Dict("ends"));
            Assert.NotEmpty(CheckUtilStrings(r["warnings"]));
        }

        static List<string> CheckUtilStrings(object? o) => ((System.Collections.IEnumerable)o!).Cast<object?>().Select(Py.Str).ToList();
    }
}
