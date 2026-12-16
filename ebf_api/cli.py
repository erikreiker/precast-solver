"""Command line for ebf_api.

  python -m ebf_api get FILE PATH                 value at a path (JSON)
  python -m ebf_api set FILE PATH VALUE [-o OUT]  set one value (VALUE is JSON, else text)
  python -m ebf_api summary FILE                  key inputs (JSON)
  python -m ebf_api diff A B                      differences (JSON lines: path, a, b)
  python -m ebf_api apply FILE EDITS.json -o OUT  run a list of operations
  python -m ebf_api schema                        every high-level operation and its parameters
  python -m ebf_api ops FILE '[{"op": ...}]' -o OUT   same as apply, operations inline
  python -m ebf_api check FILE                    validation warnings
  python -m ebf_api decode FILE [OUT.json]        readable JSON (numbers kept as written)

`set` without -o changes FILE in place; `apply` / `ops` need -o OUT or --in-place. Add --dry-run
to any of them to see the changes (JSON) without writing anything.
"""
import argparse
import json
import sys

from .beam import BeamFile, schema
from .document import EbfDocument, EbfError


def _value(text):
    try:
        return json.loads(text)
    except ValueError:
        return text


def _out(obj):
    sys.stdout.write(json.dumps(obj, indent=2, default=str) + "\n")


def _write(b, args):
    target = args.output or (args.file if args.in_place else None)
    problems = b.check()
    if target and not args.dry_run:
        path = b.save(target)
        _out({"written": path, "warnings": problems})
    else:
        _out({"written": None, "note": "dry run: nothing written (give -o OUT or --in-place)", "warnings": problems,
              "changes (a = before, b = after)": EbfDocument.open(args.file).diff(b.doc)})


def main(argv=None):
    ap = argparse.ArgumentParser(prog="python -m ebf_api", description=__doc__,
                                 formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = ap.add_subparsers(dest="cmd", required=True)
    g = sub.add_parser("get")
    g.add_argument("file")
    g.add_argument("path", nargs="?", default="")
    s = sub.add_parser("set")
    s.add_argument("file")
    s.add_argument("path")
    s.add_argument("value")
    s.add_argument("-o", "--output")
    s.add_argument("--dry-run", action="store_true")
    sm = sub.add_parser("summary")
    sm.add_argument("file")
    d = sub.add_parser("diff")
    d.add_argument("a")
    d.add_argument("b")
    a = sub.add_parser("apply")
    a.add_argument("file")
    a.add_argument("edits", help="JSON file: a list of operations (or {\"ops\": [...]})")
    a.add_argument("-o", "--output")
    a.add_argument("--in-place", action="store_true")
    a.add_argument("--dry-run", action="store_true")
    o = sub.add_parser("ops")
    o.add_argument("file")
    o.add_argument("ops", help="JSON text: a list of operations")
    o.add_argument("-o", "--output")
    o.add_argument("--in-place", action="store_true")
    o.add_argument("--dry-run", action="store_true")
    sub.add_parser("schema")
    c = sub.add_parser("check")
    c.add_argument("file")
    dc = sub.add_parser("decode")
    dc.add_argument("file")
    dc.add_argument("out", nargs="?")
    args = ap.parse_args(argv)

    try:
        if args.cmd == "schema":
            _out(schema())
        elif args.cmd == "get":
            _out(EbfDocument.open(args.file).get(args.path))
        elif args.cmd == "summary":
            _out(BeamFile.open(args.file).summary())
        elif args.cmd == "check":
            _out(BeamFile.open(args.file).check())
        elif args.cmd == "diff":
            for row in EbfDocument.open(args.a).diff(EbfDocument.open(args.b)):
                sys.stdout.write(json.dumps(row, default=str) + "\n")
        elif args.cmd == "decode":
            from .make_templates import indent
            text = indent(EbfDocument.open(args.file).to_json_text()) + "\n"
            if args.out:
                with open(args.out, "w", encoding="utf-8", errors="surrogatepass", newline="\n") as f:
                    f.write(text)
            else:
                sys.stdout.write(text)
        elif args.cmd == "set":
            b = BeamFile.open(args.file)
            b.doc.set(args.path, _value(args.value))
            args.in_place = True
            _write(b, args)
        elif args.cmd in ("apply", "ops"):
            if args.cmd == "apply":
                with open(args.edits, encoding="utf-8") as f:
                    ops = json.load(f)
            else:
                ops = json.loads(args.ops)
            if isinstance(ops, dict):
                ops = ops.get("ops", [ops])
            b = BeamFile.open(args.file)
            results = b.apply(ops)
            if any(r is not None for r in results):
                sys.stderr.write("results: " + json.dumps(results) + "\n")
            _write(b, args)
    except (EbfError, OSError, KeyError) as e:
        sys.stderr.write(f"error: {e}\n")
        return 2
    return 0


if __name__ == "__main__":
    sys.exit(main())
