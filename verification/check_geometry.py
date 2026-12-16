"""Section properties, shear sections and strand positions of dt_solver vs Eriksson's own geometry.

    python verification\\check_geometry.py [case names...]   (uses reference\\<case>.geometry.json)
"""
import glob
import json
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, ROOT)
from dt_solver import section as sec  # noqa: E402
from dt_solver.ebf_import import load_ebf  # noqa: E402
from dt_solver.solver import DoubleTeeSolver  # noqa: E402


def check(name):
    g = json.load(open(os.path.join(ROOT, "verification", "reference", name + ".geometry.json")))
    dt = load_ebf(os.path.join(ROOT, "verification", "cases", name + ".ebf"))
    s = DoubleTeeSolver(dt, locations=[0.5])
    rows = []
    gp = s.nc_gross
    ep = g["props"]
    rows += [("precast A", gp.A, ep["Area"]), ("precast yb", gp.yb, ep["Cyb"]), ("precast I", gp.I, ep["Izz"]),
             ("precast H", gp.H, ep["Height"])]
    cp = g.get("composite_props_mid")
    if isinstance(cp, dict):
        sp = s.comp
        u = getattr(sp, "u", None)  # unsymmetric sections carry I_eff in .I; compare the true Izz
        rows += [("composite transformed A", sp.A, cp["Area"]), ("composite yb", sp.yb, cp["Cyb"]),
                 ("composite Izz", u.Izz if u else sp.I, cp["Izz"]), ("composite H", sp.H, cp["Height"])]
    sh = g["GetShearSections"]
    if isinstance(sh, list):
        ours = sum(sec.polygon_terms(p)[0] for p in s.geom.shear)
        rows.append(("shear section area", ours, sum(q["props"]["Area"] for q in sh)))
    theirs = sorted((round(x, 3), round(y, 3)) for x, y in g["strands_mid"])
    ours = sorted((round(q.x, 3), round(q.y, 3)) for q in dt.strands)
    ok_strands = theirs == ours
    print(f"== {name}  ({dt.shape.kind})")
    for label, o, e in rows:
        rel = abs(o - e) / max(abs(e), 1e-9)
        print(f"   {'OK  ' if rel < 1e-3 else 'DIFF'} {label:26s} ours {o:14.4f}  eriksson {e:14.4f}  ({rel * 100:.3f}%)")
    print(f"   {'OK  ' if ok_strands else 'DIFF'} strand positions ({len(ours)} ours / {len(theirs)} eriksson)")
    if not ok_strands:
        print("      ours    ", ours)
        print("      eriksson", theirs)
    return all(abs(o - e) / max(abs(e), 1e-9) < 1e-3 for _, o, e in rows) and ok_strands


def main(names):
    if not names:
        names = [os.path.basename(f)[:-len(".geometry.json")] for f in glob.glob(os.path.join(ROOT, "verification", "reference", "*.geometry.json"))]
    ok = [check(n) for n in sorted(names)]
    print(f"\n{sum(ok)} of {len(ok)} sections match")


if __name__ == "__main__":
    main(sys.argv[1:])
