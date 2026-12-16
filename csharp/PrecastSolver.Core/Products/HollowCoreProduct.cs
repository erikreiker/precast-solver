// Port of dt_solver/products/hollow_core.py.
// Hollow core slab: extruded plank with cores, strands at the bottom, no stirrups (Vc must carry the
// shear). Eriksson reports forces per foot of width; dt_solver keeps whole-slab values.
//
//     var m = ProductRegistry.Get("hollow_core").New(PyDict.Of("length_ft", 30.0, "width_in", 48.0, "thickness_in", 8.0,
//                 "strands", 7L, "live_psf", 100L));
using System;
using System.Collections.Generic;
using System.Linq;
using static PrecastSolver.Products.ProductBase;

namespace PrecastSolver.Products
{
    public sealed class HollowCoreProduct : Product
    {
        /// <summary>hollow_core.PRODUCT</summary>
        public static readonly HollowCoreProduct Instance = new HollowCoreProduct();

        protected override Dictionary<string, PyDict> CheckDefaultsTable => new Dictionary<string, PyDict>
        {
            ["bearing"] = PyDict.Of("start.width_in", 48.0, "end.width_in", 48.0),
        };
        public override string Key => "hollow_core";
        public override string Title => "Hollow core slab";
        public override string Short => "Extruded plank with cores; uniform loads in psf, shear without stirrups.";
        public override string[] Kinds => new[] { "hollow core" };
        public override string Sample => "Hollow core 8in 30ft.json";
        public override string[] HighlightKeys => new[] { "flexure", "shear", "service", "camber", "live_deflection", "per_foot" };
        public override string Icon =>
            "<rect x=\"6\" y=\"18\" width=\"108\" height=\"26\" rx=\"1\" fill=\"currentColor\" fill-opacity=\".18\" " +
            "stroke=\"currentColor\" stroke-width=\"2\"/><g fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.5\">" +
            "<ellipse cx=\"20\" cy=\"31\" rx=\"6\" ry=\"8\"/><ellipse cx=\"40\" cy=\"31\" rx=\"6\" ry=\"8\"/>" +
            "<ellipse cx=\"60\" cy=\"31\" rx=\"6\" ry=\"8\"/><ellipse cx=\"80\" cy=\"31\" rx=\"6\" ry=\"8\"/>" +
            "<ellipse cx=\"100\" cy=\"31\" rx=\"6\" ry=\"8\"/></g>";
        protected override string PyClassName => "HollowCore";

        public override PyDict Normalize(PyDict model) => Loads.LinesToPsf(model);

        public override PyDict SectionForm() =>
            Section("section", "Cross-section", "Slab with evenly spaced cores.", L(
                Num("section.width", "Slab width", "in", "", "min", 1L),
                Num("section.thickness", "Slab thickness", "in", "", "min", 1L),
                Integer("section.core_count", "Number of cores", "", "", "min", 0L),
                Choice("section.core_shape", "Core shape", L(P("ellipse", "Round / oval"), P("rectangle", "Rectangular")),
                       "", "default", "ellipse"),
                Num("section.core_width", "Core width", "in", "", "min", 0L),
                Num("section.core_height", "Core height", "in", "", "min", 0L),
                Num("section.core_bottom", "Bottom of the cores above the soffit", "in", "", "min", 0L),
                Num("section.first_core", "First core centre from the left edge", "in", "", "min", 0L),
                Num("section.last_core", "Last core centre from the right edge", "in", "", "min", 0L)),
                "keywords", L("core", "slab", "section"));

        public override List<PyDict> Sections() => new List<PyDict>
        {
            MemberSection(), SectionForm(),
            ToppingSection(intro: "Optional composite topping. 0 = untopped plank."), MaterialsSection(),
            StrandsSection("Strands in the webs between the cores, near the bottom.", patternModes: new[] { "grid" }),
            ReinforcementSection(intro: "Hollow core normally has no stirrups; bars are rare."),
            LoadsForm(), HandlingSection(), CriteriaSection()
        };

        public override PyDict LoadsForm()
        {
            var f = L(Note("Area loads act over the slab width (the topping width when topped).", "dynamic", "load_width"));
            f.AddRange(UniformPsfFields("Partitions, ceiling, finishes."));
            f.Add(PyDict.Of("type", "subhead", "text", "Other loads"));
            f.Add(LineLoadTable("Line loads")); f.Add(PointLoadTable()); f.Add(MomentTable());
            f.Add(Boolean("pattern_live", "Pattern live load (span and overhangs loaded separately)", "", "advanced", true));
            return Section("loads", "Loads", "Self weight and topping weight are added automatically.", f, "keywords", L("load"));
        }

        public override List<PyDict> Validate(PyDict model)
        {
            var out_ = new List<PyDict>();
            var s = DictOf(model, "section");
            try
            {
                long n = Py.ToInt(s["core_count"]);
                var wO = s["width"]; var cwO = s["core_width"];
                double w = Py.ToDouble(wO), cw = Py.ToDouble(cwO);
                if (n > 1)
                {
                    double pitch = (w - Py.ToDouble(s["first_core"]) - Py.ToDouble(s["last_core"])) / (n - 1);
                    if (pitch <= cw)
                        out_.Add(Msg("section.core_width", "error",
                                     $"cores overlap (pitch {Py.F(pitch, ".2f")} in, core width {Py.F(cwO, "g")} in)"));
                }
                if (Py.ToDouble(s["core_bottom"]) + Py.ToDouble(s["core_height"]) >= Py.ToDouble(s["thickness"]))
                    out_.Add(Msg("section.core_height", "error", "cores reach the top of the slab"));
                if (n != 0 && (Py.ToDouble(s["first_core"]) < cw / 2 || Py.ToDouble(s["last_core"]) < cw / 2))
                    out_.Add(Msg("section.first_core", "error", "edge core breaks through the side of the slab"));
            }
            catch (PyKeyError) { }
            catch (PyTypeError) { }
            catch (PyValueError) { }
            if (Py.Truthy(DictOf(model, "stirrups").Get("zones")))
                out_.Add(Msg("stirrups.zones", "warning", "stirrups cannot be placed in extruded hollow core"));
            return out_;
        }

        /// <summary>New hollow core. strands: number of strands (spread between the cores at strand_y_in, default
        /// 1.75 in) or an explicit strand list.</summary>
        public override PyDict New(PyDict? kw = null)
        {
            var a = CheckArgs(kw, "length_ft", "name", "width_in", "thickness_in", "strands", "strand_diameter_in", "strand_y_in", "pull",
                              "fc_psi", "fci_psi", "sdl_psf", "live_psf", "overrides");
            var m = Template();
            Common(m, a["length_ft"], a["name"], a["fc_psi"], a["fci_psi"]);
            var s = m.Dict("section");
            if (a["width_in"] != null) s["width"] = Py.ToDouble(a["width_in"]);
            if (a["thickness_in"] != null) s["thickness"] = Py.ToDouble(a["thickness_in"]);
            object? strands = a["strands"];
            if (strands != null || a["strand_diameter_in"] != null || a["strand_y_in"] != null)
            {
                var st = m.Dict("strands");
                var old = ProductInterop.Rows(st["list"]);
                double dia = Py.Truthy(a["strand_diameter_in"]) ? Py.ToDouble(a["strand_diameter_in"])
                           : (old.Count > 0 ? Py.ToDouble(old[0]["diameter_in"]) : 0.5);
                var p = a["pull"] != null ? a["pull"] : st.Get("pull", 0.70);
                if (strands is System.Collections.IList)
                    st["list"] = ProductInterop.Rows(strands).Select(q => (object?)q.Copy()).ToList();
                else
                {
                    int n = strands != null ? (int)Py.ToInt(strands) : old.Count;
                    var y = a["strand_y_in"] != null ? a["strand_y_in"] : (old.Count > 0 ? old[0]["y_in"] : 1.75);
                    var xs = WebCentres(s, n);
                    st["list"] = xs.Select(x => (object?)PyDict.Of("x_in", Py.Round(x, 4), "y_in", y, "area_in2", StrandArea(dia),
                                                                    "diameter_in", dia, "pull", p, "debond_start_in", 0.0,
                                                                    "debond_end_in", 0.0)).ToList();
                }
            }
            foreach (var (k, v) in new[] { ("sdl", a["sdl_psf"]), ("live", a["live_psf"]) })
                if (v != null) ((PyDict)m.SetDefault("loads", new PyDict())!)[k + "_psf"] = Py.ToDouble(v);
            return Finish(m, a["overrides"] as PyDict);
        }

        /// <summary>n strand positions in the webs between the cores (symmetric pick), else spread over the width.</summary>
        public static List<double> WebCentres(PyDict s, int n)
        {
            int k = (int)Py.ToInt(Py.Truthy(s.Get("core_count")) ? s.Get("core_count") : 0L);
            double w = Py.ToDouble(s["width"]);
            double cw = Py.Truthy(s.Get("core_width")) ? Py.ToDouble(s["core_width"]) : 0;
            if (k < 1) return Spread(2.0, w - 2.0, n);
            var cs = k == 1 ? new List<double> { Py.ToDouble(s["first_core"]) }
                            : Spread(Py.ToDouble(s["first_core"]), w - Py.ToDouble(s["last_core"]), k);
            var edges = new List<double> { 0.0 };
            foreach (var c in cs) { edges.Add(c - cw / 2); edges.Add(c + cw / 2); }
            edges.Add(w);
            var webs = new List<double>();
            for (int i = 0; i < edges.Count; i += 2) webs.Add((edges[i] + edges[i + 1]) / 2);
            if (n > webs.Count) return Spread(webs[0], webs[webs.Count - 1], n);
            if (n > 1) return Spread(0, webs.Count - 1, n).Select(i => webs[(int)Py.RoundInt(i)]).ToList();
            return new List<double> { webs[webs.Count / 2] };
        }
    }
}
