// Port of dt_solver/json_input.py: read a double tee from a plain JSON file in everyday units (ft, in, psi, plf/psf).
//
// Example (every key except length_ft has a default -- the demo 12DT32-style tee):
//
// {
//   "name": "12DT32 50 ft",
//   "length_ft": 50,
//   "section": {"flange_width_in": 143.5, "flange_thickness_in": 2, "stem_height_in": 30,
//               "stem_top_width_in": 7.75, "stem_bottom_width_in": 5.75, "stem_spacing_in": 72, "stems": 2},
//   "concrete": {"fc_psi": 5000, "fci_psi": 3500, "unit_weight_pcf": 150},
//   "topping": {"thickness_in": 3, "width_in": 144, "fc_psi": 4000},
//   "strands": {"diameter_in": 0.5, "area_in2": 0.153, "fpu_psi": 270000, "pull": 0.70,
//               "rows_in": [2, 4, 6, 8, 10],
//               "debond": [{"row_in": 4, "length_in": 60}]},
//   "bearing": {"start_in": 0, "end_in": 0, "length_in": 6},
//   "loads": {"sdl_plf": 120, "live_plf": 750},
//   "stripping": {"lift_in": 24, "multiplier": 1.4}
// }
//
// "strands.rows_in" are strand heights above the stem bottom, one strand per stem per row. Use
// "strands.list" for any other layout: [{"x_in": .., "y_in": .., "debond_in": ..}, ...].
// Harped strands: "strands.draping": [{"strand_ids": [9, 10], "points": [[x_in, y_in], ...]}] (strand
// numbers as listed; the layout gives the height at the member ends, each point the height at x_in from
// the start), or a "profile": [[x_in, y_in], ...] on a "strands.list" entry.
// Loads can be given as *_psf (multiplied by the flange width) or *_plf. Keys: sdl (composite dead),
// dnc (non-composite dead), live, roof_live, snow.
//
// PY-NOTE (C#): the model's fields are typed, so a JSON value of the wrong type (e.g. a string where a number goes)
// is converted (or raises TypeError) here, where Python would store it and fail later (validate). Integers read
// from JSON become doubles in the model, so ToDict writes 5000.0 where Python writes back the 5000 it was given.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PrecastSolver.Checks;

namespace PrecastSolver
{
    public static class JsonInput
    {
        public static readonly PyDict LoadKeys = PyDict.Of("sdl", "D", "dnc", "Dnc", "live", "L", "roof_live", "Lr", "snow", "S", "roof", "R");

        /// <summary>SHAPES: the section types other than the double tee (in Python's order).</summary>
        public static readonly string[] ShapeTypes = { "inverted tee", "l beam", "spandrel", "hollow core", "stadium riser", "polygon" };

        public static readonly string[] Cases = { "D", "Dnc", "L", "Lr", "S", "R", "W", "E" };

        // ------------------------------------------------------------------ dict helpers (Python dict.get semantics)

        static PyDict Sub(PyDict d, string key)
        {
            var v = d.Get(key, null);
            if (!d.Has(key)) return new PyDict();
            return AsDict(v);
        }

        static PyDict AsDict(object? v)
        {
            if (v is PyDict pd) return pd;
            throw new PyAttributeError($"'{Py.PyTypeName(v)}' object has no attribute 'get'");
        }

        static List<object?> Lst(PyDict d, string key)
        {
            if (!d.Has(key)) return new List<object?>();
            var v = d[key];
            if (v is List<object?> l) return l;
            if (v is System.Collections.IEnumerable e && !(v is string) && !(v is PyDict)) return e.Cast<object?>().ToList();
            throw new PyTypeError($"'{Py.PyTypeName(v)}' object is not iterable");
        }

        static double Dg(PyDict d, string key, double fallback) => d.Has(key) ? Py.ToDouble(d[key]) : fallback;
        static double? DgN(PyDict d, string key) { var v = d.Get(key); return v == null ? (double?)null : Py.ToDouble(v); }
        static double Req(PyDict d, string key) => Py.ToDouble(d[key]);   // d[key]: KeyError when missing
        static bool Bg(PyDict d, string key, bool fallback) => d.Has(key) ? Py.Truthy(d[key]) : fallback;
        static string Sg(PyDict d, string key, string fallback) => d.Has(key) ? (d[key] as string ?? Py.Str(d[key])) : fallback;

        /// <summary>range(v): Python accepts only integers.</summary>
        static int IntArg(object? v)
        {
            if (v is long l) return (int)l;
            if (v is int i) return i;
            if (v is bool b) return b ? 1 : 0;
            throw new PyTypeError($"'{Py.PyTypeName(v)}' object cannot be interpreted as an integer");
        }

        static (double, double) Tup(object? p)
        {
            if (p is ValueTuple<double, double> t) return t;
            var xy = ((System.Collections.IEnumerable)p!).Cast<object?>().ToList();
            if (xy.Count != 2) throw new PyValueError(xy.Count > 2 ? "too many values to unpack (expected 2)" : $"not enough values to unpack (expected 2, got {xy.Count})");
            return (Py.ToDouble(xy[0]), Py.ToDouble(xy[1]));
        }

        static int CmpTup((double, double) a, (double, double) b)
        {
            int c = a.Item1.CompareTo(b.Item1);
            return c != 0 ? c : a.Item2.CompareTo(b.Item2);
        }

        static List<(double, double)> SortedTups(IEnumerable<(double, double)> xs)
        {
            // sorted() of tuples: stable, by x then y
            return xs.Select((v, i) => (v, i)).OrderBy(t => t.v.Item1).ThenBy(t => t.v.Item2).ThenBy(t => t.i).Select(t => t.v).ToList();
        }

        static PyDict FloatDict(PyDict src)
        {
            var o = new PyDict();
            foreach (var kv in src) o[kv.Key] = Py.ToDouble(kv.Value);
            return o;
        }

        static string SortedJoin(IEnumerable<string> keys) => string.Join(", ", keys.OrderBy(k => k, StringComparer.Ordinal));

        // ------------------------------------------------------------------ shapes

        /// <summary>section.type: double tee (default) | inverted tee | l beam | spandrel | hollow core |
        /// stadium riser | polygon. For the non-double-tee types the remaining keys are the shape's own
        /// field names in inches (see shapes.py), e.g. {"type": "inverted tee", "flange_width": 40, ...}.</summary>
        public static Shape ShapeFromDict(PyDict sec)
        {
            string kind = Sg(sec, "type", "double tee").ToLowerInvariant();
            if (kind == "double tee" || kind == "single tee" || kind == "tee")
            {
                return new DoubleTeeShape
                {
                    FlangeWidth = Dg(sec, "flange_width_in", 143.5), FlangeThickness = Dg(sec, "flange_thickness_in", 2.0),
                    StemHeight = Dg(sec, "stem_height_in", 30.0), StemTopWidth = Dg(sec, "stem_top_width_in", 7.75),
                    StemBottomWidth = Dg(sec, "stem_bottom_width_in", 5.75), StemSpacing = Dg(sec, "stem_spacing_in", 72.0),
                    StemCount = sec.Has("stems") ? IntArg(sec["stems"]) : 2, FirstStem = DgN(sec, "first_stem_in"),
                    ChamferStemFlange = 0.0, ChamferStemBottom = 0.0,
                };
            }
            if (Array.IndexOf(ShapeTypes, kind) < 0)
                throw new PyValueError($"unknown section type {Py.Repr(kind)}; use one of: double tee, {string.Join(", ", ShapeTypes)}");
            var args = new PyDict();
            foreach (var kv in sec) if (kv.Key != "type") args[kv.Key] = kv.Value;
            if (kind == "polygon")
            {
                args = PyDict.Of(
                    "outline", Lst(args, "outline").Select(p => (object?)Tup(p)).ToList(),
                    "voids", Lst(args, "voids").Select(v => (object?)((System.Collections.IEnumerable)v!).Cast<object?>().Select(p => (object?)Tup(p)).ToList()).ToList(),
                    "shear", Lst(args, "shear").Select(v => (object?)((System.Collections.IEnumerable)v!).Cast<object?>().Select(p => (object?)Tup(p)).ToList()).ToList());
            }
            if (kind == "l beam")
            {
                args.SetDefault("stem_from_right", 0.0);
                args.SetDefault("kind", "L beam");
            }
            return Shapes.Construct(kind, args);
        }

        // ------------------------------------------------------------------ bars / drape helpers

        public static readonly HashSet<string> TopKeys = new HashSet<string>(StringComparer.Ordinal)
        {
            "name", "length_ft", "section", "concrete", "topping", "strands", "bearing", "loads", "stripping",
            "transportation", "erection", "criteria", "roof_as_live", "unsymmetric_bending", "stirrups", "mild",
            "pattern_live", "source", "extras", "analysis_points", "extra_points_in",
        };

        /// <summary>ASTM A615 bars: size -> (area in2, diameter in)</summary>
        public static readonly Dictionary<long, (double Area, double Diameter)> BarSizes = new Dictionary<long, (double, double)>
        {
            [3] = (0.11, 0.375), [4] = (0.20, 0.5), [5] = (0.31, 0.625), [6] = (0.44, 0.75), [7] = (0.60, 0.875),
            [8] = (0.79, 1.0), [9] = (1.00, 1.128), [10] = (1.27, 1.27), [11] = (1.56, 1.41),
        };

        static (double, double) BarSize(PyDict q)
        {
            if (q.Has("size"))
            {
                var sv = q["size"];
                long n = Py.ToInt((sv as string ?? Py.Str(sv)).TrimStart('#'));
                if (!BarSizes.ContainsKey(n))
                    throw new PyValueError($"bar size #{n} is not a standard size (#3 - #11)");
                var (a, d) = BarSizes[n];
                return (Dg(q, "area_in2", a), Dg(q, "diameter_in", d));
            }
            double area = Req(q, "area_in2");
            return (area, q.Has("diameter_in") ? Py.ToDouble(q["diameter_in"]) : Math.Pow(4 * area / 3.14159265, 0.5));
        }

        /// <summary>Strand list entry -> drape profile: "profile" [[x_in, y_in], ...] or up to two drape points
        /// "drape_x1_ft"/"drape_y1_in", "drape_x2_ft"/"drape_y2_in" (the GUI's columns).</summary>
        static List<(double, double)>? Profile(PyDict q, double L)
        {
            if (Py.Truthy(q.Get("profile")))
                return Lst(q, "profile").Select(Tup).ToList();
            var raw = new List<(double, double)>();
            foreach (var k in new[] { 1, 2 })
            {
                if (q.Get($"drape_x{k}_ft") != null && q.Get($"drape_y{k}_in") != null)
                    raw.Add((Req(q, $"drape_x{k}_ft") * 12.0, Req(q, $"drape_y{k}_in")));
            }
            var pts = SortedTups(raw);
            if (pts.Count == 0) return null;
            double y = Req(q, "y_in");
            var out_ = new List<(double, double)> { (0.0, y) };
            out_.AddRange(pts);
            out_.Add((L, y));
            return out_;
        }

        /// <summary>Inverse of _profile for to_dict: drape-point columns when they describe the profile exactly.</summary>
        static PyDict DrapeFields(Strand s, double L)
        {
            var p = s.Profile;
            if (p == null || p.Count == 0) return new PyDict();
            var inner = Py.Slice(p, 1, -1);
            if (inner.Count <= 2 && p[0].Item1 == 0.0 && p[0].Item2 == s.Y && Math.Abs(p[p.Count - 1].Item1 - L) < 1e-6 && p[p.Count - 1].Item2 == s.Y)
            {
                var out_ = new PyDict();
                for (int k = 1; k <= inner.Count; k++)
                {
                    out_[$"drape_x{k}_ft"] = inner[k - 1].Item1 / 12.0;
                    out_[$"drape_y{k}_in"] = inner[k - 1].Item2;
                }
                return out_;
            }
            return PyDict.Of("profile", p.Select(q => (object?)new List<object?> { q.Item1, q.Item2 }).ToList());
        }

        /// <summary>"mild": {"fy_psi", "Es_psi", "mesh_fy_psi",
        ///     "bars":   [{"x_in", "y_in", "size": "#5" | "area_in2", "start_ft", "end_ft",
        ///                 "start_anchor" / "end_anchor": straight | hook | headed | mechanical}],
        ///     "groups": [{"size", "rows", "columns", "bottom_in", "top_in" (heights; one row sits midway),
        ///                 "x_left_in", "x_right_in" (from the left edge), "start_ft", "end_ft"}],
        ///     "mesh":   [{"orientation": horizontal | vertical, "at_in" (height, or x for vertical),
        ///                 "from_in", "to_in" (x range, or height range), "spacing_in", "wire_area_in2",
        ///                 "start_ft", "end_ft", "use_for_flexure"}]}
        /// Bars run the full length unless start_ft / end_ft (from the member start) are given.</summary>
        public static List<MildBar> MildFromDict(PyDict m, double L, Shape shape)
        {
            var out_ = new List<MildBar>();
            (double, double) Span(PyDict q) => (Dg(q, "start_ft", 0.0) * 12.0, Dg(q, "end_ft", L / 12.0) * 12.0);
            foreach (var qo in Lst(m, "bars"))
            {
                var q = AsDict(qo);
                var (a, dia) = BarSize(q);
                var (s, e) = Span(q);
                out_.Add(new MildBar(Req(q, "x_in"), Req(q, "y_in"), a, dia, s, e, startAnchor: Sg(q, "start_anchor", "straight"),
                                     endAnchor: Sg(q, "end_anchor", "straight")));
            }
            foreach (var go in Lst(m, "groups"))
            {
                var g = AsDict(go);
                var (a, dia) = BarSize(g);
                var (s, e) = Span(g);
                object? rows = g.Get("rows", 1L), cols = g.Get("columns", 1L);
                object? ybo = g.Has("bottom_in") ? g["bottom_in"] : g.Get("y_in");
                object? yto = g.Has("top_in") ? g["top_in"] : g.Get("y_in");
                double yb = Py.ToDouble(ybo), yt = Py.ToDouble(yto);
                List<double> ys;
                if (Py.ToDouble(rows) == 1) ys = new List<double> { (yb + yt) / 2 };
                else { int nr = IntArg(rows); ys = Py.Range(nr).Select(k => yb + (yt - yb) * k / (nr - 1)).ToList(); }
                double xl = Req(g, "x_left_in"), xr = g.Has("x_right_in") ? Py.ToDouble(g["x_right_in"]) : xl;
                List<double> xs;
                if (Py.ToDouble(cols) == 1) xs = new List<double> { (xl + xr) / 2 };
                else { int nc = IntArg(cols); xs = Py.Range(nc).Select(k => xl + (xr - xl) * k / (nc - 1)).ToList(); }
                string sa = Sg(g, "start_anchor", "straight"), ea = Sg(g, "end_anchor", "straight");
                foreach (var y in ys)
                    foreach (var x in xs)
                        out_.Add(new MildBar(x, y, a, dia, s, e, startAnchor: sa, endAnchor: ea));
            }
            foreach (var wo in Lst(m, "mesh"))
            {
                var w = AsDict(wo);
                double a = Dg(w, "wire_area_in2", 0.04);
                var (s, e) = Span(w);
                var pos = EbfImport.Wires(Req(w, "from_in"), Req(w, "to_in"), Req(w, "spacing_in"));
                double at = Req(w, "at_in");
                var pts = Sg(w, "orientation", "horizontal") == "horizontal"
                    ? pos.Select(p => (p, at)).ToList()
                    : pos.Select(p => (at, p)).ToList();
                bool uff = Bg(w, "use_for_flexure", true);
                double cs = w.Has("cross_spacing_in") && Py.Truthy(w["cross_spacing_in"]) ? Py.ToDouble(w["cross_spacing_in"]) : 0.0;
                foreach (var (x, y) in pts)
                    out_.Add(new MildBar(x, y, a, Math.Pow(4 * a / 3.14159265, 0.5), s, e, kind: "mesh", useForFlexure: uff, crossSpacing: cs));
            }
            foreach (var qo in Lst(m, "wires"))   // individual mesh wires (as written by to_dict)
            {
                var q = AsDict(qo);
                double a = Dg(q, "area_in2", 0.04);
                var (s, e) = Span(q);
                double cs = q.Has("cross_spacing_in") && Py.Truthy(q["cross_spacing_in"]) ? Py.ToDouble(q["cross_spacing_in"]) : 0.0;
                out_.Add(new MildBar(Req(q, "x_in"), Req(q, "y_in"), a, Math.Pow(4 * a / 3.14159265, 0.5), s, e, kind: "mesh",
                                     useForFlexure: Bg(q, "use_for_flexure", true), crossSpacing: cs));
            }
            var allowed = new[] { "fy_psi", "Es_psi", "mesh_fy_psi", "bars", "groups", "mesh", "wires" };
            var unknown = m.Keys.Where(k => !allowed.Contains(k)).ToList();
            if (unknown.Count > 0)
                throw new PyValueError($"unknown mild key(s): {SortedJoin(unknown)}");
            return out_;
        }

        public static readonly HashSet<string> LoadItemKeys = new HashSet<string>(
            LoadKeys.Keys.SelectMany(k => new[] { k + "_plf", k + "_psf" }).Concat(new[] { "lines", "points", "moments" }), StringComparer.Ordinal);

        public static readonly string[] RowLists =
        {
            "strands.list", "strands.groups", "strands.draping", "mild.bars", "mild.groups", "mild.mesh", "mild.wires",
            "stirrups.zones", "loads.lines", "loads.points", "loads.moments",
        };

        /// <summary>Blank (null) cells of table rows and blank uniform loads mean "not given" (the key's default), as
        /// the GUI writes them. Returns a shallow-copied dict; the caller's model is not changed.</summary>
        static PyDict DropBlanks(PyDict d)
        {
            d = d.Copy();
            foreach (var path in RowLists)
            {
                var parts = path.Split('.');
                string top = parts[0], key = parts[1];
                object? rows = d.Get(top) is PyDict td ? td.Get(key) : null;
                if (rows is List<object?> rl)
                {
                    var nt = ((PyDict)d[top]!).Copy();
                    d[top] = nt;
                    nt[key] = rl.Select(r => r is PyDict rd ? (object?)new PyDict(rd.Where(kv => kv.Value != null)) : r).ToList();
                }
            }
            if (d.Get("loads") is PyDict ld)
                d["loads"] = new PyDict(ld.Where(kv => kv.Value != null));
            return d;
        }

        /// <summary>allowed values of the criteria's string options (a typo such as "fiber" must not fall back silently)</summary>
        public static readonly (string Key, string[] Allowed)[] CriteriaEnums =
        {
            ("transfer_supports", new[] { "lifts", "ends" }),
            ("torsion_method", new[] { "ACI", "PCI", "Slender" }),
            ("mixed_pull_fse", new[] { "absolute", "proportional" }),
            ("shear_d_hogging", new[] { "conservative", "eriksson" }),
            ("torsion_over_tnmax", new[] { "no_concrete", "eriksson" }),
            ("vci_mcre", new[] { "aci", "eriksson" }),
            ("vci_vi", new[] { "aci", "eriksson" }),
            ("live_defl_cracked", new[] { "pci", "bilinear", "fibre" }),
            ("camber_lt", new[] { "camber", "final" }),
            ("lt_iteration", new[] { "fixed_point", "eriksson" }),
            ("debond_dev_ends", new[] { "strand", "end" }),
            ("strand_dev_scope", new[] { "ld", "lt_ld" }),
            ("cracked_prestress", new[] { "consistent", "eriksson" }),
            ("hogging_defl_icr", new[] { "uncracked", "eriksson" }),
            ("crack_control_bars", new[] { "tension_layer", "any" }),
            ("crack_control_cover", new[] { "tension_face", "nearest" }),
            ("crack_spacing_negative", new[] { "zero", "eriksson" }),
            ("comp_zone_steel", new[] { "none", "eriksson" }),
            ("strand_curve", new[] { "pci", "eriksson" }),
            ("phi_dev_transition", new[] { "min", "interpolate" }),
            ("phi_dev_weight", new[] { "force", "area" }),
            ("bar_cover", new[] { "fixed", "section" }),
            ("bar_dev_compression", new[] { "tension", "aci", "eriksson" }),
            ("deflection_integration", new[] { "exact", "stations" }),
            ("live_defl_cases", new[] { "all", "L" }),
            ("total_defl_dead", new[] { "full", "combination" }),
            ("lambda_rules", new[] { "conservative", "eriksson" }),
            ("per_foot_width", new[] { "slab", "topping" }),
            ("stirrup_credit", new[] { "spacing", "eriksson" }),
            ("service_class_fibre", new[] { "bottom", "any" }),
            ("slender_flexure_region", new[] { "none", "eriksson" }),
            ("drape_slope_tie", new[] { "right", "fraction" }),
            ("vp_sign", new[] { "oppose", "magnitude" }),
            ("torsion_xxy_split", new[] { "max", "eriksson" }),
            ("debond_point_test", new[] { "distance", "fraction" }),
            ("vs_cap", new[] { "cap", "eriksson" }),
            ("shear_fy_limit", new[] { "aci", "eriksson" }),
            ("hs_demand", new[] { "total", "composite" }),
            ("hs_method", new[] { "ACI", "PCI" }),
            ("hs_fc", new[] { "precast", "weakest" }),
            ("topping_strands", new[] { "none", "inplace" }),
        };
        public static readonly (string Key, string[] Allowed)[] LossEnums =
        {
            ("method", new[] { "PCI", "MANUAL" }),
            ("relaxation_pull", new[] { "strand", "average" }),
            ("early_relaxation", new[] { "magura", "eriksson" }),
            ("relaxation_constants", new[] { "pci", "eriksson" }),
            ("handling_losses", new[] { "construction", "release" }),
        };

        /// <summary>Raise ValueError for an unknown value of a string criteria option.</summary>
        public static void CheckCriteriaEnums(Criteria crit)
        {
            var bad = new List<string>();
            foreach (var (k, v) in CriteriaEnums)
            {
                var val = crit.GetField(k);
                if (!(val is string sv && v.Contains(sv)))
                    bad.Add($"criteria.{k} = {Py.Repr(val)} (allowed: {string.Join(", ", v)})");
            }
            foreach (var (k, v) in LossEnums)
            {
                var val = crit.Losses.GetField(k) as string ?? "";
                var test = k == "method" ? val.ToUpperInvariant() : val;
                if (!v.Contains(test))
                    bad.Add($"criteria.losses.{k} = {Py.Repr(val)} (allowed: {string.Join(", ", v)})");
            }
            if (bad.Count > 0)
                throw new PyValueError("unknown option value(s): " + string.Join("; ", bad));
        }

        // ------------------------------------------------------------------ from_dict

        public static DoubleTee FromDict(PyDict d)
        {
            d = DropBlanks(d);
            var unknown = d.Keys.Where(k => !TopKeys.Contains(k)).ToList();
            if (unknown.Count > 0)
                throw new PyValueError($"unknown input key(s): {SortedJoin(unknown)} (allowed: {SortedJoin(TopKeys)})");
            unknown = Sub(d, "loads").Keys.Where(k => !LoadItemKeys.Contains(k)).ToList();
            if (unknown.Count > 0)
                throw new PyValueError($"unknown load key(s): {SortedJoin(unknown)}; use <case>_plf / <case>_psf with case in " +
                                       $"{string.Join(", ", LoadKeys.Keys)}, or 'lines' / 'points'");
            if (!d.Has("length_ft"))
                throw new PyValueError("length_ft is required");
            var sec = Sub(d, "section");
            var shape = ShapeFromDict(sec);
            var c = Sub(d, "concrete");
            var concrete = new Concrete(fc: Dg(c, "fc_psi", 5000.0), fci: Dg(c, "fci_psi", 3500.0),
                                        unitWeight: Dg(c, "unit_weight_pcf", 150.0), Ec: DgN(c, "Ec_psi"), Eci: DgN(c, "Eci_psi"),
                                        lightweightLambda: Dg(c, "lambda", 1.0), lambdaInitial: DgN(c, "lambda_initial"));
            var t = Sub(d, "topping");
            var topping = new Topping();
            if (Dg(t, "thickness_in", 0) > 0)
            {
                var g = shape.Geometry();
                topping = new Topping
                {
                    Thickness = Req(t, "thickness_in"),
                    Width = t.Has("width_in") ? Py.ToDouble(t["width_in"]) : g.Xmax - g.Xmin,
                    HaunchThickness = Dg(t, "haunch_in", 0.0), HaunchWidth = Dg(t, "haunch_width_in", 0.0),
                    Alignment = Sg(t, "alignment", "center"),
                    Offset = Py.Truthy(t.Get("offset_in")) ? Py.ToDouble(t["offset_in"]) : 0.0,
                    Concrete = new Concrete(fc: Dg(t, "fc_psi", 4000.0), fci: 0.0, unitWeight: Dg(t, "unit_weight_pcf", 150.0), Ec: DgN(t, "Ec_psi")),
                    Composite = Bg(t, "composite", true), AddWeight = Bg(t, "add_weight", true),
                };
            }
            var s = Sub(d, "strands");
            double dia = Dg(s, "diameter_in", 0.5), area = Dg(s, "area_in2", 0.153);
            var strands = new List<Strand>();
            if (s.Has("list"))
            {
                var lst = Lst(s, "list");
                for (int i = 0; i < lst.Count; i++)
                {
                    var q = AsDict(lst[i]);
                    double x = Req(q, "x_in"), y = Req(q, "y_in");
                    double ar = Dg(q, "area_in2", area), di = Dg(q, "diameter_in", dia);
                    double dbs = q.Has("debond_start_in") ? Py.ToDouble(q["debond_start_in"]) : Dg(q, "debond_in", 0.0);
                    double dbe = q.Has("debond_end_in") ? Py.ToDouble(q["debond_end_in"]) : Dg(q, "debond_in", 0.0);
                    var pull = DgN(q, "pull");
                    var prof = Profile(q, Py.ToDouble(d["length_ft"]) * 12.0);
                    strands.Add(new Strand(x, y, ar, di, dbs, dbe, i + 1, pull, prof));
                }
            }
            else if (s.Has("groups"))
            {
                // Eriksson-style groups: rows x columns, columns spread evenly between x_left_in and x_right_in
                foreach (var go in Lst(s, "groups"))
                {
                    var g = AsDict(go);
                    object? cols = g.Get("columns", 1L);
                    double xl = Req(g, "x_left_in"), xr = g.Has("x_right_in") ? Py.ToDouble(g["x_right_in"]) : xl;
                    List<double> xs;
                    if (Py.ToDouble(cols) == 1) xs = new List<double> { xl };
                    else { int nc = IntArg(cols); xs = Py.Range(nc).Select(k => xl + (xr - xl) * k / (nc - 1)).ToList(); }
                    int rows = IntArg(g.Get("rows", 1L));
                    for (int r = 0; r < rows; r++)
                    {
                        foreach (var x in xs)
                        {
                            strands.Add(new Strand(x: x, y: Req(g, "bottom_row_in") + r * Dg(g, "row_spacing_in", 2.0),
                                                   area: Dg(g, "area_in2", area), diameter: Dg(g, "diameter_in", dia),
                                                   debondStart: Dg(g, "debond_in", 0.0), debondEnd: Dg(g, "debond_in", 0.0),
                                                   id: strands.Count + 1, pull: DgN(g, "pull")));
                        }
                    }
                }
            }
            else
            {
                var debond = new Dictionary<double, PyDict>();
                foreach (var bo in Lst(s, "debond"))
                {
                    var b = AsDict(bo);
                    debond[Py.Round(Req(b, "row_in"), 4)] = b;
                }
                var rowsIn = s.Has("rows_in") ? Lst(s, "rows_in").Select(Py.ToDouble).ToList() : new List<double> { 2, 4, 6, 8, 10 };
                if (!(shape is DoubleTeeShape dts))
                    throw new PyAttributeError($"'{shape.GetType().Name}' object has no attribute 'stem_centres'");
                foreach (var y in rowsIn)
                {
                    foreach (var xc in dts.StemCentres())
                    {
                        var b = debond.TryGetValue(Py.Round(y, 4), out var bb) ? bb : new PyDict();
                        double L0 = Dg(b, "length_in", 0.0);
                        strands.Add(new Strand(x: xc, y: y, area: area, diameter: dia, debondStart: Dg(b, "start_in", L0),
                                               debondEnd: Dg(b, "end_in", L0), id: strands.Count + 1));
                    }
                }
            }
            // draping (harped strands), as Eriksson: the layout places the strands at the member ends and each
            // drape point sets their height there: [{"strand_ids": [9, 10], "points": [[x_in, y_in], ...]}]
            foreach (var dro in Lst(s, "draping"))
            {
                var dr = AsDict(dro);
                var pts = SortedTups(Lst(dr, "points").Select(Tup));
                foreach (var sido in Lst(dr, "strand_ids"))
                {
                    double sid = Py.ToDouble(sido);
                    if (!(1 <= sid && sid <= strands.Count))
                        throw new PyValueError($"draping: strand {Py.Str(sido)} does not exist (1..{strands.Count})");
                    var q = strands[IntArg(sido) - 1];
                    var prof = new List<(double, double)> { (0.0, q.Y) };
                    prof.AddRange(pts);
                    prof.Add((Py.ToDouble(d["length_ft"]) * 12.0, q.Y));
                    q.Profile = prof;
                }
            }
            var steel = new StrandSteel(fpu: Dg(s, "fpu_psi", 270000.0), Eps: Dg(s, "Eps_psi", Py.Truthy(s.Get("pci_modulus")) ? 28.5e6 : 29.0e6),
                                        pull: Dg(s, "pull", 0.70), lowRelaxation: Bg(s, "low_relaxation", true));

            double L = Py.ToDouble(d["length_ft"]) * 12.0;
            var geo = shape.Geometry();
            double widthFt = (topping.Present ? topping.Width : geo.Xmax - geo.Xmin) / 12.0;
            var loads = Sub(d, "loads");
            var w = new PyDict();
            foreach (var kv in LoadKeys)
            {
                string k = kv.Key, case_ = (string)kv.Value!;
                double v = Dg(loads, k + "_plf", 0.0) + Dg(loads, k + "_psf", 0.0) * widthFt;
                if (v != 0) w[case_] = v / 12.0;
            }
            var lineLoads = w.Count > 0 ? new List<LineLoad> { new LineLoad(0.0, L, w) } : new List<LineLoad>();
            // general line loads: {"start_ft", "end_ft", "<case>_plf", "<case>_plf_end", "ecc_in"}; case = D Dnc L Lr S R W E
            foreach (var lno in Lst(loads, "lines"))
            {
                var ln = AsDict(lno);
                var w0 = new PyDict();
                foreach (var cs in Cases)
                    if (Py.Truthy(ln.Get(cs + "_plf"))) w0[cs] = Dg(ln, cs + "_plf", 0.0) / 12.0;
                var w1 = new PyDict();
                foreach (var cs in Cases)
                {
                    object? ve = ln.Has(cs + "_plf_end") ? ln[cs + "_plf_end"] : ln.Get(cs + "_plf");
                    if (Py.Truthy(ve))
                        w1[cs] = (ln.Has(cs + "_plf_end") ? Py.ToDouble(ln[cs + "_plf_end"]) : Dg(ln, cs + "_plf", 0.0)) / 12.0;
                }
                double x0 = Dg(ln, "start_ft", 0.0) * 12.0;
                double x1 = (ln.Has("end_ft") ? Py.ToDouble(ln["end_ft"]) : Py.ToDouble(d["length_ft"])) * 12.0;
                lineLoads.Add(new LineLoad(x0, x1, w0, w1, Dg(ln, "ecc_in", 0.0), DgN(ln, "ecc_end_in")));
            }
            var pointLoads = new List<PointLoad>();
            foreach (var po in Lst(loads, "points"))
            {
                var p = AsDict(po);
                var P = new PyDict();
                foreach (var kv in p)
                {
                    if (kv.Key.EndsWith("_k", StringComparison.Ordinal))
                    {
                        string stem = kv.Key.Substring(0, kv.Key.Length - 2);
                        string case_ = LoadKeys.Has(stem) ? (string)LoadKeys[stem]! : stem;
                        P[case_] = P.D(case_, 0.0) + Py.ToDouble(kv.Value) * 1000.0;
                    }
                }
                pointLoads.Add(new PointLoad(Req(p, "x_ft") * 12.0, P, Dg(p, "ecc_in", 0.0)));
            }
            // applied moments: {"x_ft", "<case>_kft"}; positive drops the sagging moment across x (as Eriksson)
            var pointMoments = new List<PointMoment>();
            foreach (var po in Lst(loads, "moments"))
            {
                var p = AsDict(po);
                var M = new PyDict();
                foreach (var kv in p)
                {
                    if (kv.Key.EndsWith("_kft", StringComparison.Ordinal))
                    {
                        string stem = kv.Key.Substring(0, kv.Key.Length - 4);
                        string case_ = LoadKeys.Has(stem) ? (string)LoadKeys[stem]! : stem;
                        M[case_] = M.D(case_, 0.0) + Py.ToDouble(kv.Value) * 12000.0;
                    }
                }
                pointMoments.Add(new PointMoment(Req(p, "x_ft") * 12.0, M));
            }

            var bd = Sub(d, "bearing");
            var cr = Sub(d, "criteria");
            var lo = Sub(cr, "losses");
            var losses = new LossOptions
            {
                Method = Sg(lo, "method", "PCI"),
                Humidity = lo.Has("humidity") ? Py.ToDouble(lo["humidity"]) : Dg(cr, "humidity", 70.0),
                TimeReleaseHr = Dg(lo, "time_release_hr", 8.0), TimeErectionHr = Dg(lo, "time_erection_hr", 720.0),
                ManualInitial = Dg(lo, "manual_initial", 0.15), ManualFinal = Dg(lo, "manual_final", 0.20),
                RelaxationPull = Sg(lo, "relaxation_pull", "strand"),
                LiveRegain = Bg(lo, "live_regain", false),
                EarlyRelaxation = Sg(lo, "early_relaxation", "magura"),
                RelaxationConstants = Sg(lo, "relaxation_constants", "pci"),
                HandlingLosses = Sg(lo, "handling_losses", "construction"),
            };
            foreach (var k in new[] { "Kes", "Kcir", "Kcr", "Ksh", "Kcr_initial" })   // PCI (Zia et al.) coefficients (Kcr 1.6 sand-lightweight)
            {
                if (lo.Get(k) != null)
                {
                    double v = Py.ToDouble(lo[k]);
                    switch (k)
                    {
                        case "Kes": losses.Kes = v; break;
                        case "Kcir": losses.Kcir = v; break;
                        case "Kcr": losses.Kcr = v; break;
                        case "Ksh": losses.Ksh = v; break;
                        case "Kcr_initial": losses.KcrInitial = v; break;
                    }
                }
            }
            List<LoadCombination> Combos(string key, List<LoadCombination> dflt)
            {
                if (cr.Has(key))
                    return Lst(cr, key).Select(co =>
                    {
                        var cd = AsDict(co);
                        return new LoadCombination(cd["label"] as string ?? Py.Str(cd["label"]), FloatDict(AsDict(cd["factors"])), Bg(cd, "include", true));
                    }).ToList();
                return dflt.Select(cb => new LoadCombination(cb.Label, cb.Factors.Copy(), cb.Include)).ToList();
            }
            var crit = new Criteria
            {
                ServiceCombos = Combos("service_combos", Model.DefaultService),
                StrengthCombos = Combos("strength_combos", Model.DefaultStrength),
                Losses = losses,
            };
            if (cr.Has("deflection"))
                crit.Deflection = DeflectionMultipliers.FromKwargs(AsDict(cr["deflection"]));
            foreach (var kv in cr)
            {
                if (Criteria.HasField(kv.Key) && kv.Key != "losses" && kv.Key != "service_combos" && kv.Key != "strength_combos" && kv.Key != "deflection")
                    crit.SetField(kv.Key, kv.Value);
            }
            CheckCriteriaEnums(crit);

            HandlingStage Handling(string key, bool dInclude, double dLift, double dMult)
            {
                var h = Sub(d, key);
                double lift = Dg(h, "lift_in", dLift);
                return new HandlingStage(Bg(h, "include", dInclude), Dg(h, "left_in", lift), Dg(h, "right_in", lift), Dg(h, "multiplier", dMult));
            }

            var mild = Sub(d, "mild");
            var member = new DoubleTee(d.Has("name") ? (d["name"] as string ?? Py.Str(d["name"])) : "double tee", L, shape, concrete, strands)
            {
                StrandSteel = steel, Topping = topping,
                BearingStart = Dg(bd, "start_in", 0.0), BearingEnd = Dg(bd, "end_in", 0.0), BearingLength = Dg(bd, "length_in", 6.0),
                BearingLengthEnd = DgN(bd, "length_end_in"),
                LineLoads = lineLoads, PointLoads = pointLoads, PointMoments = pointMoments,
                PatternLive = Bg(d, "pattern_live", false), Source = Sg(d, "source", "json"),
            };
            member.Stripping = Handling("stripping", true, 24.0, 1.4);
            member.Transportation = Handling("transportation", false, 24.0, 1.5);
            member.Erection = Handling("erection", false, 24.0, 1.2);
            member.Criteria = crit;
            member.RoofAsLive = Bg(d, "roof_as_live", true);
            member.UnsymmetricBending = Bg(d, "unsymmetric_bending", shape.Kind == "stadium riser");
            var stir = Sub(d, "stirrups");
            member.StirrupAvPerIn = Dg(stir, "av_in2_per_ft", 0.0) / 12.0;
            // "stirrups": {"fy_psi" (the transverse steel: stirrups, torsion ties, horizontal-shear ties; default
            // 60000), "zones": [{"start_in", "length_in", "spacing_in", "av_in2" (all legs of one set), "symmetric"}]}
            member.Mild = new MildSteel(fy: Dg(stir, "fy_psi", 60000.0), Es: Dg(mild, "Es_psi", 29.0e6));
            member.StirrupZones = Lst(stir, "zones").Select(zo =>
            {
                var z = AsDict(zo);
                return new StirrupZone(Dg(z, "start_in", 0.0), Req(z, "length_in"), Req(z, "spacing_in"), Req(z, "av_in2"), Bg(z, "symmetric", false));
            }).ToList();
            member.Bars = MildFromDict(mild, L, shape);
            member.RebarSteel = new MildSteel(fy: Dg(mild, "fy_psi", 60000.0), Es: Dg(mild, "Es_psi", 29.0e6));
            member.MeshSteel = new MildSteel(fy: mild.Has("mesh_fy_psi") ? Py.ToDouble(mild["mesh_fy_psi"]) : Dg(mild, "fy_psi", 60000.0),
                                             Es: Dg(mild, "Es_psi", 29.0e6));
            // "extras": {"dap": {...}, "bearing": {...}} -- options of dt_solver.checks modules; a check with
            // "enabled": false keeps its inputs but is not run (the GUI's check switch)
            // user analysis locations (Eriksson's user points): "analysis_points": [{"x_ft", "label"}], or the
            // bare "extra_points_in": [x, ...] (inches from the member start)
            var pts2 = new List<(double, string)>();
            foreach (var po in Lst(d, "analysis_points"))
            {
                var p = AsDict(po);
                if (p.Get("x_ft") != null)
                {
                    var lab = p.Get("label");
                    pts2.Add((Py.ToDouble(p["x_ft"]) * 12.0, Py.Truthy(lab) ? (lab as string ?? Py.Str(lab)) : ""));
                }
            }
            foreach (var x in Lst(d, "extra_points_in")) pts2.Add((Py.ToDouble(x), ""));
            member.ExtraPointsIn = pts2.Select(p => p.Item1).ToList();
            member.ExtraPointLabels = pts2.Select(p => p.Item2).ToList();
            CheckModules.FromDict(ActiveExtras(d.Get("extras")), member);
            return member;
        }

        /// <summary>extras without the checks switched off ("enabled": false); the "enabled" key removed.</summary>
        public static PyDict ActiveExtras(object? ex)
        {
            var out_ = new PyDict();
            if (!Py.Truthy(ex)) return out_;
            foreach (var kv in AsDict(ex))
            {
                object? v = kv.Value;
                if (v is PyDict vd)
                {
                    if (vd.Has("enabled") && vd["enabled"] is bool eb && eb == false) continue;
                    v = new PyDict(vd.Where(x => x.Key != "enabled"));
                }
                out_[kv.Key] = v;
            }
            return out_;
        }

        // ------------------------------------------------------------------ to_dict

        static List<object?> PtList((double, double) p) => new List<object?> { p.Item1, p.Item2 };

        /// <summary>DoubleTee model -> the JSON format read by from_dict (strands as an explicit list).</summary>
        public static PyDict ToDict(DoubleTee dt)
        {
            var sh = dt.Shape;
            PyDict sec;
            if (sh.Kind == "double tee" || sh.Kind == "single tee" || sh.Kind == "multi-stem tee")
            {
                var ds = (DoubleTeeShape)sh;
                sec = PyDict.Of("type", "double tee", "flange_width_in", ds.FlangeWidth, "flange_thickness_in", ds.FlangeThickness,
                                "stem_height_in", ds.StemHeight, "stem_top_width_in", ds.StemTopWidth,
                                "stem_bottom_width_in", ds.StemBottomWidth, "stem_spacing_in", ds.StemSpacing,
                                "stems", (long)ds.StemCount, "first_stem_in", ds.FirstStem);
            }
            else
            {
                sec = sh.Fields();
                sec["type"] = sh.Kind == "L beam" ? "l beam" : sh.Kind;
                if ((string)sec["type"]! == "l beam") sec.Pop("kind", null);
                else if (sec.Has("kind")) sec.Pop("kind");
                if ((string)sec["type"]! == "polygon")
                {
                    var ps = (PolygonShape)sh;
                    sec = PyDict.Of("type", "polygon", "outline", ps.Outline.Select(p => (object?)PtList(p)).ToList(),
                                    "voids", ps.Voids.Select(v => (object?)v.Select(p => (object?)PtList(p)).ToList()).ToList(),
                                    "shear", ps.Shear.Select(v => (object?)v.Select(p => (object?)PtList(p)).ToList()).ToList());
                }
            }
            var c = dt.Concrete;
            var strandList = new List<object?>();
            foreach (var s in dt.Strands)
            {
                var row = PyDict.Of("x_in", s.X, "y_in", s.Y, "area_in2", s.Area, "diameter_in", s.Diameter,
                                    "pull", s.Pull ?? dt.StrandSteel.Pull,
                                    "debond_start_in", s.DebondStart, "debond_end_in", s.DebondEnd);
                row.Update(DrapeFields(s, dt.Length));
                strandList.Add(row);
            }
            var concD = PyDict.Of("fc_psi", c.Fc, "fci_psi", c.Fci, "unit_weight_pcf", c.UnitWeight, "Ec_psi", c.Ec, "Eci_psi", c.Eci,
                                  "lambda", c.LightweightLambda);
            if (c.LambdaInitial != null) concD["lambda_initial"] = c.LambdaInitial.Value;
            var bearD = PyDict.Of("start_in", dt.BearingStart, "end_in", dt.BearingEnd, "length_in", dt.BearingLength);
            if (dt.BearingLengthEnd != null) bearD["length_end_in"] = dt.BearingLengthEnd.Value;
            var out_ = PyDict.Of(
                "name", dt.Name, "length_ft", dt.Length / 12.0, "section", sec,
                "concrete", concD,
                "strands", PyDict.Of("fpu_psi", dt.StrandSteel.Fpu, "Eps_psi", dt.StrandSteel.Eps, "pull", dt.StrandSteel.Pull,
                                     "low_relaxation", dt.StrandSteel.LowRelaxation, "list", strandList),
                "bearing", bearD,
                "roof_as_live", dt.RoofAsLive, "unsymmetric_bending", dt.UnsymmetricBending,
                "stirrups", PyDict.Of("fy_psi", dt.Mild.Fy, "av_in2_per_ft", dt.StirrupAvPerIn * 12.0,
                                      "zones", dt.StirrupZones.Select(z => (object?)PyDict.Of("start_in", z.Start, "length_in", z.Length,
                                          "spacing_in", z.Spacing, "av_in2", z.Av, "symmetric", z.Symmetric)).ToList()),
                "mild", PyDict.Of("fy_psi", dt.RebarSteel.Fy, "Es_psi", dt.RebarSteel.Es, "mesh_fy_psi", dt.MeshSteel.Fy,
                                  "bars", dt.Bars.Where(b => b.Kind == "rebar").Select(b => (object?)PyDict.Of(
                                      "x_in", b.X, "y_in", b.Y, "area_in2", b.Area, "diameter_in", b.Diameter,
                                      "start_ft", b.Start / 12.0, "end_ft", b.End / 12.0, "start_anchor", b.StartAnchor,
                                      "end_anchor", b.EndAnchor)).ToList(),
                                  // groups and mesh sheets are written out as bars and wires
                                  "groups", new List<object?>(), "mesh", new List<object?>(),
                                  "wires", dt.Bars.Where(b => b.Kind == "mesh").Select(b =>
                                  {
                                      var r = PyDict.Of("x_in", b.X, "y_in", b.Y, "area_in2", b.Area, "start_ft", b.Start / 12.0,
                                                        "end_ft", b.End / 12.0, "use_for_flexure", b.UseForFlexure);
                                      if (b.CrossSpacing != 0) r["cross_spacing_in"] = b.CrossSpacing;
                                      return (object?)r;
                                  }).ToList()));
            var t = dt.Topping;
            if (t.Present)
            {
                out_["topping"] = PyDict.Of("thickness_in", t.Thickness, "width_in", t.Width, "fc_psi", t.Concrete.Fc,
                                            "unit_weight_pcf", t.Concrete.UnitWeight, "Ec_psi", t.Concrete.Ec, "composite", t.Composite,
                                            "add_weight", t.AddWeight, "haunch_in", t.HaunchThickness,
                                            "haunch_width_in", t.HaunchWidth, "alignment", t.Alignment);
                if (t.Offset != 0)
                    ((PyDict)out_["topping"]!)["offset_in"] = t.Offset;
            }
            var lines = new List<object?>();
            foreach (var ll in dt.LineLoads)
            {
                var row = PyDict.Of("start_ft", ll.Start / 12.0, "end_ft", ll.End / 12.0, "ecc_in", ll.EccStart);
                if (ll.EccEnd != null && ll.EccEnd.Value != ll.EccStart)
                    row["ecc_end_in"] = ll.EccEnd.Value;
                foreach (var kv in ll.WStart)
                    if (Py.Truthy(kv.Value)) row[kv.Key + "_plf"] = Py.ToDouble(kv.Value) * 12.0;
                foreach (var kv in ll.WEnd ?? new PyDict())
                {
                    if (Py.Truthy(kv.Value) && Math.Abs(Py.ToDouble(kv.Value) - ll.WStart.D(kv.Key, 0.0)) > 1e-9)
                        row[kv.Key + "_plf_end"] = Py.ToDouble(kv.Value) * 12.0;
                }
                lines.Add(row);
            }
            var points = new List<object?>();
            foreach (var pl in dt.PointLoads)
            {
                var row = PyDict.Of("x_ft", pl.X / 12.0, "ecc_in", pl.Ecc);
                foreach (var kv in pl.P)
                    if (Py.Truthy(kv.Value)) row[kv.Key + "_k"] = Py.ToDouble(kv.Value) / 1000.0;
                points.Add(row);
            }
            var moments = new List<object?>();
            foreach (var pm in dt.PointMoments)
            {
                var row = PyDict.Of("x_ft", pm.X / 12.0);
                foreach (var kv in pm.M)
                    if (Py.Truthy(kv.Value)) row[kv.Key + "_kft"] = Py.ToDouble(kv.Value) / 12000.0;
                moments.Add(row);
            }
            out_["loads"] = PyDict.Of("lines", lines, "points", points, "moments", moments);
            out_["pattern_live"] = dt.PatternLive;
            out_["source"] = dt.Source;
            foreach (var key in new[] { "stripping", "transportation", "erection" })
            {
                var h = dt.Handling(key);
                out_[key] = PyDict.Of("include", h.Include, "left_in", h.LeftLift, "right_in", h.RightLift, "multiplier", h.Multiplier);
            }
            var cr = dt.Criteria;
            var crit = new PyDict();
            foreach (var name in Criteria.ScalarFieldNames) crit[name] = cr.GetField(name);
            crit["losses"] = cr.Losses.Fields();
            crit["deflection"] = cr.Deflection.Fields();
            crit["service_combos"] = cr.ServiceCombos.Select(cb => (object?)PyDict.Of("label", cb.Label, "factors", cb.Factors.Copy(), "include", cb.Include)).ToList();
            crit["strength_combos"] = cr.StrengthCombos.Select(cb => (object?)PyDict.Of("label", cb.Label, "factors", cb.Factors.Copy(), "include", cb.Include)).ToList();
            out_["criteria"] = crit;
            var xs = new List<double>(dt.ExtraPointsIn ?? new List<double>());
            if (xs.Count > 0)
            {
                var labels = new List<string>(dt.ExtraPointLabels ?? new List<string>());
                while (labels.Count < xs.Count) labels.Add("");
                var aps = new List<object?>();
                for (int i = 0; i < xs.Count; i++)
                {
                    var r = PyDict.Of("x_ft", Py.Round(xs[i] / 12.0, 6));
                    if (!string.IsNullOrEmpty(labels[i])) r["label"] = labels[i];
                    aps.Add(r);
                }
                out_["analysis_points"] = aps;
            }
            var extras = CheckModules.ToDict(dt);
            if (extras.Count > 0) out_["extras"] = extras;
            return out_;
        }

        public static DoubleTee LoadJson(string path)
        {
            var text = EbfCodec.DecodeUtf8SurrogatePass(File.ReadAllBytes(path));
            return FromDict(AsDict(PyJson.Loads(text)));
        }

        public static DoubleTee LoadAny(string path)
        {
            if (path.ToLowerInvariant().EndsWith(".ebf", StringComparison.Ordinal))
                return EbfImport.LoadEbf(path);
            return LoadJson(path);
        }
    }
}
