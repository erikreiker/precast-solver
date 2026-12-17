"""Text / CSV / JSON output of a solver run (engineering units: ft, kip, kip-ft, psi, in)."""
import csv
import json
import math


def _k(v):
    return v / 1000.0


def _kft(v):
    return v / 12000.0


def text_report(dt, solver, res, tenth_points=True):
    s = res["inplace"].summary
    out = []
    w = out.append
    span_ft = dt.span / 12
    w(f"{dt.shape.kind.upper()}: {dt.name}")
    pulls = sorted({q.pull if q.pull is not None else dt.strand_steel.pull for q in dt.strands})
    w(f"  Length {dt.length / 12:.2f} ft, span {span_ft:.2f} ft, {len(dt.strands)} strands "
      f"({', '.join(sorted({f'{q.diameter:g}' for q in dt.strands}))} in, Aps {dt.aps:.3f} in2), "
      f"pull {', '.join(f'{p:.2f}' for p in pulls)} fpu")
    w("  " + dt.shape.describe())
    if dt.topping.present:
        h = f", haunch {dt.topping.haunch_thickness:g} in" if dt.topping.haunch_thickness else ""
        w(f"  Topping {dt.topping.thickness:g} in x {dt.topping.width:g} in{h}, f'c {dt.topping.concrete.fc:g} psi (composite)")
    debond = [q for q in dt.strands if q.debond_start or q.debond_end]
    if debond:
        w(f"  Debonded: {len(debond)} strands ({', '.join(sorted({f'{q.debond_start:g}/{q.debond_end:g} in' for q in debond}))})")
    draped = [q for q in dt.strands if q.profile]
    if draped:
        pts = sorted({(round(x / 12, 2), round(y, 2)) for q in draped for x, y in q.profile[1:-1]})
        w(f"  Draped: {len(draped)} strands, drape points " + ", ".join(f"{x:g} ft @ {y:g} in" for x, y in pts))
    if dt.bars:
        reb = [b for b in dt.bars if b.kind == "rebar"]
        msh = [b for b in dt.bars if b.kind == "mesh"]
        if reb:
            w(f"  Mild steel: {len(reb)} bars, As {sum(b.area for b in reb):.2f} in2, fy {dt.rebar_steel.fy:g} psi"
              f" (heights {', '.join(sorted({f'{b.y:g}' for b in reb}))} in)")
        if msh:
            w(f"  Mesh: {len(msh)} wires, As {sum(b.area for b in msh):.2f} in2, fy {dt.mesh_steel.fy:g} psi")
    if dt.stirrup_zones:
        w("  Stirrups: " + "; ".join(f"{z.av:g} in2 @ {z.spacing:g} in from {z.start / 12:.2f} ft over {z.length / 12:.2f} ft"
                                     + (" (both ends)" if z.symmetric else "") for z in dt.stirrup_zones))
    if dt.point_moments:
        w("  Point moments: " + "; ".join(f"{pm.x / 12:g} ft: " + ", ".join(f"{k} {v / 12000:g} kip-ft" for k, v in pm.M.items() if v)
                                          for pm in dt.point_moments))
    if solver.pattern:
        w("  Pattern live load: live load also on the span alone and on the overhangs alone")
    w(f"  f'c {dt.concrete.fc:g} psi, f'ci {dt.concrete.fci:g} psi, Ec {solver.Ec:,.0f}, Eci {solver.Eci:,.0f} psi")
    for msg in dt.warnings:
        w("  WARNING: " + msg)
    if solver.per_foot != 1.0:
        w(f"  Forces and capacities are for the whole {12 / solver.per_foot:g} in slab; per foot of width multiply by {solver.per_foot:.4f}")
    w("  Strength combinations: " + "; ".join(c.label for c in dt.criteria.strength_combos if c.include))
    w("")
    _key_results(dt, solver, res, w)
    ilab = "I_eff (in4)" if dt.unsymmetric_bending else "    I (in4)"
    w(f"SECTION PROPERTIES            A (in2)   yb (in) {ilab}    Sb (in3)    St (in3)")
    for lab, p in (("Precast gross", solver.nc_gross), ("Precast transformed", solver.nc),
                   ("Composite gross", solver.comp_gross), ("Composite transformed", solver.comp)):
        w(f"  {lab:24s} {p.A:9.1f} {p.yb:9.3f} {p.I:11.0f} {p.Sb:11.1f} {p.St:11.1f}")
    u = getattr(solver.nc, "u", None)
    if u is not None:
        w(f"  Unsymmetric bending: Izz {u.Izz:.0f}, Iyy {u.Iyy:.0f}, Izy {u.Izy:.0f} in4; I_eff = Izz - Izy^2/Iyy for vertical load")
    w(f"  V/S {solver.vs_ratio:.3f} in, self weight {solver.w_sw * 12:.0f} plf, topping {solver.w_top * 12:.0f} plf")
    w("")
    mid = res["inplace"].combos[next(iter(res["inplace"].combos))]
    m = min(mid, key=lambda r: abs(r["xr"] - 0.5))
    w("PRESTRESS LOSSES AT MIDSPAN (PCI Design Handbook)")
    w(f"  ES {m['loss_ES']:.0f}  CR {m['loss_CR']:.0f}  SH {m['loss_SH']:.0f}  RE {m['loss_RE']:.0f} psi  ->  "
      f"total {m['loss_TL']:.0f} psi ({m.get('loss_ratio', m['loss_TL'] / solver.fpj()) * 100:.1f}%), fse {m['fse']:.0f} psi, "
      f"Pe {_k(m['P']):.1f} kip")
    w("")
    for key in ("transfer", "stripping", "transportation", "erection", "construction"):
        if key not in res:
            continue
        r = res[key].summary
        w(f"{key.upper():14s} max tension {r['max_tension_psi']:6.0f} / {r['tension_limit_psi']:5.0f} psi at x/L {r['tension_at_xr']:.3f};"
          f"  max compression {r['max_compression_psi']:6.0f} / {r['compression_limit_psi']:5.0f} psi at x/L {r['compression_at_xr']:.3f}")
        if r.get("As_req_max"):
            w(f"{'':14s} bonded reinforcement for the tension (ACI 24.5.3.2.1): {r['As_req_at_short']:.2f} in2 required, "
              f"{r['As_prov_at_req']:.2f} in2 developed at the governing point -> {'ok' if r['tension_ok'] else 'NOT ENOUGH'}")
    w("")
    w("IN-PLACE SERVICE")
    w(f"  Bottom tension {s['ft_psi']:.0f} psi ({s['ft_combo']}, x/L {s['ft_at_xr']:.2f}) -> Class {s['service_class']}"
      f"  (U <= {s['class_u_limit_psi']:.0f}, T <= {s['class_t_limit_psi']:.0f}); max tension any fibre {s['ft_any_psi']:.0f} psi")
    if "topping_ft_psi" in s:
        w(f"  Topping tension {s['topping_ft_psi']:.0f} psi ({s['topping_ft_combo']}, x/L {s['topping_ft_at_xr']:.2f}; "
          f"U <= {s['topping_class_u_limit_psi']:.0f}, T <= {s['topping_class_t_limit_psi']:.0f})")
    if s.get("service_class_from", "precast, bottom") != "precast, bottom":
        w(f"  Class {s['service_class']} from the {s['service_class_from']} tension {s['service_class_ft_psi']:.0f} psi "
          f"(U <= {s['service_class_u_limit_psi']:.0f}, T <= {s['service_class_t_limit_psi']:.0f})")
    w(f"  Compression total {s['fc_total_psi']:.0f} / {s['fc_total_limit_psi']:.0f} psi, sustained {s['fc_sust_psi']:.0f} / {s['fc_sust_limit_psi']:.0f} psi")
    if "topping_fc_total_psi" in s:
        w(f"  Topping compression total {s['topping_fc_total_psi']:.0f} / {s['topping_fc_total_limit_psi']:.0f} psi, "
          f"sustained {s['topping_fc_sust_psi']:.0f} / {s['topping_fc_sust_limit_psi']:.0f} psi"
          f"{'  -> EXCEEDED' if s['topping_fc_total_psi'] > s['topping_fc_total_limit_psi'] or s['topping_fc_sust_psi'] > s['topping_fc_sust_limit_psi'] else ''}")
    if s.get("delta_fps_psi"):
        w(f"  Cracked section: delta fps {s['delta_fps_psi'] / 1000:.1f} ksi (Class C limit 36 ksi)")
    w("")
    w("IN-PLACE STRENGTH")
    w(f"  Flexure  Mu {_kft(s['Mu_max']):.1f} kip-ft, phiMn {_kft(s['phiMn_mid']):.1f} kip-ft (midspan), "
      f"Mu/phiMn {s['flexure_util']:.3f} at x/L {s['flexure_at_xr']:.2f} ({s['flexure_combo']}); fps (T/Aps) {s['fps_mid'] / 1000:.1f} ksi")
    w(f"           1.2 Mcr = {_kft(1.2 * s['Mcr_mid']):.1f} kip-ft {'<=' if 1.2 * s['Mcr_mid'] <= s['phiMn_mid'] else '>'} phiMn")
    neg = [(c["phiMn_neg"], solver.xr[j]) for j, c in enumerate(res["inplace"].capacity) if "phiMn_neg" in c]
    if neg:
        mu_n = min(r["Mu"] for rr in res["inplace"].strength.values() for r in rr)
        w(f"  Hogging  Mu,min {_kft(mu_n):.1f} kip-ft; phiMn- {_kft(max(neg)[0]):.1f} to {_kft(min(neg)[0]):.1f} kip-ft "
          f"(compression block at the bottom, strands and bars in tension)")
    mild = max((c.get("flex_As", 0.0) for c in res["inplace"].capacity), default=0.0)
    if mild:
        w(f"  Mild steel in flexure: up to {mild:.2f} in2 developed in tension")
    w(f"  Shear    Vu,max {_k(s['Vu_max']):.1f} kip; governing Vu/phiVn {s['shear_util']:.3f} at x/L {s['shear_at_xr']:.3f} "
      f"(Vu {_k(s['shear_Vu']):.1f}, phiVn {_k(s['shear_phiVn']):.1f} kip); Vs req'd max {_k(s['Vs_req_max']):.1f} kip")
    if solver.has_topping:
        v = s["vuh_max"]
        tier = ("smooth, no ties (<= phi 80)" if v <= 60 else "minimum ties, roughened (<= phi 260)" if v <= 195
                else "ties per 16.4.4.2(c) (<= phi 500)" if v <= 375 else "exceeds phi 500: shear friction")
        w(f"  Horizontal shear vuh {v:.1f} psi -> {tier}")
    t_max = max((abs(r.get("Tu", 0.0)) for rr in res["inplace"].strength.values() for r in rr), default=0.0)
    if t_max > 0:
        at = max(r.get("At_s_req", 0.0) for rr in res["inplace"].strength.values() for r in rr)
        al = max(r.get("Al_req", 0.0) for rr in res["inplace"].strength.values() for r in rr)
        w(f"  Torsion ({dt.criteria.torsion_method}) Tu,max {_kft(t_max):.1f} kip-ft; At/s req'd {at * 12:.3f} in2/ft per leg, Al {al:.2f} in2")
    av = max(r.get("Av_req_per_in", 0.0) for rr in res["inplace"].strength.values() for r in rr)
    avm = max(r.get("Av_min_per_in", 0.0) for rr in res["inplace"].strength.values() for r in rr)
    if av or avm:
        w(f"  Stirrups: Av/s required {av * 12:.3f} in2/ft, minimum {avm * 12:.3f} in2/ft (spacing <= 0.75h <= 24 in)")
    if dt.stirrup_zones or dt.stirrup_av_per_in:
        short = [r for rr in res["inplace"].strength.values() for r in rr
                 if r["Av_prov_per_in"] < max(r["Av_req_per_in"], r["Av_min_per_in"]) - 1e-12]
        w(f"  Stirrups provided: Av/s {min(r['Av_prov_per_in'] for rr in res['inplace'].strength.values() for r in rr) * 12:.3f} to "
          f"{max(r['Av_prov_per_in'] for rr in res['inplace'].strength.values() for r in rr) * 12:.3f} in2/ft; "
          + (f"short of required/minimum at {len(short)} points" if short else "required and minimum met"))
    vp = max((r.get("Vp", 0.0) for rr in res["inplace"].strength.values() for r in rr), default=0.0)
    if vp:
        w(f"  Draped strands: Vp up to {_k(vp):.1f} kip added to Vcw")
    w("")
    w("DEFLECTION (in, + up)")
    w(f"  Release camber {s['release_camber_in']:.2f}, at erection {s['erection_camber_in']:.2f}, long-term dead {s['defl_dead_longterm_in']:.2f}")
    w(f"  Live {s['defl_live_in']:.2f} (allow {s['defl_live_allow_in']:.2f}, L/{dt.span / abs(s['defl_live_in']) if s['defl_live_in'] else math.inf:.0f}), "
      f"total {s['defl_total_in']:.2f} (allow {s['defl_total_allow_in']:.2f})")
    w("")
    if tenth_points:
        w("TENTH POINTS (in-place, governing combinations)")
        w("   x/L    Mu k-ft  phiMn k-ft   Vu k  phiVn k   Vci k   Vcw k  f_bot psi  f_top psi    fse ksi")
        strength = res["inplace"].strength
        cap = res["inplace"].capacity
        for t in [i / 10 for i in range(11)]:
            j = min(range(len(solver.xr)), key=lambda q: abs(solver.xr[q] - t))
            mu = max((rows[j] for rows in strength.values()), key=lambda r: r["Mu"])
            vu = max((rows[j] for rows in strength.values()), key=lambda r: abs(r["Vu"]))
            fb = max((rows[j]["f_bot"] for rows in res["inplace"].combos.values()))
            ft = min((rows[j]["f_top"] for rows in res["inplace"].combos.values()))
            fse = next(iter(res["inplace"].combos.values()))[j]["fse"]
            vci = vu["Vci"] if math.isfinite(vu["Vci"]) else float("nan")
            w(f"  {solver.xr[j]:5.2f} {_kft(mu['Mu']):9.1f} {_kft(cap[j]['phiMn']):10.1f} {_k(abs(vu['Vu'])):7.1f} {_k(vu['phiVn']):8.1f}"
              f" {_k(vci):7.1f} {_k(vu['Vcw']):7.1f} {fb:10.0f} {ft:10.0f} {fse / 1000:10.1f}")
        w("")
    msgs = [m for k in res if k != "extras" for m in res[k].messages]
    from . import checks as extra_checks
    for line in extra_checks.report_lines(res):
        w(line)
    if res.get("extras"):
        w("")
    w("MESSAGES" if msgs else "MESSAGES: none")
    for m_ in msgs:
        w("  - " + m_)
    w("")
    from .solver import checks
    cs = checks(res)
    w("CHECKS")
    from .products.results import check_rows
    for r in check_rows(res):
        u = f"{r['util']:5.2f}" if r["util"] is not None else "     "
        st = {"pass": "ok  ", "fail": "FAIL", "info": "note", "required": "REQ "}[r["status"]]
        w(f"  {st} {r['name']:30s} {u}  {r['detail']}".translate(ASCII))
    failed = [n for n, ok, _ in cs if not ok]
    stirrups = s["shear_util"] > 1.0
    w("")
    w("RESULT: " + ("FAIL (" + ", ".join(failed) + ")" if failed else "PASS" + (" - shear reinforcement required" if stirrups else "")))
    return "\n".join(out) + "\n"


ASCII = str.maketrans({"\u03c6": "phi", "\u2264": "<=", "\u2265": ">=", "\u00b2": "2", "\u2113": "l", "\u2013": "-",
                       "\u221a": "sqrt ", "\u0394": "d"})


def _key_results(dt, solver, res, w0):
    w = lambda s: w0(s.translate(ASCII))
    """Overall result, governing check and the product's highlights, first in the report."""
    from . import products
    from .products.results import summarize
    try:
        prod = products.for_member(dt)
    except KeyError:
        prod = None
    sm = summarize(prod, dt, solver, res)
    g = sm["governing"]
    title = prod.title if prod else dt.shape.kind
    head = {"pass": "PASS", "required": "PASS - reinforcement required", "fail": "FAIL"}[sm["verdict"]]
    w(f"RESULT: {head}" + (f"  - governing: {g['name']}"
      + (f", utilization {g['util']:.2f}" if g["util"] is not None else "") + f" ({g['detail']})" if g else ""))
    for rq in sm["required"]:
        w(f"  required: {rq['check']}: " + ", ".join(f"{k} {v:.3f}" if isinstance(v, float) else f"{k}" for k, v in
                                                     rq["required"].items()))
    w(f"KEY RESULTS ({title})")
    for h in sm["highlights"]:
        w(f"  {h['label']:24s} {h['value']:>14s}   {h['detail']}")
    w("")


def points_csv(solver, res, path):
    """Every analysis point, in-place, governing values across combinations."""
    strength, cap = res["inplace"].strength, res["inplace"].capacity
    combos = res["inplace"].combos
    with open(path, "w", newline="") as f:
        wr = csv.writer(f)
        wr.writerow(["x_ft", "x/L", "Mu_kft", "phiMn_kft", "Vu_k", "phiVn_k", "Vci_k", "Vcw_k", "Vs_req_k", "vuh_psi",
                     "fbot_max_psi", "ftop_min_psi", "fse_ksi", "P_k", "transfer_fbot_psi", "transfer_ftop_psi"])
        tr = res["transfer"].points
        for j, xr in enumerate(solver.xr):
            mu = max((rows[j] for rows in strength.values()), key=lambda r: r["Mu"])
            vu = max((rows[j] for rows in strength.values()), key=lambda r: abs(r["Vu"]))
            c0 = next(iter(combos.values()))[j]
            wr.writerow([f"{c0['x'] / 12:.3f}", f"{xr:.4f}", f"{_kft(mu['Mu']):.2f}", f"{_kft(cap[j]['phiMn']):.2f}",
                         f"{_k(abs(vu['Vu'])):.2f}", f"{_k(vu['phiVn']):.2f}",
                         f"{_k(vu['Vci']):.2f}" if math.isfinite(vu["Vci"]) else "", f"{_k(vu['Vcw']):.2f}",
                         f"{_k(max(r[j]['Vs_req'] for r in strength.values())):.2f}", f"{vu['vuh']:.1f}",
                         f"{max(r[j]['f_bot'] for r in combos.values()):.0f}", f"{min(r[j]['f_top'] for r in combos.values()):.0f}",
                         f"{c0['fse'] / 1000:.2f}", f"{_k(c0['P']):.1f}", f"{tr[j]['f_bot']:.0f}", f"{tr[j]['f_top']:.0f}"])


def summary_json(dt, res):
    out = {"name": dt.name}
    for k, v in res.items():
        if k == "extras":
            out[k] = v
            continue
        out[k] = {"summary": v.summary, "messages": v.messages}
    return json.dumps(out, indent=1, default=float)
