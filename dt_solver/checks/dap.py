"""Dapped-end design (PCI Design Handbook, dapped-end connections: 7th ed. 5.6, unchanged in the 8th ed.), with
an Eriksson Beam v5.3 parity mode (Eriksson's own code class for it is PciDesignHandbook_7th.DapChecks).

For each dapped end the reaction carried by one web (stem) is checked for the PCI failure modes:

  1. flexure + axial tension in the extended end (nib)       As >= [Vu a/d + Nu h/d] / (phi fy)
  2. direct shear at the junction of the nib and the beam    As >= 2 Avf/3 + An, Ah >= 0.5 (As - An),
                                                             Avf = Vu / (phi fy mu_e), An = Nu / (phi fy)
                                                             (mu_e: shear-friction effective coefficient, PCI 5.3.6)
  3. diagonal tension at the re-entrant corner (hanger)      Ash >= Vu / (phi fy)
  4. diagonal tension in the extended end                    Av >= [Vu/phi - 2 lambda sqrt(f'c) bn d] / (2 fy)
                                                             phi Vn = phi [(Av + Ah) fy + 2 lambda sqrt(f'c) bn d]
  5. anchorage of the bars (development lengths, ACI 318-14 25.4)
dt_solver adds (rows marked "dt_solver check, not in Eriksson"): the shear-friction upper limit of ACI 318-14
Table 22.9.4.4 on the nib section bn h, a / d <= 1, and the development length of the provided bar sizes.

Two modes (Options.eriksson):
  * eriksson = True (every .ebf import): reproduces Eriksson's numbers exactly. Black-box findings:
    - Vu = largest factored reaction of the included strength combinations at that end, per web: tees
      (single, double, multi-stem) divide the reaction by 2 whatever their stem count; inverted tees,
      L beams and spandrels carry the whole reaction on their one web.
    - Nu = (Nu/Vu) x the largest factored *dead* reaction (dead cases, plus roof when roof is not treated
      as live, with each combination's own factor), per web -- not Nu/Vu x Vu.
    - phi = 0.75 always (not the member's shear resistance factor); fy = rebar yield.
    - nib height h = precast height - dap height (- deck/flange thickness when the deck is held back);
      d = h - 0.5 in (bearing plate) - db/2; bn = average web width over the web height above the dap
      (the flange / deck excluded), webs tapering linearly from the bottom to the underside of the flange.
    - mu_e = phi 1000 lambda bn (h_web - dap height) mu / Vu (lambda applied on top of mu = 1.4 lambda,
      h_web = web height below the flange), capped at 3.4 for mu/lambda >= 1.4, 2.9 for mu/lambda <= 1.0,
      3.4 - (1.4 - mu/lambda) 5/24 in between; no lower bound.
    - shear span a = load eccentricity + hanger cover + db/2 (the dap length does not enter; a = 0 by default).
    - "auto design": phi Vn uses the *required* Av and Ah; the provided bars are Eriksson's defaults
      (As 1 #5, Ash 1 #7, Av 1 #5, Ah 2 #4 x 2 legs) and only give utilizations.
    - thin-webbed member: phi Vn <= phi 5 lambda sqrt(f'c) bn d, also reported as the limit; the member's own
      shear capacity is not credited over dap length + 2h from the end (no_shear_zones).
    - development from the *assumed* bar diameter: hooked ldh = max(0.02 fy db / (lambda sqrt f'c), 8 db, 6 in);
      straight As ld = max(min(ACI 25.4.2.3 simplified, 25.4.2.4 general), 12 in), psi_t = 1.3, psi_s = 0.8
      for db <= 0.75 in, cb = 0.5 in + db/2, Ktr = 0, "other cases" row when db > 1 in cover; db = 0 -> 6 / 12 in.
  * eriksson = False (JSON / GUI default, a design tool): same equations, but webs = the actual stem count,
    a = load eccentricity if given, else the geometric shear span (dap length - support distance from the end +
    hanger cover + db/2), mu_e >= mu, phi Vn from the provided Av and Ah (design = "provided").

Units: lb, in, psi inside; to_dict / from_dict use in, kip and bar names ("#5").
"""
import math
from dataclasses import dataclass, field
from typing import Optional

NAME = "dap"
TITLE = "Dapped ends (PCI dapped-end design)"
INTRO = "Dapped-end reinforcement (PCI Design Handbook dapped-end design) at either or both ends, per web."
APPLIES_TO = ("double tee", "single tee", "multi-stem tee", "inverted tee", "L beam", "spandrel")

TEE_KINDS = ("double tee", "single tee", "multi-stem tee")
PHI = 0.75            # PCI / Eriksson phi for daps (Eriksson ignores the member's shear factor)
BARS = {"#3": (0.11, 0.375), "#4": (0.20, 0.5), "#5": (0.31, 0.625), "#6": (0.44, 0.75), "#7": (0.60, 0.875),
        "#8": (0.79, 1.0), "#9": (1.00, 1.128), "#10": (1.27, 1.27), "#11": (1.56, 1.41)}
COVER = 1.0           # Eriksson's dap concrete cover (fixed)
NOT_ERIKSSON = " (dt_solver check, not in Eriksson)"


@dataclass
class DapEnd:
    dapped: bool = False
    height: float = 0.0          # dap (recess) height from the bottom, in
    length: float = 0.0          # dap (recess) length from the member end, in
    deck_held_back: bool = False  # flange / deck stopped short of the nib: nib height reduced by the flange thickness


@dataclass
class BarSet:
    size: str = "#5"
    qty: int = 1
    legs: int = 1                # legs per bar (closed ties / U bars: 2)

    def area(self):
        return self.qty * self.legs * BARS[self.size][0]


def _default_bars():
    # Eriksson's auto-design bars (they do not change with the load)
    return {"As": BarSet("#5", 1), "Ash": BarSet("#7", 1), "Av": BarSet("#5", 1), "Ah": BarSet("#4", 2, 2)}


@dataclass
class Options:
    start: DapEnd = field(default_factory=DapEnd)
    end: DapEnd = field(default_factory=DapEnd)
    load_eccentricity: Optional[float] = None  # reaction to the dap face, in (part of a); None = geometric
    nu_vu: float = 0.2               # Nu / Vu (PCI: at least 0.2)
    bar_diameter: float = 0.0        # assumed bar diameter (d, a and Eriksson's development lengths), in
    ash_cover: float = 0.0           # cover to the hanger bars from the dap face, in (part of a)
    thin_webbed: bool = False        # limit phi Vn to phi 5 lambda sqrt(f'c) bn d
    modify_concrete_extents: bool = False  # remove the dap concrete from the self weight (Eriksson's option)
    design: str = "provided"         # provided: phi Vn from the bars below; auto: from required Av, Ah (Eriksson)
    bars: dict = field(default_factory=_default_bars)
    plate_thickness: float = 0.5     # bearing plate under the nib (d = h - plate - db/2), in
    mu: float = 0.0                  # friction coefficient; 0 = monolithic 1.4 lambda
    webs: int = 0                    # webs sharing the reaction; 0 = automatic (see the module notes)
    vu: float = 0.0                  # override Vu per web, lb (0 = from the analysis)
    nu: float = 0.0                  # override Nu per web, lb (0 = Nu/Vu rule)
    eriksson: bool = False           # reproduce Eriksson Beam exactly (set for .ebf input)
    lam: Optional[float] = None      # lambda of the dap design; None = the member's (Eriksson: its lambda field)


# ---------------------------------------------------------------- inputs / JSON

def _show(path):
    return {"path": path, "truthy": True}


FIELDS = [
    {"key": "start.dapped", "label": "Dap at the start", "type": "bool", "default": True, "group": "Start dap",
     "help": "Recess at the member start (left end)."},
    {"key": "start.height_in", "label": "Dap height", "unit": "in", "type": "number", "default": 14.0,
     "group": "Start dap", "help": "Height of the recess from the bottom of the member.", "show_if": _show("start.dapped")},
    {"key": "start.length_in", "label": "Dap length", "unit": "in", "type": "number", "default": 8.0,
     "group": "Start dap", "help": "Length of the recess from the member end.", "show_if": _show("start.dapped")},
    {"key": "start.deck_held_back", "label": "Deck held back", "type": "bool", "default": False, "group": "Start dap",
     "help": "Flange / deck stopped short over the nib: nib height loses the flange thickness.",
     "show_if": _show("start.dapped")},
    {"key": "end.dapped", "label": "Dap at the end", "type": "bool", "default": True, "group": "End dap",
     "help": "Recess at the member end (right end)."},
    {"key": "end.height_in", "label": "Dap height", "unit": "in", "type": "number", "default": 14.0,
     "group": "End dap", "help": "Height of the recess from the bottom of the member.", "show_if": _show("end.dapped")},
    {"key": "end.length_in", "label": "Dap length", "unit": "in", "type": "number", "default": 8.0,
     "group": "End dap", "help": "Length of the recess from the member end.", "show_if": _show("end.dapped")},
    {"key": "end.deck_held_back", "label": "Deck held back", "type": "bool", "default": False, "group": "End dap",
     "help": "Flange / deck stopped short over the nib: nib height loses the flange thickness.",
     "show_if": _show("end.dapped")},
    {"key": "design", "label": "phi Vn from", "type": "choice", "default": "provided", "group": "Design",
     "choices": [["provided", "Provided Av and Ah bars"], ["auto", "Required Av and Ah (Eriksson auto design)"]],
     "help": "Eriksson's auto design puts the required Av and Ah in the diagonal-tension capacity."},
    {"key": "load_eccentricity_in", "label": "Load eccentricity", "unit": "in", "type": "number", "default": None,
     "nullable": True, "blank": "geometric", "group": "Design",
     "help": "Reaction to the dap face (part of the shear span a); blank = dap length - support distance."},
    {"key": "nu_vu", "label": "Axial force ratio Nu/Vu", "unit": "-", "type": "number", "default": 0.2,
     "group": "Design", "help": "Restraint force, applied to the factored dead reaction (as Eriksson)."},
    {"key": "bar_diameter_in", "label": "Assumed bar diameter", "unit": "in", "type": "number", "default": 0.0,
     "group": "Design", "help": "Sets d and the shear span (Eriksson); 0 ignores the bar size."},
    {"key": "ash_cover_in", "label": "Hanger bar cover", "unit": "in", "type": "number", "default": 0.0,
     "group": "Design", "help": "Cover from the dap face to the hanger (Ash) bars; part of the shear span a."},
    {"key": "thin_webbed", "label": "Thin-webbed member", "type": "bool", "default": False, "group": "Design",
     "help": "Limits phi Vn to phi 5 lambda sqrt(f'c) bn d; no member shear capacity near the dap."},
    {"key": "modify_concrete_extents", "label": "Remove dap concrete from self weight", "type": "bool",
     "default": False, "group": "Design", "advanced": True,
     "help": "Lowers the dap reactions by the weight of the recesses (Eriksson's 'modify concrete extents')."},
]
for _k, _lab, _size, _qty, _legs, _help in (
        ("As", "As (main nib bars)", "#5", 1, 1, "Flexure / direct-shear tension bars."),
        ("Ash", "Ash (hanger)", "#7", 1, 1, "Hanger bars at the re-entrant corner."),
        ("Av", "Av (nib stirrups)", "#5", 1, 1, "Vertical bars in the extended end."),
        ("Ah", "Ah (horizontal)", "#4", 2, 2, "Horizontal bars in the nib.")):
    FIELDS += [
        {"key": f"bars.{_k}.size", "label": f"{_lab} size", "type": "choice", "default": _size,
         "choices": list(BARS), "group": "Provided bars", "help": _help},
        {"key": f"bars.{_k}.qty", "label": f"{_k} quantity", "type": "int", "default": _qty, "group": "Provided bars",
         "help": "Bars per web."},
        {"key": f"bars.{_k}.legs", "label": f"{_k} legs per bar", "type": "int", "default": _legs,
         "group": "Provided bars", "help": "Closed ties / U bars count two legs.", "advanced": _k != "Ah"},
    ]
FIELDS += [
    {"key": "plate_thickness_in", "label": "Bearing plate thickness", "unit": "in", "type": "number", "default": 0.5,
     "group": "Advanced", "advanced": True, "help": "d = h - plate - db/2 (Eriksson: 0.5 in)."},
    {"key": "mu", "label": "Friction coefficient mu", "unit": "-", "type": "number", "default": 0.0,
     "group": "Advanced", "advanced": True, "help": "0 = monolithic concrete, 1.4 lambda."},
    {"key": "webs", "label": "Webs sharing the reaction", "unit": "-", "type": "int", "default": 0,
     "group": "Advanced", "advanced": True, "help": "0 = the stem count (Eriksson mode: 2 for every tee)."},
    {"key": "vu_kip", "label": "Vu per web (override)", "unit": "kip", "type": "number", "default": 0.0,
     "group": "Advanced", "advanced": True, "help": "0 = largest factored reaction from the analysis."},
    {"key": "nu_kip", "label": "Nu per web (override)", "unit": "kip", "type": "number", "default": 0.0,
     "group": "Advanced", "advanced": True, "help": "0 = Nu/Vu times the factored dead reaction."},
    {"key": "eriksson", "label": "Match Eriksson Beam exactly", "type": "bool", "default": False,
     "group": "Advanced", "advanced": True,
     "help": "Eriksson's rules: reaction / 2 on any tee, a without the nib length, required Av/Ah in phi Vn."},
]
DEFAULTS = {f["key"]: f["default"] for f in FIELDS}


def _get(d, key):
    """Value at a dotted key of d; missing or None -> the FIELDS default."""
    cur = d
    for part in key.split("."):
        if not isinstance(cur, dict) or cur.get(part) is None:
            return DEFAULTS.get(key)
        cur = cur[part]
    return cur


def to_dict(opts):
    e = lambda x: {"dapped": bool(x.dapped), "height_in": x.height, "length_in": x.length,
                   "deck_held_back": bool(x.deck_held_back)}
    return {"start": e(opts.start), "end": e(opts.end),
            "design": opts.design, "load_eccentricity_in": opts.load_eccentricity, "nu_vu": opts.nu_vu,
            "bar_diameter_in": opts.bar_diameter, "ash_cover_in": opts.ash_cover,
            "thin_webbed": bool(opts.thin_webbed), "modify_concrete_extents": bool(opts.modify_concrete_extents),
            "bars": {k: {"size": b.size, "qty": b.qty, "legs": b.legs} for k, b in opts.bars.items()},
            "plate_thickness_in": opts.plate_thickness, "mu": opts.mu, "webs": opts.webs,
            "vu_kip": opts.vu / 1000.0, "nu_kip": opts.nu / 1000.0, "eriksson": bool(opts.eriksson),
            **({"lambda": opts.lam} if opts.lam is not None else {})}


def from_dict(d):
    """Missing or null keys take the FIELDS defaults (as the GUI does); unknown values raise ValueError."""
    d = d if isinstance(d, dict) else {}
    g = lambda k: _get(d, k)
    bars = {}
    for k in ("As", "Ash", "Av", "Ah"):
        size = g(f"bars.{k}.size")
        if size not in BARS:
            raise ValueError(f"dap: unknown bar size {size!r} for {k} (use one of {', '.join(BARS)})")
        qty, legs = int(g(f"bars.{k}.qty")), int(g(f"bars.{k}.legs"))
        if qty < 0 or legs < 1:
            raise ValueError(f"dap: {k} quantity must be >= 0 and legs >= 1")
        bars[k] = BarSet(size, qty, legs)
    eriksson = bool(g("eriksson"))
    design = d.get("design") or ("auto" if eriksson else "provided")
    if design not in ("auto", "provided"):
        raise ValueError("dap: design must be 'auto' or 'provided'")
    ecc = d.get("load_eccentricity_in")
    end = lambda s: DapEnd(bool(g(f"{s}.dapped")), float(g(f"{s}.height_in")), float(g(f"{s}.length_in")),
                           bool(g(f"{s}.deck_held_back")))
    return Options(start=end("start"), end=end("end"),
                   load_eccentricity=None if ecc is None else float(ecc),
                   nu_vu=float(g("nu_vu")), bar_diameter=float(g("bar_diameter_in")),
                   ash_cover=float(g("ash_cover_in")), thin_webbed=bool(g("thin_webbed")),
                   modify_concrete_extents=bool(g("modify_concrete_extents")), design=design, bars=bars,
                   plate_thickness=float(g("plate_thickness_in")), mu=float(g("mu")), webs=int(g("webs")),
                   vu=float(g("vu_kip")) * 1000.0, nu=float(g("nu_kip")) * 1000.0, eriksson=eriksson,
                   lam=None if d.get("lambda") is None else float(d["lambda"]))


def from_ebf(p, member):
    """Eriksson StructuralModel.Dap (DapInformation) -> Options in Eriksson mode, None when no end is dapped."""
    d = (p.get("StructuralModel") or {}).get("Dap") or {}

    def end(e):
        e = e or {}
        return DapEnd(bool(e.get("DapEnd", False)), float(e.get("Height", 0.0) or 0.0),
                      float(e.get("Length", 0.0) or 0.0), bool(e.get("DeckHeldback", False)))
    s, e = end(d.get("StartDap")), end(d.get("EndDap"))
    if not (s.dapped or e.dapped):
        return None
    if d.get("ModifyConcreteExtents"):
        member.warnings.append("dapped ends: 'modify concrete extents' is applied to the dap reactions only; the "
                               "member analysis keeps the full section and strands at the daps (Eriksson cuts them)")
    if getattr(member.shape, "kind", "") == "single tee":
        member.warnings.append("dapped ends: Eriksson designs a single-tee dap for half the reaction (as on a "
                               "double tee); set extras.dap.webs = 1 or eriksson = false for the whole reaction")
    # Eriksson's dap takes lambda from the precast's lambda field (UserDefinedLambda / CalculatedLambda), not
    # from the concrete type the member analysis uses (probed, README item 23)
    from ..ebf_import import field_lambda
    pre = ((p.get("DesignCriteria") or {}).get("Concrete") or {}).get("Precast") or {}
    lam = field_lambda(pre)
    return Options(start=s, end=e, load_eccentricity=float(d.get("LoadEccentricity", 0.0) or 0.0),
                   nu_vu=float(d.get("NuVu", 0.2)), bar_diameter=float(d.get("AssumedBarDiameter", 0.0) or 0.0),
                   ash_cover=float(d.get("AshCover", 0.0) or 0.0), thin_webbed=bool(d.get("ThinWebbedMember", False)),
                   modify_concrete_extents=bool(d.get("ModifyConcreteExtents", False)), design="auto",
                   eriksson=True, lam=None if lam == member.concrete.lightweight_lambda else lam)


# ---------------------------------------------------------------- section data at the dap

def applies(shape):
    return getattr(shape, "kind", None) in APPLIES_TO


def web_geometry(shape, geom):
    """(precast height, deck/flange thickness, web height below the flange, web width at its top, at its
    bottom) as Eriksson takes them for the dap."""
    H = geom.ymax - geom.ymin
    if shape.kind in TEE_KINDS:
        return H, shape.flange_thickness, shape.stem_height, shape.stem_top_width, shape.stem_bottom_width
    if shape.kind in ("inverted tee", "L beam"):
        return H, 0.0, H, shape.stem_width, shape.stem_width
    if shape.kind == "spandrel":
        return H, 0.0, H, shape.stem_thickness, shape.stem_thickness
    raise ValueError(f"dapped ends are not available for a {shape.kind} section")


def nib(shape, geo, e, opts):
    """(nib depth h, depth d to the As bars) of one dapped end."""
    H, deck = geo[0], geo[1]
    h = H - e.height - (deck if e.deck_held_back else 0.0)
    return h, h - opts.plate_thickness - opts.bar_diameter / 2.0


def validate(member, opts):
    """Raise ValueError for dap geometry that cannot be designed (called before the analysis)."""
    if not applies(member.shape):
        return
    geo = web_geometry(member.shape, member.shape.geometry())
    if opts.nu_vu < 0:
        raise ValueError("dap: Nu/Vu must be >= 0")
    for side, e in (("start", opts.start), ("end", opts.end)):
        if not e.dapped:
            continue
        if e.height <= 0:
            raise ValueError(f"dap at the {side}: dap height must be > 0 in")
        if e.length <= 0:
            raise ValueError(f"dap at the {side}: dap length must be > 0 in")
        if e.length > member.length / 2.0:
            raise ValueError(f"dap at the {side}: dap length {e.length:g} in exceeds half the member length")
        h, d = nib(member.shape, geo, e, opts)
        if h <= 0 or d <= 0 or e.height >= geo[2] - 1e-9:   # also must leave web below the flange

            raise ValueError(f"dap at the {side}: dap height {e.height:g} in leaves no nib (h = {h:g} in, "
                             f"d = {d:g} in on a {geo[0]:g} in deep section; the dap must stay below the "
                             f"{geo[2]:g} in web)")


def prepare(member, opts):
    validate(member, opts)


def mue_cap(mu, lam):
    """Upper limit of the effective friction coefficient (PCI Table 5.3.6.1 as Eriksson applies it)."""
    r = mu / lam
    if r >= 1.4 - 1e-12:
        return 3.4
    if r <= 1.0 + 1e-12:
        return 2.9
    return 3.4 - (1.4 - r) * 5.0 / 24.0


def hook_ldh(db, fy, fc, lam):
    """ACI 318-14 25.4.3.1 hooked bar: max(0.02 fy db / (lambda sqrt f'c), 8 db, 6 in)."""
    return max(0.02 * fy * db / (lam * math.sqrt(fc)), 8.0 * db, 6.0)


def straight_ld(db, fy, fc, lam, cover=COVER):
    """ACI 318-14 25.4.2 straight bar in tension as Eriksson does it for the dap As bars (top bar
    psi_t = 1.3): the lesser of the simplified (Table 25.4.2.2) and general (25.4.2.3, cb = 0.5 + db/2,
    Ktr = 0) lengths, at least 12 in."""
    if db <= 0:
        return 12.0
    psi_t = 1.3
    small = db <= 0.75 + 1e-9                       # #6 and smaller
    c = (1 / 25.0) if small else (1 / 20.0)
    if db > cover + 1e-9:                           # "other cases" row: cover less than db
        c *= 1.5
    ld_s = c * fy * psi_t / (lam * math.sqrt(fc)) * db
    psi_s = 0.8 if small else 1.0
    conf = min((0.5 + db / 2.0) / db, 2.5)
    ld_g = 3.0 / 40.0 * fy * psi_t * psi_s / (lam * math.sqrt(fc) * conf) * db
    return max(min(ld_s, ld_g), 12.0)


def shear_friction_limit(fc, lam, Acr):
    """ACI 318-14 Table 22.9.4.4 upper limit on Vn for shear friction: normalweight concrete placed
    monolithically: min(0.2 f'c, 480 + 0.08 f'c, 1600) Ac; other cases (lightweight): min(0.2 f'c, 800) Ac."""
    if lam >= 1.0 - 1e-9:
        return min(0.2 * fc, 480.0 + 0.08 * fc, 1600.0) * Acr
    return min(0.2 * fc, 800.0) * Acr


# ---------------------------------------------------------------- analysis

def reactions(solver, opts):
    """Largest factored reaction and largest factored dead reaction at each support over the included
    strength combinations, whole member: {"start": (R, Rdead), "end": (R, Rdead)}."""
    from ..statics import Loading
    beam = solver.beam_for("inplace")
    cases = ("SW", "Dt", "Dnc", "Dc") + solver.live_cases
    loads = {k: solver.case_loading(k) for k in cases}
    if opts.modify_concrete_extents:
        # Eriksson removes the recess concrete (the whole section below the dap height) from the self weight
        dt = solver.dt
        notch = Loading()
        for e, x in ((opts.start, lambda ln: ln / 2.0), (opts.end, lambda ln: solver.L - ln / 2.0)):
            if e.dapped and e.height > 0 and e.length > 0:
                area = solver.geom.band(solver.geom.ymin, solver.geom.ymin + e.height)[0]
                w = area * e.length * dt.concrete.unit_weight / 1728.0 * dt.self_weight_multiplier
                notch.add_point(x(e.length), -w)
        loads["SW"] = loads["SW"] + notch
    R = {k: beam.reactions(loads[k]) for k in cases}
    out = {}
    for i, side in enumerate(("start", "end")):
        tot = dead = -math.inf
        for cb in solver.combos("strength"):
            tot = max(tot, sum(solver.combo_factor(cb, k) * R[k][i] for k in cases))
            dead = max(dead, sum(solver.combo_factor(cb, k) * R[k][i] for k in solver.dead_cases))
        out[side] = (tot, dead)
    return out


def design_end(e, opts, Vu, Nu, geo, fc, fy, lam, support=0.0):
    """All dapped-end quantities for one end (lb, in, psi). support = distance of the support (reaction)
    from the member end, in."""
    H, deck, Hw, b_top, b_bot = geo
    db = opts.bar_diameter
    r = db / 2.0
    hr = e.height
    h, ds = nib(None, geo, e, opts)
    bn = b_top - (b_top - b_bot) * (Hw - hr) / (2.0 * Hw)       # mean web width above the dap
    # PCI Table 5.3.6.1: mu = 1.4 lambda (monolithic); Eriksson keeps mu = 1.4 and applies lambda once,
    # in mu_e (probed: its Mu is 1.4 and mu_e scales with lambda, not lambda^2; README item 23)
    mu = opts.mu if opts.mu > 0 else (1.4 if opts.eriksson else 1.4 * lam)
    # development: lambda = 0.75 for lightweight concrete (ACI 318-14 25.4.2.4 / 25.4.3.2; Eriksson the same)
    lam_dev = 1.0 if lam >= 1.0 - 1e-12 else 0.75
    sq = math.sqrt(fc)
    phi = PHI
    warnings = []
    # shear span: reaction -> hanger (Ash) centroid
    e_geo = e.length - support                                  # reaction to the dap face
    if e_geo < 0:
        warnings.append(f"support {support:g} in from the end is beyond the {e.length:g} in dap: the reaction is "
                        "not under the extended end (dap design does not apply as modelled)")
    if opts.load_eccentricity is None:
        ecc = max(e_geo, 0.0)
    else:
        ecc = opts.load_eccentricity
    a = ecc + opts.ash_cover + r
    a_geo = max(e_geo, 0.0) + opts.ash_cover + r
    if a <= 1e-9:
        warnings.append("shear span a = 0: the nib flexure check carries the axial force only (Eriksson's default; "
                        "give the load eccentricity from the dap face)")
    elif a < a_geo - 1e-6:
        warnings.append(f"shear span a = {a:.2f} in is less than the reaction-to-hanger distance {a_geo:.2f} in")
    res = {"Vu": Vu, "Nu": Nu, "height": hr, "length": e.length, "deck_held_back": e.deck_held_back,
           "h": h, "d": ds, "bn": bn, "a": a, "a_geometric": a_geo, "support": support, "phi": phi, "fc": fc,
           "fy": fy, "lambda": lam, "mu": mu, "warnings": warnings}
    bars = opts.bars
    prov = {k: b.area() for k, b in bars.items()}
    res.update({"bars": {k: {"size": b.size, "qty": b.qty, "legs": b.legs, "area": prov[k]} for k, b in bars.items()},
                "As_prov": prov["As"], "Ash_prov": prov["Ash"], "Av_prov": prov["Av"], "Ah_prov": prov["Ah"]})
    if Vu <= 0:
        # uplift / no reaction: nothing for the dap reinforcement to carry downward
        res.update({"no_demand": True, "uplift": Vu < 0, "ok": Vu == 0})
        warnings.append("uplift at this dap (net upward reaction): the dap is not designed for it" if Vu < 0
                        else "no dap demand (zero reaction)")
        return res
    # direct shear: shear friction with mu_e, axial An
    mue_raw = phi * 1000.0 * lam * bn * (Hw - hr) * mu / Vu
    cap = mue_cap(mu, lam)
    mue = min(mue_raw, cap)
    if not opts.eriksson and mue < mu:
        mue = mu        # mu_e is an increased coefficient; never below the basic mu (ACI shear friction)
    An = Nu / (phi * fy)
    Avf = Vu / (phi * fy * mue)
    As_shear = 2.0 * Avf / 3.0 + An
    Ah = 0.5 * (As_shear - An)
    # flexure and axial tension in the nib
    As_flex = (Vu * a / ds + Nu * h / ds) / (phi * fy)
    As_req = max(As_flex, As_shear)
    # diagonal tension at the re-entrant corner (hanger)
    Ash = Vu / (phi * fy)
    # diagonal tension in the extended end
    Vc = 2.0 * lam * sq * bn * ds
    Av = max(0.0, (Vu / phi - Vc) / (2.0 * fy))
    if opts.design == "provided":
        phiVn = phi * ((prov["Av"] + prov["Ah"]) * fy + Vc)
    else:
        phiVn = phi * ((Av + Ah) * fy + Vc)
    limit = phi * 5.0 * lam * sq * bn * ds if opts.thin_webbed else 0.0
    if opts.thin_webbed:
        phiVn = min(phiVn, limit)
    # dt_solver checks (not in Eriksson): shear-friction limit on the nib section, a/d
    Acr = bn * h
    phiVn_sf_max = phi * shear_friction_limit(fc, lam, Acr)
    util = lambda req, pv: req / pv if pv > 0 else (99.0 if req > 0 else 0.0)   # 99 = no bars
    bar_ld = {k: (straight_ld(BARS[b.size][1], fy, fc, lam_dev) if k == "As" else
                  hook_ldh(BARS[b.size][1], fy, fc, lam_dev)) for k, b in bars.items() if k in ("As", "Ah", "Ash")}
    res.update({
        "no_demand": False, "uplift": False,
        "mue": mue, "mue_uncapped": mue_raw, "mue_cap": cap,
        "An": An, "Avf": Avf, "As_shear": As_shear, "As_flexure": As_flex, "As_req": As_req, "Ah_req": Ah,
        "Ash_req": Ash, "Av_req": Av, "Vc_term": Vc, "phiVn": phiVn, "phiVn_limit": limit,
        "Acr": Acr, "phiVn_shear_friction_max": phiVn_sf_max, "a_over_d": a / ds,
        "As_crack_location": hr + opts.plate_thickness + r, "Ash_crack_location": opts.ash_cover + r,
        # Eriksson's development lengths from the assumed bar diameter; *_bar from the provided bar sizes
        "ld_As": straight_ld(db, fy, fc, lam_dev), "ldh_Ah": hook_ldh(db, fy, fc, lam_dev) if db > 0 else 6.0,
        "ldh_Ash": hook_ldh(db, fy, fc, lam_dev) if db > 0 else 6.0,
        "ld_As_bar": bar_ld["As"], "ldh_Ah_bar": bar_ld["Ah"], "ldh_Ash_bar": bar_ld["Ash"],
        "util_As": util(As_req, prov["As"]), "util_Ash": util(Ash, prov["Ash"]),
        "util_Av": util(Av, prov["Av"]), "util_Ah": util(Ah, prov["Ah"]),
        "util_shear": Vu / phiVn if phiVn > 0 else 99.0,
        "util_shear_friction_max": Vu / phiVn_sf_max if phiVn_sf_max > 0 else 99.0,
    })
    if opts.design == "auto" and prov["Ah"] < prov["Av"] - 1e-9:
        warnings.append("auto design: phi Vn uses the required Av and Ah; provide Ah >= Av")
    res["ok"] = all(res[k] <= 1.0 + 1e-9 for k in ("util_As", "util_Ash", "util_Av", "util_Ah", "util_shear",
                                                    "util_shear_friction_max")) and res["a_over_d"] <= 1.0 + 1e-9
    return res


def nib_depth(shape, e, opts=None):
    """Nib depth h of one dapped end (precast height - dap height - flange when the deck is held back)."""
    H, deck, _, _, _ = web_geometry(shape, shape.geometry())
    return H - e.height - (deck if e.deck_held_back else 0.0)


def no_shear_zones(solver, opts):
    """Thin-webbed member: Eriksson credits no member shear capacity (Vc = Vs = 0, Vs required = Vu/phi)
    from a dapped end over the dap length + 2 h (h = nib depth), measured from the member end."""
    if not opts.thin_webbed:
        return []
    try:
        out = []
        if opts.start.dapped:
            out.append((-1e-9, opts.start.length + 2.0 * nib_depth(solver.dt.shape, opts.start)))
        if opts.end.dapped:
            out.append((solver.L - opts.end.length - 2.0 * nib_depth(solver.dt.shape, opts.end), solver.L + 1e-9))
        return out
    except (ValueError, AttributeError):   # section the dap does not apply to (e.g. cast-flat helper)
        return []


def webs_for(shape, opts):
    if opts.webs > 0:
        return opts.webs
    if shape.kind in TEE_KINDS:
        return 2 if opts.eriksson else max(1, int(getattr(shape, "stem_count", 1) or 1))
    return 1


def run(solver, res, opts):
    dt = solver.dt
    if not applies(dt.shape):
        return {"webs": 0, "ends": {}, "ok": True, "no_shear_zones": [],
                "warnings": [f"dapped ends do not apply to a {dt.shape.kind} section: check skipped"]}
    geo = web_geometry(dt.shape, solver.geom)
    n = webs_for(dt.shape, opts)
    R = reactions(solver, opts)
    fc, fy = dt.concrete.fc, dt.rebar_steel.fy
    lam = opts.lam if opts.lam is not None else (dt.concrete.lightweight_lambda or 1.0)
    out = {"webs": n, "ends": {}, "warnings": [], "eriksson": opts.eriksson, "design": opts.design}
    if opts.eriksson and dt.shape.kind == "single tee" and opts.webs == 0:
        out["warnings"].append("single tee: Eriksson's rule designs the dap for half the reaction")
    supports = {"start": dt.bearing_start, "end": dt.bearing_end}
    for side, e in (("start", opts.start), ("end", opts.end)):
        if not e.dapped:
            continue
        Rt, Rd = R[side]
        Vu = opts.vu if opts.vu > 0 else Rt / n
        Nu = opts.nu if opts.nu > 0 else opts.nu_vu * max(Rd, 0.0) / n
        r = design_end(e, opts, Vu, Nu, geo, fc, fy, lam, supports[side])
        out["ends"][side] = r
        out["warnings"] += [f"{side} dap: {w}" for w in r["warnings"]]
    out["ok"] = all(r["ok"] for r in out["ends"].values())
    out["no_shear_zones"] = no_shear_zones(solver, opts)
    return out


# ---------------------------------------------------------------- output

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
    """Rows (CheckRow) with util = required / provided (or Vu / phiVn)."""
    rows = []
    for side, r in out["ends"].items():
        p = f"dap {side}"
        if r.get("no_demand"):
            rows.append(CheckRow(f"{p}: demand", r["ok"], "uplift: net upward reaction, dap not designed for it"
                                 if r["uplift"] else "no dap demand (zero reaction)", 0.0 if r["ok"] else None))
            continue
        auto = out.get("design", "auto") == "auto"
        rows += [
            CheckRow(f"{p}: As (flexure / direct shear)", r["util_As"] <= 1.0,
                     f"{r['As_req']:.3f} / {r['As_prov']:.3f} in2 (flexure {r['As_flexure']:.3f}, shear {r['As_shear']:.3f})",
                     r["util_As"]),
            CheckRow(f"{p}: Ah (horizontal)", r["util_Ah"] <= 1.0, f"{r['Ah_req']:.3f} / {r['Ah_prov']:.3f} in2",
                     r["util_Ah"]),
            CheckRow(f"{p}: Ash (hanger)", r["util_Ash"] <= 1.0, f"{r['Ash_req']:.3f} / {r['Ash_prov']:.3f} in2",
                     r["util_Ash"]),
            CheckRow(f"{p}: Av (extended end)", r["util_Av"] <= 1.0, f"{r['Av_req']:.3f} / {r['Av_prov']:.3f} in2",
                     r["util_Av"]),
            CheckRow(f"{p}: diagonal tension phiVn", r["util_shear"] <= 1.0,
                     f"Vu {r['Vu'] / 1000:.1f} / phiVn {r['phiVn'] / 1000:.1f} kip"
                     + (" (uses required Av and Ah, as Eriksson; provide Ah >= Av)" if auto else " (provided Av, Ah)"),
                     r["util_shear"]),
            CheckRow(f"{p}: direct shear limit" + NOT_ERIKSSON, r["util_shear_friction_max"] <= 1.0,
                     f"Vu {r['Vu'] / 1000:.1f} / phi Vn,max {r['phiVn_shear_friction_max'] / 1000:.1f} kip "
                     f"(ACI 318-14 Table 22.9.4.4 on bn h = {r['Acr']:.0f} in2)", r["util_shear_friction_max"]),
            CheckRow(f"{p}: shear span a/d <= 1" + NOT_ERIKSSON, r["a_over_d"] <= 1.0,
                     f"a {r['a']:.2f} / d {r['d']:.2f} in = {r['a_over_d']:.2f}", r["a_over_d"]),
        ]
    return rows


def report(out):
    lines = [f"Per web; reaction shared by {out['webs']} web(s). phi = {PHI}. "
             + ("Eriksson Beam mode." if out.get("eriksson") else "dt_solver design mode.")]
    for a, b in out.get("no_shear_zones", []):
        lines.append(f"Thin-webbed: member shear capacity not credited from x = {max(a, 0):.1f} to {b:.1f} in "
                     "(dap length + 2h; Vs required = Vu/phi there).")
    for w in out.get("warnings", []):
        lines.append("WARNING: " + w)
    for side, r in out["ends"].items():
        lines += ["", f"{side.title()} dap: {r['height']:g} in high x {r['length']:g} in long"
                  + (" (deck held back)" if r["deck_held_back"] else "")]
        if r.get("no_demand"):
            lines.append(f"  Vu = {r['Vu'] / 1000:.2f} kip: " + ("uplift, dap not designed for it" if r["uplift"]
                                                                 else "no dap demand"))
            continue
        bs = r["bars"]
        lines += [
            f"  Vu = {r['Vu'] / 1000:.2f} kip   Nu = {r['Nu'] / 1000:.2f} kip   a = {r['a']:.3f} in "
            f"(reaction to hanger {r['a_geometric']:.3f} in)   a/d = {r['a_over_d']:.2f}",
            f"  h = {r['h']:.3f} in   d = {r['d']:.3f} in   bn = {r['bn']:.3f} in   f'c = {r['fc']:.0f} psi   "
            f"fy = {r['fy']:.0f} psi   lambda = {r['lambda']:g}",
            f"  mu = {r['mu']:.2f}   mu_e = {r['mue']:.3f} (cap {r['mue_cap']:.3f})",
            f"  Flexure + axial tension          As  = {r['As_flexure']:.3f} in2",
            f"  Direct shear (shear friction)    As  = {r['As_shear']:.3f} in2  (Avf {r['Avf']:.3f}, "
            f"An {r['An']:.3f})   Ah = {r['Ah_req']:.3f} in2",
            f"  Direct shear limit (ACI Table 22.9.4.4, dt_solver)  phi Vn,max = "
            f"{r['phiVn_shear_friction_max'] / 1000:.2f} kip",
            f"  Hanger (re-entrant corner)       Ash = {r['Ash_req']:.3f} in2",
            f"  Diagonal tension, extended end   Av  = {r['Av_req']:.3f} in2   phiVn = {r['phiVn'] / 1000:.2f} kip"
            + (f" (thin web limit {r['phiVn_limit'] / 1000:.2f})" if r["phiVn_limit"] else ""),
            f"  Development (provided bars): As {bs['As']['size']} ld = {r['ld_As_bar']:.1f} in, "
            f"Ah {bs['Ah']['size']} ldh = {r['ldh_Ah_bar']:.1f} in, Ash {bs['Ash']['size']} ldh = {r['ldh_Ash_bar']:.1f} in"
            f"   (Eriksson, assumed db: {r['ld_As']:.1f} / {r['ldh_Ah']:.1f} / {r['ldh_Ash']:.1f} in)",
            "  Bars provided: " + ", ".join(
                f"{k} {b['qty']} {b['size']}" + (f" x {b['legs']} legs" if b["legs"] != 1 else "")
                + f" ({b['area']:.2f} in2)" for k, b in bs.items()),
            f"  Utilization: As {r['util_As']:.2f}  Ah {r['util_Ah']:.2f}  Ash {r['util_Ash']:.2f}  "
            f"Av {r['util_Av']:.2f}  shear {r['util_shear']:.2f}  direct-shear limit "
            f"{r['util_shear_friction_max']:.2f}  -> {'OK' if r['ok'] else 'NOT OK'}",
        ]
    return lines
