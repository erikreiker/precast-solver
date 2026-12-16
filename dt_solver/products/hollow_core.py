"""Hollow core slab: extruded plank with cores, strands at the bottom, no stirrups (Vc must carry the
shear). Eriksson reports forces per foot of width; dt_solver keeps whole-slab values.

    from dt_solver.products import hollow_core
    m = hollow_core.new(length_ft=30, width_in=48, thickness_in=8, strands=7, live_psf=100)
"""
from .base import (Product, criteria_section, handling_section, integer, line_load_table, materials_section,
                   member_section, moment_table, choice, boolean, note, num, point_load_table, reinforcement_section, section,
                   spread, strand_area, strands_section, topping_section, uniform_psf_fields)
from .loads import lines_to_psf


class HollowCore(Product):
    CHECK_DEFAULTS = {'bearing': {'start.width_in': 48.0, 'end.width_in': 48.0}}
    key = "hollow_core"
    title = "Hollow core slab"
    short = "Extruded plank with cores; uniform loads in psf, shear without stirrups."
    kinds = ("hollow core",)
    sample = "Hollow core 8in 30ft.json"
    highlight_keys = ("flexure", "shear", "service", "camber", "live_deflection", "per_foot")
    icon = ('<rect x="6" y="18" width="108" height="26" rx="1" fill="currentColor" fill-opacity=".18" '
            'stroke="currentColor" stroke-width="2"/><g fill="none" stroke="currentColor" stroke-width="1.5">'
            '<ellipse cx="20" cy="31" rx="6" ry="8"/><ellipse cx="40" cy="31" rx="6" ry="8"/>'
            '<ellipse cx="60" cy="31" rx="6" ry="8"/><ellipse cx="80" cy="31" rx="6" ry="8"/>'
            '<ellipse cx="100" cy="31" rx="6" ry="8"/></g>')

    def normalize(self, model):
        return lines_to_psf(model)

    def section_form(self):
        return section("section", "Cross-section", "Slab with evenly spaced cores.", [
            num("section.width", "Slab width", "in", min=1),
            num("section.thickness", "Slab thickness", "in", min=1),
            integer("section.core_count", "Number of cores", "", min=0),
            choice("section.core_shape", "Core shape", [("ellipse", "Round / oval"), ("rectangle", "Rectangular")],
                   default="ellipse"),
            num("section.core_width", "Core width", "in", min=0),
            num("section.core_height", "Core height", "in", min=0),
            num("section.core_bottom", "Bottom of the cores above the soffit", "in", min=0),
            num("section.first_core", "First core centre from the left edge", "in", min=0),
            num("section.last_core", "Last core centre from the right edge", "in", min=0),
        ], keywords=["core", "slab", "section"])

    def sections(self):
        return [member_section(), self.section_form(),
                topping_section(intro="Optional composite topping. 0 = untopped plank."), materials_section(),
                strands_section("Strands in the webs between the cores, near the bottom.", pattern_modes=("grid",)),
                reinforcement_section(intro="Hollow core normally has no stirrups; bars are rare."),
                self.loads_form(), handling_section(), criteria_section()]

    def loads_form(self):
        return section("loads", "Loads", "Self weight and topping weight are added automatically.", [
            note("Area loads act over the slab width (the topping width when topped).", dynamic="load_width"),
            *uniform_psf_fields("Partitions, ceiling, finishes."),
            {"type": "subhead", "text": "Other loads"},
            line_load_table("Line loads"), point_load_table(), moment_table(),
            boolean("pattern_live", "Pattern live load (span and overhangs loaded separately)", advanced=True),
        ], keywords=["load"])

    def validate(self, model):
        out = []
        s = model.get("section", {})
        try:
            n, w, cw = int(s["core_count"]), s["width"], s["core_width"]
            if n > 1:
                pitch = (w - s["first_core"] - s["last_core"]) / (n - 1)
                if pitch <= cw:
                    out.append({"path": "section.core_width", "level": "error",
                                "message": f"cores overlap (pitch {pitch:.2f} in, core width {cw:g} in)"})
            if s["core_bottom"] + s["core_height"] >= s["thickness"]:
                out.append({"path": "section.core_height", "level": "error",
                            "message": "cores reach the top of the slab"})
            if n and (s["first_core"] < cw / 2 or s["last_core"] < cw / 2):
                out.append({"path": "section.first_core", "level": "error",
                            "message": "edge core breaks through the side of the slab"})
        except (KeyError, TypeError, ValueError):
            pass
        if (model.get("stirrups") or {}).get("zones"):
            out.append({"path": "stirrups.zones", "level": "warning",
                        "message": "stirrups cannot be placed in extruded hollow core"})
        return out

    def new(self, length_ft=None, name=None, width_in=None, thickness_in=None, strands=None, strand_diameter_in=None,
            strand_y_in=None, pull=None, fc_psi=None, fci_psi=None, sdl_psf=None, live_psf=None, overrides=None):
        """New hollow core. strands: number of strands (spread between the cores at strand_y_in, default
        1.75 in) or an explicit strand list."""
        m = self.template()
        self._common(m, length_ft, name, fc_psi, fci_psi)
        s = m["section"]
        if width_in is not None:
            s["width"] = float(width_in)
        if thickness_in is not None:
            s["thickness"] = float(thickness_in)
        if strands is not None or strand_diameter_in is not None or strand_y_in is not None:
            old = m["strands"]["list"]
            dia = strand_diameter_in or (old[0]["diameter_in"] if old else 0.5)
            p = pull if pull is not None else m["strands"].get("pull", 0.70)
            if isinstance(strands, list):
                m["strands"]["list"] = [dict(q) for q in strands]
            else:
                n = strands if strands is not None else len(old)
                y = strand_y_in if strand_y_in is not None else (old[0]["y_in"] if old else 1.75)
                xs = web_centres(s, n)
                m["strands"]["list"] = [{"x_in": round(x, 4), "y_in": y, "area_in2": strand_area(dia), "diameter_in": dia,
                                         "pull": p, "debond_start_in": 0.0, "debond_end_in": 0.0} for x in xs]
        for k, v in (("sdl", sdl_psf), ("live", live_psf)):
            if v is not None:
                m.setdefault("loads", {})[k + "_psf"] = float(v)
        return self._finish(m, overrides)


def web_centres(s, n):
    """n strand positions in the webs between the cores (symmetric pick), else spread over the width."""
    k, w, cw = int(s.get("core_count") or 0), s["width"], s.get("core_width") or 0
    if k < 1:
        return spread(2.0, w - 2.0, n)
    cs = [s["first_core"]] if k == 1 else spread(s["first_core"], w - s["last_core"], k)
    edges = [0.0] + [e for c in cs for e in (c - cw / 2, c + cw / 2)] + [w]
    webs = [(edges[i] + edges[i + 1]) / 2 for i in range(0, len(edges), 2)]
    if n > len(webs):
        return spread(webs[0], webs[-1], n)
    return [webs[round(i)] for i in spread(0, len(webs) - 1, n)] if n > 1 else [webs[len(webs) // 2]]


PRODUCT = HollowCore()
new = PRODUCT.new
template = PRODUCT.template
form = PRODUCT.form
