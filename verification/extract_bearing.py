"""Save Eriksson Beam's bearing design (PCI Design Handbook 7th ed. 5.3) as JSON.

    .venv32\\Scripts\\python.exe verification\\extract_bearing.py [case.ebf ...] [--out verification\\reference]
    (no files: every verification\\cases\\*.ebf)

Writes reference\\<case>.bearing.json:
    {"inputs": {...StructuralModel.Bearing...},
     "left": [{"label": "1.4D", "Vu": .., "Nu": .., ...BearingParameters...}, ...], "right": [...]}
"""
import argparse
import glob
import json
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, ROOT)


def plain(o):
    """Public scalar properties of a .NET object as a dict (enums as str)."""
    out = {}
    t = o.GetType()
    for p in t.GetProperties():
        try:
            v = p.GetValue(o)
        except Exception:  # noqa: BLE001
            continue
        if v is None:
            out[p.Name] = None
        elif isinstance(v, bool):
            out[p.Name] = bool(v)
        elif isinstance(v, (int, float)):
            out[p.Name] = float(v)
        elif isinstance(v, str):
            if p.Name not in ("ID", "Label"):
                out[p.Name] = v
        else:
            try:
                if v.GetType().IsEnum:
                    out[p.Name] = str(v)
            except Exception:  # noqa: BLE001
                pass
    return out


def combo_label(key):
    # CombinationResult hides its base class's Label (None) with its own: read them all by reflection
    for prop in key.GetType().GetProperties():
        if prop.Name == "Label":
            try:
                v = prop.GetValue(key)
            except Exception:  # noqa: BLE001
                continue
            if v:
                return str(v)
    return ""


def end_inputs(bp):
    d = plain(bp)
    d["Datum"] = str(bp.Location.Datum)
    d["LocationValue"] = float(bp.Location.Location)
    return d


def extract(path):
    from eriksson_beam import Beam
    b = Beam.open(path)
    import System.ComponentModel
    from Eriksson.Core.Project import Stages
    p = b.project
    br = p.StructuralModel.Bearing
    inputs = plain(br)
    inputs["StartBearing"] = end_inputs(br.StartBearing)
    inputs["EndBearing"] = end_inputs(br.EndBearing)
    inputs["LossConcreteType"] = str(p.DesignCriteria.LossParameters.ConcreteType)
    for _ in range(3):   # the bearing results occasionally come back empty: analyse again
        p.InitializeAnalysisWorker(None)
        p.AnalysisWorker_DoWork(p, System.ComponentModel.DoWorkEventArgs(Stages.Inplace))
        res = p.Results.InPlace.Bearing
        if res is not None and res.LeftBearing is not None and res.LeftBearing.Count > 0:
            break
    out = {"file": os.path.abspath(path), "inputs": inputs}
    for side, attr in (("left", "LeftBearing"), ("right", "RightBearing")):
        rows = []
        d = getattr(res, attr, None) if res is not None else None
        if d is not None:
            for kv in d:
                r = plain(kv.Value)
                for k in ("PausePropertyChanged", "Selected"):
                    r.pop(k, None)
                for k in ("Fc", "S", "Bn", "ConcreteType", "Surface"):   # fields, not properties
                    try:
                        v = getattr(kv.Value, k)
                        r[k] = float(v) if isinstance(v, (int, float)) and not isinstance(v, bool) else str(v)
                    except Exception:  # noqa: BLE001
                        pass
                r["label"] = combo_label(kv.Key)
                rows.append(r)
        out[side] = rows
    # messages about bearing
    try:
        out["messages"] = sorted({str(m.MessageText) for m in p.Results.InPlace.AnalysisMessages
                                  if "bear" in str(m.MessageText).lower()})
    except Exception:  # noqa: BLE001
        out["messages"] = []
    return out


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("files", nargs="*")
    ap.add_argument("--out", default=os.path.join(ROOT, "verification", "reference"))
    ap.add_argument("--print", action="store_true", help="print instead of writing")
    a = ap.parse_args()
    files = a.files or sorted(glob.glob(os.path.join(ROOT, "verification", "cases", "*.ebf")))
    for f in files:
        data = extract(f)
        if a.print:
            print(json.dumps(data, indent=1))
            continue
        dst = os.path.join(a.out, os.path.splitext(os.path.basename(f))[0] + ".bearing.json")
        with open(dst, "w", encoding="utf-8") as fh:
            json.dump(data, fh, indent=1)
        print("wrote", dst)


if __name__ == "__main__":
    main()
