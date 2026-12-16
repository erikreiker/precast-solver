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
}
