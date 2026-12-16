// Port of dt_solver/solver.py: cracking_moment, inplace_deflections, _fibre_section,
// _sustained_composite_moment, cracked_point, _live_deflection, _deflection_summary.
// Line-by-line translation; see csharp/PORTING.md.
using System;
using System.Collections.Generic;
using System.Linq;
using static PrecastSolver.SolverB;

namespace PrecastSolver
{
    public partial class DoubleTeeSolver
    {
        /// <summary>Total moment at first cracking of the bottom fibre (composite), lb-in.</summary>
        public double CrackingMoment(int i, StageResult res)
        {
            var rows = Rows(res.Combos.Values.First());
            var r = rows[i];
            double P = r.D("P");
            // recover the eccentric prestress at this point
            double x = r.D("x");
            var (nc, cp) = SectionAt(x);
            var st = PsInplace![i];
            var (_, ycg) = StrandForce(x, Dl(st["fse_i"]), Dl(st["lt"]));
            double e = nc.Yb - ycg;
            double fpe = P / nc.A + P * e / nc.Sb;
            var beam = BeamFor("inplace");
            double Mnc = 0; foreach (var k in new[] { "SW", "Dt", "Dnc" }) Mnc += beam.VM(CaseLoading(k), x).Item2;
            double fr = C.Fr * Dt.Concrete.LightweightLambda * Math.Sqrt(Dt.Concrete.Fc);
            var u = nc.U;
            if (u != null && !HasTopping && P != 0)
            {
                // biaxial stresses are linear in M: first vertex to reach fr sets the cracking moment
                double xcg = StrandXcg(x, Dl(st["lt"]));
                var s0 = u.Sigma(P, xcg, ycg, 0.0);
                var s1 = u.Sigma(P, xcg, ycg, 1.0);
                var cands = s0.Zip(s1, (a, b) => (a, b)).Where(t => t.b - t.a > 1e-15)
                              .Select(t => (fr - t.a) / (t.b - t.a)).ToList();
                return cands.Count > 0 ? Py.Min(cands) : double.PositiveInfinity;
            }
            if (res.Strength != null && res.Strength.Count > 0 && Rows(res.Strength.Values.First())[i].D("Mu") < -1e-6)
            {
                // hogging: first cracking of the top fibre of the composite section (negative moment)
                double ps_top = -P / nc.A + P * e / nc.St - Mnc / nc.St;      // tension + at the top of the precast
                return Mnc - (fr - ps_top) * cp.I / (Hc - cp.Yb);
            }
            return Mnc + cp.Sb * (fr + fpe - Mnc / nc.Sb);
        }

        // ------------------------------------------------------------ long-term deflections (PCI multipliers)

        public PyDict InplaceDeflections(SimpleBeam beam, List<PyDict> ps, List<PyDict> psRel, Dictionary<string, Loading> loads)
        {
            var dm = C.Deflection;
            bool topped = HasTopping;
            double mid = L / 2;
            var psCam = PrestressState("camber", beam);
            // deflections at midspan (first) and at every analysis point (overhang tips included)
            DeflX = new List<double> { mid }.Concat(Xr.Select(r => r * L)).ToList();
            var defX = DeflX;
            Func<Func<double, double>, List<double>> D = k => beam.Deflection(k, defX).ToList();
            var p_ps = D(PsCurvature(psCam, Eci));
            double base_ps_release = beam.Deflection(PsCurvature(psRel, Eci), mid);
            var p_sw = D(LoadCurvature(beam, loads["SW"], Eci));
            var p_dt = D(LoadCurvature(beam, loads["Dt"], Ec));
            var p_dnc = D(LoadCurvature(beam, loads["Dnc"], Ec));
            var sus = new Loading();
            foreach (var k in Sustained)
                sus = sus + loads[k];
            var p_dc = D(LoadCurvature(beam, sus, Ec, true));
            double base_ps = p_ps[0], base_sw = p_sw[0], base_dt = p_dt[0], base_dnc = p_dnc[0], base_dc = p_dc[0];
            double m_ps = topped ? dm.InplaceCamberTopped : dm.InplaceCamber;
            double m_sw = topped ? dm.InplaceSwTopped : dm.InplaceSw;
            var dead_p = new List<double>();
            for (int j = 0; j < p_ps.Count; j++)
                dead_p.Add(m_ps * p_ps[j] + m_sw * p_sw[j] + dm.InplaceTopping * p_dt[j] + dm.InplaceDl * p_dnc[j] + dm.InplaceDl * p_dc[j]);
            double dead = dead_p[0];
            var live = new PyDict();
            var live_p = new Dictionary<string, List<double>>();
            var liveOrder = new List<string>();
            var dfps = new PyDict();
            foreach (var combo in Combos("service"))
            {
                var ld = new Loading();
                foreach (var k in LiveCases)
                {
                    if (Sustained.Contains(k))
                        continue;
                    double f = ComboFactor(combo, k);
                    if (f != 0)
                        ld = ld + loads[k].Scaled(f);
                }
                if (!live_p.ContainsKey(combo.Label)) liveOrder.Add(combo.Label);
                live_p[combo.Label] = LiveDeflection(beam, ld, ps, loads);
                live[combo.Label] = live_p[combo.Label][0];
                dfps[combo.Label] = LastDfps;
            }
            // erection: PCI multipliers on release camber, self weight and non-composite dead load placed before erection
            double erectCamber = dm.ErectionCamber * base_ps_release;
            double erectSw = dm.ErectionSw * (base_sw + base_dnc);
            var liveProfile = new PyDict();
            foreach (var k in liveOrder) liveProfile[k] = live_p[k].Skip(1).ToList();
            return new PyDict
            {
                ["release_camber_in"] = base_ps_release + base_sw, ["base_ps_in"] = base_ps, ["base_sw_in"] = base_sw,
                ["base_topping_in"] = base_dt, ["base_dnc_in"] = base_dnc, ["base_dc_in"] = base_dc,
                ["erection_net_in"] = erectCamber + erectSw,
                ["dead_longterm_in"] = dead, ["live_in"] = live, ["delta_fps"] = dfps,
                ["profile_x"] = DeflX.Skip(1).ToList(), ["dead_profile_in"] = dead_p.Skip(1).ToList(),
                ["live_profile_in"] = liveProfile,
                ["multipliers"] = new PyDict { ["ps"] = m_ps, ["sw"] = m_sw, ["topping"] = dm.InplaceTopping, ["dl"] = dm.InplaceDl },
            };
        }

        FibreSection FibreSectionOf()
        {
            if (Fibres == null)
            {
                var dt = Dt;
                Fibres = new FibreSection(Geom, HasTopping ? TopPolys : TopPolys.Take(0).ToList(), NTop,
                                          dt.Strands, Ec, Eps);
            }
            return Fibres;
        }

        /// <summary>Moment of the sustained loads carried by the composite section (Dc, and R when roof load is
        /// not treated as live), unfactored.</summary>
        double SustainedCompositeMoment(double x)
        {
            if (MdcCache == null) MdcCache = new Dictionary<double, double>();
            var cache = MdcCache;
            double key = Py.Round(x, 9);
            if (!cache.ContainsKey(key))
            {
                var beam = BeamFor("inplace");
                double s = 0; foreach (var k in Sustained) s += beam.VM(CaseLoading(k), x).Item2;
                cache[key] = s;
            }
            return cache[key];
        }

        /// <summary>Stage-2 curvature and delta fps at analysis point i under composite moment Mc_total
        /// (strain compatibility, no concrete tension once the bottom fibre exceeds fr; fr = 0 gives
        /// Eriksson's delta fps, computed with a no-tension section wherever the bottom is in tension).
        ///
        /// Stage 1 (precast, elastic): the prestress and Mnc. Bonded bars carry, besides their elastic
        /// share, the compression they pick up from the concrete's shrinkage and creep, (SH + CR) Es / Eps
        /// (the strands' loss components); it relieves the concrete precompression. With
        /// criteria.cracked_prestress = "eriksson" (.ebf imports) the stage-1 prestress force is Aps fdc,
        /// fdc = fse + n |fc| at the strand centroid under the prestress and all sustained loads, as
        /// Eriksson Beam's cracked analysis (matched black-box on its Service.DeltaFps and
        /// SectionProperties.CompositeCracked); "consistent" (default) takes Aps min(fse, fdc).</summary>
        public (double k, double dfps, bool cracked) CrackedPoint(int i, PyDict st, double Mnc, double Mdc, double McTotal, double? fr = null)
        {
            double x = st.D("x");
            var (nc, cp) = SectionAt(x);
            double P = st.D("P"), ycg = st.D("ycg");
            double e = nc.Yb - ycg;
            double frv = fr ?? C.Fr * Dt.Concrete.LightweightLambda * Math.Sqrt(Dt.Concrete.Fc);
            double fb = -P / nc.A - P * e / nc.Sb + Mnc / nc.Sb + McTotal / cp.Sb;
            LastFb = fb;
            // unsymmetric sections stay elastic (I_eff); the fibre model assumes symmetric bending
            bool cracked = fb > frv && P > 0 && nc.U == null;
            LastBarStress = new List<(MildBar, double)>();
            LastIcr = cp.I;
            if (!cracked)
                return (McTotal / (Ec * cp.I), 0.0, false);
            var fs = FibreSectionOf();
            double n = Eps / Ec;
            // Eriksson: the precast carries Aps fdc (decompression stress of the strands under the
            // prestress, the non-composite loads and the sustained composite loads); "consistent" takes
            // Aps min(fse, fdc), never less cracked than "eriksson"
            double Ms = SustainedCompositeMoment(x);
            double f_cg = -P / nc.A + (P * e - Mnc) * (ycg - nc.Yb) / nc.I - Ms * (ycg - cp.Yb) / cp.I;
            var lt = Dl(st["lt"]);
            var fse_i = Dl(st["fse_i"]);
            var strands = Dt.Strands;
            double Aps = 0;
            for (int j = 0; j < strands.Count && j < lt.Count; j++) Aps += strands[j].Area * BondFraction(strands[j], x, lt[j]);
            double P_dc = P - Aps * n * f_cg;
            P = (C.CrackedPrestress ?? "consistent") == "eriksson" ? P_dc : Py.Min(P, P_dc);
            // bonded bars: compression from the concrete's shrinkage and creep (an external force on the concrete)
            var Lo = st.Get("losses", new PyDict()) as PyDict ?? new PyDict();
            double long_term = Lo.D("SH", 0.0) + Lo.D("CR", 0.0);
            var barIdx = BarsAt(x).ToList();
            var bar_list = barIdx.Select(j => Dt.Bars[j]).ToList();
            var f_b0 = bar_list.Select(b => -long_term * BarSteel(b).Es / Eps).ToList();
            double Fb = 0; for (int j = 0; j < bar_list.Count; j++) Fb += bar_list[j].Area * f_b0[j];
            double Mb = 0; for (int j = 0; j < bar_list.Count; j++) Mb += bar_list[j].Area * f_b0[j] * (nc.Yb - bar_list[j].Y);
            double Pv = P;
            Func<double, double> sig1 = y => -(Pv + Fb) / nc.A + (Pv * e + Mb - Mnc) * (y - nc.Yb) / nc.I;
            var fs1 = new List<double>();
            foreach (var s in strands)
            {
                double f = BondFraction(s, x, lt[fs1.Count]);
                fs1.Add(fse_i[fs1.Count] * f + n * (-Mnc * (s.YAt(x) - nc.Yb) / nc.I) * (f > 0 ? 1 : 0));
            }
            var bars = new List<(double, double, double, double)>();
            for (int j = 0; j < bar_list.Count; j++)
            {
                var b = bar_list[j];
                bars.Add((b.Y, b.Area, BarSteel(b).Es, BarSteel(b).Es / Ec * sig1(b.Y) + f_b0[j]));
            }
            var (k, _, fsl) = fs.Response(sig1, fs1, McTotal, true, cp.Yb, strands.Select(s => s.YAt(x)).ToList(), bars);
            var lbs = fs.LastBarStresses.ToList();
            LastBarStress = barIdx.Zip(lbs, (j, f) => (Dt.Bars[j], f)).ToList();
            if (fs.LastProps.Item3 > 0)
                LastIcr = fs.LastProps.Item3;
            // delta fps: strand stress at the strand centroid beyond decompression of the concrete there
            var fslL = fsl.ToList();
            double A = 0; for (int j = 0; j < strands.Count && j < fs1.Count; j++) if (fs1[j] > 0) A += strands[j].Area;
            double sA = 0; for (int j = 0; j < strands.Count && j < fslL.Count && j < fs1.Count; j++) if (fs1[j] > 0) sA += strands[j].Area * fslL[j];
            f_cg = A != 0 ? sA / A : 0.0;
            double sA1 = 0; for (int j = 0; j < strands.Count && j < fs1.Count; j++) if (fs1[j] > 0) sA1 += strands[j].Area * fs1[j];
            double f1_cg = A != 0 ? sA1 / A : 0.0;
            double fdc = f1_cg + n * (-sig1(ycg));
            return (k, f_cg - fdc, true);
        }

        /// <summary>Live-load deflection of the combination's live load ld. See solver.py _live_deflection:
        /// "pci" (default) bilinear with one Icr at the point of maximum total moment; "bilinear" (Eriksson);
        /// "fibre": stage-2 curvatures from the staged strain-compatibility analysis.</summary>
        List<double> LiveDeflection(SimpleBeam beam, Loading ld, List<PyDict> ps, Dictionary<string, Loading> loads)
        {
            double mid = L / 2;
            double fr = C.Fr * Dt.Concrete.LightweightLambda * Math.Sqrt(Dt.Concrete.Fc);
            string mode = C.LiveDeflCracked ?? "pci";
            bool bilinear = mode != "fibre";
            var xs = new List<double>(); var ks = new List<double>(); var ke = new List<double>(); var kc = new List<double>();
            var mls = new List<double>(); var mas = new List<double>(); var icrs = new List<double?>();
            var dfps = new List<double[]>();
            double frac = 0.0;
            for (int i = 0; i < ps.Count; i++)
            {
                var st = ps[i];
                double x = st.D("x");
                double Mnc = 0; foreach (var k in new[] { "SW", "Dt", "Dnc" }) Mnc += beam.VM(loads[k], x).Item2;
                double Mdc = 0; foreach (var k in Sustained) Mdc += beam.VM(loads[k], x).Item2;
                double Ml = beam.VM(ld, x).Item2;
                var cp = SectionAt(x).Item2;
                xs.Add(x);
                if (bilinear)
                {
                    // cracked section wherever the bottom is in tension (Eriksson's CompositeCracked)
                    var (_, d_fps0, _) = CrackedPoint(i, st, Mnc, Mdc, Mdc + Ml, 0.0);
                    double fb = LastFb;
                    bool cracked0 = fb > fr && st.D("P") > 0 && SectionAt(x).Item1.U == null;
                    ke.Add(Ml / (Ec * cp.I));
                    kc.Add(LastIcr > 0 ? Ml / (Ec * LastIcr) : ke[ke.Count - 1]);
                    mls.Add(Ml);
                    mas.Add(Mnc + Mdc + Ml);
                    icrs.Add(0 < LastIcr && LastIcr < cp.I - 1e-9 ? LastIcr : (double?)null);
                    if (Ml > 1e-6 * Py.Max(1.0, Math.Abs(Mnc) + Math.Abs(Mdc)))
                        frac = Py.Max(frac, (fb - fr) * cp.Sb / Ml);
                    dfps.Add(cracked0 ? new[] { d_fps0, x } : new[] { 0.0, x });
                    continue;
                }
                double k_d = Mdc / (Ec * cp.I);
                var (k_dl, d_fps, cracked) = CrackedPoint(i, st, Mnc, Mdc, Mdc + Ml);
                ks.Add(k_dl - k_d);
                dfps.Add(cracked ? new[] { d_fps, x } : new[] { 0.0, x });
            }
            var mx = Solver.NearMax(dfps, t => t[0], t => t[1]);   // solver.near_max (plateaus: largest x)
            LastDfps = (mx[0], mx[1]);
            if (bilinear)
            {
                frac = Py.Min(1.0, Py.Max(0.0, frac));
                LastCrackedFraction = frac;
                if (mode == "pci" && frac > 0)
                {
                    // PCI Design Handbook: one Icr, the cracked section at the point of maximum moment,
                    // over the whole member
                    int j = Py.MaxBy(Enumerable.Range(0, mas.Count), k => mas[k]);
                    double? icr = icrs[j];
                    if (!(icr.HasValue && icr.Value != 0))
                    {
                        var nz = icrs.Where(v => v.HasValue && v.Value != 0).Select(v => v!.Value).ToList();
                        icr = nz.Count > 0 ? Py.Min(nz) : (double?)null;
                    }
                    if (icr.HasValue && icr.Value != 0)
                        kc = mls.Select(m => m / (Ec * icr.Value)).ToList();
                }
                ks = ke.Zip(kc, (a, b) => (1 - frac) * a + frac * b).ToList();
            }

            double Curv(double x)
            {
                for (int j = 1; j < xs.Count; j++)
                {
                    if (x <= xs[j])
                    {
                        double t = xs[j] > xs[j - 1] ? (x - xs[j - 1]) / (xs[j] - xs[j - 1]) : 0.0;
                        return ks[j - 1] + t * (ks[j] - ks[j - 1]);
                    }
                }
                return ks[ks.Count - 1];
            }
            return beam.Deflection(Curv, DeflX ?? new List<double> { mid }).ToList();
        }

        void DeflectionSummary(StageResult res)
        {
            var d = res.Deflection!;
            var dt = Dt;
            double span = dt.Span;
            double xa = dt.BearingStart, xb = L - dt.BearingEnd;
            // Eriksson checks every point against span / n (its AllowableLive/TotalDeflection is constant
            // along the member, overhangs included). A real cantilever (overhang longer than the member
            // depth) is checked here against 2 x overhang / n; a bearing set-back shorter than the depth
            // is a stub, not a cantilever, and stays on span / n.
            double depth = H + dt.Topping.Thickness;

            double Allow(double x, double n)
            {
                // span / n inside the bearings and on short stubs; 2 x overhang / n on a cantilever.
                if (x < xa - 1e-6 && xa > depth)
                    return 2 * xa / n;
                if (x > xb + 1e-6 && L - xb > depth)
                    return 2 * (L - xb) / n;
                return span / n;
            }

            var xs = Dl(d["profile_x"]);
            var dead_p = Dl(d["dead_profile_in"]);
            var lpd = d["live_profile_in"] as PyDict;
            var live_p = new List<List<double>>();
            if (lpd != null && lpd.Count > 0)
                foreach (var kv in lpd) live_p.Add(Dl(kv.Value));
            else
                live_p.Add(xs.Select(_ => 0.0).ToList());
            // most downward live and total deflection anywhere along the member (Eriksson's summary values)
            double live = Py.Min(live_p.Select(v => Py.Min(v)));
            double total = Py.Min(live_p.Select(v => Py.Min(dead_p.Zip(v, (a, b) => a + b))));
            // governing point: largest downward deflection / allowable there (upward movement - camber,
            // or a stub lifting as the span sags - is not a deflection failure)
            var cl = new List<double[]>();
            foreach (var v in live_p)
                for (int j = 0; j < xs.Count; j++)
                    if (v[j] < 0) cl.Add(new[] { -v[j] / Allow(xs[j], C.DeflLiveLimit), xs[j], v[j] });
            var worst_l = MaxTuple(cl, new[] { 0.0, L / 2, 0.0 });
            var ct = new List<double[]>();
            foreach (var v in live_p)
                for (int j = 0; j < xs.Count; j++)
                    if (dead_p[j] + v[j] < 0) ct.Add(new[] { -(dead_p[j] + v[j]) / Allow(xs[j], C.DeflTotalLimit), xs[j], dead_p[j] + v[j] });
            var worst_t = MaxTuple(ct, new[] { 0.0, L / 2, 0.0 });
            res.Summary["defl_dead_longterm_in"] = d["dead_longterm_in"];
            res.Summary["defl_live_in"] = live;
            res.Summary["defl_total_in"] = total;
            res.Summary["defl_live_allow_in"] = Allow(worst_l[1], C.DeflLiveLimit);
            res.Summary["defl_total_allow_in"] = Allow(worst_t[1], C.DeflTotalLimit);
            res.Summary["defl_live_ratio"] = worst_l[0];
            res.Summary["defl_total_ratio"] = worst_t[0];
            // value and location of the governing point (same location as the allowable above)
            res.Summary["defl_live_check_in"] = worst_l[2];
            res.Summary["defl_live_check_x_in"] = worst_l[1];
            res.Summary["defl_total_check_in"] = worst_t[2];
            res.Summary["defl_total_check_x_in"] = worst_t[1];
            res.Summary["release_camber_in"] = d["release_camber_in"];
            res.Summary["erection_camber_in"] = d["erection_net_in"];
            res.Summary["defl_total_down_in"] = Py.Min(0.0, total);
            double[] dfps;
            var dd = d.Get("delta_fps") as PyDict;
            if (dd != null && dd.Count > 0)
                dfps = Solver.NearMax(dd.Values.Select(TupleToArray), t => t[0], t => t[1]);
            else
                dfps = new[] { 0.0, 0.0 };
            res.Summary["delta_fps_psi"] = dfps[0];
            res.Summary["delta_fps_at_x"] = dfps[1];
            if (res.Summary.Get("service_class") as string == "C" && dfps[0] > 36000)
                res.Messages.Add($"Class C failure: delta fps {Py.F(dfps[0] / 1000, ".1f")} ksi exceeds 36 ksi");
            if (worst_l[0] > 1.0)
                res.Messages.Add("Live load deflection exceeds the allowable limit");
            if (worst_t[0] > 1.0)
                res.Messages.Add("Total deflection exceeds the allowable limit");
        }
    }
}
