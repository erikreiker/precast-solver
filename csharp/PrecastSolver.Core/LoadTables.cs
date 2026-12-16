// Port of dt_solver/loadtable.py.
// Load tables: the largest uniform superimposed live load each span can carry (like Eriksson's
// load tables / the PCI Design Handbook double-tee tables).
using System;
using System.Collections.Generic;
using System.Linq;

namespace PrecastSolver
{
    public static class LoadTables
    {
        public sealed class Check
        {
            public bool Ok { get; set; }
            public string Controls { get; set; }
            public Check(bool ok, string controls) { Ok = ok; Controls = controls; }
        }

        /// <summary>Pass/fail of a full run (every stage, solver.checks) and the first failing criterion.</summary>
        public static Check Evaluate(PyDict res, bool allowClassT = true, bool allowClassC = false)
        {
            var ip = ((StageResult)res["inplace"]!).Summary;
            // member checks only: connection checks (dapped ends, bearing) are designed for the actual reactions
            var noExtras = new PyDict();
            foreach (var kv in res)
                if (kv.Key != "extras") noExtras[kv.Key] = kv.Value;
            var tests = Solver.Checks(noExtras).Select(c => (c.Name, c.Ok)).ToList();
            var cls = Py.Str(ip["service_class"]);
            tests.Add(("service class", cls == "U" || (cls == "T" && allowClassT) || (cls == "C" && allowClassC)));
            foreach (var (name, ok) in tests)
            {
                if (!ok)
                    return new Check(false, name);
            }
            return new Check(true, "");
        }

        /// <summary>Load tables replace the design's loads with one full-length uniform load; refuse designs
        /// whose loads would be distorted by that (Fable review D10).</summary>
        public static void CheckLoadsScalable(DoubleTee dt)
        {
            var lines = dt.LineLoads;
            if (dt.PointLoads.Count > 0)
                throw new PyValueError("load table: the design has point loads; a span sweep would misplace them. Remove them first.");
            if (lines.Count > 1)
                throw new PyValueError("load table: the design has more than one line load; combine them into one uniform load first.");
            if (lines.Count > 0)
            {
                var ll = lines[0];
                bool full = ll.Start <= 1e-6 && ll.End >= dt.Length - 1e-6;
                bool uniform = ll.WEnd == null || ll.WStart.All(kv => Math.Abs(ll.WEnd.D(kv.Key, 0.0) - Py.ToDouble(kv.Value)) < 1e-9);
                if (!(full && uniform))
                    throw new PyValueError("load table: the line load must be uniform over the full length.");
            }
        }

        /// <summary>New member length: full-length bars, wires and stirrup zones follow it, the others are clipped;
        /// drape points scale with the length.</summary>
        static void Rescale(DoubleTee d, double old, double @new)
        {
            var bars = new List<MildBar>();
            foreach (var b in d.Bars)
            {
                var end = b.End >= old - 1e-6 ? @new : Math.Min(b.End, @new);
                if (b.Start < end - 1e-6)
                {
                    var nb = b.Clone();
                    nb.End = end;
                    bars.Add(nb);
                }
            }
            d.Bars = bars;
            var zones = new List<StirrupZone>();
            foreach (var z in d.StirrupZones)
            {
                var lim = z.Symmetric ? @new / 2 : @new;
                if (z.Start < lim - 1e-6)
                {
                    var nz = z.Clone();
                    nz.Length = Math.Min(z.Length, lim - z.Start);
                    zones.Add(nz);
                }
            }
            d.StirrupZones = zones;
            foreach (var s in d.Strands)
            {
                if (s.Profile != null && s.Profile.Count > 0)
                    s.Profile = s.Profile.Select(p => (p.Item1 * @new / old, p.Item2)).ToList();
            }
            d.PointMoments = d.PointMoments.Where(m => m.X <= @new).ToList();
        }

        public static DoubleTee WithSpanAndLive(DoubleTee dt, object? spanFt, double livePlf, double? sdlPlf = null)
        {
            if (!Py.Truthy(spanFt) || Py.ToDouble(spanFt) <= 0)
                throw new PyValueError($"load table: span {Py.Str(spanFt)} ft is not positive");
            double span = Py.ToDouble(spanFt);
            var d = dt.Clone();   // copy.deepcopy
            var old = d.Length;
            d.Length = span * 12.0 + d.BearingStart + d.BearingEnd;
            Rescale(d, old, d.Length);
            var w = new PyDict();
            if (d.LineLoads.Count > 0)
                w = d.LineLoads[0].WStart.Copy();
            w["L"] = livePlf / 12.0;
            if (sdlPlf != null)
                w["D"] = sdlPlf.Value / 12.0;
            d.LineLoads = new List<LineLoad> { new LineLoad(0.0, d.Length, w) };
            d.Name = $"{dt.Name} {Py.F(spanFt, "g")} ft";
            return d;
        }

        /// <summary>Largest uniform live load (plf) that passes; returns (plf, controlling criterion, result).</summary>
        public static (double Plf, string Controls, PyDict? Res) AllowableLive(DoubleTee dt, object? spanFt, double? sdlPlf = null,
            double maxPlf = 5000.0, double tolPlf = 1.0, bool allowClassT = true, bool allowClassC = false)
        {
            (Check, PyDict) Run(double w)
            {
                var res = new DoubleTeeSolver(WithSpanAndLive(dt, spanFt, w, sdlPlf)).Run();
                return (Evaluate(res, allowClassT, allowClassC), res);
            }

            var (ok0, res0) = Run(0.0);
            if (!ok0.Ok)
                return (0.0, ok0.Controls + " (fails with no live load)", res0);
            double lo = 0.0, hi = maxPlf;
            var (chkHi, _) = Run(hi);
            if (chkHi.Ok)
                return (hi, $"> {Py.F(maxPlf, "g")} plf", null);
            var controls = chkHi.Controls;
            var best = res0;
            while (hi - lo > tolPlf)
            {
                var mid = (lo + hi) / 2;
                var (chk, res) = Run(mid);
                if (chk.Ok)
                {
                    lo = mid;
                    best = res;
                }
                else
                {
                    hi = mid;
                    controls = chk.Controls;
                }
            }
            return (lo, controls, best);
        }

        public static List<PyDict> LoadTable(DoubleTee dt, IEnumerable<object?> spansFt, double? sdlPlf = null,
            bool allowClassT = true, bool allowClassC = false)
        {
            CheckLoadsScalable(dt);
            var g = dt.Shape.Geometry();
            var widthFt = (dt.Topping.Present ? dt.Topping.Width : g.Xmax - g.Xmin) / 12.0;
            var rows = new List<PyDict>();
            foreach (var span in spansFt)
            {
                var (plf, controls, res) = AllowableLive(dt, span, sdlPlf, allowClassT: allowClassT, allowClassC: allowClassC);
                var row = new PyDict
                {
                    ["span_ft"] = span, ["live_plf"] = Py.Round(plf, 0), ["live_psf"] = Py.Round(Py.Div(plf, widthFt), 1),
                    ["controls"] = controls,
                };
                if (res != null)
                {
                    var s = ((StageResult)res["inplace"]!).Summary;
                    row["camber_release_in"] = Py.Round(s.D("release_camber_in"), 2);
                    row["camber_erection_in"] = Py.Round(s.D("erection_camber_in"), 2);
                    row["camber_longterm_in"] = Py.Round(s.D("defl_dead_longterm_in"), 2);
                }
                rows.Add(row);
            }
            return rows;
        }

        public static List<PyDict> LoadTable(DoubleTee dt, IEnumerable<double> spansFt, double? sdlPlf = null,
            bool allowClassT = true, bool allowClassC = false) =>
            LoadTable(dt, spansFt.Select(x => (object?)x), sdlPlf, allowClassT, allowClassC);
    }
}
