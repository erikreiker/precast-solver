// Port of dt_solver/cracked.py: staged strain-compatibility analysis of a cracked prestressed (composite) precast section.
//
// Stage 1 (elastic, uncracked): effective prestress P on the transformed precast section plus the
// non-composite moment Mnc.
// Stage 2: the composite moment Mc is applied to the composite section. If the section is cracked,
// concrete (precast and topping) carries no tension; the strands follow the concrete strain.
//
// Gives the stage-2 curvature, the strand stress increase beyond decompression (delta fps, ACI
// 24.3.2 / 24.3.4 for Class C members) and the transformed properties of the cracked section in its
// final state (Icr for the bilinear live-load deflection).
//
// C# note: cracked.py holds only the class FibreSection, ported as the top-level class FibreSection.
using System;
using System.Collections.Generic;
using System.Linq;

namespace PrecastSolver
{
    /// <summary>Horizontal fibres cut from the section geometry (precast with voids, plus topping polygons).</summary>
    public sealed class FibreSection
    {
        public double Ec { get; }
        public double Eps { get; }
        /// <summary>(y, area, E, is_topping)</summary>
        public List<(double Y, double A, double E, bool Top)> Fibres { get; } = new List<(double, double, double, bool)>();
        public double H { get; }
        public double Htot { get; }
        /// <summary>(y, area) of each strand</summary>
        public List<(double Y, double A)> Strands { get; }
        /// <summary>mild steel stresses (tension +) of the last Response(), same order as its bars</summary>
        public List<double> LastBarStresses { get; private set; } = new List<double>();
        /// <summary>(area, centroid height, I about that centroid) of the last Response() (Eriksson's 'CompositeCracked')</summary>
        public (double A, double Cy, double I) LastProps { get; private set; }

        public FibreSection(Geometry geom, IList<List<(double, double)>>? topPolys, double nTop, IEnumerable<Strand> strands,
                            double Ec, double Eps, double dy = 0.25)
        {
            this.Ec = Ec; this.Eps = Eps;
            double yLo = geom.Ymin, H = geom.Ymax;
            int n = Math.Max(1, (int)Py.RoundInt((H - yLo) / dy));
            for (int i = 0; i < n; i++)
            {
                double y0 = yLo + (H - yLo) * i / n, y1 = yLo + (H - yLo) * (i + 1) / n;
                var (a, q) = geom.Band(y0, y1);
                if (a > 1e-12) Fibres.Add((q / a, a, Ec, false));
            }
            this.H = H;
            Htot = H;
            if (topPolys != null && topPolys.Count > 0)
            {
                double tHi = Py.Max(topPolys.SelectMany(poly => poly).Select(p => p.Item2));
                int nt = Math.Max(1, (int)Py.RoundInt((tHi - H) / dy));
                for (int i = 0; i < nt; i++)
                {
                    double y0 = H + (tHi - H) * i / nt, y1 = H + (tHi - H) * (i + 1) / nt;
                    double a = 0.0, q = 0.0;
                    foreach (var poly in topPolys)
                    {
                        var (da, dq) = Shapes.Band(poly, y0, y1);
                        a += da; q += dq;
                    }
                    if (a > 1e-12) Fibres.Add((q / a, a, Ec * nTop, true));
                }
                Htot = tHi;
            }
            Strands = strands.Select(s => (s.Y, s.Area)).ToList();
        }

        /// <summary>sigma1(y): precast concrete stress before stage 2 (psi, compression negative).
        /// fs1: strand stress before stage 2 for each strand. Returns (kappa, eps0, strand stresses)
        /// for the stage-2 moment Mc (sagging +), strain eps(y) = eps0 - kappa * (y - yref).
        /// strandYs: strand heights at this section (draped strands), default the stored ones.
        /// bars: bonded mild steel [(y, area, Es, stress before stage 2)], elastic.</summary>
        public (double Kappa, double Eps0, List<double> Fs) Response(Func<double, double> sigma1, IEnumerable<double> fs1, double Mc, bool cracked,
                                                                      double yref, IList<double>? strandYs = null,
                                                                      IList<(double Y, double A, double Es, double F)>? bars = null)
        {
            double Ec = this.Ec;
            var barList = bars ?? new List<(double, double, double, double)>();
            // zip(strand_ys, self.strands): stops at the shorter
            List<(double Y, double A)> strands = strandYs == null ? Strands
                : strandYs.Zip(Strands, (y, s) => (y, s.A)).ToList();
            var steel = strands.Select(s => (Y: s.Y, A: s.A, Es: Eps)).Concat(barList.Select(b => (Y: b.Y, A: b.A, Es: b.Es))).ToList();
            var fs1l = fs1.ToList();
            fs1l.AddRange(barList.Select(b => b.F));
            var s1 = Fibres.Select(f => !f.Top ? sigma1(f.Y) : 0.0).ToList();
            int nSteel = Math.Min(steel.Count, fs1l.Count);   // zip(steel, fs1)

            (double N, double M) Forces(double eps0, double kappa)
            {
                double N = 0.0, M = 0.0;
                for (int i = 0; i < Fibres.Count; i++)
                {
                    var (y, a, E, top) = Fibres[i];
                    double s0 = s1[i];
                    double d = eps0 - kappa * (y - yref);
                    double s = s0 + E * d;
                    if (cracked && s > 0) s = 0.0;
                    double ds = s - s0;
                    N += ds * a;
                    M += -ds * a * (y - yref);
                }
                for (int i = 0; i < nSteel; i++)
                {
                    var (y, a, Es) = steel[i];
                    double d = eps0 - kappa * (y - yref);
                    // concrete at the steel level is already counted in the fibre at that height
                    bool active = (sigma1(y) + Ec * d) <= 0 || !cracked;
                    N += (Es - (active ? Ec : 0.0)) * d * a;
                    M += -(Es - (active ? Ec : 0.0)) * d * a * (y - yref);
                }
                return (N, M);
            }

            // Newton on (eps0, kappa) with a finite-difference Jacobian; start from the elastic solution
            double EA = Py.Sum(Fibres.Select(f => f.E * f.A));
            double EI = Py.Sum(Fibres.Select(f => f.E * f.A * Math.Pow(f.Y - yref, 2)));
            double e0 = 0.0, k = Py.Div(Mc, EI);
            for (int it = 0; it < 60; it++)
            {
                var (N, M) = Forces(e0, k);
                double rN = N, rM = M - Mc;
                if (Math.Abs(rN) < 1e-3 * Math.Max(1.0, Math.Abs(Mc) / 100) && Math.Abs(rM) < 1e-7 * Math.Max(1.0, Math.Abs(Mc)))
                    break;
                double he = 1e-9, hk = 1e-10;
                var (N1, M1) = Forces(e0 + he, k);
                var (N2, M2) = Forces(e0, k + hk);
                double a11 = (N1 - N) / he, a12 = (N2 - N) / hk;
                double a21 = (M1 - M) / he, a22 = (M2 - M) / hk;
                double det = a11 * a22 - a12 * a21;
                if (det == 0) break;
                double de = (-rN * a22 + rM * a12) / det;
                double dk = (-a11 * rM + a21 * rN) / det;
                // damp large steps
                double step = 1.0;
                for (int j = 0; j < 20; j++)
                {
                    var (Nt, Mt) = Forces(e0 + step * de, k + step * dk);
                    if (Math.Abs(Nt) + Math.Abs(Mt - Mc) * 1e-2 <= Math.Abs(rN) + Math.Abs(rM) * 1e-2 || step < 1e-3)
                        break;
                    step /= 2;
                }
                e0 += step * de;
                k += step * dk;
            }
            var fs = new List<double>();
            for (int i = 0; i < nSteel; i++) fs.Add(fs1l[i] + steel[i].Es * (e0 - k * (steel[i].Y - yref)));
            LastBarStresses = Py.Slice(fs, strands.Count);
            LastProps = CrackedProps(s1, sigma1, steel, e0, k, yref, cracked);
            return (k, e0, Py.Slice(fs, null, strands.Count));
        }

        /// <summary>Transformed properties (in Ec units) of the section in its final state: concrete in
        /// compression plus the steel (E/Ec, less the concrete it displaces where that concrete is in
        /// compression). Returns (area, centroid height, I about that centroid) - Eriksson Beam's
        /// 'CompositeCracked' section properties.</summary>
        (double, double, double) CrackedProps(List<double> s1, Func<double, double> sigma1, List<(double Y, double A, double Es)> steel,
                                              double e0, double kappa, double yref, bool cracked)
        {
            double Ec = this.Ec;
            double A = 0.0, Q = 0.0, I0 = 0.0;
            for (int i = 0; i < Fibres.Count; i++)
            {
                var (y, a, E, top) = Fibres[i];
                double s0 = s1[i];
                if (!cracked || s0 + E * (e0 - kappa * (y - yref)) <= 0)
                {
                    double w = a * E / Ec;
                    A += w; Q += w * y; I0 += w * y * y;
                }
            }
            foreach (var (y, a, Es) in steel)
            {
                bool active = (sigma1(y) + Ec * (e0 - kappa * (y - yref))) <= 0 || !cracked;
                double w = a * (Es / Ec - (active ? 1.0 : 0.0));
                A += w; Q += w * y; I0 += w * y * y;
            }
            if (A <= 0) return (0.0, 0.0, 0.0);
            double cy = Q / A;
            return (A, cy, I0 - A * cy * cy);
        }
    }

    /// <summary>Eriksson Beam's cracked analysis (criteria.cracked_prestress = "eriksson"): one linear strain
    /// profile over the whole (composite) height, no concrete tension, steel prestrained.
    ///
    /// regions: [(solids, voids, weight)] polygons of the concrete, weight = E / Ec (1 for the precast,
    /// n_top for a topping); the concrete is integrated exactly above the neutral axis.
    /// steel: [(y, area, Es / Ec, f0, weight of the concrete it displaces)], f0 the steel stress at zero
    /// concrete strain (decompression stress for strands; tension +).
    /// Loads: N (axial, tension +) and M (sagging +, about y = 0).
    ///
    /// For a trial neutral axis at depth c below the top, the section is the linear transformed cracked
    /// section (concrete above the axis, steel at Es/Ec, less the concrete it displaces above the axis)
    /// and the concrete stress follows from N - sum f0 A and M + sum f0 A y. The axis is found as
    /// Eriksson does, by bisection on c over [0, h] until the stress at the trial axis is below `tol`
    /// (1 psi); the section and the stresses are those at the last trial axis.
    ///
    /// top=True (analyse; Eriksson's analysis at a hogging point): the mirror image - cracked where the
    /// top is in tension, the concrete below the axis in compression, the steel displacing it there, c
    /// (Eriksson's CompositeCracked Height there) the axis's height above the bottom plus the topping
    /// depth of a topped member, the axis within the precast (README item 17).</summary>
    public sealed class TransformedCrackedSection
    {
        public List<(IList<List<(double, double)>> Solids, IList<List<(double, double)>> Voids, double W)> Regions { get; }
        public double Ybot { get; }
        public double Ytop { get; }
        /// <summary>The tension face of the last analyse: "bottom", "top" or null.</summary>
        public string? Face { get; private set; }

        public TransformedCrackedSection(List<(IList<List<(double, double)>> Solids, IList<List<(double, double)>> Voids, double W)> regions,
                                         double ybot, double ytop)
        {
            Regions = regions; Ybot = ybot; Ytop = ytop;
            Face = null;
        }

        /// <summary>Weighted A, Q, I (about y = 0) of the concrete above yna (below it with below=True).</summary>
        (double A, double Q, double I) Concrete(double yna, bool below = false)
        {
            double A = 0.0, Q = 0.0, I = 0.0;
            foreach (var (solids, voids, w) in Regions)
            {
                foreach (var (polys, sgn) in new[] { (solids, w), (voids, -w) })
                {
                    foreach (var p in polys)
                    {
                        List<(double, double)> c;
                        if (below)
                            c = yna < Py.Max(p.Select(q => q.Item2)) ? Shapes.Clip(p, yna, keepAbove: false) : p;
                        else
                            c = yna > Py.Min(p.Select(q => q.Item2)) ? Shapes.Clip(p, yna, keepAbove: true) : p;
                        if (c.Count >= 3)
                        {
                            var (a, q, i) = Section.PolygonTerms(c);
                            A = A + sgn * a; Q = Q + sgn * q; I = I + sgn * i;
                        }
                    }
                }
            }
            return (A, Q, I);
        }

        /// <summary>(A, cy, I, sigma(y)) of the cracked transformed section with its neutral axis at yna (the
        /// concrete above it in compression; below it with below=True).</summary>
        public (double A, double Cy, double I, Func<double, double> Sig) State(double yna, IList<(double Y, double A, double Ns, double F0, double Wd)> steel,
                                                                                double N, double M, bool below = false)
        {
            var (A, Q, I) = Concrete(yna, below);
            double Fs = 0.0, Ms = 0.0;
            foreach (var (y, a, ns, f0, wd) in steel)
            {
                bool comp = below ? y <= yna : y >= yna;
                double w = a * (ns - (comp ? wd : 0.0));
                A = A + w; Q = Q + w * y; I = I + w * y * y;
                Fs = Fs + f0 * a; Ms = Ms + f0 * a * y;
            }
            double cy = Q / A;
            double Ic = I - A * cy * cy;
            double Nn = N - Fs;                       // net axial force on the transformed section (tension +)
            double Mc = M + Ms + Nn * cy;             // sagging moment about its centroid
            double A_ = A;
            return (A, cy, Ic, y => Nn / A_ - Mc * (y - cy) / Ic);
        }

        /// <summary>Returns (cracked, depth c, A, cy, I, sigma(y)); not cracked when the tension face is in
        /// compression in the uncracked transformed section (props of that section, c above the height).
        /// The tension face is the bottom; with top=True (a hogging point) the top: the mirror image,
        /// the axis then by bisection on c over [top_offset, h] at the height c - top_offset above the
        /// bottom (Eriksson's Height c; top_offset = the topping depth T of a topped member: the axis anywhere
        /// in the precast, never in the topping), uncracked where an axis at the precast's top still has no
        /// tension there (README item 17).
        /// self.face: the cracked face ("bottom" / "top"), None when uncracked.</summary>
        public (bool Cracked, double C, double A, double Cy, double I, Func<double, double> Sig) Analyse(
            IList<(double Y, double A, double Ns, double F0, double Wd)> steel, double N, double M, double tol = 1.0, int levels = 60,
            bool top = false, double topOffset = 0.0)
        {
            double h = Ytop - Ybot;
            var (A, cy, I, sig) = State(Ybot - 1e-6, steel, N, M);
            Face = null;
            double c = 0.0;
            if (top)
            {
                if (sig(Ytop) <= 0)
                    return (false, h + 1e-6, A, cy, I, sig);
                // the axis stays in the precast (c over [T, h]: yna from its bottom to its top); with no tension at
                // an axis at the precast's top (the hogging tension in the topping alone) Eriksson's bisection runs
                // to that end and the point is uncracked
                double yh = Ytop - topOffset;
                if (topOffset > 0 && State(yh, steel, N, M, below: true).Sig(yh) <= 0)
                    return (false, h + 1e-6, A, cy, I, sig);
                Face = "top";
                double tlo = topOffset, thi = h;
                for (int it = 0; it < levels; it++)
                {
                    c = 0.5 * (tlo + thi);
                    double yna = Ybot + c - topOffset;
                    (A, cy, I, sig) = State(yna, steel, N, M, below: true);
                    if (I <= 1e-9 * Math.Pow(h, 4))
                    {
                        tlo = c;    // a trial axis at the bottom, below the steel (no section yet): higher
                        continue;
                    }
                    double f = sig(yna);
                    if (Math.Abs(f) < tol) break;
                    if (f > 0) thi = c;    // tension at the trial axis: the axis is lower
                    else tlo = c;
                }
                return (true, c, A, cy, I, sig);
            }
            if (sig(Ybot) <= 0)
                return (false, h + 1e-6, A, cy, I, sig);
            Face = "bottom";
            double lo = 0.0, hi = h;
            for (int it = 0; it < levels; it++)
            {
                c = 0.5 * (lo + hi);
                double yna = Ytop - c;
                (A, cy, I, sig) = State(yna, steel, N, M);
                double f = sig(yna);
                if (Math.Abs(f) < tol) break;
                if (f > 0) hi = c;        // tension at the trial axis: the axis is higher
                else lo = c;
            }
            return (true, c, A, cy, I, sig);
        }
    }
}
