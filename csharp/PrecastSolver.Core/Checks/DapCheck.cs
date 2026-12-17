// Port of dt_solver/checks/dap.py.
//
// Dapped-end design (PCI Design Handbook, dapped-end connections: 7th ed. 5.6, unchanged in the 8th ed.), with
// an Eriksson Beam v5.3 parity mode (Eriksson's own code class for it is PciDesignHandbook_7th.DapChecks).
//
// For each dapped end the reaction carried by one web (stem) is checked for the PCI failure modes:
//
//   1. flexure + axial tension in the extended end (nib)       As >= [Vu a/d + Nu h/d] / (phi fy)
//   2. direct shear at the junction of the nib and the beam    As >= 2 Avf/3 + An, Ah >= 0.5 (As - An),
//                                                              Avf = Vu / (phi fy mu_e), An = Nu / (phi fy)
//                                                              (mu_e: shear-friction effective coefficient, PCI 5.3.6)
//   3. diagonal tension at the re-entrant corner (hanger)      Ash >= Vu / (phi fy)
//   4. diagonal tension in the extended end                    Av >= [Vu/phi - 2 lambda sqrt(f'c) bn d] / (2 fy)
//                                                              phi Vn = phi [(Av + Ah) fy + 2 lambda sqrt(f'c) bn d]
//   5. anchorage of the bars (development lengths, ACI 318-14 25.4)
// dt_solver adds (rows marked "dt_solver check, not in Eriksson"): the shear-friction upper limit of ACI 318-14
// Table 22.9.4.4 on the nib section bn h, a / d <= 1, and the development length of the provided bar sizes.
//
// Two modes (Options.Eriksson):
//   * eriksson = True (every .ebf import): reproduces Eriksson's numbers exactly. Black-box findings:
//     - Vu = largest factored reaction of the included strength combinations at that end, per web: tees
//       (single, double, multi-stem) divide the reaction by 2 whatever their stem count; inverted tees,
//       L beams and spandrels carry the whole reaction on their one web.
//     - Nu = (Nu/Vu) x the largest factored *dead* reaction (dead cases, plus roof when roof is not treated
//       as live, with each combination's own factor), per web -- not Nu/Vu x Vu.
//     - phi = 0.75 always (not the member's shear resistance factor); fy = rebar yield.
//     - nib height h = precast height - dap height (- deck/flange thickness when the deck is held back);
//       d = h - 0.5 in (bearing plate) - db/2; bn = average web width over the web height above the dap
//       (the flange / deck excluded), webs tapering linearly from the bottom to the underside of the flange.
//     - mu_e = phi 1000 lambda bn (h_web - dap height) mu / Vu (lambda applied on top of mu = 1.4 lambda,
//       h_web = web height below the flange), capped at 3.4 for mu/lambda >= 1.4, 2.9 for mu/lambda <= 1.0,
//       3.4 - (1.4 - mu/lambda) 5/24 in between; no lower bound.
//     - shear span a = load eccentricity + hanger cover + db/2 (the dap length does not enter; a = 0 by default).
//     - "auto design": phi Vn uses the *required* Av and Ah; the provided bars are Eriksson's defaults
//       (As 1 #5, Ash 1 #7, Av 1 #5, Ah 2 #4 x 2 legs) and only give utilizations.
//     - thin-webbed member: phi Vn <= phi 5 lambda sqrt(f'c) bn d, also reported as the limit; the member's own
//       shear capacity is not credited over dap length + 2h from the end (no_shear_zones).
//     - development from the *assumed* bar diameter: hooked ldh = max(0.02 fy db / (lambda sqrt f'c), 8 db, 6 in);
//       straight As ld = max(min(ACI 25.4.2.3 simplified, 25.4.2.4 general), 12 in), psi_t = 1.3, psi_s = 0.8
//       for db <= 0.75 in, cb = 0.5 in + db/2, Ktr = 0, "other cases" row when db > 1 in cover; db = 0 -> 6 / 12 in.
//   * eriksson = False (JSON / GUI default, a design tool): same equations, but webs = the actual stem count,
//     a = load eccentricity if given, else the geometric shear span (dap length - support distance from the end +
//     hanger cover + db/2), mu_e >= mu, phi Vn from the provided Av and Ah (design = "provided").
//
// Units: lb, in, psi inside; ToDict / FromDict use in, kip and bar names ("#5").
using System;
using System.Collections.Generic;
using System.Linq;

namespace PrecastSolver.Checks
{
    public sealed class DapCheck : ICheckModule
    {
        public static readonly DapCheck Instance = new DapCheck();
        DapCheck() { }

        public const string Name = "dap";
        public const string Title = "Dapped ends (PCI dapped-end design)";
        public const string Intro = "Dapped-end reinforcement (PCI Design Handbook dapped-end design) at either or both ends, per web.";
        public const string Doc = "Dapped-end design (PCI Design Handbook, dapped-end connections: 7th ed. 5.6, unchanged in the 8th ed.), with";
        public static readonly IReadOnlyList<string> AppliesTo =
            new[] { "double tee", "single tee", "multi-stem tee", "inverted tee", "L beam", "spandrel" };

        public static readonly IReadOnlyList<string> TeeKinds = new[] { "double tee", "single tee", "multi-stem tee" };
        public const double Phi = 0.75;            // PCI / Eriksson phi for daps (Eriksson ignores the member's shear factor)
        /// <summary>BARS: size -> (area in2, diameter in), in Python's order.</summary>
        public static readonly IReadOnlyList<(string Size, double Area, double Db)> BarList = new[]
        {
            ("#3", 0.11, 0.375), ("#4", 0.20, 0.5), ("#5", 0.31, 0.625), ("#6", 0.44, 0.75), ("#7", 0.60, 0.875),
            ("#8", 0.79, 1.0), ("#9", 1.00, 1.128), ("#10", 1.27, 1.27), ("#11", 1.56, 1.41),
        };
        public static readonly IReadOnlyDictionary<string, (double Area, double Db)> Bars =
            BarList.ToDictionary(b => b.Size, b => (b.Area, b.Db), StringComparer.Ordinal);
        public const double Cover = 1.0;           // Eriksson's dap concrete cover (fixed)
        public const string NotEriksson = " (dt_solver check, not in Eriksson)";

        // ---------------------------------------------------------------- options

        public sealed class DapEnd
        {
            public bool Dapped { get; set; } = false;
            public double Height { get; set; } = 0.0;          // dap (recess) height from the bottom, in
            public double Length { get; set; } = 0.0;          // dap (recess) length from the member end, in
            public bool DeckHeldBack { get; set; } = false;    // flange / deck stopped short of the nib: nib height reduced by the flange thickness

            public DapEnd() { }
            public DapEnd(bool dapped, double height = 0.0, double length = 0.0, bool deckHeldBack = false)
            {
                Dapped = dapped; Height = height; Length = length; DeckHeldBack = deckHeldBack;
            }
            public DapEnd Clone() => (DapEnd)MemberwiseClone();
        }

        public sealed class BarSet
        {
            public string Size { get; set; } = "#5";
            public int Qty { get; set; } = 1;
            public int Legs { get; set; } = 1;                 // legs per bar (closed ties / U bars: 2)

            public BarSet() { }
            public BarSet(string size, int qty = 1, int legs = 1) { Size = size; Qty = qty; Legs = legs; }
            public double Area() => Qty * Legs * Bars[Size].Area;
            public BarSet Clone() => (BarSet)MemberwiseClone();
        }

        /// <summary>Eriksson's auto-design bars (they do not change with the load).</summary>
        static Dictionary<string, BarSet> DefaultBars() => new Dictionary<string, BarSet>
        {
            ["As"] = new BarSet("#5", 1), ["Ash"] = new BarSet("#7", 1), ["Av"] = new BarSet("#5", 1), ["Ah"] = new BarSet("#4", 2, 2),
        };

        public sealed class Options
        {
            public DapEnd Start { get; set; } = new DapEnd();
            public DapEnd End { get; set; } = new DapEnd();
            public double? LoadEccentricity { get; set; } = null;   // reaction to the dap face, in (part of a); null = geometric
            public double NuVu { get; set; } = 0.2;                  // Nu / Vu (PCI: at least 0.2)
            public double BarDiameter { get; set; } = 0.0;           // assumed bar diameter (d, a and Eriksson's development lengths), in
            public double AshCover { get; set; } = 0.0;              // cover to the hanger bars from the dap face, in (part of a)
            public bool ThinWebbed { get; set; } = false;            // limit phi Vn to phi 5 lambda sqrt(f'c) bn d
            public bool ModifyConcreteExtents { get; set; } = false; // remove the dap concrete from the self weight (Eriksson's option)
            public string Design { get; set; } = "provided";         // provided: phi Vn from the bars below; auto: from required Av, Ah (Eriksson)
            /// <summary>Insertion-ordered as Python's dict (As, Ash, Av, Ah).</summary>
            public Dictionary<string, BarSet> Bars { get; set; } = DefaultBars();
            public double PlateThickness { get; set; } = 0.5;        // bearing plate under the nib (d = h - plate - db/2), in
            public double Mu { get; set; } = 0.0;                    // friction coefficient; 0 = monolithic 1.4 lambda
            public int Webs { get; set; } = 0;                       // webs sharing the reaction; 0 = automatic (see the module notes)
            public double Vu { get; set; } = 0.0;                    // override Vu per web, lb (0 = from the analysis)
            public double Nu { get; set; } = 0.0;                    // override Nu per web, lb (0 = Nu/Vu rule)
            public bool Eriksson { get; set; } = false;              // reproduce Eriksson Beam exactly (set for .ebf input)
            public double? Lam { get; set; } = null;                 // lambda of the dap design; None = the member's (Eriksson: its lambda field)

            public Options Clone()
            {
                var o = (Options)MemberwiseClone();
                o.Start = Start.Clone();
                o.End = End.Clone();
                o.Bars = new Dictionary<string, BarSet>();
                foreach (var kv in Bars) o.Bars[kv.Key] = kv.Value.Clone();
                return o;
            }
        }

        // ---------------------------------------------------------------- inputs / JSON

        static PyDict Show(string path) => PyDict.Of("path", path, "truthy", true);

        public static readonly List<PyDict> Fields = BuildFields();
        public static readonly PyDict Defaults = BuildDefaults();

        static List<PyDict> BuildFields()
        {
            var f = new List<PyDict>
            {
                PyDict.Of("key", "start.dapped", "label", "Dap at the start", "type", "bool", "default", true, "group", "Start dap",
                          "help", "Recess at the member start (left end)."),
                PyDict.Of("key", "start.height_in", "label", "Dap height", "unit", "in", "type", "number", "default", 14.0,
                          "group", "Start dap", "help", "Height of the recess from the bottom of the member.", "show_if", Show("start.dapped")),
                PyDict.Of("key", "start.length_in", "label", "Dap length", "unit", "in", "type", "number", "default", 8.0,
                          "group", "Start dap", "help", "Length of the recess from the member end.", "show_if", Show("start.dapped")),
                PyDict.Of("key", "start.deck_held_back", "label", "Deck held back", "type", "bool", "default", false, "group", "Start dap",
                          "help", "Flange / deck stopped short over the nib: nib height loses the flange thickness.",
                          "show_if", Show("start.dapped")),
                PyDict.Of("key", "end.dapped", "label", "Dap at the end", "type", "bool", "default", true, "group", "End dap",
                          "help", "Recess at the member end (right end)."),
                PyDict.Of("key", "end.height_in", "label", "Dap height", "unit", "in", "type", "number", "default", 14.0,
                          "group", "End dap", "help", "Height of the recess from the bottom of the member.", "show_if", Show("end.dapped")),
                PyDict.Of("key", "end.length_in", "label", "Dap length", "unit", "in", "type", "number", "default", 8.0,
                          "group", "End dap", "help", "Length of the recess from the member end.", "show_if", Show("end.dapped")),
                PyDict.Of("key", "end.deck_held_back", "label", "Deck held back", "type", "bool", "default", false, "group", "End dap",
                          "help", "Flange / deck stopped short over the nib: nib height loses the flange thickness.",
                          "show_if", Show("end.dapped")),
                PyDict.Of("key", "design", "label", "phi Vn from", "type", "choice", "default", "provided", "group", "Design",
                          "choices", new List<object?> { new List<object?> { "provided", "Provided Av and Ah bars" },
                                                         new List<object?> { "auto", "Required Av and Ah (Eriksson auto design)" } },
                          "help", "Eriksson's auto design puts the required Av and Ah in the diagonal-tension capacity."),
                PyDict.Of("key", "load_eccentricity_in", "label", "Load eccentricity", "unit", "in", "type", "number", "default", null,
                          "nullable", true, "blank", "geometric", "group", "Design",
                          "help", "Reaction to the dap face (part of the shear span a); blank = dap length - support distance."),
                PyDict.Of("key", "nu_vu", "label", "Axial force ratio Nu/Vu", "unit", "-", "type", "number", "default", 0.2,
                          "group", "Design", "help", "Restraint force, applied to the factored dead reaction (as Eriksson)."),
                PyDict.Of("key", "bar_diameter_in", "label", "Assumed bar diameter", "unit", "in", "type", "number", "default", 0.0,
                          "group", "Design", "help", "Sets d and the shear span (Eriksson); 0 ignores the bar size."),
                PyDict.Of("key", "ash_cover_in", "label", "Hanger bar cover", "unit", "in", "type", "number", "default", 0.0,
                          "group", "Design", "help", "Cover from the dap face to the hanger (Ash) bars; part of the shear span a."),
                PyDict.Of("key", "thin_webbed", "label", "Thin-webbed member", "type", "bool", "default", false, "group", "Design",
                          "help", "Limits phi Vn to phi 5 lambda sqrt(f'c) bn d; no member shear capacity near the dap."),
                PyDict.Of("key", "modify_concrete_extents", "label", "Remove dap concrete from self weight", "type", "bool",
                          "default", false, "group", "Design", "advanced", true,
                          "help", "Lowers the dap reactions by the weight of the recesses (Eriksson's 'modify concrete extents')."),
            };
            foreach (var (k, lab, size, qty, legs, help) in new[]
            {
                ("As", "As (main nib bars)", "#5", 1, 1, "Flexure / direct-shear tension bars."),
                ("Ash", "Ash (hanger)", "#7", 1, 1, "Hanger bars at the re-entrant corner."),
                ("Av", "Av (nib stirrups)", "#5", 1, 1, "Vertical bars in the extended end."),
                ("Ah", "Ah (horizontal)", "#4", 2, 2, "Horizontal bars in the nib."),
            })
            {
                f.Add(PyDict.Of("key", $"bars.{k}.size", "label", $"{lab} size", "type", "choice", "default", size,
                                "choices", BarList.Select(b => (object?)b.Size).ToList(), "group", "Provided bars", "help", help));
                f.Add(PyDict.Of("key", $"bars.{k}.qty", "label", $"{k} quantity", "type", "int", "default", qty, "group", "Provided bars",
                                "help", "Bars per web."));
                f.Add(PyDict.Of("key", $"bars.{k}.legs", "label", $"{k} legs per bar", "type", "int", "default", legs,
                                "group", "Provided bars", "help", "Closed ties / U bars count two legs.", "advanced", k != "Ah"));
            }
            f.AddRange(new[]
            {
                PyDict.Of("key", "plate_thickness_in", "label", "Bearing plate thickness", "unit", "in", "type", "number", "default", 0.5,
                          "group", "Advanced", "advanced", true, "help", "d = h - plate - db/2 (Eriksson: 0.5 in)."),
                PyDict.Of("key", "mu", "label", "Friction coefficient mu", "unit", "-", "type", "number", "default", 0.0,
                          "group", "Advanced", "advanced", true, "help", "0 = monolithic concrete, 1.4 lambda."),
                PyDict.Of("key", "webs", "label", "Webs sharing the reaction", "unit", "-", "type", "int", "default", 0,
                          "group", "Advanced", "advanced", true, "help", "0 = the stem count (Eriksson mode: 2 for every tee)."),
                PyDict.Of("key", "vu_kip", "label", "Vu per web (override)", "unit", "kip", "type", "number", "default", 0.0,
                          "group", "Advanced", "advanced", true, "help", "0 = largest factored reaction from the analysis."),
                PyDict.Of("key", "nu_kip", "label", "Nu per web (override)", "unit", "kip", "type", "number", "default", 0.0,
                          "group", "Advanced", "advanced", true, "help", "0 = Nu/Vu times the factored dead reaction."),
                PyDict.Of("key", "eriksson", "label", "Match Eriksson Beam exactly", "type", "bool", "default", false,
                          "group", "Advanced", "advanced", true,
                          "help", "Eriksson's rules: reaction / 2 on any tee, a without the nib length, required Av/Ah in phi Vn."),
            });
            return f;
        }

        static PyDict BuildDefaults()
        {
            var d = new PyDict();
            foreach (var f in Fields) d[f.S("key")] = f["default"];
            return d;
        }

        /// <summary>Value at a dotted key of d; missing or None -> the FIELDS default.</summary>
        static object? GetPath(PyDict d, string key)
        {
            object? cur = d;
            foreach (var part in key.Split('.'))
            {
                if (!(cur is PyDict cd) || cd.Get(part) == null)
                    return Defaults.Get(key);
                cur = cd[part];
            }
            return cur;
        }

        public static PyDict ToDict(Options opts)
        {
            PyDict E(DapEnd x) => PyDict.Of("dapped", x.Dapped, "height_in", x.Height, "length_in", x.Length,
                                            "deck_held_back", x.DeckHeldBack);
            var bars = new PyDict();
            foreach (var kv in opts.Bars)
                bars[kv.Key] = PyDict.Of("size", kv.Value.Size, "qty", kv.Value.Qty, "legs", kv.Value.Legs);
            var outd = PyDict.Of("start", E(opts.Start), "end", E(opts.End),
                             "design", opts.Design, "load_eccentricity_in", opts.LoadEccentricity, "nu_vu", opts.NuVu,
                             "bar_diameter_in", opts.BarDiameter, "ash_cover_in", opts.AshCover,
                             "thin_webbed", opts.ThinWebbed, "modify_concrete_extents", opts.ModifyConcreteExtents,
                             "bars", bars,
                             "plate_thickness_in", opts.PlateThickness, "mu", opts.Mu, "webs", opts.Webs,
                             "vu_kip", opts.Vu / 1000.0, "nu_kip", opts.Nu / 1000.0, "eriksson", opts.Eriksson);
            if (opts.Lam != null) outd["lambda"] = opts.Lam.Value;
            return outd;
        }

        /// <summary>Missing or null keys take the FIELDS defaults (as the GUI does); unknown values raise ValueError.</summary>
        public static Options FromDict(object? input)
        {
            var d = input as PyDict ?? new PyDict();
            object? G(string k) => GetPath(d, k);
            var bars = new Dictionary<string, BarSet>();
            foreach (var k in new[] { "As", "Ash", "Av", "Ah" })
            {
                var size = G($"bars.{k}.size");
                if (!(size is string ss && Bars.ContainsKey(ss)))
                    throw new PyValueError($"dap: unknown bar size {Py.Repr(size)} for {k} (use one of {string.Join(", ", BarList.Select(b => b.Size))})");
                int qty = (int)Py.ToInt(G($"bars.{k}.qty")), legs = (int)Py.ToInt(G($"bars.{k}.legs"));
                if (qty < 0 || legs < 1)
                    throw new PyValueError($"dap: {k} quantity must be >= 0 and legs >= 1");
                bars[k] = new BarSet(ss, qty, legs);
            }
            bool eriksson = Py.Truthy(G("eriksson"));
            var dv = d.Get("design");
            object design = Py.Truthy(dv) ? dv! : (eriksson ? "auto" : "provided");
            if (!(design is string ds && (ds == "auto" || ds == "provided")))
                throw new PyValueError("dap: design must be 'auto' or 'provided'");
            var ecc = d.Get("load_eccentricity_in");
            DapEnd End(string s) => new DapEnd(Py.Truthy(G($"{s}.dapped")), Py.ToDouble(G($"{s}.height_in")),
                                               Py.ToDouble(G($"{s}.length_in")), Py.Truthy(G($"{s}.deck_held_back")));
            var start = End("start");
            var end = End("end");
            return new Options
            {
                Start = start, End = end,
                LoadEccentricity = ecc == null ? (double?)null : Py.ToDouble(ecc),
                NuVu = Py.ToDouble(G("nu_vu")), BarDiameter = Py.ToDouble(G("bar_diameter_in")),
                AshCover = Py.ToDouble(G("ash_cover_in")), ThinWebbed = Py.Truthy(G("thin_webbed")),
                ModifyConcreteExtents = Py.Truthy(G("modify_concrete_extents")), Design = ds, Bars = bars,
                PlateThickness = Py.ToDouble(G("plate_thickness_in")), Mu = Py.ToDouble(G("mu")), Webs = (int)Py.ToInt(G("webs")),
                Vu = Py.ToDouble(G("vu_kip")) * 1000.0, Nu = Py.ToDouble(G("nu_kip")) * 1000.0, Eriksson = eriksson,
                Lam = d.Get("lambda") == null ? (double?)null : Py.ToDouble(d["lambda"]),
            };
        }

        /// <summary>Eriksson StructuralModel.Dap (DapInformation) -> Options in Eriksson mode, null when no end is dapped.</summary>
        public static Options? FromEbf(PyDict p, DoubleTee member)
        {
            var d = CheckUtil.Sub(CheckUtil.Sub(p, "StructuralModel"), "Dap");

            DapEnd End(object? eo)
            {
                var e = Py.Truthy(eo) && eo is PyDict pd ? pd : new PyDict();
                return new DapEnd(Py.Truthy(CheckUtil.Get(e, "DapEnd", false)), CheckUtil.FloatOr(CheckUtil.Get(e, "Height", 0.0), 0.0),
                                  CheckUtil.FloatOr(CheckUtil.Get(e, "Length", 0.0), 0.0), Py.Truthy(CheckUtil.Get(e, "DeckHeldback", false)));
            }
            DapEnd s = End(d.Get("StartDap")), e2 = End(d.Get("EndDap"));
            if (!(s.Dapped || e2.Dapped))
                return null;
            if (Py.Truthy(d.Get("ModifyConcreteExtents")))
                member.Warnings.Add("dapped ends: 'modify concrete extents' is applied to the dap reactions only; the "
                                    + "member analysis keeps the full section and strands at the daps (Eriksson cuts them)");
            if ((CheckUtil.Kind(member.Shape) ?? "") == "single tee")
                member.Warnings.Add("dapped ends: Eriksson designs a single-tee dap for half the reaction (as on a "
                                    + "double tee); set extras.dap.webs = 1 or eriksson = false for the whole reaction");
            // Eriksson's dap takes lambda from the precast's lambda field (UserDefinedLambda / CalculatedLambda), not
            // from the concrete type the member analysis uses (probed, README item 23)
            var pre = CheckUtil.Sub(CheckUtil.Sub(CheckUtil.Sub(p, "DesignCriteria"), "Concrete"), "Precast");
            double lam = EbfImport.FieldLambda(pre);
            return new Options
            {
                Start = s, End = e2, LoadEccentricity = CheckUtil.FloatOr(CheckUtil.Get(d, "LoadEccentricity", 0.0), 0.0),
                NuVu = Py.ToDouble(CheckUtil.Get(d, "NuVu", 0.2)), BarDiameter = CheckUtil.FloatOr(CheckUtil.Get(d, "AssumedBarDiameter", 0.0), 0.0),
                AshCover = CheckUtil.FloatOr(CheckUtil.Get(d, "AshCover", 0.0), 0.0), ThinWebbed = Py.Truthy(CheckUtil.Get(d, "ThinWebbedMember", false)),
                ModifyConcreteExtents = Py.Truthy(CheckUtil.Get(d, "ModifyConcreteExtents", false)), Design = "auto",
                Eriksson = true, Lam = lam == member.Concrete.LightweightLambda ? (double?)null : lam,
            };
        }

        // ---------------------------------------------------------------- section data at the dap

        public static bool Applies(object? shape)
        {
            var k = CheckUtil.Kind(shape);
            return k != null && AppliesTo.Contains(k);
        }

        /// <summary>(precast height, deck/flange thickness, web height below the flange, web width at its top, at its
        /// bottom) as Eriksson takes them for the dap.</summary>
        public static (double H, double Deck, double Hw, double BTop, double BBot) WebGeometry(object shape, Geometry geom)
        {
            double H = geom.Ymax - geom.Ymin;
            var kind = CheckUtil.Kind(shape);
            if (kind != null && TeeKinds.Contains(kind))
            {
                var t = (DoubleTeeShape)shape;
                return (H, t.FlangeThickness, t.StemHeight, t.StemTopWidth, t.StemBottomWidth);
            }
            if (kind == "inverted tee" || kind == "L beam")
            {
                var l = (LedgerShape)shape;
                return (H, 0.0, H, l.StemWidth, l.StemWidth);
            }
            if (kind == "spandrel")
            {
                var sp = (SpandrelShape)shape;
                return (H, 0.0, H, sp.StemThickness, sp.StemThickness);
            }
            throw new PyValueError($"dapped ends are not available for a {Py.Str(kind)} section");
        }

        /// <summary>(nib depth h, depth d to the As bars) of one dapped end.</summary>
        public static (double H, double D) Nib((double H, double Deck, double Hw, double BTop, double BBot) geo, DapEnd e, Options opts)
        {
            double H = geo.H, deck = geo.Deck;
            double h = H - e.Height - (e.DeckHeldBack ? deck : 0.0);
            return (h, h - opts.PlateThickness - opts.BarDiameter / 2.0);
        }

        /// <summary>Raise ValueError for dap geometry that cannot be designed (called before the analysis).</summary>
        public static void Validate(DoubleTee member, Options opts)
        {
            if (!Applies(member.Shape))
                return;
            var geo = WebGeometry(member.Shape, CheckUtil.ShapeGeometry(member.Shape));
            if (opts.NuVu < 0)
                throw new PyValueError("dap: Nu/Vu must be >= 0");
            foreach (var (side, e) in new[] { ("start", opts.Start), ("end", opts.End) })
            {
                if (!e.Dapped)
                    continue;
                if (e.Height <= 0)
                    throw new PyValueError($"dap at the {side}: dap height must be > 0 in");
                if (e.Length <= 0)
                    throw new PyValueError($"dap at the {side}: dap length must be > 0 in");
                if (e.Length > member.Length / 2.0)
                    throw new PyValueError($"dap at the {side}: dap length {Py.F(e.Length, "g")} in exceeds half the member length");
                var (h, d) = Nib(geo, e, opts);
                if (h <= 0 || d <= 0 || e.Height >= geo.Hw - 1e-9)   // also must leave web below the flange
                    throw new PyValueError($"dap at the {side}: dap height {Py.F(e.Height, "g")} in leaves no nib (h = {Py.F(h, "g")} in, "
                                           + $"d = {Py.F(d, "g")} in on a {Py.F(geo.H, "g")} in deep section; the dap must stay below the "
                                           + $"{Py.F(geo.Hw, "g")} in web)");
            }
        }

        public static void Prepare(DoubleTee member, Options opts) => Validate(member, opts);

        /// <summary>Upper limit of the effective friction coefficient (PCI Table 5.3.6.1 as Eriksson applies it).</summary>
        public static double MueCap(double mu, double lam)
        {
            double r = mu / lam;
            if (r >= 1.4 - 1e-12)
                return 3.4;
            if (r <= 1.0 + 1e-12)
                return 2.9;
            return 3.4 - (1.4 - r) * 5.0 / 24.0;
        }

        /// <summary>ACI 318-14 25.4.3.1 hooked bar: max(0.02 fy db / (lambda sqrt f'c), 8 db, 6 in).</summary>
        public static double HookLdh(double db, double fy, double fc, double lam)
        {
            return Py.Max(0.02 * fy * db / (lam * Math.Sqrt(fc)), 8.0 * db, 6.0);
        }

        /// <summary>ACI 318-14 25.4.2 straight bar in tension as Eriksson does it for the dap As bars (top bar
        /// psi_t = 1.3): the lesser of the simplified (Table 25.4.2.2) and general (25.4.2.3, cb = 0.5 + db/2,
        /// Ktr = 0) lengths, at least 12 in.</summary>
        public static double StraightLd(double db, double fy, double fc, double lam, double cover = Cover)
        {
            if (db <= 0)
                return 12.0;
            double psiT = 1.3;
            bool small = db <= 0.75 + 1e-9;                     // #6 and smaller
            double c = small ? (1 / 25.0) : (1 / 20.0);
            if (db > cover + 1e-9)                              // "other cases" row: cover less than db
                c *= 1.5;
            double ldS = c * fy * psiT / (lam * Math.Sqrt(fc)) * db;
            double psiS = small ? 0.8 : 1.0;
            double conf = CheckUtil.Min((0.5 + db / 2.0) / db, 2.5);
            double ldG = 3.0 / 40.0 * fy * psiT * psiS / (lam * Math.Sqrt(fc) * conf) * db;
            return CheckUtil.Max(CheckUtil.Min(ldS, ldG), 12.0);
        }

        /// <summary>ACI 318-14 Table 22.9.4.4 upper limit on Vn for shear friction: normalweight concrete placed
        /// monolithically: min(0.2 f'c, 480 + 0.08 f'c, 1600) Ac; other cases (lightweight): min(0.2 f'c, 800) Ac.</summary>
        public static double ShearFrictionLimit(double fc, double lam, double Acr)
        {
            if (lam >= 1.0 - 1e-9)
                return Py.Min(0.2 * fc, 480.0 + 0.08 * fc, 1600.0) * Acr;
            return CheckUtil.Min(0.2 * fc, 800.0) * Acr;
        }

        // ---------------------------------------------------------------- analysis

        /// <summary>Largest factored reaction and largest factored dead reaction at each support over the included
        /// strength combinations, whole member: {"start": (R, Rdead), "end": (R, Rdead)}.</summary>
        public static Dictionary<string, (double Total, double Dead)> Reactions(DoubleTeeSolver solver, Options opts)
        {
            var beam = solver.BeamFor("inplace");
            var cases = new List<string> { "SW", "Dt", "Dnc", "Dc" };
            cases.AddRange(solver.LiveCases);
            var loads = new Dictionary<string, Loading>();
            foreach (var k in cases) loads[k] = solver.CaseLoading(k);
            if (opts.ModifyConcreteExtents)
            {
                // Eriksson removes the recess concrete (the whole section below the dap height) from the self weight
                var dt = solver.Dt;
                var notch = new Loading();
                foreach (var (e, x) in new (DapEnd, Func<double, double>)[]
                         { (opts.Start, ln => ln / 2.0), (opts.End, ln => solver.L - ln / 2.0) })
                {
                    if (e.Dapped && e.Height > 0 && e.Length > 0)
                    {
                        double area = solver.Geom.Band(solver.Geom.Ymin, solver.Geom.Ymin + e.Height).Item1;
                        double w = area * e.Length * dt.Concrete.UnitWeight / 1728.0 * dt.SelfWeightMultiplier;
                        notch.AddPoint(x(e.Length), -w);
                    }
                }
                loads["SW"] = loads["SW"] + notch;
            }
            var R = new Dictionary<string, (double, double)>();
            foreach (var k in cases) R[k] = beam.Reactions(loads[k]);
            var output = new Dictionary<string, (double, double)>();
            var sides = new[] { "start", "end" };
            for (int i = 0; i < sides.Length; i++)
            {
                double tot = double.NegativeInfinity, dead = double.NegativeInfinity;
                foreach (var cb in solver.Combos("strength"))
                {
                    double s = 0.0;
                    foreach (var k in cases) s += solver.ComboFactor(cb, k) * CheckUtil.Item(R[k], i);
                    tot = CheckUtil.Max(tot, s);
                    double sd = 0.0;
                    foreach (var k in solver.DeadCases) sd += solver.ComboFactor(cb, k) * CheckUtil.Item(R[k], i);
                    dead = CheckUtil.Max(dead, sd);
                }
                output[sides[i]] = (tot, dead);
            }
            return output;
        }

        /// <summary>All dapped-end quantities for one end (lb, in, psi). support = distance of the support (reaction)
        /// from the member end, in.</summary>
        public static PyDict DesignEnd(DapEnd e, Options opts, double Vu, double Nu,
                                       (double H, double Deck, double Hw, double BTop, double BBot) geo,
                                       double fc, double fy, double lam, double support = 0.0)
        {
            double Hw = geo.Hw, bTop = geo.BTop, bBot = geo.BBot;
            double db = opts.BarDiameter;
            double r = db / 2.0;
            double hr = e.Height;
            var (h, ds) = Nib(geo, e, opts);
            double bn = bTop - (bTop - bBot) * (Hw - hr) / (2.0 * Hw);       // mean web width above the dap
            // PCI Table 5.3.6.1: mu = 1.4 lambda (monolithic); Eriksson keeps mu = 1.4 and applies lambda once,
            // in mu_e (probed: its Mu is 1.4 and mu_e scales with lambda, not lambda^2; README item 23)
            double mu = opts.Mu > 0 ? opts.Mu : (opts.Eriksson ? 1.4 : 1.4 * lam);
            // development: lambda = 0.75 for lightweight concrete (ACI 318-14 25.4.2.4 / 25.4.3.2; Eriksson the same)
            double lamDev = lam >= 1.0 - 1e-12 ? 1.0 : 0.75;
            double sq = Math.Sqrt(fc);
            double phi = Phi;
            var warnings = new List<string>();
            // shear span: reaction -> hanger (Ash) centroid
            double eGeo = e.Length - support;                                // reaction to the dap face
            if (eGeo < 0)
                warnings.Add($"support {Py.F(support, "g")} in from the end is beyond the {Py.F(e.Length, "g")} in dap: the reaction is "
                             + "not under the extended end (dap design does not apply as modelled)");
            double ecc;
            if (opts.LoadEccentricity == null)
                ecc = CheckUtil.Max(eGeo, 0.0);
            else
                ecc = opts.LoadEccentricity.Value;
            double a = ecc + opts.AshCover + r;
            double aGeo = CheckUtil.Max(eGeo, 0.0) + opts.AshCover + r;
            if (a <= 1e-9)
                warnings.Add("shear span a = 0: the nib flexure check carries the axial force only (Eriksson's default; "
                             + "give the load eccentricity from the dap face)");
            else if (a < aGeo - 1e-6)
                warnings.Add($"shear span a = {Py.F(a, ".2f")} in is less than the reaction-to-hanger distance {Py.F(aGeo, ".2f")} in");
            var res = PyDict.Of("Vu", Vu, "Nu", Nu, "height", hr, "length", e.Length, "deck_held_back", e.DeckHeldBack,
                                "h", h, "d", ds, "bn", bn, "a", a, "a_geometric", aGeo, "support", support, "phi", phi, "fc", fc,
                                "fy", fy, "lambda", lam, "mu", mu, "warnings", warnings);
            var bars = opts.Bars;
            var prov = new Dictionary<string, double>();
            foreach (var kv in bars) prov[kv.Key] = kv.Value.Area();
            var barsOut = new PyDict();
            foreach (var kv in bars)
                barsOut[kv.Key] = PyDict.Of("size", kv.Value.Size, "qty", kv.Value.Qty, "legs", kv.Value.Legs, "area", prov[kv.Key]);
            res.Update(PyDict.Of("bars", barsOut,
                                 "As_prov", prov["As"], "Ash_prov", prov["Ash"], "Av_prov", prov["Av"], "Ah_prov", prov["Ah"]));
            if (Vu <= 0)
            {
                // uplift / no reaction: nothing for the dap reinforcement to carry downward
                res.Update(PyDict.Of("no_demand", true, "uplift", Vu < 0, "ok", Vu == 0));
                warnings.Add(Vu < 0 ? "uplift at this dap (net upward reaction): the dap is not designed for it"
                                    : "no dap demand (zero reaction)");
                return res;
            }
            // direct shear: shear friction with mu_e, axial An
            double mueRaw = phi * 1000.0 * lam * bn * (Hw - hr) * mu / Vu;
            double cap = MueCap(mu, lam);
            double mue = CheckUtil.Min(mueRaw, cap);
            if (!opts.Eriksson && mue < mu)
                mue = mu;       // mu_e is an increased coefficient; never below the basic mu (ACI shear friction)
            double An = Nu / (phi * fy);
            double Avf = Vu / (phi * fy * mue);
            double AsShear = 2.0 * Avf / 3.0 + An;
            double Ah = 0.5 * (AsShear - An);
            // flexure and axial tension in the nib
            double AsFlex = (Vu * a / ds + Nu * h / ds) / (phi * fy);
            double AsReq = CheckUtil.Max(AsFlex, AsShear);
            // diagonal tension at the re-entrant corner (hanger)
            double Ash = Vu / (phi * fy);
            // diagonal tension in the extended end
            double Vc = 2.0 * lam * sq * bn * ds;
            double Av = CheckUtil.Max(0.0, (Vu / phi - Vc) / (2.0 * fy));
            double phiVn;
            if (opts.Design == "provided")
                phiVn = phi * ((prov["Av"] + prov["Ah"]) * fy + Vc);
            else
                phiVn = phi * ((Av + Ah) * fy + Vc);
            double limit = opts.ThinWebbed ? phi * 5.0 * lam * sq * bn * ds : 0.0;
            if (opts.ThinWebbed)
                phiVn = CheckUtil.Min(phiVn, limit);
            // dt_solver checks (not in Eriksson): shear-friction limit on the nib section, a/d
            double Acr = bn * h;
            double phiVnSfMax = phi * ShearFrictionLimit(fc, lam, Acr);
            double Util(double req, double pv) => pv > 0 ? req / pv : (req > 0 ? 99.0 : 0.0);   // 99 = no bars
            var barLd = new Dictionary<string, double>();
            foreach (var kv in bars)
            {
                if (kv.Key == "As" || kv.Key == "Ah" || kv.Key == "Ash")
                    barLd[kv.Key] = kv.Key == "As" ? StraightLd(Bars[kv.Value.Size].Db, fy, fc, lamDev)
                                                   : HookLdh(Bars[kv.Value.Size].Db, fy, fc, lamDev);
            }
            res.Update(PyDict.Of(
                "no_demand", false, "uplift", false,
                "mue", mue, "mue_uncapped", mueRaw, "mue_cap", cap,
                "An", An, "Avf", Avf, "As_shear", AsShear, "As_flexure", AsFlex, "As_req", AsReq, "Ah_req", Ah,
                "Ash_req", Ash, "Av_req", Av, "Vc_term", Vc, "phiVn", phiVn, "phiVn_limit", limit,
                "Acr", Acr, "phiVn_shear_friction_max", phiVnSfMax, "a_over_d", a / ds,
                "As_crack_location", hr + opts.PlateThickness + r, "Ash_crack_location", opts.AshCover + r,
                // Eriksson's development lengths from the assumed bar diameter; *_bar from the provided bar sizes
                "ld_As", StraightLd(db, fy, fc, lamDev), "ldh_Ah", db > 0 ? HookLdh(db, fy, fc, lamDev) : 6.0,
                "ldh_Ash", db > 0 ? HookLdh(db, fy, fc, lamDev) : 6.0,
                "ld_As_bar", barLd["As"], "ldh_Ah_bar", barLd["Ah"], "ldh_Ash_bar", barLd["Ash"],
                "util_As", Util(AsReq, prov["As"]), "util_Ash", Util(Ash, prov["Ash"]),
                "util_Av", Util(Av, prov["Av"]), "util_Ah", Util(Ah, prov["Ah"]),
                "util_shear", phiVn > 0 ? Vu / phiVn : 99.0,
                "util_shear_friction_max", phiVnSfMax > 0 ? Vu / phiVnSfMax : 99.0));
            if (opts.Design == "auto" && prov["Ah"] < prov["Av"] - 1e-9)
                warnings.Add("auto design: phi Vn uses the required Av and Ah; provide Ah >= Av");
            res["ok"] = new[] { "util_As", "util_Ash", "util_Av", "util_Ah", "util_shear", "util_shear_friction_max" }
                            .All(k => res.D(k) <= 1.0 + 1e-9) && res.D("a_over_d") <= 1.0 + 1e-9;
            return res;
        }

        /// <summary>Nib depth h of one dapped end (precast height - dap height - flange when the deck is held back).</summary>
        public static double NibDepth(object shape, DapEnd e, Options? opts = null)
        {
            var g = WebGeometry(shape, CheckUtil.ShapeGeometry(shape));
            return g.H - e.Height - (e.DeckHeldBack ? g.Deck : 0.0);
        }

        /// <summary>Thin-webbed member: Eriksson credits no member shear capacity (Vc = Vs = 0, Vs required = Vu/phi)
        /// from a dapped end over the dap length + 2 h (h = nib depth), measured from the member end.</summary>
        public static List<(double, double)> NoShearZones(DoubleTeeSolver solver, Options opts)
        {
            if (!opts.ThinWebbed)
                return new List<(double, double)>();
            try
            {
                var output = new List<(double, double)>();
                if (opts.Start.Dapped)
                    output.Add((-1e-9, opts.Start.Length + 2.0 * NibDepth(solver.Dt.Shape, opts.Start)));
                if (opts.End.Dapped)
                    output.Add((solver.L - opts.End.Length - 2.0 * NibDepth(solver.Dt.Shape, opts.End), solver.L + 1e-9));
                return output;
            }
            catch (Exception ex) when (ex is PyValueError || ex is PyAttributeError || ex is InvalidCastException
                                       || ex is NullReferenceException)
            {
                // section the dap does not apply to (e.g. cast-flat helper)
                return new List<(double, double)>();
            }
        }

        public static int WebsFor(object shape, Options opts)
        {
            if (opts.Webs > 0)
                return opts.Webs;
            var kind = CheckUtil.Kind(shape);
            if (kind != null && TeeKinds.Contains(kind))
            {
                int sc = shape is DoubleTeeShape t ? t.StemCount : 1;
                return opts.Eriksson ? 2 : Math.Max(1, sc != 0 ? sc : 1);
            }
            return 1;
        }

        public static PyDict Run(DoubleTeeSolver solver, PyDict res, Options opts)
        {
            var dt = solver.Dt;
            if (!Applies(dt.Shape))
                return PyDict.Of("webs", 0, "ends", new PyDict(), "ok", true, "no_shear_zones", new List<(double, double)>(),
                                 "warnings", new List<string> { $"dapped ends do not apply to a {Py.Str(CheckUtil.Kind(dt.Shape))} section: check skipped" });
            var geo = WebGeometry(dt.Shape, solver.Geom);
            int n = WebsFor(dt.Shape, opts);
            var R = Reactions(solver, opts);
            double fc = dt.Concrete.Fc, fy = dt.RebarSteel.Fy;
            double lam = opts.Lam != null ? opts.Lam.Value : (dt.Concrete.LightweightLambda != 0 ? dt.Concrete.LightweightLambda : 1.0);
            var warnings = new List<string>();
            var ends = new PyDict();
            var output = PyDict.Of("webs", n, "ends", ends, "warnings", warnings, "eriksson", opts.Eriksson, "design", opts.Design);
            if (opts.Eriksson && CheckUtil.Kind(dt.Shape) == "single tee" && opts.Webs == 0)
                warnings.Add("single tee: Eriksson's rule designs the dap for half the reaction");
            var supports = new Dictionary<string, double> { ["start"] = dt.BearingStart, ["end"] = dt.BearingEnd };
            foreach (var (side, e) in new[] { ("start", opts.Start), ("end", opts.End) })
            {
                if (!e.Dapped)
                    continue;
                var (Rt, Rd) = R[side];
                double Vu = opts.Vu > 0 ? opts.Vu : Rt / n;
                double Nu = opts.Nu > 0 ? opts.Nu : opts.NuVu * CheckUtil.Max(Rd, 0.0) / n;
                var r = DesignEnd(e, opts, Vu, Nu, geo, fc, fy, lam, supports[side]);
                ends[side] = r;
                foreach (var w in CheckUtil.Strings(r["warnings"])) warnings.Add($"{side} dap: {w}");
            }
            output["ok"] = ends.Values.All(r => ((PyDict)r!).B("ok"));
            output["no_shear_zones"] = NoShearZones(solver, opts);
            return output;
        }

        // ---------------------------------------------------------------- output

        static string F(PyDict r, string key, string spec) => Py.F(r.D(key), spec);
        static string Fk(PyDict r, string key, string spec) => Py.F(r.D(key) / 1000, spec);

        /// <summary>Rows (CheckRow) with util = required / provided (or Vu / phiVn).</summary>
        public static List<CheckRow> Checks(PyDict output)
        {
            var rows = new List<CheckRow>();
            foreach (var kv in output.Dict("ends"))
            {
                var side = kv.Key;
                var r = (PyDict)kv.Value!;
                var p = $"dap {side}";
                if (r.B("no_demand", false))
                {
                    bool ok = r.B("ok");
                    rows.Add(new CheckRow($"{p}: demand", ok, r.B("uplift") ? "uplift: net upward reaction, dap not designed for it"
                                          : "no dap demand (zero reaction)", ok ? 0.0 : (double?)null));
                    continue;
                }
                bool auto = Equals(CheckUtil.Get(output, "design", "auto"), "auto");
                rows.Add(new CheckRow($"{p}: As (flexure / direct shear)", r.D("util_As") <= 1.0,
                                      $"{F(r, "As_req", ".3f")} / {F(r, "As_prov", ".3f")} in2 (flexure {F(r, "As_flexure", ".3f")}, shear {F(r, "As_shear", ".3f")})",
                                      r.D("util_As")));
                rows.Add(new CheckRow($"{p}: Ah (horizontal)", r.D("util_Ah") <= 1.0, $"{F(r, "Ah_req", ".3f")} / {F(r, "Ah_prov", ".3f")} in2",
                                      r.D("util_Ah")));
                rows.Add(new CheckRow($"{p}: Ash (hanger)", r.D("util_Ash") <= 1.0, $"{F(r, "Ash_req", ".3f")} / {F(r, "Ash_prov", ".3f")} in2",
                                      r.D("util_Ash")));
                rows.Add(new CheckRow($"{p}: Av (extended end)", r.D("util_Av") <= 1.0, $"{F(r, "Av_req", ".3f")} / {F(r, "Av_prov", ".3f")} in2",
                                      r.D("util_Av")));
                rows.Add(new CheckRow($"{p}: diagonal tension phiVn", r.D("util_shear") <= 1.0,
                                      $"Vu {Fk(r, "Vu", ".1f")} / phiVn {Fk(r, "phiVn", ".1f")} kip"
                                      + (auto ? " (uses required Av and Ah, as Eriksson; provide Ah >= Av)" : " (provided Av, Ah)"),
                                      r.D("util_shear")));
                rows.Add(new CheckRow($"{p}: direct shear limit" + NotEriksson, r.D("util_shear_friction_max") <= 1.0,
                                      $"Vu {Fk(r, "Vu", ".1f")} / phi Vn,max {Fk(r, "phiVn_shear_friction_max", ".1f")} kip "
                                      + $"(ACI 318-14 Table 22.9.4.4 on bn h = {F(r, "Acr", ".0f")} in2)", r.D("util_shear_friction_max")));
                rows.Add(new CheckRow($"{p}: shear span a/d <= 1" + NotEriksson, r.D("a_over_d") <= 1.0,
                                      $"a {F(r, "a", ".2f")} / d {F(r, "d", ".2f")} in = {F(r, "a_over_d", ".2f")}", r.D("a_over_d")));
            }
            return rows;
        }

        public static List<string> Report(PyDict output)
        {
            var lines = new List<string>
            {
                $"Per web; reaction shared by {Py.Str(output["webs"])} web(s). phi = {Py.Str(Phi)}. "
                + (Py.Truthy(output.Get("eriksson")) ? "Eriksson Beam mode." : "dt_solver design mode."),
            };
            foreach (var (a, b) in CheckUtil.Pairs(CheckUtil.Get(output, "no_shear_zones", new List<(double, double)>())))
                lines.Add($"Thin-webbed: member shear capacity not credited from x = {Py.F(CheckUtil.Max(a, 0), ".1f")} to {Py.F(b, ".1f")} in "
                          + "(dap length + 2h; Vs required = Vu/phi there).");
            foreach (var w in CheckUtil.Strings(CheckUtil.Get(output, "warnings", new List<string>())))
                lines.Add("WARNING: " + w);
            foreach (var kv in output.Dict("ends"))
            {
                var side = kv.Key;
                var r = (PyDict)kv.Value!;
                lines.Add("");
                lines.Add($"{Title1(side)} dap: {F(r, "height", "g")} in high x {F(r, "length", "g")} in long"
                          + (r.B("deck_held_back") ? " (deck held back)" : ""));
                if (r.B("no_demand", false))
                {
                    lines.Add($"  Vu = {Fk(r, "Vu", ".2f")} kip: " + (r.B("uplift") ? "uplift, dap not designed for it" : "no dap demand"));
                    continue;
                }
                var bs = r.Dict("bars");
                string Bar(string k) => Py.Str(bs.Dict(k)["size"]);
                lines.AddRange(new[]
                {
                    $"  Vu = {Fk(r, "Vu", ".2f")} kip   Nu = {Fk(r, "Nu", ".2f")} kip   a = {F(r, "a", ".3f")} in "
                    + $"(reaction to hanger {F(r, "a_geometric", ".3f")} in)   a/d = {F(r, "a_over_d", ".2f")}",
                    $"  h = {F(r, "h", ".3f")} in   d = {F(r, "d", ".3f")} in   bn = {F(r, "bn", ".3f")} in   f'c = {F(r, "fc", ".0f")} psi   "
                    + $"fy = {F(r, "fy", ".0f")} psi   lambda = {F(r, "lambda", "g")}",
                    $"  mu = {F(r, "mu", ".2f")}   mu_e = {F(r, "mue", ".3f")} (cap {F(r, "mue_cap", ".3f")})",
                    $"  Flexure + axial tension          As  = {F(r, "As_flexure", ".3f")} in2",
                    $"  Direct shear (shear friction)    As  = {F(r, "As_shear", ".3f")} in2  (Avf {F(r, "Avf", ".3f")}, "
                    + $"An {F(r, "An", ".3f")})   Ah = {F(r, "Ah_req", ".3f")} in2",
                    $"  Direct shear limit (ACI Table 22.9.4.4, dt_solver)  phi Vn,max = "
                    + $"{Fk(r, "phiVn_shear_friction_max", ".2f")} kip",
                    $"  Hanger (re-entrant corner)       Ash = {F(r, "Ash_req", ".3f")} in2",
                    $"  Diagonal tension, extended end   Av  = {F(r, "Av_req", ".3f")} in2   phiVn = {Fk(r, "phiVn", ".2f")} kip"
                    + (r.D("phiVn_limit") != 0 ? $" (thin web limit {Fk(r, "phiVn_limit", ".2f")})" : ""),
                    $"  Development (provided bars): As {Bar("As")} ld = {F(r, "ld_As_bar", ".1f")} in, "
                    + $"Ah {Bar("Ah")} ldh = {F(r, "ldh_Ah_bar", ".1f")} in, Ash {Bar("Ash")} ldh = {F(r, "ldh_Ash_bar", ".1f")} in"
                    + $"   (Eriksson, assumed db: {F(r, "ld_As", ".1f")} / {F(r, "ldh_Ah", ".1f")} / {F(r, "ldh_Ash", ".1f")} in)",
                    "  Bars provided: " + string.Join(", ", bs.Select(bk =>
                    {
                        var b = (PyDict)bk.Value!;
                        return $"{bk.Key} {Py.Str(b["qty"])} {Py.Str(b["size"])}" + (b.D("legs") != 1 ? $" x {Py.Str(b["legs"])} legs" : "")
                               + $" ({F(b, "area", ".2f")} in2)";
                    })),
                    $"  Utilization: As {F(r, "util_As", ".2f")}  Ah {F(r, "util_Ah", ".2f")}  Ash {F(r, "util_Ash", ".2f")}  "
                    + $"Av {F(r, "util_Av", ".2f")}  shear {F(r, "util_shear", ".2f")}  direct-shear limit "
                    + $"{F(r, "util_shear_friction_max", ".2f")}  -> {(r.B("ok") ? "OK" : "NOT OK")}",
                });
            }
            return lines;
        }

        /// <summary>str.title() of a one-word side name.</summary>
        static string Title1(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s.Substring(1).ToLowerInvariant();

        // ---------------------------------------------------------------- ICheckModule

        string ICheckModule.Name => Name;
        string ICheckModule.Title => Title;
        string ICheckModule.Intro => Intro;
        string ICheckModule.Doc => Doc;
        IReadOnlyList<string>? ICheckModule.AppliesTo => AppliesTo;
        List<PyDict> ICheckModule.Fields => Fields;
        Type ICheckModule.OptionsType => typeof(Options);
        object? ICheckModule.FromEbf(PyDict p, DoubleTee member) => FromEbf(p, member);
        PyDict ICheckModule.ToDict(object opts) => ToDict((Options)opts);
        object ICheckModule.FromDict(object? d) => FromDict(d);
        PyDict ICheckModule.Run(DoubleTeeSolver solver, PyDict res, object opts) => Run(solver, res, (Options)opts);
        List<CheckRow> ICheckModule.Checks(PyDict output) => Checks(output);
        List<string> ICheckModule.Report(PyDict output) => Report(output);
        bool ICheckModule.HasPrepare => true;
        void ICheckModule.Prepare(DoubleTee member, object opts) => Prepare(member, (Options)opts);
        bool ICheckModule.HasNoShearZones => true;
        List<(double, double)> ICheckModule.NoShearZones(DoubleTeeSolver solver, object opts) => NoShearZones(solver, (Options)opts);
        bool ICheckModule.HasElevation => false;
        List<PyDict>? ICheckModule.Elevation(object opts, DoubleTee member) => null;
    }
}
