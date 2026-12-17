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


def xxy(shape, split, ledges=None):
    """torsion_section's sum(x^2 y) of a ledger shape, without a whole member around it."""
    host = SimpleNamespace(c=SimpleNamespace(torsion_cover=1.5, torsion_xxy_split=split, torsion_xxy_ledges=ledges),
                           geom=shape.geometry(), dt=SimpleNamespace(shape=shape))
    return DoubleTeeSolver.torsion_section(host)[0]


def test_stem_standing_out():
    # README 31: an .ebf stem standing out beyond the flange; the member's own outline (a wider flange, the stem at
    # its edge) by default, Eriksson's signed ledges on the file's flange with criteria.torsion_xxy_ledges (the
    # values are Eriksson's Xxy of five holdouts)
    def lb(member_w, bw, hs, tl, tr, stem_from_right):
        return LedgerShape(flange_width=member_w, flange_left_thickness=tl, flange_right_thickness=tr,
                           stem_height=hs, stem_width=bw, stem_from_right=stem_from_right, kind="L beam")
    # W 40, stem 24, e -9.25 (1.25 in out on the left), ledges 11.5: 24^2 x 40 + 11.5^2 x 17.25 (+ 1.25^2 x 11.5)
    s = lb(41.25, 24.0, 28.5, 11.5, 11.5, 17.25)
    assert abs(xxy(s, "eriksson") - 25321.3125) < 1e-6, xxy(s, "eriksson")
    assert abs(xxy(s, "eriksson", ((-1.25, 11.5), (17.25, 11.5))) - 25339.28125) < 1e-6
    # W 40, stem 24, e 14 (6 in out on the right), the hidden right ledge 4 in (H 32.5): + 6^2 x 4, not 4^2 x 6
    s = lb(46.0, 24.0, 21.0, 11.5, 4.0, 0.0)
    assert abs(s.height - 32.5) < 1e-9
    assert abs(xxy(s, "eriksson", ((22.0, 11.5), (-6.0, 4.0))) - 21773.5) < 1e-6
    # W 32, stem 24, e 6, ledges 22 (H 48): the bottom flange over the flange's 32 in, 30464 (31432 over 34 in)
    s = lb(34.0, 24.0, 26.0, 22.0, 22.0, 0.0)
    assert abs(xxy(s, "eriksson") - 31432.0) < 1e-6
    assert abs(xxy(s, "eriksson", ((10.0, 22.0), (-2.0, 22.0))) - 30464.0) < 1e-6
    # ... with the hidden right ledge 12 in (H 38): 24^2 x 38 + 10^2 x 22 + 2^2 x 12
    s = lb(34.0, 24.0, 16.0, 22.0, 12.0, 0.0)
    assert abs(xxy(s, "eriksson", ((10.0, 22.0), (-2.0, 12.0))) - 24136.0) < 1e-6
    # W 48, stem 16, StemHeight 18, ledges 24 / 20, e 18 (2 in out on the right): the out side's 20 in bounds the
    # bottom-flange partition (23808, not 30784 to the 24 in ledge's top), so (1) 9728 + 19584 + 2^2 x 20 = 29392
    s = lb(50.0, 16.0, 14.0, 24.0, 20.0, 0.0)
    assert abs(s.height - 38.0) < 1e-9
    assert abs(xxy(s, "eriksson") - 31936.0) < 1e-6
    assert abs(xxy(s, "eriksson", ((34.0, 24.0), (-2.0, 20.0))) - 29392.0) < 1e-6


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
