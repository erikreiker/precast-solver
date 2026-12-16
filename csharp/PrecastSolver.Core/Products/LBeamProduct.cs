// Port of dt_solver/products/l_beam.py.
// L-girder (L beam): a stem with one ledge; the one-sided ledge load makes torsion a primary check.
//
//     var m = ProductRegistry.Get("l_beam").New(PyDict.Of("length_ft", 36.0, "depth_in", 40.0, "ledge_D_plf", 2760.0, "ledge_L_plf", 1180.0));
using System.Collections.Generic;
using static PrecastSolver.Products.ProductBase;

namespace PrecastSolver.Products
{
    public sealed class LBeamProduct : Girder
    {
        /// <summary>l_beam.PRODUCT</summary>
        public static readonly LBeamProduct Instance = new LBeamProduct();

        protected override Dictionary<string, PyDict> CheckDefaultsTable => new Dictionary<string, PyDict>
        {
            ["bearing"] = PyDict.Of("start.width_in", 20.0, "end.width_in", 20.0),
            ["dap"] = PyDict.Of("bars.As.size", "#7", "bars.As.qty", 4L, "bars.As.legs", 1L, "bars.Ash.size", "#9", "bars.Ash.qty", 4L,
                                "bars.Ash.legs", 1L, "bars.Av.size", "#5", "bars.Av.qty", 2L, "bars.Av.legs", 2L, "bars.Ah.size", "#5",
                                "bars.Ah.qty", 2L, "bars.Ah.legs", 2L),
        };
        public override string Key => "l_beam";
        public override string Title => "L-girder (L beam)";
        public override string Short => "One ledge at the edge of a floor: eccentric ledge loads and torsion govern.";
        public override string[] Kinds => new[] { "L beam", "l beam" };
        public override string Sample => "L beam girder 50ft.json";
        public override bool Primary => true;
        public override string[] LedgeSides => new[] { "left" };
        /// <summary>as Eriksson's L beam files: + toward the ledge</summary>
        public override PyDict LedgeSign => PyDict.Of("left", 1L);
        public override string EccHelp => "+ = toward the ledge (as Eriksson)";
        public override string[] HighlightKeys => new[] { "torsion", "flexure", "shear", "dap", "bearing", "service", "camber", "release" };
        public override string Icon =>
            "<path d=\"M24 56H100V6H68V40H24Z\" fill=\"currentColor\" fill-opacity=\".18\" stroke=\"currentColor\" " +
            "stroke-width=\"2\" stroke-linejoin=\"round\"/><g fill=\"currentColor\"><circle cx=\"36\" cy=\"50\" r=\"2\"/>" +
            "<circle cx=\"56\" cy=\"50\" r=\"2\"/><circle cx=\"76\" cy=\"50\" r=\"2\"/><circle cx=\"92\" cy=\"50\" r=\"2\"/></g>" +
            "<path d=\"M36 36v-8M32 32l4 4 4-4\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\"/>" +
            "<path d=\"M84 16a10 10 0 1 1-8 4\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.5\"/>";
        protected override string PyClassName => "LBeam";

        public override PyDict Normalize(PyDict model)
        {
            var sec = model.Get("section", null) as PyDict ?? new PyDict();
            // one ledge: keep both thickness keys equal so the depth follows the ledge
            // (only when that cannot change the depth: the missing right ledge is not deeper than the left one)
            var sfr = sec.Get("stem_from_right");
            bool atEdge = (Py.IsNumber(sfr) && Py.ToDouble(sfr) == 0) || sfr is false;   // in (0, 0.0)
            if (atEdge && sec.Get("flange_left_thickness") != null
                && Or(sec.Get("flange_right_thickness"), 0) <= Py.ToDouble(sec["flange_left_thickness"]))
                sec["flange_right_thickness"] = sec["flange_left_thickness"];
            return model;
        }

        public override PyDict SectionForm() =>
            Section("section", "Cross-section", "Stem at one edge and a single ledge on the other side. With the " +
                    "stem offset at 0 the stem is at the right edge and the ledge on the left.", L(
                Num("section.flange_width", "Bottom width (stem + ledge)", "in", "", "min", 1L),
                Num("section.stem_width", "Stem width", "in", "", "min", 1L),
                Num("section.flange_left_thickness", "Ledge depth", "in", "", "min", 0L,
                    "mirror", L("section.flange_right_thickness")),
                Num("section.stem_height", "Stem height above the ledge", "in", "Total depth = ledge depth + stem height.",
                    "min", 1L),
                Num("section.stem_from_right", "Stem offset from the right edge", "in",
                    "0 = stem at the right edge, ledge on the left.", "min", 0L, "default", 0L, "advanced", true),
                Note("Ledge projection = bottom width − stem width.", "dynamic", "ledge_projection")),
                "keywords", L("ledge", "flange", "stem", "section"));

        public override List<PyDict> Validate(PyDict model)
        {
            var out_ = base.Validate(model);
            var sec = DictOf(model, "section");
            if (sec.Get("stem_from_right") == null)
                out_.Add(Msg("section.stem_from_right", "warning",
                             "stem is centred: that is an inverted tee, not an L beam (set the offset to 0)"));
            return out_;
        }

        /// <summary>New L beam (stem at the right edge, ledge on the left). Same arguments as the inverted tee's New; the ledge
        /// loads act on the one ledge.</summary>
        public override PyDict New(PyDict? kw = null)
        {
            var a = CheckArgs(kw, GirderArgs);
            var m = Template();
            Common(m, a["length_ft"], a["name"], a["fc_psi"], a["fci_psi"]);
            GirderNew(m, a);
            return Finish(Normalize(m), a["overrides"] as PyDict);
        }
    }
}
