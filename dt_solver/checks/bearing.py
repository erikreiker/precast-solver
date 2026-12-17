"""Bearing at the member ends (PCI Design Handbook 8th ed. 5.3 "bearing on concrete" / end-region
reinforcement; same provisions as the 7th ed.), as Eriksson Beam v5.3 does it (Eriksson's code class is
PciDesignHandbook_7th.BearingChecks). Computed at each support for every included strength combination.

Per bearing point (the support reaction divided by the number of bearing points, e.g. 2 stems of a tee):

  Vu      factored reaction of the combination                      sum(factor x unfactored reaction)
  VuSus   its dead ("sustained") part                               sum over the dead cases (+ roof when roof
                                                                    is not treated as live)
  Vs      unfactored service reaction: the dead cases always, other cases when their factor is non-zero,
          with the factor's sign (-E subtracts the seismic reaction); Eriksson (.ebf imports):
          vs_roof_always - the roof reaction in every combination, whatever its factor; vs_as_loaded - every
          other case with a non-zero factor as loaded, whatever the factor's sign, the seismic reaction
          reversed in the -E twins only (reported only)
  (dapped ends with Eriksson's "modify concrete extents": the dap concrete is removed from the self
   weight and the crack planes are taken on the nib above the dap: h = depth - dap height, b measured at
   dap height + 1 % of h)
  Nu      = (Nu/Vu) x VuSus  -- the horizontal force from restrained volume change acts with the permanent
            load only (PCI: Nu >= 0.2 Vu "sustained")
  A1      = bearing length x bearing width;  A2 = A1 / (A1/A2 input)
  Cr      = (s w / 200)^(Nu/Vu)  PCI modification for the horizontal force, with Eriksson's s w = min(lb^2/2,
            9 in^2) (lb = bearing length; the bearing width does not enter); 1 when Nu = 0; user value when
            overridden
  phiBn   = phi 0.85 f'c Cr A1 sqrt(A2/A1), phi = 0.65  (plain-concrete bearing; Eriksson does not cap
            sqrt(A2/A1) at 2)
  reinforcement required when Vu > phiBn; confinement (end-region) steel required when
            Vu > 2 phi 0.85 f'c A1 (bearing beyond the ACI 22.8 upper limit)
  Avf     = Vu / (phi fy mu_e)           vertical crack, shear friction (phi = 0.75)
  An      = Nu / (phi fy)                direct tension
  As      = Avf + An                     horizontal reinforcement across the vertical crack
  Ash     = As / mu_e                    vertical reinforcement across the horizontal crack (PCI Ash =
                                         As fy / (mu_e fys), fys = fy)
  mu_e    = phi 1000 lambda Acr mu / Vu <= 3.4 (Vu in lb; PCI effective shear-friction coefficient; the
            cap is 3.4 whatever mu)
  Acr     = b h  (vertical crack, Avf);  b ld (horizontal crack, Ash, reported only), ld = 21 in
            h = full depth (precast + haunch + topping); b = section width at 1 % of h above the bottom,
            except tees: (n - 1)(s/2 + bw) with n stems at spacing s, bw = one stem's width (bw/2 for a single
            stem) -- Eriksson's width for its T-beam section
  lambda  from the precast concrete type: normalweight 1.0, sand-lightweight 0.85, all-lightweight 0.75
            (Eriksson ignores a user-defined lambda here)
  fy      rebar yield (DesignCriteria.RebarSteel)

Eriksson's "Utilization" field = -phiBn/Vu when no reinforcement is required, else As = Avf + An (in^2);
we report both utilization = Vu / phiBn and eriksson_utilization.

Units: lb, in, psi inside; to_dict / from_dict use in, ksi.
"""
import math
from dataclasses import dataclass, field

from ..model import SEISMIC_TWIN_SUFFIX

NAME = "bearing"
TITLE = "Bearing at the supports (PCI bearing on concrete, end-region reinforcement)"
INTRO = ("Bearing pad stress on plain concrete and the end reinforcement (shear friction across the vertical "
         "and horizontal cracks at the support) for every strength combination.")
APPLIES_TO = None   # every section type

TEE_KINDS = ("double tee", "single tee", "multi-stem tee")
LAMBDA = {"normalweight": 1.0, "sand-lightweight": 0.85, "all-lightweight": 0.75}
EBF_CONCRETE = {0: "all-lightweight", 1: "sand-lightweight", 2: "normalweight"}


@dataclass
class BearingPad:
    length: float = 6.0     # along the member, in
    width: float = 6.0      # across the member, in


@dataclass
class Options:
    start: BearingPad = field(default_factory=BearingPad)
    end: BearingPad = field(default_factory=BearingPad)
    bearing_points: int = 1          # bearing points sharing the reaction at each end (2 for a double tee)
    friction_coeff: float = 1.4      # mu (shear friction)
    nu_vu: float = 0.2               # Nu / Vu applied to the sustained reaction
    a1_a2: float = 1.0               # A1 / A2 (A2 = A1 / this)
    override_cr: bool = False
    cr: float = 1.0                  # user Cr when override_cr
    concrete_type: str = "normalweight"
    fy: float = 60000.0              # reinforcement yield, psi
    ld: float = 21.0                 # horizontal crack length (Eriksson's fixed value), in
    mu_e_max: float = 3.4
    phi_bearing: float = 0.65
    phi_shear_friction: float = 0.75
    vs_roof_always: bool = False     # Eriksson (.ebf imports): the roof reaction is in Vs of every combination
    vs_as_loaded: bool = False       # Eriksson (.ebf imports): Vs takes the cases as loaded, not with the factor's
                                     # sign; only the -E twins reverse the seismic reaction


FIELDS = [
    {"key": "start.length_in", "label": "Bearing length", "unit": "in", "type": "number", "default": 6.0,
     "group": "Start bearing", "help": "Pad dimension along the member at the start support."},
    {"key": "start.width_in", "label": "Bearing width", "unit": "in", "type": "number", "default": 6.0,
     "group": "Start bearing", "help": "Pad dimension across the member at the start support."},
    {"key": "end.length_in", "label": "Bearing length", "unit": "in", "type": "number", "default": 6.0,
     "group": "End bearing", "help": "Pad dimension along the member at the end support."},
    {"key": "end.width_in", "label": "Bearing width", "unit": "in", "type": "number", "default": 6.0,
     "group": "End bearing", "help": "Pad dimension across the member at the end support."},
    {"key": "bearing_points", "label": "Bearing points per end", "unit": "-", "type": "int", "default": 1,
     "group": "Design", "help": "Pads sharing each reaction (2 for a double tee: one under each stem)."},
    {"key": "friction_coeff", "label": "Friction coefficient mu", "unit": "-", "type": "number", "default": 1.4,
     "group": "Design", "help": "Shear-friction coefficient (1.4 for monolithic concrete)."},
    {"key": "nu_vu", "label": "Nu / Vu", "unit": "-", "type": "number", "default": 0.2,
     "group": "Design", "help": "Horizontal force as a fraction of the sustained factored reaction (at least 0.2)."},
    {"key": "a1_a2", "label": "A1 / A2", "unit": "-", "type": "number", "default": 1.0,
     "group": "Design", "help": "Loaded area over supporting area; 1 = no confinement benefit."},
    {"key": "concrete_type", "label": "Concrete type", "type": "choice", "default": "normalweight",
     "choices": list(LAMBDA), "group": "Design", "help": "Sets lambda for shear friction."},
    {"key": "fy_ksi", "label": "Reinforcement yield fy", "unit": "ksi", "type": "number", "default": 60.0,
     "group": "Design", "help": "Yield strength of the end-region bars."},
    {"key": "override_cr", "label": "Override Cr", "type": "bool", "default": False, "group": "Advanced",
     "advanced": True, "help": "Use your own horizontal-force factor Cr instead of the PCI formula."},
    {"key": "cr", "label": "Cr", "unit": "-", "type": "number", "default": 1.0, "group": "Advanced",
     "advanced": True, "help": "Used when Override Cr is on.", "show_if": {"path": "override_cr", "truthy": True}},
    {"key": "ld_in", "label": "Horizontal crack length", "unit": "in", "type": "number", "default": 21.0,
     "group": "Advanced", "advanced": True, "help": "Length of the horizontal crack plane (Eriksson: 21 in)."},
    {"key": "mu_e_max", "label": "Maximum mu_e", "unit": "-", "type": "number", "default": 3.4,
     "group": "Advanced", "advanced": True, "help": "Upper limit of the effective friction coefficient."},
    {"key": "phi_bearing", "label": "phi (bearing)", "unit": "-", "type": "number", "default": 0.65,
     "group": "Advanced", "advanced": True, "help": "Strength reduction factor for bearing."},
    {"key": "phi_shear_friction", "label": "phi (shear friction)", "unit": "-", "type": "number", "default": 0.75,
     "group": "Advanced", "advanced": True, "help": "Strength reduction factor for the reinforcement."},
    {"key": "vs_roof_always", "label": "Roof always in the service reaction", "type": "bool", "default": False,
     "group": "Advanced", "advanced": True,
     "help": "Eriksson Beam: the reported service reaction Vs carries the roof load in every combination "
             "(reported only; .ebf imports turn it on)."},
    {"key": "vs_as_loaded", "label": "Service reaction as loaded", "type": "bool", "default": False,
     "group": "Advanced", "advanced": True,
     "help": "Eriksson Beam: the reported service reaction Vs adds each load case of a combination as loaded, "
             "whatever the sign of its factor; only the reversed-seismic (-E) combinations subtract the "
             "seismic reaction (reported only; .ebf imports turn it on)."},
]


def to_dict(o):
    return {"start": {"length_in": o.start.length, "width_in": o.start.width},
            "end": {"length_in": o.end.length, "width_in": o.end.width},
            "bearing_points": int(o.bearing_points), "friction_coeff": o.friction_coeff, "nu_vu": o.nu_vu,
            "a1_a2": o.a1_a2, "concrete_type": o.concrete_type, "fy_ksi": o.fy / 1000.0,
            "override_cr": bool(o.override_cr), "cr": o.cr, "ld_in": o.ld, "mu_e_max": o.mu_e_max,
            "phi_bearing": o.phi_bearing, "phi_shear_friction": o.phi_shear_friction,
            "vs_roof_always": bool(o.vs_roof_always), "vs_as_loaded": bool(o.vs_as_loaded)}


def from_dict(d):
    d = d or {}

    def pad(e):
        e = e or {}
        return BearingPad(float(e.get("length_in", 6.0)), float(e.get("width_in", 6.0)))
    ct = d.get("concrete_type", "normalweight")
    if ct not in LAMBDA:
        raise ValueError(f"bearing: concrete_type must be one of {', '.join(LAMBDA)}")
    return Options(start=pad(d.get("start")), end=pad(d.get("end")),
                   bearing_points=max(1, int(d.get("bearing_points", 1))),
                   friction_coeff=float(d.get("friction_coeff", 1.4)), nu_vu=float(d.get("nu_vu", 0.2)),
                   a1_a2=float(d.get("a1_a2", 1.0)), concrete_type=ct, fy=float(d.get("fy_ksi", 60.0)) * 1000.0,
                   override_cr=bool(d.get("override_cr", False)), cr=float(d.get("cr", 1.0)),
                   ld=float(d.get("ld_in", 21.0)), mu_e_max=float(d.get("mu_e_max", 3.4)),
                   phi_bearing=float(d.get("phi_bearing", 0.65)),
                   phi_shear_friction=float(d.get("phi_shear_friction", 0.75)),
                   vs_roof_always=bool(d.get("vs_roof_always", False)),
                   vs_as_loaded=bool(d.get("vs_as_loaded", False)))


def from_ebf(p, member):
    """Eriksson StructuralModel.Bearing (BearingInformation) -> Options (every member has bearings)."""
    br = (p.get("StructuralModel") or {}).get("Bearing") or {}
    dc = p.get("DesignCriteria") or {}
    pre = (dc.get("Concrete") or {}).get("Precast") or {}
    steel = dc.get("RebarSteel") or dc.get("TransverseSteel") or {}

    def pad(e):
        e = e or {}
        return BearingPad(float(e.get("Length", 6.0)), float(e.get("Width", 6.0)))
    return Options(start=pad(br.get("StartBearing")), end=pad(br.get("EndBearing")),
                   bearing_points=max(1, int(br.get("BearingPoints", 1) or 1)),
                   friction_coeff=float(br.get("FrictionCoeff", 1.4)), nu_vu=float(br.get("NuVuRatio", 0.2)),
                   a1_a2=float(br.get("A1A2Ratio", 1.0) or 1.0), override_cr=bool(br.get("OverrideCr", False)),
                   cr=float(br.get("UserDefinedCrValue", 0.0) or 0.0),
                   concrete_type=EBF_CONCRETE.get(int(pre.get("ConcreteType", 2)), "normalweight"),
                   fy=float(steel.get("Yield", 60000.0)), vs_roof_always=True, vs_as_loaded=True)


# ---------------------------------------------------------------- geometry

def _dap_cut(solver):
    """Dap options when the dap concrete is removed from the member (Eriksson's 'modify concrete
    extents'), else None."""
    d = solver.dt.extras.get("dap")
    return d if d is not None and getattr(d, "modify_concrete_extents", False) else None


def crack_width(solver, cut=0.0):
    """(b, h): Eriksson's section width for the crack planes and the depth. cut = height of a dap
    removed from the section at that end (the nib above it is the bearing section)."""
    h = solver.Hc - solver.geom.ymin - cut
    y = solver.geom.ymin + cut + 0.01 * h
    dy = 1e-4
    w = solver.geom.band(y - dy / 2, y + dy / 2)[0] / dy
    shape = solver.dt.shape
    if shape.kind in TEE_KINDS:
        n = max(1, int(getattr(shape, "stem_count", 1) or 1))
        bw = w / n
        w = bw / 2.0 if n == 1 else (n - 1) * (shape.stem_spacing / 2.0 + bw)
    return w, h


def cr_factor(opts, pad, Nu, Vu):
    """PCI Cr = (s w / 200)^(Nu/Vu); Eriksson's s w = min(lb^2 / 2, 9 in^2)."""
    if opts.override_cr:
        return opts.cr
    if Vu <= 0 or Nu <= 0:
        return 1.0
    sw = min(pad.length ** 2 / 2.0, 9.0)
    return (sw / 200.0) ** (Nu / Vu)


def reactions(solver):
    """Unfactored reactions per load case at (start, end) of the in-place beam."""
    beam = solver.beam_for("inplace")
    cases = ("SW", "Dt", "Dnc", "Dc") + tuple(solver.live_cases)
    loads = {k: solver.case_loading(k) for k in cases}
    dap = _dap_cut(solver)
    if dap is not None:
        # Eriksson removes the recess concrete (the section below the dap height) from the self weight
        from ..statics import Loading
        dt = solver.dt
        notch = Loading()
        for e, x in ((dap.start, lambda ln: ln / 2.0), (dap.end, lambda ln: solver.L - ln / 2.0)):
            if e.dapped and e.height > 0 and e.length > 0:
                area = solver.geom.band(solver.geom.ymin, solver.geom.ymin + e.height)[0]
                notch.add_point(x(e.length), -area * e.length * dt.concrete.unit_weight / 1728.0
                                * dt.self_weight_multiplier)
        loads["SW"] = loads["SW"] + notch
    return cases, {k: beam.reactions(loads[k]) for k in cases}


def design(opts, pad, Vu, VuSus, Vs, fc, b, h, label=""):
    """Every bearing quantity for one bearing point and one combination (lb, in, psi)."""
    lam = LAMBDA[opts.concrete_type]
    fy = opts.fy
    Nu = opts.nu_vu * VuSus
    A1 = pad.length * pad.width
    A2 = A1 / opts.a1_a2 if opts.a1_a2 > 0 else A1
    Cr = cr_factor(opts, pad, Nu, Vu)
    phiBn = opts.phi_bearing * 0.85 * fc * Cr * A1 * math.sqrt(A2 / A1) if A1 > 0 else 0.0
    Acr_vf = b * h
    Acr_sh = b * opts.ld
    mu_e = opts.mu_e_max if Vu <= 0 else min(opts.phi_shear_friction * 1000.0 * lam * Acr_vf * opts.friction_coeff / Vu,
                                            opts.mu_e_max)
    phi = opts.phi_shear_friction
    Avf = max(Vu, 0.0) / (phi * fy * mu_e)
    An = max(Nu, 0.0) / (phi * fy)
    As = Avf + An
    Ash = As / mu_e
    reinf = Vu > phiBn
    conf = Vu > 2.0 * opts.phi_bearing * 0.85 * fc * A1
    return {"label": label, "Vu": Vu, "VuSus": VuSus, "Vs": Vs, "Nu": Nu, "A1": A1, "A2": A2, "Cr": Cr,
            "phiBn": phiBn, "utilization": Vu / phiBn if phiBn > 0 else math.inf,
            "eriksson_utilization": As if reinf else (-phiBn / Vu if Vu else 0.0),
            "Acr_vf": Acr_vf, "Acr_sh": Acr_sh, "mu_e": mu_e, "Avf": Avf, "An": An, "As": As, "Ash": Ash,
            "ld": opts.ld, "fy": fy, "fc": fc, "lambda": lam,
            "reinforcement_required": reinf, "confinement_required": conf}


def _vs_term(opts, case, factor, reaction, dead, label):
    """One load case's part of the service reaction Vs of a combination. The dead cases always; the others when
    the combination's factor is non-zero, with the factor's sign (a "-E" combination takes the seismic reaction
    off). Eriksson (.ebf imports, README "Bearing design"): the roof reaction in every combination
    (vs_roof_always), and the cases as loaded whatever the sign of their factor - a user combination with a
    negative wind, live, roof or seismic factor still adds that reaction - the seismic reaction reversed in the
    -E twins only (vs_as_loaded; r4 holdouts "T-Spandrel HO4 / HO7")."""
    if dead or (case == "R" and opts.vs_roof_always):
        return reaction
    if factor == 0:
        return 0.0
    if opts.vs_as_loaded:
        return -reaction if case == "E" and label.endswith(SEISMIC_TWIN_SUFFIX) else reaction
    return reaction if factor > 0 else -reaction


def run(solver, res, opts):
    """Bearing design at both supports for every included strength combination. Returns
    {"start": {"rows": [...], "governing": row}, "end": {...}, "b": .., "h": ..}."""
    cases, R = reactions(solver)
    dead = tuple(solver.dead_cases)
    fc = solver.dt.concrete.fc
    b, h = crack_width(solver)
    n = max(1, opts.bearing_points)
    out = {"b": b, "h": h, "bearing_points": n}
    dap = _dap_cut(solver)
    for i, (side, pad) in enumerate((("start", opts.start), ("end", opts.end))):
        e = getattr(dap, side) if dap is not None else None
        bs, hs = crack_width(solver, e.height) if e is not None and e.dapped and e.height > 0 else (b, h)
        rows = []
        for cb in solver.combos("strength"):
            f = {k: solver.combo_factor(cb, k) for k in cases}
            Vu = sum(f[k] * R[k][i] for k in cases) / n
            VuSus = sum(f[k] * R[k][i] for k in dead) / n
            Vs = sum(_vs_term(opts, k, f[k], R[k][i], k in dead, cb.label) for k in cases) / n
            rows.append(design(opts, pad, Vu, VuSus, Vs, fc, bs, hs, cb.label))
        gov = max(rows, key=lambda r: (r["utilization"], r["As"])) if rows else None
        out[side] = {"rows": rows, "governing": gov, "b": bs, "h": hs,
                     "As_max": max((r["As"] for r in rows), default=0.0),
                     "Ash_max": max((r["Ash"] for r in rows), default=0.0),
                     "Vu_max": max((r["Vu"] for r in rows), default=0.0)}
    return out


class CheckRow(tuple):
    """(name, ok, detail) -- unpacks as the plain 3-tuple every caller expects -- carrying the
    utilization (demand / capacity) and, for a design requirement, the reinforcement required."""
    def __new__(cls, name, ok, detail, util=None, status=None, required=None):
        t = super().__new__(cls, (name, ok, detail))
        t.util, t.status, t.required = util, status, required
        return t

    def as_dict(self):
        return {"name": self[0], "ok": self[1], "detail": self[2], "util": self.util, "status": self.status,
                "required": self.required}


def checks(out):
    """Rows (CheckRow): util = Vu / phiBn (plain-concrete bearing); above 1 the end reinforcement is a
    requirement (status 'required', areas in .required), not a failure."""
    rows = []
    for side in ("start", "end"):
        g = out[side]["governing"]
        if g is None:
            continue
        # Like shear ("stirrups required"), bearing reinforcement beyond the plain-concrete capacity is a
        # design requirement reported with its areas, not a failure of the member.
        base = f"Vu {g['Vu'] / 1000:.1f} kip vs plain-concrete phiBn {g['phiBn'] / 1000:.1f} kip ({g['label']})"
        if g["reinforcement_required"]:
            detail = (f"{base}; end reinforcement REQUIRED: As = Avf + An = {out[side]['As_max']:.2f} in2, "
                      f"Ash = {out[side]['Ash_max']:.2f} in2")
        else:
            detail = f"{base}; no end reinforcement required"
        req = g["reinforcement_required"]
        rows.append(CheckRow(f"bearing {side}", True, detail, g["utilization"], "required" if req else None,
                             {"As": out[side]["As_max"], "Ash": out[side]["Ash_max"]} if req else None))
        conf = any(r["confinement_required"] for r in out[side]["rows"])
        uc = max((r["Vu"] / (2.0 * r["phiBn"] / max(r["Cr"] * (r["A2"] / r["A1"]) ** 0.5, 1e-12))
                  for r in out[side]["rows"] if r["phiBn"] > 0), default=None)
        rows.append(CheckRow(f"bearing {side}: confinement", True,
                             "confinement reinforcement REQUIRED (Vu > 2 phi 0.85 f'c A1)" if conf
                             else "not required (Vu <= 2 phi 0.85 f'c A1)", uc, "required" if conf else None,
                             {"confinement": True} if conf else None))
    return rows


def report(out):
    lines = [f"per bearing point ({out['bearing_points']} per end); crack planes: b = {out['b']:.2f} in, "
             f"h = {out['h']:.2f} in"]
    for side in ("start", "end"):
        lines.append("")
        lines.append(f"{side} bearing")
        lines.append(f"  {'combination':34s} {'Vu k':>7s} {'Nu k':>6s} {'Cr':>5s} {'phiBn k':>8s} {'Vu/phiBn':>8s} "
                     f"{'mu_e':>5s} {'Avf':>5s} {'An':>5s} {'As':>5s} {'Ash':>5s}")
        for r in out[side]["rows"]:
            lines.append(f"  {r['label'][:34]:34s} {r['Vu'] / 1000:7.2f} {r['Nu'] / 1000:6.2f} {r['Cr']:5.3f} "
                         f"{r['phiBn'] / 1000:8.1f} {r['utilization']:8.3f} {r['mu_e']:5.2f} {r['Avf']:5.2f} "
                         f"{r['An']:5.2f} {r['As']:5.2f} {r['Ash']:5.2f}"
                         + ("  reinforcement required" if r["reinforcement_required"] else "")
                         + ("  confinement required" if r["confinement_required"] else ""))
    return lines
