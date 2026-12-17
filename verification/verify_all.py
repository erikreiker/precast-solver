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
from dt_solver import shapes as shp  # noqa: E402
from dt_solver.ebf_import import load_ebf  # noqa: E402
from dt_solver.solver import DoubleTeeSolver  # noqa: E402

SUMMARY = [  # label, ours(summary), eriksson(summary key), scale, decimals
    ("Mu (kip-ft)", lambda s: s["Mu_max"] * s["_kf"] / 12000, "mu_kft", 1),
    ("phiMn (kip-ft)", lambda s: s["phiMn_at_util"] * s["_kf"] / 12000, "phi_mn_kft", 1),
    ("Mu/phiMn", lambda s: s["flexure_util"], "flexure_util", 3),
    # Eriksson's summary Fps: at its controlling flexure point (the same as ours: Mu/phiMn matches), from the
    # analysis governing there (hogging where Mu < 0), the strand force over the developed area
    # Ap = sum A f_dev/fpu (README 19), compared as is
    ("fps (ksi)", lambda s: s["fps_dev_at_util"] / 1000, "fps_ksi", 1),
    ("Vu (kip)", lambda s: s["Vu_max_pos"] * s["_kf"] / 1000, "vu_k", 1),
    # Eriksson's summary Vs req'd is the Vs at the point needing the largest Av/s for strength, Vs / (fy d)
    # (README, "Eriksson behaviours reproduced deliberately"): a hogging point next to a bearing can have the
    # largest Vs but, with its deeper d (item 5), less Av/s
    ("Vs req'd (kip)", lambda s: s["Vs_req_at_av_max"] * s["_kf"] / 1000, "vs_req_k", 1),
    ("vuh (psi)", lambda s: s["vuh_max"], "vuh_psi", 1),
    # Eriksson's summary tension is the controlling one of the precast (any fibre) and the composite topping (the
    # larger fraction of its own Class U limit; README 33), reported with that concrete's limits: dt_solver's
    # ft_ctrl_* (the label is kept from when only the precast was compared)
    ("ft any fibre (psi)", lambda s: s["ft_ctrl_psi"], "ft_psi", 0),
    ("ft Class U limit (psi)", lambda s: s["ft_ctrl_u_limit_psi"], "class_u_limit_psi", 0),
    ("ft Class T limit (psi)", lambda s: s["ft_ctrl_t_limit_psi"], "class_t_limit_psi", 0),
    # Eriksson's summary compression is the controlling one of the precast and the composite topping (the
    # larger fraction of its own limit; README 26): dt_solver reports the same (fc_*_ctrl_*), and its limit
    ("fc total (psi)", lambda s: s["fc_total_ctrl_psi"], "fc_total_psi", 0),
    ("fc total limit (psi)", lambda s: s["fc_total_ctrl_limit_psi"], "fc_total_limit_psi", 0),
    ("fc sustained (psi)", lambda s: s["fc_sust_ctrl_psi"], "fc_sust_psi", 0),
    ("fc sustained limit (psi)", lambda s: s["fc_sust_ctrl_limit_psi"], "fc_sust_limit_psi", 0),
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


def worst_abs(pairs):
    """The largest |ours - Eriksson| (cracked fractions)."""
    return max((abs(a - b) for a, b in pairs if a is not None and b is not None), default=0.0)


class At(tuple):
    """An (ours, Eriksson) pair that also says where it was taken: x (Eriksson's x / L) and the combination or
    stage. It unpacks as a plain pair; verify_corpus.py reports the worst pair's place."""

    def __new__(cls, a, b, x=None, where=""):
        t = tuple.__new__(cls, (a, b))
        t.x, t.where = x, where
        return t


class FlagCount(float):
    """Points where crack control is required in one program and not the other; `edge` the ones that differ
    only at one of the flag's two thresholds: ACI 24.3.2's 20 ksi (at_20ksi: ours, Eriksson's delta fps,
    combination, x) or the Class T limit (at_class_t: ours, Eriksson's bottom tension, combination, x)."""

    def __new__(cls, n, edge=()):
        v = float.__new__(cls, n)
        v.edge = list(edge)
        v.beyond = n - len(v.edge)            # differences not explained that way
        v.ours, v.theirs = (v.edge[0][0], v.edge[0][1]) if v.edge else (None, None)
        return v


def at_20ksi(o, p):
    """The crack-control flags of a point differ only because delta fps straddles ACI 24.3.2's 20 ksi: both
    programs Class C there (Eriksson's ServiceClass; dt_solver's bottom stress above Eriksson's Class T limit,
    the same limit) and the two delta fps within the delta fps rows' own tolerance of each other (0.1 % of
    max(|Eriksson|, 1000 psi)). Eriksson's in-place moments carry the round-off of its frame analysis (up to
    ~2e-5 of the largest moment, README 17), which delta fps amplifies about fivefold near 20 ksi on a
    girder: such a point's flag follows the round-off (Eriksson's own flag flips with Ec + 1 psi), README 17."""
    e = p.get("Service.DeltaFps")
    lim = p.get("Service.AllStresses[0].ClassTTensionLimit")
    if e is None or lim is None or p.get("Service.ServiceClass") != "C" or o.get("f_bot", 0.0) <= lim:
        return False
    d = o.get("delta_fps", 0.0)
    if (d > 20000.0) == (e > 20000.0):
        return False
    return abs(d - e) <= POINT_TOL["delta fps (crack-control points)"] * max(abs(e), 1000.0)


def at_class_t(o, p):
    """The crack-control flags of a point differ only because the bottom tension straddles the Class T limit
    (Class C beyond it, ACI 24.5.2.1; the flag's other threshold): both delta fps above 20 ksi, Eriksson's
    class following its own bottom tension there (ServiceClass "C" exactly where Tension > ClassTTensionLimit)
    and dt_solver's bottom stress within 0.1 % of that limit of Eriksson's (at_20ksi's relative tolerance).
    The same round-off of Eriksson's moment (README 17) moves its bottom tension: on "DT 60ft class C boundary
    point load" Eriksson's own class and flag flip with Ec + 2 or 3 psi or Ec - 2 or 3 psi (tension 848.48 to
    848.54 psi about the 848.53 psi limit), dt_solver's exact statics giving 848.528 (Class T)."""
    e = p.get("Service.DeltaFps")
    t = p.get("Service.AllStresses[0].Tension")
    lim = p.get("Service.AllStresses[0].ClassTTensionLimit")
    if e is None or t is None or lim is None or e <= 20000.0 or o.get("delta_fps", 0.0) <= 20000.0:
        return False
    cls_e = p.get("Service.ServiceClass") == "C"
    fb = o.get("f_bot", 0.0)
    if cls_e != (t > lim) or cls_e == (fb > lim):
        return False
    return abs(fb - t) <= POINT_TOL["delta fps (crack-control points)"] * lim


def match(ref_combos, ours_by_label, mkey, idx, kf, tkey=None):
    """Pair Eriksson combinations with ours by their moment diagrams (Eriksson's list order differs), and by
    their torque diagrams (tkey vs Eriksson's Mx) where those are given: pattern live load on a ledge gives
    two combinations with one moment diagram and opposite torques."""
    out = []
    for combo in ref_combos:
        pts = combo["points"][::10]

        def dist(lab):
            rows = ours_by_label[lab]
            d = sum(abs(rows[idx[round(p["x"], 9)]][mkey] * kf - p["Mz"]) for p in pts)
            if tkey:
                d += sum(abs(rows[idx[round(p["x"], 9)]].get(tkey, 0.0) * kf - p["Mx"]) for p in pts if "Mx" in p)
            return d
        out.append(min(ours_by_label, key=dist))
    return out


def run_case(ebf, ref, ref_dir=None):
    """ref_dir: where the case's sibling references (<case>.cracked.json) are; default verification\\reference
    (verify_corpus.py passes the corpus folder)."""
    dt = load_ebf(ebf)
    xs = sorted({p["x"] for st in ("InPlace", "Transfer") for p in ref["stages"][st]["ServiceResults"][0]["points"]})
    # Eriksson's in-place points: the in-place cracked fractions are maxima over these alone (README 17)
    xip = [p["x"] for p in ref["stages"]["InPlace"]["ServiceResults"][0]["points"]]
    s = DoubleTeeSolver(dt, locations=xs, inplace_locations=xip)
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
            # manual losses: the stage's percentage (loss_ratio; with mixed pulls the reported TL is a percentage
            # of the count-weighted present mean, not of the area-weighted fpj, README 3 (d))
            ours = (mid["loss_ratio"] if "loss_ratio" in mid else mid["loss_TL"] / s.fpj()) * 100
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
        [At(res["transfer"].points[idx[round(p['x'], 9)]]["compression"], p.get("Service.AllStresses[0].CompressionTotal"),
            p["x"], "Transfer compression") for p in tr], 50)
    # release reinforcement (ACI 24.5.3.2.1): required where the tension exceeds the limit, and provided
    tr_rows = [(res["transfer"].points[idx[round(p['x'], 9)]], p) for p in tr]
    if any(p.get("Service.RequiredTensionSteel", 0) > 0 or p.get("Service.ProvidedTensionSteel", 0) > 0 for _, p in tr_rows):
        pts["release As required"] = worst_rel([At(o["As_req"], p.get("Service.RequiredTensionSteel"), p["x"], "Transfer")
                                               for o, p in tr_rows], 0.05)
        pts["release As provided"] = worst_rel([At(o["As_prov"], p.get("Service.ProvidedTensionSteel"), p["x"], "Transfer")
                                                for o, p in tr_rows if o["As_req"] > 0], 0.05)
    # every stage before the in-place one (release, stripping, transportation and erection when the case
    # includes them, construction): compression and tension at every point
    es = []
    for stage, key in (("Transfer", "transfer"), ("Stripping", "stripping"), ("Transportation", "transportation"),
                       ("Erection", "erection"), ("Construction", "construction")):
        if key in res and ref["stages"].get(stage, {}).get("ServiceResults"):
            for p in ref["stages"][stage]["ServiceResults"][0]["points"]:
                if round(p["x"], 9) not in idx:   # handling stages: Eriksson adds the stage's lift points
                    continue
                o = res[key].points[idx[round(p["x"], 9)]]
                es += [At(o["compression"], p.get("Service.AllStresses[0].CompressionTotal"), p["x"], stage + " compression"),
                       At(o["tension"], p.get("Service.AllStresses[0].Tension"), p["x"], stage + " tension")]
    pts["transfer..construction stresses"] = worst_rel(es, 50)
    labels = match(ref["stages"]["InPlace"]["ServiceResults"], ip.combos, "M", idx, kf)
    pr = []
    for ci, combo in enumerate(ref["stages"]["InPlace"]["ServiceResults"]):
        rows_o = ip.combos[labels[ci]]
        for p in combo["points"]:
            o = rows_o[idx[round(p["x"], 9)]]
            c = combo.get("label") or labels[ci]
            pr += [At(o["tension"], p.get("Service.AllStresses[0].Tension"), p["x"], c + " tension"),
                   At(o["comp_total"], p.get("Service.AllStresses[0].CompressionTotal"), p["x"], c + " compression")]
    pts["in-place stresses"] = worst_rel(pr, 50)
    if s.has_topping:
        # composite topping (Eriksson's AllStresses[1]): compression at its top, total and sustained (README 26)
        tp, tt = [], []
        for ci, combo in enumerate(ref["stages"]["InPlace"]["ServiceResults"]):
            rows_o = ip.combos[labels[ci]]
            for p in combo["points"]:
                o = rows_o[idx[round(p["x"], 9)]]
                c = combo.get("label") or labels[ci]
                tp += [At(o["topping_comp_total"], p.get("Service.AllStresses[1].CompressionTotal"), p["x"], c + " total"),
                       At(o["topping_comp_sustained"], p.get("Service.AllStresses[1].CompressionSustained"), p["x"],
                          c + " sustained")]
                # and its tension there under a hogging composite moment (README 33)
                tt.append(At(o["topping_tension"], p.get("Service.AllStresses[1].Tension"), p["x"], c))
        pts["topping compression (every combination)"] = worst_rel(tp, 50)
        pts["topping tension (every combination)"] = worst_rel(tt, 50)
    sl = match(ref["stages"]["InPlace"]["StrengthResults"], ip.strength, "Mu", idx, kf, tkey="Tu")
    st0 = ref["stages"]["InPlace"]["StrengthResults"][0]["points"]
    c0 = ref["stages"]["InPlace"]["StrengthResults"][0].get("label") or sl[0]
    pts["phiMn along member"] = worst_rel([At(ip.capacity[idx[round(p['x'], 9)]]["phiMn"] * kf, p.get("Strength.Flexure.PhiMnz"), p["x"], c0)
                                           for p in st0 if inspan(p["x"])], 1e5)
    pts["phiVn along member"] = worst_rel([At(ip.strength[sl[0]][idx[round(p['x'], 9)]]["phiVn"] * kf, p.get("Strength.Shear.PhiVn"), p["x"], c0)
                                           for p in st0 if inspan(p["x"])], 1e3)
    pts["final prestress force"] = worst_rel([At(next(iter(ip.combos.values()))[idx[round(p['x'], 9)]]["P"], -p["reinf.PrestressForce"], p["x"])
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
                c, x = combo.get("label") or sl[ci], p["x"]
                hs["horizontal shear vuh"].append(At(o["vuh"], g("vuh"), x, c))
                hs["horizontal shear Av required"] += [At(o["hs_Av_req_rough_ft"], g("AvRequiredRoughened"), x, c + " roughened"),
                                                       At(o["hs_Av_req_smooth_ft"], g("AvRequiredSmooth"), x, c + " smooth"),
                                                       At(o["hs_Av_min_ft"], g("AvMinimum"), x, c + " minimum")]
                hs["horizontal shear phiVnh max"] += [At(o["hs_phiVnh_max_rough"], g("VnhMaxRoughened"), x, c + " roughened"),
                                                      At(o["hs_phiVnh_max_smooth"], g("VnhMaxSmooth"), x, c + " smooth")]
        floors = {"horizontal shear vuh": 1.0, "horizontal shear Av required": 0.01, "horizontal shear phiVnh max": 1e3}
        for k, v in hs.items():
            pts[k] = worst_rel(v, floors[k])   # interface values are whole-member (hollow core too)
    # torsion (Strength.Torsion.*), every strength combination, wherever Eriksson reports torsion
    sr = ref["stages"]["InPlace"]["StrengthResults"]
    if any("Strength.Torsion.Ati" in p for combo in sr for p in combo["points"]):
        tq = {"torsion At/s required": [], "torsion Al required": [], "torsion Tc / Tmin": [], "torsion Tu": []}
        for ci, combo in enumerate(sr):
            rows_o = ip.strength[sl[ci]]
            for p in combo["points"]:
                if not inspan(p["x"]) or "Strength.Torsion.Ati" not in p:
                    continue
                o = rows_o[idx[round(p["x"], 9)]]
                g = lambda k: p.get("Strength.Torsion." + k) or 0.0
                c, x = combo.get("label") or sl[ci], p["x"]
                if "Mx" in p:   # the torque diagram (references extracted with Mx)
                    tq["torsion Tu"].append(At(o["Tu"] * kf, p["Mx"], x, c))
                tq["torsion At/s required"].append(At(o["At_s_req"] * 12, g("Ati"), x, c))   # in2/ft per leg
                tq["torsion Al required"].append(At(o["Al_req"], g("Al"), x, c))
                if dt.criteria.torsion_method == "Slender" and "Strength.Torsion.TuMax" in p:
                    tq.setdefault("torsion TuMax (slender)", []).append(At(o.get("Tn_max_phi") or 0.0, g("TuMax"), x, c))
                if dt.criteria.torsion_method == "ACI" and o.get("Tu_max_eriksson") is not None and g("TuMax"):
                    tq.setdefault("torsion TuMax (ACI, Eriksson Ao)", []).append(At(o["Tu_max_eriksson"], g("TuMax"), x, c))
                if dt.criteria.torsion_method == "PCI" and "Strength.Torsion.TuMin" in p:
                    tq["torsion Tc / Tmin"].append(At(o["Tmin"] * kf, g("TuMin"), x, c + " Tmin"))
                    if p.get("Strength.Torsion.TorsionDesignRequired"):
                        tq["torsion Tc / Tmin"].append(At(o["Tc"] * kf, g("Tc"), x, c + " Tc"))
        floors = {"torsion At/s required": 0.005, "torsion Al required": 0.05, "torsion Tc / Tmin": 1e4,
                  "torsion TuMax (slender)": 1e4, "torsion TuMax (ACI, Eriksson Ao)": 1e4, "torsion Tu": 1e4}
        for k, v in tq.items():
            if v:
                pts[k] = worst_rel(v, floors[k])
    # crack control (Service.CrackControlRequired / DeltaFps / MaximumAllowableSpacing), every service combination
    flags = dfps = spac = 0
    dl, sp = [], []
    # flags differing only because the two delta fps straddle 20 ksi, or the two bottom tensions the Class T
    # limit, within their tolerance (README 17's round-off)
    edge = []
    for ci, combo in enumerate(ref["stages"]["InPlace"]["ServiceResults"]):
        rows_o = ip.combos[labels[ci]]
        for p in combo["points"]:
            o = rows_o[idx[round(p["x"], 9)]]
            req = bool(p.get("Service.CrackControlRequired", False))
            if req != o.get("crack_control", False):
                flags += 1
                if at_20ksi(o, p):
                    edge.append((o["delta_fps"], p.get("Service.DeltaFps"), labels[ci], p["x"]))
                elif at_class_t(o, p):
                    edge.append((o["f_bot"], p.get("Service.AllStresses[0].Tension"), labels[ci], p["x"]))
            if req:
                c = combo.get("label") or labels[ci]
                dl.append(At(o["delta_fps"], p.get("Service.DeltaFps"), p["x"], c))
                if o.get("crack_spacing_max") is not None:
                    sp.append(At(o["crack_spacing_max"], p.get("Service.MaximumAllowableSpacing"), p["x"], c))
    pts["crack control required (points differing)"] = FlagCount(flags, edge)
    if dl:
        pts["delta fps (crack-control points)"] = worst_rel(dl, 1000.0)
        pts["crack spacing limit"] = worst_rel(sp, 1.0)
    # cracked fraction f_k of every loading stage (Eriksson's Total.subResults[k].percentCracked, the same at
    # every point: Dnc, topping weight, composite dead load, transient loads; README 2, 17, 18), every
    # service combination, |f - f_E|, on every section type; the transient stage is f of the bilinear live
    # deflection (with the prestress's lateral bending at the bottom corner), also in a combination without
    # transient load (1.0D: README 17's rule for a stage that does not sag - from zero stress where the prestress
    # and the non-composite dead load alone crack the member, else 1 where it is cracked; the solver leaves it
    # None on the unsymmetric riser, not modelled). Dead-load stages without load are left out: no deflection
    # depends on them, and Eriksson's value there (1 once the member is cracked) is not modelled (README 18)
    d = ip.deflection
    sf = d.get("stage_cracked_fraction", {})
    fk = []
    for ci, combo in enumerate(ref["stages"]["InPlace"]["ServiceResults"]):
        for k, f in enumerate(sf.get(labels[ci], []), start=1):
            key = "Service.Deflections.Total.subResults[%d].percentCracked" % k
            if f is not None and any(key in p for p in combo["points"]):
                fk.append(At(f, max(p.get(key, 0.0) for p in combo["points"]), None,
                             "%s stage %d" % (combo.get("label") or labels[ci], k)))
    if fk:
        pts["cracked fraction f_k (every stage and combination)"] = worst_abs(fk)
    # girders, L beams and spandrels: live and total deflection at every point of every combination, cracked
    # or not (live: the floor live load L in the combination's cracked state, total: the combination's own
    # dead-load factors, its cracked dead-load stages and every transient load; README 17, 18, 22)
    px = {round(x / s.L, 9): j for j, x in enumerate(d["profile_x"])}
    lv, tv = [], []
    ledger = isinstance(dt.shape, (shp.LedgerShape, shp.SpandrelShape))
    for ci, combo in enumerate(ref["stages"]["InPlace"]["ServiceResults"] if ledger else []):
        lp = (d.get("live_profile_in") or {}).get(labels[ci])
        tp = (d.get("transient_profile_in") or d.get("live_profile_in") or {}).get(labels[ci], lp)
        dp = (d.get("dead_profile_by_combo_in") or {}).get(labels[ci], d["dead_profile_in"])
        for p in combo["points"]:
            j = px.get(round(p["x"], 9))
            if j is None or "Service.Deflections.Total.deltaY[0]" not in p:
                continue
            c = combo.get("label") or labels[ci]
            if lp is not None:
                # Eriksson reports LiveLoad.deltaY at every point (0 without live load); a point without the key
                # is an extraction gap, not a zero: extract_reference's flatten skips an object whose
                # RuntimeHelpers.GetHashCode it has already seen at that point (one point of "DT 60ft dry 35 10
                # days" and of the corpus's "HO IT ledge26 pattern heavy", whose AllCases[9].deltaY[0] holds it)
                lv.append(At(lp[j], p.get("Service.Deflections.LiveLoad.deltaY[0]"), p["x"], c))
            tv.append(At(dp[j] + (tp[j] if tp is not None else 0.0), p["Service.Deflections.Total.deltaY[0]"], p["x"], c))
    if tv:
        pts["live deflection along member (every combination)"] = worst_rel(lv, 0.01)
        pts["total deflection along member (every combination)"] = worst_rel(tv, 0.01)
    # cracking moment (Cracking.CrackingMoment, the same in every combination: the total moment cracking
    # the bottom fibre at fr, staged on a topped member whose non-composite load cracks the precast; README
    # 17) at every point dt_solver takes as sagging (its hogging Mcr cracks the top fibre); whole member
    st_rows = next(iter(ip.strength.values()))
    mcr = [At(s.cracking_moment(idx[round(p["x"], 9)], ip), p["Cracking.CrackingMoment"], p["x"])
           for p in ref["stages"]["InPlace"]["ServiceResults"][0]["points"]
           if "Cracking.CrackingMoment" in p and st_rows[idx[round(p["x"], 9)]]["Mu"] >= -1e-6]
    if mcr:
        pts["cracking moment Mcr (sagging points)"] = worst_rel(mcr, 1e5)
    # Eriksson's cracked analysis runs at every point: delta fps wherever it reports one > 0, and the I
    # of its cracked section there (SectionProperties.CompositeCracked.Izz, saved point by point in
    # reference\<case>.cracked.json by extract_cracked.py). At a hogging point (its Mz < 0) it cracks the
    # top (README 17): every delta fps either program reports there, negative ones included, and the
    # cracked I wherever Eriksson's delta fps is not 0 (the label "all Class C points" is historical: any
    # point with Eriksson's delta fps > 0, Class U ones too)
    crp = os.path.join(ref_dir or os.path.join(ROOT, "verification", "reference"),
                       os.path.splitext(os.path.basename(ebf))[0] + ".cracked.json")
    crk = json.load(open(crp, encoding="utf-8"))["combos"] if os.path.exists(crp) else None
    da, ic, dh, ih = [], [], [], []
    for ci, combo in enumerate(ref["stages"]["InPlace"]["ServiceResults"]):
        rows_o = ip.combos[labels[ci]]
        cpts = crk[ci]["points"] if crk is not None else []
        c = combo.get("label") or labels[ci]
        for k, p in enumerate(combo["points"]):
            e = p.get("Service.DeltaFps") or 0.0
            o = rows_o[idx[round(p["x"], 9)]]
            q = cpts[k] if k < len(cpts) else None
            q = q if q is not None and abs(q["x"] - p["x"]) < 1e-9 and "CompositeCracked.Izz" in q else None
            if p.get("Mz", 0.0) < 0 and (e or o["delta_fps"]):
                dh.append(At(o["delta_fps"], e, p["x"], c))
                if e and q is not None:
                    ih.append(At(o.get("Icr") or 0.0, q["CompositeCracked.Izz"], p["x"], c))
            if e <= 0:
                continue
            da.append(At(o["delta_fps"], e, p["x"], c))
            if q is not None:
                ic.append(At(o.get("Icr") or 0.0, q["CompositeCracked.Izz"], p["x"], c))
    if da:
        pts["delta fps (all Class C points)"] = worst_rel(da, 1000.0)
    if ic:
        pts["Icr (cracked points)"] = worst_rel(ic, 1.0)
    if dh:
        pts["delta fps (hogging points)"] = worst_rel(dh, 1000.0)
    if ih:
        pts["Icr (hogging points)"] = worst_rel(ih, 1.0)
    pts.update(loss_points(s, res, ref, idx))
    pts.update(strength_points(s, dt, ip, ref, idx, sl, kf, inspan))
    return dt, rows, pts


def strength_points(s, dt, ip, ref, idx, sl, kf, inspan):
    """Mu and Vc (Vci, Vcw) at every in-span point of every strength combination, and - at the user's
    discrete analysis points (Settings.AnalysisPoints) - Mu, Vc, phiMn and the final losses together."""
    sr = ref["stages"]["InPlace"]["StrengthResults"]
    mu, vc, vci, vcw = [], [], [], []
    user = {"Mu": [], "Vc": [], "phiMn": [], "loss": []}
    user_x = {round(x, 9) for x, r in zip(s.xr, ip.capacity) if r.get("user_point")}
    fpj = s.fpj()
    ip_rows = next(iter(ip.combos.values()))
    for ci, combo in enumerate(sr):
        rows_o = ip.strength[sl[ci]]
        for p in combo["points"]:
            if not inspan(p["x"]):
                continue
            o = rows_o[idx[round(p["x"], 9)]]
            g = lambda k: p.get("Strength.Shear." + k)
            c, x = combo.get("label") or sl[ci], p["x"]
            # Eriksson gives hollow-core Mu and Vc per foot of width but Vci and Vcw for the whole slab
            mu.append(At(o["Mu"] * kf, p["Mz"], x, c))
            vc.append(At(o["Vc"] * kf, g("Vc"), x, c))
            vci.append(At(o["Vci"], g("Vci"), x, c))
            vcw.append(At(o["Vcw"], g("Vcw"), x, c))
            if round(p["x"], 9) in user_x:
                user["Mu"].append((o["Mu"] * kf, p["Mz"]))
                user["Vc"].append((o["Vc"] * kf, g("Vc")))
                if ci == 0:
                    user["phiMn"].append((ip.capacity[idx[round(p["x"], 9)]]["phiMn"] * kf, p.get("Strength.Flexure.PhiMnz")))
    for p in ref["stages"]["InPlace"]["ServiceResults"][0]["points"]:
        if round(p["x"], 9) in user_x:
            o = ip_rows[idx[round(p["x"], 9)]]
            user["loss"] += [(o["loss_" + k], p.get("Losses." + k)) for k in ("ES", "CR", "SH", "RE")]
    out = {"Mu along member (every combination)": worst_rel(mu, 1e5),
           "Vc along member (every combination)": worst_rel(vc, 1e3),
           "Vci along member (every combination)": worst_rel(vci, 1e3),
           "Vcw along member (every combination)": worst_rel(vcw, 1e3)}
    if user_x:
        floors = {"Mu": 1e5, "Vc": 1e3, "phiMn": 1e5}
        out["discrete points: Mu, Vc, phiMn"] = max(worst_rel(user[k], f) for k, f in floors.items())
        # losses relative to fpj, as in loss_points
        out["discrete points: final losses"] = max((abs(a - b) / fpj for a, b in user["loss"]
                                                    if a is not None and b is not None), default=0.0)
    return out


def loss_points(s, res, ref, idx):
    """Prestress losses at every analysis point, as the worst |dt_solver - Eriksson| / fpj.

    In place: ES, CR, SH and RE each (the total is their sum; Eriksson's Losses.TL fraction is taken of
    the transfer-weighted mean pull at x, which differs from fpj near the ends of mixed-pull members).
    Before the in-place stage (transfer, stripping, transportation, erection, construction): ES (with CR
    and SH, zero there unless the stage is 10^5 h or later), and RE on its own (README item 1:
    Eriksson's relaxation before the in-place stage)."""
    fpj = s.fpj()
    worst = {"in-place losses ES/CR/SH/RE": 0.0, "transfer..construction loss ES": 0.0,
             "transfer..construction loss RE": 0.0}

    def acc(label, a, b):
        if a is not None and b is not None and math.isfinite(a) and math.isfinite(b):
            worst[label] = max(worst[label], abs(a - b) / fpj)

    ip_rows = next(iter(res["inplace"].combos.values()))
    for p in ref["stages"]["InPlace"]["ServiceResults"][0]["points"]:
        o = ip_rows[idx[round(p["x"], 9)]]
        for k in ("ES", "CR", "SH", "RE"):
            acc("in-place losses ES/CR/SH/RE", o.get("loss_" + k), p.get("Losses." + k))
    for stage, key in (("Transfer", "transfer"), ("Stripping", "stripping"), ("Transportation", "transportation"),
                       ("Erection", "erection"), ("Construction", "construction")):
        if key not in res or not ref["stages"].get(stage, {}).get("ServiceResults"):
            continue
        rows = res[key].points
        for p in ref["stages"][stage]["ServiceResults"][0]["points"]:
            if round(p["x"], 9) not in idx:   # handling stages: Eriksson adds the stage's lift points
                continue
            o = rows[idx[round(p["x"], 9)]]
            for k in ("ES", "CR", "SH"):
                acc("transfer..construction loss ES", o.get("loss_" + k), p.get("Losses." + k))
            acc("transfer..construction loss RE", o.get("loss_RE"), p.get("Losses.RE"))
    return worst


def fmt(v, dec):
    return v if dec is None else f"{v:.{dec}f}"


# tolerance per summary quantity: (relative, absolute)
# flexural strength (README 19, 20): phiMn, Mu/phiMn and fps within 0.1 % (seen <= 0.02 %, riser)
TOL = {"Mu (kip-ft)": (0.001, 0.2), "phiMn (kip-ft)": (0.001, 0.0), "Mu/phiMn": (0.001, 0.0), "fps (ksi)": (0.001, 0.0),
       "Vu (kip)": (0.001, 0.1), "Vs req'd (kip)": (0.01, 0.2), "vuh (psi)": (0.01, 0.2), "ft any fibre (psi)": (0.01, 5),
       "fc total (psi)": (0.01, 5), "fc sustained (psi)": (0.01, 5), "fc total limit (psi)": (0.0, 0.5),
       "fc sustained limit (psi)": (0.0, 0.5), "ft Class U limit (psi)": (0.0, 0.5),
       "ft Class T limit (psi)": (0.0, 0.5), "live defl (in)": (0.05, 0.01),
       "total defl (in)": (0.05, 0.02), "losses (%)": (0.01, 0.1)}
# members uncracked in service (Eriksson Class U): the long-term deflections match to 0.1 % (README 22;
# seen: within 0.03 %); Class T / C keep the looser tolerance above (cracked live load, README 2)
TOL_UNCRACKED = {"live defl (in)": (0.001, 0.00005), "total defl (in)": (0.001, 0.00005)}
# phiMn along the member and at discrete points within 0.1 % (README 19, 20; seen <= 0.042 %, the riser)
POINT_TOL = {"in-place stresses": 0.01, "phiMn along member": 0.001,
             # composite topping: the top of the topping under the composite loads (README 26; seen 1e-7)
             "topping compression (every combination)": 0.001,
             # and its tension under a hogging composite moment (README 33; seen <= 3e-5, a 50 psi floor)
             "topping tension (every combination)": 0.001,
             "phiVn along member": 0.001, "final prestress force": 0.01,
             # stages before in place, with Eriksson's early relaxation (README item 1): seen <= 0.05 %
             # (hollow core construction tension; transfer compression 0.005 %), release As 1e-7
             "transfer stresses": 0.001, "transfer..construction stresses": 0.001, "release As required": 0.001,
             "release As provided": 0.01, "horizontal shear vuh": 0.001,
             # Av required and At/s: the shear d of the transfer zone comes from the flexural strain
             # compatibility with Eriksson's strand curve (README 9, 19); seen <= 0.005 % / 0.027 %, were
             # 0.38 % / 0.15 % ("T-Inverted T bearing" / "T-L Beam bearing") with the PCI curve;
             # "T-Inverted T setback 20 7" (d just past a 20 in set-back bearing) 0.0004 %, was 0.20 %
             "horizontal shear Av required": 0.001, "horizontal shear phiVnh max": 0.001,
             "torsion At/s required": 0.001, "torsion Al required": 0.001, "torsion Tc / Tmin": 0.001,
             "torsion Tu": 0.001, "torsion TuMax (slender)": 0.001, "torsion TuMax (ACI, Eriksson Ao)": 0.001,
             # count of points where crack control is required in one program and not the other (KNOWN when
             # every one is at 20 ksi within the delta fps tolerance or at the Class T limit within 0.1 % of
             # it: at_20ksi / at_class_t, README 17's round-off)
             "crack control required (points differing)": 0.0,
             # Eriksson's cracked analysis (README 8, 17): exact up to the round-off of its moment, which can
             # move its 1 psi neutral-axis bisection stop by one level
             "delta fps (crack-control points)": 0.001, "crack spacing limit": 0.001,
             "delta fps (all Class C points)": 0.001, "Icr (cracked points)": 0.001,
             # and its top-cracked analysis of hogging points (README 17)
             "delta fps (hogging points)": 0.001, "Icr (hogging points)": 0.001,
             # absolute difference of the cracked fractions (0..1; README 17, 18: seen <= 1.4e-5 on the
             # girders, L beams and spandrels, 1e-4 on the hollow core)
             "cracked fraction f_k (every stage and combination)": 0.001,
             # README 17 / 18 / 22: trapezoid rule on the analysis points, in-place camber with the in-place
             # lt, item 17's cracked analysis and stage-wise cracked dead load (floor 0.01 in)
             "live deflection along member (every combination)": 0.001,
             "total deflection along member (every combination)": 0.001,
             # Cracking.CrackingMoment (README 17), sagging points
             "cracking moment Mcr (sagging points)": 0.001,
             # prestress losses, as a fraction of fpj (0.05 % of 189 ksi is ~95 psi; seen: ~2 psi in place,
             # < 0.2 psi before; RE before in place: < 0.01 psi with README item 1's rule)
             "in-place losses ES/CR/SH/RE": 0.0005, "transfer..construction loss ES": 0.0005,
             "transfer..construction loss RE": 0.0001,
             # Vc, Vci (README 16: Eriksson's Mcre where dead load cracks the bottom fibre), Vcw: seen <= 0.07 %
             "Mu along member (every combination)": 0.001, "Vc along member (every combination)": 0.001,
             "Vci along member (every combination)": 0.001, "Vcw along member (every combination)": 0.001,
             "discrete points: Mu, Vc, phiMn": 0.001, "discrete points: final losses": 0.0005}
# documented differences whose size is bounded: (envelope) beyond the tolerance and within the envelope
# reports KNOWN in every case, beyond it FAIL
KNOWN_ENVELOPE = {
    # (README item 1, Eriksson's relaxation before the in-place stage, is matched: no envelope left)
    # README 17: Eriksson's neutral-axis bisection stops on |stress at the trial axis| < 1 psi as dt_solver's,
    # but its moment Mz carries the round-off of its frame analysis (up to ~2e-5 of the largest moment with
    # concentrated loads); at ~0.6 % of the cracked points that moves the residual across 1 psi and the
    # bisection stops one level earlier or later (under Eriksson's own Mz dt_solver stops on its Height at all
    # but 18 of 23602 suite points, those within 0.01 psi of the stop): the cracked I then differs by up to
    # 0.75 % and a small delta fps by up to 0.4 % of 1000 psi
    "delta fps (all Class C points)": 0.005, "Icr (cracked points)": 0.01,
    "delta fps (hogging points)": 0.005, "Icr (hogging points)": 0.01,
}
# documented differences (README "Known differences"): reported as KNOWN, not FAIL
# (the hogging shear d of "DT 60ft cantilever", h + tension-steel depth, is matched by README item 5's option:
# its phiVn, vuh and horizontal-shear rows are within tolerance, so they carry no KNOWN entry any more)
KNOWN = {}


# variants built from a base case (extra reinforcement) share its documented differences
BASE = {"T-Inverted T top steel": "T-Inverted T", "T-L Beam top steel": "T-L Beam",
        "T-Inverted T untopped": "T-Inverted T", "T-L Beam untopped": "T-L Beam",
        "DT 60ft cantilever pattern": "DT 60ft cantilever", "T-Hollow Core 2ft": "T-Hollow Core Slab",
        # user analysis points (Settings.AnalysisPoints) and pattern live load on ledges (make_api_cases.py)
        "T-Inverted T user points": "T-Inverted T", "DT 50ft user points": "DT 50ft 750",
        "T-girder template pattern": "T-Inverted T", "T-girder template": "T-Inverted T",
        "T-Spandrel slender fc8000": "T-Spandrel",
        # horizontal-shear option variants (make_api_cases.py)
        "T-Inverted T hs composite": "T-Inverted T", "T-Inverted T hs PCI": "T-Inverted T",
        "T-Inverted T hs mue": "T-Inverted T",
        "T-Inverted T top steel fy40": "T-Inverted T", "T-Inverted T top steel fy75": "T-Inverted T",
        # crack control with bonded bars, shrinkage and creep (make_api_cases.py, README 8)
        "DT 60ft rebar creep": "DT 60ft rebar", "DT 60ft rebar creep h70": "DT 60ft rebar",
        "DT 60ft rebar h40": "DT 60ft rebar", "DT 60ft creep": "DT 60ft",
        "T-Inverted T torsion ACI": "T-Inverted T", "T-L Beam torsion ACI": "T-L Beam",
        "T-Spandrel torsion ZiaHsu": "T-Spandrel", "T-Spandrel torsion ACI": "T-Spandrel",
        "T-Spandrel slender s48": "T-Spandrel", "T-Spandrel slender s48 only": "T-Spandrel",
        "T-Spandrel slender loc6 only": "T-Spandrel", "T-Spandrel slender s60": "T-Spandrel",
        "T-Spandrel slender s36 loc24": "T-Spandrel",
        # calculated sum(x^2 y), the larger rectangle partition (README 32; make_api_cases.py)
        "T-L Beam tall ledge xxy": "T-L Beam", "T-Spandrel ZiaHsu xxy": "T-Spandrel",
        # bearing-design variants (cases_bearing.py: pads, friction, Nu/Vu, A1/A2, support location)
        "T-Inverted T bearing": "T-Inverted T", "T-L Beam bearing": "T-L Beam", "T-Spandrel bearing": "T-Spandrel",
        # dapped ends (no 'modify concrete extents') leave Eriksson's member analysis unchanged
        "T-Inverted T dapped": "T-Inverted T", "T-L Beam dapped": "T-L Beam", "T-Spandrel dapped": "T-Spandrel"}

# 'modify concrete extents': Eriksson cuts the section, strands and self weight at the daps for the whole
# member analysis; dt_solver applies it to the dap reactions only (the dap check itself matches)
KNOWN.update({("DT 50ft dapped modified", k): "modify concrete extents: dap section cut not modelled in the "
              "member analysis" for k in ("phiMn (kip-ft)", "Mu/phiMn", "fps (ksi)", "Vu (kip)", "Vs req'd (kip)",
                                          "vuh (psi)", "ft any fibre (psi)", "fc total (psi)", "fc sustained (psi)",
                                          "live defl (in)", "total defl (in)", "losses (%)", "service class",
                                          "transfer stresses", "in-place stresses",
                                          "topping compression (every combination)", "phiMn along member",
                                          "phiVn along member", "final prestress force", "release As required",
                                          "release As provided", "Mu (kip-ft)", "horizontal shear vuh",
                                          "horizontal shear Av required", "horizontal shear phiVnh max",
                                          # Eriksson reports zero loss where it cuts the strands at the daps
                                          "in-place losses ES/CR/SH/RE", "transfer..construction loss ES",
                                          "transfer..construction loss RE", "transfer..construction stresses",
                                          "Mu along member (every combination)",
                                          "Vc along member (every combination)", "Vci along member (every combination)",
                                          "Vcw along member (every combination)",
                                          "delta fps (all Class C points)", "Icr (cracked points)",
                                          "cracking moment Mcr (sagging points)")})
# (README 33's two cases control flexure at a cantilever's bearing, a hogging point: their summary fps is now
# Eriksson's, README 19's fps_dev_at_util - no KNOWN entry)
# no cracked analysis of unsymmetric (untopped laterally unrestrained) sections: delta fps and Icr not computed;
# Eriksson's cracking moment of such a section is not found (its Class U cracked fraction, 0, is matched by the
# biaxial first-vertex rule of README 18)
KNOWN.update({("T-Stadium Riser", k): "README 17: unsymmetric section, no cracked analysis"
              for k in ("delta fps (all Class C points)", "Icr (cracked points)",
                        "cracking moment Mcr (sagging points)")})
# README 31: Eriksson's round-off moment at the supported ends of this case (Mz = -1.4e-4 lb-in under 1.2D + 1.6L,
# -1.1e-4 under 0.9D + 1.0W) is below its hogging cut-off (about -1e-4 lb-in), so d = h = 34 in there (README 5's
# free-end rule) instead of 0.8h = 27.2 in; its summary vuh / Vs req'd then come from the next point (dt_solver,
# Mu = 0 at the support: 0.8h, vuh 556.2 against 521.5 psi, Vs req'd 292.9 against 279.5 kip; every point row in
# tolerance). Round-off, not reproducible
# The same member with its top strands in the topping (README 24) and with bars in the haunch and the stem
# (README 30) has the same round-off end moments (identical Mz at x = 0, L; Eriksson's support vuh 444.9 psi =
# 0.8 x 556.2): the summary vuh comes from x = 0.000174 L (531.2 psi) and, with the bars, from 0.99 L (545.0 psi),
# where the point rows match
KNOWN.update({(c, k): "README 31: Eriksson's round-off end moment taken as hogging (d = h at x = 0, L)"
              for c in ("T-Inverted T ledges 10-16 nodnc live25", "T-Inverted T ledges 10-16 topping strands",
                        "T-Inverted T haunch bars compression") for k in ("vuh (psi)", "Vs req'd (kip)")})
# same cause in the shortening (dap section cut, self weight and V/S at the daps): up to 4 % on the flexure term
KNOWN.update({("DT 50ft dapped modified", "shortening: " + k + s): "modify concrete extents: dap section cut "
              "not modelled in the member analysis" for s in ("", " (Eriksson P)") for k in (
                  "axial (centroid) shortening (in)", "flexure at top (in)", "flexure at bottom (in)",
                  "total at top (in)", "total at bottom (in)")})


def extra_checks(name, ebf, ref_dir=None):
    """[(check name, rows)] for every check module with a reference for this case. Each
    verification\\check_<check>.py exposes compare(ebf_path, ref_path) -> [(label, ours, eriksson,
    ok, note)]. ref_dir: as run_case."""
    import importlib
    from dt_solver import checks
    out = []
    for cname, _ in checks.modules():
        ref = os.path.join(ref_dir or os.path.join(ROOT, "verification", "reference"), f"{name}.{cname}.json")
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


def summary_ok(ref, label, o, e, dec):
    """(ok, difference text) of one summary row: TOL (TOL_UNCRACKED for Class U deflections), or equality
    for the service class."""
    if dec is None:
        return o == e, ("same" if o == e else "DIFFERENT")
    diff = o - e
    d = f"{diff:+.{dec}f}" + (f" ({diff / e * 100:+.1f}%)" if abs(e) > 1e-9 and abs(diff) > 10 ** -dec else "")
    uncracked = ref["summary"].get("service_class") == "U" and label in TOL_UNCRACKED
    rel, ab = (TOL_UNCRACKED if uncracked else TOL).get(label, (0.01, 0.0))
    return abs(diff) <= max(ab, rel * abs(e)), d


def point_status(case, label, v):
    """Status of one point-by-point row (worst value v): POINT_TOL, then KNOWN / KNOWN_ENVELOPE; crack-control
    flags differing only at the 20 ksi threshold within the delta fps tolerance or at the Class T limit within
    0.1 % of it (FlagCount.beyond == 0, README 17's round-off) are KNOWN."""
    st = status(case, label, v <= POINT_TOL.get(label, 0.01))
    if st == "FAIL" and v <= KNOWN_ENVELOPE.get(label, -1.0):
        st = "KNOWN"
    if st == "FAIL" and getattr(v, "beyond", None) == 0:
        st = "KNOWN"
    return st


def extra_status(case, cname, label, ok):
    return "ok" if ok else ("KNOWN" if (case, f"{cname}: {label}") in KNOWN else "FAIL")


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
            ok, d = summary_ok(ref, label, o, e, dec)
            st = status(name, label, ok)
            if st == "FAIL":
                fails.append(f"{name}: {label}")
            lines.append(f"| {label} | {fmt(o, dec)} | {fmt(e, dec)} | {d} | {st} |")
        lines += ["", "| Point-by-point (worst over all analysis points) | Difference | Status |", "|---|---:|---|"]
        for k, v in pts.items():
            st = point_status(name, k, v)
            if st == "FAIL":
                fails.append(f"{name}: {k}")
            lines.append(f"| {k} | {f'{v:.0f}' if 'points differing' in k else f'{v * 100:.2f}%'} | {st} |")
        lines.append("")
        # design checks (dapped ends, ledges, bearings, ...): verification\check_<name>.py compares
        # dt_solver.checks.<name> with Eriksson's results saved in reference\<case>.<name>.json
        for cname, rows_x in extra_checks(name, ebf):
            lines += [f"| {cname} | dt_solver | Eriksson | Diff | Status |", "|---|---:|---:|---:|---|"]
            for label, o, e, ok, note in rows_x:
                st = extra_status(name, cname, label, ok)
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
