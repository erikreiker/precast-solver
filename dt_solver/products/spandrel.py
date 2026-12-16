"""Spandrel: a deep wall with a bottom ledge carrying tee stems at the edge of a parking deck. Cast
flat (release and stripping checked lying on the outer face, as Eriksson), loaded by eccentric tee
reactions on the ledge (torsion).

    from dt_solver.products import spandrel
    m = spandrel.new(length_ft=30, height_in=90, wall_in=8, tee_spacing_ft=5, tee_D_k=15, tee_L_k=27.9)
"""
from .base import (Product, boolean, choice, criteria_section, get_path, handling_section, line_load_table,
                   materials_section, member_section, moment_table, note, num, point_load_table,
                   reinforcement_section, section, strands_section, topping_section, widget)


class Spandrel(Product):
    CHECK_DEFAULTS = {'bearing': {'start.width_in': 8.0, 'end.width_in': 8.0}, 'dap': {'bars.As.size': '#7', 'bars.As.qty': 3, 'bars.As.legs': 1, 'bars.Ash.size': '#9', 'bars.Ash.qty': 5, 'bars.Ash.legs': 1, 'bars.Av.size': '#6', 'bars.Av.qty': 2, 'bars.Av.legs': 2, 'bars.Ah.size': '#6', 'bars.Ah.qty': 2, 'bars.Ah.legs': 2}}
    key = "spandrel"
    title = "Spandrel"
    short = "Deck-edge wall with a ledge: tee reactions on the ledge, torsion, cast-flat release."
    kinds = ("spandrel",)
    sample = "Spandrel 30ft.json"
    primary = True
    highlight_keys = ("torsion", "flexure", "shear", "release", "dap", "bearing", "service", "live_deflection",
                      "shortening")
    icon = ('<path d="M46 58H80V44H62V2H46Z" fill="currentColor" fill-opacity=".18" stroke="currentColor" '
            'stroke-width="2" stroke-linejoin="round"/><g fill="currentColor"><circle cx="54" cy="52" r="2"/>'
            '<circle cx="54" cy="12" r="2"/><circle cx="72" cy="52" r="2"/></g>'
            '<path d="M72 40v-10M68 34l4 4 4-4" fill="none" stroke="currentColor" stroke-width="2"/>')

    def ledge_info(self):
        return {"sides": None, "side_path": "section.flange_side", "sign": {"left": 1, "right": 1},
                "stem_width_path": "section.stem_thickness", "default_offset_in": 4.0,
                "ecc_help": "+ = toward the ledge, from the wall centre line", "origin": "wall", "positive": "ledge"}

    def section_form(self):
        return section("section", "Cross-section", "Wall (the stem) with a ledge at the bottom on one side. The piece "
                       "is cast lying flat on its outer face.", [
            num("section.stem_height", "Wall height above the ledge", "in", "Total height = ledge depth + this.", min=1),
            num("section.stem_thickness", "Wall thickness", "in", min=1),
            num("section.flange_width", "Ledge projection beyond the wall", "in", min=0),
            num("section.flange_thickness", "Ledge depth", "in", min=0),
            choice("section.flange_side", "Ledge side", [("right", "Right (inside face)"), ("left", "Left")],
                   default="right"),
            boolean("section.cast_flat", "Cast flat: check release and stripping lying on the outer face",
                    "As Eriksson; off = release checked upright.", default=True),
        ], keywords=["wall", "ledge", "section", "flange"])

    def sections(self):
        return [member_section(), self.section_form(), materials_section(),
                strands_section("Strands in the wall and ledge; with the piece cast flat, x across the wall thickness "
                                "and y up the height as erected.", pattern_modes=("grid",)),
                reinforcement_section(intro="Wall bars and mesh, longitudinal ledge bars, closed ties for shear and torsion."),
                self.loads_form(),
                handling_section(cast_flat_note="Release and stripping use the cast-flat position when 'Cast flat' is "
                                 "on (weak-axis bending of the wall)."),
                topping_section(intro="Spandrels are rarely topped; leave the thickness at 0."),
                criteria_section()]

    def loads_form(self):
        return section("loads", "Loads", "Self weight is added automatically. Tee stems bear on the ledge: give "
                       "their reactions with the eccentricity from the wall centre line (torsion).", [
            {"type": "subhead", "text": "Tee reactions on the ledge"},
            point_load_table("Point loads", "Tee stem reactions and other concentrated loads (kip). Eccentricity: "
                             "horizontal distance from the wall centre line to the bearing point."),
            widget("point_series", "Add tee stem reactions",
                   "A row of equal reactions at a constant spacing (one per tee stem).",
                   options={"wall_path": "section.stem_thickness", "ledge_path": "section.flange_width"}),
            {"type": "subhead", "text": "Other loads"},
            line_load_table("Line loads", "Uniform or partial line loads (plf); give an eccentricity for loads on the "
                            "ledge."),
            moment_table(),
            boolean("pattern_live", "Pattern live load (span and overhangs loaded separately)", advanced=True),
            note("Lateral (out-of-plane) wind or barrier loads on the wall are not analysed, and ledge reinforcement "
                 "(hanger, ledge flexure, punching) is not designed by this program; check them separately."),
        ], keywords=["load"])

    def validate(self, model):
        out = []
        sec = model.get("section", {})
        pts = get_path(model, "loads.points", []) or []
        lines = get_path(model, "loads.lines", []) or []
        if (pts or lines) and not any(p.get("ecc_in") for p in pts) and not any(ln.get("ecc_in") for ln in lines):
            out.append({"path": "loads.points", "level": "warning",
                        "message": "no load has an eccentricity: ledge loads produce torsion"})
        h = (sec.get("stem_height") or 0) + (sec.get("flange_thickness") or 0)
        t = sec.get("stem_thickness") or 1
        if h / t > 15:
            out.append({"path": "section.stem_thickness", "level": "warning",
                        "message": f"slender wall (height/thickness {h / t:.0f}): check lateral stability separately"})
        return out

    def new(self, length_ft=None, name=None, height_in=None, wall_in=None, ledge_projection_in=None,
            ledge_depth_in=None, ledge_side=None, tee_spacing_ft=None, first_tee_ft=None, tee_D_k=None, tee_L_k=None,
            tee_offset_in=None, fc_psi=None, fci_psi=None, overrides=None):
        """New spandrel. height_in = overall height; tee_*: one reaction per tee stem at tee_spacing_ft from
        first_tee_ft (default half a spacing), bearing tee_offset_in from the wall face (default half the ledge)."""
        m = self.template()
        self._common(m, length_ft, name, fc_psi, fci_psi)
        sec = m["section"]
        for k, v in (("stem_thickness", wall_in), ("flange_width", ledge_projection_in),
                     ("flange_thickness", ledge_depth_in), ("flange_side", ledge_side)):
            if v is not None:
                sec[k] = v
        if height_in is not None:
            sec["stem_height"] = float(height_in) - sec["flange_thickness"]
        if any(v is not None for v in (tee_spacing_ft, first_tee_ft, tee_D_k, tee_L_k, tee_offset_in)) or \
                length_ft is not None:
            old = m["loads"]["points"]
            sp = tee_spacing_ft or (old[1]["x_ft"] - old[0]["x_ft"] if len(old) > 1 else 5.0)
            x = first_tee_ft if first_tee_ft is not None else sp / 2
            D = tee_D_k if tee_D_k is not None else (old[0].get("D_k", 0.0) if old else 0.0)
            Lk = tee_L_k if tee_L_k is not None else (old[0].get("L_k", 0.0) if old else 0.0)
            off = tee_offset_in if tee_offset_in is not None else sec["flange_width"] / 2
            e = sec["stem_thickness"] / 2 + off
            pts = []
            while x < m["length_ft"] - 1e-6:
                pts.append({"x_ft": round(x, 4), "ecc_in": e, "D_k": D, "L_k": Lk})
                x += sp
            m["loads"]["points"] = pts
        return self._finish(m, overrides)


PRODUCT = Spandrel()
new = PRODUCT.new
template = PRODUCT.template
form = PRODUCT.form
