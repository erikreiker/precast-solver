"""Command line.

  python -m eriksson_beam report FILE.ebf [...]
  python -m eriksson_beam batch SPANS.csv --template T.ebf --out DIR
  python -m eriksson_beam decode FILE.ebf FILE.json      (no .NET needed)
  python -m eriksson_beam encode FILE.json FILE.ebf      (no .NET needed)
"""
import argparse
import sys

from . import codec


def main(argv=None):
    ap = argparse.ArgumentParser(prog="eriksson_beam", description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = ap.add_subparsers(dest="cmd", required=True)
    p = sub.add_parser("report", help="analyse .ebf files and print the controlling results")
    p.add_argument("files", nargs="+")
    p = sub.add_parser("batch", help="one .ebf + results.csv row per line of a spans CSV")
    p.add_argument("spans")
    p.add_argument("--template", required=True)
    p.add_argument("--out", required=True)
    for name in ("decode", "encode"):
        p = sub.add_parser(name)
        p.add_argument("src")
        p.add_argument("dst")
    args = ap.parse_args(argv)

    if args.cmd in ("decode", "encode"):
        getattr(codec, args.cmd)(args.src, args.dst)
        return 0

    from . import Beam, run_batch, verify_licence, LicenceError
    try:
        print("Licence: " + verify_licence())
    except LicenceError as ex:
        print(ex, file=sys.stderr)
        return 3

    if args.cmd == "report":
        failures = 0
        for path in args.files:
            try:
                result = Beam.open(path).analyse()
                print(f"\n==== {path}\n" + result.to_text(), end="")
            except Exception as ex:
                failures += 1
                print(f"{path}: {ex}", file=sys.stderr)
        return 1 if failures else 0

    def progress(name, outcome):
        if isinstance(outcome, Exception):
            print(f"{name}: ERROR {outcome}", file=sys.stderr)
        else:
            print(f"{name}: {outcome.status}  flexure {outcome.flexure_util:.3f}, shear {outcome.shear_util:.3f}, "
                  f"class {outcome.service_class}, live defl {outcome.defl_live_in:.2f} in")

    outcomes = run_batch(args.spans, args.template, args.out, on_row=progress)
    print("Results: " + __import__("os").path.join(__import__("os").path.abspath(args.out), "results.csv"))
    return 1 if any(isinstance(o, Exception) for _, o in outcomes) else 0


if __name__ == "__main__":
    sys.exit(main())
