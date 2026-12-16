"""Stadium riser: stepped seating unit (decks on legs), unsymmetric -> biaxial bending with an inclined
neutral axis.

    from dt_solver.products import stadium_riser
    m = stadium_riser.new(length_ft=40, rises=2, rise_height_in=16)
"""
from .base import (Product, criteria_section, handling_section, integer, line_load_table, materials_section,
                   member_section, moment_table, num, point_load_table, reinforcement_section, section,
                   strands_section, boolean, get_path, topping_section)


class StadiumRiser(Product):
    key = "stadium_riser"
    title = "Stadium riser"
    short = "Stepped seating unit on legs; unsymmetric (biaxial) bending."
    kinds = ("stadium riser",)
    sample = "Stadium riser 2-rise 35ft.json"
    highlight_keys = ("flexure", "shear", "live_deflection", "service", "camber", "torsion")
    icon = ('<path d="M6 44H40V56H48V30H82V42H90V14H114V8H86V24H52V36H18V44" fill="none" stroke="currentColor" '
            'stroke-width="2" stroke-linejoin="round"/><path d="M6 44H40V56H48V30H82V42H90V14H114V8H86V24H52V36H6Z" '
            'fill="currentColor" fill-opacity=".18"/>')

    def section_form(self):
        return section("section", "Cross-section", "Each rise is a deck (tread) carried by a leg; deck tops slope "
                       "toward the open end.", [
            integer("section.rises", "Number of rises", "", min=1, max=6),
            num("section.rise_height", "Rise height", "in", min=0),
            num("section.top_rise_height", "Top rise height", "in", min=0),
            num("section.deck_length", "Deck (tread) length", "in", min=1),
            num("section.deck_thickness", "Deck thickness", "in", min=0.5),
            num("section.deck_slope", "Deck slope (drop over its length)", "in", min=0, advanced=True),
            num("section.leg_width", "Leg width at the top", "in", min=0.5),
            num("section.leg_slope", "Leg taper (narrower at the bottom by)", "in", min=0, advanced=True),
            num("section.leg_extension", "Leg extension below the deck", "in", min=0),
        ], keywords=["rise", "deck", "leg", "section"])

    def sections(self):
        return [member_section(), self.section_form(), materials_section(),
                strands_section("Strands in the legs.", pattern_modes=("grid",)), reinforcement_section(),
                section("loads", "Loads", "Self weight is added automatically. Seating live load as a line load (plf).", [
                    line_load_table(), point_load_table(), moment_table(),
                    boolean("unsymmetric_bending", "Unsymmetric bending (laterally unrestrained)",
                            "Keep on for risers: biaxial bending with an inclined neutral axis.", default=True),
                    boolean("pattern_live", "Pattern live load (span and overhangs loaded separately)", advanced=True)],
                        keywords=["load"]),
                handling_section(), topping_section(intro="Risers are normally untopped; leave the thickness at 0."),
                criteria_section()]

    def validate(self, model):
        if not model.get("unsymmetric_bending", True):
            return [{"path": "unsymmetric_bending", "level": "warning",
                     "message": "unsymmetric bending is off: a riser bends about an inclined axis"}]
        return []

    def new(self, length_ft=None, name=None, rises=None, rise_height_in=None, deck_length_in=None, live_plf=None,
            fc_psi=None, fci_psi=None, overrides=None):
        m = self.template()
        self._common(m, length_ft, name, fc_psi, fci_psi)
        for k, v in (("rises", rises), ("rise_height", rise_height_in), ("deck_length", deck_length_in)):
            if v is not None:
                m["section"][k] = v
        if live_plf is not None:
            lines = get_path(m, "loads.lines", []) or []
            if lines:
                lines[0]["L_plf"] = float(live_plf)
            else:
                m["loads"]["lines"] = [{"start_ft": 0.0, "end_ft": m["length_ft"], "ecc_in": 0.0, "L_plf": float(live_plf)}]
        return self._finish(m, overrides)


PRODUCT = StadiumRiser()
new = PRODUCT.new
template = PRODUCT.template
form = PRODUCT.form
