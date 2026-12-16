"""Local web GUI for dt_solver (standard library only, nothing leaves 127.0.0.1).

    python -m dt_solver gui [--port 8765] [--no-browser]

Pages
  GET  /                          launcher: new design by product, open .ebf / .json, recent designs
  GET  /app/<product>             the product's design app (inputs, drawings, results)
  GET  /static/<file>             css / js
API (JSON)
  GET  /api/products              products for the launcher
  GET  /api/product/<key>         product schema: single-column form, applicable checks, highlights
  GET  /api/product/<key>/template  starting design (JSON model)
  POST /api/detect                model -> {"product"}
  POST /api/validate              model -> {"product", "issues": [{path, row, section, level, message}]}
  POST /api/preview               model -> geometry, strands, bars, section properties, elevation data
  POST /api/analyze               model -> verdict, governing check, checks with utilization, highlights,
                                  curves along the member, stages, extras, report text
  POST /api/loadtable             {model, spans, sdl_plf, class_u} -> allowable live load rows
  POST /api/open?name=<file>      raw .ebf or .json bytes -> {"product", "model"}
  POST /api/import_ebf            raw .ebf bytes -> model (kept for scripts)
  GET  /api/templates, /api/template?name=..   (kept for scripts) starting designs by name
"""
import json
import math
import os
import re
import sys
import tempfile
import threading
import traceback
import webbrowser
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import parse_qs, unquote, urlparse

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
if ROOT not in sys.path:
    sys.path.insert(0, ROOT)

from dt_solver import products  # noqa: E402
from dt_solver.json_input import from_dict, to_dict  # noqa: E402
from dt_solver.products.base import path_for_message  # noqa: E402
from dt_solver.products.results import summarize  # noqa: E402
from dt_solver.report import text_report  # noqa: E402
from dt_solver.solver import DoubleTeeSolver  # noqa: E402

TEMPLATES = {p.title: p.key for p in products.PRODUCTS}   # name -> product key (starting designs)
STATIC = {".css": "text/css; charset=utf-8", ".js": "text/javascript; charset=utf-8", ".svg": "image/svg+xml",
          ".html": "text/html; charset=utf-8", ".png": "image/png", ".ico": "image/x-icon"}


def clean(o):
    """JSON-safe: inf/nan -> None, tuples -> lists."""
    if isinstance(o, float):
        return o if math.isfinite(o) else None
    if isinstance(o, dict):
        return {str(k): clean(v) for k, v in o.items()}
    if isinstance(o, (list, tuple)):
        return [clean(v) for v in o]
    return o


def template(name):
    p = products.get(TEMPLATES.get(name, name))
    return p.template()


def props_dict(p):
    return {"A": p.A, "yb": p.yb, "I": p.I, "H": p.H, "Sb": p.Sb, "St": p.St}


# ---------------------------------------------------------------- preview (drawings)

def _elevation(dt, s, model):
    L = dt.length
    tops = [q[1] for poly in s.top_polys for q in poly]
    out = {"L": L, "H": s.geom.ymax, "H_total": max([s.geom.ymax] + tops), "ymin": s.geom.ymin,
           "bearings": [dt.bearing_start, L - dt.bearing_end], "bearing_length": dt.bearing_length,
           "topping": max(tops) - s.geom.ymax if tops else 0.0, "lifts": {}}
    for k in ("stripping", "transportation", "erection"):
        h = getattr(dt, k)
        if h.include:
            out["lifts"][k] = [h.left_lift, L - h.right_lift]
    seen = {}
    for q in dt.strands:
        key = (round(q.y, 3), round(q.debond_start, 2), round(q.debond_end, 2),
               tuple((round(a, 2), round(b, 3)) for a, b in q.profile) if q.profile else None)
        seen[key] = seen.get(key, 0) + 1
    out["strands"] = [{"y": k[0], "ds": k[1], "de": k[2], "profile": [list(p) for p in k[3]] if k[3] else None, "n": n}
                      for k, n in seen.items()]
    out["bars"] = [{"y": b.y, "x0": b.start, "x1": b.end, "kind": b.kind} for b in dt.bars]
    zones = []
    for z in dt.stirrup_zones:
        zones.append({"x0": z.start, "x1": z.start + z.length, "s": z.spacing})
        if z.symmetric:
            zones.append({"x0": L - z.start - z.length, "x1": L - z.start, "s": z.spacing})
    out["stirrups"] = zones
    out["lines"] = [{"x0": ll.start, "x1": ll.end, "w0": sum(ll.w_start.values()) * 12,
                     "w1": sum((ll.w_end or ll.w_start).values()) * 12, "ecc": ll.ecc_start,
                     "cases": sorted(k for k, v in ll.w_start.items() if v)} for ll in dt.line_loads]
    out["points"] = [{"x": p.x, "P": sum(p.P.values()) / 1000, "ecc": p.ecc} for p in dt.point_loads]
    out["moments"] = [{"x": m.x} for m in dt.point_moments]
    out["extras"] = _extras_drawing(dt)
    return out


def _flat(d, prefix=""):
    out = {}
    for k, v in (d or {}).items():
        if isinstance(v, dict):
            out.update(_flat(v, prefix + k + "."))
        else:
            out[prefix + k] = v
    return out


def _extras_drawing(dt):
    """Shapes for the elevation from the check modules: a module may define elevation(opts, member) -> list of
    {"type": "notch", "end": "start" | "end", "length", "depth"} (in); otherwise daps are guessed from the
    option names (length / depth per end)."""
    from dt_solver import checks
    shapes = []
    for name, mod in checks.modules():
        opts = dt.extras.get(name)
        if opts is None:
            continue
        if hasattr(mod, "elevation"):
            try:
                shapes += mod.elevation(opts, dt) or []
            except Exception:   # drawing only
                pass
            continue
        if name != "dap":
            continue
        try:
            flat = _flat(mod.to_dict(opts))
        except Exception:
            continue
        num = {k: v for k, v in flat.items() if isinstance(v, (int, float)) and not isinstance(v, bool)}
        both = not any(re.search(r"(end|right)", k) for k in num)
        for end, pat in (("start", r"(start|left)"), ("end", r"(end|right)")):
            if flat.get(end + ".dapped") is False:
                continue
            def pick(rx):
                for k, v in num.items():
                    if re.search(rx, k) and "bear" not in k and (both or re.search(pat, k)):
                        return v * (12.0 if k.endswith("_ft") else 1.0)
                return None
            ln, dp = pick(r"length|extension"), pick(r"depth|height")
            if ln and dp:
                shapes.append({"type": "notch", "end": end, "length": ln, "depth": dp})
    return shapes


def preview(model):
    dt = from_dict(model)
    s = DoubleTeeSolver(dt, locations=[0.5])
    g = s.geom
    return {
        "solids": g.solids, "voids": g.voids, "shear": g.shear, "topping": s.top_polys,
        "strands": [{"x": q.x, "y": q.y, "area": q.area, "debonded": bool(q.debond_start or q.debond_end),
                     "pull": q.pull if q.pull is not None else dt.strand_steel.pull,
                     "y_mid": q.y_at(dt.length / 2) if q.profile else None} for q in dt.strands],
        "bars": [{"x": b.x, "y": b.y, "area": b.area, "kind": b.kind} for b in dt.bars],
        "props": {"precast gross": props_dict(s.nc_gross), "precast transformed": props_dict(s.nc),
                  "composite gross": props_dict(s.comp_gross), "composite transformed": props_dict(s.comp)},
        "aps": dt.aps, "self_weight_plf": s.w_sw * 12, "topping_plf": s.w_top * 12, "vs": s.vs_ratio,
        "kind": dt.shape.kind, "describe": dt.shape.describe(), "depth": g.H,
        "elevation": _elevation(dt, s, model), "warnings": dt.warnings,
        "load_width_ft": _load_width(model),
    }


def _load_width(model):
    from dt_solver.products.loads import load_width_ft
    try:
        return load_width_ft(model)
    except Exception:
        return None


# ---------------------------------------------------------------- analysis

def analyze(model):
    dt = from_dict(model)
    prod = products.for_member(dt)
    s = DoubleTeeSolver(dt)
    # report rows at the named locations (supports, h/2, transfer, harp and load points, user points)
    from dt_solver.products.stations import named_locations, stations, location_table
    named = named_locations(dt, s.H)
    s.xr = stations(dt, s.H)
    res = s.run()
    ip = res["inplace"]
    strength, cap = ip.strength, ip.capacity
    combos = ip.combos
    n = len(s.xr)
    curves = {"x_ft": [r * s.L / 12 for r in s.xr], "xr": list(s.xr)}
    curves["Mu"] = [max(rows[j]["Mu"] for rows in strength.values()) / 12000 for j in range(n)]
    curves["Mu_min"] = [min(rows[j]["Mu"] for rows in strength.values()) / 12000 for j in range(n)]
    curves["phiMn"] = [cap[j]["phiMn"] / 12000 for j in range(n)]
    curves["phiMn_neg"] = [(cap[j]["phiMn_neg"] / 12000 if "phiMn_neg" in cap[j] else None) for j in range(n)]
    curves["Vu"] = [max(abs(rows[j]["Vu"]) for rows in strength.values()) / 1000 for j in range(n)]
    curves["phiVn"] = [min(rows[j]["phiVn"] for rows in strength.values()) / 1000 for j in range(n)]
    curves["Tu"] = [max(abs(rows[j].get("Tu", 0.0)) for rows in strength.values()) / 12000 for j in range(n)]
    curves["Vs_req"] = [max(rows[j]["Vs_req"] for rows in strength.values()) / 1000 for j in range(n)]
    curves["Av_req"] = [max(max(rows[j].get("Av_req_per_in", 0.0), rows[j].get("Av_min_per_in", 0.0))
                            for rows in strength.values()) * 12 for j in range(n)]
    curves["Av_prov"] = [min(rows[j].get("Av_prov_per_in", 0.0) for rows in strength.values()) * 12 for j in range(n)]
    curves["f_bot"] = [max(rows[j]["f_bot"] for rows in combos.values()) for j in range(n)]
    curves["f_top"] = [min(rows[j]["f_top"] for rows in combos.values()) for j in range(n)]
    curves["P"] = [next(iter(combos.values()))[j]["P"] / 1000 for j in range(n)]
    curves["fse"] = [next(iter(combos.values()))[j]["fse"] / 1000 for j in range(n)]
    stages = {}
    for key in ("transfer", "stripping", "transportation", "erection", "construction"):
        if key in res:
            pts = res[key].points
            stages[key] = {"summary": res[key].summary, "messages": res[key].messages,
                           "f_bot": [p["f_bot"] for p in pts], "f_top": [p["f_top"] for p in pts],
                           "t_lim": [p["tension_limit"] for p in pts], "c_lim": [-p["compression_limit"] for p in pts],
                           "M": [p["M"] / 12000 for p in pts]}
    sm = dict(ip.summary)
    sm["per_foot"] = s.per_foot
    summ = summarize(prod, dt, s, res)
    from dt_solver import checks as extra_checks
    titles = {name: getattr(mod, "TITLE", name) for name, mod in extra_checks.modules()}
    return {"product": prod.key, "summary": sm, "pass": summ["pass"], "verdict": summ["verdict"],
            "required": summ["required"], "governing": summ["governing"],
            "checks": summ["checks"], "highlights": summ["highlights"],
            "warnings": dt.warnings + [f"{titles.get(k, k).split(' (')[0]}: {w}" for k, v in (res.get("extras") or {}).items()
                                       if isinstance(v, dict) for w in v.get("warnings", []) if w not in dt.warnings],
            "messages": [m for k in res if k != "extras" for m in res[k].messages],
            "extras": res.get("extras", {}), "extras_titles": titles,
            "curves": curves, "stages": stages, "locations": location_table(dt, s, res, named),
            "topped": bool(getattr(s, "has_topping", False)), "span_ft": dt.span / 12,
            "service_limits": {"class_u": sm["class_u_limit_psi"], "class_t": sm["class_t_limit_psi"],
                               "comp": -sm["fc_total_limit_psi"]},
            "report": text_report(dt, s, res)}


def loadtable(body):
    from dt_solver.loadtable import load_table
    dt = from_dict(body["model"])
    spans = body.get("spans") or []
    return load_table(dt, spans, body.get("sdl_plf"), allow_class_t=not body.get("class_u", False))


# ---------------------------------------------------------------- validation

def _section_index(form):
    idx = {}
    for sec in form:
        for f in sec["fields"]:
            if f.get("path"):
                idx[f["path"]] = sec["id"]
    return idx


def _section_for(path, idx):
    if not path:
        return None
    if path in idx:
        return idx[path]
    best = None
    for p, sid in idx.items():
        if path.startswith(p + ".") or p.startswith(path + "."):
            if best is None or len(p) > len(best[0]):
                best = (p, sid)
    return best[1] if best else None


def _mild_source(model, i):
    """Expanded bar index (json_input.mild_from_dict order: bars, groups, mesh, wires) -> (table path, row)."""
    from dt_solver.json_input import mild_from_dict
    m = model.get("mild", {}) or {}
    for key in ("bars", "groups", "mesh", "wires"):
        for r, q in enumerate(m.get(key, []) or []):
            try:
                n = len(mild_from_dict({key: [q]}, model.get("length_ft", 0) * 12.0, None))
            except Exception:
                n = 1
            if i < n:
                return "mild." + key, r
            i -= n
    return "mild.bars", None


def _dap_warnings(model):
    """Input problems of the dapped-end check found before the analysis (the support beyond the nib)."""
    out = []
    ex = (model.get("extras") or {}).get("dap")
    if not ex or ex.get("enabled") is False:
        return out
    b = model.get("bearing", {}) or {}
    for side, key in (("start", "start_in"), ("end", "end_in")):
        e = ex.get(side) or {}
        if e.get("dapped", True) and e.get("length_in") is not None and (b.get(key) or 0.0) > e["length_in"] + 1e-9:
            out.append({"level": "warning", "path": f"extras.dap.{side}.length_in",
                        "message": f"{side} dap: the support ({b.get(key):g} in from the end) is beyond the "
                                   f"{e['length_in']:g} in dap, so the nib does not carry the reaction"})
    return out


def validate_model(model):
    from dt_solver.validate import validate
    try:
        prod = products.for_model(model)
    except KeyError as e:
        return {"product": None, "issues": [{"level": "error", "message": str(e), "path": "section", "section": None}]}
    issues = []
    try:
        dt = from_dict(model)
        for w in validate(dt):
            issues.append({"level": "info" if w.startswith("release limits") else "warning", "message": w})
    except KeyError as e:
        issues.append({"level": "error", "message": f"missing value: {e.args[0]}", "key": e.args[0]})
    except (ValueError, TypeError, ZeroDivisionError, IndexError, AttributeError) as e:
        issues.append({"level": "error", "message": str(e)})
    for it in issues:
        path, row = path_for_message(it["message"])
        if path is None and it.get("key"):
            path = _table_with_column(prod, it["key"])
        if path == "mild.bars" and row is not None:
            path, row = _mild_source(model, row)
        it["path"], it["row"] = path, row
    issues += _dap_warnings(model)
    try:
        issues += prod.validate(model)
    except Exception as e:  # a product hook must never break the GUI
        issues.append({"level": "warning", "message": f"product check failed: {e}"})
    idx = _section_index(prod.form())
    for it in issues:
        it.setdefault("row", None)
        it["section"] = _section_for(it.get("path"), idx)
    return {"product": prod.key, "issues": issues}


def _table_with_column(prod, key):
    for sec in prod.form():
        for f in sec["fields"]:
            if f.get("type") == "table" and any(c["key"] == key for c in f["columns"]):
                return f["path"]
    return None


# ---------------------------------------------------------------- files

def import_ebf(raw):
    from dt_solver.ebf_import import load_ebf
    fd, path = tempfile.mkstemp(suffix=".ebf")
    try:
        with os.fdopen(fd, "wb") as f:
            f.write(raw)
        return to_dict(load_ebf(path))
    finally:
        os.remove(path)


def canonical(model):
    """Any JSON design (shorthand such as strands.rows_in, debond, lift_in, mild groups) -> the explicit form the
    GUI edits, every value filled in; name, source and switched-off checks are kept."""
    out = to_dict(from_dict(model))
    for k in ("name", "source"):
        if k in model:
            out[k] = model[k]
    off = {k: v for k, v in (model.get("extras") or {}).items() if isinstance(v, dict) and v.get("enabled") is False}
    if off:
        out.setdefault("extras", {}).update(off)
    return out


def open_file(raw, name=""):
    if name.lower().endswith(".json") or raw.lstrip()[:1] in (b"{", b"\xef"):
        model = canonical(json.loads(raw.decode("utf-8-sig")))
    else:
        model = import_ebf(raw)
        if name:
            model["name"] = re.sub(r"\.ebf$", "", os.path.basename(name), flags=re.I)
    prod = products.for_model(model)
    return {"product": prod.key, "model": prod.normalize(model)}


class Handler(BaseHTTPRequestHandler):
    def log_message(self, fmt, *args):  # quiet
        pass

    def _send(self, code, body, ctype="application/json"):
        data = body if isinstance(body, bytes) else json.dumps(clean(body)).encode("utf-8")
        self.send_response(code)
        self.send_header("Content-Type", ctype)
        self.send_header("Content-Length", str(len(data)))
        self.send_header("Cache-Control", "no-store")
        self.end_headers()
        self.wfile.write(data)

    def _file(self, path, ctype):
        with open(path, "rb") as f:
            return self._send(200, f.read(), ctype)

    def do_GET(self):
        u = urlparse(self.path)
        p = unquote(u.path)
        try:
            if p in ("/", "/index.html"):
                return self._file(os.path.join(HERE, "home.html"), STATIC[".html"])
            if p.startswith("/app/"):
                products.get(p[5:].strip("/"))
                return self._file(os.path.join(HERE, "app.html"), STATIC[".html"])
            if p.startswith("/static/"):
                name = os.path.basename(p)
                ext = os.path.splitext(name)[1].lower()
                f = os.path.join(HERE, "static", name)
                if ext in STATIC and os.path.isfile(f):
                    return self._file(f, STATIC[ext])
                return self._send(404, {"error": "not found"})
            if p == "/api/products":
                return self._send(200, products.list_products())
            m = re.match(r"^/api/product/([\w-]+)(/template)?$", p)
            if m:
                prod = products.get(m.group(1))
                return self._send(200, prod.template() if m.group(2) else prod.schema())
            if p == "/api/templates":
                return self._send(200, list(TEMPLATES))
            if p == "/api/template":
                name = parse_qs(u.query).get("name", [next(iter(TEMPLATES))])[0]
                return self._send(200, template(name))
        except KeyError as e:
            return self._send(404, {"error": str(e)})
        except Exception as e:
            return self._send(400, {"error": f"{type(e).__name__}: {e}"})
        self._send(404, {"error": "not found"})

    def do_POST(self):
        n = int(self.headers.get("Content-Length", 0))
        raw = self.rfile.read(n)
        u = urlparse(self.path)
        try:
            if u.path == "/api/import_ebf":
                return self._send(200, import_ebf(raw))
            if u.path == "/api/open":
                return self._send(200, open_file(raw, parse_qs(u.query).get("name", [""])[0]))
            body = json.loads(raw or b"{}")
            if u.path == "/api/detect":
                return self._send(200, {"product": products.for_model(body).key})
            if u.path == "/api/validate":
                return self._send(200, validate_model(body))
            if u.path == "/api/preview":
                return self._send(200, preview(body))
            if u.path == "/api/analyze":
                return self._send(200, analyze(body))
            if u.path == "/api/loadtable":
                return self._send(200, loadtable(body))
            self._send(404, {"error": "not found"})
        except Exception as e:
            self._send(400, {"error": f"{type(e).__name__}: {e}", "trace": traceback.format_exc(limit=4)})


def serve(port=8765, open_browser=True):
    httpd = ThreadingHTTPServer(("127.0.0.1", port), Handler)
    url = f"http://127.0.0.1:{port}/"
    print(f"dt_solver GUI running at {url}  (Ctrl+C to stop)")
    if open_browser:
        threading.Timer(0.6, lambda: webbrowser.open(url)).start()
    try:
        httpd.serve_forever()
    except KeyboardInterrupt:
        pass
    finally:
        httpd.server_close()


if __name__ == "__main__":
    import argparse
    ap = argparse.ArgumentParser()
    ap.add_argument("--port", type=int, default=8765)
    ap.add_argument("--no-browser", action="store_true")
    a = ap.parse_args()
    serve(a.port, not a.no_browser)
