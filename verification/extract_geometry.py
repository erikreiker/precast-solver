"""Dump Eriksson Beam's own section geometry for .ebf files: outline polygons (with voids), the
sub-sections it uses for shear and flexure, section properties, and strand coordinates.

    .venv32\\Scripts\\python.exe verification\\extract_geometry.py file.ebf [...]  -> verification\\reference\\<name>.geometry.json
"""
import json
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, ROOT)


def pts_of(obj, depth=0):
    """Best-effort conversion of an Eriksson polygon-ish object to nested point lists."""
    out = {}
    try:
        t = obj.GetType().FullName
    except Exception:
        t = type(obj).__name__
    out["type"] = t
    if hasattr(obj, "x") and hasattr(obj, "y") and not hasattr(obj, "__iter__"):
        return [float(obj.x), float(obj.y)]
    for name in ("Points", "Vertices", "Outer", "Exterior", "Boundary", "Holes", "Inner", "Interiors", "Voids", "Polygons", "Polygon"):
        if hasattr(obj, name):
            try:
                v = getattr(obj, name)
                if callable(v):
                    continue
                if hasattr(v, "__iter__"):
                    out[name] = [pts_of(q, depth + 1) for q in v]
                else:
                    out[name] = pts_of(v, depth + 1)
            except Exception as e:
                out[name] = f"err {e}"
    if len(out) == 1 and hasattr(obj, "__iter__") and depth < 4:
        try:
            out["items"] = [pts_of(q, depth + 1) for q in obj]
        except Exception:
            pass
    if hasattr(obj, "SectionProperties"):
        sp = obj.SectionProperties
        out["props"] = {k: float(getattr(sp, k)) for k in ("Area", "Cyb", "Izz", "Height", "Width", "Sb", "St")}
    return out


def polygon_points(poly):
    """IPolygon -> {"members": [...], "loops": [[[x, y], ...], ...]} trying the usual containers."""
    out = {"type": poly.GetType().FullName, "members": members(poly)}
    loops = []

    def as_loop(seq):
        pts = []
        for q in seq:
            if hasattr(q, "x"):
                pts.append([float(q.x), float(q.y)])
            elif hasattr(q, "X"):
                pts.append([float(q.X), float(q.Y)])
        return pts

    for name in ("Points", "Vertices", "OuterLoop", "Outer", "Loops", "Polygons", "Holes", "InnerLoops", "Voids"):
        if not hasattr(poly, name):
            continue
        try:
            v = getattr(poly, name)
        except Exception:
            continue
        if callable(v):
            continue
        items = list(v) if hasattr(v, "__iter__") else [v]
        if items and (hasattr(items[0], "x") or hasattr(items[0], "X")):
            loops.append({"name": name, "pts": as_loop(items)})
        else:
            for it in items:
                if hasattr(it, "__iter__"):
                    loops.append({"name": name, "pts": as_loop(it)})
                else:
                    sub = polygon_points(it)
                    for lp in sub["loops"]:
                        loops.append({"name": name + "." + lp["name"], "pts": lp["pts"]})
    try:
        for sub in poly.GetSubPolygons():
            item = {"name": sub.GetType().Name, "pts": as_loop(sub.GetAllVerticies()), "area": _num(sub.Area)}
            for flag in ("IsHole", "IsVoid", "Hole", "Negative", "IsNegative", "Sign"):
                if hasattr(sub, flag):
                    try:
                        item[flag] = str(getattr(sub, flag))
                    except Exception:
                        pass
            item["members"] = members(sub)
            loops.append(item)
    except Exception as e:
        out["sub_error"] = str(e)
        try:
            loops.append({"name": "all", "pts": as_loop(poly.GetAllVerticies())})
        except Exception as e2:
            out["all_error"] = str(e2)
    out["area"] = _num(poly.Area) if hasattr(poly, "Area") else None
    out["loops"] = loops
    return out


def _section_polys(sec, st_enum):
    import System
    if st_enum is None:
        return None
    try:
        return polygon_points(sec.GetPolygon(System.Enum.Parse(st_enum, System.Enum.GetNames(st_enum)[0])))
    except Exception as e:
        return f"err {e}"


def _num(v):
    return float(v() if callable(v) else v)


def members(obj):
    return [d for d in dir(obj) if not d.startswith("_") and not d.startswith(("get_", "set_", "add_", "remove_"))]


def extract(path):
    from eriksson_beam import Beam
    b = Beam.open(path)
    b.analyse()
    p = b.project
    ts = p.ConcreteExtents.TypicalSection
    res = {"file": path, "section_type": ts.GetType().FullName, "typical_members": members(ts)}
    import System
    st_enum = None
    for m in ts.GetType().GetMethods():
        if m.Name == "GetPolygon" and m.GetParameters().Length == 1:
            st_enum = m.GetParameters()[0].ParameterType
    res["polygons"] = {}
    if st_enum is not None:
        for name in System.Enum.GetNames(st_enum):
            try:
                poly = ts.GetPolygon(System.Enum.Parse(st_enum, name))
                res["polygons"][name] = polygon_points(poly)
            except Exception as e:
                res["polygons"][name] = f"err {e}"
    for meth in ("GetShearSections", "GetFlexureSections", "GetSubSections"):
        try:
            v = getattr(ts, meth)()
            res[meth] = [dict(pts_of(q), polygons=_section_polys(q, st_enum)) for q in v]
        except Exception as e:
            res[meth] = f"err {e}"
    pt = list(p.Results.InPlace.ServiceResults[0])
    mid = pt[len(pt) // 2]
    res["strands_mid"] = [[float(s.x), float(s.y)] for s in mid.Reinforcement.Strands]
    sp = ts.SectionProperties
    res["props"] = {k: float(getattr(sp, k)) for k in ("Area", "Cyb", "Izz", "Height", "Width", "Sb", "St")}
    res["composite_props_mid"] = {k: float(getattr(mid.Section.SectionProperties, k)) for k in ("Area", "Cyb", "Izz", "Height", "Width")}
    res["mid_section_type"] = mid.Section.GetType().FullName
    try:
        res["mid_polygon"] = polygon_points(mid.Section.GetPolygon(System.Enum.Parse(st_enum, "Entire")))
    except Exception as e:
        res["mid_polygon"] = f"err {e}"
    try:  # topped sections keep the precast and topping as sub-sections
        res["mid_subsections"] = [dict(pts_of(q), polygons=_section_polys(q, st_enum)) for q in mid.Section.GetSubSections()]
    except Exception as e:
        res["mid_subsections"] = f"err {e}"
    return res


def main():
    for f in sys.argv[1:]:
        data = extract(f)
        dst = os.path.join(ROOT, "verification", "reference", os.path.splitext(os.path.basename(f))[0] + ".geometry.json")
        with open(dst, "w") as fh:
            json.dump(data, fh, indent=1)
        print("wrote", dst)


if __name__ == "__main__":
    main()
