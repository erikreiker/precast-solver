"""Build verification cases that need Eriksson's own object model (draping, rebar, stirrups, ...):
open a base .ebf with the installed Eriksson Beam, change it through its API and save it with
Eriksson's BeamProject.Save. Run with the 32-bit venv:

    .venv32\\Scripts\\python.exe verification\\make_api_cases.py [case names]

then extract_reference.py on the new files.
"""
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, ROOT)
CASES_DIR = os.path.join(ROOT, "verification", "cases")


def drape(p, ids, points, heights):
    """points: drape locations (in) from the member start; heights: strand heights there (in)."""
    from Eriksson.Core.Project.Beam import StrandDraping
    d = StrandDraping()
    d.DrapePoints = len(points)
    d.FirstLocation.Location = points[0]
    d.FirstHeight = heights[0]
    if len(points) > 1:
        d.SecondLocation.Datum = d.FirstLocation.Datum   # default datum is the member end
        d.SecondLocation.Location = points[1]
        d.SecondHeight = heights[1]
    for i in ids:
        d.StrandIDs.Add(i)
    p.Reinforcement.Draping.Add(d)


def harped_2pt(p):
    L = p.ConcreteExtents.Length
    drape(p, [9, 10], [0.4 * L, 0.6 * L], [3.0, 3.0])


def harped_1pt(p):
    L = p.ConcreteExtents.Length
    drape(p, [7, 8, 9, 10], [0.5 * L], [3.0])


def bars(p, size, rows, cols, bottom, top, left, right, start=2.0, end=2.0, bottom_datum="Bottom", top_datum="Top",
         start_cond=None, end_cond=None, start_datum=None, end_datum=None):
    """Rebar group: rows evenly from `bottom` to `top` (heights measured from the given datums),
    columns evenly from `left` (from the left edge) to `right` (from the right edge), along the
    member from `start` (from the start) to `end` (from the end; start_datum / end_datum "Start" or "End"
    measure them from the other end); start_cond / end_cond: the bar-end condition by name (Straight,
    Headed, Hook90, Hook180, MechanicallyAnchored)."""
    from Eriksson.Core.Project.Beam import Rebar
    rb = Rebar()
    rb.Size = getattr(type(rb.Size), size)
    if start_cond:
        rb.StartCondition = getattr(type(rb.StartCondition), start_cond)
    if end_cond:
        rb.EndCondition = getattr(type(rb.EndCondition), end_cond)
    rb.RowQuantity, rb.ColumnQuantity = rows, cols
    hd = type(rb.BottomRowLocation.Datum)
    rb.BottomRowLocation.Datum = getattr(hd, bottom_datum)
    rb.BottomRowLocation.Location = bottom
    rb.TopRowLocation.Datum = getattr(hd, top_datum)
    rb.TopRowLocation.Location = top
    rb.LeftColumnLocation.Location, rb.RightColumnLocation.Location = left, right
    rb.StartPosition.Location, rb.EndPosition.Location = start, end
    if start_datum:
        rb.StartPosition.Datum = getattr(type(rb.StartPosition.Datum), start_datum)
    if end_datum:
        rb.EndPosition.Datum = getattr(type(rb.EndPosition.Datum), end_datum)
    p.Reinforcement.Rebar.Add(rb)


def dt_rebar(p):
    # one #6 per stem near the bottom, six #4 in the flange over the middle of the member
    bars(p, "US_Rebar_6", 1, 2, 3.0, 29.0, 35.75, 35.75)
    bars(p, "US_Rebar_4", 1, 6, 31.0, 1.0, 10.0, 10.0, 12.0, 12.0)


def it_top_steel(p):
    # top bars in the stem of the inverted tee to carry the release tension (ACI 24.5.3.2.1)
    bars(p, "US_Rebar_6", 1, 4, 38.0, 2.0, 10.0, 10.0)


def lb_top_steel(p):
    bars(p, "US_Rebar_5", 1, 3, 38.0, 2.0, 10.0, 2.0)   # stem spans x = 8..32 in


def sp_top_bars(p):
    # two #5 1.5 in below the top of the 90 in spandrel (clear cover 1.19 in to the top, 1.69 in to the sides),
    # 2 in from each end: in the flexural compression zone of the span
    bars(p, "US_Rebar_5", 1, 2, 88.5, 1.5, 2.0, 10.0, 2.0, 2.0)


def sp_top_bars_from(start):
    """Two #5 bars 1 in below the top of the 90 in spandrel (2 and 6 in from its back face), from `start` to
    2 in from the end: in the flexural compression zone, partly developed just past `start`."""
    def f(p):
        bars(p, "US_Rebar_5", 1, 2, 89.0, 1.0, 2.0, 10.0, float(start), 2.0)
    return f


def lb_compression_bars(p):
    """L beam: two #5 top bars 2 in below the top from 240 in, in the sagging compression zone, and two #5
    bottom bars 3 in above the bottom from 565 in, in the hogging compression zone of the 30 in overhang."""
    bars(p, "US_Rebar_5", 1, 2, 38.0, 2.0, 10.0, 2.0, 240.0, 2.0)
    bars(p, "US_Rebar_5", 1, 2, 3.0, 37.0, 10.0, 2.0, 565.0, 2.0)


def lb_top_bars_mechanical(p):
    """L beam: two #5 top bars 2 in below the top from 12 in to mid-span (300 in from the end), mechanically
    anchored at both ends: in tension at release next to the support, in the flexural compression zone at
    mid-span."""
    bars(p, "US_Rebar_5", 1, 2, 38.0, 2.0, 10.0, 2.0, 12.0, 300.0, start_cond="MechanicallyAnchored",
         end_cond="MechanicallyAnchored")


def dt_mesh(p):
    """Flange mesh (horizontal, line wires along the member) and stem mesh (vertical)."""
    from Eriksson.Core.Project.Beam import Mesh
    m = Mesh()
    m.Orientation = type(m.Orientation).Horizontal
    m.Elevation = 31.0
    m.StartPositionInCrossSection = m.EndPositionInCrossSection = 6.0
    m.StartPositionDownLength = m.EndPositionDownLength = 6.0
    m.LineWire.Spacing = 12.0
    p.Reinforcement.Mesh.Add(m)
    m = Mesh()
    m.Orientation = type(m.Orientation).Vertical
    m.Elevation = 35.75
    m.StartPositionInCrossSection = m.EndPositionInCrossSection = 4.0
    m.LineWire.Spacing = 6.0
    p.Reinforcement.Mesh.Add(m)


def mesh_vertical(x, bottom=3.0, top=3.0, spacing=6.0, start=2.0, end=2.0):
    """A vertical mesh sheet at x (from the left edge), wires from `bottom` (above the bottom) to `top` (below the
    top) at `spacing`, along the member from `start` (from the start) to `end` (from the end)."""
    def f(p):
        from Eriksson.Core.Project.Beam import Mesh
        m = Mesh()
        m.Orientation = type(m.Orientation).Vertical
        m.Elevation = float(x)
        m.StartPositionInCrossSection, m.EndPositionInCrossSection = float(bottom), float(top)
        m.StartPositionDownLength, m.EndPositionDownLength = float(start), float(end)
        m.LineWire.Spacing = float(spacing)
        p.Reinforcement.Mesh.Add(m)
    return f


def dt60_rebar(p):
    bars(p, "US_Rebar_7", 1, 2, 3.0, 29.0, 35.75, 35.75)


def dt60_rebar_creep(humidity=40.0, live=1000.0, creep=True, with_bars=True):
    """Crack control with bonded bars where creep and shrinkage act (Delta fps, README item 8):
    no superimposed dead load or topping weight (creep loss > 0), other humidity, more live load."""
    def f(p):
        if with_bars:
            dt60_rebar(p)
        p.DesignCriteria.LossParameters.Humidity = humidity
        if creep:
            p.StructuralModel.AutoAddToppingWeight = False
            for end in ("StartLoad", "EndLoad"):
                ld = getattr(p.StructuralModel.DistributedLoads[0], end)
                ld.DeadComposite, ld.Live = 0.0, live
    return f


def stirrups(p, size, legs, spacing, qty, start, symmetric=True, shape="Vertical"):
    from Eriksson.Core.Project.Beam import TransverseReinforcementEntity
    t = TransverseReinforcementEntity()
    t.BarSize = type(t.BarSize).US_Rebar_11   # the area is set when the size changes
    t.BarSize = getattr(type(t.BarSize), size)
    t.Shape = getattr(type(t.Shape), shape)
    t.Legs, t.Spacing, t.Quantity = legs, spacing, qty
    t.ZoneLength = spacing * qty
    t.StartLocation.Location = start
    t.Symmetric = symmetric
    t.Shape = getattr(type(t.Shape), shape)
    t.UseForShear = True
    tr = p.Reinforcement.TransverseReinforcement
    tr.TransverseEntity.Add(t)
    tr.TransverseMode = type(tr.TransverseMode).AvProvided


def dt_stirrups(p):
    # 60 ft tee needing shear steel: #3 single legs (one per stem) at 6 in near the ends, 12 in further in
    stirrups(p, "US_Rebar_3", 2, 6.0, 12, 2.0)
    stirrups(p, "US_Rebar_3", 2, 12.0, 10, 74.0)


def stem_mesh_av(cross_spacing=4.0, av_provided_mode=False, stems_x=(35.75, 107.75), use_for_av=True):
    """Vertical stem mesh (one sheet per stem) whose cross wires count as Av (Mesh.UseForAv)."""
    def f(p):
        from Eriksson.Core.Project.Beam import Mesh
        for xs in stems_x:
            m = Mesh()
            m.Orientation = type(m.Orientation).Vertical
            m.Elevation = xs
            m.StartPositionInCrossSection = m.EndPositionInCrossSection = 4.0
            m.LineWire.Spacing = 6.0
            m.CrossWire.Spacing = cross_spacing
            m.UseForAv = use_for_av
            p.Reinforcement.Mesh.Add(m)
        if av_provided_mode:
            tr = p.Reinforcement.TransverseReinforcement
            tr.TransverseMode = type(tr.TransverseMode).AvProvided
    return f


def dt_stirrups_av_required(p):
    """The 60 ft tee's stirrups with Eriksson's transverse mode left at 'Av required'."""
    dt_stirrups(p)
    tr = p.Reinforcement.TransverseReinforcement
    tr.TransverseMode = type(tr.TransverseMode).AvRequired


def horizontal_moment(location=180.0, dead=100000.0, live=200000.0):
    """Point moment about the vertical axis (ConcentratedLoad.Orientation horizontal)."""
    def f(p):
        from Eriksson.Core.Project.Beam import ConcentratedLoad
        c = ConcentratedLoad()
        c.Location = location
        c.DeadComposite = dead
        c.Live = live
        names = [n for n in type(c.Orientation).GetNames(type(c.Orientation))]
        c.Orientation = getattr(type(c.Orientation), [n for n in names if n.lower().startswith("hor")][0])
        p.StructuralModel.PointMoments.Add(c)
    return f


def point_moment(p):
    from Eriksson.Core.Project.Beam import ConcentratedLoad
    c = ConcentratedLoad()
    c.Location = 180.0
    c.DeadComposite = 100000.0
    c.Live = 200000.0
    p.StructuralModel.PointMoments.Add(c)


def cantilever(p, pattern=False):
    """End bearing 8 ft in from the end (8 ft cantilever) with top bars over the support."""
    br = p.StructuralModel.Bearing.EndBearing
    br.Location.Location = 96.0
    bars(p, "US_Rebar_5", 1, 6, 31.0, 1.0, 10.0, 10.0, 360.0, 2.0)
    p.StructuralModel.PatternLiveLoads = pattern


def setp(obj, name, value):
    """Set a .NET property through reflection (the typical section is typed as its base class)."""
    prop = obj.GetType().GetProperty(name)
    if prop is None:
        raise AttributeError(name)
    import System
    typed = System.Int32(int(value)) if prop.PropertyType.Name == "Int32" else System.Double(float(value))
    prop.SetValue(obj, typed)
    print("  ", name, "=", prop.GetValue(obj))


def wind(p):
    for end in ("StartLoad", "EndLoad"):
        ld = getattr(p.StructuralModel.DistributedLoads[0], end)
        ld.Pressure, ld.Suction = 300.0, 400.0


def line_suction(suction):
    """Wind suction (plf as entered; negative = upward) on every distributed load that carries wind pressure."""
    def f(p):
        for d in p.StructuralModel.DistributedLoads:
            for end in ("StartLoad", "EndLoad"):
                ld = getattr(d, end)
                if ld.Pressure > 0:
                    ld.Suction = float(suction)
    return f


def strand06(p):
    g = p.Reinforcement.StrandGroups[0]
    names = list(__import__("System").Enum.GetNames(g.StrandDiameter.GetType()))
    print("strand diameters:", names)
    g.StrandDiameter = getattr(type(g.StrandDiameter), [n for n in names if n.startswith("_6") or n == "_600"][0])
    g.RowQuantity = 4


def lightweight(p):
    pre = p.DesignCriteria.Concrete.Precast
    pre.Wc = 120.0
    pre.Ec = round(33 * 120 ** 1.5 * pre.Fc ** 0.5)
    pre.Eci = round(33 * 120 ** 1.5 * pre.Fci ** 0.5)


def point_loads(p):
    from Eriksson.Core.Project.Beam import ConcentratedLoad
    for x, dl, ll in ((150.0, 2000.0, 4000.0), (300.0, 3000.0, 6000.0)):
        c = ConcentratedLoad()
        c.Location, c.DeadComposite, c.Live = x, dl, ll
        p.StructuralModel.ConcentratedLoads.Add(c)


def handling(p):
    sh = p.StructuralModel.SHOptions
    for cfg, lift, mult in ((sh.HandlingConfiguration, 60.0, 1.5), (sh.ErectionConfiguration, 36.0, 1.2)):
        cfg.IncludeStage = True
        cfg.LeftLiftLocation = cfg.RightLiftLocation = lift
        cfg.LoadMultiplier = mult


def mixed_pull(p):
    g = p.Reinforcement.StrandGroups[0]
    g.PercentPull = 0.75


def manual_losses(p):
    lp = p.DesignCriteria.LossParameters
    lp.LossMethod = type(lp.LossMethod)(2)
    lp.ManualInitialLosses, lp.ManualFinalLosses = 0.10, 0.12


def untopped(p):
    tp = p.ConcreteExtents.Topping
    tp.ToppingType = getattr(type(tp.ToppingType), "None")
    p.StructuralModel.AutoAddToppingWeight = False


def stems(n):
    def f(p):
        ts = p.ConcreteExtents.TypicalSection
        setp(ts, "StemQuantity", n)
        width = 72.0 if n == 1 else 48.0 * n
        setp(ts, "FlangeWidth", width)
        if n > 1:
            setp(ts, "StemSpacing", 48.0)
        p.ConcreteExtents.Topping.Width = width
        p.Reinforcement.Debonding.Clear()
    return f


def hollow_core_2ft(p):
    ts = p.ConcreteExtents.TypicalSection
    setp(ts, "SlabWidth", 24.0)
    setp(ts, "CoreQuantity", 2)
    setp(ts, "FirstCoreFromLeft", 8.0)
    setp(ts, "LastCoreFromRight", 8.0)
    g = p.Reinforcement.StrandGroups[0]          # three strands, the middle one between the cores
    g.ColumnQuantity = 3
    g.LeftColumnLocation.Location = g.RightColumnLocation.Location = 4.0
    p.ConcreteExtents.Topping.Width = 24.0


def analysis_option(**kw):
    """Set DesignCriteria.AnalysisOptions fields (enum members given by name)."""
    def f(p):
        ao = p.DesignCriteria.AnalysisOptions
        for k, v in kw.items():
            cur = getattr(ao, k)
            if isinstance(v, str):
                v = getattr(type(cur), v)
            setattr(ao, k, v)
            print("  ", k, "=", getattr(ao, k))
    return f


def analysis_points(*xs_in):
    """Add user analysis points (Settings.AnalysisPoints, absolute distance from the left end, in)."""
    def f(p):
        from Eriksson.Core.Project import PointData
        for x in xs_in:
            pd = PointData()
            pd.PieceLength = p.ConcreteExtents.Length
            pd.AbsoluteLocation = float(x)
            pd.RelativeLocation = float(x) / p.ConcreteExtents.Length
            pd.InitialStages = True
            pd.FinalStages = True
            p.Settings.AnalysisPoints.AnalysisPoints.Add(pd)
            print("   analysis point", x)
    return f


def combine(*fs):
    def f(p):
        for g in fs:
            g(p)
    return f


def length(new_in, move_point_loads=True):
    """Change the member length; point loads move in proportion (distributed loads span the member)."""
    def f(p):
        old = p.ConcreteExtents.Length
        p.ConcreteExtents.Length = float(new_in)
        if move_point_loads:
            for c in p.StructuralModel.ConcentratedLoads:
                c.Location = round(c.Location * new_in / old, 3)
        print("   length", old, "->", p.ConcreteExtents.Length)
    return f


def scale_loads(k):
    """Multiply every superimposed gravity load (distributed and concentrated) by k."""
    def f(p):
        sm = p.StructuralModel
        for d in sm.DistributedLoads:
            for end in ("StartLoad", "EndLoad"):
                ld = getattr(d, end)
                ld.DeadComposite, ld.DeadNonComposite, ld.Live = ld.DeadComposite * k, ld.DeadNonComposite * k, ld.Live * k
        for c in sm.ConcentratedLoads:
            c.DeadComposite, c.DeadNonComposite, c.Live = c.DeadComposite * k, c.DeadNonComposite * k, c.Live * k
    return f


def scale_dead_live(kdnc, kdc, kl=1.0):
    """Multiply the superimposed non-composite dead load by kdnc, the composite dead load by kdc and the
    live load by kl (distributed and concentrated loads)."""
    def f(p):
        sm = p.StructuralModel
        for d in sm.DistributedLoads:
            for end in ("StartLoad", "EndLoad"):
                ld = getattr(d, end)
                ld.DeadNonComposite, ld.DeadComposite, ld.Live = ld.DeadNonComposite * kdnc, ld.DeadComposite * kdc, ld.Live * kl
        for c in sm.ConcentratedLoads:
            c.DeadNonComposite, c.DeadComposite, c.Live = c.DeadNonComposite * kdnc, c.DeadComposite * kdc, c.Live * kl
        print("   Dnc x", kdnc, "Dc x", kdc, "L x", kl)
    return f


def scale_dead(k_nc, k_c):
    """Multiply every distributed and concentrated non-composite dead load by k_nc, composite dead load by k_c
    (scale_dead_live with the live load unchanged)."""
    return scale_dead_live(k_nc, k_c, 1.0)


def dead_non_composite(p):
    """Every superimposed dead load non-composite (distributed and concentrated): Dnc + Dc, Dc = 0."""
    sm = p.StructuralModel
    for d in sm.DistributedLoads:
        for end in ("StartLoad", "EndLoad"):
            ld = getattr(d, end)
            ld.DeadNonComposite, ld.DeadComposite = ld.DeadNonComposite + ld.DeadComposite, 0.0
    for c in sm.ConcentratedLoads:
        c.DeadNonComposite, c.DeadComposite = c.DeadNonComposite + c.DeadComposite, 0.0


def remove_strand_groups(*idx):
    """Remove the strand groups at these indices (Reinforcement.StrandGroups)."""
    def f(p):
        gs = p.Reinforcement.StrandGroups
        for i in sorted(idx, reverse=True):
            gs.RemoveAt(i)
    return f


def debond(ids, start, end):
    """Debond the strands with these IDs over start / end in from the member's ends."""
    def f(p):
        from Eriksson.Core.Project.Beam import Debonding
        d = Debonding()
        d.StartDebondingLength, d.EndDebondingLength = float(start), float(end)
        for i in ids:
            d.StrandIDs.Add(int(i))
        p.Reinforcement.Debonding.Add(d)
    return f


def debond_lengths(start, end=None):
    """The base file's own debonding entries to (start, end) in from the member's ends (end None: = start)."""
    def f(p):
        for d in p.Reinforcement.Debonding:
            d.StartDebondingLength = float(start)
            d.EndDebondingLength = float(start if end is None else end)
            print("   debond", list(d.StrandIDs), d.StartDebondingLength, d.EndDebondingLength)
    return f


def girder_d3(length_in, drapes, points):
    """The r2 discovery girder D3: inverted tee, f'c 8000 / 5500, humidity 80 %, debonding 120 in, loads x1.15,
    the two top strands (31, 32; 38 in at the ends) draped to 6 in at `drapes` (in from the start)."""
    return combine(length(length_in), concrete(8000, 5500), humidity(80), debond_lengths(120.0),
                   lambda p: drape(p, [31, 32], list(drapes), [6.0, 6.0]), scale_loads(1.15),
                   analysis_points(*points))


def point_load(x_frac, dead=0.0, live=0.0, dead_nc=0.0):
    """One concentrated load at x_frac of the length (composite dead, live, non-composite dead; lb)."""
    def f(p):
        from Eriksson.Core.Project.Beam import ConcentratedLoad
        c = ConcentratedLoad()
        c.Location = round(x_frac * p.ConcreteExtents.Length, 2)
        c.DeadComposite, c.Live, c.DeadNonComposite = float(dead), float(live), float(dead_nc)
        p.StructuralModel.ConcentratedLoads.Add(c)
        print("   point load at", c.Location, dead, live, dead_nc)
    return f


def split_point_loads(k_nc, k_c, k_l):
    """Every concentrated load: non-composite dead = k_nc x its composite dead D, composite dead = k_c x D,
    live x k_l."""
    def f(p):
        for c in p.StructuralModel.ConcentratedLoads:
            D = c.DeadComposite
            c.DeadNonComposite, c.DeadComposite, c.Live = k_nc * D, k_c * D, k_l * c.Live
    return f


def concrete(fc=None, fci=None):
    """f'c / f'ci with Ec, Eci = 33 wc^1.5 sqrt(f) (as the design files carry them)."""
    def f(p):
        pre = p.DesignCriteria.Concrete.Precast
        if fc:
            pre.Fc = float(fc)
            pre.Ec = round(33 * pre.Wc ** 1.5 * pre.Fc ** 0.5)
        if fci:
            pre.Fci = float(fci)
            pre.Eci = round(33 * pre.Wc ** 1.5 * pre.Fci ** 0.5)
    return f


def topping_concrete(fc=None, thick=None):
    """Composite topping: f'c with Ec = 33 wc^1.5 sqrt(f'c), and a uniform thickness (start = mid = end)."""
    def f(p):
        tp = p.ConcreteExtents.Topping
        if thick is not None:
            tp.StartThickness = tp.MidThickness = tp.EndThickness = float(thick)
        if fc:
            tc = p.DesignCriteria.Concrete.Topping
            tc.Fc = float(fc)
            tc.Ec = round(33 * tc.Wc ** 1.5 * tc.Fc ** 0.5)
        print("   topping", tp.MidThickness, "in, f'c", p.DesignCriteria.Concrete.Topping.Fc,
              "Ec", p.DesignCriteria.Concrete.Topping.Ec)
    return f


def humidity(h):
    return lambda p: setattr(p.DesignCriteria.LossParameters, "Humidity", float(h))


def strand_group(i, left=None, right=None, cols=None, rows=None, bottom=None, spacing=None, pull=None):
    """Edit strand group i: column locations (from its own datums), columns, rows, bottom row, row
    spacing, pull."""
    def f(p):
        g = p.Reinforcement.StrandGroups[i]
        for obj, attr, v, cast in ((g.LeftColumnLocation, "Location", left, float),
                                   (g.RightColumnLocation, "Location", right, float),
                                   (g, "ColumnQuantity", cols, int), (g, "RowQuantity", rows, int),
                                   (g.BottomRowLocation, "Location", bottom, float), (g, "RowSpacing", spacing, float),
                                   (g, "PercentPull", pull, float)):
            if v is not None:
                setattr(obj, attr, cast(v))
        print("   strand group", g.ID, "L", g.LeftColumnLocation.Location, "R", g.RightColumnLocation.Location,
              "cols", g.ColumnQuantity, "rows", g.RowQuantity, "pull", g.PercentPull)
    return f


def strand_diameter(i, name):
    """Strand group i's diameter: Eriksson's StrandDiameter enum member ("_500", "_520", "_600", ...)."""
    def f(p):
        g = p.Reinforcement.StrandGroups[i]
        g.StrandDiameter = getattr(type(g.StrandDiameter), name)
        print("   strand group", g.ID, "diameter", g.StrandDiameter)
    return f


def typical_section(stem_side=None, **dims):
    """Typical-section dimensions (setp) and, for a spandrel, the stem side ("Left" / "Right")."""
    def f(p):
        ts = p.ConcreteExtents.TypicalSection
        if stem_side is not None:
            import System
            prop = ts.GetType().GetProperty("StemSide")
            prop.SetValue(ts, System.Enum.Parse(prop.PropertyType, stem_side))
        for k, v in dims.items():
            setp(ts, k, v)
    return f


def stem_placement(ecc=None, location=None, centred=None):
    """Inverted tee / L beam stem: StemEccentricity (public; the stem centre from the flange centre, + right) and
    the private stemLocation / centerStem fields, each only when given (dt_solver README item 31: Eriksson places
    the stem by StemEccentricity, and re-derives a 0 of an uncentred stem as (W - bw) / 2 + stemLocation on
    opening the file)."""
    def f(p):
        import System
        ts = p.ConcreteExtents.TypicalSection
        if ecc is not None:
            setp(ts, "StemEccentricity", ecc)
        BF = System.Reflection.BindingFlags
        fds = {fd.Name: fd for fd in ts.GetType().GetFields(BF.Instance | BF.Public | BF.NonPublic)}
        if location is not None:
            fds["stemLocation"].SetValue(ts, System.Double(float(location)))
        if centred is not None:
            fds["centerStem"].SetValue(ts, System.Boolean(bool(centred)))
        print("   StemEccentricity", ts.GetType().GetProperty("StemEccentricity").GetValue(ts), "stemLocation",
              fds["stemLocation"].GetValue(ts), "centerStem", fds["centerStem"].GetValue(ts))
    return f


def girder_point_loads(p):
    """Two web point loads (composite dead + live), one near the quarter point, one past midspan."""
    from Eriksson.Core.Project.Beam import ConcentratedLoad
    L = p.ConcreteExtents.Length
    for x, dl, ll in ((round(0.22 * L, 1), 15000.0, 20000.0), (round(0.58 * L, 1), 10000.0, 25000.0)):
        c = ConcentratedLoad()
        c.Location, c.DeadComposite, c.Live = x, dl, ll
        p.StructuralModel.ConcentratedLoads.Add(c)
        print("   point load at", x)


def bearings(start_loc, end_loc, start_len=None, end_len=None):
    """Bearing locations (pad centres, in from each end: set-back bearings, overhangs) and pad lengths."""
    def f(p):
        br = p.StructuralModel.Bearing
        br.StartBearing.Location.Location = float(start_loc)
        br.EndBearing.Location.Location = float(end_loc)
        if start_len is not None:
            br.StartBearing.Length = float(start_len)
        if end_len is not None:
            br.EndBearing.Length = float(end_len)
        print("   bearings", start_loc, end_loc, "pads", br.StartBearing.Length, br.EndBearing.Length)
    return f


def wind_point_loads(*specs):
    """(x, wind pressure) point loads, lb (Eriksson's ConcentratedLoad.Pressure; no eccentricity)."""
    def f(p):
        from Eriksson.Core.Project.Beam import ConcentratedLoad
        for x, w in specs:
            c = ConcentratedLoad()
            c.Location, c.Pressure = float(x), float(w)
            c.Eccentricity = 0.0
            p.StructuralModel.ConcentratedLoads.Add(c)
            print("   wind point load", x, c.Pressure)
    return f


def no_line_wind(p):
    """Remove the wind pressure and suction of every distributed load."""
    for d in p.StructuralModel.DistributedLoads:
        for end in ("StartLoad", "EndLoad"):
            ld = getattr(d, end)
            ld.Pressure = 0.0
            ld.Suction = 0.0
    print("   line wind removed")


def keep_line_loads(*idx):
    """Keep only the distributed loads at these indices."""
    def f(p):
        dl = p.StructuralModel.DistributedLoads
        keep = [dl[i] for i in idx]
        dl.Clear()
        for d in keep:
            dl.Add(d)
    return f


def full_line_load(ecc, **plf):
    """A full-length distributed load (plf) at eccentricity ecc: D, Dnc, L, R (roof), W, E (seismic)."""
    keys = {"D": "DeadComposite", "Dnc": "DeadNonComposite", "L": "Live", "R": "Roof", "W": "Pressure",
            "E": "Seismic"}

    def f(p):
        from Eriksson.Core.Project.Beam import DistributedLoad
        d = DistributedLoad()
        for ld, datum in ((d.StartLoad, "Start"), (d.EndLoad, "End")):   # 0 in from the start to 0 from the end
            ld.Datum = getattr(type(ld.Datum), datum)
            ld.Location = 0.0
            ld.Eccentricity = float(ecc)
            for k, v in plf.items():
                setattr(ld, keys[k], float(v))
        p.StructuralModel.DistributedLoads.Add(d)
    return f


def seismic_combinations(p):
    """Switch on every service and strength combination with a seismic factor."""
    for kind in ("ServiceCombinations", "StrengthCombinations"):
        for c in getattr(p.DesignCriteria, kind):
            if c.E != 0:
                c.IncludeCombination = True


def ecc_point_loads(*specs):
    """(x, dead composite, live, eccentricity) point loads; the eccentricity gives a point torque."""
    def f(p):
        from Eriksson.Core.Project.Beam import ConcentratedLoad
        for x, dl, ll, e in specs:
            c = ConcentratedLoad()
            c.Location, c.DeadComposite, c.Live = float(x), float(dl), float(ll)
            c.Eccentricity = float(e)
            p.StructuralModel.ConcentratedLoads.Add(c)
            print("   point load", x, dl, ll, "ecc", c.Eccentricity)
    return f


def precast_concrete(fc=None, fci=None, wc=None, ctype=None, lam=None):
    """Precast concrete: f'c / f'ci, unit weight wc (Ec, Eci = 33 wc^1.5 sqrt f), ConcreteType ("Normalweight",
    "SandLightweight", "AllLightweight": Eriksson's in-place lambda, README 23) and the stored CalculatedLambda."""
    def f(p):
        pre = p.DesignCriteria.Concrete.Precast
        if wc:
            pre.Wc = float(wc)
        if fc:
            pre.Fc = float(fc)
        if fci:
            pre.Fci = float(fci)
        pre.Ec = round(33 * pre.Wc ** 1.5 * pre.Fc ** 0.5)
        pre.Eci = round(33 * pre.Wc ** 1.5 * pre.Fci ** 0.5)
        if ctype is not None:
            pre.ConcreteType = getattr(type(pre.ConcreteType), ctype)
        if lam is not None:
            pre.CalculatedLambda = float(lam)
        print("   precast fc", pre.Fc, "fci", pre.Fci, "wc", pre.Wc, pre.ConcreteType, "lambda", pre.GetLambda())
    return f


def strand_layout(*specs):
    """Replace every strand group: spec = (x_left, x_right, cols, y_bottom, rows, row_spacing[, pull[, dia]]),
    x from the member's left edge (both column datums Left), y from the bottom; strands numbered in order."""
    def f(p):
        from Eriksson.Core.Project.Beam import StrandGroup
        gs = p.Reinforcement.StrandGroups
        proto = gs[0]
        gs.Clear()
        k = 1
        for spec in specs:
            xl, xr, cols, y0, rows, sp = spec[:6]
            g = StrandGroup()
            g.StrandDiameter = getattr(type(proto.StrandDiameter), spec[7] if len(spec) > 7 else "_600")
            g.ColumnQuantity, g.RowQuantity = int(cols), int(rows)
            g.RowSpacing = float(sp)
            g.PercentPull = float(spec[6]) if len(spec) > 6 else 0.7
            g.LeftColumnLocation.Datum = getattr(type(g.LeftColumnLocation.Datum), "Left")
            g.LeftColumnLocation.Location = float(xl)
            g.RightColumnLocation.Datum = getattr(type(g.RightColumnLocation.Datum), "Left")
            g.RightColumnLocation.Location = float(xr)
            g.BottomRowLocation.Datum = getattr(type(g.BottomRowLocation.Datum), "Bottom")
            g.BottomRowLocation.Location = float(y0)
            n = int(cols) * int(rows)
            g.ID = f"{k}-{k + n - 1}"
            k += n
            gs.Add(g)
            print("   strands", g.ID, "x", xl, "..", xr, "y", y0, "rows", rows, "@", sp, "pull", g.PercentPull)
    return f


def no_debond(p):
    p.Reinforcement.Debonding.Clear()


def clear_loads(p):
    p.StructuralModel.DistributedLoads.Clear()
    p.StructuralModel.ConcentratedLoads.Clear()


def line_load(x0, x1, dc=0.0, live=0.0, ecc=0.0, dnc=0.0, w=0.0, ws=0.0):
    """Uniform line load (lb/ft) from x0 to x1 (in from the start): composite dead, live, eccentricity,
    non-composite dead, wind pressure / suction."""
    def f(p):
        from Eriksson.Core.Project.Beam import DistributedLoad
        d = DistributedLoad()
        for ld, x in ((d.StartLoad, x0), (d.EndLoad, x1)):
            ld.Datum = type(ld.Datum).Start
            ld.Location = float(x)
            ld.DeadComposite, ld.Live, ld.DeadNonComposite = float(dc), float(live), float(dnc)
            ld.Pressure, ld.Suction = float(w), float(ws)
            ld.Eccentricity = float(ecc)
        p.StructuralModel.DistributedLoads.Add(d)
        print("   line load", x0, x1, "Dc", dc, "L", live, "Dnc", dnc, "ecc", ecc)
    return f


def roof_line_load(x0, x1, roof):
    """Uniform roof line load (lb/ft, Eriksson load case R) from x0 to x1 (in from the start)."""
    def f(p):
        from Eriksson.Core.Project.Beam import DistributedLoad
        d = DistributedLoad()
        for ld, x in ((d.StartLoad, x0), (d.EndLoad, x1)):
            ld.Datum = type(ld.Datum).Start
            ld.Location = float(x)
            ld.Roof = float(roof)
        p.StructuralModel.DistributedLoads.Add(d)
        print("   roof line load", x0, x1, "R", roof)
    return f


def live_regain(p):
    """Eriksson's live-load regain of prestress (LossParameters.IncludeLiveLoadRegain)."""
    p.DesignCriteria.LossParameters.IncludeLiveLoadRegain = True
    print("   live-load regain on")


def stages(strip=None, transport=None, erection=None):
    """Stripping / transportation / erection stages: (lift in from each end, load multiplier)."""
    def f(p):
        sh = p.StructuralModel.SHOptions
        for cfg, spec in ((sh.StrippingConfiguration, strip), (sh.HandlingConfiguration, transport),
                          (sh.ErectionConfiguration, erection)):
            if spec is not None:
                cfg.IncludeStage = True
                cfg.LeftLiftLocation = cfg.RightLiftLocation = float(spec[0])
                cfg.LoadMultiplier = float(spec[1])
    return f


def pattern_live(p):
    p.StructuralModel.PatternLiveLoads = True


def steel_grades(rebar=None, transverse=None):
    """Yield strengths (psi) of the design criteria's RebarSteel (bars; the torsion longitudinal steel) and
    TransverseSteel (stirrups, torsion ties; README 43)."""
    def f(p):
        dc = p.DesignCriteria
        if rebar is not None:
            dc.RebarSteel.Yield = float(rebar)
        if transverse is not None:
            dc.TransverseSteel.Yield = float(transverse)
    return f


# discrete locations (in from the left end) for the girder / spandrel variants: transfer zone, near h/2
# and d from the support, the debond ends (96 in) and their transfer, point loads and odd in-span spots
GIRDER_36 = (9.0, 17.5, 30.0, 41.0, 66.0, 96.0, 127.0, 150.5, 216.0, 301.0)
GIRDER_60 = (15.0, 22.0, 36.0, 96.0, 131.0, 200.0, 288.5, 360.0, 517.0)
GIRDER_50 = (12.0, 27.0, 44.0, 96.0, 132.0, 133.0, 220.0, 347.5, 348.0, 455.0)
SPANDREL_24 = (6.0, 13.0, 28.0, 47.5, 100.0, 144.0, 230.0)
SPANDREL_40 = (8.0, 21.0, 40.0, 70.0, 155.5, 240.0, 333.0, 440.0)
SPANDREL_30 = (5.0, 16.0, 33.0, 58.0, 121.0, 180.0, 247.0)
SPANDREL_36 = (7.0, 19.0, 38.0, 66.0, 140.0, 216.0, 290.0, 397.0)
GIRDER_58 = (14.0, 25.0, 40.0, 120.0, 140.0, 210.0, 290.0, 348.0, 470.0)

CASES = {
    # strength and losses at discrete locations on the three girder products (more spans, loads, concrete)
    "T-Inverted T 36ft heavy": ("T-Inverted T.ebf", combine(length(432), scale_loads(1.6), analysis_points(*GIRDER_36))),
    "T-Inverted T 60ft fc7000": ("T-Inverted T.ebf", combine(length(720), concrete(7000, 5000), analysis_points(*GIRDER_60))),
    "T-Inverted T point loads": ("T-Inverted T.ebf", combine(girder_point_loads, analysis_points(*GIRDER_50))),
    "T-Inverted T humid50 fci3500": ("T-Inverted T.ebf", combine(humidity(50), concrete(fci=3500), analysis_points(*GIRDER_50))),
    "T-L Beam 36ft heavy": ("T-L Beam.ebf", combine(length(432), scale_loads(1.6), analysis_points(*GIRDER_36))),
    "T-L Beam 60ft fc7000": ("T-L Beam.ebf", combine(length(720), concrete(7000, 5000), analysis_points(*GIRDER_60))),
    "T-L Beam point loads": ("T-L Beam.ebf", combine(girder_point_loads, analysis_points(*GIRDER_50))),
    "T-L Beam humid50 fci3500": ("T-L Beam.ebf", combine(humidity(50), concrete(fci=3500), analysis_points(*GIRDER_50))),
    "T-Spandrel 24ft": ("T-Spandrel.ebf", combine(length(288), analysis_points(*SPANDREL_24))),
    "T-Spandrel 40ft": ("T-Spandrel.ebf", combine(length(480), analysis_points(*SPANDREL_40))),
    "T-Spandrel fc8000 heavy": ("T-Spandrel.ebf", combine(concrete(8000, 5000), scale_loads(1.5), analysis_points(*SPANDREL_30))),
    "T-Spandrel humid50": ("T-Spandrel.ebf", combine(humidity(50), analysis_points(*SPANDREL_30))),
    # set-back bearings with unequal pads (README items 5 and 10). Slender spandrel, 30 ft: start bearing 42 in
    # in (8 in pad; the template's 30 in point load is on the overhang and the span starts with a short hogging
    # stub, untopped hogging d = 0.8h), end bearing 9 in in with a 4 in pad. The end region reaches h = 90 in
    # from each pad's inner edge (46 and 349 in): 136 and 259 in with the end pad's own length, 257 with the
    # start's -- the points at 257.5 / 258.5 tell them apart
    "T-Spandrel setback pads": ("T-Spandrel.ebf", combine(
        bearings(42.0, 9.0, 8.0, 4.0),
        analysis_points(43.0, 44.0, 45.0, 135.5, 136.5, 257.5, 258.5, 259.5))),
    # slender spandrel end region boundary (README item 10): Eriksson's distance from a pad is
    # |x/L - xb/L| L - Lb/2 (xb the bearing location from the left end) against h, strictly. 31 ft, h 76 (stem
    # 62), start bearing 18 in in (8 in pad), end bearing 12.42 in in (4.6 in pad): 98.0 and 281.28 are exactly
    # h from the pads' inner edges and Eriksson puts both in the end region (float form 75.99999999999999), the
    # inch forms x - (location + Lb/2) and (1 - x/L) L - location - Lb/2 exactly h, outside (r5 holdout b3_3)
    "T-Spandrel end region boundary h76": ("T-Spandrel.ebf", combine(
        typical_section(StemHeight=62.0), strand_group(1, spacing=31.0),
        length(372), bearings(18.0, 12.42, 8.0, 4.6),
        analysis_points(97.5, 98.0, 98.5, 280.78, 281.28, 281.78))),
    # ... and the flexure region with the same distances: 60 ft, h 76, loads x0.5, start bearing 3.6 in in, end
    # bearing 25.73 in in (5 in pads). 82.1 and 615.77 are exactly h, 234.1 and 463.77 exactly 3h from the pads'
    # inner edges: Eriksson has End, Transition, Transition, End (float distances 75.99999999999999,
    # 227.99999999999997, 227.99999999999997, 75.99999999999996); the r3 forms (x - (location + Lb/2), x/L against
    # (location + Lb/2 + 3h)/L, (1 - x/L) L - location - Lb/2) put all four on the other side (r5 holdout)
    "T-Spandrel flexure region boundary h76": ("T-Spandrel.ebf", combine(
        typical_section(StemHeight=62.0), strand_group(1, spacing=31.0),
        length(720), bearings(3.6, 25.73, 5.0, 5.0), scale_loads(0.5),
        analysis_points(82.1, 234.1, 463.77, 615.77))),
    # L beam, 50 ft: start bearing 10 in in (6 in pad), end bearing 30 in in (10 in pad); the overhang carries an
    # eccentric point load, so the span next to each bearing is a topped hogging zone with torsion design
    # (shear d = h + tension depth, Zia-Hsu Bwd capped at bw h; summary Vs req'd at the largest Av/s)
    "T-L Beam overhang": ("T-L Beam.ebf", combine(
        bearings(10.0, 30.0, 6.0, 10.0),
        ecc_point_loads((585.0, 3000.0, 4000.0, 18.0)),
        analysis_points(11.0, 12.0, 560.0, 565.0, 568.0, 575.0, 585.0))),
    # cracked fraction f with the prestress's lateral bending (README 18): cracked spandrels (Class C), the
    # force's lateral line off the strands' area centroid by the 0.11-pull ledge strands; a new section with
    # the stem on the right, three pulls and a one-column ledge group with different column locations (it
    # sits midway); an inverted tee with its bottom row off the vertical axis
    "T-Spandrel 40ft cracked": ("T-Spandrel.ebf", combine(length(480), scale_loads(2.2), analysis_points(*SPANDREL_40))),
    "T-Spandrel 36ft cracked stem right": ("T-Spandrel.ebf", combine(
        typical_section("Right", StemThickness=9.0, StemHeight=64.0, FlangeWidth=7.0, FlangeThickness=12.0),
        strand_group(0, left=9.0, right=2.0, pull=0.75),
        strand_group(1, left=9.0, right=2.0, rows=3, bottom=12.0, spacing=30.0, pull=0.65),
        strand_group(2, left=1.5, right=11.0, cols=1, rows=2, bottom=2.0, spacing=8.0, pull=0.15),
        length(432), concrete(7000, 5000), scale_loads(1.5), analysis_points(*SPANDREL_36))),
    "T-Inverted T eccentric strands": ("T-Inverted T.ebf", combine(strand_group(1, left=8.0), analysis_points(*GIRDER_58))),
    # the lateral prestress term in a dead-load stage's cracked fraction is gated on the whole combination's
    # bottom stress (README 17, 18): 1.0D stays under fr, the dead load plus the term cracks it. Spandrel 40 ft,
    # dead x2.4, live x0.35: D + L cracks the bottom (composite dead stage f = 0.074), D + 0.75L does not (f = 0).
    # Inverted tee with its bottom row off the axis, dead x1.125: D + L and D + 0.75L (+ 0.45W) crack it (f =
    # 0.096), D + 0.6W does not (f = 0)
    "T-Spandrel 40ft dead x2.4 live x0.35": ("T-Spandrel.ebf", combine(length(480), scale_dead_live(2.4, 2.4, 0.35))),
    "T-Inverted T eccentric strands dead x1.125": ("T-Inverted T.ebf", combine(
        strand_group(1, left=8.0), scale_dead_live(1.125, 1.125), analysis_points(*GIRDER_58))),
    # the same gate with an upward transient load: spandrel 40 ft, dead x3.08 (1.0D over fr), live x -0.5
    # (uplift): D + L and D + 0.75L stay under fr, so their dead-load stages do not crack (f = 0) although
    # their own end stress is over fr; 1.0D cracks (README 17)
    "T-Spandrel 40ft dead x3.08 live x-0.5": ("T-Spandrel.ebf", combine(length(480), scale_dead_live(3.08, 3.08, -0.5))),
    # the transient stage when its load does not sag (README 17). Untopped 50 ft L beam (r3 holdout ho_lb50_upw40),
    # Dnc x 2.9 cracks it (the prestress and the non-composite dead load alone exceed fr), live x 1.5, two bottom
    # #7 bars, a 40 kip upward wind point load at midspan: 1.0D + 0.6W measured from zero stress at its end stress,
    # f_4 = 0.481083 (the empty stage of 1.0D 0.569296; dt_solver had 0, total deflection 2.75 % off)
    "T-L Beam 50ft untopped dnc x2.9 wind uplift 40": ("T-L Beam top steel.ebf", combine(
        untopped, scale_dead_live(2.9, 1.0, 1.5),
        lambda p: bars(p, "US_Rebar_7", 1, 2, 2.5, 2.5, 12.0, 6.0, bottom_datum="Bottom", top_datum="Bottom"),
        wind_point_loads((300.0, -40000.0)))),
    # spandrel 40 ft, dead x3.5 (its composite ledge loads crack it; the prestress and self weight alone do not),
    # live x -0.3 (uplift): D + 0.75L + 0.75R ends over fr - the stage starts and ends cracked, f_4 = 1 (dt_solver
    # had 0: live deflection 89 %, total 21 % off); D + L ends under fr, f = 0 at every stage
    "T-Spandrel 40ft dead x3.5 live x-0.3": ("T-Spandrel.ebf", combine(length(480), scale_dead_live(3.5, 3.5, -0.3))),
    # the transient stage where an upward load cracks the TOP of the composite topping (README 17): the L beam
    # cracked by its Dnc with a wind suction of -1400 plf on its wind lines. 1.0D + 0.6W (suction) puts the topping's
    # top over its fr (598.3 psi against 474.3), also where the prestress and the Dnc alone stay under it: every
    # stage takes the topping's fr (f_1 0.157175), f_4 = 1; 0.6D + 0.6W (suction) cracks the topping (653.6 psi) but
    # its dead load never cracks the bottom against the topping's fr: f = 0 (dt_solver had 0 at every stage of
    # both; total deflection 11.4 % off)
    "T-L Beam 60ft fc7000 dnc15 suction -1400": ("T-L Beam 60ft fc7000 dnc15.ebf", line_suction(-1400.0)),
    # the stem strands at the top (80 to 88 in, above the centroid: the prestress tensions the bottom), loads
    # x 1.2: Eriksson's least cracked I (5 % of the uncracked I) and its live-load stage measured from zero
    # stress where the prestress and the non-composite dead load alone crack (0.75L), from the stage start near
    # the ends where they do not (D + L: f = 1); README 17
    "T-Spandrel 40ft strands top": ("T-Spandrel.ebf", combine(
        length(480), strand_group(0, bottom=80.0), strand_group(1, rows=3, bottom=84.0, spacing=2.0),
        scale_loads(1.2), analysis_points(*SPANDREL_40))),
    # the same with its ledge dead load non-composite: the zero-stress start's gate counts the Dnc (f_4 0.682295
    # for D + L; 43 % off in live deflection with the self weight alone in the gate)
    "T-Spandrel 40ft strands top dnc": ("T-Spandrel.ebf", combine(
        length(480), strand_group(0, bottom=80.0), strand_group(1, rows=3, bottom=84.0, spacing=2.0),
        scale_loads(1.2), dead_non_composite, analysis_points(*SPANDREL_40))),
    # topped inverted tee, 16 strands in the stem's top 10 in, no Dnc / Dc, live x0.5: the gate counts the topping
    # weight (f_4 0.910836 / 0.871412), and the in-place f is a max over Eriksson's in-place points alone (its
    # transfer-only points near 0.12 L would give 0.913309)
    "T-Inverted T strands top": ("T-Inverted T.ebf", combine(
        strand_group(0, left=10.0, right=10.0, bottom=30.0, spacing=4.0), strand_group(2, bottom=36.0),
        remove_strand_groups(1), scale_dead_live(0.0, 0.0, 0.5), analysis_points(*GIRDER_50))),
    # user-defined analysis points (Eriksson Settings.AnalysisPoints)
    "T-Inverted T user points": ("T-Inverted T.ebf", analysis_points(37.3, 123.7, 301.1, 555.55)),
    "DT 50ft user points": ("DT 50ft 750.ebf", analysis_points(17.0, 88.8, 250.25)),
    # slender spandrel TuMax coefficient vs f'c
    "T-Spandrel slender fc8000": ("T-Spandrel.ebf", lambda p: setattr(p.DesignCriteria.Concrete.Precast, "Fc", 8000.0)),
    # StructuralModel.PatternLiveLoads on the balanced-ledge T-girder template (one-ledge live load -> torsion?)
    "T-girder template pattern": (os.path.join("..", "templates", "Inverted T.ebf"),
                                  lambda p: setattr(p.StructuralModel, "PatternLiveLoads", True)),
    "T-girder template": (os.path.join("..", "templates", "Inverted T.ebf"), lambda p: None),
    # horizontal shear options (ACI 16.4 / PCI Design Handbook), on the inverted tee (vuh up to 400 psi)
    "T-Inverted T hs composite": ("T-Inverted T.ebf", analysis_option(HorizontalShearDemand="Composite")),
    "T-Inverted T hs PCI": ("T-Inverted T.ebf", analysis_option(HorizontalShearMethod="PCIDesignHandbook")),
    "T-Inverted T hs mue": ("T-Inverted T.ebf", analysis_option(UseMueHorizontalShear=True)),
    # release tension steel stress (ACI 24.5.3.2.1 fs) with other bar grades
    "T-Inverted T top steel fy40": ("T-Inverted T top steel.ebf", lambda p: setattr(p.DesignCriteria.RebarSteel, "Yield", 40000.0)),
    "T-Inverted T top steel fy75": ("T-Inverted T top steel.ebf", lambda p: setattr(p.DesignCriteria.RebarSteel, "Yield", 75000.0)),
    # torsion: every Eriksson method on the ledger beams and the spandrel (eccentric loads)
    "T-Inverted T torsion ACI": ("T-Inverted T.ebf", analysis_option(TorsionMethod="ACI")),
    "T-L Beam torsion ACI": ("T-L Beam.ebf", analysis_option(TorsionMethod="ACI")),
    "T-Spandrel torsion ZiaHsu": ("T-Spandrel.ebf", analysis_option(TorsionMethod="ZiaHsu")),
    "T-Spandrel torsion ACI": ("T-Spandrel.ebf", analysis_option(TorsionMethod="ACI")),
    "T-Spandrel slender s48 only": ("T-Spandrel.ebf", analysis_option(TorsionSupportSpacing=48.0)),
    "T-Spandrel slender loc6 only": ("T-Spandrel.ebf", analysis_option(TorsionSupportLocation=6.0)),
    "T-Spandrel slender s60": ("T-Spandrel.ebf", analysis_option(TorsionSupportSpacing=60.0)),
    "T-Spandrel slender s36 loc24": ("T-Spandrel.ebf", analysis_option(TorsionSupportSpacing=36.0, TorsionSupportLocation=24.0)),
    "T-Spandrel slender s48": ("T-Spandrel.ebf", analysis_option(TorsionSupportSpacing=48.0, TorsionSupportLocation=6.0)),
    "DT 50ft wind pressure suction": ("DT 50ft 750.ebf", wind),
    "DT 50ft 0.6 strands": ("DT 50ft 750.ebf", strand06),
    "DT 50ft lightweight": ("DT 50ft 750.ebf", lightweight),
    "DT 50ft point loads": ("DT 50ft 750.ebf", point_loads),
    "DT 50ft handling": ("DT 50ft 750.ebf", handling),
    "DT 50ft pull75": ("DT 50ft 750.ebf", mixed_pull),
    "DT 50ft manual losses": ("DT 50ft 750.ebf", manual_losses),
    "T-Inverted T untopped": ("T-Inverted T.ebf", untopped),
    "T-L Beam untopped": ("T-L Beam.ebf", untopped),
    "3-stem tee 50ft": ("DT 50ft 750.ebf", stems(3)),
    "Single tee 50ft": ("DT 50ft 750.ebf", stems(1)),
    "T-Hollow Core 2ft": ("T-Hollow Core Slab.ebf", hollow_core_2ft),
    "DT 50ft point moment": ("DT 50ft 750.ebf", point_moment),
    "DT 60ft cantilever": ("DT 60ft.ebf", cantilever),
    "DT 60ft cantilever pattern": ("DT 60ft.ebf", lambda p: cantilever(p, True)),
    "DT 60ft stirrups": ("DT 60ft.ebf", dt_stirrups),
    "DT 60ft rebar": ("DT 60ft.ebf", dt60_rebar),
    "DT 60ft rebar creep": ("DT 60ft.ebf", dt60_rebar_creep()),
    "DT 60ft rebar creep h70": ("DT 60ft.ebf", dt60_rebar_creep(70.0)),
    "DT 60ft rebar h40": ("DT 60ft.ebf", dt60_rebar_creep(40.0, creep=False)),
    "DT 60ft creep": ("DT 60ft.ebf", dt60_rebar_creep(with_bars=False)),
    "DT 50ft mesh": ("DT 50ft 750.ebf", dt_mesh),
    # unread inputs (ebf_import warnings): mesh as Av, stirrups in 'Av required' mode, lateral point moments
    "DT 60ft mesh Av": ("DT 60ft.ebf", stem_mesh_av()),
    "DT 60ft mesh Av provided": ("DT 60ft.ebf", stem_mesh_av(av_provided_mode=True)),
    "DT 60ft stirrups Av required": ("DT 60ft.ebf", dt_stirrups_av_required),
    # stem-mesh wire development (8 vs 12 in): cross-wire spacing / use for Av
    "DT 60ft stem mesh s6": ("DT 60ft.ebf", stem_mesh_av(6.0, use_for_av=False)),
    "DT 60ft stem mesh s4": ("DT 60ft.ebf", stem_mesh_av(4.0, use_for_av=False)),
    "DT 60ft stem mesh s5": ("DT 60ft.ebf", stem_mesh_av(5.0, use_for_av=False)),
    "DT 60ft stem mesh s8": ("DT 60ft.ebf", stem_mesh_av(8.0, use_for_av=False)),
    "DT 50ft horizontal moment": ("DT 50ft 750.ebf", horizontal_moment()),
    "T-Spandrel horizontal moment": ("T-Spandrel.ebf", horizontal_moment(180.0, 50000.0, 100000.0)),
    "DT 50ft rebar": ("DT 50ft 750.ebf", dt_rebar),
    "T-Inverted T top steel": ("T-Inverted T.ebf", it_top_steel),
    "T-L Beam top steel": ("T-L Beam.ebf", lb_top_steel),
    "DT 50ft harped 2pt": ("DT 50ft 750.ebf", harped_2pt),
    "DT 60ft harped 1pt": ("DT 60ft.ebf", harped_1pt),
    # set-back bearings 20 / 7 in (8 in pads) on a 40 ft inverted tee, eccentric point loads on the start
    # overhang (-e ledge) and in the span (+e): the transfer-zone shear d just past the bearing (README 9),
    # the overhang torque (README 21) and Eriksson's 0.9D Vci past the overhang load (README 9)
    "T-Inverted T setback 20 7": ("T-Inverted T.ebf", combine(
        length(480), humidity(60), bearings(20.0, 7.0, 8.0, 8.0),
        ecc_point_loads((12.0, 5000.0, 10000.0, -18.0), (300.0, 7000.0, 14000.0, 18.0)),
        analysis_points(6.0, 12.5, 27.0, 44.0, 150.0, 299.0, 301.0, 420.0, 470.0))),
    # 40 ft inverted tee, line wind removed, one 100 kip wind (pressure) point load at 60 in: under 0.9D + 1.0W
    # every in-span point past it has |Mu| > |Md| with |Vu| < |Vd| (same sign up to ~216 in, Vu and Vd of
    # opposite sign from ~217 to ~229 in) - an in-span test of criteria.vci_vi, Vi = | |Vu| - |Vd| | (README 9)
    "CK IT 40ft wind point": ("T-Inverted T.ebf", combine(
        length(480), no_line_wind, wind_point_loads((60.0, 100000.0)),
        analysis_points(66.0, 100.0, 150.0, 190.0, 212.0, 218.0, 220.0, 220.8, 222.0, 224.0, 226.0, 228.0))),
    # unequal ledges (README 31): Eriksson measures StemHeight from the top of the thinner ledge, H = 24 + 10 =
    # 34 in, the 16 in ledge standing 6 in above the 10 in one; the two top strands moved from 38 in (in the
    # topping once the member is 34 in, README 24) to 32 in, 2 in below the top as in the 40 in base, and the
    # ledge strands' upper row from 9.5 to 8 in (1.7 in clear below the 10 in ledge's top, as at the bottom)
    "T-Inverted T ledges 10-16 nodnc live25": ("T-Inverted T 60ft nodnc live25.ebf", combine(
        typical_section(FlangeLeftThickness=10.0, FlangeRightThickness=16.0, StemHeight=24.0),
        strand_group(0, spacing=6.0), strand_group(3, bottom=32.0))),
    # L beam with a 16 in ledge: the right ledge (no width, its 11.5 in thickness still in the file) is the
    # thinner one, so H = 28.5 + 11.5 = 40 in, not 28.5 + 16 (README 31)
    "T-L Beam ledge16 dnc15": ("T-L Beam 60ft fc7000 dnc15.ebf", typical_section(FlangeLeftThickness=16.0)),
    # L beam stem placement (README 31): Eriksson places the stem by StemEccentricity alone, and when it opens a
    # file whose L beam has StemEccentricity 0 it re-derives it as (W - bw) / 2 + stemLocation, here 4 + 2 = 6 in:
    # the stem (10..34) stands 2 in out beyond the 32 in flange, the member 34 in wide with no right ledge (read
    # by stemLocation, the stem was 2 in in from the right edge: 6..30, a 2 in right ledge); the top strands 2 in
    # right so the left one stays in the stem
    "T-L Beam stem eccentricity 0 location 2": ("T-L Beam point loads.ebf", combine(
        stem_placement(ecc=0.0, location=2.0), strand_group(3, left=12.0))),
    # ... and a flange widened to 36 in through Eriksson's API keeps StemEccentricity 4: the stem (10..34) has a
    # 2 in ledge on its right, though stemLocation 0 (the stem at the right edge) says otherwise; ACI torsion
    "T-L Beam flange36 stale eccentricity": ("T-L Beam torsion ACI.ebf", combine(
        typical_section(FlangeWidth=36.0), strand_group(3, left=12.0, right=4.0))),
    # ... and Eriksson's Calculated sum(x^2 y) where the stem stands out (README 31, criteria.torsion_xxy_ledges):
    # the out side is a ledge of negative width. W 48, stem 16, StemHeight 18, ledges 24 / 20, e 0 with stemLocation
    # 2 -> e 18, the stem 34..50 standing 2 in out on the right: (1) 16^2 x 38 + 24^2 x 34 + 2^2 x 20 = 29392
    # (Eriksson's Xxy) beats the bottom flange up to the 20 in out side's top (23808; to the 24 in ledge's 30784,
    # over the member's 50 in 31936 - the member outline's); Zia-Hsu torsion near the supports
    "T-L Beam stem standing out xxy": ("T-L Beam tall ledge xxy.ebf", combine(
        typical_section(FlangeWidth=48.0, StemWidth=16.0, StemHeight=18.0, FlangeLeftThickness=24.0,
                        FlangeRightThickness=20.0),
        stem_placement(ecc=0.0, location=2.0), strand_group(3, left=38.0, right=4.0, bottom=36.0))),
    # calculated sum(x^2 y) (README 32): the larger of the two rectangle partitions. L beam with a 22 in
    # ledge, 48 in deep (stem 24 in, ledge 8 in): the full-height stem + ledge give 27648 + 1408 = 29056 in^4,
    # the bottom flange 32 x 22 + the stem above 24 x 26 give 15488 + 14976 = 30464 (Eriksson's Xxy); the
    # template's eccentric ledge load needs torsion design near the supports (Tc, At/s, Al, Ct use it)
    "T-L Beam tall ledge xxy": ("T-L Beam.ebf", combine(
        analysis_option(XXYCalculationMethod="Calculated"),
        typical_section(FlangeLeftThickness=22.0, FlangeRightThickness=22.0, StemHeight=26.0),
        analysis_points(*GIRDER_50))),
    # the spandrel template with Zia-Hsu torsion and a calculated sum(x^2 y): wall 8 x 90 alone 5760, wall +
    # ledge 6656, bottom flange 16 x 14 + wall above 8 x 76 = 3136 + 4864 = 8000 (Eriksson's Xxy; README 32)
    "T-Spandrel ZiaHsu xxy": ("T-Spandrel.ebf", analysis_option(TorsionMethod="ZiaHsu",
                                                                XXYCalculationMethod="Calculated")),
    # a strand at a net compressive strain carries no stress on Eriksson's strand curve, but still displaces
    # concrete over its developed area (README 19). Sagging, fully developed: the stem rows (12 / 50 / 88 in)
    # at pull 0.11, so the top row, inside the compression zone at midspan, is at a net compressive strain
    "T-Spandrel stem rows pull 0.11": ("T-Spandrel.ebf", strand_group(1, pull=0.11)),
    # hogging just past a bearing set back 40 in (34 ft, the stem strands in rows 2 to 10 in above the
    # bottom): the 0.05-pull ledge strand 2 in above the bottom, in the hogging compression zone and in its
    # development length, is at a net compressive strain - the hogging phiMn and its tension depth
    "T-Spandrel setback 40 ledge pull 0.05": ("T-Spandrel.ebf", combine(
        length(408), bearings(40.0, 6.0, 8.0, 8.0),
        strand_group(0, bottom=2.0, rows=2, spacing=2.0), strand_group(1, bottom=6.0, rows=3, spacing=2.0),
        strand_group(2, pull=0.05), analysis_points(20.0, 34.0, 42.0, 44.0, 134.0))),
    # hogging governs flexure (README 19): 50 ft inverted tee, end bearing 126 in in (a 10.5 ft overhang carrying
    # the ledge loads), superimposed loads x 0.5. Mu/phiMn ~0.94 at the end bearing (x = 474) in hogging, where
    # the 4 strands debonded 96 in are 30 in into their doubled transfer length and the other 28 are fully
    # developed: Eriksson's summary Fps and Strength.Flexure.Ap there come from its hogging analysis, Ap =
    # sum A f_dev/fpu over every bonded strand (6.32 of 6.94 in2). (With a 120 in overhang the uniform loads'
    # inflection point falls on the analysis point x = 450, where the sign of a zero moment decides the
    # reported capacity.)
    "T-Inverted T overhang hogging": ("T-Inverted T.ebf", combine(
        bearings(0.0, 126.0), scale_loads(0.5),
        analysis_points(464.0, 470.0, 473.0, 475.0, 478.0, 484.0, 494.0, 503.0, 505.0, 530.0, 570.0))),
    # Eriksson's summary tension (README 33): the precast's or the composite topping's, whichever is the larger
    # fraction of its own 7.5 sqrt(f'c), with that concrete's limits and class. The 8 ft cantilever with 80 kip
    # composite dead load at the tip and a 5 in topping of f'c 3000: topping 471 psi (1.146 of 411) controls
    # over the precast's 516 psi (0.972 of 530) - Class T from the topping, the precast alone Class U
    "DT 60ft cantilever topping5 fc3000 tip80": ("DT 60ft cantilever.ebf", combine(
        topping_concrete(3000.0, 5.0), ecc_point_loads((719.0, 80000.0, 0.0, 0.0)))),
    # ... and the other way: a topping of f'c 8000 under 62 kip at the tip, its 545 psi the larger stress but
    # 0.812 of its 671 psi limit; the precast's 485 psi (0.915 of 530) controls - Class U (62 kip, not 60: no
    # analysis point next to the span's point of zero moment, where Vci = Vi Mcre / Mmax is ill-conditioned)
    "DT 60ft cantilever topping fc8000 tip62": ("DT 60ft cantilever.ebf", combine(
        topping_concrete(8000.0), ecc_point_loads((719.0, 62000.0, 0.0, 0.0)))),
    # untopped members whose non-composite dead load cracks them (README 17): the cracked I of the Dnc stage is
    # Eriksson's NonCompositeCracked, which on an untopped member is its CompositeCracked - the cracked section
    # under the combination's total moment, live and wind included - not the precast under Dnc + SW alone.
    # 60 ft L beam, dead loads x 1.7, a 40 kip live point load at midspan (Dnc stage f 0.2046; was 7.4 % low in
    # total deflection)
    "T-L Beam 60ft untopped dead17": ("T-L Beam 60ft fc7000.ebf", combine(
        untopped, scale_dead(1.7, 1.7), point_load(0.5, live=40000.0))),
    # 30 ft spandrel, its point loads 4.5 x D non-composite and 0.5 x D composite, no live load (Dnc stage f
    # 0.2983; the composite stage moves the cracked section: was 4.8 % low)
    "T-Spandrel untopped Dnc cracked": ("T-Spandrel.ebf", split_point_loads(4.5, 0.5, 0.0)),
    # the round 3 holdout ho_it50_pt150: 50 ft untopped inverted tee, line Dnc removed, two 150 kip Dnc point
    # loads at 0.3L / 0.6L and a 60 kip live point load at 0.78L (Dnc stage f 0.2476, README 17's untopped rule
    # on point loads). Its point loads give Eriksson's moments their largest round-off (-1.9e-5 at 0.75L): there
    # under 1.0D + 0.75L + 0.45W + 0.75R Eriksson's delta fps is 19998.73 psi (no crack control), dt_solver's
    # 20000.70 under the exact moment (crack control), the one flag difference README 17 documents (verify_all
    # at_20ksi: KNOWN)
    "T-Inverted T untopped Dnc point loads": ("T-Inverted T.ebf", combine(
        untopped, scale_dead(0.0, 1.0), point_load(0.3, dead_nc=150000.0), point_load(0.6, dead_nc=150000.0),
        point_load(0.78, live=60000.0))),
    # the same round-off at the flag's other threshold (README 17): 60 ft double tee, line live load halved and
    # a 4.105 kip live point load at 0.41L, which put dt_solver's bottom stress at 0.42L under 1.0D + 1.0L on
    # the Class T limit (848.528 psi, Class T; delta fps 41.2 ksi); Eriksson's there is 848.539 psi (Class C,
    # crack control) and moves between 848.48 and 848.54 psi, its class and flag with it, with Ec + 2, 3 or
    # Ec - 2, 3 psi (verify_all at_class_t: KNOWN)
    "DT 60ft class C boundary point load": ("DT 60ft.ebf", combine(
        scale_dead_live(1.0, 1.0, 0.5), point_load(0.41, live=4105.22))),
    # cracked deflection at hogging points (README 17): Eriksson takes its top-cracked section there - the
    # mirror image of its cracked analysis, the precast's concrete below the neutral axis, no topping - with the
    # member's cracked fraction of each stage. 50 ft inverted tee, untopped, Dnc x 3.1, start bearing 96 in in
    # (an 8 ft overhang, cracked from the top; Dnc stage f 0.3177): overhang tip 15.6 % / 20.9 % off in total /
    # live deflection with the uncracked section there (the round-3 holdout ho_it50_cant31)
    "T-Inverted T untopped overhang96 dnc31": ("T-Inverted T.ebf", combine(
        untopped, scale_dead(3.1, 1.0), bearings(96.0, 6.0))),
    # ... topped: the 60 ft L beam with Dnc 1500 plf x 1.4 and a 6 ft overhang (Dnc stage f 0.1058): the Dnc and
    # topping-weight stages take the precast's top-cracked section under the non-composite moment (Eriksson's
    # NonCompositeCracked), stages 3 and 4 the combination's; total / live deflection 1.26 % / 3.3 % off before
    "T-L Beam 60ft dnc15 overhang72 dnc14": ("T-L Beam 60ft fc7000 dnc15.ebf", combine(
        scale_dead(1.4, 1.0), bearings(72.0, 6.0))),
    # crack-control spacing (ACI Table 24.3.2) as Eriksson takes it (README 30). Inverted tee, 60 ft, Class C
    # (delta fps up to 93 ksi): the corner strands (bottom row and ledge row, the ledge row at mid-ledge height)
    # 1 in from the ledge end faces - cc = their 0.7 in side cover (nearest surface), not the 1.7 in of the
    # bottom cover or of their vertical cover
    "T-Inverted T side strands crack control": ("T-Inverted T.ebf", combine(
        length(720), scale_loads(1.3), strand_group(0, left=1.0, right=1.0, spacing=3.5))),
    # spandrel, 40 ft, loads x4 (delta fps up to 277 ksi): two #5 top bars, in compression, give 5/6 and their
    # 1.19 in cover as cc; the spacing limit is negative over the middle of the span (Eriksson reports it)
    "T-Spandrel top bars negative crack spacing": ("T-Spandrel.ebf", combine(
        length(480), scale_loads(4.0), sp_top_bars)),
    # hollow core, loads x3, its outer strands 2 in beside the outer cores' centres at the cores' bottom: cc is
    # their 1.74 in cover to the slab soffit - a core (void) is no surface for cc (0.84 in to it; README 30)
    "T-Hollow Core strands near cores x3": ("T-Hollow Core Slab.ebf", combine(
        strand_group(0, left=10.0, right=10.0), scale_loads(3.0))),
    # "T-Inverted T side strands crack control" with loads x1.3 and its four corner strands (0.7 in side cover)
    # debonded 216 in at each end: they count for cc from their debond point on, at x = 216 in too (README 30)
    "T-Inverted T side strands debonded": ("T-Inverted T.ebf", combine(
        length(720), scale_loads(1.3), strand_group(0, left=1.0, right=1.0, spacing=3.5),
        debond([1, 2, 3, 4], 216.0, 216.0))),
    # Eriksson's cracked analysis of a hogging point is the top-face mirror image (README 17): 30 ft spandrel,
    # end bearing 72 in in, superimposed loads x 0.3 and a 75 / 150 kip (D composite / L) tip load 6 in from the
    # end. Over the bearing the top is in tension: delta fps > 0 at Class U hogging points (the 88 in strand
    # row in the cracked top), and Class C with crack control (delta fps 40 ksi, spacing 7.03 in) where the
    # top tension passes 12 sqrt(f'c)
    "T-Spandrel overhang hogging 72": ("T-Spandrel.ebf", combine(
        bearings(0.0, 72.0), scale_loads(0.3), ecc_point_loads((354.0, 75000.0, 150000.0, 0.0)),
        analysis_points(270.0, 280.0, 285.0, 287.0, 290.0, 300.0, 330.0))),
    # ... with two #5 top bars (88.5 in): in the cracked top's tension they carry part of it (delta fps 20.5
    # ksi at the most), and crack control there takes 5/6 (bars with the strands)
    "T-Spandrel overhang hogging 72 top bars": ("T-Spandrel.ebf", combine(
        bearings(0.0, 72.0), scale_loads(0.3), ecc_point_loads((354.0, 75000.0, 150000.0, 0.0)),
        analysis_points(270.0, 280.0, 285.0, 287.0, 290.0, 300.0, 330.0), sp_top_bars)),
    # ... on a topped girder (README 17, 15): inverted tee, the corner strands at 30 / 34 in and the 4 in row at
    # 36 in (16 strands in the stem's top 10 in, 16 still at 2 in), end bearing 96 in in, loads x 0.5, a 60 / 200
    # kip (D composite / L) tip load 3 in from the end. Eriksson's top-face axis stays in the precast (Height
    # over [T, h]); where the precast has no tension with the axis at its top (the topping alone in tension) the
    # point is uncracked (66 points: dt_solver's [0, h - T] search cracked them); 18 of its 27 hogging crack-
    # control points are Class C from the topping's tension alone (f'c 4000), the precast's top under 12 sqrt(f'c)
    "T-Inverted T top strands overhang hogging 96": ("T-Inverted T.ebf", combine(
        strand_group(0, left=10.0, right=10.0, bottom=30.0, spacing=4.0), strand_group(2, bottom=36.0),
        bearings(0.0, 96.0), scale_loads(0.5), ecc_point_loads((597.0, 60000.0, 200000.0, 0.0)),
        analysis_points(470.0, 484.0, 494.0, 500.0, 504.0, 508.0, 514.0, 530.0, 560.0, 590.0))),
    # mixed pulls in the deflections (README 3 (c)): the camber's proportional loss is a fraction of the mean
    # pull of the strands present at x, weighted by area alone, not of the transferred mean of the stresses.
    # 55 ft L beam (f'c 7000 / 5000), its 11-strand bottom row of 0.5 in strands at 0.55 (shorter lt than the
    # 0.6 in strands at 0.70; four of those debonded 96 in): total deflection where it is near zero 1.06 % off
    # with the transferred mean; a count-weighted mean puts the camber 1.1e-3 off
    "T-L Beam bottom row 0.5in pull 0.55": ("T-L Beam.ebf", combine(
        strand_group(1, pull=0.55), strand_diameter(1, "_500"), length(660), concrete(7000, 5000))),
    # the untopped inverted tee with its two top strands at 0.15 (lt 7 in against 33 in): 0.157 % off near the
    # ends under 1.0D with the transferred mean (README 3 (c))
    "T-Inverted T untopped top strands 0.15": ("T-Inverted T untopped.ebf", combine(
        strand_group(3, pull=0.15), analysis_points(150.0, 250.0, 300.0, 420.0))),
    # manual losses with mixed pulls (README 3 (d)): every strand loses the percentage of its own pull, the reported
    # loss is the percentage of the count-weighted mean pull of the strands present at x and the camber takes it
    # as a fraction of (c)'s present area mean. Girder template, manual 10 % / 12 %, bottom row of 0.5 in strands
    # at 0.55 with four of them debonded 60 in, top pair 0.20 (holdout "HO MPC girder manual losses": with the
    # transferred mean on the manual loss the force was 2.2 % low at the ends, stresses 11 %, deflection 5 % off)
    "T-girder template manual losses mixed pulls": ("T-girder template.ebf", combine(
        manual_losses, strand_group(1, pull=0.55), strand_diameter(1, "_500"), debond([7, 10, 15, 18], 60.0, 60.0),
        strand_group(3, pull=0.20), analysis_points(60.0, 96.0, 504.0, 540.0))),
    # transfer length with midspan inside debonded strands' doubled transfer length (README 34): Eriksson's two
    # passes on the midspan fse (the first with every strand fully effective), and the flexural development
    # ramp on the fse of that second pass. The r2-discovery "T-L Beam D7" (24 ft, f'c 6000 / 4500, humidity
    # 60, three 20 + 30 kip ledge point loads at 18 in, #4 stirrups at 6 in) with 15 of its 27 strands (the
    # bottom row 5-15 and the template's 17, 19, 22, 24) debonded 120 in: midspan 24 in into their 65.8 in
    # zone, in-place lt 32.8848 in after two passes (fixed point 33.0560; was At/s 10.3 %, summary phiMn
    # 24.2 % off)
    "T-L Beam LT2 24ft debond 120 x15": ("T-L Beam.ebf", combine(
        length(288), concrete(6000, 4500), humidity(60),
        ecc_point_loads((72.0, 20000.0, 30000.0, 18.0), (144.0, 20000.0, 30000.0, 18.0),
                        (216.0, 20000.0, 30000.0, 18.0)),
        lambda p: stirrups(p, "US_Rebar_4", 2, 6.0, 24, 2.0), debond_lengths(120.0),
        debond(list(range(5, 16)), 120.0, 120.0),
        analysis_points(8.0, 20.0, 36.0, 71.0, 73.0, 121.0, 130.0, 144.0, 250.0))),
    # ... and an inverted tee, 24 ft, f'c 7000 / 5000, loads x1.2, its 4 debonded strands at 110 in (midspan
    # 34 in past them; was 0.025 % off in the prestress force along the transfer zones)
    "T-Inverted T LT3 24ft debond 110": ("T-Inverted T.ebf", combine(
        length(288), concrete(7000, 5000), debond_lengths(110.0), scale_loads(1.2),
        analysis_points(8.0, 15.0, 36.0, 111.0, 130.0, 144.0, 250.0))),
    # ... and with debonding unequal at the two ends (README 34): each strand's lt from the fse at the analysis
    # station nearest the centre of its own bonded length, every debonded strand counted there at its peak
    # fraction. An L beam 30 ft, humidity 70, two debond groups of opposite asymmetry (the template's 17, 19, 22,
    # 24 at 80 / 150, the bottom strands 6-12 at 150 / 110; peak fractions below 1), eccentric ledge loads, #4
    # stirrups at 6 in, and user points at 145.5 and 200.5, nearer the groups' centres (145, 200) than the 1 %
    # stations 144 and 201.6 (round-4 holdout; was 3.9 % off in the prestress force and 64 % in At/s with every
    # lt from midspan, 2.4e-5 with the 1 % stations)
    "T-L Beam N1 30ft two asym groups": ("T-L Beam.ebf", combine(
        length(360), humidity(70), debond_lengths(80.0, 150.0), debond(list(range(6, 13)), 150.0, 110.0),
        ecc_point_loads((90.0, 15000.0, 20000.0, 18.0), (180.0, 15000.0, 20000.0, 18.0),
                        (270.0, 15000.0, 20000.0, 18.0)),
        lambda p: stirrups(p, "US_Rebar_4", 2, 6.0, 30, 2.0),
        analysis_points(8.0, 20.0, 81.0, 145.5, 151.0, 200.5, 211.0, 251.0, 300.0))),
    # Vp at a station on a drape point (README 35): Eriksson takes the strand segment whose ends as fractions of L
    # hold the station's fraction, compared exactly. The r2 discovery girder D3, 64 ft, drape points 0.4 x 768 =
    # 307.20000000000005 and 0.6 x 768 in: its user point 307.2 in (x/L 0.39999999999999997, under the drape
    # point's 0.4000000000000001) takes the sloped segment's Vp (7745 lb; was 1.12 % low in Vcw with the
    # segment just right of x), the station 0.6 on the second drape point the rising one
    "T-Inverted T D3 64ft harped h80": ("T-Inverted T.ebf", girder_d3(
        768.0, (0.4 * 768, 0.6 * 768), (20.0, 48.0, 120.0, 150.0, 307.2, 384.0, 700.0))),
    # ... and both ways: 50 ft, drape points typed as 200.4 / 384.3 in, user points one ulp below them (fractions
    # 0.33399999999999996 < 0.334 and 0.6405 < 0.6405000000000001; in feet they tie): the first takes the sloped
    # segment's Vp, the second none (Vcw was 1.96 % low / 1.85 % high)
    "T-Inverted T 50ft harped user points below drape points": ("T-Inverted T.ebf", girder_d3(
        600.0, (200.4, 384.3), (20.0, 48.0, 120.0, 150.0, 300.0, 550.0, 200.39999999999998, 384.29999999999995))),
    # Vp in Vcw is Eriksson's magnitude of the net vertical prestress (README 36): spandrel 40 ft, top strand 9
    # draped (88 -> 10 in) at one point 290.4 in, strand 10 at one point 170.4 in, so between them one descends
    # and the other rises (net +478 lb up on the left part): counted on both sides of midspan, also where Vu < 0
    # (Vcw was 0.22 % low there with Vp only where it opposes the shear; 0.36-0.6 L: not the sum of |Vp_i|)
    "T-Spandrel 40ft opposing single drapes": ("T-Spandrel.ebf", combine(
        length(480), analysis_points(*SPANDREL_40),
        lambda p: drape(p, [9], [290.4], [10.0]), lambda p: drape(p, [10], [170.4], [10.0]))),
    # bars in the flexural compression zone develop over ACI 25.4.9's ldc (README 37). Spandrel, 40 ft, loads x3,
    # two #5 top bars from 312 in (the round-3 crack-control candidate "B1 SP x3"): at 316.8 / 321.6 in Eriksson's
    # AsCompression is 4.8 / 9.6 of ldc = 0.0003 fy db = 11.25 in (the tension ld, 23.6 in, left phiMn 0.56 % low)
    "T-Spandrel top bars from 312 in x3": ("T-Spandrel.ebf", combine(
        length(480), scale_loads(3.0), sp_top_bars_from(312.0))),
    # L beam, untopped, f'c 4000 (ldc = 0.02 fy db / sqrt(f'c) = 11.86 in for #5, more than 0.0003 fy db), end
    # bearing 30 in in with an eccentric point load on the overhang: the top bars from 240 in develop over ldc in
    # the sagging compression zone, the bottom bars from 565 in in the hogging compression zone (README 37)
    "T-L Beam compression bars overhang": ("T-L Beam.ebf", combine(
        untopped, concrete(4000.0, 3500.0), bearings(10.0, 30.0, 6.0, 10.0),
        ecc_point_loads((585.0, 3000.0, 4000.0, 18.0)), lb_compression_bars,
        analysis_points(244.0, 248.0, 250.0, 252.0, 254.0, 566.0, 568.0, 571.0, 574.0, 576.0, 578.0))),
    # a MechanicallyAnchored bar end develops the bar fully from the end - at release (top tension steel
    # provided) and in phiMn (here the bars in compression at both ends); it imported as a headed end (README
    # 37): untopped L beam, f'c 4000, #5 top bars from 12 in to mid-span, mechanical at both ends
    "T-L Beam top bars mechanical ends": ("T-L Beam.ebf", combine(
        untopped, concrete(4000.0, 3500.0), lb_top_bars_mechanical,
        analysis_points(12.0, 13.0, 15.0, 18.0, 22.0, 26.0, 286.0, 290.0, 294.0, 297.0, 299.0, 299.5, 300.0))),
    # strands in the topping (README 24): the corpus case "HX IT ledges10-16 nodnc live25" - unequal ledges
    # 10 / 16 in make the member 34 in deep, so the base's two top strands (2 in below its 40 in top) sit at
    # 38 in, in the 3 in topping over the 2 in haunch. Eriksson analyses them in place (prestress, losses of
    # every strand, composite section, flexure, cracked analysis) but not at release, handling or construction,
    # whose transfer length is still the one iterated with every strand
    "T-Inverted T ledges 10-16 topping strands": ("T-Inverted T 60ft nodnc live25.ebf",
                                                  typical_section(FlangeLeftThickness=10.0,
                                                                  FlangeRightThickness=16.0, StemHeight=24.0)),
    # bars in compression develop over ldc (ACI 25.4.9.2), a bar in the topping in the topping's concrete
    # (README 30): two #6 in the haunch (1 in above the precast at x = 12 / 28 in, from 360 in: ldc = 0.02 fy
    # db / sqrt(4000) = 14.23 in) and two #6 in the stem (1 in below the precast top at x = 16.5 / 23.5 in, from
    # 400 in: ldc = 0.0003 fy db = 13.5 in, f'c 7000), both in the flexural compression zone (c = 13.5 in); near
    # the far end, where the strands are still developing, both are in tension (ld with cb = 1 in to the
    # precast top). The stem bars stand clear of the haunch bars: right below them (2 in apart) Eriksson
    # develops both groups with (cb + Ktr)/db = 1.0, not 1.33 - half the clear spacing in cb (README 20)
    "T-Inverted T haunch bars compression": ("T-Inverted T ledges 10-16 nodnc live25.ebf", combine(
        lambda p: bars(p, "US_Rebar_6", 1, 2, 35.0, 35.0, 12.0, 12.0, 360.0, 2.0, top_datum="Bottom"),
        lambda p: bars(p, "US_Rebar_6", 1, 2, 33.0, 33.0, 16.5, 16.5, 400.0, 2.0, top_datum="Bottom"))),
    # bars in the topping's slab where it overhangs the ledges (README 30; holdout of round 4): two #5 at
    # x = 2 / 38 in, 1 in above the slab's bottom (43 in, the slab 42..45 over the 40 in precast), from 430 in
    # over the 126 in overhang, topping f'c 3000. The slab's bottom is a surface there (no haunch below):
    # cb = 1.0 in, K = 1.6, ld = 25.67 in in hogging (the slab's bottom edge left out as a whole gave cb = 2.0,
    # ld 16.43 in: phiMn 6.8 % high); in sagging, just past 430 in, ldc = 0.02 fy db / sqrt(3000) = 13.69 in
    "T-Inverted T overhang topping bars ledge fc3000": ("T-Inverted T overhang hogging.ebf", combine(
        topping_concrete(fc=3000),
        lambda p: bars(p, "US_Rebar_5", 1, 2, 43.0, 43.0, 2.0, 2.0, 430.0, 2.0, top_datum="Bottom"))),
    # round-4 discovery "T-L Beam R4-03": 58 ft L beam, f'c 10000 / 7000, staggered debonding 60 / 60 / 144 in,
    # stripping / transportation / erection. At the end debond point x = 636 = L - 60 in Eriksson's fraction
    # test x/L <= 1 - 60/L fails in floating point, the strands are out of the transfer section there (README 17,
    # criteria.debond_point_test); the transfer stage's own points (59.875, 60.125, 636 in) are not in-place
    # points, and the in-place deflections integrate over the in-place stations only (README 22)
    "T-L Beam 58ft end debond point fraction": ("T-L Beam.ebf", combine(
        length(696), precast_concrete(10000.0, 7000.0), humidity(50.0), scale_loads(1.1),
        no_debond, debond([3, 4], 60.0, 60.0), debond([6, 14], 60.0, 60.0), debond([17, 19, 22, 24], 144.0, 144.0),
        stages((60.0, 1.3), (72.0, 1.5), (36.0, 1.2)),
        analysis_points(10.0, 30.0, 60.0, 61.0, 90.0, 144.0, 145.0, 180.0, 348.0, 560.0, 640.0))),
    # round-4 discovery "T-L Beam R4-04" (26 ft sand-lightweight L beam, 54 in end overhang, three #6 top bars
    # 4 in apart from 200 in to the end) plus a #6 pair 2.5 in apart from 2 to 162 in: bar development
    # (README 20) with cb at most half the clear spacing to a bar beside it (the three: 1.625 in, K 2.17) and
    # ld at most ACI Table 25.4.2.2's (the pair: 25.4.2.3 K 0.875/0.75 = 1.17, the table's first row 1.5)
    "T-L Beam 26ft top bars spacing and pair": ("T-L Beam.ebf", combine(
        length(312), precast_concrete(6000.0, 4000.0, wc=120.0, ctype="SandLightweight", lam=0.85),
        typical_section(FlangeWidth=26.0, StemWidth=20.0, StemEccentricity=3.0, FlangeLeftThickness=14.0,
                        FlangeRightThickness=14.0, StemHeight=22.0),
        strand_layout((3.0, 3.0, 1, 2.0, 2, 6.0), (9.0, 23.0, 5, 2.0, 2, 2.0), (9.0, 23.0, 2, 33.5, 1, 2.0)),
        no_debond, bearings(0.0, 54.0), analysis_option(XXYCalculationMethod="Calculated"),
        clear_loads, line_load(0.0, 312.0, dc=150.0, live=600.0, ecc=10.0, dnc=900.0),
        ecc_point_loads((300.0, 5000.0, 7000.0, 10.0)),
        lambda p: bars(p, "US_Rebar_6", 1, 3, 4.5, 4.5, 12.0, 6.0, 200.0, 2.0, bottom_datum="Top"),
        lambda p: bars(p, "US_Rebar_6", 1, 2, 4.5, 4.5, 14.75, 8.75, 2.0, 150.0, bottom_datum="Top"),
        analysis_points(6.0, 20.0, 60.0, 100.0, 156.0, 200.0, 240.0, 250.0, 258.0, 262.0, 280.0, 300.0))),
    # round-4 discovery "T-Spandrel R4-08" (20 ft, 60 in tall, heavy ledge point loads, #4 stirrups at 6 in whose
    # symmetric zone overlaps its mirror from 106 to 134 in: Vs 384 kip > 8 sqrt(f'c) bw d), made
    # sand-lightweight, on bearings set 12 in back, with pattern live load: Vs in phi Vn not capped (README 38,
    # criteria.vs_cap), the slender TuMax without lambda (README 23) and no span / overhang patterns when every
    # live load is on the span (README 29)
    "T-Spandrel 20ft sandLW Vs over max setback pattern": ("T-Spandrel.ebf", combine(
        length(240), precast_concrete(5000.0, 3500.0, wc=120.0, ctype="SandLightweight", lam=0.85),
        typical_section(StemThickness=10.0, StemHeight=46.0),
        strand_layout((2.0, 8.0, 2, 2.0, 2, 2.0), (2.0, 8.0, 2, 12.0, 3, 22.0), (14.0, 14.0, 1, 2.0, 2, 10.0, 0.11)),
        clear_loads, ecc_point_loads((24.0, 15000.0, 20000.0, 9.0), (72.0, 15000.0, 20000.0, 9.0),
                                     (120.0, 10000.0, 15000.0, 9.0), (168.0, 15000.0, 20000.0, 9.0),
                                     (216.0, 15000.0, 20000.0, 9.0)),
        lambda p: stirrups(p, "US_Rebar_4", 2, 6.0, 20, 2.0),
        bearings(12.0, 12.0, 6.0, 6.0), pattern_live,
        analysis_points(5.0, 12.0, 23.0, 25.0, 50.0, 71.0, 73.0, 110.0, 120.0, 130.0, 215.0, 230.0))),
    # round-4 discovery holdout "T-L Beam HO6": R4-04's sand-lightweight L beam with top bars of different extents -
    # F #6 (x 14.05) from 40 in to the end, G #6 1.9 in beside it from 60 to 290 in, J #5 (x 19) from 40 to 150 in
    # and K #5 2 in beside J from 150 in to the end. Bar development (README 20): cb and the Table 25.4.2.2 clear
    # spacing from the bars present at the bar end the length is measured from - F's two ends without G (K 2.5,
    # not 1.0), J's end and K's start counting each other where they abut (K 1.5, not 1.89 / 2.5)
    "T-L Beam 26ft bars staggered and abutting": ("T-L Beam.ebf", combine(
        length(312), precast_concrete(6000.0, 4000.0, wc=120.0, ctype="SandLightweight", lam=0.85),
        typical_section(FlangeWidth=26.0, StemWidth=20.0, StemEccentricity=3.0, FlangeLeftThickness=14.0,
                        FlangeRightThickness=14.0, StemHeight=22.0),
        strand_layout((3.0, 3.0, 1, 2.0, 2, 6.0), (9.0, 23.0, 5, 2.0, 2, 2.0), (9.0, 23.0, 2, 33.5, 1, 2.0)),
        no_debond, bearings(0.0, 54.0), analysis_option(XXYCalculationMethod="Calculated"),
        clear_loads, line_load(0.0, 312.0, dc=150.0, live=600.0, ecc=10.0, dnc=900.0),
        ecc_point_loads((300.0, 5000.0, 7000.0, 10.0)),
        lambda p: bars(p, "US_Rebar_6", 1, 1, 4.5, 4.5, 14.05, 26.0 - 14.05, 40.0, 2.0, bottom_datum="Top"),
        lambda p: bars(p, "US_Rebar_6", 1, 1, 4.5, 4.5, 15.95, 26.0 - 15.95, 60.0, 22.0, bottom_datum="Top"),
        lambda p: bars(p, "US_Rebar_5", 1, 1, 4.5, 4.5, 19.0, 26.0 - 19.0, 40.0, 162.0, bottom_datum="Top"),
        lambda p: bars(p, "US_Rebar_5", 1, 1, 4.5, 4.5, 21.0, 26.0 - 21.0, 150.0, 2.0, bottom_datum="Top"),
        analysis_points(40.0, 45.0, 50.0, 55.0, 60.0, 65.0, 70.0, 75.0, 90.0, 100.0, 120.0, 130.0, 140.0, 145.0, 150.0,
                        155.0, 160.0, 170.0, 180.0, 200.0, 250.0, 258.0, 262.0, 280.0, 290.0, 300.0, 306.0))),
    # bar development (README 20 / 39): cb is also at most half the clear spacing to the nearest bar present at
    # the end the bar develops from. Inverted tee, 40 ft, loads x1.5: two #5 top bars full length; #4 top bars
    # 2.5 in beside them (clear 1.94 in) from 10 to 120 in - they start inside the #5 bars' development length
    # and do not count there (K 2.5, release ld 17.44 in) - and from 466 in to the end, where they do (K 1.55,
    # ld 28.13 in); two pairs of #6 bottom bars 3.5 in apart (K 1.375 / 0.75 = 1.83)
    "T-Inverted T bars neighbour spacing": ("T-Inverted T.ebf", combine(
        length(480), concrete(7000, 4500), scale_loads(1.5),
        lambda p: bars(p, "US_Rebar_6", 1, 2, 7.0, 33.0, 16.0, 16.0),
        lambda p: bars(p, "US_Rebar_6", 1, 2, 7.0, 33.0, 12.5, 12.5),
        lambda p: bars(p, "US_Rebar_5", 1, 2, 37.0, 3.0, 12.0, 12.0, start_datum="Start", end_datum="End"),
        lambda p: bars(p, "US_Rebar_4", 1, 2, 37.0, 3.0, 14.5, 14.5, 10.0, 120.0, start_datum="Start",
                       end_datum="Start"),
        lambda p: bars(p, "US_Rebar_4", 1, 2, 37.0, 3.0, 14.5, 14.5, 466.0, 2.0, start_datum="Start",
                       end_datum="End"),
        analysis_points(4.0, 6.0, 8.0, 9.5, 10.5, 12.0, 14.0, 16.0, 20.0, 24.0, 28.0, 450.0, 456.0, 460.0,
                        464.0, 465.5, 467.0, 470.0, 473.0, 476.0))),
    # bearing service reaction Vs (README "Bearing design"): Eriksson's carries the roof reaction in every
    # combination (1.4D and 0.9D + 1.0W too; roof treated as live here) and the seismic reaction reversed in the
    # -E twins. 36 ft inverted tee, the seismic combinations switched on, roof and seismic load on both ledges
    "T-Inverted T bearing roof seismic": ("T-Inverted T.ebf", combine(
        length(432), keep_line_loads(0), concrete(7000, 5000), seismic_combinations,
        full_line_load(-16.0, Dnc=1500.0, D=200.0, L=800.0, R=300.0, E=250.0),
        full_line_load(16.0, Dnc=1500.0, D=200.0, L=800.0, R=300.0, E=250.0),
        analysis_points(30.0, 216.0))),
    # bar development (README 39): the lesser ld of ACI 25.4.2.3 and the simplified Table 25.4.2.2 - (cb + Ktr)/db
    # at least 1.5 where the clear spacing is at least 2 db and the clear cover at least db, else 1.0 - and mesh
    # wires developed on their cover alone. Inverted tee, 40 ft, loads x1.5, #6 x3 bottom: a vertical stack of two
    # #6 bars (x 20, y 33 / 35.5: clear 1.75 in = 2.33 db) from 2 to 120 in - half the clear spacing gives 1.167,
    # Eriksson 1.5 (release ld 34.88 in); a #6 pair 1.75 in apart (clear 1.0 in = 1.33 db) from 360 in to the end -
    # 1.0 (ld 52.33 in); vertical stem mesh at x 10 from 300 to 430 in and a #4 bar 0.5 in beside its top wire from
    # 400 in to the end - the #4 develops from 400 with K 1.0 (ld 34.88 in), the wire ends at 430 over 12 in
    # (two cross wires) as without the bar (r4 holdouts "T-Inverted T HO1 / HO5 / HO6", "DT HO3")
    "T-Inverted T bars clear spacing table": ("T-Inverted T.ebf", combine(
        length(480), concrete(7000, 4500), scale_loads(1.5),
        lambda p: bars(p, "US_Rebar_6", 1, 3, 7.0, 33.0, 14.0, 14.0),
        lambda p: bars(p, "US_Rebar_6", 2, 1, 33.0, 4.5, 20.0, 20.0, 2.0, 120.0, start_datum="Start",
                       end_datum="Start"),
        lambda p: bars(p, "US_Rebar_6", 1, 2, 37.0, 3.0, 19.125, 19.125, 360.0, 2.0, start_datum="Start",
                       end_datum="End"),
        mesh_vertical(10.0, start=300.0, end=50.0),
        lambda p: bars(p, "US_Rebar_4", 1, 1, 35.0, 5.0, 10.5, 29.5, 400.0, 2.0, start_datum="Start",
                       end_datum="End"),
        analysis_points(3.0, 4.0, 6.0, 8.0, 10.0, 12.0, 14.0, 16.0, 18.0, 20.0, 22.0, 24.0, 26.0, 28.0, 30.0, 32.0,
                        34.0, 36.0, 38.0, 40.0, 296.0, 300.0, 304.0, 308.0, 312.0, 316.0, 396.0, 400.0, 404.0, 408.0,
                        412.0, 416.0, 420.0, 422.0, 424.0, 426.0, 428.0, 429.0, 431.0, 432.0, 436.0, 440.0, 444.0,
                        448.0, 452.0, 456.0, 460.0, 462.0, 464.0, 468.0, 472.0, 476.0))),
    # development of a strand debonded at one end only (README 41): the lesser of its two ends' ramps, lt and ld x
    # the debonding multiplier only from the debonded end. Spandrel 28 ft (0.11-pull dummy strands: mixed pulls),
    # stem strands 1 2 debonded 150 in at the start only, 3 4 at 60 / 120 (the round-4 holdout "N2": phiMn along
    # the member was 17.8 % off with both ends multiplied, 10 % with the nearer end's ramp alone; its loss ratio,
    # of the transferred-area mean pull at midspan where strands 1 2 are part-way through their transfer, 2.9 %)
    "T-Spandrel N2 28ft mixed pull one-end debond": ("T-Spandrel.ebf", combine(
        length(336), debond([1, 2], 150.0, 0.0), debond([3, 4], 60.0, 120.0),
        analysis_points(6.0, 15.0, 30.0, 61.0, 100.0, 151.0, 217.0, 300.0))),
    # ... and Eriksson's strand development multiplier on lt as well as ld from a bonded end, the debonding
    # multiplier alone (not compounded) from a debonded end (README 41). Spandrel 32 ft, multipliers 1.6 / 1.25
    # (above the debonding one: separates the debonding multiplier from the larger of the two, P 4.9 % off, and
    # from their product, 8.6 %), stem strands 1 2 debonded 100 in at the start only, 3 4 at 50 / 130; its station
    # 254 in is 3 4's end-side debond point, where Eriksson's floating-point test leaves them out of the cracked
    # section (Icr was 27 % off). A holdout built after the rules were found (was 60 % off in the prestress force
    # with the multiplier on ld alone)
    "T-Spandrel HS1 32ft sdm 1.6 ddm 1.25 one-end": ("T-Spandrel.ebf", combine(
        length(384), analysis_option(StrandDevelopmentMultiplier=1.6, StrandDebondingMultiplier=1.25),
        debond([1, 2], 100.0, 0.0), debond([3, 4], 50.0, 130.0),
        analysis_points(5.0, 20.0, 40.0, 51.0, 80.0, 101.0, 130.0, 160.0, 254.0, 290.0, 330.0, 370.0))),
    # Eriksson's live-load regain (LossParameters.IncludeLiveLoadRegain, README 42): each combination's in-place
    # loss less n f_cl of its live loads at full value - the roof load R in every combination - and the transfer
    # length (so the development ramp) from the midspan fse with the largest gain; with mixed pulls (the 0.11
    # dummy strands) the gain shared by pull. Found on a user's ledged spandrel (issue 2: phiMn 0.19-0.28 % low
    # in the development zone, every loss 0.4 % high); both cases built after the rule was found
    "T-Spandrel 30ft live regain roof": ("T-Spandrel.ebf", combine(
        roof_line_load(0.0, 360.0, 400.0), live_regain,
        analysis_points(4.0, 12.0, 25.0, 33.0, 45.0, 60.0, 75.0, 95.0, 130.0, 180.0, 300.0, 340.0))),
    "T-Inverted T 50ft live regain roof": ("T-Inverted T.ebf", combine(
        roof_line_load(0.0, 600.0, 600.0), live_regain, analysis_points(*GIRDER_50))),
    # steel grades in torsion and shear (README 43), ACI torsion: rebar fy 40 ksi, transverse 75 ksi (used as
    # entered, ACI's 60 ksi limit not applied: criteria.shear_fy_limit); At/s, Vs and Av,min with fyt 75, Al and
    # Al,min with fy 40 (fyt / fy), and four #9 bottom bars over the member plus two from 60 to 300 in: As fy 160
    # kip near the ends gives theta = 37.5 deg (Aps fse >= 0.4 (Aps fpu + As fy)), 240 kip between 45 deg - the
    # bars present at x, at the rebar grade (with fyt or 60 ksi it would be 45 deg throughout)
    "T-Spandrel torsion ACI bars fy40 ties fy75": ("T-Spandrel torsion ACI.ebf", combine(
        steel_grades(rebar=40000.0, transverse=75000.0),
        lambda p: bars(p, "US_Rebar_9", 2, 2, 3.0, 6.0, 2.0, 2.0, top_datum="Bottom"),
        lambda p: bars(p, "US_Rebar_9", 1, 2, 9.0, 9.0, 2.0, 2.0, 60.0, 60.0, top_datum="Bottom"),
        analysis_points(1.0, 59.5, 60.5, 120.0, 299.5, 300.5))),
    # the same in Zia-Hsu torsion (README 43): rebar fy 75 ksi, transverse 40 ksi on the 36 ft L beam - At/s and
    # the minimum ties 50 bw/fyt gamma^2 with fyt 40; Al = max(2At (x1+y1)/s, [400 x/fy Tu/(Tu + Vu/3Ct) -
    # 2At/s](x1+y1)) with fy 75 in 400 x/fy and in the 2At/s floor 50 bw/fy (1 + 12 fpc/f'c), 2At (x1+y1)/s as written
    "T-L Beam 36ft heavy fy75 ties fy40": ("T-L Beam 36ft heavy.ebf",
                                           steel_grades(rebar=75000.0, transverse=40000.0)),
}


def main():
    from eriksson_beam import Beam
    names = sys.argv[1:] or list(CASES)
    for name in names:
        base, edit = CASES[name]
        b = Beam.open(os.path.join(CASES_DIR, base))
        edit(b.project)
        print("wrote", b.save(os.path.join(CASES_DIR, name + ".ebf")))


if __name__ == "__main__":
    main()
