// Port of dt_solver/solver.py, class DoubleTeeSolver (part 1, SOLVER-A): flexural strength
// (flexural_capacity, flexural_capacity_negative, _strand_developed, _flexure_biaxial). See csharp/PORTING.md.
using System;
using System.Collections.Generic;
using System.Linq;

namespace PrecastSolver
{
    public partial class DoubleTeeSolver
    {
        // ------------------------------------------------------------ flexural strength

        /// <summary>phi*Mn (lb-in) at x with strand stress limited by development (ACI 25.4.8 / 21.2.3).
        /// fse_x, lt, fse_dev: per strand. fse_dev is the effective stress used for the
        /// transfer/development ramp (Eriksson: the midspan value); fse_x is the local effective
        /// stress, used for the strain state and for phi. The Whitney block is integrated over the
        /// actual section (topping, precast, voids) by polygon clipping.</summary>
        public (double, PyDict) FlexuralCapacity(double x, IList<double> fse_x, IList<double> lt, IList<double>? fse_dev = null)
        {
            var dt = Dt;
            var sp = dt.StrandSteel;
            fse_x = Each(fse_x);
            lt = Each(lt);
            fse_dev = fse_dev == null ? fse_x : Each(fse_dev);
            if (dt.UnsymmetricBending && !HasTopping)
                return FlexureBiaxial(x, fse_x, lt, fse_dev);
            bool composite = HasTopping;
            double Htot = composite ? Hc : H;
            double fc_pre = dt.Concrete.Fc;
            double fc_top = composite ? dt.Topping.Concrete.Fc : fc_pre;
            double b1 = Solver.Beta1(composite ? fc_top : fc_pre);

            // Force and depth (from the top) of the 0.85 f'c block of depth a.
            (double, double) Compression(double a)
            {
                double y0 = Htot - a;
                double Cc = 0.0, Cq = 0.0;
                if (composite)
                {
                    foreach (var p in TopPolys)
                    {
                        var (ar_, q_) = Shapes.Band(p, y0, Htot + 1e-9);
                        Cc += 0.85 * fc_top * ar_;
                        Cq += 0.85 * fc_top * q_;
                    }
                }
                var (ar, q) = y0 < H ? Geom.Band(PMax(y0, Geom.Ymin), H + 1e-9) : (0.0, 0.0);
                Cc += 0.85 * fc_pre * ar;
                Cq += 0.85 * fc_pre * q;
                return (Cc, Cc != 0 ? Htot - Cq / Cc : 0.0);
            }

            var strands = new List<(int i, Strand s, double dp, (double, double) ends)>();
            for (int i = 0; i < dt.Strands.Count; i++)
            {
                var s = dt.Strands[i];
                if (!Present(s, x))
                    continue;
                var ends = DevEnds(s, x);
                if (PMin(ends.Item1, ends.Item2) <= 0 || fse_x[i] <= 0)
                    continue;
                strands.Add((i, s, Htot - s.YAt(x), ends));
            }
            if (strands.Count == 0)
                return (0.0, PyDict.Of("fps", 0.0, "c", 0.0, "phi", C.PhiFlexure, "dp", 0.0, "Mn", 0.0));
            double phi_t = C.PhiFlexure;
            // bonded bars and mesh wires: elastic-plastic, force limited by development (area x fraction)
            // (bar, depth, developed fraction in tension, in compression: criteria.bar_dev_compression, README 37;
            // topping bars too, in the topping's concrete: probes "T-Inverted T topping bars haunch" and "PR IT stem
            // bars y33 compression", README 30)
            var bars = new List<(MildBar b, double d, double k, double kc)>();
            foreach (var bi in BarsAt(x))
            {
                var b = dt.Bars[bi];
                if (b.UseForFlexure)
                    bars.Add((b, Htot - b.Y, BarDeveloped(b, x, fc_pre), BarDeveloped(b, x, fc_pre, compression: true)));
            }

            bool displaced = C.CompZoneSteel == "eriksson";

            // (F, F d) of the bars in equilibrium, Eriksson's displaced-concrete reduction included (over
            // the developed area, as the bar's own stress: README 37).
            (double, double) BarForces(double c)
            {
                double F = 0.0, Fm = 0.0;
                foreach (var (b, d, kt, kc) in bars)
                {
                    double k = d < c ? kc : kt;
                    var st = BarSteel(b);
                    double f = PMax(-st.Fy, PMin(st.Fy, st.Es * C.Ecu * (d - c) / c));
                    if (displaced && d < c)
                        f -= Py.Copysign(DisplacedStress(Htot - d, C.Ecu * (c - d) / c), f);
                    F += b.Area * k * f;
                    Fm += b.Area * k * f * d;
                }
                return (F, Fm);
            }

            // Eriksson's development model (fitted on the inverted tee and double tees, dev_area_model): the
            // ACI 25.4.8.3 stress ramp f_dev (fse x/lt, then +1000/db psi per in) is taken up to fpu, and a partly
            // developed strand acts as the area A f_dev/fpu at its strain-compatible stress (_strand_developed)

            // Strand force T and moment Tm (each strand at its developed strain-compatible stress: Eriksson's
            // Ap fps and prestress depth), the same in equilibrium (Te, Tme: with the displaced-concrete
            // reduction of strands above the neutral axis, comp_zone_steel = "eriksson"), fps_max, phi
            // from development, and the bars' (F, F d).
            (double T, double Tm, double fps_max, double phi, double F, double Fm, double Te, double Tme) Forces(double c)
            {
                double T = 0.0, Tm = 0.0, Tphi = 0.0, Wphi = 0.0, Te = 0.0, Tme = 0.0;
                double fps_max = 0.0;
                LastStrandF = new List<double>();
                foreach (var (i, s, dp, ends) in strands)
                {
                    double eps = fse_x[i] / sp.Eps + C.Ecu * (dp - c) / c;
                    // developed stress, phi (ACI 21.2.3: 0.75 up to fse, rising to the tension-controlled value
                    // as the strand stress develops), its weight (phi_dev_weight) and the developed fraction of
                    // the area (also for a strand at no stress on Eriksson's strand curve, README 19)
                    var (f, ph, fps, wv, frac) = StrandDeveloped(s, fse_x[i], fse_dev[i], lt[i], ends, eps);
                    LastStrandF.Add(f);
                    T += s.Area * f;
                    Tm += s.Area * f * dp;
                    double w = s.Area * wv;
                    Tphi += w * ph;
                    Wphi += w;
                    double fe = f;
                    if (displaced && dp < c && frac > 0)
                    {
                        // Eriksson: a strand inside the compression zone loses the stress of the concrete at
                        // its level (as displaced concrete), over its developed area -- a strand at no stress
                        // too
                        fe = f - frac * DisplacedStress(Htot - dp, C.Ecu * (c - dp) / c);
                    }
                    Te += s.Area * fe;
                    Tme += s.Area * fe * dp;
                    fps_max = PMax(fps_max, fps);
                }
                var (F, Fm) = BarForces(c);
                // phi from the strands' development only (Eriksson: bars do not raise it)
                return (T, Tm, fps_max, Wphi != 0 ? Tphi / Wphi : phi_t, F, Fm, Te, Tme);
            }

            // beta1 of the compression zone: Eriksson uses beta1 of the area-weighted f'c over the
            // depth c (topping + haunch + precast), reproduced exactly on the inverted tee.
            double B1At(double c)
            {
                if (!composite)
                    return b1;
                double y0 = Htot - c;
                double at = Py.Sum(TopPolys.Select(p => Shapes.Band(p, y0, Htot + 1e-9).Item1));
                double ap = y0 < H ? Geom.Band(PMax(y0, Geom.Ymin), H + 1e-9).Item1 : 0.0;
                return at + ap > 0 ? Solver.Beta1((at * fc_top + ap * fc_pre) / (at + ap)) : b1;
            }

            double lo = 1e-4, hi = Htot / Solver.Beta1(PMax(fc_top, fc_pre));
            double cN;
            for (int it = 0; it < 80; it++)
            {
                cN = (lo + hi) / 2;
                var fr = Forces(cN);
                var (Cb, _) = Compression(PMin(B1At(cN) * cN, Htot));
                if (Cb > fr.Te + fr.F)
                    hi = cN;
                else
                    lo = cN;
            }
            cN = (lo + hi) / 2;
            var (T_, Tm_, fpsMax_, phi_, F_, Fm_, Te_, Tme_) = Forces(cN);
            double aBlk = PMin(B1At(cN) * cN, Htot);
            var (C_, yc) = Compression(aBlk);
            double dp_ = T_ != 0 ? Tm_ / T_ : 0.0;           // depth of the prestress force
            double Mn = Tme_ + Fm_ - (Te_ + F_) * yc;
            // depth of the tension reinforcement force (strands + bars in tension), used for shear d
            var tb = new List<(double f, double d)>();
            foreach (var (b, d, k, _) in bars)
                if (d > cN)
                    tb.Add((b.Area * k * PMin(BarSteel(b).Fy, BarSteel(b).Es * C.Ecu * (d - cN) / cN), d));
            double Ft = Py.Sum(tb.Select(t => t.f));
            // Eriksson's "TensionOnly" d: force-weighted depth of all strands (its PrestressDepth) and the
            // bonded bars in tension
            // mean stress of the strands below the neutral axis (Eriksson's Fps; reference for development)
            var st_t = new List<(double a, double f)>();
            for (int j = 0; j < Math.Min(strands.Count, LastStrandF.Count); j++)
                if (strands[j].dp > cN)
                    st_t.Add((strands[j].s.Area, LastStrandF[j]));
            double fps_t = st_t.Count > 0 ? Py.Div(Py.Sum(st_t.Select(t => t.a * t.f)), Py.Sum(st_t.Select(t => t.a))) : 0.0;
            double d_t = T_ + Ft != 0 ? (Tm_ + Py.Sum(tb.Select(t => t.f * t.d))) / (T_ + Ft) : dp_;
            // tension-controlled check on the extreme tension steel
            var dExt = strands.Select(t => t.dp).ToList();
            foreach (var (b, d, k, _) in bars)
                if (k > 0 && d > cN) dExt.Add(d);
            double dt_ext = Py.Max(dExt);
            double eps_t = C.Ecu * (dt_ext - cN) / cN;
            phi_ = PhiTransition(phi_, eps_t);
            // fps reported as T / Aps of the strands present; fps_max = most-strained strand; fps_dev = T over
            // the developed area (Eriksson's Strength.Flexure.Fps and Ap)
            double aps = Py.Sum(strands.Select(t => t.s.Area));
            double ap_dev = DevelopedArea(strands, fse_dev, lt);
            double As_t = Py.Sum(bars.Where(t => t.d > cN).Select(t => t.b.Area * t.k));
            double As_c = Py.Sum(bars.Where(t => t.d <= cN).Select(t => t.b.Area * t.kc));
            return (phi_ * Mn, PyDict.Of("Mn", Mn, "fps", Py.Div(T_, aps), "fps_max", fpsMax_, "c", cN, "a", aBlk, "phi", phi_,
                                         "dp", dp_, "T", T_,
                                         "Ap_dev", ap_dev, "fps_dev", ap_dev > 0 ? T_ / ap_dev : 0.0,
                                         "As", As_t, "As_comp", As_c, "Fs", F_, "d_tension", d_t,
                                         "fps_tension", fps_t));
        }

        /// <summary>Stress of the concrete at height y (precast or topping) at compressive strain eps, on
        /// Eriksson's Popovics curve (eps0 = 0.003, n from the concrete's Ec). In hogging Eriksson takes the
        /// topping's concrete for steel in the (bottom) compression zone of a composite member (README 19).</summary>
        internal double DisplacedStress(double y, double eps, bool hogging = false)
        {
            if (HasTopping && (hogging || y > H + 1e-9))
                return Solver.ConcreteStress(eps, Dt.Topping.Concrete.Fc, Ect);
            return Solver.ConcreteStress(eps, Dt.Concrete.Fc, Ec);
        }

        /// <summary>phi of a section with net tensile strain eps_t whose tension-controlled value is phi_dev (the
        /// development-reduced phi of ACI 21.2.3). ACI 21.2.2 transition zone (eps_t 0.002 to 0.005):
        /// criteria.phi_dev_transition "min" (default) = the lesser of phi_dev and the transition value
        /// 0.65 .. phi_flexure; "interpolate" (Eriksson Beam, .ebf imports) = interpolate from 0.65 up to
        /// phi_dev itself (lower: both reductions combine).</summary>
        internal double PhiTransition(double phi_dev, double eps_t)
        {
            if (eps_t >= 0.005)
                return phi_dev;
            double t = PMax(0.0, eps_t - 0.002) / 0.003;
            double pc = C.PhiCompression;
            if (C.PhiDevTransition == "interpolate")
                return pc + (phi_dev - pc) * t;
            return PMin(phi_dev, pc + (C.PhiFlexure - pc) * t);
        }

        /// <summary>Developed strand area at a section, strands: (index, strand, d, ends = _dev_ends). With the area model
        /// (criteria.dev_area_model) sum A min(1, f_dev/fpu), f_dev the ACI 25.4.8.3 ramp to fpu that the flexure
        /// analyses use (_dev_stress: fse_dev d/lt up to the transfer length, then rising to fpu at ld; debonded strands: both
        /// lengths x debond_dev_multiplier), over every bonded strand whatever its strain; else the strands' whole
        /// area. Eriksson's Strength.Flexure.Ap in sagging and in hogging alike (README 19): its Fps is the strand
        /// force over this area.</summary>
        internal double DevelopedArea(IList<(int i, Strand s, double d, (double, double) ends)> strands, IList<double> fse_dev, IList<double> lt)
        {
            if (!C.DevAreaModel)
                return Py.Sum(strands.Select(t => t.s.Area));
            double fpu = Dt.StrandSteel.Fpu;
            double a = 0.0;
            foreach (var (i, s, _, ends) in strands)
                a += s.Area * PMin(1.0, DevStress(s, fse_dev[i], lt[i], ends, fpu) / fpu);
            return a;
        }

        /// <summary>Distances (in) from x to where the strand's bond begins toward the member's start and toward its
        /// end (x - ds, L - x - de): the development lengths _dev_stress measures from.</summary>
        internal (double, double) DevEnds(Strand s, double x) => (x - s.DebondStart, L - x - s.DebondEnd);

        /// <summary>Strand stress f_dev available from development (ACI 25.4.8.3) at a section whose distances from
        /// where the strand's bond begins toward the two ends are ends = (from the start side, from the end side)
        /// (_dev_ends): fd d / lt up to the transfer length lt, then rising linearly to fref at the development
        /// length ld = (fd / 3000 + (fref - fd) / 1000) db x strand_dev_multiplier, fref beyond (lt x the
        /// multiplier too with strand_dev_scope = "lt_ld"; a debonded strand: lt x debond_dev_multiplier and ld x
        /// debond_dev_multiplier instead, ACI 25.4.8.1(b)). fref = fpu
        /// with the area model (Eriksson), else the strand's strain-compatible fps. The one development ramp of
        /// the flexure analyses (_strand_developed) and of the developed area (_developed_area).
        /// criteria.debond_dev_ends: "strand" (default) = a strand debonded at either end takes the doubled
        /// lengths, from its nearer bonded end; "end" (Eriksson Beam, .ebf imports; README item 41) = only an end
        /// where the strand is debonded doubles them - from a bonded member end it develops as a fully bonded
        /// strand - and the strand's stress is the lesser of its two ends' ramps.</summary>
        internal double DevStress(Strand s, double fd, double lt_i, (double, double) ends, double fref)
        {
            if (C.DebondDevEnds == "end")
                return PMin(DevRamp(s, fd, lt_i, ends.Item1, s.DebondStart > 0, fref),
                            DevRamp(s, fd, lt_i, ends.Item2, s.DebondEnd > 0, fref));
            return DevRamp(s, fd, lt_i, PMin(ends.Item1, ends.Item2), s.DebondStart > 0 || s.DebondEnd > 0, fref);
        }

        /// <summary>The ACI 25.4.8.3 ramp at d from where the bond begins (_dev_stress); doubled: lt and ld x
        /// debond_dev_multiplier (ACI 25.4.8.1(b)), else ld x strand_dev_multiplier (and lt too with
        /// strand_dev_scope = "lt_ld": _lt_bonded_multiplier).</summary>
        internal double DevRamp(Strand s, double fd, double lt_i, double d, bool doubled, double fref)
        {
            double mult = doubled ? C.DebondDevMultiplier : C.StrandDevMultiplier;
            double lt_s = lt_i * (doubled ? C.DebondDevMultiplier : LtBondedMultiplier());
            double ld = mult * (fd / 3000.0 + PMax(fref - fd, 0.0) / 1000.0) * s.Diameter;
            if (d < lt_s)
                return fd * d / lt_s;
            if (d < ld)
                return fd + (fref - fd) * (d - lt_s) / PMax(ld - lt_s, 1e-9);
            return fref;
        }

        /// <summary>Hogging phi*Mn (returned negative, lb-in): 0.85 f'c block from the bottom of the precast,
        /// bonded bars and the (prestrained) strands as tension steel by strain compatibility -- as Eriksson
        /// over interior supports and overhangs. The topping, on the tension side, is ignored.</summary>
        public (double, PyDict) FlexuralCapacityNegative(double x, IList<double> fse_x, IList<double> lt, IList<double>? fse_dev = null)
        {
            var dt = Dt;
            var sp = dt.StrandSteel;
            fse_x = Each(fse_x);
            lt = Each(lt);
            fse_dev = fse_dev == null ? fse_x : Each(fse_dev);
            double fc = dt.Concrete.Fc;
            double b1 = Solver.Beta1(fc);
            double y0 = Geom.Ymin;
            var strands = new List<(int i, Strand s, double d, (double, double) ends)>();
            for (int i = 0; i < dt.Strands.Count; i++)
            {
                var s = dt.Strands[i];
                if (Present(s, x))
                    strands.Add((i, s, s.YAt(x) - y0, DevEnds(s, x)));
            }
            strands = strands.Where(t => PMin(t.ends.Item1, t.ends.Item2) > 0 && fse_x[t.i] > 0).ToList();
            // (bar, depth from the bottom, developed fraction in tension, in compression: README 37)
            var bars = new List<(MildBar b, double d, double k, double kc)>();
            foreach (var bi in BarsAt(x))
            {
                var b = dt.Bars[bi];
                if (b.UseForFlexure)
                    bars.Add((b, b.Y - y0, BarDeveloped(b, x, fc), BarDeveloped(b, x, fc, compression: true)));
            }
            if (strands.Count == 0 && bars.Count == 0)
                return (0.0, PyDict.Of("Mn", 0.0, "c", 0.0, "phi", C.PhiFlexure, "dp", 0.0));
            double Hh = H - y0;
            bool displaced = C.CompZoneSteel == "eriksson";

            (double T, double Tm, double phi, double F, double Fm, double Cc, double yc, double Te, double Tme) State(double c)
            {
                double T = 0.0, Tm = 0.0, Tphi = 0.0, Wphi = 0.0, Te = 0.0, Tme = 0.0;
                foreach (var (i, s, d, ends) in strands)
                {
                    double eps = fse_x[i] / sp.Eps + C.Ecu * (d - c) / c;
                    var (f, ph, fps, wv, frac) = StrandDeveloped(s, fse_x[i], fse_dev[i], lt[i], ends, eps);
                    T += s.Area * f;
                    Tm += s.Area * f * d;
                    Tphi += s.Area * wv * ph;
                    Wphi += s.Area * wv;
                    double fe = f;   // README 19: concrete stress at a strand inside the compression zone (Eriksson)
                    if (displaced && d < c && frac > 0)
                        fe = f - frac * DisplacedStress(y0 + d, C.Ecu * (c - d) / c, hogging: true);
                    Te += s.Area * fe;
                    Tme += s.Area * fe * d;
                }
                double F = 0.0, Fm = 0.0;
                foreach (var (b, d, kt, kc) in bars)
                {
                    double k = d < c ? kc : kt;
                    var st = BarSteel(b);
                    double fb = PMax(-st.Fy, PMin(st.Fy, st.Es * C.Ecu * (d - c) / c));
                    if (displaced && d < c)
                        fb -= Py.Copysign(DisplacedStress(y0 + d, C.Ecu * (c - d) / c, hogging: true), fb);
                    F += b.Area * k * fb;
                    Fm += b.Area * k * fb * d;
                }
                var (ar, q) = Geom.Band(y0, y0 + PMin(b1 * c, Hh));
                double Cc = 0.85 * fc * ar;
                return (T, Tm, Wphi != 0 ? Tphi / Wphi : C.PhiFlexure, F, Fm, Cc, ar != 0 ? q / ar - y0 : 0.0, Te, Tme);
            }

            double lo = 1e-4, hi = Hh / b1;
            double cN;
            for (int it = 0; it < 80; it++)
            {
                cN = (lo + hi) / 2;
                var s1 = State(cN);
                if (s1.Cc > s1.Te + s1.F)
                    hi = cN;
                else
                    lo = cN;
            }
            cN = (lo + hi) / 2;
            var (T_, Tm_, phi, F_, Fm_, _, yc, Te_, Tme_) = State(cN);
            double Mn = Tme_ + Fm_ - (Te_ + F_) * yc;
            var tb = new List<(double f, double d)>();
            foreach (var (b, d, k, _) in bars)
                if (d > cN)
                    tb.Add((b.Area * k * PMin(BarSteel(b).Fy, BarSteel(b).Es * C.Ecu * (d - cN) / cN), d));
            double Ft = Py.Sum(tb.Select(t => t.f));
            double d_t = T_ + Ft != 0 ? (Tm_ + Py.Sum(tb.Select(t => t.f * t.d))) / (T_ + Ft) : 0.0;
            var ds = strands.Select(t => t.d).Concat(bars.Select(t => t.d)).ToList();
            double eps_t = C.Ecu * (Py.Max(ds) - cN) / cN;
            phi = PhiTransition(phi, eps_t);
            // strand stress at the hogging capacity (README 19): T / Aps of the strands present, and T over the
            // developed area (Eriksson's Fps and Ap in hogging)
            double aps = Py.Sum(strands.Select(t => t.s.Area));
            double ap_dev = DevelopedArea(strands, fse_dev, lt);
            return (-phi * Mn, PyDict.Of("Mn", -Mn, "c", cN, "phi", phi, "dp", T_ != 0 ? Tm_ / T_ : 0.0, "d_tension", d_t, "T", T_,
                                         "fps", aps != 0 ? T_ / aps : 0.0, "Ap_dev", ap_dev, "fps_dev", ap_dev > 0 ? T_ / ap_dev : 0.0,
                                         "As", Py.Sum(bars.Where(t => t.d > cN).Select(t => t.b.Area * t.k)),
                                         "As_comp", Py.Sum(bars.Where(t => t.d <= cN).Select(t => t.b.Area * t.kc))));
        }

        /// <summary>(developed stress, phi, fps, phi weight per unit area, developed fraction of the area) of one
        /// strand at strain eps (ACI 25.4.8.3, 21.2.3; ends = _dev_ends). The phi weight is the developed stress (force
        /// weighting) or, with phi_dev_weight = "area" and the area model, the development stress f_dev
        /// (weighting by the developed area A f_dev/fpu). The developed fraction (f / fps; with the area model
        /// f_dev/fpu also for a strand at no stress, Eriksson's curve under a net compressive strain) is the
        /// share of the strand's area that displaces concrete in the compression zone (comp_zone_steel).</summary>
        internal (double, double, double, double, double) StrandDeveloped(Strand s, double fl, double fd, double lt_i, (double, double) ends, double eps)
        {
            var sp = Dt.StrandSteel;
            double fps = PMin(Solver.StrandStress(eps, sp.Fpu, sp.Eps, Curve), sp.Fpu);
            double fref = C.DevAreaModel ? sp.Fpu : fps;
            double f = DevStress(s, fd, lt_i, ends, fref);
            double t;
            double? w = null;
            double frac = 0.0;
            if (C.DevAreaModel)   // Eriksson: area A f_dev/fpu at the strain-compatible stress
            {
                t = fref > fl ? (f - fl) / (fref - fl) : 1.0;
                if (C.PhiDevWeight == "area")
                    w = f;
                if (fps == 0)
                    frac = PMin(1.0, f / fref);
                f = PMin(fps * PMin(1.0, f / fref), fps);
            }
            else
            {
                f = PMin(f, fps);
                t = fps > fl ? (f - fl) / (fps - fl) : 1.0;
            }
            // PY-NOTE: without the area model a strand at no stress (fps == 0) keeps frac 0 and displaces no concrete,
            // while the area model gives it f_dev/fpu; ported as it is
            if (fps > 0)
                frac = f / fps;
            double phi_t = C.PhiFlexure;
            return (f, 0.75 + (phi_t - 0.75) * PMin(1.0, PMax(0.0, t)), fps, w ?? f, frac);
        }

        /// <summary>Nominal strength of a laterally unrestrained unsymmetric section under vertical load:
        /// the neutral axis is inclined until the compression and tension resultants lie on the same
        /// vertical line (no lateral moment). Whitney block clipped from the actual polygon.</summary>
        internal (double, PyDict) FlexureBiaxial(double x, IList<double> fse_x, IList<double> lt, IList<double> fse_dev)
        {
            var dt = Dt;
            var geom = Geom;
            double fc = dt.Concrete.Fc;
            double b1 = Solver.Beta1(fc);
            var strands = new List<(int i, Strand s, (double, double) ends)>();
            for (int i = 0; i < dt.Strands.Count; i++)
            {
                var s = dt.Strands[i];
                if (!Present(s, x))
                    continue;
                var ends = DevEnds(s, x);
                if (PMin(ends.Item1, ends.Item2) > 0 && fse_x[i] > 0)
                    strands.Add((i, s, ends));
            }
            if (strands.Count == 0)
                return (0.0, PyDict.Of("fps", 0.0, "c", 0.0, "phi", C.PhiFlexure, "dp", 0.0, "Mn", 0.0));
            var verts = geom.Solids.SelectMany(poly => poly).ToList();
            var polysSigned = geom.Solids.Select(p => (p, 1.0)).Concat(geom.Voids.Select(p => (p, -1.0))).ToList();
            bool displaced = C.CompZoneSteel == "eriksson";

            (double g, double c, double C, double yC, double T, double yT, double phi, double fps_max, double Tu) Solve(double theta)
            {
                double nx = -Math.Sin(theta), ny = Math.Cos(theta);       // unit normal toward compression
                double smax = Py.Max(verts.Select(p => nx * p.Item1 + ny * p.Item2));

                (double C, double Cx, double Cy, double T, double Tx, double Ty, double phi, double fps_max, double Tu) State(double c)
                {
                    double a = b1 * c;
                    double Cc = 0.0, Cx = 0.0, Cy = 0.0;
                    foreach (var (poly, sign) in polysSigned)
                    {
                        var (ar, xc_, yc_) = Shapes.Halfplane(poly, nx, ny, smax - a);
                        Cc += sign * 0.85 * fc * ar;
                        Cx += sign * 0.85 * fc * ar * xc_;
                        Cy += sign * 0.85 * fc * ar * yc_;
                    }
                    double T = 0.0, Tx = 0.0, Ty = 0.0, Tphi = 0.0, Wphi = 0.0, Tu = 0.0;
                    double fps_max = 0.0;
                    foreach (var (i, s, ends) in strands)
                    {
                        double sy = s.YAt(x);
                        double d = smax - (nx * s.X + ny * sy);
                        double eps = fse_x[i] / dt.StrandSteel.Eps + C.Ecu * (d - c) / c;
                        var (f, ph, fps, wv, frac) = StrandDeveloped(s, fse_x[i], fse_dev[i], lt[i], ends, eps);
                        Tu += s.Area * f;                      // strand force as reported (fps)
                        if (displaced && d < c && frac > 0)   // README 19: equilibrium force of the strand
                            f -= frac * DisplacedStress(sy, C.Ecu * (c - d) / c);
                        T += s.Area * f;
                        Tx += s.Area * f * s.X;
                        Ty += s.Area * f * sy;
                        Tphi += s.Area * wv * ph;
                        Wphi += s.Area * wv;
                        fps_max = PMax(fps_max, fps);
                    }
                    return (Cc, Cx, Cy, T, Tx, Ty, Wphi != 0 ? Tphi / Wphi : C.PhiFlexure, fps_max, Tu);
                }

                double lo = 1e-4, hi = 2 * geom.H / b1;
                double c0;
                for (int it = 0; it < 60; it++)
                {
                    c0 = (lo + hi) / 2;
                    var s0 = State(c0);   // PY-NOTE: the Python evaluates state(c) twice here; it is pure, so once is the same
                    if (s0.C > s0.T)
                        hi = c0;
                    else
                        lo = c0;
                }
                c0 = (lo + hi) / 2;
                var (C2, Cx2, Cy2, T2, Tx2, Ty2, phiD2, fpsMax2, Tu2) = State(c0);
                double xC = C2 != 0 ? Cx2 / C2 : 0.0;
                double xT = T2 != 0 ? Tx2 / T2 : 0.0;
                return (xC - xT, c0, C2, C2 != 0 ? Cy2 / C2 : 0.0, T2, T2 != 0 ? Ty2 / T2 : 0.0, phiD2, fpsMax2, Tu2);
            }

            // find the inclination with collinear resultants (bisection on the lateral offset)
            double aa = -1.2, bb = 1.2;
            double ga = Solve(aa).g;
            (double g, double c, double C, double yC, double T, double yT, double phi, double fps_max, double Tu) best = default;
            double m = 0;
            for (int it = 0; it < 50; it++)
            {
                m = (aa + bb) / 2;
                var r = Solve(m);
                best = r;
                if (Math.Abs(r.g) < 1e-4)
                    break;
                if ((r.g > 0) == (ga > 0))
                {
                    aa = m; ga = r.g;
                }
                else
                    bb = m;
            }
            var (_, cB, _, yCB, TB, yTB, phiB, fpsMaxB, TuB) = best;
            double Mn = TB * (yCB - yTB);
            // depths measured normal to the inclined neutral axis (used for shear d)
            double nxm = -Math.Sin(m), nym = Math.Cos(m);
            var s_all = verts.Select(p => nxm * p.Item1 + nym * p.Item2).ToList();
            double xTs = Py.Div(Py.Sum(strands.Select(t => dt.Strands[t.i].X * dt.Strands[t.i].Area)),
                                Py.Sum(strands.Select(t => dt.Strands[t.i].Area)));
            double dp = Py.Max(s_all) - (nxm * xTs + nym * yTB);
            double aps = Py.Sum(strands.Select(t => dt.Strands[t.i].Area));
            double ap_dev = DevelopedArea(strands.Select(t => (t.i, t.s, 0.0, t.ends)).ToList(), fse_dev, lt);
            return (phiB * Mn, PyDict.Of("Mn", Mn, "fps", Py.Div(TuB, aps), "fps_max", fpsMaxB, "c", cB, "a", Solver.Beta1(fc) * cB,
                                         "phi", phiB, "dp", dp, "T", TuB,
                                         "Ap_dev", ap_dev, "fps_dev", ap_dev > 0 ? TuB / ap_dev : 0.0,
                                         "h", Py.Max(s_all) - Py.Min(s_all), "theta", m));
        }
    }
}
