"""Reference outputs of the foundation modules (shapes, section, model, statics, cracked, validate, json_input,
ebf_import, eriksson_beam.codec) for the C# port's tests (csharp/PrecastSolver.Tests/Foundation).

    python csharp\\golden\\foundation\\make_foundation_golden.py

Writes csharp\\golden\\foundation\\foundation_golden.json:
    {"cases": [{"name", "kind": "json" | "ebf", "path" (repo-relative),
                "model": to_dict(from_dict(x)) / to_dict(load_ebf(p)) (or {"error"}),
                "warnings": dt.warnings after loading, "validate": validate(dt) (or {"error"}),
                "geom": section properties and geometry probes, "statics": beam probes, "fibre": cracked probes,
                "roundtrip": to_dict(from_dict(to_dict(dt))) == to_dict(dt)}],
     "codec": {...}}
"""
import glob
import hashlib
import json
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(HERE)))
sys.path.insert(0, ROOT)

from dt_solver import section as sec  # noqa: E402
from dt_solver import shapes as shp  # noqa: E402
from dt_solver.cracked import FibreSection  # noqa: E402
from dt_solver.ebf_import import load_ebf  # noqa: E402
from dt_solver.json_input import from_dict, to_dict  # noqa: E402
from dt_solver.statics import Loading, SimpleBeam  # noqa: E402
from dt_solver.validate import validate  # noqa: E402
from eriksson_beam import codec  # noqa: E402


def err(e):
    return {"error": f"{type(e).__name__}: {e}"}


def clean(o):
    if isinstance(o, float) and not math.isfinite(o):
        return None
    if isinstance(o, dict):
        return {k: clean(v) for k, v in o.items()}
    if isinstance(o, (list, tuple)):
        return [clean(v) for v in o]
    return o


def props(p):
    out = {"A": p.A, "yb": p.yb, "I": p.I, "H": p.H, "Sb": p.Sb, "St": p.St, "yt": p.yt}
    u = getattr(p, "u", None)
    if u is not None:
        out["u"] = {"A": u.A, "xc": u.xc, "yc": u.yc, "Izz": u.Izz, "Iyy": u.Iyy, "Izy": u.Izy, "D": u.D,
                    "sigma": u.sigma(1000.0, u.xc + 1.0, u.yc - 2.0, 5e5, kp=0.9),
                    "curv": u.curvature(1000.0, u.xc + 1.0, u.yc - 2.0, 5e5, 4e6)}
    return out


def geom_probe(dt):
    sh = dt.shape
    g = sh.geometry()
    H = g.ymax - g.ymin
    out = {"describe": sh.describe(), "height": sh.height, "kind": sh.kind,
           "xmin": g.xmin, "xmax": g.xmax, "ymin": g.ymin, "ymax": g.ymax, "H": g.H,
           "area": g.area(), "perimeter": g.perimeter(),
           "n_solid_pts": [len(p) for p in g.solids], "n_voids": len(g.voids), "n_shear": len(g.shear),
           "band": list(g.band(g.ymin + H * 0.2, g.ymin + H * 0.7)),
           "shear_area_above": g.shear_area_above(H * 0.6),
           "halfplane": list(shp.halfplane(g.solids[0], 0.3, 0.95, 0.5 * (g.ymin + g.ymax))),
           "props": props(g.section().props()),
           "props_unsym": props(g.section().props_unsymmetric()),
           "topping_polys": [[list(p) for p in poly] for poly in g.topping_polys(dt.topping)]}
    # transformed section with the strands and bars, as the solver builds it
    s = g.section()
    Ec = dt.concrete.ec()
    for st in dt.strands:
        s.add_point(st.y_at(dt.length / 2), st.area, dt.strand_steel.Eps / Ec - 1.0, st.x)
    for b in dt.bars:
        s.add_point(b.y, b.area, 29e6 / Ec - 1.0, b.x)
    for p in g.topping_polys(dt.topping):
        s.add_polygon(p, 0.8)
    out["props_transformed"] = props(s.props())
    out["props_transformed_unsym"] = props(s.props_unsymmetric())
    if sh.kind in ("double tee", "single tee", "multi-stem tee"):
        out["stem_centres"] = sh.stem_centres()
        out["web_area_above"] = sec.web_area_above(sh, H * 0.5)
        out["stem_width_at"] = [sec.stem_width_at(sh, y) for y in (0.0, H * 0.3, H)]
        out["outline"] = [list(p) for p in sec.double_tee_outline(sh)]
    out["strand_y_at"] = [[st.y_at(x), st.slope_at(x), st.slope_at(x, -1)]
                          for st in dt.strands[:6] for x in (0.0, dt.length * 0.25, dt.length * 0.5)]
    return out


def statics_probe(dt):
    L = dt.length
    ld = Loading()
    ld.add_uniform(0.0, L, 10.0)
    ld.add_uniform(L * 0.2, L * 0.6, 5.0, 15.0)
    ld.add_point(L / 3, 1000.0)
    ld.add_moment(L / 2, 5000.0)
    ld2 = ld.scaled(1.4) + ld.clip(L * 0.25, L * 0.75) + ld.clip(L * 0.25, L * 0.75, inside=False)
    b = SimpleBeam(L, dt.bearing_start, L - dt.bearing_end)
    xs = [0.0, dt.bearing_start, L * 0.25, L / 3, L / 2, L * 0.8, L]
    EI = 4e6 * 1e5
    curv = lambda x: b.VM(ld2, x)[1] / EI
    return {"total": list(ld2.total(L)), "reactions": list(b.reactions(ld2)),
            "vm": [list(b.VM(ld2, x)) + list(b.VM(ld2, x, -1)) for x in xs],
            "defl_mid": b.deflection(curv, L / 2), "defl_pts": b.deflection(curv, [0.0, L / 2, L])}


def fibre_probe(dt):
    g = dt.shape.geometry()
    top = g.topping_polys(dt.topping)
    Ec = dt.concrete.ec()
    fs = FibreSection(g, top, 0.8, dt.strands, Ec, dt.strand_steel.Eps)
    H = g.ymax
    sig = lambda y: -800.0 + 30.0 * y
    out = {"n_fibres": len(fs.fibres), "Htot": fs.Htot}
    for Mc, cracked in ((2e5, False), (3e6, True)):
        k, e0, f = fs.response(sig, [150000.0] * len(dt.strands), Mc, cracked, H,
                               strand_ys=[s.y_at(dt.length / 2) for s in dt.strands],
                               bars=[(b.y, b.area, 29e6, 0.0) for b in dt.bars])
        out[f"M{int(Mc)}"] = {"kappa": k, "eps0": e0, "fs": f, "bars": fs.last_bar_stresses, "props": list(fs.last_props)}
    return out


def case(name, kind, path, loader):
    rec = {"name": name, "kind": kind, "path": os.path.relpath(path, ROOT).replace("\\", "/")}
    try:
        dt = loader(path)
    except Exception as e:  # noqa: BLE001
        rec["model"] = err(e)
        return rec
    rec["warnings"] = list(dt.warnings)
    rec["model"] = to_dict(dt)
    for key, fn in (("geom", geom_probe), ("statics", statics_probe), ("fibre", fibre_probe)):
        try:
            rec[key] = fn(dt)
        except Exception as e:  # noqa: BLE001
            rec[key] = err(e)
    try:
        rec["validate"] = validate(dt)
    except Exception as e:  # noqa: BLE001
        rec["validate"] = err(e)
    try:
        rec["roundtrip"] = to_dict(from_dict(json.loads(json.dumps(rec["model"])))) == json.loads(json.dumps(rec["model"]))
    except Exception as e:  # noqa: BLE001
        rec["roundtrip"] = err(e)
    return rec


def load_json(path):
    with open(path, encoding="utf-8") as f:
        return from_dict(json.load(f))


def main():
    cases = []
    for p in sorted(glob.glob(os.path.join(ROOT, "samples", "*.json"))):
        cases.append(case(os.path.basename(p), "json", p, load_json))
    for p in sorted(glob.glob(os.path.join(ROOT, "verification", "cases", "*.ebf"))) + \
            sorted(glob.glob(os.path.join(ROOT, "verification", "templates", "*.ebf"))):
        cases.append(case(os.path.basename(p), "ebf", p, load_ebf))
    # a few error inputs through from_dict
    bad = [{"length_ft": 30, "bogus": 1}, {"section": {}}, {"length_ft": 30, "loads": {"wind_plf": 1}},
           {"length_ft": 30, "section": {"type": "box"}}, {"length_ft": 30, "criteria": {"torsion_method": "fiber"}},
           {"length_ft": 30, "mild": {"bars": [{"x_in": 10, "y_in": 2, "size": "#14"}]}},
           {"length_ft": 30, "mild": {"rods": []}},
           {"length_ft": 30, "section": {"type": "spandrel", "foo": 1}},
           {"length_ft": 30, "strands": {"list": [{"x_in": 36, "y_in": 3}], "draping": [{"strand_ids": [3], "points": [[100, 9]]}]}},
           {"length_ft": 30, "concrete": {"fc_psi": 500}},
           {"length_ft": 30, "strands": {"rows_in": [2, 40]}},
           {"length_ft": 30, "loads": {"lines": [{"start_ft": 0, "end_ft": 40, "L_plf": 10}]}},
           {"length_ft": 30, "criteria": {"strength_combos": [{"label": "x", "factors": {"D": 1.4}}]},
            "loads": {"live_plf": 100}},
           {"length_ft": 30, "section": {"type": "l beam"}, "strands": {"groups": [{"x_left_in": 10, "x_right_in": 30, "columns": 3,
                                                                                   "rows": 2, "bottom_row_in": 2}]},
            "topping": {"thickness_in": 3, "haunch_in": 1}, "mild": {"groups": [{"size": 5, "rows": 2, "columns": 2,
                                                                                 "bottom_in": 3, "top_in": 30, "x_left_in": 4,
                                                                                 "x_right_in": 36}],
                                                                     "mesh": [{"orientation": "vertical", "at_in": 20, "from_in": 2,
                                                                               "to_in": 30, "spacing_in": 4}]},
            "analysis_points": [{"x_ft": 3, "label": "A"}, {"x_ft": 10}], "extra_points_in": [50],
            "loads": {"points": [{"x_ft": 10, "live_k": 2, "D_k": 1, "ecc_in": 3}], "moments": [{"x_ft": 5, "sdl_kft": 2}],
                      "lines": [{"start_ft": 2, "end_ft": 20, "D_plf": 100, "D_plf_end": 50, "ecc_in": 2, "ecc_end_in": 4}]}}]
    inputs = []
    for i, d in enumerate(bad):
        rec = {"name": f"input_{i}", "input": d}
        try:
            dt = from_dict(d)
            rec["model"] = to_dict(dt)
            try:
                rec["validate"] = validate(dt)
            except Exception as e:  # noqa: BLE001
                rec["validate"] = err(e)
        except Exception as e:  # noqa: BLE001
            rec["model"] = err(e)
        inputs.append(rec)
    # codec: decode / encode hashes of the first case
    first = sorted(glob.glob(os.path.join(ROOT, "verification", "cases", "*.ebf")))[0]
    text = codec.read_json_text(first)
    h = lambda s: hashlib.sha256(s.encode("utf-8", "surrogatepass")).hexdigest()
    cod = {"path": os.path.relpath(first, ROOT).replace("\\", "/"), "text_sha": h(text),
           "pretty_sha": h(codec.reformat(text, indent=2)), "encoded_sha": h(codec.shift(codec.reformat(text), codec.JSON_SHIFT)),
           "small": codec.reformat('{"a": [1, {}, [], {"b": "x, y: {z}"}], "c": 6E-06}', indent=2),
           "small_min": codec.reformat('{ "a" : [ 1 , { } ] }'), "shift": codec.shift("{\"A\":1}", 14)}
    out = {"cases": [clean(c) for c in cases], "inputs": [clean(c) for c in inputs], "codec": cod}
    with open(os.path.join(HERE, "foundation_golden.json"), "w", encoding="utf-8") as f:
        json.dump(out, f, indent=1, allow_nan=False)
    print(len(cases), "cases,", sum("error" in c["model"] for c in cases), "load errors")


if __name__ == "__main__":
    main()
