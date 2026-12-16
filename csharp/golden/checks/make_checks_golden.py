"""Dump dt_solver.checks (dap, bearing, shortening) answers as the C# port's reference.

    python csharp\\golden\\checks\\make_checks_golden.py

Writes csharp\\golden\\checks\\checks_unit.json (module-level functions with given inputs: no solver needed)
and csharp\\golden\\checks\\checks_cases.json (every verification .ebf case, plus the design-tool variants of
verification\\test_dap.py, through DoubleTeeSolver.run(): extras, check rows, report lines, to_dict).
A call that raises is recorded as {"error": "<Type>: <message>"}.
"""
import copy
import glob
import json
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(HERE)))
sys.path.insert(0, ROOT)

from dt_solver import checks  # noqa: E402
from dt_solver.checks import bearing, dap, shortening  # noqa: E402

CASES = os.path.join(ROOT, "verification", "cases")


def clean(o):
    if isinstance(o, float):
        return o if math.isfinite(o) else None
    if isinstance(o, dict):
        return {str(k): clean(v) for k, v in o.items()}
    if isinstance(o, (list, tuple)):
        return [clean(v) for v in o]
    return o


def row_dict(r):
    return {"name": r[0], "ok": r[1], "detail": r[2], "util": getattr(r, "util", None),
            "status": getattr(r, "status", None), "required": getattr(r, "required", None)}


def call(fn, *a):
    try:
        return clean(fn(*a))
    except Exception as e:
        return {"error": f"{type(e).__name__}: {e}"}


# ---------------------------------------------------------------- unit records (no solver)

def unit():
    out = {"dap": {}, "bearing": {}, "shortening": {}}
    # ---- dap
    u = out["dap"]
    u["fields"] = clean(dap.FIELDS)
    u["defaults"] = clean(dap.DEFAULTS)
    dicts = [None, {}, {"bars": None, "nu_vu": None, "start": None},
             {"start": {"dapped": True, "height_in": 12.0, "length_in": 6.0}, "end": {"dapped": False},
              "bars": {"As": {"size": "#6", "qty": 2, "legs": 2}, "Av": {"size": "#4", "qty": 3}},
              "load_eccentricity_in": 1.5, "design": "auto"},
             {"eriksson": True}, {"eriksson": True, "design": "provided", "webs": 3, "vu_kip": 12.5, "nu_kip": 2},
             {"bars": {"As": {"size": "#2"}}}, {"bars": {"Ah": {"qty": -1}}}, {"bars": {"Ah": {"legs": 0}}},
             {"design": "other"}, {"start": {"height_in": "13.5", "dapped": 1}, "mu": 1.0, "thin_webbed": True}]
    u["from_dict"] = [{"in": d, "to_dict": call(lambda d=d: dap.to_dict(dap.from_dict(d)))} for d in dicts]
    u["mue_cap"] = [[mu, lam, dap.mue_cap(mu, lam)] for mu, lam in
                    ((1.4, 1.0), (1.0, 1.0), (1.2, 1.0), (1.4, 0.85), (1.19, 0.85), (0.8, 1.0), (2.0, 0.75))]
    u["hook_ldh"] = [[db, fy, fc, lam, dap.hook_ldh(db, fy, fc, lam)] for db, fy, fc, lam in
                     ((0.625, 60000, 5000, 1.0), (1.0, 60000, 6000, 0.85), (0.25, 40000, 8000, 1.0))]
    u["straight_ld"] = [[db, fy, fc, lam, dap.straight_ld(db, fy, fc, lam)] for db, fy, fc, lam in
                        ((0.0, 60000, 5000, 1.0), (0.625, 60000, 5000, 1.0), (0.75, 60000, 5000, 0.75),
                         (0.875, 60000, 5000, 1.0), (1.128, 60000, 6000, 1.0), (1.41, 75000, 5000, 1.0))]
    u["shear_friction_limit"] = [[fc, lam, A, dap.shear_friction_limit(fc, lam, A)] for fc, lam, A in
                                 ((5000, 1.0, 100.0), (8000, 1.0, 50.0), (5000, 0.85, 80.0), (3000, 1.0, 10.0))]
    designs = []
    geos = [(32.0, 2.0, 30.0, 7.75, 5.75), (34.0, 0.0, 34.0, 12.0, 12.0)]
    variants = [
        ({}, 25000.0, 5000.0, 0.0),
        ({"design": "auto", "eriksson": True}, 25000.0, 5000.0, 0.0),
        ({"design": "auto", "eriksson": True, "thin_webbed": True, "bar_diameter_in": 0.75, "ash_cover_in": 1.0},
         40000.0, 6000.0, 0.0),
        ({"load_eccentricity_in": 0.0}, 25000.0, 5000.0, 0.0),
        ({"load_eccentricity_in": 1.0}, 25000.0, 5000.0, 3.0),
        ({}, 25000.0, 5000.0, 10.0),            # support beyond the dap
        ({}, -5000.0, 0.0, 0.0), ({}, 0.0, 0.0, 0.0),
        ({"mu": 1.0, "bars": {"Av": {"qty": 0}}}, 90000.0, 18000.0, 2.0),
        ({"start": {"deck_held_back": True}, "plate_thickness_in": 0.75}, 15000.0, 3000.0, 1.0),
    ]
    for geo in geos:
        for d, Vu, Nu, sup in variants:
            dd = copy.deepcopy(d)
            dd.setdefault("start", {}).setdefault("dapped", True)
            o = dap.from_dict(dd)
            for fc, fy, lam in ((5000.0, 60000.0, 1.0), (6000.0, 60000.0, 0.85)):
                r = call(dap.design_end, o.start, o, Vu, Nu, geo, fc, fy, lam, sup)
                rec = {"opts": dd, "Vu": Vu, "Nu": Nu, "geo": list(geo), "fc": fc, "fy": fy, "lam": lam,
                       "support": sup, "out": r}
                if "error" not in r:
                    run_out = {"webs": 2, "ends": {"start": dap.design_end(o.start, o, Vu, Nu, geo, fc, fy, lam, sup)},
                               "warnings": ["w1"], "eriksson": o.eriksson, "design": o.design, "ok": True,
                               "no_shear_zones": [(-1e-9, 50.0)] if o.thin_webbed else []}
                    rec["checks"] = [row_dict(x) for x in dap.checks(run_out)]
                    rec["report"] = dap.report(run_out)
                designs.append(clean(rec))
    u["design_end"] = designs
    # ---- bearing
    u = out["bearing"]
    u["fields"] = clean(bearing.FIELDS)
    bdicts = [None, {}, {"start": {"length_in": 4.0}, "end": None, "bearing_points": 0, "concrete_type": "sand-lightweight",
                         "fy_ksi": 75, "override_cr": True, "cr": 0.8},
              {"concrete_type": "foam"}, {"start": {"length_in": None}}]
    u["from_dict"] = [{"in": d, "to_dict": call(lambda d=d: bearing.to_dict(bearing.from_dict(d)))} for d in bdicts]
    brecs = []
    for d in ({}, {"a1_a2": 0.5, "nu_vu": 0.3, "concrete_type": "all-lightweight"},
              {"override_cr": True, "cr": 0.7, "start": {"length_in": 3.0, "width_in": 8.0}},
              {"start": {"length_in": 0.0}}, {"a1_a2": 0.0}):
        o = bearing.from_dict(d)
        for Vu, VuSus, Vs in ((30000.0, 20000.0, 22000.0), (180000.0, 90000.0, 120000.0), (0.0, 0.0, 0.0),
                              (-2000.0, -1000.0, -900.0)):
            for fc, b, h in ((5000.0, 12.0, 34.0), (8000.0, 5.0, 20.0)):
                brecs.append(clean({"opts": d, "Vu": Vu, "VuSus": VuSus, "Vs": Vs, "fc": fc, "b": b, "h": h,
                                    "out": call(bearing.design, o, o.start, Vu, VuSus, Vs, fc, b, h, "1.2D + 1.6L")}))
    u["design"] = brecs
    # checks / report on synthetic run outputs
    synth = []
    o = bearing.from_dict({})
    for vus in ((30000.0, 60000.0), (180000.0, 50000.0), (400000.0, 10.0)):
        run_out = {"b": 12.0, "h": 34.0, "bearing_points": 2}
        for side, V in zip(("start", "end"), vus):
            rows = [bearing.design(o, o.start, V * f, V * f * 0.6, V * f * 0.7, 5000.0, 12.0, 34.0, lab)
                    for f, lab in ((1.0, "1.2D + 1.6L"), (0.9, "1.4D"),
                                   (0.5, "0.9D + 1.0W (suction) and a very long label beyond 34"))]
            gov = max(rows, key=lambda r: (r["utilization"], r["As"]))
            run_out[side] = {"rows": rows, "governing": gov, "b": 12.0, "h": 34.0,
                             "As_max": max(r["As"] for r in rows), "Ash_max": max(r["Ash"] for r in rows),
                             "Vu_max": max(r["Vu"] for r in rows)}
        synth.append(clean({"out": run_out, "checks": [row_dict(x) for x in bearing.checks(run_out)],
                            "report": bearing.report(run_out)}))
    u["checks"] = synth
    # ---- shortening
    u = out["shortening"]
    u["fields"] = clean(shortening.FIELDS)
    sdicts = [None, {}, {"time_days": "", "humidity_pct": None}, {"time_days": 30, "humidity_pct": 55.5,
                                                                 "ultimate_creep": 2.0, "ultimate_shrinkage_ue": 600}]
    u["from_dict"] = [{"in": d, "to_dict": call(lambda d=d: shortening.to_dict(shortening.from_dict(d)))}
                      for d in sdicts]
    u["factors"] = [[H, shortening.creep_rh(H), shortening.shrink_rh(H)] for H in (20, 40, 41, 70, 80, 85, 100)]
    u["vs_factors"] = [[vs, shortening.creep_vs(vs), shortening.shrink_vs(vs)] for vs in (0.0, 1.5, 2.3, 7.0, 9.5)]
    sout = {"time_days": 30.0, "humidity": 70.0, "vs": 1.85, "elastic": 0.123456, "creep_coefficient": 0.8,
            "creep": 0.0987, "shrinkage": 0.1, "axial": 0.32, "end_rotation": 0.0012, "flexure_top": -0.05,
            "flexure_bottom": 0.07, "total_top": 0.27, "total_centroid": 0.32, "total_bottom": 0.39}
    u["checks"] = [{"out": sout, "checks": [row_dict(x) for x in shortening.checks(sout)],
                    "report": shortening.report(sout)}]
    return out


# ---------------------------------------------------------------- whole runs

def run_case(dt, name):
    from dt_solver.solver import DoubleTeeSolver
    rec = {"name": name}
    try:
        rec["to_dict"] = clean(checks.to_dict(dt))
        res = DoubleTeeSolver(dt).run()
        rec["extras"] = clean(res.get("extras", {}))
        rec["rows"] = clean([row_dict(r) for r in checks.check_rows(res)])
        rec["report"] = checks.report_lines(res)
    except Exception as e:
        rec["error"] = f"{type(e).__name__}: {e}"
    return rec


VARIANTS = [   # (variant name, case, extras overrides as JSON {module: dict or None to remove})
    ("dap provided", "DT 50ft 750", {"dap": {"start": {"dapped": True, "height_in": 14.0, "length_in": 8.0},
                                            "end": {"dapped": False}}}),
    ("dap single tee", "Single tee 50ft", {"dap": {"start": {"dapped": True}, "end": {"dapped": True}}}),
    ("dap single tee eriksson", "Single tee 50ft",
     {"dap": {"start": {"dapped": True}, "end": {"dapped": True}, "eriksson": True}}),
    ("dap hollow core", "T-Hollow Core Slab", {"dap": {}}),
    ("dap thin modify", "DT 50ft 750", {"dap": {"start": {"dapped": True}, "end": {"dapped": True, "height_in": 16.0},
                                               "thin_webbed": True, "modify_concrete_extents": True,
                                               "bars": {"Av": {"qty": 2}}}}),
    ("dap inverted tee json", "T-Inverted T", {"dap": {"start": {"dapped": True, "height_in": 16.0},
                                                      "end": {"dapped": False}, "load_eccentricity_in": 2.0}}),
    ("dap validation", "DT 50ft 750", {"dap": {"start": {"dapped": True, "height_in": 30.0}, "end": {"dapped": False}}}),
    ("bearing json", "DT 50ft 750", {"bearing": {"start": {"length_in": 4.0, "width_in": 5.0}, "bearing_points": 2,
                                                "a1_a2": 0.5, "concrete_type": "sand-lightweight"}}),
    ("shortening json", "DT 50ft 750", {"shortening": {"time_days": 45, "humidity_pct": 50}}),
    ("shortening on spandrel", "T-Spandrel", {"shortening": {}}),
]


def cases():
    from dt_solver.ebf_import import load_ebf
    out = []
    for p in sorted(glob.glob(os.path.join(CASES, "*.ebf"))):
        name = os.path.splitext(os.path.basename(p))[0]
        dt = load_ebf(p)
        out.append(run_case(dt, name))
        print(name, "error" in out[-1])
    for vname, case, ov in VARIANTS:
        dt = load_ebf(os.path.join(CASES, case + ".ebf"))
        rec = None
        for k, v in ov.items():
            dt.extras.pop(k, None)
            if v is not None:
                try:
                    dt.extras[k] = checks.module(k).from_dict(v)
                except Exception as e:
                    rec = {"name": vname, "error": f"{type(e).__name__}: {e}"}
        rec = rec or run_case(dt, vname)
        rec["case"], rec["extras_in"] = case, ov
        out.append(rec)
        print(vname, rec.get("error"))
    return out


def main():
    with open(os.path.join(HERE, "checks_unit.json"), "w", encoding="utf-8") as f:
        json.dump(unit(), f, indent=1, allow_nan=False)
    with open(os.path.join(HERE, "checks_cases.json"), "w", encoding="utf-8") as f:
        json.dump(cases(), f, indent=1, allow_nan=False)


if __name__ == "__main__":
    main()
