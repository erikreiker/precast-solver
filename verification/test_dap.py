"""Unit tests for dt_solver.checks.dap (design-tool behaviour beyond the Eriksson comparisons).

    python verification\\test_dap.py
"""
import copy
import json
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, ROOT)
from dt_solver.checks import dap  # noqa: E402
from dt_solver.ebf_import import load_ebf  # noqa: E402
from dt_solver.solver import DoubleTeeSolver  # noqa: E402

CASES = os.path.join(ROOT, "verification", "cases")


def member(name, opts=None):
    dt = load_ebf(os.path.join(CASES, name + ".ebf"))
    dt.extras.pop("dap", None)
    if opts is not None:
        dt.extras["dap"] = opts
    return dt


def raises(fn, text):
    try:
        fn()
    except ValueError as e:
        assert text in str(e), (text, str(e))
        return
    raise AssertionError(f"no ValueError ({text})")


def test_validation():
    for spec, text in (({"height_in": 30.0}, "leaves no nib"), ({"height_in": 31.5}, "leaves no nib"),
                       ({"height_in": 0.0}, "height must be > 0"), ({"length_in": 0.0}, "length must be > 0"),
                       ({"length_in": 400.0}, "exceeds half the member length")):
        o = dap.from_dict({"start": dict({"dapped": True, "height_in": 14.0, "length_in": 8.0}, **spec),
                           "end": {"dapped": False}})
        raises(lambda: DoubleTeeSolver(member("DT 50ft 750", o)), text)


def test_uplift():
    geo = (32.0, 2.0, 30.0, 7.75, 5.75)
    o = dap.Options(start=dap.DapEnd(True, 14.0, 8.0))
    r = dap.design_end(o.start, o, -5000.0, 0.0, geo, 5000.0, 60000.0, 1.0)
    assert r["no_demand"] and r["uplift"] and not r["ok"] and "As_req" not in r
    r = dap.design_end(o.start, o, 0.0, 0.0, geo, 5000.0, 60000.0, 1.0)
    assert r["no_demand"] and r["ok"]
    rows = dap.checks({"ends": {"start": r}})
    assert len(rows) == 1 and rows[0][1]


def test_provided_design_and_geometric_a():
    o = dap.from_dict({"start": {"dapped": True, "height_in": 14.0, "length_in": 8.0}, "end": {"dapped": False}})
    assert o.design == "provided" and o.load_eccentricity is None and not o.eriksson
    res = DoubleTeeSolver(member("DT 50ft 750", o)).run()["extras"]["dap"]
    r = res["ends"]["start"]
    pv = 0.75 * ((r["Av_prov"] + r["Ah_prov"]) * r["fy"] + r["Vc_term"])
    assert abs(r["phiVn"] - pv) < 1e-6
    assert abs(r["a"] - 8.0) < 1e-9          # reaction at the member end (support 0): a = dap length
    assert res["webs"] == 2 and "end" not in res["ends"]
    names = [c[0] for c in dap.checks(res)]
    assert any("direct shear limit" in n and "not in Eriksson" in n for n in names)
    assert any("a/d" in n for n in names)


def test_single_tee():
    o = dap.from_dict({"start": {"dapped": True}, "end": {"dapped": True}})
    s = DoubleTeeSolver(member("Single tee 50ft", o))
    r = s.run()["extras"]["dap"]
    full = dap.reactions(s, o)["start"][0]
    assert r["webs"] == 1 and abs(r["ends"]["start"]["Vu"] - full) < 1e-6
    oe = copy.deepcopy(o)
    oe.eriksson = True
    r2 = DoubleTeeSolver(member("Single tee 50ft", oe)).run()["extras"]["dap"]
    assert r2["webs"] == 2 and any("single tee" in w for w in r2["warnings"])


def test_round_trip_and_null_safe():
    o = dap.from_dict({"start": {"dapped": True, "height_in": 12.0, "length_in": 6.0}, "end": {"dapped": False},
                       "bars": {"As": {"size": "#6", "qty": 2, "legs": 2}, "Av": {"size": "#4", "qty": 3}},
                       "load_eccentricity_in": 1.5, "design": "auto"})
    d = json.loads(json.dumps(dap.to_dict(o)))
    assert dap.from_dict(d) == o and d["bars"]["As"]["legs"] == 2 and d["bars"]["Av"]["legs"] == 1
    assert dap.from_dict(None) == dap.from_dict({}) == dap.from_dict({"bars": None, "nu_vu": None, "start": None})
    defaults = dap.from_dict({})
    for f in dap.FIELDS:   # FIELDS defaults are what from_dict fills in
        cur = dap.to_dict(defaults)
        for part in f["key"].split("."):
            cur = cur[part]
        assert cur == f["default"], f["key"]
    raises(lambda: dap.from_dict({"bars": {"As": {"size": "#2"}}}), "unknown bar size")


def test_not_applicable_section():
    o = dap.from_dict({})
    dt = member("T-Hollow Core Slab", o)
    r = DoubleTeeSolver(dt).run()["extras"]["dap"]
    assert r["ends"] == {} and r["warnings"]


def main():
    tests = [v for k, v in globals().items() if k.startswith("test_")]
    for t in tests:
        t()
        print("ok  ", t.__name__)
    print(f"{len(tests)} dap tests passed")


if __name__ == "__main__":
    main()
