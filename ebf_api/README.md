# ebf_api — read and edit Eriksson Beam `.ebf` files from Python

Pure Python (3.9+, standard library only). Eriksson Beam does **not** need to be installed.
Written for AI agents and scripts: every operation validates its input, raises `EbfError` with a
plain message when something is wrong, and is discoverable as JSON (`python -m ebf_api schema`).

Run everything from the repository root (`C:\Users\erikr\Documents\precast-solver`).

## Quick start

```python
from ebf_api import BeamFile

b = BeamFile.open(r"verification\cases\DT 50ft 750.ebf")
b.set_span_ft(60)                                  # member length
b.set_uniform_load({"L": 500})                     # live load on the first line load, plf
b.add_strand_group(rows=1, bottom_in=8.0, diameter_in=0.5, pull=0.75)
b.add_debonding([11, 12], length_ft=5)             # new strands are 11 and 12
print(b.check())                                   # [] = no warnings
print(b.summary()["strand_count"])                 # 12
b.save(r"C:\temp\DT 60ft.ebf")
```

Then analyse it with the project's solver, or open it in Eriksson Beam:

```
python -m dt_solver analyze "C:\temp\DT 60ft.ebf"
```

Command line (all output is JSON):

```
python -m ebf_api schema                                   # every operation and its parameters
python -m ebf_api summary FILE                             # key inputs
python -m ebf_api get FILE "StructuralModel.DistributedLoads[0].StartLoad.Live"
python -m ebf_api set FILE "ConcreteExtents.Length" 720 -o OUT.ebf     # without -o: edits FILE in place
python -m ebf_api apply FILE edits.json -o OUT.ebf         # a list of operations (below)
python -m ebf_api ops FILE "[{\"op\":\"set_span_ft\",\"value\":60}]" -o OUT.ebf
python -m ebf_api diff A.ebf B.ebf                         # one JSON line per difference
python -m ebf_api check FILE                               # validation warnings
python -m ebf_api decode FILE [OUT.json]                   # readable JSON, numbers exactly as stored
```

`apply`, `ops` and `set` accept `--dry-run` (prints the changes, writes nothing). Exit code 2 = error
(message on stderr), nothing written.

## Two layers

| Layer | Use it for | Units |
|---|---|---|
| `BeamFile` (beam.py) | everyday design edits, validated, keeps related fields consistent (areas, ids, counts, flags) | engineering units in the parameter names |
| `EbfDocument` (document.py) | any field by path, list items, diffs | as stored: in, psi, plf, lb, lb·in |

`BeamFile.doc` is the `EbfDocument` underneath, so both can be mixed.

## High-level operations (`BeamFile`)

Units are in every parameter name: along the member `*_ft` **or** `*_in` (give either), section
dimensions / heights / eccentricities `*_in`, `*_psi`, `*_pcf`, line loads `plf`, point loads `kips`,
moments `kip_ft`. Load cases: `D` (superimposed dead, composite), `Dnc` (dead, non-composite),
`L` (live), `Lr` (roof), `E` (seismic), `W` (wind pressure), `Ws` (wind suction), `Topping`;
Eriksson's own names (`DeadComposite`, `Live`, ...) also work. Indexes are 0-based; `-1` is the last.

| Operation | What it does |
|---|---|
| `set_span_ft(value)` / `set_length_in(value)` | member length |
| `set_section(dims)` | section dimensions of the file's section type (names below); tees with centred stems get the first stem recomputed; stems / cores must fit |
| `set_concrete(fc_psi, fci_psi, unit_weight_pcf, ec_psi, eci_psi, recompute_modulus=True)` | precast concrete; Ec/Eci = 33 wc^1.5 √f'c rounded to 10 psi as Eriksson does |
| `set_topping(thickness_in, width_in, fc_psi, unit_weight_pcf, haunch_thickness_in, haunch_width_in, alignment, add_weight)` / `remove_topping()` | composite topping |
| `add_strand_group(rows, bottom_in, columns=1, diameter_in=0.5, row_spacing_in=2, left_in, right_in, pull=0.75, bottom_from="bottom", index)` | new group; double tees: per stem; other sections: columns from `left_in` (from left edge) to `right_in` (from right edge) |
| `edit_strand_group(index, ...same...)` / `remove_strand_group(index)` | debonding and draping stay on the same physical strands; ids that disappear are dropped |
| `set_strand_pull(pull)` / `set_strand_steel(fpu_ksi, low_relaxation)` | jacking ratio of every group / strand grade |
| `add_debonding(strand_ids, length_ft, end_length_ft)` / `remove_debonding(index)` / `clear_debonding()` | shielding from each end |
| `add_drape(strand_ids, first_height_in, first_ft, second_ft, second_height_in)` / `remove_drape(index)` | 1- or 2-point harping; heights above the bottom at the hold-downs |
| `add_rebar(size, bottom_in, left_in, rows, columns, top_in, right_in, bottom_from, top_from, start_ft, end_ft, start_anchor, end_anchor)` / `remove_rebar(index)` | longitudinal bars (`#3`..`#11`); `end_*` is measured back from the member end |
| `add_mesh(orientation, elevation_in, spacing_in, wire="D4", cross_wire, cross_spacing_in, start_in_section_in, end_in_section_in, start_ft, end_ft, use_for_flexure, use_for_av)` / `remove_mesh(index)` | WWR; horizontal = across the width at an elevation, vertical = up a stem at x = elevation |
| `add_stirrup_zone(size, spacing_in, legs=2, start_ft, length_ft or quantity, symmetric=True, shape="vertical", from_end, use_for_shear, use_for_torsion)` / `remove_stirrup_zone(index)` / `set_stirrup_mode("provided"/"required")` | quantity = length/spacing + 1 (Eriksson's rule); switches Eriksson to "Av provided" |
| `set_uniform_load(loads_plf, end_loads_plf, index=0)` / `set_live_load_plf(v)` / `set_superimposed_dead_load_plf(v)` | edit an existing line load (other cases keep their values) |
| `add_line_load(loads_plf, end_loads_plf, start_ft, end_ft, eccentricity_in, label)` / `remove_line_load(index)` | new (partial or tapered) line load; `end_ft` omitted = to the member end |
| `add_point_load(loads_kips, x_ft, eccentricity_in, from_end)` / `remove_point_load(index)` | concentrated loads |
| `add_point_moment(moments_kip_ft, x_ft, from_end)` / `remove_point_moment(index)` | applied moments (stored as lb·in) |
| `set_load_options(roof_as_live, pattern_live, self_weight_multiplier, auto_add_topping_weight, contains_torsion, include_lateral)` | global switches |
| `set_bearing(end="both", offset_in, length_in, width_in, support)` | each bearing's offset is from its own member end |
| `set_handling(stage, include, left_ft, right_ft, multiplier, pick_points)` | `stripping` / `transportation` / `erection`; lift points from each end |
| `set_dap(end, length_in, height_in, deck_held_back, load_eccentricity_in, nu_vu, ash_cover_in)` / `remove_dap(end)` | dapped ends (`StructuralModel.Dap`); `height_in` = nib depth |
| `set_ledge_options(options)` | `StructuralModel.Ledge`: `perform_analysis, cover_in, closed_ties, ecc_left_in, ecc_right_in, end_distribution_width_in, mid_distribution_width_in, load_bearing_width_in, loads_closely_spaced, load_spacing_in, nu_vu_ratio, vu_left_kips, vu_right_kips` |
| `add_load_combination(kind, label, factors, include)` / `edit_load_combination(kind, index or label, factors, include, new_label)` / `remove_load_combination(kind, index or label)` | `kind` = `service` / `strength`; factors `D L Lr R W E T O H_Max H_Min` |
| `set_losses(method, initial, final, humidity_pct, release_days, loading_days, cure, everywhere)` | `pci` / `time_dependent` / `manual` |
| `set_project_info(fields)` | design number, job number, project, designer, ... |
| `summary()` / `check()` / `strand_counts()` / `section_height_in()` / `section_width_in()` | reading |

Section dimension names for `set_section` (by the file's section class):

* `TBeamSection` (double / single / multi-stem tee): `flange_width_in, flange_thickness_in, stem_height_in, stem_top_width_in, stem_bottom_width_in, stem_spacing_in, stem_count, center_stems, first_stem_in`
* `InvertedTSection` (inverted tee, L beam): `flange_width_in, flange_left_thickness_in, flange_right_thickness_in, stem_height_in, stem_width_in, center_stem, stem_location_in, stem_eccentricity_in, ledge_draft_in`
* `SpandrelSection`: `stem_height_in` (wall above the ledge), `stem_thickness_in, flange_width_in, flange_thickness_in, flange_draft_in, stem_side` (`left`/`right`)
* `HollowCoreSection`: `slab_width_in, slab_thickness_in, core_count, core_width_in, core_height_in, core_depth_in, first_core_from_left_in, last_core_from_right_in, core_shape` (`ellipse`/`rectangle`)
* `StadiumRiserSection`: `rises, rise_height_in, top_rise_height_in, deck_length_in, deck_thickness_in, deck_slope, leg_width_in, leg_slope, leg_extension_in`

**Strand ids** are Eriksson's numbers: row by row within a group, group after group; a double-tee
group counts both stems (5 rows → ids 1-10). `summary()["strand_groups"][i]["ids"]` shows the range.

## Batch edits (`apply`, JSON)

A list of operations. High-level ones use their parameter names (a single-parameter operation also
takes `"value"`); low-level ones work on paths:

```json
[
  {"op": "set_span_ft", "value": 60},
  {"op": "set_uniform_load", "loads_plf": {"L": 500, "D": 120}},
  {"op": "add_point_load", "x_ft": 20, "loads_kips": {"D": 2, "L": 4}},
  {"op": "set", "path": "DesignCriteria.Properties.DesignNumber", "value": "T12"},
  {"op": "add", "path": "DesignCriteria.ServiceCombinations", "value": {"Label": "1.0D + 0.5L", "D": 1.0, "L": 0.5}},
  {"op": "remove", "path": "StructuralModel.ConcentratedLoads[0]"}
]
```

Operations run in order and stop at the first error (`op #3 (add_point_load): ...`); with the CLI
nothing is written in that case. In Python, `BeamFile.apply(list)` returns one result per operation
(the new item's index for `add_*`).

## Path syntax (`EbfDocument`)

* fields with dots: `ConcreteExtents.TypicalSection.StemHeight`
* list items with `[i]` (negative from the end): `Reinforcement.StrandGroups[-1].RowQuantity`
* list items by a field: `StructuralModel.DistributedLoads[ID=L1].StartLoad.Live`
* Newtonsoft's `$values` wrappers are invisible: `Reinforcement.Debonding[0].StrandIDs` is a plain list
* `$ref` is followed transparently; writing through one writes the shared object
  (`ConcreteExtents.Sections[0].jEnd.StemHeight` is the same object as `...iEnd.StemHeight`)

```python
from ebf_api import EbfDocument
d = EbfDocument.open("in.ebf")
d.get("ConcreteExtents.Length")                          # 600.0
d.get("Reinforcement.StrandGroups[0]")                   # plain dict, "_type": "DoubleTStrand"
d.set("StructuralModel.DistributedLoads[0].StartLoad.Live", 500)
d.set("Reinforcement.Debonding[0].StrandIDs", [3, 4, 7, 8])
i = d.add("Reinforcement.Rebar", {"RowQuantity": 1})     # new item: clone of the last item, or the bundled template
d.remove("StructuralModel.ConcentratedLoads[1]")
d.clear("Reinforcement.Draping")
d.diff(EbfDocument.open("other.ebf"))                    # [{"path", "a", "b"}, ...]
d.validate()                                             # [] when Eriksson can open it
d.save("out.ebf")
```

`set` keeps each field's JSON kind: an int field (counts, enums such as `Datum`, `StrandDiameter`,
`Size`) only accepts whole numbers, a float field is written as a .NET double, bools stay bools.

## Examples

Change span and live load, then analyse:

```python
b = BeamFile.open(r"verification\cases\DT 50ft 750.ebf")
b.set_span_ft(60); b.set_live_load_plf(500)
b.save("DT 60.ebf")      # identical to Eriksson's own "DT 60ft.ebf" apart from FileName
```

Add a debonded strand row (inverted tee: 4 strands 6 in up, columns 10 in from each edge):

```python
b = BeamFile.open(r"verification\cases\T-Inverted T.ebf")
g = b.add_strand_group(rows=1, columns=4, bottom_in=6, diameter_in=0.6, left_in=10, right_in=10)
first = sum(b.strand_counts()[:g]) + 1
b.add_debonding([first, first + 3], length_ft=8)
```

Add a dap at both ends:

```python
b.set_dap("both", length_in=8, height_in=16)
```

Batch spans (one file per span):

```python
for span in range(40, 66, 5):
    b = BeamFile.open(r"verification\cases\DT 50ft 750.ebf")
    b.set_span_ft(span)
    b.save(fr"C:\temp\DT {span}ft.ebf", stamp_filename=True)
```

## Safety notes

* **Edit real files, never write one from scratch.** `$type` names carry full assembly versions and
  objects are linked by `$id` / `$ref`; the API keeps both. New list items are cloned from an object
  Eriksson wrote (the list's last item, else `ebf_api/templates/*.json`, else a same-type object in
  the file) and get fresh numeric `$id`s; template `$type` versions are rewritten to the target file's.
* **Numbers are never re-serialized unnecessarily.** Untouched values keep their exact spelling
  (`6E-06`, `1.5030000000000001`); an untouched file saves byte for byte (tested on every case
  file). Changed values are written as Newtonsoft writes doubles.
* Newtonsoft needs each `$id` before its first `$ref`; `save()` reorders definitions if an edit
  broke that and refuses to write a document that fails `validate()` (duplicate / dangling ids,
  misplaced `$type`).
* Removing an object that something else still references moves its definition to that reference.
* Don't edit `$type`, `$id`, `$ref` or `$values` with `set` (refused). Stored `SectionProperties`
  need no update: Eriksson recomputes them and rebuilds `ConcreteExtents.Sections` from
  `TypicalSection` when it opens the file (verified).
* `save()` does not change `FileName` unless `stamp_filename=True` (Eriksson's own Save stamps it).
* Changing the span does not move items measured from the start (drape points, stirrup zones, point
  loads, partial line loads): run `check()` afterwards; it lists anything now outside the member.

## Verification

```
python -m unittest ebf_api.tests.test_api                       # byte-identical round trips, every edit read back by dt_solver
python -m ebf_api.tests.eriksson_check make  [DIR]              # write edited files
.venv32\Scripts\python.exe ebf_api\tests\eriksson_check.py run [DIR]   # open + analyse them in Eriksson Beam
```

`eriksson_check` confirmed (2026-12-15) that Eriksson Beam 5.3 opens and analyses files with: a span
change, a new strand group + debonding, new point loads, daps at both ends, new stirrup zones, an
inverted tee with a new strand group + rebar + eccentric partial line load, a spandrel with an applied
moment + vertical mesh + stripping lifts, and a double tee with a new stem height + 2-point drape +
new load combination + manual losses + new f'c. Eriksson reads the same values the API wrote; the
60 ft / 500 plf file reproduces Eriksson's own 60 ft result (Mu/φMn 1.196).

To regenerate the templates from the case files: `python -m ebf_api.make_templates`.

## Limitations

* Beam projects only (`BeamProject` / `.ebf`); not `.ewf` / `.ecf`. Legacy BinaryFormatter `.ebf` files are rejected.
* Section types with typed dimensions: T (single/double/multi-stem), inverted tee / L beam, spandrel,
  hollow core, stadium riser. Polygonal and other sections, section booleans, fillets / chamfers,
  riser barriers and variable sections are reachable only through paths.
* Double-tee strand groups place columns at the stems; Eriksson's column spacing for more than one
  column per stem is not modelled here (dt_solver assumes 2 in).
* Wind/seismic lateral loads, vibration options, result-point settings, output options and auto-design
  options have no high-level operation (use `set` on their paths).
* Validation is a sanity check (inside the member / section, sensible ranges), not a design check:
  run Eriksson or `python -m dt_solver analyze` on the result.
* dt_solver currently refuses dapped files unless its dap check module is present; Eriksson analyses them.
