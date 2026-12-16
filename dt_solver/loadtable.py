"""Load tables: the largest uniform superimposed live load each span can carry (like Eriksson's
load tables / the PCI Design Handbook double-tee tables)."""
import copy
from dataclasses import dataclass

from .model import LineLoad
from .solver import DoubleTeeSolver


@dataclass
class Check:
    ok: bool
    controls: str


def evaluate(res, allow_class_t=True, allow_class_c=False):
    """Pass/fail of a full run (every stage, solver.checks) and the first failing criterion."""
    from .solver import checks
    ip = res["inplace"].summary
    # member checks only: connection checks (dapped ends, bearing) are designed for the actual reactions
    tests = [(n, ok) for n, ok, _ in checks({k: v for k, v in res.items() if k != "extras"})]
    tests.append(("service class", ip["service_class"] == "U" or (ip["service_class"] == "T" and allow_class_t)
                  or (ip["service_class"] == "C" and allow_class_c)))
    for name, ok in tests:
        if not ok:
            return Check(False, name)
    return Check(True, "")


def check_loads_scalable(dt):
    """Load tables replace the design's loads with one full-length uniform load; refuse designs
    whose loads would be distorted by that (Fable review D10)."""
    lines = dt.line_loads
    if dt.point_loads:
        raise ValueError("load table: the design has point loads; a span sweep would misplace them. Remove them first.")
    if len(lines) > 1:
        raise ValueError("load table: the design has more than one line load; combine them into one uniform load first.")
    if lines:
        ll = lines[0]
        full = ll.start <= 1e-6 and ll.end >= dt.length - 1e-6
        uniform = ll.w_end is None or all(abs(ll.w_end.get(k, 0.0) - v) < 1e-9 for k, v in ll.w_start.items())
        if not (full and uniform):
            raise ValueError("load table: the line load must be uniform over the full length.")


def _rescale(d, old, new):
    """New member length: full-length bars, wires and stirrup zones follow it, the others are clipped;
    drape points scale with the length."""
    from dataclasses import replace
    bars = []
    for b in d.bars:
        end = new if b.end >= old - 1e-6 else min(b.end, new)
        if b.start < end - 1e-6:
            bars.append(replace(b, end=end))
    d.bars = bars
    zones = []
    for z in d.stirrup_zones:
        lim = new / 2 if z.symmetric else new
        if z.start < lim - 1e-6:
            zones.append(replace(z, length=min(z.length, lim - z.start)))
    d.stirrup_zones = zones
    for s in d.strands:
        if s.profile:
            s.profile = [(x * new / old, y) for x, y in s.profile]
    d.point_moments = [m for m in d.point_moments if m.x <= new]


def with_span_and_live(dt, span_ft, live_plf, sdl_plf=None):
    if not span_ft or span_ft <= 0:
        raise ValueError(f"load table: span {span_ft} ft is not positive")
    d = copy.deepcopy(dt)
    old = d.length
    d.length = span_ft * 12.0 + d.bearing_start + d.bearing_end
    _rescale(d, old, d.length)
    w = {}
    if d.line_loads:
        w = dict(d.line_loads[0].w_start)
    w["L"] = live_plf / 12.0
    if sdl_plf is not None:
        w["D"] = sdl_plf / 12.0
    d.line_loads = [LineLoad(0.0, d.length, w)]
    d.name = f"{dt.name} {span_ft:g} ft"
    return d


def allowable_live(dt, span_ft, sdl_plf=None, max_plf=5000.0, tol_plf=1.0, **rules):
    """Largest uniform live load (plf) that passes; returns (plf, controlling criterion, result)."""
    def run(w):
        res = DoubleTeeSolver(with_span_and_live(dt, span_ft, w, sdl_plf)).run()
        return evaluate(res, **rules), res

    ok0, res0 = run(0.0)
    if not ok0.ok:
        return 0.0, ok0.controls + " (fails with no live load)", res0
    lo, hi = 0.0, max_plf
    chk_hi, _ = run(hi)
    if chk_hi.ok:
        return hi, f"> {max_plf:g} plf", None
    controls = chk_hi.controls
    best = res0
    while hi - lo > tol_plf:
        mid = (lo + hi) / 2
        chk, res = run(mid)
        if chk.ok:
            lo, best = mid, res
        else:
            hi, controls = mid, chk.controls
    return lo, controls, best


def load_table(dt, spans_ft, sdl_plf=None, **rules):
    check_loads_scalable(dt)
    g = dt.shape.geometry()
    width_ft = (dt.topping.width if dt.topping.present else g.xmax - g.xmin) / 12.0
    rows = []
    for span in spans_ft:
        plf, controls, res = allowable_live(dt, span, sdl_plf, **rules)
        row = {"span_ft": span, "live_plf": round(plf, 0), "live_psf": round(plf / width_ft, 1), "controls": controls}
        if res is not None:
            s = res["inplace"].summary
            row.update({"camber_release_in": round(s["release_camber_in"], 2),
                        "camber_erection_in": round(s["erection_camber_in"], 2),
                        "camber_longterm_in": round(s["defl_dead_longterm_in"], 2)})
        rows.append(row)
    return rows
