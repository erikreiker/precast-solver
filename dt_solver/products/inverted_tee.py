"""Inverted tee girder (T-girder): a stem on a wider bottom flange with ledges both sides carrying
tees or slabs; loads from the ledges are eccentric (torsion), topping usually on a haunch.

    from dt_solver.products import inverted_tee
    m = inverted_tee.new(length_ft=40, depth_in=40, flange_width_in=40, stem_width_in=24, ledge_in=12,
                         ledge_D_plf=2760, ledge_L_plf=1180)
"""
from .base import (Product, boolean, criteria_section, get_path, handling_section, line_load_table,
                   materials_section, member_section, moment_table, note, num, point_load_table,
                   reinforcement_section, section, spread, strand_area, strands_section, topping_section, widget)


class Girder(Product):
    """Shared by the inverted tee and the L beam (shapes.LedgerShape)."""
    ledge_sides = ("left", "right")
    ledge_sign = {"left": -1, "right": 1}          # sign of the eccentricity of a load on each ledge
    ecc_help = "+ = right ledge, − = left ledge"
    highlight_keys = ("flexure", "shear", "torsion", "dap", "bearing", "service", "camber", "release")

    def ledge_widget(self):
        return widget("ledge_load", "Add a ledge load",
                      "Reaction line of the members on the ledge (tees, hollow core). The eccentricity is computed "
                      "from the stem face distance.",
                      options={"sides": list(self.ledge_sides), "sign": self.ledge_sign,
                               "stem_width_path": "section.stem_width",
                               "ledge_path": "section.flange_width", "default_offset_in": 4.0})

    def ledge_info(self):
        return {"sides": list(self.ledge_sides), "sign": self.ledge_sign, "stem_width_path": "section.stem_width",
                "default_offset_in": 4.0, "ecc_help": self.ecc_help, "origin": "stem",
                "positive": "right" if self.ledge_sign.get("right") == 1 else "ledge"}

    def loads_form(self):
        return section("loads", "Loads", "Self weight and topping are added automatically. Loads on the ledges carry "
                       f"an eccentricity from the stem centre line ({self.ecc_help}), which produces torsion.", [
            {"type": "subhead", "text": "Ledge and line loads"},
            line_load_table("Line loads (ledge and top)", "Each row: a load over a range in plf. Rows with an "
                            "eccentricity are ledge loads; 0 = on the top of the stem.",
                            ecc_help=f"From the stem centre line: {self.ecc_help}; 0 = on the stem."),
            self.ledge_widget(),
            {"type": "subhead", "text": "Concentrated loads"},
            point_load_table("Point loads", "Concentrated loads in kip, e.g. tee stem reactions on the ledge "
                             "(give the eccentricity)."),
            moment_table(),
            note("Ledge loads are used for flexure, shear and torsion of the girder. Ledge reinforcement design (hanger, "
                 "ledge flexure, punching shear) is not part of this program; design it separately."),
            boolean("pattern_live", "Pattern live load (span and overhangs, and each ledge, loaded separately)", advanced=True),
        ], keywords=["load"])

    def sections(self):
        return [member_section(), self.section_form(),
                topping_section(haunch=True, intro="Cast-in-place slab over the girder, usually on a haunch (build-up) "
                                "above the stem. 0 = untopped."),
                materials_section(),
                strands_section("Strands in the bottom flange and stem; top strands control release tension. "
                                "x from the left edge of the flange, y from the bottom.", pattern_modes=("grid",),
                                primary_widget=widget("girder_rows", "Strand rows",
                                                      "One line per height: number of strands, their x range, size and debonding."),
                                table_advanced=True),
                reinforcement_section(intro="Top bars for release tension, stirrups for shear and torsion. Ledge "
                                      "reinforcement (hanger, ledge flexure, punching) is not designed by this program."),
                self.loads_form(), handling_section(), criteria_section()]

    def validate(self, model):
        out = []
        sec = model.get("section", {})
        lines = get_path(model, "loads.lines", []) or []
        pts = get_path(model, "loads.points", []) or []
        if not any(ln.get("ecc_in") for ln in lines) and not any(p.get("ecc_in") for p in pts):
            out.append({"path": "loads.lines", "level": "warning",
                        "message": "no eccentric (ledge) loads: the girder torsion check is not exercised"})
        t = model.get("topping") or {}
        if (t.get("thickness_in") or 0) > 0 and (t.get("haunch_width_in") or 0) > (sec.get("stem_width") or 0) + 1e-6:
            out.append({"path": "topping.haunch_width_in", "level": "warning",
                        "message": "haunch wider than the stem"})
        proj = self.ledge_projection(sec)
        if proj is not None and 0 < proj < 4:
            out.append({"path": "section.flange_width", "level": "warning",
                        "message": f"ledge projection {proj:g} in is short for bearing (6 in or more is usual)"})
        return out

    def ledge_projection(self, sec):
        try:
            return (sec["flange_width"] - sec["stem_width"]) / (2 if len(self.ledge_sides) == 2 else 1)
        except (KeyError, TypeError):
            return None

    def _girder_new(self, m, depth_in, flange_width_in, stem_width_in, ledge_in, topping_in, haunch_in,
                    strand_rows, strand_diameter_in, pull, sdl_plf, live_plf, ledge_D_plf, ledge_Dnc_plf, ledge_L_plf,
                    ledge_offset_in):
        sec = m["section"]
        for k, v in (("flange_width", flange_width_in), ("stem_width", stem_width_in)):
            if v is not None:
                sec[k] = float(v)
        if ledge_in is not None:
            sec["flange_left_thickness"] = sec["flange_right_thickness"] = float(ledge_in)
        if depth_in is not None:
            sec["stem_height"] = float(depth_in) - max(sec["flange_left_thickness"], sec["flange_right_thickness"])
        if topping_in is not None:
            m.setdefault("topping", {})["thickness_in"] = float(topping_in)
        if haunch_in is not None:
            m.setdefault("topping", {})["haunch_in"] = float(haunch_in)
        if m.get("topping") and m["topping"].get("haunch_width_in"):
            m["topping"]["haunch_width_in"] = sec["stem_width"]
        dia = strand_diameter_in or 0.5
        p = pull if pull is not None else m["strands"].get("pull", 0.70)
        if strand_rows is not None:
            out = []
            a = strand_area(dia)
            for r in strand_rows:
                xs = spread(r.get("x_left_in", 2.0), r.get("x_right_in", sec["flange_width"] - 2.0), int(r.get("count", 1)))
                out += [{"x_in": round(x, 4), "y_in": r["y_in"], "area_in2": r.get("area_in2", a), "diameter_in": dia,
                         "pull": r.get("pull", p), "debond_start_in": r.get("debond_in", 0.0),
                         "debond_end_in": r.get("debond_in", 0.0)} for x in xs]
            m["strands"]["list"] = out
        if pull is not None:
            m["strands"]["pull"] = pull
        L = m["length_ft"]
        if any(v is not None for v in (sdl_plf, live_plf, ledge_D_plf, ledge_Dnc_plf, ledge_L_plf)):
            lines = []
            if sdl_plf or live_plf:
                lines.append({"start_ft": 0.0, "end_ft": L, "ecc_in": 0.0, "D_plf": sdl_plf or 0.0,
                              "L_plf": live_plf or 0.0})
            if ledge_D_plf or ledge_Dnc_plf or ledge_L_plf:
                off = ledge_offset_in if ledge_offset_in is not None else min(4.0, (self.ledge_projection(sec) or 8) / 2)
                e = sec["stem_width"] / 2 + off
                for side in self.ledge_sides:
                    row = {"start_ft": 0.0, "end_ft": L, "ecc_in": e * self.ledge_sign[side]}
                    for c, v in (("D", ledge_D_plf), ("Dnc", ledge_Dnc_plf), ("L", ledge_L_plf)):
                        if v:
                            row[c + "_plf"] = float(v)
                    lines.append(row)
            m["loads"]["lines"] = lines
        return m


class InvertedTee(Girder):
    CHECK_DEFAULTS = {'bearing': {'start.width_in': 20.0, 'end.width_in': 20.0}, 'dap': {'bars.As.size': '#9', 'bars.As.qty': 4, 'bars.As.legs': 1, 'bars.Ash.size': '#10', 'bars.Ash.qty': 6, 'bars.Ash.legs': 1, 'bars.Av.size': '#8', 'bars.Av.qty': 2, 'bars.Av.legs': 2, 'bars.Ah.size': '#7', 'bars.Ah.qty': 2, 'bars.Ah.legs': 2}}
    key = "inverted_tee"
    title = "T-girder (inverted tee)"
    short = "Ledges both sides carrying tees or slabs; ledge loads, torsion, haunch and topping."
    kinds = ("inverted tee",)
    sample = "Inverted tee girder 50ft.json"
    primary = True
    icon = ('<path d="M8 56H112V40H76V6H44V40H8Z" fill="currentColor" fill-opacity=".18" stroke="currentColor" '
            'stroke-width="2" stroke-linejoin="round"/><g fill="currentColor"><circle cx="20" cy="50" r="2"/>'
            '<circle cx="40" cy="50" r="2"/><circle cx="60" cy="50" r="2"/><circle cx="80" cy="50" r="2"/>'
            '<circle cx="100" cy="50" r="2"/></g><path d="M18 36v-8M102 36v-8" stroke="currentColor" stroke-width="2"/>'
            '<path d="M14 32l4 4 4-4M98 32l4 4 4-4" fill="none" stroke="currentColor" stroke-width="2"/>')

    def section_form(self):
        return section("section", "Cross-section", "Stem (web) centred on a wider bottom flange; the parts of the "
                       "flange beside the stem are the ledges.", [
            num("section.flange_width", "Bottom flange width (overall)", "in", "Stem width + both ledge projections.",
                min=1),
            num("section.stem_width", "Stem width", "in", min=1),
            num("section.flange_left_thickness", "Left ledge depth", "in", min=0),
            num("section.flange_right_thickness", "Right ledge depth", "in", min=0),
            num("section.stem_height", "Stem height above the ledges", "in",
                "Total depth = ledge depth + stem height.", min=1),
            num("section.stem_from_right", "Stem offset from the right edge", "in",
                "Blank = centred (equal ledges).", nullable=True, blank="centred", advanced=True),
            note("Ledge projection = (flange width − stem width) / 2 when centred.", dynamic="ledge_projection"),
        ], keywords=["ledge", "flange", "stem", "section"])

    def new(self, length_ft=None, name=None, depth_in=None, flange_width_in=None, stem_width_in=None, ledge_in=None,
            topping_in=None, haunch_in=None, strand_rows=None, strand_diameter_in=None, pull=None, fc_psi=None,
            fci_psi=None, sdl_plf=None, live_plf=None, ledge_D_plf=None, ledge_Dnc_plf=None, ledge_L_plf=None,
            ledge_offset_in=None, overrides=None):
        """New inverted tee. strand_rows: [{"y_in", "count", "x_left_in", "x_right_in", "debond_in"}];
        ledge_*_plf: load on EACH ledge (plf) at ledge_offset_in from the stem face; sdl/live_plf on the top."""
        m = self.template()
        self._common(m, length_ft, name, fc_psi, fci_psi)
        self._girder_new(m, depth_in, flange_width_in, stem_width_in, ledge_in, topping_in, haunch_in, strand_rows,
                         strand_diameter_in, pull, sdl_plf, live_plf, ledge_D_plf, ledge_Dnc_plf, ledge_L_plf,
                         ledge_offset_in)
        return self._finish(m, overrides)


PRODUCT = InvertedTee()
new = PRODUCT.new
template = PRODUCT.template
form = PRODUCT.form
