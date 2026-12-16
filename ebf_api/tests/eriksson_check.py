"""Confirm that files written by ebf_api open and analyse in the installed Eriksson Beam.

Two steps, because Eriksson is 32-bit .NET and ebf_api is plain Python:

    python -m ebf_api.tests.eriksson_check make  [OUT_DIR]      # any Python: write the edited files
    .venv32\\Scripts\\python.exe ebf_api\\tests\\eriksson_check.py run [OUT_DIR]   # open + analyse each in Eriksson

`all` does both when run with the 32-bit venv (the default when no argument is given).
Eriksson is used only here, to confirm the files; ebf_api itself never needs it.
Close Eriksson Beam first (its licence window can block a run while Beam is open).
"""
import json
import os
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
sys.path.insert(0, ROOT)
CASES = os.path.join(ROOT, "verification", "cases")
DEFAULT_OUT = os.path.join(tempfile.gettempdir(), "ebf_api_eriksson_check")


def _edits():
    """name -> (base case, function(BeamFile))"""
    def span(b):
        b.set_span_ft(60)
        b.set_live_load_plf(500)

    def strand_group(b):
        b.add_strand_group(rows=1, bottom_in=8.0, diameter_in=0.5, pull=0.75)
        b.add_debonding([11, 12], length_ft=5)

    def point_load(b):
        b.add_point_load({"D": 2.0, "L": 4.0}, x_ft=12.5)
        b.add_point_load({"D": 3.0, "L": 6.0}, x_ft=25.0)

    def dap(b):
        b.set_dap("both", length_in=8.0, height_in=16.0)

    def stirrups(b):
        b.add_stirrup_zone("#3", spacing_in=6.0, length_in=72.0, legs=2, start_in=2.0)
        b.add_stirrup_zone("#3", spacing_in=12.0, length_in=120.0, legs=2, start_in=74.0)

    def it_strands_rebar(b):
        b.add_strand_group(rows=1, columns=4, bottom_in=6.0, diameter_in=0.6, left_in=10.0, right_in=10.0)
        b.add_rebar("#6", bottom_in=38.0, left_in=10.0, columns=4, right_in=10.0, bottom_from="bottom", top_in=2.0)
        b.add_line_load({"D": 200, "L": 400}, start_ft=5, end_ft=45, eccentricity_in=4.0)

    def spandrel_moment_mesh(b):
        b.add_point_moment({"D": 5.0, "L": 10.0}, x_ft=15)
        b.add_mesh("vertical", elevation_in=4.0, spacing_in=6.0, start_in_section_in=2.0, end_in_section_in=2.0)
        b.set_handling("stripping", include=True, left_ft=4, multiplier=1.4)

    def dt_drape_section(b):
        b.set_section({"stem_height_in": 26.0})
        b.add_drape([9, 10], first_height_in=3.0, first_ft=20, second_ft=30)
        b.add_load_combination("strength", "1.4D", {"D": 1.4})
        b.set_losses(method="manual", initial=0.10, final=0.12)
        b.set_concrete(fc_psi=6000, fci_psi=4000)

    return {
        "span 60ft": ("DT 50ft 750", span),
        "new strand group": ("DT 50ft 750", strand_group),
        "new point loads": ("DT 50ft 750", point_load),
        "dap both ends": ("DT 50ft 750", dap),
        "stirrup zones": ("DT 60ft", stirrups),
        "IT strands rebar line load": ("T-Inverted T", it_strands_rebar),
        "spandrel moment mesh lift": ("T-Spandrel", spandrel_moment_mesh),
        "DT drape section combo losses": ("DT 50ft 750", dt_drape_section),
    }


def make(out_dir):
    from ebf_api import BeamFile
    os.makedirs(out_dir, exist_ok=True)
    written = []
    for name, (base, edit) in _edits().items():
        b = BeamFile.open(os.path.join(CASES, base + ".ebf"))
        edit(b)
        path = os.path.join(out_dir, name + ".ebf")
        b.save(path, stamp_filename=True)
        written.append(path)
        print("wrote", path, "warnings:", b.check())
    return written


def run(out_dir):
    from eriksson_beam import Beam
    from ebf_api import BeamFile
    rows = []
    for name in _edits():
        path = os.path.join(out_dir, name + ".ebf")
        row = {"case": name}
        try:
            beam = Beam.open(path)
            p = beam.project
            row["opened"] = True
            row["length_in"] = float(p.ConcreteExtents.Length)
            row["strand_groups"] = int(p.Reinforcement.StrandGroups.Count)
            row["point_loads"] = int(p.StructuralModel.ConcentratedLoads.Count)
            row["stirrup_zones"] = int(p.Reinforcement.TransverseReinforcement.TransverseEntity.Count)
            row["dapped"] = bool(p.StructuralModel.Dap.Dapped)
            r = beam.analyse()
            row.update({"analysed": True, "status": r.status, "flexure_util": round(r.flexure_util, 3),
                        "messages": list(r.messages)[:4]})
            # Eriksson's view must match what ebf_api wrote
            s = BeamFile.open(path).summary()
            row["matches_file"] = (abs(row["length_in"] - s["length_in"]) < 1e-9
                                   and row["strand_groups"] == len(s["strand_groups"])
                                   and row["point_loads"] == len(s["point_loads"])
                                   and row["stirrup_zones"] == len(s["stirrups"]["zones"])
                                   and row["dapped"] == s["dap"]["dapped"])
        except Exception as e:  # report every case, keep going
            row["error"] = f"{type(e).__name__}: {e}"
        rows.append(row)
        print(json.dumps(row, default=str))
    ok = all(r.get("analysed") and r.get("matches_file") for r in rows)
    print("ALL OPENED AND ANALYSED" if ok else "SOME CASES FAILED")
    return 0 if ok else 1


def main(argv):
    cmd = argv[0] if argv else "all"
    out = argv[1] if len(argv) > 1 else DEFAULT_OUT
    if cmd in ("make", "all"):
        make(out)
    if cmd in ("run", "all"):
        return run(out)
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
