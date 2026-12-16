// Port of dt_solver/products/stadium_riser.py.
// Stadium riser: stepped seating unit (decks on legs), unsymmetric -> biaxial bending with an inclined
// neutral axis.
//
//     var m = ProductRegistry.Get("stadium_riser").New(PyDict.Of("length_ft", 40.0, "rises", 2L, "rise_height_in", 16.0));
using System.Collections.Generic;
using static PrecastSolver.Products.ProductBase;

namespace PrecastSolver.Products
{
    public sealed class StadiumRiserProduct : Product
    {
        /// <summary>stadium_riser.PRODUCT</summary>
        public static readonly StadiumRiserProduct Instance = new StadiumRiserProduct();

        public override string Key => "stadium_riser";
        public override string Title => "Stadium riser";
        public override string Short => "Stepped seating unit on legs; unsymmetric (biaxial) bending.";
        public override string[] Kinds => new[] { "stadium riser" };
        public override string Sample => "Stadium riser 2-rise 35ft.json";
        public override string[] HighlightKeys => new[] { "flexure", "shear", "live_deflection", "service", "camber", "torsion" };
        public override string Icon =>
            "<path d=\"M6 44H40V56H48V30H82V42H90V14H114V8H86V24H52V36H18V44\" fill=\"none\" stroke=\"currentColor\" " +
            "stroke-width=\"2\" stroke-linejoin=\"round\"/><path d=\"M6 44H40V56H48V30H82V42H90V14H114V8H86V24H52V36H6Z\" " +
            "fill=\"currentColor\" fill-opacity=\".18\"/>";
        protected override string PyClassName => "StadiumRiser";

        public override PyDict SectionForm() =>
            Section("section", "Cross-section", "Each rise is a deck (tread) carried by a leg; deck tops slope " +
                    "toward the open end.", L(
                Integer("section.rises", "Number of rises", "", "", "min", 1L, "max", 6L),
                Num("section.rise_height", "Rise height", "in", "", "min", 0L),
                Num("section.top_rise_height", "Top rise height", "in", "", "min", 0L),
                Num("section.deck_length", "Deck (tread) length", "in", "", "min", 1L),
                Num("section.deck_thickness", "Deck thickness", "in", "", "min", 0.5),
                Num("section.deck_slope", "Deck slope (drop over its length)", "in", "", "min", 0L, "advanced", true),
                Num("section.leg_width", "Leg width at the top", "in", "", "min", 0.5),
                Num("section.leg_slope", "Leg taper (narrower at the bottom by)", "in", "", "min", 0L, "advanced", true),
                Num("section.leg_extension", "Leg extension below the deck", "in", "", "min", 0L)),
                "keywords", L("rise", "deck", "leg", "section"));

        public override List<PyDict> Sections() => new List<PyDict>
        {
            MemberSection(), SectionForm(), MaterialsSection(),
            StrandsSection("Strands in the legs.", patternModes: new[] { "grid" }), ReinforcementSection(),
            Section("loads", "Loads", "Self weight is added automatically. Seating live load as a line load (plf).", L(
                LineLoadTable(), PointLoadTable(), MomentTable(),
                Boolean("unsymmetric_bending", "Unsymmetric bending (laterally unrestrained)",
                        "Keep on for risers: biaxial bending with an inclined neutral axis.", "default", true),
                Boolean("pattern_live", "Pattern live load (span and overhangs loaded separately)", "", "advanced", true)),
                "keywords", L("load")),
            HandlingSection(), ToppingSection(intro: "Risers are normally untopped; leave the thickness at 0."),
            CriteriaSection()
        };

        public override List<PyDict> Validate(PyDict model)
        {
            if (!Py.Truthy(model.Get("unsymmetric_bending", true)))
                return new List<PyDict> { Msg("unsymmetric_bending", "warning",
                                              "unsymmetric bending is off: a riser bends about an inclined axis") };
            return new List<PyDict>();
        }

        public override PyDict New(PyDict? kw = null)
        {
            var a = CheckArgs(kw, "length_ft", "name", "rises", "rise_height_in", "deck_length_in", "live_plf", "fc_psi", "fci_psi", "overrides");
            var m = Template();
            Common(m, a["length_ft"], a["name"], a["fc_psi"], a["fci_psi"]);
            foreach (var (k, v) in new[] { ("rises", a["rises"]), ("rise_height", a["rise_height_in"]), ("deck_length", a["deck_length_in"]) })
                if (v != null) m.Dict("section")[k] = v;
            if (a["live_plf"] != null)
            {
                var lines = RowsAt(m, "loads.lines");
                if (lines.Count > 0) lines[0]["L_plf"] = Py.ToDouble(a["live_plf"]);
                else m.Dict("loads")["lines"] = L(PyDict.Of("start_ft", 0.0, "end_ft", m["length_ft"], "ecc_in", 0.0,
                                                            "L_plf", Py.ToDouble(a["live_plf"])));
            }
            return Finish(m, a["overrides"] as PyDict);
        }
    }
}
