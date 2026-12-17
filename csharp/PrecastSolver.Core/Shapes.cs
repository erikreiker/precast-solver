// Port of dt_solver/shapes.py: precast section shapes -> generic polygon geometry.
//
// Every shape produces a `Geometry`: solid polygons and voids (y = 0 at the bottom of the precast),
// the sub-polygons used for shear (the "web": stems, legs, the slab between cores...), and the
// reference used to place a composite topping. The same geometry drives section properties,
// the flexural compression block, the cracked fibre analysis and the shear bw*d.
//
// Shapes mirror Eriksson Beam's section types: double tee / single tee, inverted tee and L beam
// (ledger), spandrel, hollow core slab, stadium riser, plus a free polygon.
//
// C# notes:
//  - A point is a ValueTuple (double x, double y); a polygon is List<(double, double)>.
//  - Module functions (halfplane, band, ellipse, _clip) are in `static class Shapes`.
//  - Every shape derives from `abstract class Shape` (DoubleTee.Shape is a Shape): Kind, Height, Geometry(),
//    Describe(), Clone(), and CastFlat (getattr(shape, "cast_flat", False): true only for a SpandrelShape with it on).
//  - Fields() gives the dataclass fields in declaration order (Python dataclasses.fields / asdict) and
//    Shapes.Construct(kind, kwargs) is `SHAPES[kind](**kwargs)` for json_input.
using System;
using System.Collections.Generic;
using System.Linq;

namespace PrecastSolver
{
    /// <summary>shapes.py module functions.</summary>
    public static class Shapes
    {
        /// <summary>Sutherland-Hodgman clip of a polygon against the horizontal line y.</summary>
        internal static List<(double, double)> Clip(IList<(double, double)> pts, double y, bool keepAbove)
        {
            var out_ = new List<(double, double)>();
            int n = pts.Count;
            for (int i = 0; i < n; i++)
            {
                var p = pts[i]; var q = pts[(i + 1) % n];
                bool pin = keepAbove ? p.Item2 >= y : p.Item2 <= y;
                bool qin = keepAbove ? q.Item2 >= y : q.Item2 <= y;
                if (pin) out_.Add(p);
                if (pin != qin && q.Item2 != p.Item2)
                {
                    double t = (y - p.Item2) / (q.Item2 - p.Item2);
                    out_.Add((p.Item1 + t * (q.Item1 - p.Item1), y));
                }
            }
            return out_;
        }

        /// <summary>Area, centroid x, centroid y of the part of a polygon where nx*x + ny*y >= s0.</summary>
        public static (double A, double Cx, double Cy) Halfplane(IList<(double, double)> pts, double nx, double ny, double s0)
        {
            var out_ = new List<(double, double)>();
            int n = pts.Count;
            var f = pts.Select(p => nx * p.Item1 + ny * p.Item2 - s0).ToList();
            for (int i = 0; i < n; i++)
            {
                var p = pts[i]; var q = pts[(i + 1) % n];
                double fp = f[i], fq = f[(i + 1) % n];
                if (fp >= 0) out_.Add(p);
                if ((fp >= 0) != (fq >= 0))
                {
                    double t = fp / (fp - fq);
                    out_.Add((p.Item1 + t * (q.Item1 - p.Item1), p.Item2 + t * (q.Item2 - p.Item2)));
                }
            }
            if (out_.Count < 3) return (0.0, 0.0, 0.0);
            double A = 0.0, Sx = 0.0, Sy = 0.0;
            for (int i = 0; i < out_.Count; i++)
            {
                var (x0, y0) = out_[i];
                var (x1, y1) = out_[(i + 1) % out_.Count];
                double c = x0 * y1 - x1 * y0;
                A += c;
                Sx += (x0 + x1) * c;
                Sy += (y0 + y1) * c;
            }
            if (Math.Abs(A) < 1e-12) return (0.0, 0.0, 0.0);
            return (Math.Abs(A) / 2, Sx / (3 * A), Sy / (3 * A));
        }

        /// <summary>Area and first moment (about y = 0) of the part of a polygon between y0 and y1.</summary>
        public static (double A, double Q) Band(IList<(double, double)> pts, double y0, double y1)
        {
            var c = Clip(Clip(pts, y0, true), y1, false);
            if (c.Count < 3) return (0.0, 0.0);
            var (a, q, _) = Section.PolygonTerms(c);
            return (a, q);
        }

        /// <summary>Point in polygon (even-odd rule). Python _inside.</summary>
        internal static bool Inside(IList<(double, double)> pts, double x, double y)
        {
            bool ins = false;
            int n = pts.Count;
            for (int i = 0; i < n; i++)
            {
                var (x1, y1) = pts[i];
                var (x2, y2) = pts[(i + 1) % n];
                if ((y1 > y) != (y2 > y) && x1 + (y - y1) * (x2 - x1) / (y2 - y1) > x)
                    ins = !ins;
            }
            return ins;
        }

        /// <summary>True if (x, y) lies inside a solid polygon and outside every void.</summary>
        public static bool InConcrete(IList<List<(double, double)>> solids, IList<List<(double, double)>> voids, double x, double y)
            => solids.Any(p => Inside(p, x, y)) && !voids.Any(p => Inside(p, x, y));

        /// <summary>Shortest distance from (x, y) to a concrete surface: the edges of the solids and voids, leaving
        /// out the parts of edges with concrete on both sides (where two solid polygons meet). An edge is split
        /// at every other polygon's vertex lying on it, so a part of it can be a surface and a part not: the bottom
        /// of a composite topping's slab is a surface where it overhangs the haunch, not where the haunch is below
        /// it (Eriksson: holdout "HO IT overhang topping bars ledge fc3000", README 30).</summary>
        public static double SurfaceDistance(IList<List<(double, double)>> solids, IList<List<(double, double)>> voids, double x, double y)
        {
            var polys = solids.Concat(voids).ToList();
            var verts = polys.SelectMany(pts => pts).ToList();
            double best = double.PositiveInfinity;
            foreach (var pts in polys)
            {
                int n = pts.Count;
                for (int i = 0; i < n; i++)
                {
                    var (x1, y1) = pts[i];
                    var (x2, y2) = pts[(i + 1) % n];
                    double dx = x2 - x1, dy = y2 - y1;
                    double L = Py.Hypot(dx, dy);
                    if (L < 1e-12) continue;
                    var tset = new SortedSet<double> { 0.0, 1.0 };
                    foreach (var (qx, qy) in verts)
                    {
                        double tq = ((qx - x1) * dx + (qy - y1) * dy) / (L * L);
                        if (1e-9 < tq && tq < 1 - 1e-9 && Math.Abs((qx - x1) * dy - (qy - y1) * dx) / L < 1e-9)
                            tset.Add(tq);
                    }
                    var ts = tset.ToList();
                    double ex = -dy / L * 1e-4, ey = dx / L * 1e-4;
                    for (int k = 0; k + 1 < ts.Count; k++)
                    {
                        double ta = ts[k], tb = ts[k + 1];
                        double tm = (ta + tb) / 2;
                        double mx = x1 + tm * dx, my = y1 + tm * dy;
                        if (InConcrete(solids, voids, mx + ex, my + ey) && InConcrete(solids, voids, mx - ex, my - ey))
                            continue;
                        double t = Math.Max(ta, Math.Min(tb, ((x - x1) * dx + (y - y1) * dy) / (L * L)));
                        best = Math.Min(best, Py.Hypot(x - x1 - t * dx, y - y1 - t * dy));
                    }
                }
            }
            return best;
        }

        /// <summary>Height of the concrete directly below (x, y), down to the first surface met.</summary>
        public static double DepthBelow(IList<List<(double, double)>> solids, IList<List<(double, double)>> voids, double x, double y)
        {
            var ys = new List<double>();
            foreach (var pts in solids.Concat(voids))
            {
                int n = pts.Count;
                for (int i = 0; i < n; i++)
                {
                    var (x1, y1) = pts[i];
                    var (x2, y2) = pts[(i + 1) % n];
                    if ((x1 > x) != (x2 > x))
                    {
                        double yc = y1 + (x - x1) * (y2 - y1) / (x2 - x1);
                        if (yc < y) ys.Add(yc);
                    }
                }
            }
            foreach (var yc in Py.Sorted(ys, reverse: true))
            {
                if (!InConcrete(solids, voids, x, yc - 1e-6))
                    return y - yc;
            }
            return ys.Count > 0 ? y - Py.Min(ys) : 0.0;
        }

        public static List<(double, double)> Ellipse(double cx, double cy, double w, double h, int n = 180)
        {
            var out_ = new List<(double, double)>(n);
            for (int i = 0; i < n; i++)
                out_.Add((cx + w / 2 * Math.Cos(2 * Math.PI * i / n), cy + h / 2 * Math.Sin(2 * Math.PI * i / n)));
            return out_;
        }

        /// <summary>Python str.title() (used by LedgerShape.describe).</summary>
        internal static string Title(string s)
        {
            var sb = new System.Text.StringBuilder(s.Length);
            bool prevCased = false;
            foreach (var ch in s)
            {
                if (char.IsLetter(ch))
                {
                    sb.Append(prevCased ? char.ToLowerInvariant(ch) : char.ToUpperInvariant(ch));
                    prevCased = true;
                }
                else
                {
                    sb.Append(ch);
                    prevCased = false;
                }
            }
            return sb.ToString();
        }

        internal static List<(double, double)> Copy(IEnumerable<(double, double)> pts) => new List<(double, double)>(pts);
        internal static List<List<(double, double)>> Copy(IEnumerable<List<(double, double)>> polys) => polys.Select(p => new List<(double, double)>(p)).ToList();

        /// <summary>json_input.SHAPES[kind](**kwargs): the non-double-tee shapes by section type.
        /// Raises TypeError for an unknown keyword, as the dataclass constructor does.</summary>
        public static Shape Construct(string kind, PyDict kwargs)
        {
            Shape s;
            switch (kind)
            {
                case "inverted tee": case "l beam": s = new LedgerShape(); break;
                case "spandrel": s = new SpandrelShape(); break;
                case "hollow core": s = new HollowCoreShape(); break;
                case "stadium riser": s = new RiserShape(); break;
                case "polygon": s = new PolygonShape(); break;
                default: throw new PyKeyError(kind);
            }
            var names = new HashSet<string>(s.Fields().Keys);
            foreach (var kv in kwargs)
            {
                if (!names.Contains(kv.Key))
                    throw new PyTypeError($"{s.GetType().Name}.__init__() got an unexpected keyword argument '{kv.Key}'");
                s.SetField(kv.Key, kv.Value);
            }
            return s;
        }

        // value conversions for SetField (Python would keep any type; the C# fields are typed)
        internal static double Dbl(object? v) => Py.ToDouble(v);
        internal static double? DblN(object? v) => v == null ? (double?)null : Py.ToDouble(v);
        internal static int Int(object? v) => (int)Py.ToInt(v);
        internal static string Str(object? v) => v as string ?? Py.Str(v);
        internal static bool Bool(object? v) => Py.Truthy(v);
        internal static List<(double, double)> Pts(object? v)
        {
            var out_ = new List<(double, double)>();
            if (v == null) return out_;
            if (v is List<(double, double)> l) return new List<(double, double)>(l);
            foreach (var p in (System.Collections.IEnumerable)v)
            {
                if (p is ValueTuple<double, double> t) { out_.Add(t); continue; }
                var xy = ((System.Collections.IEnumerable)p!).Cast<object?>().ToList();
                if (xy.Count != 2) throw new PyValueError($"too many values to unpack (expected 2)");
                out_.Add((Py.ToDouble(xy[0]), Py.ToDouble(xy[1])));
            }
            return out_;
        }
        internal static List<List<(double, double)>> Polys(object? v)
        {
            var out_ = new List<List<(double, double)>>();
            if (v == null) return out_;
            foreach (var p in (System.Collections.IEnumerable)v) out_.Add(Pts(p));
            return out_;
        }
    }

    public sealed class Geometry
    {
        public List<List<(double, double)>> Solids { get; set; }
        public List<List<(double, double)>> Voids { get; set; } = new List<List<(double, double)>>();
        public List<List<(double, double)>> Shear { get; set; } = new List<List<(double, double)>>();
        public double? TopCenterX { get; set; }     // where a centred topping / haunch sits
        public double? HaunchWidth { get; set; }    // default haunch width (top of the stem)
        public List<List<(double, double)>>? PerimeterRef { get; set; }  // outlines counted for V/S (default: solids)
        public (double, double)? TopEdges { get; set; }  // x of the left / right edge of the top surface (default: extents)

        public Geometry(List<List<(double, double)>> solids, List<List<(double, double)>>? voids = null,
                        List<List<(double, double)>>? shear = null, double? topCenterX = null, double? haunchWidth = null,
                        List<List<(double, double)>>? perimeterRef = null, (double, double)? topEdges = null)
        {
            Solids = solids;
            Voids = voids ?? new List<List<(double, double)>>();
            Shear = shear ?? new List<List<(double, double)>>();
            TopCenterX = topCenterX;
            HaunchWidth = haunchWidth;
            PerimeterRef = perimeterRef;
            TopEdges = topEdges;
        }

        public double Ymin => Py.Min(Solids.SelectMany(poly => poly).Select(p => p.Item2));
        public double Ymax => Py.Max(Solids.SelectMany(poly => poly).Select(p => p.Item2));
        public double Xmin => Py.Min(Solids.SelectMany(poly => poly).Select(p => p.Item1));
        public double Xmax => Py.Max(Solids.SelectMany(poly => poly).Select(p => p.Item1));
        public double H => Ymax - Ymin;

        public Section Section()
        {
            var s = new Section();
            foreach (var p in Solids) s.AddPolygon(p, 1.0);
            foreach (var p in Voids) s.AddPolygon(p, -1.0);
            return s;
        }

        public double Area()
        {
            return Py.Sum(Solids.Select(p => PrecastSolver.Section.PolygonTerms(p).A)) - Py.Sum(Voids.Select(p => PrecastSolver.Section.PolygonTerms(p).A));
        }

        /// <summary>Concrete area and first moment between two heights (voids removed).</summary>
        public (double A, double Q) Band(double y0, double y1)
        {
            double a = 0.0, q = 0.0;
            foreach (var p in Solids)
            {
                var (da, dq) = Shapes.Band(p, y0, y1);
                a += da; q += dq;
            }
            foreach (var p in Voids)
            {
                var (da, dq) = Shapes.Band(p, y0, y1);
                a -= da; q -= dq;
            }
            return (a, q);
        }

        /// <summary>bw*d: shear (web) area between the top of the precast and depth_from_top below it.</summary>
        public double ShearAreaAbove(double depthFromTop)
        {
            double ymax = Ymax;
            double y0 = ymax - depthFromTop;
            return Py.Sum(Shear.Select(p => Shapes.Band(p, y0, ymax + 1e-9).A));
        }

        /// <summary>bw*d of a hogging zone (compression face at the bottom): shear (web) area between the bottom of the
        /// precast and depth_from_bottom above it.</summary>
        public double ShearAreaBelow(double depthFromBottom)
        {
            double ymin = Ymin;
            double y1 = ymin + depthFromBottom;
            return Py.Sum(Shear.Select(p => Shapes.Band(p, ymin - 1e-9, y1).A));
        }

        public double Perimeter()
        {
            var loops = PerimeterRef ?? Solids;
            return Py.Sum(loops.Select(p => PrecastSolver.Section.Perimeter(p)));
        }

        /// <summary>Topping slab (and haunch under it) placed on the top of the precast.</summary>
        public List<List<(double, double)>> ToppingPolys(Topping topping)
        {
            if (!topping.Present) return new List<List<(double, double)>>();
            double H = Ymax;
            double h = topping.HaunchThickness;
            double cx = TopCenterX ?? (Xmin + Xmax) / 2;
            var (t0, t1) = TopEdges ?? (Xmin, Xmax);
            var polys = new List<List<(double, double)>>();
            if (h > 0)
            {
                // `topping.haunch_width or self.haunch_width or (xmax - xmin)`
                double hw = topping.HaunchWidth != 0 ? topping.HaunchWidth
                    : (HaunchWidth.HasValue && HaunchWidth.Value != 0 ? HaunchWidth.Value : (Xmax - Xmin));
                polys.Add(new List<(double, double)> { (cx - hw / 2, H), (cx + hw / 2, H), (cx + hw / 2, H + h), (cx - hw / 2, H + h) });
            }
            double w = topping.Width;
            double x0, x1;
            // left / right: flush with that edge of the top of the precast (Eriksson Beam the same: on an
            // inverted tee the slab edge is at the stem face, not at the ledge tip)
            if (topping.Alignment == "right")
            {
                x1 = t1;
                x0 = x1 - w;
            }
            else if (topping.Alignment == "left")
            {
                x0 = t0;
                x1 = x0 + w;
            }
            else
            {
                double c = cx + topping.Offset;   // getattr(topping, "offset", 0.0) or 0.0
                x0 = c - w / 2; x1 = c + w / 2;
            }
            double y0 = H + h;
            polys.Add(new List<(double, double)> { (x0, y0), (x1, y0), (x1, y0 + topping.Thickness), (x0, y0 + topping.Thickness) });
            return polys;
        }
    }

    // ---------------------------------------------------------------- shapes

    /// <summary>Common base of the shapes.py classes (Python duck-types them; DoubleTee.shape holds any of them).</summary>
    public abstract class Shape
    {
        public abstract string Kind { get; set; }
        public abstract double Height { get; }
        public abstract Geometry Geometry();
        public abstract string Describe();
        /// <summary>getattr(shape, "cast_flat", False)</summary>
        public virtual bool CastFlat { get => false; set => throw new PyAttributeError($"'{GetType().Name}' object has no attribute 'cast_flat'"); }
        /// <summary>Deep copy (copy.deepcopy / dataclasses.replace).</summary>
        public abstract Shape Clone();
        /// <summary>The dataclass fields in declaration order (python names), as dataclasses.fields / asdict.</summary>
        public abstract PyDict Fields();
        /// <summary>setattr by python field name (used by Shapes.Construct).</summary>
        public abstract void SetField(string name, object? value);
    }

    public sealed class DoubleTeeShape : Shape
    {
        public double FlangeWidth { get; set; } = 143.5;
        public double FlangeThickness { get; set; } = 2.0;
        public double StemHeight { get; set; } = 30.0;
        public double StemTopWidth { get; set; } = 7.75;
        public double StemBottomWidth { get; set; } = 5.75;
        public double StemSpacing { get; set; } = 72.0;
        public int StemCount { get; set; } = 2;
        public double? FirstStem { get; set; }
        public double ChamferStemFlange { get; set; } = 0.0;
        public double ChamferStemBottom { get; set; } = 0.0;
        public override string Kind { get; set; } = "double tee";

        public override double Height => FlangeThickness + StemHeight;

        public List<double> StemCentres()
        {
            double x0;
            if (FirstStem == null) x0 = FlangeWidth / 2 - StemSpacing * (StemCount - 1) / 2;
            else x0 = FirstStem.Value;
            var out_ = new List<double>();
            for (int i = 0; i < StemCount; i++) out_.Add(x0 + i * StemSpacing);
            return out_;
        }

        public override Geometry Geometry()
        {
            var outline = Section.DoubleTeeOutline(this);
            double hs = StemHeight, H = Height;
            var shear = new List<List<(double, double)>>();
            foreach (var xc in StemCentres())
            {
                double bt = StemTopWidth / 2, bb = StemBottomWidth / 2;
                shear.Add(new List<(double, double)> { (xc - bb, 0.0), (xc + bb, 0.0), (xc + bt, hs), (xc + bt, H), (xc - bt, H), (xc - bt, hs) });
            }
            return new Geometry(new List<List<(double, double)>> { outline }, shear: shear);
        }

        public override string Describe()
        {
            return $"Double tee: flange {Py.F(FlangeWidth, "g")} x {Py.F(FlangeThickness, "g")} in, {StemCount} stems @ " +
                   $"{Py.F(StemSpacing, "g")} in, {Py.F(StemBottomWidth, "g")}-{Py.F(StemTopWidth, "g")} in wide, depth {Py.F(Height, "g")} in";
        }

        public override Shape Clone() => (DoubleTeeShape)MemberwiseClone();
        public DoubleTeeShape CloneShape() => (DoubleTeeShape)MemberwiseClone();

        public override PyDict Fields() => PyDict.Of(
            "flange_width", FlangeWidth, "flange_thickness", FlangeThickness, "stem_height", StemHeight,
            "stem_top_width", StemTopWidth, "stem_bottom_width", StemBottomWidth, "stem_spacing", StemSpacing,
            "stem_count", (long)StemCount, "first_stem", FirstStem, "chamfer_stem_flange", ChamferStemFlange,
            "chamfer_stem_bottom", ChamferStemBottom, "kind", Kind);

        public override void SetField(string name, object? v)
        {
            switch (name)
            {
                case "flange_width": FlangeWidth = Shapes.Dbl(v); break;
                case "flange_thickness": FlangeThickness = Shapes.Dbl(v); break;
                case "stem_height": StemHeight = Shapes.Dbl(v); break;
                case "stem_top_width": StemTopWidth = Shapes.Dbl(v); break;
                case "stem_bottom_width": StemBottomWidth = Shapes.Dbl(v); break;
                case "stem_spacing": StemSpacing = Shapes.Dbl(v); break;
                case "stem_count": StemCount = Shapes.Int(v); break;
                case "first_stem": FirstStem = Shapes.DblN(v); break;
                case "chamfer_stem_flange": ChamferStemFlange = Shapes.Dbl(v); break;
                case "chamfer_stem_bottom": ChamferStemBottom = Shapes.Dbl(v); break;
                case "kind": Kind = Shapes.Str(v); break;
                default: throw new PyAttributeError($"'DoubleTeeShape' object has no attribute '{name}'");
            }
        }
    }

    /// <summary>Inverted tee (ledges both sides) or L beam (one ledge): a stem on a wider bottom flange.</summary>
    public sealed class LedgerShape : Shape
    {
        public double FlangeWidth { get; set; } = 40.0;
        public double FlangeLeftThickness { get; set; } = 11.5;
        public double FlangeRightThickness { get; set; } = 11.5;
        public double StemHeight { get; set; } = 28.5;        // above the ledges
        public double StemWidth { get; set; } = 24.0;
        public double? StemFromRight { get; set; }            // None = centred; else stem right face offset from the right edge
        public override string Kind { get; set; } = "inverted tee";

        public override double Height => Math.Max(FlangeLeftThickness, FlangeRightThickness) + StemHeight;

        public (double, double) StemX()
        {
            double x0;
            if (StemFromRight == null) x0 = (FlangeWidth - StemWidth) / 2;
            else x0 = FlangeWidth - StemFromRight.Value - StemWidth;
            return (x0, x0 + StemWidth);
        }

        public override Geometry Geometry()
        {
            double W = FlangeWidth, H = Height;
            double tl = FlangeLeftThickness, tr = FlangeRightThickness;
            var (s0, s1) = StemX();
            var pts = new List<(double, double)> { (0.0, 0.0), (W, 0.0) };
            if (s1 < W - 1e-9) pts.Add((W, tr));
            if (s1 < W - 1e-9) pts.Add((s1, tr));
            pts.Add((s1, H)); pts.Add((s0, H));
            if (s0 > 1e-9) { pts.Add((s0, tl)); pts.Add((0.0, tl)); }
            return new Geometry(new List<List<(double, double)>> { pts },
                                shear: new List<List<(double, double)>> { new List<(double, double)> { (s0, 0.0), (s1, 0.0), (s1, H), (s0, H) } },
                                topCenterX: (s0 + s1) / 2, haunchWidth: StemWidth, topEdges: (s0, s1));
        }

        public override string Describe()
        {
            return $"{Shapes.Title(Kind)}: flange {Py.F(FlangeWidth, "g")} in wide, ledges {Py.F(FlangeLeftThickness, "g")}/" +
                   $"{Py.F(FlangeRightThickness, "g")} in, stem {Py.F(StemWidth, "g")} x {Py.F(StemHeight, "g")} in, depth {Py.F(Height, "g")} in";
        }

        public override Shape Clone() => (LedgerShape)MemberwiseClone();

        public override PyDict Fields() => PyDict.Of(
            "flange_width", FlangeWidth, "flange_left_thickness", FlangeLeftThickness, "flange_right_thickness", FlangeRightThickness,
            "stem_height", StemHeight, "stem_width", StemWidth, "stem_from_right", StemFromRight, "kind", Kind);

        public override void SetField(string name, object? v)
        {
            switch (name)
            {
                case "flange_width": FlangeWidth = Shapes.Dbl(v); break;
                case "flange_left_thickness": FlangeLeftThickness = Shapes.Dbl(v); break;
                case "flange_right_thickness": FlangeRightThickness = Shapes.Dbl(v); break;
                case "stem_height": StemHeight = Shapes.Dbl(v); break;
                case "stem_width": StemWidth = Shapes.Dbl(v); break;
                case "stem_from_right": StemFromRight = Shapes.DblN(v); break;
                case "kind": Kind = Shapes.Str(v); break;
                default: throw new PyAttributeError($"'LedgerShape' object has no attribute '{name}'");
            }
        }
    }

    /// <summary>L spandrel: a wall (stem) with a ledge flange at the bottom on one side.</summary>
    public sealed class SpandrelShape : Shape
    {
        public double StemHeight { get; set; } = 76.0;        // above the flange
        public double StemThickness { get; set; } = 8.0;
        public double FlangeWidth { get; set; } = 8.0;        // projection beyond the wall
        public double FlangeThickness { get; set; } = 14.0;
        public string FlangeSide { get; set; } = "right";
        public override string Kind { get; set; } = "spandrel";
        bool _castFlat = true;
        /// <summary>cast lying on its outer face: release/stripping checked flat (as Eriksson)</summary>
        public override bool CastFlat { get => _castFlat; set => _castFlat = value; }

        public override double Height => StemHeight + FlangeThickness;

        public override Geometry Geometry()
        {
            double t = StemThickness, b = FlangeWidth, hf = FlangeThickness, H = Height;
            List<(double, double)> pts, wall;
            if (FlangeSide == "right")
            {
                pts = new List<(double, double)> { (0.0, 0.0), (t + b, 0.0), (t + b, hf), (t, hf), (t, H), (0.0, H) };
                wall = new List<(double, double)> { (0.0, 0.0), (t, 0.0), (t, H), (0.0, H) };
            }
            else
            {
                pts = new List<(double, double)> { (0.0, 0.0), (t + b, 0.0), (t + b, H), (b, H), (b, hf), (0.0, hf) };
                wall = new List<(double, double)> { (b, 0.0), (t + b, 0.0), (t + b, H), (b, H) };
            }
            double cx = (wall[0].Item1 + wall[1].Item1) / 2;
            return new Geometry(new List<List<(double, double)>> { pts }, shear: new List<List<(double, double)>> { wall }, topCenterX: cx, haunchWidth: t,
                                topEdges: (wall[0].Item1, wall[1].Item1));
        }

        public override string Describe()
        {
            return $"Spandrel: wall {Py.F(StemThickness, "g")} in x {Py.F(Height, "g")} in, ledge {Py.F(FlangeWidth, "g")} x " +
                   $"{Py.F(FlangeThickness, "g")} in ({FlangeSide})";
        }

        public override Shape Clone() => (SpandrelShape)MemberwiseClone();

        public override PyDict Fields() => PyDict.Of(
            "stem_height", StemHeight, "stem_thickness", StemThickness, "flange_width", FlangeWidth,
            "flange_thickness", FlangeThickness, "flange_side", FlangeSide, "kind", Kind, "cast_flat", CastFlat);

        public override void SetField(string name, object? v)
        {
            switch (name)
            {
                case "stem_height": StemHeight = Shapes.Dbl(v); break;
                case "stem_thickness": StemThickness = Shapes.Dbl(v); break;
                case "flange_width": FlangeWidth = Shapes.Dbl(v); break;
                case "flange_thickness": FlangeThickness = Shapes.Dbl(v); break;
                case "flange_side": FlangeSide = Shapes.Str(v); break;
                case "kind": Kind = Shapes.Str(v); break;
                case "cast_flat": CastFlat = Shapes.Bool(v); break;
                default: throw new PyAttributeError($"'SpandrelShape' object has no attribute '{name}'");
            }
        }
    }

    public sealed class HollowCoreShape : Shape
    {
        public double Width { get; set; } = 96.0;
        public double Thickness { get; set; } = 8.0;
        public int CoreCount { get; set; } = 8;
        public double CoreWidth { get; set; } = 3.0;
        public double CoreHeight { get; set; } = 4.0;
        public double CoreBottom { get; set; } = 2.0;     // from the bottom of the slab to the bottom of the cores
        public double FirstCore { get; set; } = 12.0;     // centre of the first core from the left edge
        public double LastCore { get; set; } = 12.0;      // centre of the last core from the right edge
        public string CoreShape { get; set; } = "ellipse"; // ellipse or rectangle
        public override string Kind { get; set; } = "hollow core";

        public override double Height => Thickness;

        public List<double> CoreCentres()
        {
            if (CoreCount == 1) return new List<double> { FirstCore };
            double x0 = FirstCore, x1 = Width - LastCore;
            var out_ = new List<double>();
            for (int i = 0; i < CoreCount; i++) out_.Add(x0 + (x1 - x0) * i / (CoreCount - 1));
            return out_;
        }

        public override Geometry Geometry()
        {
            double W = Width, T = Thickness;
            double cy = CoreBottom + CoreHeight / 2;
            var voids = new List<List<(double, double)>>();
            var centres = CoreCentres();
            foreach (var cx in centres)
            {
                if (CoreShape == "rectangle")
                {
                    double w = CoreWidth / 2, h = CoreHeight / 2;
                    voids.Add(new List<(double, double)> { (cx - w, cy - h), (cx + w, cy - h), (cx + w, cy + h), (cx - w, cy + h) });
                }
                else
                {
                    voids.Add(Shapes.Ellipse(cx, cy, CoreWidth, CoreHeight));
                }
            }
            // shear: the webs between cores (full depth), as Eriksson's shear section
            var shear = new List<List<(double, double)>>();
            var edges = new List<double> { 0.0 };
            foreach (var cx in centres) { edges.Add(cx - CoreWidth / 2); edges.Add(cx + CoreWidth / 2); }
            edges.Add(W);
            for (int i = 0; i < edges.Count; i += 2)
            {
                double a = edges[i], b = edges[i + 1];
                if (b > a) shear.Add(new List<(double, double)> { (a, 0.0), (b, 0.0), (b, T), (a, T) });
            }
            var rect = new List<(double, double)> { (0.0, 0.0), (W, 0.0), (W, T), (0.0, T) };
            return new Geometry(new List<List<(double, double)>> { rect }, voids: voids, shear: shear,
                                perimeterRef: new List<List<(double, double)>> { rect });
        }

        public override string Describe()
        {
            return $"Hollow core: {Py.F(Width, "g")} x {Py.F(Thickness, "g")} in, {CoreCount} {CoreShape} cores " +
                   $"{Py.F(CoreWidth, "g")} x {Py.F(CoreHeight, "g")} in";
        }

        public override Shape Clone() => (HollowCoreShape)MemberwiseClone();

        public override PyDict Fields() => PyDict.Of(
            "width", Width, "thickness", Thickness, "core_count", (long)CoreCount, "core_width", CoreWidth,
            "core_height", CoreHeight, "core_bottom", CoreBottom, "first_core", FirstCore, "last_core", LastCore,
            "core_shape", CoreShape, "kind", Kind);

        public override void SetField(string name, object? v)
        {
            switch (name)
            {
                case "width": Width = Shapes.Dbl(v); break;
                case "thickness": Thickness = Shapes.Dbl(v); break;
                case "core_count": CoreCount = Shapes.Int(v); break;
                case "core_width": CoreWidth = Shapes.Dbl(v); break;
                case "core_height": CoreHeight = Shapes.Dbl(v); break;
                case "core_bottom": CoreBottom = Shapes.Dbl(v); break;
                case "first_core": FirstCore = Shapes.Dbl(v); break;
                case "last_core": LastCore = Shapes.Dbl(v); break;
                case "core_shape": CoreShape = Shapes.Str(v); break;
                case "kind": Kind = Shapes.Str(v); break;
                default: throw new PyAttributeError($"'HollowCoreShape' object has no attribute '{name}'");
            }
        }
    }

    /// <summary>Stadium riser: `rises` decks, each carried by a leg; deck tops slope toward the open end.</summary>
    public sealed class RiserShape : Shape
    {
        public int Rises { get; set; } = 2;
        public double RiseHeight { get; set; } = 16.0;
        public double TopRiseHeight { get; set; } = 11.5;
        public double DeckLength { get; set; } = 33.0;
        public double DeckThickness { get; set; } = 4.0;
        public double DeckSlope { get; set; } = 1.0;       // drop of the deck top over its length
        public double LegWidth { get; set; } = 6.0;
        public double LegSlope { get; set; } = 1.0;        // leg is this much narrower at the bottom
        public double LegExtension { get; set; } = 12.0;   // leg extends below the deck it supports
        public override string Kind { get; set; } = "stadium riser";

        public override double Height
        {
            get
            {
                var g = Geometry();
                return g.H;
            }
        }

        (List<double> yb, List<double> xin) Levels()
        {
            double le = LegExtension, td = DeckThickness, hr = RiseHeight;
            var yb = new List<double>();
            for (int i = 0; i < Rises; i++) yb.Add(le + i * (hr + td));
            // each deck spans from the inner face of the previous leg, so legs repeat every deck length
            var xin = new List<double>();
            for (int i = 0; i < Rises; i++) xin.Add((i + 1) * DeckLength);
            return (yb, xin);
        }

        public override Geometry Geometry()
        {
            int n = Rises;
            double Ld = DeckLength, td = DeckThickness, sd = DeckSlope;
            double wl = LegWidth, s2 = LegSlope / 2, le = LegExtension;
            var (yb, xin) = Levels();
            double ytop = Py.At(yb, -1) + td + TopRiseHeight;
            var pts = new List<(double, double)> { (0.0, yb[0]) };
            for (int i = 0; i < n; i++)
            {
                double x0 = xin[i], x1 = xin[i] + wl;
                pts.Add((x0, yb[i])); pts.Add((x0 + s2, yb[i] - le)); pts.Add((x1 - s2, yb[i] - le));
                pts.Add((x1, i + 1 < n ? yb[i + 1] : ytop));
            }
            pts.Add((Py.At(xin, -1), ytop));
            for (int i = n - 1; i > -1; i--)
            {
                pts.Add((xin[i], yb[i] + td));
                double xPrev = i > 0 ? xin[i - 1] : 0.0;
                pts.Add((xPrev, yb[i] + td - sd));
                if (i > 0) pts.Add((xPrev, yb[i - 1] + td));
            }
            // drop duplicate consecutive points
            var clean = new List<(double, double)>();
            foreach (var p in pts)
            {
                if (clean.Count == 0 || Section.Dist(p, clean[clean.Count - 1]) > 1e-9) clean.Add(p);
            }
            if (Section.Dist(clean[0], clean[clean.Count - 1]) < 1e-9) clean.RemoveAt(clean.Count - 1);
            var shear = new List<List<(double, double)>>();
            for (int i = 0; i < n; i++)
            {
                double x0 = xin[i], x1 = xin[i] + wl;
                if (i + 1 < n)
                {
                    int j = i + 1;
                    Func<double, double> top = x => yb[j] + td - sd + sd * (x - xin[j - 1]) / Ld;
                    shear.Add(new List<(double, double)> { (x0, yb[i]), (x0 + s2, yb[i] - le), (x1 - s2, yb[i] - le), (x1, yb[i + 1]),
                                                           (x1, top(x1)), (x0, top(x0)) });
                }
                else
                {
                    shear.Add(new List<(double, double)> { (x0, yb[i]), (x0 + s2, yb[i] - le), (x1 - s2, yb[i] - le), (x1, ytop), (x0, ytop) });
                }
            }
            return new Geometry(new List<List<(double, double)>> { clean }, shear: shear);
        }

        public override string Describe()
        {
            return $"Stadium riser: {Rises} rises of {Py.F(RiseHeight, "g")} in, decks {Py.F(DeckLength, "g")} x " +
                   $"{Py.F(DeckThickness, "g")} in, legs {Py.F(LegWidth, "g")} in";
        }

        public override Shape Clone() => (RiserShape)MemberwiseClone();

        public override PyDict Fields() => PyDict.Of(
            "rises", (long)Rises, "rise_height", RiseHeight, "top_rise_height", TopRiseHeight, "deck_length", DeckLength,
            "deck_thickness", DeckThickness, "deck_slope", DeckSlope, "leg_width", LegWidth, "leg_slope", LegSlope,
            "leg_extension", LegExtension, "kind", Kind);

        public override void SetField(string name, object? v)
        {
            switch (name)
            {
                case "rises": Rises = Shapes.Int(v); break;
                case "rise_height": RiseHeight = Shapes.Dbl(v); break;
                case "top_rise_height": TopRiseHeight = Shapes.Dbl(v); break;
                case "deck_length": DeckLength = Shapes.Dbl(v); break;
                case "deck_thickness": DeckThickness = Shapes.Dbl(v); break;
                case "deck_slope": DeckSlope = Shapes.Dbl(v); break;
                case "leg_width": LegWidth = Shapes.Dbl(v); break;
                case "leg_slope": LegSlope = Shapes.Dbl(v); break;
                case "leg_extension": LegExtension = Shapes.Dbl(v); break;
                case "kind": Kind = Shapes.Str(v); break;
                default: throw new PyAttributeError($"'RiserShape' object has no attribute '{name}'");
            }
        }
    }

    /// <summary>Any section: outline points (y up, bottom at y = 0), optional voids and shear (web) polygons.</summary>
    public sealed class PolygonShape : Shape
    {
        public List<(double, double)> Outline { get; set; } = new List<(double, double)>();
        public List<List<(double, double)>> Voids { get; set; } = new List<List<(double, double)>>();
        public List<List<(double, double)>> Shear { get; set; } = new List<List<(double, double)>>();
        public override string Kind { get; set; } = "polygon";

        public override double Height => Py.Max(Outline.Select(p => p.Item2)) - Py.Min(Outline.Select(p => p.Item2));

        public override Geometry Geometry()
        {
            var shear = Shapes.Copy(Shear);
            if (shear.Count == 0) shear = new List<List<(double, double)>> { Shapes.Copy(Outline) };
            return new Geometry(new List<List<(double, double)>> { Shapes.Copy(Outline) }, voids: Shapes.Copy(Voids), shear: shear);
        }

        public override string Describe()
        {
            return $"Polygon section, {Outline.Count} points, {Voids.Count} voids, depth {Py.F(Height, "g")} in";
        }

        public override Shape Clone()
        {
            var c = (PolygonShape)MemberwiseClone();
            c.Outline = Shapes.Copy(Outline);
            c.Voids = Shapes.Copy(Voids);
            c.Shear = Shapes.Copy(Shear);
            return c;
        }

        public override PyDict Fields() => PyDict.Of(
            "outline", Outline.Select(p => (object?)new List<object?> { p.Item1, p.Item2 }).ToList(),
            "voids", Voids.Select(v => (object?)v.Select(p => (object?)new List<object?> { p.Item1, p.Item2 }).ToList()).ToList(),
            "shear", Shear.Select(v => (object?)v.Select(p => (object?)new List<object?> { p.Item1, p.Item2 }).ToList()).ToList(),
            "kind", Kind);

        public override void SetField(string name, object? v)
        {
            switch (name)
            {
                case "outline": Outline = Shapes.Pts(v); break;
                case "voids": Voids = Shapes.Polys(v); break;
                case "shear": Shear = Shapes.Polys(v); break;
                case "kind": Kind = Shapes.Str(v); break;
                default: throw new PyAttributeError($"'PolygonShape' object has no attribute '{name}'");
            }
        }
    }
}
