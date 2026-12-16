// Port of dt_solver/products/spandrel.py.
// Spandrel: a deep wall with a bottom ledge carrying tee stems at the edge of a parking deck. Cast
// flat (release and stripping checked lying on the outer face, as Eriksson), loaded by eccentric tee
// reactions on the ledge (torsion).
//
//     var m = ProductRegistry.Get("spandrel").New(PyDict.Of("length_ft", 30.0, "height_in", 90.0, "wall_in", 8.0,
//                 "tee_spacing_ft", 5.0, "tee_D_k", 15.0, "tee_L_k", 27.9));
using System.Collections.Generic;
using System.Linq;
using static PrecastSolver.Products.ProductBase;

namespace PrecastSolver.Products
{
    public sealed class SpandrelProduct : Product
    {
        /// <summary>spandrel.PRODUCT</summary>
        public static readonly SpandrelProduct Instance = new SpandrelProduct();

        protected override Dictionary<string, PyDict> CheckDefaultsTable => new Dictionary<string, PyDict>
        {
            ["bearing"] = PyDict.Of("start.width_in", 8.0, "end.width_in", 8.0),
            ["dap"] = PyDict.Of("bars.As.size", "#7", "bars.As.qty", 3L, "bars.As.legs", 1L, "bars.Ash.size", "#9", "bars.Ash.qty", 5L,
                                "bars.Ash.legs", 1L, "bars.Av.size", "#6", "bars.Av.qty", 2L, "bars.Av.legs", 2L, "bars.Ah.size", "#6",
                                "bars.Ah.qty", 2L, "bars.Ah.legs", 2L),
        };
        public override string Key => "spandrel";
        public override string Title => "Spandrel";
        public override string Short => "Deck-edge wall with a ledge: tee reactions on the ledge, torsion, cast-flat release.";
        public override string[] Kinds => new[] { "spandrel" };
        public override string Sample => "Spandrel 30ft.json";
        public override bool Primary => true;
        public override string[] HighlightKeys => new[] { "torsion", "flexure", "shear", "release", "dap", "bearing", "service", "live_deflection" };
        public override string Icon =>
            "<path d=\"M46 58H80V44H62V2H46Z\" fill=\"currentColor\" fill-opacity=\".18\" stroke=\"currentColor\" " +
            "stroke-width=\"2\" stroke-linejoin=\"round\"/><g fill=\"currentColor\"><circle cx=\"54\" cy=\"52\" r=\"2\"/>" +
            "<circle cx=\"54\" cy=\"12\" r=\"2\"/><circle cx=\"72\" cy=\"52\" r=\"2\"/></g>" +
            "<path d=\"M72 40v-10M68 34l4 4 4-4\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\"/>";
        protected override string PyClassName => "Spandrel";

        public override PyDict? LedgeInfo() =>
            PyDict.Of("sides", null, "side_path", "section.flange_side", "sign", PyDict.Of("left", 1L, "right", 1L),
                      "stem_width_path", "section.stem_thickness", "default_offset_in", 4.0,
                      "ecc_help", "+ = toward the ledge, from the wall centre line", "origin", "wall", "positive", "ledge");

        public override PyDict SectionForm() =>
            Section("section", "Cross-section", "Wall (the stem) with a ledge at the bottom on one side. The piece " +
                    "is cast lying flat on its outer face.", L(
                Num("section.stem_height", "Wall height above the ledge", "in", "Total height = ledge depth + this.", "min", 1L),
                Num("section.stem_thickness", "Wall thickness", "in", "", "min", 1L),
                Num("section.flange_width", "Ledge projection beyond the wall", "in", "", "min", 0L),
                Num("section.flange_thickness", "Ledge depth", "in", "", "min", 0L),
                Choice("section.flange_side", "Ledge side", L(P("right", "Right (inside face)"), P("left", "Left")),
                       "", "default", "right"),
                Boolean("section.cast_flat", "Cast flat: check release and stripping lying on the outer face",
                        "As Eriksson; off = release checked upright.", "default", true)),
                "keywords", L("wall", "ledge", "section", "flange"));

        public override List<PyDict> Sections() => new List<PyDict>
        {
            MemberSection(), SectionForm(), MaterialsSection(),
            StrandsSection("Strands in the wall and ledge; with the piece cast flat, x across the wall thickness " +
                           "and y up the height as erected.", patternModes: new[] { "grid" }),
            ReinforcementSection(intro: "Wall bars and mesh, longitudinal ledge bars, closed ties for shear and torsion."),
            LoadsForm(),
            HandlingSection(castFlatNote: "Release and stripping use the cast-flat position when 'Cast flat' is " +
                            "on (weak-axis bending of the wall)."),
            ToppingSection(intro: "Spandrels are rarely topped; leave the thickness at 0."),
            CriteriaSection()
        };

        public override PyDict LoadsForm() =>
            Section("loads", "Loads", "Self weight is added automatically. Tee stems bear on the ledge: give " +
                    "their reactions with the eccentricity from the wall centre line (torsion).", L(
                PyDict.Of("type", "subhead", "text", "Tee reactions on the ledge"),
                PointLoadTable("Point loads", "Tee stem reactions and other concentrated loads (kip). Eccentricity: " +
                               "horizontal distance from the wall centre line to the bearing point."),
                Widget("point_series", "Add tee stem reactions",
                       "A row of equal reactions at a constant spacing (one per tee stem).",
                       PyDict.Of("wall_path", "section.stem_thickness", "ledge_path", "section.flange_width")),
                PyDict.Of("type", "subhead", "text", "Other loads"),
                LineLoadTable("Line loads", "Uniform or partial line loads (plf); give an eccentricity for loads on the " +
                              "ledge."),
                MomentTable(),
                Boolean("pattern_live", "Pattern live load (span and overhangs loaded separately)", "", "advanced", true),
                Note("Lateral (out-of-plane) wind or barrier loads on the wall are not analysed, and ledge reinforcement " +
                     "(hanger, ledge flexure, punching) is not designed by this program; check them separately.")),
                "keywords", L("load"));

        public override List<PyDict> Validate(PyDict model)
        {
            var out_ = new List<PyDict>();
            var sec = DictOf(model, "section");
            var pts = RowsAt(model, "loads.points");
            var lines = RowsAt(model, "loads.lines");
            if ((pts.Count > 0 || lines.Count > 0) && !pts.Any(p => Py.Truthy(p.Get("ecc_in"))) && !lines.Any(ln => Py.Truthy(ln.Get("ecc_in"))))
                out_.Add(Msg("loads.points", "warning", "no load has an eccentricity: ledge loads produce torsion"));
            double h = Or(sec.Get("stem_height"), 0) + Or(sec.Get("flange_thickness"), 0);
            double t = Or(sec.Get("stem_thickness"), 1);
            if (h / t > 15)
                out_.Add(Msg("section.stem_thickness", "warning",
                             $"slender wall (height/thickness {Py.F(h / t, ".0f")}): check lateral stability separately"));
            return out_;
        }

        /// <summary>New spandrel. height_in = overall height; tee_*: one reaction per tee stem at tee_spacing_ft from
        /// first_tee_ft (default half a spacing), bearing tee_offset_in from the wall face (default half the ledge).</summary>
        public override PyDict New(PyDict? kw = null)
        {
            var a = CheckArgs(kw, "length_ft", "name", "height_in", "wall_in", "ledge_projection_in", "ledge_depth_in", "ledge_side",
                              "tee_spacing_ft", "first_tee_ft", "tee_D_k", "tee_L_k", "tee_offset_in", "fc_psi", "fci_psi", "overrides");
            var m = Template();
            Common(m, a["length_ft"], a["name"], a["fc_psi"], a["fci_psi"]);
            var sec = m.Dict("section");
            foreach (var (k, v) in new[] { ("stem_thickness", a["wall_in"]), ("flange_width", a["ledge_projection_in"]),
                                           ("flange_thickness", a["ledge_depth_in"]), ("flange_side", a["ledge_side"]) })
                if (v != null) sec[k] = v;
            if (a["height_in"] != null)
                sec["stem_height"] = Py.ToDouble(a["height_in"]) - Py.ToDouble(sec["flange_thickness"]);
            object? teeSp = a["tee_spacing_ft"], firstTee = a["first_tee_ft"], teeD = a["tee_D_k"], teeL = a["tee_L_k"], teeOff = a["tee_offset_in"];
            if (new[] { teeSp, firstTee, teeD, teeL, teeOff }.Any(v => v != null) || a["length_ft"] != null)
            {
                var old = ProductInterop.Rows(m.Dict("loads")["points"]);
                double sp = Py.Truthy(teeSp) ? Py.ToDouble(teeSp)
                          : (old.Count > 1 ? Py.ToDouble(old[1]["x_ft"]) - Py.ToDouble(old[0]["x_ft"]) : 5.0);
                double x = firstTee != null ? Py.ToDouble(firstTee) : sp / 2;
                var D = teeD != null ? teeD : (old.Count > 0 ? old[0].Get("D_k", 0.0) : 0.0);
                var Lk = teeL != null ? teeL : (old.Count > 0 ? old[0].Get("L_k", 0.0) : 0.0);
                double off = teeOff != null ? Py.ToDouble(teeOff) : Py.ToDouble(sec["flange_width"]) / 2;
                double e = Py.ToDouble(sec["stem_thickness"]) / 2 + off;
                var pts = new List<object?>();
                double len = Py.ToDouble(m["length_ft"]);
                while (x < len - 1e-6)
                {
                    pts.Add(PyDict.Of("x_ft", Py.Round(x, 4), "ecc_in", e, "D_k", D, "L_k", Lk));
                    x += sp;
                }
                m.Dict("loads")["points"] = pts;
            }
            return Finish(m, a["overrides"] as PyDict);
        }
    }
}
