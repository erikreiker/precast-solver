"""Result presentation shared by the GUI, the report and scripts: every pass/fail check with its
utilization (demand / capacity), the governing check, and the product highlights (the few numbers a
designer of that product looks at first)."""
import math

from ..solver import near_max

STAGES = ("transfer", "stripping", "transportation", "erection", "construction")


def _ratio(a, b):
    try:
        return a / b if b else None
    except (TypeError, ZeroDivisionError):
        return None


def _row(name, ok, detail, util=None, group="member", status=None, stage=None, required=None, util_label=None):
    if util is not None and not (isinstance(util, (int, float)) and math.isfinite(util)):
        util = None
    return {"name": name, "ok": bool(ok), "detail": detail, "util": util, "group": group,
            "status": status or ("pass" if ok else "fail"), "stage": stage, "required": required,
            "util_label": util_label}


def _defl(v):
    """Deflection with its direction: 0.23 in down / up."""
    return f"{abs(v):.2f} in {'down' if v < 0 else 'up'}" if abs(v) >= 0.005 else "0.00 in"


def _strength_all(res):
    return [r for rr in res["inplace"].strength.values() for r in rr]


def extra_rows(res, name, mod):
    """Rows of one dt_solver.checks module. Modules return (name, ok, detail) tuples; a CheckRow (tuple
    subclass) or a dict also carries util / status / required."""
    out = []
    for row in mod.checks(res["extras"][name]):
        if isinstance(row, dict):
            d = row
        else:
            d = {"name": row[0], "ok": row[1], "detail": row[2], "util": getattr(row, "util", None),
                 "status": getattr(row, "status", None), "required": getattr(row, "required", None)}
        st = d.get("status")
        if st == "required" and not d.get("ok", True):
            st = None
        r = _row(d.get("name", name), d.get("ok", True), d.get("detail", ""), d.get("util"), name,
                 status=st, required=d.get("required"))
        r["group_title"] = getattr(mod, "TITLE", name)
        out.append(r)
    return out


def _bonded_util(st):
    """Largest As required / As provided along a stage (tension carried by bonded reinforcement)."""
    us = [p["As_req"] / p["As_prov"] for p in st.points if p.get("As_req", 0) > 0 and p.get("As_prov", 0) > 0]
    return max(us) if us else None


def check_rows(res, dt=None):
    """Every check of a run as dicts {name, ok, detail, util, group, status, required}, in the solver's
    order. status: pass | fail | required (a design requirement: reinforcement to provide) | info.
    Rows from dt_solver.checks modules carry group = the module name."""
    from ..solver import checks as solver_checks
    base = {k: v for k, v in res.items() if k != "extras"}
    s = res["inplace"].summary
    strength = _strength_all(res)
    out = []
    for row in solver_checks(base):
        name, ok, detail = row[0], row[1], row[2]
        # Solver CheckRow rows may carry their own status ("required") and required items.
        util, status, label, reqd = None, getattr(row, "status", None), None, getattr(row, "required", None)
        stage = next((k for k in STAGES if name.startswith(k + " ")), None)
        if stage:
            r = res[stage].summary
            if name.endswith("tension"):
                util = _ratio(r["max_tension_psi"], r["tension_limit_psi"])
                label = "stress / limit"
                if util is not None and util > 1 and ok:   # bonded reinforcement carries the tension
                    util, label = _bonded_util(res[stage]), "bonded As required / provided"
            else:
                util, label = _ratio(r["max_compression_psi"], r["compression_limit_psi"]), "stress / limit"
        elif name == "flexure":
            util, label = s["flexure_util"], "Mu / φMn"
            detail = f"Mu {s['Mu_max'] / 12000:.1f} / φMn {s['phiMn_at_util'] / 12000:.1f} kip-ft"
        elif name == "1.2 Mcr":
            util, label = _ratio(1.2 * s["Mcr_mid"], s["phiMn_mid"]), "1.2 Mcr / φMn"
            detail = f"1.2 Mcr {1.2 * s['Mcr_mid'] / 12000:.1f} / φMn {s['phiMn_mid'] / 12000:.1f} kip-ft (midspan)"
            if ok and util and util > 1:
                util, status = None, "pass"
                detail += "; not required: φMn >= 2 Mu and Vu <= φVn"
        elif name == "shear section":
            cand = [(rr["Vs_req"] / rr["Vs_max"], rr) for rr in strength if rr.get("Vs_max")]
            worst = near_max(cand, key=lambda q: q[0]) if cand else (None, None)
            util, label = worst[0], "Vs required / 8√f'c bw d"
            if worst[1] is not None:
                detail = (f"Vs req {worst[1]['Vs_req'] / 1000:.1f} / max {worst[1]['Vs_max'] / 1000:.1f} kip "
                          f"(ACI 22.5.1.2) at x/L {worst[1]['xr']:.3f}")
        elif name.startswith("shear (stirrups"):
            util, label = s["shear_util"], "Vu / φVn"
            detail = f"Vu/φVn {s['shear_util']:.3f} with the stirrups provided"
        elif name == "minimum shear reinforcement":
            need = [(rr["Av_min_per_in"], rr["Av_prov_per_in"], rr["xr"]) for rr in strength if rr.get("Av_min_per_in", 0) > 0]
            if need:
                worst = max(need, key=lambda q: q[0] / q[1] if q[1] > 0 else math.inf)
                util = worst[0] / worst[1] if worst[1] > 0 else None
                label = "Av,min / Av provided"
                detail = (f"Av,min {worst[0] * 12:.3f} / provided {worst[1] * 12:.3f} in²/ft at x/L {worst[2]:.3f} (ACI 9.6.3)"
                          if worst[1] > 0 else f"no stirrups where Av,min {worst[0] * 12:.3f} in²/ft is required "
                          f"(x/L {worst[2]:.3f}, ACI 9.6.3)")
            else:
                util, label = 0.0, "Av,min / Av provided"
        elif name.startswith("shear + torsion section"):
            r_ = s.get("torsion_section_ratio")
            util = r_ if r_ is not None and r_ < 99 else None
            label = "section limit ratio" if "ACI" in name else "Tu / φTn,max"
        elif name.startswith("shear at thin-webbed dap"):
            util, label = s.get("dap_zone_util"), "Vs required / Vs provided"
            if util is not None and util >= 99:
                util, detail = None, f"no stirrups in the dap zone: Vs {s['dap_zone_Vs_req'] / 1000:.1f} kip must be carried by stirrups"
        elif name.startswith("crack control"):
            status = "info"
            sp = s.get("crack_spacing_max_in")
            if s.get("crack_control_required") and sp is not None:
                status, reqd = "required", {"bonded steel spacing max (in)": sp}
        elif name == "service class":
            if s["service_class"] == "C":
                util, label = _ratio(s.get("delta_fps_psi", 0.0), 36000.0), "Δfps / 36 ksi (Class C)"
            else:
                util, label = _ratio(max(s["ft_psi"], 0.0), s["class_t_limit_psi"]), "ft / Class T limit"
            if s.get("service_class_from") == "topping":
                # the class comes from the composite topping's tension, against its own limits (README 33)
                if s["service_class"] != "C":
                    util = _ratio(max(s["service_class_ft_psi"], 0.0), s["service_class_t_limit_psi"])
                detail += (f" (ft {s['service_class_ft_psi']:.0f} psi in the topping; "
                           f"U ≤ {s['service_class_u_limit_psi']:.0f}, T ≤ {s['service_class_t_limit_psi']:.0f})")
            else:
                detail += f" (ft {s['ft_psi']:.0f} psi; U ≤ {s['class_u_limit_psi']:.0f}, T ≤ {s['class_t_limit_psi']:.0f})"
        elif name == "compression":
            util = max(_ratio(s["fc_total_psi"], s["fc_total_limit_psi"]) or 0.0,
                       _ratio(s["fc_sust_psi"], s["fc_sust_limit_psi"]) or 0.0)
            label = "stress / limit"
        elif name == "topping compression":
            util = max(_ratio(s["topping_fc_total_psi"], s["topping_fc_total_limit_psi"]) or 0.0,
                       _ratio(s["topping_fc_sust_psi"], s["topping_fc_sust_limit_psi"]) or 0.0)
            label = "stress / limit"
        elif name == "live deflection":
            util, label = s.get("defl_live_ratio"), "deflection / allowable"
            detail = f"{_defl(s['defl_live_in'])} (allow {s['defl_live_allow_in']:.2f} in)"
        elif name == "total deflection":
            util, label = s.get("defl_total_ratio"), "deflection / allowable"
            worst = (util or 0.0) * s["defl_total_allow_in"]
            down = abs(s["defl_total_in"])
            v = -down if abs(down - worst) < 0.01 or down >= worst else worst
            detail = f"{_defl(v)} (allow {s['defl_total_allow_in']:.2f} in{', net camber' if v > 0 else ''})"
        out.append(_row(name, ok, detail, util, "stage" if stage else "member", status, stage, required=reqd,
                        util_label=label))
    if "av_min_ok" not in s:
        # no stirrups provided: Vu/phiVc above 1 means stirrups are required (a design requirement)
        u = s["shear_util"]
        need = max((max(rr.get("Av_req_per_in", 0.0), rr.get("Av_min_per_in", 0.0)) for rr in strength), default=0.0) * 12
        if u > 1 or need > 0:
            out.append(_row("shear (concrete)", True, f"Vu/φVc {u:.3f} - stirrups required: Av/s {need:.3f} in²/ft"
                            + (f", Vs {s['Vs_req_max'] / 1000:.1f} kip" if u > 1 else " (minimum, ACI 9.6.3)"),
                            u, status="required", required={"Av/s (in²/ft)": need}, util_label="Vu / φVc"))
        else:
            out.append(_row("shear (concrete)", True, f"Vu/φVc {u:.3f} - no stirrups required", u,
                            util_label="Vu / φVc"))
    at = max((rr.get("At_s_req", 0.0) for rr in strength), default=0.0) * 12
    al = max((rr.get("Al_req", 0.0) for rr in strength), default=0.0)
    asv = max(((rr.get("Asv_s") or 0.0) for rr in strength if rr.get("torsion_region")), default=0.0) * 12
    if at > 1e-9 or al > 1e-9 or asv > 1e-9:
        tu = max((abs(rr.get("Tu", 0.0)) for rr in strength), default=0.0)
        req = {}
        slender = dt.criteria.torsion_method == "Slender" if dt is not None else asv > 1e-9
        if slender:
            if asv > 1e-9:
                req["Asv/s inside-face web steel (in²/ft)"] = asv
        elif at > 1e-9:
            req["At/s closed ties (in²/ft per leg)"] = at
            avt = max(((max(rr.get("Av_req_per_in", 0.0), rr.get("Av_min_per_in", 0.0)) + 2 * rr.get("At_s_req", 0.0))
                       for rr in strength), default=0.0) * 12
            req["(Av + 2At)/s total closed stirrups (in²/ft)"] = avt
        if al > 1e-9:
            req["Aℓ longitudinal (in²)"] = al
        out.append(_row("torsion reinforcement", True,
                        f"Tu {tu / 12000:.1f} kip-ft: " + ", ".join(f"{k} {v:.3f}" for k, v in req.items())
                        + (" (slender spandrel, PCI)" if slender else " (Av/s of the shear check excludes torsion)")
                        + "; not modelled as provided: detail them", None, status="required", required=req))
    from .. import checks as extra_checks
    for name, mod in extra_checks.modules():
        if name in res.get("extras", {}):
            out += extra_rows(res, name, mod)
    return out


def requirements(rows):
    """Reinforcement the design needs but the inputs do not provide: [{"check", "required": {..}, "detail"}]."""
    return [{"check": r["name"], "required": r["required"] or {}, "detail": r["detail"],
             "group": r.get("group_title")} for r in rows if r["status"] == "required"]


def verdict(rows):
    if any(not r["ok"] for r in rows):
        return "fail"
    return "required" if any(r["status"] == "required" for r in rows) else "pass"


def governing(rows):
    """The check that governs: the failing check with the highest utilization (failures without a number
    after those with one), else the highest utilization."""
    scored = [r for r in rows if r["status"] not in ("info", "required")]
    fails = [r for r in scored if not r["ok"]]
    pool = fails or [r for r in scored if r["util"] is not None]
    if not pool:
        return None
    return max(pool, key=lambda r: (r["util"] is not None, r["util"] if r["util"] is not None else 0.0))


# ---------------------------------------------------------------- highlights

def _strength_rows(res):
    return [r for rr in res["inplace"].strength.values() for r in rr]


def _hl(key, label, value, detail="", status="info", util=None):
    return {"key": key, "label": label, "value": value, "detail": detail, "status": status, "util": util}


def _extra_governing(res, name):
    from .. import checks as extra_checks
    if name not in res.get("extras", {}):
        return None
    try:
        mod = extra_checks.module(name)
    except KeyError:
        return None
    rows = extra_rows(res, name, mod)
    return governing(rows), getattr(mod, "TITLE", name)


EXTRA_TITLES = {"dap": "Dapped ends", "bearing": "Bearing", "shortening": "Volume change"}


def highlight(key, dt, solver, res):
    """One highlight card (dict) or None when it does not apply."""
    s = res["inplace"].summary
    pf = getattr(solver, "per_foot", 1.0)
    if key == "flexure":
        u = s["flexure_util"]
        return _hl(key, "Flexure Mu / φMn", f"{u:.2f}",
                   f"Mu {s['Mu_max'] / 12000:.0f} / φMn {s['phiMn_at_util'] / 12000:.0f} kip-ft"
                   + (" (whole slab)" if pf != 1 else ""), "pass" if u <= 1 else "fail", u)
    if key == "shear":
        u = s["shear_util"]
        prov = any(r["Av_prov_per_in"] for r in _strength_rows(res))
        if prov:
            return _hl(key, "Shear Vu / φVn", f"{u:.2f}", "with the stirrups provided", "pass" if u <= 1 else "fail", u)
        av = max(r.get("Av_req_per_in", 0.0) for r in _strength_rows(res)) * 12
        avm = max(r.get("Av_min_per_in", 0.0) for r in _strength_rows(res)) * 12
        return _hl(key, "Shear Vu / φVc", f"{u:.2f}",
                   (f"stirrups required: Av/s {max(av, avm):.3f} in²/ft" if u > 1 or av > 0 else "no stirrups required"),
                   "warn" if u > 1 else "pass", u)
    if key == "service":
        cls = s["service_class"]
        # the composite topping's tension when the class comes from it (README 33), else the bottom's
        top = s.get("service_class_from") == "topping"
        f_ = s["service_class_ft_psi"] if top else s["ft_psi"]
        lu = s["service_class_u_limit_psi"] if top else s["class_u_limit_psi"]
        lt = s["service_class_t_limit_psi"] if top else s["class_t_limit_psi"]
        return _hl(key, "Service tension", f"Class {cls}",
                   f"{'topping' if top else 'bottom'} {f_:.0f} psi (U ≤ {lu:.0f}, T ≤ {lt:.0f})",
                   "pass" if cls in ("U", "T") else ("fail" if s.get("delta_fps_psi", 0) > 36000 else "warn"),
                   _ratio(max(f_, 0.0), lt))
    if key == "camber":
        return _hl(key, "Camber at release", _defl(s["release_camber_in"]),
                   f"erection {_defl(s['erection_camber_in'])}, long-term {_defl(s['defl_dead_longterm_in'])}",
                   "info")
    if key == "live_deflection":
        d = s["defl_live_in"]
        ratio = s.get("defl_live_ratio", 0.0)
        span_n = dt.span / abs(d) if d else math.inf
        return _hl(key, "Live deflection", _defl(d),
                   (f"L/{span_n:.0f}" if math.isfinite(span_n) else "none") + f", allow {s['defl_live_allow_in']:.2f} in",
                   "pass" if ratio <= 1 else "fail", ratio)
    if key == "total_deflection":
        ratio = s.get("defl_total_ratio", 0.0)
        return _hl(key, "Total deflection", _defl(s["defl_total_in"]), f"allow {s['defl_total_allow_in']:.2f} in",
                   "pass" if ratio <= 1 else "fail", ratio)
    if key == "torsion":
        rows = _strength_rows(res)
        tu = max((abs(r.get("Tu", 0.0)) for r in rows), default=0.0)
        two_ledges = getattr(dt.shape, "kind", "") == "inverted tee"
        if tu <= 0:
            return _hl(key, "Torsion", "none",
                       "no net torque (loads concentric or balanced)"
                       + ("; live load on one ledge only is not considered: turn on 'Pattern live load' (Loads, More options)"
                          if two_ledges and not dt.pattern_live else ""), "info")
        at = max(r.get("At_s_req", 0.0) for r in rows) * 12
        al = max(r.get("Al_req", 0.0) for r in rows)
        asv = max(((r.get("Asv_s") or 0.0) for r in rows if r.get("torsion_region")), default=0.0) * 12
        if dt.criteria.torsion_method == "Slender":
            det = f"slender spandrel (PCI): inside-face web steel Asv/s {asv:.3f} in²/ft, longitudinal Aℓ {al:.2f} in²"
        else:
            name = {"ACI": "ACI 318-14 22.7", "PCI": "PCI Zia-Hsu"}.get(dt.criteria.torsion_method, dt.criteria.torsion_method)
            det = f"{name}: closed ties At/s {at:.3f} in²/ft per leg, Aℓ {al:.2f} in²"
        return _hl(key, "Torsion Tu", f"{tu / 12000:.1f} kip-ft", det, "warn" if at > 0 or al > 0 or asv > 0 else "pass")
    if key == "release":
        r = res["transfer"].summary
        ut = _ratio(r["max_tension_psi"], r["tension_limit_psi"]) or 0.0
        uc = _ratio(r["max_compression_psi"], r["compression_limit_psi"]) or 0.0
        ok = r.get("tension_ok", ut <= 1) and uc <= 1
        flat = getattr(dt.shape, "cast_flat", False)
        note = ""
        if ut > 1 and r.get("tension_ok"):   # the tension is carried by bonded reinforcement
            ut = _bonded_util(res["transfer"]) or 0.0
            note = f"; tension carried by bonded steel (As {r['As_req_max']:.2f} in² required, util {ut:.2f})"
        return _hl(key, "Release" + (" (cast flat)" if flat else ""), f"{max(ut, uc):.2f}",
                   f"tension {r['max_tension_psi']:.0f} / {r['tension_limit_psi']:.0f}, compression "
                   f"{r['max_compression_psi']:.0f} / {r['compression_limit_psi']:.0f} psi{note}",
                   "pass" if ok else "fail", max(ut, uc))
    if key == "horizontal_shear":
        if not solver.has_topping:
            return None
        v = s["vuh_max"]
        tier = ("smooth, no ties" if v <= 60 else "roughened + min. ties" if v <= 195
                else "ties per 16.4.4.2(c)" if v <= 375 else "shear friction")
        return _hl(key, "Horizontal shear", f"{v:.0f} psi", tier, "pass" if v <= 375 else "fail", v / 375.0)
    if key in EXTRA_TITLES:
        title = EXTRA_TITLES[key]
        from .. import checks as extra_checks
        if key not in dict(extra_checks.modules()):
            return None          # check module not installed
        g = _extra_governing(res, key)
        if not g or not g[0]:
            if key in res.get("extras", {}):
                return _hl(key, title, "done", "see the results tab", "info")
            return _hl(key, title, "not checked", f"turn on '{title}' in the inputs", "off")
        row, t = g
        rows = extra_rows(res, key, extra_checks.module(key))
        req = any(r["status"] == "required" for r in rows)
        return _hl(key, title, f"{row['util']:.2f}" if row["util"] is not None else ("ok" if row["ok"] else "FAIL"),
                   row["name"] + (": " + row["detail"] if row["detail"] else ""),
                   "fail" if not row["ok"] else ("warn" if req else "pass"), row["util"])
    if key == "per_foot":
        if pf == 1:
            return None
        return _hl(key, "Per foot of width", f"× {pf:.4f}",
                   f"Mu {s['Mu_max'] / 12000 * pf:.1f}, φMn {s['phiMn_mid'] / 12000 * pf:.1f} kip-ft/ft", "info")
    if key == "prestress":
        mid = res["inplace"].combos[next(iter(res["inplace"].combos))]
        m = min(mid, key=lambda r: abs(r["xr"] - 0.5))
        return _hl(key, "Prestress at midspan", f"{m['P'] / 1000:.0f} kip",
                   f"fse {m['fse'] / 1000:.1f} ksi, total loss {m.get('loss_ratio', m['loss_TL'] / solver.fpj()) * 100:.1f}%", "info")
    return None


HL_ORDER = {"strength": ("flexure", "shear", "torsion", "release", "horizontal_shear", "dap", "bearing"),
            "service": ("service", "camber", "live_deflection", "total_deflection", "shortening",
                        "prestress", "per_foot")}


def order_highlights(hls):
    """Failing first, then strength, then service; checks not turned on last."""
    def key(h):
        rank = 0 if h["status"] == "fail" else 3 if h["status"] == "off" else 1 if h["key"] in HL_ORDER["strength"] else 2
        return rank
    return sorted(hls, key=key)


def summarize(product, dt, solver, res):
    """Everything the GUI / scripts show first: verdict (pass | required | fail), governing check,
    reinforcement required, highlights, check rows."""
    rows = check_rows(res, dt)
    v = verdict(rows)
    return {"pass": v != "fail", "verdict": v, "governing": governing(rows), "checks": rows,
            "required": requirements(rows),
            "highlights": order_highlights(product.highlights(dt, solver, res)) if product else []}
