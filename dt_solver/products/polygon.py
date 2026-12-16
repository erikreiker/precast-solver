"""Custom section: any outline (polygon) with voids and shear-web polygons; for beams, box girders,
columns used as beams and shapes the other products do not cover.

    from dt_solver.products import polygon
    m = polygon.new(outline=[[0, 0], [16, 0], [16, 32], [0, 32]], length_ft=30)
"""
from .base import (Product, criteria_section, handling_section, line_load_table, materials_section, member_section,
                   moment_table, point_load_table, reinforcement_section, section, strands_section, topping_section,
                   widget, boolean)


class Polygon(Product):
    key = "polygon"
    title = "Custom section (polygon)"
    short = "Any outline with voids: rectangular beams, box beams, special shapes."
    kinds = ("polygon",)
    sample = "Polygon rectangular beam 30ft.json"
    highlight_keys = ("flexure", "shear", "torsion", "service", "camber", "live_deflection")
    icon = ('<path d="M20 56H100V40L86 34V8H34V34L20 40Z" fill="currentColor" fill-opacity=".18" stroke="currentColor" '
            'stroke-width="2" stroke-linejoin="round"/><g fill="currentColor"><circle cx="20" cy="56" r="2.5"/>'
            '<circle cx="100" cy="56" r="2.5"/><circle cx="100" cy="40" r="2.5"/><circle cx="86" cy="34" r="2.5"/>'
            '<circle cx="86" cy="8" r="2.5"/><circle cx="34" cy="8" r="2.5"/><circle cx="34" cy="34" r="2.5"/>'
            '<circle cx="20" cy="40" r="2.5"/></g>')

    def section_form(self):
        return section("section", "Cross-section", "Outline points in order around the section, y = 0 at the bottom.", [
            widget("polygon", "Section outline", "One point per line as 'x, y' (in). Separate several voids or shear "
                   "webs with a blank line.", path="section"),
        ], keywords=["outline", "polygon", "section", "void"])

    def sections(self):
        return [member_section(), self.section_form(), topping_section(), materials_section(),
                strands_section("Strand positions, x from the left of the outline, y from the bottom.",
                                pattern_modes=("grid",)),
                reinforcement_section(),
                section("loads", "Loads", "Self weight and topping are added automatically.", [
                    line_load_table(), point_load_table(), moment_table(),
                    boolean("pattern_live", "Pattern live load (span and overhangs loaded separately)", advanced=True)],
                        keywords=["load"]),
                handling_section(), criteria_section()]

    def validate(self, model):
        out = []
        sec = model.get("section", {})
        if len(sec.get("outline") or []) < 3:
            out.append({"path": "section", "level": "error", "message": "the outline needs at least 3 points"})
        for i, v in enumerate(sec.get("voids") or []):
            if len(v) < 3:
                out.append({"path": "section", "level": "error", "message": f"void {i + 1} needs at least 3 points"})
        return out

    def new(self, length_ft=None, name=None, outline=None, voids=None, shear=None, fc_psi=None, fci_psi=None,
            overrides=None):
        m = self.template()
        self._common(m, length_ft, name, fc_psi, fci_psi)
        if outline is not None:
            m["section"]["outline"] = [list(p) for p in outline]
        if voids is not None:
            m["section"]["voids"] = [[list(p) for p in v] for v in voids]
        if shear is not None:
            m["section"]["shear"] = [[list(p) for p in v] for v in shear]
        return self._finish(m, overrides)


PRODUCT = Polygon()
new = PRODUCT.new
template = PRODUCT.template
form = PRODUCT.form
