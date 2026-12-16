"""Save Eriksson Beam's volume-change shortening (Results.Construction.Shortening, the values of its
deflection summary) as JSON, with the construction-stage prestress along the member that it is built on.

    .venv32\\Scripts\\python.exe verification\\extract_shortening.py [case.ebf ...] [--print]
    (no files: every verification\\cases\\*.ebf)

Writes reference\\<case>.shortening.json:
    {"inputs": {"Humidity", "TimeAtLoading", "Length"},
     "results": {"Axial", "TopCurvature", "BottomCurvature", "TopTotal", "CentroidTotal", "BottomTotal"},
     "construction": [{"x": x/L, "P": lb, "A", "I", "yb": transformed precast section, "Mzi": P (yb,gross - ycg)}]}
"""
import argparse
import glob
import json
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, ROOT)

RESULTS = ("Axial", "TopCurvature", "BottomCurvature", "TopTotal", "CentroidTotal", "BottomTotal")


def extract(path):
    from eriksson_beam import Beam
    b = Beam.open(path)
    b.analyse()
    p = b.project
    con = p.Results.Construction
    s = con.Shortening
    rows = []
    for q in list(list(con.ServiceResults)[0]):
        r, sp = q.Reinforcement, q.Section.SectionProperties
        rows.append({"x": float(q.Location), "P": -float(r.PrestressForce), "Mzi": float(r.Mzi), "A": float(sp.Area),
                     "I": float(sp.Izz), "yb": float(sp.Cyb)})
    lp = p.DesignCriteria.LossParameters
    return {"file": os.path.abspath(path),
            "inputs": {"Humidity": float(lp.Humidity), "TimeAtLoading": float(lp.TimeAtLoading),
                       "Length": float(p.ConcreteExtents.Length)},
            "results": {k: float(getattr(s, k)) for k in RESULTS},
            "construction": rows}


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("files", nargs="*")
    ap.add_argument("--out", default=os.path.join(ROOT, "verification", "reference"))
    ap.add_argument("--print", action="store_true", help="print instead of writing")
    a = ap.parse_args()
    files = a.files or sorted(glob.glob(os.path.join(ROOT, "verification", "cases", "*.ebf")))
    for f in files:
        try:
            data = extract(f)
        except Exception as e:  # noqa: BLE001
            print("skip", f, type(e).__name__, str(e)[:120])
            continue
        if a.print:
            print(json.dumps(data["results"], indent=1))
            continue
        dst = os.path.join(a.out, os.path.splitext(os.path.basename(f))[0] + ".shortening.json")
        with open(dst, "w", encoding="utf-8") as fh:
            json.dump(data, fh, indent=1)
        print("wrote", dst)


if __name__ == "__main__":
    main()
