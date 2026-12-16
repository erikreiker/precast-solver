// Port of dt_solver/products/loads.py: load helpers shared by the products: uniform area loads (psf) and
// eccentric ledge loads.
using System;
using System.Collections.Generic;
using System.Linq;

namespace PrecastSolver.Products
{
    public static class Loads
    {
        /// <summary>case -> uniform-load key ("D" -> "sdl", ...)</summary>
        public static readonly PyDict CaseToKey = BuildCaseToKey();

        static PyDict BuildCaseToKey()
        {
            var d = new PyDict();
            foreach (var kv in ProductBase.UniformKeys) d[(string)kv.Value!] = kv.Key;
            return d;
        }

        /// <summary>Width (ft) that *_psf loads are multiplied by: the topping width when topped, else the section width
        /// (json_input.from_dict uses the same rule). null = no such width (other products).</summary>
        public static double? LoadWidthFt(PyDict model)
        {
            var t = model.Get("topping") as PyDict ?? new PyDict();
            if (Or(t.Get("thickness_in"), 0) > 0 && Py.Truthy(t.Get("width_in")))
                return Py.ToDouble(t["width_in"]) / 12.0;
            var sec = model.Get("section", new PyDict()) as PyDict ?? new PyDict();
            var kind = ((sec.Get("type") as string) is string s && s.Length > 0 ? s : "double tee").ToLowerInvariant();
            if (kind == "double tee" || kind == "single tee" || kind == "tee")
                return Or(sec.Get("flange_width_in"), 143.5) / 12.0;
            if (kind == "hollow core")
                return Or(sec.Get("width"), 48.0) / 12.0;
            return null;
        }

        static double Or(object? v, double d) => Py.Truthy(v) ? Py.ToDouble(v) : d;

        /// <summary>Move full-length, uniform, concentric line loads of the cases that have a *_psf key into the
        /// uniform area-load fields (exact inverse of json_input's psf -> plf). Other line loads stay.</summary>
        public static PyDict LinesToPsf(PyDict model)
        {
            var loads = model.Get("loads") as PyDict;
            var width = LoadWidthFt(model);
            if (loads == null || loads.Count == 0 || !width.HasValue || width.Value == 0) return model;
            var Lo = model.Get("length_ft");
            var keep = new List<object?>();
            foreach (var ln in ProductInterop.Rows(loads.Get("lines", new List<object?>())))
            {
                var endFt = ln.Get("end_ft") != null ? ln.Get("end_ft") : Lo;
                bool full = Math.Abs(Or(ln.Get("start_ft"), 0.0)) < 1e-9 && Math.Abs(Py.ToDouble(endFt) - Py.ToDouble(Lo)) < 1e-9;
                var ee = ln.Get("ecc_end_in");
                bool flat = !Py.Truthy(ln.Get("ecc_in") ?? 0L) && (ee == null || ee is false || (Py.IsNumber(ee) && Py.ToDouble(ee) == 0)) &&
                            !ln.Keys.Any(k => k.EndsWith("_plf_end", StringComparison.Ordinal));
                if (!(full && flat))
                {
                    keep.Add(ln);
                    continue;
                }
                var rest = new PyDict();
                foreach (var kv in ln)
                {
                    var k = kv.Key; var v = kv.Value;
                    if (k.EndsWith("_plf", StringComparison.Ordinal) && CaseToKey.Has(k.Substring(0, k.Length - 4)))
                    {
                        var key = (string)CaseToKey[k.Substring(0, k.Length - 4)]! + "_psf";
                        loads[key] = Or(loads.Get(key), 0.0) + Py.ToDouble(v) / width.Value;
                    }
                    else if (k != "start_ft" && k != "end_ft" && k != "ecc_in" && k != "ecc_end_in")
                        rest[k] = v;
                }
                if (rest.Any(kv => kv.Key.EndsWith("_plf", StringComparison.Ordinal) && Py.Truthy(kv.Value)))
                {
                    var row = PyDict.Of("start_ft", ln.Get("start_ft", 0.0), "end_ft", ln.Get("end_ft", Lo), "ecc_in", 0.0);
                    row.Update(rest);
                    keep.Add(row);
                }
            }
            loads["lines"] = keep;
            // move existing *_plf uniform keys too
            foreach (var kv in ProductBase.UniformKeys)
            {
                var k = kv.Key;
                var v = loads.Pop(k + "_plf", null);
                if (Py.Truthy(v))
                    loads[k + "_psf"] = Or(loads.Get(k + "_psf"), 0.0) + Py.ToDouble(v) / width.Value;
            }
            foreach (var k in loads.Keys.ToList())
                if (k.EndsWith("_psf", StringComparison.Ordinal) && loads[k] != null)
                    loads[k] = Py.Round(Py.ToDouble(loads[k]), 9);
            return model;
        }

        /// <summary>Line loads with an eccentricity (ledge loads), for the elevation drawing / summaries.</summary>
        public static List<PyDict> LedgeLines(PyDict model) =>
            ProductInterop.Rows(ProductBase.GetPath(model, "loads.lines", new List<object?>()))
                          .Where(ln => Py.Truthy(ln.Get("ecc_in"))).ToList();
    }
}
