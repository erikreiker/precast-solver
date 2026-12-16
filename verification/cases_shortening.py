"""Build volume-change shortening verification cases through Eriksson's own API (relative humidity and
time at loading varied across the ACI 209R ranges) and save them with Eriksson's Save. Eriksson reports the
shortening for every member; dt_solver checks it on double tees, so every double-tee case with a
reference\\<case>.shortening.json is compared; these add the humidity / age branches. Run with the 32-bit venv:

    .venv32\\Scripts\\python.exe verification\\cases_shortening.py [case names]

then  .venv32\\Scripts\\python.exe verification\\extract_reference.py "verification\\cases\\<name>.ebf"
and   .venv32\\Scripts\\python.exe verification\\extract_shortening.py "verification\\cases\\<name>.ebf"
"""
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, ROOT)
CASES_DIR = os.path.join(ROOT, "verification", "cases")


def losses(humidity=None, days=None):
    def f(p):
        lp = p.DesignCriteria.LossParameters
        if humidity is not None:
            lp.Humidity = humidity
        if days is not None:
            lp.TimeAtLoading = days
    return f


CASES = {
    "DT 50ft humid 90 60 days": ("DT 50ft 750.ebf", losses(90.0, 60.0)),     # shrinkage 3.0 - 0.03 H branch
    "DT 60ft dry 35 10 days": ("DT 60ft.ebf", losses(35.0, 10.0)),           # H <= 40: factors 1.0
}   # double tees only (the user's scope)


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
