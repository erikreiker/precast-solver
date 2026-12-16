"""Command line for ebf_api.

  python -m ebf_api get FILE [PATH]                 value at a path (JSON)
  python -m ebf_api set FILE PATH VALUE (-o OUT | --in-place)   set one value
  python -m ebf_api summary FILE                    key inputs (JSON)
  python -m ebf_api strands FILE                    every strand: id, x, y, group, debonded, draped
  python -m ebf_api diff A B                        differences (JSON lines: path, a, b)
  python -m ebf_api apply FILE EDITS.json (-o OUT | --in-place)   run a list of operations
  python -m ebf_api ops FILE '[{"op": ...}]' (-o OUT | --in-place)  same, operations inline
  python -m ebf_api schema                          every high-level operation and its parameters
  python -m ebf_api check FILE                      validation warnings
  python -m ebf_api decode FILE [OUT.json]          readable JSON (numbers kept as written)

Writing commands (set, apply, ops) need -o OUT or --in-place; --dry-run instead prints the changes
(JSON) and writes nothing; --backup keeps FILE.bak when writing in place. Edits are all or
nothing: on any error nothing is written and the exit code is 2.

EDITS may be "-" to read the JSON from stdin, which avoids shell quoting. In PowerShell:
    '[{"op": "set_span_ft", "value": 60}]' | python -m ebf_api ops in.ebf - -o out.ebf
    Get-Content edits.json -Raw | python -m ebf_api apply in.ebf - -o out.ebf
(inline JSON as an argument needs the inner quotes escaped in Windows PowerShell 5.1:
 '[{\\"op\\": \\"set_span_ft\\", \\"value\\": 60}]'). For `set`, VALUE is parsed as JSON for number /
true-false / list fields; a text field takes VALUE as raw text.
"""
import argparse
import json
import os
import shutil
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


def _target(args):
    if args.output and args.in_place:
        raise EbfError("give -o OUT or --in-place, not both")
    target = args.output or (args.file if args.in_place else None)
    if not target and not args.dry_run:
        raise EbfError("nothing would be written: give -o OUT, --in-place, or --dry-run to preview")
    return target


def _write(b, args, target):
    problems = b.check()
    if target and not args.dry_run:
        if args.backup and os.path.abspath(target) == os.path.abspath(args.file):
            shutil.copyfile(args.file, args.file + ".bak")
        path = b.save(target)
        _out({"written": path, "warnings": problems})
    else:
        _out({"written": None, "note": "dry run: nothing written", "warnings": problems,
              "changes (a = before, b = after)": EbfDocument.open(args.file).diff(b.doc)})


def _read_edits(src, inline):
    if src == "-":
        text = sys.stdin.read()
    elif inline:
        text = src
    else:
        with open(src, encoding="utf-8-sig") as f:      # PowerShell's Out-File writes a BOM
            text = f.read()
    text = text.lstrip("﻿").strip()
    try:
        ops = json.loads(text)
    except ValueError as e:
        raise EbfError(f"edits are not valid JSON ({e}); in PowerShell pipe them in with '-' "
                       "(see python -m ebf_api -h)") from None
    if isinstance(ops, dict):
        ops = ops.get("ops", [ops])
    return ops


def _writer(p):
    p.add_argument("-o", "--output", help="write to this file")
    p.add_argument("--in-place", action="store_true", help="overwrite FILE")
    p.add_argument("--dry-run", action="store_true", help="print the changes, write nothing")
    p.add_argument("--backup", action="store_true", help="with --in-place: keep FILE.bak")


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
    _writer(s)
    sm = sub.add_parser("summary")
    sm.add_argument("file")
    st = sub.add_parser("strands")
    st.add_argument("file")
    d = sub.add_parser("diff")
    d.add_argument("a")
    d.add_argument("b")
    a = sub.add_parser("apply")
    a.add_argument("file")
    a.add_argument("edits", help="JSON file with a list of operations (or {\"ops\": [...]}); - reads stdin")
    _writer(a)
    o = sub.add_parser("ops")
    o.add_argument("file")
    o.add_argument("ops", help="JSON text: a list of operations; - reads stdin")
    _writer(o)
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
        elif args.cmd == "strands":
            _out(BeamFile.open(args.file).strands())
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
            target = _target(args)
            b = BeamFile.open(args.file)
            cur = b.doc.get(args.path)
            b.apply([{"op": "set", "path": args.path,
                      "value": args.value if isinstance(cur, str) else _value(args.value)}])
            _write(b, args, target)
        elif args.cmd in ("apply", "ops"):
            target = _target(args)
            ops = _read_edits(args.edits if args.cmd == "apply" else args.ops, inline=args.cmd == "ops")
            b = BeamFile.open(args.file)
            results = b.apply(ops)
            if any(r is not None for r in results):
                sys.stderr.write("results: " + json.dumps(results, default=str) + "\n")
            _write(b, args, target)
    except KeyError as e:
        sys.stderr.write(f"error: missing key {e}\n")
        return 2
    except (EbfError, OSError, ValueError, TypeError, AttributeError) as e:
        sys.stderr.write(f"error: {e}\n")
        return 2
    return 0


if __name__ == "__main__":
    sys.exit(main())
