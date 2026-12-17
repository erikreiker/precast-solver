"""Volume-change shortening of the member at construction (erection), as Eriksson Beam v5.3 reports it
in its deflection summary ("Shortening": axial, flexure top / bottom, total top / centroid / bottom;
Results.Construction.Shortening). Elastic shortening from the prestress, creep and shrinkage to the time
at loading per ACI 209R (as referenced by the PCI Design Handbook), plus the end rotation times the
distance to the precast centroid. Matched black-box against Eriksson's engine.

Axial (at the centroid):
  dx     = integral over the member of P(x) / (At(x) Eci) dx       P = construction-stage prestress force
                                                                  (initial ES + relaxation to erection;
                                                                  manual losses: fpj (1 - initial / 2)),
                                                                  At = transformed precast area
  creep  = 1 + Ct,   Ct = t^0.6 / (10 + t^0.6) x 2.35 x gRH x gvs          (ACI 209R eqs. 2-8, 2-11)
           gRH = 1.27 - 0.0067 H for H > 40 %, else 1.0                       (ACI 209R eq. 2-14)
           gvs = 2/3 (1 + 1.13 exp(-0.54 V/S))                               (ACI 209R eq. 2-21)
  shrink = t / (55 + t) x 780e-6 x gRH,sh x gvs,sh x L                       (ACI 209R eqs. 2-9, 2-10;
                                                                             steam-cure time function
                                                                             whatever the cure method)
           gRH,sh = 1.0 (H <= 40), 1.40 - 0.0102 H (40 < H <= 80), 3.00 - 0.030 H (H > 80)
           gvs,sh = max(1.23 - 0.152 V/S, 0.2)   (ACI 209R average-thickness form 1.23 - 0.038 h with
                                                  h = 4 V/S; Eriksson floors it at 0.2)
  axial  = dx x creep + shrink
  t = time at loading (days, Eriksson's LossParameters.TimeAtLoading), H = relative humidity (%),
  V/S = net area / total perimeter including void (core) perimeters, L = member length.

Flexure (no creep or shrinkage):
  theta  = half the total curvature over the member length (the end rotation of a symmetric member):
           1/2 integral of k(x) = (P (yb,t - ycg) - Msw(x)) / (Eci It(x)) dx
           (prestress at construction about the transformed section, self weight only on the in-place
           bearings -- cantilevers included; topping and superimposed loads do not enter)
  flexure bottom = 2 yb tan(theta),  flexure top = -2 (h - yb) tan(theta)   (yb = gross precast
                                                                           centroid, h = precast depth)
Totals: top / centroid / bottom = axial + flexure (top, 0, bottom). Positive = shortening (in).
"""
import math
from dataclasses import dataclass

NAME = "shortening"
TITLE = "Volume-change shortening at construction (ACI 209R creep and shrinkage)"
INTRO = ("Shortening of the member at erection from prestress, creep and shrinkage, at the top, centroid "
         "and bottom of the precast -- for bearing, connection and joint detailing.")
APPLIES_TO = ("double tee",)   # the user needs it for double tees only (matched on DT cases)


def applies(shape):
    return getattr(shape, "kind", None) in APPLIES_TO

CU = 2.35          # ultimate creep coefficient (ACI 209R)
ESH_U = 780e-6     # ultimate shrinkage strain (ACI 209R)


@dataclass
class Options:
    time_days: float = None        # None: the losses' time to erection (Eriksson TimeAtLoading)
    humidity: float = None         # None: the losses' relative humidity
    ultimate_creep: float = CU
    ultimate_shrinkage: float = ESH_U


FIELDS = [
    {"key": "time_days", "label": "Age at construction", "unit": "days", "type": "number", "default": None,
     "group": "Volume change", "help": "Time from release to erection; blank = the prestress-loss time at loading."},
    {"key": "humidity_pct", "label": "Relative humidity", "unit": "%", "type": "number", "default": None,
     "group": "Volume change", "help": "Ambient relative humidity; blank = the value used for prestress losses."},
    {"key": "ultimate_creep", "label": "Ultimate creep coefficient", "unit": "-", "type": "number", "default": CU,
     "group": "Advanced", "advanced": True, "help": "ACI 209R standard value 2.35."},
    {"key": "ultimate_shrinkage_ue", "label": "Ultimate shrinkage strain", "unit": "microstrain", "type": "number",
     "default": 780.0, "group": "Advanced", "advanced": True, "help": "ACI 209R standard value 780e-6."},
]


def to_dict(o):
    return {"time_days": o.time_days, "humidity_pct": o.humidity, "ultimate_creep": o.ultimate_creep,
            "ultimate_shrinkage_ue": o.ultimate_shrinkage * 1e6}


def from_dict(d):
    d = d or {}
    t, h = d.get("time_days"), d.get("humidity_pct")
    return Options(time_days=None if t in (None, "") else float(t), humidity=None if h in (None, "") else float(h),
                   ultimate_creep=float(d.get("ultimate_creep", CU)),
                   ultimate_shrinkage=float(d.get("ultimate_shrinkage_ue", ESH_U * 1e6)) * 1e-6)


def from_ebf(p, member):
    """Eriksson reports the shortening for every member; time and humidity come from the loss parameters
    (already on the member's criteria), so the defaults apply. Double tees only."""
    return Options() if applies(getattr(member, "shape", None)) else None


# ---------------------------------------------------------------- factors

def creep_rh(H):
    return 1.0 if H <= 40 else 1.27 - 0.0067 * H


def creep_vs(vs):
    return 2.0 / 3.0 * (1 + 1.13 * math.exp(-0.54 * vs))


def shrink_rh(H):
    if H <= 40:
        return 1.0
    return 1.40 - 0.0102 * H if H <= 80 else 3.00 - 0.030 * H


def shrink_vs(vs):
    return max(1.23 - 0.152 * vs, 0.2)


def manual_factor(lo):
    """With manual (lump-sum) losses Eriksson's shortening takes the prestress after half the initial loss,
    fpj (1 - initial / 2), where its construction stage carries fpj (1 - initial)."""
    if str(getattr(lo, "method", "")).upper() != "MANUAL":
        return 1.0
    mi = lo.manual_initial
    return (1 - mi / 2) / (1 - mi) if mi < 1 else 1.0


def vs_ratio(solver):
    """Net area over the whole perimeter, the core perimeters included."""
    from .. import section as sec
    g = solver.geom
    per = g.perimeter() + sum(sec.perimeter(p) for p in g.voids)
    return solver.nc_gross.A / per if per > 0 else 0.0


# ---------------------------------------------------------------- analysis

def _grid(solver):
    """Integration stations: the analysis points plus fine subdivisions and the strand transfer /
    debond points (the integrands have kinks there)."""
    L = solver.L
    xs = {round(r * L, 9) for r in solver.xr}
    xs |= {L * i / 600 for i in range(601)}
    for s in solver.dt.strands:
        for a in (s.debond_start, L - s.debond_end):
            if 0 <= a <= L:
                xs.add(a)
    return sorted(xs)


def run(solver, res, o):
    # the construction stage is the member without the steel in its topping (README 24, 30)
    solver = solver.precast_solver() if hasattr(solver, "precast_solver") else solver
    dt = solver.dt
    lo = solver.c.losses
    t = o.time_days if o.time_days is not None else lo.time_erection_hr / 24.0
    H = o.humidity if o.humidity is not None else lo.humidity
    L, Eci = solver.L, solver.Eci
    beam = solver.beam_for("inplace")
    ps = solver.prestress_state("construction", beam)
    sw = solver.case_loading("SW")
    xs = set(_grid(solver))
    for s_, l_ in zip(dt.strands, ps[0]["lt"]):   # transfer-length ends are kinks of P(x)
        for a in (s_.debond_start + l_, L - s_.debond_end - l_):
            if 0 < a < L:
                xs.add(a)
    xs = sorted(xs)
    axial_f, curv_f = [], []
    fac = manual_factor(lo)
    for x in xs:
        st = ps[solver._nearest(x)]
        P, ycg = solver.strand_force(x, st["fse_i"], st["lt"])
        P *= fac
        nc = solver.section_at(x)[0]
        u = getattr(nc, "u", None)
        I = u.Izz if u is not None else nc.I
        M = beam.VM(sw, x)[1]
        axial_f.append(P / (nc.A * Eci))
        curv_f.append(((P * (nc.yb - ycg) if P else 0.0) - M) / (Eci * I))
    dx = theta = 0.0
    for i in range(len(xs) - 1):
        h = xs[i + 1] - xs[i]
        dx += h * (axial_f[i] + axial_f[i + 1]) / 2
        theta += h * (curv_f[i] + curv_f[i + 1]) / 4
    vs = vs_ratio(solver)
    ftc = t ** 0.6 / (10 + t ** 0.6) if t > 0 else 0.0
    ct = ftc * o.ultimate_creep * creep_rh(H) * creep_vs(vs)
    fsh = t / (55 + t) if t > 0 else 0.0
    shrink = fsh * o.ultimate_shrinkage * shrink_rh(H) * shrink_vs(vs) * L
    axial = dx * (1 + ct) + shrink
    yb = solver.nc_gross.yb - solver.geom.ymin
    h = solver.H - solver.geom.ymin
    fb, ft = 2 * yb * math.tan(theta), -2 * (h - yb) * math.tan(theta)
    return {"time_days": t, "humidity": H, "vs": vs, "elastic": dx, "creep_coefficient": ct, "creep": dx * ct,
            "shrinkage": shrink, "axial": axial, "end_rotation": theta, "flexure_top": ft, "flexure_bottom": fb,
            "total_top": axial + ft, "total_centroid": axial, "total_bottom": axial + fb}


def checks(out):
    return [("shortening (informational)", True,
             f"top {out['total_top']:.3f} in, centroid {out['total_centroid']:.3f} in, bottom {out['total_bottom']:.3f} in")]


def report(out):
    return [
        f"t = {out['time_days']:.1f} days, RH = {out['humidity']:.0f} %, V/S = {out['vs']:.3f} in",
        f"elastic (prestress) {out['elastic']:.4f} in, creep coefficient Ct = {out['creep_coefficient']:.4f} -> "
        f"creep {out['creep']:.4f} in, shrinkage {out['shrinkage']:.4f} in",
        f"axial shortening {out['axial']:.4f} in; end rotation {out['end_rotation']:.6f} rad",
        f"flexure: top {out['flexure_top']:+.4f} in, bottom {out['flexure_bottom']:+.4f} in",
        f"total shortening: top {out['total_top']:.4f} in, centroid {out['total_centroid']:.4f} in, "
        f"bottom {out['total_bottom']:.4f} in",
    ]
