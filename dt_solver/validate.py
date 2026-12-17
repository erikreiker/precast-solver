"""Input checks: raise ValueError for input that cannot be analysed correctly, and collect
warnings (dt.warnings) for input that runs but deserves attention."""
import math
import numbers

from . import section as sec


def _num(name, v, lo=None, hi=None, allow_none=False):
    if v is None and allow_none:
        return
    if isinstance(v, bool) or not isinstance(v, numbers.Number) or not math.isfinite(v):
        raise ValueError(f"{name} must be a number (got {v!r})")
    if lo is not None and v < lo:
        raise ValueError(f"{name} = {v} is below {lo}")
    if hi is not None and v > hi:
        raise ValueError(f"{name} = {v} is above {hi}")


def _inside(poly, x, y):
    """Point in polygon (ray casting); points on the edge count as inside."""
    n = len(poly)
    inside = False
    for i in range(n):
        x0, y0 = poly[i]
        x1, y1 = poly[(i + 1) % n]
        if (min(x0, x1) - 1e-9 <= x <= max(x0, x1) + 1e-9 and min(y0, y1) - 1e-9 <= y <= max(y0, y1) + 1e-9
                and abs((x1 - x0) * (y - y0) - (y1 - y0) * (x - x0)) < 1e-6 * max(1.0, math.dist((x0, y0), (x1, y1)))):
            return True
        if (y0 > y) != (y1 > y):
            if x < x0 + (y - y0) * (x1 - x0) / (y1 - y0):
                inside = not inside
    return inside


def validate(dt):
    """Check a model; raises ValueError on the first error, returns (and stores) warnings."""
    warnings = list(getattr(dt, "warnings", None) or [])
    L = dt.length
    _num("length", L, 1.0)
    _num("bearing start", dt.bearing_start, 0.0)
    _num("bearing end", dt.bearing_end, 0.0)
    if dt.bearing_start + dt.bearing_end >= L:
        raise ValueError("bearings: start + end offsets must be less than the member length")
    for xp in (getattr(dt, "extra_points_in", None) or []):
        if not (-1e-6 <= float(xp) <= L + 1e-6):
            raise ValueError(f"analysis point at {float(xp) / 12:.2f} ft is outside the member (0 to {L / 12:.2f} ft)")
    c = dt.concrete
    _num("concrete f'c", c.fc, 1000.0, 30000.0)
    _num("concrete f'ci", c.fci, 1.0, c.fc)
    _num("concrete unit weight", c.unit_weight, 50.0, 200.0)
    _num("concrete Ec", c.Ec, 1.0, allow_none=True)
    _num("concrete Eci", c.Eci, 1.0, allow_none=True)
    _num("lightweight factor", c.lightweight_lambda, 0.5, 1.0)
    sp = dt.strand_steel
    _num("strand fpu", sp.fpu, 150000.0, 300000.0)
    _num("strand Eps", sp.Eps, 1e6)
    t = dt.topping
    if t.present:
        _num("topping f'c", t.concrete.fc, 1000.0, 30000.0)
        _num("topping width", t.width, 0.1)

    sh = dt.shape
    if sh.kind in ("double tee", "single tee", "multi-stem tee"):
        _num("stems", sh.stem_count, 1)
        for i, xc in enumerate(sh.stem_centres()):
            half = max(sh.stem_top_width, sh.stem_bottom_width) / 2
            if xc - half < -1e-6 or xc + half > sh.flange_width + 1e-6:
                raise ValueError(f"stem {i + 1} (centre {xc:g} in) lies outside the {sh.flange_width:g} in flange")
    g = sh.geometry()
    if any(sec.polygon_terms(p)[0] <= 0 for p in g.solids):
        raise ValueError("section outline has no area")

    if not dt.strands:
        raise ValueError("no strands: add prestressing strands")
    # a composite topping (and its haunch) holds bars - they act from the in-place stage on - and, with
    # criteria.topping_strands = "inplace" (Eriksson Beam, .ebf imports; README 24), strands
    tops = g.topping_polys(t) if t.present and t.composite else []
    in_precast = lambda x, y: any(_inside(p, x, y) for p in g.solids) and not any(_inside(v, x, y) for v in g.voids)
    in_topping = lambda x, y: y > g.ymax + 1e-9 and any(_inside(p, x, y) for p in tops)
    top_strands = getattr(dt.criteria, "topping_strands", "none") == "inplace"
    for i, s in enumerate(dt.strands, 1):
        _num(f"strand {i} x", s.x)
        _num(f"strand {i} y", s.y)
        _num(f"strand {i} area", s.area, 1e-4)
        _num(f"strand {i} diameter", s.diameter, 0.1, 1.0)
        _num(f"strand {i} pull", s.pull if s.pull is not None else sp.pull, 0.0, 0.85)
        _num(f"strand {i} debond", s.debond_start, 0.0)
        _num(f"strand {i} debond", s.debond_end, 0.0)
        if not (in_precast(s.x, s.y) or (top_strands and in_topping(s.x, s.y))):
            raise ValueError(f"strand {i} at ({s.x:g}, {s.y:g}) in is outside the concrete")
        for xp, yp in s.profile or []:
            _num(f"strand {i} drape point x", xp, -1e-6, L + 1e-6)
            _num(f"strand {i} drape point height", yp)
            if not (in_precast(s.x, yp) or (top_strands and in_topping(s.x, yp))):
                raise ValueError(f"strand {i}: drape point ({xp / 12:g} ft, height {yp:g} in) is outside the concrete")
        if s.profile and any(b[0] < a[0] - 1e-9 for a, b in zip(s.profile, s.profile[1:])):
            raise ValueError(f"strand {i}: drape points must be in order along the member")
        if s.debond_start + s.debond_end >= L:
            raise ValueError(f"strand {i}: debonded lengths cover the whole member")
    for i, b in enumerate(getattr(dt, "bars", []), 1):
        for nm, v in (("x", b.x), ("y", b.y), ("area", b.area), ("diameter", b.diameter), ("start", b.start), ("end", b.end)):
            _num(f"bar {i} {nm}", v)
        if b.area <= 0 or b.diameter <= 0:
            raise ValueError(f"bar {i}: area and diameter must be positive")
        if not (in_precast(b.x, b.y) or in_topping(b.x, b.y)):
            raise ValueError(f"bar {i} at ({b.x:g}, {b.y:g}) in is outside the concrete")
        if not (-1e-6 <= b.start < b.end <= L + 1e-6):
            raise ValueError(f"bar {i}: extent {b.start / 12:g}-{b.end / 12:g} ft is outside the member")
        anchors = ("straight", "hook", "headed", "mechanical")
        if b.start_anchor not in anchors or b.end_anchor not in anchors:
            raise ValueError(f"bar {i}: anchorage must be straight, hook, headed or mechanical")
    if any((s.pull if s.pull is not None else sp.pull) > 0.80 for s in dt.strands):
        warnings.append("strand pull above 0.80 fpu (ACI 20.3.2.5.1 limits jacking stress to 0.80 fpu)")

    for j, ll in enumerate(dt.line_loads, 1):
        if not (-1e-6 <= ll.start < ll.end <= L + 1e-6):
            raise ValueError(f"line load {j}: range {ll.start / 12:g}-{ll.end / 12:g} ft is outside the {L / 12:g} ft member")
    for j, pl in enumerate(dt.point_loads, 1):
        if not (-1e-6 <= pl.x <= L + 1e-6):
            raise ValueError(f"point load {j} at {pl.x / 12:g} ft is outside the member")
    for name in ("stripping", "transportation", "erection"):
        h = getattr(dt, name)
        if h.include and h.left_lift + h.right_lift >= L:
            raise ValueError(f"{name}: lift points overlap (left + right offsets >= length)")

    cr = dt.criteria
    for name in ("phi_flexure", "phi_shear", "phi_compression", "ecu", "transfer_compression", "transfer_compression_end",
                 "transfer_tension", "transfer_tension_end", "service_comp_total", "service_comp_sustained", "class_u",
                 "class_t", "fr", "defl_total_limit", "defl_live_limit", "strand_dev_multiplier", "debond_dev_multiplier",
                 "torsion_cover"):
        _num(f"criteria.{name}", getattr(cr, name), 0.0)
    for name in ("phi_flexure", "phi_shear", "phi_compression"):
        _num(f"criteria.{name}", getattr(cr, name), 0.5, 1.0)
    for name in ("humidity", "time_release_hr", "time_erection_hr", "manual_initial", "manual_final"):
        _num(f"criteria.losses.{name}", getattr(cr.losses, name), 0.0)
    if cr.transfer_compression > 0.60 + 1e-9 or cr.transfer_tension > 3.0 + 1e-9:
        warnings.append(f"release limits away from the member ends ({cr.transfer_compression:g} f'ci, "
                        f"{cr.transfer_tension:g} sqrt(f'ci)) exceed ACI 318-14 Table 24.5.3 (0.60 f'ci, 3 sqrt(f'ci))")
    if not any(c.include for c in cr.strength_combos):
        raise ValueError("no strength load combinations are included")
    if not any(c.include for c in cr.service_combos):
        raise ValueError("no service load combinations are included")
    used = {k for ll in dt.line_loads for w in (ll.w_start, ll.w_end or {}) for k, v in w.items() if v}
    used |= {k for pl in dt.point_loads for k, v in pl.P.items() if v}
    used |= {k for pm in getattr(dt, "point_moments", []) for k, v in pm.M.items() if v}
    combo_cases = {k for c in cr.strength_combos if c.include for k, v in c.factors.items() if v}
    combo_cases |= {"Dnc"} if "D" in combo_cases else set()
    missing = sorted(used - combo_cases - {"D", "Dnc"})
    if missing:
        msg = f"load case(s) {', '.join(missing)} carry load but appear in no included strength combination"
        if getattr(dt, "source", "json") != "ebf":
            raise ValueError(msg)
        # an Eriksson file with those combinations switched off: Eriksson ignores the load as well
        warnings.append(msg + " - ignored, as Eriksson does")
    dt.warnings = warnings
    return warnings
