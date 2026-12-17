# ebf_api - read and edit Eriksson Beam `.ebf` files from Python

Pure Python (3.9+, standard library only). Eriksson Beam does **not** need to be installed.
Written for AI agents and scripts: every operation validates its input, raises `EbfError` with a
plain message when something is wrong, and is discoverable as JSON (`python -m ebf_api schema`).
Every operation is **all or nothing**: if it raises, the file in memory is exactly as before
(the same holds for a whole `apply` list).

Run everything from the repository root (`C:\Users\erikr\Documents\precast-solver`).

## Quick start

```python
from ebf_api import BeamFile

b = BeamFile.open(r"verification\cases\DT 50ft 750.ebf")
b.set_span_ft(60)                                  # member length
b.set_uniform_load({"L": 500})                     # live load on the first line load, plf
b.add_strand_group(rows=1, bottom_in=8.0, diameter_in=0.5, pull=0.75)
b.add_debonding([11, 12], length_ft=5)             # new strands are 11 and 12 (see b.strands())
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
python -m ebf_api schema                                   # every operation, its parameters and enum values
python -m ebf_api summary FILE                             # key inputs
python -m ebf_api strands FILE                             # every strand: id, x, y, group, debonded, draped
python -m ebf_api get FILE "StructuralModel.DistributedLoads[0].StartLoad.Live"
python -m ebf_api set FILE "ConcreteExtents.Length" 720 -o OUT.ebf
python -m ebf_api apply FILE edits.json -o OUT.ebf         # a list of operations (below)
python -m ebf_api apply FILE - -o OUT.ebf                  # ... read from stdin
python -m ebf_api diff A.ebf B.ebf                         # one JSON line per difference
python -m ebf_api check FILE                               # validation warnings
python -m ebf_api decode FILE [OUT.json]                   # readable JSON, numbers exactly as stored
```

`set`, `apply` and `ops` write only with `-o OUT` or `--in-place` (`--backup` keeps `FILE.bak`);
`--dry-run` prints the changes instead. Without any of these they stop with exit code 2. Exit
code 2 = error (message on stderr, naming the missing key or bad parameter), nothing written.
`set` parses VALUE as JSON for number / true-false / list fields; a text field takes VALUE as raw
text (`set FILE DesignCriteria.Properties.DesignNumber 007` stores `"007"`).

**PowerShell quoting.** Pipe JSON in with `-` instead of passing it as an argument:

```powershell
'[{"op": "set_span_ft", "value": 60}]' | python -m ebf_api ops in.ebf - -o out.ebf
Get-Content edits.json -Raw | python -m ebf_api apply in.ebf - -o out.ebf
```

(Windows PowerShell 5.1 strips the inner quotes of a JSON *argument*; there it must be written
`'[{\"op\": \"set_span_ft\", \"value\": 60}]'`. A UTF-8 BOM from `Out-File` is accepted.)

## Two layers

| Layer | Use it for | Units |
|---|---|---|
| `BeamFile` (beam.py) | everyday design edits, validated, keeps related fields consistent (areas, ids, counts, flags, dependent geometry) | engineering units in the parameter names |
| `EbfDocument` (document.py) | any field by path, list items, diffs | as stored: in, psi, plf, lb, lb-in |

`BeamFile.doc` is the `EbfDocument` underneath, so both can be mixed.

## High-level operations (`BeamFile`)

Units are in every parameter name: along the member `*_ft` **or** `*_in` (give either), section
dimensions / heights / eccentricities `*_in`, `*_psi`, `*_pcf`, line loads `plf`, point loads `kips`,
moments `kip_ft`. Load cases: `D` (superimposed dead, composite), `Dnc` (dead, non-composite),
`L` (live), `Lr` (roof), `E` (seismic), `W` (wind pressure), `Ws` (wind suction: Eriksson applies it
with the sign entered, positive downward like every other load, so enter uplift as a negative number),
`Topping`; Eriksson's own names (`DeadComposite`, `Live`, `Pressure`,
`Suction`, ...) and `SDL` / `R` also work. Indexes are 0-based; `-1` is the last. Every `edit_*`
changes only the parameters given.

| Operation | What it does |
|---|---|
| `set_span_ft(value, scale=False)` / `set_length_in(value, scale=False)` | member length; `scale=True` stretches loads, drape points, stirrup zones and rebar positions measured along the member in proportion |
| `set_section(dims)` | section dimensions (names below); keeps dependents consistent (see below); returns warnings about steel now outside the concrete |
| `set_concrete(fc_psi, fci_psi, unit_weight_pcf, ec_psi, eci_psi, recompute_modulus=True, concrete_type, lambda_value)` | precast concrete; Ec/Eci = 33 wc^1.5 sqrt(f'c) rounded to 10 psi as Eriksson stores it; `concrete_type` = `all_lightweight` / `sand_lightweight` / `normalweight` sets lambda 0.75 / 0.85 / 1.0 (the lambda Eriksson uses in place); `lambda_value` = user-defined lambda (Eriksson uses it only at release / handling, as 1.0, 0.75 or else 0.85, and in the dap design) |
| `set_topping(thickness_in, width_in, fc_psi, unit_weight_pcf, haunch_thickness_in, haunch_width_in, alignment, add_weight)` / `remove_topping()` | composite topping; with Eriksson's calculated width the stored width is recomputed (top width + min(16t, bay, L/6) centred, min(6t, bay/2, L/12) left / right) |
| `add_strand_group(rows, bottom_in, columns=1, diameter_in=0.5, row_spacing_in=2, left_in, right_in, column_spacing_in, pull=0.75, bottom_from="bottom", index)` | new group; double tees: per stem (left/right/column spacing do not apply); other sections: columns from `left_in` (from the left edge) to `right_in` (from the right edge) or at `column_spacing_in`; strands outside the concrete are refused |
| `edit_strand_group(index, ...same...)` / `remove_strand_group(index)` | debonding and draping stay on the same physical strands; ids that disappear are dropped |
| `set_strand_pull(pull)` / `set_strand_steel(fpu_ksi, low_relaxation)` | jacking ratio of every group / strand grade |
| `add_debonding(strand_ids, length_ft, end_length_ft)` / `edit_debonding(index, ...)` / `remove_debonding(index)` / `clear_debonding()` | shielding from each end |
| `add_drape(strand_ids, first_height_in, first_ft, second_ft, second_height_in)` / `edit_drape(index, ..., one_point)` / `remove_drape(index)` | 1- or 2-point harping; heights above the bottom at the hold-downs |
| `add_rebar(size, bottom_in, left_in, rows, columns, top_in, right_in, bottom_from, top_from, start_ft, end_ft, start_anchor, end_anchor)` / `edit_rebar(index, ...)` / `remove_rebar(index)` | longitudinal bars (`#3`..`#11`); `end_*` is measured back from the member end; bars outside the concrete are refused |
| `add_mesh(orientation, elevation_in, spacing_in, wire="D4", cross_wire, cross_spacing_in, start_in_section_in, end_in_section_in, start_ft, end_ft, use_for_flexure, use_for_av)` / `edit_mesh(index, ...)` / `remove_mesh(index)` | WWR (D = deformed, W = smooth); horizontal = across the width at an elevation, vertical = up a stem at x = elevation; wires outside the concrete are refused |
| `add_stirrup_zone(size, spacing_in, legs=2, start_ft, length_ft or quantity, symmetric=True, shape="vertical", from_end, use_for_shear, use_for_torsion)` / `edit_stirrup_zone(index, ...)` / `remove_stirrup_zone(index)` / `set_stirrup_mode("provided"/"required")` | quantity = floor(length / spacing) + 1 and the zone length snapped to (quantity - 1) x spacing (Eriksson's rule); symmetric zones end by midspan; `from_end` zones run from the end toward the start; switches Eriksson to "Av provided" |
| `set_uniform_load(loads_plf, end_loads_plf, index=0)` / `set_live_load_plf(v)` / `set_superimposed_dead_load_plf(v)` | edit an existing line load (other cases keep their values) |
| `add_line_load(loads_plf, end_loads_plf, start_ft, end_ft, eccentricity_in, label)` / `edit_line_load(index, ..., replace_loads)` / `remove_line_load(index)` | partial or tapered line load; `end_ft` omitted = to the member end; labels are unique (`L<n>` by default) |
| `add_point_load(loads_kips, x_ft, eccentricity_in, from_end, label)` / `edit_point_load(index, ..., replace_loads)` / `remove_point_load(index)` | concentrated loads |
| `add_point_moment(moments_kip_ft, x_ft, from_end)` / `edit_point_moment(index, ...)` / `remove_point_moment(index)` | applied moments (stored as lb-in) |
| `set_load_options(roof_as_live, pattern_live, self_weight_multiplier, auto_add_topping_weight, contains_torsion, include_lateral)` | global switches |
| `set_bearing(end="both", offset_in, length_in, width_in, support)` | each bearing's offset is from its own member end; `support` = `pin` / `fixed` |
| `set_handling(stage, include, left_ft, right_ft, multiplier, pick_points)` | `stripping` / `transportation` / `erection`; lift points from each end; pick points 2 / 3 / 4 |
| `set_dap(end, length_in, recess_height_in or nib_height_in, deck_held_back, load_eccentricity_in, nu_vu, ash_cover_in, assumed_bar_diameter_in, thin_webbed)` / `remove_dap(end)` | dapped ends, see below |
| `set_ledge_options(options)` | `StructuralModel.Ledge`: `perform_analysis, cover_in, closed_ties, ecc_left_in, ecc_right_in, end_distribution_width_in, mid_distribution_width_in, load_bearing_width_in, loads_closely_spaced, load_spacing_in, nu_vu_ratio, vu_left_kips, vu_right_kips` (ledge provisions changed in recent PCI editions: check ledge results independently) |
| `add_load_combination(kind, label, factors, include)` / `edit_load_combination(kind, index or label, factors, include, new_label)` / `remove_load_combination(kind, index or label)` | `kind` = `service` / `strength`; factors `D L Lr R W E T O H_Max H_Min`; factors not given are 0 |
| `set_allowable_stresses(service_compression_sustained, service_compression_total, service_tension_class_u, service_tension_class_c, transfer_compression_ends, transfer_compression_other, transfer_tension_ends, transfer_tension_other, transfer_support, transfer_end_zone, deflection_limit, live_load_deflection_limit)` | concrete stress limits (x f'c, x sqrt f'c); `transfer_support` = `simply_supported` / `stripping_locations` |
| `set_resistance_factors(tension, compression, shear, torsion)` | phi factors |
| `set_losses(method, initial, final, humidity_pct, release_days, loading_days, cure, everywhere)` | `pci` / `time_dependent` / `manual`; cure `moist` / `accelerated` |
| `set_project_info(fields)` | design number, job number, project, designer, ... |
| `summary()` / `strands()` / `check()` / `strand_counts()` / `strand_ranges()` / `section_height_in()` / `section_width_in()` | reading |

**Daps.** Eriksson's dap `Height` is the **recess** height: the notch cut out of the bottom of the
member end. The nib that carries the reaction is what is left above it:
nib = section height - recess height (- flange thickness when the deck is held back). Give
`recess_height_in` (stored as is) or `nib_height_in` (converted); the recess must stay below a tee's
flange. Example, 32 in double tee with a 2 in flange: `set_dap("both", length_in=8, recess_height_in=14)`
leaves an 18 in nib; `nib_height_in=16, deck_held_back=True` stores a 14 in recess.

Section dimension names for `set_section` (by the file's section class):

* `TBeamSection` (double / single / multi-stem tee): `flange_width_in, flange_thickness_in, stem_height_in, stem_top_width_in, stem_bottom_width_in, stem_spacing_in, stem_count, center_stems, first_stem_in`
* `InvertedTSection` (inverted tee, L beam): `flange_width_in, flange_left_thickness_in, flange_right_thickness_in, stem_height_in, stem_width_in, center_stem, stem_location_in` (L beam: stem from the right edge), `ledge_draft_in`. `StemEccentricity` is derived, not an input: 0 for a centred stem, else (flange - stem) / 2 - stem_location. Eriksson places the stem by `StemEccentricity` alone and re-derives an L beam's 0 as (flange - stem) / 2 + stemLocation when it opens the file (dt_solver README item 31), so a `stem_location_in` that centres an L beam's stem is refused (use `center_stem`); `section_width_in()` is the member's width, wider than the flange where a file's stem stands out beyond it.
* `SpandrelSection`: `stem_height_in` (wall above the ledge), `stem_thickness_in, flange_width_in, flange_thickness_in, flange_draft_in, stem_side` (`left`/`right`)
* `HollowCoreSection`: `slab_width_in, slab_thickness_in, core_count, core_width_in, core_height_in, core_depth_in, first_core_from_left_in, last_core_from_right_in, core_shape` (`ellipse`/`rectangle`)
* `StadiumRiserSection`: `rises, rise_height_in, top_rise_height_in, deck_length_in, deck_thickness_in, deck_slope, leg_width_in, leg_slope, leg_extension_in`

What `set_section` keeps consistent: centred tee stems (first stem location), `MultipleLegs` (stem
count > 1), the inverted tee / L beam `StemEccentricity`, a user-defined topping width that matched
the old flange width (or flange + up to 1 in joint, e.g. 143.5 -> 144) follows the flange, a
calculated inverted-tee / L-beam topping width is recomputed, a tee's flange mesh keeps its distance
below the top and its stem mesh moves with its stem, and `ConcreteExtents.Sections[*].iEnd / jEnd`
are synced with the typical section. Anything else (bars, strands) that ends up outside the
concrete is reported in the returned warnings and by `check()`.

**Strand ids** count row by row within a group, group after group; a double-tee group counts both
stems (5 rows -> ids 1-10). `summary()["strand_groups"][i]["ids"]` (and `first_id` / `last_id`)
are computed from the groups. Eriksson itself numbers a group's strands from the first number of the
group's stored `ID` text (`stored_id`; "21-30" -> 21, 22, ..., probed), so the API rewrites every
group's text to the computed range after it adds, edits or removes a group, and `check()` reports a
text that does not start at the computed first id (files edited elsewhere: debonding and draping
would land on other strands in Eriksson). `strands()` lists every strand with its position, group,
debonding and draping.

## Batch edits (`apply`, JSON)

A list of operations. High-level ones use their parameter names (a single-parameter operation also
takes `"value"`); low-level ones work on paths:

```json
[
  {"op": "set_span_ft", "value": 60},
  {"op": "set_uniform_load", "loads_plf": {"L": 500, "D": 120}},
  {"op": "add_point_load", "x_ft": 20, "loads_kips": {"D": 2, "L": 4}},
  {"op": "set", "path": "DesignCriteria.Properties.DesignNumber", "value": "T12"},
  {"op": "add_load_combination", "kind": "service", "label": "1.0D + 0.5L", "factors": {"D": 1.0, "L": 0.5}},
  {"op": "remove", "path": "StructuralModel.ConcentratedLoads[0]"}
]
```

Operations run in order; at the first error the whole list is undone and the error names the
operation (`op #3 (add_point_load): ...`). Unknown parameters are errors. In Python,
`BeamFile.apply(list)` returns one result per operation (the new item's index for `add_*`).

The low-level `add` creates the item from the bundled template Eriksson wrote for that list (else a
clone of the list's last item) with loads, load factors and strand-id lists reset to 0 / empty and a
combination included; then it sets the fields given. So
`{"op": "add", "path": "DesignCriteria.ServiceCombinations", "value": {"Label": "1.0D + 0.5L", "D": 1.0, "L": 0.5}}`
gives exactly D 1.0 + L 0.5 (nothing inherited from the previous combination).

## Path syntax (`EbfDocument`)

* fields with dots: `ConcreteExtents.TypicalSection.StemHeight`
* list items with `[i]` (negative from the end): `Reinforcement.StrandGroups[-1].RowQuantity`
* list items by a field: `StructuralModel.DistributedLoads[ID=L1].StartLoad.Live`
* Newtonsoft's `$values` wrappers are invisible: `Reinforcement.Debonding[0].StrandIDs` is a plain list
* `$ref` is followed transparently; writing through one writes the shared object

```python
from ebf_api import EbfDocument
d = EbfDocument.open("in.ebf")
d.get("ConcreteExtents.Length")                          # 600.0
d.get("Reinforcement.StrandGroups[0]")                   # plain dict, "_type": "DoubleTStrand"
d.set("StructuralModel.DistributedLoads[0].StartLoad.Live", 500)
d.set("Reinforcement.Debonding[0].StrandIDs", [3, 4, 7, 8])
i = d.add("Reinforcement.Rebar", {"RowQuantity": 1})     # new item from the bundled template
d.remove("StructuralModel.ConcentratedLoads[1]")
d.clear("Reinforcement.Draping")
d.diff(EbfDocument.open("other.ebf"))                    # [{"path", "a", "b"}, ...]
d.validate()                                             # [] when Eriksson can open it
with d.transaction():                                    # undone if the block raises
    d.set(...); d.add(...)
d.save("out.ebf")
```

`set` keeps each field's JSON kind: an int field (counts, enums such as `Datum`, `StrandDiameter`,
`Size`) only accepts whole numbers, a float field is written as a .NET double, bools stay bools.
It also refuses enum values outside Eriksson's range (e.g. `StrandDiameter` 0..7, `PickPoints`
0..2, `Shape` 0..12), counts below 1 and negative lengths / dimensions; `validate()` reports
`StrandIDs` lists that are not unique positive ids (`BeamFile.check()` also checks them against the
strand count).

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
first, last = b.strand_ranges()[g]
b.add_debonding([first, last], length_ft=8)
```

Add a dap at both ends (14 in recess from the bottom):

```python
b.set_dap("both", length_in=8, recess_height_in=14)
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
  objects are linked by `$id` / `$ref`; the API keeps both. New list items come from objects
  Eriksson wrote (`ebf_api/templates/*.json`, else the list's last item, else a same-type object in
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
  `TypicalSection` when it opens the file (verified); the API keeps the stored end sections in step anyway.
* `save()` does not change `FileName` unless `stamp_filename=True` (Eriksson's own Save stamps it).
* Changing the span without `scale=True` does not move items measured from the start (drape points,
  stirrup zones, point loads, partial line loads, rebar): `check()` lists anything now outside the
  member, reversed bars, symmetric zones past midspan, bearings and daps that no longer fit.
* `check()` lays the strands, bars and mesh wires out as Eriksson does (using dt_solver's section
  geometry) and reports any outside the concrete; a strand also when the concrete does not reach
  d / (2 sqrt 2) beyond its centre on every side (on or too near a face), which Eriksson leaves out of
  its analysis (dt_solver README item 24); if that rule cannot be evaluated (e.g. a topping it cannot
  read), the strands' centres are tested as the bars' are. Adding or editing a strand group refuses such
  strands.

## Verification

```
python -m unittest ebf_api.tests.test_api                       # byte-identical round trips, every edit read back by dt_solver
python -m ebf_api.tests.eriksson_check make  [DIR]              # write edited files
.venv32\Scripts\python.exe ebf_api\tests\eriksson_check.py run [DIR]   # open + analyse them in Eriksson Beam
```

`run` analyses each file in its own 32-bit process, one at a time (the 32-bit runtime can run out of
address space); `run DIR NAME` checks one case.

`eriksson_check` confirmed that Eriksson Beam 5.3 opens and analyses files with: a span change, a
new strand group + debonding, new point loads, daps at both ends, new stirrup zones, an inverted tee
with a new strand group + rebar + eccentric partial line load, a spandrel with an applied moment +
vertical mesh + stripping lifts, a double tee with a new stem height + 2-point drape + new load
combination + manual losses + new f'c, and an L beam with a new flange width (derived stem
eccentricity). Eriksson reads the same values the API wrote; the 60 ft / 500 plf file reproduces
Eriksson's own 60 ft result (Mu/phiMn 1.196).

To regenerate the templates from the case files: `python -m ebf_api.make_templates`.

## Limitations

* Beam projects only (`BeamProject` / `.ebf`); not `.ewf` / `.ecf`. Legacy BinaryFormatter `.ebf` files are rejected.
* Section types with typed dimensions: T (single/double/multi-stem), inverted tee / L beam, spandrel,
  hollow core, stadium riser. Polygonal and other sections, section booleans, fillets / chamfers,
  riser barriers and variable sections are reachable only through paths.
* Eriksson's `DoubleTStrand` has no column-spacing field (checked in the 5.1.2 runtime): columns per
  stem are placed by Eriksson (dt_solver assumes 2 in); `column_spacing_in` applies to other sections.
* Eriksson's calculated topping width (top width of the precast + min(16t, bay, L/6) centred,
  min(6t, bay/2, L/12) aligned left / right; dt_solver README item 25) was found by probing Eriksson's
  section properties, not from its code; `set_topping` and `set_section` store it, `check()` reports a
  stale stored width.
* Eriksson takes the member's lambda from the concrete type; the lambda field (`lambda_value`) acts only
  at release / handling and in the dap design (dt_solver README item 23).
* Wind/seismic lateral loads, vibration options, result-point settings, output options and auto-design
  options have no high-level operation (use `set` on their paths).
* Validation is a sanity check (inside the member / concrete, sensible ranges), not a design check:
  run Eriksson or `python -m dt_solver analyze` on the result.
