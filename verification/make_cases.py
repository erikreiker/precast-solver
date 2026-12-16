"""Write Eriksson Beam .ebf variants of the demo double tee for verification.

Each case edits values in the decoded demo file (types, ids and references are left alone, which
Eriksson needs) and re-encodes it. Run with any Python; then extract_reference.py with .venv32.
"""
import json
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, ROOT)
from eriksson_beam import codec  # noqa: E402

TEMPLATE = os.path.join(ROOT, "verification", "cases", "DT 50ft 750.ebf")
OUT = os.path.join(ROOT, "verification", "cases")


def ec(fc, w=150.0):
    return round(33 * w ** 1.5 * fc ** 0.5, 0)


def get(d, path):
    for k in path.split("."):
        if isinstance(d, dict) and "$values" in d and k.isdigit():
            d = d["$values"][int(k)]
        elif isinstance(d, list):
            d = d[int(k)]
        else:
            d = d[k]
    return d


def put(d, path, value):
    head, _, last = path.rpartition(".")
    obj = get(d, head) if head else d
    if last not in obj:
        raise KeyError(path)
    obj[last] = value


def load_line(d, field, plf):
    for end in ("StartLoad", "EndLoad"):
        put(d, f"StructuralModel.DistributedLoads.0.{end}.{field}", plf)


CASES = {
    "DT 50ft untopped": [
        ("ConcreteExtents.Topping.IsIncluded", False),
        ("ConcreteExtents.Topping.StartThickness", 0.0),
        ("ConcreteExtents.Topping.MidThickness", 0.0),
        ("ConcreteExtents.Topping.EndThickness", 0.0),
        ("StructuralModel.AutoAddToppingWeight", False),
        ("live", 100.0), ("sdl", 10.0),
    ],
    "DT 62ft 16 strands": [
        ("ConcreteExtents.Length", 744.0),
        ("Reinforcement.StrandGroups.0.RowQuantity", 8),
        ("Reinforcement.StrandGroups.0.TotalArea", round(16 * 0.153, 4)),
        ("debond", []),
        ("live", 400.0),
    ],
    "DT 48ft pull75 fci4500": [
        ("ConcreteExtents.Length", 576.0),
        ("Reinforcement.StrandGroups.0.PercentPull", 0.75),
        ("DesignCriteria.Concrete.Precast.Fci", 4500.0),
        ("DesignCriteria.Concrete.Precast.Eci", ec(4500.0)),
        ("Reinforcement.StrandGroups.0.RowQuantity", 4),
        ("Reinforcement.StrandGroups.0.TotalArea", round(8 * 0.153, 4)),
        ("debond", []),
        ("live", 500.0),
    ],
    "DT 56ft bearing offset roof": [
        ("ConcreteExtents.Length", 672.0),
        ("StructuralModel.Bearing.StartBearing.Location.Location", 6.0),
        ("StructuralModel.Bearing.EndBearing.Location.Location", 6.0),
        ("StructuralModel.TreatRoofLoadsAsLiveLoads", False),
        ("live", 0.0), ("roof", 450.0), ("sdl", 200.0),
        ("Reinforcement.StrandGroups.0.RowQuantity", 6),
        ("Reinforcement.StrandGroups.0.TotalArea", round(12 * 0.153, 4)),
    ],
}


def main():
    names = sys.argv[1:] or list(CASES)
    base = json.loads(codec.read_json_text(TEMPLATE))
    for name in names:
        d = json.loads(json.dumps(base))
        for path, value in CASES[name]:
            if path == "live":
                load_line(d, "Live", value)
            elif path == "roof":
                load_line(d, "Roof", value)
            elif path == "sdl":
                load_line(d, "DeadComposite", value)
            elif path == "debond":
                d["Reinforcement"]["Debonding"]["$values"] = value
            else:
                put(d, path, value)
        dst = os.path.join(OUT, name + ".ebf")
        d["FileName"] = dst
        text = json.dumps(d, separators=(",", ":"), ensure_ascii=False)
        with open(dst, "w", encoding="utf-8", errors="surrogatepass", newline="") as f:
            f.write(codec.shift(text, codec.JSON_SHIFT))
        print("wrote", dst)


if __name__ == "__main__":
    main()
