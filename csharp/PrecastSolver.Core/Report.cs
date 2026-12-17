// Port of dt_solver/report.py: text / CSV / JSON output of a solver run (engineering units: ft, kip, kip-ft, psi, in).
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using PrecastSolver.Checks;
using PrecastSolver.Products;

namespace PrecastSolver
{
    /// <summary>Text / CSV / JSON output of a solver run (engineering units: ft, kip, kip-ft, psi, in).</summary>
    public static class Report
    {
        static double K(double v) => v / 1000.0;

        static double Kft(double v) => v / 12000.0;

        static double Num(object? o) => Py.ToDouble(o);

        public static string TextReport(DoubleTee dt, DoubleTeeSolver solver, PyDict res, bool tenthPoints = true)
        {
            var inplace = Stage(res, "inplace");
            var s = inplace.Summary;
            var output = new List<string>();
            Action<string> w = output.Add;
            double spanFt = dt.Span / 12;
            w($"{dt.Shape.Kind.ToUpperInvariant()}: {dt.Name}");
            var pulls = dt.Strands.Select(q => q.Pull ?? dt.StrandSteel.Pull).Distinct().OrderBy(x => x).ToList();
            w($"  Length {Py.F(dt.Length / 12, ".2f")} ft, span {Py.F(spanFt, ".2f")} ft, {dt.Strands.Count} strands "
              + $"({string.Join(", ", SortedSet(dt.Strands.Select(q => Py.F(q.Diameter, "g"))))} in, Aps {Py.F(dt.Aps, ".3f")} in2), "
              + $"pull {string.Join(", ", pulls.Select(p => Py.F(p, ".2f")))} fpu");
            w("  " + dt.Shape.Describe());
            if (dt.Topping.Present)
            {
                var h = dt.Topping.HaunchThickness != 0 ? $", haunch {Py.F(dt.Topping.HaunchThickness, "g")} in" : "";
                w($"  Topping {Py.F(dt.Topping.Thickness, "g")} in x {Py.F(dt.Topping.Width, "g")} in{h}, f'c {Py.F(dt.Topping.Concrete.Fc, "g")} psi (composite)");
            }
            var debond = dt.Strands.Where(q => q.DebondStart != 0 || q.DebondEnd != 0).ToList();
            if (debond.Count > 0)
                w($"  Debonded: {debond.Count} strands ({string.Join(", ", SortedSet(debond.Select(q => $"{Py.F(q.DebondStart, "g")}/{Py.F(q.DebondEnd, "g")} in")))})");
            var draped = dt.Strands.Where(q => HasProfile(q.Profile)).ToList();
            if (draped.Count > 0)
            {
                // sorted({(round(x / 12, 2), round(y, 2)) for q in draped for x, y in q.profile[1:-1]})
                var pts = new List<(double, double)>();
                foreach (var q in draped)
                {
                    var prof = Pairs(q.Profile);
                    foreach (var (x, y) in Py.Slice(prof, 1, -1))
                    {
                        var t = (Py.Round(x / 12, 2), Py.Round(y, 2));
                        if (!pts.Any(p => p.Item1 == t.Item1 && p.Item2 == t.Item2)) pts.Add(t);
                    }
                }
                pts = pts.OrderBy(p => p.Item1).ThenBy(p => p.Item2).ToList();
                w($"  Draped: {draped.Count} strands, drape points " + string.Join(", ", pts.Select(p => $"{Py.F(p.Item1, "g")} ft @ {Py.F(p.Item2, "g")} in")));
            }
            if (dt.Bars.Count > 0)
            {
                var reb = dt.Bars.Where(b => b.Kind == "rebar").ToList();
                var msh = dt.Bars.Where(b => b.Kind == "mesh").ToList();
                if (reb.Count > 0)
                    w($"  Mild steel: {reb.Count} bars, As {Py.F(Py.Sum(reb.Select(b => b.Area)), ".2f")} in2, fy {Py.F(dt.RebarSteel.Fy, "g")} psi"
                      + $" (heights {string.Join(", ", SortedSet(reb.Select(b => Py.F(b.Y, "g"))))} in)");
                if (msh.Count > 0)
                    w($"  Mesh: {msh.Count} wires, As {Py.F(Py.Sum(msh.Select(b => b.Area)), ".2f")} in2, fy {Py.F(dt.MeshSteel.Fy, "g")} psi");
            }
            if (dt.StirrupZones.Count > 0)
                w("  Stirrups: " + string.Join("; ", dt.StirrupZones.Select(z =>
                    $"{Py.F(z.Av, "g")} in2 @ {Py.F(z.Spacing, "g")} in from {Py.F(z.Start / 12, ".2f")} ft over {Py.F(z.Length / 12, ".2f")} ft"
                    + (z.Symmetric ? " (both ends)" : ""))));
            if (dt.PointMoments.Count > 0)
                w("  Point moments: " + string.Join("; ", dt.PointMoments.Select(pm => $"{Py.F(pm.X / 12, "g")} ft: "
                    + string.Join(", ", Items(pm.M).Where(kv => Py.Truthy(kv.Value)).Select(kv => $"{kv.Key} {Py.F(Num(kv.Value) / 12000, "g")} kip-ft")))));
            if (solver.Pattern)
                w("  Pattern live load: live load also on the span alone and on the overhangs alone");
            w($"  f'c {Py.F(dt.Concrete.Fc, "g")} psi, f'ci {Py.F(dt.Concrete.Fci, "g")} psi, Ec {Py.F(solver.Ec, ",.0f")}, Eci {Py.F(solver.Eci, ",.0f")} psi");
            foreach (var msg in dt.Warnings)
                w("  WARNING: " + msg);
            if (solver.PerFoot != 1.0)
                w($"  Forces and capacities are for the whole {Py.F(12 / solver.PerFoot, "g")} in slab; per foot of width multiply by {Py.F(solver.PerFoot, ".4f")}");
            w("  Strength combinations: " + string.Join("; ", dt.Criteria.StrengthCombos.Where(c => c.Include).Select(c => c.Label)));
            w("");
            KeyResults(dt, solver, res, w);
            var ilab = dt.UnsymmetricBending ? "I_eff (in4)" : "    I (in4)";
            w($"SECTION PROPERTIES            A (in2)   yb (in) {ilab}    Sb (in3)    St (in3)");
            foreach (var (lab, p) in new[] { ("Precast gross", solver.NcGross), ("Precast transformed", solver.Nc),
                                             ("Composite gross", solver.CompGross), ("Composite transformed", solver.Comp) })
                w($"  {Py.F(lab, "24s")} {Py.F(p.A, "9.1f")} {Py.F(p.Yb, "9.3f")} {Py.F(p.I, "11.0f")} {Py.F(p.Sb, "11.1f")} {Py.F(p.St, "11.1f")}");
            var u = solver.Nc.U;
            if (u != null)
                w($"  Unsymmetric bending: Izz {Py.F(u.Izz, ".0f")}, Iyy {Py.F(u.Iyy, ".0f")}, Izy {Py.F(u.Izy, ".0f")} in4; I_eff = Izz - Izy^2/Iyy for vertical load");
            w($"  V/S {Py.F(solver.VsRatio, ".3f")} in, self weight {Py.F(solver.WSw * 12, ".0f")} plf, topping {Py.F(solver.WTop * 12, ".0f")} plf");
            w("");
            var combos = RowLists(inplace.Combos);
            var mid = combos[0];
            var m = Py.MinBy(mid, r => Math.Abs(r.D("xr") - 0.5));
            w("PRESTRESS LOSSES AT MIDSPAN (PCI Design Handbook)");
            w($"  ES {Py.F(m.D("loss_ES"), ".0f")}  CR {Py.F(m.D("loss_CR"), ".0f")}  SH {Py.F(m.D("loss_SH"), ".0f")}  RE {Py.F(m.D("loss_RE"), ".0f")} psi  ->  "
              + $"total {Py.F(m.D("loss_TL"), ".0f")} psi ({Py.F((m.Has("loss_ratio") ? m.D("loss_ratio") : m.D("loss_TL") / solver.Fpj()) * 100, ".1f")}%), fse {Py.F(m.D("fse"), ".0f")} psi, "
              + $"Pe {Py.F(K(m.D("P")), ".1f")} kip");
            w("");
            foreach (var key in new[] { "transfer", "stripping", "transportation", "erection", "construction" })
            {
                if (!res.Has(key))
                    continue;
                var r = Stage(res, key).Summary;
                w($"{Py.F(key.ToUpperInvariant(), "14s")} max tension {Py.F(r["max_tension_psi"], "6.0f")} / {Py.F(r["tension_limit_psi"], "5.0f")} psi at x/L {Py.F(r["tension_at_xr"], ".3f")};"
                  + $"  max compression {Py.F(r["max_compression_psi"], "6.0f")} / {Py.F(r["compression_limit_psi"], "5.0f")} psi at x/L {Py.F(r["compression_at_xr"], ".3f")}");
                if (Py.Truthy(r.Get("As_req_max")))
                    w($"{Py.F("", "14s")} bonded reinforcement for the tension (ACI 24.5.3.2.1): {Py.F(r["As_req_at_short"], ".2f")} in2 required, "
                      + $"{Py.F(r["As_prov_at_req"], ".2f")} in2 developed at the governing point -> {(r.B("tension_ok") ? "ok" : "NOT ENOUGH")}");
            }
            w("");
            w("IN-PLACE SERVICE");
            w($"  Bottom tension {Py.F(s["ft_psi"], ".0f")} psi ({Py.Str(s["ft_combo"])}, x/L {Py.F(s["ft_at_xr"], ".2f")}) -> Class {Py.Str(s["service_class"])}"
              + $"  (U <= {Py.F(s["class_u_limit_psi"], ".0f")}, T <= {Py.F(s["class_t_limit_psi"], ".0f")}); max tension any fibre {Py.F(s["ft_any_psi"], ".0f")} psi");
            if (s.Has("topping_ft_psi"))
                w($"  Topping tension {Py.F(s["topping_ft_psi"], ".0f")} psi ({Py.Str(s["topping_ft_combo"])}, x/L {Py.F(s["topping_ft_at_xr"], ".2f")}; "
                  + $"U <= {Py.F(s["topping_class_u_limit_psi"], ".0f")}, T <= {Py.F(s["topping_class_t_limit_psi"], ".0f")})");
            if ((s.Has("service_class_from") ? Py.Str(s["service_class_from"]) : "precast, bottom") != "precast, bottom")
                w($"  Class {Py.Str(s["service_class"])} from the {Py.Str(s["service_class_from"])} tension {Py.F(s["service_class_ft_psi"], ".0f")} psi "
                  + $"(U <= {Py.F(s["service_class_u_limit_psi"], ".0f")}, T <= {Py.F(s["service_class_t_limit_psi"], ".0f")})");
            w($"  Compression total {Py.F(s["fc_total_psi"], ".0f")} / {Py.F(s["fc_total_limit_psi"], ".0f")} psi, sustained {Py.F(s["fc_sust_psi"], ".0f")} / {Py.F(s["fc_sust_limit_psi"], ".0f")} psi");
            if (s.Has("topping_fc_total_psi"))
                w($"  Topping compression total {Py.F(s["topping_fc_total_psi"], ".0f")} / {Py.F(s["topping_fc_total_limit_psi"], ".0f")} psi, "
                  + $"sustained {Py.F(s["topping_fc_sust_psi"], ".0f")} / {Py.F(s["topping_fc_sust_limit_psi"], ".0f")} psi"
                  + (s.D("topping_fc_total_psi") > s.D("topping_fc_total_limit_psi") || s.D("topping_fc_sust_psi") > s.D("topping_fc_sust_limit_psi") ? "  -> EXCEEDED" : ""));
            if (Py.Truthy(s.Get("delta_fps_psi")))
                w($"  Cracked section: delta fps {Py.F(s.D("delta_fps_psi") / 1000, ".1f")} ksi (Class C limit 36 ksi)");
            w("");
            w("IN-PLACE STRENGTH");
            w($"  Flexure  Mu {Py.F(Kft(s.D("Mu_max")), ".1f")} kip-ft, phiMn {Py.F(Kft(s.D("phiMn_mid")), ".1f")} kip-ft (midspan), "
              + $"Mu/phiMn {Py.F(s["flexure_util"], ".3f")} at x/L {Py.F(s["flexure_at_xr"], ".2f")} ({Py.Str(s["flexure_combo"])}); fps (T/Aps) {Py.F(s.D("fps_mid") / 1000, ".1f")} ksi");
            w($"           1.2 Mcr = {Py.F(Kft(1.2 * s.D("Mcr_mid")), ".1f")} kip-ft {(1.2 * s.D("Mcr_mid") <= s.D("phiMn_mid") ? "<=" : ">")} phiMn");
            var strengthLists = RowLists(inplace.Strength);
            var allStrength = strengthLists.SelectMany(rr => rr).ToList();
            var capacity = Rows(inplace.Capacity);
            var xr = solver.Xr.ToList();
            var neg = new List<(double, double)>();
            for (int j = 0; j < capacity.Count; j++)
                if (capacity[j].Has("phiMn_neg")) neg.Add((capacity[j].D("phiMn_neg"), xr[j]));
            if (neg.Count > 0)
            {
                var muN = Py.Min(allStrength.Select(r => r.D("Mu")));
                // max(neg)[0] / min(neg)[0]: tuples compare on the first item first
                w($"  Hogging  Mu,min {Py.F(Kft(muN), ".1f")} kip-ft; phiMn- {Py.F(Kft(Py.Max(neg.Select(t => t.Item1))), ".1f")} to {Py.F(Kft(Py.Min(neg.Select(t => t.Item1))), ".1f")} kip-ft "
                  + "(compression block at the bottom, strands and bars in tension)");
            }
            var mild = capacity.Count > 0 ? Py.Max(capacity.Select(c => c.D("flex_As", 0.0))) : 0.0;
            if (mild != 0)
                w($"  Mild steel in flexure: up to {Py.F(mild, ".2f")} in2 developed in tension");
            w($"  Shear    Vu,max {Py.F(K(s.D("Vu_max")), ".1f")} kip; governing Vu/phiVn {Py.F(s["shear_util"], ".3f")} at x/L {Py.F(s["shear_at_xr"], ".3f")} "
              + $"(Vu {Py.F(K(s.D("shear_Vu")), ".1f")}, phiVn {Py.F(K(s.D("shear_phiVn")), ".1f")} kip); Vs req'd max {Py.F(K(s.D("Vs_req_max")), ".1f")} kip");
            if (solver.HasTopping)
            {
                var v = s.D("vuh_max");
                var tier = v <= 60 ? "smooth, no ties (<= phi 80)" : v <= 195 ? "minimum ties, roughened (<= phi 260)"
                    : v <= 375 ? "ties per 16.4.4.2(c) (<= phi 500)" : "exceeds phi 500: shear friction";
                w($"  Horizontal shear vuh {Py.F(v, ".1f")} psi -> {tier}");
            }
            var tMax = allStrength.Count > 0 ? Py.Max(allStrength.Select(r => Math.Abs(r.D("Tu", 0.0)))) : 0.0;
            if (tMax > 0)
            {
                var at = Py.Max(allStrength.Select(r => r.D("At_s_req", 0.0)));
                var al = Py.Max(allStrength.Select(r => r.D("Al_req", 0.0)));
                w($"  Torsion ({dt.Criteria.TorsionMethod}) Tu,max {Py.F(Kft(tMax), ".1f")} kip-ft; At/s req'd {Py.F(at * 12, ".3f")} in2/ft per leg, Al {Py.F(al, ".2f")} in2");
            }
            var av = Py.Max(allStrength.Select(r => r.D("Av_req_per_in", 0.0)));
            var avm = Py.Max(allStrength.Select(r => r.D("Av_min_per_in", 0.0)));
            if (av != 0 || avm != 0)
                w($"  Stirrups: Av/s required {Py.F(av * 12, ".3f")} in2/ft, minimum {Py.F(avm * 12, ".3f")} in2/ft (spacing <= 0.75h <= 24 in)");
            if (dt.StirrupZones.Count > 0 || dt.StirrupAvPerIn != 0)
            {
                var shortRows = allStrength.Where(r => r.D("Av_prov_per_in") < Math.Max(r.D("Av_req_per_in"), r.D("Av_min_per_in")) - 1e-12).ToList();
                w($"  Stirrups provided: Av/s {Py.F(Py.Min(allStrength.Select(r => r.D("Av_prov_per_in"))) * 12, ".3f")} to "
                  + $"{Py.F(Py.Max(allStrength.Select(r => r.D("Av_prov_per_in"))) * 12, ".3f")} in2/ft; "
                  + (shortRows.Count > 0 ? $"short of required/minimum at {shortRows.Count} points" : "required and minimum met"));
            }
            var vp = allStrength.Count > 0 ? Py.Max(allStrength.Select(r => r.D("Vp", 0.0))) : 0.0;
            if (vp != 0)
                w($"  Draped strands: Vp up to {Py.F(K(vp), ".1f")} kip added to Vcw");
            w("");
            w("DEFLECTION (in, + up)");
            w($"  Release camber {Py.F(s["release_camber_in"], ".2f")}, at erection {Py.F(s["erection_camber_in"], ".2f")}, long-term dead {Py.F(s["defl_dead_longterm_in"], ".2f")}");
            double dl = s.D("defl_live_in");
            w($"  Live {Py.F(dl, ".2f")} (allow {Py.F(s["defl_live_allow_in"], ".2f")}, L/{Py.F(dl != 0 ? Py.Div(dt.Span, Math.Abs(dl)) : double.PositiveInfinity, ".0f")}), "
              + $"total {Py.F(s["defl_total_in"], ".2f")} (allow {Py.F(s["defl_total_allow_in"], ".2f")})");
            w("");
            if (tenthPoints)
            {
                w("TENTH POINTS (in-place, governing combinations)");
                w("   x/L    Mu k-ft  phiMn k-ft   Vu k  phiVn k   Vci k   Vcw k  f_bot psi  f_top psi    fse ksi");
                for (int i = 0; i < 11; i++)
                {
                    double t = i / 10.0;
                    int j = Py.MinBy(Enumerable.Range(0, xr.Count), q => Math.Abs(xr[q] - t));
                    var mu = Py.MaxBy(strengthLists.Select(rows => rows[j]), r => r.D("Mu"));
                    var vu = Py.MaxBy(strengthLists.Select(rows => rows[j]), r => Math.Abs(r.D("Vu")));
                    var fb = Py.Max(combos.Select(rows => rows[j].D("f_bot")));
                    var ft = Py.Min(combos.Select(rows => rows[j].D("f_top")));
                    var fse = combos[0][j].D("fse");
                    var vci = IsFinite(vu.D("Vci")) ? vu.D("Vci") : double.NaN;
                    w($"  {Py.F(xr[j], "5.2f")} {Py.F(Kft(mu.D("Mu")), "9.1f")} {Py.F(Kft(capacity[j].D("phiMn")), "10.1f")} {Py.F(K(Math.Abs(vu.D("Vu"))), "7.1f")} {Py.F(K(vu.D("phiVn")), "8.1f")}"
                      + $" {Py.F(K(vci), "7.1f")} {Py.F(K(vu.D("Vcw")), "7.1f")} {Py.F(fb, "10.0f")} {Py.F(ft, "10.0f")} {Py.F(fse / 1000, "10.1f")}");
                }
                w("");
            }
            var msgs = new List<string>();
            foreach (var kv in res)
                if (kv.Key != "extras")
                    msgs.AddRange(((StageResult)kv.Value!).Messages);
            foreach (var line in CheckModules.ReportLines(res))
                w(line);
            if (Py.Truthy(res.Get("extras")))
                w("");
            w(msgs.Count > 0 ? "MESSAGES" : "MESSAGES: none");
            foreach (var m_ in msgs)
                w("  - " + m_);
            w("");
            var cs = Solver.Checks(res);
            w("CHECKS");
            foreach (var r in Results.CheckRows(res))
            {
                var uu = r.Get("util") != null ? Py.F(r["util"], "5.2f") : "     ";
                string st;
                switch (Py.Str(r["status"]))
                {
                    case "pass": st = "ok  "; break;
                    case "fail": st = "FAIL"; break;
                    case "info": st = "note"; break;
                    case "required": st = "REQ "; break;
                    default: throw new PyKeyError(Py.Str(r["status"]));
                }
                w(Ascii($"  {st} {Py.F(Py.Str(r["name"]), "30s")} {uu}  {Py.Str(r["detail"])}"));
            }
            var failed = cs.Where(c => !c.Ok).Select(c => c.Name).ToList();
            bool stirrups = s.D("shear_util") > 1.0;
            w("");
            w("RESULT: " + (failed.Count > 0 ? "FAIL (" + string.Join(", ", failed) + ")" : "PASS" + (stirrups ? " - shear reinforcement required" : "")));
            return string.Join("\n", output) + "\n";
        }

        /// <summary>str.translate(ASCII): Greek / math symbols to plain text.</summary>
        static readonly Dictionary<char, string> AsciiMap = new Dictionary<char, string>
        {
            ['φ'] = "phi", ['≤'] = "<=", ['≥'] = ">=", ['²'] = "2", ['ℓ'] = "l", ['–'] = "-",
            ['√'] = "sqrt ", ['Δ'] = "d",
        };

        public static string Ascii(string s)
        {
            var sb = new StringBuilder(s.Length);
            foreach (var c in s)
            {
                if (AsciiMap.TryGetValue(c, out var t)) sb.Append(t);
                else sb.Append(c);
            }
            return sb.ToString();
        }

        /// <summary>Overall result, governing check and the product's highlights, first in the report.</summary>
        static void KeyResults(DoubleTee dt, DoubleTeeSolver solver, PyDict res, Action<string> w0)
        {
            Action<string> w = x => w0(Ascii(x));
            Product? prod;
            try
            {
                prod = ProductRegistry.ForMember(dt);
            }
            catch (PyKeyError)
            {
                prod = null;
            }
            var sm = Results.Summarize(prod, dt, solver, res);
            var g = sm.Get("governing") as PyDict;
            var title = prod != null ? prod.Title : dt.Shape.Kind;
            string head;
            switch (Py.Str(sm["verdict"]))
            {
                case "pass": head = "PASS"; break;
                case "required": head = "PASS - reinforcement required"; break;
                case "fail": head = "FAIL"; break;
                default: throw new PyKeyError(Py.Str(sm["verdict"]));
            }
            w($"RESULT: {head}" + (g != null && g.Count > 0
                ? $"  - governing: {Py.Str(g["name"])}" + (g["util"] != null ? $", utilization {Py.F(g["util"], ".2f")}" : "") + $" ({Py.Str(g["detail"])})"
                : ""));
            foreach (var rqo in (IEnumerable)sm["required"]!)
            {
                var rq = (PyDict)rqo!;
                w($"  required: {Py.Str(rq["check"])}: " + string.Join(", ", Items(rq["required"]).Select(kv =>
                    kv.Value is double || kv.Value is float ? $"{kv.Key} {Py.F(kv.Value, ".3f")}" : $"{kv.Key}")));
            }
            w($"KEY RESULTS ({title})");
            foreach (var ho in (IEnumerable)sm["highlights"]!)
            {
                var h = (PyDict)ho!;
                w($"  {Py.F(Py.Str(h["label"]), "24s")} {Py.F(Py.Str(h["value"]), ">14s")}   {Py.Str(h["detail"])}");
            }
            w("");
        }

        /// <summary>Every analysis point, in-place, governing values across combinations (csv.writer, "\r\n" lines).</summary>
        public static void PointsCsv(DoubleTeeSolver solver, PyDict res, string path)
        {
            var inplace = Stage(res, "inplace");
            var strength = RowLists(inplace.Strength);
            var cap = Rows(inplace.Capacity);
            var combos = RowLists(inplace.Combos);
            var sb = new StringBuilder();
            WriteCsvRow(sb, new[] { "x_ft", "x/L", "Mu_kft", "phiMn_kft", "Vu_k", "phiVn_k", "Vci_k", "Vcw_k", "Vs_req_k", "vuh_psi",
                                    "fbot_max_psi", "ftop_min_psi", "fse_ksi", "P_k", "transfer_fbot_psi", "transfer_ftop_psi" });
            var tr = Rows(Stage(res, "transfer").Points);
            var xs = solver.Xr.ToList();
            for (int j = 0; j < xs.Count; j++)
            {
                double xr = xs[j];
                var mu = Py.MaxBy(strength.Select(rows => rows[j]), r => r.D("Mu"));
                var vu = Py.MaxBy(strength.Select(rows => rows[j]), r => Math.Abs(r.D("Vu")));
                var c0 = combos[0][j];
                WriteCsvRow(sb, new[]
                {
                    Py.F(c0.D("x") / 12, ".3f"), Py.F(xr, ".4f"), Py.F(Kft(mu.D("Mu")), ".2f"), Py.F(Kft(cap[j].D("phiMn")), ".2f"),
                    Py.F(K(Math.Abs(vu.D("Vu"))), ".2f"), Py.F(K(vu.D("phiVn")), ".2f"),
                    IsFinite(vu.D("Vci")) ? Py.F(K(vu.D("Vci")), ".2f") : "", Py.F(K(vu.D("Vcw")), ".2f"),
                    Py.F(K(Py.Max(strength.Select(r => r[j].D("Vs_req")))), ".2f"), Py.F(vu.D("vuh"), ".1f"),
                    Py.F(Py.Max(combos.Select(r => r[j].D("f_bot"))), ".0f"), Py.F(Py.Min(combos.Select(r => r[j].D("f_top"))), ".0f"),
                    Py.F(c0.D("fse") / 1000, ".2f"), Py.F(K(c0.D("P")), ".1f"), Py.F(tr[j].D("f_bot"), ".0f"), Py.F(tr[j].D("f_top"), ".0f"),
                });
            }
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        }

        static void WriteCsvRow(StringBuilder sb, IEnumerable<string> cells)
        {
            // csv.writer defaults: QUOTE_MINIMAL, '"' doubled, lines end "\r\n"
            sb.Append(string.Join(",", cells.Select(c =>
                c.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0 ? "\"" + c.Replace("\"", "\"\"") + "\"" : c)));
            sb.Append("\r\n");
        }

        /// <summary>json.dumps({"name", stage: {"summary", "messages"}, "extras"}, indent=1, default=float).</summary>
        public static string SummaryJson(DoubleTee dt, PyDict res)
        {
            var output = new PyDict { ["name"] = dt.Name };
            foreach (var kv in res)
            {
                if (kv.Key == "extras")
                {
                    output[kv.Key] = kv.Value;
                    continue;
                }
                var st = (StageResult)kv.Value!;
                output[kv.Key] = new PyDict { ["summary"] = st.Summary, ["messages"] = st.Messages };
            }
            return PyJson.Dumps(output, indent: 1, clean: false);
        }

        // ---------------------------------------------------------------- helpers (shared with the API)

        internal static bool IsFinite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);

        internal static StageResult Stage(PyDict res, string key) => (StageResult)res[key]!;

        /// <summary>A list of row dicts (List&lt;PyDict&gt;, List&lt;object&gt;, ...) as List&lt;PyDict&gt;.</summary>
        internal static List<PyDict> Rows(object? o)
        {
            if (o is List<PyDict> l) return l;
            var outl = new List<PyDict>();
            if (o == null) return outl;
            foreach (var x in (IEnumerable)o) outl.Add((PyDict)x!);
            return outl;
        }

        /// <summary>The values of a dict of row lists (label -> rows), in order.</summary>
        internal static List<List<PyDict>> RowLists(object? o) => Items(o).Select(kv => Rows(kv.Value)).ToList();

        /// <summary>(key, value) pairs of a PyDict or any dictionary, in its order.</summary>
        internal static IEnumerable<KeyValuePair<string, object?>> Items(object? o)
        {
            switch (o)
            {
                case null: yield break;
                case PyDict pd:
                    foreach (var kv in pd) yield return kv;
                    yield break;
                case IDictionary d:
                    foreach (DictionaryEntry e in d) yield return new KeyValuePair<string, object?>(Convert.ToString(e.Key, System.Globalization.CultureInfo.InvariantCulture)!, e.Value);
                    yield break;
                case IEnumerable e2:
                    foreach (var x in e2)
                    {
                        // IEnumerable<KeyValuePair<string, T>>
                        var t = x!.GetType();
                        var k = t.GetProperty("Key")!.GetValue(x);
                        var v = t.GetProperty("Value")!.GetValue(x);
                        yield return new KeyValuePair<string, object?>((string)k!, v);
                    }
                    yield break;
                default: throw new PyTypeError($"'{Py.PyTypeName(o)}' object has no attribute 'items'");
            }
        }

        internal static IEnumerable<object?> Values(object? o) => Items(o).Select(kv => kv.Value);

        /// <summary>sorted({...}) of strings (Python sorts by code point).</summary>
        static List<string> SortedSet(IEnumerable<string> xs) => xs.Distinct().OrderBy(x => x, StringComparer.Ordinal).ToList();

        internal static bool HasProfile(object? profile) => profile != null && Py.Truthy(profile);

        /// <summary>A drape profile [(x, y), ...] as a list of pairs.</summary>
        internal static List<(double, double)> Pairs(object? profile)
        {
            var outl = new List<(double, double)>();
            if (profile == null) return outl;
            foreach (var p in (IEnumerable)profile)
            {
                switch (p)
                {
                    case ValueTuple<double, double> t: outl.Add(t); break;
                    case double[] a: outl.Add((a[0], a[1])); break;
                    case IList l: outl.Add((Py.ToDouble(l[0]), Py.ToDouble(l[1]))); break;
                    default:
                        var ty = p!.GetType();
                        var fx = ty.GetProperty("X") ?? ty.GetProperty("Item1");
                        var fy = ty.GetProperty("Y") ?? ty.GetProperty("Item2");
                        outl.Add((Py.ToDouble(fx!.GetValue(p)), Py.ToDouble(fy!.GetValue(p))));
                        break;
                }
            }
            return outl;
        }
    }
}
