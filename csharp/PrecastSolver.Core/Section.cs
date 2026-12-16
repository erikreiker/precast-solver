// Port of dt_solver/section.py: cross-section geometry and properties (polygons + point areas, weighted by modular ratio).
//
// Naming: section.py has both module functions and a class `Section`. They live together here in ONE class
// `Section` (not static, so `new Section()` works): the module functions are its static members
// (Section.PolygonTerms, Section.Perimeter, Section.DoubleTeeOutline, ...), the Python class's methods are its
// instance members (AddPolygon, AddPoint, Props(), PropsUnsymmetric()). The dataclasses `Props` and `Unsym`
// are top-level classes in namespace PrecastSolver.
using System;
using System.Collections.Generic;
using System.Linq;

namespace PrecastSolver
{
    /// <summary>section.Props: A, yb (centroid from bottom), I (about the horizontal centroidal axis), H, Sb, St.</summary>
    public sealed class Props
    {
        public double A { get; set; }
        public double Yb { get; set; }      // centroid from bottom
        public double I { get; set; }       // about horizontal centroidal axis
        public double H { get; set; }       // overall height
        public double Sb { get; set; }
        public double St { get; set; }
        /// <summary>Python sets `out.u` on the result of props_unsymmetric() only; getattr(props, "u", None) == U.</summary>
        public Unsym? U { get; set; }

        public Props() { }
        public Props(double A, double yb, double I, double H, double Sb, double St)
        {
            this.A = A; Yb = yb; this.I = I; this.H = H; this.Sb = Sb; this.St = St;
        }

        public double Yt => H - Yb;

        public Props Clone() => new Props(A, Yb, I, H, Sb, St) { U = U };
    }

    /// <summary>Biaxial properties for exact stresses in an unsymmetric section (y measured from the bottom).</summary>
    public sealed class Unsym
    {
        public double A { get; set; }
        public double Xc { get; set; }
        public double Yc { get; set; }
        public double Izz { get; set; }
        public double Iyy { get; set; }
        public double Izy { get; set; }
        public double D { get; set; }
        public List<(double, double)> Verts { get; set; }

        public Unsym(double A, double xc, double yc, double Izz, double Iyy, double Izy, double D, List<(double, double)> verts)
        {
            this.A = A; Xc = xc; Yc = yc; this.Izz = Izz; this.Iyy = Iyy; this.Izy = Izy; this.D = D; Verts = verts;
        }

        /// <summary>Stresses (psi, tension +) at pts (default: every vertex) from a compressive prestress
        /// kp*P acting at (xs, ys) and a sagging moment M about the horizontal axis.</summary>
        public List<double> Sigma(double P, double xs, double ys, double M, IList<(double, double)>? pts = null, double kp = 1.0)
        {
            double Mx = -M + kp * P * (Yc - ys);      // Mx = sum(sigma (y - yc) dA)
            double My = -kp * P * (xs - Xc);          // My = sum(sigma (x - xc) dA)
            double kx = (Mx * Iyy - My * Izy) / D;
            double ky = (My * Izz - Mx * Izy) / D;
            // `pts or self.verts`: an empty list falls back to the vertices too
            var use = (pts != null && pts.Count > 0) ? pts : (IList<(double, double)>)Verts;
            var out_ = new List<double>(use.Count);
            foreach (var (x, y) in use) out_.Add(-kp * P / A + kx * (y - Yc) + ky * (x - Xc));
            return out_;
        }

        /// <summary>Vertical-plane curvature (sagging +) times 1: from the same Mx, My.</summary>
        public double Curvature(double P, double xs, double ys, double M, double E)
        {
            double Mx = -M + P * (Yc - ys);
            double My = -P * (xs - Xc);
            return -(Mx * Iyy - My * Izy) / (E * D);
        }
    }

    /// <summary>section.py: weighted collection of polygons and point areas (weight = E / E_ref, transformed section),
    /// plus the module's free functions as static members.</summary>
    public sealed class Section
    {
        // ------------------------------------------------------------------ module functions

        /// <summary>Area, first moment about y=0 and second moment about y=0 of a simple polygon (any winding).</summary>
        public static (double A, double Qx, double Ixx) PolygonTerms(IList<(double, double)> pts)
        {
            double A = 0.0, Qx = 0.0, Ixx = 0.0;
            int n = pts.Count;
            for (int i = 0; i < n; i++)
            {
                var (x0, y0) = pts[i];
                var (x1, y1) = pts[(i + 1) % n];
                double c = x0 * y1 - x1 * y0;
                A += c;
                Qx += (y0 + y1) * c;
                Ixx += (y0 * y0 + y0 * y1 + y1 * y1) * c;
            }
            A /= 2.0;
            Qx /= 6.0;
            Ixx /= 12.0;
            if (A < 0)
            {
                A = -A; Qx = -Qx; Ixx = -Ixx;
            }
            return (A, Qx, Ixx);
        }

        /// <summary>math.dist of two points.</summary>
        public static double Dist((double, double) p, (double, double) q)
        {
            double dx = p.Item1 - q.Item1, dy = p.Item2 - q.Item2;
            return Math.Sqrt(dx * dx + dy * dy);   // PY-NOTE: math.dist uses a scaled hypot; same to the last bit in practice
        }

        public static double Perimeter(IList<(double, double)> pts)
        {
            double s = 0.0;
            for (int i = 0; i < pts.Count; i++) s += Dist(pts[i], pts[(i + 1) % pts.Count]);
            return s;
        }

        static (double, double) Toward((double, double) p, (double, double) q, double d)
        {
            double L = Dist(p, q);
            return (p.Item1 + (q.Item1 - p.Item1) * d / L, p.Item2 + (q.Item2 - p.Item2) * d / L);
        }

        /// <summary>Clockwise outline of the bare double tee, y = 0 at the stem bottoms.</summary>
        public static List<(double, double)> DoubleTeeOutline(DoubleTeeShape shape)
        {
            double W = shape.FlangeWidth, tf = shape.FlangeThickness, hs = shape.StemHeight;
            double H = hs + tf;
            double cj = shape.ChamferStemFlange, cb = shape.ChamferStemBottom;
            var pts = new List<(double, double)> { (0.0, H), (W, H), (W, hs) };
            var centres = shape.StemCentres();
            for (int k = centres.Count - 1; k >= 0; k--)
            {
                double xc = centres[k];
                var rt = (xc + shape.StemTopWidth / 2, hs);
                var rb = (xc + shape.StemBottomWidth / 2, 0.0);
                var lb = (xc - shape.StemBottomWidth / 2, 0.0);
                var lt = (xc - shape.StemTopWidth / 2, hs);
                if (cj > 0)
                {
                    pts.Add((rt.Item1 + cj, hs)); pts.Add(Toward(rt, rb, cj));
                }
                else
                {
                    pts.Add(rt);
                }
                if (cb > 0)
                {
                    pts.Add(Toward(rb, rt, cb)); pts.Add((rb.Item1 - cb, 0.0)); pts.Add((lb.Item1 + cb, 0.0)); pts.Add(Toward(lb, lt, cb));
                }
                else
                {
                    pts.Add(rb); pts.Add(lb);
                }
                if (cj > 0)
                {
                    pts.Add(Toward(lt, lb, cj)); pts.Add((lt.Item1 - cj, hs));
                }
                else
                {
                    pts.Add(lt);
                }
            }
            pts.Add((0.0, hs));
            return pts;
        }

        public static Section BareSection(DoubleTeeShape shape)
        {
            var s = new Section();
            s.AddPolygon(DoubleTeeOutline(shape));
            return s;
        }

        public static List<(double, double)> ToppingPolygon(DoubleTeeShape shape, Topping topping)
        {
            double H = shape.Height;
            double x0 = shape.FlangeWidth / 2 - topping.Width / 2;
            return new List<(double, double)> { (x0, H), (x0, H + topping.Thickness), (x0 + topping.Width, H + topping.Thickness), (x0 + topping.Width, H) };
        }

        /// <summary>bw*d used by Eriksson for shear: stem area (stems carried up through the flange at their
        /// top width) between the top of the precast and `depth_from_top` below it.</summary>
        public static double WebAreaAbove(DoubleTeeShape shape, double depthFromTop)
        {
            double hs = shape.StemHeight, tf = shape.FlangeThickness;
            double H = hs + tf;
            double yLo = Math.Max(0.0, H - depthFromTop);
            int n = shape.StemCount;
            double area = 0.0;
            if (yLo < hs)
            {
                Func<double, double> w = y => shape.StemBottomWidth + (shape.StemTopWidth - shape.StemBottomWidth) * y / hs;
                area += n * (w(yLo) + w(hs)) / 2 * (hs - yLo);
                area += n * shape.StemTopWidth * tf;
            }
            else
            {
                area += n * shape.StemTopWidth * (H - yLo);
            }
            return area;
        }

        public static double StemWidthAt(DoubleTeeShape shape, double y)
        {
            double hs = shape.StemHeight;
            if (y >= hs) return shape.StemCount * shape.StemTopWidth;
            return shape.StemCount * (shape.StemBottomWidth + (shape.StemTopWidth - shape.StemBottomWidth) * y / hs);
        }

        // ------------------------------------------------------------------ class Section

        /// <summary>(pts, weight)</summary>
        public List<(List<(double, double)> Pts, double W)> Polys { get; } = new List<(List<(double, double)>, double)>();
        /// <summary>(y, area, weight, x); weight already (n - 1) for embedded steel</summary>
        public List<(double Y, double A, double W, double X)> Points { get; } = new List<(double, double, double, double)>();

        public void AddPolygon(IList<(double, double)> pts, double weight = 1.0)
        {
            Polys.Add((pts as List<(double, double)> ?? pts.ToList(), weight));
        }

        public void AddPoint(double y, double area, double weight, double x = 0.0)
        {
            Points.Add((y, area, weight, x));
        }

        public PrecastSolver.Props Props()
        {
            double A = 0.0, Q = 0.0, I0 = 0.0;
            double ymax = -1e30, ymin = 1e30;
            foreach (var (pts, w) in Polys)
            {
                var (a, q, i) = PolygonTerms(pts);
                A += w * a;
                Q += w * q;
                I0 += w * i;
                ymax = Math.Max(ymax, Py.Max(pts.Select(p => p.Item2)));
                ymin = Math.Min(ymin, Py.Min(pts.Select(p => p.Item2)));
            }
            foreach (var (y, a, w, _x) in Points)
            {
                A += w * a;
                Q += w * a * y;
                I0 += w * a * y * y;
            }
            double yb = Py.Div(Q, A);
            double I = I0 - A * yb * yb;
            double H = ymax - ymin;
            return new PrecastSolver.Props(A, yb - ymin, I, H, Py.Div(I, yb - ymin), Py.Div(I, ymax - yb));
        }

        /// <summary>Properties for vertical-plane loading of a section free to bend about an inclined axis
        /// (no lateral restraint): curvature uses I_eff = Izz - Izy^2 / Iyy and the extreme-fibre
        /// section moduli are taken over every vertex (stress varies across the width).</summary>
        public PrecastSolver.Props PropsUnsymmetric()
        {
            double A = 0, Sx = 0, Sy = 0, Ixx = 0, Iyy = 0, Ixy = 0;
            var verts = new List<(double, double)>();
            foreach (var (pts, w) in Polys)
            {
                int n = pts.Count;
                double a = 0, sx = 0, sy = 0, ixx = 0, iyy = 0, ixy = 0;
                for (int i = 0; i < n; i++)
                {
                    var (x0, y0) = pts[i];
                    var (x1, y1) = pts[(i + 1) % n];
                    double c = x0 * y1 - x1 * y0;
                    a += c;
                    sx += (x0 + x1) * c;
                    sy += (y0 + y1) * c;
                    ixx += (y0 * y0 + y0 * y1 + y1 * y1) * c;
                    iyy += (x0 * x0 + x0 * x1 + x1 * x1) * c;
                    ixy += (x0 * y1 + 2 * x0 * y0 + 2 * x1 * y1 + x1 * y0) * c;
                }
                double sg = w * (a > 0 ? 1 : -1);
                A += sg * a / 2;
                Sx += sg * sx / 6;
                Sy += sg * sy / 6;
                Ixx += sg * ixx / 12;
                Iyy += sg * iyy / 12;
                Ixy += sg * ixy / 24;
                if (w > 0) verts.AddRange(pts);
            }
            foreach (var (y, a, w, x) in Points)
            {
                A += w * a;
                Sx += w * a * x;
                Sy += w * a * y;
                Ixx += w * a * y * y;
                Iyy += w * a * x * x;
                Ixy += w * a * x * y;
            }
            double xc = Py.Div(Sx, A), yc = Sy / A;
            double Izz = Ixx - A * yc * yc;
            double Iy = Iyy - A * xc * xc;
            double Izy = Ixy - A * xc * yc;
            double D = Izz * Iy - Izy * Izy;
            double I_eff = Py.Div(D, Iy);
            // stress per unit sagging moment at a vertex: -k, k = (Iy (y - yc) - Izy (x - xc)) / D
            var ks = verts.Select(v => Py.Div(Iy * (v.Item2 - yc) - Izy * (v.Item1 - xc), D)).ToList();
            double ymin = Py.Min(verts.Select(p => p.Item2));
            double ymax = Py.Max(verts.Select(p => p.Item2));
            var out_ = new PrecastSolver.Props(A, yc - ymin, I_eff, ymax - ymin, Py.Div(1.0, -Py.Min(ks)), Py.Div(1.0, Py.Max(ks)));
            out_.U = new Unsym(A, xc, yc, Izz, Iy, Izy, D, verts);
            return out_;
        }
    }
}
