"""Dapped-end design (PCI Design Handbook, dapped-end connections: 7th ed. 5.6, unchanged in the 8th ed.), as
Eriksson Beam v5.3 does it (Eriksson's own code class for it is PciDesignHandbook_7th.DapChecks).

For each dapped end the reaction carried by one web (stem) is checked for the five PCI failure modes:

  1. flexure + axial tension in the extended end (nib)       As >= [Vu a/d + Nu h/d] / (phi fy)
  2. direct shear at the junction of the nib and the beam    As >= 2 Avf/3 + An, Ah >= 0.5 (As - An),
                                                             Avf = Vu / (phi fy mu_e), An = Nu / (phi fy)
                                                             (mu_e: shear-friction effective coefficient, PCI 5.3.6)
  3. diagonal tension at the re-entrant corner (hanger)      Ash >= Vu / (phi fy)
  4. diagonal tension in the extended end                    Av >= [Vu/phi - 2 lambda sqrt(f'c) bn d] / (2 fy)
                                                             phi Vn = phi [(Av + Ah) fy + 2 lambda sqrt(f'c) bn d]

  5. anchorage of the bars (development lengths, ACI 318 25.4)

Black-box findings reproduced exactly (see README "Dapped ends"):
  * Vu = largest factored reaction of the included strength combinations at that end, per web:
    tees (single, double, multi-stem) divide the reaction by 2 whatever their stem count; inverted tees,
    L beams and spandrels carry the whole reaction on their one web.
  * Nu = (Nu/Vu) x the largest factored *dead* reaction (dead cases, plus roof when roof is not treated
    as live, with each combination's own factor), per web -- not Nu/Vu x Vu.
  * phi = 0.75 always (not the member's shear resistance factor); fy = rebar yield.
  * nib height h = precast height - dap height (- deck/flange thickness when the deck is held back);
    d = h - 0.5 in (bearing plate) - db/2;  bn = average web width over the web height above the dap
    (the flange / deck excluded), webs tapering linearly from the bottom to the underside of the flange.
  * mu_e = phi 1000 lambda bn (h_web - dap height) mu / Vu  (lambda applied on top of mu = 1.4 lambda,
    h_web = web height below the flange), capped at 3.4 for mu/lambda >= 1.4, 2.9 for mu/lambda <= 1.0,
    3.4 - (1.4 - mu/lambda) 5/24 in between.
  * shear span a = load eccentricity + hanger cover + db/2 (the dap length does not enter).
  * "Auto design" (Eriksson's only mode for beams): phi Vn uses the *required* Av and Ah; the provided bars
    are Eriksson's defaults (As 1 #5, Ash 1 #7, Av 1 #5, Ah 2 #4 x 2 legs) and only give utilizations.
    design = "provided" uses the provided Av and Ah in phi Vn (Eriksson's ManualDesign).
  * thin-webbed member: phi Vn <= phi 5 lambda sqrt(f'c) bn d (PCI thin-stemmed limit), also reported as the limit.
  * development: hooked Ah / Ash ldh = max(0.02 fy db / (lambda sqrt f'c), 8 db, 6 in); straight As
    ld = max(min(ACI 25.4.2.3 simplified, ACI 25.4.2.4 general), 12 in) with psi_t = 1.3 (top bar),
    psi_s = 0.8 for db <= 0.75 in, cb = 0.5 in + db/2, Ktr = 0, and the "other cases" row when db > 1 in cover.
    With bar diameter 0 the minimum lengths (6 / 12 in) are reported, as Eriksson.

Units: lb, in, psi inside; to_dict / from_dict use in, kip and bar names ("#5").
"""
import math
from dataclasses import dataclass, field, asdict

NAME = "dap"
TITLE = "Dapped ends (PCI dapped-end design)"
INTRO = "Dapped-end reinforcement (PCI Design Handbook dapped-end design) at either or both ends, per web."
APPLIES_TO = ("double tee", "single tee", "multi-stem tee", "inverted tee", "L beam", "spandrel")

TEE_KINDS = ("double tee", "single tee", "multi-stem tee")
PHI = 0.75            # Eriksson uses 0.75 for daps whatever the member's shear factor
BARS = {"#3": (0.11, 0.375), "#4": (0.20, 0.5), "#5": (0.31, 0.625), "#6": (0.44, 0.75), "#7": (0.60, 0.875),
        "#8": (0.79, 1.0), "#9": (1.00, 1.128), "#10": (1.27, 1.27), "#11": (1.56, 1.41)}
COVER = 1.0           # Eriksson's dap concrete cover (fixed)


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
    legs: int = 1                # Ah only: legs per bar (Eriksson: 2)

    def area(self):
        return self.qty * self.legs * BARS[self.size][0]


def _default_bars():
    # Eriksson's auto-design bars (they do not change with the load)
    return {"As": BarSet("#5", 1), "Ash": BarSet("#7", 1), "Av": BarSet("#5", 1), "Ah": BarSet("#4", 2, 2)}


@dataclass
class Options:
    start: DapEnd = field(default_factory=DapEnd)
    end: DapEnd = field(default_factory=DapEnd)
    load_eccentricity: float = 0.0   # reaction from the face of the nib side of the hanger, in (adds to a)
    nu_vu: float = 0.2               # Nu / Vu (PCI: at least 0.2)
    bar_diameter: float = 0.0        # assumed bar diameter (d, a and development lengths), in; 0 = ignore
    ash_cover: float = 0.0           # cover to the hanger bars from the dap face, in (adds to a)
    thin_webbed: bool = False        # limit phi Vn to phi 5 lambda sqrt(f'c) bn d
    modify_concrete_extents: bool = False  # remove the dap concrete from the self weight (Eriksson's option)
    design: str = "auto"             # auto: phi Vn from required Av, Ah (Eriksson); provided: from the bars below
    bars: dict = field(default_factory=_default_bars)
    plate_thickness: float = 0.5     # bearing plate under the nib (d = h - plate - db/2), in
    mu: float = 0.0                  # friction coefficient; 0 = monolithic 1.4 lambda
    webs: int = 0                    # webs sharing the reaction; 0 = Eriksson (2 for tees, 1 otherwise)
    vu: float = 0.0                  # override Vu per web, lb (0 = from the analysis)
    nu: float = 0.0                  # override Nu per web, lb (0 = Nu/Vu rule)


# ---------------------------------------------------------------- inputs / JSON

FIELDS = [
    {"key": "start.dapped", "label": "Dap at the start", "type": "bool", "default": True, "group": "Start dap",
     "help": "Recess at the member start (left end)."},
    {"key": "start.height_in", "label": "Dap height", "unit": "in", "type": "number", "default": 14.0,
     "group": "Start dap", "help": "Height of the recess from the bottom of the member.",
     "show_if": {"path": "start.dapped", "truthy": True}},
    {"key": "start.length_in", "label": "Dap length", "unit": "in", "type": "number", "default": 8.0,
     "group": "Start dap", "help": "Length of the recess from the member end.",
     "show_if": {"path": "start.dapped", "truthy": True}},
    {"key": "start.deck_held_back", "label": "Deck held back", "type": "bool", "default": False, "group": "Start dap",
     "help": "Flange / deck stopped short over the nib: nib height loses the flange thickness.",
     "show_if": {"path": "start.dapped", "truthy": True}},
    {"key": "end.dapped", "label": "Dap at the end", "type": "bool", "default": True, "group": "End dap",
     "help": "Recess at the member end (right end)."},
    {"key": "end.height_in", "label": "Dap height", "unit": "in", "type": "number", "default": 14.0,
     "group": "End dap", "help": "Height of the recess from the bottom of the member.",
     "show_if": {"path": "end.dapped", "truthy": True}},
    {"key": "end.length_in", "label": "Dap length", "unit": "in", "type": "number", "default": 8.0,
     "group": "End dap", "help": "Length of the recess from the member end.",
     "show_if": {"path": "end.dapped", "truthy": True}},
    {"key": "end.deck_held_back", "label": "Deck held back", "type": "bool", "default": False, "group": "End dap",
     "help": "Flange / deck stopped short over the nib: nib height loses the flange thickness.",
     "show_if": {"path": "end.dapped", "truthy": True}},
    {"key": "load_eccentricity_in", "label": "Load eccentricity", "unit": "in", "type": "number", "default": 0.0,
     "group": "Design", "help": "Distance from the hanger face to the reaction; part of the shear span a."},
    {"key": "nu_vu", "label": "Axial force ratio Nu/Vu", "unit": "-", "type": "number", "default": 0.2,
     "group": "Design", "help": "Restraint force; applied to the factored dead reaction (as Eriksson)."},
    {"key": "bar_diameter_in", "label": "Assumed bar diameter", "unit": "in", "type": "number", "default": 0.0,
     "group": "Design", "help": "Sets d, the shear span and the development lengths; 0 ignores the bar size."},
    {"key": "ash_cover_in", "label": "Hanger bar cover", "unit": "in", "type": "number", "default": 0.0,
     "group": "Design", "help": "Cover from the dap face to the hanger (Ash) bars; part of the shear span a."},
    {"key": "thin_webbed", "label": "Thin-webbed member", "type": "bool", "default": False, "group": "Design",
     "help": "Limits phi Vn to phi 5 lambda sqrt(f'c) bn d (PCI thin-stemmed limit)."},
    {"key": "modify_concrete_extents", "label": "Remove dap concrete from self weight", "type": "bool",
     "default": False, "group": "Design", "advanced": True,
     "help": "Lowers the reactions by the weight of the recesses (Eriksson's 'modify concrete extents')."},
    {"key": "design", "label": "phi Vn from", "type": "choice", "default": "auto", "group": "Design",
     "choices": [["auto", "Required Av and Ah (Eriksson auto design)"], ["provided", "Provided Av and Ah bars"]],
     "help": "Eriksson's auto design uses the required Av and Ah in the diagonal-tension capacity."},
    {"key": "bars.As.size", "label": "As (main nib bars) size", "type": "choice", "default": "#5",
     "choices": list(BARS), "group": "Provided bars", "help": "Flexure / direct-shear tension bars."},
    {"key": "bars.As.qty", "label": "As quantity", "type": "int", "default": 1, "group": "Provided bars",
     "help": "Bars per web."},
    {"key": "bars.Ash.size", "label": "Ash (hanger) size", "type": "choice", "default": "#7",
     "choices": list(BARS), "group": "Provided bars", "help": "Hanger bars at the re-entrant corner."},
    {"key": "bars.Ash.qty", "label": "Ash quantity", "type": "int", "default": 1, "group": "Provided bars",
     "help": "Bars per web."},
    {"key": "bars.Av.size", "label": "Av (nib stirrup) size", "type": "choice", "default": "#5",
     "choices": list(BARS), "group": "Provided bars", "help": "Vertical bars in the extended end."},
    {"key": "bars.Av.qty", "label": "Av quantity", "type": "int", "default": 1, "group": "Provided bars",
     "help": "Bars per web."},
    {"key": "bars.Ah.size", "label": "Ah (horizontal) size", "type": "choice", "default": "#4",
     "choices": list(BARS), "group": "Provided bars", "help": "Horizontal bars in the nib."},
    {"key": "bars.Ah.qty", "label": "Ah quantity", "type": "int", "default": 2, "group": "Provided bars",
     "help": "Bars per web."},
    {"key": "bars.Ah.legs", "label": "Ah legs per bar", "type": "int", "default": 2, "group": "Provided bars",
     "help": "Closed ties / U bars count two legs."},
    {"key": "plate_thickness_in", "label": "Bearing plate thickness", "unit": "in", "type": "number", "default": 0.5,
     "group": "Advanced", "advanced": True, "help": "d = h - plate - db/2 (Eriksson: 0.5 in)."},
    {"key": "mu", "label": "Friction coefficient mu", "unit": "-", "type": "number", "default": 0.0,
     "group": "Advanced", "advanced": True, "help": "0 = monolithic concrete, 1.4 lambda."},
    {"key": "webs", "label": "Webs sharing the reaction", "unit": "-", "type": "int", "default": 0,
     "group": "Advanced", "advanced": True, "help": "0 = as Eriksson: 2 for tees, 1 for beams and spandrels."},
    {"key": "vu_kip", "label": "Vu per web (override)", "unit": "kip", "type": "number", "default": 0.0,
     "group": "Advanced", "advanced": True, "help": "0 = largest factored reaction from the analysis."},
    {"key": "nu_kip", "label": "Nu per web (override)", "unit": "kip", "type": "number", "default": 0.0,
     "group": "Advanced", "advanced": True, "help": "0 = Nu/Vu times the factored dead reaction."},
]


def _end_dict(e):
    return {"dapped": bool(e.dapped), "height_in": e.height, "length_in": e.length,
            "deck_held_back": bool(e.deck_held_back)}


def _end_from(d):
    d = d or {}
    return DapEnd(bool(d.get("dapped", False)), float(d.get("height_in", 0.0) or 0.0),
                  float(d.get("length_in", 0.0) or 0.0), bool(d.get("deck_held_back", False)))


def to_dict(opts):
    return {"start": _end_dict(opts.start), "end": _end_dict(opts.end),
            "load_eccentricity_in": opts.load_eccentricity, "nu_vu": opts.nu_vu,
            "bar_diameter_in": opts.bar_diameter, "ash_cover_in": opts.ash_cover,
            "thin_webbed": bool(opts.thin_webbed), "modify_concrete_extents": bool(opts.modify_concrete_extents),
            "design": opts.design,
            "bars": {k: ({"size": b.size, "qty": b.qty, "legs": b.legs} if k == "Ah" else {"size": b.size, "qty": b.qty})
                     for k, b in opts.bars.items()},
            "plate_thickness_in": opts.plate_thickness, "mu": opts.mu, "webs": opts.webs,
            "vu_kip": opts.vu / 1000.0, "nu_kip": opts.nu / 1000.0}


def from_dict(d):
    d = d or {}
    bars = _default_bars()
    for k, b in (d.get("bars") or {}).items():
        if k in bars and b:
            size = b.get("size", bars[k].size)
            if size not in BARS:
                raise ValueError(f"dap: unknown bar size {size!r} for {k} (use one of {', '.join(BARS)})")
            bars[k] = BarSet(size, int(b.get("qty", bars[k].qty)), int(b.get("legs", bars[k].legs)))
    design = d.get("design", "auto")
    if design not in ("auto", "provided"):
        raise ValueError("dap: design must be 'auto' or 'provided'")
    return Options(start=_end_from(d.get("start")), end=_end_from(d.get("end")),
                   load_eccentricity=float(d.get("load_eccentricity_in", 0.0) or 0.0),
                   nu_vu=float(d.get("nu_vu", 0.2)), bar_diameter=float(d.get("bar_diameter_in", 0.0) or 0.0),
                   ash_cover=float(d.get("ash_cover_in", 0.0) or 0.0), thin_webbed=bool(d.get("thin_webbed", False)),
                   modify_concrete_extents=bool(d.get("modify_concrete_extents", False)), design=design, bars=bars,
                   plate_thickness=float(d.get("plate_thickness_in", 0.5)), mu=float(d.get("mu", 0.0) or 0.0),
                   webs=int(d.get("webs", 0) or 0), vu=float(d.get("vu_kip", 0.0) or 0.0) * 1000.0,
                   nu=float(d.get("nu_kip", 0.0) or 0.0) * 1000.0)


def from_ebf(p, member):
    """Eriksson StructuralModel.Dap (DapInformation) -> Options, None when neither end is dapped."""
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
    return Options(start=s, end=e, load_eccentricity=float(d.get("LoadEccentricity", 0.0) or 0.0),
                   nu_vu=float(d.get("NuVu", 0.2)), bar_diameter=float(d.get("AssumedBarDiameter", 0.0) or 0.0),
                   ash_cover=float(d.get("AshCover", 0.0) or 0.0), thin_webbed=bool(d.get("ThinWebbedMember", False)),
                   modify_concrete_extents=bool(d.get("ModifyConcreteExtents", False)))


# ---------------------------------------------------------------- section data at the dap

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


def design_end(e, opts, Vu, Nu, geo, fc, fy, lam):
    """All PCI 5.6 quantities for one dapped end (lb, in, psi)."""
    H, deck, Hw, b_top, b_bot = geo
    db = opts.bar_diameter
    r = db / 2.0
    hr = e.height
    h = H - hr - (deck if e.deck_held_back else 0.0)          # nib depth
    ds = h - opts.plate_thickness - r                           # depth to the As bars
    bn = b_top - (b_top - b_bot) * (Hw - hr) / (2.0 * Hw)       # mean web width above the dap
    mu = opts.mu if opts.mu > 0 else 1.4 * lam
    sq = math.sqrt(fc)
    phi = PHI
    # direct shear: shear friction with mu_e, axial An
    mue_raw = phi * 1000.0 * lam * bn * (Hw - hr) * mu / Vu if Vu > 0 else mue_cap(mu, lam)
    cap = mue_cap(mu, lam)
    mue = min(mue_raw, cap)
    An = Nu / (phi * fy)
    Avf = Vu / (phi * fy * mue)
    As_shear = 2.0 * Avf / 3.0 + An
    Ah = 0.5 * (As_shear - An)
    # flexure and axial tension in the nib
    a = opts.load_eccentricity + opts.ash_cover + r
    As_flex = (Vu * a / ds + Nu * h / ds) / (phi * fy)
    As_req = max(As_flex, As_shear)
    # diagonal tension at the re-entrant corner (hanger)
    Ash = Vu / (phi * fy)
    # diagonal tension in the extended end
    Vc = 2.0 * lam * sq * bn * ds
    Av = max(0.0, (Vu / phi - Vc) / (2.0 * fy))
    bars = opts.bars
    prov = {k: b.area() for k, b in bars.items()}
    if opts.design == "provided":
        phiVn = phi * ((prov["Av"] + prov["Ah"]) * fy + Vc)
    else:
        phiVn = phi * ((Av + Ah) * fy + Vc)
    limit = phi * 5.0 * lam * sq * bn * ds if opts.thin_webbed else 0.0
    if opts.thin_webbed:
        phiVn = min(phiVn, limit)
    util = lambda req, pv: req / pv if pv > 0 else (99.0 if req > 0 else 0.0)   # 99 = no bars (as Eriksson's 99)
    res = {
        "Vu": Vu, "Nu": Nu, "height": hr, "length": e.length, "deck_held_back": e.deck_held_back,
        "h": h, "d": ds, "bn": bn, "a": a, "phi": phi, "fc": fc, "fy": fy, "lambda": lam, "mu": mu,
        "mue": mue, "mue_uncapped": mue_raw, "mue_cap": cap,
        "An": An, "Avf": Avf, "As_shear": As_shear, "As_flexure": As_flex, "As_req": As_req, "Ah_req": Ah,
        "Ash_req": Ash, "Av_req": Av, "Vc_term": Vc, "phiVn": phiVn, "phiVn_limit": limit,
        "As_crack_location": hr + opts.plate_thickness + r, "Ash_crack_location": opts.ash_cover + r,
        "ld_As": straight_ld(db, fy, fc, lam), "ldh_Ah": hook_ldh(db, fy, fc, lam) if db > 0 else 6.0,
        "ldh_Ash": hook_ldh(db, fy, fc, lam) if db > 0 else 6.0,
        "bars": {k: {"size": b.size, "qty": b.qty, "legs": b.legs, "area": prov[k]} for k, b in bars.items()},
        "As_prov": prov["As"], "Ash_prov": prov["Ash"], "Av_prov": prov["Av"], "Ah_prov": prov["Ah"],
        "util_As": util(As_req, prov["As"]), "util_Ash": util(Ash, prov["Ash"]),
        "util_Av": util(Av, prov["Av"]), "util_Ah": util(Ah, prov["Ah"]),
        "util_shear": Vu / phiVn if phiVn > 0 else 99.0,
    }
    res["ok"] = all(res[k] <= 1.0 + 1e-9 for k in ("util_As", "util_Ash", "util_Av", "util_Ah", "util_shear"))
    return res


def nib_depth(shape, e):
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
    return 2 if shape.kind in TEE_KINDS else 1


def run(solver, res, opts):
    dt = solver.dt
    geo = web_geometry(dt.shape, solver.geom)
    n = webs_for(dt.shape, opts)
    R = reactions(solver, opts)
    fc, fy, lam = dt.concrete.fc, dt.rebar_steel.fy, dt.concrete.lightweight_lambda or 1.0
    out = {"webs": n, "ends": {}}
    for side, e in (("start", opts.start), ("end", opts.end)):
        if not e.dapped:
            continue
        Rt, Rd = R[side]
        Vu = opts.vu if opts.vu > 0 else Rt / n
        Nu = opts.nu if opts.nu > 0 else opts.nu_vu * Rd / n
        out["ends"][side] = design_end(e, opts, Vu, Nu, geo, fc, fy, lam)
    out["ok"] = all(r["ok"] for r in out["ends"].values())
    out["no_shear_zones"] = no_shear_zones(solver, opts)
    return out


# ---------------------------------------------------------------- output

def checks(out):
    rows = []
    for side, r in out["ends"].items():
        p = f"dap {side}"
        rows += [
            (f"{p}: As (flexure / direct shear)", r["util_As"] <= 1.0,
             f"{r['As_req']:.3f} / {r['As_prov']:.3f} in2 (flexure {r['As_flexure']:.3f}, shear {r['As_shear']:.3f})"),
            (f"{p}: Ah (horizontal)", r["util_Ah"] <= 1.0, f"{r['Ah_req']:.3f} / {r['Ah_prov']:.3f} in2"),
            (f"{p}: Ash (hanger)", r["util_Ash"] <= 1.0, f"{r['Ash_req']:.3f} / {r['Ash_prov']:.3f} in2"),
            (f"{p}: Av (extended end)", r["util_Av"] <= 1.0, f"{r['Av_req']:.3f} / {r['Av_prov']:.3f} in2"),
            (f"{p}: diagonal tension phiVn", r["util_shear"] <= 1.0,
             f"Vu {r['Vu'] / 1000:.1f} / phiVn {r['phiVn'] / 1000:.1f} kip"),
        ]
    return rows


def report(out):
    lines = [f"Per web; reaction shared by {out['webs']} web(s). phi = {PHI}."]
    for a, b in out.get("no_shear_zones", []):
        lines.append(f"Thin-webbed: member shear capacity not credited from x = {max(a, 0):.1f} to {b:.1f} in "
                     "(dap length + 2h; Vs required = Vu/phi there).")
    for side, r in out["ends"].items():
        lines += [
            "",
            f"{side.title()} dap: {r['height']:g} in high x {r['length']:g} in long"
            + (" (deck held back)" if r["deck_held_back"] else ""),
            f"  Vu = {r['Vu'] / 1000:.2f} kip   Nu = {r['Nu'] / 1000:.2f} kip   a = {r['a']:.3f} in",
            f"  h = {r['h']:.3f} in   d = {r['d']:.3f} in   bn = {r['bn']:.3f} in   f'c = {r['fc']:.0f} psi   "
            f"fy = {r['fy']:.0f} psi   lambda = {r['lambda']:g}",
            f"  mu = {r['mu']:.2f}   mu_e = {r['mue']:.3f} (cap {r['mue_cap']:.3f})",
            f"  Flexure + axial tension          As  = {r['As_flexure']:.3f} in2",
            f"  Direct shear (shear friction)    As  = {r['As_shear']:.3f} in2  (Avf {r['Avf']:.3f}, "
            f"An {r['An']:.3f})   Ah = {r['Ah_req']:.3f} in2",
            f"  Hanger (re-entrant corner)       Ash = {r['Ash_req']:.3f} in2",
            f"  Diagonal tension, extended end   Av  = {r['Av_req']:.3f} in2   phiVn = {r['phiVn'] / 1000:.2f} kip"
            + (f" (thin web limit {r['phiVn_limit'] / 1000:.2f})" if r["phiVn_limit"] else ""),
            f"  Development: As ld = {r['ld_As']:.1f} in, Ah ldh = {r['ldh_Ah']:.1f} in, Ash ldh = {r['ldh_Ash']:.1f} in",
            "  Bars provided: " + ", ".join(
                f"{k} {b['qty']} {b['size']}" + (f" x {b['legs']} legs" if k == "Ah" else "") + f" ({b['area']:.2f} in2)"
                for k, b in r["bars"].items()),
            f"  Utilization: As {r['util_As']:.2f}  Ah {r['util_Ah']:.2f}  Ash {r['util_Ash']:.2f}  "
            f"Av {r['util_Av']:.2f}  shear {r['util_shear']:.2f}  -> {'OK' if r['ok'] else 'NOT OK'}",
        ]
    return lines
