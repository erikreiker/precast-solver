"""Build bearing-design verification cases through Eriksson's own API (different bearing pads, locations,
friction, Nu/Vu, A1/A2, Cr override) and save them with Eriksson's Save. Run with the 32-bit venv:

    .venv32\\Scripts\\python.exe verification\\cases_bearing.py [case names]

then  .venv32\\Scripts\\python.exe verification\\extract_reference.py "verification\\cases\\<name>.ebf"
and   .venv32\\Scripts\\python.exe verification\\extract_bearing.py "verification\\cases\\<name>.ebf"
"""
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, ROOT)
CASES_DIR = os.path.join(ROOT, "verification", "cases")


def pads(p, start, end, start_loc=None, end_loc=None):
    br = p.StructuralModel.Bearing
    br.StartBearing.Length, br.StartBearing.Width = start
    br.EndBearing.Length, br.EndBearing.Width = end
    if start_loc is not None:
        br.StartBearing.Location.Location = start_loc
    if end_loc is not None:
        br.EndBearing.Location.Location = end_loc


def dt_pads(p):
    # small pads: Cr below its cap (lb < 4.24 in), plain-concrete bearing exceeded, confinement at the start;
    # low friction so mu_e is below 3.4
    pads(p, (3.0, 4.0), (4.2, 2.4))
    br = p.StructuralModel.Bearing
    br.FrictionCoeff = 0.05
    br.NuVuRatio = 0.3
    br.A1A2Ratio = 0.5


def it_bearing(p):
    # inverted tee: narrow start pad (reinforcement + confinement), end support 12 in in from the end
    pads(p, (3.0, 11.0), (8.0, 30.0), end_loc=12.0)
    br = p.StructuralModel.Bearing
    br.FrictionCoeff = 0.6
    br.A1A2Ratio = 2.0
    # (rebar fy is read from DesignCriteria.RebarSteel -- black-box checked; not changed here because
    # Eriksson's release-steel stress with fy = 40 ksi differs from dt_solver's 0.5 fy, outside this check)


def lb_bearing(p):
    pads(p, (5.0, 20.0), (2.0, 32.0), start_loc=6.0)
    br = p.StructuralModel.Bearing
    br.FrictionCoeff = 0.7
    br.NuVuRatio = 0.5


def spandrel_bearing(p):
    pads(p, (4.0, 10.0), (4.0, 16.0))
    br = p.StructuralModel.Bearing
    br.OverrideCr = True
    br.UserDefinedCrValue = 0.7
    br.NuVuRatio = 0.25
    br.FrictionCoeff = 1.0


CASES = {
    "DT 50ft bearing pads": ("DT 50ft 750.ebf", dt_pads),
    "T-Inverted T bearing": ("T-Inverted T.ebf", it_bearing),
    "T-L Beam bearing": ("T-L Beam.ebf", lb_bearing),
    "T-Spandrel bearing": ("T-Spandrel.ebf", spandrel_bearing),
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
