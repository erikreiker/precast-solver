"""Double tee (also single tee and multi-stem tees): flange + tapered stems, strands in the stems,
uniform loads in psf over the flange (or topping) width, camber-driven design.

    from dt_solver.products import double_tee
    m = double_tee.new(span_ft=60, width_ft=12, depth_in=32, strand_rows_in=[2, 4, 6, 8, 10, 12],
                       debond={4: 60}, sdl_psf=10, live_psf=50)
"""
from .base import (Product, boolean, choice, get_path, integer, line_load_table, moment_table, note, num,
                   point_load_table, section, strand_area, strands_from_rows, strands_section, uniform_psf_fields,
                   widget)
from .loads import lines_to_psf, load_width_ft


class DoubleTee(Product):
    CHECK_DEFAULTS = {'bearing': {'bearing_points': 2, 'start.width_in': 5.0, 'end.width_in': 5.0}, 'dap': {'bars.As.size': '#5', 'bars.As.qty': 2, 'bars.As.legs': 1, 'bars.Ash.size': '#6', 'bars.Ash.qty': 2, 'bars.Ash.legs': 1, 'bars.Av.size': '#5', 'bars.Av.qty': 1, 'bars.Av.legs': 1, 'bars.Ah.size': '#4', 'bars.Ah.qty': 2, 'bars.Ah.legs': 2}}
    key = "double_tee"
    title = "Double tee"
    short = "Floor and roof tees: flange with two (or 1, 3+) stems, strands per stem, loads in psf."
    kinds = ("double tee", "single tee", "multi-stem tee")
    sample = "Double tee 12DT32 50ft.json"
    primary = True
    icon = ('<path d="M4 14H116V20H87L84 52H76L73 20H47L44 52H36L33 20H4Z" fill="currentColor" fill-opacity=".18" '
            'stroke="currentColor" stroke-width="2" stroke-linejoin="round"/>'
            '<g fill="currentColor"><circle cx="40" cy="47" r="2"/><circle cx="80" cy="47" r="2"/>'
            '<circle cx="40" cy="41" r="2"/><circle cx="80" cy="41" r="2"/></g>')
    highlight_keys = ("camber", "live_deflection", "service", "flexure", "shear", "horizontal_shear", "dap", "bearing", "shortening", "prestress")

    def normalize(self, model):
        return lines_to_psf(model)

    def section_form(self):
        return section("section", "Cross-section", "The tee as cast: flange on top, stems below. "
                       "Total depth = flange thickness + stem height.", [
            num("section.flange_width_in", "Flange width", "in",
                "Overall width of the flange; a 12 ft tee is usually 143.5 in with the joint gap.", min=1),
            num("section.flange_thickness_in", "Flange thickness", "in", "2 in for field-topped tees, 4 in pretopped.",
                min=0.5),
            integer("section.stems", "Number of stems", "", "1 = single tee, 2 = double tee, 3 or more = multi-stem tee.",
                    min=1, max=12),
            num("section.stem_spacing_in", "Stem spacing, centre to centre", "in", min=0,
                show_if={"path": "section.stems", "gt": 1}),
            num("section.stem_height_in", "Stem height below the flange", "in", min=1),
            num("section.stem_top_width_in", "Stem width at the top (under the flange)", "in", min=0.5),
            num("section.stem_bottom_width_in", "Stem width at the bottom", "in", min=0.5),
            num("section.first_stem_in", "First stem centre from the left edge", "in",
                "Blank = stems centred on the flange.", nullable=True, blank="centred", advanced=True),
        ], keywords=["stem", "flange", "section"])

    def sections(self):
        from .base import (criteria_section, handling_section, materials_section, member_section,
                           reinforcement_section, topping_section)
        return [member_section(), self.section_form(),
                topping_section(intro="Field-cast topping acting compositely (2-3 in typical). 0 = pretopped / untopped."),
                materials_section(),
                strands_section("Strands are placed in rows: one strand in each stem per row (Eriksson fills the first "
                                "and last stems). Debond lengths are measured from each end.",
                                primary_widget=widget("stem_rows", "Strand rows",
                                                      "Each row puts one strand in every stem at that height."),
                                pattern_modes=("stem", "grid"), table_advanced=True),
                reinforcement_section(stirrup_help="Stem stirrups or WWR in the stems; provided Av is credited from one "
                                      "spacing before the first set to one past the last. Leave empty to get Av required."),
                self.loads_form(), handling_section(), criteria_section()]

    def loads_form(self):
        return section("loads", "Loads", "Self weight and topping weight are added automatically. "
                       "Uniform loads below act over the whole length.", [
            {"type": "subhead", "text": "Uniform area loads"},
            note("Area loads are multiplied by the flange width, or the topping width when topped.", dynamic="load_width"),
            *uniform_psf_fields("Partitions, MEP, ceiling, roofing - on the composite section."),
            {"type": "subhead", "text": "Other loads"},
            line_load_table("Line loads", "Partial-length or concentrated-line loads (plf), e.g. a wall line. "
                            "Uniform loads from the old format appear here too."),
            point_load_table(),
            moment_table(),
            boolean("pattern_live", "Pattern live load (span and overhangs loaded separately)",
                    "For cantilevered tees.", advanced=True),
        ], keywords=["load"])

    def validate(self, model):
        out = []
        sec = model.get("section", {})
        n = sec.get("stems") or 2
        t = model.get("topping") or {}
        if (t.get("thickness_in") or 0) > 0 and (t.get("width_in") or 0) > (sec.get("flange_width_in") or 0) + 1:
            out.append({"path": "topping.width_in", "level": "warning",
                        "message": "topping is wider than the flange"})
        stem_h = sec.get("stem_height_in") or 0
        for i, s in enumerate(get_path(model, "strands.list", []) or []):
            if (s.get("y_in") or 0) > stem_h:
                out.append({"path": "strands.list", "row": i, "level": "warning",
                            "message": f"strand {i + 1} is in the flange (y {s.get('y_in')} in > stem height {stem_h} in)"})
                break
        loads = model.get("loads", {}) or {}
        has_live = any((loads.get(k) or 0) > 0 for k in ("live_psf", "live_plf", "roof_live_psf", "snow_psf")) or any(
            any((ln.get(c + "_plf") or 0) > 0 for c in ("L", "Lr", "S")) for ln in loads.get("lines", []) or [])
        if not has_live and not loads.get("points"):
            out.append({"path": "loads.live_psf", "level": "warning", "message": "no live, roof or snow load entered"})
        if n == 1:
            out.append({"path": "section.stems", "level": "info", "message": "single tee"})
        return out

    def new(self, length_ft=None, span_ft=None, name=None, width_ft=None, flange_width_in=None, depth_in=None,
            flange_in=None, stems=None, stem_spacing_in=None, stem_top_width_in=None, stem_bottom_width_in=None,
            topping_in=None, topping_fc_psi=None, strand_rows_in=None, strands=None, strand_diameter_in=None,
            pull=None, debond=None, fc_psi=None, fci_psi=None, sdl_psf=None, live_psf=None, dnc_psf=None,
            roof_live_psf=None, snow_psf=None, overrides=None):
        """New double tee. width_ft -> flange width (width_ft*12 - 0.5 in joint); depth_in = flange + stem;
        strand_rows_in: heights (in) of rows with one strand per stem, or dicts {"y_in", "debond_in"};
        debond: {row height: debonded length (in) at each end}; strands: explicit strand list (overrides rows)."""
        m = self.template()
        if span_ft is not None and length_ft is None:
            length_ft = span_ft + ((m["bearing"].get("start_in") or 0) + (m["bearing"].get("end_in") or 0)) / 12.0
        self._common(m, length_ft, name, fc_psi, fci_psi)
        sec = m["section"]
        if width_ft is not None and flange_width_in is None:
            flange_width_in = width_ft * 12.0 - 0.5
        if flange_width_in is not None:
            sec["flange_width_in"] = float(flange_width_in)
            if stem_spacing_in is None and (stems or sec.get("stems", 2)) == 2:
                stem_spacing_in = round(flange_width_in / 2.0 + 0.25, 3)
        if flange_in is not None:
            sec["flange_thickness_in"] = float(flange_in)
        if depth_in is not None:
            sec["stem_height_in"] = float(depth_in) - sec["flange_thickness_in"]
        for k, v in (("stems", stems), ("stem_spacing_in", stem_spacing_in), ("stem_top_width_in", stem_top_width_in),
                     ("stem_bottom_width_in", stem_bottom_width_in)):
            if v is not None:
                sec[k] = v
        if topping_in is not None:
            m.setdefault("topping", {})
            m["topping"]["thickness_in"] = float(topping_in)
            m["topping"].setdefault("width_in", sec["flange_width_in"] + 0.5)
            if flange_width_in is not None:
                m["topping"]["width_in"] = sec["flange_width_in"] + 0.5
        if topping_fc_psi is not None:
            m.setdefault("topping", {})["fc_psi"] = float(topping_fc_psi)
        old = m["strands"]["list"]
        dia = strand_diameter_in or (old[0]["diameter_in"] if old else 0.5)
        p = pull if pull is not None else m["strands"].get("pull", 0.70)
        if pull is not None:
            m["strands"]["pull"] = pull
        if strands is not None:
            m["strands"]["list"] = [dict(s) for s in strands]
        else:
            if strand_rows_in is None:   # keep the template's rows, re-placed in the (new) stems
                rows = {}
                for s in old:
                    rows.setdefault(round(s["y_in"], 4), {"y_in": s["y_in"], "debond_start_in": s["debond_start_in"],
                                                         "debond_end_in": s["debond_end_in"]})
                strand_rows_in = list(rows.values())
            rows = [r if isinstance(r, dict) else {"y_in": r} for r in strand_rows_in]
            for r in rows:
                if debond and round(r["y_in"], 4) in {round(float(k), 4) for k in debond}:
                    length = next(v for k, v in debond.items() if round(float(k), 4) == round(r["y_in"], 4))
                    r["debond_start_in"] = r["debond_end_in"] = float(length)
            xs = stem_centres(sec)
            m["strands"]["list"] = strands_from_rows(rows, lambda r: xs, dia, p, strand_area(dia))
        loads = m.setdefault("loads", {})
        for k, v in (("sdl", sdl_psf), ("live", live_psf), ("dnc", dnc_psf), ("roof_live", roof_live_psf),
                     ("snow", snow_psf)):
            if v is not None:
                loads[k + "_psf"] = float(v)
        return self._finish(m, overrides)


def stem_centres(sec):
    n = int(sec.get("stems") or 2)
    sp = sec.get("stem_spacing_in") or 0.0
    x0 = sec.get("first_stem_in")
    if x0 is None:
        x0 = sec["flange_width_in"] / 2 - sp * (n - 1) / 2
    return [x0 + i * sp for i in range(n)]


PRODUCT = DoubleTee()
new = PRODUCT.new
template = PRODUCT.template
form = PRODUCT.form
load_width = load_width_ft
