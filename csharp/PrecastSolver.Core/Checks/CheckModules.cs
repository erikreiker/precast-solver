// Port of dt_solver/checks/__init__.py: design checks that sit on top of the member analysis (dapped ends,
// bearings, shortening, ...).
//
// Every module listed in REGISTRY exposes the same small interface (ICheckModule), so the solver, the .ebf
// importer, the JSON format, the report, the GUI and the verification all pick it up without knowing it:
//
//     Name = "dap"                       key: member.Extras[Name], results["extras"][Name], JSON "extras"[Name]
//     Title = "Dapped ends (PCI 5.6)"    shown in reports and the GUI
//     Options                            class with the check's inputs (plain doubles/ints/bools/string; lb, in, psi)
//     FromEbf(p, member)                 -> Options or null. p: the resolved .ebf project dict
//                                          (ebf_import._resolve); null when the file does not use the feature
//     ToDict(opts) -> PyDict             JSON form (everyday units allowed; must round-trip through FromDict)
//     FromDict(d) -> Options
//     Run(solver, res, opts) -> PyDict   results (lb / in / psi); res = DoubleTeeSolver.Run() output
//                                          without "extras" (in-place reactions, sections, ... are available)
//     Checks(out) -> List<CheckRow>      (name, ok, detail[, util, status, required]) rows for the pass/fail table
//     Report(out) -> List<string>        lines for the text report
//
// Modules may also define Prepare(member, opts) (called once before the analysis, e.g. to modify the
// concrete extents at a dap) and NoShearZones(solver, opts) -> [(x0, x1)] (member shear capacity
// not credited there, e.g. thin-webbed dapped ends) -- both optional (HasPrepare / HasNoShearZones).
using System;
using System.Collections.Generic;
using System.Linq;

namespace PrecastSolver.Checks
{
    /// <summary>What a Python dt_solver.checks module exposes (module attributes and functions).</summary>
    public interface ICheckModule
    {
        /// <summary>NAME: key in member.Extras, results["extras"], JSON "extras".</summary>
        string Name { get; }
        /// <summary>TITLE: shown in reports and the GUI.</summary>
        string Title { get; }
        /// <summary>INTRO: one-line description (products/base.check_section).</summary>
        string Intro { get; }
        /// <summary>First line of the module docstring (fallback of INTRO in check_section).</summary>
        string Doc { get; }
        /// <summary>APPLIES_TO: section kinds the check applies to; null = every section type.</summary>
        IReadOnlyList<string>? AppliesTo { get; }
        /// <summary>FIELDS: the GUI form fields (list of dicts: key, label, unit, type, default, group, help, ...).</summary>
        List<PyDict> Fields { get; }
        /// <summary>The module's Options class.</summary>
        Type OptionsType { get; }

        /// <summary>from_ebf(p, member) -> Options or null (feature not used by the file).</summary>
        object? FromEbf(PyDict p, DoubleTee member);
        /// <summary>to_dict(opts): JSON form.</summary>
        PyDict ToDict(object opts);
        /// <summary>from_dict(d): missing keys take the defaults; bad values raise PyValueError.</summary>
        object FromDict(object? d);
        /// <summary>run(solver, res, opts) -> results dict.</summary>
        PyDict Run(DoubleTeeSolver solver, PyDict res, object opts);
        /// <summary>checks(out) -> rows (CheckRow: name, ok, detail, util, status, required).</summary>
        List<CheckRow> Checks(PyDict output);
        /// <summary>report(out) -> text report lines.</summary>
        List<string> Report(PyDict output);

        /// <summary>hasattr(mod, "prepare")</summary>
        bool HasPrepare { get; }
        /// <summary>prepare(member, opts): called once before the analysis.</summary>
        void Prepare(DoubleTee member, object opts);
        /// <summary>hasattr(mod, "no_shear_zones")</summary>
        bool HasNoShearZones { get; }
        /// <summary>no_shear_zones(solver, opts) -> [(x0, x1)] where the member's own shear capacity is not credited.</summary>
        List<(double, double)> NoShearZones(DoubleTeeSolver solver, object opts);
        /// <summary>hasattr(mod, "elevation") (gui/server._extras_drawing). None of the ported modules has one.</summary>
        bool HasElevation { get; }
        /// <summary>elevation(opts, member) -> [{"type": "notch", "end", "length", "depth"}] or null.</summary>
        List<PyDict>? Elevation(object opts, DoubleTee member);
    }

    /// <summary>dt_solver.checks (the package __init__): the registry and the functions that loop over it.</summary>
    public static class CheckModules
    {
        // Ledge design (PCI hanger / punching / ledge flexure) is deliberately not included: Eriksson Beam v5.3
        // follows an older PCI Design Handbook whose ledge provisions changed substantially in later editions.
        public static readonly IReadOnlyList<string> Registry = new[] { "dap", "bearing", "shortening" };   // "vibration" dropped by the user

        static ICheckModule? Load(string name)
        {
            switch (name)
            {
                case "dap": return DapCheck.Instance;
                case "bearing": return BearingCheck.Instance;
                case "shortening": return ShorteningCheck.Instance;
                default: return null;   // a missing module is skipped
            }
        }

        /// <summary>(name, module) for every check module that is present (a missing module is skipped).</summary>
        public static List<(string Name, ICheckModule Mod)> Modules()
        {
            var output = new List<(string, ICheckModule)>();
            foreach (var name in Registry)
            {
                var m = Load(name);
                if (m != null) output.Add((name, m));
            }
            return output;
        }

        /// <summary>module(name): dict(modules())[name]; PyKeyError when not present.</summary>
        public static ICheckModule Module(string name)
        {
            foreach (var (n, m) in Modules())
                if (n == name) return m;
            throw new PyKeyError(name);
        }

        /// <summary>Alias of Module(name).</summary>
        public static ICheckModule Get(string name) => Module(name);

        /// <summary>"name" in dict(modules())</summary>
        public static bool Has(string name) => Modules().Any(t => t.Name == name);

        /// <summary>Read every check's options from a resolved .ebf project onto member.Extras.</summary>
        public static void FromEbf(PyDict p, DoubleTee member)
        {
            foreach (var (name, mod) in Modules())
            {
                var opts = mod.FromEbf(p, member);
                if (opts != null)
                    member.Extras[name] = opts;
            }
        }

        public static void Prepare(DoubleTee member)
        {
            foreach (var (name, mod) in Modules())
            {
                if (member.Extras.ContainsKey(name) && mod.HasPrepare)
                    mod.Prepare(member, member.Extras[name]);
            }
        }

        /// <summary>(x0, x1) ranges where a module takes away the member's own shear capacity (optional module
        /// function NoShearZones(solver, opts), e.g. thin-webbed dapped ends).</summary>
        public static List<(double, double)> NoShearZones(DoubleTeeSolver solver)
        {
            var output = new List<(double, double)>();
            foreach (var (name, mod) in Modules())
            {
                var opts = ExtrasGet(solver.Dt, name);
                if (opts != null && mod.HasNoShearZones)
                    output.AddRange(mod.NoShearZones(solver, opts));
            }
            return output;
        }

        public static PyDict RunAll(DoubleTeeSolver solver, PyDict res)
        {
            var output = new PyDict();
            foreach (var (name, mod) in Modules())
            {
                var opts = ExtrasGet(solver.Dt, name);
                if (opts != null)
                    output[name] = mod.Run(solver, res, opts);
            }
            return output;
        }

        public static List<CheckRow> CheckRows(PyDict res)
        {
            var rows = new List<CheckRow>();
            var extras = res.Get("extras") as PyDict ?? new PyDict();
            foreach (var (name, mod) in Modules())
            {
                if (extras.Has(name))
                    rows.AddRange(mod.Checks((PyDict)extras[name]!));
            }
            return rows;
        }

        public static List<string> ReportLines(PyDict res)
        {
            var lines = new List<string>();
            var extras = res.Get("extras") as PyDict ?? new PyDict();
            foreach (var (name, mod) in Modules())
            {
                if (extras.Has(name))
                {
                    lines.Add("");
                    lines.Add(mod.Title);
                    lines.Add(new string('-', mod.Title.Length));
                    lines.AddRange(mod.Report((PyDict)extras[name]!));
                }
            }
            return lines;
        }

        public static PyDict ToDict(DoubleTee member)
        {
            var output = new PyDict();
            foreach (var (name, mod) in Modules())
            {
                if (member.Extras.ContainsKey(name))
                    output[name] = mod.ToDict(member.Extras[name]);
            }
            return output;
        }

        public static void FromDict(PyDict? d, DoubleTee member)
        {
            foreach (var (name, mod) in Modules())
            {
                if (d != null && d.Has(name))
                    member.Extras[name] = mod.FromDict(d[name]);
            }
        }

        /// <summary>member.extras.get(name) (works whatever dictionary type DoubleTee.Extras is).</summary>
        internal static object? ExtrasGet(DoubleTee member, string name)
        {
            return member.Extras.TryGetValue(name, out var v) ? v : null;
        }
    }

    /// <summary>Small Python-semantics helpers shared by the check modules.</summary>
    internal static class CheckUtil
    {
        /// <summary>Python max(a, b): a unless b &gt; a.</summary>
        public static double Max(double a, double b) => b > a ? b : a;
        /// <summary>Python min(a, b): a unless b &lt; a.</summary>
        public static double Min(double a, double b) => b < a ? b : a;

        /// <summary>d.get(key, fallback) as a plain object: the stored value (None included) when the key exists.
        /// (PyDict.Get(key, 6.0) would bind to the generic Get&lt;double&gt; and turn a stored None into 0.)</summary>
        public static object? Get(PyDict d, string key, object? fallback) => d.Get(key, fallback);

        /// <summary>(d.get(key) or {}) for a dict value.</summary>
        public static PyDict Sub(PyDict? d, string key)
        {
            if (d == null) return new PyDict();
            var v = d.Get(key);
            return Py.Truthy(v) && v is PyDict pd ? pd : new PyDict();
        }

        /// <summary>float(x or fallback)</summary>
        public static double FloatOr(object? v, double fallback) => Py.Truthy(v) ? Py.ToDouble(v) : fallback;

        /// <summary>A shape's kind (getattr(shape, "kind", None)).</summary>
        public static string? Kind(object? shape) => (shape as Shape)?.Kind;

        /// <summary>shape.geometry()</summary>
        public static Geometry ShapeGeometry(object? shape)
        {
            switch (shape)
            {
                case Shape s: return s.Geometry();
                case null: throw new PyAttributeError("'NoneType' object has no attribute 'geometry'");
                default: throw new PyAttributeError($"'{shape.GetType().Name}' object has no attribute 'geometry'");
            }
        }

        /// <summary>A Python-like sequence of numbers (List&lt;double&gt;, double[], List&lt;object?&gt;, ...) as a list.</summary>
        public static List<double> Doubles(object? o)
        {
            switch (o)
            {
                case List<double> l: return l;
                case IEnumerable<double> e: return e.ToList();
                case System.Collections.IEnumerable e2:
                    var r = new List<double>();
                    foreach (var x in e2) r.Add(Py.ToDouble(x));
                    return r;
                default: throw new PyTypeError($"'{Py.PyTypeName(o)}' object is not iterable");
            }
        }

        /// <summary>Pairs (x0, x1) stored in a result (List&lt;(double, double)&gt; or JSON lists of 2).</summary>
        public static List<(double, double)> Pairs(object? o)
        {
            switch (o)
            {
                case null: return new List<(double, double)>();
                case List<(double, double)> l: return l;
                case IEnumerable<(double, double)> e: return e.ToList();
                case System.Collections.IEnumerable e2:
                    var r = new List<(double, double)>();
                    foreach (var x in e2)
                    {
                        var p = Doubles(x);
                        r.Add((p[0], p[1]));
                    }
                    return r;
                default: throw new PyTypeError($"'{Py.PyTypeName(o)}' object is not iterable");
            }
        }

        /// <summary>A list of strings stored in a result.</summary>
        public static List<string> Strings(object? o)
        {
            var r = new List<string>();
            if (o is System.Collections.IEnumerable e && !(o is string))
                foreach (var x in e) r.Add(Py.Str(x));
            return r;
        }

        /// <summary>t[i] of a 2-tuple.</summary>
        public static double Item((double, double) t, int i) => i == 0 ? t.Item1 : t.Item2;
    }
}
