"""Local web GUI for dt_solver (standard library only).

    python -m dt_solver gui [--port 8765] [--no-browser]

Serves index.html and a small JSON API on 127.0.0.1:
  GET  /                      the GUI
  GET  /api/templates         names of the starting designs
  GET  /api/template?name=..  a starting design (JSON model)
  POST /api/preview           model -> geometry, strands, section properties
  POST /api/analyze           model -> results (summaries, curves along the member, report text)
  POST /api/loadtable         {model, spans, sdl_plf, class_u} -> allowable live load rows
  POST /api/import_ebf        raw .ebf bytes -> model
"""
import json
import math
import os
import sys
import tempfile
import threading
import traceback
import webbrowser
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import parse_qs, urlparse

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
if ROOT not in sys.path:
    sys.path.insert(0, ROOT)

from dt_solver import section as sec  # noqa: E402
from dt_solver.json_input import from_dict, to_dict  # noqa: E402
from dt_solver.report import text_report  # noqa: E402
from dt_solver.solver import DoubleTeeSolver  # noqa: E402

TEMPLATES = {  # name -> file (Eriksson's own starting projects for each section type, plus the demo)
    "Double tee (12DT32, 50 ft)": os.path.join(ROOT, "verification", "cases", "DT 50ft 750.ebf"),
    "Inverted tee": os.path.join(ROOT, "verification", "cases", "T-Inverted T.ebf"),
    "L beam": os.path.join(ROOT, "verification", "cases", "T-L Beam.ebf"),
    "Spandrel": os.path.join(ROOT, "verification", "cases", "T-Spandrel.ebf"),
    "Hollow core slab": os.path.join(ROOT, "verification", "cases", "T-Hollow Core Slab.ebf"),
    "Stadium riser": os.path.join(ROOT, "verification", "cases", "T-Stadium Riser.ebf"),
}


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
    from dt_solver.ebf_import import load_ebf
    path = TEMPLATES[name]
    d = to_dict(load_ebf(path))
    d["name"] = name
    return d


def props_dict(p):
    return {"A": p.A, "yb": p.yb, "I": p.I, "H": p.H, "Sb": p.Sb, "St": p.St}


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
        "kind": dt.shape.kind, "describe": dt.shape.describe(),
    }


def analyze(model):
    dt = from_dict(model)
    s = DoubleTeeSolver(dt)
    res = s.run()
    ip = res["inplace"]
    strength, cap = ip.strength, ip.capacity
    combos = ip.combos
    n = len(s.xr)
    curves = {"x_ft": [r * s.L / 12 for r in s.xr], "xr": list(s.xr)}
    curves["Mu"] = [max(rows[j]["Mu"] for rows in strength.values()) / 12000 for j in range(n)]
    curves["phiMn"] = [cap[j]["phiMn"] / 12000 for j in range(n)]
    curves["Vu"] = [max(abs(rows[j]["Vu"]) for rows in strength.values()) / 1000 for j in range(n)]
    curves["phiVn"] = [min(rows[j]["phiVn"] for rows in strength.values()) / 1000 for j in range(n)]
    curves["Tu"] = [max(abs(rows[j].get("Tu", 0.0)) for rows in strength.values()) / 12000 for j in range(n)]
    curves["Vs_req"] = [max(rows[j]["Vs_req"] for rows in strength.values()) / 1000 for j in range(n)]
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
    from dt_solver.solver import checks
    cs = checks(res)
    return {"summary": sm, "pass": all(ok for _, ok, _ in cs), "handling_ok": True,
            "checks": [{"name": n, "ok": ok, "detail": d} for n, ok, d in cs], "warnings": dt.warnings,
            "messages": [m for k in res if k != "extras" for m in res[k].messages],
            "extras": res.get("extras", {}),
            "curves": curves, "stages": stages,
            "service_limits": {"class_u": sm["class_u_limit_psi"], "class_t": sm["class_t_limit_psi"],
                               "comp": -sm["fc_total_limit_psi"]},
            "report": text_report(dt, s, res)}


def loadtable(body):
    from dt_solver.loadtable import load_table
    dt = from_dict(body["model"])
    spans = body.get("spans") or []
    return load_table(dt, spans, body.get("sdl_plf"), allow_class_t=not body.get("class_u", False))


def import_ebf(raw):
    from dt_solver.ebf_import import load_ebf
    fd, path = tempfile.mkstemp(suffix=".ebf")
    try:
        with os.fdopen(fd, "wb") as f:
            f.write(raw)
        return to_dict(load_ebf(path))
    finally:
        os.remove(path)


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

    def do_GET(self):
        u = urlparse(self.path)
        if u.path in ("/", "/index.html"):
            with open(os.path.join(HERE, "index.html"), "rb") as f:
                return self._send(200, f.read(), "text/html; charset=utf-8")
        if u.path == "/api/templates":
            return self._send(200, list(TEMPLATES))
        if u.path == "/api/template":
            name = parse_qs(u.query).get("name", [next(iter(TEMPLATES))])[0]
            try:
                return self._send(200, template(name))
            except Exception as e:
                return self._send(400, {"error": str(e)})
        self._send(404, {"error": "not found"})

    def do_POST(self):
        n = int(self.headers.get("Content-Length", 0))
        raw = self.rfile.read(n)
        try:
            if self.path == "/api/import_ebf":
                return self._send(200, import_ebf(raw))
            body = json.loads(raw or b"{}")
            if self.path == "/api/preview":
                return self._send(200, preview(body))
            if self.path == "/api/analyze":
                return self._send(200, analyze(body))
            if self.path == "/api/loadtable":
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
