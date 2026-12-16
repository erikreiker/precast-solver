"""Compare dt_solver.checks.bearing with Eriksson's bearing results (reference\\<case>.bearing.json,
written by extract_bearing.py).

    python verification\\check_bearing.py ["<case.ebf>" ...]

compare(ebf_path, ref_path) -> [(label, ours, eriksson, ok, note)]: one row per quantity, the worst
relative difference over both ends and every strength combination (shown at that row).
"""
import glob
import json
import math
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, ROOT)

# ours key, Eriksson key, label, tolerance (relative), absolute floor
QUANT = [
    ("Vu", "Vu", "Vu (lb)", 0.002, 5.0),
    ("VuSus", "VuSus", "Vu sustained (lb)", 0.002, 5.0),
    ("Vs", "Vs", "service reaction (lb)", 0.002, 5.0),
    ("Nu", "Nu", "Nu (lb)", 0.002, 5.0),
    ("A1", "A1", "A1 (in2)", 1e-6, 1e-6),
    ("A2", "A2", "A2 (in2)", 1e-6, 1e-6),
    ("Cr", "Cr", "Cr", 0.001, 1e-4),
    ("phiBn", "PhiVn", "phiBn (lb)", 0.002, 5.0),
    ("eriksson_utilization", "Utilization", "Utilization", 0.002, 1e-3),
    ("Acr_vf", "AcrAvf", "Acr vertical crack (in2)", 0.001, 0.01),
    ("Acr_sh", "AcrAsh", "Acr horizontal crack (in2)", 0.001, 0.01),
    ("mu_e", "MueAvf", "mu_e (Avf)", 0.001, 1e-3),
    ("mu_e", "MueAsh", "mu_e (Ash)", 0.001, 1e-3),
    ("Avf", "Avf", "Avf (in2)", 0.002, 1e-4),
    ("An", "An", "An (in2)", 0.002, 1e-4),
    ("Ash", "Ash", "Ash (in2)", 0.002, 1e-4),
    ("ld", "ld", "ld (in)", 1e-6, 1e-6),
    ("fy", "Fy", "fy (psi)", 1e-9, 1e-6),
    ("fc", "Fc", "f'c (psi)", 1e-9, 1e-6),
    ("reinforcement_required", "ReinforcementRequired", "reinforcement required", None, None),
    ("confinement_required", "ConfinementSteelRequired", "confinement required", None, None),
]


def _pair(ours, theirs):
    """Eriksson's combination labels drop '(suction)' and reorder the terms: pair rows by forces."""
    out = []
    for r in theirs:
        out.append(min(ours, key=lambda o: abs(o["Vu"] - r["Vu"]) + abs(o["VuSus"] - r["VuSus"]) + abs(o["Vs"] - r["Vs"])))
    return out


def compare(ebf_path, ref_path):
    from dt_solver.ebf_import import load_ebf
    from dt_solver.solver import DoubleTeeSolver
    ref = json.load(open(ref_path, encoding="utf-8"))
    dt = load_ebf(ebf_path)
    s = DoubleTeeSolver(dt)
    res = s.run()
    out = res.get("extras", {}).get("bearing")
    if out is None:
        return [("bearing results", "none", "present", False, "dt_solver did not run the bearing check")]
    rows = []
    pairs = []
    for side, key in (("start", "left"), ("end", "right")):
        theirs = ref.get(key) or []
        if not theirs:
            continue
        if len(theirs) != len(out[side]["rows"]):
            rows.append((f"{side} combinations", len(out[side]["rows"]), len(theirs), False, "count differs"))
        pairs += [(side, o, t) for o, t in zip(_pair(out[side]["rows"], theirs), theirs)]
    if not pairs:
        return [("bearing results", "present", "none", False, "no Eriksson bearing results in the reference")]
    for ok_key, ek, label, rel, ab in QUANT:
        if rel is None:
            bad = [(sd, o, t) for sd, o, t in pairs if bool(o[ok_key]) != bool(t.get(ek))]
            sd, o, t = bad[0] if bad else pairs[0]
            rows.append((label, str(bool(o[ok_key])), str(bool(t.get(ek))), not bad,
                         f"{len(bad)} of {len(pairs)} rows differ ({sd} {o['label']})" if bad else ""))
            continue
        worst, at = -1.0, None
        for sd, o, t in pairs:
            a, e = o[ok_key], t.get(ek)
            if e is None or a is None or not math.isfinite(a):
                continue
            d = abs(a - e) / max(abs(e), ab / rel if rel else 1.0)
            if d > worst:
                worst, at = d, (sd, o, t)
        if at is None:
            continue
        sd, o, t = at
        ok = abs(o[ok_key] - t[ek]) <= max(ab, rel * abs(t[ek]))
        rows.append((label, float(o[ok_key]), float(t[ek]), ok, f"worst: {sd}, {o['label']}"))
    return rows


def main(files):
    files = files or sorted(glob.glob(os.path.join(ROOT, "verification", "cases", "*.ebf")))
    nfail = 0
    for f in files:
        name = os.path.splitext(os.path.basename(f))[0]
        rp = os.path.join(ROOT, "verification", "reference", name + ".bearing.json")
        if not os.path.exists(rp):
            continue
        bad = [r for r in compare(f, rp) if not r[3]]
        nfail += len(bad)
        print(f"{name}: {'ok' if not bad else ''}")
        for label, o, e, ok, note in bad:
            print(f"   FAIL {label}: ours {o}  eriksson {e}  {note}")
    return 1 if nfail else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
