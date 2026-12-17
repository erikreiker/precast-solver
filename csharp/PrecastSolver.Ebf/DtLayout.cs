// The dt_solver pieces beam.py borrows to lay the steel out the way Eriksson does: ebf_import.shape_from /
// strands_from (Core's EbfImport), shape.geometry(), and the small private helpers validate._inside and
// ebf_import._height / _spread / _wires (ported here because Core keeps them internal).
using System;
using System.Collections.Generic;
using System.Linq;

namespace PrecastSolver.Ebf
{
    internal static class DtLayout
    {
        /// <summary>Core does not know RawFloat: hand it plain doubles.</summary>
        static object? Plain(object? v)
        {
            switch (v)
            {
                case RawFloat r: return r.Value;
                case PyDict d:
                {
                    var o = new PyDict();
                    foreach (var kv in d) o[kv.Key] = Plain(kv.Value);
                    return o;
                }
                case List<object?> l: return l.Select(Plain).ToList();
                default: return v;
            }
        }

        /// <summary>dt_solver.ebf_import.shape_from</summary>
        public static Shape ShapeFrom(PyDict typicalSection) => EbfImport.ShapeFrom((PyDict)Plain(typicalSection)!);

        /// <summary>shape.geometry()</summary>
        public static Geometry Geometry(Shape shape) => shape.Geometry();

        /// <summary>[(s.x, s.y) for s in strands_from(groups, shape, shift)]</summary>
        public static List<(double x, double y)> StrandsFrom(List<object?> groups, Shape shape, double shift = 0.0) =>
            EbfImport.StrandsFrom((List<object?>)Plain(groups)!, shape, shift).Select(s => (s.X, s.Y)).ToList();

        /// <summary>dt_solver.ebf_import.datum_shift</summary>
        public static double DatumShift(PyDict typicalSection) => EbfImport.DatumShift((PyDict)Plain(typicalSection)!);

        /// <summary>dt_solver.ebf_import.stem_eccentricity(ts)[0]</summary>
        public static double StemEccentricity(PyDict typicalSection) => EbfImport.StemEccentricity((PyDict)Plain(typicalSection)!).E;

        /// <summary>topping_from(tp, shape, L, []) if tp.get("IsIncluded") else None.</summary>
        public static Topping? ToppingOf(PyDict topping, Shape shape, double L)
        {
            var tp = (PyDict)Plain(topping)!;
            return PyV.Truthy(tp.Get("IsIncluded")) ? EbfImport.ToppingFrom(tp, shape, L, new List<string>()) : null;
        }

        /// <summary>topping_from(dict(tp) with CalculateWidthMethod = 0, shape, L, []).width: Eriksson's calculated
        /// topping width.</summary>
        public static double CalculatedToppingWidth(PyDict topping, PyDict typicalSection, double L)
        {
            var tp = (PyDict)Plain(topping)!;   // dict(...): a copy
            tp["CalculateWidthMethod"] = 0L;
            var shape = ShapeFrom(typicalSection);
            return EbfImport.ToppingFrom(tp, shape, L, new List<string>()).Width;
        }

        /// <summary>[s in dropped for s in st] with st = strands_from(groups, shape, shift) and dropped from
        /// strands_in_concrete(st, shape, top).</summary>
        public static List<bool> StrandsDropped(List<object?> groups, Shape shape, Topping? top, double shift)
        {
            var st = EbfImport.StrandsFrom((List<object?>)Plain(groups)!, shape, shift);
            if (StrandsInConcreteFault != null) throw StrandsInConcreteFault();
            var (_, dropped) = EbfImport.StrandsInConcrete(st, shape, top);
            var drop = new HashSet<Strand>(dropped, ReferenceEqualityComparer<Strand>.Instance);
            return st.Select(s => drop.Contains(s)).ToList();
        }

        /// <summary>Tests only (the Python tests' mock.patch.object(ebf_import, "strands_in_concrete", side_effect=...)):
        /// when set, StrandsDropped throws what it returns. Per thread, so parallel tests do not see it.</summary>
        [ThreadStatic] internal static Func<Exception>? StrandsInConcreteFault;

        /// <summary>Python's id(s) identity.</summary>
        sealed class ReferenceEqualityComparer<T> : IEqualityComparer<T> where T : class
        {
            public static readonly ReferenceEqualityComparer<T> Instance = new ReferenceEqualityComparer<T>();
            public bool Equals(T? a, T? b) => ReferenceEquals(a, b);
            public int GetHashCode(T o) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o);
        }

        /// <summary>validate._inside: point in polygon (ray casting); points on the edge count as inside.</summary>
        public static bool InsidePoly(IList<(double, double)> poly, double x, double y)
        {
            int n = poly.Count;
            bool inside = false;
            for (int i = 0; i < n; i++)
            {
                var (x0, y0) = poly[i];
                var (x1, y1) = poly[(i + 1) % n];
                double dist = Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
                if (Math.Min(x0, x1) - 1e-9 <= x && x <= Math.Max(x0, x1) + 1e-9 && Math.Min(y0, y1) - 1e-9 <= y && y <= Math.Max(y0, y1) + 1e-9
                    && Math.Abs((x1 - x0) * (y - y0) - (y1 - y0) * (x - x0)) < 1e-6 * Math.Max(1.0, dist))
                    return true;
                if ((y0 > y) != (y1 > y))
                {
                    if (x < x0 + (y - y0) * (x1 - x0) / (y1 - y0)) inside = !inside;
                }
            }
            return inside;
        }

        /// <summary>ebf_import._height: datumed height (Datum 0 = from the top, 1 = from the bottom) -> above the bottom.</summary>
        public static double Height(PyDict loc, double H) =>
            PyV.Eq(loc.Get("Datum", 1L), 0L) ? H - PyV.D(loc["Location"]) : PyV.D(loc["Location"]);

        /// <summary>ebf_import._spread</summary>
        public static List<double> Spread(double a, double b, long n)
        {
            if (n == 1) return new List<double> { a };
            var r = new List<double>();
            for (long k = 0; k < n; k++) r.Add(a + (b - a) * k / (n - 1));
            return r;
        }

        /// <summary>ebf_import._wires: wire positions at `spacing`, centred in [a, b] (as Eriksson lays out mesh).</summary>
        public static List<double> Wires(double a, double b, double spacing)
        {
            if (spacing <= 0 || b < a) return new List<double>();
            long n = (long)((b - a) / spacing + 1e-9);
            double off = (b - a - n * spacing) / 2;
            var r = new List<double>();
            for (long k = 0; k <= n; k++) r.Add(a + off + k * spacing);
            return r;
        }
    }
}
