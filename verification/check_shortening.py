"""Compare dt_solver.checks.shortening with Eriksson's volume-change shortening (reference\\<case>.shortening.json,
written by extract_shortening.py).

    python verification\\check_shortening.py ["<case.ebf>" ...]

compare(ebf_path, ref_path) -> [(label, ours, eriksson, ok, note)]

Two sets of rows:
  - dt_solver end to end. Its construction-stage prestress matches Eriksson's (README item 1, Eriksson's
    early relaxation); what is left (<= 0.03 % axial, <= 0.1 % or 0.0002 in on the small flexure terms, a
    difference of two rotations) is the integration of P(x) between the analysis points. Tolerance 0.2 %
    axial / total, flexure 0.5 % or 0.0005 in.
  - "(Eriksson P)": the same formulas evaluated on Eriksson's own construction-stage prestress and section
    properties (saved in the reference), which isolates the shortening method: these match to 1e-6 on
    symmetric sections and 2e-4 on the spandrel (tolerance 5e-4).
"""
import glob
import json
import math
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, ROOT)

QUANT = [  # ours key, Eriksson key, label, relative tol, absolute tol (in)
    ("axial", "Axial", "axial (centroid) shortening (in)", 0.002, 0.0002),
    ("flexure_top", "TopCurvature", "flexure at top (in)", 0.005, 0.0005),
    ("flexure_bottom", "BottomCurvature", "flexure at bottom (in)", 0.005, 0.0005),
    ("total_top", "TopTotal", "total at top (in)", 0.002, 0.0005),
    ("total_bottom", "BottomTotal", "total at bottom (in)", 0.002, 0.0005),
]


def with_eriksson_prestress(solver, ref, opts):
    """The shortening formulas on Eriksson's construction-stage rows (P, A, I, yb at its points)."""
    from dt_solver.checks import shortening as sh
    L, Eci = solver.L, solver.Eci
    beam = solver.beam_for("inplace")
    sw = solver.case_loading("SW")
    fac = sh.manual_factor(solver.c.losses)
    rows = [dict(r, P=r["P"] * fac, Mzi=r["Mzi"] * fac) for r in ref["construction"]]
    xs = [r["x"] * L for r in rows]
    ybg = solver.nc_gross.yb - solver.geom.ymin
    h = solver.H - solver.geom.ymin
    ax = [r["P"] / (r["A"] * Eci) for r in rows]
    # Mzi = -P (yb,gross - ycg)  ->  P (yb,t - ycg) = -Mzi + P (yb,t - yb,gross)
    k = [(-r["Mzi"] + r["P"] * (r["yb"] - ybg) - beam.VM(sw, x)[1]) / (Eci * r["I"]) for r, x in zip(rows, xs)]
    dx = th = 0.0
    for i in range(len(xs) - 1):
        d = xs[i + 1] - xs[i]
        dx += d * (ax[i] + ax[i + 1]) / 2
        th += d * (k[i] + k[i + 1]) / 4
    lo = solver.c.losses
    t = lo.time_erection_hr / 24.0
    H = lo.humidity
    vs = sh.vs_ratio(solver)
    ct = t ** 0.6 / (10 + t ** 0.6) * opts.ultimate_creep * sh.creep_rh(H) * sh.creep_vs(vs)
    shrink = t / (55 + t) * opts.ultimate_shrinkage * sh.shrink_rh(H) * sh.shrink_vs(vs) * L
    axial = dx * (1 + ct) + shrink
    fb, ft = 2 * ybg * math.tan(th), -2 * (h - ybg) * math.tan(th)
    return {"axial": axial, "flexure_top": ft, "flexure_bottom": fb, "total_top": axial + ft, "total_bottom": axial + fb}


def compare(ebf_path, ref_path):
    from dt_solver.ebf_import import load_ebf
    from dt_solver.solver import DoubleTeeSolver
    ref = json.load(open(ref_path, encoding="utf-8"))
    theirs = ref["results"]
    dt = load_ebf(ebf_path)
    s = DoubleTeeSolver(dt)
    res = s.run()
    out = res.get("extras", {}).get("shortening")
    from dt_solver.checks import shortening as _sh
    if not _sh.applies(dt.shape):
        return []   # shortening is matched for double tees only
    if out is None:
        return [("shortening results", "none", "present", False, "dt_solver did not run the shortening check")]
    rows = []
    for ok_key, ek, label, rel, ab in QUANT:
        a, e = float(out[ok_key]), float(theirs[ek])
        rows.append((label, a, e, abs(a - e) <= max(ab, rel * abs(e)), "integration of P(x) between the analysis points"
                     if abs(a - e) > 1e-4 * max(abs(e), 0.01) else ""))
    if ref.get("construction"):
        from dt_solver.checks import shortening as sh
        ex = with_eriksson_prestress(s, ref, dt.extras.get("shortening") or sh.Options())
        for ok_key, ek, label, _, _ in QUANT:
            a, e = ex[ok_key], float(theirs[ek])
            rows.append((label + " (Eriksson P)", a, e, abs(a - e) <= max(5e-4 * abs(e), 2e-6), "same formulas, Eriksson's prestress"))
    return rows


def main(files):
    files = files or sorted(glob.glob(os.path.join(ROOT, "verification", "cases", "*.ebf")))
    nfail = 0
    for f in files:
        name = os.path.splitext(os.path.basename(f))[0]
        rp = os.path.join(ROOT, "verification", "reference", name + ".shortening.json")
        if not os.path.exists(rp):
            continue
        rows = compare(f, rp)
        bad = [r for r in rows if not r[3]]
        nfail += len(bad)
        print(f"{name}: {'ok' if not bad else ''}")
        for label, o, e, ok, note in rows:
            d = (o - e) / e * 100 if isinstance(o, float) and e else 0.0
            print(f"   {'ok  ' if ok else 'FAIL'} {label:48s} ours {o:10.5f}  eriksson {e:10.5f}  ({d:+.2f} %)")
    print("FAILS:", nfail)
    return 1 if nfail else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
