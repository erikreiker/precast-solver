// Port of dt_solver/products/double_tee.py.
// Double tee (also single tee and multi-stem tees): flange + tapered stems, strands in the stems,
// uniform loads in psf over the flange (or topping) width, camber-driven design.
//
//     var m = ProductRegistry.Get("double_tee").New(PyDict.Of("span_ft", 60.0, "width_ft", 12.0, "depth_in", 32.0,
//                 "strand_rows_in", L(2L, 4L, 6L, 8L, 10L, 12L), "debond", PyDict.Of("4", 60L), "sdl_psf", 10L, "live_psf", 50L));
using System;
using System.Collections.Generic;
using System.Linq;
using static PrecastSolver.Products.ProductBase;

namespace PrecastSolver.Products
{
    public sealed class DoubleTeeProduct : Product
    {
        /// <summary>double_tee.PRODUCT</summary>
        public static readonly DoubleTeeProduct Instance = new DoubleTeeProduct();

        protected override Dictionary<string, PyDict> CheckDefaultsTable => new Dictionary<string, PyDict>
        {
            ["bearing"] = PyDict.Of("bearing_points", 2L, "start.width_in", 5.0, "end.width_in", 5.0),
            ["dap"] = PyDict.Of("bars.As.size", "#5", "bars.As.qty", 2L, "bars.As.legs", 1L, "bars.Ash.size", "#6", "bars.Ash.qty", 2L,
                                "bars.Ash.legs", 1L, "bars.Av.size", "#5", "bars.Av.qty", 1L, "bars.Av.legs", 1L, "bars.Ah.size", "#4",
                                "bars.Ah.qty", 2L, "bars.Ah.legs", 2L),
        };
        public override string Key => "double_tee";
        public override string Title => "Double tee";
        public override string Short => "Floor and roof tees: flange with two (or 1, 3+) stems, strands per stem, loads in psf.";
        public override string[] Kinds => new[] { "double tee", "single tee", "multi-stem tee" };
        public override string Sample => "Double tee 12DT32 50ft.json";
        public override bool Primary => true;
        public override string Icon =>
            "<path d=\"M4 14H116V20H87L84 52H76L73 20H47L44 52H36L33 20H4Z\" fill=\"currentColor\" fill-opacity=\".18\" " +
            "stroke=\"currentColor\" stroke-width=\"2\" stroke-linejoin=\"round\"/>" +
            "<g fill=\"currentColor\"><circle cx=\"40\" cy=\"47\" r=\"2\"/><circle cx=\"80\" cy=\"47\" r=\"2\"/>" +
            "<circle cx=\"40\" cy=\"41\" r=\"2\"/><circle cx=\"80\" cy=\"41\" r=\"2\"/></g>";
        public override string[] HighlightKeys => new[] { "camber", "live_deflection", "service", "flexure", "shear", "horizontal_shear", "dap", "bearing", "shortening", "prestress" };
        protected override string PyClassName => "DoubleTee";

        public override PyDict Normalize(PyDict model) => Loads.LinesToPsf(model);

        public override PyDict SectionForm() =>
            Section("section", "Cross-section", "The tee as cast: flange on top, stems below. " +
                    "Total depth = flange thickness + stem height.", L(
                Num("section.flange_width_in", "Flange width", "in",
                    "Overall width of the flange; a 12 ft tee is usually 143.5 in with the joint gap.", "min", 1L),
                Num("section.flange_thickness_in", "Flange thickness", "in", "2 in for field-topped tees, 4 in pretopped.",
                    "min", 0.5),
                Integer("section.stems", "Number of stems", "", "1 = single tee, 2 = double tee, 3 or more = multi-stem tee.",
                        "min", 1L, "max", 12L),
                Num("section.stem_spacing_in", "Stem spacing, centre to centre", "in", "", "min", 0L,
                    "show_if", PyDict.Of("path", "section.stems", "gt", 1L)),
                Num("section.stem_height_in", "Stem height below the flange", "in", "", "min", 1L),
                Num("section.stem_top_width_in", "Stem width at the top (under the flange)", "in", "", "min", 0.5),
                Num("section.stem_bottom_width_in", "Stem width at the bottom", "in", "", "min", 0.5),
                Num("section.first_stem_in", "First stem centre from the left edge", "in",
                    "Blank = stems centred on the flange.", "nullable", true, "blank", "centred", "advanced", true)),
                "keywords", L("stem", "flange", "section"));

        public override List<PyDict> Sections() => new List<PyDict>
        {
            MemberSection(), SectionForm(),
            ToppingSection(intro: "Field-cast topping acting compositely (2-3 in typical). 0 = pretopped / untopped."),
            MaterialsSection(),
            StrandsSection("Strands are placed in rows: one strand in each stem per row (Eriksson fills the first " +
                           "and last stems). Debond lengths are measured from each end.",
                           primaryWidget: Widget("stem_rows", "Strand rows",
                                                 "Each row puts one strand in every stem at that height."),
                           patternModes: new[] { "stem", "grid" }, tableAdvanced: true),
            ReinforcementSection(stirrupHelp: "Stem stirrups or WWR in the stems; provided Av is credited from one " +
                                 "spacing before the first set to one past the last. Leave empty to get Av required."),
            LoadsForm(), HandlingSection(), CriteriaSection()
        };

        public override PyDict LoadsForm()
        {
            var f = L(
                PyDict.Of("type", "subhead", "text", "Uniform area loads"),
                Note("Area loads are multiplied by the flange width, or the topping width when topped.", "dynamic", "load_width"));
            f.AddRange(UniformPsfFields("Partitions, MEP, ceiling, roofing - on the composite section."));
            f.Add(PyDict.Of("type", "subhead", "text", "Other loads"));
            f.Add(LineLoadTable("Line loads", "Partial-length or concentrated-line loads (plf), e.g. a wall line. " +
                                "Uniform loads from the old format appear here too."));
            f.Add(PointLoadTable());
            f.Add(MomentTable());
            f.Add(Boolean("pattern_live", "Pattern live load (span and overhangs loaded separately)",
                          "For cantilevered tees.", "advanced", true));
            return Section("loads", "Loads", "Self weight and topping weight are added automatically. " +
                           "Uniform loads below act over the whole length.", f, "keywords", L("load"));
        }

        public override List<PyDict> Validate(PyDict model)
        {
            var out_ = new List<PyDict>();
            var sec = DictOf(model, "section");
            var n = Py.Truthy(sec.Get("stems")) ? sec.Get("stems") : 2L;
            var t = DictOf(model, "topping");
            if (Or(t.Get("thickness_in"), 0) > 0 && Or(t.Get("width_in"), 0) > Or(sec.Get("flange_width_in"), 0) + 1)
                out_.Add(Msg("topping.width_in", "warning", "topping is wider than the flange"));
            object stemH = Py.Truthy(sec.Get("stem_height_in")) ? sec.Get("stem_height_in")! : 0L;
            var strands = RowsAt(model, "strands.list");
            for (int i = 0; i < strands.Count; i++)
            {
                var s = strands[i];
                if (Or(s.Get("y_in"), 0) > Py.ToDouble(stemH))
                {
                    out_.Add(Msg("strands.list", "warning",
                                 $"strand {i + 1} is in the flange (y {Py.Str(s.Get("y_in"))} in > stem height {Py.Str(stemH)} in)", i));
                    break;
                }
            }
            var loads = model.Get("loads") as PyDict ?? new PyDict();
            bool hasLive = new[] { "live_psf", "live_plf", "roof_live_psf", "snow_psf" }.Any(k => Or(loads.Get(k), 0) > 0) ||
                           ProductInterop.Rows(loads.Get("lines")).Any(ln => new[] { "L", "Lr", "S" }.Any(c => Or(ln.Get(c + "_plf"), 0) > 0));
            if (!hasLive && !Py.Truthy(loads.Get("points")))
                out_.Add(Msg("loads.live_psf", "warning", "no live, roof or snow load entered"));
            if (Py.ToDouble(n) == 1)
                out_.Add(Msg("section.stems", "info", "single tee"));
            return out_;
        }

        /// <summary>New double tee. width_ft -> flange width (width_ft*12 - 0.5 in joint); depth_in = flange + stem;
        /// strand_rows_in: heights (in) of rows with one strand per stem, or dicts {"y_in", "debond_in"};
        /// debond: {row height: debonded length (in) at each end}; strands: explicit strand list (overrides rows).
        /// Keyword arguments: length_ft, span_ft, name, width_ft, flange_width_in, depth_in, flange_in, stems,
        /// stem_spacing_in, stem_top_width_in, stem_bottom_width_in, topping_in, topping_fc_psi, strand_rows_in,
        /// strands, strand_diameter_in, pull, debond, fc_psi, fci_psi, sdl_psf, live_psf, dnc_psf, roof_live_psf,
        /// snow_psf, overrides.</summary>
        public override PyDict New(PyDict? kw = null)
        {
            var a = CheckArgs(kw, "length_ft", "span_ft", "name", "width_ft", "flange_width_in", "depth_in", "flange_in", "stems",
                              "stem_spacing_in", "stem_top_width_in", "stem_bottom_width_in", "topping_in", "topping_fc_psi",
                              "strand_rows_in", "strands", "strand_diameter_in", "pull", "debond", "fc_psi", "fci_psi", "sdl_psf",
                              "live_psf", "dnc_psf", "roof_live_psf", "snow_psf", "overrides");
            object? lengthFt = a["length_ft"], spanFt = a["span_ft"], widthFt = a["width_ft"], flangeWidthIn = a["flange_width_in"];
            object? stemSpacingIn = a["stem_spacing_in"], stems = a["stems"], pull = a["pull"];
            object? strandRowsIn = a["strand_rows_in"];
            var m = Template();
            if (spanFt != null && lengthFt == null)
            {
                var b = m.Dict("bearing");
                lengthFt = Py.ToDouble(spanFt) + (Or(b.Get("start_in"), 0) + Or(b.Get("end_in"), 0)) / 12.0;
            }
            Common(m, lengthFt, a["name"], a["fc_psi"], a["fci_psi"]);
            var sec = m.Dict("section");
            if (widthFt != null && flangeWidthIn == null)
                flangeWidthIn = Py.ToDouble(widthFt) * 12.0 - 0.5;
            if (flangeWidthIn != null)
            {
                sec["flange_width_in"] = Py.ToDouble(flangeWidthIn);
                var ns = Py.Truthy(stems) ? stems : sec.Get("stems", 2L);
                if (stemSpacingIn == null && Py.ToDouble(ns) == 2)
                    stemSpacingIn = Py.Round(Py.ToDouble(flangeWidthIn) / 2.0 + 0.25, 3);
            }
            if (a["flange_in"] != null) sec["flange_thickness_in"] = Py.ToDouble(a["flange_in"]);
            if (a["depth_in"] != null) sec["stem_height_in"] = Py.ToDouble(a["depth_in"]) - Py.ToDouble(sec["flange_thickness_in"]);
            foreach (var (k, v) in new[] { ("stems", stems), ("stem_spacing_in", stemSpacingIn), ("stem_top_width_in", a["stem_top_width_in"]),
                                           ("stem_bottom_width_in", a["stem_bottom_width_in"]) })
                if (v != null) sec[k] = v;
            if (a["topping_in"] != null)
            {
                m.SetDefault("topping", new PyDict());
                var t = m.Dict("topping");
                t["thickness_in"] = Py.ToDouble(a["topping_in"]);
                t.SetDefault("width_in", Py.ToDouble(sec["flange_width_in"]) + 0.5);
                if (flangeWidthIn != null) t["width_in"] = Py.ToDouble(sec["flange_width_in"]) + 0.5;
            }
            if (a["topping_fc_psi"] != null)
                ((PyDict)m.SetDefault("topping", new PyDict())!)["fc_psi"] = Py.ToDouble(a["topping_fc_psi"]);
            var strandsD = m.Dict("strands");
            var old = ProductInterop.Rows(strandsD["list"]);
            double dia = Py.Truthy(a["strand_diameter_in"]) ? Py.ToDouble(a["strand_diameter_in"])
                       : (old.Count > 0 ? Py.ToDouble(old[0]["diameter_in"]) : 0.5);
            var p = pull != null ? pull : strandsD.Get("pull", 0.70);
            if (pull != null) strandsD["pull"] = pull;
            if (a["strands"] != null)
                strandsD["list"] = ProductInterop.Rows(a["strands"]).Select(s => (object?)s.Copy()).ToList();
            else
            {
                List<object?> rowsIn;
                if (strandRowsIn == null)   // keep the template's rows, re-placed in the (new) stems
                {
                    var rowsByY = new Dictionary<double, PyDict>();
                    var order = new List<double>();
                    foreach (var s in old)
                    {
                        var ky = Py.Round(Py.ToDouble(s["y_in"]), 4);
                        if (!rowsByY.ContainsKey(ky))
                        {
                            rowsByY[ky] = PyDict.Of("y_in", s["y_in"], "debond_start_in", s["debond_start_in"],
                                                    "debond_end_in", s["debond_end_in"]);
                            order.Add(ky);
                        }
                    }
                    rowsIn = order.Select(k => (object?)rowsByY[k]).ToList();
                }
                else rowsIn = ProductInterop.Seq(strandRowsIn);
                var rows = rowsIn.Select(r => r is PyDict d ? d : PyDict.Of("y_in", r)).ToList();
                var debond = a["debond"] as PyDict;
                foreach (var r in rows)
                {
                    if (debond != null && debond.Count > 0)
                    {
                        var ry = Py.Round(Py.ToDouble(r["y_in"]), 4);
                        if (debond.Keys.Any(k => Py.Round(Py.ToDouble(k), 4) == ry))
                        {
                            var length = debond.First(kv => Py.Round(Py.ToDouble(kv.Key), 4) == ry).Value;
                            r["debond_start_in"] = Py.ToDouble(length);
                            r["debond_end_in"] = Py.ToDouble(length);
                        }
                    }
                }
                var xs = StemCentres(sec);
                strandsD["list"] = StrandsFromRows(rows.Cast<object?>(), r => xs, dia, p, StrandArea(dia));
            }
            var loads = (PyDict)m.SetDefault("loads", new PyDict())!;
            foreach (var (k, v) in new[] { ("sdl", a["sdl_psf"]), ("live", a["live_psf"]), ("dnc", a["dnc_psf"]),
                                           ("roof_live", a["roof_live_psf"]), ("snow", a["snow_psf"]) })
                if (v != null) loads[k + "_psf"] = Py.ToDouble(v);
            return Finish(m, a["overrides"] as PyDict);
        }

        public static List<double> StemCentres(PyDict sec)
        {
            int n = (int)Py.ToInt(Py.Truthy(sec.Get("stems")) ? sec.Get("stems") : 2L);
            double sp = Or(sec.Get("stem_spacing_in"), 0.0);
            var x0o = sec.Get("first_stem_in");
            double x0 = x0o == null ? Py.ToDouble(sec["flange_width_in"]) / 2 - sp * (n - 1) / 2 : Py.ToDouble(x0o);
            var r = new List<double>();
            for (int i = 0; i < n; i++) r.Add(x0 + i * sp);
            return r;
        }

        /// <summary>double_tee.load_width (= loads.load_width_ft)</summary>
        public static double? LoadWidth(PyDict model) => Loads.LoadWidthFt(model);
    }
}
