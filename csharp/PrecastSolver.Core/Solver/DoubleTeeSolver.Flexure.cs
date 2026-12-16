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

            var strands = new List<(int i, Strand s, double dp, double d_end)>();
            for (int i = 0; i < dt.Strands.Count; i++)
            {
                var s = dt.Strands[i];
                if (!Present(s, x))
                    continue;
                double d_end = PMin(x - s.DebondStart, L - x - s.DebondEnd);
                if (d_end <= 0 || fse_x[i] <= 0)
                    continue;
                strands.Add((i, s, Htot - s.YAt(x), d_end));
            }
            if (strands.Count == 0)
                return (0.0, PyDict.Of("fps", 0.0, "c", 0.0, "phi", C.PhiFlexure, "dp", 0.0, "Mn", 0.0));
            double phi_t = C.PhiFlexure;
            // bonded bars and mesh wires: elastic-plastic, force limited by development (area x fraction)
            var bars = new List<(MildBar b, double d, double k)>();
            foreach (var bi in BarsAt(x))
            {
                var b = dt.Bars[bi];
                if (b.UseForFlexure)
                    bars.Add((b, Htot - b.Y, BarDeveloped(b, x, fc_pre)));
            }

            (double, double, double) BarForces(double c)
            {
                double F = 0.0, Fm = 0.0, Fpos = 0.0;
                foreach (var (b, d, k) in bars)
                {
                    var st = BarSteel(b);
                    double f = b.Area * k * PMax(-st.Fy, PMin(st.Fy, st.Es * C.Ecu * (d - c) / c));
                    F += f;
                    Fm += f * d;
                    Fpos += PMax(f, 0.0);
                }
                return (F, Fm, Fpos);
            }

            // Eriksson's development model (fitted on the inverted tee and double tees): the ACI 25.4.8.3
            // stress ramp f_dev (fse x/lt, then +1000/db psi per in) is taken up to fpu, and a partly
            // developed strand acts as the area A f_dev/fpu at its strain-compatible stress
            double? fps_ref = C.DevAreaModel ? sp.Fpu : (double?)null;
            bool hasRef = fps_ref.HasValue && fps_ref.Value != 0;   // Python truthiness of fps_ref

            (double T, double Tm, double fps_max, double phi, double F, double Fm) Forces(double c)
            {
                double T = 0.0, Tm = 0.0, Tphi = 0.0;
                double fps_max = 0.0;
                LastStrandF = new List<double>();
                foreach (var (i, s, dp, d_end) in strands)
                {
                    double fl = fse_x[i], fd = fse_dev[i];
                    double eps = fl / sp.Eps + C.Ecu * (dp - c) / c;
                    double fps = PMin(Solver.StrandStress(eps, sp.Fpu, sp.Eps), sp.Fpu);
                    bool debonded = s.DebondStart > 0 || s.DebondEnd > 0;
                    double mult = debonded ? C.DebondDevMultiplier : C.StrandDevMultiplier;
                    double lt_s = lt[i] * (debonded ? C.DebondDevMultiplier : 1.0);
                    double fref = hasRef ? fps_ref!.Value : fps;
                    double ld = mult * (fd / 3000.0 + PMax(fref - fd, 0.0) / 1000.0) * s.Diameter;
                    // strand stress along the development length (ACI 25.4.8.3)
                    double f;
                    if (d_end < lt_s)
                        f = fd * d_end / lt_s;
                    else if (d_end < ld)
                        f = fd + (fref - fd) * (d_end - lt_s) / PMax(ld - lt_s, 1e-9);
                    else
                        f = fref;
                    double f_dev = f;
                    if (hasRef)
                    {
                        // Eriksson: a partly developed strand acts as a reduced area A f_dev/fpu at its
                        // strain-compatible stress
                        f = fps * PMin(1.0, f / fps_ref!.Value);
                    }
                    f = PMin(f, fps);
                    // phi (ACI 21.2.3): 0.75 up to fse, rising to the tension-controlled value as the
                    // strand stress develops (interpolated on stress, as Eriksson does)
                    double t;
                    if (hasRef)
                        t = fps_ref!.Value > fl ? (f_dev - fl) / (fps_ref.Value - fl) : 1.0;
                    else
                        t = fps > fl ? (f - fl) / (fps - fl) : 1.0;
                    double ph = 0.75 + (phi_t - 0.75) * PMin(1.0, PMax(0.0, t));
                    LastStrandF.Add(f);
                    T += s.Area * f;
                    Tm += s.Area * f * dp;
                    Tphi += s.Area * f * ph;
                    fps_max = PMax(fps_max, fps);
                }
                var (F, Fm, _) = BarForces(c);
                // phi from the strands' development only (Eriksson: bars do not raise it)
                return (T, Tm, fps_max, T != 0 ? Tphi / T : phi_t, F, Fm);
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
                if (Cb > fr.T + fr.F)
                    hi = cN;
                else
                    lo = cN;
            }
            cN = (lo + hi) / 2;
            var (T_, Tm_, fpsMax_, phi_, F_, Fm_) = Forces(cN);
            double aBlk = PMin(B1At(cN) * cN, Htot);
            var (C_, yc) = Compression(aBlk);
            double dp_ = T_ != 0 ? Tm_ / T_ : 0.0;           // depth of the prestress force
            double Mn = Tm_ + Fm_ - (T_ + F_) * yc;
            // depth of the tension reinforcement force (strands + bars in tension), used for shear d
            var tb = new List<(double f, double d)>();
            foreach (var (b, d, k) in bars)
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
            foreach (var (b, d, k) in bars)
                if (k > 0 && d > cN) dExt.Add(d);
            double dt_ext = Py.Max(dExt);
            double eps_t = C.Ecu * (dt_ext - cN) / cN;
            if (eps_t < 0.005)
                phi_ = PMin(phi_, C.PhiCompression + (phi_t - C.PhiCompression) * PMax(0.0, eps_t - 0.002) / 0.003);
            // fps reported as T / Aps of the strands present (as Eriksson); fps_max = most-strained strand
            double aps = Py.Sum(strands.Select(t => t.s.Area));
            double As_t = Py.Sum(bars.Where(t => t.d > cN).Select(t => t.b.Area * t.k));
            double As_c = Py.Sum(bars.Where(t => t.d <= cN).Select(t => t.b.Area * t.k));
            return (phi_ * Mn, PyDict.Of("Mn", Mn, "fps", Py.Div(T_, aps), "fps_max", fpsMax_, "c", cN, "a", aBlk, "phi", phi_,
                                         "dp", dp_, "T", T_, "As", As_t, "As_comp", As_c, "Fs", F_, "d_tension", d_t,
                                         "fps_tension", fps_t));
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
            var strands = new List<(int i, Strand s, double d, double d_end)>();
            for (int i = 0; i < dt.Strands.Count; i++)
            {
                var s = dt.Strands[i];
                if (Present(s, x))
                    strands.Add((i, s, s.YAt(x) - y0, PMin(x - s.DebondStart, L - x - s.DebondEnd)));
            }
            strands = strands.Where(t => t.d_end > 0 && fse_x[t.i] > 0).ToList();
            var bars = new List<(MildBar b, double d, double k)>();
            foreach (var bi in BarsAt(x))
            {
                var b = dt.Bars[bi];
                if (b.UseForFlexure)
                    bars.Add((b, b.Y - y0, BarDeveloped(b, x, fc)));
            }
            if (strands.Count == 0 && bars.Count == 0)
                return (0.0, PyDict.Of("Mn", 0.0, "c", 0.0, "phi", C.PhiFlexure, "dp", 0.0));
            double Hh = H - y0;

            (double T, double Tm, double Tphi, double F, double Fm, double Cc, double yc) State(double c)
            {
                double T = 0.0, Tm = 0.0, Tphi = 0.0;
                foreach (var (i, s, d, d_end) in strands)
                {
                    double eps = fse_x[i] / sp.Eps + C.Ecu * (d - c) / c;
                    var (f, ph, _) = StrandDeveloped(s, fse_x[i], fse_dev[i], lt[i], d_end, eps);
                    T += s.Area * f;
                    Tm += s.Area * f * d;
                    Tphi += s.Area * f * ph;
                }
                double F = 0.0, Fm = 0.0;
                foreach (var (b, d, k) in bars)
                {
                    var st = BarSteel(b);
                    double f = b.Area * k * PMax(-st.Fy, PMin(st.Fy, st.Es * C.Ecu * (d - c) / c));
                    F += f;
                    Fm += f * d;
                }
                var (ar, q) = Geom.Band(y0, y0 + PMin(b1 * c, Hh));
                double Cc = 0.85 * fc * ar;
                return (T, Tm, Tphi, F, Fm, Cc, ar != 0 ? q / ar - y0 : 0.0);
            }

            double lo = 1e-4, hi = Hh / b1;
            double cN;
            for (int it = 0; it < 80; it++)
            {
                cN = (lo + hi) / 2;
                var s1 = State(cN);
                if (s1.Cc > s1.T + s1.F)
                    hi = cN;
                else
                    lo = cN;
            }
            cN = (lo + hi) / 2;
            var (T_, Tm_, Tphi_, F_, Fm_, _, yc) = State(cN);
            double Mn = Tm_ + Fm_ - (T_ + F_) * yc;
            double phi = T_ != 0 ? Tphi_ / T_ : C.PhiFlexure;
            var tb = new List<(double f, double d)>();
            foreach (var (b, d, k) in bars)
                if (d > cN)
                    tb.Add((b.Area * k * PMin(BarSteel(b).Fy, BarSteel(b).Es * C.Ecu * (d - cN) / cN), d));
            double Ft = Py.Sum(tb.Select(t => t.f));
            double d_t = T_ + Ft != 0 ? (Tm_ + Py.Sum(tb.Select(t => t.f * t.d))) / (T_ + Ft) : 0.0;
            var ds = strands.Select(t => t.d).Concat(bars.Select(t => t.d)).ToList();
            double eps_t = C.Ecu * (Py.Max(ds) - cN) / cN;
            if (eps_t < 0.005)
                phi = PMin(phi, C.PhiCompression + (C.PhiFlexure - C.PhiCompression) * PMax(0.0, eps_t - 0.002) / 0.003);
            return (-phi * Mn, PyDict.Of("Mn", -Mn, "c", cN, "phi", phi, "dp", T_ != 0 ? Tm_ / T_ : 0.0, "d_tension", d_t,
                                         "As", Py.Sum(bars.Where(t => t.d > cN).Select(t => t.b.Area * t.k))));
        }

        /// <summary>(developed stress, phi, fps) of one strand at strain eps (ACI 25.4.8.3, 21.2.3).</summary>
        internal (double, double, double) StrandDeveloped(Strand s, double fl, double fd, double lt_i, double d_end, double eps)
        {
            var sp = Dt.StrandSteel;
            double fps = PMin(Solver.StrandStress(eps, sp.Fpu, sp.Eps), sp.Fpu);
            bool debonded = s.DebondStart > 0 || s.DebondEnd > 0;
            double mult = debonded ? C.DebondDevMultiplier : C.StrandDevMultiplier;
            double lt_s = lt_i * (debonded ? C.DebondDevMultiplier : 1.0);
            double fref = C.DevAreaModel ? sp.Fpu : fps;
            double ld = mult * (fd / 3000.0 + PMax(fref - fd, 0.0) / 1000.0) * s.Diameter;
            double f;
            if (d_end < lt_s)
                f = fd * d_end / lt_s;
            else if (d_end < ld)
                f = fd + (fref - fd) * (d_end - lt_s) / PMax(ld - lt_s, 1e-9);
            else
                f = fref;
            double t;
            if (C.DevAreaModel)   // Eriksson: area A f_dev/fpu at the strain-compatible stress
            {
                t = fref > fl ? (f - fl) / (fref - fl) : 1.0;
                f = PMin(fps * PMin(1.0, f / fref), fps);
            }
            else
            {
                f = PMin(f, fps);
                t = fps > fl ? (f - fl) / (fps - fl) : 1.0;
            }
            double phi_t = C.PhiFlexure;
            return (f, 0.75 + (phi_t - 0.75) * PMin(1.0, PMax(0.0, t)), fps);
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
            var strands = new List<(int i, Strand s, double d_end)>();
            for (int i = 0; i < dt.Strands.Count; i++)
            {
                var s = dt.Strands[i];
                if (!Present(s, x))
                    continue;
                double d_end = PMin(x - s.DebondStart, L - x - s.DebondEnd);
                if (d_end > 0 && fse_x[i] > 0)
                    strands.Add((i, s, d_end));
            }
            if (strands.Count == 0)
                return (0.0, PyDict.Of("fps", 0.0, "c", 0.0, "phi", C.PhiFlexure, "dp", 0.0, "Mn", 0.0));
            var verts = geom.Solids.SelectMany(poly => poly).ToList();
            var polysSigned = geom.Solids.Select(p => (p, 1.0)).Concat(geom.Voids.Select(p => (p, -1.0))).ToList();

            (double g, double c, double C, double yC, double T, double yT, double phi, double fps_max) Solve(double theta)
            {
                double nx = -Math.Sin(theta), ny = Math.Cos(theta);       // unit normal toward compression
                double smax = Py.Max(verts.Select(p => nx * p.Item1 + ny * p.Item2));

                (double C, double Cx, double Cy, double T, double Tx, double Ty, double Tphi, double fps_max) State(double c)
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
                    double T = 0.0, Tx = 0.0, Ty = 0.0, Tphi = 0.0;
                    double fps_max = 0.0;
                    foreach (var (i, s, d_end) in strands)
                    {
                        double sy = s.YAt(x);
                        double d = smax - (nx * s.X + ny * sy);
                        double eps = fse_x[i] / dt.StrandSteel.Eps + C.Ecu * (d - c) / c;
                        var (f, ph, fps) = StrandDeveloped(s, fse_x[i], fse_dev[i], lt[i], d_end, eps);
                        T += s.Area * f;
                        Tx += s.Area * f * s.X;
                        Ty += s.Area * f * sy;
                        Tphi += s.Area * f * ph;
                        fps_max = PMax(fps_max, fps);
                    }
                    return (Cc, Cx, Cy, T, Tx, Ty, Tphi, fps_max);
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
                var (C2, Cx2, Cy2, T2, Tx2, Ty2, Tphi2, fpsMax2) = State(c0);
                double xC = C2 != 0 ? Cx2 / C2 : 0.0;
                double xT = T2 != 0 ? Tx2 / T2 : 0.0;
                return (xC - xT, c0, C2, C2 != 0 ? Cy2 / C2 : 0.0, T2, T2 != 0 ? Ty2 / T2 : 0.0, T2 != 0 ? Tphi2 / T2 : 0.0, fpsMax2);
            }

            // find the inclination with collinear resultants (bisection on the lateral offset)
            double aa = -1.2, bb = 1.2;
            double ga = Solve(aa).g;
            (double g, double c, double C, double yC, double T, double yT, double phi, double fps_max) best = default;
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
            var (_, cB, _, yCB, TB, yTB, phiB, fpsMaxB) = best;
            double Mn = TB * (yCB - yTB);
            // depths measured normal to the inclined neutral axis (used for shear d)
            double nxm = -Math.Sin(m), nym = Math.Cos(m);
            var s_all = verts.Select(p => nxm * p.Item1 + nym * p.Item2).ToList();
            double xTs = Py.Div(Py.Sum(strands.Select(t => dt.Strands[t.i].X * dt.Strands[t.i].Area)),
                                Py.Sum(strands.Select(t => dt.Strands[t.i].Area)));
            double dp = Py.Max(s_all) - (nxm * xTs + nym * yTB);
            double aps = Py.Sum(strands.Select(t => dt.Strands[t.i].Area));
            return (phiB * Mn, PyDict.Of("Mn", Mn, "fps", Py.Div(TB, aps), "fps_max", fpsMaxB, "c", cB, "a", Solver.Beta1(fc) * cB,
                                         "phi", phiB, "dp", dp, "T", TB, "h", Py.Max(s_all) - Py.Min(s_all), "theta", m));
        }
    }
}
