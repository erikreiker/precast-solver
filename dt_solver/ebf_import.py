"""Build a DoubleTee model from an Eriksson Beam .ebf file (T-beam / double tee projects).

Only the file is read (pure Python, via eriksson_beam.codec); Eriksson Beam is not needed.
Eriksson stores lengths in inches, stresses in psi and line loads in plf.
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from eriksson_beam import codec  # noqa: E402

from .model import (Concrete, Criteria, DeflectionMultipliers, DoubleTee, HandlingStage,
                    LineLoad, LoadCombination, LossOptions, MildBar, PointLoad, PointMoment, Strand, StrandSteel, StirrupZone,
                    Topping, MildSteel)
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


def shape_from(ts):
    """Eriksson typical section -> dt_solver shape (fillets/chamfers ignored, as in Eriksson's properties)."""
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
        return LedgerShape(flange_width=ts["FlangeWidth"], flange_left_thickness=ts["FlangeLeftThickness"],
                           flange_right_thickness=ts["FlangeRightThickness"], stem_height=ts["StemHeight"],
                           stem_width=ts["StemWidth"],
                           stem_from_right=None if centred else _g(ts, "stemLocation", "StemLocation", default=0.0),
                           kind="inverted tee" if centred else "L beam")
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


def strands_from(groups, shape):
    """Strand groups -> strands, numbered as Eriksson numbers them (row by row, group by group)."""
    strands = []
    geom = shape.geometry()
    x_left, x_right = geom.xmin, geom.xmax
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
            xs = [xl] if cols == 1 else [xl + (xr - xl) * k / (cols - 1) for k in range(cols)]
        for r in range(rows):
            for x in xs:
                strands.append(Strand(x=x, y=y0 + r * g["RowSpacing"], area=area, diameter=dia,
                                      id=len(strands) + 1, pull=pull))
    return strands


ANCHOR = {0: "straight", 1: "headed", 2: "hook", 3: "hook", 4: "headed"}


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


def bars_from(reinf, shape, L):
    """Rebar groups and mesh -> MildBar list. Rows (columns) are spaced evenly between the bottom and
    top row (left and right column) locations, one row sits midway; bars outside the concrete are dropped."""
    from .validate import _inside
    geom = shape.geometry()
    H, x0, x1 = geom.ymax, geom.xmin, geom.xmax
    inside = lambda x, y: any(_inside(p, x, y) for p in geom.solids) and not any(_inside(v, x, y) for v in geom.voids)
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
            pts = [(m.get("Elevation", 0.0), y) for y in _wires(a0, H - a1, w.get("Spacing", 0.0))]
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
    shape = shape_from(ts)
    concrete = Concrete(fc=pre["Fc"], fci=pre["Fci"], unit_weight=pre["Wc"], Ec=pre.get("Ec") or None,
                        Eci=pre.get("Eci") or None, lightweight_lambda=pre.get("CalculatedLambda", 1.0) or 1.0)
    tp = ce.get("Topping") or {}
    tpc = dc["Concrete"].get("Topping", {})
    topping = Topping()
    if tp.get("IsIncluded"):
        align = {0: "left", 1: "center", 2: "right"}.get(tp.get("ToppingAlignment", 1), "center")
        topping = Topping(thickness=tp.get("MidThickness", 0.0), width=tp.get("Width", 0.0),
                          concrete=Concrete(fc=tpc.get("Fc", 4000.0), fci=0.0, unit_weight=tpc.get("Wc", 150.0),
                                            Ec=tpc.get("Ec") or None),
                          composite=True, add_weight=bool(p["StructuralModel"].get("AutoAddToppingWeight", True)),
                          haunch_thickness=tp.get("HaunchThickness", 0.0) or 0.0,
                          haunch_width=tp.get("HaunchWidth", 0.0) or 0.0, alignment=align)

    ss = dc["StrandSteel"]
    reinf = p["Reinforcement"]
    groups = reinf.get("StrandGroups", [])
    strands = strands_from(groups, shape)
    pull = groups[0].get("PercentPull", 0.75) if groups else 0.75
    for db in reinf.get("Debonding", []):
        for sid in db.get("StrandIDs", []):
            if 1 <= sid <= len(strands):
                strands[sid - 1].debond_start = db.get("StartDebondingLength", 0.0)
                strands[sid - 1].debond_end = db.get("EndDebondingLength", 0.0)
    for dr in reinf.get("Draping", []):
        # the group places the strand at the member ends; the drape points set its height there
        pts = [(_loc(dr["FirstLocation"], L), dr.get("FirstHeight", 0.0))]
        if int(dr.get("DrapePoints", 1)) >= 2:
            pts.append((_loc(dr["SecondLocation"], L), dr.get("SecondHeight", 0.0)))
        pts.sort()
        for sid in dr.get("StrandIDs", []):
            if 1 <= sid <= len(strands):
                s = strands[sid - 1]
                s.profile = [(0.0, s.y)] + pts + [(L, s.y)]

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
                out.append(LoadCombination(c.label + " (-E)", f, c.include))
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
        # Eriksson's Vci where the dead load alone cracks the bottom fibre: Mcre = |Mcr - Md| instead of
        # ACI's negative value (not conservative; .ebf imports only, JSON / GUI default "aci")
        vci_mcre="eriksson",
        # Eriksson's cracked analysis (delta fps, crack control, Icr; README item 17): one strain profile
        # from decompression, fictitious topping force, its neutral-axis bisection (.ebf imports only)
        cracked_prestress="eriksson",
        # Eriksson's live deflection: PCI bilinear with Icr(x) along the member
        live_defl_cracked="bilinear",
        # Eriksson's crack-control 5/6 factor: any bonded bar or mesh wire in tension
        crack_control_bars="any",
        # ... and a bar's cc to the nearest precast surface (README item 26)
        crack_control_cover="nearest",
        # Eriksson's deflections: in-place camber with the in-place (final) transfer length; curvature at
        # its analysis stations, trapezoidal rule between them
        camber_lt="final",
        deflection_integration="stations",
        # Eriksson's live-load deflection: the live load L alone (wind, seismic, roof in the total only)
        live_defl_cases="L",
        # Eriksson's total deflection: each combination's own dead-load factor (0.6D) and roof factor
        total_defl_dead="combination",
        # Eriksson's stirrup zones: 12 in past each end (to the middle of a narrower gap), overlaps summed
        stirrup_credit="eriksson",
        # Eriksson's Class U / T / C: from the largest tension in any fibre of the precast
        service_class_fibre="any",
        # Eriksson's slender spandrel flexure region (3h or more from the bearings): no torsion steel there
        slender_flexure_region="eriksson",
        # Eriksson's per-strand stress with mixed pulls: fpj_i (1 - TL / mean fpj)
        mixed_pull_fse="proportional",
        # Eriksson's flexure: concrete stress (Popovics) taken off bars and strands above the neutral
        # axis (not conservative for strands), and phi interpolated from 0.65 to the development phi
        comp_zone_steel="eriksson",
        phi_dev_transition="interpolate",
        phi_dev_weight="area",
        # bar development: each bar's own cover cb and psi_t from the concrete below it (Eriksson)
        bar_cover="section",
        # Eriksson's strand curve (StrandCurve_PCI): Eps eps to 0.9 fpu, power branch shifted to meet it
        strand_curve="eriksson",
        torsion_xxy=(ao.get("TorsionXXY", 0.0) or 0.0) if ao.get("XXYCalculationMethod", 1) == 0 else None,
        torsion_support_location=ao.get("TorsionSupportLocation", 12.0),
        torsion_support_spacing=ao.get("TorsionSupportSpacing", 72.0),
        debond_dev_multiplier=ao.get("StrandDebondingMultiplier", 2.0),
        mild_dev_multiplier=ao.get("MildDevelopmentMultiplier", 1.0) or 1.0,
        hs_demand="composite" if ao.get("HorizontalShearDemand", 0) == 1 else "total",
        hs_method="PCI" if ao.get("HorizontalShearMethod", 0) == 1 else "ACI",
        hs_mue=bool(ao.get("UseMueHorizontalShear", False)),
        hs_fc="weakest" if ao.get("ShearTopping", 0) == 2 else "precast",
        service_combos=combos("ServiceCombinations"),
        strength_combos=combos("StrengthCombinations"),
        losses=LossOptions(method="MANUAL" if lp.get("LossMethod", 0) == 2 else "PCI",
                           humidity=lp["Humidity"], time_release_hr=lp.get("TimeAtStripping", 1 / 3) * 24,
                           time_erection_hr=lp.get("TimeAtLoading", 30.0) * 24,
                           manual_initial=lp.get("ManualInitialLosses", 0.15),
                           manual_final=lp.get("ManualFinalLosses", 0.08),
                           # Eriksson: relaxation of mixed pulls at the mean pull (lower total loss)
                           relaxation_pull="average",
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
        bars=bars_from(reinf, shape, L),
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
        warnings=legacy_warn + warnings, source="ebf",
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
    if tp.get("IsIncluded") and (abs(tp.get("StartThickness", 0) - tp.get("MidThickness", 0)) > 1e-6
                                 or abs(tp.get("EndThickness", 0) - tp.get("MidThickness", 0)) > 1e-6):
        warn.append(f"varying topping thickness in the file: Eriksson Beam v5.3 (constant-thickness topping) and "
                    f"dt_solver use the mid thickness {tp.get('MidThickness')} in throughout")
    if sm.get("ContainsTorsion"):
        warn.append("torsion from eccentric loads is checked; ledge (hanger / punching) design is not modelled")
    return warn
