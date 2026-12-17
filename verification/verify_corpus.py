"""Run dt_solver on a folder of Eriksson cases and tabulate every row against Eriksson Beam.

    python verification\\verify_corpus.py <folder> [--csv rows.csv] [--over rows_over.csv]
                                         [--threshold 0.001] [--jobs 4] [--names "case A" "case B"]

A case is <name>.ebf with its Eriksson reference <name>.json (extract_reference.py format) next to it; the
sibling <name>.cracked.json / .bearing.json / .dap.json / .shortening.json are picked up the way verify_all
picks them up from verification\\reference (a case with only a .dap.json / .bearing.json is run for that
check alone). Every row is produced by verify_all's own code (run_case, extra_checks, the check modules'
compare) and judged by its tolerances (summary_ok, point_status, extra_status), so a folder of suite cases
gives the same ok / KNOWN / FAIL as "python -m dt_solver verify".

On top of verify's status every row gets a relative difference, and the rows over --threshold (default
0.1 %) are printed and written to --over:
  - summary rows: |ours - Eriksson| / max(|Eriksson|, floor), the floors of the matching point rows
    (stresses 50 psi, forces 1 kip, moments 1e5 lb-in, deflections 0.01 in); the service class: 0 or 1;
  - point rows: verify_all's worst relative difference over all points (its floors); the worst pair's
    ours / Eriksson values are kept, and the note gives where it was taken (x / L, x in inches, the
    combination or stage: verify_all.At). "crack control required (points differing)" is a count (over
    when > 0); "cracked fraction f_k" an absolute difference of fractions;
  - dap / bearing / shortening rows: |ours - Eriksson| / max(|Eriksson|, 1e-9) and the module's own ok.
Crashes (import or solver) are rows with status CRASH; a case the .ebf import refuses on purpose
(NotImplementedError: a geometry it does not model, documented in the README) is one row REFUSED. Both
count as over the threshold.
"""
import argparse
import csv
import json
import math
import os
import sys
import traceback

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
sys.path.insert(0, ROOT)
sys.path.insert(0, HERE)
import verify_all as va  # noqa: E402

# floors of the summary rows (relative differences), as the point rows' floors in verify_all
SUMMARY_FLOOR = {"Mu (kip-ft)": 8.3, "phiMn (kip-ft)": 8.3, "Mu/phiMn": 0.01, "fps (ksi)": 1.0,
                 "Vu (kip)": 1.0, "Vs req'd (kip)": 1.0, "vuh (psi)": 1.0, "ft any fibre (psi)": 50.0,
                 "fc total (psi)": 50.0, "fc total limit (psi)": 50.0, "fc sustained (psi)": 50.0,
                 "fc sustained limit (psi)": 50.0, "live defl (in)": 0.01, "total defl (in)": 0.01,
                 "losses (%)": 0.1}
FIELDS = ["case", "product", "family", "label", "ours", "eriksson", "rel_diff", "status", "over", "note"]


class Rel(float):
    """A worst difference that remembers its pair (ours, Eriksson), its index in the list and where it was taken
    (verify_all.At: x / L and the combination or stage)."""
    ours = theirs = None
    index = None
    count = 0
    x = None
    where = ""


def _worst(pairs, diff):
    w, best, n = 0.0, None, 0
    for i, pr in enumerate(pairs):
        a, b = pr
        if a is None or b is None or not math.isfinite(a) or not math.isfinite(b):
            continue
        n += 1
        r = diff(a, b)
        if best is None or r > w:
            w, best = max(w, r), (a, b, i, getattr(pr, "x", None), getattr(pr, "where", ""))
    out = Rel(w)
    if best is not None:
        out.ours, out.theirs, out.index, out.x, out.where = best
    out.count = n
    return out


def worst_rel(pairs, floor):
    """verify_all.worst_rel, keeping the worst pair and its place."""
    return _worst(pairs, lambda a, b: abs(a - b) / max(abs(b), floor))


def worst_abs(pairs):
    """verify_all.worst_abs, keeping the worst pair and its place."""
    return _worst(pairs, lambda a, b: abs(a - b))


# run_case / strength_points look them up in verify_all's globals
va.worst_rel = worst_rel
va.worst_abs = worst_abs


def product(dt):
    k = getattr(dt.shape, "kind", None)
    return k or type(dt.shape).__name__


def run_one(args):
    """All rows of one case: [dict(FIELDS)]."""
    folder, name, threshold, status_name = args
    ebf = os.path.join(folder, name + ".ebf")
    rp = os.path.join(folder, name + ".json")
    sname = status_name or name
    out = []

    def row(family, label, o, e, rel, st, note=""):
        over = st in ("CRASH", "REFUSED") or (rel is not None and rel > threshold)
        out.append({"case": name, "product": prod, "family": family, "label": label,
                    "ours": o, "eriksson": e, "rel_diff": rel, "status": st, "over": over, "note": note})

    prod = ""
    try:
        from dt_solver.ebf_import import load_ebf
        prod = product(load_ebf(ebf))
    except NotImplementedError as ex:
        # the import's own refusal of a geometry it does not model (documented in the README): not a crash,
        # but no check of the case is computed, so it stays over the threshold
        row("import", "load_ebf", None, None, None, "REFUSED", f"{type(ex).__name__}: {ex}")
        return out
    except Exception as ex:
        row("import", "load_ebf", None, None, None, "CRASH", f"{type(ex).__name__}: {ex}")
        return out
    L = None
    if os.path.exists(rp):
        try:
            ref = json.load(open(rp, encoding="utf-8-sig"))
            dt, rows, pts = va.run_case(ebf, ref, ref_dir=folder)
            L = dt.length
        except Exception as ex:
            tb = traceback.format_exc().strip().splitlines()
            row("member", "run_case", None, None, None, "CRASH", f"{type(ex).__name__}: {ex} | {tb[-3].strip() if len(tb) > 2 else ''}")
            rows, pts = [], {}
        for label, o, e, dec in rows:
            ok, _ = va.summary_ok(ref, label, o, e, dec)
            st = va.status(sname, label, ok)
            if dec is None:
                rel = 0.0 if o == e else 1.0
            else:
                rel = abs(o - e) / max(abs(e), SUMMARY_FLOOR.get(label, 1e-9))
            row("summary", label, o, e, rel, st)
        for k, v in pts.items():
            st = va.point_status(sname, k, v)
            o, e = getattr(v, "ours", None), getattr(v, "theirs", None)
            note = ""
            if isinstance(v, Rel) and v.index is not None:
                place = []
                if v.x is not None:
                    place.append(f"x/L {v.x:.4f}" + (f" ({v.x * L:.1f} in)" if L else ""))
                if v.where:
                    place.append(v.where.strip())
                note = f"worst of {v.count} pairs (#{v.index})" + (": " + ", ".join(place) if place else "")
            row("point", k, o, e, float(v), st, note)
    try:
        for cname, rows_x in va.extra_checks(name, ebf, ref_dir=folder):
            for label, o, e, ok, note in rows_x:
                st = va.extra_status(sname, cname, label, ok)
                if isinstance(o, (int, float)) and isinstance(e, (int, float)) and not isinstance(o, bool):
                    rel = abs(o - e) / max(abs(e), 1e-9)
                    # within the module's own tolerance and below 1e-9 absolute: not a difference
                    if abs(o - e) <= 1e-9:
                        rel = 0.0
                else:
                    rel = 0.0 if o == e else 1.0
                row(cname, label, o, e, rel, st, note)
    except Exception as ex:
        tb = traceback.format_exc().strip().splitlines()
        row("extra", "extra_checks", None, None, None, "CRASH", f"{type(ex).__name__}: {ex} | {tb[-3].strip() if len(tb) > 2 else ''}")
    return out


def cases_in(folder):
    out = []
    for fn in sorted(os.listdir(folder)):
        if not fn.lower().endswith(".ebf"):
            continue
        name = fn[:-4]
        if any(os.path.exists(os.path.join(folder, f"{name}{s}.json")) for s in ("", ".dap", ".bearing", ".shortening")):
            out.append(name)
    return out


def fmtv(v):
    if isinstance(v, float):
        return f"{v:.6g}"
    return "" if v is None else str(v)


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("folder")
    ap.add_argument("--csv", help="every row (default <folder>\\..\\rows.csv)")
    ap.add_argument("--over", help="rows over the threshold (default <folder>\\..\\rows_over.csv)")
    ap.add_argument("--threshold", type=float, default=0.001)
    ap.add_argument("--jobs", type=int, default=1)
    ap.add_argument("--names", nargs="*")
    ap.add_argument("--status-names", help="JSON {case: name} to judge KNOWN entries under (suite copies)")
    a = ap.parse_args(argv)
    folder = os.path.abspath(a.folder)
    names = cases_in(folder)
    if a.names:
        names = [n for n in names if n in a.names]
    smap = json.load(open(a.status_names, encoding="utf-8")) if a.status_names else {}
    jobs = [(folder, n, a.threshold, smap.get(n)) for n in names]
    rows = []
    if a.jobs > 1:
        import multiprocessing as mp
        with mp.Pool(a.jobs) as pool:
            for i, r in enumerate(pool.imap_unordered(run_one, jobs)):
                rows += r
                print(f"[{i + 1}/{len(jobs)}] {r[0]['case'] if r else ''}", file=sys.stderr, flush=True)
    else:
        for i, j in enumerate(jobs):
            r = run_one(j)
            rows += r
            print(f"[{i + 1}/{len(jobs)}] {j[1]}", file=sys.stderr, flush=True)
    rows.sort(key=lambda r: (r["case"], ["import", "member", "summary", "point", "dap", "bearing", "shortening",
                                         "extra"].index(r["family"]) if r["family"] in ("import", "member", "summary", "point", "dap", "bearing", "shortening", "extra") else 9))
    parent = os.path.dirname(folder)
    out_csv = a.csv or os.path.join(parent, "rows.csv")
    over_csv = a.over or os.path.join(parent, "rows_over.csv")
    over = [r for r in rows if r["over"]]
    # girders, L beams and spandrels first, then the rest; worst first within each
    rank = {"inverted tee": 0, "L beam": 0, "spandrel": 0}
    over.sort(key=lambda r: (rank.get(r["product"], 1), r["status"] not in ("CRASH", "REFUSED"), -(r["rel_diff"] or 0.0)))
    for path, data in ((out_csv, rows), (over_csv, over)):
        with open(path, "w", newline="", encoding="utf-8") as f:
            w = csv.DictWriter(f, fieldnames=FIELDS)
            w.writeheader()
            for r in data:
                w.writerow({k: fmtv(r[k]) for k in FIELDS})
    ncase = len({r["case"] for r in rows})
    print(f"{ncase} cases, {len(rows)} rows, {len(over)} over {a.threshold * 100:g} % (CRASH rows included)")
    for r in over:
        rel = r["rel_diff"]
        print(f"  {r['status']:5s} {r['product'][:12]:12s} {r['case'][:60]:60s} | {r['family']:9s} | {r['label'][:52]:52s} | "
              f"{'' if rel is None else f'{rel * 100:9.3f} %'} | ours {fmtv(r['ours'])} eriksson {fmtv(r['eriksson'])} {r['note']}")
    fail_under = [r for r in rows if r["status"] == "FAIL" and not r["over"]]
    if fail_under:
        print(f"{len(fail_under)} rows FAIL verify's own (tighter) tolerance but are within {a.threshold * 100:g} %:")
        for r in fail_under:
            print(f"  FAIL  {r['case'][:60]:60s} | {r['family']:9s} | {r['label'][:52]:52s} | {r['rel_diff'] * 100:9.4f} %")
    print("written", out_csv, "and", over_csv)
    return 0


if __name__ == "__main__":
    sys.exit(main())
