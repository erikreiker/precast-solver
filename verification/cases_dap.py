"""Build the dapped-end verification cases through Eriksson Beam's API (32-bit venv):

    .venv32\\Scripts\\python.exe verification\\cases_dap.py [case names]

then, for each new case:
    .venv32\\Scripts\\python.exe verification\\extract_reference.py "verification\\cases\\<case>.ebf"
    .venv32\\Scripts\\python.exe verification\\extract_dap.py "verification\\cases\\<case>.ebf"
"""
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, ROOT)
CASES_DIR = os.path.join(ROOT, "verification", "cases")


def dap(start=None, end=None, ecc=0.0, nuvu=0.2, bar=0.0, ash_cover=0.0, thin=False, modify=False):
    """start / end: (height, length, deck_held_back) of the dap at that end, or None."""
    def edit(p):
        d = p.StructuralModel.Dap
        for spec, side in ((start, d.StartDap), (end, d.EndDap)):
            side.DapEnd = spec is not None
            if spec is not None:
                side.Height, side.Length = float(spec[0]), float(spec[1])
                side.DeckHeldback = bool(spec[2]) if len(spec) > 2 else False
        d.LoadEccentricity, d.NuVu = float(ecc), float(nuvu)
        d.AssumedBarDiameter, d.AshCover = float(bar), float(ash_cover)
        d.ThinWebbedMember, d.ModifyConcreteExtents = bool(thin), bool(modify)
    return edit


def heavier_live(p, w=1500.0):
    for e in ("StartLoad", "EndLoad"):
        getattr(p.StructuralModel.DistributedLoads[0], e).Live = w


def both(*fs):
    def f(p):
        for g in fs:
            g(p)
    return f


CASES = {
    "DT 50ft dapped": ("DT 50ft 750.ebf", dap(start=(14, 8), end=(14, 8))),
    "DT 50ft dapped one end ecc": ("DT 50ft 750.ebf",
                                   dap(start=(12, 10), ecc=2.0, nuvu=0.25, bar=0.75, ash_cover=1.0)),
    "DT 50ft dapped deck held back": ("DT 50ft 750.ebf",
                                      both(lambda p: heavier_live(p, 1100.0),
                                           dap(start=(14, 8, True), end=(16, 6, True), bar=0.625, thin=True))),
    "DT 50ft dapped modified": ("DT 50ft 750.ebf", dap(start=(14, 8), end=(14, 8), modify=True)),
    "T-Inverted T dapped": ("T-Inverted T.ebf", dap(start=(16, 8), end=(16, 8), bar=1.0, ash_cover=1.5)),
    "T-L Beam dapped": ("T-L Beam.ebf", dap(start=(14, 10), ecc=1.5, bar=0.875)),
    "T-Spandrel dapped": ("T-Spandrel.ebf", dap(start=(20, 10), end=(18, 8), bar=0.5, nuvu=0.3)),
}


def main():
    from eriksson_beam import Beam
    names = sys.argv[1:] or list(CASES)
    for name in names:
        base, edit = CASES[name]
        b = Beam.open(os.path.join(CASES_DIR, base))
        edit(b.project)
        print("wrote", b.save(os.path.join(CASES_DIR, name + ".ebf")))


if __name__ == "__main__":
    main()
