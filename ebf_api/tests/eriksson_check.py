"""Confirm that files written by ebf_api open and analyse in the installed Eriksson Beam.

Two steps, because Eriksson is 32-bit .NET and ebf_api is plain Python:

    python -m ebf_api.tests.eriksson_check make  [OUT_DIR]      # any Python: write the edited files
    .venv32\\Scripts\\python.exe ebf_api\\tests\\eriksson_check.py run [OUT_DIR] [CASE]   # open + analyse in Eriksson

`run` analyses each case in its own 32-bit process, one after the other (the 32-bit runtime can run
out of address space; a case whose process prints no result is retried once). `run DIR CASE` checks
one case. `all` does both when run with the 32-bit venv (the default when no argument is given).
Eriksson is used only here, to confirm the files; ebf_api itself never needs it.
"""
import json
import os
import subprocess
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
        b.edit_point_load(1, x_ft=26.0)

    def dap(b):
        b.set_dap("both", length_in=8.0, recess_height_in=14.0)      # 18 in nib in the 32 in tee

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
        b.add_load_combination("strength", "1.3D + 1.7L", {"D": 1.3, "L": 1.7})
        b.set_losses(method="manual", initial=0.10, final=0.12)
        b.set_concrete(fc_psi=6000, fci_psi=4000)

    def l_beam_flange(b):
        warnings = b.set_section({"flange_width_in": 36.0})            # StemEccentricity 4 -> 6
        assert any(w.startswith("strand group 3:") for w in warnings), warnings   # top strands now beside the stem
        b.edit_strand_group(3, left_in=14.0)                           # back into the stem
        b.set_topping(thickness_in=3.0)

    def dt_mesh_section_combo(b):
        b.set_section({"stem_height_in": 26.0, "flange_width_in": 120.0, "stem_spacing_in": 60.0})
        b.doc.add("DesignCriteria.ServiceCombinations", values={"Label": "1.0D + 0.5L", "D": 1.0, "L": 0.5})
        b.set_allowable_stresses(transfer_support="simply_supported")
        b.set_concrete(unit_weight_pcf=115, concrete_type="sand_lightweight")
        b.add_drape([9, 10], first_height_in=4.0, first_ft=25)

    return {
        "span 60ft": ("DT 50ft 750", span),
        "new strand group": ("DT 50ft 750", strand_group),
        "new point loads": ("DT 50ft 750", point_load),
        "dap both ends": ("DT 50ft 750", dap),
        "stirrup zones": ("DT 60ft", stirrups),
        "IT strands rebar line load": ("T-Inverted T", it_strands_rebar),
        "spandrel moment mesh lift": ("T-Spandrel", spandrel_moment_mesh),
        "DT drape section combo losses": ("DT 50ft 750", dt_drape_section),
        "L beam flange width": ("T-L Beam", l_beam_flange),
        "DT mesh section lightweight": ("DT 50ft mesh", dt_mesh_section_combo),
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


def run_one(out_dir, name):
    from eriksson_beam import Beam
    from ebf_api import BeamFile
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
        row["dap_height_in"] = float(p.StructuralModel.Dap.StartDap.Height)
        ts = p.ConcreteExtents.TypicalSection
        prop = ts.GetType().GetProperty("StemEccentricity")    # (ts is typed as the base section class)
        if prop is not None:
            row["stem_eccentricity_in"] = float(prop.GetValue(ts))
        row["service_combos"] = int(p.DesignCriteria.ServiceCombinations.Count)
        r = beam.analyse()
        row.update({"analysed": True, "status": r.status, "flexure_util": round(r.flexure_util, 3),
                    "messages": list(r.messages)[:4]})
        # Eriksson's view must match what ebf_api wrote
        s = BeamFile.open(path).summary()
        row["matches_file"] = (abs(row["length_in"] - s["length_in"]) < 1e-9
                               and row["strand_groups"] == len(s["strand_groups"])
                               and row["point_loads"] == len(s["point_loads"])
                               and row["stirrup_zones"] == len(s["stirrups"]["zones"])
                               and row["dapped"] == s["dap"]["dapped"]
                               and abs(row["dap_height_in"] - s["dap"]["start"]["recess_height_in"]) < 1e-9
                               and row["service_combos"] == len(s["combinations"]["service"])
                               and abs(row.get("stem_eccentricity_in", 0.0)
                                       - (s["section"].get("stem_eccentricity_in") or 0.0)) < 1e-9)
    except Exception as e:  # report every case, keep going
        row["error"] = f"{type(e).__name__}: {e}"
    print("ROW " + json.dumps(row, default=str), flush=True)
    return row


def run(out_dir):
    rows = []
    for name in _edits():
        row = None
        for attempt in range(2):          # one process per file; retry once if it printed nothing
            r = subprocess.run([sys.executable, os.path.abspath(__file__), "run", out_dir, name],
                               capture_output=True, text=True, cwd=ROOT)
            lines = [ln[4:] for ln in r.stdout.splitlines() if ln.startswith("ROW ")]
            if lines:
                row = json.loads(lines[-1])
                break
        if row is None:
            row = {"case": name, "error": "no result (process ended early): " + (r.stderr or "")[-300:]}
        rows.append(row)
        print(json.dumps(row, default=str), flush=True)
    ok = all(r.get("analysed") and r.get("matches_file") for r in rows)
    print("ALL OPENED AND ANALYSED" if ok else "SOME CASES FAILED")
    return 0 if ok else 1


def main(argv):
    cmd = argv[0] if argv else "all"
    out = argv[1] if len(argv) > 1 else DEFAULT_OUT
    if cmd == "run" and len(argv) > 2:
        row = run_one(out, argv[2])
        return 0 if row.get("analysed") and row.get("matches_file") else 1
    if cmd in ("make", "all"):
        make(out)
    if cmd in ("run", "all"):
        return run(out)
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
