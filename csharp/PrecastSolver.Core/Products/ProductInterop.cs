// Small helpers of the products package over the other ported modules' values: check-module rows and
// JSON-like containers (lists of row dicts, tuples stored in result dicts).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PrecastSolver.Checks;

namespace PrecastSolver.Products
{
    public static class ProductInterop
    {
        // ---------------------------------------------------------------- dt_solver.checks modules

        /// <summary>checks.modules(): (name, module) for every check module present, in REGISTRY order.</summary>
        public static List<(string Name, ICheckModule Mod)> Modules() => CheckModules.Modules();

        /// <summary>checks.module(name); PyKeyError when the module is not present.</summary>
        public static ICheckModule Module(string name) => CheckModules.Module(name);

        /// <summary>getattr(mod, "TITLE", name)</summary>
        public static string TitleOf(ICheckModule mod, string name) => mod.Title ?? name;

        // ---------------------------------------------------------------- check rows

        /// <summary>A check row as the Python reads it: a dict row is returned as is (isDict); a (name, ok, detail)
        /// tuple or a CheckRow gives {"name", "ok", "detail", "util", "status", "required"} (getattr(row, ..., None)).</summary>
        public static PyDict RowFields(object row, out bool isDict)
        {
            isDict = false;
            switch (row)
            {
                case PyDict d: isDict = true; return d;
                case CheckRow c: return c.AsDict();
                case ValueTuple<string, bool, string> t:
                    return PyDict.Of("name", t.Item1, "ok", t.Item2, "detail", t.Item3, "util", null, "status", null, "required", null);
                default: throw new PyTypeError($"unexpected check row of type {row.GetType().Name}");
            }
        }

        // ---------------------------------------------------------------- JSON-like containers

        /// <summary>A list of dict rows (List&lt;PyDict&gt;, List&lt;object&gt;, arrays). null = empty.</summary>
        public static List<PyDict> Rows(object? o)
        {
            if (o is List<PyDict> l) return l;
            var r = new List<PyDict>();
            if (o is IEnumerable e && !(o is string) && !(o is PyDict)) foreach (var x in e) r.Add((PyDict)x!);
            return r;
        }

        /// <summary>Items of a tuple / list / array value (ValueTuple, double[], List&lt;object&gt;, ...). null = empty.</summary>
        public static List<object?> Seq(object? o)
        {
            var r = new List<object?>();
            if (o == null) return r;
            var t = o.GetType();
            if (t.FullName != null && t.FullName.StartsWith("System.ValueTuple`", StringComparison.Ordinal))
            {
                foreach (var f in t.GetFields().OrderBy(f => f.Name, StringComparer.Ordinal)) r.Add(f.GetValue(o));
                return r;
            }
            if (o is IEnumerable e && !(o is string)) foreach (var x in e) r.Add(x);
            return r;
        }

        /// <summary>The values of a label -> rows dict (StageResult.Strength / Combos), in order.</summary>
        public static List<List<PyDict>> RowLists(PyDict? d)
        {
            var r = new List<List<PyDict>>();
            if (d != null) foreach (var kv in d) r.Add(Rows(kv.Value));
            return r;
        }
    }
}
