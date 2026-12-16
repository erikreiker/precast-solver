// Port of dt_solver/products/polygon.py.
// Custom section: any outline (polygon) with voids and shear-web polygons; for beams, box girders,
// columns used as beams and shapes the other products do not cover.
//
//     var m = ProductRegistry.Get("polygon").New(PyDict.Of("outline", L(L(0L, 0L), L(16L, 0L), L(16L, 32L), L(0L, 32L)), "length_ft", 30.0));
using System.Collections.Generic;
using System.Linq;
using static PrecastSolver.Products.ProductBase;

namespace PrecastSolver.Products
{
    public sealed class PolygonProduct : Product
    {
        /// <summary>polygon.PRODUCT</summary>
        public static readonly PolygonProduct Instance = new PolygonProduct();

        public override string Key => "polygon";
        public override string Title => "Custom section (polygon)";
        public override string Short => "Any outline with voids: rectangular beams, box beams, special shapes.";
        public override string[] Kinds => new[] { "polygon" };
        public override string Sample => "Polygon rectangular beam 30ft.json";
        public override string[] HighlightKeys => new[] { "flexure", "shear", "torsion", "service", "camber", "live_deflection" };
        public override string Icon =>
            "<path d=\"M20 56H100V40L86 34V8H34V34L20 40Z\" fill=\"currentColor\" fill-opacity=\".18\" stroke=\"currentColor\" " +
            "stroke-width=\"2\" stroke-linejoin=\"round\"/><g fill=\"currentColor\"><circle cx=\"20\" cy=\"56\" r=\"2.5\"/>" +
            "<circle cx=\"100\" cy=\"56\" r=\"2.5\"/><circle cx=\"100\" cy=\"40\" r=\"2.5\"/><circle cx=\"86\" cy=\"34\" r=\"2.5\"/>" +
            "<circle cx=\"86\" cy=\"8\" r=\"2.5\"/><circle cx=\"34\" cy=\"8\" r=\"2.5\"/><circle cx=\"34\" cy=\"34\" r=\"2.5\"/>" +
            "<circle cx=\"20\" cy=\"40\" r=\"2.5\"/></g>";
        protected override string PyClassName => "Polygon";

        public override PyDict SectionForm() =>
            Section("section", "Cross-section", "Outline points in order around the section, y = 0 at the bottom.", L(
                Widget("polygon", "Section outline", "One point per line as 'x, y' (in). Separate several voids or shear " +
                       "webs with a blank line.", null, "path", "section")),
                "keywords", L("outline", "polygon", "section", "void"));

        public override List<PyDict> Sections() => new List<PyDict>
        {
            MemberSection(), SectionForm(), ToppingSection(), MaterialsSection(),
            StrandsSection("Strand positions, x from the left of the outline, y from the bottom.",
                           patternModes: new[] { "grid" }),
            ReinforcementSection(),
            Section("loads", "Loads", "Self weight and topping are added automatically.", L(
                LineLoadTable(), PointLoadTable(), MomentTable(),
                Boolean("pattern_live", "Pattern live load (span and overhangs loaded separately)", "", "advanced", true)),
                "keywords", L("load")),
            HandlingSection(), CriteriaSection()
        };

        public override List<PyDict> Validate(PyDict model)
        {
            var out_ = new List<PyDict>();
            var sec = DictOf(model, "section");
            if (ProductInterop.Seq(sec.Get("outline")).Count < 3)
                out_.Add(Msg("section", "error", "the outline needs at least 3 points"));
            var voids = ProductInterop.Seq(sec.Get("voids"));
            for (int i = 0; i < voids.Count; i++)
                if (ProductInterop.Seq(voids[i]).Count < 3)
                    out_.Add(Msg("section", "error", $"void {i + 1} needs at least 3 points"));
            return out_;
        }

        static List<object?> Points(object? pts) =>
            ProductInterop.Seq(pts).Select(p => (object?)ProductInterop.Seq(p)).ToList();

        public override PyDict New(PyDict? kw = null)
        {
            var a = CheckArgs(kw, "length_ft", "name", "outline", "voids", "shear", "fc_psi", "fci_psi", "overrides");
            var m = Template();
            Common(m, a["length_ft"], a["name"], a["fc_psi"], a["fci_psi"]);
            var sec = m.Dict("section");
            if (a["outline"] != null) sec["outline"] = Points(a["outline"]);
            if (a["voids"] != null) sec["voids"] = ProductInterop.Seq(a["voids"]).Select(v => (object?)Points(v)).ToList();
            if (a["shear"] != null) sec["shear"] = ProductInterop.Seq(a["shear"]).Select(v => (object?)Points(v)).ToList();
            return Finish(m, a["overrides"] as PyDict);
        }
    }
}
