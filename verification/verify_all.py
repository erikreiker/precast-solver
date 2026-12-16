"""Run dt_solver on every verification case and tabulate it against Eriksson Beam.

    python verification\\verify_all.py            (or: python -m dt_solver verify)

Writes verification\\results.md and prints the same table.
"""
import glob
import json
import math
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, ROOT)
from dt_solver.ebf_import import load_ebf  # noqa: E402
from dt_solver.solver import DoubleTeeSolver  # noqa: E402

SUMMARY = [  # label, ours(summary), eriksson(summary key), scale, decimals
    ("Mu (kip-ft)", lambda s: s["Mu_max"] * s["_kf"] / 12000, "mu_kft", 1),
    ("phiMn (kip-ft)", lambda s: s["phiMn_at_util"] * s["_kf"] / 12000, "phi_mn_kft", 1),
    ("Mu/phiMn", lambda s: s["flexure_util"], "flexure_util", 3),
    ("fps (ksi)", lambda s: s["fps_mid"] / 1000, "fps_ksi", 1),
    ("Vu (kip)", lambda s: s["Vu_max_pos"] * s["_kf"] / 1000, "vu_k", 1),
    ("Vs req'd (kip)", lambda s: s["Vs_req_max"] * s["_kf"] / 1000, "vs_req_k", 1),
    ("vuh (psi)", lambda s: s["vuh_max"], "vuh_psi", 1),
    ("ft any fibre (psi)", lambda s: s["ft_any_psi"], "ft_psi", 0),
    ("fc total (psi)", lambda s: s["fc_total_psi"], "fc_total_psi", 0),
    ("fc sustained (psi)", lambda s: s["fc_sust_psi"], "fc_sust_psi", 0),
    ("live defl (in)", lambda s: s["defl_live_in"], "defl_live_in", 2),
    ("total defl (in)", lambda s: s["defl_total_down_in"], "defl_total_in", 2),
    ("losses (%)", None, "losses_pct", 1),
]


def worst_rel(pairs, floor):
    w = 0.0
    for a, b in pairs:
        if a is None or b is None or not math.isfinite(a) or not math.isfinite(b):
            continue
        w = max(w, abs(a - b) / max(abs(b), floor))
    return w


def match(ref_combos, ours_by_label, mkey, idx, kf):
    """Pair Eriksson combinations with ours by their moment diagrams (Eriksson's list order differs)."""
    out = []
    for combo in ref_combos:
        pts = combo["points"][::10]
        out.append(min(ours_by_label, key=lambda lab: sum(abs(ours_by_label[lab][idx[round(p["x"], 9)]][mkey] * kf - p["Mz"]) for p in pts)))
    return out


def run_case(ebf, ref):
    dt = load_ebf(ebf)
    xs = sorted({p["x"] for st in ("InPlace", "Transfer") for p in ref["stages"][st]["ServiceResults"][0]["points"]})
    s = DoubleTeeSolver(dt, locations=xs)
    res = s.run()
    idx = {round(x, 9): i for i, x in enumerate(s.xr)}
    ip = res["inplace"]
    sm = dict(ip.summary, _kf=s.per_foot)  # Eriksson reports hollow-core forces per foot of width
    kf = s.per_foot
    rs = ref["summary"]
    rows = []
    for label, f, key, dec in SUMMARY:
        if f is None:
            mid = min(next(iter(ip.combos.values())), key=lambda r: abs(r["xr"] - 0.5))
            ours = mid["loss_TL"] / s.fpj() * 100
            # Eriksson's summary value is at its flexure point; compare at midspan from the reference
            rmid = min(ref["stages"]["InPlace"]["ServiceResults"][0]["points"], key=lambda p: abs(p["x"] - 0.5))
            theirs = rmid["Losses.TL"] * 100
        else:
            ours, theirs = f(sm), rs[key]
        rows.append((label, ours, theirs, dec))
    rows.append(("service class", sm["service_class"], rs["service_class"], None))

    # point-by-point worst relative differences, in-span
    a0, a1 = dt.bearing_start / dt.length, 1 - dt.bearing_end / dt.length
    # strictly between the bearings: at an interior bearing Eriksson reports hogging capacity
    inspan = lambda x: a0 + 1e-6 < x < a1 - 1e-6
    pts = {}
    tr = ref["stages"]["Transfer"]["ServiceResults"][0]["points"]
    pts["transfer stresses"] = worst_rel(
        [(res["transfer"].points[idx[round(p['x'], 9)]]["compression"], p.get("Service.AllStresses[0].CompressionTotal")) for p in tr], 50)
    # release reinforcement (ACI 24.5.3.2.1): required where the tension exceeds the limit, and provided
    tr_rows = [(res["transfer"].points[idx[round(p['x'], 9)]], p) for p in tr]
    if any(p.get("Service.RequiredTensionSteel", 0) > 0 or p.get("Service.ProvidedTensionSteel", 0) > 0 for _, p in tr_rows):
        pts["release As required"] = worst_rel([(o["As_req"], p.get("Service.RequiredTensionSteel")) for o, p in tr_rows], 0.05)
        pts["release As provided"] = worst_rel([(o["As_prov"], p.get("Service.ProvidedTensionSteel")) for o, p in tr_rows
                                                if o["As_req"] > 0], 0.05)
    labels = match(ref["stages"]["InPlace"]["ServiceResults"], ip.combos, "M", idx, kf)
    pr = []
    for ci, combo in enumerate(ref["stages"]["InPlace"]["ServiceResults"]):
        rows_o = ip.combos[labels[ci]]
        for p in combo["points"]:
            o = rows_o[idx[round(p["x"], 9)]]
            pr += [(o["tension"], p.get("Service.AllStresses[0].Tension")), (o["comp_total"], p.get("Service.AllStresses[0].CompressionTotal"))]
    pts["in-place stresses"] = worst_rel(pr, 50)
    sl = match(ref["stages"]["InPlace"]["StrengthResults"], ip.strength, "Mu", idx, kf)
    st0 = ref["stages"]["InPlace"]["StrengthResults"][0]["points"]
    pts["phiMn along member"] = worst_rel([(ip.capacity[idx[round(p['x'], 9)]]["phiMn"] * kf, p.get("Strength.Flexure.PhiMnz")) for p in st0 if inspan(p["x"])], 1e5)
    pts["phiVn along member"] = worst_rel([(ip.strength[sl[0]][idx[round(p['x'], 9)]]["phiVn"] * kf, p.get("Strength.Shear.PhiVn")) for p in st0 if inspan(p["x"])], 1e3)
    pts["final prestress force"] = worst_rel([(next(iter(ip.combos.values()))[idx[round(p['x'], 9)]]["P"], -p["reinf.PrestressForce"])
                                             for p in ref["stages"]["InPlace"]["ServiceResults"][0]["points"]], 1e3)
    # horizontal shear (Strength.HorizontalShear.*), every strength combination, in-span points
    if s.has_topping:
        hs = {"horizontal shear vuh": [], "horizontal shear Av required": [], "horizontal shear phiVnh max": []}
        for ci, combo in enumerate(ref["stages"]["InPlace"]["StrengthResults"]):
            rows_o = ip.strength[sl[ci]]
            for p in combo["points"]:
                if not inspan(p["x"]) or "Strength.HorizontalShear.vuh" not in p:
                    continue
                o = rows_o[idx[round(p["x"], 9)]]
                g = lambda k: p["Strength.HorizontalShear." + k]
                hs["horizontal shear vuh"].append((o["vuh"], g("vuh")))
                hs["horizontal shear Av required"] += [(o["hs_Av_req_rough_ft"], g("AvRequiredRoughened")),
                                                       (o["hs_Av_req_smooth_ft"], g("AvRequiredSmooth")),
                                                       (o["hs_Av_min_ft"], g("AvMinimum"))]
                hs["horizontal shear phiVnh max"] += [(o["hs_phiVnh_max_rough"], g("VnhMaxRoughened")),
                                                      (o["hs_phiVnh_max_smooth"], g("VnhMaxSmooth"))]
        floors = {"horizontal shear vuh": 1.0, "horizontal shear Av required": 0.01, "horizontal shear phiVnh max": 1e3}
        for k, v in hs.items():
            pts[k] = worst_rel(v, floors[k])   # interface values are whole-member (hollow core too)
    # torsion (Strength.Torsion.*), every strength combination, wherever Eriksson reports torsion
    sr = ref["stages"]["InPlace"]["StrengthResults"]
    if any("Strength.Torsion.Ati" in p for combo in sr for p in combo["points"]):
        tq = {"torsion At/s required": [], "torsion Al required": [], "torsion Tc / Tmin": []}
        for ci, combo in enumerate(sr):
            rows_o = ip.strength[sl[ci]]
            for p in combo["points"]:
                if not inspan(p["x"]) or "Strength.Torsion.Ati" not in p:
                    continue
                o = rows_o[idx[round(p["x"], 9)]]
                g = lambda k: p.get("Strength.Torsion." + k) or 0.0
                tq["torsion At/s required"].append((o["At_s_req"] * 12, g("Ati")))   # in2/ft per leg
                tq["torsion Al required"].append((o["Al_req"], g("Al")))
                if dt.criteria.torsion_method == "PCI" and "Strength.Torsion.TuMin" in p:
                    tq["torsion Tc / Tmin"].append((o["Tmin"] * kf, g("TuMin")))
                    if p.get("Strength.Torsion.TorsionDesignRequired"):
                        tq["torsion Tc / Tmin"].append((o["Tc"] * kf, g("Tc")))
        floors = {"torsion At/s required": 0.005, "torsion Al required": 0.05, "torsion Tc / Tmin": 1e4}
        for k, v in tq.items():
            if v:
                pts[k] = worst_rel(v, floors[k])
    # crack control (Service.CrackControlRequired / DeltaFps / MaximumAllowableSpacing), every service combination
    flags = dfps = spac = 0
    dl, sp = [], []
    for ci, combo in enumerate(ref["stages"]["InPlace"]["ServiceResults"]):
        rows_o = ip.combos[labels[ci]]
        for p in combo["points"]:
            o = rows_o[idx[round(p["x"], 9)]]
            req = bool(p.get("Service.CrackControlRequired", False))
            flags += req != o.get("crack_control", False)
            if req:
                dl.append((o["delta_fps"], p.get("Service.DeltaFps")))
                if o.get("crack_spacing_max") is not None:
                    sp.append((o["crack_spacing_max"], p.get("Service.MaximumAllowableSpacing")))
    pts["crack control required (points differing)"] = float(flags)
    if dl:
        pts["delta fps (crack-control points)"] = worst_rel(dl, 1000.0)
        pts["crack spacing limit"] = worst_rel(sp, 1.0)
    return dt, rows, pts


def fmt(v, dec):
    return v if dec is None else f"{v:.{dec}f}"


# tolerance per summary quantity: (relative, absolute)
TOL = {"Mu (kip-ft)": (0.001, 0.2), "phiMn (kip-ft)": (0.005, 1.0), "Mu/phiMn": (0.005, 0.002), "fps (ksi)": (0.01, 0.5),
       "Vu (kip)": (0.001, 0.1), "Vs req'd (kip)": (0.01, 0.2), "vuh (psi)": (0.01, 0.2), "ft any fibre (psi)": (0.01, 5),
       "fc total (psi)": (0.01, 5), "fc sustained (psi)": (0.01, 5), "live defl (in)": (0.05, 0.01),
       "total defl (in)": (0.05, 0.02), "losses (%)": (0.01, 0.1)}
POINT_TOL = {"transfer stresses": 0.01, "in-place stresses": 0.01, "phiMn along member": 0.01,
             "phiVn along member": 0.01, "final prestress force": 0.01, "release As required": 0.01,
             "release As provided": 0.01, "horizontal shear vuh": 0.01, "horizontal shear Av required": 0.01,
             "horizontal shear phiVnh max": 0.01,
             "torsion At/s required": 0.01, "torsion Al required": 0.01, "torsion Tc / Tmin": 0.01,
             # count of points where crack control is required in one program and not the other
             "crack control required (points differing)": 0.0,
             # staged no-tension analysis vs Eriksson's: delta fps 1-3 % low at Class C points (README 8)
             "delta fps (crack-control points)": 0.03, "crack spacing limit": 0.05}
# documented differences (README "Known differences"): reported as KNOWN, not FAIL
KNOWN = {
    ("DT 55ft", "live defl (in)"): "lightly cracked Class T: no-tension cracked model is conservative",
    ("DT 55ft", "total defl (in)"): "follows the live deflection",
    ("DT 62ft 16 strands", "live defl (in)"): "lightly cracked Class T",
    ("DT 62ft 16 strands", "total defl (in)"): "follows the live deflection",
    ("DT 60ft harped 1pt", "live defl (in)"): "partly cracked (53 % of the span in Eriksson): cracked model conservative",
    ("DT 60ft harped 1pt", "total defl (in)"): "follows the live deflection",
    ("DT 60ft cantilever", "phiVn along member"): "hogging zone at the interior support: Eriksson's shear d = h + "
                                                  "tension-steel depth (47.9 in on a 32 in tee); dt_solver d = max(d, 0.8h)",
    ("DT 60ft cantilever", "vuh (psi)"): "same shear d in the hogging zone",
    ("DT 60ft rebar", "delta fps (crack-control points)"): "bonded bars in the cracked analysis: delta fps 9-11 % "
                                                           "below Eriksson (spacing from the bar stress within 5 %)",
    ("DT 60ft rebar", "crack spacing limit"): "spacing from our bar stress (cracked analysis with bars): 5.0 % off",
    ("DT 60ft cantilever", "horizontal shear vuh"): "same shear d in the hogging zone",
    ("DT 60ft cantilever", "horizontal shear Av required"): "same shear d in the hogging zone",
    ("DT 60ft cantilever", "horizontal shear phiVnh max"): "same shear d in the hogging zone (crack length = d)",
    ("T-Inverted T", "horizontal shear vuh"): "shear d near ends with compression-zone strands",
    ("T-Inverted T", "horizontal shear Av required"): "shear d near ends with compression-zone strands",
    ("T-Inverted T", "horizontal shear phiVnh max"): "shear d near ends (crack length = d)",
    ("T-L Beam", "horizontal shear vuh"): "shear d near ends with compression-zone strands",
    ("T-L Beam", "horizontal shear Av required"): "shear d near ends with compression-zone strands",
    ("T-L Beam", "horizontal shear phiVnh max"): "shear d near ends (crack length = d)",    ("DT 50ft point loads", "live defl (in)"): "partly cracked (41 % per Eriksson's 1 - Mcr/Ma): cracked model conservative",
    ("DT 50ft point loads", "total defl (in)"): "follows the live deflection",
    ("DT 50ft manual losses", "live defl (in)"): "lightly cracked Class T: cracked model conservative",
    ("DT 50ft manual losses", "total defl (in)"): "follows the live deflection",
    ("3-stem tee 50ft", "live defl (in)"): "lightly cracked Class T: cracked model conservative",
    ("3-stem tee 50ft", "total defl (in)"): "follows the live deflection",
    ("T-Hollow Core 2ft", "live defl (in)"): "heavily cracked, 3 strands, delta fps 68 ksi (fails Class C either way): "
                                             "no-tension model 21 % below Eriksson",
    ("T-Hollow Core 2ft", "total defl (in)"): "follows the live deflection",
    ("T-Hollow Core Slab", "live defl (in)"): "lightly cracked Class T",
    ("T-Hollow Core Slab", "total defl (in)"): "follows the live deflection",
    ("T-Hollow Core Slab", "phiMn along member"): "development zone near the ends",
    ("T-Inverted T", "live defl (in)"): "lightly cracked Class T",
    ("T-Inverted T", "total defl (in)"): "follows the live deflection",
    ("T-Inverted T", "phiMn along member"): "composite block through haunch + weaker topping",
    ("T-Inverted T", "phiVn along member"): "shear d near ends with compression-zone strands",
    ("T-Inverted T", "fps (ksi)"): "composite block through haunch + weaker topping",
    ("T-Inverted T", "phiMn (kip-ft)"): "composite block through haunch + weaker topping",
    ("T-Inverted T", "Mu/phiMn"): "composite block through haunch + weaker topping",
    ("T-L Beam", "phiMn along member"): "composite block through haunch + weaker topping",
    ("T-L Beam", "fps (ksi)"): "composite block through haunch + weaker topping",
    ("T-L Beam", "phiMn (kip-ft)"): "composite block through haunch + weaker topping",
    ("T-L Beam", "Mu/phiMn"): "composite block through haunch + weaker topping",
    ("T-Stadium Riser", "phiMn along member"): "development zone near the ends",
    ("T-L Beam", "torsion At/s required"): "Vc (hence Zia-Hsu Tc) 0.3-0.5 % apart near the ends (shear d with "
                                           "compression-zone strands); At/s is the small difference Tu/phi - Tc",
    ("T-L Beam", "torsion Al required"): "follows At/s near the ends (shear d)",
    ("T-L Beam", "torsion Tc / Tmin"): "Tc follows Vc near the ends (shear d)",
    ("T-L Beam torsion ACI", "phiVn along member"): "shear d near ends with compression-zone strands (masked by the "
                                                    "Zia-Hsu Vc reduction in the base case)",
    ("T-Spandrel", "transfer stresses"): "mixed pulls (per-strand relaxation)",
    ("T-Spandrel", "in-place stresses"): "mixed pulls (per-strand relaxation), small near-end values",
    ("T-Spandrel", "final prestress force"): "mixed pulls (per-strand relaxation)",
    ("T-Spandrel", "phiMn along member"): "mixed pulls (per-strand relaxation)",
    ("T-Spandrel", "ft any fibre (psi)"): "mixed pulls (per-strand relaxation)",
    ("T-Spandrel", "fc total (psi)"): "mixed pulls (per-strand relaxation)",
    ("T-Spandrel", "fc sustained (psi)"): "mixed pulls (per-strand relaxation)",
    ("T-Spandrel", "total defl (in)"): "mixed pulls (per-strand relaxation)",
    ("T-Spandrel", "losses (%)"): "mixed pulls (per-strand relaxation)",
}


# variants built from a base case (extra reinforcement) share its documented differences
BASE = {"T-Inverted T top steel": "T-Inverted T", "T-L Beam top steel": "T-L Beam",
        "T-Inverted T untopped": "T-Inverted T", "T-L Beam untopped": "T-L Beam",
        "DT 60ft cantilever pattern": "DT 60ft cantilever", "T-Hollow Core 2ft": "T-Hollow Core Slab",
        # horizontal-shear option variants (make_api_cases.py)
        "T-Inverted T hs composite": "T-Inverted T", "T-Inverted T hs PCI": "T-Inverted T",
        "T-Inverted T hs mue": "T-Inverted T",
        "T-Inverted T top steel fy40": "T-Inverted T", "T-Inverted T top steel fy75": "T-Inverted T",
        "T-Inverted T torsion ACI": "T-Inverted T", "T-L Beam torsion ACI": "T-L Beam",
        "T-Spandrel torsion ZiaHsu": "T-Spandrel", "T-Spandrel torsion ACI": "T-Spandrel",
        "T-Spandrel slender s48": "T-Spandrel", "T-Spandrel slender s48 only": "T-Spandrel",
        "T-Spandrel slender loc6 only": "T-Spandrel", "T-Spandrel slender s60": "T-Spandrel",
        "T-Spandrel slender s36 loc24": "T-Spandrel",
        # vibration / environment variants (same member analysis as their base)
        "T-Inverted T vibration": "T-Inverted T", "T-L Beam vibration": "T-L Beam",
        "T-Spandrel vibration": "T-Spandrel", "T-Hollow Core Slab vibration": "T-Hollow Core Slab",
        "T-Stadium Riser vibration": "T-Stadium Riser", "T-Inverted T humid 85": "T-Inverted T",
        # bearing-design variants (cases_bearing.py: pads, friction, Nu/Vu, A1/A2, support location)
        "T-Inverted T bearing": "T-Inverted T", "T-L Beam bearing": "T-L Beam", "T-Spandrel bearing": "T-Spandrel",
        # dapped ends (no 'modify concrete extents') leave Eriksson's member analysis unchanged
        "T-Inverted T dapped": "T-Inverted T", "T-L Beam dapped": "T-L Beam", "T-Spandrel dapped": "T-Spandrel"}

# dapped-end cases (verification\cases_dap.py)
KNOWN.update({
    ("DT 50ft dapped deck held back", "live defl (in)"): "1100 plf live: lightly cracked Class T, cracked model "
                                                         "conservative (same in the undapped member)",
    ("DT 50ft dapped deck held back", "total defl (in)"): "follows the live deflection",
})
# 'modify concrete extents': Eriksson cuts the section, strands and self weight at the daps for the whole
# member analysis; dt_solver applies it to the dap reactions only (the dap check itself matches)
KNOWN.update({("DT 50ft dapped modified", k): "modify concrete extents: dap section cut not modelled in the "
              "member analysis" for k in ("phiMn (kip-ft)", "Mu/phiMn", "fps (ksi)", "Vu (kip)", "Vs req'd (kip)",
                                          "vuh (psi)", "ft any fibre (psi)", "fc total (psi)", "fc sustained (psi)",
                                          "live defl (in)", "total defl (in)", "losses (%)", "service class",
                                          "transfer stresses", "in-place stresses", "phiMn along member",
                                          "phiVn along member", "final prestress force", "release As required",
                                          "release As provided", "Mu (kip-ft)", "horizontal shear vuh",
                                          "horizontal shear Av required", "horizontal shear phiVnh max")})
# same cause in the shortening (dap section cut, self weight and V/S at the daps): up to 4 % on the flexure term
KNOWN.update({("DT 50ft dapped modified", "shortening: " + k + s): "modify concrete extents: dap section cut "
              "not modelled in the member analysis" for s in ("", " (Eriksson P)") for k in (
                  "axial (centroid) shortening (in)", "flexure at top (in)", "flexure at bottom (in)",
                  "total at top (in)", "total at bottom (in)")})


def extra_checks(name, ebf):
    """[(check name, rows)] for every check module with a reference for this case. Each
    verification\\check_<check>.py exposes compare(ebf_path, ref_path) -> [(label, ours, eriksson,
    ok, note)]."""
    import importlib
    from dt_solver import checks
    out = []
    for cname, _ in checks.modules():
        ref = os.path.join(ROOT, "verification", "reference", f"{name}.{cname}.json")
        if not os.path.exists(ref) or not os.path.exists(os.path.join(ROOT, "verification", f"check_{cname}.py")):
            continue
        sys.path.insert(0, os.path.join(ROOT, "verification"))
        mod = importlib.import_module(f"check_{cname}")
        out.append((cname, mod.compare(ebf, ref)))
    return out


def status(case, label, ok):
    if ok:
        return "ok"
    return "KNOWN" if (case, label) in KNOWN or (BASE.get(case), label) in KNOWN else "FAIL"


def main(names=None):
    cases = sorted(glob.glob(os.path.join(ROOT, "verification", "cases", "*.ebf")))
    if names:
        cases = [c for c in cases if os.path.splitext(os.path.basename(c))[0] in names]
    lines = ["# dt_solver vs Eriksson Beam v5.3 (demo) - verification results", "",
             "Status: ok = within tolerance; KNOWN = documented difference (README); FAIL = unexplained.", ""]
    fails = []
    for ebf in cases:
        name = os.path.splitext(os.path.basename(ebf))[0]
        rp = os.path.join(ROOT, "verification", "reference", name + ".json")
        if not os.path.exists(rp):
            continue
        ref = json.load(open(rp, encoding="utf-8"))
        dt, rows, pts = run_case(ebf, ref)
        lines += [f"## {name}", "", "| Quantity | dt_solver | Eriksson | Diff | Status |", "|---|---:|---:|---:|---|"]
        for label, o, e, dec in rows:
            if dec is None:
                d = "same" if o == e else "DIFFERENT"
                ok = o == e
            else:
                diff = o - e
                d = f"{diff:+.{dec}f}" + (f" ({diff / e * 100:+.1f}%)" if abs(e) > 1e-9 and abs(diff) > 10 ** -dec else "")
                rel, ab = TOL.get(label, (0.01, 0.0))
                ok = abs(diff) <= max(ab, rel * abs(e))
            st = status(name, label, ok)
            if st == "FAIL":
                fails.append(f"{name}: {label}")
            lines.append(f"| {label} | {fmt(o, dec)} | {fmt(e, dec)} | {d} | {st} |")
        lines += ["", "| Point-by-point (worst over all analysis points) | Difference | Status |", "|---|---:|---|"]
        for k, v in pts.items():
            st = status(name, k, v <= POINT_TOL.get(k, 0.01))
            if st == "FAIL":
                fails.append(f"{name}: {k}")
            lines.append(f"| {k} | {f'{v:.0f}' if 'points differing' in k else f'{v * 100:.2f}%'} | {st} |")
        lines.append("")
        # design checks (dapped ends, ledges, bearings, ...): verification\check_<name>.py compares
        # dt_solver.checks.<name> with Eriksson's results saved in reference\<case>.<name>.json
        for cname, rows_x in extra_checks(name, ebf):
            lines += [f"| {cname} | dt_solver | Eriksson | Diff | Status |", "|---|---:|---:|---:|---|"]
            for label, o, e, ok, note in rows_x:
                st = "ok" if ok else ("KNOWN" if (name, f"{cname}: {label}") in KNOWN else "FAIL")
                if st == "FAIL":
                    fails.append(f"{name}: {cname}: {label}")
                d = f"{o - e:+.4g}" if isinstance(o, (int, float)) and isinstance(e, (int, float)) else ("same" if o == e else "DIFFERENT")
                lines.append(f"| {label} | {o if not isinstance(o, float) else f'{o:.4g}'} | "
                             f"{e if not isinstance(e, float) else f'{e:.4g}'} | {d} | {st}{' - ' + note if note else ''} |")
            lines.append("")
    lines += ["## Overall", "", "PASS: every difference is within tolerance or documented." if not fails
              else "FAIL: " + "; ".join(fails), ""]
    text = "\n".join(lines) + "\n"
    out = os.path.join(ROOT, "verification", "results.md")
    with open(out, "w", encoding="utf-8") as f:
        f.write(text)
    sys.stdout.write(text)
    print("written", out)
    return 1 if fails else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
