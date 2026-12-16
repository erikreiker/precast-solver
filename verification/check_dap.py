"""Compare dt_solver.checks.dap with Eriksson Beam's dapped-end results (reference\\<case>.dap.json).

    python verification\\check_dap.py "verification\\cases\\DT 50ft dapped.ebf"

verify_all.py calls compare(ebf_path, ref_path) for every case with a .dap.json reference.
"""
import json
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, ROOT)

REL = 1e-4      # computed quantities: Eriksson's own numbers to 0.01 %
UTIL_ABS = 0.006  # Eriksson rounds its utilizations to 2 decimals

# (label, ours key, function of Eriksson's record, scale on ours to Eriksson's units)
ROWS = [
    ("Vu (lb)", "Vu", lambda e: e["Loads"]["Vu"], 1.0),
    ("Nu (lb)", "Nu", lambda e: e["Loads"]["Nu"], 1.0),
    ("nib h (in)", "h", lambda e: e["ConcreteExtents"]["h"], 1.0),
    ("d (in)", "d", lambda e: e["Reinforcement"]["ds"], 1.0),
    ("bn (in)", "bn", lambda e: e["ConcreteExtents"]["bn"], 1.0),
    ("mu", "mu", lambda e: e["Materials"]["Mu"], 1.0),
    ("mu_e", "mue", lambda e: e["Materials"]["Mue"], 1.0),
    ("fc (psi)", "fc", lambda e: e["Materials"]["fc"], 1.0),
    ("fy (psi)", "fy", lambda e: e["Materials"]["fy"], 1.0),
    ("An req (in2)", "An", lambda e: e["Reinforcement"]["An"]["AsReq"], 1.0),
    ("As flexure req (in2)", "As_flexure", lambda e: e["Reinforcement"]["As_Flexure"]["AsReq"], 1.0),
    ("As shear req (in2)", "As_shear", lambda e: e["Reinforcement"]["As_Shear"]["AsReq"], 1.0),
    ("Ah req (in2)", "Ah_req", lambda e: e["Reinforcement"]["Ah"]["AsReq"], 1.0),
    ("Ash req (in2)", "Ash_req", lambda e: e["Reinforcement"]["Ash"]["AsReq"], 1.0),
    ("Av req (in2)", "Av_req", lambda e: e["Reinforcement"]["Av"]["AsReq"], 1.0),
    ("phiVn (kip)", "phiVn", lambda e: e["Loads"]["PhiVn"], 1e-3),
    ("phiVn thin-web limit (kip)", "phiVn_limit", lambda e: e["Loads"]["PhiVnLimit"], 1e-3),
    ("As provided (in2)", "As_prov", lambda e: e["Reinforcement"]["As_Shear"]["AsProv"], 1.0),
    ("Ah provided (in2)", "Ah_prov", lambda e: e["Reinforcement"]["Ah"]["AsProv"], 1.0),
    ("Ash provided (in2)", "Ash_prov", lambda e: e["Reinforcement"]["Ash"]["AsProv"], 1.0),
    ("Av provided (in2)", "Av_prov", lambda e: e["Reinforcement"]["Av"]["AsProv"], 1.0),
    ("As crack location (in)", "As_crack_location", lambda e: e["Reinforcement"]["AsCrackLocation"], 1.0),
    ("Ash crack location (in)", "Ash_crack_location", lambda e: e["Reinforcement"]["AshCrackLocation"], 1.0),
    ("As development (in)", "ld_As", lambda e: e["Reinforcement"]["AsDevelLength"], 1.0),
    ("Ah development (in)", "ldh_Ah", lambda e: e["Reinforcement"]["AhDevelLength"], 1.0),
    ("Ash development (in)", "ldh_Ash", lambda e: e["Reinforcement"]["AshDevelLength"], 1.0),
]
UTILS = [("As utilization", "util_As", "AsUtilization"), ("Ah utilization", "util_Ah", "AhUtilization"),
         ("Ash utilization", "util_Ash", "AshUtilization"), ("Av utilization", "util_Av", "AvUtilization"),
         ("shear utilization", "util_shear", "ShearUtilization")]


def compare(ebf_path, ref_path):
    from dt_solver.ebf_import import load_ebf
    from dt_solver.solver import DoubleTeeSolver
    ref = json.load(open(ref_path, encoding="utf-8"))
    dt = load_ebf(ebf_path)
    res = DoubleTeeSolver(dt).run()
    ours = res.get("extras", {}).get("dap", {"ends": {}})["ends"]
    rows = []
    for side, eside in (("start", "left"), ("end", "right")):
        e = ref.get(eside)
        o = ours.get(side)
        if (e is None) != (o is None):
            rows.append((f"{side}: dapped", o is not None, e is not None, False, "dapped ends differ"))
            continue
        if e is None:
            continue
        for label, key, f, scale in ROWS:
            a, b = o[key] * scale, f(e)
            ok = abs(a - b) <= REL * max(abs(b), 1e-3) + 1e-9
            rows.append((f"{side}: {label}", a, b, ok, ""))
        for label, key, ekey in UTILS:
            a, b = o[key], e["Results"][ekey]
            rows.append((f"{side}: {label}", a, b, abs(a - b) <= UTIL_ABS, "Eriksson rounds to 0.01"))
    return rows


def main():
    for f in sys.argv[1:]:
        name = os.path.splitext(os.path.basename(f))[0]
        ref = os.path.join(ROOT, "verification", "reference", name + ".dap.json")
        rows = compare(f, ref)
        bad = [r for r in rows if not r[3]]
        print(f"## {name}: {len(rows) - len(bad)}/{len(rows)} ok")
        for label, a, b, ok, note in rows:
            if not ok or "-v" in sys.argv:
                print(f"  {'ok  ' if ok else 'FAIL'} {label}: ours {a} eriksson {b} {note}")


if __name__ == "__main__":
    main()
