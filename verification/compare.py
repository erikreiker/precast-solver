"""Compare dt_solver against Eriksson Beam reference results (from extract_reference.py).

    python verification\\compare.py verification\\cases\\X.ebf [--ref verification\\reference\\X.json] [--detail KEY]

Prints, for each quantity, the worst difference over all analysis points, and a summary-level table.
"""
import argparse
import json
import math
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, ROOT)

from dt_solver.ebf_import import load_ebf  # noqa: E402
from dt_solver.solver import DoubleTeeSolver  # noqa: E402


def g(p, k, default=None):
    v = p.get(k, default)
    return v


def row_cmp(name, pairs, tol_rel=0.01, tol_abs=1.0, out=None):
    """pairs: list of (xr, ours, theirs). Reports the worst point."""
    worst = None
    for xr, a, b in pairs:
        if a is None or b is None or (isinstance(b, float) and (math.isinf(b) or math.isnan(b))):
            continue
        if isinstance(a, float) and math.isinf(a):
            continue
        err = abs(a - b)
        rel = err / max(abs(b), 1e-9)
        score = min(rel, err / tol_abs * tol_rel) if abs(b) > tol_abs else err / tol_abs * tol_rel
        if worst is None or score > worst[0]:
            worst = (score, xr, a, b, rel)
    if worst is None:
        line = f"{name:34s}  (no data)"
    else:
        s, xr, a, b, rel = worst
        flag = "OK " if s <= tol_rel else "DIFF"
        line = f"{flag} {name:30s} worst at x/L={xr:6.4f}: ours {a:14.5g}  eriksson {b:14.5g}  ({rel * 100:6.2f}%)"
    print(line)
    if out is not None:
        out.append((name, worst))
    return worst


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("ebf")
    ap.add_argument("--ref")
    ap.add_argument("--detail", action="append", default=[])
    a = ap.parse_args()
    ref_path = a.ref or os.path.join(ROOT, "verification", "reference", os.path.splitext(os.path.basename(a.ebf))[0] + ".json")
    ref = json.load(open(ref_path, encoding="utf-8"))
    dt = load_ebf(a.ebf)

    ip_ref = ref["stages"]["InPlace"]
    xs = [p["x"] for p in ip_ref["ServiceResults"][0]["points"]]
    tr_ref = ref["stages"]["Transfer"]["ServiceResults"][0]["points"]
    xs_all = sorted(set(xs) | {p["x"] for p in tr_ref})
    solver = DoubleTeeSolver(dt, locations=xs_all)
    res = solver.run()
    idx = {round(x, 9): i for i, x in enumerate(solver.xr)}

    def ours(stage_rows, xr):
        return stage_rows[idx[round(xr, 9)]]

    kf = solver.per_foot  # Eriksson reports hollow-core forces per foot of width

    def match(ref_combos, ours_by_label, mkey):
        """Pair each Eriksson combination with ours by their moment diagrams (order can differ)."""
        out = []
        for combo in ref_combos:
            pts = combo["points"][::10]
            out.append(min(ours_by_label, key=lambda lab: sum(abs(ours(ours_by_label[lab], p["x"])[mkey] * kf - p["Mz"]) for p in pts)))
        return out

    report = []
    print(f"== {dt.name}: L = {dt.length / 12:.2f} ft, {len(dt.strands)} strands, Aps = {dt.aps:.3f} in2")
    print(f"   nc: A {solver.nc.A:.2f} yb {solver.nc.yb:.4f} I {solver.nc.I:.1f}   comp: A {solver.comp.A:.2f} yb {solver.comp.yb:.4f} I {solver.comp.I:.1f}")

    for stage, key in (("Transfer", "transfer"), ("Stripping", "stripping"), ("Construction", "construction")):
        if key not in res or stage not in ref["stages"] or not ref["stages"][stage].get("ServiceResults"):
            continue
        rp = ref["stages"][stage]["ServiceResults"][0]["points"]
        rows = res[key].points
        print(f"-- {stage}")
        # handling-stage moments are whole-width in Eriksson even for hollow core (no per-foot scaling)
        row_cmp(f"{stage} M", [(p["x"], ours(rows, p["x"])["M"], p["Mz"]) for p in rp], out=report, tol_abs=100)
        row_cmp(f"{stage} P", [(p["x"], ours(rows, p["x"])["P"], -p["reinf.PrestressForce"]) for p in rp], out=report, tol_abs=100)
        for k in ("ES", "RE", "TL", "fcir"):
            rk = "Losses." + k
            conv = (lambda v: v * solver.fpj()) if k == "TL" else (lambda v: v)
            row_cmp(f"{stage} loss {k}", [(p["x"], ours(rows, p["x"])["loss_" + k], conv(p.get(rk, 0.0))) for p in rp if p.get(rk)], out=report, tol_abs=5)
        row_cmp(f"{stage} max compression", [(p["x"], ours(rows, p["x"])["compression"], p.get("Service.AllStresses[0].CompressionTotal")) for p in rp], out=report, tol_abs=5)
        row_cmp(f"{stage} max tension", [(p["x"], ours(rows, p["x"])["tension"], p.get("Service.AllStresses[0].Tension")) for p in rp], out=report, tol_abs=5)
        mid = min(rp, key=lambda p: abs(p["x"] - 0.5))
        dref = {c_: mid.get(f"Service.Deflections.AllCases[{i}].deltaY[0]") for i, c_ in enumerate(("PS", "SW"))}
        d = res[key].deflection
        print(f"   midspan camber: PS ours {d['ps_in']:.4f} / {dref['PS']:.4f}   SW ours {d['sw_in']:.4f} / {dref['SW']:.4f}")

    print("-- In-place service")
    labels = match(ip_ref["ServiceResults"], res["inplace"].combos, "M")
    for ci, combo in enumerate(ip_ref["ServiceResults"]):
        rows = res["inplace"].combos[labels[ci]]
        rp = combo["points"]
        tag = labels[ci]
        row_cmp(f"[{tag}] M", [(p["x"], ours(rows, p["x"])["M"] * kf, p["Mz"]) for p in rp], out=report, tol_abs=100)
        if ci == 0:
            row_cmp("P (final)", [(p["x"], ours(rows, p["x"])["P"], -p["reinf.PrestressForce"]) for p in rp], out=report, tol_abs=100)
            for k in ("ES", "CR", "SH", "RE", "fcir", "fcds"):
                row_cmp(f"loss {k}", [(p["x"], ours(rows, p["x"])["loss_" + k], p.get("Losses." + k)) for p in rp if p.get("Losses." + k) is not None], out=report, tol_abs=5)
        row_cmp(f"[{tag}] tension", [(p["x"], ours(rows, p["x"])["tension"], p.get("Service.AllStresses[0].Tension")) for p in rp], out=report, tol_abs=5)
        row_cmp(f"[{tag}] comp total", [(p["x"], ours(rows, p["x"])["comp_total"], p.get("Service.AllStresses[0].CompressionTotal")) for p in rp], out=report, tol_abs=5)
        row_cmp(f"[{tag}] comp sustained", [(p["x"], ours(rows, p["x"])["comp_sustained"], p.get("Service.AllStresses[0].CompressionSustained")) for p in rp], out=report, tol_abs=5)
        row_cmp(f"[{tag}] topping comp", [(p["x"], ours(rows, p["x"])["topping_comp_total"], p.get("Service.AllStresses[1].CompressionTotal")) for p in rp], out=report, tol_abs=5)
        row_cmp(f"[{tag}] topping tension", [(p["x"], ours(rows, p["x"]).get("topping_tension", 0.0), p.get("Service.AllStresses[1].Tension")) for p in rp], out=report, tol_abs=5)

    print("-- In-place strength")
    slabels = match(ip_ref["StrengthResults"], res["inplace"].strength, "Mu")
    cap = res["inplace"].capacity
    for ci, combo in enumerate(ip_ref["StrengthResults"]):
        rows = res["inplace"].strength[slabels[ci]]
        # positive-moment span only: overhang (negative moment) capacities are not modelled
        a0, a1 = dt.bearing_start / dt.length, 1 - dt.bearing_end / dt.length
        rp = [p for p in combo["points"] if a0 - 1e-9 <= p["x"] <= a1 + 1e-9]
        tag = slabels[ci]
        row_cmp(f"[{tag}] Mu", [(p["x"], ours(rows, p["x"])["Mu"] * kf, p["Mz"]) for p in rp], out=report, tol_abs=100)
        row_cmp(f"[{tag}] Vu", [(p["x"], ours(rows, p["x"])["Vu"] * kf, p["Vy"]) for p in rp], out=report, tol_abs=10)
        if ci == 0:
            row_cmp("phiMn", [(p["x"], cap[idx[round(p["x"], 9)]]["phiMn"] * kf, p.get("Strength.Flexure.PhiMnz")) for p in rp], out=report, tol_abs=100)
            row_cmp("fps", [(p["x"], cap[idx[round(p["x"], 9)]]["flex_fps"], p.get("Strength.Flexure.Fps")) for p in rp if p["x"] > 0], out=report, tol_abs=10)
            row_cmp("Mcr", [(p["x"], solver.cracking_moment(idx[round(p['x'], 9)], res["inplace"]) * kf, p.get("Cracking.CrackingMoment")) for p in rp if 0 < p["x"] < 1], out=report, tol_abs=100)
            row_cmp("shear d", [(p["x"], ours(rows, p["x"])["d_shear"], p.get("Strength.Shear.Dv")) for p in rp], out=report, tol_abs=0.01)
            row_cmp("Vcw", [(p["x"], ours(rows, p["x"])["Vcw"], p.get("Strength.Shear.Vcw")) for p in rp], out=report, tol_abs=10)
        row_cmp(f"[{tag}] Vci", [(p["x"], ours(rows, p["x"])["Vci"], p.get("Strength.Shear.Vci")) for p in rp if 0.001 < p["x"] < 0.999], out=report, tol_abs=10)
        row_cmp(f"[{tag}] phiVn", [(p["x"], ours(rows, p["x"])["phiVn"] * kf, p.get("Strength.Shear.PhiVn")) for p in rp if 0.001 < p["x"] < 0.999], out=report, tol_abs=10)
        row_cmp(f"[{tag}] vuh", [(p["x"], ours(rows, p["x"])["vuh"], p.get("Strength.HorizontalShear.vuh")) for p in rp], out=report, tol_abs=0.1)

    print("-- Deflection (midspan, in-place)")
    mid = min(ip_ref["ServiceResults"][1]["points"] if len(ip_ref["ServiceResults"]) > 1 else ip_ref["ServiceResults"][0]["points"], key=lambda p: abs(p["x"] - 0.5))
    d = res["inplace"].deflection
    names = {"PS": ("base_ps_in", "ps"), "SW": ("base_sw_in", "sw"), "Dt": ("base_topping_in", "topping"), "Dc": ("base_dc_in", "dl")}
    for i in range(9):
        lc = mid.get(f"Service.Deflections.AllCases[{i}].loadCase")
        val = mid.get(f"Service.Deflections.AllCases[{i}].deltaY[0]")
        if lc in names and val:
            k, mk = names[lc]
            print(f"   {lc:3s} ours {d[k] * d['multipliers'][mk]:9.4f}  eriksson {val:9.4f}")
    print(f"   dead long-term ours {d['dead_longterm_in']:.4f}  eriksson {mid.get('Service.Deflections.DeadLoad.deltaY[0]'):.4f}")

    print("-- Summary (Eriksson load-table values)")
    s = res["inplace"].summary
    rs = ref["summary"]
    pairs = [("flexure_util", s["flexure_util"], rs["flexure_util"]),
             ("Mu kip-ft", s["Mu_max"] * kf / 12000, rs["mu_kft"]),
             ("phiMn kip-ft", s["phiMn_at_util"] * kf / 12000, rs["phi_mn_kft"]),
             ("fps ksi", s["fps_mid"] / 1000, rs["fps_ksi"]),
             ("Vu kip", s["Vu_max_pos"] * kf / 1000, rs["vu_k"]),
             ("Vs req max kip", s["Vs_req_max"] * kf / 1000, rs["vs_req_k"]),
             ("vuh psi", s["vuh_max"], rs["vuh_psi"]),
             ("ft (controlling) psi", s["ft_ctrl_psi"], rs["ft_psi"]),
             ("fc total psi", s["fc_total_psi"], rs["fc_total_psi"]),
             ("fc sustained psi", s["fc_sust_psi"], rs["fc_sust_psi"]),
             ("defl total in", s["defl_total_down_in"], rs["defl_total_in"]),
             ("defl live in", s["defl_live_in"], rs["defl_live_in"])]
    if rs["vs_req_k"] > 0:
        pairs += [("shear util @Vs max", s["shear_util_at_vs_max"], rs["shear_util"]),
                  ("phiVn kip @Vs max", s["phiVn_at_vs_max"] * kf / 1000, rs["phi_vn_k"])]
    for name, o, e in pairs:
        diff = o - e
        print(f"   {name:18s} ours {o:10.3f}  eriksson {e:10.3f}  diff {diff:+9.3f}")
    print(f"   (governing shear: util {s['shear_util']:.3f} at x/L {s['shear_at_xr']:.3f}, Vu {s['shear_Vu'] / 1000:.1f} k, phiVn {s['shear_phiVn'] / 1000:.1f} k)")
    print(f"   class ours {s['service_class']}  eriksson {rs['service_class']}")
    print("   messages:", res["inplace"].messages)
    print("   eriksson :", rs["messages"])

    for key in a.detail:
        st, ci, k = key.split(":")  # e.g. InPlace:0:Strength.Shear.Vci
        print("detail", key)
        for p in ref["stages"][st][("StrengthResults" if k.startswith("Strength") or k == "Vy" else "ServiceResults")][int(ci)]["points"][:20]:
            print(f"  {p['x']:.4f} {p.get(k)}")


if __name__ == "__main__":
    main()
