"""Result presentation shared by the GUI, the report and scripts: every pass/fail check with its
utilization (demand / capacity), the governing check, and the product highlights (the few numbers a
designer of that product looks at first)."""
import math
import re

STAGES = ("transfer", "stripping", "transportation", "erection", "construction")


def _ratio(a, b):
    try:
        return a / b if b else None
    except (TypeError, ZeroDivisionError):
        return None


def _row(name, ok, detail, util=None, group="member", status=None, stage=None):
    if util is not None and not (isinstance(util, (int, float)) and math.isfinite(util)):
        util = None
    return {"name": name, "ok": bool(ok), "detail": detail, "util": util, "group": group,
            "status": status or ("pass" if ok else "fail"), "stage": stage}


_RATIO = re.compile(r"(-?\d+(?:\.\d+)?)\s*(?:[a-zA-Z0-9²]+)?\s*/\s*(?:[^\d\s/]+\s*)?(-?\d+(?:\.\d+)?)")
_UTIL = re.compile(r"(?:util(?:ization)?|ratio|/phi\w*|/φ\w*)\s*[=:]?\s*(\d+(?:\.\d+)?)", re.I)


def _guess_util(detail):
    m = _UTIL.search(detail or "")
    if m:
        return float(m.group(1))
    m = _RATIO.search(detail or "")
    if m and float(m.group(2)):
        return abs(float(m.group(1)) / float(m.group(2)))
    return None


def check_rows(res):
    """Every check of a run as dicts {name, ok, detail, util, group, status}, in the solver's order.
    Rows from dt_solver.checks modules carry group = the module name."""
    from ..solver import checks as solver_checks
    base = {k: v for k, v in res.items() if k != "extras"}
    s = res["inplace"].summary
    out = []
    for name, ok, detail in solver_checks(base):
        util = None
        stage = next((k for k in STAGES if name.startswith(k + " ")), None)
        if stage:
            r = res[stage].summary
            if name.endswith("tension"):
                util = _ratio(r["max_tension_psi"], r["tension_limit_psi"])
                if util is not None and util > 1 and ok:     # carried by bonded reinforcement
                    util = _ratio(r.get("As_req_at_short", 0.0), r.get("As_prov_at_req", 0.0)) or None
            else:
                util = _ratio(r["max_compression_psi"], r["compression_limit_psi"])
        elif name == "flexure":
            util = s["flexure_util"]
        elif name == "1.2 Mcr":
            util = _ratio(1.2 * s["Mcr_mid"], s["phiMn_mid"])
            if ok and util and util > 1:
                util, detail = None, detail + " (phiMn >= 2 Mu: not required)"
        elif name.startswith("shear (stirrups"):
            util = s["shear_util"]
        elif name == "service class":
            if s["service_class"] == "C":
                util = _ratio(s.get("delta_fps_psi", 0.0), 36000.0)
            else:
                util = _ratio(max(s["ft_psi"], 0.0), s["class_t_limit_psi"])
            detail += f" ({s['ft_psi']:.0f} psi; U <= {s['class_u_limit_psi']:.0f}, T <= {s['class_t_limit_psi']:.0f})"
        elif name == "compression":
            util = max(_ratio(s["fc_total_psi"], s["fc_total_limit_psi"]) or 0.0,
                       _ratio(s["fc_sust_psi"], s["fc_sust_limit_psi"]) or 0.0)
        elif name == "live deflection":
            util = s.get("defl_live_ratio")
            detail += f" (allow {s['defl_live_allow_in']:.2f} in)"
        elif name == "total deflection":
            util = s.get("defl_total_ratio")
            detail += f" (allow {s['defl_total_allow_in']:.2f} in)"
        out.append(_row(name, ok, detail, util, "stage" if stage else "member", stage=stage))
    if "av_min_ok" not in s:
        # no stirrups provided: Vu/phiVc above 1 means stirrups are required (Av required is reported)
        u = s["shear_util"]
        out.append(_row("shear (concrete)", True, f"Vu/phiVc {u:.3f}" + (
            f" - stirrups required, Vs {s['Vs_req_max'] / 1000:.1f} kip" if u > 1 else " - no stirrups required"),
            min(u, 1.0) if u <= 1 else None, status="info" if u > 1 else "pass"))
    from .. import checks as extra_checks
    for name, mod in extra_checks.modules():
        if name not in res.get("extras", {}):
            continue
        for row in mod.checks(res["extras"][name]):
            if isinstance(row, dict):
                r = _row(row.get("name", name), row.get("ok", True), row.get("detail", ""), row.get("util"), name)
            else:
                nm, ok, detail = row[:3]
                util = row[3] if len(row) > 3 else _guess_util(detail)
                r = _row(nm, ok, detail, util, name)
            r["group_title"] = getattr(mod, "TITLE", name)
            out.append(r)
    return out


def governing(rows):
    """The check that governs: the first failure with the highest utilization, else the highest utilization."""
    scored = [r for r in rows if r["status"] != "info"]
    fails = [r for r in scored if not r["ok"]]
    pool = fails or scored
    if not pool:
        return None
    return max(pool, key=lambda r: (r["util"] if r["util"] is not None else (9.0 if not r["ok"] else -1.0)))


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
    rows = []
    for row in mod.checks(res["extras"][name]):
        if isinstance(row, dict):
            rows.append(_row(row.get("name", name), row.get("ok", True), row.get("detail", ""), row.get("util"), name))
        else:
            rows.append(_row(row[0], row[1], row[2], row[3] if len(row) > 3 else _guess_util(row[2]), name))
    return governing(rows), getattr(mod, "TITLE", name)


EXTRA_TITLES = {"dap": "Dapped ends", "bearing": "Bearing", "vibration": "Vibration", "shortening": "Volume change"}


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
        return _hl(key, "Service tension", f"Class {cls}",
                   f"bottom {s['ft_psi']:.0f} psi (U ≤ {s['class_u_limit_psi']:.0f}, T ≤ {s['class_t_limit_psi']:.0f})",
                   "pass" if cls in ("U", "T") else ("fail" if s.get("delta_fps_psi", 0) > 36000 else "warn"),
                   _ratio(max(s["ft_psi"], 0.0), s["class_t_limit_psi"]))
    if key == "camber":
        return _hl(key, "Camber", f"{s['release_camber_in']:.2f} in",
                   f"at release; erection {s['erection_camber_in']:.2f} in, long-term {s['defl_dead_longterm_in']:.2f} in",
                   "info")
    if key == "live_deflection":
        d = s["defl_live_in"]
        ratio = s.get("defl_live_ratio", 0.0)
        span_n = dt.span / abs(d) if d else math.inf
        return _hl(key, "Live deflection", f"{d:.2f} in",
                   (f"L/{span_n:.0f}" if math.isfinite(span_n) else "none") + f", allow {s['defl_live_allow_in']:.2f} in",
                   "pass" if ratio <= 1 else "fail", ratio)
    if key == "total_deflection":
        ratio = s.get("defl_total_ratio", 0.0)
        return _hl(key, "Total deflection", f"{s['defl_total_in']:.2f} in", f"allow {s['defl_total_allow_in']:.2f} in",
                   "pass" if ratio <= 1 else "fail", ratio)
    if key == "torsion":
        rows = _strength_rows(res)
        tu = max((abs(r.get("Tu", 0.0)) for r in rows), default=0.0)
        if tu <= 0:
            return _hl(key, "Torsion", "none", "no net torque (loads concentric or balanced)", "info")
        at = max(r.get("At_s_req", 0.0) for r in rows) * 12
        al = max(r.get("Al_req", 0.0) for r in rows)
        return _hl(key, "Torsion Tu", f"{tu / 12000:.1f} kip-ft",
                   f"{dt.criteria.torsion_method}: At/s {at:.3f} in²/ft per leg, Aℓ {al:.2f} in²", "warn" if at > 0 else "pass")
    if key == "release":
        r = res["transfer"].summary
        ut = _ratio(r["max_tension_psi"], r["tension_limit_psi"]) or 0.0
        uc = _ratio(r["max_compression_psi"], r["compression_limit_psi"]) or 0.0
        ok = r.get("tension_ok", ut <= 1) and uc <= 1
        flat = getattr(dt.shape, "cast_flat", False)
        return _hl(key, "Release" + (" (cast flat)" if flat else ""), f"{max(ut, uc):.2f}",
                   f"tension {r['max_tension_psi']:.0f} / {r['tension_limit_psi']:.0f}, compression "
                   f"{r['max_compression_psi']:.0f} / {r['compression_limit_psi']:.0f} psi", "pass" if ok else "fail",
                   max(ut, uc))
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
            return _hl(key, title, "not checked", f"turn on '{g[1] if g else title}' in the inputs", "info")
        row, t = g
        return _hl(key, title, f"{row['util']:.2f}" if row["util"] is not None else ("ok" if row["ok"] else "FAIL"),
                   row["name"] + (": " + row["detail"] if row["detail"] else ""), "pass" if row["ok"] else "fail",
                   row["util"])
    if key == "per_foot":
        if pf == 1:
            return None
        return _hl(key, "Per foot of width", f"× {pf:.4f}",
                   f"Mu {s['Mu_max'] / 12000 * pf:.1f}, φMn {s['phiMn_mid'] / 12000 * pf:.1f} kip-ft/ft", "info")
    if key == "prestress":
        mid = res["inplace"].combos[next(iter(res["inplace"].combos))]
        m = min(mid, key=lambda r: abs(r["xr"] - 0.5))
        return _hl(key, "Prestress at midspan", f"{m['P'] / 1000:.0f} kip",
                   f"fse {m['fse'] / 1000:.1f} ksi, total loss {m['loss_TL'] / solver.fpj() * 100:.1f}%", "info")
    return None


def summarize(product, dt, solver, res):
    """Everything the GUI / scripts show first: verdict, governing check, highlights, check rows."""
    rows = check_rows(res)
    gov = governing(rows)
    return {"pass": all(r["ok"] for r in rows), "governing": gov, "checks": rows,
            "highlights": product.highlights(dt, solver, res) if product else []}
