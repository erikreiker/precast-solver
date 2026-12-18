"""Input model for a precast, prestressed double tee.

Units throughout: lb, in, psi (moments lb-in, line loads lb/in) -- the same units Eriksson Beam
uses internally, so results compare directly. Helpers in `units` convert for reports.
"""
from dataclasses import dataclass, field
from typing import List, Optional, Tuple


from .shapes import (DoubleTeeShape, HollowCoreShape, LedgerShape, PolygonShape,  # noqa: F401  (re-exported)
                     RiserShape, SpandrelShape)


@dataclass
class Concrete:
    fc: float = 5000.0
    fci: float = 3500.0
    unit_weight: float = 150.0     # pcf
    Ec: Optional[float] = None     # None = 33 w^1.5 sqrt(f'c)
    Eci: Optional[float] = None
    lightweight_lambda: float = 1.0
    # lambda of the concrete at release and handling (f'ci); None = lightweight_lambda. Eriksson Beam derives
    # it differently from the in-place one (.ebf imports, README item 23)
    lambda_initial: Optional[float] = None

    def lam_initial(self):
        return self.lightweight_lambda if self.lambda_initial is None else self.lambda_initial

    def ec(self):
        return self.Ec if self.Ec else 33.0 * self.unit_weight ** 1.5 * self.fc ** 0.5

    def eci(self):
        return self.Eci if self.Eci else 33.0 * self.unit_weight ** 1.5 * self.fci ** 0.5


@dataclass
class Topping:
    thickness: float = 0.0     # in; 0 = untopped
    width: float = 0.0         # in
    concrete: Concrete = field(default_factory=lambda: Concrete(fc=4000.0, fci=0.0))
    composite: bool = True
    add_weight: bool = True    # include its weight as a non-composite dead load
    haunch_thickness: float = 0.0   # build-up between the precast and the slab (e.g. over a beam)
    haunch_width: float = 0.0       # 0 = the stem/top width of the section
    # center (on the stem / section top, shifted by `offset`), left or right: the slab's edge flush with that
    # edge of the top of the precast (the stem face of a girder, the wall face of a spandrel)
    alignment: str = "center"
    offset: float = 0.0             # centred slab: its centre this far right (+) of the top's centre, in

    @property
    def present(self):
        return self.thickness > 0 and self.width > 0


@dataclass
class Strand:
    x: float                    # from left edge of flange, in
    y: float                    # from bottom of stems, in
    area: float = 0.153
    diameter: float = 0.5
    debond_start: float = 0.0   # debonded length from member start, in
    debond_end: float = 0.0
    id: int = 0
    pull: Optional[float] = None  # fpj / fpu for this strand; None = the member's strand_steel.pull
    # draped (harped) strand: [(distance from member start, height), ...] sorted by distance, straight
    # between points and level beyond the first / last; None = straight at y
    profile: Optional[List[Tuple[float, float]]] = None

    def y_at(self, x):
        p = self.profile
        if not p:
            return self.y
        if x <= p[0][0]:
            return p[0][1]
        for (x0, y0), (x1, y1) in zip(p, p[1:]):
            if x <= x1:
                return y0 + (y1 - y0) * (x - x0) / (x1 - x0) if x1 > x0 else y1
        return p[-1][1]

    def slope_at(self, x, side=+1):
        """dy/dx of the strand at x (just right of x when side = +1)."""
        p = self.profile
        if not p:
            return 0.0
        xe = x + side * 1e-6
        for (x0, y0), (x1, y1) in zip(p, p[1:]):
            if x0 <= xe <= x1 and x1 > x0:
                return (y1 - y0) / (x1 - x0)
        return 0.0

    def slope_at_fraction(self, xr, length):
        """dy/dx of the segment whose ends, as fractions of the member length (x_i / length), hold the
        station's own fraction xr: x_i / L <= xr < x_i+1 / L, compared exactly (the last segment includes its
        end). Eriksson Beam's choice at a station on or within float noise of a drape point (README item 35)."""
        p = self.profile
        if not p:
            return 0.0
        segs = [(x0 / length, x1 / length, (y1 - y0) / (x1 - x0))
                for (x0, y0), (x1, y1) in zip(p, p[1:]) if x1 > x0]
        for k, (a, b, m) in enumerate(segs):
            if a <= xr < b or (k == len(segs) - 1 and a <= xr <= b):
                return m
        return 0.0


@dataclass
class StrandSteel:
    fpu: float = 270000.0
    Eps: float = 29.0e6
    low_relaxation: bool = True
    pull: float = 0.70          # fpj / fpu


@dataclass
class MildSteel:
    fy: float = 60000.0
    Es: float = 29.0e6


@dataclass
class MildBar:
    """One longitudinal bar or mesh wire, bonded from `start` to `end` (distances from the member start)."""
    x: float
    y: float
    area: float
    diameter: float
    start: float
    end: float
    kind: str = "rebar"            # rebar | mesh (steel from dt.rebar_steel / dt.mesh_steel)
    start_anchor: str = "straight"  # straight | hook | headed | mechanical (development at that bar end;
                                    # mechanical: a device developing fy, fully developed from the end)
    end_anchor: str = "straight"
    use_for_flexure: bool = True    # mesh: Eriksson's "use line wires for phiMn"
    cross_spacing: float = 0.0      # mesh: spacing of the sheet's cross wires (in; 0 = unknown); the wire
                                    # develops over two cross wires, ld = max(ACI, 2 x spacing) (Eriksson)


@dataclass
class StirrupZone:
    """Stirrups at `spacing` from `start` over `length` (in, from the member start); av = area of one
    stirrup set across all webs (in2). A zone is credited from one spacing before its first stirrup to one
    spacing past its last (criteria.stirrup_credit = "eriksson": 12 in past both ends of its length, overlaps
    summed; README item 27); symmetric zones are mirrored about midspan."""
    start: float
    length: float
    spacing: float
    av: float
    symmetric: bool = False


@dataclass
class LineLoad:
    """Uniform (or linearly varying) load per unit length over [start, end] of the member."""
    start: float
    end: float
    w_start: dict           # {"D": .., "Dnc": .., "L": .., "Lr": .., "S": .., "R": .., "W": .., "E": ..} lb/in
    w_end: Optional[dict] = None
    ecc_start: float = 0.0  # horizontal eccentricity from the section centre line (torsion), in
    ecc_end: Optional[float] = None


@dataclass
class PointLoad:
    x: float
    P: dict                 # same case keys, lb
    ecc: float = 0.0        # horizontal eccentricity (torsion), in


@dataclass
class PointMoment:
    """Applied moment about the bending axis, lb-in per case; positive drops the sagging moment
    across x (Eriksson's sign)."""
    x: float
    M: dict


@dataclass
class LoadCombination:
    label: str
    factors: dict           # case -> factor; "D" applies to all dead cases
    include: bool = True


# label suffix of the seismic twin an .ebf import adds for every combination with a seismic factor (Eriksson runs
# each one with the seismic load reversed); the bearing check's Eriksson service reaction keys on it
SEISMIC_TWIN_SUFFIX = " (-E)"


@dataclass
class HandlingStage:
    include: bool = True
    left_lift: float = 24.0     # from member start, in
    right_lift: float = 24.0    # from member end, in
    multiplier: float = 1.0     # dynamic / suction multiplier on self weight


@dataclass
class LossOptions:
    method: str = "PCI"          # PCI (Zia et al.) or MANUAL
    humidity: float = 70.0
    time_release_hr: float = 8.0
    time_erection_hr: float = 720.0
    manual_initial: float = 0.15
    manual_final: float = 0.20      # total final loss (fraction of fpj), as Eriksson
    Kes: float = 1.0
    Kcir: float = 0.9
    Kcr: float = 2.0
    Ksh: float = 1.0
    # Kcr of the concrete at release, for the creep term of the relaxation before the in-place stage
    # (early_relaxation "eriksson"); None = Kcr. Eriksson Beam takes it from the release concrete
    # (README item 23: 1.6 when its lambda field makes it sand-lightweight at release, else 2.0)
    Kcr_initial: Optional[float] = None
    # mixed pulls: "strand" = relaxation of each strand at its own pull (default, conservative for
    # the main strands); "average" = one relaxation from the mean pull of the strands transferred at
    # each point (area x transferred fraction), as Eriksson does (.ebf imports)
    relaxation_pull: str = "strand"
    # live-load regain (Eriksson LossParameters.IncludeLiveLoadRegain; README item 42): the in-place loss of each
    # load combination less n f_cl, the elastic gain of the live loads (L, Lr, S of the combination at full
    # value, and the roof live load R in every combination) at the prestress centroid; the transfer length from
    # the midspan fse with the largest gain. False (default): no regain (conservative)
    live_regain: bool = False
    # relaxation before the in-place stage (release, stripping, construction): "magura" = intrinsic
    # relaxation of the strand at fpj - ES up to time t (default); "eriksson" = the PCI (Zia et al.)
    # relaxation C [Kre - J (SH + CR + ES)] with the stage's ES and creep Kcr Eps fcir / E (E = Eci at
    # release, Ec later) and the final SH, times log10(t_hr) / 5, as Eriksson does (.ebf imports)
    early_relaxation: str = "magura"
    # relaxation constants Kre, J, C: "pci" = PCI Design Handbook values for the strand type and grade
    # (default); "eriksson" = the 270 ksi low-relaxation values whatever the type and grade (.ebf imports)
    relaxation_constants: str = "pci"
    # losses at the transportation / erection stages: "construction" = as at the construction stage
    # (default); "release" = ES from the stage's own self weight on its lift points and the relaxation
    # at the release time, as Eriksson does (.ebf imports)
    handling_losses: str = "construction"


@dataclass
class DeflectionMultipliers:
    # PCI Design Handbook long-time multipliers (topped values used when a composite topping exists)
    erection_camber: float = 1.80
    erection_sw: float = 1.85
    inplace_camber: float = 2.45
    inplace_camber_topped: float = 2.20
    inplace_sw: float = 2.70
    inplace_sw_topped: float = 2.40
    inplace_topping: float = 2.30
    inplace_dl: float = 3.00


@dataclass
class Criteria:
    phi_flexure: float = 0.90
    phi_shear: float = 0.75
    phi_compression: float = 0.65
    ecu: float = 0.003
    # stress limits (multipliers of f'c or sqrt(f'c))
    # ACI 318-14 Table 24.5.3.1 / 24.5.3.2: 0.60 f'ci and 3 sqrt(f'ci), 0.70 / 6 at the ends of simply supported members
    transfer_compression: float = 0.60
    transfer_compression_end: float = 0.70
    transfer_tension: float = 3.0
    transfer_tension_end: float = 6.0
    transfer_supports: str = "lifts"  # "lifts" (strip lift points) or "ends"
    service_comp_total: float = 0.60
    service_comp_sustained: float = 0.45
    class_u: float = 7.5
    class_t: float = 12.0
    fr: float = 7.5
    defl_total_limit: float = 240.0   # span / n
    defl_live_limit: float = 360.0
    check_shear_within_critical: bool = True   # also check sections between the support and h/2
    torsion_cover: float = 1.0                 # cover to the closed ties (torsion core)
    torsion_method: str = "ACI"                # ACI (318-14 22.7), PCI (Zia-Hsu, reduces Vc with torsion)
                                               # or Slender (PCI slender spandrel, out-of-plane web bending)
    # Eriksson's strand development in flexure: a partly developed strand is a reduced area
    # (A f_dev / fps_ref) at its strain-compatible stress; False = stress capped at f_dev (ACI 25.4.8.3)
    dev_area_model: bool = True
    # effective stress of each strand with mixed pulls (e.g. 0.11 "dummy" strands): "absolute" = its
    # jacking stress minus the loss (psi); "proportional" = Eriksson Beam: fpj_i (1 - TL / mean fpj),
    # the same total force but more of it in the high-pull strands and a higher development stress for
    # the low-pull ones (not conservative near the ends; .ebf imports); the deflections' prestress (camber)
    # takes its fraction of the mean of the strands present at x, not of the transferred mean (README 3 (c));
    # with manual losses every strand loses the percentage of its own pull and the reported loss is the
    # percentage of the count-weighted mean pull of the strands present at x (README 3 (d))
    mixed_pull_fse: str = "absolute"
    # shear where the moment is hogging (overhangs, interior supports): "conservative" = d = max(tension-
    # steel depth, 0.8h) and Mcre at the (tensile) top fibre; "eriksson" = Eriksson Beam's d = h + depth of
    # the tension steel from the compression face and bottom-fibre Mcre (not conservative; .ebf imports)
    shear_d_hogging: str = "conservative"
    # PCI (Zia-Hsu) torsion where Tu exceeds phi Tn,max (the section is too small for the torque; a warning
    # either way): "no_concrete" = Tc = Vc = 0, the ties carry Tu / phi and the stirrups Vu / phi (default,
    # conservative); "eriksson" = Eriksson Beam keeps the interaction-reduced Tc and Vc (.ebf imports)
    torsion_over_tnmax: str = "no_concrete"
    # Mcre in Vci (ACI 22.5.8.3.1) where the dead load alone cracks the bottom fibre (Mcre < 0): "aci" keeps
    # the signed Mcre = S (6 lam sqrt(f'c) + fpe - fd), so Vci falls to its minimum 1.7 lam sqrt(f'c) bw d;
    # "eriksson" = Eriksson Beam's |Mcr - Md|, Mcr the bottom-fibre cracking moment at 6 lam sqrt(f'c) of the
    # staged section (the precast alone where the non-composite dead load already cracks it) - not
    # conservative (.ebf imports)
    vci_mcre: str = "aci"
    # Vi in Vci (ACI 22.5.8.3.1) where |Mu| exceeds |Md| but |Vu| is below |Vd| (0.9D combinations): "aci"
    # takes Vi = 0, so Vci = 0.6 lam sqrt(f'c) bw d + |Vd| (at least its minimum); "eriksson" = Eriksson
    # Beam's Vi = | |Vu| - |Vd| | (the difference of the magnitudes, also where Vu and Vd have opposite signs),
    # Vci = 0.6 lam sqrt(f'c) bw d + |Vd| + Vi Mcre / (|Mu| - |Md|), the magnitude as where |Mu| < |Md| (not
    # conservative; a result message gives where it raises Vci; .ebf imports; README items 9 and 12)
    vci_vi: str = "aci"
    # live-load deflection of cracked (Class T / C) members (ACI 24.2.3.9): "pci" = PCI Design Handbook
    # bilinear, cracked fraction (Ma - Mcr) / Ml with ONE Icr (cracked transformed section at the point of
    # maximum moment) over the whole member - the default; "bilinear" = the same with Icr(x) varying along
    # the member and, on inverted tees, L beams and spandrels, the prestress's lateral bending in the bottom
    # stress of the cracked fraction (Eriksson Beam's rule, README 18; less conservative; .ebf imports);
    # "fibre" = staged
    # strain-compatibility curvatures (no concrete tension beyond fr)
    live_defl_cracked: str = "pci"
    # transfer length of the prestress in the in-place camber (the force the PCI long-time multiplier
    # scales, fpj - ES - RE): "camber" = lt from that camber stress (default); "final" = the in-place
    # stage's lt, from fse after all losses (ACI 25.4.8.1), as Eriksson Beam (.ebf imports; a shorter lt,
    # slightly more camber)
    camber_lt: str = "camber"
    # transfer length lt = fse db / 3000 (ACI 318-14 25.4.8.1) with each stage's fse at midspan, whose losses
    # depend on lt where midspan lies inside a debonded strand's doubled transfer length: "fixed_point" =
    # iterated toward lt = fse(lt) db / 3000 (4 passes from fpj db / 3000; the default); "eriksson" = Eriksson
    # Beam's two passes, the first with every strand fully effective at midspan (lt = 0), the stage analysed
    # with the second pass's lt - shorter than the fixed point, more prestress in the transfer zone (not
    # conservative; README item 34; .ebf imports). With "eriksson" a strand whose debonding differs at the two
    # ends takes its lt from the station nearest the centre of its bonded length, and the debonded strands
    # count at their peak fraction in both passes
    lt_iteration: str = "fixed_point"
    # cracked-section analysis (delta fps, crack control, Icr): "consistent" = staged (precast elastic
    # under Aps min(fse, fdc), fdc = fse + n |fc at the strand centroid under the prestress and all
    # sustained loads|, then the composite no-tension section), the more cracked of the two prestress
    # forces; "eriksson" = Eriksson Beam's own analysis (one strain profile from decompression at
    # f (fse_i + n (fcir + fcds)), a fictitious topping force, its 1 psi neutral-axis bisection;
    # README item 17; .ebf imports)
    cracked_prestress: str = "consistent"
    # cracked I at hogging points (negative total moment: overhangs, set-back bearings) in the cracked
    # live / total deflection with cracked_prestress = "eriksson" and live_defl_cracked = "bilinear":
    # "uncracked" = the uncracked transformed I there (a top cracked in a hogging zone is reported by a
    # message only); "eriksson" = Eriksson Beam: the mirror image of its cracked analysis - the precast's
    # concrete in compression below the neutral axis, no topping, every bonded strand and bar at its
    # prestrain - under the combination's total moment (its CompositeCracked; the precast-alone analysis
    # under the non-composite moment for the Dnc / topping-weight stages of a topped member, its
    # NonCompositeCracked), each stage's cracked increment at the member's fraction f_k, which the bottom
    # fibre of the sagging span sets (README item 17; .ebf imports)
    hogging_defl_icr: str = "uncracked"
    # crack-control spacing (Table 24.3.2) with bars: the 5/6 factor applies when "tension_layer" =
    # developed deformed bars (not mesh) in tension at or below the strand centroid, else 2/3; "any" =
    # any bar or mesh wire in the section, in tension or compression; its cover counts in cc (Eriksson
    # Beam; .ebf imports)
    crack_control_bars: str = "tension_layer"
    # cc in the crack-control spacing (Table 24.3.2): "tension_face" = the clear cover to the tension face of
    # the lowest bonded strand and of each bar (ACI 24.3.2); "nearest" = Eriksson Beam: the clear cover of
    # every bonded strand and bar to its nearest precast surface - a bar near a side face or a ledge strand
    # near the ledge top gives a smaller cc and a larger spacing (not conservative; .ebf imports)
    crack_control_cover: str = "tension_face"
    # a negative crack-control spacing (2.5 cc > 15 (40000/fs)): "zero" = reported as 0 (no spacing satisfies
    # the limit); "eriksson" = Eriksson Beam: the negative value as computed (.ebf imports)
    crack_spacing_negative: str = "zero"
    # reinforcement inside the flexural compression zone (above the neutral axis): "none" = each bar or
    # strand at its own strain-compatible stress (the default); "eriksson" = Eriksson Beam: the stress of
    # the concrete at its level (Popovics curve, eps0 = 0.003) is taken off its stress magnitude - the
    # displaced concrete for a compression bar, but also off the tension of a prestressed strand there,
    # which raises phiMn (not conservative; .ebf imports)
    comp_zone_steel: str = "none"
    # strand stress-strain curve in flexure: "pci" = PCI Design Handbook power formula (Eps x eps to
    # 0.0086, then 270 - 0.04/(eps - 0.007) ksi); "eriksson" = Eriksson Beam's StrandCurve_PCI: Eps x eps
    # up to 0.9 fpu, then the power branch shifted to meet it there, and no stress at a net compressive
    # strain (a low-pull strand in the compression zone carries no compression; .ebf imports)
    strand_curve: str = "pci"
    # phi where the strands are not fully developed (ACI 21.2.3) and the section is in the transition
    # zone (21.2.2): "min" = the lesser of the two; "interpolate" = Eriksson Beam: 0.65 up to the
    # development-reduced phi (lower; .ebf imports)
    phi_dev_transition: str = "min"
    # weighting of the strands' development phi (ACI 21.2.3) with the area model (dev_area_model):
    # "force" = by each strand's force; "area" = Eriksson Beam: by its developed area A f_dev/fpu (a
    # fully developed strand counts with its whole area whatever its strain-compatible stress; .ebf imports)
    phi_dev_weight: str = "force"
    # development length of straight bars (ACI 25.4.2.3): "fixed" = (cb + Ktr)/db = 2.5 for every bar and
    # psi_t = 1.3 for bars more than 12 in above the section bottom; "section" = Eriksson Beam: each bar's
    # cb (distance to the nearest precast surface) with (cb + Ktr)/db kept within 1.0 .. 2.5, and psi_t =
    # 1.3 only with more than 12 in of concrete directly below the bar (a flange bar between the stems
    # has 1.0; .ebf imports)
    bar_cover: str = "fixed"
    # development of a bar inside the flexural compression zone (above the neutral axis) in phiMn:
    # "tension" = its tension development length, as every other bar (conservative); "aci" = the
    # compression development length of ACI 318-14 25.4.9: ldc = max(0.02 fy/(lam sqrt(f'c)), 0.0003 fy) db
    # x mild_dev_multiplier, at least 8 in, hooks and heads not counted (25.4.1.2); "eriksson" = Eriksson
    # Beam: "aci", and a bar whose start is hooked counts fully developed from max(0.8 x 0.02 fy/(lam
    # sqrt(f'c)) db x mild_dev_multiplier, 8 db, 6 in) past its start (not conservative; .ebf imports; README 37)
    bar_dev_compression: str = "tension"
    # deflections from curvature: "exact" = integrated along the member; "stations" = Eriksson Beam: the
    # curvature at the analysis stations only, rotation and deflection by the trapezoidal rule between
    # consecutive stations (a kink between stations - the end of a transfer length - is cut off;
    # .ebf imports)
    deflection_integration: str = "exact"
    # loads in the live-load deflection check: "all" = every transient load of the service combination
    # (L, Lr, S, R when not sustained, W, E; conservative); "L" = the floor live load L only (ACI 318-14
    # Table 24.2.2 floors; Eriksson Beam, .ebf imports; a cracked member's L deflection then takes the
    # cracked fraction and Icr of the combination's whole transient load). The total deflection takes every
    # load either way.
    live_defl_cases: str = "all"
    # dead load in each combination's total deflection: "full" = the full sustained load in every combination
    # (ACI 318-14 24.2); "combination" = scaled by the combination's own factors (0.6D: 0.6 x the long-term
    # dead-load deflections, camber unscaled; a sustained roof load only where the combination has R; the
    # same factors on the sustained moment in Ma of the cracked live / total deflection; Eriksson Beam, .ebf
    # imports)
    total_defl_dead: str = "full"
    # where the lightweight factor lambda enters the stress limits, the cracked deflection and horizontal
    # shear: "conservative" = lambda x every tension limit (ACI 318-14 Tables 24.5.2.1 / 24.5.3.2 have none),
    # fr = 7.5 lam sqrt(f'c) in the cracked live / total deflection (ACI 24.2.3.5), lambda on the 260 psi row
    # of Table 16.4.4.2 only; "eriksson" = Eriksson Beam: Class U / T limits and the deflection's fr without
    # lambda (not conservative), the release and handling tension limits x the initial concrete's lambda
    # (Concrete.lambda_initial), lambda on 80 / 260 / 500 psi of Table 16.4.4.2 (README item 23; .ebf imports)
    lambda_rules: str = "conservative"
    # width a hollow-core slab's per-foot results (Solver.per_foot; reporting only, no check uses it) are
    # divided by: "slab" = the slab's width; "topping" = the composite topping's width where it is wider than
    # the slab, as Eriksson Beam (README item 25; .ebf imports)
    per_foot_width: str = "slab"
    # stirrup zones in Vs (ACI 22.5.10.5): "spacing" = a zone gives Av/s from one spacing before its first
    # stirrup to one spacing past its last, a symmetric zone and its mirror counted once where they overlap;
    # "eriksson" = Eriksson Beam: each zone (a symmetric zone's mirror as a zone of its own) reaches 12 in past
    # both ends of its length (to the middle of a narrower gap to the next zone) and adds its Av/s wherever it
    # reaches - overlapping zones, and a zone and its own mirror, are summed (not conservative; .ebf imports)
    stirrup_credit: str = "spacing"
    # Class U / T / C (ACI 24.5.2.1): "bottom" = from the tension in the precompressed tension zone (the
    # bottom); "any" = Eriksson Beam: from the largest tension in any fibre of the precast - also the top over
    # an overhang's bearing or under the prestress alone - or at the top of a composite topping, whichever is the
    # larger fraction of its own concrete's limit (conservative; .ebf imports; README 28, 33)
    service_class_fibre: str = "bottom"
    # slender spandrels (torsion_method "Slender"): "none" = the transition-region design wherever the end
    # regions end (an end region reaches h from the inner edge of a bearing pad and over the whole overhang
    # beyond it); "eriksson" = Eriksson Beam's regions: the distance from each pad as |x/L - xb/L| L - Lb/2
    # (bearing location xb from the left end; its float form decides points exactly h or 3h away), so an
    # overhang more than h past its pad's outer edge is out of the end region, and the flexure region, 3h or
    # more from both pads, with no torsion reinforcement designed there (At/s = Al = 0; not conservative;
    # .ebf imports; README item 10)
    slender_flexure_region: str = "none"
    # draped strands' slope in Vp (ACI 22.5.8.3.2) at a station on a drape point: "right" = the segment just
    # right of the station (a station within 1e-6 in of a drape point is taken on it: the flat segment at the
    # first drape point, the rising one at the second); "fraction" = Eriksson Beam: the segment whose ends as
    # fractions of the length hold the station's fraction, x_i/L <= x/L < x_i+1/L compared exactly, so float
    # noise of one ulp decides (a station a hair left of the first drape point gets the sloped segment's Vp,
    # one left of the second none; README item 35; .ebf imports)
    drape_slope_tie: str = "right"
    # Vp in Vcw (ACI 22.5.8.3.2), the net vertical component of the draped strands' prestress at the station:
    # "oppose" = counted only where it opposes the shear Vu (else 0); "magnitude" = Eriksson Beam's |net Vp| at
    # every station, whichever way it acts on the shear (between an off-centre drape point and the point of
    # zero shear, or where strands slope opposite ways; not conservative; README item 36; .ebf imports)
    vp_sign: str = "oppose"
    # whether a debonded strand exactly at its debond point is in the section: "distance" = from its debond
    # point on, measured in inches (x >= ds, L - x >= de); "fraction" = Eriksson Beam: the test on x/L in
    # floating point (x/L >= ds/L, x/L <= 1 - de/L), which can leave the strand out at an end debond point
    # (.ebf imports; README item 17)
    debond_point_test: str = "distance"
    # Vs of the stirrups provided in phi Vn: "cap" = at most 8 sqrt(f'c) bw d (the ACI 22.5.1.2 section limit
    # folded into the capacity; conservative); "eriksson" = Eriksson Beam: Av fy d / s with no cap (the
    # section limit is only checked on Vs required; not conservative; .ebf imports; README item 38)
    vs_cap: str = "cap"
    # yield strengths in shear and torsion design - fyt of the stirrups / closed ties / horizontal-shear ties
    # (DoubleTee.mild) and fy of the torsion longitudinal steel Al (DoubleTee.rebar_steel): "aci" = each at most
    # 60000 psi (ACI 318-14 Table 20.2.2.4(a), shear and torsion; conservative for welded deformed wire stirrups,
    # allowed 80000 psi in shear); "eriksson" = Eriksson Beam: the grades as entered, e.g. 75 ksi (not
    # conservative above 60 ksi; .ebf imports; README item 43)
    shear_fy_limit: str = "aci"
    torsion_xxy: Optional[float] = None       # user-defined sum(x^2 y), in^4 (None: from the section)
    # calculated sum(x^2 y) of a ledger beam with unequal ledges (the larger of the two rectangle partitions
    # is taken either way, README item 32): "max" = the bottom-flange partition has every rectangle - the
    # flange up to the thinner ledge's top, the stem above it and the rest of the taller ledge; "eriksson" =
    # Eriksson Beam leaves the rest of the taller ledge out (a smaller sum, conservative; .ebf imports)
    torsion_xxy_split: str = "max"
    # calculated sum(x^2 y) of an .ebf inverted tee / L beam whose stem stands out beyond its flange (README item
    # 31): None = the member's own outline (a stem standing out is the member's edge, no ledge on that side);
    # ((left protrusion, thickness), (right protrusion, thickness)) = Eriksson Beam's ledges on the file's flange,
    # signed - negative on the side where the stem stands out: that side adds protrusion^2 x thickness to the
    # stem partition and its thickness bounds the bottom-flange partition, which spans the flange only (a larger
    # stem partition: not conservative; set by .ebf imports only)
    torsion_xxy_ledges: Optional[tuple] = None
    # a strand whose centre lies in the composite topping (above the precast): "none" = an input error (a
    # pretensioned strand is cast in the precast); "inplace" = Eriksson Beam: the strand acts in the in-place
    # stage only - its force and the losses of every strand there, the composite section, flexure, the cracked
    # analysis - and not at release, stripping, transportation, erection or construction, whose transfer
    # length is nevertheless the one iterated with every strand (README 24; not physical, .ebf imports)
    topping_strands: str = "none"
    torsion_support_location: float = 12.0    # slender spandrel: bottom tieback height above the bottom, in
    torsion_support_spacing: float = 72.0      # slender spandrel: bottom to top tieback, in
    strand_dev_multiplier: float = 1.0   # on the ACI 25.4.8.1 development length ld of strands (strand_dev_scope)
    debond_dev_multiplier: float = 2.0   # on lt and ld from a debonded end (ACI 25.4.8.1(b))
    # flexural development (ACI 25.4.8.3) of a strand debonded at one end only: "strand" = lt and ld x
    # debond_dev_multiplier (ACI 25.4.8.1(b)) from whichever of its bond points is nearer, its bonded member end
    # too (conservative; the default); "end" = Eriksson Beam: multiplied only from an end where the strand is
    # debonded - from its bonded member end it develops as a fully bonded strand - and its stress is the lesser
    # of the two ends' ramps (more steel developed near the bonded end: not conservative; README item 41; .ebf
    # imports). A strand debonded at both ends, by any lengths, is the same either way
    debond_dev_ends: str = "strand"
    # what strand_dev_multiplier scales: "ld" = the development length only (the default); "lt_ld" = Eriksson
    # Beam: the transfer length too, wherever a strand is bonded from a member end - the transfer of its prestress
    # (force, stresses, shear) and the start of its development ramp (a debonded end: lt and ld x
    # debond_dev_multiplier alone, not compounded; README item 41; .ebf imports). Same when the multiplier is 1
    strand_dev_scope: str = "ld"
    mild_dev_multiplier: float = 1.0     # on the ACI 25.4.2.3 development length of bars
    # horizontal shear at the topping interface (ACI 16.4 / PCI Design Handbook 5.3.5)
    hs_demand: str = "total"         # total: Vu of all loads; composite: Vu of the loads on the composite section
    hs_method: str = "ACI"           # ACI: vuh = Vu/(bv d); PCI: Fh = min(0.85 f'c A_topping, Aps fps) over lvh
    hs_mue: bool = False             # roughened: shear friction with mu_e = 1000 lam bv d mu / Vuh <= 2.9
    hs_fc: str = "precast"           # f'c for the interface limits: precast | weakest (precast, topping)
    service_combos: List[LoadCombination] = field(default_factory=list)
    strength_combos: List[LoadCombination] = field(default_factory=list)
    losses: LossOptions = field(default_factory=LossOptions)
    deflection: DeflectionMultipliers = field(default_factory=DeflectionMultipliers)


@dataclass
class DoubleTee:
    name: str
    length: float                      # overall member length, in
    shape: DoubleTeeShape
    concrete: Concrete
    strands: List[Strand]
    strand_steel: StrandSteel = field(default_factory=StrandSteel)
    mild: MildSteel = field(default_factory=MildSteel)        # transverse steel (stirrups, torsion ties)
    bars: List[MildBar] = field(default_factory=list)          # longitudinal rebar and mesh wires
    rebar_steel: MildSteel = field(default_factory=MildSteel)
    mesh_steel: MildSteel = field(default_factory=MildSteel)
    topping: Topping = field(default_factory=Topping)
    bearing_start: float = 0.0         # support location from member start, in
    bearing_end: float = 0.0           # from member end, in
    bearing_length: float = 6.0        # pad length of the start bearing (the bearing location is its centre)
    # pad length of the end bearing when it differs from the start's (None: bearing_length); each end's own pad
    # sets that end's face of support: the h/2 shear critical section and the slender spandrel end region
    # (README item 10)
    bearing_length_end: Optional[float] = None
    line_loads: List[LineLoad] = field(default_factory=list)
    point_loads: List[PointLoad] = field(default_factory=list)
    point_moments: List[PointMoment] = field(default_factory=list)
    pattern_live: bool = False         # also load the span and each overhang with live load alone
    self_weight_multiplier: float = 1.0
    stripping: HandlingStage = field(default_factory=lambda: HandlingStage(True, 24.0, 24.0, 1.4))
    transportation: HandlingStage = field(default_factory=lambda: HandlingStage(False, 24.0, 24.0, 1.5))
    erection: HandlingStage = field(default_factory=lambda: HandlingStage(False, 24.0, 24.0, 1.2))
    criteria: Criteria = field(default_factory=Criteria)
    stirrup_av_per_in: float = 0.0     # provided Av/s (in^2/in) over the whole member, 0 = none
    stirrup_zones: List[StirrupZone] = field(default_factory=list)  # provided stirrups by zone (added to the above)
    roof_as_live: bool = True          # False: case R is a sustained (dead-like) superimposed load
    unsymmetric_bending: bool = False  # laterally unrestrained unsymmetric section (e.g. stadium riser)
    warnings: List[str] = field(default_factory=list)  # input notes collected by validate() / importers
    source: str = "json"               # "ebf" for Eriksson files (some input checks become warnings)
    # options of the design checks in dt_solver.checks (dapped ends, ledges, bearings, ...), by check name
    extras: dict = field(default_factory=dict)
    # user analysis points (Eriksson Settings.AnalysisPoints): distances from the left end of the member,
    # in; added to the analysis stations of every stage, their rows flagged row["user_point"] = True
    extra_points_in: List[float] = field(default_factory=list)
    extra_point_labels: List[str] = field(default_factory=list)   # optional label per point

    @property
    def span(self):
        return self.length - self.bearing_start - self.bearing_end

    @property
    def bearing_length_at_end(self):
        """Pad length of the bearing at the member end (the start's unless bearing_length_end is given)."""
        return self.bearing_length if self.bearing_length_end is None else self.bearing_length_end

    @property
    def aps(self):
        return sum(s.area for s in self.strands)


PrecastMember = DoubleTee  # the model is not limited to double tees: `shape` can be any shapes.* section


DEFAULT_SERVICE = [  # ASCE 7-16 2.4.1 (Lr, S and R as alternatives)
    LoadCombination("1.0D", {"D": 1.0}),
    LoadCombination("1.0D + 1.0L", {"D": 1.0, "L": 1.0}),
    LoadCombination("1.0D + 1.0Lr", {"D": 1.0, "Lr": 1.0}),
    LoadCombination("1.0D + 1.0S", {"D": 1.0, "S": 1.0}),
    LoadCombination("1.0D + 1.0R", {"D": 1.0, "R": 1.0}),
    LoadCombination("1.0D + 0.75L + 0.75Lr", {"D": 1.0, "L": 0.75, "Lr": 0.75}),
    LoadCombination("1.0D + 0.75L + 0.75S", {"D": 1.0, "L": 0.75, "S": 0.75}),
    LoadCombination("1.0D + 0.75L + 0.75R", {"D": 1.0, "L": 0.75, "R": 0.75}),
]
DEFAULT_STRENGTH = [  # ASCE 7-16 2.3.1 (gravity combinations)
    LoadCombination("1.4D", {"D": 1.4}),
    LoadCombination("1.2D + 1.6L + 0.5Lr", {"D": 1.2, "L": 1.6, "Lr": 0.5}),
    LoadCombination("1.2D + 1.6L + 0.5S", {"D": 1.2, "L": 1.6, "S": 0.5}),
    LoadCombination("1.2D + 1.6L + 0.5R", {"D": 1.2, "L": 1.6, "R": 0.5}),
    LoadCombination("1.2D + 1.6Lr + 1.0L", {"D": 1.2, "Lr": 1.6, "L": 1.0}),
    LoadCombination("1.2D + 1.6S + 1.0L", {"D": 1.2, "S": 1.6, "L": 1.0}),
    LoadCombination("1.2D + 1.6R + 1.0L", {"D": 1.2, "R": 1.6, "L": 1.0}),
]
