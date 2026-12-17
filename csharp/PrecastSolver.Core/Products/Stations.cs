// Port of dt_solver/products/stations.py.
// Named analysis locations (Eriksson's strength / service summary rows) and the per-location tables.
//
// NamedLocations(dt, H) lists the points worth reporting -- supports, h/2 critical sections, strand transfer
// lengths (50 db from the end or the debond point), harp points, point loads, midspan and the user's own
// analysis points (dt.ExtraPointsIn). The GUI adds them to the solver's stations so every row is exact.
// LocationTable(dt, solver, res, named) then gives one row per location with flexure, shear, horizontal shear,
// torsion and service stresses (units kip, kip-ft, in^2/ft, psi).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace PrecastSolver.Products
{
    public static class Stations
    {
        public static readonly string[] Stages = { "transfer", "stripping", "transportation", "erection", "construction" };

        /// <summary>named_locations(dt, H): [(x in, label, kind)], kind: support | critical | transfer | harp | point | midspan | user.</summary>
        public static List<(double X, string Label, string Kind)> NamedLocations(DoubleTee dt, double H)
        {
            double L = dt.Length;
            var out_ = new List<(double X, string Label, string Kind)>();

            void Add(double x, string label, string kind)
            {
                if (-1e-6 <= x && x <= L + 1e-6)
                    out_.Add((Math.Min(Math.Max(x, 0.0), L), label, kind));
            }

            double a = dt.BearingStart, b = L - dt.BearingEnd;
            Add(a, "support (left)", "support");
            Add(b, "support (right)", "support");
            // h/2 from the face of each support (the bearing location is the pad centre; each end has its own pad)
            Add(a + dt.BearingLength / 2 + H / 2, "h/2, critical section (left)", "critical");
            Add(b - dt.BearingLengthAtEnd / 2 - H / 2, "h/2, critical section (right)", "critical");
            // Python's set holds floats (transfer points) and ("h", x) / ("p", x) tuples
            var seen = new HashSet<string>();
            string K(string tag, double v) => tag + "|" + Py.Str(v + 0.0);   // + 0.0: -0.0 == 0.0 as in a Python set
            foreach (var s in dt.Strands)
            {
                double lt = 50 * s.Diameter;
                foreach (var (d0, end) in new[] { (s.DebondStart, 0), (s.DebondEnd, 1) })
                {
                    double x = end == 0 ? d0 + lt : L - d0 - lt;
                    var k = K("f", Py.Round(x, 1));
                    if (seen.Contains(k))
                        continue;
                    seen.Add(k);
                    Add(x, "transfer length" + (d0 > 0 ? $" (debonded {Py.F(d0, "g")} in)" : "") + (end == 0 ? " (left)" : " (right)"),
                        "transfer");
                }
                var prof = s.Profile ?? new List<(double, double)>();
                for (int i = 1; i < prof.Count - 1; i++)
                {
                    double px = prof[i].Item1;
                    var k = K("h", Py.Round(px, 1));
                    if (!seen.Contains(k))
                    {
                        seen.Add(k);
                        Add(px, "harp point", "harp");
                    }
                }
            }
            foreach (var p in dt.PointLoads)
            {
                var k = K("p", Py.Round(p.X, 1));
                if (!seen.Contains(k))
                {
                    seen.Add(k);
                    Add(p.X, "point load", "point");
                }
            }
            Add(a + dt.Span / 2, "midspan", "midspan");
            var labels = new List<string>(dt.ExtraPointLabels ?? new List<string>());
            var pts = dt.ExtraPointsIn ?? new List<double>();
            for (int i = 0; i < pts.Count; i++)
            {
                var lab = i < labels.Count && !string.IsNullOrEmpty(labels[i]) ? labels[i] : "user point";
                Add(pts[i], lab, "user");
            }
            return out_;
        }

        /// <summary>stations(dt, H, n): solver stations x/L: the regular grid plus the named locations.
        /// (Python name `stations`; renamed because a member cannot have its class's name.)</summary>
        public static List<double> StationsValue(DoubleTee dt, double H, int n = 100)
        {
            var xs = new HashSet<double>();
            for (int i = 0; i <= n; i++) xs.Add(Py.Round((double)i / n, 9) + 0.0);
            foreach (var t in NamedLocations(dt, H))
                xs.Add(Py.Round(t.X / dt.Length, 9) + 0.0);
            return Py.Sorted(xs);
        }

        /// <summary>_mx: max of the non-None values, else default.</summary>
        static object? Mx(IEnumerable<object?> vals, object? dflt)
        {
            var v = vals.Where(x => x != null).Select(x => Py.ToDouble(x)).ToList();
            return v.Count > 0 ? Py.Max(v) : dflt;
        }

        static double MxD(IEnumerable<double> vals, double dflt = 0.0) => Py.ToDouble(Mx(vals.Select(x => (object?)x), dflt));

        public static List<PyDict> LocationTable(DoubleTee dt, DoubleTeeSolver solver, PyDict res,
                                                 List<(double X, string Label, string Kind)> named)
        {
            var ip = (StageResult)res["inplace"]!;
            var strength = ProductInterop.RowLists(ip.Strength);
            var cap = ip.Capacity ?? new List<PyDict>();
            var combos = ProductInterop.RowLists(ip.Combos);
            var xr = new List<double>(solver.Xr);
            double L = dt.Length;
            var groups = new Dictionary<int, (List<object?> Labels, List<object?> Kinds)>();
            foreach (var (x, label, kind) in named.OrderBy(t => t.X))   // stable, as sorted(key=t[0])
            {
                int j = Py.MinBy(Enumerable.Range(0, xr.Count), k => Math.Abs(xr[k] - x / L));
                if (!groups.TryGetValue(j, out var g))
                {
                    g = (new List<object?>(), new List<object?>());
                    groups[j] = g;
                }
                if (!g.Labels.Contains(label))
                {
                    g.Labels.Add(label);
                    g.Kinds.Add(kind);
                }
            }
            double phi = dt.Criteria.PhiShear;
            // between a support and its h/2 critical section shear (and torsion) are designed for the value at h/2
            // (ACI 318-14 9.4.3.2) unless a concentrated load or a dap acts inside that zone
            double a_ = dt.BearingStart, b_ = L - dt.BearingEnd;
            double dcrit_a = dt.BearingLength / 2 + solver.H / 2;
            double dcrit_b = dt.BearingLengthAtEnd / 2 + solver.H / 2;
            var pts = dt.PointLoads.Select(p => p.X).ToList();
            var dap = (dt.Extras ?? new PyDict()).Get("dap");

            bool CritZone(double x)
            {
                bool left = a_ - 1e-6 <= x && x < a_ + dcrit_a - 1e-6, right = b_ - dcrit_b + 1e-6 < x && x <= b_ + 1e-6;
                if (!(left || right))
                    return false;
                double lo = left ? a_ : b_ - dcrit_b, hi = left ? a_ + dcrit_a : b_;
                if (pts.Any(px => lo - 1e-6 <= px && px <= hi + 1e-6) || dap != null)
                    return false;
                return true;
            }
            bool topped = solver.HasTopping;
            var rows = new List<PyDict>();
            foreach (var j in groups.Keys.OrderBy(k => k))
            {
                var rs = strength.Select(rr => rr[j]).ToList();
                var c = cap[j];
                double muPos = MxD(rs.Select(r => r.D("Mu"))) / 12000;
                double muNeg = Py.Min(rs.Select(r => r.D("Mu"))) / 12000;
                var flex = PyDict.Of("Mu", muPos, "Mu_min", muNeg < -1e-6 ? (object?)muNeg : null, "phiMn", c.D("phiMn") / 12000,
                                     "phiMn_neg", c.Has("phiMn_neg") ? (object?)(c.D("phiMn_neg") / 12000) : null,
                                     "util", Mx(rs.Select(r => r.Get("flex_util")), null));
                var gv = Py.MaxBy(rs, r => Math.Abs(r.D("Vu")));
                var shear = PyDict.Of("Vu", Math.Abs(gv.D("Vu")) / 1000, "phiVc", phi * gv.D("Vc") / 1000,
                                      "Vs_req", MxD(rs.Select(r => r.D("Vs_req"))) / 1000,
                                      "Av_req", MxD(rs.Select(r => Math.Max(r.D("Av_req_per_in", 0.0), r.D("Av_min_per_in", 0.0)))) * 12,
                                      "Av_prov", Py.Min(rs.Select(r => r.D("Av_prov_per_in", 0.0))) * 12,
                                      "phiVn", Py.Min(rs.Select(r => r.D("phiVn"))) / 1000,
                                      "util", Mx(rs.Select(r => r.Get("shear_util")), null),
                                      "dap_zone", rs.Any(r => Py.Truthy(r.Get("dap_zone"))));
                PyDict? hs = null;
                if (topped && rs.Any(r => r.Has("vuh")))
                {
                    var gh = Py.MaxBy(rs, r => r.D("vuh", 0.0));
                    var lim = gh.Has("hs_limits") ? ProductInterop.Seq(gh["hs_limits"]) : new List<object?> { 0L, 0L, 0L };
                    object? lo = lim[0], mid = lim[1], hi = lim[2];
                    double lod = Py.ToDouble(lo), midd = Py.ToDouble(mid), hid = Py.ToDouble(hi);
                    double v = gh.D("vuh", 0.0);
                    hs = PyDict.Of("Vuh", gh.D("Vuh", 0.0) / 1000, "vuh", gh.Get("vuh", 0.0), "limit_smooth", lo, "limit_hi", hi,
                                   "ties", v > lod ? gh.Get("hs_Av_req_rough_ft", 0.0) : 0.0,
                                   "surface", v <= lod ? "smooth, no ties" : v <= midd ? "roughened + min. ties"
                                            : v <= hid ? "roughened + ties" : "over the limit",
                                   "util", hid != 0 ? (object?)(v / hid) : null);
                }
                PyDict? tor = null;
                double tu = MxD(rs.Select(r => Math.Abs(r.D("Tu", 0.0))));
                if (strength.Any(rr => rr.Any(r => Math.Abs(r.D("Tu", 0.0)) > 1e-6)))
                {
                    var gt = Py.MaxBy(rs, r => Math.Abs(r.D("Tu", 0.0)));
                    bool slender = gt.Get("torsion_region") != null;
                    object? util;
                    if (gt.Get("torsion_geometry_ratio") != null) util = gt.Get("torsion_geometry_ratio");
                    else util = Py.Truthy(gt.Get("Tn_max_phi")) ? (object?)(tu / gt.D("Tn_max_phi")) : null;
                    tor = PyDict.Of("Tu", tu / 12000, "Tmin", gt.Get("Tmin") != null ? (object?)(gt.D("Tmin", 0.0) / 12000) : null,
                                    "At_s", MxD(rs.Select(r => r.D("At_s_req", 0.0))) * 12, "Al", MxD(rs.Select(r => r.D("Al_req", 0.0))),
                                    "Asv_s", slender ? (object?)(MxD(rs.Select(r => Py.Truthy(r.Get("Asv_s")) ? r.D("Asv_s") : 0.0)) * 12) : null,
                                    "region", gt.Get("torsion_region"), "method", dt.Criteria.TorsionMethod,
                                    "util", util,
                                    "inadequate", rs.Any(r => Py.Truthy(r.Get("torsion_section_inadequate"))));
                }
                var svc = new PyDict();
                foreach (var st in Stages)
                {
                    if (res.Has(st) && j < ((StageResult)res[st]!).Points.Count)
                    {
                        var p = ((StageResult)res[st]!).Points[j];
                        svc[st] = PyDict.Of("top", p["f_top"], "bot", p["f_bot"], "t_lim", p["tension_limit"],
                                            "c_lim", p["compression_limit"]);
                    }
                }
                var cr = combos.Select(rr => rr[j]).ToList();
                svc["service"] = PyDict.Of("top", Py.Min(cr.Select(r => r.D("f_top"))), "bot", Py.Max(cr.Select(r => r.D("f_bot"))),
                                           "top_max", Py.Max(cr.Select(r => r.D("f_top"))));
                var gg = groups[j];
                rows.Add(PyDict.Of("x_ft", xr[j] * L / 12, "xr", xr[j], "crit_zone", CritZone(xr[j] * L), "labels", gg.Labels,
                                   "kinds", gg.Kinds, "user", gg.Kinds.Contains("user"), "flexure", flex, "shear", shear, "hs", hs,
                                   "torsion", tor, "service", svc));
            }
            return rows;
        }
    }
}
