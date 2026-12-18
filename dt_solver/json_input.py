"""Read a double tee from a plain JSON file in everyday units (ft, in, psi, plf/psf).

Example (every key except length_ft has a default -- the demo 12DT32-style tee):

{
  "name": "12DT32 50 ft",
  "length_ft": 50,
  "section": {"flange_width_in": 143.5, "flange_thickness_in": 2, "stem_height_in": 30,
              "stem_top_width_in": 7.75, "stem_bottom_width_in": 5.75, "stem_spacing_in": 72, "stems": 2},
  "concrete": {"fc_psi": 5000, "fci_psi": 3500, "unit_weight_pcf": 150},
  "topping": {"thickness_in": 3, "width_in": 144, "fc_psi": 4000},
  "strands": {"diameter_in": 0.5, "area_in2": 0.153, "fpu_psi": 270000, "pull": 0.70,
              "rows_in": [2, 4, 6, 8, 10],
              "debond": [{"row_in": 4, "length_in": 60}]},
  "bearing": {"start_in": 0, "end_in": 0, "length_in": 6},
  "loads": {"sdl_plf": 120, "live_plf": 750},
  "stripping": {"lift_in": 24, "multiplier": 1.4}
}

"strands.rows_in" are strand heights above the stem bottom, one strand per stem per row. Use
"strands.list" for any other layout: [{"x_in": .., "y_in": .., "debond_in": ..}, ...].
Harped strands: "strands.draping": [{"strand_ids": [9, 10], "points": [[x_in, y_in], ...]}] (strand
numbers as listed; the layout gives the height at the member ends, each point the height at x_in from
the start), or a "profile": [[x_in, y_in], ...] on a "strands.list" entry.
Loads can be given as *_psf (multiplied by the flange width) or *_plf. Keys: sdl (composite dead),
dnc (non-composite dead), live, roof_live, snow.
"""
import json

from .model import (DEFAULT_SERVICE, DEFAULT_STRENGTH, Concrete, Criteria, DeflectionMultipliers, DoubleTee,
                    HandlingStage, LineLoad, LoadCombination, LossOptions, MildSteel, PointLoad, PointMoment, StirrupZone, Strand,
                    StrandSteel, Topping)
from .shapes import DoubleTeeShape, HollowCoreShape, LedgerShape, PolygonShape, RiserShape, SpandrelShape

LOAD_KEYS = {"sdl": "D", "dnc": "Dnc", "live": "L", "roof_live": "Lr", "snow": "S", "roof": "R"}


SHAPES = {"inverted tee": LedgerShape, "l beam": LedgerShape, "spandrel": SpandrelShape,
          "hollow core": HollowCoreShape, "stadium riser": RiserShape, "polygon": PolygonShape}


def shape_from_dict(sec):
    """section.type: double tee (default) | inverted tee | l beam | spandrel | hollow core |
    stadium riser | polygon. For the non-double-tee types the remaining keys are the shape's own
    field names in inches (see shapes.py), e.g. {"type": "inverted tee", "flange_width": 40, ...}."""
    kind = sec.get("type", "double tee").lower()
    if kind in ("double tee", "single tee", "tee"):
        return DoubleTeeShape(
            flange_width=sec.get("flange_width_in", 143.5), flange_thickness=sec.get("flange_thickness_in", 2.0),
            stem_height=sec.get("stem_height_in", 30.0), stem_top_width=sec.get("stem_top_width_in", 7.75),
            stem_bottom_width=sec.get("stem_bottom_width_in", 5.75), stem_spacing=sec.get("stem_spacing_in", 72.0),
            stem_count=sec.get("stems", 2), first_stem=sec.get("first_stem_in"),
            chamfer_stem_flange=0.0, chamfer_stem_bottom=0.0)
    if kind not in SHAPES:
        raise ValueError(f"unknown section type {kind!r}; use one of: double tee, {', '.join(SHAPES)}")
    args = {k: v for k, v in sec.items() if k != "type"}
    if kind == "polygon":
        args = {"outline": [tuple(p) for p in args.get("outline", [])],
                "voids": [[tuple(p) for p in v] for v in args.get("voids", [])],
                "shear": [[tuple(p) for p in v] for v in args.get("shear", [])]}
    if kind == "l beam":
        args.setdefault("stem_from_right", 0.0)
        args.setdefault("kind", "L beam")
    return SHAPES[kind](**args)


TOP_KEYS = {"name", "length_ft", "section", "concrete", "topping", "strands", "bearing", "loads", "stripping",
            "transportation", "erection", "criteria", "roof_as_live", "unsymmetric_bending", "stirrups", "mild",
            "pattern_live", "source", "extras", "analysis_points", "extra_points_in"}

# ASTM A615 bars: size -> (area in2, diameter in)
BAR_SIZES = {3: (0.11, 0.375), 4: (0.20, 0.5), 5: (0.31, 0.625), 6: (0.44, 0.75), 7: (0.60, 0.875),
             8: (0.79, 1.0), 9: (1.00, 1.128), 10: (1.27, 1.27), 11: (1.56, 1.41)}


def _bar_size(q):
    if "size" in q:
        n = int(str(q["size"]).lstrip("#"))
        if n not in BAR_SIZES:
            raise ValueError(f"bar size #{n} is not a standard size (#3 - #11)")
        a, d = BAR_SIZES[n]
        return q.get("area_in2", a), q.get("diameter_in", d)
    return q["area_in2"], q.get("diameter_in", (4 * q["area_in2"] / 3.14159265) ** 0.5)


def _profile(q, L):
    """Strand list entry -> drape profile: "profile" [[x_in, y_in], ...] or up to two drape points
    "drape_x1_ft"/"drape_y1_in", "drape_x2_ft"/"drape_y2_in" (the GUI's columns)."""
    if q.get("profile"):
        return [tuple(p) for p in q["profile"]]
    pts = sorted((q[f"drape_x{k}_ft"] * 12.0, q[f"drape_y{k}_in"]) for k in (1, 2)
                 if q.get(f"drape_x{k}_ft") is not None and q.get(f"drape_y{k}_in") is not None)
    return [(0.0, q["y_in"])] + pts + [(L, q["y_in"])] if pts else None


def _drape_fields(s, L):
    """Inverse of _profile for to_dict: drape-point columns when they describe the profile exactly."""
    p = s.profile
    if not p:
        return {}
    inner = p[1:-1]
    if len(inner) <= 2 and p[0] == (0.0, s.y) and abs(p[-1][0] - L) < 1e-6 and p[-1][1] == s.y:
        out = {}
        for k, (x, y) in enumerate(inner, 1):
            out[f"drape_x{k}_ft"], out[f"drape_y{k}_in"] = x / 12.0, y
        return out
    return {"profile": [list(q) for q in p]}


def mild_from_dict(m, L, shape):
    """"mild": {"fy_psi", "Es_psi", "mesh_fy_psi",
                "bars":   [{"x_in", "y_in", "size": "#5" | "area_in2", "start_ft", "end_ft",
                            "start_anchor" / "end_anchor": straight | hook | headed | mechanical}],
                "groups": [{"size", "rows", "columns", "bottom_in", "top_in" (heights; one row sits midway),
                            "x_left_in", "x_right_in" (from the left edge), "start_ft", "end_ft"}],
                "mesh":   [{"orientation": horizontal | vertical, "at_in" (height, or x for vertical),
                            "from_in", "to_in" (x range, or height range), "spacing_in", "wire_area_in2",
                            "start_ft", "end_ft", "use_for_flexure"}]}
    Bars run the full length unless start_ft / end_ft (from the member start) are given."""
    from .model import MildBar
    from .ebf_import import _wires
    out = []
    span = lambda q: (q.get("start_ft", 0.0) * 12.0, q.get("end_ft", L / 12.0) * 12.0)
    for q in m.get("bars", []):
        a, dia = _bar_size(q)
        s, e = span(q)
        out.append(MildBar(q["x_in"], q["y_in"], a, dia, s, e, start_anchor=q.get("start_anchor", "straight"),
                           end_anchor=q.get("end_anchor", "straight")))
    for g in m.get("groups", []):
        a, dia = _bar_size(g)
        s, e = span(g)
        rows, cols = g.get("rows", 1), g.get("columns", 1)
        yb, yt = g.get("bottom_in", g.get("y_in")), g.get("top_in", g.get("y_in"))
        ys = [(yb + yt) / 2] if rows == 1 else [yb + (yt - yb) * k / (rows - 1) for k in range(rows)]
        xl, xr = g["x_left_in"], g.get("x_right_in", g["x_left_in"])
        xs = [(xl + xr) / 2] if cols == 1 else [xl + (xr - xl) * k / (cols - 1) for k in range(cols)]
        out += [MildBar(x, y, a, dia, s, e, start_anchor=g.get("start_anchor", "straight"),
                        end_anchor=g.get("end_anchor", "straight")) for y in ys for x in xs]
    for w in m.get("mesh", []):
        a = w.get("wire_area_in2", 0.04)
        s, e = span(w)
        pos = _wires(w["from_in"], w["to_in"], w["spacing_in"])
        pts = [(p, w["at_in"]) for p in pos] if w.get("orientation", "horizontal") == "horizontal" else \
              [(w["at_in"], p) for p in pos]
        out += [MildBar(x, y, a, (4 * a / 3.14159265) ** 0.5, s, e, kind="mesh",
                        use_for_flexure=w.get("use_for_flexure", True),
                        cross_spacing=w.get("cross_spacing_in", 0.0) or 0.0) for x, y in pts]
    for q in m.get("wires", []):   # individual mesh wires (as written by to_dict)
        a = q.get("area_in2", 0.04)
        s, e = span(q)
        out.append(MildBar(q["x_in"], q["y_in"], a, (4 * a / 3.14159265) ** 0.5, s, e, kind="mesh",
                           use_for_flexure=q.get("use_for_flexure", True),
                           cross_spacing=q.get("cross_spacing_in", 0.0) or 0.0))
    unknown = set(m) - {"fy_psi", "Es_psi", "mesh_fy_psi", "bars", "groups", "mesh", "wires"}
    if unknown:
        raise ValueError(f"unknown mild key(s): {', '.join(sorted(unknown))}")
    return out
LOAD_ITEM_KEYS = {k + s for k in LOAD_KEYS for s in ("_plf", "_psf")} | {"lines", "points", "moments"}


ROW_LISTS = ("strands.list", "strands.groups", "strands.draping", "mild.bars", "mild.groups", "mild.mesh", "mild.wires",
             "stirrups.zones", "loads.lines", "loads.points", "loads.moments")


def _drop_blanks(d):
    """Blank (null) cells of table rows and blank uniform loads mean "not given" (the key's default), as
    the GUI writes them. Returns a shallow-copied dict; the caller's model is not changed."""
    d = dict(d)
    for path in ROW_LISTS:
        top, key = path.split(".")
        rows = (d.get(top) or {}).get(key) if isinstance(d.get(top), dict) else None
        if isinstance(rows, list):
            d[top] = dict(d[top])
            d[top][key] = [{k: v for k, v in r.items() if v is not None} if isinstance(r, dict) else r for r in rows]
    if isinstance(d.get("loads"), dict):
        d["loads"] = {k: v for k, v in d["loads"].items() if v is not None}
    return d


# allowed values of the criteria's string options (a typo such as "fiber" must not fall back silently)
CRITERIA_ENUMS = {
    "transfer_supports": ("lifts", "ends"),
    "torsion_method": ("ACI", "PCI", "Slender"),
    "mixed_pull_fse": ("absolute", "proportional"),
    "shear_d_hogging": ("conservative", "eriksson"),
    "torsion_over_tnmax": ("no_concrete", "eriksson"),
    "vci_mcre": ("aci", "eriksson"),
    "vci_vi": ("aci", "eriksson"),
    "live_defl_cracked": ("pci", "bilinear", "fibre"),
    "camber_lt": ("camber", "final"),
    "lt_iteration": ("fixed_point", "eriksson"),
    "debond_dev_ends": ("strand", "end"),
    "strand_dev_scope": ("ld", "lt_ld"),
    "cracked_prestress": ("consistent", "eriksson"),
    "hogging_defl_icr": ("uncracked", "eriksson"),
    "crack_control_bars": ("tension_layer", "any"),
    "crack_control_cover": ("tension_face", "nearest"),
    "crack_spacing_negative": ("zero", "eriksson"),
    "comp_zone_steel": ("none", "eriksson"),
    "strand_curve": ("pci", "eriksson"),
    "phi_dev_transition": ("min", "interpolate"),
    "phi_dev_weight": ("force", "area"),
    "bar_cover": ("fixed", "section"),
    "bar_dev_compression": ("tension", "aci", "eriksson"),
    "deflection_integration": ("exact", "stations"),
    "live_defl_cases": ("all", "L"),
    "total_defl_dead": ("full", "combination"),
    "lambda_rules": ("conservative", "eriksson"),
    "per_foot_width": ("slab", "topping"),
    "stirrup_credit": ("spacing", "eriksson"),
    "service_class_fibre": ("bottom", "any"),
    "slender_flexure_region": ("none", "eriksson"),
    "drape_slope_tie": ("right", "fraction"),
    "vp_sign": ("oppose", "magnitude"),
    "torsion_xxy_split": ("max", "eriksson"),
    "debond_point_test": ("distance", "fraction"),
    "vs_cap": ("cap", "eriksson"),
    "shear_fy_limit": ("aci", "eriksson"),
    "hs_demand": ("total", "composite"),
    "hs_method": ("ACI", "PCI"),
    "hs_fc": ("precast", "weakest"),
    "topping_strands": ("none", "inplace"),
}
LOSS_ENUMS = {"method": ("PCI", "MANUAL"), "relaxation_pull": ("strand", "average"),
              "early_relaxation": ("magura", "eriksson"), "relaxation_constants": ("pci", "eriksson"),
              "handling_losses": ("construction", "release")}


def check_criteria_enums(crit):
    """Raise ValueError for an unknown value of a string criteria option."""
    bad = [f"criteria.{k} = {getattr(crit, k)!r} (allowed: {', '.join(v)})"
           for k, v in CRITERIA_ENUMS.items() if getattr(crit, k, v[0]) not in v]
    bad += [f"criteria.losses.{k} = {getattr(crit.losses, k)!r} (allowed: {', '.join(v)})"
            for k, v in LOSS_ENUMS.items()
            if (getattr(crit.losses, k, v[0]).upper() if k == "method" else getattr(crit.losses, k, v[0])) not in v]
    if bad:
        raise ValueError("unknown option value(s): " + "; ".join(bad))


def from_dict(d):
    d = _drop_blanks(d)
    unknown = set(d) - TOP_KEYS
    if unknown:
        raise ValueError(f"unknown input key(s): {', '.join(sorted(unknown))} (allowed: {', '.join(sorted(TOP_KEYS))})")
    unknown = set(d.get("loads", {})) - LOAD_ITEM_KEYS
    if unknown:
        raise ValueError(f"unknown load key(s): {', '.join(sorted(unknown))}; use <case>_plf / <case>_psf with case in "
                         f"{', '.join(LOAD_KEYS)}, or 'lines' / 'points'")
    if "length_ft" not in d:
        raise ValueError("length_ft is required")
    sec = d.get("section", {})
    shape = shape_from_dict(sec)
    c = d.get("concrete", {})
    concrete = Concrete(fc=c.get("fc_psi", 5000.0), fci=c.get("fci_psi", 3500.0),
                        unit_weight=c.get("unit_weight_pcf", 150.0), Ec=c.get("Ec_psi"), Eci=c.get("Eci_psi"),
                        lightweight_lambda=c.get("lambda", 1.0), lambda_initial=c.get("lambda_initial"))
    t = d.get("topping", {})
    topping = Topping()
    if t.get("thickness_in", 0) > 0:
        g = shape.geometry()
        topping = Topping(thickness=t["thickness_in"], width=t.get("width_in", g.xmax - g.xmin),
                          haunch_thickness=t.get("haunch_in", 0.0), haunch_width=t.get("haunch_width_in", 0.0),
                          alignment=t.get("alignment", "center"), offset=float(t.get("offset_in") or 0.0),
                          concrete=Concrete(fc=t.get("fc_psi", 4000.0), fci=0.0,
                                            unit_weight=t.get("unit_weight_pcf", 150.0), Ec=t.get("Ec_psi")),
                          composite=t.get("composite", True), add_weight=t.get("add_weight", True))
    s = d.get("strands", {})
    dia, area = s.get("diameter_in", 0.5), s.get("area_in2", 0.153)
    strands = []
    if "list" in s:
        for i, q in enumerate(s["list"]):
            strands.append(Strand(x=q["x_in"], y=q["y_in"], area=q.get("area_in2", area), diameter=q.get("diameter_in", dia),
                                  debond_start=q.get("debond_start_in", q.get("debond_in", 0.0)),
                                  debond_end=q.get("debond_end_in", q.get("debond_in", 0.0)), id=i + 1,
                                  pull=q.get("pull"),
                                  profile=_profile(q, d["length_ft"] * 12.0)))
    elif "groups" in s:
        # Eriksson-style groups: rows x columns, columns spread evenly between x_left_in and x_right_in
        for g in s["groups"]:
            cols = g.get("columns", 1)
            xl, xr = g["x_left_in"], g.get("x_right_in", g["x_left_in"])
            xs = [xl] if cols == 1 else [xl + (xr - xl) * k / (cols - 1) for k in range(cols)]
            for r in range(g.get("rows", 1)):
                for x in xs:
                    strands.append(Strand(x=x, y=g["bottom_row_in"] + r * g.get("row_spacing_in", 2.0),
                                          area=g.get("area_in2", area), diameter=g.get("diameter_in", dia),
                                          debond_start=g.get("debond_in", 0.0), debond_end=g.get("debond_in", 0.0),
                                          id=len(strands) + 1, pull=g.get("pull")))
    else:
        debond = {round(b["row_in"], 4): b for b in s.get("debond", [])}
        for y in s.get("rows_in", [2, 4, 6, 8, 10]):
            for xc in shape.stem_centres():
                b = debond.get(round(y, 4), {})
                L0 = b.get("length_in", 0.0)
                strands.append(Strand(x=xc, y=y, area=area, diameter=dia, debond_start=b.get("start_in", L0),
                                      debond_end=b.get("end_in", L0), id=len(strands) + 1))
    # draping (harped strands), as Eriksson: the layout places the strands at the member ends and each
    # drape point sets their height there: [{"strand_ids": [9, 10], "points": [[x_in, y_in], ...]}]
    for dr in s.get("draping", []):
        pts = sorted(tuple(p) for p in dr.get("points", []))
        for sid in dr.get("strand_ids", []):
            if not 1 <= sid <= len(strands):
                raise ValueError(f"draping: strand {sid} does not exist (1..{len(strands)})")
            q = strands[sid - 1]
            q.profile = [(0.0, q.y)] + pts + [(d["length_ft"] * 12.0, q.y)]
    steel = StrandSteel(fpu=s.get("fpu_psi", 270000.0), Eps=s.get("Eps_psi", 28.5e6 if s.get("pci_modulus") else 29.0e6),
                        pull=s.get("pull", 0.70), low_relaxation=s.get("low_relaxation", True))

    L = d["length_ft"] * 12.0
    geo = shape.geometry()
    width_ft = (topping.width if topping.present else geo.xmax - geo.xmin) / 12.0
    loads = d.get("loads", {})
    w = {}
    for k, case in LOAD_KEYS.items():
        v = loads.get(k + "_plf", 0.0) + loads.get(k + "_psf", 0.0) * width_ft
        if v:
            w[case] = v / 12.0
    line_loads = [LineLoad(0.0, L, w)] if w else []
    # general line loads: {"start_ft", "end_ft", "<case>_plf", "<case>_plf_end", "ecc_in"}; case = D Dnc L Lr S R W E
    for ln in loads.get("lines", []):
        w0 = {c: ln.get(c + "_plf", 0.0) / 12.0 for c in CASES if ln.get(c + "_plf")}
        w1 = {c: ln.get(c + "_plf_end", ln.get(c + "_plf", 0.0)) / 12.0 for c in CASES
              if ln.get(c + "_plf_end", ln.get(c + "_plf"))}
        x0 = ln.get("start_ft", 0.0) * 12.0
        x1 = ln.get("end_ft", d["length_ft"]) * 12.0
        line_loads.append(LineLoad(x0, x1, w0, w1, ln.get("ecc_in", 0.0), ln.get("ecc_end_in")))
    point_loads = []
    for p in loads.get("points", []):
        P = {}
        for k, v in p.items():
            if k.endswith("_k"):
                case = LOAD_KEYS.get(k[:-2], k[:-2])
                P[case] = P.get(case, 0.0) + v * 1000.0
        point_loads.append(PointLoad(p["x_ft"] * 12.0, P, p.get("ecc_in", 0.0)))
    # applied moments: {"x_ft", "<case>_kft"}; positive drops the sagging moment across x (as Eriksson)
    point_moments = []
    for p in loads.get("moments", []):
        M = {}
        for k, v in p.items():
            if k.endswith("_kft"):
                case = LOAD_KEYS.get(k[:-4], k[:-4])
                M[case] = M.get(case, 0.0) + v * 12000.0
        point_moments.append(PointMoment(p["x_ft"] * 12.0, M))

    b = d.get("bearing", {})
    cr = d.get("criteria", {})
    lo = cr.get("losses", {})
    losses = LossOptions(method=lo.get("method", "PCI"), humidity=lo.get("humidity", cr.get("humidity", 70.0)),
                         time_release_hr=lo.get("time_release_hr", 8.0), time_erection_hr=lo.get("time_erection_hr", 720.0),
                         manual_initial=lo.get("manual_initial", 0.15), manual_final=lo.get("manual_final", 0.20),
                         relaxation_pull=lo.get("relaxation_pull", "strand"),
                         live_regain=bool(lo.get("live_regain", False)),
                         early_relaxation=lo.get("early_relaxation", "magura"),
                         relaxation_constants=lo.get("relaxation_constants", "pci"),
                         handling_losses=lo.get("handling_losses", "construction"))
    for k in ("Kes", "Kcir", "Kcr", "Ksh", "Kcr_initial"):   # PCI (Zia et al.) coefficients (Kcr 1.6 sand-lightweight)
        if lo.get(k) is not None:
            setattr(losses, k, float(lo[k]))
    combos = lambda key, default: ([LoadCombination(c["label"], dict(c["factors"]), c.get("include", True)) for c in cr[key]]
                                   if key in cr else [LoadCombination(c.label, dict(c.factors), c.include) for c in default])
    crit = Criteria(service_combos=combos("service_combos", DEFAULT_SERVICE),
                    strength_combos=combos("strength_combos", DEFAULT_STRENGTH), losses=losses)
    if "deflection" in cr:
        crit.deflection = DeflectionMultipliers(**cr["deflection"])
    for k, v in cr.items():
        if hasattr(crit, k) and k not in ("losses", "service_combos", "strength_combos", "deflection"):
            setattr(crit, k, v)
    check_criteria_enums(crit)

    def handling(key, default):
        h = d.get(key, {})
        lift = h.get("lift_in", default[1])
        return HandlingStage(h.get("include", default[0]), h.get("left_in", lift), h.get("right_in", lift),
                             h.get("multiplier", default[2]))

    mild = d.get("mild", {})
    member = DoubleTee(
        name=d.get("name", "double tee"), length=L, shape=shape, concrete=concrete, strands=strands,
        strand_steel=steel, topping=topping,
        bearing_start=b.get("start_in", 0.0), bearing_end=b.get("end_in", 0.0), bearing_length=b.get("length_in", 6.0),
        bearing_length_end=b.get("length_end_in"),
        line_loads=line_loads, point_loads=point_loads, point_moments=point_moments,
        pattern_live=d.get("pattern_live", False), source=d.get("source", "json"),
        stripping=handling("stripping", (True, 24.0, 1.4)),
        transportation=handling("transportation", (False, 24.0, 1.5)),
        erection=handling("erection", (False, 24.0, 1.2)),
        criteria=crit, roof_as_live=d.get("roof_as_live", True),
        unsymmetric_bending=d.get("unsymmetric_bending", shape.kind == "stadium riser"),
        stirrup_av_per_in=d.get("stirrups", {}).get("av_in2_per_ft", 0.0) / 12.0,
        # "stirrups": {"fy_psi" (the transverse steel: stirrups, torsion ties, horizontal-shear ties; default
        # 60000), "zones": [{"start_in", "length_in", "spacing_in", "av_in2" (all legs of one set), "symmetric"}]}
        mild=MildSteel(fy=d.get("stirrups", {}).get("fy_psi", 60000.0), Es=mild.get("Es_psi", 29.0e6)),
        stirrup_zones=[StirrupZone(z.get("start_in", 0.0), z["length_in"], z["spacing_in"], z["av_in2"],
                                   z.get("symmetric", False)) for z in d.get("stirrups", {}).get("zones", [])],
        bars=mild_from_dict(mild, L, shape),
        rebar_steel=MildSteel(fy=mild.get("fy_psi", 60000.0), Es=mild.get("Es_psi", 29.0e6)),
        mesh_steel=MildSteel(fy=mild.get("mesh_fy_psi", mild.get("fy_psi", 60000.0)), Es=mild.get("Es_psi", 29.0e6)),
    )
    # "extras": {"dap": {...}, "bearing": {...}} -- options of dt_solver.checks modules; a check with
    # "enabled": false keeps its inputs but is not run (the GUI's check switch)
    # user analysis locations (Eriksson's user points): "analysis_points": [{"x_ft", "label"}], or the
    # bare "extra_points_in": [x, ...] (inches from the member start)
    pts = [(float(p["x_ft"]) * 12.0, p.get("label") or "") for p in d.get("analysis_points", []) if p.get("x_ft") is not None]
    pts += [(float(x), "") for x in d.get("extra_points_in", [])]
    member.extra_points_in = [x for x, _ in pts]
    member.extra_point_labels = [lab for _, lab in pts]
    from . import checks
    checks.from_dict(active_extras(d.get("extras")), member)
    return member


CASES = ("D", "Dnc", "L", "Lr", "S", "R", "W", "E")


def active_extras(ex):
    """extras without the checks switched off ("enabled": false); the "enabled" key removed."""
    out = {}
    for k, v in (ex or {}).items():
        if isinstance(v, dict):
            if v.get("enabled") is False:
                continue
            v = {kk: vv for kk, vv in v.items() if kk != "enabled"}
        out[k] = v
    return out


def to_dict(dt):
    """DoubleTee model -> the JSON format read by from_dict (strands as an explicit list)."""
    from dataclasses import asdict, fields
    sh = dt.shape
    if sh.kind in ("double tee", "single tee", "multi-stem tee"):
        sec = {"type": "double tee", "flange_width_in": sh.flange_width, "flange_thickness_in": sh.flange_thickness,
               "stem_height_in": sh.stem_height, "stem_top_width_in": sh.stem_top_width,
               "stem_bottom_width_in": sh.stem_bottom_width, "stem_spacing_in": sh.stem_spacing,
               "stems": sh.stem_count, "first_stem_in": sh.first_stem}
    else:
        sec = {f.name: getattr(sh, f.name) for f in fields(sh)}
        sec["type"] = {"L beam": "l beam"}.get(sh.kind, sh.kind)
        if sec["type"] == "l beam":
            sec.pop("kind", None)
        elif "kind" in sec:
            sec.pop("kind")
        if sec["type"] == "polygon":
            sec = {"type": "polygon", "outline": [list(p) for p in sh.outline],
                   "voids": [[list(p) for p in v] for v in sh.voids], "shear": [[list(p) for p in v] for v in sh.shear]}
    c = dt.concrete
    out = {
        "name": dt.name, "length_ft": dt.length / 12.0, "section": sec,
        "concrete": {"fc_psi": c.fc, "fci_psi": c.fci, "unit_weight_pcf": c.unit_weight, "Ec_psi": c.Ec, "Eci_psi": c.Eci,
                     "lambda": c.lightweight_lambda,
                     **({"lambda_initial": c.lambda_initial} if c.lambda_initial is not None else {})},
        "strands": {"fpu_psi": dt.strand_steel.fpu, "Eps_psi": dt.strand_steel.Eps, "pull": dt.strand_steel.pull,
                    "low_relaxation": dt.strand_steel.low_relaxation,
                    "list": [{"x_in": s.x, "y_in": s.y, "area_in2": s.area, "diameter_in": s.diameter,
                              "pull": s.pull if s.pull is not None else dt.strand_steel.pull,
                              "debond_start_in": s.debond_start, "debond_end_in": s.debond_end,
                              **_drape_fields(s, dt.length)}
                             for s in dt.strands]},
        "bearing": {"start_in": dt.bearing_start, "end_in": dt.bearing_end, "length_in": dt.bearing_length,
                    **({"length_end_in": dt.bearing_length_end} if dt.bearing_length_end is not None else {})},
        "roof_as_live": dt.roof_as_live, "unsymmetric_bending": dt.unsymmetric_bending,
        "stirrups": {"fy_psi": dt.mild.fy, "av_in2_per_ft": dt.stirrup_av_per_in * 12.0,
                     "zones": [{"start_in": z.start, "length_in": z.length, "spacing_in": z.spacing, "av_in2": z.av,
                                "symmetric": z.symmetric} for z in dt.stirrup_zones]},
        "mild": {"fy_psi": dt.rebar_steel.fy, "Es_psi": dt.rebar_steel.Es, "mesh_fy_psi": dt.mesh_steel.fy,
                 "bars": [{"x_in": b.x, "y_in": b.y, "area_in2": b.area, "diameter_in": b.diameter,
                           "start_ft": b.start / 12.0, "end_ft": b.end / 12.0, "start_anchor": b.start_anchor,
                           "end_anchor": b.end_anchor} for b in dt.bars if b.kind == "rebar"],
                 # groups and mesh sheets are written out as bars and wires
                 "groups": [], "mesh": [], "wires": [{"x_in": b.x, "y_in": b.y, "area_in2": b.area, "start_ft": b.start / 12.0,
                                        "end_ft": b.end / 12.0, "use_for_flexure": b.use_for_flexure,
                                        **({"cross_spacing_in": b.cross_spacing} if b.cross_spacing else {})}
                                       for b in dt.bars if b.kind == "mesh"]},
    }
    t = dt.topping
    if t.present:
        out["topping"] = {"thickness_in": t.thickness, "width_in": t.width, "fc_psi": t.concrete.fc,
                          "unit_weight_pcf": t.concrete.unit_weight, "Ec_psi": t.concrete.Ec, "composite": t.composite,
                          "add_weight": t.add_weight, "haunch_in": t.haunch_thickness,
                          "haunch_width_in": t.haunch_width, "alignment": t.alignment}
        if t.offset:
            out["topping"]["offset_in"] = t.offset
    lines = []
    for ll in dt.line_loads:
        row = {"start_ft": ll.start / 12.0, "end_ft": ll.end / 12.0, "ecc_in": ll.ecc_start}
        if ll.ecc_end is not None and ll.ecc_end != ll.ecc_start:
            row["ecc_end_in"] = ll.ecc_end
        for case, v in ll.w_start.items():
            if v:
                row[case + "_plf"] = v * 12.0
        for case, v in (ll.w_end or {}).items():
            if v and abs(v - ll.w_start.get(case, 0.0)) > 1e-9:
                row[case + "_plf_end"] = v * 12.0
        lines.append(row)
    points = []
    for pl in dt.point_loads:
        row = {"x_ft": pl.x / 12.0, "ecc_in": pl.ecc}
        for case, v in pl.P.items():
            if v:
                row[case + "_k"] = v / 1000.0
        points.append(row)
    moments = [{"x_ft": pm.x / 12.0, **{case + "_kft": v / 12000.0 for case, v in pm.M.items() if v}}
               for pm in dt.point_moments]
    out["loads"] = {"lines": lines, "points": points, "moments": moments}
    out["pattern_live"] = dt.pattern_live
    out["source"] = dt.source
    for key in ("stripping", "transportation", "erection"):
        h = getattr(dt, key)
        out[key] = {"include": h.include, "left_in": h.left_lift, "right_in": h.right_lift, "multiplier": h.multiplier}
    cr = dt.criteria
    crit = {f.name: getattr(cr, f.name) for f in fields(cr)
            if f.name not in ("service_combos", "strength_combos", "losses", "deflection")}
    crit["losses"] = asdict(cr.losses)
    crit["deflection"] = asdict(cr.deflection)
    crit["service_combos"] = [{"label": c.label, "factors": c.factors, "include": c.include} for c in cr.service_combos]
    crit["strength_combos"] = [{"label": c.label, "factors": c.factors, "include": c.include} for c in cr.strength_combos]
    out["criteria"] = crit
    xs = list(getattr(dt, "extra_points_in", None) or [])
    if xs:
        labels = list(getattr(dt, "extra_point_labels", None) or [])
        labels += [""] * (len(xs) - len(labels))
        out["analysis_points"] = [dict({"x_ft": round(x / 12.0, 6)}, **({"label": lab} if lab else {}))
                                  for x, lab in zip(xs, labels)]
    from . import checks
    extras = checks.to_dict(dt)
    if extras:
        out["extras"] = extras
    return out


def load_json(path):
    with open(path, encoding="utf-8") as f:
        return from_dict(json.load(f))


def load_any(path):
    if path.lower().endswith(".ebf"):
        from .ebf_import import load_ebf
        return load_ebf(path)
    return load_json(path)
