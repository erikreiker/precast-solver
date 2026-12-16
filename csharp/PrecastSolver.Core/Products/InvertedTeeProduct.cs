// Port of dt_solver/products/inverted_tee.py.
// Inverted tee girder (T-girder): a stem on a wider bottom flange with ledges both sides carrying
// tees or slabs; loads from the ledges are eccentric (torsion), topping usually on a haunch.
//
//     var m = ProductRegistry.Get("inverted_tee").New(PyDict.Of("length_ft", 40.0, "depth_in", 40.0, "flange_width_in", 40.0,
//                 "stem_width_in", 24.0, "ledge_in", 12.0, "ledge_D_plf", 2760.0, "ledge_L_plf", 1180.0));
using System;
using System.Collections.Generic;
using System.Linq;
using static PrecastSolver.Products.ProductBase;

namespace PrecastSolver.Products
{
    /// <summary>Shared by the inverted tee and the L beam (shapes.LedgerShape).</summary>
    public abstract class Girder : Product
    {
        public virtual string[] LedgeSides => new[] { "left", "right" };
        /// <summary>sign of the eccentricity of a load on each ledge</summary>
        public virtual PyDict LedgeSign => PyDict.Of("left", -1L, "right", 1L);
        public virtual string EccHelp => "+ = right ledge, − = left ledge";
        public override string[] HighlightKeys => new[] { "flexure", "shear", "torsion", "dap", "bearing", "service", "camber", "release" };

        public PyDict LedgeWidget() =>
            Widget("ledge_load", "Add a ledge load",
                   "Reaction line of the members on the ledge (tees, hollow core). The eccentricity is computed " +
                   "from the stem face distance.",
                   PyDict.Of("sides", new List<object?>(LedgeSides), "sign", LedgeSign,
                             "stem_width_path", "section.stem_width",
                             "ledge_path", "section.flange_width", "default_offset_in", 4.0));

        public override PyDict? LedgeInfo()
        {
            var sign = LedgeSign;
            return PyDict.Of("sides", new List<object?>(LedgeSides), "sign", sign, "stem_width_path", "section.stem_width",
                             "default_offset_in", 4.0, "ecc_help", EccHelp, "origin", "stem",
                             "positive", (sign.Get("right") is object r && Py.IsNumber(r) && Py.ToDouble(r) == 1) ? "right" : "ledge");
        }

        public override PyDict LoadsForm() =>
            Section("loads", "Loads", "Self weight and topping are added automatically. Loads on the ledges carry " +
                    $"an eccentricity from the stem centre line ({EccHelp}), which produces torsion.", L(
                PyDict.Of("type", "subhead", "text", "Ledge and line loads"),
                LineLoadTable("Line loads (ledge and top)", "Each row: a load over a range in plf. Rows with an " +
                              "eccentricity are ledge loads; 0 = on the top of the stem.",
                              eccHelp: $"From the stem centre line: {EccHelp}; 0 = on the stem."),
                LedgeWidget(),
                PyDict.Of("type", "subhead", "text", "Concentrated loads"),
                PointLoadTable("Point loads", "Concentrated loads in kip, e.g. tee stem reactions on the ledge " +
                               "(give the eccentricity)."),
                MomentTable(),
                Note("Ledge loads are used for flexure, shear and torsion of the girder. Ledge reinforcement design (hanger, " +
                     "ledge flexure, punching shear) is not part of this program; design it separately."),
                Boolean("pattern_live", "Pattern live load (span and overhangs, and each ledge, loaded separately)", "", "advanced", true)),
                "keywords", L("load"));

        public override List<PyDict> Sections() => new List<PyDict>
        {
            MemberSection(), SectionForm(),
            ToppingSection(haunch: true, intro: "Cast-in-place slab over the girder, usually on a haunch (build-up) " +
                           "above the stem. 0 = untopped."),
            MaterialsSection(),
            StrandsSection("Strands in the bottom flange and stem; top strands control release tension. " +
                           "x from the left edge of the flange, y from the bottom.", patternModes: new[] { "grid" },
                           primaryWidget: Widget("girder_rows", "Strand rows",
                                                 "One line per height: number of strands, their x range, size and debonding."),
                           tableAdvanced: true),
            ReinforcementSection(intro: "Top bars for release tension, stirrups for shear and torsion. Ledge " +
                                 "reinforcement (hanger, ledge flexure, punching) is not designed by this program."),
            LoadsForm(), HandlingSection(), CriteriaSection()
        };

        public override List<PyDict> Validate(PyDict model)
        {
            var out_ = new List<PyDict>();
            var sec = DictOf(model, "section");
            var lines = RowsAt(model, "loads.lines");
            var pts = RowsAt(model, "loads.points");
            if (!lines.Any(ln => Py.Truthy(ln.Get("ecc_in"))) && !pts.Any(p => Py.Truthy(p.Get("ecc_in"))))
                out_.Add(Msg("loads.lines", "warning", "no eccentric (ledge) loads: the girder torsion check is not exercised"));
            var t = DictOf(model, "topping");
            if (Or(t.Get("thickness_in"), 0) > 0 && Or(t.Get("haunch_width_in"), 0) > Or(sec.Get("stem_width"), 0) + 1e-6)
                out_.Add(Msg("topping.haunch_width_in", "warning", "haunch wider than the stem"));
            var proj = LedgeProjection(sec);
            if (proj.HasValue && 0 < proj.Value && proj.Value < 4)
                out_.Add(Msg("section.flange_width", "warning",
                             $"ledge projection {Py.F(proj.Value, "g")} in is short for bearing (6 in or more is usual)"));
            return out_;
        }

        /// <summary>(flange width − stem width) / number of ledges; None when a key is missing or not a number.</summary>
        public double? LedgeProjection(PyDict sec)
        {
            if (!sec.Has("flange_width") || !sec.Has("stem_width")) return null;   // KeyError
            var fw = sec["flange_width"]; var sw = sec["stem_width"];
            if (!(Py.IsNumber(fw) || fw is bool) || !(Py.IsNumber(sw) || sw is bool)) return null;   // TypeError
            return (Py.ToDouble(fw) - Py.ToDouble(sw)) / (LedgeSides.Length == 2 ? 2 : 1);
        }

        protected static readonly string[] GirderArgs =
        {
            "length_ft", "name", "depth_in", "flange_width_in", "stem_width_in", "ledge_in", "topping_in", "haunch_in",
            "strand_rows", "strand_diameter_in", "pull", "fc_psi", "fci_psi", "sdl_plf", "live_plf", "ledge_D_plf",
            "ledge_Dnc_plf", "ledge_L_plf", "ledge_offset_in", "overrides"
        };

        protected PyDict GirderNew(PyDict m, NewArgs a)
        {
            var sec = m.Dict("section");
            foreach (var (k, v) in new[] { ("flange_width", a["flange_width_in"]), ("stem_width", a["stem_width_in"]) })
                if (v != null) sec[k] = Py.ToDouble(v);
            if (a["ledge_in"] != null)
            {
                sec["flange_left_thickness"] = Py.ToDouble(a["ledge_in"]);
                sec["flange_right_thickness"] = Py.ToDouble(a["ledge_in"]);
            }
            if (a["depth_in"] != null)
                sec["stem_height"] = Py.ToDouble(a["depth_in"]) - Math.Max(Py.ToDouble(sec["flange_left_thickness"]), Py.ToDouble(sec["flange_right_thickness"]));
            if (a["topping_in"] != null) ((PyDict)m.SetDefault("topping", new PyDict())!)["thickness_in"] = Py.ToDouble(a["topping_in"]);
            if (a["haunch_in"] != null) ((PyDict)m.SetDefault("topping", new PyDict())!)["haunch_in"] = Py.ToDouble(a["haunch_in"]);
            if (m.Get("topping") is PyDict top && top.Count > 0 && Py.Truthy(top.Get("haunch_width_in")))
                top["haunch_width_in"] = sec["stem_width"];
            double dia = Py.Truthy(a["strand_diameter_in"]) ? Py.ToDouble(a["strand_diameter_in"]) : 0.5;
            var pull = a["pull"];
            var strands = m.Dict("strands");
            var p = pull != null ? pull : strands.Get("pull", 0.70);
            if (a["strand_rows"] != null)
            {
                var out_ = new List<object?>();
                var area = StrandArea(dia);
                foreach (var r in ProductInterop.Rows(a["strand_rows"]))
                {
                    var xs = Spread(Py.ToDouble(r.Get("x_left_in", 2.0)), Py.ToDouble(r.Get("x_right_in", Py.ToDouble(sec["flange_width"]) - 2.0)),
                                    (int)Py.ToInt(r.Get("count", 1L)));
                    foreach (var x in xs)
                        out_.Add(PyDict.Of("x_in", Py.Round(x, 4), "y_in", r["y_in"], "area_in2", r.Get("area_in2", area), "diameter_in", dia,
                                           "pull", r.Get("pull", p), "debond_start_in", r.Get("debond_in", 0.0),
                                           "debond_end_in", r.Get("debond_in", 0.0)));
                }
                strands["list"] = out_;
            }
            if (pull != null) strands["pull"] = pull;
            var Lft = m["length_ft"];
            object? sdl = a["sdl_plf"], live = a["live_plf"], lD = a["ledge_D_plf"], lDnc = a["ledge_Dnc_plf"], lL = a["ledge_L_plf"];
            if (new[] { sdl, live, lD, lDnc, lL }.Any(v => v != null))
            {
                var lines = new List<object?>();
                if (Py.Truthy(sdl) || Py.Truthy(live))
                    lines.Add(PyDict.Of("start_ft", 0.0, "end_ft", Lft, "ecc_in", 0.0, "D_plf", Py.Truthy(sdl) ? sdl : 0.0,
                                        "L_plf", Py.Truthy(live) ? live : 0.0));
                if (Py.Truthy(lD) || Py.Truthy(lDnc) || Py.Truthy(lL))
                {
                    double off = a["ledge_offset_in"] != null ? Py.ToDouble(a["ledge_offset_in"])
                               : Math.Min(4.0, Or(LedgeProjection(sec), 8) / 2);
                    double e = Py.ToDouble(sec["stem_width"]) / 2 + off;
                    foreach (var side in LedgeSides)
                    {
                        var row = PyDict.Of("start_ft", 0.0, "end_ft", Lft, "ecc_in", e * Py.ToDouble(LedgeSign[side]));
                        foreach (var (c, v) in new[] { ("D", lD), ("Dnc", lDnc), ("L", lL) })
                            if (Py.Truthy(v)) row[c + "_plf"] = Py.ToDouble(v);
                        lines.Add(row);
                    }
                }
                m.Dict("loads")["lines"] = lines;
            }
            return m;
        }
    }

    public sealed class InvertedTeeProduct : Girder
    {
        /// <summary>inverted_tee.PRODUCT</summary>
        public static readonly InvertedTeeProduct Instance = new InvertedTeeProduct();

        protected override Dictionary<string, PyDict> CheckDefaultsTable => new Dictionary<string, PyDict>
        {
            ["bearing"] = PyDict.Of("start.width_in", 20.0, "end.width_in", 20.0),
            ["dap"] = PyDict.Of("bars.As.size", "#9", "bars.As.qty", 4L, "bars.As.legs", 1L, "bars.Ash.size", "#10", "bars.Ash.qty", 6L,
                                "bars.Ash.legs", 1L, "bars.Av.size", "#8", "bars.Av.qty", 2L, "bars.Av.legs", 2L, "bars.Ah.size", "#7",
                                "bars.Ah.qty", 2L, "bars.Ah.legs", 2L),
        };
        public override string Key => "inverted_tee";
        public override string Title => "T-girder (inverted tee)";
        public override string Short => "Ledges both sides carrying tees or slabs; ledge loads, torsion, haunch and topping.";
        public override string[] Kinds => new[] { "inverted tee" };
        public override string Sample => "Inverted tee girder 50ft.json";
        public override bool Primary => true;
        public override string Icon =>
            "<path d=\"M8 56H112V40H76V6H44V40H8Z\" fill=\"currentColor\" fill-opacity=\".18\" stroke=\"currentColor\" " +
            "stroke-width=\"2\" stroke-linejoin=\"round\"/><g fill=\"currentColor\"><circle cx=\"20\" cy=\"50\" r=\"2\"/>" +
            "<circle cx=\"40\" cy=\"50\" r=\"2\"/><circle cx=\"60\" cy=\"50\" r=\"2\"/><circle cx=\"80\" cy=\"50\" r=\"2\"/>" +
            "<circle cx=\"100\" cy=\"50\" r=\"2\"/></g><path d=\"M18 36v-8M102 36v-8\" stroke=\"currentColor\" stroke-width=\"2\"/>" +
            "<path d=\"M14 32l4 4 4-4M98 32l4 4 4-4\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\"/>";
        protected override string PyClassName => "InvertedTee";

        public override PyDict SectionForm() =>
            Section("section", "Cross-section", "Stem (web) centred on a wider bottom flange; the parts of the " +
                    "flange beside the stem are the ledges.", L(
                Num("section.flange_width", "Bottom flange width (overall)", "in", "Stem width + both ledge projections.",
                    "min", 1L),
                Num("section.stem_width", "Stem width", "in", "", "min", 1L),
                Num("section.flange_left_thickness", "Left ledge depth", "in", "", "min", 0L),
                Num("section.flange_right_thickness", "Right ledge depth", "in", "", "min", 0L),
                Num("section.stem_height", "Stem height above the ledges", "in",
                    "Total depth = ledge depth + stem height.", "min", 1L),
                Num("section.stem_from_right", "Stem offset from the right edge", "in",
                    "Blank = centred (equal ledges).", "nullable", true, "blank", "centred", "advanced", true),
                Note("Ledge projection = (flange width − stem width) / 2 when centred.", "dynamic", "ledge_projection")),
                "keywords", L("ledge", "flange", "stem", "section"));

        /// <summary>New inverted tee. strand_rows: [{"y_in", "count", "x_left_in", "x_right_in", "debond_in"}];
        /// ledge_*_plf: load on EACH ledge (plf) at ledge_offset_in from the stem face; sdl/live_plf on the top.</summary>
        public override PyDict New(PyDict? kw = null)
        {
            var a = CheckArgs(kw, GirderArgs);
            var m = Template();
            Common(m, a["length_ft"], a["name"], a["fc_psi"], a["fci_psi"]);
            GirderNew(m, a);
            return Finish(m, a["overrides"] as PyDict);
        }
    }
}
