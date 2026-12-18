"""Dump the Python GUI API's answers for every design we have, as the C# port's reference.

    python csharp\\golden\\make_golden.py

For each input (168 verification .ebf cases, 6 templates, samples\\*.json, each product's template) writes
csharp\\golden\\out\\<name>.json:
    {"input": <file name>, "open": open_file(...), "validate": ..., "preview": ..., "analyze": ...,
     "loadtable": ... (samples only)}
plus out\\_products.json (GET /api/products, each product's schema and template) and out\\_index.json.
An endpoint that raises is recorded as {"error": "<Type>: <message>"}: the C# must raise too.
"""
import glob
import json
import os
import sys
import traceback

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, ROOT)

from dt_solver import products  # noqa: E402
from dt_solver.gui import server  # noqa: E402

OUT = os.path.join(HERE, "out")


def call(fn, *a):
    try:
        return server.clean(fn(*a))
    except Exception as e:  # recorded: the port must fail the same way
        return {"error": f"{type(e).__name__}: {e}", "trace": traceback.format_exc(limit=3)}


def dump(name, raw, fname, spans=None):
    rec = {"input": fname}
    op = call(server.open_file, raw, fname)
    rec["open"] = op
    if isinstance(op, dict) and "model" in op:
        m = op["model"]
        rec["validate"] = call(server.validate_model, m)
        rec["preview"] = call(server.preview, m)
        rec["analyze"] = call(server.analyze, m)
        if spans:
            rec["loadtable"] = call(server.loadtable, {"model": m, "spans": spans, "sdl_plf": None})
    with open(os.path.join(OUT, name + ".json"), "w", encoding="utf-8") as f:
        json.dump(rec, f, indent=1, sort_keys=True, allow_nan=False)
    a = rec.get("analyze", {})
    return {"name": name, "input": fname, "ok": isinstance(a, dict) and "error" not in a,
            "verdict": a.get("verdict") if isinstance(a, dict) else None}


def main(only=None):
    os.makedirs(OUT, exist_ok=True)
    index = []
    inputs = []
    for p in sorted(glob.glob(os.path.join(ROOT, "verification", "cases", "*.ebf"))):
        inputs.append(("case_" + os.path.splitext(os.path.basename(p))[0], p, None))
    for p in sorted(glob.glob(os.path.join(ROOT, "verification", "templates", "*.ebf"))):
        inputs.append(("tmpl_" + os.path.splitext(os.path.basename(p))[0], p, None))
    for p in sorted(glob.glob(os.path.join(ROOT, "samples", "*.json"))):
        inputs.append(("sample_" + os.path.splitext(os.path.basename(p))[0], p, [30, 40, 50]))
    for name, path, spans in inputs:
        if only and only not in name:
            continue
        with open(path, "rb") as f:
            raw = f.read()
        safe = "".join(c if c.isalnum() or c in "-_." else "_" for c in name)
        index.append(dump(safe, raw, os.path.basename(path), spans))
        print(index[-1])
    for p in products.PRODUCTS:   # each product's starting design, through the same endpoints
        raw = json.dumps(p.template()).encode("utf-8")
        index.append(dump("product_" + p.key, raw, p.key + ".json"))
        print(index[-1])
    prods = {"list": server.clean(products.list_products()),
             "schema": {p.key: server.clean(p.schema()) for p in products.PRODUCTS},
             "template": {p.key: server.clean(p.template()) for p in products.PRODUCTS}}
    with open(os.path.join(OUT, "_products.json"), "w", encoding="utf-8") as f:
        json.dump(prods, f, indent=1, sort_keys=True, allow_nan=False)
    if not only:
        with open(os.path.join(OUT, "_index.json"), "w", encoding="utf-8") as f:
            json.dump(index, f, indent=1)


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else None)
