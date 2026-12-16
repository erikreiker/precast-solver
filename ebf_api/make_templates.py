"""Rebuild ebf_api/templates/*.json from real Eriksson-written files in verification/cases.

    python -m ebf_api.make_templates

Each template is one list item as Eriksson saved it (numbers spelled as in the file). References
from inside the item to objects outside it are stored as {"$ref": "@<path>"} and re-pointed at
the same path of the target file when the template is used.
"""
import json
import os

from .document import EbfDocument, dumps, format_path, parse_path, short_type

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CASES = os.path.join(ROOT, "verification", "cases")
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "templates")

# template name: (source case, item path, lists it serves)
SOURCES = {
    "DoubleTStrand": ("DT 50ft 750", "Reinforcement.StrandGroups[0]", ["Reinforcement.StrandGroups"]),
    "StrandGroup": ("T-Inverted T", "Reinforcement.StrandGroups[0]", ["Reinforcement.StrandGroups"]),
    "Debonding": ("DT 50ft 750", "Reinforcement.Debonding[0]", ["Reinforcement.Debonding"]),
    "StrandDraping": ("DT 50ft harped 2pt", "Reinforcement.Draping[0]", ["Reinforcement.Draping"]),
    "Rebar": ("DT 50ft rebar", "Reinforcement.Rebar[0]", ["Reinforcement.Rebar"]),
    "Mesh": ("DT 50ft mesh", "Reinforcement.Mesh[0]", ["Reinforcement.Mesh"]),
    "TransverseReinforcementEntity": ("DT 60ft stirrups", "Reinforcement.TransverseReinforcement.TransverseEntity[0]",
                                      ["Reinforcement.TransverseReinforcement.TransverseEntity"]),
    "DistributedLoad": ("DT 50ft 750", "StructuralModel.DistributedLoads[0]", ["StructuralModel.DistributedLoads"]),
    "ConcentratedLoad": ("DT 50ft point loads", "StructuralModel.ConcentratedLoads[0]",
                         ["StructuralModel.ConcentratedLoads", "StructuralModel.PointMoments"]),
    "LoadCombination": ("DT 50ft 750", "DesignCriteria.ServiceCombinations[0]",
                        ["DesignCriteria.ServiceCombinations", "DesignCriteria.StrengthCombinations"]),
}


def indent(text, step=2):
    """Re-indent compact JSON without re-serializing numbers."""
    out, depth, in_str, esc = [], 0, False, False
    nl = lambda: "\n" + " " * (step * depth)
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
        elif ch in "{[":
            depth += 1
            out.append(ch + nl())
        elif ch in "}]":
            depth -= 1
            if out and out[-1].strip() in ("{", "["):
                out[-1] = out[-1].strip()
            else:
                out.append(nl())
            out.append(ch)
        elif ch == ",":
            out.append("," + nl())
        elif ch == ":":
            out.append(": ")
        else:
            out.append(ch)
    return "".join(out)


def extract(doc, path):
    item = doc.node(path)
    inner = set()

    def collect(n):
        if isinstance(n, dict):
            if "$id" in n:
                inner.add(n["$id"])
            for v in n.values():
                collect(v)
        elif isinstance(n, list):
            for v in n:
                collect(v)
    collect(item)

    def fix(n):
        if isinstance(n, dict):
            if "$ref" in n and n["$ref"] not in inner:
                return {"$ref": "@" + doc.path_of(doc.deref(n))}
            return {k: fix(v) for k, v in n.items()}
        if isinstance(n, list):
            return [fix(v) for v in n]
        return n
    return fix(item)


def main():
    os.makedirs(OUT, exist_ok=True)
    for name, (case, path, lists) in SOURCES.items():
        doc = EbfDocument.open(os.path.join(CASES, case + ".ebf"))
        obj = extract(doc, path)
        assert short_type(obj["$type"]) == name, (name, obj["$type"])
        head = {"type": obj["$type"], "lists": [format_path(parse_path(p)) for p in lists],
                "source": f"verification/cases/{case}.ebf : {path}"}
        text = dumps({**head, "object": obj})
        with open(os.path.join(OUT, name + ".json"), "w", encoding="utf-8", newline="\n") as f:
            f.write(indent(text) + "\n")
        json.loads(text)
        print("wrote", name)


if __name__ == "__main__":
    main()
