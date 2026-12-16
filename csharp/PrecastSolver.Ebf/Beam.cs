// Port of ebf_api/beam.py, module level: the tables (from Eriksson's enums) and the argument helpers.
// The BeamFile class is split over BeamFile*.cs; the operation registry and schema() are in BeamOps.cs.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace PrecastSolver.Ebf
{
    /// <summary>An insertion-ordered string-keyed table (a Python dict literal of the module).</summary>
    public sealed class Table<TV> : IEnumerable<KeyValuePair<string, TV>>
    {
        readonly List<KeyValuePair<string, TV>> _items = new List<KeyValuePair<string, TV>>();
        public void Add(string key, TV value) => _items.Add(new KeyValuePair<string, TV>(key, value));
        public bool Has(string? key) => key != null && _items.Any(kv => kv.Key == key);
        public bool TryGet(string? key, out TV value)
        {
            foreach (var kv in _items)
                if (kv.Key == key) { value = kv.Value; return true; }
            value = default!;
            return false;
        }
        public TV this[string key] => TryGet(key, out var v) ? v : throw new PyKeyError(key);
        public List<string> Keys => _items.Select(kv => kv.Key).ToList();
        public List<TV> Values => _items.Select(kv => kv.Value).ToList();
        public int Count => _items.Count;
        public IEnumerator<KeyValuePair<string, TV>> GetEnumerator() => _items.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    public static partial class Beam
    {
        // ---------------------------------------------------------------- tables (from Eriksson's enums)

        /// <summary>nominal diameter -> (StrandDiameters enum, area in^2), in the Python dict's order.</summary>
        public static readonly (double dia, long en, double area)[] StrandSizes =
        {
            (0.375, 0, 0.085), (0.438, 1, 0.115), (0.4375, 1, 0.115), (0.5, 2, 0.153), (0.52, 3, 0.167),
            (0.563, 4, 0.192), (0.5625, 4, 0.192), (0.6, 5, 0.217), (0.7, 6, 0.294),
        };
        public static readonly Dictionary<long, double> StrandDiameterOfEnum = new Dictionary<long, double>
            { [0] = 0.375, [1] = 0.438, [2] = 0.5, [3] = 0.52, [4] = 0.563, [5] = 0.6, [6] = 0.7 };

        /// <summary>"#n" -> (MildSizes enum, diameter in, area in^2)</summary>
        public static readonly Table<(long en, double dia, double area)> BarSizes = new Table<(long, double, double)>
        {
            { "#3", (0, 0.375, 0.11) }, { "#4", (1, 0.5, 0.2) }, { "#5", (2, 0.625, 0.31) }, { "#6", (3, 0.75, 0.44) },
            { "#7", (4, 0.875, 0.6) }, { "#8", (5, 1.0, 0.79) }, { "#9", (6, 1.128, 1.0) }, { "#10", (7, 1.27, 1.27) },
            { "#11", (8, 1.41, 1.56) },
        };
        public static readonly List<(long en, string name)> BarOfEnum = BarSizes.Select(kv => (kv.Value.en, kv.Key)).ToList();

        public static readonly Table<long> Anchorages = new Table<long>
            { { "straight", 0 }, { "headed", 1 }, { "hook90", 2 }, { "hook180", 3 }, { "mechanical", 4 } };
        public static readonly Table<long> StirrupShapes = new Table<long>
        {
            { "closed", 0 }, { "u_open_up", 1 }, { "u_open_down", 2 }, { "u_open_left", 3 }, { "u_open_right", 4 },
            { "vertical", 5 }, { "horizontal", 6 }, { "c_laps_top_bottom", 7 }, { "c_laps_left_right", 8 },
            { "spiral", 9 }, { "diamond", 10 }, { "closed_with_diamond", 11 },
        };
        public static readonly Table<long> LossMethods = new Table<long> { { "pci", 0 }, { "time_dependent", 1 }, { "manual", 2 } };
        public static readonly Table<string> HandlingStages = new Table<string>
        {
            { "stripping", "StrippingConfiguration" }, { "transportation", "HandlingConfiguration" },
            { "handling", "HandlingConfiguration" }, { "erection", "ErectionConfiguration" },
        };
        public static readonly List<(long n, long en)> PickPoints = new List<(long, long)> { (2, 0), (3, 1), (4, 2) };   // PickPointTypes
        public static readonly Table<long> CureMethods = new Table<long> { { "moist", 0 }, { "accelerated", 1 } };   // CureMethods
        public static readonly Table<long> SupportTypes = new Table<long> { { "pin", 0 }, { "fixed", 1 } };   // BeamSupportTypes
        public static readonly Table<long> TransferSupport = new Table<long> { { "simply_supported", 0 }, { "stripping_locations", 1 } };   // TransferSupportTypes
        public static readonly Table<long> TransferEndZone = new Table<long> { { "transfer_length", 0 }, { "double_transfer_length", 1 } };   // TransferEndZoneLengths
        public static readonly Table<long> ConcreteTypes = new Table<long> { { "all_lightweight", 0 }, { "sand_lightweight", 1 }, { "normalweight", 2 } };   // ConcreteTypes
        public static readonly Dictionary<long, double> ConcreteLambda = new Dictionary<long, double> { [0] = 0.75, [1] = 0.85, [2] = 1.0 };   // ACI 318 Table 19.2.4.2
        public const string Transverse = "Reinforcement.TransverseReinforcement.TransverseEntity";

        public static readonly Table<string> CaseFields = new Table<string>
        {
            { "D", "DeadComposite" }, { "SDL", "DeadComposite" }, { "DeadComposite", "DeadComposite" },
            { "Dnc", "DeadNonComposite" }, { "DeadNonComposite", "DeadNonComposite" },
            { "L", "Live" }, { "Live", "Live" }, { "Lr", "Roof" }, { "R", "Roof" }, { "Roof", "Roof" },
            { "E", "Seismic" }, { "Seismic", "Seismic" }, { "W", "Pressure" }, { "Pressure", "Pressure" },
            { "Ws", "Suction" }, { "Suction", "Suction" }, { "Topping", "Topping" },
        };
        public static readonly string[] LoadFields = { "DeadComposite", "DeadNonComposite", "Live", "Roof", "Seismic", "Pressure", "Suction", "Topping" };
        public static readonly Table<string> ShortCase = new Table<string>
        {
            { "DeadComposite", "D" }, { "DeadNonComposite", "Dnc" }, { "Live", "L" }, { "Roof", "Lr" }, { "Seismic", "E" },
            { "Pressure", "W" }, { "Suction", "Ws" }, { "Topping", "Topping" },
        };
        public static readonly string[] ComboFactors = { "D", "L", "Lr", "R", "W", "E", "T", "O", "H_Max", "H_Min" };

        public static readonly Table<Table<string>> SectionFields = new Table<Table<string>>
        {
            { "TBeamSection", new Table<string> {
                { "flange_width_in", "FlangeWidth" }, { "flange_thickness_in", "FlangeThickness" }, { "stem_height_in", "StemHeight" },
                { "stem_top_width_in", "StemTopWidth" }, { "stem_bottom_width_in", "StemBottomWidth" },
                { "stem_spacing_in", "StemSpacing" }, { "stem_count", "StemQuantity" }, { "center_stems", "CenterLegs" },
                { "first_stem_in", "FirstStemLocation" } } },
            { "InvertedTSection", new Table<string> {
                { "flange_width_in", "FlangeWidth" }, { "flange_left_thickness_in", "FlangeLeftThickness" },
                { "flange_right_thickness_in", "FlangeRightThickness" }, { "stem_height_in", "StemHeight" },
                { "stem_width_in", "StemWidth" }, { "center_stem", "centerStem" }, { "stem_location_in", "stemLocation" },
                { "ledge_draft_in", "LedgeDraft" } } },
            { "SpandrelSection", new Table<string> {
                { "stem_height_in", "StemHeight" }, { "stem_thickness_in", "StemThickness" }, { "flange_width_in", "FlangeWidth" },
                { "flange_thickness_in", "FlangeThickness" }, { "flange_draft_in", "FlangeDraft" }, { "stem_side", "StemSide" } } },
            { "HollowCoreSection", new Table<string> {
                { "slab_width_in", "SlabWidth" }, { "slab_thickness_in", "SlabThickness" }, { "core_count", "CoreQuantity" },
                { "core_width_in", "CoreWidth" }, { "core_height_in", "CoreHeight" }, { "core_depth_in", "CoreDepth" },
                { "first_core_from_left_in", "FirstCoreFromLeft" }, { "last_core_from_right_in", "LastCoreFromRight" },
                { "core_shape", "CoreShape" } } },
            { "StadiumRiserSection", new Table<string> {
                { "rises", "NumberOfRises" }, { "rise_height_in", "RiseHeight" }, { "top_rise_height_in", "TopRiseHeight" },
                { "deck_length_in", "DeckLength" }, { "deck_thickness_in", "DeckThickness" }, { "deck_slope", "DeckSlope" },
                { "leg_width_in", "LegWidth" }, { "leg_slope", "LegSlope" }, { "leg_extension_in", "LegExtension" } } },
        };
        public static readonly Table<Table<long>> EnumWords = new Table<Table<long>>
        {
            { "stem_side", new Table<long> { { "left", 0 }, { "right", 1 } } },
            { "core_shape", new Table<long> { { "ellipse", 0 }, { "rectangle", 1 } } },
        };

        public static readonly Table<string> LedgeFields = new Table<string>
        {
            { "perform_analysis", "PerformAnalysis" }, { "cover_in", "Cover" }, { "closed_ties", "ClosedTiesUsedForLedgeReinforcement" },
            { "ecc_left_in", "EccLeft" }, { "ecc_right_in", "EccRight" }, { "end_distribution_width_in", "EndDistributionWidth" },
            { "mid_distribution_width_in", "MidDistributionWidth" }, { "load_bearing_width_in", "LoadBearingWidth" },
            { "loads_closely_spaced", "LoadsCloselySpacedOrUniform" }, { "load_spacing_in", "LoadSpacing" },
            { "nu_vu_ratio", "NuVuRatio" }, { "vu_left_kips", "VuLeft" }, { "vu_right_kips", "VuRight" },
        };

        public static readonly Table<string> ProjectFields = new Table<string>
        {
            { "design_number", "DesignNumber" }, { "job_number", "JobNumber" }, { "project", "Project" }, { "description", "Description" },
            { "designer", "Designer" }, { "checker", "Checker" }, { "client", "Client" }, { "location", "Location" }, { "task", "Task" },
            { "concrete_mix", "ConcreteMix" }, { "strip_with", "StripWith" }, { "erect_with", "ErectWith" }, { "revision", "Revision" },
        };

        // ---------------------------------------------------------------- lookups with Python key semantics

        /// <summary>{v: k for k, v in table.items()}.get(key, dflt)</summary>
        internal static object? Inverse(Table<long> table, object? key, object? dflt = null)
        {
            object? found = dflt; bool any = false;
            foreach (var kv in table)
                if (key != null && (key is bool || PyV.IsNum(key)) && PyV.Eq(kv.Value, key)) { found = kv.Key; any = true; }   // last wins (dict comprehension)
            return any ? found : dflt;
        }

        internal static object? BarOfEnumGet(object? key, object? dflt)
        {
            foreach (var (en, name) in BarOfEnum)
                if (key != null && (key is bool || PyV.IsNum(key)) && PyV.Eq(en, key)) return name;
            return dflt;
        }

        /// <summary>table.get(str(x).lower())</summary>
        internal static bool LowerGet<TV>(Table<TV> table, object? x, out TV value) => table.TryGet(PyV.Str(x).ToLowerInvariant(), out value);

        internal static string ListRepr(IEnumerable<string> keys) => PyV.Repr(keys.Cast<object?>().ToList());

        // ---------------------------------------------------------------- helpers

        internal static object? Length(object? ft, object? inch, string name, bool required = false, object? @default = null)
        {
            if (ft != null && inch != null) throw new EbfError($"give {name}_ft or {name}_in, not both");
            if (ft != null) return Finite(ft, name + "_ft") * 12.0;
            if (inch != null) return Finite(inch, name + "_in");
            if (required) throw new EbfError($"{name}_ft or {name}_in is required");
            return @default;
        }

        internal static double Finite(object? v, string name)
        {
            if (v is bool || !PyV.IsNum(v) || double.IsNaN(PyV.D(v)) || double.IsInfinity(PyV.D(v)))
                throw new EbfError($"{name} must be a number, got {PyV.Repr(v)}");
            return PyV.D(v);
        }

        internal static double Positive(object? v, string name, bool allowZero = false)
        {
            var x = Finite(v, name);
            if (x < 0 || (x == 0 && !allowZero))
                throw new EbfError($"{name} must be {(allowZero ? ">= 0" : "> 0")}, got {PyV.Str(x)}");
            return x;
        }

        internal static long Count(object? v, string name, long minimum = 1)
        {
            if (v is bool || !PyV.IsNum(v) || PyV.D(v) != (double)PyV.L(v) || PyV.L(v) < minimum)
                throw new EbfError($"{name} must be a whole number >= {minimum}, got {PyV.Repr(v)}");
            return PyV.L(v);
        }

        /// <summary>_range: lo / hi are printed as the Python literals were written (int or float).</summary>
        internal static double Range(object? v, string name, object lo, object hi)
        {
            var x = Finite(v, name);
            if (!(PyV.D(lo) <= x && x <= PyV.D(hi)))
                throw new EbfError($"{name} must be between {PyV.Str(lo)} and {PyV.Str(hi)}, got {PyV.Str(x)}");
            return x;
        }

        internal static (string key, (long en, double dia, double area) v) Bar(object? size)
        {
            var key = EbfDocument.PyStrip(PyV.Str(size)).ToUpperInvariant().Replace("NO.", "#").Replace(" ", "");
            if (!key.StartsWith("#", StringComparison.Ordinal)) key = "#" + key;
            if (!BarSizes.TryGet(key, out var v))
                throw new EbfError($"bar size {PyV.Repr(size)} not one of {string.Join(", ", BarSizes.Keys)}");
            return (key, v);
        }

        internal static (double dia, long en, double area) Strand(object? diameterIn)
        {
            var d = Finite(diameterIn, "diameter_in");
            foreach (var (k, en, area) in StrandSizes)
                if (Math.Abs(k - d) < 1e-3) return (StrandDiameterOfEnum[en], en, area);
            throw new EbfError($"strand diameter {PyV.Str(diameterIn)} not one of 0.375, 0.438, 0.5, 0.52, 0.563, 0.6, 0.7 in");
        }

        static readonly Regex WireRe = new Regex(@"^([DW])\s*([0-9]+(?:\.[0-9]+)?)\z", RegexOptions.CultureInvariant);

        internal static (double area, double dia, long barType) Wire(object? size)
        {
            var m = WireRe.Match(EbfDocument.PyStrip(PyV.Str(size)).ToUpperInvariant());
            if (!m.Success) throw new EbfError($"wire size {PyV.Repr(size)} should look like D4 or W2.9");
            var area = EbfNum.FloatFromString(m.Groups[2].Value) / 100.0;
            if (!(0.01 <= area && area <= 0.5)) throw new EbfError($"wire size {PyV.Repr(size)} out of range");
            return (area, Math.Sqrt(4 * area / Math.PI), m.Groups[1].Value == "D" ? 1 : 0);
        }

        /// <summary>ACI 318 Ec = 33 wc^1.5 sqrt(f'c), rounded to 10 psi as Eriksson stores it.</summary>
        internal static double Ec(object? fc, object? wc) => Py.Round(33.0 * Math.Pow(PyV.D(wc), 1.5) * Math.Sqrt(PyV.D(fc)), -1);

        internal static PyDict Cases(object? loads, double scale, string name)
        {
            var out_ = new PyDict();
            if (!PyV.Truthy(loads)) return out_;
            if (!(loads is PyDict ld)) throw new PyAttributeError($"'{PyV.TypeName(loads)}' object has no attribute 'items'");
            foreach (var kv in ld)
            {
                if (!CaseFields.TryGet(kv.Key, out var field))
                {
                    var names = ShortCase.Values.Distinct().OrderBy(x => x, StringComparer.Ordinal);
                    throw new EbfError($"{name}: unknown load case {PyV.ReprStr(kv.Key)} (use {string.Join(", ", names)})");
                }
                out_[field] = PyV.D(out_.Get(field, 0.0)) + Finite(kv.Value, $"{name}[{kv.Key}]") * scale;
            }
            return out_;
        }
    }
}
