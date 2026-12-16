# dt_solver — precast prestressed member solver (double tees and Eriksson Beam's other sections)

An independent analysis and design-check program for pretensioned precast members (ACI 318-14,
PCI Design Handbook 7th ed.), written from the code provisions and checked point by point against
Eriksson Beam v5.3 (the installed demo) on 37 cases covering every Eriksson section type and feature
(harped strands, rebar and mesh, stirrups, point loads and moments, cantilevers, pattern live load,
wind, handling stages, manual losses, lightweight concrete). Pure Python, no dependencies; it does
**not** need Eriksson Beam to run.

## GUI

Double-click `Start GUI.bat` in the project folder (or `python -m dt_solver gui`): it opens in the browser at
http://127.0.0.1:8765/. Tabs for member, section (all types, live drawing with strands, draped strands, bars, cores,
topping, shear webs), materials, strands (table with debonding and drape points + pattern generator), reinforcement
(bars with a row generator, mesh wires, stirrup zones), loads (line / point loads and applied moments by case, with
eccentricity; pattern live load), handling and criteria (limits, losses, multipliers, combinations). Analyze shows pass/fail with every check, key results,
charts along the member (Mu vs φMn, Vu vs φVn, torsion, service and release stresses, prestress) and the full report;
Load table runs a span sweep. Open .ebf (Eriksson) or .json, Save .json. Nothing is sent anywhere: the server only
listens on 127.0.0.1.

## Use

```bash
python -m dt_solver analyze  "samples\DT 50ft demo.json" --csv points.csv --json summary.json
python -m dt_solver analyze  "samples\Inverted T 50ft.json"
python -m dt_solver analyze  "some Eriksson file.ebf"          # reads Eriksson Beam inputs directly
python -m dt_solver loadtable "samples\DT 50ft demo.json" --spans 40:64:4 [--sdl 120] [--class-u] [--csv t.csv]
python -m dt_solver verify                                      # re-check against the Eriksson references
```

`Double tee - drop .json or .ebf here.bat` in the project folder runs `analyze` on dropped files.
Input format: `json_input.py` docstring, `samples\*.json` (ft, in, psi, plf/psf).

## Section types

| Type (`section.type`) | Shape class | Eriksson equivalent | Notes |
|---|---|---|---|
| double tee / single tee | `DoubleTeeShape` | TBeamSection | any stem count, tapered stems |
| inverted tee, l beam | `LedgerShape` | InvertedTSection | ledges, topping on a haunch |
| spandrel | `SpandrelShape` | SpandrelSection | release and stripping checked in the flat casting position |
| hollow core | `HollowCoreShape` | HollowCoreSection | elliptical or rectangular cores; Eriksson reports forces per foot of width |
| stadium riser | `RiserShape` | StadiumRiserSection | unsymmetric (biaxial) bending, inclined neutral axis at ultimate |
| polygon | `PolygonShape` | Polygon | any outline + voids + shear (web) polygons |

All shapes produce one polygon geometry that drives section properties (transformed, with only the strands
bonded at each section), the Whitney block (polygon clipping, separate f'c for topping/haunch), the cracked
fibre analysis, the shear bw·d (web polygons) and torsion.

## Checks

| Feature | Notes |
|---|---|
| Strands | Straight, debonded, draped/harped (one or two drape points; profile used for section properties, eccentricity, losses, camber, dp and Vp) |
| Mild steel | Rebar groups and mesh wires: transformed section, strain-compatibility flexure (developed per ACI 25.4.2.3 / hooks / heads), cracked analysis, release tension steel |
| Losses | PCI Design Handbook (Zia et al.) at every point; per-strand pull (mixed pulls); manual losses (Eriksson's split) |
| Stages | Transfer and stripping (lift points), optional transportation/erection, construction, in-place |
| Release tension | Beyond the limit: bonded reinforcement As = T / (0.5 fy ≤ 30 ksi) from the uncracked tension block (ACI 24.5.3.2.1), developed bars credited |
| Service | Fibre stresses for every combination, total & sustained compression, topping, Class U/T/C |
| Cracked section | Strain-compatibility fibre analysis (strands and bars): cracked live deflection and Δfps (36 ksi Class C limit) |
| Flexure | Strain compatibility, PCI strand curve, development (ACI 25.4.8) and φ (21.2.3); biaxial for unsymmetric members; hogging capacity over interior supports / overhangs; 1.2Mcr |
| Shear | Vci / Vcw + Vp (ACI 22.5.8.3), d = max(0.8h, tension-steel depth), provided stirrup zones (Vs, Av,min) or Av required |
| Torsion | From load eccentricities; PCI Zia-Hsu (reduces Vc, Tc) or ACI 318-14 22.7; At/s and Aℓ |
| Horizontal shear | vuh = Vu/(bv·d), bv = topping contact width |
| Loads | Line and point loads by case with eccentricity, applied point moments, cantilevers, pattern live load (span / overhangs) |
| Deflection | Release / erection / long-term camber with PCI multipliers, live and total along the whole member (overhang tips: 2 × overhang / n) |
| Load combinations | Read from the .ebf with their include flags; wind combinations are also run with suction |
| Load tables | Allowable uniform live load vs span with the controlling check |

Not modelled: ledge hanger / punching design — ledge loads only produce the torsion check; bearing design; vibration; riser barriers; lateral (horizontal)
bending. Shoring and varying topping thickness are stored in some .ebf files but not used by Eriksson Beam v5.3
either (unshored, mid-thickness topping).

## Dapped ends

`dt_solver\checks\dap.py` (JSON `"extras": {"dap": {...}}`, read from `StructuralModel.Dap` of an .ebf) designs
either or both dapped ends to the PCI Design Handbook dapped-end method (7th ed. 5.6; the method is the same in
the 8th ed., and Eriksson's own code class is named `PciDesignHandbook_7th.DapChecks`), per web, exactly as
Eriksson Beam v5.3 reports it in `Results.InPlace.LeftDap / RightDap`:

- **Inputs** (per end): dapped, dap height and length, deck held back; (shared) load eccentricity, Nu/Vu,
  assumed bar diameter, hanger (Ash) cover, thin-webbed member, modify concrete extents; plus dt_solver
  extras: provided bars (As, Ash, Av, Ah size / quantity / legs), φVn from required or provided bars, plate
  thickness, μ, webs sharing the reaction, Vu / Nu overrides.
- **Checked**: flexure + axial tension As = [Vu a/d + Nu h/d]/(φfy); direct shear As = 2Avf/3 + An,
  Avf = Vu/(φ fy μe), An = Nu/(φfy), Ah = 0.5(As − An); hanger Ash = Vu/(φfy); extended-end diagonal tension
  Av = [Vu/φ − 2λ√f'c bn d]/(2fy), φVn = φ[(Av + Ah) fy + 2λ√f'c bn d] (≤ φ5λ√f'c bn d for thin webs);
  development of As (straight) and Ah / Ash (hooked); utilizations of the provided bars.
- **Eriksson's rules found by probing** (not obvious from the Handbook): Vu = largest factored reaction ÷ 2 for
  every tee (single, double and multi-stem alike), whole reaction for inverted tees, L beams, spandrels;
  Nu = Nu/Vu × the largest factored *dead* reaction (not × Vu); φ = 0.75 fixed; fy = rebar yield;
  h = precast height − dap height (− flange when the deck is held back), d = h − 0.5 in − db/2;
  bn = mean web width between the dap and the underside of the flange; μe uses (web height − dap height),
  λ on top of μ = 1.4λ, cap 3.4 (μ/λ ≥ 1.4) / 2.9 (≤ 1.0) / linear 3.4 − (1.4 − μ/λ)·5/24 between;
  shear span a = eccentricity + Ash cover + db/2 (the dap length is not used); "auto design" keeps fixed
  default bars (As 1 #5, Ash 1 #7, Av 1 #5, Ah 2 #4 × 2 legs) and puts the *required* Av and Ah in φVn;
  As development = lesser of ACI 25.4.2.3 simplified and 25.4.2.4 general (ψt = 1.3, cb = 0.5 + db/2, Ktr = 0),
  ≥ 12 in; hooks max(0.02 fy db/(λ√f'c), 8db, 6 in). Thin-webbed members also lose the member's own shear
  capacity (Vc = Vs = 0, Vs required = Vu/φ) from the end over dap length + 2h — dt_solver does the same.
- Without "modify concrete extents" Eriksson's member analysis is unchanged by daps. **Known difference:** with
  it, Eriksson removes the recess (section, strands, self weight) from the whole member analysis near the daps
  (φMn → 0 there, flexure utilization 99); dt_solver applies the lower self weight to the dap reactions only
  (dap results match) and warns. Verified cases: `DT 50ft dapped`, `… one end ecc`, `… deck held back`,
  `… modified`, `T-Inverted T dapped`, `T-L Beam dapped`, `T-Spandrel dapped` (`verification\cases_dap.py`,
  `extract_dap.py`, `check_dap.py`): every dap quantity matches to 0.01 %, utilizations to Eriksson's rounding.

## Verification against Eriksson Beam

`verification\` holds the cases (`cases\*.ebf`, 37 of them), Eriksson's own results extracted from its engine at
every analysis point (`reference\*.json`, `reference\*.geometry.json`) and the tools:
- `make_cases.py` (JSON edits of the demo file) and `make_api_cases.py` (edits through Eriksson's own object
  model with the 32-bit `.venv32`, saved by Eriksson: draping, rebar, mesh, stirrups, point moments, cantilevers,
  pattern live load, wind, handling, manual losses, other stem counts, untopped ledger beams, 2 ft hollow core);
- `extract_reference.py`, `extract_geometry.py` (run Eriksson on a case and save its results);
- `verify_all.py` -> `results.md`, `compare.py` (one case point by point), `check_geometry.py`, `roundtrip.py`.

Cases: 9 straight-strand double tees; Eriksson's 5 built-in templates (inverted tee, L beam, spandrel, hollow
core, stadium riser); harped 1- and 2-point drapes; rebar (two spans) and mesh; inverted tee / L beam with top
release steel and untopped; stirrup zones; point loads; applied moments; an 8 ft cantilever with and without
pattern live load; wind pressure + suction; transportation and erection stages; 0.6 in strands; lightweight
concrete; 0.75 pull; manual losses; 3-stem and single tee; 2 ft hollow core.

- Section properties, composite properties, shear sections and strand positions: exact for every case checked.
- Harped strands: stresses, losses, camber, φMn, Vcw with Vp and φVn exact.
- Rebar / mesh: transformed stresses, φMn (bars in strain compatibility, development-limited area, φ from the
  strands), shear d from the tension steel, release As required (≤ 0.25 %) and provided (exact).
- Stirrup zones: Vs and φVn exact at every point. Point moments, pattern live load: exact.
- Cantilever: hogging φMn, Vu, live and total deflection at the tip match.

Known differences (small, conservative or Eriksson-specific), each tagged KNOWN in `verify_all.py`:
1. Relaxation before the in-place stage (transfer, construction): Magura's intrinsic relaxation; Eriksson's
   time function differs (≈0.1–0.3 % on prestress force).
2. Live deflection of partly cracked Class T/C members (D7). Eriksson's cracked fraction is PCI's 1 − Mcr/Ma at
   midspan (reproduced exactly), but neither the Branson Ie nor the PCI bilinear rule with the cracked Icr
   reproduces its deflection. dt_solver keeps the no-tension strain-compatibility analysis: equal for heavily
   cracked tees (60 ft DT −2.84 vs −2.84 in), conservative when cracking is slight (55 ft DT −0.85 vs −0.57 in),
   and 21 % low on a 3-strand 2 ft hollow core that fails its Class C Δfps limit anyway.
3. Mixed strand pulls (spandrel with 0.11 "dummy" strands): relaxation per strand at its own pull by default;
   `losses.relaxation_pull = "average"` reproduces Eriksson's midspan losses.
4. Composite compression block with a haunch and a weaker topping (inverted tee / L beam, D8): φMn 0.3–1.4 %
   above Eriksson; the debonded-strand development zone near x/L 0.15 differs by up to 5 %.
5. Hogging zone at an interior support: Eriksson's shear d there is h + tension-steel depth (47.9 in on a 32 in
   tee); dt_solver uses max(d, 0.8h), so φVn is lower (conservative). Eriksson's hogging cracking moment is not
   reproduced; dt_solver uses first cracking at the top of the composite section.
6. Bar development: ACI 25.4.2.3 with (cb + Ktr)/db = 2.5, ψt = 1.3, ψs = 0.8 reproduces Eriksson for stem and
   ledger bars; for flange bars Eriksson's length is about 4 % longer (development zone only).
7. Kcr for lightweight concrete: Eriksson keeps 2.0 (its lightweight case matches with 2.0), so dt_solver does
   too; PCI's 1.6 for sand-lightweight is not applied.

Input checks and defaults:
- `validate.py` rejects impossible input with a one-line message (strands, drape points or bars outside the
  concrete, stems off the flange, bearings/lifts beyond the member, f'ci ≤ 0 or > f'c, non-numeric values,
  unknown JSON keys, load cases with no combination — a warning for Eriksson files, which ignore such loads).
- Pass/fail covers every stage (release with bonded reinforcement, stripping, handling, construction), 1.2Mcr ≤
  φMn, the shear section limit, provided stirrups and Av,min, service class/Δfps, compression and deflections.
- JSON defaults use ACI 318-14 release limits and ASCE 7-16 combinations including snow. Eriksson files keep
  their own limits; a warning is printed when they exceed ACI.
- `.ebf` import refuses dapped ends only; it warns about horizontal point moments, lateral loads, mesh used for
  Av, stirrups in "Av required" mode, shoring, varying topping and ledge design.

Eriksson behaviours reproduced deliberately: roof loads are live load when "treat roof loads as live" is on,
otherwise a sustained case R; shear is also checked inside the critical section; the summary tension is the
largest tension at any fibre; the summary shear is the largest positive Vu; the in-place camber multiplier is
applied to the camber from fpj − ES − RE (manual losses: half the final loss); a double-tee strand group fills
the first and last stems only; hollow-core results are reported per foot in Eriksson (dt_solver keeps whole-slab
values; `per_foot` converts).
