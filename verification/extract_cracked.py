"""Run Eriksson Beam on .ebf files and save its in-place cracked-section results point by point:
reference/<case>.cracked.json (the main reference JSON keeps SectionProperties at the first point only).

Per service combination and point: x, Mz, Service.DeltaFps and SectionProperties.CompositeCracked
(Area, Cy, Izz, Height: the transformed section Eriksson's cracked analysis ends with; Height above
the composite height when the point is not cracked).
Needs the 32-bit venv:  .venv32\\Scripts\\python.exe verification\\extract_cracked.py file.ebf [...]
"""
import argparse
import json
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))

PROPS = ("Area", "Cy", "Izz", "Height")


def extract(path):
    from eriksson_beam import Beam

    p = Beam.open(path).project          # loads the Eriksson assemblies
    from Eriksson.Compliance.ACI318 import ACI318_2014
    import System.ComponentModel
    from Eriksson.Core.Project import Stages
    p.InitializeAnalysisWorker(None)
    p.AnalysisWorker_DoWork(p, System.ComponentModel.DoWorkEventArgs(Stages.Inplace))
    combos = []
    for g in p.Results.InPlace.ServiceResults:
        pts = []
        for pt in g:
            rec = {"x": float(pt.Location), "Mz": float(pt.Analysis.Moments.Z)}
            prm = ACI318_2014.GetACI318Parameters(pt)
            try:
                rec["Service.DeltaFps"] = float(prm.Service.DeltaFps)
            except Exception:
                pass
            try:
                cc = prm.SectionProperties.CompositeCracked
                for k in PROPS:
                    rec["CompositeCracked." + k] = float(getattr(cc, k))
            except Exception:
                pass
            pts.append(rec)
        combos.append({"points": pts})
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    src = os.path.abspath(path)
    try:
        rel = os.path.relpath(src, root)
        src = src if rel.startswith("..") else rel.replace("\\", "/")
    except ValueError:            # another drive
        pass
    return {"file": src, "combos": combos}


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("files", nargs="+")
    ap.add_argument("--out", default=os.path.join(os.path.dirname(os.path.abspath(__file__)), "reference"))
    a = ap.parse_args()
    os.makedirs(a.out, exist_ok=True)
    for f in a.files:
        data = extract(f)
        dst = os.path.join(a.out, os.path.splitext(os.path.basename(f))[0] + ".cracked.json")
        with open(dst, "w", encoding="utf-8") as fh:
            json.dump(data, fh, indent=0)
        print("wrote", dst)


if __name__ == "__main__":
    main()
