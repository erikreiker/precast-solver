"""Decode / encode Eriksson Beam project files (.ebf) to and from plain JSON.

Format (from Eriksson.Core.Project.Beam.BeamProject, ErikssonDataStructure.dll v5):
  * The project is serialized with Newtonsoft.Json (TypeNameHandling.All,
    PreserveReferencesHandling.Objects, full assembly-qualified "$type" names).
  * Every UTF-16 code unit of that JSON is shifted by BeamProject.JsonShift (+14),
    wrapping by 0xFFFF, and the result is written as UTF-8 text.
  * On open, a file whose first char minus 14 is '{' is treated as shifted JSON;
    anything else is a legacy BinaryFormatter file, which this module does not read.

This module is pure Python and needs neither .NET nor Eriksson Beam.
"""
import json

JSON_SHIFT = 14
WRAP = 0xFFFF


def shift(text, amount):
    out = []
    for ch in text:
        code = ord(ch) + amount
        if code > WRAP:
            code -= WRAP
        elif code < 0:
            code += WRAP
        out.append(chr(code))
    return "".join(out)


def reformat(text, indent=None):
    """Re-indent (or minify, indent=None) JSON without re-serializing it, so number
    spellings such as Newtonsoft's 6E-06 and key order survive byte for byte."""
    out, depth, in_str, esc = [], 0, False, False
    newline = (lambda: "\n" + " " * (indent * depth)) if indent else (lambda: "")
    for ch in text:
        if in_str:
            out.append(ch)
            if esc:
                esc = False
            elif ch == "\\":
                esc = True
            elif ch == '"':
                in_str = False
        elif ch == '"':
            in_str = True
            out.append(ch)
        elif ch in " \t\r\n":
            continue
        elif ch in "{[":
            depth += 1
            out.append(ch + newline())
        elif ch in "}]":
            depth -= 1
            if out and out[-1].strip() in ("{", "["):
                out[-1] = out[-1].strip()  # keep empty {} and [] on one line
            else:
                out.append(newline())
            out.append(ch)
        elif ch == ",":
            out.append("," + newline())
        elif ch == ":":
            out.append(": " if indent else ":")
        else:
            out.append(ch)
    return "".join(out)


def read_json_text(path):
    """Return the decoded JSON text of an .ebf file (exactly as Eriksson wrote it)."""
    with open(path, "r", encoding="utf-8-sig", errors="surrogatepass") as f:
        raw = f.read()
    if not raw or ord(raw[0]) - JSON_SHIFT != ord("{"):
        raise ValueError(f"{path}: not shifted JSON (legacy BinaryFormatter .ebf?)")
    return shift(raw, -JSON_SHIFT)


def load(path):
    """Parse an .ebf file into Python objects (dicts/lists)."""
    return json.loads(read_json_text(path))


def decode(src, dst):
    """.ebf -> indented JSON file."""
    text = read_json_text(src)
    json.loads(text)  # validate
    with open(dst, "w", encoding="utf-8", errors="surrogatepass", newline="\n") as f:
        f.write(reformat(text, indent=2))


def encode(src, dst):
    """JSON file -> .ebf. Whitespace is stripped; everything else is kept as written."""
    with open(src, "r", encoding="utf-8", errors="surrogatepass") as f:
        text = f.read()
    json.loads(text)  # validate edits before writing a file Eriksson Beam would reject
    # Eriksson writes Formatting.None; key order matters since "$id"/"$type" must come first.
    with open(dst, "w", encoding="utf-8", errors="surrogatepass", newline="") as f:
        f.write(shift(reformat(text), JSON_SHIFT))
