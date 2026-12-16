"""Save Eriksson Beam's dapped-end results (PCI 5.6) of .ebf cases as JSON (32-bit venv).

    .venv32\\Scripts\\python.exe verification\\extract_dap.py "verification\\cases\\DT 50ft dapped.ebf" [...]

writes verification\\reference\\<case>.dap.json: the dap inputs of the file and, per dapped end
("left" = member start, "right" = member end), every value Eriksson reports in
Results.InPlace.LeftDap / RightDap (concrete extents, loads, materials, reinforcement with the
auto-designed bars, utilizations).
"""
import argparse
import json
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, ROOT)

BARS = ("Ah", "An", "As_Flexure", "As_Shear", "Ash", "Av")


def _num(v):
    if isinstance(v, bool):
        return v
    if isinstance(v, (int, float)):
        return float(v)
    return str(v)


def _fields(obj, names):
    out = {}
    t = obj.GetType()
    for n in names:
        m = t.GetProperty(n) or t.GetField(n)
        if m is not None:
            out[n] = _num(m.GetValue(obj))
    return out


def dap_record(d):
    """Plain dict of one Eriksson Connect.Dap result object."""
    if d is None:
        return None
    ce, ld, mt, r, rs = d.ConcreteExtents, d.Loads, d.Materials, d.Reinforcement, d.Results
    rec = {
        "ProgramOperation": str(d.ProgramOperation),
        "ReinforcementScheme": str(d.ReinforcementScheme),
        "ConcreteExtents": _fields(ce, ("bn", "BottomLegWidth", "Cover", "DeckThickness", "h", "HangerSteelCover",
                                        "HoldDeckBack", "PlateThickness", "RecessHeight", "RecessLength",
                                        "SectionHeight", "ThinStemmedMember", "TopLegWidth")),
        "Loads": _fields(ld, ("eccentricity", "Nu", "PhiVn", "PhiVnLimit", "Vu")),
        "Materials": _fields(mt, ("fc", "fy", "lambda", "Mu", "Mue", "phi", "UseMuForMue")),
        "Reinforcement": _fields(r, ("AhDevelLength", "AsDevelLength", "AshDevelLength", "AssumedBarDiameter",
                                     "ds", "AsCrackLocation", "AshCrackLocation", "NumberOfAhLegs")),
        "Results": _fields(rs, ("AhUtilization", "AshUtilization", "AsUtilization", "AvUtilization",
                                "ShearUtilization")),
    }
    for b in BARS:
        bm = getattr(r, b)
        rec["Reinforcement"][b] = {"AsReq": float(bm.AsReq), "AsProv": float(bm.AsProv), "Bar": str(bm.Bar),
                                   "Quantity": int(bm.Quantity), "Pass": bool(bm.Pass),
                                   "Utilization": float(bm.Utilization)}
    return rec


def dap_inputs(p):
    d = p.StructuralModel.Dap
    out = _fields(d, ("AssumedBarDiameter", "AshCover", "LoadEccentricity", "NuVu", "ThinWebbedMember",
                      "ModifyConcreteExtents", "Dapped"))
    for k in ("StartDap", "EndDap"):
        out[k] = _fields(getattr(d, k), ("DapEnd", "DeckHeldback", "Height", "Length"))
    return out


def analyse(p):
    import System.ComponentModel
    from Eriksson.Core.Project import Stages
    p.InitializeAnalysisWorker(None)
    p.AnalysisWorker_DoWork(p, System.ComponentModel.DoWorkEventArgs(Stages.Inplace))
    ip = p.Results.InPlace
    msgs = []
    for m in ip.AnalysisMessages:
        if m.MessageText not in msgs:
            msgs.append(m.MessageText)
    return {"inputs": dap_inputs(p), "left": dap_record(ip.LeftDap), "right": dap_record(ip.RightDap),
            "messages": msgs}


def extract(path):
    from eriksson_beam import Beam
    b = Beam.open(path)
    data = analyse(b.project)
    data["file"] = os.path.abspath(path)
    return data


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("files", nargs="+")
    ap.add_argument("--out", default=os.path.join(ROOT, "verification", "reference"))
    a = ap.parse_args()
    os.makedirs(a.out, exist_ok=True)
    for f in a.files:
        data = extract(f)
        dst = os.path.join(a.out, os.path.splitext(os.path.basename(f))[0] + ".dap.json")
        with open(dst, "w", encoding="utf-8") as fh:
            json.dump(data, fh, indent=1)
        print("wrote", dst)


if __name__ == "__main__":
    main()
