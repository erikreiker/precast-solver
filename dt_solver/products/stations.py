"""Named analysis locations (Eriksson's strength / service summary rows) and the per-location tables.

`named_locations(dt, H)` lists the points worth reporting -- supports, h/2 critical sections, strand transfer
lengths (50 db from the end or the debond point), harp points, point loads, midspan and the user's own
analysis points (dt.extra_points_in). The GUI adds them to the solver's stations so every row is exact.
`location_table(dt, solver, res, named)` then gives one row per location with flexure, shear, horizontal shear,
torsion and service stresses (units kip, kip-ft, in^2/ft, psi)."""

STAGES = ("transfer", "stripping", "transportation", "erection", "construction")


def named_locations(dt, H):
    L = dt.length
    out = []

    def add(x, label, kind):
        if -1e-6 <= x <= L + 1e-6:
            out.append((min(max(x, 0.0), L), label, kind))

    a, b = dt.bearing_start, L - dt.bearing_end
    add(a, "support (left)", "support")
    add(b, "support (right)", "support")
    # h/2 from the face of each support (the bearing location is the pad centre; each end has its own pad)
    add(a + dt.bearing_length / 2 + H / 2, "h/2, critical section (left)", "critical")
    add(b - dt.bearing_length_at_end / 2 - H / 2, "h/2, critical section (right)", "critical")
    seen = set()
    for s in dt.strands:
        lt = 50 * s.diameter
        for d0, end in ((s.debond_start, 0), (s.debond_end, 1)):
            x = d0 + lt if end == 0 else L - d0 - lt
            k = round(x, 1)
            if k in seen:
                continue
            seen.add(k)
            add(x, "transfer length" + (f" (debonded {d0:g} in)" if d0 > 0 else "") + (" (left)" if end == 0 else " (right)"),
                "transfer")
        for px, _ in (s.profile or [])[1:-1]:
            k = ("h", round(px, 1))
            if k not in seen:
                seen.add(k)
                add(px, "harp point", "harp")
    for p in dt.point_loads:
        k = ("p", round(p.x, 1))
        if k not in seen:
            seen.add(k)
            add(p.x, "point load", "point")
    add(a + dt.span / 2, "midspan", "midspan")
    labels = list(getattr(dt, "extra_point_labels", None) or [])
    for i, x in enumerate(getattr(dt, "extra_points_in", None) or []):
        lab = labels[i] if i < len(labels) and labels[i] else "user point"
        add(float(x), lab, "user")
    return out


def stations(dt, H, n=100):
    """Solver stations x/L: the regular grid plus the named locations."""
    xs = {round(i / n, 9) for i in range(n + 1)}
    for x, _, _ in named_locations(dt, H):
        xs.add(round(x / dt.length, 9))
    return sorted(xs)


def _mx(vals, default=0.0):
    vals = [v for v in vals if v is not None]
    return max(vals) if vals else default


def location_table(dt, solver, res, named):
    ip = res["inplace"]
    strength, cap, combos = ip.strength, ip.capacity, ip.combos
    xr = list(solver.xr)
    L = dt.length
    groups = {}
    for x, label, kind in sorted(named, key=lambda t: t[0]):
        j = min(range(len(xr)), key=lambda k: abs(xr[k] - x / L))
        g = groups.setdefault(j, {"labels": [], "kinds": []})
        if label not in g["labels"]:
            g["labels"].append(label)
            g["kinds"].append(kind)
    phi = dt.criteria.phi_shear
    # between a support and its h/2 critical section shear (and torsion) are designed for the value at h/2
    # (ACI 318-14 9.4.3.2) unless a concentrated load or a dap acts inside that zone
    a_, b_ = dt.bearing_start, L - dt.bearing_end
    dcrit_a = dt.bearing_length / 2 + solver.H / 2
    dcrit_b = dt.bearing_length_at_end / 2 + solver.H / 2
    pts = [p.x for p in dt.point_loads]
    dap = (dt.extras or {}).get("dap")

    def crit_zone(x):
        left, right = a_ - 1e-6 <= x < a_ + dcrit_a - 1e-6, b_ - dcrit_b + 1e-6 < x <= b_ + 1e-6
        if not (left or right):
            return False
        lo, hi = (a_, a_ + dcrit_a) if left else (b_ - dcrit_b, b_)
        if any(lo - 1e-6 <= px <= hi + 1e-6 for px in pts) or dap is not None:
            return False
        return True
    topped = bool(getattr(solver, "has_topping", False))
    rows = []
    for j in sorted(groups):
        rs = [rr[j] for rr in strength.values()]
        c = cap[j]
        mu_pos = _mx([r["Mu"] for r in rs]) / 12000
        mu_neg = min(r["Mu"] for r in rs) / 12000
        flex = {"Mu": mu_pos, "Mu_min": mu_neg if mu_neg < -1e-6 else None, "phiMn": c["phiMn"] / 12000,
                "phiMn_neg": (c["phiMn_neg"] / 12000 if "phiMn_neg" in c else None),
                "util": _mx([r.get("flex_util") for r in rs], None)}
        gv = max(rs, key=lambda r: abs(r["Vu"]))
        shear = {"Vu": abs(gv["Vu"]) / 1000, "phiVc": phi * gv["Vc"] / 1000,
                 "Vs_req": _mx([r["Vs_req"] for r in rs]) / 1000,
                 "Av_req": _mx([max(r.get("Av_req_per_in", 0.0), r.get("Av_min_per_in", 0.0)) for r in rs]) * 12,
                 "Av_prov": min(r.get("Av_prov_per_in", 0.0) for r in rs) * 12,
                 "phiVn": min(r["phiVn"] for r in rs) / 1000, "util": _mx([r.get("shear_util") for r in rs], None),
                 "dap_zone": any(r.get("dap_zone") for r in rs)}
        hs = None
        if topped and any("vuh" in r for r in rs):
            gh = max(rs, key=lambda r: r.get("vuh", 0.0))
            lo, mid, hi = gh.get("hs_limits", (0, 0, 0))
            v = gh.get("vuh", 0.0)
            hs = {"Vuh": gh.get("Vuh", 0.0) / 1000, "vuh": v, "limit_smooth": lo, "limit_hi": hi,
                  "ties": gh.get("hs_Av_req_rough_ft", 0.0) if v > lo else 0.0,
                  "surface": "smooth, no ties" if v <= lo else "roughened + min. ties" if v <= mid
                  else "roughened + ties" if v <= hi else "over the limit",
                  "util": v / hi if hi else None}
        tor = None
        tu = _mx([abs(r.get("Tu", 0.0)) for r in rs])
        if any(abs(r.get("Tu", 0.0)) > 1e-6 for rr in strength.values() for r in rr):
            gt = max(rs, key=lambda r: abs(r.get("Tu", 0.0)))
            slender = gt.get("torsion_region") is not None
            tor = {"Tu": tu / 12000, "Tmin": gt.get("Tmin", 0.0) / 12000 if gt.get("Tmin") is not None else None,
                   "At_s": _mx([r.get("At_s_req", 0.0) for r in rs]) * 12, "Al": _mx([r.get("Al_req", 0.0) for r in rs]),
                   "Asv_s": (_mx([r.get("Asv_s") or 0.0 for r in rs]) * 12) if slender else None,
                   "region": gt.get("torsion_region"), "method": dt.criteria.torsion_method,
                   "util": (gt.get("torsion_geometry_ratio") if gt.get("torsion_geometry_ratio") is not None
                            else (tu / gt["Tn_max_phi"] if gt.get("Tn_max_phi") else None)),
                   "inadequate": any(r.get("torsion_section_inadequate") for r in rs)}
        svc = {}
        for st in STAGES:
            if st in res and j < len(res[st].points):
                p = res[st].points[j]
                svc[st] = {"top": p["f_top"], "bot": p["f_bot"], "t_lim": p["tension_limit"],
                           "c_lim": p["compression_limit"]}
        cr = [rr[j] for rr in combos.values()]
        svc["service"] = {"top": min(r["f_top"] for r in cr), "bot": max(r["f_bot"] for r in cr),
                          "top_max": max(r["f_top"] for r in cr)}
        g = groups[j]
        rows.append({"x_ft": xr[j] * L / 12, "xr": xr[j], "crit_zone": crit_zone(xr[j] * L), "labels": g["labels"], "kinds": g["kinds"],
                     "user": "user" in g["kinds"], "flexure": flex, "shear": shear, "hs": hs, "torsion": tor,
                     "service": svc})
    return rows
