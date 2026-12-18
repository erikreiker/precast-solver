// Port of dt_solver/solver.py: DoubleTeeSolver.inplace and its helpers (_shear_checks, _crack_control,
// _hs_context, _horizontal_shear, _service_summary, _strength_summary, _hs_summary, _beyond_critical).
// Line-by-line translation; see csharp/PORTING.md.
using System;
using System.Collections.Generic;
using System.Linq;
using static PrecastSolver.SolverB;

namespace PrecastSolver
{
    public partial class DoubleTeeSolver
    {
        public StageResult Inplace()
        {
            var dt = Dt;
            var c = C;
            var beam = BeamFor("inplace");
            var psRel = PrestressState("transfer", BeamFor("transfer"));
            var ps = PrestressState("inplace", beam);
            PsInplace = ps;
            var con = dt.Concrete;
            double fc = con.Fc;
            double lam = con.LightweightLambda;
            double sqfc = Math.Sqrt(fc);
            var cases = new[] { "SW", "Dt", "Dnc", "Dc" }.Concat(LiveCases).ToList();
            var loads = new Dictionary<string, Loading>();
            foreach (var k in cases) loads[k] = CaseLoading(k);
            var VM = new Dictionary<string, List<(double V, double M)>>();
            foreach (var k in cases)
            {
                var l = new List<(double V, double M)>();
                foreach (var r in Xr) { var vm = beam.VM(loads[k], r * L, Side(r * L)); l.Add((vm.Item1, vm.Item2)); }
                VM[k] = l;
            }
            var ncCases = new[] { "SW", "Dt", "Dnc" };
            var cCases = new[] { "Dc" }.Concat(LiveCases).ToList();

            var res = new StageResult("inplace", new List<PyDict>());
            // ---- service combinations
            PsService = new Dictionary<string, List<PyDict>>();
            foreach (var combo in Combos("service"))
            {
                var rows = new List<PyDict>();
                var psc = RegainStates(ps, combo, VM);   // live-load regain (README item 42), else ps
                PsService[combo.Label] = psc;
                for (int i = 0; i < Xr.Count; i++)
                {
                    double r = Xr[i];
                    var st = psc[i];
                    Func<string, double> f = k => ComboFactor(combo, k);
                    double Mnc = 0; foreach (var k in ncCases) Mnc += f(k) * VM[k][i].M;
                    double Mc = 0; foreach (var k in cCases) Mc += f(k) * VM[k][i].M;
                    double Msc = 0; foreach (var k in Sustained) Msc += f(k) * VM[k][i].M;
                    double V = 0; foreach (var k in cases) V += f(k) * VM[k][i].V;
                    var (fb, ft, ftt) = Stresses(st.D("x"), st.D("P"), st.D("ycg"), Mnc, Mc, true);
                    var (fbs, fts, ftts) = Stresses(st.D("x"), st.D("P"), st.D("ycg"), Mnc, Msc, true);
                    var row = new PyDict
                    {
                        ["x"] = st["x"], ["xr"] = r, ["M"] = Mnc + Mc, ["M_nc"] = Mnc, ["V"] = V, ["P"] = st["P"], ["fse"] = st["fse"],
                    };
                    foreach (var kv in (PyDict)st["losses"]!) row["loss_" + kv.Key] = kv.Value;
                    row["f_bot"] = fb; row["f_top"] = ft; row["f_top_topping"] = ftt; row["f_bot_sustained"] = fbs;
                    row["tension"] = Py.Max(0.0, fb, ft); row["tension_bottom"] = Py.Max(0.0, fb);
                    row["comp_total"] = Py.Max(0.0, -ft, -fb);
                    row["comp_sustained"] = Py.Max(0.0, -fts, -fbs);
                    row["topping_comp_total"] = Py.Max(0.0, -ftt); row["topping_comp_sustained"] = Py.Max(0.0, -ftts);
                    // tension at the top of the topping (a hogging composite moment; README 33)
                    row["topping_tension"] = Py.Max(0.0, ftt);
                    rows.Add(row);
                }
                res.Combos[combo.Label] = rows;
            }
            // ---- strength combinations (torsion: torque diagram from eccentric loads, both ends restrained;
            // torque on an overhang beyond a bearing goes to that bearing in full, as Eriksson)
            var torques = new Dictionary<string, Loading>();
            foreach (var k in cases) torques[k] = CaseTorque(k);
            var tqKeys = new List<string>();
            var TQ = new Dictionary<string, List<double>>();
            foreach (var k in cases)
            {
                if (!(torques[k].Segments.Count > 0 || torques[k].Points.Count > 0)) continue;
                tqKeys.Add(k);
                TQ[k] = Xr.Select(r => beam.Torque(torques[k], r * L, Side(r * L))).ToList();
            }
            var strength = new PyDict();
            foreach (var combo in Combos("strength"))
            {
                var rows = new List<PyDict>();
                for (int i = 0; i < Xr.Count; i++)
                {
                    double r = Xr[i];
                    Func<string, double> f = k => ComboFactor(combo, k);
                    // Python 3.12+ sum() of floats (compensated, PySumFloats): the ends of a symmetric member then carry
                    // the same round-off as the Python, which decides ties such as the torsion section's governing x/L
                    double Mu = PySumFloats(cases.Select(k => f(k) * VM[k][i].M));
                    double Vu = PySumFloats(cases.Select(k => f(k) * VM[k][i].V));
                    double Tu = PySumFloats(tqKeys.Select(k => f(k) * TQ[k][i]));
                    // shear from the loads applied to the composite section (horizontal-shear demand option)
                    double Vu_c = PySumFloats(cases.Where(k => !ncCases.Contains(k)).Select(k => f(k) * VM[k][i].V));
                    double Md = PySumFloats(DeadCases.Select(k => VM[k][i].M));
                    double Vd = PySumFloats(DeadCases.Select(k => VM[k][i].V));
                    rows.Add(new PyDict
                    {
                        ["x"] = ps[i]["x"], ["xr"] = r, ["Mu"] = Mu, ["Vu"] = Vu, ["Tu"] = Tu, ["Vu_comp"] = Vu_c,
                        ["Md"] = Md, ["Vd"] = Vd,
                    });
                }
                strength[combo.Label] = rows;
            }
            // ---- capacities per point (flexure, shear, horizontal shear, cracking)
            // live-load regain (README item 42): each strength combination's capacities with its own gain (one set per
            // distinct set of regain cases); the capacity reported (res.capacity) is the first combination's, as
            // Eriksson's. Without regain one set, from ps itself
            var strengthCombos = Combos("strength");
            PsStrength = new Dictionary<string, List<PyDict>>();
            foreach (var cb in strengthCombos)
                PsStrength[cb.Label] = RegainStates(ps, cb, VM);
            // PY-NOTE: next(iter(strength.values())) is now taken up front: with no strength combination it raises
            // StopIteration here (before, the TypeError of _strength_summary)
            if (strength.Count == 0)
                throw new PyException("StopIteration", "");
            var firstMoment = Rows(strength.Values.First());

            List<PyDict> Capacities(List<PyDict> pss)
            {
                int jMid = Py.MinBy(Enumerable.Range(0, Xr.Count), j => Math.Abs(Xr[j] - 0.5));
                var fseMid = Dl(pss[jMid]["fse_i"]);
                // the development ramp (ACI 25.4.8.3: fse d / lt, then to fpu at ld) runs on the midspan fse with the
                // stage's lt. With lt_iteration = "eriksson" it is the midspan fse that lt was computed from
                // (Eriksson's second pass, fse_lt = 3000 lt / db), not the stage's final midspan fse, which the
                // second lt moves (README item 34); at the fixed point the two are the same
                if (c.LtIteration == "eriksson")
                    fseMid = Dl(pss[0]["fse_lt"]);
                var rows_ = new List<PyDict>();
                for (int i = 0; i < Xr.Count; i++)
                {
                    var st = pss[i];
                    double x = st.D("x");
                    var (phiMn, fl) = FlexuralCapacity(x, Dl(st["fse_i"]), Dl(st["lt"]), fseMid);
                    var row = new PyDict { ["phiMn"] = phiMn, ["phiMn_pos"] = phiMn };
                    foreach (var kv in fl) row["flex_" + kv.Key] = kv.Value;
                    // hogging (over interior supports, overhangs, applied moments): negative capacity
                    if (strength.Values.Any(rr => Rows(rr)[i].D("Mu") < -1e-6))
                    {
                        var (phiMnN, fn) = FlexuralCapacityNegative(x, Dl(st["fse_i"]), Dl(st["lt"]), fseMid);
                        row["phiMn_neg"] = phiMnN;
                        foreach (var kv in fn) row["neg_" + kv.Key] = kv.Value;
                        // reported capacity follows the sign of the first combination's moment, as Eriksson
                        if (firstMoment[i].D("Mu") < 0)
                            row["phiMn"] = phiMnN;
                    }
                    rows_.Add(row);
                }
                return rows_;
            }

            var byKey = new Dictionary<string, List<PyDict>>();
            CapStrength = new Dictionary<string, List<PyDict>>();
            foreach (var cb in strengthCombos)
            {
                string key = string.Join("\u0001", RegainCases(cb));
                if (!byKey.ContainsKey(key))
                    byKey[key] = Capacities(PsStrength[cb.Label]);
                CapStrength[cb.Label] = byKey[key];
            }
            var cap = strengthCombos.Count > 0 ? CapStrength[strengthCombos[0].Label] : Capacities(RegainStates(ps, null, VM));
            res.Capacity = cap;
            res.Strength = strength;
            ShearChecks(res, ps, VM, beam);
            ServiceSummary(res);
            CrackControl(res, ps);
            StrengthSummary(res);
            res.Deflection = InplaceDeflections(beam, ps, psRel, loads);
            DeflectionSummary(res);
            return res;
        }

        void ShearChecks(StageResult res, List<PyDict> ps, Dictionary<string, List<(double V, double M)>> VM, SimpleBeam beam)
        {
            var dt = Dt;
            var c = C;
            double fc = dt.Concrete.Fc;
            double lam = dt.Concrete.LightweightLambda;
            double sqfc = Math.Sqrt(fc);
            double h = H;
            double t_top = HasTopping ? Hc - H : 0.0;
            double bv = InterfaceWidth();
            // steel grades (README item 43): fyt in Vs, Av and the torsion ties (At/s, the minimum closed ties), fyl in
            // the torsion longitudinal steel Al (ACI 22.7.6.1 / 22.7.5.1; Zia-Hsu's 400 x/fy and 50 bw/fy; the slender
            // spandrel's Al = Asv/s L fyt/fyl), as Eriksson's FyTransverse / FyLongitudinal
            var (fyt, fyl) = ShearSteelFy();
            var preCache = new Dictionary<int, bool>();

            bool PreOk(int idx, PyDict station)
            {
                // ACI's prestressed member at station idx (22.7.6.1.2 theta = 37.5 deg, 9.6.3.3 Av,min (c)): Aps fse
                // >= 0.4 (Aps fpu + As fy), with the strands bonded at x and the flexural-tension bars (lower half;
                // ACI's As) present at x, whole area however little developed, at the bars' own fy (Eriksson: #9 bars
                // from 2 in counted at 2.05 in, not at 1.95 in; 37.5 deg with fy 40, 45 with 60 and 75; README 43).
                if (!preCache.TryGetValue(idx, out bool ok))
                {
                    double x_ = station.D("x");
                    var lts_ = Dl(station["lt"]);
                    double aps_ = 0; for (int j = 0; j < dt.Strands.Count && j < lts_.Count; j++)
                        if (BondFraction(dt.Strands[j], x_, lts_[j]) > 0) aps_ += dt.Strands[j].Area;
                    double As_ = 0; foreach (var b in dt.Bars) if (b.Kind == "rebar" && b.Y < H / 2
                                                                   && b.Start - 1e-9 <= x_ && x_ <= b.End + 1e-9) As_ += b.Area;
                    ok = aps_ * station.D("fse") >= 0.4 * (aps_ * dt.StrandSteel.Fpu + As_ * dt.RebarSteel.Fy);
                    preCache[idx] = ok;
                }
                return ok;
            }
            var (xxy, cores) = TorsionSection();
            if (c.TorsionXxy != null)      // Eriksson XXYCalculationMethod = UserDefined
                xxy = c.TorsionXxy.Value;
            var hsCtx = new Dictionary<string, PyDict>();
            if (HasTopping)
                foreach (var kv in res.Strength) hsCtx[kv.Key] = HsContext(res, Rows(kv.Value));
            // Av,min for horizontal shear uses the mean web width over the precast height (Eriksson's Bw)
            double hgt = H - Geom.Ymin;
            double bw_hs = Geom.ShearAreaAbove(hgt) / hgt;
            foreach (var kvS in res.Strength)
            {
                string label = kvS.Key;
                var rows = Rows(kvS.Value);
                // live-load regain (README item 42): the combination's own prestress states and capacities
                var psc = PsStrength != null && PsStrength.TryGetValue(label, out var pv) ? pv : ps;
                var capl = CapStrength != null && CapStrength.TryGetValue(label, out var cv) ? cv : res.Capacity;
                for (int i = 0; i < rows.Count; i++)
                {
                    var row = rows[i];
                    var st = psc[i];
                    double x = st.D("x");
                    var (nc, cp) = SectionAt(x);
                    var capI = capl[i];
                    // d: depth of the developed strand force below the top of the precast, >= 0.8h (ACI 22.5.2.1)
                    bool hog = row.D("Mu") < -1e-6 && capI.Has("neg_d_tension");
                    double dp;
                    if (hog)   // tension steel near the top, compression face at the bottom of the precast
                    {
                        dp = capI.D("neg_d_tension");
                        if (c.ShearDHogging == "eriksson" && HasTopping)
                            // Eriksson's hogging-zone shear d of a topped member: h + the tension-steel depth from
                            // the compression face (46.4 in on a 40 in inverted tee) -- larger than h, so not
                            // conservative. It takes the depth below the top of the precast as the depth from the
                            // compression face less that of the precast top, which in hogging lies h the other
                            // way. An untopped member keeps max(depth, 0.8h) (README item 5)
                            dp = h + dp;
                    }
                    else
                    {
                        double dpForce = capI.Get<double>("flex_d_tension", capI.Get<double>("flex_dp", 0.0));
                        dp = dpForce != 0 ? dpForce - t_top : 0.0;
                    }
                    double d = Py.Max(dp, 0.8 * h);
                    // bw d: the web area within d of the compression face (the bottom in hogging; Eriksson's BwD
                    // on a hogging double-tee stem, which narrows to the bottom)
                    double bwd = hog ? Geom.ShearAreaBelow(d) : Geom.ShearAreaAbove(d);
                    double bw = bwd / d;
                    double P = st.D("P"), ycgP = st.D("ycg");
                    double e = P != 0 ? nc.Yb - ycgP : 0.0;
                    // Vcw (ACI 22.5.8.3.2): fpc at the centroid of the composite section, from prestress and
                    // the moments resisted by the precast alone
                    double Mnc_d = 0; foreach (var k in new[] { "SW", "Dt", "Dnc" }) Mnc_d += VM[k][i].M;
                    double fpc;
                    if (HasTopping)
                    {
                        double yc = cp.Yb - nc.Yb;
                        fpc = P / nc.A - P * e * yc / nc.I + Mnc_d * yc / nc.I;
                    }
                    else
                        fpc = P / nc.A;
                    // + Vp, the vertical component of draped prestress, where it opposes the shear (at a drape
                    // point the segment just right of x, or Eriksson's by the station's fraction, README 35);
                    // criteria.vp_sign = "magnitude" (.ebf imports): Eriksson's |net Vp| whichever way it acts (README 36)
                    double Vp_net = VerticalPrestress(x, Dl(st["fse_i"]), Dl(st["lt"]), Side(x), xr: row.D("xr"));
                    double Vp = Py.Max(0.0, row.D("Vu") >= 0 ? Vp_net : -Vp_net);
                    if (c.VpSign == "magnitude")
                    {
                        if (Math.Abs(Vp_net) > Vp + 0.5)
                            row["Vp_magnitude_gain"] = Math.Abs(Vp_net) - Vp;
                        Vp = Math.Abs(Vp_net);
                    }
                    double Vcw = (3.5 * lam * sqfc + 0.3 * fpc) * bwd + Vp;
                    // Vci (ACI 22.5.8.3.1)
                    double Vu = Math.Abs(row.D("Vu")), Mu = Math.Abs(row.D("Mu"));
                    double Vd = Math.Abs(row.D("Vd")), Md = Math.Abs(row.D("Md"));
                    double Vi = Py.Max(Vu - Vd, 0.0), Mmax = Py.Max(Mu - Md, 0.0);
                    double fpe = P / nc.A + P * e / nc.Sb;
                    double Mc_d = 0; foreach (var k in Sustained) Mc_d += VM[k][i].M;
                    double Sbc = cp.Sb;
                    double fd = Mnc_d / nc.Sb + Mc_d / Sbc;
                    double Mcre = Sbc * (6 * lam * sqfc + fpe - fd);
                    // Eriksson under a negative dead-load moment: Mcre = (Mcre + Md) - |Md|, i.e. 2 |Md|
                    // below the bottom-fibre value (matched point by point on the 60 ft cantilever tee)
                    if (c.ShearDHogging == "eriksson" && row.D("Md") < 0)
                        Mcre += 2.0 * row.D("Md");
                    // Eriksson keeps the bottom-fibre Mcre (signed dead-load stresses) under hogging too;
                    // the conservative option cracks the top fibre, which is in tension there
                    if (hog && c.ShearDHogging != "eriksson")
                    {
                        double Stc = cp.I / (Hc - cp.Yb);
                        double fpe_t = P / nc.A - P * e / nc.St;          // prestress compression at the top (+)
                        double fd_t = -Mnc_d / nc.St - Mc_d / Stc;        // dead-load tension at the top (+)
                        Mcre = Stc * (6 * lam * sqfc + fpe_t - fd_t);
                    }
                    var u = nc.U;
                    bool vertex = u != null && !HasTopping && P != 0;
                    if (vertex)
                    {
                        // moment beyond the dead-load state that cracks the most tensile vertex at 6 sqrt(f'c)
                        double xcg = StrandXcg(x, Dl(st["lt"]));
                        var s0 = u!.Sigma(P, xcg, ycgP, Mnc_d + Mc_d);
                        var s1 = u.Sigma(P, xcg, ycgP, Mnc_d + Mc_d + 1.0);
                        var cands = s0.Zip(s1, (a, b) => (a, b)).Where(t => t.b - t.a > 1e-15)
                                      .Select(t => (6 * lam * sqfc - t.a) / (t.b - t.a)).ToList();
                        Mcre = cands.Count > 0 ? Py.Min(cands) : Mcre;
                    }
                    double Mcre_aci = Mcre;
                    if (c.VciMcre == "eriksson" && !(hog && c.ShearDHogging != "eriksson"))
                    {
                        // Eriksson Beam: Mcre = |Mcr - |Md||, Mcr the total moment at which the bottom fibre
                        // reaches 6 lam sqrt(f'c). On a topped member the staged Mcr is the precast's own
                        // S_b (6 lam sqrt(f'c) + fpe) once the non-composite dead load alone reaches it (the
                        // composite formula would then fall below it). Where the dead load alone cracks the
                        // bottom fibre ACI's Mcre is negative; Eriksson takes the magnitude (not conservative)
                        if (HasTopping && !vertex)
                            Mcre = Py.Max(Mcre, nc.Sb * (6 * lam * sqfc + fpe) - Math.Abs(row.D("Md")));
                        Mcre = Math.Abs(Mcre);
                    }
                    double Vci_min = 1.7 * lam * sqfc * bwd;
                    // below the dead-load moment (0.9D combinations, |Mu| < |Md|) Eriksson takes the magnitudes
                    // |Vi| / |Mmax|: Vi and Mmax both negative give the dead load's own ratio; with Vu above Vd
                    // (wind near midspan, cantilever patterns) the ratio is still |Vi| / |Mmax| (matched on "DT
                    // 60ft cantilever pattern" and an L-beam probe; it was unbounded before)
                    double Vi_s = Vu - Vd, Mmax_s = Mu - Md;

                    // |Mu| above |Md| with |Vu| below |Vd| (Vi < 0): ACI's Vi is taken as 0; Eriksson takes the
                    // magnitude Vi = | |Vu| - |Vd| | here too (Vu, Vd above are already magnitudes; criteria.vci_vi
                    // = "eriksson", .ebf imports; README items 9 and 12)
                    double vi_pos = c.VciVi == "eriksson" ? Math.Abs(Vi_s) : Vi;

                    double VciOf(double mcre)
                    {
                        double v;
                        if (Mmax > 1e-6)
                            v = 0.6 * lam * sqfc * bwd + Vd + vi_pos * mcre / Mmax;
                        else if (Mmax_s < -1e-6)
                            v = 0.6 * lam * sqfc * bwd + Vd + Math.Abs(Vi_s) * mcre / Math.Abs(Mmax_s);
                        else
                            v = double.PositiveInfinity;
                        return Py.Max(v, Vci_min);
                    }
                    double Vci = VciOf(Mcre);
                    if (vi_pos != Vi && Mmax > 1e-6)
                    {
                        // Eriksson's Vi rule changed Vci here: ACI's Vi = 0 gives 0.6 lam sqrt(f'c) bw d + Vd
                        // (same Mcre; reported in the strength messages, the Vc increase before any torsion
                        // reduction)
                        double Vci_vi0 = Py.Max(0.6 * lam * sqfc * bwd + Vd + Vi * Mcre / Mmax, Vci_min);
                        if (Vci - Vci_vi0 > 1e-9 * Py.Max(Math.Abs(Vci_vi0), 1.0))
                        {
                            row["Vci_vi_aci"] = Vci_vi0;
                            row["Vc_increase_eriksson_vi"] = Py.Min(Vci, Vcw) - Py.Min(Vci_vi0, Vcw);
                        }
                    }
                    if (Mcre != Mcre_aci)
                    {
                        double Vci_aci = VciOf(Mcre_aci);
                        if (Math.Abs(Vci - Vci_aci) > 1e-9 * Py.Max(Math.Abs(Vci_aci), 1.0))
                        {
                            // Eriksson's Mcre rule changed Vci here (reported in the strength messages; the Vc
                            // increase before any torsion reduction)
                            // the value it replaced: ACI's bottom-fibre Mcre, or under a negative dead-load
                            // moment with criteria.shear_d_hogging = "eriksson" that option's Mcre (2 |Md| lower)
                            row["Mcre_aci"] = Mcre_aci;
                            row["Vci_aci"] = Vci_aci;
                            row["Mcre_base"] = c.ShearDHogging == "eriksson" && row.D("Md") < 0 ? "shear_d_hogging" : "aci";
                            row["Vc_increase_eriksson_mcre"] = Py.Min(Vci, Vcw) - Py.Min(Vci_aci, Vcw);
                        }
                    }
                    double Vc = Py.Min(Vci, Vcw);
                    // torsion (PCI Design Handbook, Zia-Hsu): shear and torsion capacities interact when
                    // Tu exceeds the threshold phi 0.5 lam sqrt(f'c) gamma sum(x^2 y)
                    double Tu = Math.Abs(row.D("Tu", 0.0));
                    double gamma = Math.Sqrt(Py.Max(0.0, 1 + 10 * (P / cp.A) / fc));  // fpc on the (composite) section, as Eriksson
                    double Tc_p = 0.8 * lam * sqfc * xxy * (2.5 * gamma - 1.5);
                    double Tmin = c.PhiShear * 0.5 * lam * sqfc * gamma * xxy;
                    double Tc = 0.0;
                    double at_s = 0.0, al = 0.0;
                    if (c.TorsionMethod == "Slender")
                    {
                        // PCI 8th ed. slender spandrel (Lucier et al.): no closed ties, the torque is carried by
                        // out-of-plane bending of the web. Fitted to Eriksson's SlenderSpandrel results:
                        // inner-face vertical steel Asv/s = Tu / (phi fy Dw k L) and longitudinal Al = Asv/s L,
                        // Dw = web width - cover; end region (closer than h to a bearing pad): k = 2.4, L = h -
                        // support location (h when the top tieback sits above 2h/3); beyond: k = 2.76, L = h (a
                        // point changing region with L = h in both changes At/s and Al by 2.76 / 2.4 = 1.15).
                        Tmin = Tc_p = 0.0;
                        double x1 = cores.Count > 0 ? cores[0].Item1 : 1.0;
                        double Dw = x1 + c.TorsionCover;
                        double loc = c.TorsionSupportLocation, s_t = c.TorsionSupportSpacing;
                        // end region: closer than h to the inner edge of a bearing pad (bearing location, the
                        // pad centre, + half that bearing's own pad length; Eriksson, probed on 24 to 40 ft
                        // spandrels, bearings set back 0 to 40 in, unequal pads)
                        double lb2 = dt.BearingLength / 2;
                        bool eri = c.SlenderFlexureRegion == "eriksson";
                        double d_start, d_end;
                        if (eri)
                        {
                            // Eriksson (.ebf imports, README item 10): each bearing's location from the left end
                            // (L - its distance from the right end) as a fraction xb/L, the distance
                            // |x/L - xb/L| L - Lb/2 from the pad's edge on the point's side, compared strictly
                            // with h. In this float form it decides every point exactly h (and 3h) from a pad
                            // edge; the magnitude puts an overhang more than h past its pad's outer edge
                            // outside the end region (not conservative)
                            double rb_s = dt.BearingStart / L, rb_e = (L - dt.BearingEnd) / L;
                            d_start = Math.Abs(row.D("xr") - rb_s) * L - lb2;
                            d_end = Math.Abs(rb_e - row.D("xr")) * L - dt.BearingLengthAtEnd / 2;
                        }
                        else
                        {
                            // default: signed distances past the pads' inner edges (an overhang is end region)
                            d_start = x - (dt.BearingStart + lb2);
                            d_end = (1 - row.D("xr")) * L - dt.BearingEnd - dt.BearingLengthAtEnd / 2;
                        }
                        double L_t, k_t; string region;
                        if (d_start < h || d_end < h)
                        {
                            L_t = loc + s_t > 2 * h / 3 + 1e-9 ? h : h - loc;
                            k_t = 2.4; region = "end";
                        }
                        else
                        {
                            L_t = h; k_t = 2.76; region = "transition";
                        }
                        // criteria.slender_flexure_region = "eriksson" (.ebf imports): Eriksson's flexure region, 3h
                        // or more from the inner edges of both bearing pads, designs no torsion steel
                        // (TorsionDesignRequired False, Ati = Al = 0; README item 10), with the same distances
                        bool flex = eri && d_start >= 3 * h && d_end >= 3 * h;
                        if (flex)
                            region = "flexure";
                        at_s = flex ? 0.0 : Tu / (c.PhiShear * fyt * Dw * k_t * L_t);
                        // the longitudinal steel balances the ties' force: Al fyl = Asv/s L fyt (Eriksson, probed with
                        // rebar fy 40 / 60 / 75 and transverse fy 40 / 60 / 75; README item 43)
                        al = at_s * L_t * fyt / fyl;
                        // maximum torque (Eriksson TuMax, exact on 7 probes): phi 1.13 lam sqrt(f'c) Dw Lc^2,
                        // Lc = h - bottom tieback height when the top tieback is at or below 2h/3 (CheckLine22),
                        // else h
                        bool line22 = loc + s_t <= 2 * h / 3 + 1e-9;
                        double Lc = line22 ? h - loc : h;
                        // lambda_rules = "eriksson" (.ebf imports): no lambda in it (README item 23)
                        double lam_t = c.LambdaRules == "eriksson" ? 1.0 : lam;
                        row["torsion_region"] = region;
                        row["Asv_s"] = at_s;
                        row["torsion_check_line22"] = line22;
                        row["Tn_max_phi"] = c.PhiShear * 1.13 * lam_t * sqfc * Dw * Math.Pow(Lc, 2);
                    }
                    else if (c.TorsionMethod == "ACI")
                    {
                        // ACI 318-14 22.7: threshold on the web (shear) section, thin-walled tube design
                        double Acp = Py.Sum(Geom.Shear.Select(p => Section.PolygonTerms(p).Item1));
                        double Pcp = Py.Sum(Geom.Shear.Select(p => Section.Perimeter(p)));
                        double fpc_t = P / cp.A;
                        double Tth = lam * sqfc * Math.Pow(Acp, 2) / Pcp * Math.Sqrt(1 + fpc_t / (4 * lam * sqfc));
                        Tmin = c.PhiShear * Tth;
                        Tc_p = 0.0;
                        if (cores.Count > 0)
                        {
                            double x1 = cores[0].Item1, y1 = cores[0].Item2;
                            double Aoh = x1 * y1, ph = 2 * (x1 + y1);
                            double Ao = 0.85 * Aoh;
                            double bw_t = x1 + 2 * c.TorsionCover;
                            // not deeper than the precast, as the Zia-Hsu branch below: Eriksson's torsion Bwd is
                            // bw (d - t) up to bw h, which the hogging d of a topped member (h + tension depth,
                            // item 5) passes; it sets the 22.7.7.1 section check and phi Tn,max (TuMax)
                            double d_t = Py.Min(Py.Max(d - t_top, 1e-6), h);
                            // theta = 37.5 deg for prestressed members with Aps fse >= 0.4 (Aps fpu + As fy)
                            // (ACI 22.7.6.1.2), else 45 deg
                            double cot = PreOk(i, st) ? 1 / Math.Tan(37.5 * (Math.PI / 180.0)) : 1.0;
                            // cross-section limit (22.7.7.1, solid section) as a ratio, Eriksson's GeometryLimit
                            double lhs = Py.Hypot(Vu / (bw_t * d_t), Tu * ph / (1.7 * Math.Pow(Aoh, 2)));
                            double rhs = c.PhiShear * (Vc / (bw_t * d_t) + 8 * sqfc);
                            // phi Tn,max: the torque that reaches the 22.7.7.1 limit with this Vu
                            double v_ = Vu / (bw_t * d_t);
                            double Tn_lim = 1.7 * Math.Pow(Aoh, 2) / ph * Math.Sqrt(Py.Max(0.0, Math.Pow(rhs, 2) - Math.Pow(v_, 2)));
                            row["Tth"] = Tth;
                            row["Tcr"] = 4 * Tth;
                            row["torsion_geometry_ratio"] = rhs != 0 ? lhs / rhs : 0.0;
                            row["torsion_min_ft"] = Py.Max(0.75 * sqfc, 50.0) * bw_t / fyt * 12;
                            row["torsion_cot"] = cot;
                            row["Tn_max_phi"] = Tn_lim;
                            // Eriksson's TuMax: the same limit with Ao = 0.85 Aoh in place of Aoh
                            // (0.85^2 lower); reported only, the check uses ACI's Aoh
                            row["Tu_max_eriksson"] = Tn_lim * Math.Pow(0.85, 2);
                            if (Tu > Tmin)
                            {
                                at_s = Tu / (c.PhiShear * 2 * Ao * fyt * cot);
                                al = Py.Max(at_s * ph * fyt / fyl * Math.Pow(cot, 2),
                                            5 * sqfc * Acp / fyl - Py.Max(at_s, 25 * bw_t / fyt) * ph * fyt / fyl);
                            }
                        }
                    }
                    else if (xxy <= 0 && cores.Count > 0)
                    {
                        // Zia-Hsu with a user-defined sum(x^2 y) of 0 (Eriksson's T-Spandrel template): no
                        // concrete torsion or shear strength (Tc = Vc = 0), ties for Tu/phi, Al with Ct -> inf
                        double x1 = cores[0].Item1, y1 = cores[0].Item2;
                        Vci = Vcw = Vc = 0.0;
                        double alpha_t = Py.Min(1.5, 0.66 + 0.33 * y1 / x1);
                        at_s = Tu / c.PhiShear / (alpha_t * x1 * y1 * fyt);
                        double xw = x1 + 2 * c.TorsionCover;
                        double fpc_t = P / cp.A;
                        // fyl in Al, fyt in the ties, as the branch below (README item 43)
                        double two_at = Py.Max(2 * at_s, 50 * xw / fyl * (1 + 12 * fpc_t / fc));
                        al = Py.Max(2 * at_s * (x1 + y1), (400 * xw / fyl - two_at) * (x1 + y1));
                        row["Tn_max_phi"] = 0.0;
                        row["Vn_max_phi"] = 0.0;
                        row["torsion_min_ft"] = 50 * xw / fyt * Math.Pow(gamma, 2) * 12;
                    }
                    else if (Tu > Tmin && Tc_p > 0 && Vu > 0 && Vc > 0 && cores.Count > 0)
                    {
                        double x1 = cores[0].Item1, y1 = cores[0].Item2;
                        // PCI Design Handbook (Zia-Hsu) longitudinal steel, maximum torque and shear (as Eriksson):
                        // Ct = bw d / sum(x^2 y) with d of the precast alone, Kt = gamma (12 - 10 fpc/f'c);
                        // Al = max(2 At (x1+y1)/s, [400 x/fy Tu/(Tu + Vu/(3 Ct)) - 2At/s] (x1+y1)) with 2At/s not
                        // less than 50 bw/fy (1 + 12 fpc/f'c); Tn,max / Vn,max reported times phi
                        double xw = x1 + 2 * c.TorsionCover;
                        double bw_t = xw;
                        // not deeper than the precast: Eriksson's torsion Bwd is bw (d - t) up to bw h, which
                        // the hogging d of a topped member (h + tension depth, item 5) passes
                        double d_t = Py.Min(Py.Max(d - t_top, 1e-6), h);
                        double Ct = bw_t * d_t / xxy;
                        double fpc_t = P / cp.A;
                        double Kt = gamma * (12 - 10 * fpc_t / fc);
                        double Tn_max_phi = (c.PhiShear * Kt * lam * sqfc * xxy / 3
                                             / Math.Sqrt(1 + Math.Pow(Kt * Vu / (30 * Ct * Tu), 2)));
                        if (Tu > Tn_max_phi)
                            row["torsion_section_inadequate"] = true;
                        if (Tu > Tn_max_phi && c.TorsionOverTnmax != "eriksson")
                        {
                            // section too small for the torque: no concrete contribution (Tc = Vc = 0), the
                            // ties take the whole of Tu/phi. Eriksson keeps the reduced Tc and Vc below
                            // (criteria.torsion_over_tnmax = "eriksson", .ebf imports; README item 9)
                            Tc = 0.0; Vci = 0.0; Vcw = 0.0; Vc = 0.0;
                        }
                        else
                        {
                            Tc = Tc_p / Math.Sqrt(1 + Math.Pow(Tc_p * Vu / (Vc * Tu), 2));
                            double k_red = 1 / Math.Sqrt(1 + Math.Pow(Vc * Tu / (Tc_p * Vu), 2));
                            double nVci = Vci * k_red, nVcw = Vcw * k_red, nVc = Vc * k_red;
                            Vci = nVci; Vcw = nVcw; Vc = nVc;
                        }
                        double alpha_t = Py.Min(1.5, 0.66 + 0.33 * y1 / x1);
                        at_s = Py.Max(0.0, Tu / c.PhiShear - Tc) / (alpha_t * x1 * y1 * fyt);
                        double two_at = Py.Max(2 * at_s, 50 * bw_t / fyl * (1 + 12 * fpc_t / fc));
                        al = Py.Max(2 * at_s * (x1 + y1),
                                    (400 * xw / fyl * Tu / (Tu + Vu / (3 * Ct)) - two_at) * (x1 + y1));
                        row["Tn_max_phi"] = Tn_max_phi;
                        row["Vn_max_phi"] = c.PhiShear * 10 * lam * sqfc * bw_t * d_t
                                            / Math.Sqrt(1 + Math.Pow(30 * Ct * Tu / (Kt * Vu), 2));
                        row["torsion_min_ft"] = 50 * bw_t / fyt * Math.Pow(gamma, 2) * 12;
                        row["Ct"] = Ct;
                    }
                    if (c.TorsionMethod != "Slender" && cores.Count == 0 && Tu > Tmin)
                        // torsion design required but the web is too thin for closed ties inside the cover
                        row["torsion_no_core"] = true;
                    double Vs_max = 8 * sqfc * bwd;
                    double av = AvPerIn(x, row.Has("xr") ? Py.ToDouble(row["xr"]) : (double?)null);
                    // criteria.vs_cap = "eriksson" (.ebf imports): Eriksson's Vs = Av fy d / s in phi Vn with no cap;
                    // the 8 sqrt(f'c) bw d section limit (ACI 22.5.1.2) stays on Vs required (README item 38)
                    double Vs = av * fyt * d;
                    if (c.VsCap != "eriksson")
                        Vs = Py.Min(Vs, Vs_max);
                    bool inZone = NoShearZones.Count > 0 && NoShearZones.Any(z => z.Item1 - 1e-6 <= x && x <= z.Item2 + 1e-6);
                    double Vs_zone = Vs;
                    if (inZone)
                    {
                        // no member shear capacity credited here (e.g. thin-webbed dapped end, as Eriksson):
                        // the dap reinforcement carries the shear, Vs required = Vu / phi. phiVn is reported
                        // as 0 (Eriksson); the utilization checks Vu against phi Vs of the stirrups provided
                        Vci = Vcw = Vc = Vs = 0.0;
                    }
                    double phiVn = c.PhiShear * (Vc + Vs);
                    double Vs_req = Py.Max(0.0, Vu / c.PhiShear - Vc);
                    double aps = Py.Sum(dt.Strands.Select(s => s.Area));
                    // ACI 9.6.3.3: the prestressed alternative Aps fpu / (80 fyt d) sqrt(d / bw) only for a member
                    // with Aps fse >= 0.4 (Aps fpu + As fy) at x (as Eriksson's AvMinimum, exact on spandrel
                    // probes either side of it; README item 43)
                    double av_min = d != 0 ? Py.Max(0.75 * sqfc * bw / fyt, 50 * bw / fyt) : 0.0;
                    if (d != 0 && PreOk(i, st))
                        av_min = Py.Min(av_min, aps * dt.StrandSteel.Fpu / (80 * fyt * d) * Math.Sqrt(d / bw));
                    bool needMin = Vu > 0.5 * c.PhiShear * Vc;
                    // horizontal shear (ACI 16.4.4), bv = contact width at the top of the precast
                    var hs = HasTopping ? HorizontalShear(row, d, bw_hs, bv, hsCtx[label]) : new PyDict();
                    object? vuh = hs.Get("vuh", 0.0);
                    foreach (var kv in hs) row[kv.Key] = kv.Value;
                    row["Vci"] = Vci; row["Vcw"] = Vcw; row["Vp"] = Vp; row["Vc"] = Vc; row["phiVn"] = phiVn;
                    row["Vs_req"] = Vs_req;
                    row["Av_req_per_in"] = d != 0 ? Vs_req / (fyt * d) : 0.0;
                    row["Av_min_per_in"] = needMin ? av_min : 0.0;
                    row["Av_prov_per_in"] = av; row["Vs"] = Vs;
                    row["d_shear"] = d; row["bw"] = bw; row["Mcre"] = Mcre; row["fpc"] = fpc; row["vuh"] = vuh;
                    row["Vs_max"] = Vs_max;
                    row["Tu"] = row.Get("Tu", 0.0); row["Tc"] = Tc; row["Tc_prime"] = Tc_p; row["Tmin"] = Tmin;
                    row["At_s_req"] = at_s; row["Al_req"] = al;
                    // phi Tn: torsion strength limit of the section (ACI 22.7.7.1 / Zia-Hsu Tn,max),
                    // None where not defined (slender spandrel, Zia-Hsu without torsion design)
                    row["phiTn"] = row.Get("Tn_max_phi");
                    row["dap_zone"] = inZone;
                    row["shear_util"] = inZone
                        ? (Vs_zone > 0 ? Vu / (c.PhiShear * Vs_zone) : (Vu > 1e-6 ? 99.0 : 0.0))   // 99: none provided (JSON-safe)
                        : (phiVn != 0 ? Vu / phiVn : 0.0);
                }
            }
        }

        /// <summary>Delta fps and crack control along the member for every service combination, as Eriksson
        /// reports them (Service.DeltaFps, Service.CrackControlRequired, Service.MaximumAllowableSpacing):
        ///
        /// - delta fps: strand stress at the strand centroid beyond decompression of the concrete there,
        ///   from the staged no-tension section analysis, wherever the bottom fibre is in tension;
        /// - crack control is required where the point is Class C (bottom tension > class T limit) and
        ///   delta fps exceeds 20 ksi (ACI 24.3.2.2);
        /// - spacing (ACI 24.3.2, Table 24.3.2): min(15(40000/fs) - 2.5 cc, 12(40000/fs)) x 2/3 for
        ///   strands alone, x 5/6 with developed deformed bars in tension at or below the strand centroid
        ///   as well; fs = delta fps (24.3.2.2), cc = clear cover of the steel nearest the bottom face;
        ///   never below 0.
        ///   Its analysis (cracked_prestress = "eriksson") cracks a hogging point from the top (README item 17):
        ///   there the tension face is the top - Class C from the precast's top-fibre tension or a composite
        ///   topping's top tension against its own f'c, the bars at or above the strand centroid, cc to the top face.</summary>
        void CrackControl(StageResult res, List<PyDict> ps)
        {
            var con = Dt.Concrete;
            double lim_t = C.ClassT * LamLimit() * Math.Sqrt(con.Fc);
            double? top_lim_t = null;   // a composite topping's Class T limit (its own f'c; as _summary's, README 33)
            if (HasTopping)
            {
                var tcon = Dt.Topping.Concrete;
                double lam_tp = C.LambdaRules == "eriksson" ? 1.0 : tcon.LightweightLambda;
                top_lim_t = C.ClassT * lam_tp * Math.Sqrt(tcon.Fc);
            }
            bool unsym = Nc.U != null;
            // Eriksson's analysis (cracked_prestress = "eriksson") runs at every point and decides cracking
            // itself on the face its total moment puts in tension: delta fps is reported wherever its
            // uncracked transformed section has tension at the bottom of a sagging point or - top-cracked -
            // at the top of a hogging one, and crack control is checked on that face (README item 17)
            bool own = (C.CrackedPrestress ?? "consistent") == "eriksson";
            bool any_bar = C.CrackControlBars == "any";
            bool near = C.CrackControlCover == "nearest";
            bool signed = C.CrackSpacingNegative == "eriksson";
            double ymin = Geom.Ymin;
            var g = Geom;
            var coverCache = new Dictionary<(double, double, double), double>();
            var noVoids = new List<List<(double, double)>>();

            // Clear cover of a bar or strand at (x0, y0) to the nearest surface of the precast's outline - its
            // solids only: a hollow core's voids are no surface for cc (README 30). Steel in the composite topping:
            // to the nearest surface of the topping (and haunch) alone, its interface with the precast included
            // (Eriksson: probes "PR DT bars topping6 y33 / y37", README 30); else to the bottom face.
            double SurfaceCover(double x0, double y0, double d)
            {
                // PY-NOTE: the cache key rounds x0, y0 to 6 decimals, so two positions closer than that share one
                // cover (harmless in practice); ported as it is
                var key = (Py.Round(x0, 6), Py.Round(y0, 6), d);
                if (!coverCache.TryGetValue(key, out var v))
                {
                    double c0;
                    if (Shapes.InConcrete(g.Solids, g.Voids, x0, y0))
                        c0 = Shapes.SurfaceDistance(g.Solids, noVoids, x0, y0);
                    else if (InTopping(y0) && Shapes.InConcrete(TopPolys, noVoids, x0, y0))
                        c0 = Shapes.SurfaceDistance(TopPolys, noVoids, x0, y0);
                    else
                        c0 = y0 - ymin;
                    v = c0 - d / 2;
                    coverCache[key] = v;
                }
                return v;
            }

            (double spacing, string label, double xr)? worst = null;
            foreach (var kvC in res.Combos)
            {
                string label = kvC.Key;
                var rows = Rows(kvC.Value);
                for (int i = 0; i < rows.Count; i++)
                {
                    var row = rows[i];
                    row["delta_fps"] = 0.0; row["crack_control"] = false; row["crack_spacing_max"] = null; row["Icr"] = null;
                    if ((row.D("f_bot") <= 0 && !own) || unsym || row.D("P") <= 0)
                        continue;
                    // live-load regain (README 42)
                    var st = (PsService != null && PsService.TryGetValue(label, out var pv) ? pv : ps)[i];
                    var (_, dfps, cracked) = CrackedPoint(i, st, row.D("M_nc"), 0.0, row.D("M") - row.D("M_nc"), 0.0,
                                                          top: own);
                    bool top = cracked && LastCrackFace == "top";   // Eriksson's top-cracked hogging point
                    row["delta_fps"] = dfps;
                    row["Icr"] = cracked ? (object?)LastIcr : null;   // transformed I of the cracked section
                    // Class C on the cracked face: the bottom fibre; at a top-cracked point the precast's top fibre
                    // or, on a composite topping, the top of the topping against its own concrete's limit (Eriksson's
                    // point ServiceClass, as its summary class, README 33 / 15; "T-Inverted T top strands overhang
                    // hogging 96")
                    bool class_c;
                    if (top)
                        class_c = row.D("f_top") > lim_t || (
                            top_lim_t != null && (row.Has("f_top_topping") ? row.D("f_top_topping") : 0.0) > top_lim_t.Value);
                    else
                        class_c = row.D("f_bot") > lim_t;
                    if (!class_c || dfps <= 20000.0)
                        continue;   // Class U / T, or delta fps <= 20 ksi (ACI 24.3.2.2): no spacing limit
                    row["crack_control"] = true;
                    double x = st.D("x");
                    // deformed bars (not mesh) in tension, developed at x and in the tension-face layer (at or
                    // below the strand centroid; at or above it on a top-cracked point) combine with the strands
                    // (Table 24.3.2, 5/6); Eriksson (crack_control_bars = "any", .ebf imports; README item 8) takes
                    // every bar and mesh wire in the section at x, in tension or compression, developed or not
                    // (top bars of a cantilever over a sagging span: "PR DT 60ft cantilever x3")
                    List<MildBar> bars;
                    if (any_bar)
                        bars = BarsAt(x).Select(j => Dt.Bars[j]).ToList();
                    else
                        bars = (LastBarStress ?? new List<(MildBar, double)>())
                            .Where(t => t.Item2 > 0 && t.Item1.Kind == "rebar"
                                        && (top ? t.Item1.Y >= st.D("ycg") - 1e-6 : t.Item1.Y <= st.D("ycg") + 1e-6)
                                        && BarDeveloped(t.Item1, x, con.Fc) > 0)
                            .Select(t => t.Item1).ToList();
                    var lts = Dl(st["lt"]);
                    // the strands present at x (not debonded there), at their debond point too (README 30); the
                    // tension-face cover keeps the bonded ones
                    var on = new List<Strand>();
                    if (near)
                    {
                        foreach (var s in Dt.Strands)
                            if (Present(s, x)) on.Add(s);
                    }
                    else
                    {
                        for (int j = 0; j < Dt.Strands.Count && j < lts.Count; j++)
                            if (BondFraction(Dt.Strands[j], x, lts[j]) > 0) on.Add(Dt.Strands[j]);
                    }
                    double fs = dfps;
                    // cc: the clear cover to the tension face of the lowest bonded strand (the highest, to the
                    // precast's top, on a top-cracked point) and of each bar (ACI 24.3.2);
                    // criteria.crack_control_cover = "nearest" (Eriksson Beam, .ebf imports; README item 30): of
                    // every bonded strand and bar to its nearest precast surface, so a bar near a side face or a
                    // ledge strand near the ledge top gives the smaller cc
                    var covers = new List<double>();
                    if (near)
                    {
                        foreach (var s in on) covers.Add(SurfaceCover(s.X, s.YAt(x), s.Diameter));
                        foreach (var b in bars) covers.Add(SurfaceCover(b.X, b.Y, b.Diameter));
                    }
                    else if (top)
                    {
                        Strand? high = on.Count > 0 ? Py.MaxBy(on, s => s.YAt(x)) : null;
                        if (high != null) covers.Add(g.Ymax - high.YAt(x) - high.Diameter / 2);
                        foreach (var b in bars) covers.Add(g.Ymax - b.Y - b.Diameter / 2);
                    }
                    else
                    {
                        Strand? low = on.Count > 0 ? Py.MinBy(on, s => s.YAt(x)) : null;
                        if (low != null) covers.Add(low.YAt(x) - low.Diameter / 2 - ymin);
                        foreach (var b in bars) covers.Add(b.Y - ymin - b.Diameter / 2);
                    }
                    double cc = covers.Count > 0 ? Py.Min(covers) : 0.0;
                    // Table 24.3.2: strands alone 2/3, bars combined with strands 5/6 (fs = delta fps,
                    // 24.3.2.2; cc to the steel nearest the tension face) - as Eriksson
                    double k = bars.Count > 0 ? 5.0 / 6.0 : 2.0 / 3.0;
                    if (fs > 0)
                    {
                        double r = 40000.0 / fs;
                        double s_max = k * Py.Min(15 * r - 2.5 * cc, 12 * r);
                        // a negative limit (2.5 cc > 15(40000/fs)): no spacing satisfies it, 0 by default;
                        // Eriksson reports the negative value (crack_spacing_negative = "eriksson", README item 30)
                        row["crack_spacing_max"] = signed ? s_max : Py.Max(0.0, s_max);
                        row["crack_fs"] = fs;
                        row["crack_cc"] = cc;
                    }
                    if (row["crack_spacing_max"] != null && (worst == null || row.D("crack_spacing_max") < worst.Value.spacing))
                        worst = (row.D("crack_spacing_max"), label, row.D("xr"));
                }
            }
            res.Summary["crack_control_required"] = worst != null;
            if (worst != null)
            {
                var w = worst.Value;
                res.Summary["crack_spacing_max_in"] = w.spacing;
                res.Summary["crack_spacing_at_xr"] = w.xr;
                res.Summary["crack_spacing_combo"] = w.label;
                res.Messages.Add($"Class C: crack control required, bonded reinforcement spacing <= {Py.F(w.spacing, ".2f")} in "
                                 + $"at x/L = {Py.F(w.xr, ".3f")} (ACI 24.3.2)");
            }
        }

        /// <summary>Per-combination data of the PCI Design Handbook horizontal-shear method: Fh, the lesser of
        /// the topping's compression capacity 0.85 f'c A_topping and the tension Aps fps at the point of
        /// maximum moment, and that point (lvh runs from it to the support on each side).</summary>
        PyDict HsContext(StageResult res, List<PyDict> rows)
        {
            int j = Py.MaxBy(Enumerable.Range(0, rows.Count), k => rows[k].D("Mu"));
            double top_area = Py.Sum(TopPolys.Select(p => Section.PolygonTerms(p).Item1));
            double Cc = 0.85 * Dt.Topping.Concrete.Fc * top_area;
            var cap = res.Capacity[j];
            double T = cap.D("flex_T", double.PositiveInfinity);
            return new PyDict { ["x_mmax"] = rows[j]["x"], ["Fh"] = Py.Min(Cc, T) };
        }

        /// <summary>Horizontal shear at the precast / topping interface as Eriksson reports it
        /// (Strength.HorizontalShear.*). Av values in in2 per foot of member. See solver.py _horizontal_shear.</summary>
        PyDict HorizontalShear(PyDict row, double d, double bw, double bv, PyDict ctx)
        {
            var c = C;
            var dt = Dt;
            double phi = c.PhiShear;
            double lam = dt.Concrete.LightweightLambda;
            double fy = ShearSteelFy().Item1;   // the ties' grade, at most 60000 psi unless shear_fy_limit (README 43)
            double fc = dt.Concrete.Fc;
            if (c.HsFc == "weakest")
                fc = Py.Min(fc, dt.Topping.Concrete.Fc);
            double lvh, Vuh;
            if (c.HsMethod == "PCI")
            {
                double xa = dt.BearingStart, xb = L - dt.BearingEnd;
                double xm = ctx.D("x_mmax");
                lvh = row.D("x") <= xm ? (xm - xa) : (xb - xm);
                lvh = Py.Max(lvh, 1e-6);
                Vuh = ctx.D("Fh");
            }
            else
            {
                lvh = d;
                Vuh = Math.Abs(c.HsDemand == "composite" ? row.D("Vu_comp") : row.D("Vu"));
            }
            double vuh = bv * lvh > 0 ? Vuh / (bv * lvh) : 0.0;
            double per_ft = 12.0 / lvh;
            double av_min = Py.Max(0.75 * Math.Sqrt(fc), 50.0) * bw / fy * 12.0;
            // ACI 318-14 Table 16.4.4.2: lambda only on the (260 + 0.6 rho_v fy) row; Eriksson (lambda_rules
            // "eriksson", README 23) on all three limits
            double lo, mid_, hi;
            if (c.LambdaRules == "eriksson")
            {
                lo = phi * 80 * lam; mid_ = phi * 260 * lam; hi = phi * 500 * lam;
            }
            else
            {
                lo = phi * 80; mid_ = phi * 260 * lam; hi = phi * 500;
            }
            double mu_r = 1.0 * lam, mu_s = 0.6 * lam;
            if (c.HsMue && c.HsMethod != "PCI" && Vuh > 0)
                mu_r = Py.Min(1000 * lam * bv * lvh * mu_r / Vuh, 2.9);
            Func<double, double> sf = mu => mu > 0 ? Vuh / (phi * fy * mu) * per_ft : 0.0;
            double av_r;
            if (c.HsMethod == "PCI")
                av_r = sf(mu_r);
            else if (vuh <= mid_)
                av_r = 0.0;
            else if (vuh <= hi)
                // vnh = lam (260 + 0.6 rho_v fy) -> rho_v = (vuh / (phi lam) - 260) / (0.6 fy)
                av_r = Py.Min((vuh / (phi * lam) - 260) * bv / (0.6 * fy) * 12.0, sf(mu_r));
            else
                av_r = sf(mu_r);
            double av_s = sf(mu_s);
            double req_r = vuh > lo ? Py.Max(av_min, av_r) : 0.0;
            double req_s = Py.Max(av_min, av_s);
            double Ac = bv * lvh;
            return new PyDict
            {
                ["vuh"] = vuh, ["Vuh"] = Vuh, ["hs_length"] = lvh, ["hs_bv"] = bv, ["hs_Av_min_ft"] = av_min,
                ["hs_AvVh_rough_ft"] = av_r, ["hs_AvVh_smooth_ft"] = av_s,
                ["hs_Av_req_rough_ft"] = req_r, ["hs_Av_req_smooth_ft"] = req_s, ["hs_mu_rough"] = mu_r,
                ["hs_phiVnh_max_rough"] = phi * Py.Min(0.2 * fc, 480 + 0.08 * fc, 1600.0) * Ac,
                ["hs_phiVnh_max_smooth"] = phi * Py.Min(0.2 * fc, 800.0) * Ac,
                ["hs_limits"] = (lo, mid_, hi),
            };
        }

        void ServiceSummary(StageResult res)
        {
            var con = Dt.Concrete;
            double fc = con.Fc;
            double sq = Math.Sqrt(fc);
            var c = C;
            var all = new List<(string l, PyDict r)>();
            foreach (var kv in res.Combos) foreach (var r in Rows(kv.Value)) all.Add((kv.Key, r));
            (string l, PyDict r)? worst = null;
            foreach (var t in all)
                if (worst == null || t.r.D("tension_bottom") > worst.Value.r.D("tension_bottom"))
                    worst = t;
            if (worst == null) throw new PyTypeError("'NoneType' object is not subscriptable");
            double ft = worst.Value.r.D("tension_bottom");  // precompressed tensile zone
            var any_ = Py.MaxBy(all, t => t.r.D("tension"));
            double ft_any = any_.r.D("tension");
            double lim_u = c.ClassU * LamLimit() * sq;
            double lim_t = c.ClassT * LamLimit() * sq;
            // the controlling tension (Eriksson Beam's summary tension; README 33): the precast's largest tension in
            // any fibre or, on a composite topping, the largest tension at the top of the topping (a hogging composite
            // moment), whichever is the larger fraction of its own concrete's Class U limit; reported with that
            // concrete's limits
            var ctrl = new PyDict
            {
                ["ft_ctrl_psi"] = ft_any, ["ft_ctrl_in"] = "precast", ["ft_ctrl_at_xr"] = any_.r["xr"],
                ["ft_ctrl_combo"] = any_.l, ["ft_ctrl_u_limit_psi"] = lim_u, ["ft_ctrl_t_limit_psi"] = lim_t,
            };
            if (HasTopping)
            {
                var tcon = Dt.Topping.Concrete;
                // PY-NOTE: with lambda_rules "eriksson" (every .ebf import) the topping's limits use lambda 1, and the
                // import never reads a topping lambda, so a lightweight topping is compared with the precast against
                // normal-weight limits; ported as it is
                double lam_t = c.LambdaRules == "eriksson" ? 1.0 : tcon.LightweightLambda;
                double tlu = c.ClassU * lam_t * Math.Sqrt(tcon.Fc), tlt = c.ClassT * lam_t * Math.Sqrt(tcon.Fc);
                var tt = Py.MaxBy(all, t => t.r.D("topping_tension", 0.0));
                double ttv = tt.r.D("topping_tension", 0.0);
                res.Summary["topping_ft_psi"] = ttv;
                res.Summary["topping_ft_at_xr"] = tt.r["xr"];
                res.Summary["topping_ft_combo"] = tt.l;
                res.Summary["topping_class_u_limit_psi"] = tlu;
                res.Summary["topping_class_t_limit_psi"] = tlt;
                if (tlu > 0 && ttv > 0 && (lim_u <= 0 || ttv / tlu > ft_any / lim_u))
                    ctrl = new PyDict
                    {
                        ["ft_ctrl_psi"] = ttv, ["ft_ctrl_in"] = "topping", ["ft_ctrl_at_xr"] = tt.r["xr"],
                        ["ft_ctrl_combo"] = tt.l, ["ft_ctrl_u_limit_psi"] = tlu, ["ft_ctrl_t_limit_psi"] = tlt,
                    };
            }
            foreach (var kv in ctrl) res.Summary[kv.Key] = kv.Value;
            // criteria.service_class_fibre = "any" (Eriksson Beam, .ebf imports): the class from the controlling
            // tension above, against its own concrete's limits - the largest tension in any fibre of the precast (found
            // on "T-Inverted T D4 50ft overhang bars pattern": top 941 psi over the overhang's bearing; "T-Inverted T
            // P2 30ft unloaded fc5000": top 603 psi under the prestress alone - both Class T in Eriksson with the
            // bottom in Class U; README 28) or the composite topping's (README 33: "DT 60ft cantilever topping5 fc3000
            // tip80" is Class T from its topping, 471 psi > 7.5 sqrt(3000), with its precast at 516 psi < 7.5
            // sqrt(5000)). Default "bottom": the precompressed tensile zone (ACI 24.5.2.1), the precast's limits
            double f_cls, cu, ct;
            string cfrom;
            if (c.ServiceClassFibre == "any")
            {
                f_cls = ctrl.D("ft_ctrl_psi"); cu = ctrl.D("ft_ctrl_u_limit_psi"); ct = ctrl.D("ft_ctrl_t_limit_psi");
                cfrom = (string)ctrl["ft_ctrl_in"]! == "topping" ? "topping" : "precast, any fibre";
            }
            else
            {
                f_cls = ft; cu = lim_u; ct = lim_t; cfrom = "precast, bottom";
            }
            string cls = f_cls <= cu ? "U" : (f_cls <= ct ? "T" : "C");
            var comp = Solver.NearMax(all, t => t.r.D("comp_total"));   // solver.near_max (first of a plateau)
            var sust = Solver.NearMax(all, t => t.r.D("comp_sustained"));
            res.Summary["ft_any_psi"] = ft_any;
            res.Summary["service_class"] = cls;
            res.Summary["ft_psi"] = ft;
            res.Summary["ft_at_xr"] = worst.Value.r["xr"];
            res.Summary["ft_combo"] = worst.Value.l;
            res.Summary["class_u_limit_psi"] = lim_u;
            res.Summary["class_t_limit_psi"] = lim_t;
            // the tension the class comes from, and its limits
            res.Summary["service_class_ft_psi"] = f_cls;
            res.Summary["service_class_from"] = cfrom;
            res.Summary["service_class_u_limit_psi"] = cu;
            res.Summary["service_class_t_limit_psi"] = ct;
            res.Summary["fc_total_psi"] = comp.r.D("comp_total");
            res.Summary["fc_total_limit_psi"] = c.ServiceCompTotal * fc;
            res.Summary["fc_total_at_xr"] = comp.r["xr"];
            res.Summary["fc_sust_psi"] = sust.r.D("comp_sustained");
            res.Summary["fc_sust_limit_psi"] = c.ServiceCompSustained * fc;
            // the summary compression of each kind (total, sust): the precast's or the composite topping's,
            // whichever is the larger fraction of its own limit (as Eriksson Beam's ControllingCompressionTotal /
            // ...Sustained; README 26)
            foreach (var kind in new[] { "total", "sust" })
            {
                res.Summary[$"fc_{kind}_ctrl_psi"] = res.Summary[$"fc_{kind}_psi"];
                res.Summary[$"fc_{kind}_ctrl_limit_psi"] = res.Summary[$"fc_{kind}_limit_psi"];
                res.Summary[$"fc_{kind}_ctrl_in"] = "precast";
            }
            if (HasTopping)
            {
                // composite topping (ACI 24.5.4.1, its own f'c): the stress at the top of the topping under the
                // composite loads - total: Dc and the transient loads, sustained: the sustained ones - against
                // 0.60 / 0.45 f'c of the topping (Eriksson's AllStresses[1] and its limits, exact)
                double ft_c = Dt.Topping.Concrete.Fc;
                var tc = Solver.NearMax(all, t => t.r.D("topping_comp_total"));
                var ts = Solver.NearMax(all, t => t.r.D("topping_comp_sustained"));
                res.Summary["topping_fc_total_psi"] = tc.r.D("topping_comp_total");
                res.Summary["topping_fc_total_limit_psi"] = c.ServiceCompTotal * ft_c;
                res.Summary["topping_fc_total_at_xr"] = tc.r["xr"];
                res.Summary["topping_fc_total_combo"] = tc.l;
                res.Summary["topping_fc_sust_psi"] = ts.r.D("topping_comp_sustained");
                res.Summary["topping_fc_sust_limit_psi"] = c.ServiceCompSustained * ft_c;
                res.Summary["topping_fc_sust_at_xr"] = ts.r["xr"];
                foreach (var kind in new[] { "total", "sust" })
                {
                    double v = res.Summary.D($"topping_fc_{kind}_psi"), lim = res.Summary.D($"topping_fc_{kind}_limit_psi");
                    double pv = res.Summary.D($"fc_{kind}_psi"), plim = res.Summary.D($"fc_{kind}_limit_psi");
                    if (lim > 0 && (plim <= 0 || v / lim > pv / plim))
                    {
                        res.Summary[$"fc_{kind}_ctrl_psi"] = v;
                        res.Summary[$"fc_{kind}_ctrl_limit_psi"] = lim;
                        res.Summary[$"fc_{kind}_ctrl_in"] = "topping";
                    }
                }
                var overT = new List<string>();
                foreach (var (k, nm) in new[] { ("total", "total"), ("sust", "sustained") })
                    if (res.Summary.D($"topping_fc_{k}_psi") > res.Summary.D($"topping_fc_{k}_limit_psi") + 1e-6)
                        overT.Add($"{nm} {Py.F(res.Summary[$"topping_fc_{k}_psi"], ".0f")} psi > {Py.F(res.Summary[$"topping_fc_{k}_limit_psi"], ".0f")}");
                if (overT.Count > 0)
                    res.Messages.Add("Topping compression exceeds its limit (ACI 24.5.4.1, topping f'c "
                                     + $"{Py.F(ft_c, ".0f")} psi): " + string.Join(", ", overT));
            }
            if (cls == "C")
                res.Messages.Add("Class C: cracked-section stress (delta fps) and crack-control checks apply");
            if ((Dt.Source ?? "json") != "ebf")
            {
                var opts = new (string n, bool act)[]
                {
                    ("cracked_prestress = eriksson", c.CrackedPrestress == "eriksson"),
                    ("mixed_pull_fse = proportional", c.MixedPullFse == "proportional"),
                    ("losses.relaxation_pull = average", c.Losses.RelaxationPull == "average"),
                    ("losses.relaxation_constants = eriksson",
                     c.Losses.RelaxationConstants == "eriksson" && !Dt.StrandSteel.LowRelaxation),
                    ("shear_d_hogging = eriksson", c.ShearDHogging == "eriksson"),
                    ("vci_mcre = eriksson", c.VciMcre == "eriksson"),
                    ("vci_vi = eriksson", c.VciVi == "eriksson"),
                    ("live_defl_cracked = bilinear", c.LiveDeflCracked == "bilinear"),
                    // its hogging curvature can rotate the span upward (README 12)
                    ("hogging_defl_icr = eriksson", HoggingIcrOn()),
                    ("camber_lt = final", c.CamberLt == "final"),
                    ("lt_iteration = eriksson", c.LtIteration == "eriksson"),
                    ("debond_dev_ends = end", c.DebondDevEnds == "end"
                     && Dt.Strands.Any(s => (s.DebondStart > 0) != (s.DebondEnd > 0))),
                    // a multiplier above 1 on lt: less prestress near the ends at release
                    ("strand_dev_scope = lt_ld", c.StrandDevScope == "lt_ld" && c.StrandDevMultiplier != 1.0),
                    // live-load regain: less in-place loss under live load (README 42)
                    ("losses.live_regain", c.Losses.LiveRegain),
                    ("crack_control_bars = any", c.CrackControlBars == "any"),
                    ("comp_zone_steel = eriksson", c.CompZoneSteel == "eriksson"),
                    ("strand_curve = eriksson", c.StrandCurve == "eriksson"),
                    ("phi_dev_weight = area", c.PhiDevWeight == "area"),
                    ("bar_cover = section", c.BarCover == "section"),
                    ("bar_dev_compression = eriksson", c.BarDevCompression == "eriksson" && Dt.Bars.Count > 0),
                    ("live_defl_cases = L", c.LiveDeflCases == "L"),
                    ("total_defl_dead = combination", c.TotalDeflDead == "combination"),
                    ("lambda_rules = eriksson", c.LambdaRules == "eriksson" && Dt.Concrete.LightweightLambda < 1.0),
                    ("stirrup_credit = eriksson", c.StirrupCredit == "eriksson"),
                    ("vs_cap = eriksson", c.VsCap == "eriksson"),
                    // only where a grade above ACI's 60 ksi limit is used: the stirrups', or
                    // the bars' in a torsion Al (README 43)
                    ("shear_fy_limit = eriksson", c.ShearFyLimit == "eriksson"
                     && (Dt.Mild.Fy > 60000.0 || Dt.RebarSteel.Fy > 60000.0
                         && res.Strength.Values.Any(rows => Rows(rows).Any(r => r.D("Al_req", 0.0) > 0)))),
                    ("crack_control_cover = nearest", c.CrackControlCover == "nearest"),
                    ("topping_strands = inplace", c.ToppingStrands == "inplace" && TopStrand.Any(b => b)),
                    ("slender_flexure_region = eriksson", c.SlenderFlexureRegion == "eriksson" && c.TorsionMethod == "Slender"),
                    ("torsion_xxy_ledges", c.TorsionXxyLedges != null && c.TorsionXxyLedges.Count > 0
                     && c.TorsionMethod == "PCI" && c.TorsionXxy == null),
                    ("vp_sign = magnitude", c.VpSign == "magnitude" && Draped),
                };
                var on = opts.Where(o => o.act).Select(o => o.n).ToList();
                if (on.Count > 0)
                    res.Messages.Add("Eriksson-matching option(s) active, less conservative than the defaults: "
                                     + string.Join(", ", on));
            }
            // the cracked deflection's fr (no lambda with lambda_rules = "eriksson", as its stage fractions), so the
            // messages below fire where the deflection analysis itself sees the crack
            double fr = DeflFr();
            // hogging zones (cantilevers, interior supports): the top cracks, which neither crack control
            // (bottom face only, as Eriksson) nor the cracked live deflection accounts for
            var hog = all.Where(t => t.r.D("M") < 0 && t.r.D("f_top") > fr)
                         .Select(t => new[] { t.r.D("f_top"), t.r.D("xr") }).ToList();
            if (hog.Count > 0)
            {
                var m = MaxTuple(hog);
                // with criteria.hogging_defl_icr = "eriksson" the cracked deflection takes Eriksson's top-cracked
                // section there, at the member's cracked fraction (README 17)
                string what = HoggingIcrOn()
                    ? "crack control (the cracked deflection takes the top-cracked section at the member's cracked fraction)"
                    : "crack control or cracked deflection";
                res.Messages.Add($"Top of the member cracks in the hogging zone (f_top {Py.F(m[0], ".0f")} psi > fr {Py.F(fr, ".0f")} psi "
                                 + $"at x/L = {Py.F(m[1], ".3f")}): not checked for {what}");
            }
            // cracked under the sustained loads alone: the sustained (dead / long-term) deflection uses the
            // uncracked section here (ACI 24.2.3.9 calls for the cracked one)
            var sus = all.Where(t => t.r.D("f_bot_sustained", 0.0) > fr + 1e-6)
                         .Select(t => new[] { t.r.D("f_bot_sustained"), t.r.D("xr") }).ToList();
            if (sus.Count > 0)
            {
                var m = MaxTuple(sus);
                if (StagedCracking())
                    res.Messages.Add($"Bottom cracks under sustained load alone (f_bot {Py.F(m[0], ".0f")} psi > fr {Py.F(fr, ".0f")} psi at "
                                     + $"x/L = {Py.F(m[1], ".3f")}): the dead-load deflection takes Eriksson's stage-wise cracked "
                                     + "fractions; the long-term multipliers stay on the uncracked deflections");
                else
                    res.Messages.Add($"Bottom cracks under sustained load alone (f_bot {Py.F(m[0], ".0f")} psi > fr {Py.F(fr, ".0f")} psi at "
                                     + $"x/L = {Py.F(m[1], ".3f")}): the dead / long-term deflection uses the uncracked section "
                                     + "(ACI 24.2.3.9 requires the cracked section)");
            }
        }

        void StrengthSummary(StageResult res)
        {
            (double u, string label, int i)? best = null;
            foreach (var kv in res.Strength)
            {
                var rows0 = Rows(kv.Value);
                // regain: the combination's own capacities
                var capl = CapStrength != null && CapStrength.TryGetValue(kv.Key, out var cv) ? cv : res.Capacity;
                for (int i0 = 0; i0 < rows0.Count; i0++)
                {
                    var r = rows0[i0];
                    var ci = capl[i0];
                    double capv, uv;
                    double Mu = r.D("Mu");
                    if (Mu < -1e-6 && ci.Has("phiMn_neg"))
                    {
                        capv = ci.D("phiMn_neg");
                        uv = capv < 0 ? Mu / capv : double.PositiveInfinity;
                    }
                    else
                    {
                        capv = ci.D("phiMn_pos");
                        uv = capv > 0 ? Mu / capv : (Mu <= 1.0 ? 0.0 : double.PositiveInfinity);
                    }
                    r["flex_util"] = uv;
                    r["phiMn"] = capv;
                    if (best == null || uv > best.Value.u)
                        best = (uv, kv.Key, i0);
                }
            }
            if (best == null) throw new PyTypeError("cannot unpack non-iterable NoneType object");
            var (u, label, i) = best.Value;
            var rows = Rows(res.Strength[label]);
            // all strength rows with their combination and index, in Python's iteration order
            var all = new List<(string l, int j, PyDict r)>();
            foreach (var kv in res.Strength) { var rr = Rows(kv.Value); for (int j = 0; j < rr.Count; j++) all.Add((kv.Key, j, rr[j])); }
            // PY-NOTE: max((r["Mu"], l)) / max((abs(r["Vu"]), l)) compare tuples; only [0] is used, which is the plain max
            double mu_max = Py.Max(all.Select(t => t.r.D("Mu")));
            double vu_max = Py.Max(all.Select(t => Math.Abs(t.r.D("Vu"))));
            var sh = Solver.NearMax(all.Where(t => BeyondCritical(t.r.D("x")) || Py.Truthy(t.r.Get("dap_zone"))),
                                    t => t.r.D("shear_util"));
            // thin-webbed dapped ends: no Vc / Vs credited from the end over dap length + 2h (Eriksson);
            // the stirrups provided there must carry Vs = Vu / phi on their own
            var zone = all.Where(t => Py.Truthy(t.r.Get("dap_zone")))
                          .Select(t => (vs: t.r.D("Vs_req"), su: t.r.D("shear_util"), xr: t.r.D("xr"))).ToList();
            if (zone.Count > 0)
            {
                var zw = MaxByKey(zone, t => new[] { t.su, t.vs });
                double vsMax = Py.Max(zone.Select(t => t.vs));
                res.Summary["dap_zone_Vs_req"] = vsMax;
                res.Summary["dap_zone_util"] = zw.su;
                res.Summary["dap_zone_at_xr"] = zw.xr;
                if (0 < zw.su && zw.su < 99)   // stirrups provided: their Vs (= phiVn / phi there, no Vc credited)
                {
                    double vs_p = zw.vs / zw.su;
                    res.Summary["dap_zone_Vs_prov"] = vs_p;
                    res.Summary["dap_zone_phiVn"] = C.PhiShear * vs_p;
                }
                if (zw.su > 1.0)
                    res.Messages.Add($"Vs = Vu/phi = {Py.F(vsMax / 1000, ".1f")} kip required from the stirrups "
                                     + $"over dap length + 2h (thin-webbed dap), x/L = {Py.F(zw.xr, ".3f")}");
            }
            var sr = Rows(res.Strength[sh.l])[sh.j];
            // largest Vs required, then the largest utilisation among those (round-off ties: the first)
            double vsTop = Py.Max(all.Select(t => t.r.D("Vs_req")));
            var vs = Solver.NearMax(all.Where(t => t.r.D("Vs_req") >= vsTop - 1e-9 * Math.Max(Math.Abs(vsTop), 1.0)),
                                    t => t.r.D("shear_util"));
            res.Summary["Vs_req_max"] = vs.r.D("Vs_req");
            res.Summary["Vs_req_at_xr"] = Xr[vs.j];
            res.Summary["shear_util_at_vs_max"] = vs.r.D("shear_util");
            res.Summary["phiVn_at_vs_max"] = Rows(res.Strength[vs.l])[vs.j]["phiVn"];
            // Vs required where the stirrups needed for strength are largest, Av/s = Vs / (fy d) (Eriksson's summary
            // Vs req'd: a hogging point with its deeper d can carry the largest Vs and still need less Av/s)
            double avTop = Py.Max(all.Select(t => t.r.D("Av_req_per_in", 0.0)));
            var av = Solver.NearMax(all.Where(t => t.r.D("Av_req_per_in", 0.0) >= avTop - 1e-9 * Math.Max(Math.Abs(avTop), 1e-12)),
                                    t => t.r.D("shear_util"));
            res.Summary["Vs_req_at_av_max"] = Rows(res.Strength[av.l])[av.j]["Vs_req"];
            res.Summary["Vs_req_av_max_at_xr"] = Xr[av.j];
            int mid = Py.MinBy(Enumerable.Range(0, Xr.Count), j => Math.Abs(Xr[j] - 0.5));
            // strand stress at the controlling flexure point (Eriksson's summary Fps is taken there), from the
            // analysis that governs it: the hogging one where the controlling Mu is negative (README 19)
            // regain: the governing combination's
            var ciU = (CapStrength != null && CapStrength.TryGetValue(label, out var cvU) ? cvU : res.Capacity)[i];
            string fx = rows[i].D("Mu") < -1e-6 && ciU.Has("phiMn_neg") ? "neg_" : "flex_";
            res.Summary["flexure_util"] = u;
            res.Summary["flexure_combo"] = label;
            res.Summary["flexure_at_xr"] = Xr[i];
            res.Summary["Mu_max"] = mu_max;
            res.Summary["phiMn_mid"] = res.Capacity[mid]["phiMn"];
            res.Summary["phiMn_at_util"] = rows[i]["phiMn"];
            res.Summary["fps_mid"] = res.Capacity[mid]["flex_fps"];
            res.Summary["c_mid"] = res.Capacity[mid]["flex_c"];
            // T / Aps of the strands present, and T over the developed area Ap_dev (Eriksson's Fps and Ap)
            res.Summary["fps_at_util"] = ciU.Get(fx + "fps", 0.0);
            res.Summary["Ap_dev_at_util"] = ciU.Get(fx + "Ap_dev", 0.0);
            res.Summary["fps_dev_at_util"] = ciU.Get(fx + "fps_dev", 0.0);
            res.Summary["flexure_hogging"] = fx == "neg_";
            res.Summary["Vu_max"] = vu_max;
            // Eriksson's summary shear: the largest positive value (its "controlling" ShearY)
            res.Summary["Vu_max_pos"] = Py.Max(all.Select(t => t.r.D("Vu")));
            res.Summary["shear_util"] = sh.r.D("shear_util");
            res.Summary["shear_at_xr"] = sr["xr"];
            res.Summary["shear_Vu"] = Math.Abs(sr.D("Vu"));
            res.Summary["shear_phiVn"] = sr["phiVn"];
            res.Summary["shear_Vs_req"] = sr["Vs_req"];
            res.Summary["vuh_max"] = Py.Max(all.Select(t => t.r.D("vuh")));
            // 1.2 Mcr <= phi Mn (ACI 9.6.2.1) at midspan; waived where phi Mn >= 2 Mu and phi Vn >= 2 Vu (9.6.2.2)
            double mcr = CrackingMoment(mid, res);
            res.Summary["Mcr_mid"] = mcr;
            double phimn_mid = res.Capacity[mid].D("phiMn");
            double mu_mid = Py.Max(res.Strength.Values.Select(rr => Rows(rr)[mid].D("Mu")));
            bool vu_ok = res.Strength.Values.All(rr => Rows(rr)[mid].D("phiVn") >= 2 * Math.Abs(Rows(rr)[mid].D("Vu")));
            res.Summary["mcr_ok"] = 1.2 * mcr <= phimn_mid || (phimn_mid >= 2 * mu_mid && vu_ok);
            // shear: Vs required beyond the section limit 8 sqrt(f'c) bw d (ACI 22.5.1.2)
            var over = all.Where(t => t.r.D("Vs_req") > t.r.D("Vs_max"))
                          .Select(t => new[] { t.r.D("Vs_req") - t.r.D("Vs_max"), t.r.D("xr") }).ToList();
            res.Summary["shear_section_ok"] = over.Count == 0;
            // combined shear + torsion cross-section limit (ACI 22.7.7.1 ratio; Zia-Hsu Tu <= phi Tn,max) where
            // torsion is designed (Tu > phi Tth / Tmin), from the critical section inward unless the criteria check
            // within it (Eriksson's CheckShearTorsionWithinCriticalDistance, which then flags it at the support:
            // "Section exceeds geometry limit for torsion")
            var tq = new List<double[]>();
            foreach (var t in all)
            {
                var r = t.r;
                var tminO = r.Get("Tmin");
                double tmin = Py.Truthy(tminO) ? Py.ToDouble(tminO) : 0.0;
                if (!BeyondCritical(r.D("x")) || Math.Abs(r.D("Tu", 0.0)) <= tmin)
                    continue;
                if (r.Get("torsion_geometry_ratio") != null)
                    tq.Add(new[] { r.D("torsion_geometry_ratio"), r.D("xr") });
                else if (r.Get("Tn_max_phi") != null)
                    tq.Add(new[] { r.D("Tn_max_phi") > 0 ? Math.Abs(r.D("Tu")) / r.D("Tn_max_phi") : 99.0, r.D("xr") });
            }
            var noCore = all.Where(t => Py.Truthy(t.r.Get("torsion_no_core")) && BeyondCritical(t.r.D("x")))
                            .Select(t => t.r["xr"]).ToList();
            if (noCore.Count > 0)
            {
                res.Summary["torsion_no_core_at_xr"] = noCore[0];
                res.Messages.Add($"Torsion design required (Tu > phi Tth) at x/L {Py.F(noCore[0], ".3f")}, but the web is too "
                                 + $"thin for closed ties inside the {Py.F(C.TorsionCover, "g")} in cover: no closed-tie core");
            }
            if (tq.Count > 0)
            {
                var w = MaxTuple(tq);
                string basis = C.TorsionMethod == "ACI" || C.TorsionMethod == "Slender" ? C.TorsionMethod : "PCI";
                res.Summary["torsion_section_ratio"] = w[0];
                res.Summary["torsion_section_at_xr"] = w[1];
                res.Summary["torsion_section_ok"] = w[0] <= 1.0 + 1e-9;
                res.Summary["torsion_section_basis"] = basis;
                if (w[0] > 1.0 + 1e-9)
                    res.Messages.Add($"Section too small for shear + torsion at x/L {Py.F(w[1], ".3f")} (ratio {Py.F(w[0], ".2f")}, "
                                     + (basis == "ACI" ? "ACI 22.7.7.1" : basis == "Slender" ? "slender spandrel Tu > Tu,max"
                                        : "Zia-Hsu Tu > phi Tn,max")
                                     + "): enlarge the section");
            }
            // provided stirrups: Av >= Av,min where Vu > phi Vc / 2 (ACI 9.6.3.1), and phi Vn >= Vu
            if (Dt.StirrupZones.Count > 0 || Dt.StirrupAvPerIn > 0)
            {
                var rowsAll = all.Where(t => BeyondCritical(t.r.D("x"))).Select(t => t.r).ToList();
                res.Summary["av_min_ok"] = rowsAll.All(r => r.D("Av_prov_per_in") >= r.D("Av_min_per_in") - 1e-12);
                if (!Py.Truthy(res.Summary["av_min_ok"]))
                    res.Messages.Add("Minimum shear reinforcement exceeds provided, Av,min > Av,provided");
            }
            if (u > 1.0)
                res.Messages.Add("Flexure utilization exceeds 1.0, Mu / phiMn > 1.0");
            if (!Py.Truthy(res.Summary["mcr_ok"]))
                res.Messages.Add($"1.2 Mcr = {Py.F(1.2 * mcr / 12000, ".1f")} kip-ft exceeds phiMn = {Py.F(phimn_mid / 12000, ".1f")} kip-ft (ACI 9.6.2.1)");
            if (sh.r.D("shear_util") > 1.0)
                res.Messages.Add($"Shear reinforcement required: Vs = {Py.F(sr.D("Vs_req") / 1000, ".1f")} kip at x/L = {Py.F(sr["xr"], ".3f")}");
            if (sr.D("d_shear", 0.0) > Hc + 1e-6)
                res.Messages.Add($"Governing shear at x/L = {Py.F(sr["xr"], ".3f")} uses Eriksson's hogging-zone d = "
                                 + $"{Py.F(sr["d_shear"], ".1f")} in, more than the member depth {Py.F(Hc, ".1f")} in (not conservative; "
                                 + "criteria.shear_d_hogging = 'conservative' uses max(d, 0.8h))");
            if (over.Count > 0)
                res.Messages.Add($"Vs required exceeds 8 sqrt(f'c) bw d at x/L = {Py.F(MaxTuple(over)[1], ".3f")}: enlarge the section (ACI 22.5.1.2)");
            // Eriksson's Mcre in Vci (criteria.vci_mcre = "eriksson") where the dead load alone cracks the
            // bottom fibre: report where it raised Vci above ACI's (negative-Mcre) value
            // (or, under a negative dead-load moment with criteria.shear_d_hogging = "eriksson", above that
            // option's Mcre: the baseline each message names is the value the rule replaced)
            var eri_all = all.Select(t => t.r).Where(r => r.Has("Vci_aci")).ToList();
            foreach (var bse in new[] { "aci", "shear_d_hogging" })
            {
                var eri = eri_all.Where(r => (r.Get("Mcre_base", "aci") as string) == bse).ToList();
                if (eri.Count == 0)
                    continue;
                var xs_ = eri.Select(r => r.D("xr")).ToList();
                double dvi = Py.Max(eri.Select(r => r.D("Vci") - r.D("Vci_aci")));
                double dvc = Py.Max(eri.Select(r => r.D("Vc_increase_eriksson_mcre")));
                if (bse == "aci")
                    res.Messages.Add(
                        "Vci uses Eriksson's rule Mcre = |Mcr - Md| where the dead load alone cracks the bottom fibre "
                        + $"(ACI Mcre < 0) at x/L {Py.F(Py.Min(xs_), ".3f")}-{Py.F(Py.Max(xs_), ".3f")}: not conservative, Vci up to "
                        + $"{Py.F(dvi / 1000, ".1f")} kip and Vc up to {Py.F(dvc / 1000, ".1f")} kip above ACI "
                        + "(criteria.vci_mcre = 'aci' keeps the negative Mcre)");
                else
                    res.Messages.Add(
                        "Vci uses Eriksson's rule Mcre = |Mcr - Md| under a negative dead-load moment at x/L "
                        + $"{Py.F(Py.Min(xs_), ".3f")}-{Py.F(Py.Max(xs_), ".3f")}, where the Mcre of criteria.shear_d_hogging = 'eriksson' "
                        + $"(bottom fibre, 2 |Md| lower) is negative: not conservative, Vci up to {Py.F(dvi / 1000, ".1f")} kip "
                        + $"and Vc up to {Py.F(dvc / 1000, ".1f")} kip above that Mcre's (criteria.vci_mcre = 'aci' keeps the "
                        + "negative Mcre; criteria.shear_d_hogging = 'conservative' cracks the top fibre instead)");
            }
            // Eriksson's Vi in Vci (criteria.vci_vi = "eriksson") where |Mu| > |Md| but |Vu| < |Vd|: report where
            // Vi = | |Vu| - |Vd| | raised Vci above ACI's Vi = 0 value
            var eriVi = all.Select(t => t.r).Where(r => r.Has("Vci_vi_aci")).ToList();
            if (eriVi.Count > 0)
            {
                var xs_ = eriVi.Select(r => r.D("xr")).ToList();
                double dvi = Py.Max(eriVi.Select(r => r.D("Vci") - r.D("Vci_vi_aci")));
                double dvc = Py.Max(eriVi.Select(r => r.D("Vc_increase_eriksson_vi")));
                res.Messages.Add(
                    "Vci uses Eriksson's rule Vi = | |Vu| - |Vd| | where |Mu| > |Md| but |Vu| < |Vd| at x/L "
                    + $"{Py.F(Py.Min(xs_), ".3f")}-{Py.F(Py.Max(xs_), ".3f")}: not conservative, Vci up to {Py.F(dvi / 1000, ".1f")} kip and Vc up to "
                    + $"{Py.F(dvc / 1000, ".1f")} kip above ACI (criteria.vci_vi = 'aci' takes Vi = 0)");
            }
            // Eriksson's Vp in Vcw (criteria.vp_sign = "magnitude"): report where |net Vp| was counted although the
            // draped strands' vertical component does not oppose the shear (README 36)
            var eriVp = all.Select(t => t.r).Where(r => r.Has("Vp_magnitude_gain")).ToList();
            if (eriVp.Count > 0)
            {
                var xs_ = eriVp.Select(r => r.D("xr")).ToList();
                double dvp = Py.Max(eriVp.Select(r => r.D("Vp_magnitude_gain")));
                res.Messages.Add(
                    "Vcw counts the draped strands' vertical prestress Vp as a magnitude (Eriksson) where it does not "
                    + $"oppose the shear at x/L {Py.F(Py.Min(xs_), ".3f")}-{Py.F(Py.Max(xs_), ".3f")}: not conservative, Vcw up to "
                    + $"{Py.F(dvp / 1000, ".1f")} kip higher (criteria.vp_sign = 'oppose' counts Vp only where it opposes Vu)");
            }
            if (HasTopping)
                HsSummary(res);
        }

        /// <summary>CPython 3.12+ builtin sum() over floats from the int start 0: the first item as it is (0 + x), then
        /// Neumaier's compensated summation, the compensation added at the end when it is finite and non-zero (Py.Sum
        /// is the plain left-to-right sum of older Pythons; Py.cs is not edited, PORTING.md).</summary>
        static double PySumFloats(IEnumerable<double> xs)
        {
            bool first = true;
            double s = 0.0, c = 0.0;
            foreach (var x in xs)
            {
                if (first)
                {
                    s = 0.0 + x;
                    first = false;
                    continue;
                }
                double t = s + x;
                if (Math.Abs(s) >= Math.Abs(x))
                    c += (s - t) + x;
                else
                    c += (x - t) + s;
                s = t;
            }
            if (c != 0.0 && !double.IsInfinity(c) && !double.IsNaN(c))
                s += c;
            return s;
        }

        /// <summary>Horizontal shear check row (ACI 16.4, roughened interface), beyond the critical section:
        /// no ties up to phi 80 lam; ties (Av required, in2/ft) above it; fail where Vuh exceeds the
        /// shear-friction maximum phi Vnh,max (ACI 22.9.4.4). Summary keys: hs_check, hs_Av_req_max_ft,
        /// hs_Av_req_at_xr, hs_vuh_limits_psi, hs_status.</summary>
        void HsSummary(StageResult res)
        {
            var rows = new List<PyDict>();
            foreach (var kv in res.Strength)
                foreach (var r in Rows(kv.Value))
                    if (r.Has("vuh") && r.Has("hs_limits") && BeyondCritical(r.D("x")))
                        rows.Add(r);
            if (rows.Count == 0)
                return;
            var (lo, mid_, hi) = ((double, double, double))rows[0]["hs_limits"]!;
            var v = Py.MaxBy(rows, r => r.D("vuh"));
            var req = Solver.NearMax(rows, r => r.D("hs_Av_req_rough_ft"));
            var over = rows.Where(r => r.D("Vuh") > r.D("hs_phiVnh_max_rough") + 1e-6).ToList();
            double vu = v.D("vuh");
            string lim = C.HsMethod != "PCI"
                ? $"phi*80 = {Py.F(lo, ".0f")}, phi*260 = {Py.F(mid_, ".0f")}, phi*500 = {Py.F(hi, ".0f")} psi"
                : "PCI Design Handbook 5.3.5";
            string status, detail; bool ok;
            if (over.Count > 0)
            {
                var w = Py.MaxBy(over, r => r.D("Vuh") / r.D("hs_phiVnh_max_rough"));
                status = "fail"; ok = false;
                detail = $"Vuh {Py.F(w.D("Vuh") / 1000, ".1f")} kip > phi Vnh,max {Py.F(w.D("hs_phiVnh_max_rough") / 1000, ".1f")} kip "
                         + $"at x/L {Py.F(w["xr"], ".3f")} (ACI 22.9.4.4): enlarge the interface or topping";
            }
            else if (req.D("hs_Av_req_rough_ft") > 0)
            {
                status = "ties required"; ok = true;
                string how = vu > hi || C.HsMethod == "PCI" ? "shear friction (ACI 16.4.4.2(c)/22.9)"
                    : vu > mid_ ? "Table 16.4.4.2 ties" : "minimum ties (ACI 16.4.6.1)";
                detail = $"vuh {Py.F(vu, ".0f")} psi ({lim}): roughened surface, ties Av {Py.F(req["hs_Av_req_rough_ft"], ".3f")} in2/ft "
                         + $"at x/L {Py.F(req["xr"], ".3f")}, {how}";
            }
            else
            {
                status = "ok"; ok = true;
                detail = $"vuh {Py.F(vu, ".0f")} psi <= phi*80 = {Py.F(lo, ".0f")} psi: no ties (roughened surface)";
            }
            res.Summary["hs_status"] = status;
            res.Summary["hs_Av_req_max_ft"] = req["hs_Av_req_rough_ft"];
            res.Summary["hs_Av_req_at_xr"] = req["xr"];
            res.Summary["hs_vuh_limits_psi"] = (lo, mid_, hi);
            res.Summary["hs_check"] = new PyDict { ["ok"] = ok, ["status"] = status, ["detail"] = detail };
            if (status != "ok")
                res.Messages.Add($"Horizontal shear: {detail}");
        }

        bool BeyondCritical(double x)
        {
            var dt = Dt;
            if (C.CheckShearWithinCritical)
                return true;
            // only the zone within the critical distance of each support is skipped (overhangs are checked); h/2
            // from the face of each support, with that bearing's own pad length
            double sa = dt.BearingStart, sb = L - dt.BearingEnd;
            return Math.Abs(x - sa) >= dt.BearingLength / 2 + H / 2 - 1e-6
                   && Math.Abs(x - sb) >= dt.BearingLengthAtEnd / 2 + H / 2 - 1e-6;
        }
    }
}
