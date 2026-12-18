// Port of dt_solver/products/base.py (module-level part): form-schema helpers, the shared form sections,
// check modules as form sections, error message -> model path, and the strand helpers.
// The Product class itself is in Product.cs.
//
// Form schema (served to the GUI at /api/product/<key>, also usable by scripts):
//
//     [{"id": "section", "title": "Cross-section", "intro": "...", "fields": [field, ...]}, ...]
//
//     field = {"path": "section.flange_width_in"  (dotted path into the JSON model),
//              "label", "unit", "type": number | int | text | bool | choice | table | widget | note,
//              "choices", "default", "help", "min", "max", "nullable" (blank allowed: means `blank`),
//              "blank" (what blank means), "advanced" (collapsed under "More options"),
//              "show_if": {"path", "eq" | "ne" | "in" | "truthy" | "gt"}}
//     table  = field + {"columns": [{"key", "label", "unit", "type", "choices", "group", "help"}],
//                       "blank": {new row}, "row_label", "groups": [{"id", "label"}] (optional column sets)}
//     widget = field + {"widget": stem_rows | strand_pattern | bar_row | ledge_load | point_series | polygon,
//                       "options": {...}}
//
// Python keyword arguments (**kw) are passed as alternating key / value pairs: Num("x", "X", "in", "", "min", 1L).
// As in Python, kw entries whose value is null (None) are dropped by the field helpers. Python ints are kept as
// long and floats as double, so the JSON comes out as the Python's.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace PrecastSolver.Products
{
    public static class ProductBase
    {
        public static readonly string[] Cases = { "D", "Dnc", "L", "Lr", "S", "R", "W", "E" };
        public static readonly PyDict CaseNames = PyDict.Of(
            "D", "Superimposed dead (composite)", "Dnc", "Dead, non-composite", "L", "Live", "Lr", "Roof live",
            "S", "Snow", "R", "Roof / rain", "W", "Wind", "E", "Seismic");
        // uniform-load keys of the JSON format (json_input.LOAD_KEYS) -> case
        public static readonly PyDict UniformKeys = PyDict.Of(
            "sdl", "D", "dnc", "Dnc", "live", "L", "roof_live", "Lr", "snow", "S", "roof", "R");
        public static readonly (double Dia, double Area)[] StrandSizes =
        {
            (0.375, 0.085), (0.4375, 0.115), (0.5, 0.153), (0.52, 0.167), (0.6, 0.217), (0.7, 0.294)
        };
        public static readonly Dictionary<int, (double Area, double Diameter)> BarSizes = new Dictionary<int, (double, double)>
        {
            [3] = (0.11, 0.375), [4] = (0.20, 0.5), [5] = (0.31, 0.625), [6] = (0.44, 0.75), [7] = (0.60, 0.875),
            [8] = (0.79, 1.0), [9] = (1.00, 1.128), [10] = (1.27, 1.27), [11] = (1.56, 1.41)
        };

        // ---------------------------------------------------------------- small value helpers

        /// <summary>Python repr() of a str: single quotes, or double quotes when the text has a ' and no ".</summary>
        public static string ReprStr(string s)
        {
            char q = s.IndexOf('\'') >= 0 && s.IndexOf('"') < 0 ? '"' : '\'';
            var sb = new System.Text.StringBuilder().Append(q);
            foreach (var c in s)
            {
                if (c == '\\') sb.Append("\\\\");
                else if (c == q) sb.Append('\\').Append(c);
                else if (c == '\n') sb.Append("\\n");
                else if (c == '\r') sb.Append("\\r");
                else if (c == '\t') sb.Append("\\t");
                else sb.Append(c);
            }
            return sb.Append(q).ToString();
        }

        /// <summary>Python repr() of a value (strings by ReprStr).</summary>
        public static string ReprObj(object? o) => o is string s ? ReprStr(s) : Py.Repr(o);

        /// <summary>Python list literal [a, b, ...] as a JSON-like list.</summary>
        public static List<object?> L(params object?[] xs) => new List<object?>(xs);

        // ---------------------------------------------------------------- model paths

        public static object? GetPath(object? o, string path, object? fallback = null)
        {
            foreach (var k in path.Split('.'))
            {
                if (!(o is PyDict d) || !d.Has(k)) return fallback;
                o = d[k];
            }
            return o;
        }

        public static void SetPath(PyDict o, string path, object? value)
        {
            var ks = path.Split('.');
            for (int i = 0; i < ks.Length - 1; i++)
            {
                var k = ks[i];
                if (!(o.Get(k) is PyDict)) o[k] = new PyDict();
                o = (PyDict)o[k]!;
            }
            o[ks[ks.Length - 1]] = value;
        }

        // ---------------------------------------------------------------- field helpers

        static void AddKw(PyDict d, object?[] kw, bool dropNone)
        {
            if (kw.Length % 2 != 0) throw new ArgumentException("keyword arguments need key, value pairs");
            for (int i = 0; i < kw.Length; i += 2)
            {
                if (dropNone && kw[i + 1] == null) continue;
                d[(string)kw[i]!] = kw[i + 1];
            }
        }

        static object?[] Cat(object?[] a, object?[] b)
        {
            var r = new object?[a.Length + b.Length];
            a.CopyTo(r, 0); b.CopyTo(r, a.Length);
            return r;
        }

        static PyDict FieldOf(string path, string label, string type, string unit, string help, object?[] kw)
        {
            var f = PyDict.Of("path", path, "label", label, "type", type, "unit", unit, "help", help);
            AddKw(f, kw, dropNone: true);
            return f;
        }

        public static PyDict Num(string path, string label, string unit = "", string help = "", params object?[] kw) =>
            FieldOf(path, label, "number", unit, help, kw);

        public static PyDict Integer(string path, string label, string unit = "", string help = "", params object?[] kw) =>
            FieldOf(path, label, "int", unit, help, kw);

        public static PyDict Text(string path, string label, string help = "", params object?[] kw) =>
            FieldOf(path, label, "text", "", help, kw);

        public static PyDict Boolean(string path, string label, string help = "", params object?[] kw) =>
            FieldOf(path, label, "bool", "", help, kw);

        /// <summary>choices: values, or (value, label) pairs given as object[] / string[] / lists.</summary>
        public static PyDict Choice(string path, string label, IEnumerable<object?> choices, string help = "", params object?[] kw) =>
            FieldOf(path, label, "choice", "", help, Cat(new object?[] { "choices", ChoicePairs(choices) }, kw));

        /// <summary>[list(c) if isinstance(c, (tuple, list)) else [c, str(c)] for c in choices]</summary>
        public static List<object?> ChoicePairs(IEnumerable<object?> choices)
        {
            var ch = new List<object?>();
            foreach (var c in choices)
            {
                if (c is IEnumerable e && !(c is string) && !(c is PyDict))
                {
                    var l = new List<object?>(); foreach (var x in e) l.Add(x); ch.Add(l);
                }
                else ch.Add(L(c, Py.Str(c)));
            }
            return ch;
        }

        /// <summary>(value, label) pair for Choice: P("center", "Centred").</summary>
        public static object?[] P(object? value, string label) => new object?[] { value, label };

        public static PyDict Note(string text, params object?[] kw)
        {
            var d = PyDict.Of("type", "note", "text", text);
            AddKw(d, kw, dropNone: false);
            return d;
        }

        public static PyDict Col(string key, string label, string unit = "", string type = "number", params object?[] kw)
        {
            var c = PyDict.Of("key", key, "label", label, "unit", unit, "type", type);
            AddKw(c, kw, dropNone: true);
            return c;
        }

        public static PyDict Table(string path, string label, List<object?> columns, PyDict blank, string help = "",
                                   string rowLabel = "row", params object?[] kw) =>
            FieldOf(path, label, "table", "", help, Cat(new object?[] { "columns", columns, "blank", blank, "row_label", rowLabel }, kw));

        public static PyDict Widget(string name, string label, string help = "", PyDict? options = null, params object?[] kw)
        {
            // kw.pop("path", "")
            string path = "";
            var rest = new List<object?>();
            for (int i = 0; i < kw.Length; i += 2)
            {
                if ((string)kw[i]! == "path") { path = (string)kw[i + 1]!; continue; }
                rest.Add(kw[i]); rest.Add(kw[i + 1]);
            }
            return FieldOf(path, label, "widget", "", help,
                           Cat(new object?[] { "widget", name, "options", options ?? new PyDict() }, rest.ToArray()));
        }

        public static PyDict Section(string id, string title, string intro = "", IEnumerable<object?>? fields = null, params object?[] kw)
        {
            var s = PyDict.Of("id", id, "title", title, "intro", intro, "fields", fields == null ? new List<object?>() : new List<object?>(fields));
            AddKw(s, kw, dropNone: false);
            return s;
        }

        static PyDict Subhead(string text, params object?[] kw)
        {
            var d = PyDict.Of("type", "subhead", "text", text);
            AddKw(d, kw, dropNone: false);
            return d;
        }

        static PyDict ShowIf(string path, string op, object? value) => PyDict.Of("path", path, op, value);

        // ---------------------------------------------------------------- shared sections

        public static PyDict MemberSection(string lengthHelp = "Overall length of the precast piece, end to end.",
                                           IEnumerable<object?>? extra = null)
        {
            var fields = L(
                Text("name", "Design name", "Shown on the report and used as the file name."),
                Num("length_ft", "Overall length", "ft", lengthHelp, "min", 1L),
                Num("bearing.start_in", "Left support from left end", "in",
                    "0 = bears at the end. A larger value makes the end a cantilever.", "min", 0L, "default", 0L),
                Num("bearing.end_in", "Right support from right end", "in", "0 = bears at the end.", "min", 0L, "default", 0L),
                Num("bearing.length_in", "Bearing length", "in", "Used for the shear critical section and the bearing check.",
                    "min", 0L, "default", 6L),
                Num("bearing.length_end_in", "Right bearing length", "in",
                    "Blank = the same as the left. Each support's own pad sets its h/2 critical section and the " +
                    "slender-spandrel end region.", "min", 0L, "nullable", true, "blank", "same as left", "advanced", true));
            if (extra != null) fields.AddRange(extra);
            return Section("member", "Member and supports",
                           "Name the design and place the supports. Distances are measured from each end of the piece.", fields,
                           "keywords", L("length", "bearing"));
        }

        public static PyDict RoofAsLive() => Boolean("roof_as_live", "Treat roof loads (R) as live load",
            "Off: case R is a sustained superimposed load (as Eriksson's option).", "advanced", true, "default", true);

        public static PyDict Unsymmetric() => Boolean("unsymmetric_bending", "Unsymmetric bending (laterally unrestrained)",
            "Biaxial bending with an inclined neutral axis; on for stadium risers.", "advanced", true, "default", false);

        public static PyDict ToppingSection(bool haunch = false, string? intro = null, bool alignment = true)
        {
            PyDict On() => ShowIf("topping.thickness_in", "gt", 0L);
            var fields = L(
                Num("topping.thickness_in", "Topping thickness", "in", "Cast-in-place slab on top. 0 = untopped.", "min", 0L,
                    "default", 0L),
                Num("topping.width_in", "Topping width", "in", "Effective width of the composite slab.", "min", 0L,
                    "show_if", On()),
                Num("topping.fc_psi", "Topping f'c", "psi", "", "min", 1000L, "default", 4000L, "show_if", On()));
            // girders: in the main form; other products: under "More options"
            fields.Add(Num("topping.haunch_in", "Haunch (build-up) thickness", "in",
                "Concrete between the top of the precast and the underside of the slab.", "min", 0L, "default", 0L,
                "advanced", !haunch, "show_if", On()));
            fields.Add(Num("topping.haunch_width_in", "Haunch width", "in", "Blank or 0 = the stem width.", "min", 0L, "nullable", true,
                "blank", "stem width", "advanced", !haunch, "show_if", On()));
            if (alignment)
                fields.Add(Choice("topping.alignment", "Topping alignment",
                    L(P("center", "Centred"), P("left", "Left edge"), P("right", "Right edge")),
                    "Where the slab sits on the section.", "default", "center", "advanced", !haunch,
                    "show_if", On()));
            fields.Add(Num("topping.unit_weight_pcf", "Topping unit weight", "pcf", "", "min", 50L, "max", 200L, "default", 150L,
                "advanced", true, "show_if", On()));
            fields.Add(Num("topping.Ec_psi", "Topping Ec", "ksi", "Blank = 33 w^1.5 sqrt(f'c).", "scale", 0.001, "nullable", true,
                "blank", "computed", "advanced", true, "show_if", On()));
            fields.Add(Boolean("topping.composite", "Composite with the precast", "", "default", true, "advanced", true,
                "show_if", On()));
            fields.Add(Boolean("topping.add_weight", "Add the topping weight as non-composite dead load", "", "default", true,
                "advanced", true, "show_if", On()));
            return Section("topping", "Composite topping",
                           string.IsNullOrEmpty(intro) ? "A cast-in-place slab acting compositely with the precast for superimposed loads." : intro!,
                           fields, "keywords", L("topping"));
        }

        public static PyDict MaterialsSection() =>
            Section("materials", "Materials", "Concrete and prestressing steel.", L(
                Num("concrete.fc_psi", "Concrete f'c (28 day)", "psi", "", "min", 1000L, "max", 30000L, "default", 5000L),
                Num("concrete.fci_psi", "Concrete f'ci at release", "psi", "Strength when the strands are cut.", "min", 1L,
                    "default", 3500L),
                Num("concrete.unit_weight_pcf", "Unit weight", "pcf", "150 normal weight, about 115-120 lightweight.",
                    "min", 50L, "max", 200L, "default", 150L),
                Num("concrete.lambda", "Lightweight factor λ", "", "1.0 normal weight, 0.85 sand-lightweight, 0.75 all-lightweight.",
                    "min", 0.5, "max", 1.0, "default", 1.0, "advanced", true),
                Num("concrete.Ec_psi", "Ec", "ksi", "Blank = 33 w^1.5 sqrt(f'c).", "scale", 0.001, "nullable", true, "blank", "computed", "advanced", true),
                Num("concrete.Eci_psi", "Eci", "ksi", "Blank = 33 w^1.5 sqrt(f'ci).", "scale", 0.001, "nullable", true, "blank", "computed",
                    "advanced", true),
                Num("strands.fpu_psi", "Strand fpu", "ksi", "Grade 270 = 270 ksi.", "scale", 0.001, "min", 150000L, "max", 300000L, "default", 270000L),
                Num("strands.pull", "Jacking pull (fpj / fpu)", "", "Default pull for every strand; a strand row can override it.",
                    "min", 0L, "max", 0.85, "default", 0.70),
                Boolean("strands.low_relaxation", "Low-relaxation strand", "", "default", true),
                Num("strands.Eps_psi", "Strand Eps", "ksi", "", "scale", 0.001, "min", 1e6, "default", 29e6, "advanced", true),
                Num("mild.fy_psi", "Rebar fy", "ksi", "", "scale", 0.001, "min", 1L, "default", 60000L, "advanced", true),
                Num("mild.mesh_fy_psi", "Mesh (WWR) fy", "ksi", "", "scale", 0.001, "min", 1L, "default", 60000L, "advanced", true),
                Num("stirrups.fy_psi", "Stirrup fy", "ksi", "Transverse steel: stirrups, closed torsion ties and horizontal-shear ties. Rebar fy is the torsion longitudinal steel's.",
                    "scale", 0.001, "min", 1L, "default", 60000L, "advanced", true),
                Num("mild.Es_psi", "Mild steel Es", "ksi", "", "scale", 0.001, "min", 1e6, "default", 29e6, "advanced", true)),
                "keywords", L("concrete", "f'c", "f'ci", "unit weight", "Ec", "Eci", "lightweight", "fpu", "Eps"));

        public static List<object?> StrandColumns() => L(
            Col("x_in", "x", "in", "number", "help", "From the left edge of the section"),
            Col("y_in", "y", "in", "number", "help", "Height above the bottom of the precast (at the member ends if draped)"),
            Col("diameter_in", "Strand size", "in", "strand_size", "help", "Nominal diameter; sets the area"),
            Col("area_in2", "Area", "in²", "number", "help", "Set by the strand size; edit for a special strand"),
            Col("pull", "Pull", "× fpu", "number", "help", "Jacking stress / fpu"),
            Col("debond_start_in", "Debond left", "in", "number", "group", "debond", "help", "Debonded (sheathed) length from the left end"),
            Col("debond_end_in", "Debond right", "in", "number", "group", "debond", "help", "Debonded length from the right end"),
            Col("drape_x1_ft", "Drape 1 at", "ft", "number", "group", "drape", "help", "Harped strand: first hold-down point from the left end"),
            Col("drape_y1_in", "Drape 1 height", "in", "number", "group", "drape"),
            Col("drape_x2_ft", "Drape 2 at", "ft", "number", "group", "drape", "help", "Second hold-down point (blank = one-point drape)"),
            Col("drape_y2_in", "Drape 2 height", "in", "number", "group", "drape"),
            Col("profile", "Profile points (more than two drape points)", "x in, y in", "points", "group", "drape",
                "help", "x from the member start and height y, one point per line or separated by ';'. Replaces the drape " +
                        "columns; include the end points."));

        public static List<object?> StrandGroups() =>
            L(PyDict.Of("id", "debond", "label", "Debonding"), PyDict.Of("id", "drape", "label", "Draping (harped)"));

        public static PyDict StrandTable(bool advanced = false, string label = "Individual strands") =>
            Table("strands.list", label, StrandColumns(),
                  PyDict.Of("x_in", 0L, "y_in", 2L, "area_in2", 0.153, "diameter_in", 0.5, "pull", 0.7, "debond_start_in", 0L,
                            "debond_end_in", 0L),
                  "Every strand with its position, debonding and drape points. x from the left edge, y from the bottom.",
                  "strand", "groups", StrandGroups(), "advanced", advanced, "summary", "strands");

        public static PyDict StrandsSection(string intro, PyDict? primaryWidget = null, IEnumerable<string>? patternModes = null,
                                            bool tableAdvanced = false)
        {
            var modes = patternModes == null ? L("grid") : new List<object?>(patternModes);
            var fields = new List<object?>();
            if (primaryWidget != null && primaryWidget.Count > 0) fields.Add(primaryWidget);
            fields.Add(StrandTable(advanced: tableAdvanced));
            fields.Add(Table("strands.draping", "Draping by strand number", L(
                    Col("strand_ids", "Strand numbers", "", "intlist", "help", "Strands as numbered in the list, e.g. 9, 10"),
                    Col("points", "Drape points (x in, y in)", "", "points",
                        "help", "Hold-down points: x from the member start, height y; the strands keep their listed height at the ends")),
                PyDict.Of("strand_ids", L(), "points", L()),
                "Eriksson-style draping: hold-down points applied to several strands at once.", "drape group",
                "advanced", true));
            fields.Add(Widget("strand_pattern", "Add a strand pattern",
                              "Generate rows of strands and append them or replace the layout.",
                              PyDict.Of("modes", modes), "advanced", true));
            return Section("strands", "Prestressing strands", intro, fields, "keywords", L("strand", "drape", "debond"));
        }

        public static List<object?> BarSizeChoices() => L("#3", "#4", "#5", "#6", "#7", "#8", "#9", "#10", "#11");

        public static List<object?> BarColumns() => L(
            Col("x_in", "x", "in", "number", "help", "From the left edge of the section"),
            Col("y_in", "y", "in", "number", "help", "Height above the bottom of the precast"),
            Col("size", "Bar size", "", "bar_size", "help", "Sets the area and diameter"),
            Col("area_in2", "Area", "in²"), Col("diameter_in", "Diameter", "in"),
            Col("start_ft", "From", "ft"), Col("end_ft", "To", "ft"),
            Col("start_anchor", "Left end", "", "choice", "choices", L("straight", "hook", "headed", "mechanical"),
                "group", "anchor"),
            Col("end_anchor", "Right end", "", "choice", "choices", L("straight", "hook", "headed", "mechanical"),
                "group", "anchor"));

        public static List<object?> WireColumns() => L(
            Col("x_in", "x", "in"), Col("y_in", "y", "in"), Col("area_in2", "Area", "in²"),
            Col("start_ft", "From", "ft"), Col("end_ft", "To", "ft"),
            Col("use_for_flexure", "In φMn", "", "bool"));

        public static List<object?> GroupColumns() => L(
            Col("size", "Bar size", "", "choice", "choices", BarSizeChoices()),
            Col("rows", "Rows", "", "int"), Col("columns", "Bars per row", "", "int"),
            Col("bottom_in", "Bottom row height", "in"), Col("top_in", "Top row height", "in"),
            Col("x_left_in", "First bar x", "in"), Col("x_right_in", "Last bar x", "in"),
            Col("start_ft", "From", "ft"), Col("end_ft", "To", "ft"));

        public static List<object?> MeshColumns() => L(
            Col("orientation", "Wires", "", "choice", "choices", L("horizontal", "vertical"),
                "help", "horizontal: a layer of wires at one height; vertical: a column of wires at one x"),
            Col("at_in", "At (height, or x for vertical)", "in"), Col("from_in", "From", "in"),
            Col("to_in", "To", "in"), Col("spacing_in", "Wire spacing", "in"),
            Col("wire_area_in2", "Wire area", "in²"), Col("start_ft", "Along the member from", "ft"),
            Col("end_ft", "Along the member to", "ft"), Col("use_for_flexure", "Count in φMn", "", "bool"));

        public static List<object?> ZoneColumns() => L(
            Col("start_in", "Start", "in", "number", "help", "From the left end"), Col("length_in", "Zone length", "in"),
            Col("spacing_in", "Spacing", "in"),
            Col("av_in2", "Av per set", "in²", "number", "help", "All legs of one stirrup set, across all webs"),
            Col("symmetric", "Both ends", "", "bool", "help", "Mirror the zone about midspan"));

        public static PyDict ReinforcementSection(string? intro = null, string? stirrupHelp = null) =>
            Section("reinforcement", "Reinforcement",
                string.IsNullOrEmpty(intro) ? "Longitudinal bars and mesh (flexure, release tension, cracked section) and stirrups (shear)." : intro!, L(
                Table("mild.bars", "Longitudinal bars", BarColumns(),
                      PyDict.Of("x_in", 0L, "y_in", 2L, "area_in2", 0.31, "diameter_in", 0.625, "start_ft", 0L, "end_ft", null,
                                "start_anchor", "straight", "end_anchor", "straight"),
                      "Bars count in flexure (developed from each end, ACI 25.4.2.3), the transformed section and as bonded " +
                      "reinforcement for release tension. Blank 'To' = the full length.",
                      "bar", "groups", L(PyDict.Of("id", "anchor", "label", "End anchorage")), "summary", "bars"),
                Widget("bar_row", "Add a row of bars", "Place several bars of one size at one height.", null, "advanced", true),
                Table("mild.groups", "Bar groups (rows × columns)", GroupColumns(),
                      PyDict.Of("size", "#5", "rows", 1L, "columns", 2L, "bottom_in", 2L, "top_in", 2L, "x_left_in", null,
                                "x_right_in", null, "start_ft", 0L, "end_ft", null),
                      "Eriksson-style bar groups: rows between the bottom and top heights, bars spread between the first and " +
                      "last x. Added to the bars above.", "bar group", "advanced", true),
                Table("mild.mesh", "Mesh sheets (WWR)", MeshColumns(),
                      PyDict.Of("orientation", "horizontal", "at_in", 1L, "from_in", null, "to_in", null, "spacing_in", 6L,
                                "wire_area_in2", 0.04, "start_ft", 0L, "end_ft", null, "use_for_flexure", true),
                      "A sheet of wires at a spacing (e.g. flange mesh). Added to the wires below.", "mesh sheet",
                      "advanced", true),
                Table("mild.wires", "Mesh wires (WWR)", WireColumns(),
                      PyDict.Of("x_in", 0L, "y_in", 1L, "area_in2", 0.04, "start_ft", 0L, "end_ft", null, "use_for_flexure", true),
                      "Individual longitudinal wires of welded wire reinforcement.", "wire", "advanced", true),
                Num("stirrups.av_in2_per_ft", "Uniform stirrups Av over the whole member", "in²/ft",
                    "Added to the zones below. 0 = none.", "min", 0L, "default", 0L),
                Table("stirrups.zones", "Stirrup zones", ZoneColumns(),
                      PyDict.Of("start_in", 2L, "length_in", 72L, "spacing_in", 6L, "av_in2", 0.22, "symmetric", true),
                      string.IsNullOrEmpty(stirrupHelp) ? "Provided stirrups are credited from one spacing before the first to one past the last " +
                      "(as Eriksson). Leave empty to get Av required." : stirrupHelp!, "zone")),
                "keywords", L("bar", "mesh", "stirrup", "rebar"));

        public static PyDict LineLoadTable(string label = "Line loads", string? help = null, bool advanced = false,
                                           string eccHelp = "Horizontal eccentricity from the section centre line; produces torsion.")
        {
            var cols = L(Col("start_ft", "From", "ft"), Col("end_ft", "To", "ft"));
            foreach (var c in Cases) cols.Add(Col(c + "_plf", c, "plf", "number", "group", "case-" + c, "help", CaseNames[c]));
            foreach (var c in Cases)
                cols.Add(Col(c + "_plf_end", c + " at 'To'", "plf", "number", "group", "vary", "help", "Value at 'To' for a varying load (blank = uniform)"));
            cols.Add(Col("ecc_in", "Ecc.", "in", "number", "group", "ecc", "help", eccHelp));
            cols.Add(Col("ecc_end_in", "Ecc. at end", "in", "number", "group", "ecc", "help", "Blank = constant eccentricity"));
            var groups = CaseGroups();
            groups.Add(PyDict.Of("id", "ecc", "label", "Eccentricity"));
            groups.Add(PyDict.Of("id", "vary", "label", "Varying"));
            return Table("loads.lines", label, cols, PyDict.Of("start_ft", 0L, "end_ft", null, "D_plf", 0L, "L_plf", 0L, "ecc_in", 0L),
                         string.IsNullOrEmpty(help) ? "Line loads in plf over a range of the member. Self weight and topping are added automatically." : help!,
                         "load", "groups", groups, "advanced", advanced);
        }

        public static PyDict PointLoadTable(string label = "Point loads", string? help = null, bool advanced = false)
        {
            var cols = L(Col("x_ft", "At", "ft"));
            foreach (var c in Cases) cols.Add(Col(c + "_k", c, "kip", "number", "group", "case-" + c, "help", CaseNames[c]));
            cols.Add(Col("ecc_in", "Ecc.", "in", "number", "group", "ecc", "help", "Horizontal eccentricity (torsion)"));
            var groups = CaseGroups();
            groups.Add(PyDict.Of("id", "ecc", "label", "Eccentricity"));
            return Table("loads.points", label, cols, PyDict.Of("x_ft", null, "D_k", 0L, "L_k", 0L, "ecc_in", 0L),
                         string.IsNullOrEmpty(help) ? "Concentrated loads in kip." : help!, "load",
                         "groups", groups, "advanced", advanced);
        }

        public static PyDict MomentTable(bool advanced = true)
        {
            var cols = L(Col("x_ft", "At", "ft"));
            foreach (var c in Cases) cols.Add(Col(c + "_kft", c, "kip-ft", "number", "group", "case-" + c, "help", CaseNames[c]));
            return Table("loads.moments", "Applied moments", cols, PyDict.Of("x_ft", null, "D_kft", 0L, "L_kft", 0L),
                         "Positive drops the sagging moment across the point (Eriksson's sign).", "moment",
                         "groups", CaseGroups(), "advanced", advanced);
        }

        public static List<object?> CaseGroups() =>
            Cases.Select(c => (object?)PyDict.Of("id", "case-" + c, "label", c, "help", CaseNames[c], "case", true)).ToList();

        public static List<object?> UniformPsfFields(string widthNote)
        {
            var out_ = new List<object?>();
            foreach (var kv in UniformKeys)
            {
                string k = kv.Key, c = (string)kv.Value!;
                out_.Add(Num($"loads.{k}_psf", (string)CaseNames[c]!, "psf", k == "sdl" ? widthNote : "", "min", 0L, "nullable", true,
                             "blank", "none", "advanced", k == "roof" || k == "dnc"));
            }
            return out_;
        }

        public static PyDict HandlingSection(string? intro = null, string? castFlatNote = null)
        {
            var f = new List<object?>();
            foreach (var (key, title, mult, incHelp) in new[] {
                ("stripping", "Stripping (lifting from the form)", 1.4, "Release is checked on these lift points."),
                ("transportation", "Transportation", 1.5, "Supported at the dunnage points with an impact multiplier."),
                ("erection", "Erection", 1.2, "Lifted at the erection lift points.") })
            {
                PyDict Cond() => PyDict.Of("path", key + ".include", "truthy", true);
                f.Add(Subhead(title));
                f.Add(Boolean(key + ".include", "Check this stage", incHelp, "default", key == "stripping"));
                f.Add(Num(key + ".left_in", "Left lift / support from left end", "in", "", "min", 0L, "default", 24L, "show_if", Cond()));
                f.Add(Num(key + ".right_in", "Right lift / support from right end", "in", "", "min", 0L, "default", 24L, "show_if", Cond()));
                f.Add(Num(key + ".multiplier", "Self-weight multiplier", "", "Dynamic / form suction factor.", "min", 0L, "default", mult,
                          "show_if", Cond()));
            }
            if (!string.IsNullOrEmpty(castFlatNote)) f.Insert(0, Note(castFlatNote!));
            return Section("handling", "Handling stages",
                           string.IsNullOrEmpty(intro) ? "Stresses while the piece is stripped, shipped and erected (self weight × multiplier)." : intro!,
                           f, "keywords", L("stripping", "transportation", "erection", "lift"));
        }

        public static List<object?> ComboColumns()
        {
            var c = L(Col("label", "Label", "", "text"));
            foreach (var k in Cases) if (k != "Dnc") c.Add(Col("factors." + k, k, ""));
            c.Add(Col("include", "Use", "", "bool"));
            return c;
        }

        public static PyDict CriteriaSection()
        {
            const bool adv = true;
            var f = L(
                Subhead("Stress limits"),
                Choice("criteria.transfer_supports", "Supports at release", L(P("lifts", "On the stripping lift points"),
                                                                             P("ends", "At the member ends")), "", "default", "lifts"),
                Num("criteria.transfer_compression", "Release compression", "× f'ci", "ACI 318-14: 0.60.", "min", 0L, "default", 0.60),
                Num("criteria.transfer_compression_end", "Release compression at the ends", "× f'ci", "ACI 318-14: 0.70.",
                    "min", 0L, "default", 0.70, "advanced", adv),
                Num("criteria.transfer_tension", "Release tension", "× √f'ci", "ACI 318-14: 3.", "min", 0L, "default", 3.0),
                Num("criteria.transfer_tension_end", "Release tension at the ends", "× √f'ci", "ACI 318-14: 6.", "min", 0L,
                    "default", 6.0, "advanced", adv),
                Num("criteria.service_comp_total", "Service compression, total load", "× f'c", "", "min", 0L, "default", 0.60),
                Num("criteria.service_comp_sustained", "Service compression, sustained load", "× f'c", "", "min", 0L, "default", 0.45),
                Num("criteria.class_u", "Class U tension limit", "× √f'c", "", "min", 0L, "default", 7.5),
                Num("criteria.class_t", "Class T tension limit", "× √f'c", "", "min", 0L, "default", 12.0),
                Num("criteria.fr", "Modulus of rupture", "× √f'c", "", "min", 0L, "default", 7.5, "advanced", adv),
                Subhead("Deflection limits"),
                Num("criteria.defl_live_limit", "Live load deflection limit", "span /", "", "min", 0L, "default", 360L),
                Num("criteria.defl_total_limit", "Total deflection limit", "span /", "", "min", 0L, "default", 240L),
                Subhead("Strength"),
                Num("criteria.phi_flexure", "φ flexure (tension controlled)", "", "", "min", 0.5, "max", 1.0, "default", 0.90),
                Num("criteria.phi_shear", "φ shear and torsion", "", "", "min", 0.5, "max", 1.0, "default", 0.75),
                Num("criteria.phi_compression", "φ compression controlled", "", "", "min", 0.5, "max", 1.0, "default", 0.65, "advanced", adv),
                Num("criteria.ecu", "Concrete crushing strain εcu", "", "", "min", 0L, "default", 0.003, "advanced", adv),
                Choice("criteria.live_defl_cracked", "Cracked live-load deflection (Class T / C)",
                       L(P("pci", "PCI Handbook bilinear, one cracked I (conservative)"),
                         P("bilinear", "Bilinear, cracked I along the member (Eriksson)"),
                         P("fibre", "No-tension curvature integration")),
                       "ACI 318-14 24.2.3.9. Files opened from Eriksson use its method.", "default", "pci", "advanced", true),
                Choice("criteria.hogging_defl_icr", "Cracked deflection at hogging points (overhangs)",
                       L(P("uncracked", "Uncracked section there (a top crack is reported by a message)"),
                         P("eriksson", "Top-cracked section at the member's cracked fraction (Eriksson)")),
                       "With the bilinear Icr(x) and Eriksson's cracked analysis.", "default", "uncracked", "advanced", true),
                Choice("criteria.crack_control_bars", "Crack-control spacing factor with bars",
                       L(P("tension_layer", "5/6 only for developed bars in the tension-face layer (ACI)"),
                         P("any", "5/6 with any bar or mesh in the section, in tension or not (Eriksson)")),
                       "ACI 318-14 Table 24.3.2.", "default", "tension_layer", "advanced", true),
                Choice("criteria.crack_control_cover", "Crack-control cover cc",
                       L(P("tension_face", "Clear cover to the tension face (ACI)"),
                         P("nearest", "Each strand's and bar's cover to its nearest surface (Eriksson, not conservative)")),
                       "ACI 318-14 24.3.2.", "default", "tension_face", "advanced", true),
                Choice("criteria.crack_spacing_negative", "Negative crack-control spacing",
                       L(P("zero", "Reported as 0: no spacing satisfies the limit"),
                         P("eriksson", "The negative value as computed (Eriksson)")),
                       "ACI 318-14 Table 24.3.2.", "default", "zero", "advanced", true),
                Choice("criteria.cracked_prestress", "Cracked-section analysis",
                       L(P("consistent", "Staged, Aps·min(fse, decompression) (conservative)"),
                         P("eriksson", "Eriksson Beam's single-profile analysis")),
                       "", "default", "consistent", "advanced", true),
                Choice("criteria.strand_curve", "Strand stress-strain curve (flexure)",
                       L(P("pci", "PCI Design Handbook power formula"),
                         P("eriksson", "Eps·ε to 0.9 fpu, power branch shifted to meet it, no compression (Eriksson)")),
                       "", "default", "pci", "advanced", true),
                Choice("criteria.comp_zone_steel", "Steel inside the flexural compression zone",
                       L(P("none", "Each bar or strand at its own strain (conservative)"),
                         P("eriksson", "Less the concrete stress at its level, also off strands (Eriksson)")),
                       "", "default", "none", "advanced", true),
                Choice("criteria.phi_dev_transition", "φ with undeveloped strands in the transition zone",
                       L(P("min", "Lesser of the development φ and the transition φ"),
                         P("interpolate", "0.65 up to the development φ (Eriksson)")),
                       "ACI 318-14 21.2.2 and 21.2.3.", "default", "min", "advanced", true),
                Choice("criteria.phi_dev_weight", "Weighting of the strands' development φ",
                       L(P("force", "By strand force"), P("area", "By developed strand area (Eriksson)")),
                       "ACI 318-14 21.2.3.", "default", "force", "advanced", true),
                Choice("criteria.bar_cover", "Bar development length (straight bars)",
                       L(P("fixed", "(cb + Ktr)/db = 2.5, ψt from the bar height"),
                         P("section", "Each bar's cover cb, (cb + Ktr)/db 1.0 to 2.5, ψt from the concrete below it (Eriksson)")),
                       "ACI 318-14 25.4.2.3.", "default", "fixed", "advanced", true),
                Choice("criteria.bar_dev_compression", "Development of bars in the flexural compression zone",
                       L(P("tension", "Tension development length, as every bar (conservative)"),
                         P("aci", "Compression development length ldc (ACI 25.4.9), hooks and heads not counted"),
                         P("eriksson", "ldc, a hooked start fully developed from 0.8 ldh (Eriksson, not conservative)")),
                       "ACI 318-14 25.4.9.", "default", "tension", "advanced", true),
                Choice("criteria.topping_strands", "Strands in the composite topping",
                       L(P("none", "An input error: a pretensioned strand is cast in the precast"),
                         P("inplace", "Counted in place only, not at release (Eriksson, not conservative)")),
                       "Bars in the topping always count, from the in-place stage on. Files opened from Eriksson use its "
                       + "rule.",
                       "default", "none", "advanced", true),
                Choice("criteria.vci_mcre", "Vci where dead load alone cracks the bottom (Mcre < 0)",
                       L(P("aci", "Keep ACI's negative Mcre: Vci = 1.7λ√f'c bw d (conservative)"),
                         P("eriksson", "Mcre = |Mcr − Md| (Eriksson, not conservative)")),
                       "ACI 318-14 22.5.8.3.1. Files opened from Eriksson use its rule.", "default", "aci", "advanced", true),
                Choice("criteria.vci_vi", "Vci where |Mu| > |Md| but |Vu| < |Vd| (Vi < 0)",
                       L(P("aci", "Vi = 0: Vci = 0.6λ√f'c bw d + Vd (conservative)"),
                         P("eriksson", "Vi = | |Vu| − |Vd| | (Eriksson, not conservative)")),
                       "ACI 318-14 22.5.8.3.1. Files opened from Eriksson use its rule.", "default", "aci", "advanced", true),
                Choice("criteria.stirrup_credit", "Stirrup zones in Vs",
                       L(P("spacing", "One spacing past the end stirrups, overlaps counted once (conservative)"),
                         P("eriksson", "12 in past each zone end, overlapping zones summed (Eriksson, not conservative)")),
                       "Files opened from Eriksson use its rule.", "default", "spacing", "advanced", true),
                Choice("criteria.drape_slope_tie", "Vp at a station on a drape point",
                       L(P("right", "Strand slope just right of the station (on the drape point within 1e-6 in)"),
                         P("fraction", "Segment holding the station's x/L, compared exactly (Eriksson)")),
                       "ACI 318-14 22.5.8.3.2. Files opened from Eriksson use its rule.", "default", "right", "advanced", true),
                Choice("criteria.vp_sign", "Vp of draped strands in Vcw",
                       L(P("oppose", "Only where it opposes the shear (conservative)"),
                         P("magnitude", "Its magnitude at every station (Eriksson, not conservative)")),
                       "ACI 318-14 22.5.8.3.2. Files opened from Eriksson use its rule.", "default", "oppose", "advanced", true),
                Choice("criteria.vs_cap", "Vs of the stirrups in φVn",
                       L(P("cap", "At most 8√f'c bw d (conservative)"),
                         P("eriksson", "Av fy d / s, no cap; the 8√f'c bw d limit on Vs required only (Eriksson, not "
                                       + "conservative)")),
                       "ACI 318-14 22.5.1.2 / 22.5.10.5.3. Files opened from Eriksson use its rule.", "default", "cap",
                       "advanced", true),
                Choice("criteria.shear_fy_limit", "Steel yield strength in shear and torsion design",
                       L(P("aci", "At most 60 ksi for stirrups, ties and torsion bars (conservative)"),
                         P("eriksson", "The grades as entered, e.g. 75 ksi (Eriksson, not conservative above 60 ksi)")),
                       "ACI 318-14 Table 20.2.2.4(a). Stirrups use the transverse steel grade, the torsion "
                       + "longitudinal steel the rebar grade. Files opened from Eriksson use its rule.", "default", "aci",
                       "advanced", true),
                Choice("criteria.debond_point_test", "Debonded strand exactly at its debond point",
                       L(P("distance", "In the section from its debond point on (measured in inches)"),
                         P("fraction", "Tested on x/L in floating point, as Eriksson (can leave it out at an end)")),
                       "Files opened from Eriksson use its rule.", "default", "distance", "advanced", true),
                Choice("criteria.service_class_fibre", "Class U / T / C from",
                       L(P("bottom", "Tension in the precompressed tension zone (bottom; ACI 24.5.2.1)"),
                         P("any", "Largest tension in any fibre, or in a composite topping against its own f'c "
                                  + "(Eriksson, conservative)")),
                       "Files opened from Eriksson use its rule.", "default", "bottom", "advanced", true),
                Choice("criteria.per_foot_width", "Hollow core: per-foot results per",
                       L(P("slab", "Foot of slab width"),
                         P("topping", "Foot of topping width where it is wider than the slab (Eriksson)")),
                       "Reporting only. Files opened from Eriksson use its rule.", "default", "slab", "advanced", true),
                Choice("criteria.torsion_method", "Torsion design method", L(P("ACI", "ACI 318-14 22.7"),
                                                                            P("PCI", "PCI Zia-Hsu (reduces Vc)"),
                                                                            P("Slender", "Slender spandrel (PCI)")), "", "default", "ACI"),
                Num("criteria.torsion_cover", "Cover to the torsion ties", "in", "", "min", 0L, "default", 1.0, "advanced", adv),
                Num("criteria.torsion_xxy", "Σx²y for torsion", "in⁴", "Blank = calculated from the section.", "min", 0L,
                    "nullable", true, "blank", "calculated", "advanced", true),
                Choice("criteria.torsion_xxy_split", "Calculated Σx²y with unequal ledges",
                       L(P("max", "Every rectangle of the larger partition"),
                         P("eriksson", "Rest of the taller ledge left out (Eriksson, conservative)")),
                       "Files opened from Eriksson use its rule.", "default", "max", "advanced", true,
                       "show_if", PyDict.Of("path", "criteria.torsion_method", "eq", "PCI")),
                Num("criteria.torsion_support_location", "Bottom tieback height", "in",
                    "Slender spandrel: height of the bottom tieback above the bottom.", "min", 0L, "default", 12.0, "advanced", true,
                    "show_if", PyDict.Of("path", "criteria.torsion_method", "eq", "Slender")),
                Num("criteria.torsion_support_spacing", "Bottom to top tieback", "in",
                    "Slender spandrel: distance between the bottom and top tiebacks.", "min", 0L, "default", 72.0, "advanced", true,
                    "show_if", PyDict.Of("path", "criteria.torsion_method", "eq", "Slender")),
                Choice("criteria.slender_flexure_region", "Slender spandrel flexure region",
                       L(P("none", "Transition-region design beyond the end regions (conservative)"),
                         P("eriksson", "No torsion steel 3h or more from the bearings, an overhang more than h past its "
                                       + "bearing out of the end region (Eriksson, not conservative)")),
                       "Files opened from Eriksson use its rule.", "default", "none", "advanced", true,
                       "show_if", PyDict.Of("path", "criteria.torsion_method", "eq", "Slender")),
                Boolean("criteria.check_shear_within_critical", "Also check shear between the support and h/2", "", "default", true,
                        "advanced", adv),
                Num("criteria.strand_dev_multiplier", "Strand development multiplier", "", "", "min", 0L, "default", 1.0, "advanced", adv),
                Choice("criteria.strand_dev_scope", "Strand development multiplier applies to",
                       L(P("ld", "The development length ld"),
                         P("lt_ld", "The transfer length lt and ld (Eriksson)")),
                       "With \"lt and ld\" a multiplier above 1 lengthens the transfer of prestress from a bonded end (less "
                       + "prestress near the ends). Files opened from Eriksson use its rule.", "default", "ld", "advanced", true),
                Num("criteria.debond_dev_multiplier", "Debonded strand development multiplier", "", "", "min", 0L, "default", 2.0,
                    "advanced", adv),
                Choice("criteria.debond_dev_ends", "Development of a strand debonded at one end",
                       L(P("strand", "Multiplied lengths from both ends (conservative)"),
                         P("end", "Multiplied only from a debonded end (Eriksson, not conservative)")),
                       "ACI 318-14 25.4.8.1(b). Differs only near the bonded end of a strand debonded at the other end only. "
                       + "Files opened from Eriksson use its rule.", "default", "strand", "advanced", true),
                Choice("criteria.lt_iteration", "Transfer length from the midspan fse",
                       L(P("fixed_point", "Iterated to lt = fse(lt)·db/3000"),
                         P("eriksson", "Two passes, the first with every strand fully effective (Eriksson, not conservative)")),
                       "ACI 318-14 25.4.8.1. Differs only where midspan lies inside a debonded strand's transfer length. "
                       + "Files opened from Eriksson use its rule.", "default", "fixed_point", "advanced", true),
                Num("criteria.mild_dev_multiplier", "Bar development multiplier", "", "", "min", 0L, "default", 1.0, "advanced", adv),
                Subhead("Horizontal shear (composite topping)"),
                Choice("criteria.hs_method", "Horizontal shear method", L(P("ACI", "ACI 318-14 16.4 (vuh = Vu / bv d)"),
                                                                         P("PCI", "PCI Design Handbook (Fh over lvh)")),
                       "", "default", "ACI", "advanced", adv),
                Choice("criteria.hs_demand", "Horizontal shear demand", L(P("total", "Vu of all loads"),
                                                                         P("composite", "Vu of the loads on the composite section")),
                       "", "default", "total", "advanced", adv),
                Boolean("criteria.hs_mue", "Roughened interface: shear friction with μe (PCI)", "", "default", false, "advanced", adv),
                Choice("criteria.hs_fc", "f'c for the interface limits", L(P("precast", "Precast"),
                                                                          P("weakest", "Weaker of precast and topping")),
                       "", "default", "precast", "advanced", adv),
                Subhead("Prestress losses"),
                Choice("criteria.losses.method", "Loss method", L(P("PCI", "PCI Design Handbook (Zia et al.)"),
                                                                 P("MANUAL", "Manual percentages")), "", "default", "PCI"),
                Num("criteria.losses.humidity", "Relative humidity", "%", "", "min", 0L, "max", 100L, "default", 70L,
                    "show_if", PyDict.Of("path", "criteria.losses.method", "eq", "PCI")),
                Num("criteria.losses.manual_initial", "Initial loss", "fraction of fpj", "", "min", 0L, "max", 1L, "default", 0.15,
                    "show_if", PyDict.Of("path", "criteria.losses.method", "eq", "MANUAL")),
                Num("criteria.losses.manual_final", "Total final loss", "fraction of fpj", "", "min", 0L, "max", 1L, "default", 0.20,
                    "show_if", PyDict.Of("path", "criteria.losses.method", "eq", "MANUAL")),
                Num("criteria.losses.time_release_hr", "Time to release (hours)", "hr", "", "min", 0L, "default", 8L, "advanced", adv),
                Num("criteria.losses.time_erection_hr", "Time to erection (hours; 720 = 30 days)", "hr", "", "min", 0L, "default", 720L, "advanced", adv),
                Choice("criteria.losses.relaxation_pull", "Relaxation with mixed pulls",
                       L(P("strand", "Each strand at its own pull"),
                         P("average", "Mean pull of the strands transferred at each point (Eriksson; lower loss)")),
                       "", "default", "strand", "advanced", adv),
                Boolean("criteria.losses.live_regain", "Live-load regain of prestress",
                        "The in-place loss of each combination less the elastic gain n·fcl of its live loads (Eriksson's "
                        + "Include live load regain; not conservative)", "default", false, "advanced", adv),
                Choice("criteria.losses.early_relaxation", "Relaxation before the in-place stage",
                       L(P("magura", "Intrinsic relaxation to the stage's age (Magura)"),
                         P("eriksson", "PCI relaxation x log10(t hr) / 5 (Eriksson)")),
                       "", "default", "magura", "advanced", adv),
                Choice("criteria.losses.relaxation_constants", "Relaxation constants Kre, J, C",
                       L(P("pci", "PCI table for the strand type and grade"),
                         P("eriksson", "270 ksi low-relaxation for every strand (Eriksson)")),
                       "", "default", "pci", "advanced", adv),
                Choice("criteria.losses.handling_losses", "Losses at transportation / erection",
                       L(P("construction", "As at the construction stage"),
                         P("release", "Release losses with the stage's own self weight (Eriksson)")),
                       "", "default", "construction", "advanced", adv),
                Num("criteria.losses.Kes", "Kes", "", "", "default", 1.0, "advanced", adv),
                Num("criteria.losses.Kcir", "Kcir", "", "", "default", 0.9, "advanced", adv),
                Num("criteria.losses.Kcr", "Kcr", "", "", "default", 2.0, "advanced", adv),
                Num("criteria.losses.Ksh", "Ksh", "", "", "default", 1.0, "advanced", adv),
                Subhead("Long-term deflection multipliers (PCI)", "advanced", true));
            foreach (var (k, lab, dflt) in new[] {
                ("erection_camber", "Erection: camber", 1.80), ("erection_sw", "Erection: self weight", 1.85),
                ("inplace_camber", "In place: camber (untopped)", 2.45),
                ("inplace_camber_topped", "In place: camber (topped)", 2.20),
                ("inplace_sw", "In place: self weight (untopped)", 2.70),
                ("inplace_sw_topped", "In place: self weight (topped)", 2.40),
                ("inplace_topping", "In place: topping", 2.30), ("inplace_dl", "In place: superimposed dead", 3.00) })
                f.Add(Num("criteria.deflection." + k, lab, "", "", "min", 0L, "default", dflt, "advanced", true));
            f.Add(Subhead("Load combinations"));
            f.Add(Table("criteria.service_combos", "Service combinations", ComboColumns(),
                        PyDict.Of("label", "1.0D + 1.0L", "factors", PyDict.Of("D", 1L, "L", 1L), "include", true),
                        "Factors by load case. D applies to every dead case.", "combination"));
            f.Add(Table("criteria.strength_combos", "Strength combinations", ComboColumns(),
                        PyDict.Of("label", "1.2D + 1.6L", "factors", PyDict.Of("D", 1.2, "L", 1.6), "include", true), "", "combination"));
            return Section("criteria", "Design criteria",
                           "Code limits, losses and load combinations. Defaults follow ACI 318-14, the PCI Design Handbook and ASCE 7-16.",
                           f, "keywords", L("criteria", "combination", "load case"));
        }

        // ---------------------------------------------------------------- check modules (dt_solver.checks) as form sections

        public static readonly Dictionary<string, Dictionary<string, string>> DefaultFrom = new Dictionary<string, Dictionary<string, string>>
        {
            ["bearing"] = new Dictionary<string, string> { ["start.length_in"] = "bearing.length_in", ["end.length_in"] = "bearing.length_in" }
        };

        public static PyDict PointsSection() =>
            Section("points", "Analysis locations",
                "The results always include the supports, h/2 critical sections, strand transfer lengths, harp " +
                "points, point loads and midspan. Add your own points here (as Eriksson's user points): they " +
                "appear in the Strength and Service tables and are marked on the elevation.",
                L(Table("analysis_points", "User analysis points",
                        L(Col("x_ft", "Distance from the left end", "ft", "number", "min", 0L, "help", "Measured from the member's left end."),
                          Col("label", "Label", "", "text", "help", "Optional name shown in the tables.")),
                        PyDict.Of("x_ft", null, "label", ""), "", "point"),
                  Widget("points_quick", "Quick add",
                         "Adds points at common locations; edit or delete them above.")),
                "keywords", L("location", "point", "station"));

        public static readonly PyDict ShortTitles = PyDict.Of("dap", "Dapped ends", "bearing", "Bearing", "shortening", "Volume change");

        static readonly (Regex Re, string To)[] Pretty_ =
        {
            (new Regex(@"\bphi\b"), "φ"), (new Regex(@"\bmu_e\b"), "μe"), (new Regex(@"\bmu\b"), "μ"),
            (new Regex(@"\bin2\b"), "in²"), (new Regex(@"\blambda\b"), "λ"), (new Regex(@"sqrt\(f'c\)"), "√f'c")
        };

        public static string Pretty(string? s)
        {
            var r = s ?? "";
            foreach (var (re, to) in Pretty_) r = re.Replace(r, to.Replace("$", "$$"));
            return r;
        }

        static readonly Regex BlankRe = new Regex(@"blank\s*=\s*([^.;]+)", RegexOptions.IgnoreCase);

        /// <summary>A dt_solver.checks module (FIELDS) as a form section. overrides: product-specific defaults
        /// {field key: value}. Units: '-' is dropped; strengths and moduli are shown in ksi as in the Materials step.</summary>
        public static PyDict CheckSection(string name, PrecastSolver.Checks.ICheckModule mod, PyDict? overrides = null)
        {
            overrides ??= new PyDict();
            DefaultFrom.TryGetValue(name, out var defaultFrom);
            defaultFrom ??= new Dictionary<string, string>();
            var fields = new List<PyDict>();
            string? group = null;
            var on = PyDict.Of("path", "extras." + name, "truthy", true);
            foreach (var f in mod.Fields ?? new List<PyDict>())
            {
                var g = f.Get("group") as string;
                if (!string.IsNullOrEmpty(g) && g != group)
                {
                    fields.Add(PyDict.Of("type", "subhead", "text", Pretty(g), "show_if", on));
                    group = g;
                }
                var t = f.Get("type", "number");
                var unit = f.Get("unit", "");
                var fkey = (string)f["key"]!;
                object? showIfAbs = f.Get("show_if_abs");
                var fd = PyDict.Of("path", $"extras.{name}.{fkey}", "label", Pretty(Py.Str(f.Get("label", fkey))),
                                   "unit", (unit is string us && (us == "-" || us == "[-]")) ? "" : unit,
                                   "type", (t is string ts && ts == "float") ? "number" : t,
                                   "help", Pretty(Py.Str(f.Get("help", ""))), "show_if", Py.Truthy(showIfAbs) ? showIfAbs : on);
                foreach (var k in new[] { "choices", "default", "min", "max", "advanced", "nullable", "blank", "default_from" })
                    if (f.Has(k)) fd[k] = f[k];
                if (overrides.Has(fkey)) fd["default"] = overrides[fkey];
                var ftype = fd["type"] as string;
                if ((ftype == "number" || ftype == "int") && fd.Has("default") && fd["default"] == null)   // blank allowed (means the help's default)
                {
                    fd["nullable"] = true;
                    var m = BlankRe.Match((string)fd["help"]!);
                    fd.SetDefault("blank", m.Success ? m.Groups[1].Value.Trim() : "default");
                }
                if (defaultFrom.TryGetValue(fkey, out var df))
                {
                    fd["default_from"] = df;
                    var h = (string)fd["help"]!;
                    fd["help"] = (h.Length > 0 ? h + " " : "") + "Starts from the member's bearing length.";
                }
                if (ftype == "choice" && Py.Truthy(fd.Get("choices")))
                    fd["choices"] = ChoicePairs(((IEnumerable)fd["choices"]!).Cast<object?>());
                var sif = f.Get("show_if");
                if (Py.Truthy(sif))   // relative to the check's own dict
                {
                    var s = ((PyDict)sif!).Copy();
                    s["path"] = $"extras.{name}.{s["path"]}";
                    fd["show_if"] = s;
                }
                fields.Add(fd);
            }
            var defaults = new PyDict();
            var prefix = $"extras.{name}.";
            foreach (var f in fields)
            {
                var p = f.Get("path", "") as string ?? "";
                if (p.StartsWith(prefix, StringComparison.Ordinal) && f.Has("default"))
                    SetPath(defaults, p.Substring(prefix.Length), f["default"]);
            }
            var title = ProductInterop.TitleOf(mod, name);
            var intro = mod.Intro;
            if (string.IsNullOrEmpty(intro)) intro = (mod.Doc ?? "").Trim().Split('\n')[0];
            var dfm = new PyDict();
            foreach (var f in fields) if (Py.Truthy(f.Get("default_from"))) dfm[(string)f["path"]!] = f.Get("default_from");
            var all = new List<object?>
            {
                PyDict.Of("type", "check_toggle", "path", "extras." + name, "label", "Include this check",
                          "check", name, "defaults", defaults, "default_from", dfm)
            };
            all.AddRange(fields);
            return Section("x-" + name, ShortTitles.Get(name, title) as string ?? title,
                           Pretty(intro!.Contains(title) ? intro : $"{title}. {intro}"),
                           all, "check", name, "keywords", L(name));
        }

        // ---------------------------------------------------------------- error message -> model path

        static readonly (Regex Re, string? Path)[] ErrorPaths =
        {
            (new Regex(@"^length"), "length_ft"), (new Regex(@"bearing"), "bearing.start_in"),
            (new Regex(@"concrete f'ci"), "concrete.fci_psi"), (new Regex(@"concrete f'c"), "concrete.fc_psi"),
            (new Regex(@"concrete unit weight"), "concrete.unit_weight_pcf"), (new Regex(@"concrete Eci"), "concrete.Eci_psi"),
            (new Regex(@"concrete Ec"), "concrete.Ec_psi"), (new Regex(@"lightweight"), "concrete.lambda"),
            (new Regex(@"strand fpu"), "strands.fpu_psi"), (new Regex(@"strand Eps"), "strands.Eps_psi"),
            (new Regex(@"topping f'c"), "topping.fc_psi"), (new Regex(@"topping width"), "topping.width_in"),
            (new Regex(@"^stems|^stem \d"), "section.stems"), (new Regex(@"section outline|section type"), "section"),
            (new Regex(@"no strands"), "strands.list"), (new Regex(@"^strand (\d+)"), "strands.list"), (new Regex(@"draping"), "strands.list"),
            (new Regex(@"^bar (\d+)"), "mild.bars"), (new Regex(@"bar size"), "mild.bars"), (new Regex(@"^line load (\d+)"), "loads.lines"),
            (new Regex(@"^point load (\d+)"), "loads.points"),
            (new Regex(@"^(stripping|transportation|erection)"), null), (new Regex(@"^criteria\.([\w.]+)"), null),
            (new Regex(@"strength load combinations|load case"), "criteria.strength_combos"),
            (new Regex(@"service load combinations"), "criteria.service_combos"), (new Regex(@"release limits"), "criteria.transfer_tension"),
            (new Regex(@"strand pull"), "strands.pull"), (new Regex(@"unknown load key"), "loads.lines"), (new Regex(@"mild key"), "mild.bars"),
        };

        /// <summary>Best guess of the model path (and table row) an input message refers to.</summary>
        public static (string? Path, int? Row) PathForMessage(string msg)
        {
            foreach (var (re, path0) in ErrorPaths)
            {
                var m = re.Match(msg);
                if (!m.Success) continue;
                int? row = null;
                var path = path0;
                if (path == null)
                {
                    var g = m.Groups[1].Value;
                    path = (g == "stripping" || g == "transportation" || g == "erection") ? g + ".left_in" : "criteria." + g;
                }
                else if (m.Groups.Count > 1 && m.Groups[1].Success && m.Groups[1].Value.Length > 0 && m.Groups[1].Value.All(char.IsDigit))
                {
                    row = int.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) - 1;
                }
                return (path, row);
            }
            return (null, null);
        }

        // ---------------------------------------------------------------- length rescale and strand helpers

        static List<PyDict> Rows(object? o)
        {
            var r = new List<PyDict>();
            if (o is IEnumerable e && !(o is string) && !(o is PyDict)) foreach (var x in e) if (x is PyDict d) r.Add(d);
            return r;
        }

        /// <summary>Changing the length: full-length loads and bars follow the new length.</summary>
        internal static void RescaleLengths(PyDict m, double old, double @new)
        {
            foreach (var ln in Rows(GetPath(m, "loads.lines", L())))
                if (Math.Abs(OrD(ln.Get("end_ft"), old) - old) < 1e-6) ln["end_ft"] = @new;
            foreach (var b in Rows(GetPath(m, "mild.bars", L())).Concat(Rows(GetPath(m, "mild.wires", L()))))
                if (Math.Abs(OrD(b.Get("end_ft"), old) - old) < 1e-6) b["end_ft"] = @new;
            foreach (var s in Rows(GetPath(m, "strands.list", L())))
                foreach (var k in new[] { "drape_x1_ft", "drape_x2_ft" })
                    if (s.Get(k) != null) s[k] = Py.ToDouble(s[k]) * @new / old;
        }

        /// <summary>Python `v or d` for a number: d when v is None / 0.</summary>
        internal static double OrD(object? v, double d) => Py.Truthy(v) ? Py.ToDouble(v) : d;

        public static double StrandArea(double dia)
        {
            var k = Py.Round(dia, 4);
            foreach (var (d, a) in StrandSizes) if (d == k) return a;
            return Py.Round(3.14159265 / 4 * dia * dia * 0.78, 3);
        }

        /// <summary>[{"y_in", "debond_in" | "debond_start_in"/"debond_end_in", ...}] -> strand list, one strand per x.
        /// rows: PyDict rows or plain numbers (heights).</summary>
        public static List<object?> StrandsFromRows(IEnumerable<object?> rows, Func<PyDict, IEnumerable<double>> xsForRow,
                                                    double dia = 0.5, object? pull = null, double? area = null)
        {
            pull ??= 0.70;
            double a = area.HasValue && area.Value != 0 ? area.Value : StrandArea(dia);
            var out_ = new List<object?>();
            foreach (var r0 in rows)
            {
                var r = r0 is PyDict pd ? pd : PyDict.Of("y_in", r0);
                foreach (var x in xsForRow(r))
                {
                    out_.Add(PyDict.Of("x_in", Py.Round(x, 4), "y_in", r["y_in"], "area_in2", r.Get("area_in2", a),
                                       "diameter_in", r.Get("diameter_in", dia), "pull", r.Get("pull", pull),
                                       "debond_start_in", r.Get("debond_start_in", r.Get("debond_in", 0.0)),
                                       "debond_end_in", r.Get("debond_end_in", r.Get("debond_in", 0.0))));
                }
            }
            return out_;
        }

        public static List<double> Spread(double x0, double x1, int n)
        {
            if (n == 1) return new List<double> { x0 };
            var r = new List<double>();
            for (int i = 0; i < n; i++) r.Add(x0 + (x1 - x0) * i / (n - 1));
            return r;
        }

        public static PyDict Deep(PyDict o) => o.DeepCopy();
    }
}
