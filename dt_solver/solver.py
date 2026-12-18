"""Analysis and code checks for a pretensioned double tee (ACI 318-14 / PCI Design Handbook 7th ed.).

Stages, as in Eriksson Beam:
  Transfer      prestress after ES + initial relaxation, self weight, supported at the strip lift points
  Stripping     same prestress, self weight x stripping multiplier, on the lift points
  Transportation / Erection   optional handling stages
  Construction  ES + relaxation to erection, self weight + topping on the bearings (non-composite)
  In-place      final losses, all load cases and combinations, composite topping

All internal units lb, in, psi.
"""
import math
from dataclasses import dataclass, field

from . import section as sec
from . import shapes as shp
from .statics import Loading, SimpleBeam

DEAD_CASES = ("SW", "Dt", "Dnc", "Dc")
LIVE_CASES = ("L", "Lr", "S", "R", "W", "Ws", "E")
L_CASES = ("L", "Lspan", "Lovh", "Lneg", "Lpos")   # the floor live load L and its patterns
# Eriksson Beam's least cracked I (CompositeCracked / NonCompositeCracked Izz): this share of the uncracked
# transformed I (criteria.cracked_prestress = "eriksson"; README item 17)
ERIKSSON_ICR_FLOOR = 0.05


# ---------------------------------------------------------------- strand stress-strain (PCI)

def strand_stress(eps, fpu, Eps, curve="pci"):
    """Strand stress (psi) at strain eps.
    "pci": PCI Design Handbook power formula for 250/270 ksi strand: Eps x eps up to 0.0086 (0.0076),
    then 270 - 0.04/(eps - 0.007) (250 - 0.04/(eps - 0.0064)) ksi (with the Handbook's Eps = 28,500 ksi
    exactly its curve).
    "eriksson": Eriksson Beam's StrandCurve_PCI (README 19): Eps x eps up to fpy = 0.9 fpu, then
    fpu - 0.04/(eps - eps0) ksi with eps0 = fpy/Eps - 0.04/(fpu - fpy), i.e. the power branch shifted to
    meet the straight line at fpy (probed with Eps 25,000 - 30,000 ksi and fse 145 - 182 ksi: exact).
    It gives no stress at a net compressive strain: a strand whose prestrain the flexural compression
    zone overcomes (a low-pull strand near the compression face) carries no compression, where the
    "pci" curve gives it Eps x eps (README 19)."""
    if curve == "eriksson":
        if eps <= 0.0:
            return 0.0
        fpy = 0.9 * fpu
        if Eps * eps <= fpy:
            return Eps * eps
        return fpu - 40.0 / (eps - (fpy / Eps - 40.0 / (fpu - fpy)))
    if fpu >= 260000:
        return Eps * eps if eps <= 0.0086 else (270.0 - 0.04 / (eps - 0.007)) * 1000.0
    return Eps * eps if eps <= 0.0076 else (250.0 - 0.04 / (eps - 0.0064)) * 1000.0


def concrete_stress(eps, fc, Ec, eps0=0.003):
    """Concrete compressive stress (psi, > 0) at compressive strain eps > 0 on the Popovics curve
    f = f'c n r / (n - 1 + r^n), r = eps / eps0, n = Ec / (Ec - f'c / eps0) -- Eriksson Beam's stress of
    the concrete displaced by reinforcement inside the compression zone (README 19)."""
    if eps <= 0.0:
        return 0.0
    esec = fc / eps0
    if Ec <= esec * 1.0001:
        return min(Ec * eps, fc)
    n = Ec / (Ec - esec)
    r = eps / eps0
    return fc * n * r / (n - 1.0 + r ** n)


def near_max(items, key, tie=None, rel=1e-9):
    """max(items, key=key) that is not swayed by round-off: of the items within rel x max(|peak|, 1) of the
    peak, the first (tie=None) or the one with the largest tie(item). A plateau (a symmetric member, the
    flat stretch between harp points) then reports the same location in every implementation."""
    items = list(items)
    top = max(key(t) for t in items)
    near = [t for t in items if key(t) >= top - rel * max(abs(top), 1.0)]
    return near[0] if tie is None else max(near, key=tie)


def beta1(fc):
    return min(0.85, max(0.65, 0.85 - 0.05 * (fc - 4000.0) / 1000.0))


# ---------------------------------------------------------------- results containers

@dataclass
class Point:
    x: float                 # from member start, in
    xr: float                # x / length
    values: dict = field(default_factory=dict)


@dataclass
class StageResult:
    name: str
    points: list
    combos: dict = field(default_factory=dict)   # label -> list[dict] per point
    messages: list = field(default_factory=list)
    summary: dict = field(default_factory=dict)


class DoubleTeeSolver:
    def __init__(self, dt, locations=None, inplace_locations=None):
        from .validate import validate
        validate(dt)
        if dt.extras:   # check modules that adjust the member first (must be idempotent)
            from . import checks as extra_checks
            extra_checks.prepare(dt)
        self.dt = dt
        self.c = dt.criteria
        self._curve = getattr(self.c, "strand_curve", "pci")   # strand stress-strain law (strand_stress)
        self.L = dt.length
        n = 100
        base = [i / n for i in range(n + 1)]
        # user analysis points (dt.extra_points_in, in from the left end) join every stage's stations
        # (stations are kept exactly as given: a point on a load discontinuity must stay on it)
        xr = sorted(set(locations if locations is not None else base))
        user = []
        for x in (getattr(dt, "extra_points_in", None) or []):
            r = min(max(float(x) / self.L, 0.0), 1.0)
            hit = min(xr, key=lambda q: abs(q - r))
            if abs(hit - r) <= 1e-9:
                user.append(hit)
            else:
                xr.append(r)
                user.append(r)
        self.xr = sorted(set(xr))
        self.user_xr = set(user)
        # the in-place stage's own stations when they are a subset of the stations (verify_all passes the union of
        # Eriksson's transfer and in-place analysis points and its in-place points here): the in-place cracked
        # fractions take their max over the member at these alone (README 17); None: every station
        self.inplace_xr = (None if inplace_locations is None
                           else {round(q, 9) for q in inplace_locations} | {round(q, 9) for q in user})
        # superimposed loads treated as permanent (losses, sustained stress, long-term deflection)
        self.sustained = ("Dc",) + (() if dt.roof_as_live else ("R",))
        self.dead_cases = DEAD_CASES + (() if dt.roof_as_live else ("R",))
        # pattern live load (overhangs): live load also on the span alone and on the overhangs alone
        self.pattern = dt.pattern_live and (dt.bearing_start > 1e-6 or dt.bearing_end > 1e-6)
        self.live_cases = LIVE_CASES + (("Lspan", "Lovh") if self.pattern else ())
        # pattern live load on ledges (Eriksson PatternLiveLoads "torsion" patterns): each live combination
        # is repeated with the eccentric live load on one side removed (live on the -e side only, and on
        # the +e side only); centric live load stays in both. As Eriksson, a variant only when the side it
        # removes carries eccentric live load and some live load is left (on the other side or centric): with
        # eccentric live load on one side only there is one variant (the centric live load alone), or none
        # without centric live load (README item 29)
        sides = set()
        if dt.pattern_live:
            for ll in dt.line_loads:
                if ll.w_start.get("L", 0.0) or (ll.w_end or {}).get("L", 0.0):
                    sides |= {self._ecc_sign(p[4], p[5]) for p in self._line_parts(ll, "L", 0)
                              if p[2] or p[3]}
            sides |= {self._ecc_sign(pl.ecc) for pl in dt.point_loads if pl.P.get("L", 0.0)}
        # torsion pattern cases: Lpos removes the -e side's live load, Lneg the +e side's
        self.torsion_cases = tuple(case for case, removed in (("Lpos", -1), ("Lneg", 1))
                                   if removed in sides and sides - {removed})
        self.torsion_pattern = bool(self.torsion_cases)
        if self.torsion_pattern:
            self.live_cases += ("Lneg", "Lpos")
        self._build_sections()
        # (x0, x1) ranges where design-check modules take the member's shear capacity away (dapped ends)
        self.no_shear_zones = []
        if dt.extras:
            from . import checks as extra_checks
            self.no_shear_zones = extra_checks.no_shear_zones(self)

    def combos(self, kind):
        """Included combinations; with pattern live load each live combination is repeated with the
        live load on the span only and on the overhangs only (as Eriksson)."""
        from .model import LoadCombination
        out = []
        for cb in (self.c.service_combos if kind == "service" else self.c.strength_combos):
            if not cb.include:
                continue
            out.append(cb)
            if self.pattern and cb.factors.get("L") and self._span_pattern_differs():
                for case, tag in (("Lspan", "live on span"), ("Lovh", "live on overhangs")):
                    f = dict(cb.factors)
                    f[case] = f.pop("L")
                    out.append(LoadCombination(f"{cb.label} ({tag})", f))
            if self.torsion_pattern and cb.factors.get("L"):
                for case, tag in (("Lpos", "eccentric live on +e side only"), ("Lneg", "eccentric live on -e side only")):
                    if case not in self.torsion_cases:
                        continue
                    f = dict(cb.factors)
                    f[case] = f.pop("L")
                    out.append(LoadCombination(f"{cb.label} ({tag})", f))
        return out

    def _span_pattern_differs(self):
        """The span / overhang live-load patterns are run only where both keep some live load: live load L
        on the span and on an overhang. Otherwise one of them is the full live load and the other none, and
        Eriksson does not repeat the combination (as the torsion patterns, README item 29): "T-Spandrel R4-06"
        (bearings 18 / 6 in, every live point load on the span) has 3 strength combinations and 3 bearing
        results, not 7."""
        if getattr(self, "_span_pattern", None) is None:
            def loaded(case):
                ld = self.case_loading(case)
                return bool(ld.segments or ld.points or ld.moments)
            self._span_pattern = loaded("Lspan") and loaded("Lovh")
        return self._span_pattern

    @staticmethod
    def _ecc_sign(e0, e1=None):
        """Side of an eccentric load (+1 / -1, 0 = centric), from its mean eccentricity."""
        e = (e0 + (e0 if e1 is None else e1)) / 2
        return (e > 1e-9) - (e < -1e-9)

    @staticmethod
    def _line_parts(ll, key, drop):
        """Pieces (x0, x1, w0, w1, e0, e1) of a line load for load case `key`; with a torsion pattern
        (drop = side removed) a load whose eccentricity changes sign is split at e = 0 and the part on
        the dropped side left out."""
        w0 = ll.w_start.get(key, 0.0)
        w1 = (ll.w_end or ll.w_start).get(key, 0.0)
        e0 = ll.ecc_start
        e1 = ll.ecc_start if ll.ecc_end is None else ll.ecc_end
        parts = [(ll.start, ll.end, w0, w1, e0, e1)]
        if e0 * e1 < 0 and ll.end > ll.start:
            t = e0 / (e0 - e1)
            xm, wm = ll.start + t * (ll.end - ll.start), w0 + t * (w1 - w0)
            parts = [(ll.start, xm, w0, wm, e0, 0.0), (xm, ll.end, wm, w1, 0.0, e1)]
        if drop:
            parts = [p for p in parts if DoubleTeeSolver._ecc_sign(p[4], p[5]) != drop]
        return parts

    # ------------------------------------------------------------ sections

    def _build_sections(self):
        dt = self.dt
        self.Ec = dt.concrete.ec()
        self.Eci = dt.concrete.eci()
        self.Eps = dt.strand_steel.Eps
        self.has_topping = dt.topping.present and dt.topping.composite
        self.Ect = dt.topping.concrete.ec() if self.has_topping else self.Ec
        self.n_top = self.Ect / self.Ec if self.has_topping else 1.0
        self.geom = dt.shape.geometry()
        self.top_polys = self.geom.topping_polys(dt.topping) if dt.topping.present else []
        self.nc_gross = self.geom.section().props()
        self._sec_cache = {}
        self.draped = any(s.profile for s in dt.strands)
        self.H = self.geom.ymax  # top of the precast (y = 0 at its bottom)
        self.Hc = max([self.H] + [q[1] for p in self.top_polys for q in p])
        # strands in the composite topping (criteria.topping_strands = "inplace", .ebf imports; README 24): in
        # the composite section and the in-place stage only, not in the precast's
        self.top_strand = [self.in_topping(max([s.y] + [q[1] for q in (s.profile or [])])) for s in dt.strands]
        self.nc, self.comp = self._transformed(tuple(range(len(dt.strands))), dt.length / 2)
        if self.has_topping:
            ct = self.geom.section()
            for p in self.top_polys:
                ct.add_polygon(p, self.n_top)
            self.comp_gross = ct.props()
        else:
            self.comp_gross = self.nc_gross
        # V/S for shrinkage: solid outline (voids ignored, as Eriksson) over the outer perimeter
        solid_area = sum(sec.polygon_terms(p)[0] for p in self.geom.solids)
        self.vs_ratio = solid_area / self.geom.perimeter()
        # Eriksson reports hollow-core forces and capacities per foot of slab width - of the composite topping's
        # width where that is wider (criteria.per_foot_width = "topping", .ebf imports; README item 25)
        w_pf = self.geom.xmax - self.geom.xmin
        if getattr(self.c, "per_foot_width", "slab") == "topping" and self.has_topping and self.top_polys:
            w_pf = max(w_pf, max(q[0] for p in self.top_polys for q in p) - min(q[0] for p in self.top_polys for q in p))
        self.per_foot = 12.0 / w_pf if dt.shape.kind == "hollow core" else 1.0
        self.w_sw = self.nc_gross.A * dt.concrete.unit_weight / 1728.0 * dt.self_weight_multiplier
        top_area = sum(sec.polygon_terms(p)[0] for p in self.top_polys)
        self.w_top = (top_area * dt.topping.concrete.unit_weight / 1728.0
                      if dt.topping.present and dt.topping.add_weight else 0.0)
        # per-strand jacking stress
        sp = dt.strand_steel
        self.pulls = [s.pull if s.pull is not None else sp.pull for s in dt.strands]
        self.fpj_i = [r * sp.fpu for r in self.pulls]

    def _transformed(self, key, x):
        """(non-composite, composite) transformed properties at x with the strands in `key` transformed
        at (n - 1) Aps, n = Eps / Ec -- Eriksson transforms only the strands bonded at a section."""
        dt = self.dt
        bars = self.bars_at(x)
        ckey = (key, bars, tuple(round(dt.strands[i].y_at(x), 6) for i in key) if self.draped else ())
        if ckey in self._sec_cache:
            return self._sec_cache[ckey]
        nct = self._nc_section(key, x)
        props = (lambda sec_: sec_.props_unsymmetric()) if dt.unsymmetric_bending else (lambda sec_: sec_.props())
        nc = props(nct)
        if self.has_topping:
            for p in self.top_polys:
                nct.add_polygon(p, self.n_top)
            # steel in the topping (above the precast): in the composite section only, displacing topping
            # concrete, (E / Ec - n_top) A (Eriksson's CompositeTransformed; README 24, 30)
            for y, a, E, xs in self._topping_steel(key, x):
                nct.add_point(y, a, E / self.Ec - self.n_top, xs)
            cp = props(nct)
        else:
            cp = nc
        self._sec_cache[ckey] = (nc, cp)
        return nc, cp

    def in_topping(self, y):
        """Height y lies above the precast, in a composite topping (or its haunch)."""
        return self.has_topping and y > self.H + 1e-9

    def _topping_steel(self, key, x):
        """(y, area, E, x) of the strands in `key` and the bonded bars at x that lie in the topping."""
        dt = self.dt
        out = [(dt.strands[i].y_at(x), dt.strands[i].area, self.Eps, dt.strands[i].x) for i in key
               if self.top_strand[i]]
        out += [(dt.bars[i].y, dt.bars[i].area, self.bar_steel(dt.bars[i]).Es, dt.bars[i].x) for i in self.bars_at(x)
                if self.in_topping(dt.bars[i].y)]
        return out

    def _nc_section(self, key, x):
        """Transformed precast section at x: the strands in `key` and the bonded bars at (n - 1) A (steel in the
        topping is not part of the precast: _transformed adds it to the composite section)."""
        dt = self.dt
        nct = self.geom.section()
        for i in key:
            s = dt.strands[i]
            if not self.top_strand[i]:
                nct.add_point(s.y_at(x), s.area, self.Eps / self.Ec - 1.0, s.x)
        for i in self.bars_at(x):   # bonded mild steel is transformed too (Eriksson's reinforcement transformation)
            b = dt.bars[i]
            if not self.in_topping(b.y):
                nct.add_point(b.y, b.area, self.bar_steel(b).Es / self.Ec - 1.0, b.x)
        return nct

    def past_debond(self, s, x):
        """The strand is in the section at x: at or past its debond point at both ends (a strand exactly at
        its debond point counts, README item 17). criteria.debond_point_test = "fraction" (Eriksson Beam,
        .ebf imports): the test on x/L in floating point, x/L >= ds/L and x/L <= 1 - de/L - at an end debond
        point whose fraction (L - de)/L rounds above 1 - de/L the strand is out of the section ("T-L Beam
        R4-03": 60 in debonding of a 58 ft member, x/L = 636/696)."""
        if getattr(self.c, "debond_point_test", "distance") == "fraction":
            xf = x / self.L
            return xf >= s.debond_start / self.L and xf <= 1.0 - s.debond_end / self.L
        return min(x - s.debond_start, self.L - x - s.debond_end) > -1e-9

    def _bonded_key(self, x):
        key = tuple(i for i, s in enumerate(self.dt.strands) if self.past_debond(s, x))
        return key or tuple(range(len(self.dt.strands)))

    def strand_force_xcg(self, x, fs, lt):
        """Lateral position of the prestress force at x: the strands' x weighted by their force (area x
        effective stress x transferred fraction), as strand_force weights their heights. Differs from the
        area-weighted strand_xcg only with mixed pulls (the spandrels' 0.11 dummy strands)."""
        P = Px = 0.0
        for s, f_s, l_s in zip(self.dt.strands, self._each(fs), self._each(lt)):
            f = self.bond_fraction(s, x, l_s)
            if f > 0:
                P += s.area * f_s * f
                Px += s.area * f_s * f * s.x
        return Px / P if P else 0.0

    def lateral_ps_tension(self, x, st):
        """Bottom-fibre tension (psi) from the lateral eccentricity of the prestress on a section bent
        about its horizontal axis (strands off the vertical centroidal axis of the transformed precast
        section): P (xc - xp)(xv - xc) / Iyy at the worst bottom vertex xv (lateral bending about the
        vertical axis alone, Izy not coupled), xp the lateral position of the prestress force
        (strand_force_xcg: force-weighted, as the force's height ycg). Eriksson Beam adds it to the
        bottom-fibre stress of its cracked fraction (percentCracked, README item 18) at points the
        service stress alone already cracks (fb > fr), but not to its service stresses or cracking
        moment - on inverted tees, L beams and spandrels only, where it is matched (README 18): a hollow
        core slab with its strands off centre has none in Eriksson (holdout "HO5 HC asym"), and the term
        is 0 here for every other section type, for strand patterns centred on the section and for
        unsymmetric-bending sections (stadium riser)."""
        lat = self._lateral_ps_term(x, st)
        if lat is None:
            return 0.0
        ymin = self.geom.ymin
        return max(lat(vx) for poly in self.geom.solids for vx, vy in poly if vy <= ymin + 1e-9)

    def _lateral_ps_term(self, x, st):
        """lateral_ps_tension's stress as a function of the fibre's horizontal position, P (xc - xp)
        (xv - xc) / Iyy; None where there is none (see lateral_ps_tension)."""
        P = st["P"]
        if P <= 0 or not isinstance(self.dt.shape, (shp.LedgerShape, shp.SpandrelShape)):
            return None
        nc = self.section_at(x)[0]
        if getattr(nc, "u", None) is not None:
            return None
        key = self._bonded_key(x)
        cache = self.__dict__.setdefault("_lat_cache", {})
        ck = (key, round(x, 9))
        if ck not in cache:
            cache[ck] = self._nc_section(key, x).props_unsymmetric().u
        u = cache[ck]
        dx = self.strand_force_xcg(x, st["fse_i"], st["lt"]) - u.xc
        if abs(dx) < 1e-9 or u.Iyy <= 0:
            return None
        return lambda xv: -P * dx * (xv - u.xc) / u.Iyy

    def _biaxial_mcr(self, x, st, fr):
        """Total moment at which the first vertex of an unsymmetric (laterally unrestrained, untopped)
        section reaches fr under biaxial bending with the prestress (its service stresses' rule); +inf
        if no vertex gains tension with the moment."""
        u = self.section_at(x)[0].u
        P = st["P"]
        xcg = self.strand_xcg(x, st["lt"]) if P else u.xc
        ycg = st["ycg"] if P else u.yc
        s0 = u.sigma(P, xcg, ycg, 0.0)
        s1 = u.sigma(P, xcg, ycg, 1.0)
        return min(((fr - a) / (b - a) for a, b in zip(s0, s1) if b - a > 1e-15), default=float("inf"))

    def interface_width(self):
        """Contact width between the precast and the topping (bv for horizontal shear)."""
        if not self.has_topping:
            return 0.0
        dy = 1e-3
        w_pre = self.geom.band(self.H - dy, self.H)[0] / dy
        w_top = sum(shp.band(p, self.H, self.H + dy)[0] for p in self.top_polys) / dy
        return min(w_pre, w_top) if w_top > 0 else w_pre

    def section_at(self, x):
        return self._transformed(self._bonded_key(x), x)

    # ------------------------------------------------------------ loads

    def case_loading(self, case):
        dt = self.dt
        ld = Loading()
        if case == "SW":
            ld.add_uniform(0.0, self.L, self.w_sw)
            return ld
        if case == "Dt":
            ld.add_uniform(0.0, self.L, self.w_top)
            return ld
        if case in ("Lspan", "Lovh"):
            xa, xb = dt.bearing_start, self.L - dt.bearing_end
            return self.case_loading("L").clip(xa, xb, inside=case == "Lspan")
        drop = {"Lneg": 1, "Lpos": -1}.get(case, 0)   # torsion patterns: side whose live load is removed
        key = {"Dnc": "Dnc", "Dc": "D", "Lneg": "L", "Lpos": "L"}.get(case, case)
        for ll in dt.line_loads:
            if not drop:
                ld.add_uniform(ll.start, ll.end, ll.w_start.get(key, 0.0), (ll.w_end or ll.w_start).get(key, 0.0))
                continue
            for a, b, w0, w1, _, _ in self._line_parts(ll, key, drop):
                ld.add_uniform(a, b, w0, w1)
        for pl in dt.point_loads:
            if drop and self._ecc_sign(pl.ecc) == drop:
                continue
            ld.add_point(pl.x, pl.P.get(key, 0.0))
        for pm in dt.point_moments:
            ld.add_moment(pm.x, pm.M.get(key, 0.0))
        return ld

    def case_torque(self, case):
        """Distributed / concentrated torques (lb-in/in, lb-in) from eccentric loads of a case."""
        dt = self.dt
        ld = Loading()
        if case in ("SW", "Dt"):
            return ld
        if case in ("Lspan", "Lovh"):
            xa, xb = dt.bearing_start, self.L - dt.bearing_end
            return self.case_torque("L").clip(xa, xb, inside=case == "Lspan")
        drop = {"Lneg": 1, "Lpos": -1}.get(case, 0)
        key = {"Dnc": "Dnc", "Dc": "D", "Lneg": "L", "Lpos": "L"}.get(case, case)
        for ll in dt.line_loads:
            e0 = ll.ecc_start
            e1 = ll.ecc_start if ll.ecc_end is None else ll.ecc_end
            parts = (self._line_parts(ll, key, drop) if drop else
                     [(ll.start, ll.end, ll.w_start.get(key, 0.0), (ll.w_end or ll.w_start).get(key, 0.0), e0, e1)])
            for a, b, w0, w1, e0, e1 in parts:
                ld.add_uniform(a, b, w0 * e0, w1 * e1)
        for pl in dt.point_loads:
            if drop and self._ecc_sign(pl.ecc) == drop:
                continue
            ld.add_point(pl.x, pl.P.get(key, 0.0) * pl.ecc)
        return ld

    def shear_steel_fy(self):
        """(fyt, fyl) for shear and torsion design (README item 43): fyt of the transverse steel (stirrups,
        closed ties, horizontal-shear ties: dt.mild) and fyl of the longitudinal torsion steel (the bars' grade,
        dt.rebar_steel). With criteria.shear_fy_limit = "aci" (default) each is at most 60000 psi, ACI 318-14
        Table 20.2.2.4(a) for shear and torsion (the 80000 psi of welded deformed wire stirrups in shear is not
        taken: conservative); "eriksson" = Eriksson Beam uses the grades as entered (.ebf imports)."""
        fyt, fyl = self.dt.mild.fy, self.dt.rebar_steel.fy
        if getattr(self.c, "shear_fy_limit", "aci") != "eriksson":
            fyt, fyl = min(fyt, 60000.0), min(fyl, 60000.0)
        return fyt, fyl

    def torsion_section(self):
        """Zia-Hsu sum(x^2 y) and the tie core of the shear (web) rectangles, inside the tie cover.

        A ledger beam (inverted tee, L beam) or spandrel - a stem on a wider bottom flange - is divided into
        rectangles the two ways and the larger sum taken (PCI / Zia-Hsu: the component rectangles that
        maximise sum(x^2 y); Eriksson's "Calculated" XXY, README item 32): the full-height stem plus each
        ledge's protrusion by its thickness, or the bottom flange over the full width plus the stem above."""
        c = self.c.torsion_cover
        xxy, cores = 0.0, []

        def rect(b, h):
            return min(b, h) ** 2 * max(b, h) if b > 1e-9 and h > 1e-9 else 0.0
        for p in self.geom.shear:
            w = max(q[0] for q in p) - min(q[0] for q in p)
            h = max(q[1] for q in p) - min(q[1] for q in p)
            x, y = min(w, h) - 2 * c, max(w, h) - 2 * c
            if x > 0 and y > 0:
                cores.append((x, y))
            # sum(x^2 y) of the gross rectangles (as Eriksson's "Calculated" XXY)
            xxy += rect(w, h)
        shp = self.dt.shape
        kind = type(shp).__name__
        if kind == "LedgerShape":
            # ledges: (protrusion beyond the stem face, thickness), each side that has one
            s0, s1 = shp.stem_x()
            W, H, bw = shp.flange_width, shp.height, shp.stem_width
            sides = ((s0, shp.flange_left_thickness), (W - s1, shp.flange_right_thickness))
            own = getattr(self.c, "torsion_xxy_ledges", None)
            if own:
                # Eriksson's ledges on the file's flange (.ebf imports, README 31): signed, a stem standing out
                # beyond the flange leaves a ledge of negative width on that side, still a ledge with a thickness
                sides = tuple((float(a), float(t)) for a, t in own)
                W = bw + sum(a for a, _ in sides)
            ledges = [(a, t) for a, t in sides if abs(a) > 1e-9 and t > 1e-9]
            # a protrusion without thickness is no ledge: not in the bottom flange of split (2) either
            W -= sum(a for a, t in sides if a > 1e-9 and t <= 1e-9)
        elif kind == "SpandrelShape":
            W, H, bw = shp.stem_thickness + shp.flange_width, shp.height, shp.stem_thickness
            ledges = [(shp.flange_width, shp.flange_thickness)] if shp.flange_width > 1e-9 else []
        else:
            return xxy, cores
        if ledges:
            # (1) the full-height stem (above) and each ledge's protrusion; a negative one (torsion_xxy_ledges)
            # by Eriksson's min(a, t)^2 max(a, t) = a^2 t
            split_stem = xxy + sum(rect(a, t) if a > 0 else a * a * t for a, t in ledges)
            # (2) the bottom flange over the full width up to the (thinner) ledge's top and the stem above it;
            # with unequal ledges the rest of the taller one is a rectangle of its own - left out by Eriksson
            t0 = min(t for _, t in ledges)
            split_flange = rect(W, t0) + rect(bw, H - t0)
            if getattr(self.c, "torsion_xxy_split", "max") != "eriksson":
                split_flange += sum(rect(a, t - t0) for a, t in ledges)
            xxy = max(split_stem, split_flange)
        return xxy, cores

    def combo_factor(self, combo, case):
        f = combo.factors
        if case in DEAD_CASES:
            return f.get("D", 0.0)
        return f.get(case, 0.0)

    # ------------------------------------------------------------ strands along the member

    # set only inside prestress_state's transfer-length passes with criteria.lt_iteration = "eriksson"
    _lt_peak = False

    def _lt_bonded_multiplier(self):
        """Multiplier on the transfer length from a member end where the strand is bonded: the strand
        development multiplier with criteria.strand_dev_scope = "lt_ld" (Eriksson Beam, README item 41), else 1."""
        return self.c.strand_dev_multiplier if getattr(self.c, "strand_dev_scope", "ld") == "lt_ld" else 1.0

    def bond_fraction(self, s, x, lt):
        """Fraction of the strand's effective prestress at x: transfer length lt from a bonded end (x the strand
        development multiplier with strand_dev_scope = "lt_ld"), lt x debond_dev_multiplier from a debonded
        one."""
        if self._lt_peak and (s.debond_start > 0 or s.debond_end > 0):
            # Eriksson's transfer-length passes (README item 34): a debonded strand present at x counts at its
            # peak fraction, the one at the centre of its bonded length (its midspan fraction when its
            # debonding is equal at both ends)
            if not self.present(s, x):
                return 0.0
            t = lt * self.c.debond_dev_multiplier
            d = 0.5 * (self.L - s.debond_start - s.debond_end)
            return 1.0 if t <= 0 or d >= t else d / t
        out = 1.0
        bonded = self._lt_bonded_multiplier()
        for start, deb in ((x, s.debond_start), (self.L - x, s.debond_end)):
            t = lt * (self.c.debond_dev_multiplier if deb > 0 else bonded)
            d = start - deb
            if d <= 0:
                return 0.0
            out = min(out, d / t if d < t else 1.0)
        return out

    def present(self, s, x):
        return x > s.debond_start - 1e-9 and (self.L - x) > s.debond_end - 1e-9

    def _each(self, v):
        """A per-strand list from a scalar or a list."""
        return v if isinstance(v, (list, tuple)) else [v] * len(self.dt.strands)

    def strand_force(self, x, fs, lt):
        """Total prestress force and its centroid height at x; fs and lt scalar or per strand."""
        P = Py = 0.0
        for s, f_s, l_s in zip(self.dt.strands, self._each(fs), self._each(lt)):
            f = self.bond_fraction(s, x, l_s)
            if f > 0:
                P += s.area * f_s * f
                Py += s.area * f_s * f * s.y_at(x)
        return P, (Py / P if P else 0.0)

    def vertical_prestress(self, x, fs, lt, side=+1, xr=None):
        """Vertical component of the prestress of draped strands at x (lb), positive when it acts
        upward (strands rising toward the ends: it opposes the shear from gravity load). xr: the station's
        own fraction x/L, for criteria.drape_slope_tie = "fraction" (Eriksson's segment choice, README 35)."""
        Vp = 0.0
        if not self.draped:
            return 0.0
        by_fraction = xr is not None and getattr(self.c, "drape_slope_tie", "right") == "fraction"
        for s, f_s, l_s in zip(self.dt.strands, self._each(fs), self._each(lt)):
            f = self.bond_fraction(s, x, l_s)
            if f > 0 and s.profile:
                # force along the strand pulls toward both ends; the net upward push on the concrete
                # left of x is -P dy/dx
                slope = s.slope_at_fraction(xr, self.L) if by_fraction else s.slope_at(x, side)
                Vp += -s.area * f_s * f * slope
        return Vp

    def bonded_area_centroid(self, x, lt):
        A = Ay = 0.0
        for s, l_s in zip(self.dt.strands, self._each(lt)):
            f = self.bond_fraction(s, x, l_s)
            if f > 0:
                A += s.area * f
                Ay += s.area * f * s.y_at(x)
        return A, (Ay / A if A else 0.0)

    def present_centroid(self, x):
        A = Ay = 0.0
        for s in self.dt.strands:
            if self.present(s, x) and min(x - s.debond_start, self.L - x - s.debond_end) > 0:
                A += s.area
                Ay += s.area * s.y_at(x)
        return A, (Ay / A if A else 0.0)

    # ------------------------------------------------------------ mild reinforcement (rebar, mesh)

    def bar_steel(self, b):
        return self.dt.mesh_steel if b.kind == "mesh" else self.dt.rebar_steel

    def bars_at(self, x):
        return tuple(i for i, b in enumerate(self.dt.bars) if b.start - 1e-9 <= x <= b.end + 1e-9)

    def lam_limit(self, initial=False):
        """lambda on a tension stress limit: the concrete's lambda (criteria.lambda_rules "conservative");
        Eriksson ("eriksson"): none on the in-place / construction limits, the initial concrete's at release
        and handling (README item 23)."""
        con = self.dt.concrete
        if getattr(self.c, "lambda_rules", "conservative") == "eriksson":
            return con.lam_initial() if initial else 1.0
        return con.lightweight_lambda

    def dev_lambda(self, initial=False):
        """lambda in a bar's development length: 0.75 for lightweight concrete, 1.0 for normalweight
        (ACI 318-14 Tables 25.4.2.4 / 25.4.3.2; Eriksson the same: 0.75 for sand-lightweight too). At release
        (initial) the concrete at release decides (Concrete.lambda_initial)."""
        con = self.dt.concrete
        lam = con.lam_initial() if initial else con.lightweight_lambda
        return 1.0 if lam >= 1.0 - 1e-12 else 0.75

    def bar_ld(self, b, fc, anchor="straight", initial=False, at=None):
        """Development length (in): ACI 25.4.2.3 with (cb + Ktr)/db = 2.5, psi_t = 1.3 for bars with
        more than 12 in of concrete cast below them, psi_s = 0.8 for No. 6 and smaller -- as Eriksson;
        hooked (25.4.3) and headed (25.4.4) ends develop over ldh / ldt (a mechanical end needs no length:
        bar_developed). A bar in the composite topping is developed in the topping's concrete: its f'c (and
        lambda), psi_t from the topping concrete cast below it (README 30). at: the bar end (b.start or b.end,
        in) the length is measured from - with criteria.bar_cover = "section" its cb comes from the bars
        present there (_bar_cover; None: the start)."""
        top = self.in_topping(b.y)
        fc, lam = self._dev_concrete(b, fc, initial)
        fy = self.bar_steel(b).fy
        sq = min(math.sqrt(fc), 100.0)          # ACI 25.4.1.4
        db = b.diameter
        if anchor == "hook":
            return max(fy / (50.0 * lam * sq) * db, 8 * db, 6.0)
        if anchor == "headed":
            return max(0.016 * fy / sq * db, 8 * db, 6.0)
        if top:
            psi_t = 1.3 if shp.depth_below(self.top_polys, (), b.x, b.y) > 12.0 else 1.0
        else:
            psi_t = 1.3 if b.y - self.geom.ymin > 12.0 else 1.0
        psi_s = 0.8 if db <= 0.75 + 1e-6 else 1.0
        K = 2.5
        cover = self._bar_cover(b, at)
        if cover is not None:
            # criteria.bar_cover = "section" (Eriksson, README 20): this bar's own cb (distance to the nearest
            # precast surface, at most half the clear spacing to its neighbours at this bar end), psi_t = 1.3
            # only with more than 12 in of concrete directly below it, and the shorter of ACI 25.4.2.3
            # ((cb + Ktr)/db up to 2.5) and ACI Table 25.4.2.2 (K 1.5 where the clear spacing is at least 2 db
            # and the clear cover at least db, else 1.0)
            cb, below, k_table = cover
            psi_t = 1.3 if below > 12.0 else 1.0
            K = min(2.5, max(k_table, cb / db))
        ld = 0.075 * fy * psi_t * psi_s / (lam * sq * K) * db * self.c.mild_dev_multiplier
        # mesh wires with known cross-wire spacing s develop over two cross wires: ld = max(ACI, 2 s, 8 in)
        # (Eriksson, matched on stem mesh with s = 4, 5, 6, 8 in: 8, 10, 12, 16 in; ACI 25.4.6.2 minimum
        # 8 in for deformed WWR); otherwise the bar minimum of 12 in (25.4.2.1)
        if b.kind == "mesh" and getattr(b, "cross_spacing", 0.0) > 0:
            return max(ld, 2.0 * b.cross_spacing, 8.0)
        return max(ld, 12.0)

    def _bar_cover(self, b, at=None):
        """(cb, concrete height below the bar, K of ACI Table 25.4.2.2) of a bar inside the concrete for its
        development from the bar end at `at` (in; None: its start), when criteria.bar_cover = "section"; None
        otherwise (or for a bar outside the concrete). Eriksson (README item 20): cb is the distance from the
        bar centre to the nearest concrete surface or half the clear distance to the nearest other bar or mesh
        wire present at that bar end (o.start <= at <= o.end, a bar ending or starting just there included),
        whichever is less (strands do not count) - a bar's two ends can differ; the table's K-equivalent is 1.5
        where that clear spacing is at least 2 db and the clear cover at least db, else 1.0. A bar in the
        composite topping: its surface distance and the concrete below it within the topping (and haunch)
        alone - its interface with the precast is a surface (Eriksson: probes "PR DT bars topping6 y33 / y37",
        README 30). A mesh wire is developed on its cover alone (no neighbour; it still counts as a neighbour of
        the bars; README 39)."""
        if getattr(self.c, "bar_cover", "fixed") != "section":
            return None
        at = b.start if at is None else at
        cache = self.__dict__.setdefault("_bar_cover_cache", {})
        key = (b.x, b.y, b.diameter, b.kind, b.start, b.end, at)
        if key not in cache:
            g = self.geom
            if self.in_topping(b.y) and shp.in_concrete(self.top_polys, (), b.x, b.y):
                polys, voids = self.top_polys, ()
            elif shp.in_concrete(g.solids, g.voids, b.x, b.y):
                polys, voids = g.solids, g.voids
            else:
                polys = None
            if polys is not None:
                surface = shp.surface_distance(polys, voids, b.x, b.y)
                clear = math.inf
                # the neighbours: the member's bars, those in the topping too even before it is cast
                # (precast_solver's _neighbour_bars; README 20); none for a mesh wire (README 39)
                for o in (getattr(self, "_neighbour_bars", None) or self.dt.bars) if b.kind != "mesh" else ():
                    dist = math.hypot(o.x - b.x, o.y - b.y)
                    if dist > 1e-6 and o.start - 1e-6 <= at <= o.end + 1e-6:
                        clear = min(clear, dist - b.diameter / 2 - o.diameter / 2)
                db = b.diameter
                k_table = 1.5 if clear >= 2 * db - 1e-9 and surface - db / 2 >= db - 1e-9 else 1.0
                cache[key] = (min(surface, clear / 2), shp.depth_below(polys, voids, b.x, b.y), k_table)
            else:
                cache[key] = None
        return cache[key]

    def _dev_concrete(self, b, fc, initial=False):
        """(f'c, lambda) a bar develops in: the given f'c with dev_lambda, or - a bar in the composite topping
        (README 30) - the topping concrete's f'c and lambda (0.75 for any lightweight topping)."""
        if self.in_topping(b.y):
            tc = self.dt.topping.concrete
            return tc.fc, (1.0 if tc.lightweight_lambda >= 1.0 - 1e-12 else 0.75)
        return fc, self.dev_lambda(initial)

    def bar_ldc(self, b, fc):
        """Compression development length (in) of a deformed bar or wire, ACI 318-14 25.4.9.2:
        max(0.02 fy / (lam sqrt(f'c)), 0.0003 fy) db x mild_dev_multiplier, at least 8 in (25.4.9.1), with
        psi_r = 1.0 and lam = 0.75 for any lightweight concrete (as 25.4.2.4). Eriksson's AsCompression of
        partly developed top bars is exactly this (README item 37). A bar in the composite topping develops
        in the topping's concrete, the multiplier included (holdout "HO LB SLW mult1.3 bars": 0.37 % high in
        phiMn without it; README 30)."""
        fc, lam = self._dev_concrete(b, fc)
        fy = self.bar_steel(b).fy
        sq = min(math.sqrt(fc), 100.0)          # ACI 25.4.1.4
        ld = max(0.02 * fy / (lam * sq), 0.0003 * fy) * b.diameter * self.c.mild_dev_multiplier
        return max(ld, 8.0)

    def bar_developed(self, b, x, fc, initial=False, compression=False):
        """Fraction of the bar's yield force that can develop at x (linear over ld from each bar end, each
        end's ld with that end's neighbours).
        compression: the bar lies in the flexural compression zone - with criteria.bar_dev_compression
        "aci" / "eriksson" it develops over ldc (ACI 25.4.9; hooks and heads do not help, 25.4.1.2), except
        that "eriksson" counts a bar with a hooked start fully developed from max(0.8 x 0.02 fy/(lam sqrt(f'c))
        db x mild_dev_multiplier, 8 db, 6 in) past that start (Eriksson Beam; its end hook is not counted;
        README item 37). "tension" (default): the tension development length, as a bar in tension.
        A mechanically anchored end ("mechanical": a device developing fy, ACI 25.4.5.1) develops the bar
        fully from the bar end, in tension and compression, at release and in service (Eriksson's
        MechanicallyAnchored the same; README item 37)."""
        mode = getattr(self.c, "bar_dev_compression", "tension") if compression else "tension"
        out = 1.0
        for d, anchor, start in ((x - b.start, b.start_anchor, True), (b.end - x, b.end_anchor, False)):
            if d < -1e-9:
                return 0.0
            if anchor == "mechanical":
                continue
            if mode == "tension":
                # each end's ld with that end's neighbours (README 20)
                out = min(out, d / self.bar_ld(b, fc, anchor, initial, b.start if start else b.end))
            elif not (mode == "eriksson" and start and anchor == "hook"
                      and d >= self._hook_full_compression(b, fc) - 1e-9):
                out = min(out, d / self.bar_ldc(b, fc))
        return max(0.0, min(1.0, out))

    def _hook_full_compression(self, b, fc):
        """Eriksson Beam: the length past a hooked bar start from which the bar counts fully developed in
        compression - max(0.8 x 0.02 fy/(lam sqrt(f'c)) db x mild_dev_multiplier, 8 db, 6 in): ACI 318-14
        25.4.3.1's ldh with a 0.8 factor (Table 25.4.3.2's psi_r) and its minimums (8 db governs only where
        fy < 500 lam sqrt(f'c), not probed; probed: #3 / #5 / #8, f'c 3000 / 6000, sand-lightweight,
        multiplier 1.5; README item 37). A bar in the composite topping: the topping's concrete (README 30;
        not probed with a hook)."""
        fc, lam = self._dev_concrete(b, fc)
        fy = self.bar_steel(b).fy
        sq = min(math.sqrt(fc), 100.0)
        return max(0.8 * 0.02 * fy / (lam * sq) * b.diameter * self.c.mild_dev_multiplier, 8.0 * b.diameter, 6.0)

    def _eriksson_stirrup_spans(self):
        """(lo, hi, hi_open, Av/s) of every stirrup zone with criteria.stirrup_credit = "eriksson" (Eriksson
        Beam; README item 27), lo and hi as fractions of the member length: a symmetric zone's mirror is a zone
        of its own; each reaches 12 in past both ends of its length; where the clear gap to a neighbouring zone
        is under 24 in both stop at its middle; zones that touch or overlap keep their full 12 in.
        Points exactly on a reach or gap-middle boundary: Eriksson compares the point's fraction x/L with the
        zone ends and the 12 in reach taken as fractions (lo = a/L - 12/L, hi = b/L + 12/L, both inclusive; the
        gap test a2/L - b/L < 24/L). At a gap middle the earlier zone stops before (b + a2)/2 / L and the later
        one starts at (b/L + a2/L)/2 - two float forms of the middle, so the middle point goes to the later zone
        or, when the second form rounds up, to neither (Eriksson's Av provided is 0 there). Found on the r3
        holdout probe "T-Inverted T H12 60ft stirrup boundary float" (boundaries on points whose fraction does
        not round-trip), predicted exactly on "H13 50ft stirrup boundary float" (13 of 13 boundary points; the
        earlier form in feet missed 5), and every boundary point of P1, P5, H1 and H2 (README item 27)."""
        if getattr(self, "_st_spans", None) is None:
            L = self.L
            inst = []
            for z in self.dt.stirrup_zones:
                if z.spacing <= 0:
                    continue
                inst.append((z.start, z.start + z.length, z.av / z.spacing))
                if z.symmetric:
                    inst.append((L - z.start - z.length, L - z.start, z.av / z.spacing))
            gap = lambda b, a2: a2 / L > b / L and a2 / L - b / L < 24.0 / L
            spans = []
            for i, (a, b, rate) in enumerate(inst):
                lo, hi, hi_open = a / L - 12.0 / L, b / L + 12.0 / L, False
                for j, (a2, b2, _) in enumerate(inst):
                    if j == i:
                        continue
                    if gap(b, a2) and (b + a2) / 2 / L <= hi:
                        hi, hi_open = (b + a2) / 2 / L, True
                    if gap(b2, a):
                        lo = max(lo, (b2 / L + a / L) / 2)
                spans.append((lo, hi, hi_open, rate))
            self._st_spans = spans
        return self._st_spans

    def av_per_in(self, x, xr=None):
        """Provided stirrup area per unit length at x (in2/in); xr = x / L as the station's own fraction."""
        av = self.dt.stirrup_av_per_in
        if getattr(self.c, "stirrup_credit", "spacing") == "eriksson":
            xf = x / self.L if xr is None else xr
            for lo, hi, hi_open, rate in self._eriksson_stirrup_spans():
                if xf >= lo and (xf < hi if hi_open else xf <= hi):
                    av += rate
            return av
        for z in self.dt.stirrup_zones:
            if z.spacing <= 0:
                continue
            spans = [(z.start - z.spacing, z.start + z.length + z.spacing)]
            if z.symmetric:
                spans.append((self.L - spans[0][1], self.L - spans[0][0]))
            if any(a - 1e-9 <= x <= b + 1e-9 for a, b in spans):
                av += z.av / z.spacing
        return av

    # ------------------------------------------------------------ losses (PCI Design Handbook / Zia et al.)

    def fpj(self):
        """Area-weighted jacking stress (the single value when all strands share one pull)."""
        A = self.dt.aps
        return sum(s.area * f for s, f in zip(self.dt.strands, self.fpj_i)) / A if A else 0.0

    def _low_relaxation_constants(self):
        """Low-relaxation C, Kre and J: the strand's own type, or always (Eriksson, .ebf imports)."""
        return self.dt.strand_steel.low_relaxation or getattr(self.c.losses, "relaxation_constants", "pci") == "eriksson"

    def relaxation_C(self, r=None):
        r = self.dt.strand_steel.pull if r is None else r
        if self._low_relaxation_constants():
            return r / 0.21 * (r / 0.9 - 0.55) if r >= 0.54 else r / 4.25
        return r / 0.19 * (r / 0.85 - 0.55) if r >= 0.54 else r / 3.4

    def fcir(self, x, Mg):
        """Concrete stress at the strand cg just after transfer (Kcir applied to prestress terms)."""
        lo = self.c.losses
        P, ycg = self.strand_force(x, self.fpj_i, self._lt_ref)
        if P <= 0:
            return 0.0
        nc = self.section_at(x)[0]
        u = getattr(nc, "u", None)
        if u is not None:
            xcg = self.strand_xcg(x, self._lt_ref)
            return -u.sigma(P, xcg, ycg, Mg, [(xcg, ycg)], kp=lo.Kcir)[0]
        e = nc.yb - ycg
        return lo.Kcir * (P / nc.A + P * e * e / nc.I) - Mg * e / nc.I

    def strand_xcg(self, x, lt):
        """Lateral position of the bonded strand centroid at x (for unsymmetric sections)."""
        A = Ax = 0.0
        for s, l_s in zip(self.dt.strands, self._each(lt)):
            f = self.bond_fraction(s, x, l_s)
            if f > 0:
                A += s.area * f
                Ax += s.area * f * s.x
        return Ax / A if A else 0.0

    def _mean_pull(self, x):
        """Mean jacking ratio fpj / fpu of the strands at x, weighted by area x transferred fraction
        (Eriksson's mean for mixed pulls: its relaxation and loss ratio use it; matched point by point
        on the spandrel's 0.11 dummy strands, which transfer over a much shorter length)."""
        w = [s.area * self.bond_fraction(s, x, l_s) for s, l_s in zip(self.dt.strands, self._lt_ref)]
        if sum(w) <= 0:
            return sum(s.area * r for s, r in zip(self.dt.strands, self.pulls)) / self.dt.aps
        return sum(wi * r for wi, r in zip(w, self.pulls)) / sum(w)

    def _present_pull(self, x):
        """Mean jacking ratio fpj / fpu of the strands present at x (past their debonding), weighted by
        area alone - not by the transferred fraction. With mixed pulls Eriksson's prestress for the
        deflections (the camber of every stage) takes its proportional loss as a fraction of this mean
        (README item 3 (c))."""
        w = [s.area if self.present(s, x) else 0.0 for s in self.dt.strands]
        if sum(w) <= 0:
            return sum(s.area * r for s, r in zip(self.dt.strands, self.pulls)) / self.dt.aps
        return sum(wi * r for wi, r in zip(w, self.pulls)) / sum(w)

    def _count_present_pull(self, x):
        """Mean jacking ratio fpj / fpu of the strands present at x (as _present_pull), each strand counted
        once whatever its area: with manual losses and mixed pulls Eriksson's reported loss is the manual
        percentage of this mean (README item 3 (d))."""
        w = [1.0 if self.present(s, x) else 0.0 for s in self.dt.strands]
        if sum(w) <= 0:
            return sum(self.pulls) / len(self.pulls)
        return sum(wi * r for wi, r in zip(w, self.pulls)) / sum(w)

    def _proportional_pulls(self):
        """criteria.mixed_pull_fse = "proportional" (Eriksson Beam, .ebf imports) with more than one pull."""
        return getattr(self.c, "mixed_pull_fse", "absolute") == "proportional" and len(set(self.fpj_i)) > 1

    def losses_at(self, x, stage, Mg_rel, Mg_inplace, Mds_nc, Mds_c):
        """Loss components (psi) at x for 'transfer', 'construction' or 'final'."""
        lo = self.c.losses
        sp = self.dt.strand_steel
        fpj = self.fpj()
        if lo.method.upper() == "MANUAL":
            # Eriksson: the initial loss at release (all ES) and through construction, the final value is
            # the total final loss, split 40 % ES, 25 % CR, 25 % SH, 10 % RE; the in-place camber uses
            # fpj - ES - RE as with the PCI method (half the final loss)
            split = {"ES": 0.40, "CR": 0.25, "SH": 0.25, "RE": 0.10}
            if stage == "transfer":
                tl, parts = lo.manual_initial, {"ES": 1.0}
            elif stage == "construction":
                tl, parts = lo.manual_initial, split
            elif stage == "camber":
                tl, parts = 0.5 * lo.manual_final, {"ES": 0.8, "RE": 0.2}
            else:
                tl, parts = lo.manual_final, split
            # every strand loses the percentage of its own jacking stress (TL_i). With mixed pulls and the
            # proportional split (Eriksson, .ebf imports) the loss it reports - and the one the deflections'
            # prestress takes as a fraction of the present mean (prestress_state) - is the percentage of the
            # count-weighted mean jacking stress of the strands present at x (README item 3 (d))
            fref = self._count_present_pull(x) * sp.fpu if self._proportional_pulls() else fpj
            out = {k: parts.get(k, 0.0) * tl * fref for k in ("ES", "CR", "SH", "RE")}
            out.update({"TL": tl * fref, "fcir": 0.0, "fcds": 0.0, "TL_i": [tl * f for f in self.fpj_i],
                        "ratio": tl})
            return out
        A, _ = self.bonded_area_centroid(x, self._lt_ref)
        if A <= 0:
            return {"ES": 0.0, "CR": 0.0, "SH": 0.0, "RE": 0.0, "TL": 0.0, "fcir": 0.0, "fcds": 0.0,
                    "TL_i": [0.0] * len(self.dt.strands)}
        # losses are evaluated at the centroid of the prestress force (matters when pulls differ)
        _, ycg = self.strand_force(x, self.fpj_i, self._lt_ref)
        nc, cp = self.section_at(x)
        e_nc = nc.yb - ycg
        Mg = Mg_rel if stage == "transfer" else Mg_inplace
        fcir = self.fcir(x, Mg)
        ES = lo.Kes * self.Eps * fcir / self.Eci
        if getattr(lo, "relaxation_constants", "pci") == "eriksson":
            # Eriksson: the 270 ksi low-relaxation constants whatever the strand type and grade
            Kre, J = 5000.0, 0.04
        else:
            Kre, J = (5000.0, 0.04) if sp.low_relaxation else (20000.0, 0.15)
            if sp.fpu < 260000:
                Kre, J = (4630.0, 0.037) if sp.low_relaxation else (18500.0, 0.14)
        SH_final = 8.2e-6 * lo.Ksh * self.Eps * (1 - 0.06 * self.vs_ratio) * (100 - lo.humidity)
        if stage in ("transfer", "construction"):
            t = lo.time_release_hr if stage == "transfer" else lo.time_erection_hr
            out = {"ES": ES, "CR": 0.0, "SH": 0.0, "fcir": fcir, "fcds": 0.0}
            if getattr(lo, "early_relaxation", "magura") == "eriksson":
                # Eriksson: the PCI relaxation C [Kre - J (SH + CR + ES)] with the losses at the stage -
                # its ES, a creep term Kcr Eps fcir / E (E = Eci at release, Ec later; no superimposed dead
                # load) and the final shrinkage - times log10(t) / 5, t in hours (negative below 1 h, as
                # Eriksson). From 10^5 h on the stage takes the whole relaxation, and its CR and SH too.
                # Matched point by point (RE exactly linear in ES) at 0.5 h .. 1.2e5 h (README item 1)
                E_t = self.Eci if stage == "transfer" else self.Ec
                # the release concrete's Kcr at release (README item 23), the member's later
                kcr = lo.Kcr if stage != "transfer" or getattr(lo, "Kcr_initial", None) is None else lo.Kcr_initial
                CR_t = max(0.0, kcr * self.Eps / E_t * fcir)
                final = t >= 1e5
                frac = 1.0 if final else (math.log10(t) / 5.0 if t > 0 else 0.0)
                base = Kre - J * (SH_final + CR_t + ES)
                rs = [self._mean_pull(x)] * len(self.pulls) if lo.relaxation_pull == "average" else self.pulls
                re_i = [max(0.0, base * self.relaxation_C(r)) * frac for r in rs]
                if final:
                    out.update({"CR": CR_t, "SH": SH_final})
            elif lo.relaxation_pull == "average":
                # Eriksson (mixed pulls): relaxation at the transfer-weighted mean pull at x, as in place
                re_i = [self._re_time(self._mean_pull(x) * sp.fpu - ES, t)] * len(self.pulls)
            else:
                re_i = [self._re_time(f - ES, t) for f in self.fpj_i]
        else:
            u = getattr(nc, "u", None)
            if u is not None and not self.has_topping:
                xcg = self.strand_xcg(x, self._lt_ref)
                fcds = u.sigma(0.0, xcg, ycg, Mds_nc + Mds_c, [(xcg, ycg)])[0]
            else:
                fcds = Mds_nc * e_nc / nc.I
                if self.has_topping:
                    fcds += Mds_c * (cp.yb - ycg) / cp.I
                else:
                    fcds += Mds_c * e_nc / nc.I
            ec = self.Ec
            CR = max(0.0, lo.Kcr * self.Eps / ec * (fcir - fcds))
            SH = SH_final
            if lo.relaxation_pull == "average":
                r_avg = self._mean_pull(x)
                re_i = [max(0.0, (Kre - J * (SH + CR + ES)) * self.relaxation_C(r_avg))] * len(self.pulls)
            else:
                re_i = [max(0.0, (Kre - J * (SH + CR + ES)) * self.relaxation_C(r)) for r in self.pulls]
            out = {"ES": ES, "CR": CR, "SH": SH, "fcir": fcir, "fcds": -fcds}
            if stage == "camber":
                # prestress Eriksson uses for the in-place camber that the long-time multiplier scales
                out.update({"CR": 0.0, "SH": 0.0})
        common = out["ES"] + out["CR"] + out["SH"]
        out["TL_i"] = [common + r for r in re_i]
        A = self.dt.aps
        out["RE"] = sum(s.area * r for s, r in zip(self.dt.strands, re_i)) / A
        out["TL"] = common + out["RE"]
        if self._proportional_pulls():
            # the fraction every strand loses (prestress_state's fse_of): TL of the transferred-area mean jacking
            # stress at x - Eriksson's reported loss ratio, which differs from TL / fpj where a strand of
            # another pull is absent or part-way through its transfer length (README item 41)
            out["ratio"] = out["TL"] / (self._mean_pull(x) * sp.fpu)
        return out

    def _re_time(self, fsi, t_hr):
        """Intrinsic relaxation up to time t (Magura et al.), low-relaxation strand."""
        sp = self.dt.strand_steel
        fpy = 0.9 * sp.fpu if sp.low_relaxation else 0.85 * sp.fpu
        k = 45.0 if sp.low_relaxation else 10.0
        r = fsi / fpy - 0.55
        if r <= 0 or t_hr <= 1:
            return 0.0
        return fsi * math.log10(t_hr) / k * r

    # ------------------------------------------------------------ stage helpers

    def beam_for(self, stage):
        dt = self.dt
        if stage in ("transfer", "stripping", "transportation", "erection"):
            hs = {"transfer": dt.stripping, "stripping": dt.stripping,
                  "transportation": dt.transportation, "erection": dt.erection}[stage]
            if stage == "transfer" and self.c.transfer_supports == "ends":
                return SimpleBeam(self.L, 0.0, self.L)
            return SimpleBeam(self.L, hs.left_lift, self.L - hs.right_lift)
        return SimpleBeam(self.L, dt.bearing_start, self.L - dt.bearing_end)

    def _side(self, x):
        """Shear is reported just right of x (Eriksson's convention), except at the member's far end."""
        return +1 if x < self.L - 1e-6 else -1

    def _moments(self, beam, loading):
        out = []
        for r in self.xr:
            x = r * self.L
            V, M = beam.VM(loading, x)
            out.append((V, M))
        return out

    def stage_lt(self, stage):
        """Per-strand transfer length of a stage (prestress_state's iteration on the midspan effective
        stress), cached."""
        cache = self.__dict__.setdefault("_stage_lt_cache", {})
        if stage not in cache:
            cache[stage] = self.prestress_state(stage, self.beam_for(stage), lt_only=True)
        return cache[stage]

    def prestress_state(self, stage, beam, lt_only=False):
        """Per-point losses and effective force for a stage. Iterates the transfer length on the
        midspan effective stress, as Eriksson does (lt_only: return that transfer length alone)."""
        inplace_beam = self.beam_for("inplace")
        sw = self.case_loading("SW")
        dt_load = self.case_loading("Dt") + self.case_loading("Dnc")
        dc_load = Loading()
        for k in self.sustained:
            dc_load = dc_load + self.case_loading(k)
        fpj = self.fpj()
        dbs = [s.diameter for s in self.dt.strands]
        self._lt_ref = [f / 3000.0 * d for f, d in zip(self.fpj_i, dbs)]
        mid = self.L / 2
        kind = {"transfer": "transfer", "stripping": "transfer", "transportation": "construction",
                "erection": "construction", "construction": "construction", "camber": "camber"}.get(stage, "final")
        rel_beam = self.beam_for("transfer")
        if stage in ("transportation", "erection") and getattr(self.c.losses, "handling_losses", "construction") == "release":
            # Eriksson: the handling stages take the release losses - ES from the stage's own self-weight
            # moment on its lift points (no dynamic multiplier) and the relaxation at the release time
            kind, rel_beam = "transfer", self.beam_for(stage)

        def loss(x, k=kind):
            Mg_rel = rel_beam.VM(sw, x)[1]
            Mg_ip = inplace_beam.VM(sw, x)[1]
            Mnc = inplace_beam.VM(dt_load, x)[1]
            Mc = inplace_beam.VM(dc_load, x)[1]
            return self.losses_at(x, k, Mg_rel, Mg_ip, Mnc, Mc)

        A = self.dt.aps
        proportional = self._proportional_pulls()
        manual = self.c.losses.method.upper() == "MANUAL"

        def fse_of(lo, x, mean_pull=None):
            if proportional and not (manual and mean_pull is None):
                # Eriksson: the loss as a fraction of the mean jacking stress at x (weighted by the
                # transferred area, _mean_pull), applied to every strand: the same force as an absolute
                # loss, but more of it in the high-pull strands and a longer lt for the low-pull ones.
                # Manual losses: the stresses' prestress is each strand's own percentage (TL_i, below); only
                # the deflections' (mean_pull = _present_pull) takes Eriksson's reported loss - the percentage
                # of the count-weighted present mean (losses_at) - as a fraction of the present mean
                # (README item 3 (d))
                if manual:
                    tl = lo["TL"]
                else:
                    tl = sum(s.area * t for s, t in zip(self.dt.strands, lo["TL_i"])) / A
                fref = (mean_pull or self._mean_pull)(x) * self.dt.strand_steel.fpu
                return [max(f * (1.0 - tl / fref), 0.0) for f in self.fpj_i]
            return [max(f - t, 0.0) for f, t in zip(self.fpj_i, lo["TL_i"])]

        # in-place camber with criteria.camber_lt = "final" (Eriksson Beam, .ebf imports; matched point by
        # point): its transfer length (and the ES / RE and mean pull it implies near the ends) is the in-place
        # stage's, lt = fse db / 3000 with fse after all losses (ACI 318-14 25.4.8.1); the camber force itself
        # stays fpj - ES - RE (CR and SH left out; with mixed pulls its proportional losses are kept, only the
        # lt follows the final stage). Default "camber": lt from the camber stress (longer lt, less camber)
        lt_kind = "final" if kind == "camber" and getattr(self.c, "camber_lt", "camber") == "final" else kind
        # the losses at midspan depend on lt where midspan lies inside a debonded strand's (doubled) transfer
        # length. criteria.lt_iteration "fixed_point" (default): 4 passes from fpj db / 3000 toward lt =
        # fse(lt) db / 3000, every strand's lt from the midspan fse; "eriksson" (.ebf imports; README item 34):
        # Eriksson Beam's two passes, the first with lt = 0 (every strand present fully effective), the stage
        # then analysed with the second pass's lt (short of the fixed point; matched on every stage to 1e-12).
        # Each strand's lt comes from the fse at the analysis station nearest the centre of its own bonded
        # length - midspan, unless its debonding differs at the two ends - with every debonded strand counted
        # there at its peak fraction (bond_fraction, _lt_peak): for equal debonding at both ends these are
        # midspan and the strand's own midspan fraction
        # live-load regain (README item 42): the in-place transfer length - and so the development ramp - comes
        # from that fse plus the largest live-load gain (every regain case) at the same station
        rg_ks = self._regain_cases() if lt_kind == "final" else ()
        if rg_ks:
            rg_load = Loading()
            for k in rg_ks:
                rg_load = rg_load + self.case_loading(k)
            _fse_of = fse_of

            def fse_of(lo, x, mean_pull=None, _f=_fse_of):
                f = _f(lo, x, mean_pull)
                if mean_pull is not None:
                    return f
                return [v + g for v, g in zip(f, self._regain_i(x, inplace_beam.VM(rg_load, x)[1]))]
        src = getattr(self, "_lt_source", None)
        if src is not None and not lt_only:
            # a stage before the composite topping of a member with strands in the topping (precast_solver):
            # Eriksson's transfer length is the one the same stage iterates with every strand, the topping's
            # included (README 24: the release P near the ends was 1.0 % high with the precast strands' own);
            # the fse each lt came from, 3000 lt / db, for the development ramp (README 34)
            full, keep = src
            lt_all = full.stage_lt(stage)
            self._lt_ref = [lt_all[i] for i in keep]
            fse_lt = [3000.0 * l / d for l, d in zip(self._lt_ref, dbs)]
        elif getattr(self.c, "lt_iteration", "fixed_point") == "eriksson":
            stations = [r * self.L for r in self.xr]
            xm = []
            for s in self.dt.strands:
                if abs(s.debond_start - s.debond_end) <= 1e-9:
                    xm.append(mid)
                else:
                    c = 0.5 * (s.debond_start + self.L - s.debond_end)
                    xm.append(min(stations, key=lambda q: abs(q - c)))
            lt_pass = [0.0] * len(dbs)
            self._lt_peak = True
            try:
                for _ in range(2):
                    self._lt_ref = lt_pass
                    at = {}
                    fse_lt = []   # per strand: the fse this pass's lt comes from
                    for i, x in enumerate(xm):
                        if x not in at:
                            at[x] = fse_of(loss(x, lt_kind), x)
                        fse_lt.append(at[x][i])
                    lt_pass = [f / 3000.0 * d for f, d in zip(fse_lt, dbs)]
            finally:
                self._lt_peak = False
            self._lt_ref = lt_pass
        else:
            for _ in range(4):
                lm = loss(mid, lt_kind)
                fse_lt = fse_of(lm, mid)   # the midspan fse this pass's lt comes from
                self._lt_ref = [f / 3000.0 * d for f, d in zip(fse_lt, dbs)]
        if rg_ks:
            fse_of = _fse_of
        if lt_only:
            return list(self._lt_ref)
        lt = list(self._lt_ref)
        out = []
        for r in self.xr:
            x = r * self.L
            lo = loss(x)
            fse_i = fse_of(lo, x)
            fse = sum(s.area * f for s, f in zip(self.dt.strands, fse_i)) / A
            P, ycg = self.strand_force(x, fse_i, lt)
            # the prestress of the deflections (camber of every stage, _ps_curvature): with mixed pulls
            # Eriksson takes the proportional loss as a fraction of the mean pull of the strands present at
            # x, weighted by area alone (_present_pull), not of the transferred mean its stresses use - the
            # two differ only where strands of different pulls are part-way through their transfer length
            # (README item 3 (c); manual losses: item 3 (d))
            fse_d = fse_of(lo, x, self._present_pull) if proportional else fse_i
            out.append({"x": x, "losses": lo, "fse": fse, "fse_i": fse_i, "fse_defl_i": fse_d, "P": P,
                        "ycg": ycg, "lt": lt, "lt_mean": sum(lt) / len(lt), "fse_lt": fse_lt})
        return out

    # ------------------------------------------------------------ stresses

    def stresses(self, x, P, ycg, M_nc, M_c, composite):
        """Fibre stresses (psi, compression negative): bottom & top of precast, top of topping.
        Unsymmetric (laterally unrestrained) sections: the most tensile and most compressive
        vertex stresses from biaxial bending are returned in place of bottom / top."""
        nc, cp = self.section_at(x)
        u = getattr(nc, "u", None)
        if u is not None and not self.has_topping:
            sig = u.sigma(P, self.strand_xcg(x, self._lt_ref) if P else u.xc, ycg if P else u.yc, M_nc + M_c)
            return max(sig), min(sig), 0.0
        e = nc.yb - ycg
        fb = -P / nc.A - P * e / nc.Sb + M_nc / nc.Sb
        ft = -P / nc.A + P * e / nc.St - M_nc / nc.St
        ftt = 0.0
        if composite and self.has_topping:
            fb += M_c / cp.Sb
            ft += -M_c * (self.H - cp.yb) / cp.I
            ftt = -M_c * (self.Hc - cp.yb) / cp.I * self.n_top
        elif M_c:
            fb += M_c / nc.Sb
            ft -= M_c / nc.St
        return fb, ft, ftt

    def stress_plane(self, x, P, ycg, M):
        """(a, bx, by): fibre stress (tension +) = a + bx x + by y on the precast at x."""
        nc = self.section_at(x)[0]
        u = getattr(nc, "u", None)
        if u is not None and not self.has_topping:
            xs = self.strand_xcg(x, self._lt_ref) if P else u.xc
            s0, sx, sy = u.sigma(P, xs, ycg if P else u.yc, M, [(0.0, 0.0), (1.0, 0.0), (0.0, 1.0)])
            return s0, sx - s0, sy - s0
        fb, ft, _ = self.stresses(x, P, ycg, M, 0.0, False)
        y0, y1 = self.geom.ymin, self.H
        by = (ft - fb) / (y1 - y0)
        return fb - by * y0, 0.0, by

    def tension_force(self, plane):
        """Resultant of the tensile stresses in the (uncracked) concrete, lb."""
        a, bx, by = plane
        n = math.hypot(bx, by)
        if n < 1e-12:
            return max(a, 0.0) * self.nc_gross.A
        T = 0.0
        for poly, sg in [(p, 1.0) for p in self.geom.solids] + [(p, -1.0) for p in self.geom.voids]:
            ar, cx, cy = shp.halfplane(poly, bx / n, by / n, -a / n)
            T += sg * ar * (a + bx * cx + by * cy)
        return max(T, 0.0)

    def release_steel(self, x, plane, fci):
        """(As required, As provided) for the concrete tension force (ACI 24.5.3.2.1 / R24.5.3.2):
        bonded bars in the tensile zone at fs = 0.6 fy <= 30 ksi (as Eriksson), credited for their development."""
        fy = self.dt.rebar_steel.fy
        # Eriksson: fs = 0.6 fy <= 30 ksi (probed with 40, 60 and 75 ksi bars: 24, 30, 30 ksi)
        fs = min(0.6 * fy, 30000.0)
        a, bx, by = plane
        prov = sum(b.area * self.bar_developed(b, x, fci, initial=True) for i in self.bars_at(x) for b in (self.dt.bars[i],)
                   if a + bx * b.x + by * b.y > 0)
        return self.tension_force(plane) / fs, prov

    # ------------------------------------------------------------ release / handling stages

    def handling_stage(self, stage, multiplier):
        beam = self.beam_for(stage)
        ps = self.prestress_state(stage, beam)
        sw = self.case_loading("SW").scaled(multiplier)
        if stage == "construction":
            # erected on the bearings, topping and non-composite dead load on the bare tee
            sw = sw + self.case_loading("Dt") + self.case_loading("Dnc")
        con = self.dt.concrete
        fci = con.fci if stage in ("transfer", "stripping") else con.fc
        # Eriksson analyses release and the handling stages with the initial concrete (lambda_rules)
        lam = self.lam_limit(initial=stage != "construction")
        c = self.c
        rows = []
        for r, st in zip(self.xr, ps):
            x = st["x"]
            V, M = beam.VM(sw, x, self._side(x))
            fb, ft, _ = self.stresses(x, st["P"], st["ycg"], M, 0.0, False)
            end_zone = min(x, self.L - x) <= max(st["lt"]) + 1e-9
            if stage in ("transfer", "stripping"):
                ten_lim = (c.transfer_tension_end if end_zone else c.transfer_tension) * lam * math.sqrt(fci)
                comp_lim = (c.transfer_compression_end if end_zone else c.transfer_compression) * fci
            else:
                # handling after release and the construction stage: service limits (ACI 24.5.2 / 24.5.4)
                ten_lim = c.class_u * lam * math.sqrt(fci)
                comp_lim = c.service_comp_total * fci
            tension = max(0.0, fb, ft)
            as_req = as_prov = 0.0
            if stage in ("transfer", "stripping") and (self.dt.bars or tension > ten_lim):
                as_req, as_prov = self.release_steel(x, self.stress_plane(x, st["P"], st["ycg"], M), fci)
                as_req = as_req if tension > ten_lim else 0.0   # required only beyond the limit, as Eriksson
            rows.append({
                "As_req": as_req, "As_prov": as_prov,
                "tension_ok": tension <= ten_lim or (as_req > 0 and as_prov >= as_req),
                "x": x, "xr": r, "M": M, "V": V, "P": st["P"], "fse": st["fse"], "lt": st["lt_mean"],
                **{"loss_" + k: v for k, v in st["losses"].items()},
                "f_bot": fb, "f_top": ft,
                "tension": max(0.0, fb, ft), "compression": max(0.0, -fb, -ft),
                "tension_limit": ten_lim, "compression_limit": comp_lim,
            })
        res = StageResult(stage, rows)
        worst_t = near_max(rows, key=lambda p: p["tension"] / p["tension_limit"])
        worst_c = near_max(rows, key=lambda p: p["compression"] / p["compression_limit"])
        res.summary = {
            "max_tension_psi": worst_t["tension"], "tension_limit_psi": worst_t["tension_limit"],
            "tension_at_xr": worst_t["xr"],
            "max_compression_psi": worst_c["compression"], "compression_limit_psi": worst_c["compression_limit"],
            "compression_at_xr": worst_c["xr"],
            "tension_ok": all(p["tension_ok"] for p in rows),
            "As_req_max": max(p["As_req"] for p in rows),
        }
        short = max(rows, key=lambda p: p["As_req"] - p["As_prov"])
        res.summary["As_prov_at_req"] = short["As_prov"]
        res.summary["As_req_at_short"] = short["As_req"]
        if not res.summary["tension_ok"]:
            res.messages.append(f"{stage}: tension {worst_t['tension']:.0f} psi exceeds {worst_t['tension_limit']:.0f} psi; "
                                f"bonded reinforcement {short['As_req']:.2f} in2 required, {short['As_prov']:.2f} in2 "
                                f"developed at x/L = {short['xr']:.3f} (ACI 24.5.3.2.1)")
        elif worst_t["tension"] > worst_t["tension_limit"]:
            res.messages.append(f"{stage}: tension {worst_t['tension']:.0f} psi exceeds {worst_t['tension_limit']:.0f} psi; "
                                "carried by the bonded reinforcement provided")
        if worst_c["compression"] > worst_c["compression_limit"]:
            res.messages.append(f"{stage}: compression {worst_c['compression']:.0f} psi exceeds {worst_c['compression_limit']:.0f} psi")
        res.deflection = self.handling_camber(stage, beam, ps, multiplier)
        return res

    # ------------------------------------------------------------ deflections

    def _deflect(self, beam, curvature, x, inplace=False):
        """Deflection(s) at x from a curvature function: integrated along the member ("exact", default)
        or, with criteria.deflection_integration = "stations" (Eriksson Beam, .ebf imports), from the
        curvatures at the analysis stations by the trapezoidal rule (SimpleBeam.deflection_stations) -
        for the in-place deflections (inplace=True) at the in-place stage's own stations only
        (self.inplace_xr where given: a transfer-stage point such as an end debond point is not one of
        them; README item 22)."""
        if getattr(self.c, "deflection_integration", "exact") == "stations":
            xs = [r * self.L for i, r in enumerate(self.xr) if not inplace or self._in_place_station(i)]
            return beam.deflection_stations(xs, [curvature(t) for t in xs], x)
        return beam.deflection(curvature, x)

    def _ps_curvature(self, ps, E):
        def k(x):
            j = self._nearest(x)
            # recompute force exactly at x with the stage's fse/lt (the deflections' fse: prestress_state)
            st = ps[j]
            P, ycg = self.strand_force(x, st.get("fse_defl_i", st["fse_i"]), st["lt"])
            nc = self.section_at(x)[0]
            u = getattr(nc, "u", None)
            if u is not None and P:
                # lateral strand eccentricity couples into vertical curvature through Izy
                return u.curvature(P, self.strand_xcg(x, st["lt"]), ycg, 0.0, E)
            return -P * (nc.yb - ycg) / (E * nc.I)
        return k

    def _nearest(self, x):
        r = x / self.L
        best, bi = 9, 0
        for i, v in enumerate(self.xr):
            if abs(v - r) < best:
                best, bi = abs(v - r), i
        return bi

    def _load_curvature(self, beam, loading, E, composite=False):
        j = 1 if composite else 0
        return lambda x: beam.VM(loading, x)[1] / (E * self.section_at(x)[j].I)

    def handling_camber(self, stage, beam, ps, multiplier):
        mid = self.L / 2
        k_ps = self._ps_curvature(ps, self.Eci)
        sw = self.case_loading("SW").scaled(multiplier)
        d_ps = self._deflect(beam, k_ps, mid)
        d_sw = self._deflect(beam, self._load_curvature(beam, sw, self.Eci), mid)
        return {"ps_in": d_ps, "sw_in": d_sw, "net_in": d_ps + d_sw}

    # ------------------------------------------------------------ flexural strength

    def flexural_capacity(self, x, fse_x, lt, fse_dev=None):
        """phi*Mn (lb-in) at x with strand stress limited by development (ACI 25.4.8 / 21.2.3).
        fse_x, lt, fse_dev: per strand (or scalar). fse_dev is the effective stress used for the
        transfer/development ramp (Eriksson: the midspan value); fse_x is the local effective
        stress, used for the strain state and for phi. The Whitney block is integrated over the
        actual section (topping, precast, voids) by polygon clipping."""
        dt = self.dt
        sp = dt.strand_steel
        fse_x = self._each(fse_x)
        lt = self._each(lt)
        fse_dev = fse_x if fse_dev is None else self._each(fse_dev)
        if dt.unsymmetric_bending and not self.has_topping:
            return self._flexure_biaxial(x, fse_x, lt, fse_dev)
        composite = self.has_topping
        Htot = self.Hc if composite else self.H
        fc_pre = dt.concrete.fc
        fc_top = dt.topping.concrete.fc if composite else fc_pre
        b1 = beta1(fc_top if composite else fc_pre)

        def compression(a):
            """Force and depth (from the top) of the 0.85 f'c block of depth a."""
            y0 = Htot - a
            C = Cq = 0.0
            if composite:
                for p in self.top_polys:
                    ar, q = shp.band(p, y0, Htot + 1e-9)
                    C += 0.85 * fc_top * ar
                    Cq += 0.85 * fc_top * q
            ar, q = self.geom.band(max(y0, self.geom.ymin), self.H + 1e-9) if y0 < self.H else (0.0, 0.0)
            C += 0.85 * fc_pre * ar
            Cq += 0.85 * fc_pre * q
            return C, (Htot - Cq / C if C else 0.0)

        strands = []
        for i, s in enumerate(dt.strands):
            if not self.present(s, x):
                continue
            ends = self._dev_ends(s, x)
            if min(ends) <= 0 or fse_x[i] <= 0:
                continue
            strands.append((i, s, Htot - s.y_at(x), ends))
        if not strands:
            return 0.0, {"fps": 0.0, "c": 0.0, "phi": self.c.phi_flexure, "dp": 0.0, "Mn": 0.0}
        phi_t = self.c.phi_flexure
        # bonded bars and mesh wires: elastic-plastic, force limited by development (area x fraction)
        # (bar, depth, developed fraction in tension, in compression: criteria.bar_dev_compression, README 37;
        # topping bars too, in the topping's concrete: probes "T-Inverted T topping bars haunch" and "PR IT stem
        # bars y33 compression", README 30)
        bars = [(b, Htot - b.y, self.bar_developed(b, x, fc_pre), self.bar_developed(b, x, fc_pre, compression=True))
                for i in self.bars_at(x) for b in (dt.bars[i],) if b.use_for_flexure]

        displaced = getattr(self.c, "comp_zone_steel", "none") == "eriksson"

        def bar_forces(c):
            """(F, F d) of the bars in equilibrium, Eriksson's displaced-concrete reduction included (over
            the developed area, as the bar's own stress: README 37)."""
            F = Fm = 0.0
            for b, d, kt, kc in bars:
                k = kc if d < c else kt
                st = self.bar_steel(b)
                f = max(-st.fy, min(st.fy, st.Es * self.c.ecu * (d - c) / c))
                if displaced and d < c:
                    f -= math.copysign(self._displaced_stress(Htot - d, self.c.ecu * (c - d) / c), f)
                F += b.area * k * f
                Fm += b.area * k * f * d
            return F, Fm

        # Eriksson's development model (fitted on the inverted tee and double tees, dev_area_model): the
        # ACI 25.4.8.3 stress ramp f_dev (fse x/lt, then +1000/db psi per in) is taken up to fpu, and a partly
        # developed strand acts as the area A f_dev/fpu at its strain-compatible stress (_strand_developed)

        def forces(c):
            """Strand force T and moment Tm (each strand at its developed strain-compatible stress: Eriksson's
            Ap fps and prestress depth), the same in equilibrium (Te, Tme: with the displaced-concrete
            reduction of strands above the neutral axis, comp_zone_steel = "eriksson"), fps_max, phi
            from development, and the bars' (F, F d)."""
            T = Tm = Tphi = Wphi = Te = Tme = 0.0
            fps_max = 0.0
            self._last_strand_f = []
            for i, s, dp, ends in strands:
                eps = fse_x[i] / sp.Eps + self.c.ecu * (dp - c) / c
                # developed stress, phi (ACI 21.2.3: 0.75 up to fse, rising to the tension-controlled value
                # as the strand stress develops), its weight (phi_dev_weight) and the developed fraction of
                # the area (also for a strand at no stress on Eriksson's strand curve, README 19)
                f, ph, fps, wv, frac = self._strand_developed(s, fse_x[i], fse_dev[i], lt[i], ends, eps)
                self._last_strand_f.append(f)
                T += s.area * f
                Tm += s.area * f * dp
                w = s.area * wv
                Tphi += w * ph
                Wphi += w
                fe = f
                if displaced and dp < c and frac > 0:
                    # Eriksson: a strand inside the compression zone loses the stress of the concrete at
                    # its level (as displaced concrete), over its developed area -- a strand at no stress
                    # too
                    fe = f - frac * self._displaced_stress(Htot - dp, self.c.ecu * (c - dp) / c)
                Te += s.area * fe
                Tme += s.area * fe * dp
                fps_max = max(fps_max, fps)
            F, Fm = bar_forces(c)
            # phi from the strands' development only (Eriksson: bars do not raise it)
            return T, Tm, fps_max, (Tphi / Wphi if Wphi else phi_t), F, Fm, Te, Tme

        def b1_at(c):
            """beta1 of the compression zone: Eriksson uses beta1 of the area-weighted f'c over the
            depth c (topping + haunch + precast), reproduced exactly on the inverted tee."""
            if not composite:
                return b1
            y0 = Htot - c
            at = sum(shp.band(p, y0, Htot + 1e-9)[0] for p in self.top_polys)
            ap = self.geom.band(max(y0, self.geom.ymin), self.H + 1e-9)[0] if y0 < self.H else 0.0
            return beta1((at * fc_top + ap * fc_pre) / (at + ap)) if at + ap > 0 else b1

        lo, hi = 1e-4, Htot / beta1(max(fc_top, fc_pre))
        for _ in range(80):
            c = (lo + hi) / 2
            T, Tm, fps_max, phi, F, Fm, Te, Tme = forces(c)
            C, _ = compression(min(b1_at(c) * c, Htot))
            if C > Te + F:
                hi = c
            else:
                lo = c
        c = (lo + hi) / 2
        T, Tm, fps_max, phi, F, Fm, Te, Tme = forces(c)
        a = min(b1_at(c) * c, Htot)
        C, yc = compression(a)
        dp = Tm / T if T else 0.0           # depth of the prestress force
        Mn = Tme + Fm - (Te + F) * yc
        # depth of the tension reinforcement force (strands + bars in tension), used for shear d
        tb = [(b.area * k * min(self.bar_steel(b).fy, self.bar_steel(b).Es * self.c.ecu * (d - c) / c), d)
              for b, d, k, _ in bars if d > c]
        Ft = sum(f for f, _ in tb)
        # Eriksson's "TensionOnly" d: force-weighted depth of all strands (its PrestressDepth) and the
        # bonded bars in tension
        # mean stress of the strands below the neutral axis (Eriksson's Fps; reference for development)
        st_t = [(s.area, f_) for (i_, s, dp_, _), f_ in zip(strands, self._last_strand_f) if dp_ > c]
        fps_t = sum(a_ * f_ for a_, f_ in st_t) / sum(a_ for a_, _ in st_t) if st_t else 0.0
        d_t = (Tm + sum(f * d for f, d in tb)) / (T + Ft) if T + Ft else dp
        # tension-controlled check on the extreme tension steel
        dt_ext = max([dp for _, _, dp, _ in strands] + [d for b, d, k, _ in bars if k > 0 and d > c])
        eps_t = self.c.ecu * (dt_ext - c) / c
        phi = self._phi_transition(phi, eps_t)
        # fps reported as T / Aps of the strands present; fps_max = most-strained strand; fps_dev = T over
        # the developed area (Eriksson's Strength.Flexure.Fps and Ap)
        aps = sum(s.area for _, s, _, _ in strands)
        ap_dev = self._developed_area(strands, fse_dev, lt)
        As_t = sum(b.area * k for b, d, k, _ in bars if d > c)
        As_c = sum(b.area * k for b, d, _, k in bars if d <= c)
        return phi * Mn, {"Mn": Mn, "fps": T / aps, "fps_max": fps_max, "c": c, "a": a, "phi": phi, "dp": dp, "T": T,
                          "Ap_dev": ap_dev, "fps_dev": T / ap_dev if ap_dev > 0 else 0.0,
                          "As": As_t, "As_comp": As_c, "Fs": F, "d_tension": d_t, "fps_tension": fps_t}

    def _displaced_stress(self, y, eps, hogging=False):
        """Stress of the concrete at height y (precast or topping) at compressive strain eps, on
        Eriksson's Popovics curve (eps0 = 0.003, n from the concrete's Ec). In hogging Eriksson takes the
        topping's concrete for steel in the (bottom) compression zone of a composite member (README 19)."""
        if self.has_topping and (hogging or y > self.H + 1e-9):
            return concrete_stress(eps, self.dt.topping.concrete.fc, self.Ect)
        return concrete_stress(eps, self.dt.concrete.fc, self.Ec)

    def _phi_transition(self, phi_dev, eps_t):
        """phi of a section with net tensile strain eps_t whose tension-controlled value is phi_dev (the
        development-reduced phi of ACI 21.2.3). ACI 21.2.2 transition zone (eps_t 0.002 to 0.005):
        criteria.phi_dev_transition "min" (default) = the lesser of phi_dev and the transition value
        0.65 .. phi_flexure; "interpolate" (Eriksson Beam, .ebf imports) = interpolate from 0.65 up to
        phi_dev itself (lower: both reductions combine)."""
        if eps_t >= 0.005:
            return phi_dev
        t = max(0.0, eps_t - 0.002) / 0.003
        pc = self.c.phi_compression
        if getattr(self.c, "phi_dev_transition", "min") == "interpolate":
            return pc + (phi_dev - pc) * t
        return min(phi_dev, pc + (self.c.phi_flexure - pc) * t)

    def _developed_area(self, strands, fse_dev, lt):
        """Developed strand area at a section, strands: (index, strand, d, ends = _dev_ends). With the area model
        (criteria.dev_area_model) sum A min(1, f_dev/fpu), f_dev the ACI 25.4.8.3 ramp to fpu that the flexure
        analyses use (_dev_stress: fse_dev d/lt up to the transfer length, then rising to fpu at ld; debonded strands: both
        lengths x debond_dev_multiplier), over every bonded strand whatever its strain; else the strands' whole
        area. Eriksson's Strength.Flexure.Ap in sagging and in hogging alike (README 19): its Fps is the strand
        force over this area."""
        if not self.c.dev_area_model:
            return sum(s.area for _, s, _, _ in strands)
        fpu = self.dt.strand_steel.fpu
        a = 0.0
        for i, s, _, ends in strands:
            a += s.area * min(1.0, self._dev_stress(s, fse_dev[i], lt[i], ends, fpu) / fpu)
        return a

    def _dev_ends(self, s, x):
        """Distances (in) from x to where the strand's bond begins toward the member's start and toward its
        end (x - ds, L - x - de): the development lengths _dev_stress measures from."""
        return (x - s.debond_start, self.L - x - s.debond_end)

    def _dev_stress(self, s, fd, lt_i, ends, fref):
        """Strand stress f_dev available from development (ACI 25.4.8.3) at a section whose distances from
        where the strand's bond begins toward the two ends are ends = (from the start side, from the end side)
        (_dev_ends): fd d / lt up to the transfer length lt, then rising linearly to fref at the development
        length ld = (fd / 3000 + (fref - fd) / 1000) db x strand_dev_multiplier, fref beyond (lt x the
        multiplier too with strand_dev_scope = "lt_ld"; a debonded strand: lt x debond_dev_multiplier and ld x
        debond_dev_multiplier instead, ACI 25.4.8.1(b)). fref = fpu
        with the area model (Eriksson), else the strand's strain-compatible fps. The one development ramp of
        the flexure analyses (_strand_developed) and of the developed area (_developed_area).
        criteria.debond_dev_ends: "strand" (default) = a strand debonded at either end takes the doubled
        lengths, from its nearer bonded end; "end" (Eriksson Beam, .ebf imports; README item 41) = only an end
        where the strand is debonded doubles them - from a bonded member end it develops as a fully bonded
        strand - and the strand's stress is the lesser of its two ends' ramps."""
        if getattr(self.c, "debond_dev_ends", "strand") == "end":
            return min(self._dev_ramp(s, fd, lt_i, d, deb > 0, fref)
                       for d, deb in zip(ends, (s.debond_start, s.debond_end)))
        return self._dev_ramp(s, fd, lt_i, min(ends), s.debond_start > 0 or s.debond_end > 0, fref)

    def _live_stress(self, x, M):
        """Concrete stress at the prestress centroid at x (fpj force centroid, as the losses) of a moment M on
        the section that carries the superimposed loads: the composite section with a topping, else the
        precast (biaxial where the section is unsymmetric) - the f_cds of losses_at for a composite moment."""
        _, ycg = self.strand_force(x, self.fpj_i, self._lt_ref)
        nc, cp = self.section_at(x)
        u = getattr(nc, "u", None)
        if u is not None and not self.has_topping:
            xcg = self.strand_xcg(x, self._lt_ref)
            return u.sigma(0.0, xcg, ycg, M, [(xcg, ycg)])[0]
        if self.has_topping:
            return M * (cp.yb - ycg) / cp.I
        return M * (nc.yb - ycg) / nc.I

    def _regain_cases(self, combo=None):
        """Load cases of the live-load regain (criteria.losses.live_regain, Eriksson's IncludeLiveLoadRegain;
        README item 42) in a combination, each at full value whatever its factor: the gravity live loads L, Lr, S
        it holds and the roof live load R in every combination (Eriksson's LR of its 1.0D and 1.4D is that of R
        alone; probed on one design with L and R). combo None: all of them (the largest gain)."""
        if not getattr(self.c.losses, "live_regain", False) or self.c.losses.method.upper() == "MANUAL":
            return ()
        ks = [k for k in ("L", "Lr", "S") if k in self.live_cases
              and (combo is None or self.combo_factor(combo, k))]
        if "R" in self.live_cases:
            ks.append("R")
        return tuple(ks)

    def _regain_i(self, x, M):
        """Per-strand stress gain (psi) of the live-load regain at x for the live moment M: n f_cl, n = Eps / Ec,
        f_cl at the prestress centroid (_live_stress; Eriksson's LR = -n f_cl). With mixed pulls and the
        proportional split the gain, a negative loss, is shared as the losses are: x each strand's pull over
        the mean pull at x (_mean_pull)."""
        g = self.Eps / self.Ec * self._live_stress(x, M)
        if self._proportional_pulls():
            fref = self._mean_pull(x) * self.dt.strand_steel.fpu
            return [g * f / fref for f in self.fpj_i]
        return [g] * len(self.dt.strands)

    def _regain_states(self, ps, combo, VM):
        """The in-place prestress states of a combination with the live-load regain (_regain_cases): each
        strand's fse + its gain (_regain_i), P and its centroid recomputed, the losses with LR = -n f_cl and TL
        less it. ps itself without regain."""
        ks = self._regain_cases(combo)
        if not ks:
            return ps
        out = []
        A = self.dt.aps
        for i, st in enumerate(ps):
            x = st["x"]
            M = sum(VM[k][i][1] for k in ks if k in VM)
            if abs(M) < 1e-9:
                out.append(st)
                continue
            gi = self._regain_i(x, M)
            fse_i = [max(f + g, 0.0) for f, g in zip(st["fse_i"], gi)]
            P, ycg = self.strand_force(x, fse_i, st["lt"])
            # the loss reported: LR = -n f_cl, a negative loss in TL (shared by pull as TL is)
            g = self.Eps / self.Ec * self._live_stress(x, M)
            lo = dict(st["losses"], LR=-g, TL=st["losses"]["TL"] - g,
                      TL_i=[a - b for a, b in zip(st["losses"]["TL_i"], gi)])
            if "ratio" in lo:   # the reported loss ratio (mixed pulls) with the regain, as Eriksson's TL
                lo["ratio"] = lo["TL"] / (self._mean_pull(x) * self.dt.strand_steel.fpu)
            out.append(dict(st, fse_i=fse_i, fse=sum(s.area * f for s, f in zip(self.dt.strands, fse_i)) / A,
                            P=P, ycg=ycg, losses=lo))
        return out

    def _dev_ramp(self, s, fd, lt_i, d, doubled, fref):
        """The ACI 25.4.8.3 ramp at d from where the bond begins (_dev_stress); doubled: lt and ld x
        debond_dev_multiplier (ACI 25.4.8.1(b)), else ld x strand_dev_multiplier (and lt too with
        strand_dev_scope = "lt_ld": _lt_bonded_multiplier)."""
        mult = self.c.debond_dev_multiplier if doubled else self.c.strand_dev_multiplier
        lt_s = lt_i * (self.c.debond_dev_multiplier if doubled else self._lt_bonded_multiplier())
        ld = mult * (fd / 3000.0 + max(fref - fd, 0.0) / 1000.0) * s.diameter
        if d < lt_s:
            return fd * d / lt_s
        if d < ld:
            return fd + (fref - fd) * (d - lt_s) / max(ld - lt_s, 1e-9)
        return fref

    def flexural_capacity_negative(self, x, fse_x, lt, fse_dev=None):
        """Hogging phi*Mn (returned negative, lb-in): 0.85 f'c block from the bottom of the precast,
        bonded bars and the (prestrained) strands as tension steel by strain compatibility -- as Eriksson
        over interior supports and overhangs. The topping, on the tension side, is ignored."""
        dt = self.dt
        sp = dt.strand_steel
        fse_x = self._each(fse_x)
        lt = self._each(lt)
        fse_dev = fse_x if fse_dev is None else self._each(fse_dev)
        fc = dt.concrete.fc
        b1 = beta1(fc)
        y0 = self.geom.ymin
        strands = [(i, s, s.y_at(x) - y0, self._dev_ends(s, x)) for i, s in enumerate(dt.strands) if self.present(s, x)]
        strands = [t for t in strands if min(t[3]) > 0 and fse_x[t[0]] > 0]
        # (bar, depth from the bottom, developed fraction in tension, in compression: README 37)
        bars = [(b, b.y - y0, self.bar_developed(b, x, fc), self.bar_developed(b, x, fc, compression=True))
                for i in self.bars_at(x) for b in (dt.bars[i],) if b.use_for_flexure]
        if not strands and not bars:
            return 0.0, {"Mn": 0.0, "c": 0.0, "phi": self.c.phi_flexure, "dp": 0.0}
        H = self.H - y0
        displaced = getattr(self.c, "comp_zone_steel", "none") == "eriksson"

        def state(c):
            T = Tm = Tphi = Wphi = Te = Tme = 0.0
            for i, s, d, ends in strands:
                eps = fse_x[i] / sp.Eps + self.c.ecu * (d - c) / c
                f, ph, fps, wv, frac = self._strand_developed(s, fse_x[i], fse_dev[i], lt[i], ends, eps)
                T += s.area * f
                Tm += s.area * f * d
                Tphi += s.area * wv * ph
                Wphi += s.area * wv
                fe = f   # README 19: concrete stress at a strand inside the compression zone (Eriksson)
                if displaced and d < c and frac > 0:
                    fe = f - frac * self._displaced_stress(y0 + d, self.c.ecu * (c - d) / c, hogging=True)
                Te += s.area * fe
                Tme += s.area * fe * d
            F = Fm = 0.0
            for b, d, kt, kc in bars:
                k = kc if d < c else kt
                st = self.bar_steel(b)
                fb = max(-st.fy, min(st.fy, st.Es * self.c.ecu * (d - c) / c))
                if displaced and d < c:
                    fb -= math.copysign(self._displaced_stress(y0 + d, self.c.ecu * (c - d) / c, hogging=True), fb)
                F += b.area * k * fb
                Fm += b.area * k * fb * d
            ar, q = self.geom.band(y0, y0 + min(b1 * c, H))
            C = 0.85 * fc * ar
            return T, Tm, (Tphi / Wphi if Wphi else self.c.phi_flexure), F, Fm, C, (q / ar - y0 if ar else 0.0), Te, Tme

        lo, hi = 1e-4, H / b1
        for _ in range(80):
            c = (lo + hi) / 2
            T, Tm, phi, F, Fm, C, _, Te, Tme = state(c)
            if C > Te + F:
                hi = c
            else:
                lo = c
        c = (lo + hi) / 2
        T, Tm, phi, F, Fm, C, yc, Te, Tme = state(c)
        Mn = Tme + Fm - (Te + F) * yc
        tb = [(b.area * k * min(self.bar_steel(b).fy, self.bar_steel(b).Es * self.c.ecu * (d - c) / c), d)
              for b, d, k, _ in bars if d > c]
        Ft = sum(f for f, _ in tb)
        d_t = (Tm + sum(f * d for f, d in tb)) / (T + Ft) if T + Ft else 0.0
        eps_t = self.c.ecu * (max([d for _, _, d, _ in strands] + [d for b, d, _, _ in bars]) - c) / c
        phi = self._phi_transition(phi, eps_t)
        # strand stress at the hogging capacity (README 19): T / Aps of the strands present, and T over the
        # developed area (Eriksson's Fps and Ap in hogging)
        aps = sum(s.area for _, s, _, _ in strands)
        ap_dev = self._developed_area(strands, fse_dev, lt)
        return -phi * Mn, {"Mn": -Mn, "c": c, "phi": phi, "dp": Tm / T if T else 0.0, "d_tension": d_t, "T": T,
                           "fps": T / aps if aps else 0.0, "Ap_dev": ap_dev, "fps_dev": T / ap_dev if ap_dev > 0 else 0.0,
                           "As": sum(b.area * k for b, d, k, _ in bars if d > c),
                           "As_comp": sum(b.area * k for b, d, _, k in bars if d <= c)}

    def _strand_developed(self, s, fl, fd, lt_i, ends, eps):
        """(developed stress, phi, fps, phi weight per unit area, developed fraction of the area) of one
        strand at strain eps (ACI 25.4.8.3, 21.2.3; ends = _dev_ends). The phi weight is the developed stress (force
        weighting) or, with phi_dev_weight = "area" and the area model, the development stress f_dev
        (weighting by the developed area A f_dev/fpu). The developed fraction (f / fps; with the area model
        f_dev/fpu also for a strand at no stress, Eriksson's curve under a net compressive strain) is the
        share of the strand's area that displaces concrete in the compression zone (comp_zone_steel)."""
        sp = self.dt.strand_steel
        fps = min(strand_stress(eps, sp.fpu, sp.Eps, self._curve), sp.fpu)
        fref = sp.fpu if self.c.dev_area_model else fps
        f = self._dev_stress(s, fd, lt_i, ends, fref)
        w = None
        frac = 0.0
        if self.c.dev_area_model:   # Eriksson: area A f_dev/fpu at the strain-compatible stress
            t = (f - fl) / (fref - fl) if fref > fl else 1.0
            if getattr(self.c, "phi_dev_weight", "force") == "area":
                w = f
            if fps == 0:
                frac = min(1.0, f / fref)
            f = min(fps * min(1.0, f / fref), fps)
        else:
            f = min(f, fps)
            t = (f - fl) / (fps - fl) if fps > fl else 1.0
        if fps > 0:
            frac = f / fps
        phi_t = self.c.phi_flexure
        return f, 0.75 + (phi_t - 0.75) * min(1.0, max(0.0, t)), fps, (f if w is None else w), frac

    def _flexure_biaxial(self, x, fse_x, lt, fse_dev):
        """Nominal strength of a laterally unrestrained unsymmetric section under vertical load:
        the neutral axis is inclined until the compression and tension resultants lie on the same
        vertical line (no lateral moment). Whitney block clipped from the actual polygon."""
        dt = self.dt
        geom = self.geom
        fc = dt.concrete.fc
        b1 = beta1(fc)
        strands = []
        for i, s in enumerate(dt.strands):
            if not self.present(s, x):
                continue
            ends = self._dev_ends(s, x)
            if min(ends) > 0 and fse_x[i] > 0:
                strands.append((i, s, ends))
        if not strands:
            return 0.0, {"fps": 0.0, "c": 0.0, "phi": self.c.phi_flexure, "dp": 0.0, "Mn": 0.0}
        verts = [p for poly in geom.solids for p in poly]
        displaced = getattr(self.c, "comp_zone_steel", "none") == "eriksson"

        def solve(theta):
            nx, ny = -math.sin(theta), math.cos(theta)       # unit normal toward compression
            smax = max(nx * p[0] + ny * p[1] for p in verts)

            def state(c):
                a = b1 * c
                C = Cx = Cy = 0.0
                for poly, sign in [(p, 1.0) for p in geom.solids] + [(p, -1.0) for p in geom.voids]:
                    ar, xc_, yc_ = shp.halfplane(poly, nx, ny, smax - a)
                    C += sign * 0.85 * fc * ar
                    Cx += sign * 0.85 * fc * ar * xc_
                    Cy += sign * 0.85 * fc * ar * yc_
                T = Tx = Ty = Tphi = Wphi = Tu = 0.0
                fps_max = 0.0
                for i, s, ends in strands:
                    sy = s.y_at(x)
                    d = smax - (nx * s.x + ny * sy)
                    eps = fse_x[i] / dt.strand_steel.Eps + self.c.ecu * (d - c) / c
                    f, ph, fps, wv, frac = self._strand_developed(s, fse_x[i], fse_dev[i], lt[i], ends, eps)
                    Tu += s.area * f                      # strand force as reported (fps)
                    if displaced and d < c and frac > 0:  # README 19: equilibrium force of the strand
                        f -= frac * self._displaced_stress(sy, self.c.ecu * (c - d) / c)
                    T += s.area * f
                    Tx += s.area * f * s.x
                    Ty += s.area * f * sy
                    Tphi += s.area * wv * ph
                    Wphi += s.area * wv
                    fps_max = max(fps_max, fps)
                return C, Cx, Cy, T, Tx, Ty, (Tphi / Wphi if Wphi else self.c.phi_flexure), fps_max, Tu

            lo, hi = 1e-4, 2 * geom.H / b1
            for _ in range(60):
                c = (lo + hi) / 2
                C, *_ = state(c)
                T = state(c)[3]
                if C > T:
                    hi = c
                else:
                    lo = c
            c = (lo + hi) / 2
            C, Cx, Cy, T, Tx, Ty, phi_d, fps_max, Tu = state(c)
            xC = Cx / C if C else 0.0
            xT = Tx / T if T else 0.0
            return xC - xT, c, C, Cy / C if C else 0.0, T, Ty / T if T else 0.0, phi_d, fps_max, Tu

        # find the inclination with collinear resultants (bisection on the lateral offset)
        a, b = -1.2, 1.2
        ga = solve(a)[0]
        best = None
        for _ in range(50):
            m = (a + b) / 2
            r = solve(m)
            best = r
            if abs(r[0]) < 1e-4:
                break
            if (r[0] > 0) == (ga > 0):
                a, ga = m, r[0]
            else:
                b = m
        g, c, C, yC, T, yT, phi, fps_max, Tu = best
        Mn = T * (yC - yT)
        # depths measured normal to the inclined neutral axis (used for shear d)
        nx, ny = -math.sin(m), math.cos(m)
        s_all = [nx * p[0] + ny * p[1] for p in verts]
        xT = sum(dt.strands[i].x * dt.strands[i].area for i, _, _ in strands) / sum(dt.strands[i].area for i, _, _ in strands)
        dp = max(s_all) - (nx * xT + ny * yT)
        aps = sum(dt.strands[i].area for i, _, _ in strands)
        ap_dev = self._developed_area([(i, s, 0.0, ends) for i, s, ends in strands], fse_dev, lt)
        return phi * Mn, {"Mn": Mn, "fps": Tu / aps, "fps_max": fps_max, "c": c, "a": beta1(fc) * c, "phi": phi, "dp": dp, "T": Tu,
                          "Ap_dev": ap_dev, "fps_dev": Tu / ap_dev if ap_dev > 0 else 0.0,
                          "h": max(s_all) - min(s_all), "theta": m}

    # ------------------------------------------------------------ in-place analysis

    def inplace(self):
        dt = self.dt
        c = self.c
        beam = self.beam_for("inplace")
        ps_rel = self.prestress_state("transfer", self.beam_for("transfer"))
        ps = self.prestress_state("inplace", beam)
        self._ps_inplace = ps
        con = dt.concrete
        fc = con.fc
        lam = con.lightweight_lambda
        sqfc = math.sqrt(fc)
        cases = ("SW", "Dt", "Dnc", "Dc") + self.live_cases
        loads = {k: self.case_loading(k) for k in cases}
        if dt.roof_as_live:
            pass
        VM = {k: [beam.VM(loads[k], r * self.L, self._side(r * self.L)) for r in self.xr] for k in cases}
        nc_cases = ("SW", "Dt", "Dnc")

        res = StageResult("inplace", [])
        # ---- service combinations
        self._ps_service = {}
        for combo in self.combos("service"):
            rows = []
            psc = self._regain_states(ps, combo, VM)   # live-load regain (README item 42), else ps
            self._ps_service[combo.label] = psc
            for i, r in enumerate(self.xr):
                st = psc[i]
                f = lambda k: self.combo_factor(combo, k)
                Mnc = sum(f(k) * VM[k][i][1] for k in nc_cases)
                Mc = sum(f(k) * VM[k][i][1] for k in ("Dc",) + self.live_cases)
                Msc = sum(f(k) * VM[k][i][1] for k in self.sustained)
                V = sum(f(k) * VM[k][i][0] for k in cases)
                fb, ft, ftt = self.stresses(st["x"], st["P"], st["ycg"], Mnc, Mc, True)
                fbs, fts, ftts = self.stresses(st["x"], st["P"], st["ycg"], Mnc, Msc, True)
                rows.append({"x": st["x"], "xr": r, "M": Mnc + Mc, "M_nc": Mnc, "V": V, "P": st["P"], "fse": st["fse"],
                             **{"loss_" + k: v for k, v in st["losses"].items()},
                             "f_bot": fb, "f_top": ft, "f_top_topping": ftt, "f_bot_sustained": fbs,
                             "tension": max(0.0, fb, ft), "tension_bottom": max(0.0, fb),
                             "comp_total": max(0.0, -ft, -fb),
                             "comp_sustained": max(0.0, -fts, -fbs),
                             "topping_comp_total": max(0.0, -ftt), "topping_comp_sustained": max(0.0, -ftts),
                             # tension at the top of the topping (a hogging composite moment; README 33)
                             "topping_tension": max(0.0, ftt)})
            res.combos[combo.label] = rows
        # ---- strength combinations (torsion: torque diagram from eccentric loads, both ends restrained;
        # torque on an overhang beyond a bearing goes to that bearing in full, as Eriksson)
        torques = {k: self.case_torque(k) for k in cases}
        TQ = {k: [beam.torque(torques[k], r * self.L, self._side(r * self.L)) for r in self.xr]
              for k in cases if torques[k].segments or torques[k].points}
        strength = {}
        for combo in self.combos("strength"):
            rows = []
            for i, r in enumerate(self.xr):
                f = lambda k: self.combo_factor(combo, k)
                Mu = sum(f(k) * VM[k][i][1] for k in cases)
                Vu = sum(f(k) * VM[k][i][0] for k in cases)
                Tu = sum(f(k) * TQ[k][i] for k in TQ)
                # shear from the loads applied to the composite section (horizontal-shear demand option)
                Vu_c = sum(f(k) * VM[k][i][0] for k in cases if k not in nc_cases)
                rows.append({"x": ps[i]["x"], "xr": r, "Mu": Mu, "Vu": Vu, "Tu": Tu, "Vu_comp": Vu_c,
                             "Md": sum(VM[k][i][1] for k in self.dead_cases),
                             "Vd": sum(VM[k][i][0] for k in self.dead_cases)})
            strength[combo.label] = rows
        # ---- capacities per point (flexure, shear, horizontal shear, cracking)
        # live-load regain (README item 42): each strength combination's capacities with its own gain (one set per
        # distinct set of regain cases); the capacity reported (res.capacity) is the first combination's, as
        # Eriksson's. Without regain one set, from ps itself
        strength_combos = self.combos("strength")
        self._ps_strength = {cb.label: self._regain_states(ps, cb, VM) for cb in strength_combos}
        first_moment = next(iter(strength.values()))

        def capacities(pss):
            fse_mid = pss[min(range(len(self.xr)), key=lambda j: abs(self.xr[j] - 0.5))]["fse_i"]
            # the development ramp (ACI 25.4.8.3: fse d / lt, then to fpu at ld) runs on the midspan fse with the
            # stage's lt. With lt_iteration = "eriksson" it is the midspan fse that lt was computed from
            # (Eriksson's second pass, fse_lt = 3000 lt / db), not the stage's final midspan fse, which the
            # second lt moves (README item 34); at the fixed point the two are the same
            if getattr(c, "lt_iteration", "fixed_point") == "eriksson":
                fse_mid = pss[0]["fse_lt"]
            rows_ = []
            for i, r in enumerate(self.xr):
                st = pss[i]
                x = st["x"]
                phiMn, fl = self.flexural_capacity(x, st["fse_i"], st["lt"], fse_mid)
                row = {"phiMn": phiMn, "phiMn_pos": phiMn, **{"flex_" + k: v for k, v in fl.items()}}
                # hogging (over interior supports, overhangs, applied moments): negative capacity
                if any(rr[i]["Mu"] < -1e-6 for rr in strength.values()):
                    phiMn_n, fn = self.flexural_capacity_negative(x, st["fse_i"], st["lt"], fse_mid)
                    row.update({"phiMn_neg": phiMn_n, **{"neg_" + k: v for k, v in fn.items()}})
                    # reported capacity follows the sign of the first combination's moment, as Eriksson
                    if first_moment[i]["Mu"] < 0:
                        row["phiMn"] = phiMn_n
                rows_.append(row)
            return rows_

        by_key = {}
        self._cap_strength = {}
        for cb in strength_combos:
            key = self._regain_cases(cb)
            if key not in by_key:
                by_key[key] = capacities(self._ps_strength[cb.label])
            self._cap_strength[cb.label] = by_key[key]
        cap = (self._cap_strength[strength_combos[0].label] if strength_combos
               else capacities(self._regain_states(ps, None, VM)))
        res.capacity = cap
        res.strength = strength
        self._shear_checks(res, ps, VM, beam)
        self._service_summary(res)
        self._crack_control(res, ps)
        self._strength_summary(res)
        res.deflection = self.inplace_deflections(beam, ps, ps_rel, loads)
        self._deflection_summary(res)
        return res

    def _shear_checks(self, res, ps, VM, beam):
        dt = self.dt
        c = self.c
        fc = dt.concrete.fc
        lam = dt.concrete.lightweight_lambda
        sqfc = math.sqrt(fc)
        h = self.H
        t_top = self.Hc - self.H if self.has_topping else 0.0
        bv = self.interface_width()
        # steel grades (README item 43): fyt in Vs, Av and the torsion ties (At/s, the minimum closed ties), fyl in
        # the torsion longitudinal steel Al (ACI 22.7.6.1 / 22.7.5.1; Zia-Hsu's 400 x/fy and 50 bw/fy; the slender
        # spandrel's Al = Asv/s L fyt/fyl), as Eriksson's FyTransverse / FyLongitudinal
        fyt, fyl = self.shear_steel_fy()
        pre_cache = {}

        def pre_ok(i, st):
            """ACI's prestressed member at station i (22.7.6.1.2 theta = 37.5 deg, 9.6.3.3 Av,min (c)): Aps fse
            >= 0.4 (Aps fpu + As fy), with the strands bonded at x and the flexural-tension bars (lower half;
            ACI's As) present at x, whole area however little developed, at the bars' own fy (Eriksson: #9 bars
            from 2 in counted at 2.05 in, not at 1.95 in; 37.5 deg with fy 40, 45 with 60 and 75; README 43)."""
            if i not in pre_cache:
                x_ = st["x"]
                lts_ = self._each(st["lt"])
                aps_ = sum(s_.area for s_, l_ in zip(dt.strands, lts_) if self.bond_fraction(s_, x_, l_) > 0)
                As_ = sum(b.area for b in dt.bars if b.kind == "rebar" and b.y < self.H / 2
                          and b.start - 1e-9 <= x_ <= b.end + 1e-9)
                pre_cache[i] = aps_ * st["fse"] >= 0.4 * (aps_ * dt.strand_steel.fpu + As_ * dt.rebar_steel.fy)
            return pre_cache[i]
        xxy, cores = self.torsion_section()
        if c.torsion_xxy is not None:      # Eriksson XXYCalculationMethod = UserDefined
            xxy = c.torsion_xxy
        hs_ctx = {label: self._hs_context(res, rows) for label, rows in res.strength.items()} if self.has_topping else {}
        # Av,min for horizontal shear uses the mean web width over the precast height (Eriksson's Bw)
        hgt = self.H - self.geom.ymin
        bw_hs = self.geom.shear_area_above(hgt) / hgt
        for label, rows in res.strength.items():
            psc = getattr(self, "_ps_strength", {}).get(label, ps)   # live-load regain (README item 42)
            capl = getattr(self, "_cap_strength", {}).get(label, res.capacity)
            for i, row in enumerate(rows):
                st = psc[i]
                x = st["x"]
                nc, cp = self.section_at(x)
                # d: depth of the developed strand force below the top of the precast, >= 0.8h (ACI 22.5.2.1)
                hog = row["Mu"] < -1e-6 and "neg_d_tension" in capl[i]
                if hog:   # tension steel near the top, compression face at the bottom of the precast
                    dp = capl[i]["neg_d_tension"]
                    if c.shear_d_hogging == "eriksson" and self.has_topping:
                        # Eriksson's hogging-zone shear d of a topped member: h + the tension-steel depth from
                        # the compression face (46.4 in on a 40 in inverted tee) -- larger than h, so not
                        # conservative. It takes the depth below the top of the precast as the depth from the
                        # compression face less that of the precast top, which in hogging lies h the other
                        # way. An untopped member keeps max(depth, 0.8h) (README item 5)
                        dp = h + dp
                else:
                    dp_force = capl[i].get("flex_d_tension", capl[i].get("flex_dp", 0.0))
                    dp = dp_force - t_top if dp_force else 0.0
                d = max(dp, 0.8 * h)
                # bw d: the web area within d of the compression face (the bottom in hogging; Eriksson's BwD
                # on a hogging double-tee stem, which narrows to the bottom)
                bwd = self.geom.shear_area_below(d) if hog else self.geom.shear_area_above(d)
                bw = bwd / d
                P, ycgP = st["P"], st["ycg"]
                e = nc.yb - ycgP if P else 0.0
                # Vcw (ACI 22.5.8.3.2): fpc at the centroid of the composite section, from prestress and
                # the moments resisted by the precast alone
                Mnc_d = sum(VM[k][i][1] for k in ("SW", "Dt", "Dnc"))
                if self.has_topping:
                    yc = cp.yb - nc.yb
                    fpc = P / nc.A - P * e * yc / nc.I + Mnc_d * yc / nc.I
                else:
                    fpc = P / nc.A
                # + Vp, the vertical component of draped prestress, where it opposes the shear (at a drape
                # point the segment just right of x, or Eriksson's by the station's fraction, README 35);
                # criteria.vp_sign = "magnitude" (.ebf imports): Eriksson's |net Vp| whichever way it acts (README 36)
                Vp_net = self.vertical_prestress(x, st["fse_i"], st["lt"], self._side(x), xr=row["xr"])
                Vp = max(0.0, Vp_net if row["Vu"] >= 0 else -Vp_net)
                if getattr(c, "vp_sign", "oppose") == "magnitude":
                    if abs(Vp_net) > Vp + 0.5:
                        row["Vp_magnitude_gain"] = abs(Vp_net) - Vp
                    Vp = abs(Vp_net)
                Vcw = (3.5 * lam * sqfc + 0.3 * fpc) * bwd + Vp
                # Vci (ACI 22.5.8.3.1)
                Vu, Mu = abs(row["Vu"]), abs(row["Mu"])
                Vd, Md = abs(row["Vd"]), abs(row["Md"])
                Vi, Mmax = max(Vu - Vd, 0.0), max(Mu - Md, 0.0)
                fpe = P / nc.A + P * e / nc.Sb
                Mc_d = sum(VM[k][i][1] for k in self.sustained)
                Sbc = cp.Sb
                fd = Mnc_d / nc.Sb + Mc_d / Sbc
                Mcre = Sbc * (6 * lam * sqfc + fpe - fd)
                # Eriksson keeps the bottom-fibre Mcre (signed dead-load stresses) under hogging too;
                # the conservative option cracks the top fibre, which is in tension there
                if c.shear_d_hogging == "eriksson" and row["Md"] < 0:
                    # Eriksson under a negative dead-load moment: Mcre = (Mcre + Md) - |Md|, i.e. 2 |Md|
                    # below the bottom-fibre value (matched point by point on the 60 ft cantilever tee)
                    Mcre += 2.0 * row["Md"]
                if hog and c.shear_d_hogging != "eriksson":
                    Stc = cp.I / (self.Hc - cp.yb)
                    fpe_t = P / nc.A - P * e / nc.St          # prestress compression at the top (+)
                    fd_t = -Mnc_d / nc.St - Mc_d / Stc        # dead-load tension at the top (+)
                    Mcre = Stc * (6 * lam * sqfc + fpe_t - fd_t)
                u = getattr(nc, "u", None)
                vertex = u is not None and not self.has_topping and P
                if vertex:
                    # moment beyond the dead-load state that cracks the most tensile vertex at 6 sqrt(f'c)
                    xcg = self.strand_xcg(x, st["lt"])
                    s0 = u.sigma(P, xcg, ycgP, Mnc_d + Mc_d)
                    s1 = u.sigma(P, xcg, ycgP, Mnc_d + Mc_d + 1.0)
                    cands = [(6 * lam * sqfc - a) / (b - a) for a, b in zip(s0, s1) if b - a > 1e-15]
                    Mcre = min(cands) if cands else Mcre
                Mcre_aci = Mcre
                if c.vci_mcre == "eriksson" and not (hog and c.shear_d_hogging != "eriksson"):
                    # Eriksson Beam: Mcre = |Mcr - |Md||, Mcr the total moment at which the bottom fibre
                    # reaches 6 lam sqrt(f'c). On a topped member the staged Mcr is the precast's own
                    # S_b (6 lam sqrt(f'c) + fpe) once the non-composite dead load alone reaches it (the
                    # composite formula would then fall below it). Where the dead load alone cracks the
                    # bottom fibre ACI's Mcre is negative; Eriksson takes the magnitude (not conservative)
                    if self.has_topping and not vertex:
                        Mcre = max(Mcre, nc.Sb * (6 * lam * sqfc + fpe) - abs(row["Md"]))
                    Mcre = abs(Mcre)
                Vci_min = 1.7 * lam * sqfc * bwd
                # below the dead-load moment (0.9D combinations, |Mu| < |Md|) Eriksson takes the magnitudes
                # |Vi| / |Mmax|: Vi and Mmax both negative give the dead load's own ratio; with Vu above Vd
                # (wind near midspan, cantilever patterns) the ratio is still |Vi| / |Mmax| (matched on "DT
                # 60ft cantilever pattern" and an L-beam probe; it was unbounded before)
                Vi_s, Mmax_s = Vu - Vd, Mu - Md

                # |Mu| above |Md| with |Vu| below |Vd| (Vi < 0): ACI's Vi is taken as 0; Eriksson takes the
                # magnitude Vi = | |Vu| - |Vd| | here too (Vu, Vd above are already magnitudes; criteria.vci_vi
                # = "eriksson", .ebf imports; README items 9 and 12)
                vi_pos = abs(Vi_s) if c.vci_vi == "eriksson" else Vi

                def vci_of(mcre):
                    if Mmax > 1e-6:
                        v = 0.6 * lam * sqfc * bwd + Vd + vi_pos * mcre / Mmax
                    elif Mmax_s < -1e-6:
                        v = 0.6 * lam * sqfc * bwd + Vd + abs(Vi_s) * mcre / abs(Mmax_s)
                    else:
                        v = float("inf")
                    return max(v, Vci_min)
                Vci = vci_of(Mcre)
                if vi_pos != Vi and Mmax > 1e-6:
                    # Eriksson's Vi rule changed Vci here: ACI's Vi = 0 gives 0.6 lam sqrt(f'c) bw d + Vd
                    # (same Mcre; reported in the strength messages, the Vc increase before any torsion
                    # reduction)
                    Vci_vi0 = max(0.6 * lam * sqfc * bwd + Vd + Vi * Mcre / Mmax, Vci_min)
                    if Vci - Vci_vi0 > 1e-9 * max(abs(Vci_vi0), 1.0):
                        row.update({"Vci_vi_aci": Vci_vi0,
                                    "Vc_increase_eriksson_vi": min(Vci, Vcw) - min(Vci_vi0, Vcw)})
                if Mcre != Mcre_aci:
                    Vci_aci = vci_of(Mcre_aci)
                    if abs(Vci - Vci_aci) > 1e-9 * max(abs(Vci_aci), 1.0):
                        # Eriksson's Mcre rule changed Vci here (reported in the strength messages; the Vc
                        # increase before any torsion reduction)
                        # the value it replaced: ACI's bottom-fibre Mcre, or under a negative dead-load
                        # moment with criteria.shear_d_hogging = "eriksson" that option's Mcre (2 |Md| lower)
                        row.update({"Mcre_aci": Mcre_aci, "Vci_aci": Vci_aci,
                                    "Mcre_base": ("shear_d_hogging" if c.shear_d_hogging == "eriksson"
                                                  and row["Md"] < 0 else "aci"),
                                    "Vc_increase_eriksson_mcre": min(Vci, Vcw) - min(Vci_aci, Vcw)})
                Vc = min(Vci, Vcw)
                # torsion (PCI Design Handbook, Zia-Hsu): shear and torsion capacities interact when
                # Tu exceeds the threshold phi 0.5 lam sqrt(f'c) gamma sum(x^2 y)
                Tu = abs(row.get("Tu", 0.0))
                gamma = math.sqrt(max(0.0, 1 + 10 * (P / cp.A) / fc))  # fpc on the (composite) section, as Eriksson
                Tc_p = 0.8 * lam * sqfc * xxy * (2.5 * gamma - 1.5)
                Tmin = c.phi_shear * 0.5 * lam * sqfc * gamma * xxy
                Tc = 0.0
                at_s = al = 0.0
                if c.torsion_method == "Slender":
                    # PCI 8th ed. slender spandrel (Lucier et al.): no closed ties, the torque is carried by
                    # out-of-plane bending of the web. Fitted to Eriksson's SlenderSpandrel results:
                    # inner-face vertical steel Asv/s = Tu / (phi fy Dw k L) and longitudinal Al = Asv/s L,
                    # Dw = web width - cover; end region (closer than h to a bearing pad): k = 2.4, L = h -
                    # support location (h when the top tieback sits above 2h/3); beyond: k = 2.76, L = h (a
                    # point changing region with L = h in both changes At/s and Al by 2.76 / 2.4 = 1.15).
                    Tmin = Tc_p = 0.0
                    x1 = cores[0][0] if cores else 1.0
                    Dw = x1 + c.torsion_cover
                    loc, s_t = c.torsion_support_location, c.torsion_support_spacing
                    # end region: closer than h to the inner edge of a bearing pad (bearing location, the
                    # pad centre, + half that bearing's own pad length; Eriksson, probed on 24 to 40 ft
                    # spandrels, bearings set back 0 to 40 in, unequal pads)
                    lb2 = dt.bearing_length / 2
                    eri = getattr(c, "slender_flexure_region", "none") == "eriksson"
                    if eri:
                        # Eriksson (.ebf imports, README item 10): each bearing's location from the left end
                        # (L - its distance from the right end) as a fraction xb/L, the distance
                        # |x/L - xb/L| L - Lb/2 from the pad's edge on the point's side, compared strictly
                        # with h. In this float form it decides every point exactly h (and 3h) from a pad
                        # edge; the magnitude puts an overhang more than h past its pad's outer edge
                        # outside the end region (not conservative)
                        rb_s, rb_e = dt.bearing_start / self.L, (self.L - dt.bearing_end) / self.L
                        d_start = abs(row["xr"] - rb_s) * self.L - lb2
                        d_end = abs(rb_e - row["xr"]) * self.L - dt.bearing_length_at_end / 2
                    else:
                        # default: signed distances past the pads' inner edges (an overhang is end region)
                        d_start = x - (dt.bearing_start + lb2)
                        d_end = (1 - row["xr"]) * self.L - dt.bearing_end - dt.bearing_length_at_end / 2
                    if d_start < h or d_end < h:
                        L_t = h if loc + s_t > 2 * h / 3 + 1e-9 else h - loc
                        k_t, region = 2.4, "end"
                    else:
                        L_t, k_t, region = h, 2.76, "transition"
                    # criteria.slender_flexure_region = "eriksson" (.ebf imports): Eriksson's flexure region, 3h
                    # or more from the inner edges of both bearing pads, designs no torsion steel
                    # (TorsionDesignRequired False, Ati = Al = 0; README item 10), with the same distances
                    flex = eri and d_start >= 3 * h and d_end >= 3 * h
                    if flex:
                        region = "flexure"
                    at_s = 0.0 if flex else Tu / (c.phi_shear * fyt * Dw * k_t * L_t)
                    # the longitudinal steel balances the ties' force: Al fyl = Asv/s L fyt (Eriksson, probed with
                    # rebar fy 40 / 60 / 75 and transverse fy 40 / 60 / 75; README item 43)
                    al = at_s * L_t * fyt / fyl
                    # maximum torque (Eriksson TuMax, exact on 7 probes): phi 1.13 lam sqrt(f'c) Dw Lc^2,
                    # Lc = h - bottom tieback height when the top tieback is at or below 2h/3 (CheckLine22),
                    # else h
                    line22 = loc + s_t <= 2 * h / 3 + 1e-9
                    Lc = h - loc if line22 else h
                    # lambda_rules = "eriksson" (.ebf imports): no lambda in it (README item 23)
                    lam_t = 1.0 if getattr(c, "lambda_rules", "conservative") == "eriksson" else lam
                    row.update({"torsion_region": region, "Asv_s": at_s, "torsion_check_line22": line22,
                                "Tn_max_phi": c.phi_shear * 1.13 * lam_t * sqfc * Dw * Lc ** 2})
                elif c.torsion_method == "ACI":
                    # ACI 318-14 22.7: threshold on the web (shear) section, thin-walled tube design
                    Acp = sum(sec.polygon_terms(p)[0] for p in self.geom.shear)
                    Pcp = sum(sec.perimeter(p) for p in self.geom.shear)
                    fpc_t = P / cp.A
                    Tth = lam * sqfc * Acp ** 2 / Pcp * math.sqrt(1 + fpc_t / (4 * lam * sqfc))
                    Tmin = c.phi_shear * Tth
                    Tc_p = 0.0
                    if cores:
                        x1, y1 = cores[0]
                        Aoh, ph = x1 * y1, 2 * (x1 + y1)
                        Ao = 0.85 * Aoh
                        bw_t = x1 + 2 * c.torsion_cover
                        # not deeper than the precast, as the Zia-Hsu branch below: Eriksson's torsion Bwd is
                        # bw (d - t) up to bw h, which the hogging d of a topped member (h + tension depth,
                        # item 5) passes; it sets the 22.7.7.1 section check and phi Tn,max (TuMax)
                        d_t = min(max(d - t_top, 1e-6), h)
                        # theta = 37.5 deg for prestressed members with Aps fse >= 0.4 (Aps fpu + As fy)
                        # (ACI 22.7.6.1.2), else 45 deg
                        cot = 1 / math.tan(math.radians(37.5)) if pre_ok(i, st) else 1.0
                        # cross-section limit (22.7.7.1, solid section) as a ratio, Eriksson's GeometryLimit
                        lhs = math.hypot(Vu / (bw_t * d_t), Tu * ph / (1.7 * Aoh ** 2))
                        rhs = c.phi_shear * (Vc / (bw_t * d_t) + 8 * sqfc)
                        # phi Tn,max: the torque that reaches the 22.7.7.1 limit with this Vu
                        v_ = Vu / (bw_t * d_t)
                        Tn_lim = 1.7 * Aoh ** 2 / ph * math.sqrt(max(0.0, rhs ** 2 - v_ ** 2))
                        row.update({"Tth": Tth, "Tcr": 4 * Tth, "torsion_geometry_ratio": lhs / rhs if rhs else 0.0,
                                    "torsion_min_ft": max(0.75 * sqfc, 50.0) * bw_t / fyt * 12, "torsion_cot": cot,
                                    "Tn_max_phi": Tn_lim,
                                    # Eriksson's TuMax: the same limit with Ao = 0.85 Aoh in place of Aoh
                                    # (0.85^2 lower); reported only, the check uses ACI's Aoh
                                    "Tu_max_eriksson": Tn_lim * 0.85 ** 2})
                        if Tu > Tmin:
                            at_s = Tu / (c.phi_shear * 2 * Ao * fyt * cot)
                            al = max(at_s * ph * fyt / fyl * cot ** 2,
                                     5 * sqfc * Acp / fyl - max(at_s, 25 * bw_t / fyt) * ph * fyt / fyl)
                elif xxy <= 0 and cores:
                    # Zia-Hsu with a user-defined sum(x^2 y) of 0 (Eriksson's T-Spandrel template): no
                    # concrete torsion or shear strength (Tc = Vc = 0), ties for Tu/phi, Al with Ct -> inf
                    x1, y1 = cores[0]
                    Vci = Vcw = Vc = 0.0
                    alpha_t = min(1.5, 0.66 + 0.33 * y1 / x1)
                    at_s = Tu / c.phi_shear / (alpha_t * x1 * y1 * fyt)
                    xw = x1 + 2 * c.torsion_cover
                    fpc_t = P / cp.A
                    # fyl in Al, fyt in the ties, as the branch below (README item 43)
                    two_at = max(2 * at_s, 50 * xw / fyl * (1 + 12 * fpc_t / fc))
                    al = max(2 * at_s * (x1 + y1), (400 * xw / fyl - two_at) * (x1 + y1))
                    row.update({"Tn_max_phi": 0.0, "Vn_max_phi": 0.0,
                                "torsion_min_ft": 50 * xw / fyt * gamma ** 2 * 12})
                elif Tu > Tmin and Tc_p > 0 and Vu > 0 and Vc > 0 and cores:
                    x1, y1 = cores[0]
                    # PCI Design Handbook (Zia-Hsu) longitudinal steel, maximum torque and shear (as Eriksson):
                    # Ct = bw d / sum(x^2 y) with d of the precast alone, Kt = gamma (12 - 10 fpc/f'c);
                    # Al = max(2 At (x1+y1)/s, [400 x/fy Tu/(Tu + Vu/(3 Ct)) - 2At/s] (x1+y1)) with 2At/s not
                    # less than 50 bw/fy (1 + 12 fpc/f'c); Tn,max / Vn,max reported times phi. Steel grades
                    # (README item 43, as Eriksson): At/s and the minimum ties 50 bw/fy gamma^2 with fyt; the fy
                    # of Al's 400 x/fy and of its 50 bw/fy floor is fyl; 2 At (x1+y1)/s is taken as written,
                    # without fyt/fyl
                    xw = x1 + 2 * c.torsion_cover
                    bw_t = xw
                    # not deeper than the precast: Eriksson's torsion Bwd is bw (d - t) up to bw h, which
                    # the hogging d of a topped member (h + tension depth, item 5) passes
                    d_t = min(max(d - t_top, 1e-6), h)
                    Ct = bw_t * d_t / xxy
                    fpc_t = P / cp.A
                    Kt = gamma * (12 - 10 * fpc_t / fc)
                    Tn_max_phi = (c.phi_shear * Kt * lam * sqfc * xxy / 3
                                  / math.sqrt(1 + (Kt * Vu / (30 * Ct * Tu)) ** 2))
                    if Tu > Tn_max_phi:
                        row["torsion_section_inadequate"] = True
                    if Tu > Tn_max_phi and c.torsion_over_tnmax != "eriksson":
                        # section too small for the torque: no concrete contribution (Tc = Vc = 0), the
                        # ties take the whole of Tu/phi. Eriksson keeps the reduced Tc and Vc below
                        # (criteria.torsion_over_tnmax = "eriksson", .ebf imports; README item 9)
                        Tc, Vci, Vcw, Vc = 0.0, 0.0, 0.0, 0.0
                    else:
                        Tc = Tc_p / math.sqrt(1 + (Tc_p * Vu / (Vc * Tu)) ** 2)
                        k_red = 1 / math.sqrt(1 + (Vc * Tu / (Tc_p * Vu)) ** 2)
                        Vci, Vcw, Vc = Vci * k_red, Vcw * k_red, Vc * k_red
                    alpha_t = min(1.5, 0.66 + 0.33 * y1 / x1)
                    at_s = max(0.0, Tu / c.phi_shear - Tc) / (alpha_t * x1 * y1 * fyt)
                    two_at = max(2 * at_s, 50 * bw_t / fyl * (1 + 12 * fpc_t / fc))
                    al = max(2 * at_s * (x1 + y1),
                             (400 * xw / fyl * Tu / (Tu + Vu / (3 * Ct)) - two_at) * (x1 + y1))
                    zh = {"Tn_max_phi": Tn_max_phi,
                          "Vn_max_phi": c.phi_shear * 10 * lam * sqfc * bw_t * d_t
                          / math.sqrt(1 + (30 * Ct * Tu / (Kt * Vu)) ** 2),
                          "torsion_min_ft": 50 * bw_t / fyt * gamma ** 2 * 12, "Ct": Ct}
                    row.update(zh)
                if c.torsion_method != "Slender" and not cores and Tu > Tmin:
                    # torsion design required but the web is too thin for closed ties inside the cover
                    row["torsion_no_core"] = True
                Vs_max = 8 * sqfc * bwd
                av = self.av_per_in(x, row.get("xr"))
                # criteria.vs_cap = "eriksson" (.ebf imports): Eriksson's Vs = Av fy d / s in phi Vn with no cap;
                # the 8 sqrt(f'c) bw d section limit (ACI 22.5.1.2) stays on Vs required (README item 38)
                Vs = av * fyt * d
                if getattr(c, "vs_cap", "cap") != "eriksson":
                    Vs = min(Vs, Vs_max)
                in_zone = bool(self.no_shear_zones) and any(a - 1e-6 <= x <= b + 1e-6 for a, b in self.no_shear_zones)
                Vs_zone = Vs
                if in_zone:
                    # no member shear capacity credited here (e.g. thin-webbed dapped end, as Eriksson):
                    # the dap reinforcement carries the shear, Vs required = Vu / phi. phiVn is reported
                    # as 0 (Eriksson); the utilization checks Vu against phi Vs of the stirrups provided
                    Vci = Vcw = Vc = Vs = 0.0
                phiVn = c.phi_shear * (Vc + Vs)
                Vs_req = max(0.0, Vu / c.phi_shear - Vc)
                aps = sum(s.area for s in dt.strands)
                # ACI 9.6.3.3: the prestressed alternative Aps fpu / (80 fyt d) sqrt(d / bw) only for a member
                # with Aps fse >= 0.4 (Aps fpu + As fy) at x (as Eriksson's AvMinimum, exact on spandrel
                # probes either side of it; README item 43)
                av_min = max(0.75 * sqfc * bw / fyt, 50 * bw / fyt) if d else 0.0
                if d and pre_ok(i, st):
                    av_min = min(av_min, aps * dt.strand_steel.fpu / (80 * fyt * d) * math.sqrt(d / bw))
                need_min = Vu > 0.5 * c.phi_shear * Vc
                # horizontal shear (ACI 16.4.4), bv = contact width at the top of the precast
                hs = self._horizontal_shear(row, d, bw_hs, bv, hs_ctx[label]) if self.has_topping else {}
                vuh = hs.get("vuh", 0.0)
                row.update({**hs, "Vci": Vci, "Vcw": Vcw, "Vp": Vp, "Vc": Vc, "phiVn": phiVn, "Vs_req": Vs_req,
                            "Av_req_per_in": Vs_req / (fyt * d) if d else 0.0,
                            "Av_min_per_in": av_min if need_min else 0.0, "Av_prov_per_in": av, "Vs": Vs,
                            "d_shear": d, "bw": bw, "Mcre": Mcre, "fpc": fpc, "vuh": vuh, "Vs_max": Vs_max,
                            "Tu": row.get("Tu", 0.0), "Tc": Tc, "Tc_prime": Tc_p, "Tmin": Tmin,
                            "At_s_req": at_s, "Al_req": al,
                            # phi Tn: torsion strength limit of the section (ACI 22.7.7.1 / Zia-Hsu Tn,max),
                            # None where not defined (slender spandrel, Zia-Hsu without torsion design)
                            "phiTn": row.get("Tn_max_phi"),
                            "dap_zone": in_zone,
                            "shear_util": (Vu / (c.phi_shear * Vs_zone) if Vs_zone > 0 else
                                           (99.0 if Vu > 1e-6 else 0.0)) if in_zone   # 99: none provided (JSON-safe)
                            else (Vu / phiVn if phiVn else 0.0)})

    def _crack_control(self, res, ps):
        """Delta fps and crack control along the member for every service combination, as Eriksson
        reports them (Service.DeltaFps, Service.CrackControlRequired, Service.MaximumAllowableSpacing):

        - delta fps: strand stress at the strand centroid beyond decompression of the concrete there,
          from the staged no-tension section analysis, wherever the bottom fibre is in tension;
        - crack control is required where the point is Class C (bottom tension > class T limit) and
          delta fps exceeds 20 ksi (ACI 24.3.2.2);
        - spacing (ACI 24.3.2, Table 24.3.2): min(15(40000/fs) - 2.5 cc, 12(40000/fs)) x 2/3 for
          strands alone, x 5/6 with developed deformed bars in tension at or below the strand centroid
          as well; fs = delta fps (24.3.2.2), cc = clear cover of the steel nearest the bottom face;
          never below 0 (a negative value: no spacing satisfies the limit).
        Eriksson Beam (.ebf imports, README items 8 / 30): 5/6 with any bar or mesh wire in the section
        (crack_control_bars = "any"), cc = the least clear cover of every strand present at x (not debonded
        there) and every such bar to the nearest surface of the precast's outline, voids left out
        (crack_control_cover = "nearest"), and the value as computed, also
        when negative (crack_spacing_negative = "eriksson"). Its analysis (cracked_prestress = "eriksson")
        cracks a hogging point from the top (README item 17): there the tension face is the top - Class C
        from the precast's top-fibre tension or a composite topping's top tension against its own f'c, the
        bars at or above the strand centroid, cc to the top face."""
        con = self.dt.concrete
        lim_t = self.c.class_t * self.lam_limit() * math.sqrt(con.fc)
        top_lim_t = None   # a composite topping's Class T limit (its own f'c; as _summary's, README 33)
        if self.has_topping:
            tcon = self.dt.topping.concrete
            lam_tp = 1.0 if getattr(self.c, "lambda_rules", "conservative") == "eriksson" else tcon.lightweight_lambda
            top_lim_t = self.c.class_t * lam_tp * math.sqrt(tcon.fc)
        unsym = getattr(self.nc, "u", None) is not None
        # Eriksson's analysis (cracked_prestress = "eriksson") runs at every point and decides cracking
        # itself on the face its total moment puts in tension: delta fps is reported wherever its
        # uncracked transformed section has tension at the bottom of a sagging point or - top-cracked -
        # at the top of a hogging one, and crack control is checked on that face (README item 17)
        own = getattr(self.c, "cracked_prestress", "consistent") == "eriksson"
        any_bar = getattr(self.c, "crack_control_bars", "tension_layer") == "any"
        near = getattr(self.c, "crack_control_cover", "tension_face") == "nearest"
        signed = getattr(self.c, "crack_spacing_negative", "zero") == "eriksson"
        ymin = self.geom.ymin
        g = self.geom
        cover_cache = {}

        def surface_cover(x0, y0, d):
            """Clear cover of a bar or strand at (x0, y0) to the nearest surface of the precast's outline - its
            solids only: a hollow core's voids are no surface for cc (README 30). Steel in the composite topping:
            to the nearest surface of the topping (and haunch) alone, its interface with the precast included
            (Eriksson: probes "PR DT bars topping6 y33 / y37", README 30); else to the bottom face."""
            key = (round(x0, 6), round(y0, 6), d)
            if key not in cover_cache:
                if shp.in_concrete(g.solids, g.voids, x0, y0):
                    c0 = shp.surface_distance(g.solids, (), x0, y0)
                elif self.in_topping(y0) and shp.in_concrete(self.top_polys, (), x0, y0):
                    c0 = shp.surface_distance(self.top_polys, (), x0, y0)
                else:
                    c0 = y0 - ymin
                cover_cache[key] = c0 - d / 2
            return cover_cache[key]
        worst = None
        for label, rows in res.combos.items():
            for i, row in enumerate(rows):
                row.update({"delta_fps": 0.0, "crack_control": False, "crack_spacing_max": None, "Icr": None})
                if (row["f_bot"] <= 0 and not own) or unsym or row["P"] <= 0:
                    continue
                st = getattr(self, "_ps_service", {}).get(label, ps)[i]   # live-load regain (README 42)
                _, dfps, cracked = self.cracked_point(i, st, row["M_nc"], 0.0, row["M"] - row["M_nc"], fr=0.0,
                                                      top=own)
                top = cracked and self._last_crack_face == "top"   # Eriksson's top-cracked hogging point
                row["delta_fps"] = dfps
                row["Icr"] = self._last_Icr if cracked else None   # transformed I of the cracked section
                # Class C on the cracked face: the bottom fibre; at a top-cracked point the precast's top fibre
                # or, on a composite topping, the top of the topping against its own concrete's limit (Eriksson's
                # point ServiceClass, as its summary class, README 33 / 15; "T-Inverted T top strands overhang
                # hogging 96")
                if top:
                    class_c = row["f_top"] > lim_t or (
                        top_lim_t is not None and row.get("f_top_topping", 0.0) > top_lim_t)
                else:
                    class_c = row["f_bot"] > lim_t
                if not class_c or dfps <= 20000.0:
                    continue   # Class U / T, or delta fps <= 20 ksi (ACI 24.3.2.2): no spacing limit
                row["crack_control"] = True
                x = st["x"]
                # deformed bars (not mesh) in tension, developed at x and in the tension-face layer (at or
                # below the strand centroid; at or above it on a top-cracked point) combine with the strands
                # (Table 24.3.2, 5/6); Eriksson (crack_control_bars = "any", .ebf imports; README item 8) takes
                # every bar and mesh wire in the section at x, in tension or compression, developed or not
                # (top bars of a cantilever over a sagging span: "PR DT 60ft cantilever x3")
                if any_bar:
                    bars = [self.dt.bars[j] for j in self.bars_at(x)]
                else:
                    bars = [b for b, f in getattr(self, "_last_bar_stress", []) if f > 0 and b.kind == "rebar"
                            and (b.y >= st["ycg"] - 1e-6 if top else b.y <= st["ycg"] + 1e-6)
                            and self.bar_developed(b, x, con.fc) > 0]
                lts = self._each(st["lt"])
                # the strands present at x (not debonded there), at their debond point too (README 30); the
                # tension-face cover keeps the bonded ones
                on = ([s for s in self.dt.strands if self.present(s, x)] if near else
                      [s for s, lt_s in zip(self.dt.strands, lts) if self.bond_fraction(s, x, lt_s) > 0])
                fs = dfps
                # cc: the clear cover to the tension face of the lowest bonded strand (the highest, to the
                # precast's top, on a top-cracked point) and of each bar (ACI 24.3.2);
                # criteria.crack_control_cover = "nearest" (Eriksson Beam, .ebf imports; README item 30): of
                # every bonded strand and bar to its nearest precast surface, so a bar near a side face or a
                # ledge strand near the ledge top gives the smaller cc
                if near:
                    covers = [surface_cover(s.x, s.y_at(x), s.diameter) for s in on] + \
                             [surface_cover(b.x, b.y, b.diameter) for b in bars]
                elif top:
                    high = max(on, key=lambda s: s.y_at(x)) if on else None
                    covers = ([g.ymax - high.y_at(x) - high.diameter / 2] if high else []) + \
                             [g.ymax - b.y - b.diameter / 2 for b in bars]
                else:
                    low = min(on, key=lambda s: s.y_at(x)) if on else None
                    covers = ([low.y_at(x) - low.diameter / 2 - ymin] if low else []) + \
                             [b.y - ymin - b.diameter / 2 for b in bars]
                cc = min(covers) if covers else 0.0
                # Table 24.3.2: strands alone 2/3, bars combined with strands 5/6 (fs = delta fps,
                # 24.3.2.2; cc to the steel nearest the tension face) - as Eriksson
                k = 5.0 / 6.0 if bars else 2.0 / 3.0
                if fs > 0:
                    r = 40000.0 / fs
                    s_max = k * min(15 * r - 2.5 * cc, 12 * r)
                    # a negative limit (2.5 cc > 15(40000/fs)): no spacing satisfies it, 0 by default;
                    # Eriksson reports the negative value (crack_spacing_negative = "eriksson", README item 30)
                    row["crack_spacing_max"] = s_max if signed else max(0.0, s_max)
                    row["crack_fs"] = fs
                    row["crack_cc"] = cc
                if row["crack_spacing_max"] is not None and (worst is None or row["crack_spacing_max"] < worst[0]):
                    worst = (row["crack_spacing_max"], label, row["xr"])
        res.summary["crack_control_required"] = worst is not None
        if worst:
            res.summary.update({"crack_spacing_max_in": worst[0], "crack_spacing_at_xr": worst[2],
                                "crack_spacing_combo": worst[1]})
            res.messages.append(f"Class C: crack control required, bonded reinforcement spacing <= {worst[0]:.2f} in "
                                f"at x/L = {worst[2]:.3f} (ACI 24.3.2)")

    def _hs_context(self, res, rows):
        """Per-combination data of the PCI Design Handbook horizontal-shear method: Fh, the lesser of
        the topping's compression capacity 0.85 f'c A_topping and the tension Aps fps at the point of
        maximum moment, and that point (lvh runs from it to the support on each side)."""
        j = max(range(len(rows)), key=lambda k: rows[k]["Mu"])
        top_area = sum(sec.polygon_terms(p)[0] for p in self.top_polys)
        C = 0.85 * self.dt.topping.concrete.fc * top_area
        cap = res.capacity[j]
        T = cap.get("flex_T", float("inf"))
        return {"x_mmax": rows[j]["x"], "Fh": min(C, T)}

    def _horizontal_shear(self, row, d, bw, bv, ctx):
        """Horizontal shear at the precast / topping interface as Eriksson reports it
        (Strength.HorizontalShear.*). Av values in in2 per foot of member.

        ACI method (16.4.4): vuh = Vuh / (bv d), Vuh = Vu (or the composite-load shear only).
          roughened: vuh <= phi 80 lam -> no ties; <= phi 260 lam -> Av,min; <= phi 500 lam -> the lesser of
          the Table 16.4.4.2(a) ties (vuh/phi - 260 lam) bv / (0.6 fy) and shear friction; above -> shear
          friction Avf = Vuh / (phi fy mu) over the crack length d, mu = 1.0 lam (or mu_e = 1000 lam bv d
          mu / Vuh <= 2.9 when the option is on);
          smooth: shear friction with mu = 0.6 lam, never below Av,min.
        PCI method (Design Handbook 5.3.5): Vuh = Fh (see _hs_context) over lvh = distance from the
          maximum-moment point to the support; shear friction over lvh.
        Av,min = max(0.75 sqrt(f'c), 50) bw / fy (ACI 16.4.6.1, bw = shear web width).
        phi Vnh,max = phi min(0.2 f'c, 480 + 0.08 f'c, 1600) bv l (roughened), phi min(0.2 f'c, 800) bv l
        (smooth), l = d or lvh (ACI 22.9.4.4)."""
        c = self.c
        dt = self.dt
        phi = c.phi_shear
        lam = dt.concrete.lightweight_lambda
        fy = self.shear_steel_fy()[0]   # the ties' grade, at most 60000 psi unless shear_fy_limit (README 43)
        fc = dt.concrete.fc
        if c.hs_fc == "weakest":
            fc = min(fc, dt.topping.concrete.fc)
        if c.hs_method == "PCI":
            xa, xb = dt.bearing_start, self.L - dt.bearing_end
            lvh = (ctx["x_mmax"] - xa) if row["x"] <= ctx["x_mmax"] else (xb - ctx["x_mmax"])
            lvh = max(lvh, 1e-6)
            Vuh = ctx["Fh"]
        else:
            lvh = d
            Vuh = abs(row["Vu_comp"] if c.hs_demand == "composite" else row["Vu"])
        vuh = Vuh / (bv * lvh) if bv * lvh > 0 else 0.0
        per_ft = 12.0 / lvh
        av_min = max(0.75 * math.sqrt(fc), 50.0) * bw / fy * 12.0
        # ACI 318-14 Table 16.4.4.2: lambda only on the (260 + 0.6 rho_v fy) row; Eriksson (lambda_rules
        # "eriksson", README 23) on all three limits
        if getattr(c, "lambda_rules", "conservative") == "eriksson":
            lo, mid_, hi = phi * 80 * lam, phi * 260 * lam, phi * 500 * lam
        else:
            lo, mid_, hi = phi * 80, phi * 260 * lam, phi * 500
        mu_r, mu_s = 1.0 * lam, 0.6 * lam
        if c.hs_mue and c.hs_method != "PCI" and Vuh > 0:
            mu_r = min(1000 * lam * bv * lvh * mu_r / Vuh, 2.9)
        sf = lambda mu: Vuh / (phi * fy * mu) * per_ft if mu > 0 else 0.0
        if c.hs_method == "PCI":
            av_r = sf(mu_r)
        elif vuh <= mid_:
            av_r = 0.0
        elif vuh <= hi:
            # vnh = lam (260 + 0.6 rho_v fy) -> rho_v = (vuh / (phi lam) - 260) / (0.6 fy)
            av_r = min((vuh / (phi * lam) - 260) * bv / (0.6 * fy) * 12.0, sf(mu_r))
        else:
            av_r = sf(mu_r)
        av_s = sf(mu_s)
        req_r = max(av_min, av_r) if vuh > lo else 0.0
        req_s = max(av_min, av_s)
        Ac = bv * lvh
        return {"vuh": vuh, "Vuh": Vuh, "hs_length": lvh, "hs_bv": bv, "hs_Av_min_ft": av_min,
                "hs_AvVh_rough_ft": av_r, "hs_AvVh_smooth_ft": av_s,
                "hs_Av_req_rough_ft": req_r, "hs_Av_req_smooth_ft": req_s, "hs_mu_rough": mu_r,
                "hs_phiVnh_max_rough": phi * min(0.2 * fc, 480 + 0.08 * fc, 1600.0) * Ac,
                "hs_phiVnh_max_smooth": phi * min(0.2 * fc, 800.0) * Ac,
                "hs_limits": (lo, mid_, hi)}

    def _service_summary(self, res):
        con = self.dt.concrete
        fc = con.fc
        sq = math.sqrt(fc)
        c = self.c
        worst = None
        for label, rows in res.combos.items():
            for r in rows:
                if worst is None or r["tension_bottom"] > worst[1]["tension_bottom"]:
                    worst = (label, r)
        ft = worst[1]["tension_bottom"]  # precompressed tensile zone
        any_ = max(((r["tension"], l, r) for l, rows in res.combos.items() for r in rows), key=lambda t: t[0])
        ft_any = any_[0]
        lim_u = c.class_u * self.lam_limit() * sq
        lim_t = c.class_t * self.lam_limit() * sq
        # the controlling tension (Eriksson Beam's summary tension; README 33): the precast's largest tension in
        # any fibre or, on a composite topping, the largest tension at the top of the topping (a hogging composite
        # moment), whichever is the larger fraction of its own concrete's Class U limit; reported with that
        # concrete's limits
        ctrl = {"ft_ctrl_psi": ft_any, "ft_ctrl_in": "precast", "ft_ctrl_at_xr": any_[2]["xr"],
                "ft_ctrl_combo": any_[1], "ft_ctrl_u_limit_psi": lim_u, "ft_ctrl_t_limit_psi": lim_t}
        if self.has_topping:
            tcon = self.dt.topping.concrete
            lam_t = 1.0 if getattr(c, "lambda_rules", "conservative") == "eriksson" else tcon.lightweight_lambda
            tlu, tlt = c.class_u * lam_t * math.sqrt(tcon.fc), c.class_t * lam_t * math.sqrt(tcon.fc)
            tt = max(((r.get("topping_tension", 0.0), l, r) for l, rows in res.combos.items() for r in rows),
                     key=lambda t: t[0])
            res.summary.update({"topping_ft_psi": tt[0], "topping_ft_at_xr": tt[2]["xr"], "topping_ft_combo": tt[1],
                                "topping_class_u_limit_psi": tlu, "topping_class_t_limit_psi": tlt})
            if tlu > 0 and tt[0] > 0 and (lim_u <= 0 or tt[0] / tlu > ft_any / lim_u):
                ctrl = {"ft_ctrl_psi": tt[0], "ft_ctrl_in": "topping", "ft_ctrl_at_xr": tt[2]["xr"],
                        "ft_ctrl_combo": tt[1], "ft_ctrl_u_limit_psi": tlu, "ft_ctrl_t_limit_psi": tlt}
        res.summary.update(ctrl)
        # criteria.service_class_fibre = "any" (Eriksson Beam, .ebf imports): the class from the controlling
        # tension above, against its own concrete's limits - the largest tension in any fibre of the precast (found
        # on "T-Inverted T D4 50ft overhang bars pattern": top 941 psi over the overhang's bearing; "T-Inverted T
        # P2 30ft unloaded fc5000": top 603 psi under the prestress alone - both Class T in Eriksson with the
        # bottom in Class U; README 28) or the composite topping's (README 33: "DT 60ft cantilever topping5 fc3000
        # tip80" is Class T from its topping, 471 psi > 7.5 sqrt(3000), with its precast at 516 psi < 7.5
        # sqrt(5000)). Default "bottom": the precompressed tensile zone (ACI 24.5.2.1), the precast's limits
        if getattr(c, "service_class_fibre", "bottom") == "any":
            f_cls, cu, ct, cfrom = ctrl["ft_ctrl_psi"], ctrl["ft_ctrl_u_limit_psi"], ctrl["ft_ctrl_t_limit_psi"], (
                "topping" if ctrl["ft_ctrl_in"] == "topping" else "precast, any fibre")
        else:
            f_cls, cu, ct, cfrom = ft, lim_u, lim_t, "precast, bottom"
        cls = "U" if f_cls <= cu else ("T" if f_cls <= ct else "C")
        comp = near_max(((r["comp_total"], l, r) for l, rows in res.combos.items() for r in rows), key=lambda t: t[0])
        sust = near_max(((r["comp_sustained"], l, r) for l, rows in res.combos.items() for r in rows), key=lambda t: t[0])
        res.summary.update({
            "ft_any_psi": ft_any,
            "service_class": cls, "ft_psi": ft, "ft_at_xr": worst[1]["xr"], "ft_combo": worst[0],
            "class_u_limit_psi": lim_u, "class_t_limit_psi": lim_t,
            # the tension the class comes from, and its limits
            "service_class_ft_psi": f_cls, "service_class_from": cfrom,
            "service_class_u_limit_psi": cu, "service_class_t_limit_psi": ct,
            "fc_total_psi": comp[0], "fc_total_limit_psi": c.service_comp_total * fc, "fc_total_at_xr": comp[2]["xr"],
            "fc_sust_psi": sust[0], "fc_sust_limit_psi": c.service_comp_sustained * fc,
        })
        # the summary compression of each kind (total, sustained): the precast's or the composite topping's,
        # whichever is the larger fraction of its own limit (as Eriksson Beam's ControllingCompressionTotal /
        # ...Sustained; README 26)
        for kind in ("total", "sust"):
            res.summary.update({f"fc_{kind}_ctrl_psi": res.summary[f"fc_{kind}_psi"],
                                f"fc_{kind}_ctrl_limit_psi": res.summary[f"fc_{kind}_limit_psi"],
                                f"fc_{kind}_ctrl_in": "precast"})
        if self.has_topping:
            # composite topping (ACI 24.5.4.1, its own f'c): the stress at the top of the topping under the
            # composite loads - total: Dc and the transient loads, sustained: the sustained ones - against
            # 0.60 / 0.45 f'c of the topping (Eriksson's AllStresses[1] and its limits, exact)
            ft_c = self.dt.topping.concrete.fc
            tc = near_max(((r["topping_comp_total"], l, r) for l, rows in res.combos.items() for r in rows),
                          key=lambda t: t[0])
            ts = near_max(((r["topping_comp_sustained"], l, r) for l, rows in res.combos.items() for r in rows),
                          key=lambda t: t[0])
            res.summary.update({"topping_fc_total_psi": tc[0], "topping_fc_total_limit_psi": c.service_comp_total * ft_c,
                                "topping_fc_total_at_xr": tc[2]["xr"], "topping_fc_total_combo": tc[1],
                                "topping_fc_sust_psi": ts[0], "topping_fc_sust_limit_psi": c.service_comp_sustained * ft_c,
                                "topping_fc_sust_at_xr": ts[2]["xr"]})
            for kind in ("total", "sust"):
                v, lim = res.summary[f"topping_fc_{kind}_psi"], res.summary[f"topping_fc_{kind}_limit_psi"]
                pv, plim = res.summary[f"fc_{kind}_psi"], res.summary[f"fc_{kind}_limit_psi"]
                if lim > 0 and (plim <= 0 or v / lim > pv / plim):
                    res.summary.update({f"fc_{kind}_ctrl_psi": v, f"fc_{kind}_ctrl_limit_psi": lim,
                                        f"fc_{kind}_ctrl_in": "topping"})
            over = [f"{n} {res.summary[f'topping_fc_{k}_psi']:.0f} psi > {res.summary[f'topping_fc_{k}_limit_psi']:.0f}"
                    for k, n in (("total", "total"), ("sust", "sustained"))
                    if res.summary[f"topping_fc_{k}_psi"] > res.summary[f"topping_fc_{k}_limit_psi"] + 1e-6]
            if over:
                res.messages.append("Topping compression exceeds its limit (ACI 24.5.4.1, topping f'c "
                                    f"{ft_c:.0f} psi): " + ", ".join(over))
        if cls == "C":
            res.messages.append("Class C: cracked-section stress (delta fps) and crack-control checks apply")
        if getattr(self.dt, "source", "json") != "ebf":
            on = [n for n, act in (("cracked_prestress = eriksson", getattr(c, "cracked_prestress", "") == "eriksson"),
                                   ("mixed_pull_fse = proportional", getattr(c, "mixed_pull_fse", "") == "proportional"),
                                   ("losses.relaxation_pull = average", c.losses.relaxation_pull == "average"),
                                   ("losses.relaxation_constants = eriksson",
                                    getattr(c.losses, "relaxation_constants", "pci") == "eriksson"
                                    and not self.dt.strand_steel.low_relaxation),
                                   ("shear_d_hogging = eriksson", getattr(c, "shear_d_hogging", "") == "eriksson"),
                                   ("vci_mcre = eriksson", getattr(c, "vci_mcre", "") == "eriksson"),
                                   ("vci_vi = eriksson", getattr(c, "vci_vi", "") == "eriksson"),
                                   ("live_defl_cracked = bilinear", getattr(c, "live_defl_cracked", "") == "bilinear"),
                                   # its hogging curvature can rotate the span upward (README 12)
                                   ("hogging_defl_icr = eriksson", self._hogging_icr_on()),
                                   ("camber_lt = final", getattr(c, "camber_lt", "") == "final"),
                                   ("lt_iteration = eriksson", getattr(c, "lt_iteration", "") == "eriksson"),
                                   ("debond_dev_ends = end", getattr(c, "debond_dev_ends", "") == "end"
                                    and any((s.debond_start > 0) != (s.debond_end > 0) for s in self.dt.strands)),
                                   # a multiplier above 1 on lt: less prestress near the ends at release
                                   ("strand_dev_scope = lt_ld", getattr(c, "strand_dev_scope", "") == "lt_ld"
                                    and c.strand_dev_multiplier != 1.0),
                                   # live-load regain: less in-place loss under live load (README 42)
                                   ("losses.live_regain", bool(getattr(c.losses, "live_regain", False))),
                                   ("crack_control_bars = any", getattr(c, "crack_control_bars", "") == "any"),
                                   ("comp_zone_steel = eriksson", getattr(c, "comp_zone_steel", "") == "eriksson"),
                                   ("strand_curve = eriksson", getattr(c, "strand_curve", "") == "eriksson"),
                                   ("phi_dev_weight = area", getattr(c, "phi_dev_weight", "") == "area"),
                                   ("bar_cover = section", getattr(c, "bar_cover", "") == "section"),
                                   ("bar_dev_compression = eriksson",
                                    getattr(c, "bar_dev_compression", "") == "eriksson" and bool(self.dt.bars)),
                                   ("live_defl_cases = L", getattr(c, "live_defl_cases", "") == "L"),
                                   ("total_defl_dead = combination", getattr(c, "total_defl_dead", "") == "combination"),
                                   ("lambda_rules = eriksson", getattr(c, "lambda_rules", "") == "eriksson"
                                    and self.dt.concrete.lightweight_lambda < 1.0),
                                   ("stirrup_credit = eriksson", getattr(c, "stirrup_credit", "") == "eriksson"),
                                   ("vs_cap = eriksson", getattr(c, "vs_cap", "") == "eriksson"),
                                   # only where a grade above ACI's 60 ksi limit is used: the stirrups', or
                                   # the bars' in a torsion Al (README 43)
                                   ("shear_fy_limit = eriksson", getattr(c, "shear_fy_limit", "") == "eriksson"
                                    and (self.dt.mild.fy > 60000.0 or self.dt.rebar_steel.fy > 60000.0
                                         and any(r.get("Al_req", 0.0) > 0 for rr in res.strength.values()
                                                 for r in rr))),
                                   ("crack_control_cover = nearest", getattr(c, "crack_control_cover", "") == "nearest"),
                                   ("topping_strands = inplace",
                                    getattr(c, "topping_strands", "") == "inplace" and any(self.top_strand)),
                                   ("slender_flexure_region = eriksson",
                                    getattr(c, "slender_flexure_region", "") == "eriksson"
                                    and c.torsion_method == "Slender"),
                                   ("torsion_xxy_ledges", bool(getattr(c, "torsion_xxy_ledges", None))
                                    and c.torsion_method == "PCI" and c.torsion_xxy is None),
                                   ("vp_sign = magnitude", getattr(c, "vp_sign", "") == "magnitude" and self.draped))
                  if act]
            if on:
                res.messages.append("Eriksson-matching option(s) active, less conservative than the defaults: "
                                    + ", ".join(on))
        # the cracked deflection's fr (no lambda with lambda_rules = "eriksson", as its stage fractions), so the
        # messages below fire where the deflection analysis itself sees the crack
        fr = self._defl_fr()
        # hogging zones (cantilevers, interior supports): the top cracks, which neither crack control
        # (bottom face only, as Eriksson) nor the cracked live deflection accounts for
        hog = [(r["f_top"], r["xr"]) for rows in res.combos.values() for r in rows if r["M"] < 0 and r["f_top"] > fr]
        if hog:
            f, xr = max(hog)
            # with criteria.hogging_defl_icr = "eriksson" the cracked deflection takes Eriksson's top-cracked
            # section there, at the member's cracked fraction (README 17)
            what = ("crack control (the cracked deflection takes the top-cracked section at the member's "
                    "cracked fraction)" if self._hogging_icr_on() else "crack control or cracked deflection")
            res.messages.append(f"Top of the member cracks in the hogging zone (f_top {f:.0f} psi > fr {fr:.0f} psi "
                                f"at x/L = {xr:.3f}): not checked for {what}")
        # cracked under the sustained loads alone: the sustained (dead / long-term) deflection uses the
        # uncracked section here (ACI 24.2.3.9 calls for the cracked one)
        sus = [(r["f_bot_sustained"], r["xr"]) for rows in res.combos.values() for r in rows
               if r.get("f_bot_sustained", 0.0) > fr + 1e-6]
        if sus:
            f, xr = max(sus)
            if self._staged_cracking():
                res.messages.append(f"Bottom cracks under sustained load alone (f_bot {f:.0f} psi > fr {fr:.0f} psi at "
                                    f"x/L = {xr:.3f}): the dead-load deflection takes Eriksson's stage-wise cracked "
                                    "fractions; the long-term multipliers stay on the uncracked deflections")
            else:
                res.messages.append(f"Bottom cracks under sustained load alone (f_bot {f:.0f} psi > fr {fr:.0f} psi at "
                                    f"x/L = {xr:.3f}): the dead / long-term deflection uses the uncracked section "
                                    "(ACI 24.2.3.9 requires the cracked section)")

    def _strength_summary(self, res):
        best = None
        for label, rows in res.strength.items():
            capl = getattr(self, "_cap_strength", {}).get(label, res.capacity)   # regain: the combination's own
            for i, r in enumerate(rows):
                ci = capl[i]
                if r["Mu"] < -1e-6 and "phiMn_neg" in ci:
                    cap = ci["phiMn_neg"]
                    u = r["Mu"] / cap if cap < 0 else float("inf")
                else:
                    cap = ci["phiMn_pos"]
                    u = r["Mu"] / cap if cap > 0 else (0.0 if r["Mu"] <= 1.0 else float("inf"))
                r["flex_util"] = u
                r["phiMn"] = cap
                if best is None or u > best[0]:
                    best = (u, label, i)
        u, label, i = best
        rows = res.strength[label]
        mu_max = max((r["Mu"], l) for l, rr in res.strength.items() for r in rr)
        vu_max = max((abs(r["Vu"]), l) for l, rr in res.strength.items() for r in rr)
        sh = near_max([(r["shear_util"], l, j) for l, rr in res.strength.items() for j, r in enumerate(rr)
                       if self._beyond_critical(r["x"]) or r.get("dap_zone")], key=lambda t: t[0])
        # thin-webbed dapped ends: no Vc / Vs credited from the end over dap length + 2h (Eriksson);
        # the stirrups provided there must carry Vs = Vu / phi on their own
        zone = [(r["Vs_req"], r["shear_util"], r["xr"]) for rr in res.strength.values() for r in rr if r.get("dap_zone")]
        if zone:
            zw = max(zone, key=lambda t: (t[1], t[0]))
            res.summary.update({"dap_zone_Vs_req": max(t[0] for t in zone), "dap_zone_util": zw[1],
                                "dap_zone_at_xr": zw[2]})
            if 0 < zw[1] < 99:   # stirrups provided: their Vs (= phiVn / phi there, no Vc credited)
                vs_p = zw[0] / zw[1]
                res.summary.update({"dap_zone_Vs_prov": vs_p, "dap_zone_phiVn": self.c.phi_shear * vs_p})
            if zw[1] > 1.0:
                res.messages.append(f"Vs = Vu/phi = {max(t[0] for t in zone) / 1000:.1f} kip required from the stirrups "
                                    f"over dap length + 2h (thin-webbed dap), x/L = {zw[2]:.3f}")
        sr = res.strength[sh[1]][sh[2]]
        # largest Vs required, then the largest utilisation among those (round-off ties: the first)
        vs_all = [(r["Vs_req"], r["shear_util"], l, j) for l, rr in res.strength.items() for j, r in enumerate(rr)]
        vs_top = max(t[0] for t in vs_all)
        vs = near_max([t for t in vs_all if t[0] >= vs_top - 1e-9 * max(abs(vs_top), 1.0)], key=lambda t: t[1])
        res.summary.update({"Vs_req_max": vs[0], "Vs_req_at_xr": self.xr[vs[3]], "shear_util_at_vs_max": vs[1],
                            "phiVn_at_vs_max": res.strength[vs[2]][vs[3]]["phiVn"]})
        # Vs required where the stirrups needed for strength are largest, Av/s = Vs / (fy d) (Eriksson's summary
        # Vs req'd: a hogging point with its deeper d can carry the largest Vs and still need less Av/s)
        av_all = [(r.get("Av_req_per_in", 0.0), r["shear_util"], l, j) for l, rr in res.strength.items()
                  for j, r in enumerate(rr)]
        av_top = max(t[0] for t in av_all)
        av = near_max([t for t in av_all if t[0] >= av_top - 1e-9 * max(abs(av_top), 1e-12)], key=lambda t: t[1])
        res.summary.update({"Vs_req_at_av_max": res.strength[av[2]][av[3]]["Vs_req"],
                            "Vs_req_av_max_at_xr": self.xr[av[3]]})
        mid = min(range(len(self.xr)), key=lambda j: abs(self.xr[j] - 0.5))
        # strand stress at the controlling flexure point (Eriksson's summary Fps is taken there), from the
        # analysis that governs it: the hogging one where the controlling Mu is negative (README 19)
        ci = getattr(self, "_cap_strength", {}).get(label, res.capacity)[i]   # regain: the governing combination's
        fx = "neg_" if rows[i]["Mu"] < -1e-6 and "phiMn_neg" in ci else "flex_"
        res.summary.update({
            "flexure_util": u, "flexure_combo": label, "flexure_at_xr": self.xr[i],
            "Mu_max": mu_max[0], "phiMn_mid": res.capacity[mid]["phiMn"], "phiMn_at_util": rows[i]["phiMn"],
            "fps_mid": res.capacity[mid]["flex_fps"], "c_mid": res.capacity[mid]["flex_c"],
            # T / Aps of the strands present, and T over the developed area Ap_dev (Eriksson's Fps and Ap)
            "fps_at_util": ci.get(fx + "fps", 0.0), "Ap_dev_at_util": ci.get(fx + "Ap_dev", 0.0),
            "fps_dev_at_util": ci.get(fx + "fps_dev", 0.0), "flexure_hogging": fx == "neg_",
            "Vu_max": vu_max[0],
            # Eriksson's summary shear: the largest positive value (its "controlling" ShearY)
            "Vu_max_pos": max(r["Vu"] for rr in res.strength.values() for r in rr),
            "shear_util": sh[0], "shear_at_xr": sr["xr"], "shear_Vu": abs(sr["Vu"]), "shear_phiVn": sr["phiVn"],
            "shear_Vs_req": sr["Vs_req"],
            "vuh_max": max(r["vuh"] for rr in res.strength.values() for r in rr),
        })
        # 1.2 Mcr <= phi Mn (ACI 9.6.2.1) at midspan; waived where phi Mn >= 2 Mu and phi Vn >= 2 Vu (9.6.2.2)
        res.summary["Mcr_mid"] = mcr = self.cracking_moment(mid, res)
        phimn_mid = res.capacity[mid]["phiMn"]
        mu_mid = max(rr[mid]["Mu"] for rr in res.strength.values())
        vu_ok = all(rr[mid]["phiVn"] >= 2 * abs(rr[mid]["Vu"]) for rr in res.strength.values())
        res.summary["mcr_ok"] = 1.2 * mcr <= phimn_mid or (phimn_mid >= 2 * mu_mid and vu_ok)
        # shear: Vs required beyond the section limit 8 sqrt(f'c) bw d (ACI 22.5.1.2)
        over = [(r["Vs_req"] - r["Vs_max"], r["xr"]) for rr in res.strength.values() for r in rr if r["Vs_req"] > r["Vs_max"]]
        res.summary["shear_section_ok"] = not over
        # combined shear + torsion cross-section limit (ACI 22.7.7.1 ratio; Zia-Hsu Tu <= phi Tn,max) where
        # torsion is designed (Tu > phi Tth / Tmin), from the critical section inward unless the criteria check
        # within it (Eriksson's CheckShearTorsionWithinCriticalDistance, which then flags it at the support:
        # "Section exceeds geometry limit for torsion")
        tq = []
        for rr in res.strength.values():
            for r in rr:
                if not self._beyond_critical(r["x"]) or abs(r.get("Tu", 0.0)) <= (r.get("Tmin") or 0.0):
                    continue
                if r.get("torsion_geometry_ratio") is not None:
                    tq.append((r["torsion_geometry_ratio"], r["xr"]))
                elif r.get("Tn_max_phi") is not None:
                    tq.append((abs(r["Tu"]) / r["Tn_max_phi"] if r["Tn_max_phi"] > 0 else 99.0, r["xr"]))
        no_core = [r["xr"] for rr in res.strength.values() for r in rr
                   if r.get("torsion_no_core") and self._beyond_critical(r["x"])]
        if no_core:
            res.summary["torsion_no_core_at_xr"] = no_core[0]
            res.messages.append(f"Torsion design required (Tu > phi Tth) at x/L {no_core[0]:.3f}, but the web is too "
                                f"thin for closed ties inside the {self.c.torsion_cover:g} in cover: no closed-tie core")
        if tq:
            w = max(tq)
            basis = self.c.torsion_method if self.c.torsion_method in ("ACI", "Slender") else "PCI"
            res.summary.update({"torsion_section_ratio": w[0], "torsion_section_at_xr": w[1],
                                "torsion_section_ok": w[0] <= 1.0 + 1e-9, "torsion_section_basis": basis})
            if w[0] > 1.0 + 1e-9:
                res.messages.append(f"Section too small for shear + torsion at x/L {w[1]:.3f} (ratio {w[0]:.2f}, "
                                    + {"ACI": "ACI 22.7.7.1", "Slender": "slender spandrel Tu > Tu,max"}.get(
                                        basis, "Zia-Hsu Tu > phi Tn,max")
                                    + "): enlarge the section")
        # provided stirrups: Av >= Av,min where Vu > phi Vc / 2 (ACI 9.6.3.1), and phi Vn >= Vu
        if self.dt.stirrup_zones or self.dt.stirrup_av_per_in > 0:
            rows_all = [r for rr in res.strength.values() for r in rr if self._beyond_critical(r["x"])]
            res.summary["av_min_ok"] = all(r["Av_prov_per_in"] >= r["Av_min_per_in"] - 1e-12 for r in rows_all)
            if not res.summary["av_min_ok"]:
                res.messages.append("Minimum shear reinforcement exceeds provided, Av,min > Av,provided")
        if u > 1.0:
            res.messages.append("Flexure utilization exceeds 1.0, Mu / phiMn > 1.0")
        if not res.summary["mcr_ok"]:
            res.messages.append(f"1.2 Mcr = {1.2 * mcr / 12000:.1f} kip-ft exceeds phiMn = {phimn_mid / 12000:.1f} kip-ft (ACI 9.6.2.1)")
        if sh[0] > 1.0:
            res.messages.append(f"Shear reinforcement required: Vs = {sr['Vs_req'] / 1000:.1f} kip at x/L = {sr['xr']:.3f}")
        if sr.get("d_shear", 0.0) > self.Hc + 1e-6:
            res.messages.append(f"Governing shear at x/L = {sr['xr']:.3f} uses Eriksson's hogging-zone d = "
                                f"{sr['d_shear']:.1f} in, more than the member depth {self.Hc:.1f} in (not conservative; "
                                "criteria.shear_d_hogging = 'conservative' uses max(d, 0.8h))")
        if over:
            res.messages.append(f"Vs required exceeds 8 sqrt(f'c) bw d at x/L = {max(over)[1]:.3f}: enlarge the section (ACI 22.5.1.2)")
        # Eriksson's Mcre in Vci (criteria.vci_mcre = "eriksson") where the dead load alone cracks the
        # bottom fibre: report where it raised Vci above ACI's (negative-Mcre) value
        # (or, under a negative dead-load moment with criteria.shear_d_hogging = "eriksson", above that
        # option's Mcre: the baseline each message names is the value the rule replaced)
        eri_all = [r for rr in res.strength.values() for r in rr if "Vci_aci" in r]
        for base in ("aci", "shear_d_hogging"):
            eri = [r for r in eri_all if r.get("Mcre_base", "aci") == base]
            if not eri:
                continue
            xs_ = [r["xr"] for r in eri]
            dvi = max(r["Vci"] - r["Vci_aci"] for r in eri)
            dvc = max(r["Vc_increase_eriksson_mcre"] for r in eri)
            if base == "aci":
                res.messages.append(
                    f"Vci uses Eriksson's rule Mcre = |Mcr - Md| where the dead load alone cracks the bottom fibre "
                    f"(ACI Mcre < 0) at x/L {min(xs_):.3f}-{max(xs_):.3f}: not conservative, Vci up to "
                    f"{dvi / 1000:.1f} kip and Vc up to {dvc / 1000:.1f} kip above ACI "
                    f"(criteria.vci_mcre = 'aci' keeps the negative Mcre)")
            else:
                res.messages.append(
                    f"Vci uses Eriksson's rule Mcre = |Mcr - Md| under a negative dead-load moment at x/L "
                    f"{min(xs_):.3f}-{max(xs_):.3f}, where the Mcre of criteria.shear_d_hogging = 'eriksson' "
                    f"(bottom fibre, 2 |Md| lower) is negative: not conservative, Vci up to {dvi / 1000:.1f} kip "
                    f"and Vc up to {dvc / 1000:.1f} kip above that Mcre's (criteria.vci_mcre = 'aci' keeps the "
                    f"negative Mcre; criteria.shear_d_hogging = 'conservative' cracks the top fibre instead)")
        # Eriksson's Vi in Vci (criteria.vci_vi = "eriksson") where |Mu| > |Md| but |Vu| < |Vd|: report where
        # Vi = | |Vu| - |Vd| | raised Vci above ACI's Vi = 0 value
        eri = [r for rr in res.strength.values() for r in rr if "Vci_vi_aci" in r]
        if eri:
            xs_ = [r["xr"] for r in eri]
            dvi = max(r["Vci"] - r["Vci_vi_aci"] for r in eri)
            dvc = max(r["Vc_increase_eriksson_vi"] for r in eri)
            res.messages.append(
                f"Vci uses Eriksson's rule Vi = | |Vu| - |Vd| | where |Mu| > |Md| but |Vu| < |Vd| at x/L "
                f"{min(xs_):.3f}-{max(xs_):.3f}: not conservative, Vci up to {dvi / 1000:.1f} kip and Vc up to "
                f"{dvc / 1000:.1f} kip above ACI (criteria.vci_vi = 'aci' takes Vi = 0)")
        # Eriksson's Vp in Vcw (criteria.vp_sign = "magnitude"): report where |net Vp| was counted although the
        # draped strands' vertical component does not oppose the shear (README 36)
        eri = [r for rr in res.strength.values() for r in rr if "Vp_magnitude_gain" in r]
        if eri:
            xs_ = [r["xr"] for r in eri]
            dvp = max(r["Vp_magnitude_gain"] for r in eri)
            res.messages.append(
                f"Vcw counts the draped strands' vertical prestress Vp as a magnitude (Eriksson) where it does not "
                f"oppose the shear at x/L {min(xs_):.3f}-{max(xs_):.3f}: not conservative, Vcw up to "
                f"{dvp / 1000:.1f} kip higher (criteria.vp_sign = 'oppose' counts Vp only where it opposes Vu)")
        if self.has_topping:
            self._hs_summary(res)

    def _hs_summary(self, res):
        """Horizontal shear check row (ACI 16.4, roughened interface), beyond the critical section:
        no ties up to phi 80 lam; ties (Av required, in2/ft) above it; fail where Vuh exceeds the
        shear-friction maximum phi Vnh,max (ACI 22.9.4.4). Summary keys: hs_check, hs_Av_req_max_ft,
        hs_Av_req_at_xr, hs_vuh_limits_psi, hs_status."""
        rows = [r for rr in res.strength.values() for r in rr if "vuh" in r and "hs_limits" in r
                and self._beyond_critical(r["x"])]
        if not rows:
            return
        lo, mid_, hi = rows[0]["hs_limits"]
        v = max(rows, key=lambda r: r["vuh"])
        req = near_max(rows, key=lambda r: r["hs_Av_req_rough_ft"])
        over = [r for r in rows if r["Vuh"] > r["hs_phiVnh_max_rough"] + 1e-6]
        vu = v["vuh"]
        lim = (f"phi*80 = {lo:.0f}, phi*260 = {mid_:.0f}, phi*500 = {hi:.0f} psi"
               if self.c.hs_method != "PCI" else "PCI Design Handbook 5.3.5")
        if over:
            w = max(over, key=lambda r: r["Vuh"] / r["hs_phiVnh_max_rough"])
            status, ok = "fail", False
            detail = (f"Vuh {w['Vuh'] / 1000:.1f} kip > phi Vnh,max {w['hs_phiVnh_max_rough'] / 1000:.1f} kip "
                      f"at x/L {w['xr']:.3f} (ACI 22.9.4.4): enlarge the interface or topping")
        elif req["hs_Av_req_rough_ft"] > 0:
            status, ok = "ties required", True
            how = ("shear friction (ACI 16.4.4.2(c)/22.9)" if vu > hi or self.c.hs_method == "PCI"
                   else "Table 16.4.4.2 ties" if vu > mid_ else "minimum ties (ACI 16.4.6.1)")
            detail = (f"vuh {vu:.0f} psi ({lim}): roughened surface, ties Av {req['hs_Av_req_rough_ft']:.3f} in2/ft "
                      f"at x/L {req['xr']:.3f}, {how}")
        else:
            status, ok = "ok", True
            detail = f"vuh {vu:.0f} psi <= phi*80 = {lo:.0f} psi: no ties (roughened surface)"
        res.summary.update({"hs_status": status, "hs_Av_req_max_ft": req["hs_Av_req_rough_ft"],
                            "hs_Av_req_at_xr": req["xr"], "hs_vuh_limits_psi": (lo, mid_, hi),
                            "hs_check": {"ok": ok, "status": status, "detail": detail}})
        if status != "ok":
            res.messages.append(f"Horizontal shear: {detail}")

    def _beyond_critical(self, x):
        dt = self.dt
        if self.c.check_shear_within_critical:
            return True
        # only the zone within the critical distance of each support is skipped (overhangs are checked); h/2
        # from the face of each support, with that bearing's own pad length
        sa, sb = dt.bearing_start, self.L - dt.bearing_end
        return (abs(x - sa) >= dt.bearing_length / 2 + self.H / 2 - 1e-6
                and abs(x - sb) >= dt.bearing_length_at_end / 2 + self.H / 2 - 1e-6)

    def cracking_moment(self, i, res):
        """Total moment at first cracking of the bottom fibre (composite), lb-in:
        Mnc + Sb,c (fr + fpe - Mnc / Sb,nc). With criteria.cracked_prestress = "eriksson" (.ebf imports)
        it is staged, as Eriksson Beam's Cracking.CrackingMoment (README 17): where the non-composite
        load alone cracks the precast (Mnc > Sb,nc (fr + fpe)) it is the moment that cracks it,
        Sb,nc (fr + fpe) - the larger of the two."""
        rows = next(iter(res.combos.values()))
        r = rows[i]
        P = r["P"]
        # recover the eccentric prestress at this point
        x = r["x"]
        nc, cp = self.section_at(x)
        st = self._ps_inplace[i]
        _, ycg = self.strand_force(x, st["fse_i"], st["lt"])
        e = nc.yb - ycg
        fpe = P / nc.A + P * e / nc.Sb
        beam = self.beam_for("inplace")
        Mnc = sum(beam.VM(self.case_loading(k), x)[1] for k in ("SW", "Dt", "Dnc"))
        fr = self.c.fr * self.dt.concrete.lightweight_lambda * math.sqrt(self.dt.concrete.fc)
        u = getattr(nc, "u", None)
        if u is not None and not self.has_topping and P:
            # biaxial stresses are linear in M: first vertex to reach fr sets the cracking moment
            xcg = self.strand_xcg(x, st["lt"])
            s0 = u.sigma(P, xcg, ycg, 0.0)
            s1 = u.sigma(P, xcg, ycg, 1.0)
            cands = [(fr - a) / (b - a) for a, b in zip(s0, s1) if b - a > 1e-15]
            return min(cands) if cands else float("inf")
        if res.strength and next(iter(res.strength.values()))[i]["Mu"] < -1e-6:
            # hogging: first cracking of the top fibre of the composite section (negative moment)
            ps_top = -P / nc.A + P * e / nc.St - Mnc / nc.St      # tension + at the top of the precast
            return Mnc - (fr - ps_top) * cp.I / (self.Hc - cp.yb)
        mcr = Mnc + cp.Sb * (fr + fpe - Mnc / nc.Sb)
        if getattr(self.c, "cracked_prestress", "consistent") == "eriksson":
            mcr = max(mcr, nc.Sb * (fr + fpe))
        return mcr

    # ------------------------------------------------------------ long-term deflections (PCI multipliers)

    def inplace_deflections(self, beam, ps, ps_rel, loads):
        dm = self.c.deflection
        topped = self.has_topping
        mid = self.L / 2
        Ec, Eci = self.Ec, self.Eci
        ps_cam = self.prestress_state("camber", beam)
        # deflections at midspan (first) and at every analysis point (overhang tips included)
        self._defl_x = [mid] + [r * self.L for r in self.xr]
        D = lambda k: self._deflect(beam, k, self._defl_x, inplace=True)
        p_ps = D(self._ps_curvature(ps_cam, Eci))
        base_ps_release = self._deflect(beam, self._ps_curvature(ps_rel, Eci), mid)
        p_sw = D(self._load_curvature(beam, loads["SW"], Eci))
        p_dt = D(self._load_curvature(beam, loads["Dt"], Ec))
        p_dnc = D(self._load_curvature(beam, loads["Dnc"], Ec))
        sus = Loading()
        for k in self.sustained:
            sus = sus + loads[k]
        p_dc = D(self._load_curvature(beam, sus, Ec, True))
        base_ps, base_sw, base_dt, base_dnc, base_dc = p_ps[0], p_sw[0], p_dt[0], p_dnc[0], p_dc[0]
        m_ps = dm.inplace_camber_topped if topped else dm.inplace_camber
        m_sw = dm.inplace_sw_topped if topped else dm.inplace_sw
        dead_p = [m_ps * a + m_sw * b + dm.inplace_topping * c + dm.inplace_dl * d + dm.inplace_dl * e
                  for a, b, c, d, e in zip(p_ps, p_sw, p_dt, p_dnc, p_dc)]
        dead = dead_p[0]
        # criteria.total_defl_dead = "combination" (Eriksson Beam, .ebf imports): the long-term dead-load
        # deflections of each combination's total are scaled by its dead-load factor (0.6D: 0.6), a sustained
        # roof load by its R factor (absent from 1.0D); the camber is not scaled. "full" (default): the
        # dead-load deflection is that of the full sustained load in every combination (ACI 318-14 24.2).
        dead_c = {}
        if getattr(self.c, "total_defl_dead", "full") == "combination":
            p_own = {k: D(self._load_curvature(beam, loads[k], Ec, True)) for k in self.sustained}
            for combo in self.combos("service"):
                fd = self.combo_factor(combo, "Dc")
                fo = {k: self.combo_factor(combo, k) for k in self.sustained if k != "Dc"}
                dead_c[combo.label] = [
                    m_ps * p_ps[j] + fd * (m_sw * p_sw[j] + dm.inplace_topping * p_dt[j] + dm.inplace_dl * p_dnc[j]
                                           + dm.inplace_dl * p_own["Dc"][j])
                    + sum(f * dm.inplace_dl * p_own[k][j] for k, f in fo.items())
                    for j in range(len(p_ps))]
        live = {}
        live_p = {}      # live-load deflection (the live check)
        trans_p = {}     # deflection of every transient load of the combination (the total check)
        dfps = {}
        cfrac = {}       # cracked fraction f of the bilinear deflection of every transient load
        # criteria.live_defl_cases = "L" (Eriksson Beam, .ebf imports): the live-load deflection is that of
        # the floor live load L alone (its patterns included); roof, wind and seismic loads of the combination
        # count in the total deflection only. "all" (default): every transient load in both.
        only_l = getattr(self.c, "live_defl_cases", "all") == "L"
        # Eriksson's stage-wise cracking of the dead-load deflection (.ebf imports; README 17): each
        # combination's dead-load profile takes the cracked share of its Dnc, topping-weight and composite
        # dead-load stages
        staged = self._staged_cracking() and bool(dead_c)
        sfrac = {}       # cracked fraction of every loading stage (Dnc, topping weight, composite dead, transient)
        for combo in self.combos("service"):
            ld, ld_l, other = Loading(), Loading(), False
            for k in self.live_cases:
                if k in self.sustained:
                    continue
                f = self.combo_factor(combo, k)
                if f:
                    ld = ld + loads[k].scaled(f)
                    if k in L_CASES:
                        ld_l = ld_l + loads[k].scaled(f)
                    else:
                        other = other or bool(loads[k].segments or loads[k].points or loads[k].moments)
            self._last_cracked_fraction = 0.0
            psc = getattr(self, "_ps_service", {}).get(combo.label, ps)   # live-load regain (README 42)
            trans_p[combo.label] = self._live_deflection(beam, ld, psc, loads, combo=combo)
            dfps[combo.label] = self._last_dfps
            cfrac[combo.label] = self._last_cracked_fraction
            # the transient stage's fraction; also where the combination has no transient load (1.0D: no
            # deflection depends on it) with Eriksson's stage rule (live_defl_cracked = "bilinear": from zero
            # stress where the prestress and the non-composite dead load alone crack the member, else 1 where
            # the sustained load cracks it; README 17), but not on the unsymmetric riser's biaxial branch,
            # whose empty stage is not modelled (README 18)
            loaded = any(abs(beam.VM(ld, st["x"])[1]) > 1e-6 for st in ps)
            empty_ok = (getattr(self.c, "live_defl_cracked", "") == "bilinear"
                        and not (self.dt.unsymmetric_bending and not self.has_topping))
            sfrac[combo.label] = [None, None, None, cfrac[combo.label] if loaded or empty_ok else None]
            if staged:
                fk, d_cr = self._dead_stage_cracking(beam, psc, loads, combo, self._last_icr_points, ld)
                sfrac[combo.label][:3] = fk
                dead_c[combo.label] = [a + b for a, b in zip(dead_c[combo.label], d_cr)]
            # the floor live load's share, in the cracked state of the combination's whole transient load
            live_p[combo.label] = (self._live_deflection(beam, ld, psc, loads, part=ld_l, combo=combo)
                                   if only_l and other else trans_p[combo.label])
            live[combo.label] = live_p[combo.label][0]
        # erection: PCI multipliers on release camber, self weight and non-composite dead load placed before erection
        erect = {"camber": dm.erection_camber * base_ps_release, "sw": dm.erection_sw * (base_sw + base_dnc)}
        return {"release_camber_in": base_ps_release + base_sw, "base_ps_in": base_ps, "base_sw_in": base_sw,
                "base_topping_in": base_dt, "base_dnc_in": base_dnc, "base_dc_in": base_dc,
                "erection_net_in": erect["camber"] + erect["sw"],
                "dead_longterm_in": dead, "live_in": live, "delta_fps": dfps,
                "cracked_fraction": cfrac,   # f of the bilinear live deflection, per combination
                # per combination, the cracked fraction of each loading stage: Dnc, topping weight,
                # composite dead load (Eriksson's staged rule only, else None) and the transient loads
                # (cracked_fraction); None where the stage has no load
                "stage_cracked_fraction": sfrac,
                "profile_x": self._defl_x[1:], "dead_profile_in": dead_p[1:],
                "live_profile_in": {k: v[1:] for k, v in live_p.items()},
                "transient_profile_in": {k: v[1:] for k, v in trans_p.items()},
                "dead_profile_by_combo_in": {k: v[1:] for k, v in dead_c.items()},
                "multipliers": {"ps": m_ps, "sw": m_sw, "topping": dm.inplace_topping, "dl": dm.inplace_dl}}

    def _fibre_section(self):
        if not hasattr(self, "_fibres"):
            from .cracked import FibreSection
            dt = self.dt
            self._fibres = FibreSection(self.geom, self.top_polys if self.has_topping else [], self.n_top,
                                        dt.strands, self.Ec, self.Eps)
        return self._fibres

    def _sustained_composite_moment(self, x):
        """Moment of the sustained loads carried by the composite section (Dc, and R when roof load is
        not treated as live), unfactored."""
        cache = self.__dict__.setdefault("_mdc_cache", {})
        key = round(x, 9)
        if key not in cache:
            beam = self.beam_for("inplace")
            cache[key] = sum(beam.VM(self.case_loading(k), x)[1] for k in self.sustained)
        return cache[key]

    def cracked_point(self, i, st, Mnc, Mdc, Mc_total, fr=None, top=False):
        """Stage-2 curvature and delta fps at analysis point i under composite moment Mc_total
        (strain compatibility, no concrete tension once the bottom fibre exceeds fr; fr = 0 gives
        Eriksson's delta fps, computed with a no-tension section wherever the bottom is in tension).
        top=True (Eriksson's analysis only, its Service.DeltaFps and CompositeCracked): a hogging point
        (total moment < 0) is analysed from its top face (_eriksson_cracked; README item 17).

        Stage 1 (precast, elastic): the prestress Aps min(fse, fdc), fdc = fse + n |fc| at the strand
        centroid under the prestress and all sustained loads, and Mnc. Bonded bars carry, besides their
        elastic share, the compression they pick up from the concrete's shrinkage and creep,
        (SH + CR) Es / Eps (the strands' loss components); it relieves the concrete precompression.
        With criteria.cracked_prestress = "eriksson" (.ebf imports) the point is analysed instead as
        Eriksson Beam does (_eriksson_cracked: one strain profile, decompression from the loss
        stresses, a fictitious topping force, its neutral-axis bisection; README item 17)."""
        x = st["x"]
        nc, cp = self.section_at(x)
        P, ycg = st["P"], st["ycg"]
        e = nc.yb - ycg
        if fr is None:
            fr = self.c.fr * self.dt.concrete.lightweight_lambda * math.sqrt(self.dt.concrete.fc)
        fb = -P / nc.A - P * e / nc.Sb + Mnc / nc.Sb + Mc_total / cp.Sb
        self._last_fb = fb
        eriksson = getattr(self.c, "cracked_prestress", "consistent") == "eriksson"
        # unsymmetric sections stay elastic (I_eff); the fibre model assumes symmetric bending.
        # Eriksson's analysis decides cracking itself (fr = 0: no gross-section test)
        cracked = (fb > fr or (eriksson and fr <= 0)) and P > 0 and getattr(nc, "u", None) is None
        self._last_bar_stress = []
        self._last_Icr = cp.I
        self._last_crack_face = "bottom" if cracked else None   # the cracked face (_eriksson_cracked: "top")
        if not cracked:
            return Mc_total / (self.Ec * cp.I), 0.0, False
        if eriksson:
            return self._eriksson_cracked(st, nc, cp, Mnc, Mc_total, top=top)
        fs = self._fibre_section()
        n = self.Eps / self.Ec
        # the precast carries Aps min(fse, fdc) (fdc: decompression stress of the strands under the
        # prestress, the non-composite loads and the sustained composite loads)
        Ms = self._sustained_composite_moment(x)
        f_cg = -P / nc.A + (P * e - Mnc) * (ycg - nc.yb) / nc.I - Ms * (ycg - cp.yb) / cp.I
        Aps = sum(s.area * self.bond_fraction(s, x, lt_s) for s, lt_s in zip(self.dt.strands, st["lt"]))
        P_dc = P - Aps * n * f_cg
        P = min(P, P_dc)
        # bonded bars: compression from the concrete's shrinkage and creep (an external force on the concrete)
        L = st.get("losses", {})
        long_term = L.get("SH", 0.0) + L.get("CR", 0.0)
        bar_list = [self.dt.bars[j] for j in self.bars_at(x)]
        f_b0 = [-long_term * self.bar_steel(b).Es / self.Eps for b in bar_list]
        Fb = sum(b.area * f for b, f in zip(bar_list, f_b0))
        Mb = sum(b.area * f * (nc.yb - b.y) for b, f in zip(bar_list, f_b0))
        sig1 = lambda y: -(P + Fb) / nc.A + (P * e + Mb - Mnc) * (y - nc.yb) / nc.I
        fs1 = []
        for s in self.dt.strands:
            f = self.bond_fraction(s, x, st["lt"][len(fs1)])
            fs1.append(st["fse_i"][len(fs1)] * f + n * (-Mnc * (s.y_at(x) - nc.yb) / nc.I) * (1 if f > 0 else 0))
        bars = [(b.y, b.area, self.bar_steel(b).Es, self.bar_steel(b).Es / self.Ec * sig1(b.y) + f0)
                for b, f0 in zip(bar_list, f_b0)]
        k, e0, fsl = fs.response(sig1, fs1, Mc_total, True, cp.yb, [s.y_at(x) for s in self.dt.strands], bars)
        self._last_bar_stress = [(self.dt.bars[j], f) for j, f in zip(self.bars_at(x), fs.last_bar_stresses)]
        if fs.last_props[2] > 0:
            self._last_Icr = fs.last_props[2]
        # delta fps: strand stress at the strand centroid beyond decompression of the concrete there
        A = sum(s.area for s, f in zip(self.dt.strands, fs1) if f > 0)
        f_cg = sum(s.area * v for s, v, f in zip(self.dt.strands, fsl, fs1) if f > 0) / A if A else 0.0
        f1_cg = sum(s.area * v for s, v in zip(self.dt.strands, fs1) if v > 0) / A if A else 0.0
        fdc = f1_cg + n * (-sig1(ycg))
        return k, f_cg - fdc, True

    def _eriksson_section(self):
        if not hasattr(self, "_eri_section"):
            from .cracked import TransformedCrackedSection
            g = self.geom
            regions = [(g.solids, g.voids, 1.0)]
            if self.has_topping and self.top_polys:
                regions.append((self.top_polys, [], self.n_top))
            self._eri_section = TransformedCrackedSection(regions, g.ymin, self.Hc if self.has_topping else self.H)
        return self._eri_section

    def _eriksson_cracked(self, st, nc, cp, Mnc, Mc_total, top=False):
        """Eriksson Beam's cracked analysis (criteria.cracked_prestress = "eriksson"; found black-box
        on Service.DeltaFps and SectionProperties.CompositeCracked, README item 17):

        - one linear strain profile over the whole height (precast and topping), concrete in compression
          only, under the total moment Mnc + Mc; strain zero at decompression;
        - each bonded strand at its decompression stress f (fse_i + n (fcir + fcds)), f the transferred
          fraction, fcir / fcds the loss calculation's concrete stresses at the strand centroid (manual
          losses: the stress n (fcir - fcds) = CR / Kcr implied by the manual creep loss); bonded bars
          prestrained by the concrete's shrinkage and creep, -(SH + CR) Es / Eps x developed fraction;
        - a topped member also carries a fictitious axial force R and moment R ym + n_top k I_own for
          the topping, which the single profile would load with the precast's stage-1 stresses: the
          topping as a rectangle over its full depth T (thickness + haunch) with its true area A_top,
          ym its mid-depth, sigma1(y) the stress on the transformed precast under the effective
          prestress and Mnc, k = d sigma1 / dy, R = n_top A_top sigma1(ym), I_own = A_top T^2 / 12;
        - the neutral axis by bisection on its depth until the concrete stress there is below 1 psi
          (TransformedCrackedSection); delta fps = n x the concrete stress at the strand centroid;
        - the cracked I (Icr, Eriksson's CompositeCracked Izz) not below ERIKSSON_ICR_FLOOR = 5 % of the
          uncracked transformed composite I (binding on lightly or top-prestressed members whose
          compression zone and strands give almost no I; delta fps and the curvature are the profile's).
        The point is cracked when the uncracked transformed section has tension at the bottom.
        top=True (Eriksson's face rule, its Service.DeltaFps and CompositeCracked; README item 17): the
        face is that of the point's total moment Mnc + Mc - at a hogging point (< 0) the top. The point
        is then cracked when that section has tension at the top, and analysed as the mirror image - the
        concrete below the axis in compression, the same steel, floor and delta fps (n x the concrete
        stress at the strand force centroid), its Height c the bisection variable over [T, h] with
        the axis at c - T above the bottom (T the topping depth, 0 untopped: the axis within the precast)
        - without the topping force; a hogging point with tension at the bottom only is not cracked, nor
        a topped one whose precast has no tension with the axis at its top (the topping alone in tension).
        The crack-control rows use it (_crack_control); the cracked deflections take the same top-face
        analysis at hogging points only with criteria.hogging_defl_icr = "eriksson" (_hogging_cracked_I).
        Returns (curvature of Mc_total, delta fps, cracked)."""
        Ec = self.Ec
        n = self.Eps / Ec
        P, ycg = st["P"], st["ycg"]
        steel, bar_list = self._eriksson_steel(st)
        ns = len(steel) - len(bar_list)
        N, M = 0.0, Mnc + Mc_total
        # hogging: below zero by more than round-off (at an inflection point that falls on an analysis point
        # Eriksson's own Mz is a round-off +-1e-3 lb-in, and it runs no top-face analysis there)
        top = top and M < -1e-6 * max(1.0, abs(Mnc) + abs(Mc_total))
        if self.has_topping and self.top_polys and not top:
            A_top = sum(sec.polygon_terms(p)[0] for p in self.top_polys)
            T = self.Hc - self.H
            ym = self.H + T / 2
            e = nc.yb - ycg
            k = (P * e - Mnc) / nc.I
            sig1 = -P / nc.A + k * (ym - nc.yb)
            R = self.n_top * A_top * sig1
            N, M = R, M - (R * ym + self.n_top * k * A_top * T * T / 12.0)
        # top-cracked on a topped member: Eriksson's bisection runs its Height over [T, h], the trial axis the
        # topping depth T below it - anywhere in the precast, never in the topping; uncracked where an axis at
        # the precast's top has no tension there (README item 17)
        tcs = self._eriksson_section()
        cracked, c, A, cy, I, sig = tcs.analyse(steel, N, M, top=top,
                                                top_offset=self.Hc - self.H if top and self.has_topping else 0.0)
        self._last_crack_face = tcs.face
        I = max(I, ERIKSSON_ICR_FLOOR * cp.I)
        self._last_cracked_props = (A, cy, I, c)
        if not cracked:
            return Mc_total / (Ec * cp.I), 0.0, False
        self._last_Icr = I
        self._last_bar_stress = [(b, f0 + nb * sig(y)) for b, (y, a, nb, f0, wd) in zip(bar_list, steel[ns:])]
        # curvature of the composite moment: the profile's curvature less that of the uncracked section
        # without it (the profile is counted from decompression, the stage-2 curvature from Mc = 0)
        tcs = self._eriksson_section()
        sig0 = tcs.state(tcs.ybot - 1e-6, steel, N, M - Mc_total)[3]
        return (sig(0.0) - sig(1.0) - sig0(0.0) + sig0(1.0)) / Ec, n * sig(ycg), True

    def _eriksson_steel(self, st, precast_only=False):
        """Steel of Eriksson's cracked analysis at st["x"] (_eriksson_cracked): (y, area, modular ratio,
        stress at zero strain, weight of the concrete it displaces) of every bonded strand, then of every
        bonded bar (precast_only: the bars in the precast only); and the bars' list."""
        x = st["x"]
        Ec, Eps = self.Ec, self.Eps
        n = Eps / Ec
        L = st.get("losses", {})
        lo = self.c.losses
        if lo.method.upper() == "MANUAL":
            sl = L.get("CR", 0.0) * Ec / (lo.Kcr * Eps) if lo.Kcr else 0.0
        else:
            sl = L.get("fcir", 0.0) + L.get("fcds", 0.0)
        steel = []
        for s, fse, lt_s in zip(self.dt.strands, st["fse_i"], self._each(st["lt"])):
            f = self.bond_fraction(s, x, lt_s)
            # a strand at its debond point (f = 0) is in the section as steel without prestress, as in
            # the uncracked section (_bonded_key, past_debond: with debond_point_test = "fraction" not at an end
            # debond point whose x/L rounds past 1 - de/L; README items 17, 41)
            if f > 0 or self.past_debond(s, x):
                steel.append((s.y_at(x), s.area, n, f * (fse + n * sl), 1.0))
        long_term = L.get("SH", 0.0) + L.get("CR", 0.0)
        bar_list = [self.dt.bars[j] for j in self.bars_at(x)]
        if precast_only:
            bar_list = [b for b in bar_list if b.y <= self.H]
        for b in bar_list:
            Es_b = self.bar_steel(b).Es
            # a bar in the topping: developed in the topping concrete (bar_ld); it displaces concrete at the
            # precast's modulus like every other steel here, not the topping's (Eriksson, probes "PR DT bars
            # topping6 y33 / y37" and "DT bars topping": Icr and delta fps exact with 1.0, up to 0.7 % off with
            # n_top; README 30)
            dv = self.bar_developed(b, x, self.dt.concrete.fc)
            steel.append((b.y, b.area, Es_b / Ec, -long_term * Es_b / Eps * dv, 1.0))
        return steel, bar_list

    def _staged_cracking(self):
        """Eriksson Beam's stage-wise cracked dead-load deflection (README 17) is on with its cracked
        analysis (cracked_prestress = "eriksson"), its bilinear live rule (live_defl_cracked =
        "bilinear") and each combination's own dead load (total_defl_dead = "combination"): the .ebf
        import's options."""
        c = self.c
        return (getattr(c, "cracked_prestress", "") == "eriksson" and getattr(c, "live_defl_cracked", "") == "bilinear"
                and getattr(c, "total_defl_dead", "") == "combination")

    def _defl_fr(self):
        """fr of the cracked live / total deflection (every stage's cracked fraction): 7.5 lambda sqrt(f'c)
        (ACI 24.2.3.5); Eriksson's without lambda (criteria.lambda_rules = "eriksson", README 23)."""
        con = self.dt.concrete
        lam = 1.0 if getattr(self.c, "lambda_rules", "conservative") == "eriksson" else con.lightweight_lambda
        return self.c.fr * lam * math.sqrt(con.fc)

    def _topping_crack_fr(self, st, whole):
        """The cracking stress of the stage fractions at st["x"] where the combination cracks the TOP of the
        composite topping (README 17, sub-item "A transient stage that cracks the topping"): the topping's fr,
        7.5 lambda sqrt(f'c,topping) (no lambda with lambda_rules = "eriksson"), where the combination's whole
        service state whole = (non-composite, composite) moments puts the top of the topping over it and the
        precast there is not Class C (its tension at or under class_t sqrt(f'c)); None elsewhere, untopped,
        on unsymmetric sections, without prestress, and unless live_defl_cracked = "bilinear" (.ebf imports)."""
        if (getattr(self.c, "live_defl_cracked", "") != "bilinear" or not self.has_topping or st["P"] <= 0
                or getattr(self.section_at(st["x"])[0], "u", None) is not None):
            return None
        eri = getattr(self.c, "lambda_rules", "conservative") == "eriksson"
        tcon, con = self.dt.topping.concrete, self.dt.concrete
        frt = self.c.fr * (1.0 if eri else tcon.lightweight_lambda) * math.sqrt(tcon.fc)
        fb, ft, ftt = self.stresses(st["x"], st["P"], st["ycg"], whole[0], whole[1], True)
        if ftt > frt and max(fb, ft) <= self.c.class_t * (1.0 if eri else con.lightweight_lambda) * math.sqrt(con.fc):
            return frt
        return None

    def _nc_dead_cracks_topping(self, beam, ps, loads, fd):
        """Whether the prestress and the combination's whole non-composite dead load (fd x (SW + Dt + Dnc))
        alone put a precast vertex below the composite centroid over the topping's fr at some in-place
        station (README 17, "A transient stage that cracks the topping"); False untopped and unless
        live_defl_cracked = "bilinear"."""
        if getattr(self.c, "live_defl_cracked", "") != "bilinear" or not self.has_topping:
            return False
        eri = getattr(self.c, "lambda_rules", "conservative") == "eriksson"
        tcon = self.dt.topping.concrete
        frt = self.c.fr * (1.0 if eri else tcon.lightweight_lambda) * math.sqrt(tcon.fc)
        y0 = self.geom.ymin
        for i, st in enumerate(ps):
            P = st["P"]
            if P <= 0 or not self._in_place_station(i):
                continue
            Mnc = fd * sum(beam.VM(loads[k], st["x"])[1] for k in ("SW", "Dt", "Dnc"))
            nc, cp = self.section_at(st["x"])
            e = nc.yb - st["ycg"]
            for poly in self.geom.solids:
                for vx, vy in poly:
                    if vy - y0 < cp.yb - 1e-9 and -P / nc.A + (Mnc - P * e) * (nc.yb - (vy - y0)) / nc.I > frt:
                        return True
        return False

    def _nc_cracked_I(self, st, Mnc):
        """Eriksson's NonCompositeCracked Izz at st["x"] (README 17): its cracked analysis
        (_eriksson_cracked) of the precast alone - the same strand and precast-bar prestrains, no
        topping force - under the non-composite moment Mnc, not below ERIKSSON_ICR_FLOOR = 5 % of the
        uncracked transformed precast I (as _eriksson_cracked); the uncracked transformed precast I
        where the precast stays uncracked, has no prestress or no sagging moment."""
        nc = self.section_at(st["x"])[0]
        if Mnc < 0 and self._hogging_icr_on():
            # hogging (criteria.hogging_defl_icr = "eriksson"): the precast's top-cracked section under Mnc
            return self._hogging_cracked_I(st, Mnc, precast_only=True) or nc.I
        if st["P"] <= 0 or Mnc <= 0 or getattr(nc, "u", None) is not None:
            return nc.I
        if not hasattr(self, "_eri_nc_section"):
            from .cracked import TransformedCrackedSection
            g = self.geom
            self._eri_nc_section = TransformedCrackedSection([(g.solids, g.voids, 1.0)], g.ymin, self.H)
        steel, _ = self._eriksson_steel(st, precast_only=True)
        cracked, _c, _A, _cy, I, _sig = self._eri_nc_section.analyse(steel, 0.0, Mnc)
        return max(I, ERIKSSON_ICR_FLOOR * nc.I) if cracked else nc.I

    def _hogging_icr_on(self):
        """Eriksson's top-cracked section at hogging points in the cracked deflection (README 17): with
        criteria.hogging_defl_icr = "eriksson" (.ebf imports), its cracked analysis (cracked_prestress =
        "eriksson") and the bilinear Icr(x) (live_defl_cracked = "bilinear")."""
        c = self.c
        return (getattr(c, "hogging_defl_icr", "uncracked") == "eriksson"
                and getattr(c, "cracked_prestress", "") == "eriksson"
                and getattr(c, "live_defl_cracked", "") == "bilinear")

    def _hogging_cracked_I(self, st, M, precast_only=False):
        """Eriksson Beam's cracked section at a hogging point (README item 17; its CompositeCracked Izz
        where the combination's total moment M is negative, its NonCompositeCracked of a topped member under
        a negative non-composite moment with precast_only): the mirror image of _eriksson_cracked -
        one linear strain profile, the precast's concrete in compression below the neutral axis (the
        topping, on the tension side, has no part in it and no fictitious force), every bonded strand at
        its decompression prestress and every bonded bar at its shrinkage / creep prestrain (the precast's
        bars only with precast_only), the steel displacing the concrete below the axis; the axis anywhere in
        the precast, by the bisection of the crack-control rows' top-face analysis (_eriksson_cracked with
        top=True: TransformedCrackedSection.analyse(top=True), its Height over [T, h] on a topped member)
        until the concrete stress there is below 1 psi; cracked when the uncracked section has tension at
        the top (on a topped member also at the precast's top with the axis there). Its I is not below
        ERIKSSON_ICR_FLOOR x the uncracked transformed composite I (the precast's with precast_only).
        Eriksson reports CompositeCracked's Height as c plus the topping depth on a topped member,
        NonCompositeCracked's as c (the precast's H where uncracked). None where the section stays
        uncracked, M >= 0 (the caller leaves out a round-off moment, as _eriksson_cracked's face rule), there
        is no prestress or the section is unsymmetric (no cracked analysis, as in sagging)."""
        nc, cp = self.section_at(st["x"])
        if st["P"] <= 0 or M >= 0 or getattr(nc, "u", None) is not None:
            return None
        steel, _ = self._eriksson_steel(st, precast_only=precast_only)
        if precast_only:
            if not hasattr(self, "_eri_nc_section"):
                from .cracked import TransformedCrackedSection
                g = self.geom
                self._eri_nc_section = TransformedCrackedSection([(g.solids, g.voids, 1.0)], g.ymin, self.H)
            tcs, T = self._eri_nc_section, 0.0
        else:
            tcs, T = self._eriksson_section(), (self.Hc - self.H if self.has_topping else 0.0)
        cracked, _c, _A, _cy, I, _sig = tcs.analyse(steel, 0.0, M, top=True, top_offset=T)
        if not cracked:
            return None
        return max(I, ERIKSSON_ICR_FLOOR * (nc.I if precast_only else cp.I))

    def _in_place_station(self, i):
        """Station i is one of the in-place stage's own (self.inplace_xr; every station when None)."""
        return self.inplace_xr is None or round(self.xr[i], 9) in self.inplace_xr

    def _stage_crack_ratio(self, st, start, end, fr, gate=None, live=False, flat=False, dead_cracks=False):
        """Eriksson Beam's cracked fraction of one loading stage at st["x"] before its max over the
        member and the 0..1 clamp (percentCracked, README 17):

            (se - fr) / (se - ss),

        se the bottom-fibre stress at the end of the stage, ss the stress at its start, the largest over
        the vertices of the precast's outline below the centroid of the transformed composite section
        (the transformed precast's when untopped) - the bottom, or on an inverted tee / L beam the
        ledge top where the stage starts hogging (the
        prestress bending the precast up). Stresses staged: the non-composite moment on the transformed
        precast, the composite moment on the composite section, the prestress P at its eccentricity.
        Where the combination's service stress cracks the bottom fibre, the prestress's lateral bending
        (lateral_ps_tension, README 18) is added at every vertex (se at the worst bottom corner). With
        the start at the bottom this is (Ma - Mcr) / M_stage.

        live (the live-load stage): where the prestress and the whole non-composite dead load - self weight,
        topping weight and Dnc with the combination's dead-load factor, start[0]; the lateral term added
        where the stage's end cracks the bottom - already exceed fr at one of those vertices (the
        prestress tensioning the bottom: strands above the centroid), Eriksson measures the live stage
        from zero stress instead, (se - fr) / se (found black-box on top-strand spandrels and members with
        Dnc / a topping, README 17; the dead-load stages keep (se - fr) / (se - ss)).
        flat (with live: the transient stage at a point where it does not sag - no transient load, the 1.0D
        combinations, or an upward one, wind suction or uplift): the same zero-stress start where that gate
        holds, whatever the sign of the stage's moment, and elsewhere 1 where the stage's end leaves the bottom
        over fr - the stage starts and ends cracked (README 17); None where its end is at or below fr.
        start, end: (non-composite, composite) moments. gate: the (non-composite, composite) moments of
        the combination's whole service load - dead and transient - whose bottom stress (without the
        term) above fr adds the term (README 17, 18: a dead-load stage of a combination its transient
        load cracks takes it, also where the dead load alone stays below fr) and at or below fr leaves
        the dead-load stage uncracked (None: a negative transient load keeping the combination under fr);
        the stage's end by default (the transient stage, the last). None where the stage does not raise
        the stress (se <= ss) or there is no prestress.
        Where the combination (gate, else end) cracks the top of the composite topping and the precast there
        is not Class C (_topping_crack_fr; .ebf imports), every stage takes the topping's fr in place of fr,
        on the same precast stresses, and a dead-load stage is not gated; the transient stage there is
        (se - fr_top) / se where the prestress and the non-composite dead load alone exceed fr_top (0 where se
        is at or below it), elsewhere 1 if dead_cracks (the combination's non-composite dead load cracks the
        bottom somewhere against fr_top: _nc_dead_cracks_topping), else none (README 17)."""
        P = st["P"]
        if P <= 0:
            return None
        x = st["x"]
        nc, cp = self.section_at(x)
        e = nc.yb - st["ycg"]
        y0 = self.geom.ymin
        frt = self._topping_crack_fr(st, gate if gate is not None else end)
        if frt is not None:
            fr, gate = frt, None

        def sv(y, m):
            return -P / nc.A + (m[0] - P * e) * (nc.yb - (y - y0)) / nc.I + m[1] * (cp.yb - (y - y0)) / cp.I
        if getattr(nc, "u", None) is not None:
            verts = [(0.0, y0)]        # unsymmetric sections: the bottom fibre (biaxial elsewhere)
        else:
            # the precast's vertices below the composite transformed centroid (the precast's untopped)
            verts = [(vx, vy) for poly in self.geom.solids for vx, vy in poly if vy - y0 < cp.yb - 1e-9]
        # a dead-load stage cracks only where the combination's whole service stress (gate: dead load plus its
        # own transient load, without the term) is above fr - none where a negative transient load (uplift,
        # wind suction) keeps the combination at or below fr, whatever the stage's own end stress (README 17)
        if gate is not None and sv(y0, gate) <= fr:
            return None
        se = sv(y0, end)
        lat = self._lateral_ps_term(x, st) if sv(y0, end if gate is None else gate) > fr else None
        if lat is not None:
            se += max(lat(vx) for vx, vy in verts if vy <= y0 + 1e-9)
            ss = max(sv(vy, start) + lat(vx) for vx, vy in verts)
        else:
            ss = max(sv(vy, start) for vx, vy in verts)
        if live and frt is not None:
            # the transient stage where the combination cracks the topping's top (README 17)
            s0 = max(sv(vy, (start[0], 0.0)) + (lat(vx) if lat is not None else 0.0) for vx, vy in verts)
            if s0 > fr:
                return (se - fr) / se if se > fr else None
            return 1.0 if dead_cracks else None
        if live and se > fr:
            s0 = max(sv(vy, (start[0], 0.0)) + (lat(vx) if lat is not None else 0.0) for vx, vy in verts)
            if s0 > fr:
                return (se - fr) / se
            if flat:
                return 1.0      # a stage that does not sag here, starting and ending cracked
        if se <= ss:
            return None
        return (se - fr) / (se - ss)

    def _deflect_points(self, beam, xs, ks):
        """Deflections at self._defl_x from curvatures ks at the points xs (stations or interpolated)."""
        at = getattr(self, "_defl_x", [self.L / 2])
        if getattr(self.c, "deflection_integration", "exact") == "stations":
            if self.inplace_xr is not None:
                # the in-place stage's own stations only (see _deflect)
                keep = [j for j, x in enumerate(xs) if round(x / self.L, 9) in self.inplace_xr]
                xs, ks = [xs[j] for j in keep], [ks[j] for j in keep]
            return beam.deflection_stations(xs, ks, at)

        def curv(x):
            for j in range(1, len(xs)):
                if x <= xs[j]:
                    t = (x - xs[j - 1]) / (xs[j] - xs[j - 1]) if xs[j] > xs[j - 1] else 0.0
                    return ks[j - 1] + t * (ks[j] - ks[j - 1])
            return ks[-1]
        return self._deflect(beam, curv, at)

    def _dead_stage_cracking(self, beam, ps, loads, combo, icr_c, ld=None):
        """Eriksson Beam's cracked share of the dead-load deflection of one service combination
        (criteria: _staged_cracking; README 17). Its loading stages after the prestress and self weight
        - 1 the non-composite dead load Dnc, 2 the topping weight, 3 the sustained composite loads (Dc;
        R where sustained) - each crack by their own fraction f_k (_stage_crack_ratio, max over the
        member, 0..1; the combination's dead-load factor on every moment, 0.6D: 0.6; the lateral
        prestress term wherever the combination's whole service load - these stages plus its transient
        load ld - cracks the bottom fibre, README 18), and add
        f_k (delta(M_k / Ec Icr,k) - delta(M_k / Ec I)), not scaled by the long-term multipliers:
        Icr,k for stages 1 and 2 Eriksson's NonCompositeCracked against the transformed precast I - on
        a topped member the precast's own cracked I under the whole non-composite moment
        (_nc_cracked_I), on an untopped one the combination's cracked section (its NonCompositeCracked
        is its CompositeCracked there) -, for stage 3 the combination's cracked section (icr_c, per
        point: its CompositeCracked under the total moment; None where uncracked) against the
        composite I. With criteria.hogging_defl_icr = "eriksson" (.ebf imports) the hogging points take
        Eriksson's top-cracked sections at the same f_k: icr_c there is the combination's (_live_deflection),
        the precast's under a negative Mnc in _nc_cracked_I (_hogging_cracked_I). Returns ([f1, f2, f3] -
        None for a stage without load -, deflections at self._defl_x)."""
        fr = self._defl_fr()
        fd = self.combo_factor(combo, "Dc")
        fsus = {k: self.combo_factor(combo, k) for k in self.sustained}
        pts, frac = [], [None, None, None]
        for i, st in enumerate(ps):
            x = st["x"]
            m = [fd * beam.VM(loads[k], x)[1] for k in ("SW", "Dnc", "Dt")]
            m.append(sum(fsus[k] * beam.VM(loads[k], x)[1] for k in self.sustained))
            Mnc = m[0] + m[1] + m[2]
            pts.append((st, m, Mnc))
            # the combination's whole service state: its transient moment on the composite section
            gate = (Mnc, m[3] + (beam.VM(ld, x)[1] if ld is not None else 0.0))
            tiny = 1e-6 * max(1.0, abs(Mnc) + abs(m[3]))
            if not self._in_place_station(i):
                continue        # max over the in-place stage's own stations
            for k in (1, 2, 3):
                if m[k] <= tiny:
                    continue
                frac[k - 1] = frac[k - 1] or 0.0
                a = sum(m[:k])
                r = (self._stage_crack_ratio(st, (a, 0.0), (a + m[k], 0.0), fr, gate=gate) if k < 3
                     else self._stage_crack_ratio(st, (Mnc, 0.0), (Mnc, m[3]), fr, gate=gate))
                if r is not None:
                    frac[k - 1] = max(frac[k - 1], r)
        frac = [None if f is None else min(1.0, max(0.0, f)) for f in frac]
        f1, f2, f3 = (f or 0.0 for f in frac)
        if not (f1 or f2 or f3):
            return frac, [0.0] * len(getattr(self, "_defl_x", [0.0]))
        Ec = self.Ec
        xs, ks = [], []
        for (st, m, Mnc), icr in zip(pts, icr_c):
            nc, cp = self.section_at(st["x"])
            k = 0.0
            if f1 or f2:
                # untopped: Eriksson's NonCompositeCracked is the combination's CompositeCracked (the
                # cracked section under the combination's total moment, README 17); topped: the precast
                # alone under the non-composite moment
                inc = self._nc_cracked_I(st, Mnc) if self.has_topping else (icr or nc.I)
                k += (f1 * m[1] + f2 * m[2]) * (1.0 / inc - 1.0 / nc.I) / Ec
            if f3 and icr:
                k += f3 * m[3] * (1.0 / icr - 1.0 / cp.I) / Ec
            xs.append(st["x"])
            ks.append(k)
        return frac, self._deflect_points(beam, xs, ks)

    def _live_deflection(self, beam, ld, ps, loads, part=None, combo=None):
        """Live-load deflection of the combination's live load ld.

        part: a share of ld (live_defl_cases = "L": the floor live load L of a combination that also
        has roof, wind or seismic load): its deflection is returned, in the cracked state of the whole
        transient load ld - the same cracked fraction f and Icr(x) (Eriksson Beam: its LiveLoad of such
        a combination takes the combination's percentCracked). combo: the service combination; with
        criteria.total_defl_dead = "combination" (.ebf imports) the sustained moment in Ma takes the
        combination's own factors (0.6D: 0.6 x the dead loads; a sustained roof load only where the
        combination has R), as its total deflection does; otherwise every sustained load at full value.

        "pci" (criteria.live_defl_cracked, default): as "bilinear" below but with one Icr, the cracked
        section's at the point of maximum total moment, over the whole member (PCI Design Handbook).
        "bilinear" (Eriksson Beam's rule, matched black-box; .ebf imports):
        PCI bilinear with the cracked fraction f = max over the member of (Ma - Mcr) / Ml, clamped to
        0..1 (Ma total service moment, Mcr total moment cracking the bottom fibre at fr - with the
        prestress's lateral bending at the worst bottom corner added where its force is off the
        vertical axis of an inverted tee, L beam or spandrel, lateral_ps_tension -, Ml the live moment;
        Eriksson's stage rule, _stage_crack_ratio: on an inverted tee / L beam whose dead-load state is
        hogging the stage starts from the ledge top, and from zero stress, (se - fr) / se, at points the
        prestress and the non-composite dead load alone crack (strands above the centroid, a member its Dnc
        cracks, README 17) - at those points also where the transient load does not sag (none, or upward:
        wind suction, uplift), from the stage's end stress, and elsewhere f = 1 at points a non-sagging stage
        leaves over fr (it starts and ends cracked); on an
        unsymmetric section the first vertex at fr under biaxial bending (approximate on cracked
        stadium risers, README 18);
        f = 1 where the sustained load alone cracks a point without transient moment), and
            delta = (1 - f) * delta(Ml / Ec I) + f * delta(Ml / Ec Icr(x)),
        both integrated along the member; I = uncracked transformed composite I, Icr(x) = transformed I
        of the cracked section (concrete in compression + steel) from the cracked analysis
        (cracked_point: Eriksson's or the staged one, criteria.cracked_prestress) under the
        combination's total moment wherever the section has tension at the bottom (I elsewhere).
        "fibre": stage-2 curvatures from the staged strain-compatibility analysis (no concrete tension
        where the bottom fibre exceeds fr), live = (D + L) - D."""
        fr = self._defl_fr()
        mode = getattr(self.c, "live_defl_cracked", "pci")
        bilinear = mode != "fibre"
        if part is not None and not bilinear:
            # no-tension curvatures: the share is analysed on its own
            return self._live_deflection(beam, part, ps, loads, combo=combo)
        by_combo = combo is not None and getattr(self.c, "total_defl_dead", "full") == "combination"
        fd = self.combo_factor(combo, "Dc") if by_combo else 1.0
        fsus = {k: (self.combo_factor(combo, k) if by_combo else 1.0) for k in self.sustained}
        xs, ks, ke, kc = [], [], [], []
        mps, mas, icrs = [], [], []
        dfps = []
        frac = 0.0
        # where the combination cracks the topping's top: does its non-composite dead load crack the bottom
        # somewhere (README 17, "A transient stage that cracks the topping")
        dead_cracks = mode == "bilinear" and self._nc_dead_cracks_topping(beam, ps, loads, fd)
        # Eriksson's top-cracked section where the combination's total moment is negative (README 17)
        hog_icr = mode == "bilinear" and self._hogging_icr_on()
        for i, st in enumerate(ps):
            x = st["x"]
            Mnc = fd * sum(beam.VM(loads[k], x)[1] for k in ("SW", "Dt", "Dnc"))
            Mdc = sum(fsus[k] * beam.VM(loads[k], x)[1] for k in self.sustained)
            Ml = beam.VM(ld, x)[1]
            Mp = beam.VM(part, x)[1] if part is not None else Ml
            cp = self.section_at(x)[1]
            xs.append(x)
            if bilinear:
                # cracked section wherever the bottom is in tension (Eriksson's CompositeCracked)
                _, d_fps, _ = self.cracked_point(i, st, Mnc, Mdc, Mdc + Ml, fr=0.0)
                fb = self._last_fb
                u = getattr(self.section_at(x)[0], "u", None)
                cracked = fb > fr and st["P"] > 0 and u is None
                icr_x = self._last_Icr
                if hog_icr and Mnc + Mdc + Ml < -1e-6 * max(1.0, abs(Mnc) + abs(Mdc + Ml)):
                    # hogging point (below zero by more than round-off, as _eriksson_cracked's face rule): the
                    # top-cracked section (uncracked: no tension at the top) in place of the bottom-cracked one,
                    # at the member's cracked fraction (README 17)
                    icr_x = self._hogging_cracked_I(st, Mnc + Mdc + Ml) or cp.I
                ke.append(Mp / (self.Ec * cp.I))
                kc.append(Mp / (self.Ec * icr_x) if icr_x > 0 else ke[-1])
                mps.append(Mp)
                mas.append(Mnc + Mdc + Ml)
                icrs.append(icr_x if 0 < icr_x < cp.I - 1e-9 else None)
                tiny = 1e-6 * max(1.0, abs(Mnc) + abs(Mdc))
                fi = None       # this point's fraction (max over the in-place stage's stations, README 17)
                if u is not None and not self.has_topping:
                    # unsymmetric section: Ma - Mcr from its biaxial stresses, as its service stresses
                    # (first vertex at fr; README 18, approximate on cracked risers)
                    excess = Mnc + Mdc + Ml - self._biaxial_mcr(x, st, fr)
                    if Ml > tiny:
                        fi = excess / Ml
                elif Ml > tiny:
                    if mode == "bilinear":
                        # Eriksson's cracked fraction of its live-load stage (_stage_crack_ratio): from
                        # the start of the stage - the bottom, or an inverted tee's ledge top where the
                        # dead-load state is hogging -, with the lateral prestress bending at points
                        # cracked by the service stress alone (README 17, 18); from zero stress where the
                        # prestress and the non-composite dead load alone exceed fr (strands above the centroid)
                        fi = self._stage_crack_ratio(st, (Mnc, Mdc), (Mnc, Mdc + Ml), fr, live=True,
                                                     dead_cracks=dead_cracks)
                    else:
                        fi = (fb - fr) * cp.Sb / Ml
                    excess = 0.0
                else:
                    f_lat = self.lateral_ps_tension(x, st) if mode == "bilinear" and fb > fr else 0.0
                    excess = fb + f_lat - fr
                    if mode == "bilinear" and st["P"] > 0:
                        # a transient stage that does not sag here - no transient load (1.0D) or an upward
                        # one (wind suction, uplift): the stage rule at the stage's end stress, whatever the
                        # sign of its moment - from zero stress where the prestress and the non-composite dead
                        # load alone exceed fr, else 1 where the end leaves the bottom over fr (the stage
                        # starts and ends cracked), none where it does not (README 17)
                        fi = self._stage_crack_ratio(st, (Mnc, Mdc), (Mnc, Mdc + Ml), fr, live=True, flat=True,
                                                     dead_cracks=dead_cracks)
                        excess = 0.0
                if abs(Ml) <= tiny and excess > 0:
                    # cracked by the sustained load alone where there is no transient moment: (Ma - Mcr) /
                    # Ml -> +infinity, f = 1 (Eriksson's percentCracked of a 1.0D combination; README 18)
                    fi = 1.0
                if fi is not None and self._in_place_station(i):
                    frac = max(frac, fi)
                dfps.append((d_fps, x) if cracked else (0.0, x))
                continue
            k_d = Mdc / (self.Ec * cp.I)
            k_dl, d_fps, cracked = self.cracked_point(i, st, Mnc, Mdc, Mdc + Ml, fr=fr)
            ks.append(k_dl - k_d)
            dfps.append((d_fps, x) if cracked else (0.0, x))
        self._last_dfps = near_max(dfps, key=lambda t: t[0], tie=lambda t: t[1])
        if bilinear:
            frac = min(1.0, max(0.0, frac))
            self._last_cracked_fraction = frac
            # the combination's cracked I per point (its CompositeCracked; None where uncracked) for the
            # cracked composite dead-load stage (_dead_stage_cracking)
            self._last_icr_points = icrs
            if mode == "pci" and frac > 0:
                # PCI Design Handbook: one Icr, the cracked section at the point of maximum moment,
                # over the whole member
                j = max(range(len(mas)), key=lambda k: mas[k])
                icr = icrs[j] or min((v for v in icrs if v), default=None)
                if icr:
                    kc = [m / (self.Ec * icr) for m in mps]
            ks = [(1 - frac) * a + frac * b for a, b in zip(ke, kc)]
        return self._deflect_points(beam, xs, ks)

    def _deflection_summary(self, res):
        d = res.deflection
        dt = self.dt
        span = dt.span
        xa, xb = dt.bearing_start, self.L - dt.bearing_end
        # Eriksson checks every point against span / n (its AllowableLive/TotalDeflection is constant
        # along the member, overhangs included). A real cantilever (overhang longer than the member
        # depth) is checked here against 2 x overhang / n; a bearing set-back shorter than the depth
        # is a stub, not a cantilever, and stays on span / n.
        depth = self.H + (getattr(dt.topping, "thickness", 0.0) or 0.0)

        def allow(x, n):
            """span / n inside the bearings and on short stubs; 2 x overhang / n on a cantilever."""
            if x < xa - 1e-6 and xa > depth:
                return 2 * xa / n
            if x > xb + 1e-6 and self.L - xb > depth:
                return 2 * (self.L - xb) / n
            return span / n

        xs = d["profile_x"]
        dead_p = d["dead_profile_in"]
        live_p = d["live_profile_in"] or {"": [0.0] * len(xs)}
        # the total takes every transient load of the combination (live_defl_cases = "L": the live
        # check takes the floor live load only)
        trans_p = d.get("transient_profile_in") or live_p
        # total deflection profile of each combination: its dead-load profile (total_defl_dead =
        # "combination") or the full one, plus its transient loads
        dead_c = d.get("dead_profile_by_combo_in") or {}
        tot_p = [[a + b for a, b in zip(dead_c.get(k, dead_p), v)] for k, v in trans_p.items()]
        # most downward live and total deflection anywhere along the member (Eriksson's summary values)
        live = min(min(v) for v in live_p.values())
        total = min(min(v) for v in tot_p)
        # governing point: largest downward deflection / allowable there (upward movement - camber,
        # or a stub lifting as the span sags - is not a deflection failure)
        worst_l = max(((-v[j] / allow(x, self.c.defl_live_limit), x, v[j]) for v in live_p.values()
                       for j, x in enumerate(xs) if v[j] < 0), default=(0.0, self.L / 2, 0.0))
        worst_t = max(((-v[j] / allow(x, self.c.defl_total_limit), x, v[j])
                       for v in tot_p for j, x in enumerate(xs) if v[j] < 0),
                      default=(0.0, self.L / 2, 0.0))
        res.summary.update({
            "defl_dead_longterm_in": d["dead_longterm_in"],
            "defl_live_in": live,
            "defl_total_in": total,
            "defl_live_allow_in": allow(worst_l[1], self.c.defl_live_limit),
            "defl_total_allow_in": allow(worst_t[1], self.c.defl_total_limit),
            "defl_live_ratio": worst_l[0], "defl_total_ratio": worst_t[0],
            # value and location of the governing point (same location as the allowable above)
            "defl_live_check_in": worst_l[2], "defl_live_check_x_in": worst_l[1],
            "defl_total_check_in": worst_t[2], "defl_total_check_x_in": worst_t[1],
            "release_camber_in": d["release_camber_in"],
            "erection_camber_in": d["erection_net_in"],
        })
        res.summary["defl_total_down_in"] = min(0.0, total)
        dfps = near_max(d["delta_fps"].values(), key=lambda t: t[0], tie=lambda t: t[1]) if d.get("delta_fps") else (0.0, 0.0)
        res.summary["delta_fps_psi"], res.summary["delta_fps_at_x"] = dfps
        if res.summary.get("service_class") == "C" and dfps[0] > 36000:
            res.messages.append(f"Class C failure: delta fps {dfps[0] / 1000:.1f} ksi exceeds 36 ksi")
        if worst_l[0] > 1.0:
            res.messages.append("Live load deflection exceeds the allowable limit")
        if worst_t[0] > 1.0:
            res.messages.append("Total deflection exceeds the allowable limit")

    # ------------------------------------------------------------ everything

    def cast_solver(self):
        """Solver for the member in its casting position when it is cast flat (e.g. a spandrel cast
        on its outer face): the section is turned 90 degrees, so the wall thickness is the depth and
        the strands' lateral positions become their heights. Used for release and stripping."""
        if not getattr(self.dt.shape, "cast_flat", False):
            return self
        import copy
        from .shapes import PolygonShape
        g = self.geom
        x0 = g.xmin
        turn = lambda pts: [(y, x - x0) for x, y in pts]
        d = copy.deepcopy(self.dt)
        d.shape = PolygonShape(outline=turn(g.solids[0]), voids=[turn(v) for v in g.voids],
                               shear=[turn(p) for p in g.solids], kind=self.dt.shape.kind + " (cast flat)")
        for s in d.strands:
            # a drape is vertical in place, i.e. across the thickness-free direction when cast flat
            s.x, s.y, s.profile = s.y, s.x - x0, None
        for b in d.bars:
            b.x, b.y = b.y, b.x - x0
        d.topping = type(d.topping)()
        d.unsymmetric_bending = False
        cast = DoubleTeeSolver(d, locations=self.xr)
        if getattr(self, "_neighbour_bars", None) is not None:
            cast._neighbour_bars = [copy.copy(b) for b in self._neighbour_bars]
            for b in cast._neighbour_bars:
                b.x, b.y = b.y, b.x - x0
        if getattr(self, "_lt_source", None) is not None:
            cast._lt_source = self._lt_source   # same strands in the same order (precast_solver)
        return cast

    def precast_solver(self):
        """Solver for the stages before the composite topping exists (release, stripping, transportation,
        erection, construction): the member without the strands and bars that lie in the topping (README 24,
        30); this solver itself when there are none. Its transfer length at each stage is the one this solver
        iterates for that stage with every strand (Eriksson: probe "HX IT ledges10-16 nodnc live25", two strands
        in the topping - release P near the ends 1.0 % high with the precast strands' own lt, exact with it)."""
        if "_precast" not in self.__dict__:
            dt = self.dt
            keep = [i for i, t in enumerate(self.top_strand) if not t]
            bars = [b for b in dt.bars if not self.in_topping(b.y)]
            if len(keep) == len(dt.strands) and len(bars) == len(dt.bars):
                self._precast = self
            else:
                import copy
                d = copy.copy(dt)
                d.strands = [copy.deepcopy(dt.strands[i]) for i in keep]
                d.bars = [copy.deepcopy(b) for b in bars]
                d.warnings = list(dt.warnings)
                pre = DoubleTeeSolver(d, locations=self.xr)
                pre.inplace_xr = self.inplace_xr
                # a bar's neighbours in its cb (criteria.bar_cover = "section") include the bars in the topping
                # at release too (Eriksson: probe "PR IT haunch and stem bars stacked", README 20)
                pre._neighbour_bars = list(dt.bars)
                if len(keep) < len(dt.strands):
                    pre._lt_source = (self, keep)
                self._precast = pre
        return self._precast

    def run(self):
        dt = self.dt
        pre = self.precast_solver()
        cast = pre.cast_solver()
        out = {"transfer": cast.handling_stage("transfer", 1.0)}
        if dt.stripping.include:
            out["stripping"] = cast.handling_stage("stripping", dt.stripping.multiplier)
        if dt.transportation.include:
            out["transportation"] = pre.handling_stage("transportation", dt.transportation.multiplier)
        if dt.erection.include:
            out["erection"] = pre.handling_stage("erection", dt.erection.multiplier)
        out["construction"] = pre.handling_stage("construction", 1.0)
        out["inplace"] = self.inplace()
        self._flag_user_points(out)
        if dt.extras:
            from . import checks as extra_checks
            out["extras"] = extra_checks.run_all(self, out)
        return out

    def _flag_user_points(self, out):
        """row["user_point"] = True on every per-station row at a user analysis point (all stages:
        handling points, service combinations, strength combinations and capacities); False elsewhere."""
        flags = [r in self.user_xr for r in self.xr]
        for res in out.values():
            if not isinstance(res, StageResult):
                continue
            lists = [res.points] + list(res.combos.values())
            lists += list((getattr(res, "strength", None) or {}).values())
            cap = getattr(res, "capacity", None)
            if isinstance(cap, list):
                lists.append(cap)
            for rows in lists:
                if isinstance(rows, list) and len(rows) == len(flags):
                    for row, f in zip(rows, flags):
                        if isinstance(row, dict):
                            row["user_point"] = f


def checks(res):
    """Every pass/fail check of a run: list of (name, ok, detail). Shear above 1.0 is not a failure
    (stirrups required) unless Vs exceeds the section limit."""
    s = res["inplace"].summary
    out = []
    for key in ("transfer", "stripping", "transportation", "erection", "construction"):
        if key not in res:
            continue
        r = res[key].summary
        t_ok = r.get("tension_ok", r["max_tension_psi"] <= r["tension_limit_psi"])
        over = r["max_tension_psi"] > r["tension_limit_psi"]
        note = ""
        if over and t_ok:
            note = f" - carried by bonded reinforcement ({r['As_req_max']:.2f} in2 required)"
        elif not t_ok:
            note = (f" - bonded reinforcement required: {r.get('As_req_at_short', 0):.2f} in2, "
                    f"{r.get('As_prov_at_req', 0):.2f} in2 provided (ACI 24.5.3.2.1)")
        out.append((f"{key} tension", t_ok, f"{r['max_tension_psi']:.0f} / {r['tension_limit_psi']:.0f} psi" + note))
        out.append((f"{key} compression", r["max_compression_psi"] <= r["compression_limit_psi"],
                    f"{r['max_compression_psi']:.0f} / {r['compression_limit_psi']:.0f} psi"))
    out += [
        ("flexure", s["flexure_util"] <= 1.0, f"Mu/phiMn {s['flexure_util']:.3f}"),
        ("1.2 Mcr", s.get("mcr_ok", True), f"1.2Mcr {1.2 * s['Mcr_mid'] / 12000:.1f} kip-ft"),
        ("shear section", s.get("shear_section_ok", True), "Vs,req <= 8 sqrt(f'c) bw d"),
    ]
    if "torsion_no_core_at_xr" in s:
        out.append(("torsion: closed-tie core", False,
                    f"no closed-tie core (web too thin for the cover) where torsion design is required, "
                    f"x/L {s['torsion_no_core_at_xr']:.3f}"))
    if "torsion_section_ok" in s:
        basis = s.get("torsion_section_basis", "ACI")
        out.append(("shear + torsion section (" + {"ACI": "ACI 22.7.7.1)", "Slender": "slender spandrel Tu <= Tu,max)"}.get(
                        basis, "Zia-Hsu Tu <= phi Tn,max)"),
                    s["torsion_section_ok"],
                    (f"ratio {s['torsion_section_ratio']:.2f}" if s["torsion_section_ratio"] < 99 else "no torsion capacity (sum x2y = 0)")
                    + f" at x/L {s['torsion_section_at_xr']:.3f}"
                    + ("" if s["torsion_section_ok"] else " - section too small for shear + torsion: enlarge")))
    if s.get("crack_control_required"):   # Class C: a detailing limit to meet (status "required", not a pass)
        out.append(CheckRow("crack control (ACI 24.3.2)", True,
                            f"bonded reinforcement spacing <= {s['crack_spacing_max_in']:.2f} in at x/L "
                            f"{s['crack_spacing_at_xr']:.3f}", status="required",
                            required={"bonded steel spacing max (in)": s["crack_spacing_max_in"]}))
    if "dap_zone_util" in s:   # thin-webbed dapped ends: the stirrups alone carry Vu / phi there
        out.append(("shear at thin-webbed dap (Vs = Vu/phi over dap length + 2h)", s["dap_zone_util"] <= 1.0,
                    f"Vs req {s['dap_zone_Vs_req'] / 1000:.1f} kip"
                    + (f", provided Vs {s['dap_zone_Vs_prov'] / 1000:.1f} kip (phiVn {s['dap_zone_phiVn'] / 1000:.1f} kip)"
                       if s.get("dap_zone_Vs_prov") else "")
                    + f", util {s['dap_zone_util']:.3f}"))
    if "av_min_ok" in s:   # stirrups provided: check them (otherwise Av required is reported)
        out += [("shear (stirrups provided)", s["shear_util"] <= 1.0, f"Vu/phiVn {s['shear_util']:.3f}"),
                ("minimum shear reinforcement", s["av_min_ok"], "Av >= Av,min (ACI 9.6.3)")]
    out += [
        ("service class", s["service_class"] != "C" or s.get("delta_fps_psi", 0.0) <= 36000, f"Class {s['service_class']}"),
        ("compression", s["fc_total_psi"] <= s["fc_total_limit_psi"] and s["fc_sust_psi"] <= s["fc_sust_limit_psi"],
         f"{s['fc_total_psi']:.0f} / {s['fc_total_limit_psi']:.0f} psi"),
    ]
    if "topping_fc_total_psi" in s:   # composite topping: the top of the topping against its own f'c
        out.append(("topping compression",
                    s["topping_fc_total_psi"] <= s["topping_fc_total_limit_psi"]
                    and s["topping_fc_sust_psi"] <= s["topping_fc_sust_limit_psi"],
                    f"total {s['topping_fc_total_psi']:.0f} / {s['topping_fc_total_limit_psi']:.0f} psi, sustained "
                    f"{s['topping_fc_sust_psi']:.0f} / {s['topping_fc_sust_limit_psi']:.0f} psi"))
    out += [
        ("live deflection", s.get("defl_live_ratio", 0.0) <= 1.0, _defl_detail(s, "live")),
        ("total deflection", s.get("defl_total_ratio", 0.0) <= 1.0, _defl_detail(s, "total")),
    ]
    if "hs_check" in s:   # horizontal shear (ACI 16.4): ties required / beyond the shear-friction limit
        hc = s["hs_check"]
        req = hc["status"] == "ties required"
        out.append(CheckRow("horizontal shear (ACI 16.4)", hc["ok"], hc["detail"],
                            status="required" if req else None,
                            required={"horizontal shear ties Av (in²/ft)": s["hs_Av_req_max_ft"]} if req else None))
    if res.get("extras"):
        from . import checks as extra_checks
        out += extra_checks.check_rows(res)
    return out


class CheckRow(tuple):
    """(name, ok, detail) -- unpacks as the plain 3-tuple -- carrying status ('required': a design
    requirement, reinforcement to provide, not a plain pass) and the reinforcement required (as
    dt_solver.checks.dap.CheckRow)."""
    def __new__(cls, name, ok, detail, util=None, status=None, required=None):
        t = super().__new__(cls, (name, ok, detail))
        t.util, t.status, t.required = util, status, required
        return t


def _defl_detail(s, kind):
    """Deflection check detail: value and allowable at the same (governing) point."""
    v = s.get(f"defl_{kind}_check_in", s[f"defl_{kind}_in"])
    x = s.get(f"defl_{kind}_check_x_in")
    where = f" at {x / 12:.1f} ft" if x is not None else ""
    return f"{abs(v):.2f} in down{where} (allow {s[f'defl_{kind}_allow_in']:.2f} in)"


def _no_chamfer(shape):
    from dataclasses import replace
    return replace(shape, chamfer_stem_flange=0.0, chamfer_stem_bottom=0.0)
