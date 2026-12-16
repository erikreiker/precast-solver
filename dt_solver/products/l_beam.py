"""L-girder (L beam): a stem with one ledge; the one-sided ledge load makes torsion a primary check.

    from dt_solver.products import l_beam
    m = l_beam.new(length_ft=36, depth_in=40, ledge_D_plf=2760, ledge_L_plf=1180)
"""
from .base import note, num, section
from .inverted_tee import Girder


class LBeam(Girder):
    CHECK_DEFAULTS = {'bearing': {'start.width_in': 20.0, 'end.width_in': 20.0}, 'dap': {'bars.As.size': '#7', 'bars.As.qty': 4, 'bars.As.legs': 1, 'bars.Ash.size': '#9', 'bars.Ash.qty': 4, 'bars.Ash.legs': 1, 'bars.Av.size': '#5', 'bars.Av.qty': 2, 'bars.Av.legs': 2, 'bars.Ah.size': '#5', 'bars.Ah.qty': 2, 'bars.Ah.legs': 2}}
    key = "l_beam"
    title = "L-girder (L beam)"
    short = "One ledge at the edge of a floor: eccentric ledge loads and torsion govern."
    kinds = ("L beam", "l beam")
    sample = "L beam girder 50ft.json"
    primary = True
    ledge_sides = ("left",)
    ledge_sign = {"left": 1}       # as Eriksson's L beam files: + toward the ledge
    ecc_help = "+ = toward the ledge (as Eriksson)"
    highlight_keys = ("torsion", "flexure", "shear", "dap", "bearing", "service", "camber", "release", "shortening")
    icon = ('<path d="M24 56H100V6H68V40H24Z" fill="currentColor" fill-opacity=".18" stroke="currentColor" '
            'stroke-width="2" stroke-linejoin="round"/><g fill="currentColor"><circle cx="36" cy="50" r="2"/>'
            '<circle cx="56" cy="50" r="2"/><circle cx="76" cy="50" r="2"/><circle cx="92" cy="50" r="2"/></g>'
            '<path d="M36 36v-8M32 32l4 4 4-4" fill="none" stroke="currentColor" stroke-width="2"/>'
            '<path d="M84 16a10 10 0 1 1-8 4" fill="none" stroke="currentColor" stroke-width="1.5"/>')

    def normalize(self, model):
        sec = model.get("section", {})
        # one ledge: keep both thickness keys equal so the depth follows the ledge
        # (only when that cannot change the depth: the missing right ledge is not deeper than the left one)
        if (sec.get("stem_from_right") in (0, 0.0) and sec.get("flange_left_thickness") is not None
                and (sec.get("flange_right_thickness") or 0) <= sec["flange_left_thickness"]):
            sec["flange_right_thickness"] = sec["flange_left_thickness"]
        return model

    def section_form(self):
        return section("section", "Cross-section", "Stem at one edge and a single ledge on the other side. With the "
                       "stem offset at 0 the stem is at the right edge and the ledge on the left.", [
            num("section.flange_width", "Bottom width (stem + ledge)", "in", min=1),
            num("section.stem_width", "Stem width", "in", min=1),
            num("section.flange_left_thickness", "Ledge depth", "in", min=0,
                mirror=["section.flange_right_thickness"]),
            num("section.stem_height", "Stem height above the ledge", "in", "Total depth = ledge depth + stem height.",
                min=1),
            num("section.stem_from_right", "Stem offset from the right edge", "in",
                "0 = stem at the right edge, ledge on the left.", min=0, default=0, advanced=True),
            note("Ledge projection = bottom width − stem width.", dynamic="ledge_projection"),
        ], keywords=["ledge", "flange", "stem", "section"])

    def validate(self, model):
        out = super().validate(model)
        sec = model.get("section", {})
        if sec.get("stem_from_right") is None:
            out.append({"path": "section.stem_from_right", "level": "warning",
                        "message": "stem is centred: that is an inverted tee, not an L beam (set the offset to 0)"})
        return out

    def new(self, length_ft=None, name=None, depth_in=None, flange_width_in=None, stem_width_in=None, ledge_in=None,
            topping_in=None, haunch_in=None, strand_rows=None, strand_diameter_in=None, pull=None, fc_psi=None,
            fci_psi=None, sdl_plf=None, live_plf=None, ledge_D_plf=None, ledge_Dnc_plf=None, ledge_L_plf=None,
            ledge_offset_in=None, overrides=None):
        """New L beam (stem at the right edge, ledge on the left). Same arguments as inverted_tee.new; the ledge
        loads act on the one ledge."""
        m = self.template()
        self._common(m, length_ft, name, fc_psi, fci_psi)
        self._girder_new(m, depth_in, flange_width_in, stem_width_in, ledge_in, topping_in, haunch_in, strand_rows,
                         strand_diameter_in, pull, sdl_plf, live_plf, ledge_D_plf, ledge_Dnc_plf, ledge_L_plf,
                         ledge_offset_in)
        return self._finish(self.normalize(m), overrides)


PRODUCT = LBeam()
new = PRODUCT.new
template = PRODUCT.template
form = PRODUCT.form
