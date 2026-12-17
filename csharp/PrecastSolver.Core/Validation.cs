// Port of dt_solver/validate.py: input checks. Raise ValueError (PyValueError) for input that cannot be analysed
// correctly, and collect warnings (dt.Warnings) for input that runs but deserves attention.
using System;
using System.Collections.Generic;
using System.Linq;

namespace PrecastSolver
{
    public static class Validation
    {
        /// <summary>_num: v is a boxed number (double / int / long) or null; lo / hi print as Python prints them (1 vs 1.0).</summary>
        static void Num(string name, object? v, object? lo = null, object? hi = null, bool allowNone = false)
        {
            if (v == null && allowNone) return;
            if (v is bool || !Py.IsNumber(v) || double.IsNaN(Py.ToDouble(v)) || double.IsInfinity(Py.ToDouble(v)))
                throw new PyValueError($"{name} must be a number (got {Py.Repr(v)})");
            double x = Py.ToDouble(v);
            if (lo != null && x < Py.ToDouble(lo))
                throw new PyValueError($"{name} = {Py.Str(v)} is below {Py.Str(lo)}");
            if (hi != null && x > Py.ToDouble(hi))
                throw new PyValueError($"{name} = {Py.Str(v)} is above {Py.Str(hi)}");
        }

        static void Num(string name, double v, object? lo = null, object? hi = null) => Num(name, (object)v, lo, hi);

        /// <summary>Point in polygon (ray casting); points on the edge count as inside. (validate._inside)</summary>
        internal static bool Inside(IList<(double, double)> poly, double x, double y)
        {
            int n = poly.Count;
            bool inside = false;
            for (int i = 0; i < n; i++)
            {
                var (x0, y0) = poly[i];
                var (x1, y1) = poly[(i + 1) % n];
                if (Math.Min(x0, x1) - 1e-9 <= x && x <= Math.Max(x0, x1) + 1e-9 && Math.Min(y0, y1) - 1e-9 <= y && y <= Math.Max(y0, y1) + 1e-9
                    && Math.Abs((x1 - x0) * (y - y0) - (y1 - y0) * (x - x0)) < 1e-6 * Math.Max(1.0, Section.Dist((x0, y0), (x1, y1))))
                    return true;
                if ((y0 > y) != (y1 > y))
                {
                    if (x < x0 + (y - y0) * (x1 - x0) / (y1 - y0)) inside = !inside;
                }
            }
            return inside;
        }

        static string G(double v) => Py.F(v, "g");

        /// <summary>Check a model; raises PyValueError on the first error, returns (and stores) warnings.</summary>
        public static List<string> Validate(DoubleTee dt)
        {
            var warnings = new List<string>(dt.Warnings ?? new List<string>());
            double L = dt.Length;
            Num("length", L, 1.0);
            Num("bearing start", dt.BearingStart, 0.0);
            Num("bearing end", dt.BearingEnd, 0.0);
            if (dt.BearingStart + dt.BearingEnd >= L)
                throw new PyValueError("bearings: start + end offsets must be less than the member length");
            foreach (var xp in dt.ExtraPointsIn ?? new List<double>())
            {
                if (!(-1e-6 <= xp && xp <= L + 1e-6))
                    throw new PyValueError($"analysis point at {Py.F(xp / 12, ".2f")} ft is outside the member (0 to {Py.F(L / 12, ".2f")} ft)");
            }
            var c = dt.Concrete;
            Num("concrete f'c", c.Fc, 1000.0, 30000.0);
            Num("concrete f'ci", c.Fci, 1.0, c.Fc);
            Num("concrete unit weight", c.UnitWeight, 50.0, 200.0);
            Num("concrete Ec", c.Ec, 1.0, allowNone: true);
            Num("concrete Eci", c.Eci, 1.0, allowNone: true);
            Num("lightweight factor", c.LightweightLambda, 0.5, 1.0);
            var sp = dt.StrandSteel;
            Num("strand fpu", sp.Fpu, 150000.0, 300000.0);
            Num("strand Eps", sp.Eps, 1e6);
            var t = dt.Topping;
            if (t.Present)
            {
                Num("topping f'c", t.Concrete.Fc, 1000.0, 30000.0);
                Num("topping width", t.Width, 0.1);
            }

            var sh = dt.Shape;
            if (sh.Kind == "double tee" || sh.Kind == "single tee" || sh.Kind == "multi-stem tee")
            {
                // PY-NOTE: Python duck-types; only a DoubleTeeShape has these kinds in practice
                var ds = (DoubleTeeShape)sh;
                Num("stems", (object)(long)ds.StemCount, 1L);
                var centres = ds.StemCentres();
                for (int i = 0; i < centres.Count; i++)
                {
                    double xc = centres[i];
                    double half = Math.Max(ds.StemTopWidth, ds.StemBottomWidth) / 2;
                    if (xc - half < -1e-6 || xc + half > ds.FlangeWidth + 1e-6)
                        throw new PyValueError($"stem {i + 1} (centre {G(xc)} in) lies outside the {G(ds.FlangeWidth)} in flange");
                }
            }
            var g = sh.Geometry();
            if (g.Solids.Any(p => Section.PolygonTerms(p).A <= 0))
                throw new PyValueError("section outline has no area");

            if (dt.Strands.Count == 0)
                throw new PyValueError("no strands: add prestressing strands");
            // a composite topping (and its haunch) holds bars - they act from the in-place stage on - and, with
            // criteria.topping_strands = "inplace" (Eriksson Beam, .ebf imports; README 24), strands
            var tops = t.Present && t.Composite ? g.ToppingPolys(t) : new List<List<(double, double)>>();
            bool InPrecast(double x, double y) => g.Solids.Any(p => Inside(p, x, y)) && !g.Voids.Any(v => Inside(v, x, y));
            bool InTopping(double x, double y) => y > g.Ymax + 1e-9 && tops.Any(p => Inside(p, x, y));
            bool topStrands = dt.Criteria.ToppingStrands == "inplace";
            for (int i = 1; i <= dt.Strands.Count; i++)
            {
                var s = dt.Strands[i - 1];
                Num($"strand {i} x", s.X);
                Num($"strand {i} y", s.Y);
                Num($"strand {i} area", s.Area, 1e-4);
                Num($"strand {i} diameter", s.Diameter, 0.1, 1.0);
                Num($"strand {i} pull", s.Pull ?? sp.Pull, 0.0, 0.85);
                Num($"strand {i} debond", s.DebondStart, 0.0);
                Num($"strand {i} debond", s.DebondEnd, 0.0);
                if (!(InPrecast(s.X, s.Y) || (topStrands && InTopping(s.X, s.Y))))
                    throw new PyValueError($"strand {i} at ({G(s.X)}, {G(s.Y)}) in is outside the concrete");
                foreach (var (xp, yp) in s.Profile ?? new List<(double, double)>())
                {
                    Num($"strand {i} drape point x", xp, -1e-6, L + 1e-6);
                    Num($"strand {i} drape point height", yp);
                    if (!(InPrecast(s.X, yp) || (topStrands && InTopping(s.X, yp))))
                        throw new PyValueError($"strand {i}: drape point ({G(xp / 12)} ft, height {G(yp)} in) is outside the concrete");
                }
                if (s.Profile != null && s.Profile.Count > 0 && Py.Pairwise(s.Profile).Any(ab => ab.Item2.Item1 < ab.Item1.Item1 - 1e-9))
                    throw new PyValueError($"strand {i}: drape points must be in order along the member");
                if (s.DebondStart + s.DebondEnd >= L)
                    throw new PyValueError($"strand {i}: debonded lengths cover the whole member");
            }
            for (int i = 1; i <= (dt.Bars?.Count ?? 0); i++)
            {
                var b = dt.Bars![i - 1];
                foreach (var (nm, v) in new[] { ("x", b.X), ("y", b.Y), ("area", b.Area), ("diameter", b.Diameter), ("start", b.Start), ("end", b.End) })
                    Num($"bar {i} {nm}", v);
                if (b.Area <= 0 || b.Diameter <= 0)
                    throw new PyValueError($"bar {i}: area and diameter must be positive");
                if (!(InPrecast(b.X, b.Y) || InTopping(b.X, b.Y)))
                    throw new PyValueError($"bar {i} at ({G(b.X)}, {G(b.Y)}) in is outside the concrete");
                if (!(-1e-6 <= b.Start && b.Start < b.End && b.End <= L + 1e-6))
                    throw new PyValueError($"bar {i}: extent {G(b.Start / 12)}-{G(b.End / 12)} ft is outside the member");
                string[] anchors = { "straight", "hook", "headed", "mechanical" };
                if (!anchors.Contains(b.StartAnchor) || !anchors.Contains(b.EndAnchor))
                    throw new PyValueError($"bar {i}: anchorage must be straight, hook, headed or mechanical");
            }
            if (dt.Strands.Any(s => (s.Pull ?? sp.Pull) > 0.80))
                warnings.Add("strand pull above 0.80 fpu (ACI 20.3.2.5.1 limits jacking stress to 0.80 fpu)");

            for (int j = 1; j <= dt.LineLoads.Count; j++)
            {
                var ll = dt.LineLoads[j - 1];
                if (!(-1e-6 <= ll.Start && ll.Start < ll.End && ll.End <= L + 1e-6))
                    throw new PyValueError($"line load {j}: range {G(ll.Start / 12)}-{G(ll.End / 12)} ft is outside the {G(L / 12)} ft member");
            }
            for (int j = 1; j <= dt.PointLoads.Count; j++)
            {
                var pl = dt.PointLoads[j - 1];
                if (!(-1e-6 <= pl.X && pl.X <= L + 1e-6))
                    throw new PyValueError($"point load {j} at {G(pl.X / 12)} ft is outside the member");
            }
            foreach (var name in new[] { "stripping", "transportation", "erection" })
            {
                var h = dt.Handling(name);
                if (h.Include && h.LeftLift + h.RightLift >= L)
                    throw new PyValueError($"{name}: lift points overlap (left + right offsets >= length)");
            }

            var cr = dt.Criteria;
            foreach (var name in new[] { "phi_flexure", "phi_shear", "phi_compression", "ecu", "transfer_compression", "transfer_compression_end",
                                         "transfer_tension", "transfer_tension_end", "service_comp_total", "service_comp_sustained", "class_u",
                                         "class_t", "fr", "defl_total_limit", "defl_live_limit", "strand_dev_multiplier", "debond_dev_multiplier",
                                         "torsion_cover" })
                Num($"criteria.{name}", cr.GetField(name), 0.0);
            foreach (var name in new[] { "phi_flexure", "phi_shear", "phi_compression" })
                Num($"criteria.{name}", cr.GetField(name), 0.5, 1.0);
            foreach (var name in new[] { "humidity", "time_release_hr", "time_erection_hr", "manual_initial", "manual_final" })
                Num($"criteria.losses.{name}", cr.Losses.GetField(name), 0.0);
            if (cr.TransferCompression > 0.60 + 1e-9 || cr.TransferTension > 3.0 + 1e-9)
                warnings.Add($"release limits away from the member ends ({G(cr.TransferCompression)} f'ci, " +
                             $"{G(cr.TransferTension)} sqrt(f'ci)) exceed ACI 318-14 Table 24.5.3 (0.60 f'ci, 3 sqrt(f'ci))");
            if (!cr.StrengthCombos.Any(cb => cb.Include))
                throw new PyValueError("no strength load combinations are included");
            if (!cr.ServiceCombos.Any(cb => cb.Include))
                throw new PyValueError("no service load combinations are included");
            var used = new HashSet<string>(StringComparer.Ordinal);
            foreach (var ll in dt.LineLoads)
                foreach (var w in new[] { ll.WStart, ll.WEnd ?? new PyDict() })
                    foreach (var kv in w) if (Py.Truthy(kv.Value)) used.Add(kv.Key);
            foreach (var pl in dt.PointLoads)
                foreach (var kv in pl.P) if (Py.Truthy(kv.Value)) used.Add(kv.Key);
            foreach (var pm in dt.PointMoments ?? new List<PointMoment>())
                foreach (var kv in pm.M) if (Py.Truthy(kv.Value)) used.Add(kv.Key);
            var comboCases = new HashSet<string>(StringComparer.Ordinal);
            foreach (var cb in cr.StrengthCombos)
                if (cb.Include)
                    foreach (var kv in cb.Factors) if (Py.Truthy(kv.Value)) comboCases.Add(kv.Key);
            if (comboCases.Contains("D")) comboCases.Add("Dnc");
            var missing = used.Where(k => !comboCases.Contains(k) && k != "D" && k != "Dnc").OrderBy(k => k, StringComparer.Ordinal).ToList();
            if (missing.Count > 0)
            {
                string msg = $"load case(s) {string.Join(", ", missing)} carry load but appear in no included strength combination";
                if ((dt.Source ?? "json") != "ebf")
                    throw new PyValueError(msg);
                // an Eriksson file with those combinations switched off: Eriksson ignores the load as well
                warnings.Add(msg + " - ignored, as Eriksson does");
            }
            dt.Warnings = warnings;
            return warnings;
        }
    }
}
