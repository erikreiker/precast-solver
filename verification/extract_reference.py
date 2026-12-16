"""Run Eriksson Beam (the installed demo) on .ebf files and save its point-by-point results as JSON.

These JSON files are the reference the independent solver (dt_solver) is checked against.
Needs the 32-bit venv:  .venv32\\Scripts\\python.exe verification\\extract_reference.py file.ebf [...] --out verification\\reference
"""
import argparse
import json
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))

SKIP = {"Equals", "Finalize", "GetHashCode", "GetType", "MemberwiseClone", "Overloads", "ReferenceEquals",
        "ToString", "Next", "Previous", "PropertyChanged", "Section", "Strands", "LoadCombination", "Bars",
        "Options", "BoundingBox", "Centroid", "TransverseReinforcement", "Messages"}


def flatten(o, prefix, out, depth=0, maxd=6, seen=None):
    import System
    seen = set() if seen is None else seen
    if o is None or depth > maxd:
        return
    if isinstance(o, bool):
        out[prefix] = o; return
    if isinstance(o, (int, float)):
        out[prefix] = float(o); return
    if isinstance(o, str):
        out[prefix] = o; return
    try:
        t = o.GetType()
        if t.IsEnum:
            out[prefix] = str(o); return
        if t.IsPrimitive:
            out[prefix] = float(o) if not isinstance(o, bool) else o; return
    except Exception:
        return
    k = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o)
    if k in seen:
        return
    seen.add(k)
    if isinstance(o, System.Collections.IEnumerable):
        for i, it in enumerate(o):
            if i >= 12:
                break
            flatten(it, f"{prefix}[{i}]", out, depth + 1, maxd, seen)
        return
    for name in dir(o):
        if name.startswith("_") or name in SKIP or name[:4] in ("get_", "set_", "add_") or name.startswith("remove_"):
            continue
        try:
            v = getattr(o, name)
        except Exception:
            continue
        if type(v).__name__ in ("MethodBinding", "method", "builtin_function_or_method", "MethodObject"):
            continue
        flatten(v, f"{prefix}.{name}" if prefix else name, out, depth + 1, maxd, seen)


def point_record(pt, aci_fn, with_sections):
    rec = {"x": float(pt.Location)}
    a = pt.Analysis
    rec["Mz"] = float(a.Moments.Z)
    rec["Vy"] = float(a.Forces.Y)
    rec["Px"] = float(a.Forces.X)
    try:
        rec["Mx"] = float(a.Moments.X)   # torsion
    except Exception:
        pass
    r = pt.Reinforcement
    for name in ("Aps", "Fse", "PrestressForce", "PrestressStress", "Mzi", "DeltaFps", "Fps", "Av"):
        try:
            rec["reinf." + name] = float(getattr(r, name))
        except Exception:
            pass
    try:
        lp = r.LossParameters
        rec["reinf.PercentLoss"] = float(lp.PercentLoss)
    except Exception:
        pass
    try:
        params = aci_fn(pt)
    except Exception as e:  # not every stage has code parameters
        rec["aci_error"] = str(e)
        return rec
    flat = {}
    flatten(params, "", flat)
    for k, v in flat.items():
        if not with_sections and k.startswith("SectionProperties"):
            continue
        if k.startswith("Service.Deflections") and any(s in k for s in ("deltaX", "deltaZ", "thetaY", "deltaR")):
            continue
        rec[k] = v
    return rec


def combo_label(points):
    try:
        lc = points[0].LoadCombination
        return str(lc.Label) if lc is not None else ""
    except Exception:
        return ""


def stage_records(stage, aci_fn):
    out = {}
    if stage is None:
        return out
    for kind in ("ServiceResults", "StrengthResults"):
        groups = getattr(stage, kind, None)
        if groups is None:
            continue
        combos = []
        first = True
        for g in groups:
            pts = list(g) if hasattr(g, "__iter__") else [g]
            # some stages give a flat list of points instead of combos
            if pts and not hasattr(pts[0], "Analysis"):
                continue
            combos.append({"label": combo_label(pts),
                           "points": [point_record(p, aci_fn, first and i == 0) for i, p in enumerate(pts)]})
            first = False
        if combos and hasattr(groups, "__iter__") and not combos[0]["points"]:
            continue
        out[kind] = combos
    msgs = []
    try:
        for m in stage.AnalysisMessages:
            if m.MessageText not in msgs:
                msgs.append(m.MessageText)
    except Exception:
        pass
    out["messages"] = msgs
    return out


def flat_stage(stage, kind):
    """Stripping/Transfer strength lists are [combo][point]; in-place strength is [point] per combo."""
    return stage


def extract(path):
    from eriksson_beam import Beam

    beam = Beam.open(path)
    from Eriksson.Compliance.ACI318 import ACI318_2014
    import System.ComponentModel
    from Eriksson.Core.Project import Stages

    p = beam.project
    p.InitializeAnalysisWorker(None)
    p.AnalysisWorker_DoWork(p, System.ComponentModel.DoWorkEventArgs(Stages.Inplace))
    aci = ACI318_2014.GetACI318Parameters
    res = {"file": os.path.abspath(path), "stages": {}}
    for name in ("Transfer", "Stripping", "Transportation", "Erection", "Construction", "InPlace"):
        st = getattr(p.Results, name, None)
        try:
            res["stages"][name] = stage_records(st, aci)
        except Exception as e:
            res["stages"][name] = {"error": str(e)}
    # in-place load-case results (unfactored), for moments/shears per case
    ip = p.Results.InPlace
    cases = {}
    for name in ("SelfWeightUnshoredResults", "DeadToppingUnshoredResults", "DeadCompositeResults",
                 "DeadNonCompositeUnshoredResults", "LiveLoadResults"):
        lst = getattr(ip, name, None)
        if lst is None:
            continue
        pts = []
        for pt in lst:
            try:
                pts.append({"x": float(pt.Location), "Mz": float(pt.Analysis.Moments.Z), "Vy": float(pt.Analysis.Forces.Y)})
            except Exception:
                pass
        cases[name] = pts
    res["load_cases"] = cases
    from eriksson_beam.results import Results
    res["summary"] = Results.from_project(p).as_dict()
    return res


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("files", nargs="+")
    ap.add_argument("--out", default=os.path.join(os.path.dirname(os.path.abspath(__file__)), "reference"))
    a = ap.parse_args()
    os.makedirs(a.out, exist_ok=True)
    for f in a.files:
        data = extract(f)
        dst = os.path.join(a.out, os.path.splitext(os.path.basename(f))[0] + ".json")
        with open(dst, "w", encoding="utf-8") as fh:
            json.dump(data, fh, indent=1)
        print("wrote", dst)


if __name__ == "__main__":
    main()
