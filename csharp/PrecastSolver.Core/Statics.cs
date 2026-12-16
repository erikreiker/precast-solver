// Port of dt_solver/statics.py: shear and moment for a member on two supports (with overhangs), loads in lb/in and lb.
using System;
using System.Collections.Generic;
using System.Linq;

namespace PrecastSolver
{
    /// <summary>Distributed segments (x0, x1, w0, w1), point loads (x, P), downward positive, and applied
    /// moments (x, M0): M0 &gt; 0 drops the sagging moment by M0 across x (Eriksson's point moments).</summary>
    public sealed class Loading
    {
        public List<(double X0, double X1, double W0, double W1)> Segments { get; set; } = new List<(double, double, double, double)>();
        public List<(double X, double P)> Points { get; set; } = new List<(double, double)>();
        public List<(double X, double M)> Moments { get; set; } = new List<(double, double)>();

        public void AddUniform(double x0, double x1, double w0, double? w1 = null)
        {
            // `w0 or w1`: w1 = None is falsy
            if (x1 > x0 && (w0 != 0 || (w1.HasValue && w1.Value != 0)))
                Segments.Add((x0, x1, w0, w1 ?? w0));
        }

        public void AddPoint(double x, double P)
        {
            if (P != 0) Points.Add((x, P));
        }

        public void AddMoment(double x, double M0)
        {
            if (M0 != 0) Moments.Add((x, M0));
        }

        public Loading Scaled(double f)
        {
            var out_ = new Loading();
            out_.Segments = Segments.Select(s => (s.X0, s.X1, s.W0 * f, s.W1 * f)).ToList();
            out_.Points = Points.Select(p => (p.X, p.P * f)).ToList();
            out_.Moments = Moments.Select(m => (m.X, m.M * f)).ToList();
            return out_;
        }

        public static Loading operator +(Loading self, Loading other)
        {
            var out_ = new Loading();
            out_.Segments = self.Segments.Concat(other.Segments).ToList();
            out_.Points = self.Points.Concat(other.Points).ToList();
            out_.Moments = self.Moments.Concat(other.Moments).ToList();
            return out_;
        }

        /// <summary>Python a + b (same as the + operator).</summary>
        public Loading Add(Loading other) => this + other;

        /// <summary>The part of the loading between a and b (inside) or outside it.</summary>
        public Loading Clip(double a, double b, bool inside = true)
        {
            var out_ = new Loading();
            foreach (var (x0, x1, w0, w1) in Segments)
            {
                Func<double, double> w = t => w0 + (w1 - w0) * (t - x0) / (x1 - x0);
                var pieces = inside
                    ? new List<(double, double)> { (Math.Max(x0, a), Math.Min(x1, b)) }
                    : new List<(double, double)> { (x0, Math.Min(x1, a)), (Math.Max(x0, b), x1) };
                foreach (var (p, q) in pieces)
                {
                    if (q > p) out_.Segments.Add((p, q, w(p), w(q)));
                }
            }
            Func<double, bool> keep = x => (a <= x && x <= b) == inside;
            out_.Points = Points.Where(pt => keep(pt.X)).ToList();
            out_.Moments = Moments.Where(m => keep(m.X)).ToList();
            return out_;
        }

        /// <summary>Python _moments_left (internal: used by SimpleBeam).</summary>
        internal double MomentsLeft(double x)
        {
            double s = 0;
            foreach (var (xm, M) in Moments) if (xm < x) s += M;
            return s;
        }

        /// <summary>Python _left: resultant and its moment about x = 0 of the load lying left of x.</summary>
        internal (double F, double Mx) Left(double x)
        {
            double F = 0.0, Mx = 0.0;
            foreach (var (a, b, w0, w1) in Segments)
            {
                if (x <= a) continue;
                double e = Math.Min(x, b);
                double slope = (w1 - w0) / (b - a);
                double we = w0 + slope * (e - a);
                double L = e - a;
                double f = (w0 + we) / 2 * L;
                if (f != 0)
                {
                    double xc = (w0 + we) != 0 ? a + L * (w0 + 2 * we) / (3 * (w0 + we)) : a + L / 2;
                    F += f;
                    Mx += f * xc;
                }
            }
            foreach (var (xp, P) in Points)
            {
                if (xp < x)
                {
                    F += P;
                    Mx += P * xp;
                }
            }
            return (F, Mx);
        }

        public (double F, double Mx) Total(double L) => Left(L + 1e-9);
    }

    public sealed class SimpleBeam
    {
        public double L { get; set; }
        public double Xa { get; set; }
        public double Xb { get; set; }

        public SimpleBeam(double length, double xa, double xb)
        {
            L = length; Xa = xa; Xb = xb;
        }

        public (double Ra, double Rb) Reactions(Loading load)
        {
            var (F, Mx) = load.Total(L);
            double Rb = Py.Div(Mx - F * Xa - load.MomentsLeft(L + 1e-9), Xb - Xa);
            return (F - Rb, Rb);
        }

        /// <summary>Shear (just right of x when side=+1) and moment at x. Sagging moment positive.</summary>
        public (double V, double M) VM(Loading load, double x, double side = +1)
        {
            var (Ra, Rb) = Reactions(load);
            double xe = x + side * 1e-9;
            var (F, Mx) = load.Left(xe);
            double V = -F;
            double M = -(F * x - Mx) - load.MomentsLeft(xe);
            if (Xa < xe)
            {
                V += Ra;
                M += Ra * (x - Xa);
            }
            if (Xb < xe)
            {
                V += Rb;
                M += Rb * (x - Xb);
            }
            return (V, M);
        }

        (List<double> xs, List<double> y) Integrate(Func<double, double> curvature, int n)
        {
            double L = this.L;
            var xs = new List<double>(n + 1);
            for (int i = 0; i <= n; i++) xs.Add(L * i / n);
            var k = xs.Select(curvature).ToList();
            var theta = new List<double> { 0.0 };
            for (int i = 0; i < n; i++) theta.Add(theta[theta.Count - 1] + (k[i] + k[i + 1]) / 2 * (xs[i + 1] - xs[i]));
            var y = new List<double> { 0.0 };
            for (int i = 0; i < n; i++) y.Add(y[y.Count - 1] + (theta[i] + theta[i + 1]) / 2 * (xs[i + 1] - xs[i]));
            return (xs, y);
        }

        double Interp(List<double> xs, List<double> arr, double t, int n)
        {
            int j = Math.Min((int)(t / L * n), n - 1);
            double f = (t - xs[j]) / (xs[j + 1] - xs[j]);
            return arr[j] + f * (arr[j + 1] - arr[j]);
        }

        /// <summary>Deflection at x (upward positive) from a curvature function kappa(x) (1/in, sagging +),
        /// by integrating twice and enforcing zero deflection at the two supports.</summary>
        public double Deflection(Func<double, double> curvature, double x, int n = 400)
        {
            var (xs, y) = Integrate(curvature, n);
            double ya = Interp(xs, y, Xa, n), yb = Interp(xs, y, Xb, n);
            // y'' = kappa with y up: sagging (kappa > 0) puts the span below the support chord
            return Interp(xs, y, x, n) - (ya + (yb - ya) * (x - Xa) / (Xb - Xa));
        }

        /// <summary>Deflections at several points (overhang tips included): Python's list/tuple x.</summary>
        public List<double> Deflection(Func<double, double> curvature, IList<double> x, int n = 400)
        {
            var (xs, y) = Integrate(curvature, n);
            double ya = Interp(xs, y, Xa, n), yb = Interp(xs, y, Xb, n);
            Func<double, double> line = t => ya + (yb - ya) * (t - Xa) / (Xb - Xa);
            return x.Select(t => Interp(xs, y, t, n) - line(t)).ToList();
        }
    }
}
