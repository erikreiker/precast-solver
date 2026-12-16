"""Precast prestressed double tee solver.

  python -m dt_solver analyze  DESIGN.(json|ebf) [--csv points.csv] [--json summary.json] [--brief]
  python -m dt_solver loadtable DESIGN.(json|ebf) --spans 40:70:5 [--sdl 120] [--class-u] [--csv out.csv]
  python -m dt_solver verify   [cases...]     compare against Eriksson Beam reference results
  python -m dt_solver products                list the products (double tee, T-girder, L-girder, spandrel, ...)
  python -m dt_solver new PRODUCT -o design.json [--set key=value ...] [--path dotted.path=value ...]
                                              new design from the product's template; --set passes keyword
                                              arguments of products.<product>.new() (e.g. --set span_ft=60
                                              --set live_psf=50), --path sets any value of the JSON model
  python -m dt_solver gui [--port 8765] [--no-browser]
"""
import argparse
import os
import sys

from .json_input import load_any
from .solver import DoubleTeeSolver


def _spans(text):
    if ":" in text:
        a, b, c = (float(v) for v in text.split(":"))
        out, s = [], a
        while s <= b + 1e-9:
            out.append(round(s, 3))
            s += c
        return out
    return [float(v) for v in text.split(",")]


def main(argv=None):
    ap = argparse.ArgumentParser(prog="dt_solver", description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = ap.add_subparsers(dest="cmd", required=True)
    a = sub.add_parser("analyze", help="full analysis and code checks")
    a.add_argument("design")
    a.add_argument("--csv", help="write every analysis point to this CSV")
    a.add_argument("--json", help="write the stage summaries as JSON")
    a.add_argument("--brief", action="store_true", help="skip the tenth-point table")
    t = sub.add_parser("loadtable", help="allowable uniform live load for a range of spans")
    t.add_argument("design")
    t.add_argument("--spans", required=True, help="start:stop:step in ft, or a comma list")
    t.add_argument("--sdl", type=float, help="superimposed dead load, plf (default: the design's)")
    t.add_argument("--class-u", action="store_true", help="require Class U (default allows Class T)")
    t.add_argument("--csv")
    v = sub.add_parser("verify", help="compare with Eriksson Beam reference runs")
    v.add_argument("cases", nargs="*")
    sub.add_parser("products", help="list the products")
    n = sub.add_parser("new", help="new design (JSON) from a product template")
    n.add_argument("product")
    n.add_argument("-o", "--out", help="output .json (default: print)")
    n.add_argument("--set", action="append", default=[], metavar="KEY=VALUE",
                   help="keyword argument of the product's new() (value parsed as JSON when possible)")
    n.add_argument("--path", action="append", default=[], metavar="DOTTED.PATH=VALUE", help="set any model value")
    g = sub.add_parser("gui", help="open the input / results GUI in the browser")
    g.add_argument("--port", type=int, default=8765)
    g.add_argument("--no-browser", action="store_true")
    args = ap.parse_args(argv)

    if args.cmd == "products":
        from . import products
        for p in products.PRODUCTS:
            print(f"{p.key:15s} {p.title:28s} {p.short}")
        return
    if args.cmd == "new":
        import inspect
        import json
        from . import products

        def val(s):
            try:
                return json.loads(s)
            except ValueError:
                return s
        prod = products.get(args.product)
        kw = {}
        for item in args.set:
            k, _, v = item.partition("=")
            kw[k.strip()] = val(v)
        over = {}
        for item in args.path:
            k, _, v = item.partition("=")
            over[k.strip()] = val(v)
        if over:
            kw["overrides"] = over
        try:
            m = prod.new(**kw)
        except TypeError as e:
            sig = ", ".join(p for p in inspect.signature(prod.new).parameters)
            sys.exit(f"{e}\n{prod.key}.new() accepts: {sig}")
        text = json.dumps(m, indent=1)
        if args.out:
            with open(args.out, "w", encoding="utf-8") as f:
                f.write(text)
            print(f"{prod.title} written to {args.out}")
        else:
            print(text)
        return
    if args.cmd == "gui":
        from .gui.server import serve
        return serve(args.port, not args.no_browser)

    if args.cmd == "analyze":
        from .report import points_csv, summary_json, text_report
        dt = load_any(args.design)
        s = DoubleTeeSolver(dt)
        res = s.run()
        sys.stdout.write(text_report(dt, s, res, tenth_points=not args.brief))
        if args.csv:
            points_csv(s, res, args.csv)
            print("points written to", args.csv)
        if args.json:
            with open(args.json, "w") as f:
                f.write(summary_json(dt, res))
            print("summary written to", args.json)
    elif args.cmd == "loadtable":
        from .loadtable import load_table
        dt = load_any(args.design)
        rows = load_table(dt, _spans(args.spans), args.sdl, allow_class_t=not args.class_u)
        print(f"Load table: {dt.name}  (allowable superimposed live load; Class {'U' if args.class_u else 'U/T'})")
        print(f"{'span ft':>8} {'live plf':>9} {'live psf':>9} {'camber rel.':>12} {'erection':>9} {'long-term':>10}  controls")
        for r in rows:
            print(f"{r['span_ft']:8g} {r['live_plf']:9.0f} {r['live_psf']:9.1f} {r.get('camber_release_in', float('nan')):12.2f}"
                  f" {r.get('camber_erection_in', float('nan')):9.2f} {r.get('camber_longterm_in', float('nan')):10.2f}  {r['controls']}")
        if args.csv:
            import csv
            with open(args.csv, "w", newline="") as f:
                wr = csv.DictWriter(f, fieldnames=list(rows[0].keys()))
                wr.writeheader()
                wr.writerows(rows)
            print("written", args.csv)
    elif args.cmd == "verify":
        root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
        sys.path.insert(0, os.path.join(root, "verification"))
        import verify_all
        sys.exit(verify_all.main(args.cases))


if __name__ == "__main__":
    main()
