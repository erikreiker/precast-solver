// Port of dt_solver/products/results.py.
// Result presentation shared by the GUI, the report and scripts: every pass/fail check with its
// utilization (demand / capacity), the governing check, and the product highlights (the few numbers a
// designer of that product looks at first).
using System;
using System.Collections.Generic;
using System.Linq;
using PrecastSolver.Checks;

namespace PrecastSolver.Products
{
    public static class Results
    {
        public static readonly string[] Stages = { "transfer", "stripping", "transportation", "erection", "construction" };

        static bool IsFinite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);

        /// <summary>a / b if b else None (None also when a is None: TypeError)</summary>
        static object? Ratio(object? a, object? b)
        {
            if (!Py.Truthy(b)) return null;
            if (a == null || !(Py.IsNumber(a) || a is bool)) return null;
            return Py.ToDouble(a) / Py.ToDouble(b);
        }

        /// <summary>Python `x or 0.0` for a number / None.</summary>
        static double Or0(object? x) => Py.Truthy(x) ? Py.ToDouble(x) : 0.0;

        static PyDict Row(string name, object? ok, object? detail, object? util = null, string group = "member", string? status = null,
                          string? stage = null, object? required = null, string? utilLabel = null)
        {
            if (util != null && !((Py.IsNumber(util) || util is bool) && IsFinite(Py.ToDouble(util))))
                util = null;
            bool okb = Py.Truthy(ok);
            return PyDict.Of("name", name, "ok", okb, "detail", detail, "util", util, "group", group,
                             "status", !string.IsNullOrEmpty(status) ? status : (okb ? "pass" : "fail"), "stage", stage, "required", required,
                             "util_label", utilLabel);
        }

        /// <summary>Deflection with its direction: 0.23 in down / up.</summary>
        public static string Defl(double v) =>
            Math.Abs(v) >= 0.005 ? $"{Py.F(Math.Abs(v), ".2f")} in {(v < 0 ? "down" : "up")}" : "0.00 in";

        static StageResult Stage(PyDict res, string key) => (StageResult)res[key]!;

        static List<PyDict> StrengthAll(PyDict res) =>
            ProductInterop.RowLists(Stage(res, "inplace").Strength).SelectMany(rr => rr).ToList();

        /// <summary>Rows of one dt_solver.checks module. Modules return (name, ok, detail) tuples; a CheckRow (tuple
        /// subclass) or a dict also carries util / status / required.</summary>
        public static List<PyDict> ExtraRows(PyDict res, string name, ICheckModule mod)
        {
            var out_ = new List<PyDict>();
            var extras = (PyDict)res["extras"]!;
            foreach (object row in mod.Checks((PyDict)extras[name]!))
            {
                var d = ProductInterop.RowFields(row, out _);
                var st = d.Get("status") as string;
                if (st == "required" && !Py.Truthy(d.Get("ok", true)))
                    st = null;
                var r = Row(Py.Str(d.Get("name", name)), d.Get("ok", true), d.Get("detail", ""), d.Get("util"), name,
                            status: st, required: d.Get("required"));
                r["group_title"] = ProductInterop.TitleOf(mod, name);
                out_.Add(r);
            }
            return out_;
        }

        /// <summary>Largest As required / As provided along a stage (tension carried by bonded reinforcement).</summary>
        static double? BondedUtil(StageResult st)
        {
            var us = st.Points.Where(p => p.D("As_req", 0) > 0 && p.D("As_prov", 0) > 0)
                              .Select(p => p.D("As_req") / p.D("As_prov")).ToList();
            return us.Count > 0 ? Py.Max(us) : (double?)null;
        }

        /// <summary>Every check of a run as dicts {name, ok, detail, util, group, status, required}, in the solver's
        /// order. status: pass | fail | required (a design requirement: reinforcement to provide) | info.
        /// Rows from dt_solver.checks modules carry group = the module name.</summary>
        public static List<PyDict> CheckRows(PyDict res, DoubleTee? dt = null)
        {
            var @base = new PyDict();
            foreach (var kv in res) if (kv.Key != "extras") @base[kv.Key] = kv.Value;
            var s = Stage(res, "inplace").Summary;
            var strength = StrengthAll(res);
            var out_ = new List<PyDict>();
            foreach (var row in Solver.Checks(@base))
            {
                string name = row.Name; bool ok = row.Ok; string detail = row.Detail;
                // Solver CheckRow rows may carry their own status ("required") and required items.
                object? util = null; string? status = row.Status; string? label = null; object? reqd = row.Required;
                string? stage = Stages.FirstOrDefault(k => name.StartsWith(k + " ", StringComparison.Ordinal));
                if (stage != null)
                {
                    var r = Stage(res, stage).Summary;
                    if (name.EndsWith("tension", StringComparison.Ordinal))
                    {
                        util = Ratio(r["max_tension_psi"], r["tension_limit_psi"]);
                        label = "stress / limit";
                        if (util != null && Py.ToDouble(util) > 1 && ok)   // bonded reinforcement carries the tension
                        {
                            util = BondedUtil(Stage(res, stage)); label = "bonded As required / provided";
                        }
                    }
                    else
                    {
                        util = Ratio(r["max_compression_psi"], r["compression_limit_psi"]); label = "stress / limit";
                    }
                }
                else if (name == "flexure")
                {
                    util = s["flexure_util"]; label = "Mu / φMn";
                    detail = $"Mu {Py.F(s.D("Mu_max") / 12000, ".1f")} / φMn {Py.F(s.D("phiMn_at_util") / 12000, ".1f")} kip-ft";
                }
                else if (name == "1.2 Mcr")
                {
                    util = Ratio(1.2 * s.D("Mcr_mid"), s["phiMn_mid"]); label = "1.2 Mcr / φMn";
                    detail = $"1.2 Mcr {Py.F(1.2 * s.D("Mcr_mid") / 12000, ".1f")} / φMn {Py.F(s.D("phiMn_mid") / 12000, ".1f")} kip-ft (midspan)";
                    if (ok && Py.Truthy(util) && Py.ToDouble(util) > 1)
                    {
                        util = null; status = "pass";
                        detail += "; not required: φMn >= 2 Mu and Vu <= φVn";
                    }
                }
                else if (name == "shear section")
                {
                    var cand = strength.Where(rr => Py.Truthy(rr.Get("Vs_max"))).Select(rr => (q: rr.D("Vs_req") / rr.D("Vs_max"), rr)).ToList();
                    PyDict? worstRow = null; double? worstQ = null;
                    if (cand.Count > 0) { var w = Solver.NearMax(cand, c => c.q); worstQ = w.q; worstRow = w.rr; }
                    util = worstQ; label = "Vs required / 8√f'c bw d";
                    if (worstRow != null)
                        detail = $"Vs req {Py.F(worstRow.D("Vs_req") / 1000, ".1f")} / max {Py.F(worstRow.D("Vs_max") / 1000, ".1f")} kip " +
                                 $"(ACI 22.5.1.2) at x/L {Py.F(worstRow.D("xr"), ".3f")}";
                }
                else if (name.StartsWith("shear (stirrups", StringComparison.Ordinal))
                {
                    util = s["shear_util"]; label = "Vu / φVn";
                    detail = $"Vu/φVn {Py.F(s.D("shear_util"), ".3f")} with the stirrups provided";
                }
                else if (name == "minimum shear reinforcement")
                {
                    var need = strength.Where(rr => rr.D("Av_min_per_in", 0) > 0)
                                       .Select(rr => (a: rr.D("Av_min_per_in"), p: rr.D("Av_prov_per_in"), x: rr.D("xr"))).ToList();
                    if (need.Count > 0)
                    {
                        var worst = Py.MaxBy(need, q => q.p > 0 ? q.a / q.p : double.PositiveInfinity);
                        util = worst.p > 0 ? worst.a / worst.p : (object?)null;
                        label = "Av,min / Av provided";
                        detail = worst.p > 0
                            ? $"Av,min {Py.F(worst.a * 12, ".3f")} / provided {Py.F(worst.p * 12, ".3f")} in²/ft at x/L {Py.F(worst.x, ".3f")} (ACI 9.6.3)"
                            : $"no stirrups where Av,min {Py.F(worst.a * 12, ".3f")} in²/ft is required " +
                              $"(x/L {Py.F(worst.x, ".3f")}, ACI 9.6.3)";
                    }
                    else
                    {
                        util = 0.0; label = "Av,min / Av provided";
                    }
                }
                else if (name.StartsWith("shear + torsion section", StringComparison.Ordinal))
                {
                    var r_ = s.Get("torsion_section_ratio");
                    util = r_ != null && Py.ToDouble(r_) < 99 ? r_ : null;
                    label = name.Contains("ACI") ? "section limit ratio" : "Tu / φTn,max";
                }
                else if (name.StartsWith("shear at thin-webbed dap", StringComparison.Ordinal))
                {
                    util = s.Get("dap_zone_util"); label = "Vs required / Vs provided";
                    if (util != null && Py.ToDouble(util) >= 99)
                    {
                        util = null;
                        detail = $"no stirrups in the dap zone: Vs {Py.F(s.D("dap_zone_Vs_req") / 1000, ".1f")} kip must be carried by stirrups";
                    }
                }
                else if (name.StartsWith("crack control", StringComparison.Ordinal))
                {
                    status = "info";
                    var sp = s.Get("crack_spacing_max_in");
                    if (Py.Truthy(s.Get("crack_control_required")) && sp != null)
                    {
                        status = "required"; reqd = PyDict.Of("bonded steel spacing max (in)", sp);
                    }
                }
                else if (name == "service class")
                {
                    if (Py.Str(s["service_class"]) == "C")
                    {
                        util = Ratio(s.Get("delta_fps_psi", 0.0), 36000.0); label = "Δfps / 36 ksi (Class C)";
                    }
                    else
                    {
                        util = Ratio(Math.Max(s.D("ft_psi"), 0.0), s["class_t_limit_psi"]); label = "ft / Class T limit";
                    }
                    if (s.Has("service_class_from") && Py.Str(s["service_class_from"]) == "topping")
                    {
                        // the class comes from the composite topping's tension, against its own limits (README 33)
                        if (Py.Str(s["service_class"]) != "C")
                            util = Ratio(Math.Max(s.D("service_class_ft_psi"), 0.0), s["service_class_t_limit_psi"]);
                        detail += $" (ft {Py.F(s.D("service_class_ft_psi"), ".0f")} psi in the topping; "
                                  + $"U ≤ {Py.F(s.D("service_class_u_limit_psi"), ".0f")}, T ≤ {Py.F(s.D("service_class_t_limit_psi"), ".0f")})";
                    }
                    else
                        detail += $" (ft {Py.F(s.D("ft_psi"), ".0f")} psi; U ≤ {Py.F(s.D("class_u_limit_psi"), ".0f")}, T ≤ {Py.F(s.D("class_t_limit_psi"), ".0f")})";
                }
                else if (name == "compression")
                {
                    util = Math.Max(Or0(Ratio(s["fc_total_psi"], s["fc_total_limit_psi"])),
                                    Or0(Ratio(s["fc_sust_psi"], s["fc_sust_limit_psi"])));
                    label = "stress / limit";
                }
                else if (name == "topping compression")
                {
                    util = Math.Max(Or0(Ratio(s["topping_fc_total_psi"], s["topping_fc_total_limit_psi"])),
                                    Or0(Ratio(s["topping_fc_sust_psi"], s["topping_fc_sust_limit_psi"])));
                    label = "stress / limit";
                }
                else if (name == "live deflection")
                {
                    util = s.Get("defl_live_ratio"); label = "deflection / allowable";
                    detail = $"{Defl(s.D("defl_live_in"))} (allow {Py.F(s.D("defl_live_allow_in"), ".2f")} in)";
                }
                else if (name == "total deflection")
                {
                    util = s.Get("defl_total_ratio"); label = "deflection / allowable";
                    double worst = Or0(util) * s.D("defl_total_allow_in");
                    double down = Math.Abs(s.D("defl_total_in"));
                    double v = Math.Abs(down - worst) < 0.01 || down >= worst ? -down : worst;
                    detail = $"{Defl(v)} (allow {Py.F(s.D("defl_total_allow_in"), ".2f")} in{(v > 0 ? ", net camber" : "")})";
                }
                out_.Add(Row(name, ok, detail, util, stage != null ? "stage" : "member", status, stage, required: reqd,
                             utilLabel: label));
            }
            if (!s.Has("av_min_ok"))
            {
                // no stirrups provided: Vu/phiVc above 1 means stirrups are required (a design requirement)
                double u = s.D("shear_util");
                double need = (strength.Count > 0 ? Py.Max(strength.Select(rr => Math.Max(rr.D("Av_req_per_in", 0.0), rr.D("Av_min_per_in", 0.0)))) : 0.0) * 12;
                if (u > 1 || need > 0)
                    out_.Add(Row("shear (concrete)", true, $"Vu/φVc {Py.F(u, ".3f")} - stirrups required: Av/s {Py.F(need, ".3f")} in²/ft"
                                 + (u > 1 ? $", Vs {Py.F(s.D("Vs_req_max") / 1000, ".1f")} kip" : " (minimum, ACI 9.6.3)"),
                                 u, status: "required", required: PyDict.Of("Av/s (in²/ft)", need), utilLabel: "Vu / φVc"));
                else
                    out_.Add(Row("shear (concrete)", true, $"Vu/φVc {Py.F(u, ".3f")} - no stirrups required", u,
                                 utilLabel: "Vu / φVc"));
            }
            double at = MaxOr(strength.Select(rr => rr.D("At_s_req", 0.0))) * 12;
            double al = MaxOr(strength.Select(rr => rr.D("Al_req", 0.0)));
            double asv = MaxOr(strength.Where(rr => Py.Truthy(rr.Get("torsion_region"))).Select(rr => Or0(rr.Get("Asv_s")))) * 12;
            if (at > 1e-9 || al > 1e-9 || asv > 1e-9)
            {
                double tu = MaxOr(strength.Select(rr => Math.Abs(rr.D("Tu", 0.0))));
                var req = new PyDict();
                bool slender = dt != null ? dt.Criteria.TorsionMethod == "Slender" : asv > 1e-9;
                if (slender)
                {
                    if (asv > 1e-9)
                        req["Asv/s inside-face web steel (in²/ft)"] = asv;
                }
                else if (at > 1e-9)
                {
                    req["At/s closed ties (in²/ft per leg)"] = at;
                    double avt = MaxOr(strength.Select(rr => Math.Max(rr.D("Av_req_per_in", 0.0), rr.D("Av_min_per_in", 0.0)) + 2 * rr.D("At_s_req", 0.0))) * 12;
                    req["(Av + 2At)/s total closed stirrups (in²/ft)"] = avt;
                }
                if (al > 1e-9)
                    req["Aℓ longitudinal (in²)"] = al;
                out_.Add(Row("torsion reinforcement", true,
                             $"Tu {Py.F(tu / 12000, ".1f")} kip-ft: " + string.Join(", ", req.Select(kv => $"{kv.Key} {Py.F(kv.Value, ".3f")}"))
                             + (slender ? " (slender spandrel, PCI)" : " (Av/s of the shear check excludes torsion)")
                             + "; not modelled as provided: detail them", null, status: "required", required: req));
            }
            var extras = res.Get("extras") as PyDict ?? new PyDict();
            foreach (var (name, mod) in ProductInterop.Modules())
                if (extras.Has(name))
                    out_.AddRange(ExtraRows(res, name, mod));
            return out_;
        }

        /// <summary>max(xs, default=0.0)</summary>
        static double MaxOr(IEnumerable<double> xs, double dflt = 0.0)
        {
            var l = xs.ToList();
            return l.Count > 0 ? Py.Max(l) : dflt;
        }

        /// <summary>Reinforcement the design needs but the inputs do not provide: [{"check", "required": {..}, "detail"}].</summary>
        public static List<PyDict> Requirements(List<PyDict> rows) =>
            rows.Where(r => (r["status"] as string) == "required")
                .Select(r => PyDict.Of("check", r["name"], "required", Py.Truthy(r["required"]) ? r["required"] : new PyDict(),
                                       "detail", r["detail"], "group", r.Get("group_title"))).ToList();

        public static string Verdict(List<PyDict> rows)
        {
            if (rows.Any(r => !Py.Truthy(r["ok"])))
                return "fail";
            return rows.Any(r => (r["status"] as string) == "required") ? "required" : "pass";
        }

        /// <summary>The check that governs: the failing check with the highest utilization (failures without a number
        /// after those with one), else the highest utilization.</summary>
        public static PyDict? Governing(List<PyDict> rows)
        {
            var scored = rows.Where(r => { var st = r["status"] as string; return st != "info" && st != "required"; }).ToList();
            var fails = scored.Where(r => !Py.Truthy(r["ok"])).ToList();
            var pool = fails.Count > 0 ? fails : scored.Where(r => r["util"] != null).ToList();
            if (pool.Count == 0)
                return null;
            PyDict? best = null; bool bHas = false; double bU = 0;
            foreach (var r in pool)   // max(pool, key=(util is not None, util or 0.0)): first of equals kept
            {
                bool has = r["util"] != null; double u = has ? Py.ToDouble(r["util"]) : 0.0;
                if (best == null || (has && !bHas) || (has == bHas && u > bU)) { best = r; bHas = has; bU = u; }
            }
            return best;
        }

        // ---------------------------------------------------------------- highlights

        static PyDict Hl(string key, string label, object? value, string detail = "", string status = "info", object? util = null) =>
            PyDict.Of("key", key, "label", label, "value", value, "detail", detail, "status", status, "util", util);

        static (PyDict? Row, string Title)? ExtraGoverning(PyDict res, string name)
        {
            var extras = res.Get("extras") as PyDict ?? new PyDict();
            if (!extras.Has(name))
                return null;
            ICheckModule mod;
            try { mod = ProductInterop.Module(name); }
            catch (PyKeyError) { return null; }
            var rows = ExtraRows(res, name, mod);
            return (Governing(rows), ProductInterop.TitleOf(mod, name));
        }

        public static readonly PyDict ExtraTitles = PyDict.Of("dap", "Dapped ends", "bearing", "Bearing", "shortening", "Volume change");

        /// <summary>One highlight card (dict) or None when it does not apply.</summary>
        public static PyDict? Highlight(string key, DoubleTee dt, DoubleTeeSolver solver, PyDict res)
        {
            var s = Stage(res, "inplace").Summary;
            double pf = solver.PerFoot;
            if (key == "flexure")
            {
                double u = s.D("flexure_util");
                return Hl(key, "Flexure Mu / φMn", Py.F(u, ".2f"),
                          $"Mu {Py.F(s.D("Mu_max") / 12000, ".0f")} / φMn {Py.F(s.D("phiMn_at_util") / 12000, ".0f")} kip-ft"
                          + (pf != 1 ? " (whole slab)" : ""), u <= 1 ? "pass" : "fail", s["flexure_util"]);
            }
            if (key == "shear")
            {
                double u = s.D("shear_util");
                var rows = StrengthAll(res);
                bool prov = rows.Any(r => Py.Truthy(r["Av_prov_per_in"]));
                if (prov)
                    return Hl(key, "Shear Vu / φVn", Py.F(u, ".2f"), "with the stirrups provided", u <= 1 ? "pass" : "fail", s["shear_util"]);
                double av = Py.Max(rows.Select(r => r.D("Av_req_per_in", 0.0))) * 12;
                double avm = Py.Max(rows.Select(r => r.D("Av_min_per_in", 0.0))) * 12;
                return Hl(key, "Shear Vu / φVc", Py.F(u, ".2f"),
                          u > 1 || av > 0 ? $"stirrups required: Av/s {Py.F(Math.Max(av, avm), ".3f")} in²/ft" : "no stirrups required",
                          u > 1 ? "warn" : "pass", s["shear_util"]);
            }
            if (key == "service")
            {
                var cls = Py.Str(s["service_class"]);
                // the composite topping's tension when the class comes from it (README 33), else the bottom's
                bool top = s.Has("service_class_from") && Py.Str(s["service_class_from"]) == "topping";
                double f_ = top ? s.D("service_class_ft_psi") : s.D("ft_psi");
                object? lu = top ? s["service_class_u_limit_psi"] : s["class_u_limit_psi"];
                object? lt = top ? s["service_class_t_limit_psi"] : s["class_t_limit_psi"];
                return Hl(key, "Service tension", $"Class {cls}",
                          $"{(top ? "topping" : "bottom")} {Py.F(f_, ".0f")} psi (U ≤ {Py.F(lu, ".0f")}, T ≤ {Py.F(lt, ".0f")})",
                          cls == "U" || cls == "T" ? "pass" : (s.D("delta_fps_psi", 0) > 36000 ? "fail" : "warn"),
                          Ratio(Math.Max(f_, 0.0), lt));
            }
            if (key == "camber")
                return Hl(key, "Camber at release", Defl(s.D("release_camber_in")),
                          $"erection {Defl(s.D("erection_camber_in"))}, long-term {Defl(s.D("defl_dead_longterm_in"))}",
                          "info");
            if (key == "live_deflection")
            {
                double d = s.D("defl_live_in");
                var ratioO = s.Get("defl_live_ratio", 0.0);
                double ratio = Py.ToDouble(ratioO);
                double spanN = d != 0 ? dt.Span / Math.Abs(d) : double.PositiveInfinity;
                return Hl(key, "Live deflection", Defl(d),
                          (IsFinite(spanN) ? $"L/{Py.F(spanN, ".0f")}" : "none") + $", allow {Py.F(s.D("defl_live_allow_in"), ".2f")} in",
                          ratio <= 1 ? "pass" : "fail", ratioO);
            }
            if (key == "total_deflection")
            {
                var ratioO = s.Get("defl_total_ratio", 0.0);
                return Hl(key, "Total deflection", Defl(s.D("defl_total_in")), $"allow {Py.F(s.D("defl_total_allow_in"), ".2f")} in",
                          Py.ToDouble(ratioO) <= 1 ? "pass" : "fail", ratioO);
            }
            if (key == "torsion")
            {
                var rows = StrengthAll(res);
                double tu = MaxOr(rows.Select(r => Math.Abs(r.D("Tu", 0.0))));
                bool twoLedges = (dt.Shape?.Kind ?? "") == "inverted tee";
                if (tu <= 0)
                    return Hl(key, "Torsion", "none",
                              "no net torque (loads concentric or balanced)"
                              + (twoLedges && !dt.PatternLive
                                  ? "; live load on one ledge only is not considered: turn on 'Pattern live load' (Loads, More options)" : ""),
                              "info");
                double at = Py.Max(rows.Select(r => r.D("At_s_req", 0.0))) * 12;
                double al = Py.Max(rows.Select(r => r.D("Al_req", 0.0)));
                double asv = MaxOr(rows.Where(r => Py.Truthy(r.Get("torsion_region"))).Select(r => Or0(r.Get("Asv_s")))) * 12;
                string det;
                if (dt.Criteria.TorsionMethod == "Slender")
                    det = $"slender spandrel (PCI): inside-face web steel Asv/s {Py.F(asv, ".3f")} in²/ft, longitudinal Aℓ {Py.F(al, ".2f")} in²";
                else
                {
                    var tm = dt.Criteria.TorsionMethod;
                    var name = tm == "ACI" ? "ACI 318-14 22.7" : tm == "PCI" ? "PCI Zia-Hsu" : tm;
                    det = $"{name}: closed ties At/s {Py.F(at, ".3f")} in²/ft per leg, Aℓ {Py.F(al, ".2f")} in²";
                }
                return Hl(key, "Torsion Tu", $"{Py.F(tu / 12000, ".1f")} kip-ft", det, at > 0 || al > 0 || asv > 0 ? "warn" : "pass");
            }
            if (key == "release")
            {
                var tr = Stage(res, "transfer");
                var r = tr.Summary;
                double ut = Or0(Ratio(r["max_tension_psi"], r["tension_limit_psi"]));
                double uc = Or0(Ratio(r["max_compression_psi"], r["compression_limit_psi"]));
                bool ok = (r.Has("tension_ok") ? Py.Truthy(r["tension_ok"]) : ut <= 1) && uc <= 1;
                bool flat = dt.Shape != null && dt.Shape.CastFlat;
                string note = "";
                if (ut > 1 && Py.Truthy(r.Get("tension_ok")))   // the tension is carried by bonded reinforcement
                {
                    ut = BondedUtil(tr) ?? 0.0;
                    note = $"; tension carried by bonded steel (As {Py.F(r.D("As_req_max"), ".2f")} in² required, util {Py.F(ut, ".2f")})";
                }
                double mx = Math.Max(ut, uc);
                return Hl(key, "Release" + (flat ? " (cast flat)" : ""), Py.F(mx, ".2f"),
                          $"tension {Py.F(r.D("max_tension_psi"), ".0f")} / {Py.F(r.D("tension_limit_psi"), ".0f")}, compression " +
                          $"{Py.F(r.D("max_compression_psi"), ".0f")} / {Py.F(r.D("compression_limit_psi"), ".0f")} psi{note}",
                          ok ? "pass" : "fail", mx);
            }
            if (key == "horizontal_shear")
            {
                if (!solver.HasTopping)
                    return null;
                double v = s.D("vuh_max");
                string tier = v <= 60 ? "smooth, no ties" : v <= 195 ? "roughened + min. ties"
                            : v <= 375 ? "ties per 16.4.4.2(c)" : "shear friction";
                return Hl(key, "Horizontal shear", $"{Py.F(v, ".0f")} psi", tier, v <= 375 ? "pass" : "fail", v / 375.0);
            }
            if (ExtraTitles.Has(key))
            {
                var title = (string)ExtraTitles[key]!;
                if (!ProductInterop.Modules().Any(m => m.Name == key))
                    return null;          // check module not installed
                var g = ExtraGoverning(res, key);
                var extras = res.Get("extras") as PyDict ?? new PyDict();
                if (g == null || g.Value.Row == null)
                {
                    if (extras.Has(key))
                        return Hl(key, title, "done", "see the results tab", "info");
                    return Hl(key, title, "not checked", $"turn on '{title}' in the inputs", "off");
                }
                var row = g.Value.Row;
                var rows = ExtraRows(res, key, ProductInterop.Module(key));
                bool req = rows.Any(r => (r["status"] as string) == "required");
                var util = row["util"];
                var detail = Py.Str(row["detail"]);
                return Hl(key, title, util != null ? Py.F(Py.ToDouble(util), ".2f") : (Py.Truthy(row["ok"]) ? "ok" : "FAIL"),
                          Py.Str(row["name"]) + (Py.Truthy(row["detail"]) ? ": " + detail : ""),
                          !Py.Truthy(row["ok"]) ? "fail" : (req ? "warn" : "pass"), util);
            }
            if (key == "per_foot")
            {
                if (pf == 1)
                    return null;
                return Hl(key, "Per foot of width", $"× {Py.F(pf, ".4f")}",
                          $"Mu {Py.F(s.D("Mu_max") / 12000 * pf, ".1f")}, φMn {Py.F(s.D("phiMn_mid") / 12000 * pf, ".1f")} kip-ft/ft", "info");
            }
            if (key == "prestress")
            {
                var combos = Stage(res, "inplace").Combos;
                var mid = ProductInterop.Rows(combos[combos.Keys.First()]);
                var m = Py.MinBy(mid, r => Math.Abs(r.D("xr") - 0.5));
                return Hl(key, "Prestress at midspan", $"{Py.F(m.D("P") / 1000, ".0f")} kip",
                          $"fse {Py.F(m.D("fse") / 1000, ".1f")} ksi, total loss {Py.F((m.Has("loss_ratio") ? m.D("loss_ratio") : m.D("loss_TL") / solver.Fpj()) * 100, ".1f")}%", "info");
            }
            return null;
        }

        static readonly string[] HlStrength = { "flexure", "shear", "torsion", "release", "horizontal_shear", "dap", "bearing" };
        static readonly string[] HlService = { "service", "camber", "live_deflection", "total_deflection", "shortening", "prestress", "per_foot" };

        /// <summary>Failing first, then strength, then service; checks not turned on last.</summary>
        public static List<PyDict> OrderHighlights(List<PyDict> hls)
        {
            int Rank(PyDict h)
            {
                var st = h["status"] as string;
                return st == "fail" ? 0 : st == "off" ? 3 : HlStrength.Contains(h["key"] as string) ? 1 : 2;
            }
            return hls.OrderBy(Rank).ToList();   // stable, as Python's sorted
        }

        /// <summary>Everything the GUI / scripts show first: verdict (pass | required | fail), governing check,
        /// reinforcement required, highlights, check rows.</summary>
        public static PyDict Summarize(Product? product, DoubleTee dt, DoubleTeeSolver solver, PyDict res)
        {
            var rows = CheckRows(res, dt);
            var v = Verdict(rows);
            return PyDict.Of("pass", v != "fail", "verdict", v, "governing", Governing(rows),
                             "checks", rows.Cast<object?>().ToList(),
                             "required", Requirements(rows).Cast<object?>().ToList(),
                             "highlights", product != null
                                 ? OrderHighlights(product.Highlights(dt, solver, res)).Cast<object?>().ToList()
                                 : new List<object?>());
        }
    }
}
