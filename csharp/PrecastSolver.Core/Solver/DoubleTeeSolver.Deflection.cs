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
        /// <summary>Total moment at first cracking of the bottom fibre (composite), lb-in:
        /// Mnc + Sb,c (fr + fpe - Mnc / Sb,nc). With criteria.cracked_prestress = "eriksson" (.ebf imports)
        /// it is staged, as Eriksson Beam's Cracking.CrackingMoment (README 17): where the non-composite
        /// load alone cracks the precast (Mnc &gt; Sb,nc (fr + fpe)) it is the moment that cracks it,
        /// Sb,nc (fr + fpe) - the larger of the two.</summary>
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
            double mcr = Mnc + cp.Sb * (fr + fpe - Mnc / nc.Sb);
            if ((C.CrackedPrestress ?? "consistent") == "eriksson")
                mcr = Py.Max(mcr, nc.Sb * (fr + fpe));
            return mcr;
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
            Func<Func<double, double>, List<double>> D = k => Deflect(beam, k, defX, inplace: true).ToList();
            var p_ps = D(PsCurvature(psCam, Eci));
            double base_ps_release = Deflect(beam, PsCurvature(psRel, Eci), mid);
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
            // criteria.total_defl_dead = "combination" (Eriksson Beam, .ebf imports): the long-term dead-load
            // deflections of each combination's total are scaled by its dead-load factor (0.6D: 0.6), a sustained
            // roof load by its R factor (absent from 1.0D); the camber is not scaled. "full" (default): the
            // dead-load deflection is that of the full sustained load in every combination (ACI 318-14 24.2).
            var dead_c = new Dictionary<string, List<double>>();
            var deadOrder = new List<string>();
            if (C.TotalDeflDead == "combination")
            {
                var p_own = new Dictionary<string, List<double>>();
                foreach (var k in Sustained) p_own[k] = D(LoadCurvature(beam, loads[k], Ec, true));
                foreach (var combo in Combos("service"))
                {
                    double fd = ComboFactor(combo, "Dc");
                    var fo = new List<(string, double)>();
                    foreach (var k in Sustained)
                        if (k != "Dc") fo.Add((k, ComboFactor(combo, k)));
                    var lst = new List<double>();
                    for (int j = 0; j < p_ps.Count; j++)
                    {
                        double s = 0;
                        foreach (var (k, f) in fo) s += f * dm.InplaceDl * p_own[k][j];
                        lst.Add(m_ps * p_ps[j] + fd * (m_sw * p_sw[j] + dm.InplaceTopping * p_dt[j] + dm.InplaceDl * p_dnc[j]
                                                       + dm.InplaceDl * p_own["Dc"][j])
                                + s);
                    }
                    if (!dead_c.ContainsKey(combo.Label)) deadOrder.Add(combo.Label);
                    dead_c[combo.Label] = lst;
                }
            }
            var live = new PyDict();
            var live_p = new Dictionary<string, List<double>>();     // live-load deflection (the live check)
            var trans_p = new Dictionary<string, List<double>>();    // deflection of every transient load (the total check)
            var liveOrder = new List<string>();
            var dfps = new PyDict();
            var cfrac = new PyDict();       // cracked fraction f of the bilinear deflection of every transient load
            // criteria.live_defl_cases = "L" (Eriksson Beam, .ebf imports): the live-load deflection is that of
            // the floor live load L alone (its patterns included); roof, wind and seismic loads of the combination
            // count in the total deflection only. "all" (default): every transient load in both.
            bool only_l = C.LiveDeflCases == "L";
            // Eriksson's stage-wise cracking of the dead-load deflection (.ebf imports; README 17): each
            // combination's dead-load profile takes the cracked share of its Dnc, topping-weight and composite
            // dead-load stages
            bool staged = StagedCracking() && dead_c.Count > 0;
            var sfrac = new PyDict();       // cracked fraction of every loading stage (Dnc, topping weight, composite dead, transient)
            foreach (var combo in Combos("service"))
            {
                var ld = new Loading();
                var ld_l = new Loading();
                bool other = false;
                foreach (var k in LiveCases)
                {
                    if (Sustained.Contains(k))
                        continue;
                    double f = ComboFactor(combo, k);
                    if (f != 0)
                    {
                        ld = ld + loads[k].Scaled(f);
                        if (Solver.L_CASES.Contains(k))
                            ld_l = ld_l + loads[k].Scaled(f);
                        else
                            other = other || (loads[k].Segments.Count > 0 || loads[k].Points.Count > 0 || loads[k].Moments.Count > 0);
                    }
                }
                LastCrackedFraction = 0.0;
                if (!trans_p.ContainsKey(combo.Label)) liveOrder.Add(combo.Label);
                // live-load regain (README 42)
                var psc = PsService != null && PsService.TryGetValue(combo.Label, out var pv) ? pv : ps;
                trans_p[combo.Label] = LiveDeflection(beam, ld, psc, loads, combo: combo);
                dfps[combo.Label] = LastDfps;
                double cf = LastCrackedFraction ?? 0.0;
                cfrac[combo.Label] = cf;
                // the transient stage's fraction; also where the combination has no transient load (1.0D: no
                // deflection depends on it) with Eriksson's stage rule (live_defl_cracked = "bilinear": from zero
                // stress where the prestress and the non-composite dead load alone crack the member, else 1 where
                // the sustained load cracks it; README 17), but not on the unsymmetric riser's biaxial branch,
                // whose empty stage is not modelled (README 18)
                bool loaded = ps.Any(st => Math.Abs(beam.VM(ld, st.D("x")).Item2) > 1e-6);
                bool emptyOk = C.LiveDeflCracked == "bilinear" && !(Dt.UnsymmetricBending && !HasTopping);
                var sf = new List<object?> { null, null, null, loaded || emptyOk ? (object?)cf : null };
                sfrac[combo.Label] = sf;
                if (staged)
                {
                    var (fk, d_cr) = DeadStageCracking(beam, psc, loads, combo, LastIcrPoints!, ld);
                    for (int j = 0; j < 3; j++) sf[j] = fk[j];
                    var dc = dead_c[combo.Label];
                    int nn = Math.Min(dc.Count, d_cr.Count);
                    var sum = new List<double>(nn);
                    for (int j = 0; j < nn; j++) sum.Add(dc[j] + d_cr[j]);
                    dead_c[combo.Label] = sum;
                }
                // the floor live load's share, in the cracked state of the combination's whole transient load
                live_p[combo.Label] = only_l && other
                    ? LiveDeflection(beam, ld, psc, loads, part: ld_l, combo: combo)
                    : trans_p[combo.Label];
                live[combo.Label] = live_p[combo.Label][0];
            }
            // erection: PCI multipliers on release camber, self weight and non-composite dead load placed before erection
            double erectCamber = dm.ErectionCamber * base_ps_release;
            double erectSw = dm.ErectionSw * (base_sw + base_dnc);
            var liveProfile = new PyDict();
            foreach (var k in liveOrder) liveProfile[k] = live_p[k].Skip(1).ToList();
            var transProfile = new PyDict();
            foreach (var k in liveOrder) transProfile[k] = trans_p[k].Skip(1).ToList();
            var deadByCombo = new PyDict();
            foreach (var k in deadOrder) deadByCombo[k] = dead_c[k].Skip(1).ToList();
            return new PyDict
            {
                ["release_camber_in"] = base_ps_release + base_sw, ["base_ps_in"] = base_ps, ["base_sw_in"] = base_sw,
                ["base_topping_in"] = base_dt, ["base_dnc_in"] = base_dnc, ["base_dc_in"] = base_dc,
                ["erection_net_in"] = erectCamber + erectSw,
                ["dead_longterm_in"] = dead, ["live_in"] = live, ["delta_fps"] = dfps,
                ["cracked_fraction"] = cfrac,   // f of the bilinear live deflection, per combination
                // per combination, the cracked fraction of each loading stage: Dnc, topping weight,
                // composite dead load (Eriksson's staged rule only, else None) and the transient loads
                // (cracked_fraction); None where the stage has no load
                ["stage_cracked_fraction"] = sfrac,
                ["profile_x"] = DeflX.Skip(1).ToList(), ["dead_profile_in"] = dead_p.Skip(1).ToList(),
                ["live_profile_in"] = liveProfile,
                ["transient_profile_in"] = transProfile,
                ["dead_profile_by_combo_in"] = deadByCombo,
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
        /// SectionProperties.CompositeCracked); "consistent" (default) takes Aps min(fse, fdc).
        /// With criteria.cracked_prestress = "eriksson" (.ebf imports) the point is analysed instead as
        /// Eriksson Beam does (_eriksson_cracked: one strain profile, decompression from the loss
        /// stresses, a fictitious topping force, its neutral-axis bisection; README item 17).
        /// top=True (Eriksson's analysis only, its Service.DeltaFps and CompositeCracked): a hogging point
        /// (total moment &lt; 0) is analysed from its top face (_eriksson_cracked; README item 17).</summary>
        public (double k, double dfps, bool cracked) CrackedPoint(int i, PyDict st, double Mnc, double Mdc, double McTotal, double? fr = null,
                                                                  bool top = false)
        {
            double x = st.D("x");
            var (nc, cp) = SectionAt(x);
            double P = st.D("P"), ycg = st.D("ycg");
            double e = nc.Yb - ycg;
            double frv = fr ?? C.Fr * Dt.Concrete.LightweightLambda * Math.Sqrt(Dt.Concrete.Fc);
            double fb = -P / nc.A - P * e / nc.Sb + Mnc / nc.Sb + McTotal / cp.Sb;
            LastFb = fb;
            bool eriksson = (C.CrackedPrestress ?? "consistent") == "eriksson";
            // unsymmetric sections stay elastic (I_eff); the fibre model assumes symmetric bending.
            // Eriksson's analysis decides cracking itself (fr = 0: no gross-section test)
            bool cracked = (fb > frv || (eriksson && frv <= 0)) && P > 0 && nc.U == null;
            LastBarStress = new List<(MildBar, double)>();
            LastIcr = cp.I;
            LastCrackFace = cracked ? "bottom" : null;   // the cracked face (_eriksson_cracked: "top")
            if (!cracked)
                return (McTotal / (Ec * cp.I), 0.0, false);
            if (eriksson)
                return EriksonCracked(st, nc, cp, Mnc, McTotal, top);
            var fs = FibreSectionOf();
            double n = Eps / Ec;
            // the precast carries Aps min(fse, fdc) (fdc: decompression stress of the strands under the
            // prestress, the non-composite loads and the sustained composite loads)
            double Ms = SustainedCompositeMoment(x);
            double f_cg = -P / nc.A + (P * e - Mnc) * (ycg - nc.Yb) / nc.I - Ms * (ycg - cp.Yb) / cp.I;
            var lt = Dl(st["lt"]);
            var fse_i = Dl(st["fse_i"]);
            var strands = Dt.Strands;
            double Aps = 0;
            for (int j = 0; j < strands.Count && j < lt.Count; j++) Aps += strands[j].Area * BondFraction(strands[j], x, lt[j]);
            double P_dc = P - Aps * n * f_cg;
            P = Py.Min(P, P_dc);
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

        TransformedCrackedSection EriksonSection()
        {
            if (_eriSection == null)
            {
                var g = Geom;
                var regions = new List<(IList<List<(double, double)>> Solids, IList<List<(double, double)>> Voids, double W)>
                {
                    (g.Solids, g.Voids, 1.0),
                };
                if (HasTopping && TopPolys.Count > 0)
                    regions.Add((TopPolys, new List<List<(double, double)>>(), NTop));
                _eriSection = new TransformedCrackedSection(regions, g.Ymin, HasTopping ? Hc : H);
            }
            return _eriSection;
        }

        /// <summary>Eriksson Beam's cracked analysis (criteria.cracked_prestress = "eriksson"; found black-box
        /// on Service.DeltaFps and SectionProperties.CompositeCracked, README item 17). See solver.py
        /// _eriksson_cracked.
        /// top=True (Eriksson's face rule, its Service.DeltaFps and CompositeCracked; README item 17): the
        /// face is that of the point's total moment Mnc + Mc - at a hogging point (&lt; 0) the top. The point
        /// is then cracked when that section has tension at the top, and analysed as the mirror image - the
        /// concrete below the axis in compression, the same steel, floor and delta fps (n x the concrete
        /// stress at the strand force centroid), its Height c the bisection variable over [T, h] with
        /// the axis at c - T above the bottom (T the topping depth, 0 untopped: the axis within the precast)
        /// - without the topping force; a hogging point with tension at the bottom only is not cracked, nor
        /// a topped one whose precast has no tension with the axis at its top (the topping alone in tension).
        /// The crack-control rows use it (_crack_control); the cracked deflections take the same top-face
        /// analysis at hogging points only with criteria.hogging_defl_icr = "eriksson" (_hogging_cracked_I).
        /// Returns (curvature of Mc_total, delta fps, cracked).</summary>
        (double, double, bool) EriksonCracked(PyDict st, Props nc, Props cp, double Mnc, double McTotal, bool top = false)
        {
            double Ec_ = Ec;
            double n = Eps / Ec_;
            double P = st.D("P"), ycg = st.D("ycg");
            var (steel, bar_list) = EriksonSteel(st);
            int ns = steel.Count - bar_list.Count;
            double N = 0.0, M = Mnc + McTotal;
            // hogging: below zero by more than round-off (at an inflection point that falls on an analysis point
            // Eriksson's own Mz is a round-off +-1e-3 lb-in, and it runs no top-face analysis there)
            top = top && M < -1e-6 * Py.Max(1.0, Math.Abs(Mnc) + Math.Abs(McTotal));
            if (HasTopping && TopPolys.Count > 0 && !top)
            {
                double A_top = 0; foreach (var p in TopPolys) A_top += Section.PolygonTerms(p).Item1;
                double T = Hc - H;
                double ym = H + T / 2;
                double e = nc.Yb - ycg;
                double k = (P * e - Mnc) / nc.I;
                double sig1 = -P / nc.A + k * (ym - nc.Yb);
                double R = NTop * A_top * sig1;
                N = R;
                M = M - (R * ym + NTop * k * A_top * T * T / 12.0);
            }
            // top-cracked on a topped member: Eriksson's bisection runs its Height over [T, h], the trial axis the
            // topping depth T below it - anywhere in the precast, never in the topping; uncracked where an axis at
            // the precast's top has no tension there (README item 17)
            var tcs0 = EriksonSection();
            var (cracked, c, A, cy, I, sig) = tcs0.Analyse(steel, N, M, top: top,
                                                           topOffset: top && HasTopping ? Hc - H : 0.0);
            LastCrackFace = tcs0.Face;
            I = PMax(I, Solver.ERIKSSON_ICR_FLOOR * cp.I);
            LastCrackedProps = (A, cy, I, c);
            if (!cracked)
                return (McTotal / (Ec_ * cp.I), 0.0, false);
            LastIcr = I;
            var lbs = new List<(MildBar, double)>();
            for (int j = 0; j < bar_list.Count && ns + j < steel.Count; j++)
            {
                var (y, a, nb, f0, wd) = steel[ns + j];
                lbs.Add((bar_list[j], f0 + nb * sig(y)));
            }
            LastBarStress = lbs;
            // curvature of the composite moment: the profile's curvature less that of the uncracked section
            // without it (the profile is counted from decompression, the stage-2 curvature from Mc = 0)
            var tcs = EriksonSection();
            var sig0 = tcs.State(tcs.Ybot - 1e-6, steel, N, M - McTotal).Sig;
            return ((sig(0.0) - sig(1.0) - sig0(0.0) + sig0(1.0)) / Ec_, n * sig(ycg), true);
        }

        /// <summary>Steel of Eriksson's cracked analysis at st["x"] (_eriksson_cracked): (y, area, modular ratio,
        /// stress at zero strain, weight of the concrete it displaces) of every bonded strand, then of every
        /// bonded bar (precast_only: the bars in the precast only); and the bars' list.</summary>
        (List<(double Y, double A, double Ns, double F0, double Wd)>, List<MildBar>) EriksonSteel(PyDict st, bool precastOnly = false)
        {
            double x = st.D("x");
            double Ec_ = Ec, Eps_ = Eps;
            double n = Eps_ / Ec_;
            var Lo = st.Get("losses", new PyDict()) as PyDict ?? new PyDict();
            var lo = C.Losses;
            double sl;
            if (lo.Method.ToUpperInvariant() == "MANUAL")
                sl = lo.Kcr != 0 ? Lo.D("CR", 0.0) * Ec_ / (lo.Kcr * Eps_) : 0.0;
            else
                sl = Lo.D("fcir", 0.0) + Lo.D("fcds", 0.0);
            var steel = new List<(double Y, double A, double Ns, double F0, double Wd)>();
            var fse_i = Dl(st["fse_i"]);
            var lts = Dl(st["lt"]);
            int m = Math.Min(Dt.Strands.Count, Math.Min(fse_i.Count, lts.Count));
            for (int j = 0; j < m; j++)
            {
                var s = Dt.Strands[j];
                double fse = fse_i[j], lt_s = lts[j];
                double f = BondFraction(s, x, lt_s);
                // a strand at its debond point (f = 0) is in the section as steel without prestress, as in
                // the uncracked section (_bonded_key, past_debond: with debond_point_test = "fraction" not at an end
                // debond point whose x/L rounds past 1 - de/L; README items 17, 41)
                if (f > 0 || PastDebond(s, x))
                    steel.Add((s.YAt(x), s.Area, n, f * (fse + n * sl), 1.0));
            }
            double long_term = Lo.D("SH", 0.0) + Lo.D("CR", 0.0);
            var bar_list = BarsAt(x).Select(j => Dt.Bars[j]).ToList();
            if (precastOnly)
                bar_list = bar_list.Where(b => b.Y <= H).ToList();
            foreach (var b in bar_list)
            {
                double Es_b = BarSteel(b).Es;
                // a bar in the topping: developed in the topping concrete (bar_ld); it displaces concrete at the
                // precast's modulus like every other steel here, not the topping's (Eriksson, probes "PR DT bars
                // topping6 y33 / y37" and "DT bars topping": Icr and delta fps exact with 1.0, up to 0.7 % off with
                // n_top; README 30)
                double dv = BarDeveloped(b, x, Dt.Concrete.Fc);
                steel.Add((b.Y, b.Area, Es_b / Ec_, -long_term * Es_b / Eps_ * dv, 1.0));
            }
            return (steel, bar_list);
        }

        /// <summary>Eriksson Beam's stage-wise cracked dead-load deflection (README 17) is on with its cracked
        /// analysis (cracked_prestress = "eriksson"), its bilinear live rule (live_defl_cracked =
        /// "bilinear") and each combination's own dead load (total_defl_dead = "combination"): the .ebf
        /// import's options.</summary>
        bool StagedCracking()
        {
            return (C.CrackedPrestress ?? "") == "eriksson" && (C.LiveDeflCracked ?? "") == "bilinear"
                   && (C.TotalDeflDead ?? "") == "combination";
        }

        /// <summary>fr of the cracked live / total deflection (every stage's cracked fraction): 7.5 lambda sqrt(f'c)
        /// (ACI 24.2.3.5); Eriksson's without lambda (criteria.lambda_rules = "eriksson", README 23).</summary>
        double DeflFr()
        {
            var con = Dt.Concrete;
            double lam = C.LambdaRules == "eriksson" ? 1.0 : con.LightweightLambda;
            return C.Fr * lam * Math.Sqrt(con.Fc);
        }

        /// <summary>Eriksson's NonCompositeCracked Izz at st["x"] (README 17): its cracked analysis
        /// (_eriksson_cracked) of the precast alone - the same strand and precast-bar prestrains, no
        /// topping force - under the non-composite moment Mnc, not below ERIKSSON_ICR_FLOOR = 5 % of the
        /// uncracked transformed precast I (as _eriksson_cracked); the uncracked transformed precast I
        /// where the precast stays uncracked, has no prestress or no sagging moment.</summary>
        double NcCrackedI(PyDict st, double Mnc)
        {
            var nc = SectionAt(st.D("x")).Item1;
            if (Mnc < 0 && HoggingIcrOn())
            {
                // hogging (criteria.hogging_defl_icr = "eriksson"): the precast's top-cracked section under Mnc
                double? hi = HoggingCrackedI(st, Mnc, precastOnly: true);
                return hi.HasValue && hi.Value != 0 ? hi.Value : nc.I;
            }
            if (st.D("P") <= 0 || Mnc <= 0 || nc.U != null)
                return nc.I;
            var (steel, _) = EriksonSteel(st, precastOnly: true);
            var an = EriksonNcSection().Analyse(steel, 0.0, Mnc);
            return an.Cracked ? PMax(an.I, Solver.ERIKSSON_ICR_FLOOR * nc.I) : nc.I;
        }

        TransformedCrackedSection EriksonNcSection()
        {
            if (_eriNcSection == null)
            {
                var g = Geom;
                _eriNcSection = new TransformedCrackedSection(
                    new List<(IList<List<(double, double)>> Solids, IList<List<(double, double)>> Voids, double W)> { (g.Solids, g.Voids, 1.0) },
                    g.Ymin, H);
            }
            return _eriNcSection;
        }

        /// <summary>Eriksson's top-cracked section at hogging points in the cracked deflection (README 17): with
        /// criteria.hogging_defl_icr = "eriksson" (.ebf imports), its cracked analysis (cracked_prestress =
        /// "eriksson") and the bilinear Icr(x) (live_defl_cracked = "bilinear").</summary>
        internal bool HoggingIcrOn()
        {
            var c = C;
            return c.HoggingDeflIcr == "eriksson" && c.CrackedPrestress == "eriksson" && c.LiveDeflCracked == "bilinear";
        }

        /// <summary>Eriksson Beam's cracked section at a hogging point (README item 17; its CompositeCracked Izz
        /// where the combination's total moment M is negative, its NonCompositeCracked of a topped member under
        /// a negative non-composite moment with precast_only): the mirror image of _eriksson_cracked -
        /// one linear strain profile, the precast's concrete in compression below the neutral axis (the
        /// topping, on the tension side, has no part in it and no fictitious force), every bonded strand at
        /// its decompression prestress and every bonded bar at its shrinkage / creep prestrain (the precast's
        /// bars only with precast_only), the steel displacing the concrete below the axis; the axis anywhere in
        /// the precast, by the bisection of the crack-control rows' top-face analysis (_eriksson_cracked with
        /// top=True: TransformedCrackedSection.analyse(top=True), its Height over [T, h] on a topped member)
        /// until the concrete stress there is below 1 psi; cracked when the uncracked section has tension at
        /// the top (on a topped member also at the precast's top with the axis there). Its I is not below
        /// ERIKSSON_ICR_FLOOR x the uncracked transformed composite I (the precast's with precast_only).
        /// Eriksson reports CompositeCracked's Height as c plus the topping depth on a topped member,
        /// NonCompositeCracked's as c (the precast's H where uncracked). None where the section stays
        /// uncracked, M &gt;= 0 (the caller leaves out a round-off moment, as _eriksson_cracked's face rule), there
        /// is no prestress or the section is unsymmetric (no cracked analysis, as in sagging).</summary>
        double? HoggingCrackedI(PyDict st, double M, bool precastOnly = false)
        {
            var (nc, cp) = SectionAt(st.D("x"));
            if (st.D("P") <= 0 || M >= 0 || nc.U != null)
                return null;
            var (steel, _) = EriksonSteel(st, precastOnly: precastOnly);
            TransformedCrackedSection tcs;
            double T;
            if (precastOnly)
            {
                tcs = EriksonNcSection();
                T = 0.0;
            }
            else
            {
                tcs = EriksonSection();
                T = HasTopping ? Hc - H : 0.0;
            }
            var an = tcs.Analyse(steel, 0.0, M, top: true, topOffset: T);
            if (!an.Cracked)
                return null;
            return PMax(an.I, Solver.ERIKSSON_ICR_FLOOR * (precastOnly ? nc.I : cp.I));
        }

        /// <summary>Station i is one of the in-place stage's own (self.inplace_xr; every station when None).</summary>
        bool InPlaceStation(int i) => InplaceXr == null || InplaceXr.Contains(Py.Round(Xr[i], 9));

        /// <summary>Eriksson Beam's cracked fraction of one loading stage at st["x"] before its max over the
        /// member and the 0..1 clamp (percentCracked, README 17): (se - fr) / (se - ss). See solver.py
        /// _stage_crack_ratio. Where the combination's service stress cracks the bottom fibre, the prestress's
        /// lateral bending (lateral_ps_tension, README 18) is added at every vertex (se at the worst bottom corner).
        ///
        /// live (the live-load stage): where the prestress and the whole non-composite dead load - self weight,
        /// topping weight and Dnc with the combination's dead-load factor, start[0]; the lateral term added
        /// where the stage's end cracks the bottom - already exceed fr at one of those vertices (the
        /// prestress tensioning the bottom: strands above the centroid), Eriksson measures the live stage
        /// from zero stress instead, (se - fr) / se (found black-box on top-strand spandrels and members with
        /// Dnc / a topping, README 17; the dead-load stages keep (se - fr) / (se - ss)).
        /// start, end: (non-composite, composite) moments. gate: the (non-composite, composite) moments of
        /// the combination's whole service load - dead and transient - whose bottom stress (without the
        /// term) above fr adds the term (README 17, 18: a dead-load stage of a combination its transient
        /// load cracks takes it, also where the dead load alone stays below fr) and at or below fr leaves
        /// the dead-load stage uncracked (None: a negative transient load keeping the combination under fr);
        /// the stage's end by default (the transient stage, the last). None where the stage does not raise
        /// the stress (se &lt;= ss) or there is no prestress.
        /// flat (with live: the transient stage at a point where it does not sag - no transient load, the 1.0D
        /// combinations, or an upward one, wind suction or uplift): the same zero-stress start where that gate
        /// holds, whatever the sign of the stage's moment, and elsewhere 1 where the stage's end leaves the bottom
        /// over fr - the stage starts and ends cracked (README 17); None where its end is at or below fr.
        /// Where the combination (gate, else end) cracks the top of the composite topping and the precast there
        /// is not Class C (_topping_crack_fr; .ebf imports), every stage takes the topping's fr in place of fr,
        /// on the same precast stresses, and a dead-load stage is not gated; the transient stage there is
        /// (se - fr_top) / se where the prestress and the non-composite dead load alone exceed fr_top (0 where se
        /// is at or below it), elsewhere 1 if dead_cracks (the combination's non-composite dead load cracks the
        /// bottom somewhere against fr_top: _nc_dead_cracks_topping), else none (README 17).</summary>
        double? StageCrackRatio(PyDict st, (double, double) start, (double, double) end, double fr,
                                (double, double)? gate = null, bool live = false, bool flat = false, bool deadCracks = false)
        {
            double P = st.D("P");
            if (P <= 0)
                return null;
            double x = st.D("x");
            var (nc, cp) = SectionAt(x);
            double e = nc.Yb - st.D("ycg");
            double y0 = Geom.Ymin;
            double? frt = ToppingCrackFr(st, gate ?? end);
            if (frt != null)
            {
                fr = frt.Value;
                gate = null;
            }

            double Sv(double y, (double, double) m) =>
                -P / nc.A + (m.Item1 - P * e) * (nc.Yb - (y - y0)) / nc.I + m.Item2 * (cp.Yb - (y - y0)) / cp.I;

            List<(double, double)> verts;
            if (nc.U != null)
                verts = new List<(double, double)> { (0.0, y0) };        // unsymmetric sections: the bottom fibre (biaxial elsewhere)
            else
                // the precast's vertices below the composite transformed centroid (the precast's untopped)
                verts = Geom.Solids.SelectMany(poly => poly).Where(v => v.Item2 - y0 < cp.Yb - 1e-9).ToList();
            // a dead-load stage cracks only where the combination's whole service stress (gate: dead load plus its
            // own transient load, without the term) is above fr - none where a negative transient load (uplift,
            // wind suction) keeps the combination at or below fr, whatever the stage's own end stress (README 17)
            if (gate != null && Sv(y0, gate.Value) <= fr)
                return null;
            double se = Sv(y0, end);
            var lat = Sv(y0, gate ?? end) > fr ? LateralPsTerm(x, st) : null;
            double ss;
            if (lat != null)
            {
                se += Py.Max(verts.Where(v => v.Item2 <= y0 + 1e-9).Select(v => lat(v.Item1)));
                ss = Py.Max(verts.Select(v => Sv(v.Item2, start) + lat(v.Item1)));
            }
            else
                ss = Py.Max(verts.Select(v => Sv(v.Item2, start)));
            if (live && frt != null)
            {
                // the transient stage where the combination cracks the topping's top (README 17)
                double s0 = Py.Max(verts.Select(v => Sv(v.Item2, (start.Item1, 0.0)) + (lat != null ? lat(v.Item1) : 0.0)));
                if (s0 > fr)
                    return se > fr ? (se - fr) / se : (double?)null;
                return deadCracks ? 1.0 : (double?)null;
            }
            if (live && se > fr)
            {
                double s0 = Py.Max(verts.Select(v => Sv(v.Item2, (start.Item1, 0.0)) + (lat != null ? lat(v.Item1) : 0.0)));
                if (s0 > fr)
                    return (se - fr) / se;
                if (flat)
                    return 1.0;      // a stage that does not sag here, starting and ending cracked
            }
            if (se <= ss)
                return null;
            return (se - fr) / (se - ss);
        }

        /// <summary>The cracking stress of the stage fractions at st["x"] where the combination cracks the TOP of the
        /// composite topping (README 17, sub-item "A transient stage that cracks the topping"): the topping's fr,
        /// 7.5 lambda sqrt(f'c,topping) (no lambda with lambda_rules = "eriksson"), where the combination's whole
        /// service state whole = (non-composite, composite) moments puts the top of the topping over it and the
        /// precast there is not Class C (its tension at or under class_t sqrt(f'c)); None elsewhere, untopped,
        /// on unsymmetric sections, without prestress, and unless live_defl_cracked = "bilinear" (.ebf imports).</summary>
        double? ToppingCrackFr(PyDict st, (double, double) whole)
        {
            if (C.LiveDeflCracked != "bilinear" || !HasTopping || st.D("P") <= 0
                || SectionAt(st.D("x")).Item1.U != null)
                return null;
            bool eri = C.LambdaRules == "eriksson";
            var tcon = Dt.Topping.Concrete;
            var con = Dt.Concrete;
            double frt = C.Fr * (eri ? 1.0 : tcon.LightweightLambda) * Math.Sqrt(tcon.Fc);
            var (fb, ft, ftt) = Stresses(st.D("x"), st.D("P"), st.D("ycg"), whole.Item1, whole.Item2, true);
            if (ftt > frt && PMax(fb, ft) <= C.ClassT * (eri ? 1.0 : con.LightweightLambda) * Math.Sqrt(con.Fc))
                return frt;
            return null;
        }

        /// <summary>Whether the prestress and the combination's whole non-composite dead load (fd x (SW + Dt + Dnc))
        /// alone put a precast vertex below the composite centroid over the topping's fr at some in-place
        /// station (README 17, "A transient stage that cracks the topping"); False untopped and unless
        /// live_defl_cracked = "bilinear".</summary>
        bool NcDeadCracksTopping(SimpleBeam beam, List<PyDict> ps, Dictionary<string, Loading> loads, double fd)
        {
            if (C.LiveDeflCracked != "bilinear" || !HasTopping)
                return false;
            bool eri = C.LambdaRules == "eriksson";
            var tcon = Dt.Topping.Concrete;
            double frt = C.Fr * (eri ? 1.0 : tcon.LightweightLambda) * Math.Sqrt(tcon.Fc);
            double y0 = Geom.Ymin;
            for (int i = 0; i < ps.Count; i++)
            {
                var st = ps[i];
                double P = st.D("P");
                if (P <= 0 || !InPlaceStation(i))
                    continue;
                double Mnc0 = 0; foreach (var k in new[] { "SW", "Dt", "Dnc" }) Mnc0 += beam.VM(loads[k], st.D("x")).Item2;
                double Mnc = fd * Mnc0;
                var (nc, cp) = SectionAt(st.D("x"));
                double e = nc.Yb - st.D("ycg");
                foreach (var poly in Geom.Solids)
                    foreach (var (vx, vy) in poly)
                        if (vy - y0 < cp.Yb - 1e-9 && -P / nc.A + (Mnc - P * e) * (nc.Yb - (vy - y0)) / nc.I > frt)
                            return true;
            }
            return false;
        }

        /// <summary>Deflections at self._defl_x from curvatures ks at the points xs (stations or interpolated).</summary>
        List<double> DeflectPoints(SimpleBeam beam, List<double> xs, List<double> ks)
        {
            var at = DeflX ?? new List<double> { L / 2 };
            if (C.DeflectionIntegration == "stations")
            {
                if (InplaceXr != null)
                {
                    // the in-place stage's own stations only (see _deflect)
                    var keep = Enumerable.Range(0, xs.Count).Where(j => InplaceXr.Contains(Py.Round(xs[j] / L, 9))).ToList();
                    xs = keep.Select(j => xs[j]).ToList();
                    ks = keep.Select(j => ks[j]).ToList();
                }
                return beam.DeflectionStations(xs, ks, at);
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
            return Deflect(beam, Curv, at);
        }

        /// <summary>Eriksson Beam's cracked share of the dead-load deflection of one service combination
        /// (criteria: _staged_cracking; README 17). See solver.py _dead_stage_cracking: each stage cracks by its
        /// own fraction f_k, the lateral prestress term wherever the combination's whole service load - these
        /// stages plus its transient load ld - cracks the bottom fibre (README 18); Icr,k for stages 1 and 2
        /// Eriksson's NonCompositeCracked against the transformed precast I - on a topped member the precast's
        /// own cracked I under the whole non-composite moment (_nc_cracked_I), on an untopped one the
        /// combination's cracked section (its NonCompositeCracked is its CompositeCracked there) -, for stage 3
        /// the combination's cracked section (icr_c) against the composite I. Returns ([f1, f2, f3] - None for a
        /// stage without load -, deflections at self._defl_x).</summary>
        (List<double?>, List<double>) DeadStageCracking(SimpleBeam beam, List<PyDict> ps, Dictionary<string, Loading> loads,
                                                         LoadCombination combo, List<double?> icr_c, Loading? ld = null)
        {
            double fr = DeflFr();
            double fd = ComboFactor(combo, "Dc");
            var fsus = new Dictionary<string, double>();
            foreach (var k in Sustained) fsus[k] = ComboFactor(combo, k);
            var pts = new List<(PyDict st, double[] m, double Mnc)>();
            var frac = new double?[] { null, null, null };
            for (int i = 0; i < ps.Count; i++)
            {
                var st = ps[i];
                double x = st.D("x");
                var m = new double[4];
                int q = 0;
                foreach (var k in new[] { "SW", "Dnc", "Dt" }) m[q++] = fd * beam.VM(loads[k], x).Item2;
                double s3 = 0; foreach (var k in Sustained) s3 += fsus[k] * beam.VM(loads[k], x).Item2;
                m[3] = s3;
                double Mnc = m[0] + m[1] + m[2];
                pts.Add((st, m, Mnc));
                // the combination's whole service state: its transient moment on the composite section
                var gate = (Mnc, m[3] + (ld != null ? beam.VM(ld, x).Item2 : 0.0));
                double tiny = 1e-6 * Py.Max(1.0, Math.Abs(Mnc) + Math.Abs(m[3]));
                if (!InPlaceStation(i))
                    continue;        // max over the in-place stage's own stations
                for (int k = 1; k <= 3; k++)
                {
                    if (m[k] <= tiny)
                        continue;
                    frac[k - 1] = frac[k - 1] ?? 0.0;
                    double a = 0; for (int j = 0; j < k; j++) a += m[j];
                    double? r = k < 3 ? StageCrackRatio(st, (a, 0.0), (a + m[k], 0.0), fr, gate: gate)
                                      : StageCrackRatio(st, (Mnc, 0.0), (Mnc, m[3]), fr, gate: gate);
                    if (r != null)
                        frac[k - 1] = Py.Max(frac[k - 1]!.Value, r.Value);
                }
            }
            var fracL = frac.Select(f => f == null ? (double?)null : Py.Min(1.0, Py.Max(0.0, f.Value))).ToList();
            double f1 = fracL[0] ?? 0.0, f2 = fracL[1] ?? 0.0, f3 = fracL[2] ?? 0.0;
            if (!(f1 != 0 || f2 != 0 || f3 != 0))
                return (fracL, Enumerable.Repeat(0.0, (DeflX ?? new List<double> { 0.0 }).Count).ToList());
            double Ec_ = Ec;
            var xs = new List<double>();
            var ks = new List<double>();
            int nPts = Math.Min(pts.Count, icr_c.Count);
            for (int i = 0; i < nPts; i++)
            {
                var (st, m, Mnc) = pts[i];
                double? icr = icr_c[i];
                var (nc, cp) = SectionAt(st.D("x"));
                double k = 0.0;
                if (f1 != 0 || f2 != 0)
                {
                    // untopped: Eriksson's NonCompositeCracked is the combination's CompositeCracked (the
                    // cracked section under the combination's total moment, README 17); topped: the precast
                    // alone under the non-composite moment
                    double inc = HasTopping ? NcCrackedI(st, Mnc) : (icr.HasValue && icr.Value != 0 ? icr.Value : nc.I);
                    k += (f1 * m[1] + f2 * m[2]) * (1.0 / inc - 1.0 / nc.I) / Ec_;
                }
                if (f3 != 0 && icr.HasValue && icr.Value != 0)
                    k += f3 * m[3] * (1.0 / icr.Value - 1.0 / cp.I) / Ec_;
                xs.Add(st.D("x"));
                ks.Add(k);
            }
            return (fracL, DeflectPoints(beam, xs, ks));
        }

        /// <summary>Live-load deflection of the combination's live load ld. See solver.py _live_deflection:
        /// "pci" (default) bilinear with one Icr at the point of maximum total moment; "bilinear" (Eriksson);
        /// "fibre": stage-2 curvatures from the staged strain-compatibility analysis.
        /// part: a share of ld (live_defl_cases = "L"): its deflection, in the cracked state of the whole
        /// transient load ld. combo: the service combination (total_defl_dead = "combination": the sustained
        /// moment takes the combination's own factors).</summary>
        List<double> LiveDeflection(SimpleBeam beam, Loading ld, List<PyDict> ps, Dictionary<string, Loading> loads,
                                    Loading? part = null, LoadCombination? combo = null)
        {
            double fr = DeflFr();
            string mode = C.LiveDeflCracked ?? "pci";
            bool bilinear = mode != "fibre";
            if (part != null && !bilinear)
                // no-tension curvatures: the share is analysed on its own
                return LiveDeflection(beam, part, ps, loads, combo: combo);
            bool byCombo = combo != null && C.TotalDeflDead == "combination";
            double fd = byCombo ? ComboFactor(combo!, "Dc") : 1.0;
            var fsus = new Dictionary<string, double>();
            foreach (var k in Sustained) fsus[k] = byCombo ? ComboFactor(combo!, k) : 1.0;
            var xs = new List<double>(); var ks = new List<double>(); var ke = new List<double>(); var kc = new List<double>();
            var mps = new List<double>(); var mas = new List<double>(); var icrs = new List<double?>();
            var dfps = new List<double[]>();
            double frac = 0.0;
            // where the combination cracks the topping's top: does its non-composite dead load crack the bottom
            // somewhere (README 17, "A transient stage that cracks the topping")
            bool deadCracks = mode == "bilinear" && NcDeadCracksTopping(beam, ps, loads, fd);
            // Eriksson's top-cracked section where the combination's total moment is negative (README 17)
            bool hogIcr = mode == "bilinear" && HoggingIcrOn();
            for (int i = 0; i < ps.Count; i++)
            {
                var st = ps[i];
                double x = st.D("x");
                double Mnc0 = 0; foreach (var k in new[] { "SW", "Dt", "Dnc" }) Mnc0 += beam.VM(loads[k], x).Item2;
                double Mnc = fd * Mnc0;
                double Mdc = 0; foreach (var k in Sustained) Mdc += fsus[k] * beam.VM(loads[k], x).Item2;
                double Ml = beam.VM(ld, x).Item2;
                double Mp = part != null ? beam.VM(part, x).Item2 : Ml;
                var cp = SectionAt(x).Item2;
                xs.Add(x);
                if (bilinear)
                {
                    // cracked section wherever the bottom is in tension (Eriksson's CompositeCracked)
                    var (_, d_fps0, _) = CrackedPoint(i, st, Mnc, Mdc, Mdc + Ml, 0.0);
                    double fb = LastFb;
                    var u = SectionAt(x).Item1.U;
                    bool cracked0 = fb > fr && st.D("P") > 0 && u == null;
                    double icr_x = LastIcr;
                    if (hogIcr && Mnc + Mdc + Ml < -1e-6 * Py.Max(1.0, Math.Abs(Mnc) + Math.Abs(Mdc + Ml)))
                    {
                        // hogging point (below zero by more than round-off, as _eriksson_cracked's face rule): the
                        // top-cracked section (uncracked: no tension at the top) in place of the bottom-cracked one,
                        // at the member's cracked fraction (README 17)
                        double? hi = HoggingCrackedI(st, Mnc + Mdc + Ml);
                        icr_x = hi.HasValue && hi.Value != 0 ? hi.Value : cp.I;
                    }
                    ke.Add(Mp / (Ec * cp.I));
                    kc.Add(icr_x > 0 ? Mp / (Ec * icr_x) : ke[ke.Count - 1]);
                    mps.Add(Mp);
                    mas.Add(Mnc + Mdc + Ml);
                    icrs.Add(0 < icr_x && icr_x < cp.I - 1e-9 ? icr_x : (double?)null);
                    double tiny = 1e-6 * Py.Max(1.0, Math.Abs(Mnc) + Math.Abs(Mdc));
                    double excess;
                    double? fi = null;      // this point's fraction (max over the in-place stage's stations, README 17)
                    if (u != null && !HasTopping)
                    {
                        // unsymmetric section: Ma - Mcr from its biaxial stresses, as its service stresses
                        // (first vertex at fr; README 18, approximate on cracked risers)
                        excess = Mnc + Mdc + Ml - BiaxialMcr(x, st, fr);
                        if (Ml > tiny)
                            fi = excess / Ml;
                    }
                    else if (Ml > tiny)
                    {
                        if (mode == "bilinear")
                        {
                            // Eriksson's cracked fraction of its live-load stage (_stage_crack_ratio): from
                            // the start of the stage - the bottom, or an inverted tee's ledge top where the
                            // dead-load state is hogging -, with the lateral prestress bending at points
                            // cracked by the service stress alone (README 17, 18); from zero stress where the
                            // prestress and the non-composite dead load alone exceed fr (strands above the centroid)
                            fi = StageCrackRatio(st, (Mnc, Mdc), (Mnc, Mdc + Ml), fr, live: true, deadCracks: deadCracks);
                        }
                        else
                            fi = (fb - fr) * cp.Sb / Ml;
                        excess = 0.0;
                    }
                    else
                    {
                        double f_lat = mode == "bilinear" && fb > fr ? LateralPsTension(x, st) : 0.0;
                        excess = fb + f_lat - fr;
                        if (mode == "bilinear" && st.D("P") > 0)
                        {
                            // a transient stage that does not sag here - no transient load (1.0D) or an upward
                            // one (wind suction, uplift): the stage rule at the stage's end stress, whatever the
                            // sign of its moment - from zero stress where the prestress and the non-composite dead
                            // load alone exceed fr, else 1 where the end leaves the bottom over fr (the stage
                            // starts and ends cracked), none where it does not (README 17)
                            fi = StageCrackRatio(st, (Mnc, Mdc), (Mnc, Mdc + Ml), fr, live: true, flat: true, deadCracks: deadCracks);
                            excess = 0.0;
                        }
                    }
                    if (Math.Abs(Ml) <= tiny && excess > 0)
                        // cracked by the sustained load alone where there is no transient moment: (Ma - Mcr) /
                        // Ml -> +infinity, f = 1 (Eriksson's percentCracked of a 1.0D combination; README 18)
                        fi = 1.0;
                    if (fi != null && InPlaceStation(i))
                        frac = Py.Max(frac, fi.Value);
                    dfps.Add(cracked0 ? new[] { d_fps0, x } : new[] { 0.0, x });
                    continue;
                }
                double k_d = Mdc / (Ec * cp.I);
                var (k_dl, d_fps, cracked) = CrackedPoint(i, st, Mnc, Mdc, Mdc + Ml, fr);
                ks.Add(k_dl - k_d);
                dfps.Add(cracked ? new[] { d_fps, x } : new[] { 0.0, x });
            }
            var mx = Solver.NearMax(dfps, t => t[0], t => t[1]);   // solver.near_max (plateaus: largest x)
            LastDfps = (mx[0], mx[1]);
            if (bilinear)
            {
                frac = Py.Min(1.0, Py.Max(0.0, frac));
                LastCrackedFraction = frac;
                // the combination's cracked I per point (its CompositeCracked; None where uncracked) for the
                // cracked composite dead-load stage (_dead_stage_cracking)
                LastIcrPoints = icrs;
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
                        kc = mps.Select(m => m / (Ec * icr.Value)).ToList();
                }
                ks = ke.Zip(kc, (a, b) => (1 - frac) * a + frac * b).ToList();
            }
            return DeflectPoints(beam, xs, ks);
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
            var live_p = new List<(string, List<double>)>();
            if (lpd != null && lpd.Count > 0)
                foreach (var kv in lpd) live_p.Add((kv.Key, Dl(kv.Value)));
            else
                live_p.Add(("", xs.Select(_ => 0.0).ToList()));
            // the total takes every transient load of the combination (live_defl_cases = "L": the live
            // check takes the floor live load only)
            var tpd = d.Get("transient_profile_in") as PyDict;
            var trans_p = new List<(string, List<double>)>();
            if (tpd != null && tpd.Count > 0)
                foreach (var kv in tpd) trans_p.Add((kv.Key, Dl(kv.Value)));
            else
                trans_p = live_p;
            // total deflection profile of each combination: its dead-load profile (total_defl_dead =
            // "combination") or the full one, plus its transient loads
            var dead_c = d.Get("dead_profile_by_combo_in") as PyDict ?? new PyDict();
            var tot_p = new List<List<double>>();
            foreach (var (k, v) in trans_p)
            {
                var dp = dead_c.Has(k) ? Dl(dead_c[k]) : dead_p;
                tot_p.Add(dp.Zip(v, (a, b) => a + b).ToList());
            }
            // most downward live and total deflection anywhere along the member (Eriksson's summary values)
            double live = Py.Min(live_p.Select(v => Py.Min(v.Item2)));
            double total = Py.Min(tot_p.Select(v => Py.Min(v)));
            // governing point: largest downward deflection / allowable there (upward movement - camber,
            // or a stub lifting as the span sags - is not a deflection failure)
            var cl = new List<double[]>();
            foreach (var (_, v) in live_p)
                for (int j = 0; j < xs.Count; j++)
                    if (v[j] < 0) cl.Add(new[] { -v[j] / Allow(xs[j], C.DeflLiveLimit), xs[j], v[j] });
            var worst_l = MaxTuple(cl, new[] { 0.0, L / 2, 0.0 });
            var ct = new List<double[]>();
            foreach (var v in tot_p)
                for (int j = 0; j < xs.Count; j++)
                    if (v[j] < 0) ct.Add(new[] { -v[j] / Allow(xs[j], C.DeflTotalLimit), xs[j], v[j] });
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
