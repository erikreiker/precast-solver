"""Unit tests for DoubleTeeSolver.torsion_section (Zia-Hsu sum(x^2 y) of ledger beams; README item 32).

    python verification\\test_torsion.py
"""
import os
import sys
from types import SimpleNamespace

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, ROOT)
from dt_solver.shapes import LedgerShape  # noqa: E402
from dt_solver.solver import DoubleTeeSolver  # noqa: E402


def xxy(shape, split):
    """torsion_section's sum(x^2 y) of a ledger shape, without a whole member around it."""
    host = SimpleNamespace(c=SimpleNamespace(torsion_cover=1.5, torsion_xxy_split=split), geom=shape.geometry(),
                           dt=SimpleNamespace(shape=shape))
    return DoubleTeeSolver.torsion_section(host)[0]


def test_equal_ledges():
    # W 40, stem 24 centred, ledges 10 / 10, stem 28.5 above them (H 38.5): (1) 24^2 * 38.5 + 2 * 8^2 * 10
    s = LedgerShape(flange_width=40.0, flange_left_thickness=10.0, flange_right_thickness=10.0, stem_height=28.5,
                    stem_width=24.0)
    for split in ("max", "eriksson"):
        assert abs(xxy(s, split) - 23456.0) < 1e-6, (split, xxy(s, split))


def test_zero_thickness_ledge():
    # W 40, stem 24 centred, ledges 20 / 0, stem 20 above (H 40). The right protrusion has no thickness, so it is
    # no ledge: (1) 24^2 * 40 + 8^2 * 20 = 24320; (2) the flange is 32 in wide, 20^2 * 32 + 20^2 * 24 = 22400
    # (25600 with the full 40 in width)
    s = LedgerShape(flange_width=40.0, flange_left_thickness=20.0, flange_right_thickness=0.0, stem_height=20.0,
                    stem_width=24.0)
    for split in ("max", "eriksson"):
        assert abs(xxy(s, split) - 24320.0) < 1e-6, (split, xxy(s, split))


def test_zero_thickness_ledge_flange_split():
    # split (2) governing: W 50, stem 8 with 12 in to the right edge (no thickness there), the 30 in left ledge
    # 12 in thick, stem 2 in above it (H 14): (1) 8^2 * 14 + 12^2 * 30 = 5216; (2) 12^2 * 38 + 2^2 * 8 = 5504
    # (7232 with the full 50 in width)
    s = LedgerShape(flange_width=50.0, flange_left_thickness=12.0, flange_right_thickness=0.0, stem_height=2.0,
                    stem_width=8.0, stem_from_right=12.0, kind="L beam")
    for split in ("max", "eriksson"):
        assert abs(xxy(s, split) - 5504.0) < 1e-6, (split, xxy(s, split))


def test_unequal_ledges():
    # W 40, stem 24, ledges 34 / 26, stem 14 above the thinner (H 40): (1) 24^2 * 40 + 8^2 * 34 + 8^2 * 26 =
    # 26880; (2) 26^2 * 40 + 14^2 * 24 = 31744 (Eriksson, "HO IT ledges34-26 pattern"), with "max" plus the
    # rest of the 34 in ledge (8 x 8 in: 512) = 32256
    s = LedgerShape(flange_width=40.0, flange_left_thickness=34.0, flange_right_thickness=26.0, stem_height=6.0,
                    stem_width=24.0)
    assert abs(s.height - 40.0) < 1e-9
    assert abs(xxy(s, "eriksson") - 31744.0) < 1e-6, xxy(s, "eriksson")
    assert abs(xxy(s, "max") - 32256.0) < 1e-6, xxy(s, "max")


def main():
    tests = [(k, v) for k, v in globals().items() if k.startswith("test_") and callable(v)]
    for name, fn in tests:
        fn()
        print("ok  ", name)
    print(f"{len(tests)} torsion tests passed")


if __name__ == "__main__":
    main()
