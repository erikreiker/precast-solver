"""Check that model -> JSON -> model reproduces every case's results exactly (GUI save/load relies on it).

    python verification\\roundtrip.py
"""
import glob
import json
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, ROOT)
from dt_solver.ebf_import import load_ebf  # noqa: E402
from dt_solver.json_input import from_dict, to_dict  # noqa: E402
from dt_solver.solver import DoubleTeeSolver  # noqa: E402

KEYS = ("flexure_util", "Mu_max", "phiMn_mid", "Vu_max", "Vs_req_max", "ft_any_psi", "fc_total_psi",
        "defl_live_in", "defl_total_in", "release_camber_in")


def main():
    bad = 0
    for f in sorted(glob.glob(os.path.join(ROOT, "verification", "cases", "*.ebf"))):
        dt = load_ebf(f)
        d = json.loads(json.dumps(to_dict(dt)))
        dt2 = from_dict(d)
        a = DoubleTeeSolver(dt).run()["inplace"].summary
        b = DoubleTeeSolver(dt2).run()["inplace"].summary
        diffs = {k: (a[k], b[k]) for k in KEYS if abs(a[k] - b[k]) > 1e-6 * max(1.0, abs(a[k]))}
        print(("OK  " if not diffs else "DIFF"), os.path.basename(f), diffs or "")
        bad += bool(diffs)
    print("all identical" if not bad else f"{bad} case(s) differ")


if __name__ == "__main__":
    main()
