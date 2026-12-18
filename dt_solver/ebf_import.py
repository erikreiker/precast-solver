"""Build a DoubleTee model from an Eriksson Beam .ebf file (T-beam / double tee projects).

Only the file is read (pure Python, via eriksson_beam.codec); Eriksson Beam is not needed.
Eriksson stores lengths in inches, stresses in psi and line loads in plf.
"""
import math
import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from eriksson_beam import codec  # noqa: E402

from .model import (Concrete, Criteria, DeflectionMultipliers, DoubleTee, HandlingStage,
                    LineLoad, LoadCombination, LossOptions, MildBar, PointLoad, PointMoment, Strand, StrandSteel, StirrupZone,
                    Topping, MildSteel, SEISMIC_TWIN_SUFFIX)
from .shapes import DoubleTeeShape, HollowCoreShape, LedgerShape, RiserShape, SpandrelShape


BACK_LINKS = {"parent", "Parent", "Section"}  # child -> owner references (cycles)


def _resolve(node, ids=None, done=None):
    """Replace Newtonsoft $ref / $values / $id bookkeeping with plain Python objects."""
    if ids is None:
        ids, done = {}, {}
        _collect(node, ids)
    if isinstance(node, dict):
        if "$ref" in node:
            ref = node["$ref"]
            if ref not in done:
                done[ref] = None  # guard against cycles
                done[ref] = _resolve(ids[ref], ids, done)
            return done[ref]
        if "$values" in node:
            return [_resolve(v, ids, done) for v in node["$values"]]
        out = {k: _resolve(v, ids, done) for k, v in node.items()
               if k not in ("$id", "$type") and k not in BACK_LINKS}
        if "$type" in node:  # keep the class name: "Eriksson.Core.Section.TBeamSection, ..." -> "TBeamSection"
            out["_type"] = node["$type"].split(",")[0].split(".")[-1]
        if "$id" in node:
            done.setdefault(node["$id"], out)
        return out
    if isinstance(node, list):
        return [_resolve(v, ids, done) for v in node]
    return node


def _collect(node, ids):
    if isinstance(node, dict):
        if "$id" in node:
            ids[node["$id"]] = node
        for v in node.values():
            _collect(v, ids)
    elif isinstance(node, list):
        for v in node:
            _collect(v, ids)


def _loc(loc, length):
    """Datumed location -> distance from member start."""
    d = loc.get("Datum", 0)
    v = loc.get("Location", 0.0)
    return v if d == 0 else length - v


# wind pressure (W) and suction (Ws) are alternative cases, never added together. Eriksson applies the
# suction load with the sign it is entered with, downward positive like every other load (probed: a
# positive suction raises the midspan moment, stresses and deflection of its combinations in proportion
# to pressure; negating it put the in-place stresses and Mu of those combinations far off)
CASE_MAP = {"DeadComposite": "D", "DeadNonComposite": "Dnc", "Live": "L", "Roof": "Lr",
            "Seismic": "E", "Pressure": "W", "Suction": "Ws"}


def _case_values(d, roof_as_live):
    out = {}
    for src, dst in CASE_MAP.items():
        v = d.get(src, 0.0) or 0.0
        if src == "Roof":
            # Eriksson: roof loads are load case R, factored with the combinations' R factor; "treat roof
            # loads as live" on = a transient load, off = sustained (losses, long-term deflection). Probed:
            # with it on, Eriksson's 1.0D + 1.0L leaves the roof load out and 1.0D + 1.0R carries it
            # (Mu, Vu, Vs and vuh exact; merged into L they were 8-25 % off)
            dst = "R"
        out[dst] = out.get(dst, 0.0) + v
    return out


def _combo(c):
    return LoadCombination(c.get("Label", ""), {k: c.get(k, 0.0) for k in ("D", "L", "Lr", "R", "W", "E", "S") if c.get(k)},
                           bool(c.get("IncludeCombination", True)))


# Eriksson's strand sizes (area by nominal diameter) for groups saved without TotalArea
STRAND_AREA = {0.375: 0.085, 0.4375: 0.115, 0.5: 0.153, 0.52: 0.167, 0.5625: 0.192, 0.6: 0.217, 0.62: 0.231, 0.7: 0.294}


def _g(d, *names, default=None):
    """First present key among names (older files store fields as _camelCase)."""
    for n in names:
        if n in d:
            return d[n]
    return default


def stem_eccentricity(ts):
    """(e, note): the offset of an inverted tee's / L beam's stem centre from the flange centre (+ right) as
    Eriksson Beam places the stem once it has opened the file, and a warning when the file's own fields say
    otherwise (README 31). Probed on 29 files written field by field: the outline follows `StemEccentricity`
    alone - `stemLocation` changes nothing while e is not 0, and `centerStem` does not centre a stem whose e
    is not 0 - except that on opening a file whose uncentred (L beam) stem has e exactly 0, Eriksson
    re-derives it as (W - bw) / 2 + stemLocation (W 32, bw 24: stemLocation 0 -> 4, 2 -> 6, 4 -> 8, 10 ->
    14, -2 -> 2; W 40 -> 8; bw 16 -> 8; e 1e-9 is kept)."""
    W, bw = float(ts["FlangeWidth"]), float(ts["StemWidth"])
    centred = bool(_g(ts, "centerStem", "CenterStem", default=True))
    loc = _g(ts, "stemLocation", "StemLocation", default=None)
    e = float(_g(ts, "StemEccentricity", "_stemEccentricity", default=0.0) or 0.0)
    half = (W - bw) / 2.0
    if not centred and e == 0.0:
        e = half + float(loc or 0.0)
        if loc:
            return e, (f"StemEccentricity 0 with stemLocation {float(loc):g} in: Eriksson Beam re-derives the eccentricity"
                       f" as (W - bw) / 2 + stemLocation = {e:g} in when it opens the file - the stem's right face"
                       f" {-(half - e):g} in {'beyond' if e > half else 'inside'} the right edge of the {W:g} in"
                       " flange; analysed as Eriksson places it")
        return e, None
    if centred and e != 0.0:
        return e, (f"the stem is set centred but StemEccentricity is {e:g} in: Eriksson Beam offsets it by that much;"
                   " analysed as Eriksson places it")
    if not centred and loc is not None and abs((half - e) - float(loc)) > 1e-6:
        return e, (f"stemLocation {float(loc):g} in (the stem's right face from the right edge) disagrees with "
                   f"StemEccentricity {e:g} in (right face {half - e:g} in from it): Eriksson Beam places the stem by "
                   "StemEccentricity; analysed as Eriksson places it")
    return e, None


def datum_shift(ts):
    """How far right of the member's own left edge Eriksson's width datums lie (README 31). Eriksson lays strand,
    bar and mesh positions across the width from the flange's left edge, the right datum the member's width
    further on: the member's own edges, except where an inverted tee's / L beam's stem stands out beyond the
    flange's LEFT edge, by d - then both datums lie d to the right of them (probe: W 32, bw 24, e -6, stem 2 in
    out on the left: the strands 2 in right of their datums' positions, those 2 in from the right datum on the
    member's right face and dropped, README 24). 0 for every other section."""
    if ts.get("_type", "TBeamSection") != "InvertedTSection":
        return 0.0
    e = stem_eccentricity(ts)[0]
    return max(0.0, -(float(ts["FlangeWidth"]) / 2.0 + e - float(ts["StemWidth"]) / 2.0))


def xxy_ledges(ts):
    """Eriksson's ledges for its Calculated sum(x^2 y) where an inverted tee's / L beam's stem stands out beyond the
    flange (README 31; criteria.torsion_xxy_ledges): ((left protrusion, thickness), (right protrusion, thickness))
    on the file's flange, the stem placed by stem_eccentricity - signed, negative on the side where the stem stands
    out (Eriksson's Xxy: W 40, stem 24, e -9.25, ledges 11.5: 25339.28 = 24^2 x 40 + 11.5^2 x 17.25 + 1.25^2 x
    11.5; e 14 with a 4 in right ledge: + 6^2 x 4; W 32, ledges 22, stem 2 in out: the bottom flange 32 in wide,
    30464). None when the stem is within the flange (the shape's own ledges are Eriksson's then)."""
    if ts.get("_type", "TBeamSection") != "InvertedTSection":
        return None
    W, bw = float(ts["FlangeWidth"]), float(ts["StemWidth"])
    s0 = W / 2.0 + stem_eccentricity(ts)[0] - bw / 2.0
    a_left, a_right = s0, W - s0 - bw
    if a_left >= -1e-9 and a_right >= -1e-9:
        return None
    return ((a_left, float(ts["FlangeLeftThickness"])), (a_right, float(ts["FlangeRightThickness"])))


def shape_from(ts, warn=None):
    """Eriksson typical section -> dt_solver shape (fillets/chamfers ignored, as in Eriksson's properties).
    Import notes (e.g. an L beam's stem placed otherwise than its stemLocation says) go to `warn`."""
    t = ts.get("_type", "TBeamSection")
    if t == "TBeamSection":
        return DoubleTeeShape(
            flange_width=ts["FlangeWidth"], flange_thickness=ts["FlangeThickness"], stem_height=ts["StemHeight"],
            stem_top_width=ts["StemTopWidth"], stem_bottom_width=ts["StemBottomWidth"],
            stem_spacing=ts["StemSpacing"], stem_count=int(ts["StemQuantity"]),
            first_stem=None if ts.get("CenterLegs", True) else ts["FirstStemLocation"],
            kind="double tee" if int(ts["StemQuantity"]) == 2 else ("single tee" if int(ts["StemQuantity"]) == 1 else "multi-stem tee"))
    if t == "InvertedTSection":
        centred = bool(_g(ts, "centerStem", "CenterStem", default=True))
        tl, tr = ts["FlangeLeftThickness"], ts["FlangeRightThickness"]
        # Eriksson measures StemHeight from the top of the THINNER ledge, H = StemHeight + min(tl, tr), the
        # deeper ledge standing up beside the stem from the bottom - also when the thinner one is an L beam's
        # right ledge, which has no width (probed: ledges 10 / 16 and 16 / 10 under a 24 in stem both give
        # H = 34 in, A = 1024 in2, Izz = 99,537 in4; the L beam's 16 in ledge with its hidden 11.5 in right
        # ledge 40 in, its 10 in ledge 38.5 in). LedgerShape's stem height is above the deeper of the two.
        hs = ts["StemHeight"] + min(tl, tr) - max(tl, tr)
        # the stem's centre is at W / 2 + StemEccentricity, as Eriksson has it once it has opened the file
        # (stem_eccentricity: not stemLocation, nor centerStem). A stem standing out beyond the flange widens the
        # member, with no ledge on that side (W 32, bw 24, e 8: stem 12..36, Eriksson's NonCompositeGross 36 in
        # wide, A 1092 in2); the member is then modelled by its own width, the stem at its edge
        W, bw = float(ts["FlangeWidth"]), float(ts["StemWidth"])
        e, note = stem_eccentricity(ts)
        if note and warn is not None:
            warn.append(note)
        s0 = W / 2.0 + e - bw / 2.0
        s1 = s0 + bw
        if s0 > W + 1e-9 or s1 < -1e-9:
            raise NotImplementedError(f"StemEccentricity {e:g} in puts the {bw:g} in stem off the {W:g} in flange")
        x_lo, x_hi = min(0.0, s0), max(W, s1)
        shape = LedgerShape(flange_width=x_hi - x_lo, flange_left_thickness=tl, flange_right_thickness=tr,
                            stem_height=hs, stem_width=bw, stem_from_right=None if centred and e == 0.0 else x_hi - s1,
                            kind="inverted tee" if centred else "L beam")
        s0, s1 = shape.stem_x()
        if (s0 > 1e-9 and tl > shape.height + 1e-9) or (s1 < shape.flange_width - 1e-9 and tr > shape.height + 1e-9):
            # (Eriksson's bounding Height is then the ledge's: probe "HO IT ledges8-30 hs20 guard", stem top 28 in,
            # Height 30 in)
            raise NotImplementedError(f"a ledge ({max(tl, tr):g} in) standing above the top of the stem ({shape.height:g} in"
                                      f" = StemHeight {ts['StemHeight']:g} + the thinner ledge {min(tl, tr):g} in) is not"
                                      " modelled")
        return shape
    if t == "SpandrelSection":
        return SpandrelShape(stem_height=ts["StemHeight"], stem_thickness=ts["StemThickness"],
                             flange_width=ts["FlangeWidth"], flange_thickness=ts["FlangeThickness"],
                             flange_side="right" if ts.get("StemSide", 0) == 0 else "left")
    if t == "HollowCoreSection":
        return HollowCoreShape(
            width=_g(ts, "_slabWidth", "SlabWidth"), thickness=_g(ts, "_slabThickness", "SlabThickness"),
            core_count=int(_g(ts, "_coreQuantity", "CoreQuantity")), core_width=_g(ts, "_coreWidth", "CoreWidth"),
            core_height=_g(ts, "_coreHeight", "CoreHeight"), core_bottom=_g(ts, "_coreDepth", "CoreDepth"),
            first_core=_g(ts, "_firstCoreFromLeft", "FirstCoreFromLeft"),
            last_core=_g(ts, "_lastCoreFromRight", "LastCoreFromRight"),
            core_shape="ellipse" if _g(ts, "_coreshape", "CoreShape", default=0) == 0 else "rectangle")
    if t == "StadiumRiserSection":
        if ts.get("ContainsBarrier"):
            raise NotImplementedError("stadium riser barriers are not modelled")
        return RiserShape(rises=int(ts["NumberOfRises"]), rise_height=ts["RiseHeight"], top_rise_height=ts["TopRiseHeight"],
                          deck_length=ts["DeckLength"], deck_thickness=ts["DeckThickness"], deck_slope=ts["DeckSlope"],
                          leg_width=ts["LegWidth"], leg_slope=ts["LegSlope"], leg_extension=ts["LegExtension"])
    raise NotImplementedError(f"Eriksson section type {t} is not supported yet")


def group_first_id(g):
    """The number Eriksson gives a group's first strand: the leading number of its ID text "a-b" (probed:
    "21-30" -> 21, 22, ... whatever the earlier groups hold; "22-22" -> 22, ...). A text without a dash
    ("", "21", "21 30") gives the group no numbers, so debonding / draping ids never reach it (None)."""
    m = re.fullmatch(r"\s*(\d+)\s*-.*", str(g.get("ID") or ""), re.S)
    return int(m.group(1)) if m else None


def strands_from(groups, shape, shift=0.0):
    """Strand groups -> strands, in order (row by row, column by column, group by group). Strand.id is
    Eriksson's number, counted from the group's ID text (group_first_id); 0 when the group has none. The
    width datums are the member's edges moved `shift` to the right (datum_shift)."""
    strands = []
    geom = shape.geometry()
    x_left, x_right = geom.xmin + shift, geom.xmax + shift
    for g in groups:
        rows, cols = int(g["RowQuantity"]), int(g.get("ColumnQuantity", 1))
        dia = g["Diameter"]
        per_stem = g.get("_type") == "DoubleTStrand"
        # Eriksson's double-tee group fills the first and the last stem only (both at the one stem of a
        # single tee; the middle stems of a multi-stem tee are left empty)
        stems = [shape.stem_centres()[0], shape.stem_centres()[-1]] if per_stem else []
        n = rows * cols * (2 if per_stem else 1)
        area = g["TotalArea"] / n if g.get("TotalArea") else STRAND_AREA.get(round(dia, 4), 0.153)
        y0 = g["BottomRowLocation"]["Location"]
        if g["BottomRowLocation"].get("Datum", 1) == 0:   # measured down from the top
            y0 = shape.height - y0
        pull = g.get("PercentPull", 0.75)
        if per_stem:
            col_sp = g.get("ColumnSpacing", 2.0)
            xs = [xc + (k - (cols - 1) / 2) * col_sp for xc in stems for k in range(cols)]
        else:
            lc, rc = g["LeftColumnLocation"], g["RightColumnLocation"]
            xl = x_left + lc["Location"] if lc.get("Datum", 0) == 0 else x_right - lc["Location"]
            xr = x_right - rc["Location"] if rc.get("Datum", 1) == 1 else x_left + rc["Location"]
            # a one-column group sits midway between its left and right column locations, as a one-column
            # rebar group does (probed: Eriksson's strand list; L 2 from the left and R 2 from the right of a
            # 16 in spandrel put its transformed Cx / Iyy at a column x = 8, not 2; README 24)
            xs = [(xl + xr) / 2.0] if cols == 1 else [xl + (xr - xl) * k / (cols - 1) for k in range(cols)]
        first = group_first_id(g)
        k = 0
        for r in range(rows):
            for x in xs:
                strands.append(Strand(x=x, y=y0 + r * g["RowSpacing"], area=area, diameter=dia,
                                      id=first + k if first is not None else 0, pull=pull))
                k += 1
    return strands


def topping_from(tp, shape, L, warn):
    """ConcreteExtents.Topping -> Topping as Eriksson Beam v5.3 analyses it (README item 25):
    - width: CalculateWidthMethod = Calculated (0) recomputes it, whatever Width holds (often stale):
      top width of the precast (girder / L beam stem, spandrel wall, double tee flange, slab) plus the
      overhang min(16 t, MinimumBayWidth, L/6) when centred, min(6 t, bay/2, L/12) when aligned left / right
      or offset (t = mid thickness, L = member length); UserDefined (1) keeps Width;
    - alignment Left / Right: slab edge flush with that edge of the precast top (stem face); Offset (3):
      centred on the top, shifted by Eccentricity (+ right);
    - haunch: as wide as the top of the precast (girder / L beam stem, spandrel wall) whatever HaunchWidth
      says; none on double / single tees and hollow core (Eriksson ignores HaunchThickness there)."""
    t = float(tp.get("MidThickness", 0.0) or 0.0)
    al = int(tp.get("ToppingAlignment", 1) if tp.get("ToppingAlignment") is not None else 1)
    align = {0: "left", 1: "center", 2: "right", 3: "center"}.get(al, "center")
    offset = float(tp.get("Eccentricity", 0.0) or 0.0) if al == 3 else 0.0
    width = float(tp.get("Width", 0.0) or 0.0)
    g = shape.geometry()
    t0, t1 = g.top_edges if g.top_edges is not None else (g.xmin, g.xmax)
    if int(tp.get("CalculateWidthMethod", 1) if tp.get("CalculateWidthMethod") is not None else 1) == 0:
        bay = float(tp.get("MinimumBayWidth", 0.0) or 0.0)
        if al == 1:
            over = min(16.0 * t, bay, L / 6.0)
        else:
            over = min(6.0 * t, bay / 2.0, L / 12.0)
        calc = (t1 - t0) + max(over, 0.0)
        if abs(calc - width) > 1e-6:
            warn.append(f"topping width {calc:g} in as Eriksson calculates it (top {t1 - t0:g} in + overhang "
                        f"{max(over, 0.0):g} in); the file's stored width {width:g} in is not used")
        width = calc
    ht = float(tp.get("HaunchThickness", 0.0) or 0.0)
    hw = float(tp.get("HaunchWidth", 0.0) or 0.0)
    if ht > 0 and g.haunch_width is None:
        # double / single tee and hollow core probed: no haunch area and the slab not raised
        warn.append(f"haunch {ht:g} in ignored on a {shape.kind} (as Eriksson Beam: the slab sits on the precast)")
        ht = 0.0
    if ht > 0 and hw and g.haunch_width and abs(hw - g.haunch_width) > 1e-6:
        warn.append(f"haunch width {hw:g} in in the file; Eriksson Beam uses the top width {g.haunch_width:g} in")
    if (tp.get("StartThickness") not in (None, t)) or (tp.get("EndThickness") not in (None, t)):
        warn.append(f"topping thickness varies along the member in the file ({tp.get('StartThickness')}/{t:g}/"
                    f"{tp.get('EndThickness')} in): Eriksson Beam takes the local thickness at each point (probed), "
                    f"dt_solver the mid thickness {t:g} in throughout - results differ away from midspan")
    return Topping(thickness=t, width=width, composite=True, haunch_thickness=ht,
                   haunch_width=0.0, alignment=align, offset=offset)


def _on_edge(poly, x, y):
    n = len(poly)
    for i in range(n):
        x0, y0 = poly[i]
        x1, y1 = poly[(i + 1) % n]
        if (min(x0, x1) - 1e-9 <= x <= max(x0, x1) + 1e-9 and min(y0, y1) - 1e-9 <= y <= max(y0, y1) + 1e-9
                and abs((x1 - x0) * (y - y0) - (y1 - y0) * (x - x0)) < 1e-6 * max(1.0, math.hypot(x1 - x0, y1 - y0))):
            return True
    return False


def strands_in_concrete(strands, shape, topping):
    """Eriksson Beam's strand inclusion (README item 24): a strand counts when the four points
    d / (2 sqrt 2) to the left, right, below and above its centre all lie in the concrete -- the precast plus
    haunch and topping, edges included, core (void) interiors excluded. A strand whose centre is above the
    precast (in the haunch or topping) is analysed in place but not at release (criteria.topping_strands =
    "inplace", which load_ebf sets). Returns (kept, dropped)."""
    from .validate import _inside
    g = shape.geometry()
    solids = list(g.solids) + (g.topping_polys(topping) if topping is not None and topping.present else [])

    def concrete(x, y):
        return (any(_inside(p, x, y) for p in solids)
                and not any(_inside(v, x, y) and not _on_edge(v, x, y) for v in g.voids))

    kept, dropped = [], []
    for s in strands:
        r = s.diameter / (2.0 * math.sqrt(2.0))
        ok = all(concrete(px, py) for px, py in ((s.x - r, s.y), (s.x + r, s.y), (s.x, s.y - r), (s.x, s.y + r)))
        (kept if ok else dropped).append(s)
    return kept, dropped


# Eriksson's bar-end conditions: Straight, Headed, Hook90, Hook180, MechanicallyAnchored (a device developing
# fy: fully developed from the bar end everywhere, README item 37)
ANCHOR = {0: "straight", 1: "headed", 2: "hook", 3: "hook", 4: "mechanical"}


def _height(loc, H):
    """Datumed height (Datum 0 = from the top, 1 = from the bottom) -> height above the bottom."""
    return H - loc["Location"] if loc.get("Datum", 1) == 0 else loc["Location"]


def _spread(a, b, n):
    return [a] if n == 1 else [a + (b - a) * k / (n - 1) for k in range(n)]


def _wires(a, b, spacing):
    """Wire positions at `spacing`, centred in [a, b] (as Eriksson lays out mesh)."""
    if spacing <= 0 or b < a:
        return []
    n = int((b - a) / spacing + 1e-9)
    off = (b - a - n * spacing) / 2
    return [a + off + k * spacing for k in range(n + 1)]


def bars_from(reinf, shape, L, shift=0.0, topping=None):
    """Rebar groups and mesh -> MildBar list. Rows (columns) are spaced evenly between the bottom and
    top row (left and right column) locations, one row sits midway (heights from the top measured from the
    top of the precast, also for a bar in the topping); bars outside the concrete are dropped - a bar in the
    composite topping (or haunch) is kept, as Eriksson keeps it (README item 30). Width datums (and a
    vertical mesh's x) are moved `shift` to the right, as the strands' (datum_shift)."""
    from .validate import _inside
    geom = shape.geometry()
    H, x0, x1 = geom.ymax, geom.xmin + shift, geom.xmax + shift
    tops = geom.topping_polys(topping) if topping is not None and topping.present else []
    inside = lambda x, y: ((any(_inside(p, x, y) for p in geom.solids) and not any(_inside(v, x, y) for v in geom.voids))
                           or any(_inside(p, x, y) for p in tops))
    out = []
    for g in reinf.get("Rebar", []) or []:
        rows, cols = int(g.get("RowQuantity", 1)), int(g.get("ColumnQuantity", 1))
        yb, yt = _height(g["BottomRowLocation"], H), _height(g["TopRowLocation"], H)
        ys = [(yb + yt) / 2] if rows == 1 else _spread(yb, yt, rows)
        lc, rc = g["LeftColumnLocation"], g["RightColumnLocation"]
        xl = x0 + lc["Location"] if lc.get("Datum", 0) == 0 else x1 - lc["Location"]
        xr = x1 - rc["Location"] if rc.get("Datum", 1) == 1 else x0 + rc["Location"]
        xs = [(xl + xr) / 2] if cols == 1 else _spread(xl, xr, cols)
        s, e = _loc(g["StartPosition"], L), _loc(g["EndPosition"], L)
        s, e = min(s, e), max(s, e)
        for y in ys:
            for x in xs:
                if inside(x, y):
                    out.append(MildBar(x, y, g.get("Area", 0.0), g.get("Diameter", 0.0), s, e,
                                       start_anchor=ANCHOR.get(g.get("StartCondition", 0), "straight"),
                                       end_anchor=ANCHOR.get(g.get("EndCondition", 0), "straight")))
    for m in reinf.get("Mesh", []) or []:
        w = m.get("LineWire") or {}
        a0, a1 = m.get("StartPositionInCrossSection", 0.0), m.get("EndPositionInCrossSection", 0.0)
        if m.get("Orientation", 1) == 1:      # horizontal: wires across the width at an elevation
            pts = [(x, m.get("Elevation", 0.0)) for x in _wires(x0 + a0, x1 - a1, w.get("Spacing", 0.0))]
        else:                                 # vertical: wires up a stem at x = elevation
            pts = [(m.get("Elevation", 0.0) + shift, y) for y in _wires(a0, H - a1, w.get("Spacing", 0.0))]
        s, e = m.get("StartPositionDownLength", 0.0), L - m.get("EndPositionDownLength", 0.0)
        for x, y in pts:
            if inside(x, y):
                out.append(MildBar(x, y, w.get("Area", 0.0), w.get("Diameter", 0.0), s, e, kind="mesh",
                                   use_for_flexure=bool(m.get("UseLineWiresPhiMn", True)),
                                   cross_spacing=(m.get("CrossWire") or {}).get("Spacing", 0.0) or 0.0))
    return out


BAR_AREA = [0.11, 0.20, 0.31, 0.44, 0.60, 0.79, 1.00, 1.27, 1.56]   # MildSizes #3..#11


def stirrups_from(reinf, shape, L, strands=(), h_total=None, fy_t=60000.0, fy_mesh=60000.0, warn=None):
    """Transverse reinforcement zones used for shear, when Eriksson's mode is 'Av provided'."""
    tr = reinf.get("TransverseReinforcement") or {}
    if tr.get("TransverseMode", 0) != 1:
        return []
    out = []
    for t in tr.get("TransverseEntity", []) or []:
        if not t.get("UseForShear", True):
            continue
        size = int(t.get("BarSize", 0))
        legs = max(1, int(t.get("Legs", 1)))
        # Area = bar area x legs (all legs of the stirrup set, across the webs)
        a = t.get("Area") or (t.get("_barArea") or (BAR_AREA[size] if size < len(BAR_AREA) else 0.0)) * legs
        s = t.get("Spacing", 0.0)
        q = int(t.get("Quantity", 0))
        length = t.get("ZoneLength") or max(q - 1, 0) * s
        x0 = _loc(t["StartLocation"], L)
        if t["StartLocation"].get("Datum", 0) == 1:   # measured from the end: zone runs toward the start
            x0 -= length
        out.append(StirrupZone(x0, length, s, a, bool(t.get("Symmetric", False))))
    # vertical (stem) mesh with UseForAv: its cross wires are stirrups over the mesh length (Eriksson,
    # 'Av provided' mode only: Av/s = wire area / cross-wire spacing per sheet, summed over the sheets).
    # Credited only when the sheet can act as shear reinforcement (ACI 25.7.1.4 / 25.7.1.5: from about
    # the strand level to within d/4 of the compression face; 9.7.6.2.2: spacing <= min(0.75 h, 24 in)).
    H = shape.height
    h = h_total or H
    A = sum(st.area for st in strands)
    ycg = sum(st.area * st.y_at(L / 2) for st in strands) / A if A else 0.0
    d = max(h - ycg, 0.8 * h)
    # Vs from mesh with the mesh yield (ACI 20.2.2.4: <= 80 ksi for welded deformed wire); the zone area
    # is scaled so that Vs = Av fy_t d / s with the member's transverse-steel fy gives that force
    k_fy = min(fy_mesh, 80000.0) / fy_t if fy_t else 1.0
    for m in reinf.get("Mesh", []) or []:
        w = m.get("CrossWire") or {}
        s = w.get("Spacing", 0.0) or 0.0
        if not m.get("UseForAv") or m.get("Orientation", 1) != 0 or s <= 0:
            continue
        y0, y1 = m.get("StartPositionInCrossSection", 0.0), H - m.get("EndPositionInCrossSection", 0.0)
        ok = y0 <= ycg + 1.0 and h - y1 <= d / 4 + 1e-6 and s <= min(0.75 * h, 24.0) + 1e-9
        if not ok:
            if warn is not None:
                warn.append(f"stem mesh at x = {m.get('Elevation', 0.0):g} in marked 'use for Av' is not credited "
                            "as shear reinforcement: it must run from about the strand level to within d/4 of "
                            "the compression face with cross wires at <= min(0.75h, 24 in) (ACI 25.7.1, 9.7.6.2.2)")
            continue
        x0, x1 = m.get("StartPositionDownLength", 0.0), L - m.get("EndPositionDownLength", 0.0)
        # StirrupZone credits one spacing beyond its first / last stirrup: the mesh covers exactly [x0, x1]
        out.append(StirrupZone(x0 + s, max(x1 - x0 - 2 * s, 0.0), s, w.get("Area", 0.0) * k_fy, False))
    return out


def _steel(d):
    return MildSteel(fy=d.get("Yield", 60000.0), Es=d.get("ElasticModulus", 29.0e6))


# Eriksson ConcreteTypes: 0 AllLightweight, 1 SandLightweight, 2 Normalweight
TYPE_LAMBDA = {0: 0.75, 1: 0.85, 2: 1.0}


def field_lambda(c):
    """The precast's lambda field (Eriksson's ConcreteProperties.GetLambda): UserDefinedLambda when
    LambdaCalculationMethod = UserDefined (1), else CalculatedLambda (1.0 when absent)."""
    v = c.get("UserDefinedLambda") if int(c.get("LambdaCalculationMethod", 0) or 0) == 1 else c.get("CalculatedLambda")
    return 1.0 if v is None else float(v)


def _lambdas(c):
    """(in-place lambda, release lambda, PCI Kcr, release Kcr) as Eriksson Beam v5.3 uses them (README 23).

    In place (shear, torsion, horizontal shear, cracking moment, development) Eriksson takes lambda from
    the precast ConcreteType alone: 1.0 / 0.85 / 0.75, whatever the stored CalculatedLambda and whatever
    LambdaCalculationMethod / UserDefinedLambda say. Its release and handling stages (the f'ci concrete) go
    by the lambda field instead (UserDefinedLambda when LambdaCalculationMethod = UserDefined, else
    CalculatedLambda): exactly 1.0 -> 1.0, exactly 0.75 -> 0.75, any other value -> 0.85. Probed on 27
    combinations of type, method and stored values (Service.AllStresses[0].Lambda per stage, transfer
    tension limit, development of release bars, Vcw, horizontal-shear and torsion lambda). Creep: PCI's
    Kcr = 1.6 for sand-lightweight, 2.0 otherwise (all-lightweight included; CR x 0.8 exactly) - in place
    from the type; in the creep term of the release-stage relaxation from the release lambda (1.6 when it is
    0.85; probed with type / field normalweight / 0.6, sand / 1.0, sand / 0.7, all-lightweight / 1.0)."""
    ct = int(c.get("ConcreteType", 2) if c.get("ConcreteType") is not None else 2)
    lam = TYPE_LAMBDA.get(ct, 1.0)
    field_lam = field_lambda(c)
    lam_i = 1.0 if field_lam == 1.0 else (0.75 if field_lam == 0.75 else 0.85)
    return lam, lam_i, (1.6 if ct == 1 else 2.0), (1.6 if lam_i == 0.85 else 2.0)


def load_ebf(path):
    raw = codec.load(path)
    p = _resolve(raw)
    ce = p["ConcreteExtents"]
    L = float(ce["Length"])
    ts = ce["TypicalSection"]
    dc = p["DesignCriteria"]
    legacy_warn = []
    if "Concrete" not in dc:
        # Eriksson 4.x files (e.g. the shipped templates): ConcreteFinal / ConcreteInitial / ConcreteTopper
        fin, tpr = dc.get("ConcreteFinal") or {}, dc.get("ConcreteTopper") or {}
        fp, ip = fin.get("FinalProperties") or {}, fin.get("InitialProperties") or {}
        wc = dc.get("UnitWeight") or fin.get("UnitWeight") or 150.0
        tp_ = tpr.get("FinalProperties") or {}
        dc = dict(dc, Concrete={
            "Precast": {"Fc": fp.get("Fc") or fin.get("Fc", 5000.0), "Fci": ip.get("Fc", 3500.0), "Wc": wc,
                        "Ec": fp.get("Ec") or fin.get("ElasticModulus"), "Eci": ip.get("Ec"), "CalculatedLambda": 1.0},
            "Topping": {"Fc": tp_.get("Fc") or tpr.get("Fc", 4000.0), "Wc": tpr.get("UnitWeight", wc),
                        "Ec": tp_.get("Ec") or tpr.get("ElasticModulus")}})
        p = dict(p, DesignCriteria=dc)
        # name every value that was not in the file and was defaulted
        dflt = []
        if not (fp.get("Fc") or fin.get("Fc")):
            dflt.append("precast f'c 5000 psi")
        if not ip.get("Fc"):
            dflt.append("f'ci 3500 psi")
        if not (dc.get("UnitWeight") or fin.get("UnitWeight")):
            dflt.append("unit weight 150 pcf")
        if not (tp_.get("Fc") or tpr.get("Fc")):
            dflt.append("topping f'c 4000 psi")
        if not (fp.get("Ec") or fin.get("ElasticModulus")):
            dflt.append("Ec from f'c (ACI)")
        legacy_warn.append(f"Eriksson {p.get('FileVersion', '4.x')} file: concrete read from the legacy "
                           "ConcreteFinal/ConcreteInitial/ConcreteTopper blocks (normal weight, lambda 1.0)"
                           + ("; defaults used: " + ", ".join(dflt) if dflt else "; no defaults needed"))
    pre = dc["Concrete"]["Precast"]
    shape = shape_from(ts, legacy_warn)
    lam, lam_i, kcr, kcr_i = _lambdas(pre)
    concrete = Concrete(fc=pre["Fc"], fci=pre["Fci"], unit_weight=pre["Wc"], Ec=pre.get("Ec") or None,
                        Eci=pre.get("Eci") or None, lightweight_lambda=lam,
                        lambda_initial=lam_i if lam_i != lam else None)
    tp = ce.get("Topping") or {}
    tpc = dc["Concrete"].get("Topping", {})
    topping = Topping()
    top_warn = []
    if tp.get("IsIncluded"):
        topping = topping_from(tp, shape, L, top_warn)
        topping.concrete = Concrete(fc=tpc.get("Fc", 4000.0), fci=0.0, unit_weight=tpc.get("Wc", 150.0),
                                    Ec=tpc.get("Ec") or None)
        topping.add_weight = bool(p["StructuralModel"].get("AutoAddToppingWeight", True))

    ss = dc["StrandSteel"]
    reinf = p["Reinforcement"]
    groups = reinf.get("StrandGroups", [])
    shift = datum_shift(ts)
    strands = strands_from(groups, shape, shift)
    pull = groups[0].get("PercentPull", 0.75) if groups else 0.75
    # debonding / draping name strands by Eriksson's numbers, which count from each group's ID text (README
    # item 24): a stale text after a group was resized moves them to other strands, or to strands of two groups
    by_id = {}
    for s in strands:
        if s.id:
            by_id.setdefault(s.id, []).append(s)
    seq = [k + 1 for k in range(len(strands))]
    if [s.id for s in strands] != seq:
        legacy_warn.append("strand group ID texts (" + ", ".join(repr(str(g.get("ID") or "")) for g in groups)
                           + ") do not number the strands 1.." + str(len(strands)) + " in order; Eriksson numbers "
                           "each group from its text, so debonding / draping follow those numbers (README item 24)")
    for db in reinf.get("Debonding", []):
        for sid in db.get("StrandIDs", []):
            for s in by_id.get(sid, []):
                s.debond_start = db.get("StartDebondingLength", 0.0)
                s.debond_end = db.get("EndDebondingLength", 0.0)
    for dr in reinf.get("Draping", []):
        # the group places the strand at the member ends; the drape points set its height there
        pts = [(_loc(dr["FirstLocation"], L), dr.get("FirstHeight", 0.0))]
        if int(dr.get("DrapePoints", 1)) >= 2:
            pts.append((_loc(dr["SecondLocation"], L), dr.get("SecondHeight", 0.0)))
        pts.sort()
        for sid in dr.get("StrandIDs", []):
            for s in by_id.get(sid, []):
                s.profile = [(0.0, s.y)] + pts + [(L, s.y)]
    # strands on or too near a face are not in Eriksson's analysis (after debonding / draping: those refer to
    # the strand numbers of every placed strand)
    strands, out = strands_in_concrete(strands, shape, topping)
    if out:
        top_warn.append("strand(s) " + ", ".join(f"{s.id} at ({s.x:g}, {s.y:g})" for s in out)
                        + " left out: Eriksson Beam drops a strand unless the concrete reaches d/(2 sqrt 2) beyond "
                        "its centre on all four sides (README item 24)")
    h_pre = shape.geometry().ymax
    in_top = [s for s in strands if max([s.y] + [q[1] for q in (s.profile or [])]) > h_pre + 1e-9]
    if in_top:
        top_warn.append("strand(s) " + ", ".join(f"{s.id} at ({s.x:g}, {s.y:g})" for s in in_top)
                        + f" lie in the topping, above the {h_pre:g} in precast: analysed in place only, not at "
                        "release, handling or construction, as Eriksson Beam does (README item 24)")

    sm = p["StructuralModel"]
    roof_as_live = bool(sm.get("TreatRoofLoadsAsLiveLoads", True))
    line_loads, point_loads = [], []
    for dl in sm.get("DistributedLoads", []):
        s, e = dl["StartLoad"], dl["EndLoad"]
        x0, x1 = _loc(s, L), _loc(e, L)
        w0 = {k: v / 12.0 for k, v in _case_values(s, roof_as_live).items()}
        w1 = {k: v / 12.0 for k, v in _case_values(e, roof_as_live).items()}
        e0, e1 = s.get("Eccentricity", 0.0) or 0.0, e.get("Eccentricity", 0.0) or 0.0
        if x1 < x0:
            # a load entered backwards (its start lies past its end along the member, e.g. End-datum start 50 /
            # end 400): Eriksson Beam v5.3 applies it by its analysis points -- its torsion takes the load only
            # from the first analysis point after the span start to the last one before the span end, its shear
            # differently again; entered start-to-end the same load is exact (r4 probes, README item 40).
            # dt_solver applies it over its span.
            top_warn.append(f"line load {len(line_loads)} is entered backwards (start at {x0:g} in, end at {x1:g} in "
                            "from the member start): Eriksson Beam applies such a load only between the analysis "
                            "points inside it, dt_solver over its whole span; enter it start-to-end")
            x0, x1, w0, w1, e0, e1 = x1, x0, w1, w0, e1, e0
        line_loads.append(LineLoad(x0, x1, w0, w1, e0, e1))
    for cl in sm.get("ConcentratedLoads", []) or []:
        point_loads.append(PointLoad(_loc(cl, L), _case_values(cl, roof_as_live), cl.get("Eccentricity", 0.0) or 0.0))
    point_moments = [PointMoment(_loc(cm, L), _case_values(cm, roof_as_live))
                     for cm in sm.get("PointMoments", []) or [] if cm.get("Orientation", 0) == 0]

    br = sm["Bearing"]
    sb, eb = br["StartBearing"], br["EndBearing"]

    def handling(cfg):
        return HandlingStage(bool(cfg.get("IncludeStage", False)), cfg.get("LeftLiftLocation", 0.0),
                             cfg.get("RightLiftLocation", 0.0), cfg.get("LoadMultiplier", 1.0))

    sh = sm["SHOptions"]
    # Eriksson analyses every wind / seismic combination when the model carries wind or seismic
    # load (and the option is on), whatever the combination's own include flag
    has_lateral = any(abs(w.get(k, 0.0)) > 0 for ll in line_loads for w in (ll.w_start, ll.w_end or {}) for k in ("W", "E")) \
        or any(abs(pl.P.get(k, 0.0)) > 0 for pl in point_loads for k in ("W", "E"))

    def combos(key):
        # the combinations' own include flags decide (a case with wind load whose wind combinations are
        # switched off is analysed without them, as Eriksson does)
        out = [_combo(c) for c in dc.get(key, [])]
        # every wind combination is evaluated once with pressure and once with suction - by Eriksson also
        # without any wind load in the model (r2 discovery probes "T-Inverted T P2 30ft unloaded fc5000" and
        # "P3 pattern live one side": 9 combinations and 9 bearing results, 6 combinations + 3 suction twins)
        for c in list(out):
            if c.factors.get("W"):
                f = dict(c.factors)
                f["Ws"] = f.pop("W")
                out.append(LoadCombination(c.label + " (suction)", f, c.include))
        # Eriksson runs every seismic combination with the seismic load both ways (+E and -E): probed,
        # each E combination gives two result sets with equal and opposite E deflections, and with the
        # reversed variant every in-place stress, Mu, vuh and Av of those combinations matches
        for c in list(out):
            if c.factors.get("E"):
                f = dict(c.factors)
                f["E"] = -f["E"]
                out.append(LoadCombination(c.label + SEISMIC_TWIN_SUFFIX, f, c.include))
        return out

    sr = dc["ServiceabilityRequirements"]
    lp = dc["LossParameters"]
    ao = dc["AnalysisOptions"]
    m = ao["DeflectionMultipliers"]
    rf = dc["ResistanceFactors"]
    tmethod = {1: "PCI", 2: "Slender"}.get(ao.get("TorsionMethod", 0), "ACI")
    slender_dropped = tmethod == "Slender" and getattr(shape, "kind", "") != "spandrel"
    if slender_dropped:
        tmethod = "ACI"
    crit = Criteria(
        phi_flexure=rf["Tension"], phi_shear=rf["Shear"], phi_compression=rf["Compression"], ecu=ao.get("Ecu", 0.003),
        transfer_compression=sr["Transfer"]["CompressionAllOtherLocations"],
        transfer_compression_end=sr["Transfer"]["CompressionEndOfSimplySuported"],
        transfer_tension=sr["Transfer"]["TensionAllOtherLocations"],
        transfer_tension_end=sr["Transfer"]["TensionEndOfSimplySuported"],
        transfer_supports="lifts" if sr["Transfer"].get("SupportType", 1) == 1 else "ends",
        service_comp_total=sr["Service"]["CompressionTotalLoad"],
        service_comp_sustained=sr["Service"]["CompressionSustainedLoad"],
        class_u=sr["Service"]["TensionClassULimit"], class_t=sr["Service"]["TensionClassCLimit"],
        defl_total_limit=sr["DeflectionLimit"], defl_live_limit=sr["LLDeflectionLimit"],
        strand_dev_multiplier=ao.get("StrandDevelopmentMultiplier", 1.0),
        torsion_cover=ao.get("TorsionCover", 1.0) or 1.0,
        # Eriksson TorsionMethods: 0 ACI, 1 ZiaHsu, 2 SlenderSpandrel
        # (SlenderSpandrel is used for spandrel sections only: every Eriksson DT file carries 2)
        torsion_method=tmethod,
        # Eriksson's hogging-zone shear d (h + tension depth) and bottom-fibre Mcre: unconservative,
        # used for .ebf imports only (JSON / GUI default "conservative")
        shear_d_hogging="eriksson",
        # Eriksson's Zia-Hsu torsion past phi Tn,max: the reduced Tc and Vc are kept (JSON / GUI default
        # "no_concrete": Tc = Vc = 0)
        torsion_over_tnmax="eriksson",
        # Eriksson's calculated sum(x^2 y) with unequal ledges: the bottom-flange partition leaves the rest
        # of the taller ledge out (README item 32; JSON / GUI default "max")
        torsion_xxy_split="eriksson",
        # ... and a stem standing out beyond the flange: a ledge of negative width on that side (README item 31;
        # JSON / GUI default None, the member's own outline)
        torsion_xxy_ledges=xxy_ledges(ts),
        # Eriksson's Vci where the dead load alone cracks the bottom fibre: Mcre = |Mcr - Md| instead of
        # ACI's negative value (not conservative; .ebf imports only, JSON / GUI default "aci")
        vci_mcre="eriksson",
        # Eriksson's Vi = |Vu - Vd| where |Mu| > |Md| but |Vu| < |Vd| (0.9D combinations; ACI's Vi = 0
        # there is lower; .ebf imports only, JSON / GUI default "aci")
        vci_vi="eriksson",
        # Eriksson's cracked analysis (delta fps, crack control, Icr; README item 17): one strain profile
        # from decompression, fictitious topping force, its neutral-axis bisection (.ebf imports only)
        cracked_prestress="eriksson",
        # Eriksson's live deflection: PCI bilinear with Icr(x) along the member
        live_defl_cracked="bilinear",
        # ... and its top-cracked section at hogging points (overhangs), with the member's cracked fraction
        # (README item 17; JSON / GUI default "uncracked")
        hogging_defl_icr="eriksson",
        # Eriksson's crack-control 5/6 factor: any bar or mesh wire in the section, in tension or not
        crack_control_bars="any",
        # ... cc of every bonded strand and bar to its nearest precast surface (README item 30)
        crack_control_cover="nearest",
        # ... and a negative spacing limit reported as computed (README item 30)
        crack_spacing_negative="eriksson",
        # Eriksson's deflections: in-place camber with the in-place (final) transfer length; curvature at
        # its analysis stations, trapezoidal rule between them
        camber_lt="final",
        deflection_integration="stations",
        # Eriksson's transfer length: two passes on the midspan fse, the first with every strand fully
        # effective there (README item 34; JSON / GUI default "fixed_point")
        lt_iteration="eriksson",
        # Eriksson's live-load deflection: the live load L alone (wind, seismic, roof in the total only)
        live_defl_cases="L",
        # Eriksson's total deflection: each combination's own dead-load factor (0.6D) and roof factor
        total_defl_dead="combination",
        # Eriksson's stirrup zones: 12 in past each end (to the middle of a narrower gap), overlaps summed
        stirrup_credit="eriksson",
        # Eriksson's Class U / T / C: from the largest tension in any fibre of the precast
        service_class_fibre="any",
        # Eriksson's slender spandrel regions: the flexure region (3h or more from the bearings) with no
        # torsion steel, and its distance |x/L - xb/L| L - Lb/2 from each pad (README item 10)
        slender_flexure_region="eriksson",
        # Eriksson's Vp at a station on a drape point: the strand segment holding the station's fraction x/L,
        # compared exactly with the drape points' fractions (README item 35)
        drape_slope_tie="fraction",
        # Eriksson's Vp in Vcw: the magnitude of the net vertical prestress, whichever way it acts on the shear
        # (README item 36; not conservative)
        vp_sign="magnitude",
        # Eriksson's debond-point test on x/L in floating point (a strand exactly at an end debond point can
        # be out of the section; README item 17)
        debond_point_test="fraction",
        # Eriksson's phi Vn: Vs = Av fy d / s of the stirrups provided, not capped at 8 sqrt(f'c) bw d
        # (README item 38)
        vs_cap="eriksson",
        # Eriksson's shear and torsion steel: the transverse and rebar grades as entered (75 ksi used as 75),
        # not limited to ACI's 60 ksi (README item 43)
        shear_fy_limit="eriksson",
        # Eriksson's per-strand stress with mixed pulls: fpj_i (1 - TL / mean fpj)
        mixed_pull_fse="proportional",
        # Eriksson's flexure: concrete stress (Popovics) taken off bars and strands above the neutral
        # axis (not conservative for strands), and phi interpolated from 0.65 to the development phi
        comp_zone_steel="eriksson",
        phi_dev_transition="interpolate",
        phi_dev_weight="area",
        # bar development: each bar's own cover cb and psi_t from the concrete below it (Eriksson)
        bar_cover="section",
        # ... and a bar above the neutral axis over its compression development length (ACI 25.4.9), a
        # hooked start counted fully developed from 0.8 ldh (README item 37)
        bar_dev_compression="eriksson",
        # Eriksson's strand curve (StrandCurve_PCI): Eps eps to 0.9 fpu, power branch shifted to meet it
        strand_curve="eriksson",
        # strands in the composite topping: in place only, not at release (README 24; not physical)
        topping_strands="inplace",
        torsion_xxy=(ao.get("TorsionXXY", 0.0) or 0.0) if ao.get("XXYCalculationMethod", 1) == 0 else None,
        torsion_support_location=ao.get("TorsionSupportLocation", 12.0),
        torsion_support_spacing=ao.get("TorsionSupportSpacing", 72.0),
        debond_dev_multiplier=ao.get("StrandDebondingMultiplier", 2.0),
        # Eriksson's development of a strand debonded at one end only: the multiplier only from the debonded
        # end, the lesser of the two ends' ramps (README item 41; JSON / GUI default "strand")
        debond_dev_ends="end",
        # Eriksson's strand development multiplier scales the transfer length too (README item 41)
        strand_dev_scope="lt_ld",
        mild_dev_multiplier=ao.get("MildDevelopmentMultiplier", 1.0) or 1.0,
        hs_demand="composite" if ao.get("HorizontalShearDemand", 0) == 1 else "total",
        hs_method="PCI" if ao.get("HorizontalShearMethod", 0) == 1 else "ACI",
        hs_mue=bool(ao.get("UseMueHorizontalShear", False)),
        hs_fc="weakest" if ao.get("ShearTopping", 0) == 2 else "precast",
        service_combos=combos("ServiceCombinations"),
        strength_combos=combos("StrengthCombinations"),
        # Eriksson's lambda: in-place from the concrete type, release from the lambda field; none on the
        # Class U / T limits or in the cracked deflection's fr; on all of Table 16.4.4.2 (README item 23)
        lambda_rules="eriksson",
        # hollow core: Eriksson's per-foot results per foot of the topping's width where wider (README item 25)
        per_foot_width="topping",
        losses=LossOptions(method="MANUAL" if lp.get("LossMethod", 0) == 2 else "PCI", Kcr=kcr,
                           Kcr_initial=kcr_i if kcr_i != kcr else None,
                           humidity=lp["Humidity"], time_release_hr=lp.get("TimeAtStripping", 1 / 3) * 24,
                           time_erection_hr=lp.get("TimeAtLoading", 30.0) * 24,
                           manual_initial=lp.get("ManualInitialLosses", 0.15),
                           manual_final=lp.get("ManualFinalLosses", 0.08),
                           # Eriksson: relaxation of mixed pulls at the mean pull (lower total loss)
                           relaxation_pull="average",
                           # Eriksson's live-load regain of prestress, when the file asks for it (README item 42)
                           live_regain=bool(lp.get("IncludeLiveLoadRegain", False)),
                           # Eriksson: relaxation before the in-place stage = PCI relaxation x log10(t) / 5,
                           # the low-relaxation 270 ksi constants for every strand, and the release losses
                           # at transportation / erection (README item 1)
                           early_relaxation="eriksson", relaxation_constants="eriksson",
                           handling_losses="release"),
        deflection=DeflectionMultipliers(
            erection_camber=m["Erection"]["Camber"], erection_sw=m["Erection"]["SW"],
            inplace_camber=m["Inplace"]["Camber"], inplace_camber_topped=m["Inplace"]["Camber_topped"],
            inplace_sw=m["Inplace"]["SW"], inplace_sw_topped=m["Inplace"]["SW_topped"],
            inplace_topping=m["Inplace"]["Topping"], inplace_dl=m["Inplace"]["DL"]),
    )
    warnings = unsupported(p, tp)
    zones = stirrups_from(reinf, shape, L, strands=strands,
                          h_total=shape.height + (getattr(topping, "thickness", 0.0) or 0.0),
                          fy_t=dc["TransverseSteel"]["Yield"],
                          fy_mesh=(dc.get("MeshSteel") or dc["TransverseSteel"])["Yield"], warn=warnings)
    dt = DoubleTee(
        name=os.path.splitext(os.path.basename(path))[0], length=L, shape=shape, concrete=concrete,
        strands=strands,
        strand_steel=StrandSteel(fpu=ss["Ultimate"], Eps=ss["ElasticModulus"], pull=pull,
                                 low_relaxation=lp.get("StrandType", 0) == 0),
        mild=MildSteel(fy=dc["TransverseSteel"]["Yield"], Es=dc["TransverseSteel"]["ElasticModulus"]),
        bars=bars_from(reinf, shape, L, shift, topping),
        stirrup_zones=zones,
        rebar_steel=_steel(dc.get("RebarSteel") or dc["TransverseSteel"]),
        mesh_steel=_steel(dc.get("MeshSteel") or dc["TransverseSteel"]),
        topping=topping,
        bearing_start=_loc(sb["Location"], L), bearing_end=L - _loc(eb["Location"], L),
        bearing_length=sb.get("Length", 6.0),
        bearing_length_end=(eb.get("Length") if eb.get("Length") is not None
                            and abs(eb.get("Length") - sb.get("Length", 6.0)) > 1e-9 else None),
        line_loads=line_loads, point_loads=point_loads, point_moments=point_moments,
        pattern_live=bool(sm.get("PatternLiveLoads", False)),
        self_weight_multiplier=sm.get("SelfWeightMultiplier", 1.0),
        stripping=handling(sh["StrippingConfiguration"]), transportation=handling(sh["HandlingConfiguration"]),
        erection=handling(sh["ErectionConfiguration"]),
        criteria=crit, roof_as_live=roof_as_live,
        # Eriksson bends stadium risers about their inclined axis (no lateral restraint)
        unsymmetric_bending=shape.kind == "stadium riser",
        warnings=legacy_warn + top_warn + warnings, source="ebf",
        extra_points_in=analysis_points(p, L),
    )
    if slender_dropped and (any(ll.ecc_start or ll.ecc_end for ll in dt.line_loads)
                            or any(pl.ecc for pl in dt.point_loads)):
        dt.warnings.append("torsion: the file asks for Eriksson's slender-spandrel method, which applies to "
                           "spandrels only; ACI 318-14 22.7 is used for this section")
    from . import checks
    checks.from_ebf(p, dt)
    return dt


def analysis_points(p, L):
    """User analysis points (Settings.AnalysisPoints.AnalysisPoints, Eriksson PointData: AbsoluteLocation
    from the left end, RelativeLocation = x / PieceLength), in inches from the left end."""
    ap = ((p.get("Settings") or {}).get("AnalysisPoints") or {}).get("AnalysisPoints") or []
    if isinstance(ap, dict):
        ap = ap.get("$values", [])
    out = []
    for q in ap:
        pl = q.get("PieceLength") or 0.0
        x = q.get("AbsoluteLocation")
        if pl and abs(pl - L) > 1e-6 and q.get("RelativeLocation") is not None:
            x = q["RelativeLocation"] * L
        if x is not None and -1e-6 <= x <= L + 1e-6:
            out.append(float(x))
    return out


def unsupported(p, tp):
    """Eriksson features dt_solver does not model. Those that would make results wrong raise
    NotImplementedError; those that only make them conservative or approximate become warnings."""
    r, sm = p["Reinforcement"], p["StructuralModel"]
    stop, warn = [], []
    if any(cm.get("Orientation", 0) != 0 for cm in sm.get("PointMoments", []) or []):
        # without IncludeLateralLoads Eriksson v5.3 does not use them either (every result identical
        # without them, DT and spandrel); with it they enter its lateral analysis (warned below)
        warn.append("horizontal (lateral) point moments are ignored (as Eriksson Beam v5.3 does unless "
                    "lateral loads are included)")
    if sm.get("ShoringType", 0):
        warn.append("shoring is stored in the file but Eriksson Beam v5.3 does not use it; analysed unshored")
    dap = sm.get("Dap") or {}
    dapped = dap.get("Dapped") or any((dap.get(k) or {}).get("DapEnd") for k in ("StartDap", "EndDap"))
    if dapped:
        from . import checks
        if "dap" not in dict(checks.modules()):
            stop.append("dapped ends")
    if stop:
        raise NotImplementedError("not modelled by dt_solver, results would be wrong: " + ", ".join(stop))
    tr = r.get("TransverseReinforcement") or {}
    if tr.get("TransverseEntity") and tr.get("TransverseMode", 0) != 1:
        warn.append("stirrups in the file are ignored: Eriksson's transverse mode is 'Av required' (Av required is reported)")
    if any(m.get("UseForAv") and m.get("Orientation", 1) != 0 for m in r.get("Mesh", []) or []):
        warn.append("horizontal mesh marked 'use for Av' is not counted as shear reinforcement (stem mesh is)")
    if (any(m.get("UseForAv") and m.get("Orientation", 1) == 0 for m in r.get("Mesh", []) or [])
            and tr.get("TransverseMode", 0) != 1):
        warn.append("stem mesh marked 'use for Av' is ignored: Eriksson's transverse mode is 'Av required'")
    if sm.get("IncludeLateralLoads"):
        warn.append("lateral (horizontal) loads are not modelled; only vertical loads and torsion are analysed")
    # (varying topping thickness: warned by topping_from)
    if sm.get("ContainsTorsion"):
        warn.append("torsion from eccentric loads is checked; ledge (hanger / punching) design is not modelled")
    warn.extend(unread_options(p))
    return warn


# Eriksson inputs dt_solver does not read (README "Input checks"): (path, value every sample and verification
# file holds, what dt_solver does instead). A file with another value gets a warning: the effect is not modelled
# and was not probed.
UNREAD = [
    ("DesignCriteria.ServiceabilityRequirements.Service.PercentTransientLoadSustrained", 0.0,
     "no part of the transient load is taken as sustained"),
    ("DesignCriteria.AnalysisOptions.DeflectionStiffnessMultiplier", 1.0, "deflections with the full stiffness"),
    ("DesignCriteria.AnalysisOptions.UseMildReinInDeflections", False, "mild steel left out of the deflections"),
    ("DesignCriteria.Concrete.Precast.ElasticityMultiplier", 1.0, "Ec of the precast as given"),
    ("DesignCriteria.Concrete.Topping.ElasticityMultiplier", 1.0, "Ec of the topping as given"),
    ("DesignCriteria.AnalysisOptions.FlexureCapacityIgnoreDistance", 0.0, "flexural capacity checked to the ends"),
    ("DesignCriteria.AnalysisOptions.ShearCover", 0.0, "shear d from the steel depths"),
    ("DesignCriteria.AnalysisOptions.ReduceShearNearSupports", False, "no shear reduction near the supports"),
    ("DesignCriteria.AnalysisOptions.ReduceTorsionNearSupports", False, "no torsion reduction near the supports"),
    ("DesignCriteria.AnalysisOptions.UseFlangeInShear", False, "the web alone resists shear"),
    ("DesignCriteria.AnalysisOptions.UseFlangeInTorsion", False, "the web (and ledges) alone resist torsion"),
    ("DesignCriteria.AnalysisOptions.TreatAsSlab", False, "checked as a beam"),
    ("DesignCriteria.AnalysisOptions.CompositeNonComposite", 0, "composite topping"),
    ("StructuralModel.SelfWeightEccentricity", 0.0, "self weight through the shear centre (no torsion)"),
    ("StructuralModel.IgnoreLeftCantileverLoading", False, "loads on the start overhang applied"),
    ("StructuralModel.IgnoreRightCantileverLoading", False, "loads on the end overhang applied"),
] + [(f"StructuralModel.SHOptions.{k}Configuration.PickPoints", 0, f"{k.lower()} on one pair of lift points")
     for k in ("Stripping", "Handling", "Erection")]


def unread_options(p):
    out = []
    for path, default, ours in UNREAD:
        v = p
        for k in path.split("."):
            v = v.get(k) if isinstance(v, dict) else None
        if v is None or v == default or (isinstance(default, float) and isinstance(v, (int, float))
                                         and abs(v - default) < 1e-12):
            continue
        out.append(f"{path} = {v!r} is not read by dt_solver ({ours}); Eriksson's result may differ")
    lp = (p.get("DesignCriteria") or {}).get("LossParameters") or {}
    if lp.get("LossMethod", 0) == 1:
        out.append("time-dependent losses (LossMethod 1) are not modelled: PCI Design Handbook losses are used")
    rf = (p.get("DesignCriteria") or {}).get("ResistanceFactors") or {}
    if rf.get("Torsion") is not None and abs(rf["Torsion"] - rf.get("Shear", rf["Torsion"])) > 1e-12:
        out.append(f"torsion phi {rf['Torsion']} differs from the shear phi {rf.get('Shear')}; dt_solver uses the "
                   "shear phi for torsion")
    for i, dl in enumerate((p.get("StructuralModel") or {}).get("DistributedLoads") or []):
        if dl.get("LoadType", 0) not in (0, None) or (dl.get("TributaryWidth") or 0.0):
            out.append(f"line load {i}: LoadType {dl.get('LoadType')} / tributary width {dl.get('TributaryWidth')} "
                       "not read; its values are applied as plf")
    return out
