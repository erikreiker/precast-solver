"""Golden data for the C# port of ebf_api (csharp/PrecastSolver.Tests/Ebf).

    python csharp/golden/ebf/make_ebf_golden.py

Runs representative BeamFile operations through apply() (every OPS entry at least once, plus the
low-level set / add / remove / clear and error cases) and records, per step, the result or the error
text and the sha256 of the file bytes; after each scenario the summary(), check() and strands()
JSON. Also schema(), net_double() of many doubles, parse_path / format_path, flatten / get / diff of a
few files. Writes ebf_golden.json next to this script.
"""
import hashlib
import json
import os
import random
import struct
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(HERE)))
sys.path.insert(0, ROOT)

from ebf_api import BeamFile, EbfDocument, EbfError  # noqa: E402
from ebf_api.beam import OPS, schema  # noqa: E402
from ebf_api.document import format_path, net_double, parse_path  # noqa: E402

CASES = os.path.join(ROOT, "verification", "cases")


def sha(data):
    return hashlib.sha256(data).hexdigest()


def dumps(obj):
    return json.dumps(obj, default=str)


# (name, case file, [step, ...]); a step is a list of operations given to apply()
SCENARIOS = [
    ("dt_geometry", "DT 50ft 750", [
        [{"op": "set_span_ft", "value": 60}],
        [{"op": "set_span_ft", "value": 55, "scale": True}],
        [{"op": "set_length_in", "value": 700.5}],
        [{"op": "set_length_in", "value": 30}],
        [{"op": "set_length_in", "value": 600, "scale": "yes"}],
        [{"op": "set_span_ft", "value": -3}],
        [{"op": "set_span_ft", "value": True}],
        [{"op": "set_span_ft"}],
        [{"op": "set_section", "dims": {"stem_height_in": 26, "flange_width_in": 120}}],
        [{"op": "set_section", "dims": {"stem_count": 3, "stem_spacing_in": 36}}],
        [{"op": "set_section", "dims": {"stem_eccentricity_in": 2}}],
        [{"op": "set_section", "dims": {}}],
        [{"op": "set_section", "dims": {"stem_spacing_in": 200}}],
        [{"op": "set_section", "dims": {"center_stems": "no"}}],
        [{"op": "set_section", "dims": {"first_stem_in": 20, "center_stems": False}}],
    ]),
    ("dt_concrete", "DT 50ft 750", [
        [{"op": "set_concrete", "fc_psi": 6000, "fci_psi": 4500}],
        [{"op": "set_concrete", "unit_weight_pcf": 115, "concrete_type": "sand_lightweight"}],
        [{"op": "set_concrete", "lambda_value": 0.8, "recompute_modulus": False, "fc_psi": 7000}],
        [{"op": "set_concrete", "ec_psi": 4500000, "eci_psi": 3900000}],
        [{"op": "set_concrete", "fci_psi": 9000}],
        [{"op": "set_concrete", "concrete_type": "heavy"}],
        [{"op": "set_concrete", "fc_psi": 100}],
        [{"op": "set_concrete", "ec_psi": 5}],
        [{"op": "set_topping", "thickness_in": 3, "fc_psi": 4000, "unit_weight_pcf": 145, "alignment": "center",
          "haunch_thickness_in": 0.5, "haunch_width_in": 2}],
        [{"op": "set_topping", "thickness_in": 2.5, "width_in": 140, "add_weight": False}],
        [{"op": "set_topping", "thickness_in": 30}],
        [{"op": "set_topping", "thickness_in": 2, "alignment": "middle"}],
        [{"op": "remove_topping"}],
        [{"op": "set_topping", "thickness_in": 2}],
    ]),
    ("dt_strands", "DT 50ft 750", [
        [{"op": "add_strand_group", "rows": 1, "bottom_in": 8.0}],
        [{"op": "add_strand_group", "rows": 2, "bottom_in": 3.0, "diameter_in": 0.6, "index": 0, "pull": 0.7}],
        [{"op": "add_strand_group", "rows": 1, "bottom_in": 3.0, "left_in": 2}],
        [{"op": "add_strand_group", "rows": 1, "bottom_in": 40.0}],
        [{"op": "add_strand_group", "rows": 1, "bottom_in": 4.0, "diameter_in": 0.55}],
        [{"op": "add_strand_group", "rows": 1, "bottom_in": 4.0, "index": 1.5}],
        [{"op": "add_strand_group", "rows": 1, "bottom_in": 4.0, "index": 99}],
        [{"op": "add_strand_group", "rows": 1, "bottom_in": 2.0, "bottom_from": "top"}],
        [{"op": "add_strand_group", "rows": 0, "bottom_in": 4.0}],
        [{"op": "add_debonding", "strand_ids": [1, 2], "length_ft": 5}],
        [{"op": "add_debonding", "strand_ids": [2, 3], "length_ft": 5}],
        [{"op": "add_debonding", "strand_ids": [5], "length_in": 30, "end_length_in": 40}],
        [{"op": "add_debonding", "strand_ids": [], "length_ft": 5}],
        [{"op": "add_debonding", "strand_ids": [999], "length_ft": 5}],
        [{"op": "add_debonding", "strand_ids": [7, 7], "length_ft": 5}],
        [{"op": "add_debonding", "strand_ids": [8], "length_ft": 5, "length_in": 3}],
        [{"op": "add_debonding", "strand_ids": [8], "length_ft": 40}],
        [{"op": "edit_debonding", "index": 0, "length_ft": 6}],
        [{"op": "edit_debonding", "index": 1, "strand_ids": [1]}],
        [{"op": "edit_debonding", "index": 9, "length_ft": 6}],
        [{"op": "add_drape", "strand_ids": [9, 10], "first_ft": 20, "first_height_in": 12}],
        [{"op": "add_drape", "strand_ids": [11], "first_ft": 18, "first_height_in": 10, "second_ft": 32}],
        [{"op": "add_drape", "strand_ids": [12], "first_ft": 30, "first_height_in": 10, "second_ft": 20}],
        [{"op": "add_drape", "strand_ids": [12], "first_ft": 80, "first_height_in": 10}],
        [{"op": "edit_drape", "index": 1, "one_point": True}],
        [{"op": "edit_drape", "index": 0, "first_height_in": 14, "second_ft": 30}],
        [{"op": "edit_strand_group", "index": 0, "rows": 1}],
        [{"op": "edit_strand_group", "index": -1, "pull": 0.72, "row_spacing_in": 2.5}],
        [{"op": "edit_strand_group", "index": 0, "left_in": 3}],
        [{"op": "remove_strand_group", "index": 0}],
        [{"op": "set_strand_pull", "pull": 0.74}],
        [{"op": "set_strand_pull", "pull": 0.95}],
        [{"op": "set_strand_steel", "fpu_ksi": 250, "low_relaxation": False}],
        [{"op": "set_strand_steel", "fpu_ksi": 260}],
        [{"op": "remove_debonding", "index": 0}],
        [{"op": "remove_drape", "index": -1}],
        [{"op": "clear_debonding"}],
    ]),
    ("it_strands", "T-Inverted T", [
        [{"op": "add_strand_group", "rows": 2, "bottom_in": 3, "columns": 4, "left_in": 3, "right_in": 3}],
        [{"op": "add_strand_group", "rows": 1, "bottom_in": 5, "columns": 3, "left_in": 4, "column_spacing_in": 4}],
        [{"op": "add_strand_group", "rows": 1, "bottom_in": 5, "columns": 3, "left_in": 4}],
        [{"op": "add_strand_group", "rows": 1, "bottom_in": 5}],
        [{"op": "add_strand_group", "rows": 1, "bottom_in": 5, "columns": 1, "left_in": 100}],
        [{"op": "edit_strand_group", "index": 0, "columns": 2, "right_in": 5}],
        [{"op": "edit_strand_group", "index": 0, "column_spacing_in": 3, "right_in": 4}],
        [{"op": "set_section", "dims": {"stem_width_in": 20, "flange_width_in": 40, "ledge_draft_in": 0.5}}],
        [{"op": "set_section", "dims": {"center_stem": False, "stem_location_in": 4}}],
        [{"op": "set_section", "dims": {"stem_width_in": 60}}],
        [{"op": "set_topping", "thickness_in": 3}],
    ]),
    ("mild_steel", "DT 50ft 750", [
        [{"op": "add_rebar", "size": "#5", "bottom_in": 2.5, "left_in": 10}],
        [{"op": "add_rebar", "size": "no. 6", "bottom_in": 2.5, "left_in": 60, "rows": 2, "top_in": 3,
          "columns": 2, "right_in": 60, "start_anchor": "hook90", "end_ft": 1}],
        [{"op": "add_rebar", "size": "#12", "bottom_in": 2.5, "left_in": 10}],
        [{"op": "add_rebar", "size": "#4", "bottom_in": 2.5, "left_in": 10, "start_anchor": "glued"}],
        [{"op": "add_rebar", "size": "#4", "bottom_in": 2.5, "left_in": 10, "rows": 2}],
        [{"op": "add_rebar", "size": "#4", "bottom_in": 50, "left_in": 10}],
        [{"op": "edit_rebar", "index": 0, "size": "#6", "start_in": 6, "end_anchor": "headed"}],
        [{"op": "edit_rebar", "index": 1, "rows": 1, "bottom_in": 3}],
        [{"op": "edit_rebar", "index": 0, "left_in": 200}],
        [{"op": "add_mesh", "orientation": "horizontal", "elevation_in": 31, "spacing_in": 6, "wire": "D4"}],
        [{"op": "add_mesh", "orientation": "vertical", "elevation_in": 35.875, "spacing_in": 4, "wire": "W2.9",
          "cross_wire": "D2", "cross_spacing_in": 8, "start_in_section_in": 2, "end_in_section_in": 4,
          "start_ft": 1, "end_in": 6, "use_for_flexure": False, "use_for_av": True}],
        [{"op": "add_mesh", "orientation": "diagonal", "elevation_in": 31, "spacing_in": 6}],
        [{"op": "add_mesh", "orientation": "horizontal", "elevation_in": 31, "spacing_in": 6, "wire": "X4"}],
        [{"op": "add_mesh", "orientation": "horizontal", "elevation_in": 31, "spacing_in": 6, "wire": "D90"}],
        [{"op": "add_mesh", "orientation": "vertical", "elevation_in": 50, "spacing_in": 4}],
        [{"op": "edit_mesh", "index": 0, "spacing_in": 12, "wire": "D5"}],
        [{"op": "edit_mesh", "index": 1, "elevation_in": 107.875}],
        [{"op": "edit_mesh", "index": 0, "elevation_in": 99}],
        [{"op": "add_stirrup_zone", "size": "#3", "spacing_in": 6, "length_ft": 4}],
        [{"op": "add_stirrup_zone", "size": "#4", "spacing_in": 8, "quantity": 5, "start_in": 100, "symmetric": False,
          "shape": "closed", "from_end": True, "use_for_torsion": True, "legs": 4}],
        [{"op": "add_stirrup_zone", "size": "#4", "spacing_in": 8}],
        [{"op": "add_stirrup_zone", "size": "#4", "spacing_in": 8, "quantity": 3, "length_ft": 2}],
        [{"op": "add_stirrup_zone", "size": "#4", "spacing_in": 8, "length_ft": 30}],
        [{"op": "add_stirrup_zone", "size": "#4", "spacing_in": 8, "length_ft": 2, "shape": "triangle"}],
        [{"op": "add_stirrup_zone", "size": "#4", "spacing_in": 0.5, "length_ft": 2}],
        [{"op": "edit_stirrup_zone", "index": 0, "spacing_in": 4}],
        [{"op": "edit_stirrup_zone", "index": 1, "quantity": 7, "shape": "u_open_up"}],
        [{"op": "edit_stirrup_zone", "index": 0, "length_in": 30, "size": "#5"}],
        [{"op": "set_stirrup_mode", "mode": "required"}],
        [{"op": "set_stirrup_mode", "mode": "maybe"}],
        [{"op": "set_span_ft", "value": 40, "scale": True}],
        [{"op": "remove_stirrup_zone", "index": 0}],
        [{"op": "remove_mesh", "index": 0}],
        [{"op": "remove_rebar", "index": 0}],
        [{"op": "remove_rebar", "index": 0}, {"op": "remove_mesh", "index": 0}],
    ]),
    ("loads", "DT 50ft 750", [
        [{"op": "set_uniform_load", "loads_plf": {"L": 500, "D": 120}}],
        [{"op": "set_uniform_load", "loads_plf": {"Lr": 30}, "end_loads_plf": {"Lr": 60}, "index": 0}],
        [{"op": "set_uniform_load", "loads_plf": {"X": 30}}],
        [{"op": "set_uniform_load", "loads_plf": [1, 2]}],
        [{"op": "set_uniform_load", "loads_plf": {"L": "heavy"}}],
        [{"op": "set_live_load_plf", "value": 410.5}],
        [{"op": "set_superimposed_dead_load_plf", "value": 55}],
        [{"op": "add_line_load", "loads_plf": {"D": 100, "W": 20, "Ws": 15}}],
        [{"op": "add_line_load", "loads_plf": {"L": 50}, "start_ft": 10, "end_ft": 20, "eccentricity_in": 3, "label": "Mech"}],
        [{"op": "add_line_load", "loads_plf": {"L": 50}, "label": "Mech"}],
        [{"op": "add_line_load", "loads_plf": {"L": 50}, "start_ft": 30, "end_ft": 20}],
        [{"op": "edit_line_load", "index": 1, "loads_plf": {"L": 75}, "replace_loads": True, "end_ft": 25}],
        [{"op": "edit_line_load", "index": 2, "label": "Mech"}],
        [{"op": "edit_line_load", "index": 2, "eccentricity_in": -2, "label": "Snow", "start_in": 12}],
        [{"op": "add_point_load", "loads_kips": {"D": 2, "L": 4}, "x_ft": 25}],
        [{"op": "add_point_load", "loads_kips": {"E": 1.5}, "x_in": 60, "from_end": True, "label": "P2",
          "eccentricity_in": 4}],
        [{"op": "add_point_load", "loads_kips": {"D": 2}}],
        [{"op": "add_point_load", "loads_kips": {"D": 2}, "x_ft": 70}],
        [{"op": "edit_point_load", "index": 0, "loads_kips": {"L": 6}, "x_ft": 20}],
        [{"op": "edit_point_load", "index": 1, "from_end": False}],
        [{"op": "edit_point_load", "index": 0, "replace_loads": True, "loads_kips": {"Dnc": 1}, "label": "A"}],
        [{"op": "add_point_moment", "moments_kip_ft": {"D": 8.3}, "x_ft": 10}],
        [{"op": "add_point_moment", "moments_kip_ft": {"W": -3}, "x_in": 24, "from_end": True}],
        [{"op": "edit_point_moment", "index": 0, "moments_kip_ft": {"L": 2}, "x_ft": 12}],
        [{"op": "edit_point_moment", "index": 1, "from_end": False, "replace_loads": True, "moments_kip_ft": {"E": 1}}],
        [{"op": "set_load_options", "roof_as_live": True, "pattern_live": True, "self_weight_multiplier": 1.1,
          "auto_add_topping_weight": False, "contains_torsion": True, "include_lateral": True}],
        [{"op": "set_load_options", "self_weight_multiplier": 3}],
        [{"op": "set_span_ft", "value": 30}],
        [{"op": "set_span_ft", "value": 50, "scale": True}],
        [{"op": "remove_point_moment", "index": 0}],
        [{"op": "remove_point_load", "index": 1}],
        [{"op": "remove_line_load", "index": -1}],
    ]),
    ("supports", "DT 50ft 750", [
        [{"op": "set_bearing", "offset_in": 6, "length_in": 5, "width_in": 8, "support": "fixed"}],
        [{"op": "set_bearing", "end": "end", "offset_ft": 1.5}],
        [{"op": "set_bearing", "end": "middle"}],
        [{"op": "set_bearing", "offset_ft": 40}],
        [{"op": "set_bearing", "support": "roller"}],
        [{"op": "set_handling", "stage": "stripping", "left_ft": 8, "multiplier": 1.2, "pick_points": 4, "include": True}],
        [{"op": "set_handling", "stage": "Transportation", "left_ft": 6, "right_in": 80}],
        [{"op": "set_handling", "stage": "erection", "pick_points": 5}],
        [{"op": "set_handling", "stage": "flying"}],
        [{"op": "set_handling", "stage": "erection", "left_ft": 30}],
        [{"op": "set_dap", "end": "both", "length_in": 8, "recess_height_in": 12}],
        [{"op": "set_dap", "end": "start", "length_in": 10, "nib_height_in": 14, "deck_held_back": True,
          "load_eccentricity_in": 2, "nu_vu": 0.2, "ash_cover_in": 1.5, "assumed_bar_diameter_in": 0.75,
          "thin_webbed": True}],
        [{"op": "set_dap", "end": "start", "length_in": 10}],
        [{"op": "set_dap", "end": "start", "length_in": 10, "recess_height_in": 40}],
        [{"op": "set_dap", "end": "start", "length_in": 10, "recess_height_in": 10, "deck_held_back": 1}],
        [{"op": "remove_dap", "end": "end"}],
        [{"op": "remove_dap"}],
    ]),
    ("ledge", "T-Inverted T", [
        [{"op": "set_ledge_options", "options": {"cover_in": 1.5, "closed_ties": True, "vu_left_kips": 12}}],
        [{"op": "set_ledge_options", "options": {"cover_in": True}}],
        [{"op": "set_ledge_options", "options": {"closed_ties": 1}}],
        [{"op": "set_ledge_options", "options": {"width": 1}}],
        [{"op": "set_ledge_options", "options": [1]}],
        [{"op": "set_dap", "end": "end", "length_in": 6, "recess_height_in": 10}],
    ]),
    ("criteria", "DT 50ft 750", [
        [{"op": "add_load_combination", "kind": "strength", "label": "1.2D + 1.6L + 0.5S", "factors": {"D": 1.2, "L": 1.6}}],
        [{"op": "add_load_combination", "kind": "service", "label": "D + 0.75L", "factors": {"D": 1, "L": 0.75},
          "include": False}],
        [{"op": "add_load_combination", "kind": "service", "label": "D + 0.75L", "factors": {}}],
        [{"op": "add_load_combination", "kind": "ultimate", "label": "x", "factors": {}}],
        [{"op": "add_load_combination", "kind": "service", "label": "y", "factors": {"Q": 1}}],
        [{"op": "add_load_combination", "kind": "service", "label": "y", "factors": {"D": 5}}],
        [{"op": "edit_load_combination", "kind": "service", "label": "D + 0.75L", "factors": {"W": 0.6},
          "include": True, "new_label": "D + 0.75L + 0.6W"}],
        [{"op": "edit_load_combination", "kind": "strength", "index": 0, "factors": {"E": 1}}],
        [{"op": "edit_load_combination", "kind": "strength", "label": "nope"}],
        [{"op": "edit_load_combination", "kind": "strength"}],
        [{"op": "remove_load_combination", "kind": "strength", "label": "1.2D + 1.6L + 0.5S"}],
        [{"op": "remove_load_combination", "kind": "service", "index": -1}],
        [{"op": "set_allowable_stresses", "service_compression_sustained": 0.45, "service_compression_total": 0.6,
          "service_tension_class_u": 7.5, "service_tension_class_c": 12, "transfer_compression_ends": 0.7,
          "transfer_compression_other": 0.6, "transfer_tension_ends": 6, "transfer_tension_other": 3,
          "transfer_support": "stripping_locations", "transfer_end_zone": "double_transfer_length",
          "deflection_limit": 360, "live_load_deflection_limit": 480}],
        [{"op": "set_allowable_stresses", "service_compression_total": 0.9}],
        [{"op": "set_allowable_stresses", "transfer_support": "floating"}],
        [{"op": "set_resistance_factors", "tension": 0.9, "compression": 0.65, "shear": 0.75, "torsion": 0.75}],
        [{"op": "set_resistance_factors", "shear": 0.4}],
        [{"op": "set_losses", "method": "manual", "initial": 0.1, "final": 0.2, "humidity_pct": 70,
          "release_days": 1, "loading_days": 28, "cure": "accelerated", "everywhere": True}],
        [{"op": "set_losses", "method": "magic"}],
        [{"op": "set_losses", "cure": "dry"}],
        [{"op": "set_losses", "humidity_pct": 120}],
        [{"op": "set_project_info", "fields": {"design_number": "D-101", "job_number": 21220, "designer": "EB"}}],
        [{"op": "set_project_info", "fields": {"designers": "x"}}],
        [{"op": "set_project_info", "fields": ["design_number"]}],
        [{"op": "set_project_info", "fields": "abc"}],
    ]),
    ("low_level_and_errors", "DT 50ft 750", [
        [{"op": "set", "path": "DesignCriteria.Concrete.Precast.Fc", "value": 6500}],
        [{"op": "set", "path": "DesignCriteria.Properties.DesignNumber", "value": "DT-9"}],
        [{"op": "add", "path": "StructuralModel.ConcentratedLoads", "value": {"Location": 120, "Live": 3000}}],
        [{"op": "add", "path": "Reinforcement.Debonding", "values": {"StrandIDs": [3], "StartDebondingLength": 24.0,
                                                                    "EndDebondingLength": 24.0}, "index": 0}],
        [{"op": "remove", "path": "StructuralModel.ConcentratedLoads[-1]"}],
        [{"op": "clear", "path": "Reinforcement.Debonding"}],
        [{"op": "set", "path": "DesignCriteria.Concrete.Precast.Nope", "value": 1}],
        [{"op": "set", "value": 1}],
        [{"op": "set", "path": "ConcreteExtents.Length"}],
        [{"op": "add", "path": "StructuralModel.ConcentratedLoads", "index": "x"}],
        [{"op": "set", "path": 5, "value": 1}],
        [{"op": "explode"}],
        [{"op": "set_span_ft", "value": 60, "bogus": 1}],
        [{"op": "add_point_load", "x_ft": 3}],
        [{"op": "add_rebar"}],
        [{"op": "add_mesh", "orientation": "horizontal"}],
        [{"op": "remove_point_load", "index": "0"}],
        [{"op": "remove_point_load", "index": 5}],
        [{"op": "remove_point_load", "index": True}],
        ["set_span_ft"],
        [{"op": "set_span_ft", "value": 60}, {"op": "set_span_ft", "value": -1}],
        [{"op": "set_span_ft", "value": 61}, {"op": "set_live_load_plf", "value": 77}],
        [{"op": "set_section", "value": {"stem_height_in": 28}}],
        [{"op": "add_point_load", "loads_kips": {"D": 1}, "x_ft": 5, "value": {"L": 2}}],
    ]),
    ("hollow_core", "T-Hollow Core Slab", [
        [{"op": "set_section", "dims": {"slab_thickness_in": 10, "core_count": 5, "core_shape": "rectangle"}}],
        [{"op": "set_section", "dims": {"core_shape": "triangle"}}],
        [{"op": "set_section", "dims": {"core_height_in": 20}}],
        [{"op": "add_strand_group", "rows": 1, "bottom_in": 1.75, "columns": 6, "left_in": 4, "right_in": 4,
          "diameter_in": 0.5}],
        [{"op": "add_rebar", "size": "#4", "bottom_in": 1.5, "left_in": 2, "columns": 2, "right_in": 2}],
    ]),
    ("spandrel", "T-Spandrel", [
        [{"op": "set_section", "dims": {"stem_height_in": 60, "stem_side": "right", "flange_draft_in": 0.25}}],
        [{"op": "set_section", "dims": {"stem_side": 2}}],
        [{"op": "add_mesh", "orientation": "vertical", "elevation_in": 4, "spacing_in": 6}],
        [{"op": "set_ledge_options", "options": {"perform_analysis": False, "load_spacing_in": 48}}],
    ]),
    ("riser", "T-Stadium Riser", [
        [{"op": "set_section", "dims": {"rises": 3, "rise_height_in": 16, "deck_slope": 0.02}}],
        [{"op": "set_section", "dims": {"rises": 1.5}}],
        [{"op": "set_topping", "thickness_in": 2}],
    ]),
    ("l_beam", "T-L Beam", [
        [{"op": "set_section", "dims": {"flange_width_in": 30}}],
        [{"op": "set_section", "dims": {"center_stem": True}}],
        [{"op": "set_topping", "thickness_in": 2.5, "haunch_width_in": 3}],
        [{"op": "add_strand_group", "rows": 1, "bottom_in": 2, "columns": 2, "left_in": 2, "right_in": 2}],
    ]),
    ("three_stem", "3-stem tee 50ft", [
        [{"op": "set_section", "dims": {"stem_count": 2}}],
        [{"op": "add_strand_group", "rows": 2, "bottom_in": 3, "columns": 2}],
    ]),
]


def run_scenario(case, steps):
    b = BeamFile.open(os.path.join(CASES, case + ".ebf"))
    out = []
    for ops in steps:
        rec = {"ops": ops}
        try:
            rec["result"] = b.apply(ops)
        except EbfError as e:
            rec["error"] = str(e)
        rec["sha"] = sha(b.to_bytes())
        out.append(rec)
    return {"case": case, "steps": out,
            "summary": dumps(b.summary()), "check": dumps(b.check()), "strands": dumps(b.strands())}


def main():
    covered = {o["op"] for _, _, steps in SCENARIOS for ops in steps for o in ops if isinstance(o, dict)}
    missing = [n for n in OPS if n not in covered]
    assert not missing, missing

    golden = {"scenarios": {name: run_scenario(case, steps) for name, case, steps in SCENARIOS}}
    golden["schema"] = json.dumps(schema())

    rnd = random.Random(20261216)
    doubles = []
    for _ in range(3000):
        kind = rnd.random()
        if kind < 0.4:
            x = struct.unpack("<d", struct.pack("<Q", rnd.getrandbits(64)))[0]
            if x != x or x in (float("inf"), float("-inf")):
                continue
        elif kind < 0.7:
            x = round(rnd.uniform(-1e5, 1e5), rnd.randint(0, 6))
        else:
            x = rnd.uniform(-10, 10) * 10 ** rnd.randint(-8, 17)
        doubles.append([repr(x), net_double(x)])
    for x in (0.0, -0.0, 1.0, 0.1, 1e15, 1e14, 99999999999999.9, 1e-5, 0.0001, 1.5e-5, 123456789012345680.0,
              4286830.0, 1 / 3, 2 / 3, 5e-324, 1.7976931348623157e308):
        doubles.append([repr(x), net_double(x)])
    golden["net_double"] = doubles

    golden["paths"] = [[p, repr(parse_path(p)), format_path(parse_path(p))] for p in (
        "A.B[0].C", " A . B [ 2 ] ", "StructuralModel.DistributedLoads[ID=L1].StartLoad.Live",
        "X[-1]", "X[ID='a b']", "")]

    docs = {}
    for case in ("DT 50ft 750", "T-Inverted T", "T-Hollow Core Slab"):
        d = EbfDocument.open(os.path.join(CASES, case + ".ebf"))
        docs[case] = {"flatten": sha(dumps(d.flatten()).encode()), "get_root": sha(dumps(d.get("")).encode()),
                      "get_strands": dumps(d.get("Reinforcement.StrandGroups")),
                      "validate": d.validate()}
    golden["documents"] = docs
    a = EbfDocument.open(os.path.join(CASES, "DT 50ft 750.ebf"))
    b = EbfDocument.open(os.path.join(CASES, "DT 60ft.ebf"))
    golden["diff_750_60"] = dumps(a.diff(b))

    with open(os.path.join(HERE, "ebf_golden.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(golden, f, indent=1)
    print("scenarios", len(SCENARIOS), "ops covered", len(covered & set(OPS)), "of", len(OPS))


if __name__ == "__main__":
    main()
