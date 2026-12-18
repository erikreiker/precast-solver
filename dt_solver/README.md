# dt_solver — precast prestressed member solver (double tees and Eriksson Beam's other sections)

An independent analysis and design-check program for pretensioned precast members (ACI 318-14,
PCI Design Handbook 7th ed.), written from the code provisions and checked point by point against
Eriksson Beam v5.3 (the installed demo) on 37 cases covering every Eriksson section type and feature
(harped strands, rebar and mesh, stirrups, point loads and moments, cantilevers, pattern live load,
wind, handling stages, manual losses, lightweight concrete). Pure Python, no dependencies; it does
**not** need Eriksson Beam to run.

## GUI

Double-click `Start GUI.bat` in the project folder (or `python -m dt_solver gui`): it opens in the browser at
http://127.0.0.1:8765/ (nothing is sent anywhere: the server only listens on 127.0.0.1).

- **Launcher** (`/`): one card per product -- double tee, T-girder (inverted tee), L-girder (L beam), spandrel,
  then hollow core, stadium riser and custom polygon -- to start a new design; open an Eriksson `.ebf` or a saved
  `.json` (the product is detected from the section type); recent designs (kept in the browser).
- **Product app** (`/app/<product>`): numbered input steps on the left (errors / warnings shown per step), the
  step's inputs in one column (labels above the fields, units in the field, help text, advanced options under
  "More options"), and the live cross-section, member elevation (supports, lift points, strand profile and
  debonding, bars, stirrups, loads, daps) and section properties on the right. Inputs are checked as you type
  (`validate.py` plus the product's own checks). Design checks from `dt_solver\checks` (dapped ends, bearing, ...)
  appear as their own steps when they apply to the product. Ledge reinforcement design (hanger, ledge flexure,
  punching) is not part of the program; ledge loads are used for girder flexure, shear and torsion.
- **Results**: PASS / FAIL with the governing check and its utilization, the product's key results (e.g. camber
  for double tees, torsion for L-girders), every check sorted by utilization with a bar, then charts along the
  member, stages, each design check's details, the report, a load table and messages. Save .json, Export report.
- Forms come from `dt_solver\products` (`/api/product/<key>`), so scripts can use the same schema; see
  `products\__init__.py` for the Python API (`products.get("double_tee").new(span_ft=60, ...)`) and
  `python -m dt_solver products | new <product> -o design.json`.

## Use

```bash
python -m dt_solver analyze  "samples\DT 50ft demo.json" --csv points.csv --json summary.json
python -m dt_solver analyze  "samples\Inverted T 50ft.json"
python -m dt_solver analyze  "some Eriksson file.ebf"          # reads Eriksson Beam inputs directly
python -m dt_solver loadtable "samples\DT 50ft demo.json" --spans 40:64:4 [--sdl 120] [--class-u] [--csv t.csv]
python -m dt_solver verify                                      # re-check against the Eriksson references
python -m dt_solver products                                    # list the products
python -m dt_solver new double_tee --set span_ft=60 --set live_psf=50 -o design.json
```

`Double tee - drop .json or .ebf here.bat` in the project folder runs `analyze` on dropped files.
Input format: `json_input.py` docstring, `samples\*.json` (ft, in, psi, plf/psf).

## Section types

| Type (`section.type`) | Shape class | Eriksson equivalent | Notes |
|---|---|---|---|
| double tee / single tee | `DoubleTeeShape` | TBeamSection | any stem count, tapered stems |
| inverted tee, l beam | `LedgerShape` | InvertedTSection | ledges, topping on a haunch; Eriksson's StemHeight is above the thinner ledge, its stem centred at W/2 + StemEccentricity (item 31) |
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
| Mild steel | Rebar groups and mesh wires: transformed section, strain-compatibility flexure (developed per ACI 25.4.2.3 / hooks / heads / mechanical devices), cracked analysis, release tension steel |
| Losses | PCI Design Handbook (Zia et al.) at every point; per-strand pull (mixed pulls); manual losses (Eriksson's split); transfer length lt = fse·db/3000 from each stage's midspan fse, iterated where midspan lies inside a debonded strand's transfer length (`criteria.lt_iteration`, item 34; Eriksson's: per strand, at the centre of its bonded length when its debonding is unequal) |
| Stages | Transfer and stripping (lift points), optional transportation/erection, construction, in-place |
| Release tension | Beyond the limit: bonded reinforcement As = T / (0.6 fy ≤ 30 ksi, as Eriksson — probed at fy 40/60/75 ksi) from the uncracked tension block (ACI 24.5.3.2.1), developed bars credited |
| Service | Fibre stresses for every combination, total & sustained compression of the precast and of a composite topping (its own f'c, item 26), the topping's tension under a hogging moment (item 33), Class U/T/C |
| Cracked section | Staged strain-compatibility fibre analysis (strands and bars, no concrete tension): cracked transformed Icr per point, Δfps (36 ksi Class C limit) |
| Flexure | Strain compatibility, PCI strand curve (or Eriksson's, item 19), development (ACI 25.4.8; a strand debonded at one end only, and the strand development multiplier on lt: criteria.debond_dev_ends / strand_dev_scope, item 41) and φ (21.2.3, with the 21.2.2 transition zone); steel inside the compression zone (Eriksson's displaced-concrete rule as an option, item 19); biaxial for unsymmetric members; hogging capacity over interior supports / overhangs; 1.2Mcr |
| Shear | Vci / Vcw + Vp (ACI 22.5.8.3), d = max(0.8h, tension-steel depth), provided stirrup zones (Vs, Av,min) or Av required |
| Torsion | From load eccentricities, every Eriksson TorsionMethod: PCI Zia-Hsu (Tc, Vc reduction, At/s, Aℓ with 400x/fy term, φTn,max / φVn,max; Tc = Vc = 0 when Tu > φTn,max — kept for .ebf imports, `torsion_over_tnmax`, as Eriksson — or Σx²y = 0), ACI 318-14 22.7 (θ = 37.5° prestressed, Aℓ ≥ 5√f'c Acp/fy − …, Tth, cross-section limit) and PCI slender spandrel (inner-face Asv/s and Aℓ, end/transition regions, tieback location/spacing); Σx²y user-defined or calculated (the larger of the two rectangle partitions of a ledger beam or spandrel, item 32) |
| Horizontal shear | Check row (ties required with Av in²/ft, fail beyond φVnh,max); vuh = Vu/(bv·d) (total or composite-load demand), ACI 16.4 limits 80 / 260λ / 500 psi (λ on all three for .ebf imports, item 14) with Av,min and shear friction (μ = 1.0 rough / 0.6 smooth, optional μe), φVnh,max; PCI method Fh = min(0.85 f'c A_topping, Aps fps) over lvh |
| Crack control | Δfps from the staged no-tension analysis; Class C with Δfps > 20 ksi → bonded-reinforcement spacing limit (ACI 24.3.2, 2/3 for strands only); Eriksson's bars, cc and negative values for .ebf imports (items 8, 30) |
| Loads | Line and point loads by case with eccentricity, applied point moments, cantilevers, pattern live load (span / overhangs, and one-side eccentric live load for ledge torsion) |
| Deflection | Release / erection / long-term camber with PCI multipliers, live and total along the whole member (cantilever tips longer than the depth: 2 × overhang / n; bearing stubs: span / n; downward only). Cracked members (Class T/C): PCI bilinear — cracked fraction f = max (Ma − Mcr)/Ml, Δ = (1 − f)·Δ(Ml/EcI) + f·Δ(Ml/EcIcr); `criteria.live_defl_cracked` "pci" (default) = one Icr, the cracked transformed section at the point of maximum moment, over the whole member; "bilinear" (.ebf imports, Eriksson) = Icr(x) at every point; "fibre" = staged no-tension curvatures. Messages flag a top cracked in a hogging zone (`criteria.hogging_defl_icr` "uncracked" (default) = the uncracked section there; "eriksson" (.ebf imports) = Eriksson's top-cracked section at the member's cracked fraction, item 17) and a bottom cracked under sustained load alone (dead-load deflection stays uncracked). `criteria.live_defl_cases` "all" (default) = every transient load in the live check, "L" (.ebf imports) = floor live load only; `total_defl_dead` "full" (default) / "combination" (.ebf imports); `deflection_integration` "exact" (default) / "stations" (.ebf imports: the analysis points, trapezoid rule); `camber_lt` "camber" (default) / "final" (.ebf imports: the in-place camber with the in-place transfer length) - Known differences, items 18 and 22 |
| Analysis points | `extra_points_in` (in from the left end) added to every stage's stations, rows flagged `user_point` |
| Load combinations | Read from the .ebf with their include flags; wind combinations are also run with suction, seismic ones with the seismic load reversed (Known differences, item 22) |
| Load tables | Allowable uniform live load vs span with the controlling check |

Not modelled: ledge hanger / punching design — ledge loads only produce the torsion check; bearing design; vibration; riser barriers; lateral (horizontal)
bending. Shoring is stored in some .ebf files but not used by Eriksson Beam v5.3 either (unshored). A topping
whose start / end thickness differs from its mid thickness is analysed with the mid thickness throughout
(warned); Eriksson takes the local thickness (item 25).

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
  λ here is the precast's λ *field* (UserDefinedLambda when its method is user defined, else
  CalculatedLambda), not the member's in-place λ of item 23, and it enters μe once: Eriksson's μ stays 1.4
  whatever λ (`Options.lam`, written by the .ebf reader when it differs from the member's λ); the development
  lengths of As, Ah and Ash take λ = 0.75 whenever that λ is below 1 (ACI 25.4.2.4; probed on the dapped
  inverted tee and the 50 ft double tee with sand-lightweight calculated 0.85, all-lightweight calculated 1.0,
  user 0.7 and a normalweight member with user 0.6: 62 / 62 values exact on all 8);
  shear span a = eccentricity + Ash cover + db/2 (the dap length is not used); "auto design" keeps fixed
  default bars (As 1 #5, Ash 1 #7, Av 1 #5, Ah 2 #4 × 2 legs) and puts the *required* Av and Ah in φVn;
  As development = lesser of ACI 25.4.2.3 simplified and 25.4.2.4 general (ψt = 1.3, cb = 0.5 + db/2, Ktr = 0),
  ≥ 12 in; hooks max(0.02 fy db/(λ√f'c), 8db, 6 in). Thin-webbed members also lose the member's own shear
  capacity (Vc = Vs = 0, Vs required = Vu/φ) from the end over dap length + 2h — dt_solver does the same.
- **Two modes.** `.ebf` input sets `eriksson: true` (all the rules above, exact parity). JSON / GUI input defaults
  to the design mode (`eriksson: false`): webs = the real stem count (a single tee carries its whole reaction),
  shear span a = load eccentricity if given, else the geometric reaction-to-hanger distance (dap length − support
  distance from the end + Ash cover + db/2), μe ≥ μ, φVn from the *provided* Av and Ah (`design: "provided"`).
  Both modes add rows marked "(dt_solver check, not in Eriksson)": the direct-shear limit
  Vu ≤ φ·min(0.2f'c, 480 + 0.08f'c, 1600)·bn·h (ACI 318-14 Table 22.9.4.4, normalweight monolithic;
  min(0.2f'c, 800) for lightweight) and a/d ≤ 1; development lengths are also given for the provided bar sizes
  (Eriksson's assumed-diameter values kept alongside). Warnings: a = 0 or shorter than the reaction-to-hanger
  distance, support not under the nib, auto design with Ah < Av, single tee designed for half the reaction (.ebf).
  Invalid geometry (dap height ≤ 0 or reaching the flange / leaving no nib depth, length ≤ 0 or > L/2) raises a
  ValueError; uplift at a dap is reported as "not designed for it"; sections the dap does not apply to are skipped
  with a warning. Tests: `python verification\test_dap.py`.
- Without "modify concrete extents" Eriksson's member analysis is unchanged by daps. **Known difference:** with
  it, Eriksson removes the recess (section, strands, self weight) from the whole member analysis near the daps
  (φMn → 0 there, flexure utilization 99); dt_solver applies the lower self weight to the dap reactions only
  (dap results match) and warns. Verified cases: `DT 50ft dapped`, `… one end ecc`, `… deck held back`,
  `… modified`, `T-Inverted T dapped`, `T-L Beam dapped`, `T-Spandrel dapped` (`verification\cases_dap.py`,
  `extract_dap.py`, `check_dap.py`): every dap quantity matches to 0.01 %. Eriksson's displayed utilizations
  (`Results.*Utilization`) are its own required / provided ratios rounded to 0.01 (on all 7 cases
  round(`Reinforcement.<bar>.AsReq` / `AsProv`, 2) and round(`Vu` / `PhiVn`, 2) are the values shown; As: the
  governing of `As_Flexure` and `As_Shear`), so `check_dap.py` compares dt_solver's utilizations with those
  unrounded ratios: within 0.0002 % (the 0.1–0.54 % seen before was the display rounding).

## Bearing design

`dt_solver\checks\bearing.py` (JSON `"extras": {"bearing": {...}}`, read from `StructuralModel.Bearing` of every
.ebf) checks the bearing at both supports for every included strength combination, per bearing point, to the PCI
Design Handbook bearing-on-concrete / end-region provisions (8th ed. 5.3, unchanged from the 7th; Eriksson's
code class is `PciDesignHandbook_7th.BearingChecks`), as Eriksson Beam v5.3 reports it in
`Results.InPlace.Bearing.LeftBearing / RightBearing`:

- **Inputs**: bearing length and width at each end, bearing points per end (Eriksson: 2 for a double tee),
  friction coefficient μ, Nu/Vu, A1/A2, Cr override, concrete type (λ), fy; advanced: horizontal crack length
  ld (21 in), μe cap (3.4), φ bearing (0.65), φ shear friction (0.75).
- **Computed**: Vu = factored reaction ÷ bearing points; VuSus = its dead part (dead cases, plus roof when roof
  is not live); Nu = (Nu/Vu)·VuSus; A1 = length × width, A2 = A1 ÷ (A1/A2);
  Cr = (s·w/200)^(Nu/Vu); φBn = 0.65·0.85 f'c Cr A1 √(A2/A1); reinforcement required when Vu > φBn;
  confinement steel required when Vu > 2·0.65·0.85 f'c A1; Avf = Vu/(φ fy μe), An = Nu/(φ fy), As = Avf + An,
  Ash = As/μe (= As fy/(μe fys)); μe = φ·1000 λ Acr μ / Vu ≤ 3.4 with Acr = b·h (full depth incl. haunch and
  topping); Acr for the horizontal crack = b·ld (reported); Vs = unfactored service reaction (reported): the
  dead cases always, the other cases when the combination's factor is non-zero, with its sign (a −E
  combination subtracts the seismic reaction); options (.ebf imports; JSON defaults off): `vs_roof_always` adds
  the roof reaction to every combination's Vs, `vs_as_loaded` takes the other cases as loaded whatever the
  sign of their factor, the seismic reaction reversed only in the −E twins the import adds.
- **Eriksson's rules found by probing** (not obvious from the Handbook): Eriksson's s·w in Cr = min(lb²/2, 9 in²)
  (lb = bearing length; the bearing width does not enter; Cr = 1 when Nu = 0); √(A2/A1) is not capped at 2;
  φ = 0.65 / 0.75 fixed (not the member's resistance factors); μe cap 3.4 whatever μ (unlike the dap); λ from the
  precast concrete type (normal 1.0, sand-lightweight 0.85, all-lightweight 0.75; a user-defined λ is ignored);
  fy = rebar yield; ld = 21 in fixed; b = section width at 1 % of the depth above the bottom, except tees:
  (n − 1)(s/2 + bw) for n stems at spacing s (bw = one stem's width there), bw/2 for a single stem; Eriksson's
  "Utilization" field holds −φBn/Vu when no reinforcement is needed and As = Avf + An (in²) when it is
  (dt_solver reports Vu/φBn plus that value); Vs counts the dead cases even when a combination has no dead factor,
  and the roof reaction in every combination whatever its factor and whether roof is treated as live
  (`vs_roof_always`; r4 discovery cases "T-Inverted T R4 C6 ..." / "C8 ...": 1.4D's Vs was 10.1 % / 7.7 % low
  without the roof; probe with ledge roof and seismic loads and the seismic combinations on: roof in 1.4D and
  0.9D ± 1.0E, the seismic reaction subtracted in the −E twins - all exact). A negative factor the user gives a
  combination does not change the sign (`vs_as_loaded`): r4 holdouts on a spandrel (one ledge, unequal end
  reactions, upward seismic load) with 0.9D − 1.0W, 1.2D − 0.5L + 0.5R, 1.2D + 1.0L − 1.6R and 0.9D − 1.0E:
  Eriksson's Vs adds the wind, live, roof and seismic reactions as loaded in those combinations and reverses the
  seismic reaction only in the −E twins (an upward seismic load: D + R + |E| there) - exact; with the factor's
  sign Vs was up to 108 % off (L), 17.6 % (W), 22 % (E). Exact on an L beam and a double tee (2 stems) with roof
  and seismic loads too. With a dap and "modify concrete
  extents" the dap concrete leaves the self weight and the crack planes are taken on the nib (h − dap height).
- **Verified**: every quantity of every combination at both ends of all cases (`verification\extract_bearing.py`,
  `check_bearing.py`) plus `DT 50ft bearing pads`, `T-Inverted T bearing`, `T-L Beam bearing`,
  `T-Spandrel bearing` (`verification\cases_bearing.py`: small pads, Cr below its cap, reinforcement and
  confinement required, μe below its cap, offset supports, Nu/Vu, A1/A2, Cr override) and `T-Inverted T bearing
  roof seismic` (`make_api_cases.py`: Vs with roof and ±E).

## Verification against Eriksson Beam

`verification\` holds the cases (`cases\*.ebf`, 97 of them), Eriksson's own results extracted from its engine at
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
concrete; 0.75 pull; manual losses; 3-stem and single tee; 2 ft hollow core; inverted tees and an L beam
cracked by their dead load or from a hogging dead-load state (item 17). From the round-2 discovery
(items 27–29): "T-Inverted T D4 50ft overhang bars pattern" (72 in overhang with top bars, pattern live load,
Class T from the top fibre), "T-Inverted T D5 40ft dapped bars cracked" (dapped, bottom bars, stirrup zones
reaching 12 in past their ends and doubled where a symmetric zone meets its mirror) and "T-L Beam D8 48ft
untopped pattern handling" (eccentric live load on one side with centric live load: one pattern variant).

- Section properties, composite properties, shear sections and strand positions: exact for every case checked.
- Harped strands: stresses, losses, camber, φMn, Vcw with Vp and φVn exact.
- Rebar / mesh: transformed stresses, φMn (bars in strain compatibility, development-limited area, φ from the
  strands), shear d from the tension steel, release As required and provided (exact; item 1).
- Stirrup zones: Vs and φVn exact at every point. Point moments, pattern live load: exact.
- Stem mesh with "use for Av" (Eriksson 'Av provided' mode): cross wires counted as Av/s = Σ wire area /
  cross-wire spacing over the mesh length, φVn exact. Credited only when the sheet runs from about the strand
  level to within d/4 of the compression face with cross wires at ≤ min(0.75h, 24 in) (ACI 25.7.1.4/25.7.1.5,
  9.7.6.2.2; otherwise a warning), with the mesh fy capped at 80 ksi (ACI 20.2.2.4); in 'Av required' mode Eriksson ignores both stirrups and
  mesh, as dt_solver does (warned). Mesh line wires develop over two cross wires, ld = max(ACI, 2 s, 8 in)
  (Eriksson, s = 4 / 5 / 6 / 8 in → 8 / 10 / 12 / 16 in; φMn exact). Horizontal point moments: Eriksson's
  results are identical with and without them unless lateral loads are included (not modelled; warned).
- Cantilever: hogging φMn, Vu, live and total deflection at the tip match.

Known differences (small, conservative or Eriksson-specific), each tagged KNOWN in `verify_all.py`:
1. (Resolved for .ebf imports) Relaxation before the in-place stage (release, stripping, transportation,
   erection, construction). Found from Eriksson's per-point losses: at every stage its RE is exactly linear in
   that stage's ES along the member (residual 0 over ~105 points per case), which rules out any Magura form
   (quadratic in fsi = fpj − ES). Eriksson takes the PCI (Zia et al.) relaxation with the losses of the stage
   and scales it by the log of the age:
   RE(t) = C·[Kre − J·(SH + CRt + ES)]·log10(t)/5, t in hours (time at stripping for release, stripping,
   transportation and erection; time at loading for construction), SH the final shrinkage, ES the stage's,
   CRt = Kcr·Eps·fcir/E with fcir the stage's (no superimposed dead load) and E = Eci at release and handling,
   Ec at construction. log10(t)/5 is negative below 1 h (Eriksson then reports a negative RE, reproduced) and
   reaches 1 at 10^5 h; from 10^5 h on the stage takes the whole relaxation and Eriksson reports its CRt and SH
   too (99 984 h: CR = SH = 0, RE × 0.99999; 100 000 h and 120 000 h: CR, SH in, RE × 1). Kre = 5000,
   J = 0.04 and the low-relaxation C whatever the strand type (stress relieved in LossParameters or in
   StrandSteel: results identical to low relaxation) and grade (250 ksi: in-place RE 3315 psi from 5000 / 0.04,
   not PCI's 4630 / 0.037). Transportation and erection take ES from the stage's own self weight on its lift
   points (no dynamic multiplier) and the release-time RE above. With `relaxation_pull = "average"` (item 3) C
   is taken at the transfer-weighted mean pull at x. The .ebf import sets `losses.early_relaxation =
   "eriksson"`, `losses.relaxation_constants = "eriksson"`, `losses.handling_losses = "release"`; JSON / GUI
   defaults are "magura" (intrinsic relaxation fsi·log10(t)/45·(fsi/fpy − 0.55), fsi = fpj − ES, as before),
   "pci" (PCI table by strand type and grade) and "construction" (handling stages carry the construction-stage
   losses). Checked on every case (RE ≤ 1e-7 of fpj, was 0.18–0.44 %; ES, CR, SH and the stresses of every
   stage before in place exact, hollow core ≤ 0.05 %; transfer stresses were 0.10–0.33 % off, release As
   required 0.11–0.29 %, now ≤ 0.005 % and 1e-7) and on probes built through Eriksson's API: inverted tee with
   release at 0.5, 0.72, 1.0 and 24 h, loading at 200, 1000, 3000, 4166, 4166.67, 4200 and 5000 days, pull 0.5
   and 0.8, fpu 250 ksi, stress-relieved strand (either field); L beam at 5000 days and with handling stages and
   a 24 h release; spandrel (mixed pulls) with a 24 h release, 200 days and handling stages — every RE, ES, CR,
   SH and stage stress exact. `verify_all.py` checks every point of every stage before in place: ES / CR / SH
   and RE within 0.05 % / 0.01 % of fpj, compression and tension within 0.1 % ("transfer..construction
   stresses"); in place ES / CR / SH / RE within 0.05 % (seen ≈ 2 psi).
2. (Resolved) Live deflection of partly cracked Class T/C members (D7). Found from Eriksson's per-point result
   objects (`ACI318_2014.GetACI318Parameters(point)`: `SectionProperties.CompositeCracked`,
   `Cracking.CrackingMoment`, `Service.Deflections.*.percentCracked`): Eriksson uses the PCI bilinear rule
   with a cracked I that varies along the member,
   Δlive = (1 − f)·Δ(Ml / Ec I) + f·Δ(Ml / Ec Icr(x)), f = max over the points of (Ma − Mcr)/Ml (0..1, its
   `percentCracked`; Ma the combination's total moment, Mcr the total moment cracking the bottom fibre at
   7.5√f'c - with the prestress's lateral bending at the bottom corner where its force is off the section's
   vertical centroidal axis, L beams, eccentric inverted tees and spandrels, item 18; on an inverted tee / L
   beam whose dead-load state is hogging, from the ledge top, and from zero stress where the prestress and
   the non-composite dead load alone crack - strands above the centroid, a member its Dnc cracks: item 17's
   stage rule; the max over Eriksson's in-place analysis points), both
   deflections integrated along the member. Icr(x) (`CompositeCracked.Izz`) is the transformed
   I (about its own centroid) of the concrete in compression plus the steel (n·A; (n − 1)·A where the
   concrete around it is in compression) of the cracked section under the combination's total moment,
   wherever that section has tension at the bottom (Eriksson's: never below 5 % of the uncracked transformed
   I, item 17); the uncracked transformed I elsewhere. For .ebf imports
   the cracked section is Eriksson's own analysis (item 17: exact up to its moment's round-off), otherwise item 8's
   staged no-tension state. With Eriksson's own Icr(x) the rule reproduces all 30 cracked combinations checked
   to 4 digits (DT, 3-stem tee, hollow core, inverted tee topped / untopped, bars); with dt_solver's (item 17)
   every case's live deflection is within 0.03 % (was 0.1–1.7 % with item 8's staged Icr, which is 2–5 % off
   where cracking is light). This Icr(x) rule is `criteria.live_defl_cracked = "bilinear"`, set by the .ebf import. The JSON /
   GUI default is `"pci"`: the PCI Design Handbook bilinear with one Icr - the cracked section's at the point of
   maximum moment - over the whole member (more conservative: DT 55 ft −0.711 in vs −0.570, DT 60 ft −3.25 vs
   −2.84, inverted tee −0.398 vs −0.336). The old no-tension curvature method stays available as `"fibre"`
   (conservative for lightly cracked tees, 21 % low on the 2 ft hollow core). Not covered by any mode (messages
   only): a top cracked in a hogging zone (.ebf imports take Eriksson's top-cracked section there at the
   member's cracked fraction, `hogging_defl_icr`, item 17), and - for JSON / GUI models - a bottom cracked under sustained load
   alone (the dead / long-term deflection then uses the uncracked section; .ebf imports take Eriksson's
   stage-wise cracked dead-load deflection, item 17).
3. (Resolved for .ebf imports) Mixed strand pulls (spandrel with 0.11 "dummy" strands). Found from the
   strength internals (`Strength.Flexure.Ap` = Σ A·f_dev/fpu, `Fps`, `PrestressDepth`) and the per-point
   losses: Eriksson (a) takes relaxation at the mean pull of the strands at x, weighted by area × transferred
   fraction (so RE falls inside the transfer zone, where the short-lt dummy strands weigh more; C = r/4.25 below
   r = 0.54), and (b) splits the loss in proportion to the jacking stress, fse_i = fpj_i (1 − TL / fpj_mean(x)) -
   the same total force as an absolute loss outside the transfer zone, but the dummy strands carry ~27 ksi instead of ~17 ksi, so their
   lt (fse·db/3000) and development ramp change. The .ebf import sets `losses.relaxation_pull = "average"` and
   `criteria.mixed_pull_fse = "proportional"`: spandrel φMn along the member within 0.18 % (was 3.67 % near the
   ends; 0.003 % with item 19), prestress force, losses, transfer / in-place stresses exact (all former KNOWN rows ok). JSON / GUI
   models keep per-strand relaxation and absolute losses (lower force; physically the losses are strains, so
   the dummy strands lose the same psi; item 12).
   (c) The prestress of the deflections - the in-place camber the long-time multiplier scales (fpj − ES − RE,
   item 22 (a)) and the camber of the handling stages - takes the same loss, but as a fraction of the mean
   jacking stress of the strands present at x (past their debond point, the debond point itself included),
   weighted by area alone: fse_i = fpj_i (1 − TL / fpj_present(x)). Stresses, losses and strength keep (b)'s
   transferred mean. The two differ only where strands of different pulls are part-way through their transfer
   lengths: at the ends (a 0.15 or 0.55 strand transfers over a shorter lt than a 0.70 one, so the transferred
   mean is lower there) and over the doubled lt of debonded strands. Found from the curvature backed out of
   Eriksson's per-point camber rotations (`AllCases[0].thetaZ`, item 22 (b)'s trapezoid): with the transferred
   mean the transfer-zone curvature was up to 0.38 % low (0.09 % on the L beams), the camber 0.007 – 0.017 %
   low, and the total deflection 0.13 – 1.43 % off (0.01 in floor) where it is near zero - L beams "HO1 LB
   mixed 660" / "HO1b LB mixed only 660" (bottom row 0.55, the rest 0.70), inverted tees "HO IT setback 60
   corner pull 0.10" and "HO IT untopped top strands 0.15" (corpus). The loss fraction backed out at every
   point, a = 1 − (1 − a_dt)·κ_Eriksson / κ_dt, is (ES + RE) / fpj_present to the printed 0.01 psi, transfer
   and debond zones included (the transferred mean: up to 16 % off). Confirmed on new probes that separate
   the candidates (worst curvature difference relative to the largest; area-weighted present mean / count-
   weighted / transferred mean): the L beam with its 0.55 row of 0.5 in strands 4e-10 / 1.2e-3 / 6e-4, its
   0.55 strands debonded 120 in 5e-10 / - / 1.2e-3, its bottom row at 0.30 4e-10 / - / 2.9e-3, the topped
   inverted tee with its top strands at 0.15 4e-10 / - / 1.2e-3, the spandrel with its stem strands at 0.40
   3e-9 / - / 9e-4. The construction stage's camber follows it too (curvature and Eriksson's PS deflection
   then within 1e-8; the release stage's curvature within 1e-12 - its deflection, not compared, differs by
   Eriksson's handling-stage stations). Part of `criteria.mixed_pull_fse = "proportional"` (.ebf imports; the
   absolute default has no mean: every strand loses the same psi). Verification cases "T-L Beam bottom row
   0.5in pull 0.55" (L beam above, the 0.5 in strands; total deflection 1.06 % off with the transferred mean,
   0.018 % now) and "T-Inverted T untopped top strands 0.15" (0.157 % → 0.0007 %). Strands debonded at one end
   only (probe "MP LB debond start equal": P 0.03 %, φMn 7.8 % off) were another mechanism, equal pulls too:
   their force follows item 34's lt from the station nearest the centre of each strand's own bonded length
   (now within 1e-9), their φMn item 41's development from the bonded end (7e-5). With the proportional split
   the loss ratio reported is TL over fpu times the transferred mean at the point (item 41 (c)).
   (d) Manual losses with mixed pulls (same option, .ebf imports): (b)'s proportional split does not apply -
   every strand loses the manual percentage m of its own jacking stress, fse_i = fpj_i (1 − m), for the
   stresses, losses, force and strength of every stage. The loss Eriksson reports (ES / CR / SH / RE in psi, the
   40 / 25 / 25 / 10 split; the cracked analysis's creep strain, item 17, follows its CR) is m times the
   count-weighted mean jacking stress of the strands present at x (each strand once whatever its area, the
   debond point included), and its ratio is m. The deflections' prestress is (c)'s fpj_i (1 − TL / fpj_present(x))
   with that TL - so with strands of different areas it is not fpj_i (1 − m), even at mid-span. Found on the
   holdout "HO MPC girder manual losses" (girder template, manual 10 % / 12 %, bottom row of 0.5 in strands at
   0.55 with four of them debonded 60 in, the top pair at 0.20): with (b)'s mean on the manual loss the force
   was 2.2 % low at the ends, the in-place stresses 11 %, Mcr 0.9 %, δfps 5.9 % and the total deflection 5.1 %
   off; Eriksson's reported ES is m x the count-weighted present mean to 0.01 psi at every point (x < 60 in,
   60 – 96 in and beyond: the means of 24, 28 and 32 strands), and the camber curvature backed out of
   `thetaZ` then matches to 1e-13 (the area-weighted all-strand mean: 8e-4 off at mid-span). Confirmed on
   "HO MPC spandrel manual losses" (spandrel template with its 0.11 dummy strands, 8 % / 16 %: force 12 % low
   near the ends, stresses 17.8 % off) and "HO MPC LB manual losses" (55 ft L beam, bottom row of 0.5 in
   strands at 0.50 with four of them debonded 72 in, 12 % / 20 %: torsion At/s 9.2 %, stresses 7.7 %, total
   deflection 6.3 % off): every row within 0.08 % (that total deflection 7.8e-6 in off near zero; the camber
   curvature within 1e-12). JSON / GUI models (the absolute default) already take fpj_i (1 − m) and report m
   times the area-weighted fpj. Verification case "T-girder template manual losses mixed pulls". Not covered:
   with manual losses Eriksson's construction-stage camber (not compared) is 0.95 / 0.90 of ours on "DT 50ft
   manual losses" (equal pulls; initial loss 10 %) times ours, a separate open difference.
4. (Resolved) Composite compression block (inverted tee / L beam, D8): β1 is taken for the area-weighted f'c
   over the compression depth (topping + haunch + precast), which reproduces Eriksson's c, a and φMn (≤ 0.3 %;
   ≤ 0.006 % with item 19's rules).
   Strand development follows Eriksson (`criteria.dev_area_model`, default on): the ACI 25.4.8.3 ramp to fpu
   (lt = fse·db/3000), a partly developed strand acting as area A·f_dev/fpu at its strain-compatible stress.
5. (Matched, option) Hogging zones (overhangs, interior supports, the span next to a set-back bearing):
   Eriksson's shear d there depends on the topping. On a topped member it is h + the depth of the hogging
   tension steel from the compression face (46.4 in on a 40 in inverted tee — larger than h; its DvMethod
   "TensionOnly"): it takes the depth below the top of the precast as the depth from the compression face less
   that of the precast top, which in hogging lies h on the other side of the compression face. An untopped
   member keeps max(tension depth, 0.8h) ("HeightRatio" / "TensionOnly"): probed on spandrels (40 and 30 in
   set-backs, strands moved to the top and to the bottom: d = 73.3–82.0 in = the tension depth, and 72 in =
   0.8h), an untopped L beam and inverted tee (the topped holdouts with their topping removed: 32 in where the
   topped ones give 45.6–47.2 in) and an untopped 60 ft cantilever tee (25.6 in where the topped one gives
   47.8 in). bw·d is the web area within d of the compression face — the bottom in hogging (Eriksson's BwD
   338.1 in² on the untopped cantilever tee, whose stems narrow to the bottom, against 359.7 measured from the
   top). Its Vci keeps the bottom-fibre Mcre with signed dead-load stresses. The torsion design takes
   bw·min(d − t, h) (Eriksson's torsion Bwd: 960 = 24 × 40 in² on an L beam where d − t = 44.6 in), which
   only the topped hogging d reaches: in the Zia-Hsu Ct, Tn,max and Vn,max, and in ACI's 22.7.7.1 section
   check and φTn,max (Eriksson's GeometryLimit and TuMax; holdout "HC LB ACI overhang", a topped L beam with
   ACI torsion over a 54 in overhang: TuMax 3.63 % → 5e-7 and the section ratio 1.07 % → 9e-6 off, where
   d − t was taken uncapped). `criteria.shear_d_hogging = "eriksson"` (set by the .ebf import; JSON /
   GUI default "conservative", item 12) reproduces all of it: at every overhang point with shear of
   "T-Inverted T bearing", "T-L Beam bearing", "T-Inverted T setback 20 7", "T-L Beam overhang", "DT 60ft
   cantilever" (+ pattern) and "DT 56ft bearing offset roof" d, Vci, Vcw, Vc and φVn match to ≤ 0.002 % (with
   item 9's 0.9D rule for Vci). Before the topping and bw·d rules, Vc / φVn were 25 % off
   (ratio 0.8 = 72 / 90) in the hogging stub inside a set-back spandrel bearing, with the summary Vs req'd
   0.3–0.5 % off on five spandrel holdouts, and 29 % on the untopped cantilever tee (6.4 % with the topping rule
   alone); before the Bwd cap the L-beam Zia-Hsu Aℓ was 6.5 % off next to a 54 in overhang; all now exact
   ("T-Spandrel setback pads", "T-L Beam overhang"). At the free tip of an overhang (x = 0 or L, Vu = 0)
   Eriksson reports d = h (this rule with no tension steel), dt_solver 0.8h: the Vc, Vcw and φVn reported
   there are 17.5–20 % lower than Eriksson's (conservative); Vu = 0 there, so no utilisation uses them. Eriksson
   does the same at a supported end whose round-off moment is below about −1e-4 lb-in (item 31).
   `"conservative"` keeps d = max(tension depth, 0.8h) and cracks the top fibre.
   The tension depth just past a set-back bearing, where a low-pull ledge strand sits in the hogging
   compression zone at a net compressive strain, takes item 19's strand curve (no stress there): it was
   0.06–1.2 in deep on the set-back spandrels of the r2 probes (Vc / φVn 1.43 %, vuh 0.30 %; now exact).
6. (Resolved for .ebf imports, item 20) Bar development: ACI 25.4.2.3 with (cb + Ktr)/db = 2.5, ψt = 1.3,
   ψs = 0.8 reproduces Eriksson for stem and ledger bars; for flange bars Eriksson's length was about 4 % longer
   (development zone only): it takes each bar's own cover and the concrete below it.
7. (Resolved for .ebf imports) Kcr for lightweight concrete: Eriksson applies PCI's 1.6 to sand-lightweight
   concrete (creep loss exactly 0.8 × the normalweight value) and keeps 2.0 for all-lightweight; the .ebf reader
   sets `losses.Kcr` from the concrete type (item 23). JSON input may set `criteria.losses.Kcr` (and Kes, Kcir,
   Ksh, which the JSON reader used to ignore).
8. (Resolved) Crack control Δfps (ACI 24.3.2) and the staged cracked state (Icr, item 2). For .ebf imports
   (`criteria.cracked_prestress = "eriksson"`) the analysis is Eriksson's own, item 17; the JSON / GUI default
   ("consistent") keeps the staged no-tension analysis below, first matched on 10 DT cases (four built for it:
   "DT 60ft creep", "DT 60ft rebar creep", "... h70", "DT 60ft rebar h40"):
   - stage 1 (precast, elastic): prestress Aps·min(fse, fdc), fdc = fse + n·|fc at the strand centroid under the
     prestress, the non-composite loads and the sustained composite loads (Dc, R when sustained) - the more
     cracked of the effective force and that decompression force, so never less conservative than Eriksson's;
     stage 2: the composite moment on the composite no-tension section;
   - bonded bars carry, besides their elastic share, the compression the concrete's shrinkage and creep put in
     them, (SH + CR)·Es/Eps, which relieves the concrete (both modes; it lowers the stage-1 precompression);
   - spacing: Table 24.3.2 × 2/3 with strands only, × 5/6 when developed deformed bars (not mesh) in tension
     lie in the tension-face layer (at or below the strand centroid); Eriksson applies 5/6 with any bar or
     mesh wire in the section at the point, in tension or in compression, developed or not (stem-mesh cases:
     2/3 would be 20 % off; top bars over a sagging span, item 30), so the .ebf import sets
     `criteria.crack_control_bars = "any"` (JSON default "tension_layer"); fs = Δfps, cc = cover of the steel
     nearest the tension face (Eriksson's cc: item 30); never below 0 (Eriksson's negative values: item 30).
   The staged model was within 1.2 % on the double tees but 3–54 % off on the girders and spandrels (item 17),
   which Eriksson's single-profile analysis now matches. Ruled out on the way: nonlinear concrete, topping n = 1, a uniform P reduction, the
   linear cracked formula n(M − Mdc)(c − y)/Icr, single-stage decompression variants, fdc from P and Mnc only
   (fits creep but not the DT 55 ft / point loads). Eriksson reports crack width and depth as 0 (no crack-width
   method active), so none is computed.
9. (Resolved) Shear d near the ends of inverted tees / L beams: matched through the development model of item 4;
   the L-beam Zia-Hsu Tc through Eriksson's Vci rule for 0.9D combinations: wherever Mmax = Mu − Md < 0
   Vci = 0.6λ√f'c bw d + Vd + |Vi|·Mcre / |Mmax| (Vi = Vu − Vd of either sign; with Vu − Vd ≥ 0 dt_solver used
   to leave Vci unbounded — Eriksson's value is matched within 0.002 % at the 14 such points of "DT 60ft
   cantilever pattern" and 8 of an L-beam probe). Where |Mu| > |Md| but |Vu| < |Vd| (Vi < 0) Eriksson also
   takes the magnitude, Vci = 0.6λ√f'c bw d + |Vd| + Vi·Mcre / (|Mu| − |Md|) with Vi = | |Vu| − |Vd| | (the
   difference of the magnitudes, also where Vu and Vd have opposite signs - not |Vu − Vd| of the signed
   shears): under 0.9D + 1.0W just
   past a dead point load on the 20 in overhang of "T-Inverted T setback 20 7" its Vci is 822,985 / 728,661 /
   268,175 lb at x = 12 / 12.5 / 14.4 in, reproduced to ≤ 0.0015 % (Vi a small difference of large shears);
   Vi = 0 gives the minimum 1.7λ√f'c bw d = 145,971 lb and a Vc 61 % low there. The L-beam holdout with a 54 in
   overhang and a point load on it confirms it (7.5e6 lb at 513 in); at the other 193 such points over all
   suite cases and probes (in span, where live or wind load moves the zero-shear point) both rules give
   the minimum. In span the suite case "CK IT 40ft wind point" (40 ft inverted tee, line wind removed, a
   100 kip wind point load at 60 in) tests it: under 0.9D + 1.0W every point from just past the load to ~221 in has
   |Mu| > |Md| with |Vu| < |Vd|, Vu and Vd of opposite sign from ~217 in (x = 218: Vu −939, Vd 12,846 lb,
   Vi = 11,907, not 13,785). Eriksson's Vci is matched within 0.002 % at every point; with Vi = 0 Vci and
   Vc are up to 45 % low (Vci up to 117 kip lower).
   `criteria.vci_vi = "eriksson"` (.ebf imports; JSON / GUI default "aci": Vi = 0, the lower Vci; item 12);
   where it raises Vci a result message gives the x/L range and the Vci / Vc increase over Vi = 0.
   In the transfer zone d is the force-weighted depth of the strands at their strain-compatible stress, and
   where a top strand (inverted tee / L beam at y = 38 in) sits near the knee of the strand curve d was up to
   0.03 % deep at 24 in ("T-Inverted T", 0.07 % at 24 in from the far end of "T-Inverted T bearing").
   Horizontal-shear Av in the Table 16.4.4.2 transition and the Zia-Hsu At/s (Tu/φ − Tc, small) amplify it:
   Av required 0.38 %, At/s 0.15 % ("T-L Beam bearing"). Proof that d is the only input off: with Eriksson's
   `TensionReinforcementDepth` substituted, Av required, At/s, Vc, Vci, Vcw and φVn match to ≤ 0.006 % on those
   cases. Eriksson's top-strand stress, back-solved at its own c from its `PrestressDepth` and from its mean
   `Fps` (they agree), follows the shifted power branch of item 19's strand curve (x = 8.75, 12, 18 in:
   266,823 / 265,033 / 259,752 psi to ±2 psi). With that curve (`strand_curve = "eriksson"`, .ebf imports)
   the shear d matches Eriksson's (`Strength.Shear.Dv`) to < 0.0001 % at every in-span point of every
   strength combination of every case ("DT 50ft dapped modified" aside, its dap cut not modelled) and at
   every overhang point with shear of the girders, L beams and double tees (item 5): on every girder, L beam
   and spandrel Av required is within
   0.005 % ("T-Inverted T point loads"), At/s within 0.027 % ("T-L Beam point loads"; both from those cases'
   point-load Vu and Mu, ~5e-6 off, which the Table 16.4.4.2 transition and Tu/φ − Tc amplify), Vc, Vci and
   Vcw within 0.0013 %, φVn within 0.0006 % (Av required was 0.38 % off on "T-Inverted T bearing", up to
   0.27 % on the other inverted tees, At/s 0.15 % on "T-L Beam bearing", 0.10 % on "T-L Beam 60ft fc7000").
   "T-Inverted T setback 20 7" (bearings 20 / 7 in from the ends, 8 in pads, eccentric point loads on the
   start overhang and in the span; built as a holdout, all rows ≤ 0.0004 %) pins the transfer-zone d just
   past a set-back bearing: its Av required is 0.200 % off with the PCI curve, 0.105 % with a variant that
   takes the prestrain in the PCI power branch as fse / 28 500 ksi (it fits the suite's Av required to
   0.021 %), 0.0004 % with this one.
   The hogging zone next to a bearing set back from the end (shear d, bw·d and the Zia-Hsu Aℓ, which was 6.5 %
   off on an L-beam holdout with a 54 in overhang) is item 5.
   Zia-Hsu with Tu > φTn,max (the section is too small for the torque; warned): dt_solver drops the concrete
   (Tc = Vc = 0) by default; Eriksson keeps the interaction-reduced Tc and Vc
   (`criteria.torsion_over_tnmax = "eriksson"`, .ebf imports only; not conservative). Probed on two L beams,
   no verification case reaches φTn,max: 10 hogging points on a 30 in overhang carrying an 18 in eccentric
   point load (Tu 1.20–1.25 × φTn,max: Vc, Tc, At/s, Aℓ and the summary Vs req'd exact with the option, Vs
   req'd 28 % high without), and 52 sagging span points next to a heavy eccentric point load (all kept Vc).
10. Slender spandrel torsion (PCI 8th ed., Eriksson "SlenderSpandrel"): fitted to Eriksson on 6 tieback
   layouts — Asv/s = Tu/(φ fyt Dw k L), Aℓ = Asv/s · L · fyt/fy (the grades of item 43), Dw = web − cover; end region (closer than h to the
   inner edge of a bearing pad, i.e. the bearing location + half that bearing's own pad length: Eriksson's
   bearing location is the pad centre, its analysis points mark the pad edges at location ± Lb/2) k = 2.4,
   L = h − bottom tieback height (h when the top tieback is above 2h/3); beyond it k = 2.76, L = h.
   Eriksson's distance from a pad (r5): each bearing's location from the left end xb (the location, or
   L − location for one measured from the far end; its Bearing.GetLocation(L, Near)) is taken as a fraction
   xb/L, and the point's distance is |x/L − xb/L|·L − Lb/2 from that bearing's own pad, in this float order,
   x/L the point's fraction (Eriksson's analysis point Location); end region where it is < h (strict) at
   either bearing, flexure region (below) where it is >= 3h at both. A point exactly h or 3h from a pad
   edge is decided by the float rounding of this expression - not by a tolerance (points 1e-9 in inside /
   outside fall inside / outside) - and the expression reproduces Eriksson's TorsionRegion at all 22,499
   slender points of the r5 probe runs (and the 259 of the two suite cases named below), 196 of them within
   1e-6 in of h or 3h from a pad edge: the corpus spandrels (the 18 round-2
   boundary points, among them 108.0 and 261.0 in with the bearings 15 and 6 in from the ends, and the 12
   exact-3h points of the r3 holdouts H5, H6, H14 to H18), 16 spandrels of 360 in with both bearings set back
   0.6 to 25.8 in, measured from either end (base grid points on the boundary at both ends), 10 probes chosen
   to split the candidate forms (300 to 456 in, pads 3.3 to 10 in) and, predicted before Eriksson was run,
   8 spandrels of 336 to 427.6 in with h 90 and 76 (16 exact-h points; the suite case "T-Spandrel end region
   boundary h76" is one of them), three overhangs and four 684 to 720 in spandrels with points exactly h and
   3h from both pads (16 points; one is the suite case "T-Spandrel flexure region boundary h76"). Forms that
   miss points: the round-2 rule,
   start x − (location + Lb/2) < h and end (1 − x/L)·L − location − Lb,end/2 < h (47 exact points, 108.0 and
   261.0 in among them: At/s and Aℓ 13.043 % off), the end in inches (xb − Lb/2) − x, x/L against
   (xb + Lb/2 + h)/L, (x/L − (xb + Lb/2)/L)·L, (x/L − xb/L − (Lb/2)/L)·L and "<=" for "<". The magnitude
   makes an overhang more than h past its pad's outer edge Transition
   (overhangs of 97.7 to 104.3 in: points from h past the outer edge on, and the 96 in overhang tip of the
   corpus case "ck_sp40_x22_e96", 93 in past its pad) and more than 3h past it Flexure (a 300 in overhang).
   dt_solver uses this form with `criteria.slender_flexure_region = "eriksson"` (.ebf imports; not
   conservative on such overhangs); the default keeps start x − (location + Lb/2) < h and end
   (1 − x/L)·L − location − Lb,end/2 < h, a whole overhang in the end region. A point that changes between
   the regions changes At/s and Aℓ by k 2.76 / 2.4 = 1.15 (13.043 % = 1 − 1/1.15) where L = h in both (top
   tieback above 2h/3). verify_all compares points between the bearings only, so the overhang rule is
   covered by the probes, not by a suite case. Each end takes its own pad: with pads of 4 / 10 in (holdout)
   and 8 / 4 in ("T-Spandrel setback pads": points at 257.5 and 258.5 in, just outside the end region that
   ends 90 in from the 4 in pad's edge at 349 in) the start pad's length at both ends puts such points in
   the wrong region (At/s and Aℓ 13–15 % off). The end pad length is read from the .ebf
   (`bearing.length_end_in` in JSON, default the start's); it also sets that end's h/2 shear critical section
   (h/2 from the pad's inner edge; GUI table and the optional skip of the critical zone).
   Maximum torque (Eriksson TuMax, exact on 7 probes incl. f'c 8000): φ·1.13·λ√f'c·Dw·Lc² (no λ with
   `lambda_rules = "eriksson"`: Eriksson's carries none, item 23), Lc = h − bottom
   tieback when the top tieback is at or below 2h/3 (Eriksson's CheckLine22), else h; it is the slender
   spandrel's φTn and drives the shear + torsion section check row.
   Flexure region (`criteria.slender_flexure_region = "eriksson"`, .ebf imports; default "none"): 3h or more
   from the inner edges of both bearing pads (the distances of the end region above, not the bearing
   centrelines) Eriksson reports `TorsionRegion` "Flexure", `TorsionDesignRequired` False and
   Ati = Aℓ = 0 (its shear `AllowableSpacing` goes from 12 to 24 in there). Found on the r2 discovery case
   "T-Spandrel D12 48ft debond line handling" (h 90 in, bearings at the ends: Flexure from 0.48 to 0.52, the
   transition boundary between 270.7 and 276.5 in, 3h + 3 = 273 in; At/s was 30 % off, Aℓ 23 %) and confirmed
   on the probe "T-Spandrel P4 60ft flexure region" (start bearing set back 30 in, pad 6 in: Flexure from
   between 302.4 / 304.0 in (33 + 270 = 303) to between 446.4 / 448.0 in (717 − 270 = 447), the end regions
   ending at 33 + h and 717 − h). r3 holdout (analysis points every inch across the boundaries): h 76 in with
   unequal set-back pads (start at 24 in, 16 in pad; end at 6 in, 4 in pad) gives Flexure from 260 = 32 + 228
   to 483 in (the centrelines would give 252 to 486); a 548 in spandrel (pad edges 3 / 545 in) has Flexure at
   273, 274 and 275 in only, and a 545 in one none (the centrelines would give 270 to 275). A point exactly 3h
   from a pad edge is decided by the distance of the end region above, |x/L − xb/L|·L − Lb/2 >= 3h at both
   bearings, without a tolerance: it reproduces the 12 such points of the r3 holdouts (H5 / H14 260 and 484
   in, H6 273 and 275 in, "T-Spandrel H15" to "H18" 247.2 to 260.6 and 448.7 to 452.4 in) and the 8 of four
   r5 spandrels of 684 to 720 in predicted before Eriksson was run. The r3 forms - start x/L >=
   (location + Lb/2 + 3h)/L, end (1 − x/L)·L − location − Lb,end/2 >= 3h - reproduced the 12 r3 points but
   put all 8 on the other side (234.1 and 463.77 in on "T-Spandrel flexure region boundary h76",
   distances 227.99999999999997: At/s and Aℓ 100 % off); x − (location + Lb/2) and L − x − location − Lb/2
   miss r3 points too, and the r2 rule's 1e-9 tolerance put 484 and 450.0 in the region. The
   other spandrels (24 to 40 ft) are shorter than 6h plus their bearing
   offsets and have no flexure region. Eriksson's EndRegionLength equals h on every case, so 3h and
   EndRegionLength + 2h are not told apart. Not conservative (no torsion steel where the transition design
   asks for some), so off by default.
11. Deflection allowables: Eriksson checks every point against span/n (overhang tips included). dt_solver does the
   same for bearing stubs shorter than the member depth, but checks a real cantilever tip against 2 × overhang/n
   (stricter), and only downward movement counts. The check row reports value and allowable at the same point.
12. Eriksson-matching choices that are not conservative are on only for .ebf imports (and verification);
   JSON / GUI models default to the ACI / conservative choice: `shear_d_hogging` ("eriksson" on import,
   "conservative" default; a message is written when a governing hogging shear row uses d > h; item 5),
   `torsion_over_tnmax` ("eriksson" on import: Tc and Vc kept past φTn,max; "no_concrete" default; item 9),
   `vci_mcre` ("eriksson" on import, "aci" default; item 16; a message gives the x/L range and the Vci / Vc
   increase wherever it changes Vci, over ACI's Mcre or, under a negative dead-load moment with
   `shear_d_hogging = "eriksson"`, over that option's Mcre), `vci_vi` ("eriksson" on import, "aci" default;
   item 9: Vi = | |Vu| − |Vd| | where |Mu| > |Md| but |Vu| < |Vd|, ACI's Vi = 0 there; a message gives the
   x/L range and the Vci / Vc increase wherever it raises Vci), `vp_sign` ("magnitude" on import, "oppose"
   default; item 36: |net Vp| in Vcw also where it does not oppose the shear; a message gives the x/L range and
   the Vcw increase wherever it raises Vcw),
   `cracked_prestress` ("eriksson" on import: Eriksson's cracked analysis, item 17; "consistent" default: the
   staged analysis of item 8), `mixed_pull_fse` and
   `losses.relaxation_pull` ("proportional" / "average" on import, "absolute" / "strand" default; item 3; the
   proportional split also gives the deflections' prestress its own mean, item 3 (c): slightly more camber in
   the transfer zones; with manual losses each strand keeps its own percentage, item 3 (d)),
   `live_defl_cracked` ("bilinear" on import, "pci" default; item 2), `crack_control_bars` ("any" on import,
   "tension_layer" default; item 8), `losses.relaxation_constants` ("eriksson" on import, "pci" default; item 1:
   not conservative for stress-relieved strand, flagged then), `comp_zone_steel` ("eriksson" on import, "none"
   default; item 19), `strand_curve` ("eriksson" on import, "pci" default; item 19: its plastic branch starts
   at ε0 = 0.00690 instead of 0.007 with Eps 29 000 ksi, so it gives a slightly higher strand stress; a
   strand at a net compressive strain carries no compression, which lowers φMn and d where one occurs),
   `phi_dev_weight` ("area" on import, "force" default; item 19: can raise φ where strands are not fully
   developed), `bar_cover` ("section" on import, "fixed" default; item 20), `bar_dev_compression` ("eriksson"
   on import, "tension" default, "aci" ACI 25.4.9; item 37: a hooked start counts fully developed in
   compression from 0.8 ldh), `camber_lt` ("final" on import,
   "camber" default; item 22: a shorter lt, slightly more camber), `live_defl_cases` ("L" on import, "all"
   default; item 22), `total_defl_dead` ("combination" on import, "full" default; item 22), `lambda_rules`
   ("eriksson" on import, "conservative" default; item 23: no λ on the Class U / T limits, in the cracked
   deflection's fr or in the slender spandrel's TuMax; flagged only when λ < 1),
   `stirrup_credit` ("eriksson" on import, "spacing" default; item 27), `vs_cap` ("eriksson" on import, "cap"
   default; item 38: Vs in φVn not capped at 8√f'c bw d), `shear_fy_limit` ("eriksson" on import, "aci"
   default; item 43: stirrup and torsion-bar grades above 60 ksi used as entered; flagged only where one is),
   `slender_flexure_region`
   ("eriksson" on import, "none" default; item 10), `crack_control_cover` ("nearest" on import,
   "tension_face" default; item 30), `lt_iteration` ("eriksson" on import, "fixed_point" default; item 34: a
   shorter lt, more prestress in the transfer zone), `debond_dev_ends` ("end" on import, "strand" default;
   item 41: a strand debonded at one end only develops from its bonded end as a fully bonded strand; flagged
   when one is), `strand_dev_scope` ("lt_ld" on import, "ld" default; item 41: the strand development
   multiplier on lt too; flagged when the multiplier is not 1), `topping_strands` ("inplace" on import, "none" default: a
   strand outside the precast is an input error; item 24: a strand in the composite topping counted in place,
   flagged when one is). `crack_spacing_negative` ("eriksson" on import, "zero" default; item 30:
   a negative Table 24.3.2 limit reported as computed instead of 0 - either way no spacing satisfies it) is
   Eriksson's reporting, not less conservative, and not flagged. With
   `cracked_prestress = "eriksson"` the cracking moment (1.2 Mcr) is Eriksson's staged one (never lower: the
   conservative side of 1.2 Mcr ≤ φMn); with
   `live_defl_cracked = "bilinear"` the live load's cracked fraction starts from an inverted tee's ledge top
   where the dead-load state is hogging, and an upward transient load (wind suction, uplift) is cracked at
   its end stress (more upward live deflection, less total downward deflection) - where such a load cracks the
   top of a composite topping, every stage with the topping's fr (item 17); with both and `total_defl_dead = "combination"` (the import's set)
   the dead-load deflection takes Eriksson's stage-wise cracked fractions (all item 17). A JSON / GUI design
   with any of these set to the Eriksson value gets a result message naming them. `service_class_fibre`
   ("any" on import, "bottom" default; items 28 and 33) is Eriksson's but conservative and not flagged.
   `hogging_defl_icr` ("eriksson" on import, "uncracked" default; item 17: with `cracked_prestress =
   "eriksson"` and `live_defl_cracked = "bilinear"`, Eriksson's top-cracked section at hogging points at the
   member's sagging cracked fraction) is Eriksson's and flagged too: it adds flexibility at the overhang (the
   tip moves down more), but the hogging curvature over the span stub also rotates the span upward, which can
   lower the governing span deflection (the round-3 holdout ho_it50_cant31: summary live −0.71010 → −0.70954
   in, total −3.78785 → −3.78610 in, as Eriksson); the hogging message says which section is used.
   `losses.early_relaxation` ("eriksson" / "magura") and `losses.handling_losses` ("release" / "construction") are also set on import
   only (item 1); they lower the losses before the in-place stage (more prestress at release and handling: the
   conservative side for the stress checks there), so they are not flagged; nor are `phi_dev_transition`
   ("interpolate" on import, "min" default; item 19: a lower φ), `deflection_integration` ("stations" on
   import, "exact" default; item 22: a numerical choice), `per_foot_width` ("topping" on import, "slab"
   default; item 25: hollow-core reporting only), `debond_point_test` ("fraction" on import, "distance"
   default; item 17: a float-noise test at the debond points), `torsion_xxy_split` ("eriksson" on import, "max"
   default; item 32: a smaller Σx²y with unequal ledges) and `drape_slope_tie` ("fraction" on import, "right"
   default; item 35: which strand segment gives Vp at a station on a drape point, by float noise either way).
   `torsion_xxy_ledges` (set on import where an inverted tee's / L beam's stem stands out beyond its flange,
   None default; item 31: a larger Σx²y) is flagged. Criteria option values are validated on JSON load (an
   unknown value such as "fiber" is an error). The
   slender-spandrel torsion method of an Eriksson file is used for spandrel sections only (every Eriksson DT file
   carries TorsionMethod 2; other sections use ACI, with a warning when they carry eccentric loads).
13. ACI torsion maximum: dt_solver checks ACI 22.7.7.1 with Aoh (Eriksson's geometry ratio, matched). Eriksson's
   TuMax is the same limit with Ao = 0.85 Aoh in place of Aoh (0.85² lower; 0.00–0.36 % on 3 cases); it is
   reported per point as `Tu_max_eriksson` but not checked.
14. (Resolved for .ebf imports, item 23) Horizontal shear, ACI 318-14 Table 16.4.4.2: by default λ applies to the
   260 row only (ties = (vuh/(φλ) − 260)·bv / 0.6fy; 80 and 500 psi without λ). Eriksson multiplies all three
   limits (φ80λ, φ260λ, φ500λ) by the member's in-place λ, which comes from the concrete type and not from the
   λ field (that is why a user-defined λ changed none of its results); `lambda_rules = "eriksson"` does the same
   (lower limits than ACI's: the conservative side).
15. Torsion live-load pattern (Eriksson PatternLiveLoads): only load case L is patterned (as Eriksson); a live line
   load whose eccentricity changes sign is split at e = 0 and each part assigned to its side. Crack control
   (Class C, ACI 24.3.2) is checked on the tension face of the cracked analysis. With
   `cracked_prestress = "eriksson"` (.ebf imports) that is item 17's face: at a hogging point cracked from the
   top, Class C from the precast's top-fibre tension or, on a composite topping, the tension at the top of
   the topping against the topping's own 12λ√f'c (Eriksson's point ServiceClass, as item 33's summary
   class), and Δfps from the top-face analysis (bars at or above the strand centroid and cc to the top face
   where items 8 / 30's Eriksson options are off), as Eriksson reports it (CrackControlRequired and
   MaximumAllowableSpacing exact at all 37 hogging Class C points of "T-Spandrel overhang hogging 72", "...
   top bars" and a 30 ft spandrel probe with an 84 in overhang, 16 flags differed there before; and at the
   27 of "T-Inverted T top strands overhang hogging 96", 18 of them Class C from the topping alone with the
   precast's top under 12√f'c, confirmed on a topped L beam with a 4 in f'c 3000 topping and a topped double
   tee with harped strands: 12 and 13 flags, spacing within 3e-6). The JSON / GUI default analysis checks the
   bottom (sagging) face only: a cantilever's top face over the support is not checked there.
16. (Matched, option) Vci where the dead load alone cracks the bottom fibre (ACI's Mcre < 0). ACI keeps the sign,
   so Vci falls to 1.7λ√f'c·bw·d. Eriksson uses Mcre = |Mcr − |Md||, Mcr the total moment at which the bottom
   fibre reaches 6λ√f'c with the loads staged: on a topped member Mcr = max(Sb (6λ√f'c + fpe),
   Mnc + Sbc (6λ√f'c + fpe − Mnc/Sb)), i.e. the precast's own cracking moment once the non-composite dead load
   alone reaches it (the composite formula, which is ACI's Mcre + Md, then falls below it). Its
   `Cracking.CrackingMoment` follows the same staging at 7.5λ√f'c (equal to Sb (fr + fpe) from x/L 0.33 on
   "T-Inverted T 60ft fc7000"). Under a negative dead-load moment (hogging) the same rule is the bottom-fibre
   value less 2·|Md| (exact on the 60 ft cantilever tee; with `shear_d_hogging = "eriksson"`). Positive Mcre is
   unchanged. `criteria.vci_mcre = "eriksson"` (set by the .ebf import; JSON / GUI default "aci", item 12)
   applies it and writes a result message (x/L range, Vci and Vc increase) wherever it changes Vci - it is not
   conservative. The message names the value the rule replaced: ACI's Mcre, or under a negative dead-load
   moment with `shear_d_hogging = "eriksson"` that option's (bottom-fibre) Mcre. Probed in Eriksson (worst Vci over the in-span points of every combination where the rule
   applies; the ACI rule's error in parentheses): "T-Inverted T 60ft fc7000" 144 points, 72 of them on the
   precast-alone branch (x/L 0.30–0.70), within 0.0001 % (9.5 %); the same girder with dead load × 1.3 (378
   points, precast-alone x/L 0.22–0.78) 0.0001 % (32.8 %), with a 60 kip midspan live point load 0.0003 %
   (10.6 %), with f'c 6000 0.0003 % (13.6 %), with 150 plf more composite dead load 0.0003 % (13.3 %),
   untopped with dead × 1.4 (441 points, |Mcre| up to 1420 kip-ft) 0.003 % (33 %); an L beam with a
   1500–3000 plf non-composite trapezoid (197 points, 160 precast-alone) 0.0002 % (13.7 %); an untopped
   spandrel with dead × 5 (120 points) 0.0002 % (35 %).
17. (Resolved for .ebf imports) Eriksson's cracked-section analysis: Δfps, crack-control flags and spacing, and
   the cracked section (`SectionProperties.CompositeCracked` A, ȳ, I = item 2's Icr(x)) of every member with a
   symmetric section, topped or not. Found black-box: the dead, non-composite and live loads, the topping weight,
   the strand pull and the bars varied in Eriksson, its `Service.DeltaFps` and `CompositeCracked` read at every
   point (`verification/extract_cracked.py` saves the latter as `reference/<case>.cracked.json`). With
   `criteria.cracked_prestress = "eriksson"` (set by the .ebf import) `_eriksson_cracked` /
   `cracked.TransformedCrackedSection` do the following:
   - one linear strain profile over the whole height (precast and topping), strain counted from decompression,
     no concrete tension; the concrete in compression integrated exactly (topping at n_top), the steel at
     Es/Ec less the concrete it displaces above the neutral axis;
   - each bonded strand prestressed to its decompression stress f·(fse_i + n·(fcir + fcds)): f its transferred
     fraction, fcir and fcds the loss calculation's concrete stresses at the strand force centroid (fcds
     negative). With manual losses Eriksson reports the stresses its manual ES and CR imply, fcir =
     ES·Eci/(Kes·Eps) and fcir − |fcds| = CR·Ec/(Kcr·Eps) (both exact on "DT 50ft manual losses"), so there
     n·(fcir + fcds) = CR/Kcr;
   - a strand exactly at its debond point (transferred fraction 0) stays in the section as steel without
     prestress, as in the uncracked transformed section (`_bonded_key`). Found on "T-Inverted T D3 64ft harped
     h80" (r2 discovery case, 120 in debonding, an analysis point at 120 in): Icr there 6.7 % below Eriksson's
     and Δfps 5.5 % off before, both exact after; confirmed on "T-Inverted T 60ft fc7000" (x = 0.13333: Icr
     247342 / 255102 → 248350 / 256430 = Eriksson, Δfps −1029.7 → −1024.9 = Eriksson) and "T-Inverted T point
     loads" (x = 0.16: Icr 272978 → 273678 = Eriksson). "Exactly at" is Eriksson's test on the point's
     fraction in floating point - x/L ≥ ds/L at the start, x/L ≤ 1 − de/L at the end - and at an end debond
     point whose fraction (L − de)/L rounds above 1 − de/L the strand is out of the section: "T-L Beam R4-03
     58ft fc10000 staggered debond handling" (de = 60 in, L = 696 in, x/L = 636/696 = 0.9137931034482759 >
     1 − 60/696 = 0.9137931034482758) had its transfer stresses 0.66 % and release As required 0.80 % off at
     that point. `criteria.debond_point_test = "fraction"` (.ebf imports; default "distance", from the debond
     point on in inches, `Solver.past_debond`). Checked on every transfer point at a debond point of the corpus,
     suite and round-4 cases (249 start and 187 end points where the strand's presence changes the prestress
     force): both tests are right at all of them but R4-03's end point, which only the fraction test gets
     (one start point of "HO LB stemloc4 ledges14-10", 4 % off either way, belongs to its stem-location
     difference). Verification case "T-L Beam 58ft end debond point fraction" (R4-03; also item 22's in-place
     stations). The cracked analysis's own steel list (`_eriksson_steel`) takes the same test (until round 5 it
     kept the distance test, so at an end debond point whose fraction rounds up the strand stayed in the
     cracked section: "T-Spandrel HC 30ft debond 150 single pull" at 210 in, 210/360 > 1 − 150/360, had Icr
     61 % and Δfps 52 % off, now 4e-14 / 2e-5; "DT HO3 65ft cantilever ... debond84" Δfps at its hogging
     points 1.1 %, now 3e-8; item 41 (d));
   - bonded bars prestressed by the concrete's shrinkage and creep, −(SH + CR)·Es/Eps × their developed fraction
     (a bar starting inside the cracked zone matches only with the development ramp);
   - topped members carry a fictitious axial force R = n_top·A_top·σ1(ym) and moment R·ym + n_top·k·A_top·T²/12,
     taken off the applied moment: the single profile would load the topping with the precast's stage-1 strain,
     which the topping, cast later, does not have. σ1(y) is the stress on the transformed precast under the
     effective prestress (at the force centroid) and the non-composite moment, k = dσ1/dy, and the topping is
     a rectangle over its full depth T (thickness + haunch) with its true area A_top and mid-depth ym. The same
     rule holds where the non-composite loads alone crack the precast;
   - the neutral axis by bisection on its depth c over [0, h] (h the composite height) until the concrete stress
     at the trial axis is below 1 psi; the section, Icr and Δfps are those at the last trial depth (Eriksson's
     Height is a point of that bisection at all 1885 points checked, 11 cases);
   - Δfps = n × the concrete stress at the strand force centroid; the point is cracked when the uncracked
     transformed section has tension at the bottom. Eriksson runs the analysis at every point, also where the
     service bottom stress is compressive, and reports a negative Δfps where the strand level stays below
     decompression;
   - the face is the one the point's total service moment puts in tension (Eriksson's Mz; dt_solver's
     M = Mnc + Mc, zero within 1e-6 of |Mnc| + |Mc|: at an inflection point on an analysis point Eriksson's Mz
     is a round-off ±1e-3 lb-in and it runs no top analysis). A hogging point (M < 0) is analysed from the
     top - the mirror image: cracked when the uncracked transformed section has tension at the top, the
     concrete below the axis in compression, the steel displacing concrete below it, the same steel
     prestrains, floor and Δfps = n·σ(ȳps) - with no topping force R (N = 0, M = Mnc + Mc); the axis by
     bisection on Eriksson's Height c over [T, h] at y = ybot + c − T (T the topping depth, 0 untopped: the
     axis anywhere in the precast, never in the topping). A topped point whose precast has no tension with
     the axis at its top (the hogging tension in the topping alone: Eriksson's bisection runs to that end) is
     uncracked (Δfps 0, the uncracked section's I). A sagging point is analysed from the bottom only, a
     hogging one from the top only: tension only at the bottom of a hogging point, or only at the top of a
     sagging one, is uncracked (Δfps 0, as Eriksson). Found on the round-3 holdout "HX SP overhang hogging 84"
     (30 ft spandrel, end bearing 84 in in, 30 / 60 kip tip load: Eriksson Δfps 1259.9 psi at x/L 0.7497, a
     Class U hogging point, where dt_solver had 0 - its strand row at 88 in lies in the cracked top) and
     probes varying one input (that row removed, the stem rows at 12 / 42 / 72 in, the tip load × 2, top
     bars; an inverted tee with a 120 in overhang and top bars): Δfps within 3e-5 and CompositeCracked A, ȳ,
     I and Height exact (but one bisection stop) at ~1600 hogging points. With the topping force the topped
     hogging points had the wrong sign (+11036 for −11596 psi on "HX IT overhang hogging 120"), with the
     bisection over [0, h] Icr was up to 13.5 % off on the topped suite cases ("T-Inverted T D4 50ft overhang
     bars pattern"), with a top analysis wherever the top is in tension 52120 sagging points of the corpus
     got a Δfps where Eriksson reports none. With the bisection over [0, h − T] (the axis never in the
     precast's top T) and the crack test at the topping's top alone, "T-Inverted T top strands overhang
     hogging 96" (topped inverted tee, 16 strands in the stem's top 10 in, 260 kip tip load 3 in from the end,
     end bearing 96 in in) had 66 hogging points with a Δfps where Eriksson reports none and Icr up to 57 %
     off (Eriksson's Height up to 44.6 of h = 45 in); [T, h] with the uncracked end matches it exactly and
     was confirmed on a topped L beam (4 in topping of f'c 3000, top strands; 64 such points before) and a
     topped double tee with harped strands (14 before): Δfps within 1.1e-4, Icr within 3e-4, the same
     values as [0, h − T] wherever Eriksson's axis is lower (every corpus row unchanged). Confirmed on
     "T-Spandrel overhang hogging 72" and "... top bars" (end bearing 72 in in, 75 / 150 kip tip load; Δfps
     within 1e-5, Icr exact, item 15's crack control exact), on holdouts with an uplift live load (a topped L
     beam's overhang with Mnc < 0 < Mc, a 36 ft spandrel hogging over its whole span), an untopped double tee
     with harped strands over a cantilever, and a spandrel with top strands whose hogging stubs are in
     tension at the bottom only (Δfps 0 in both programs), and over the corpus: 11931 hogging points with
     Eriksson Δfps ≠ 0 in 65 cases (negative on the
     topped double tees, girders and L beams, positive on spandrels with top strands) within 0.1 % but the
     74 of "DT bars topping" (its topping steel is not modelled) and the topped hollow-core cantilever (its
     point-load moments differ). `verify_all.py` reports them as "delta fps (hogging points)" and "Icr
     (hogging points)" (negative Δfps included). Crack control and these rows use the top analysis, and
     with `criteria.hogging_defl_icr = "eriksson"` the cracked deflections at hogging points (below);
   - the cracked I is never below 5 % of the uncracked transformed I (`ERIKSSON_ICR_FLOOR`): CompositeCracked
     against the composite transformed I, NonCompositeCracked (below) against the transformed precast I; Δfps
     and the profile are the analysis's own. It binds where the compression zone and the strands give almost
     no I: strands at the top of a spandrel ("PR SP strands top", r2 probe: 10 stem strands at 80–88 in of
     the 90 in spandrel, 2 ledge strands - CompositeCracked.Izz 32323.192216 = 0.05 × 646463.844325, the
     uncracked transformed I, at every cracked point where the analysis gives less, 41497 unfloored where it
     gives more; A, ȳ and the bisection height as the analysis) and a lightly prestressed topped girder ("T-Inverted
     T 60ft fc7000" with 6 of its 32 strands: CompositeCracked 13620.9 = 0.05000 × 272418.0, NonCompositeCracked
     8143.4 = 0.05000 × 162867.9 at every cracked point, analysis 0.026 / 0.031; live and total deflection
     then within 1e-6, were 91 % / 61 % off; a probe only: such a member's Δfps is far beyond fpu and
     Eriksson's crack-spacing limit negative, −1.0 in, which item 30's `crack_spacing_negative = "eriksson"`
     now reports as Eriksson). At the member ends (zero
     moment) Eriksson reports other values there (0.35 × the transformed I, or the gross I), which no
     deflection uses.
   Result over the 79 cases with Δfps: Δfps within 0.05 % at every point with Eriksson Δfps > 0 but the
   bisection-stop points below (was up to 27 % on girders, 54 % on spandrels, 28 % on double tees), the
   crack-control flags and spacing exact (4 and 6 points differing on "T-Inverted T 60ft fc7000" / "point
   loads" before), CompositeCracked A, ȳ, I exact at ~99 % of the points, the live deflection within 0.03 % on
   every symmetric section (was up to 1.7 % on the girders).
   Ruled out on the way: staged (two-profile) models with any topping strain origin, offset or modulus, Mast's
   one-stage method without the topping force, gross instead of transformed precast, fdc from the stresses at the
   strand centroid under P and the dead loads (item 8's rule), the composite moment scaled. Remaining:
   - Round-off in Eriksson's moment (not a rule: the bisection above is exact). Eriksson's `Mz` is not exact
     statics: its frame analysis carries round-off up to ~2e-5 of the largest moment on members with
     concentrated loads (of any load case: the self weight's moments move with a live point load), ~1e-7 with
     line loads only. Black-box proof on "T-Inverted T untopped Dnc point loads" (the round 3 holdout
     "ho_it50_pt150" rebuilt by `make_api_cases.py`, Eriksson's results bit-identical: 50 ft untopped inverted
     tee, two 150 kip Dnc point loads at 0.3L / 0.6L, a 60 kip live point load at 0.78L): its self-weight reaction is
     29791.366 lb against wL/2 = 29791.667; with Ec + 1 psi (statics unchanged) every in-place moment moves,
     by up to 2.4e-5 of the largest (that reaction 29791.771), with Ec × 2 (an exact binary scaling) all stay
     bit-identical, and the self weight's shear step at 467.875–468 in goes when the live point load is removed
     and moves with it to 470 in - a stiffness solve's round-off, deterministic (re-analysed: bit-identical) but
     not reproducible from the inputs. Run at Eriksson's own `Mz`, dt_solver's bisection stops on Eriksson's
     Height at 23584 of the suite's 23602 cracked points (149 differ under dt_solver's exact moment; the 18
     left have their residual within 0.01 psi of the 1 psi stop) and at 39491 of the 39511 of the corpus's
     (`verification/verify_corpus.py`'s 352 Eriksson cases but the five with other open gaps, Icr > 1 % off:
     202 differ under the exact moment), and Icr is then exact (1e-7) on "DT 50ft
     point loads" (0.72 % under the exact moment), "DT 50ft point moment" (0.41 %), "T-Inverted T untopped Dnc
     point loads" (0.20 %), "T-Inverted T point loads" (0.18 %) and "T-Spandrel 40ft cracked" (0.08 %); the
     worst Δfps falls about tenfold (0.048 % → 0.0032 % on "T-Inverted T untopped Dnc point loads", 0.013 % →
     0.0012 % on "T-Inverted T point loads"). That is the old "bisection stop": the round-off moves the residual
     at a trial axis across 1 psi (the 2.1 / 0.98 psi stops once noted here). Under dt_solver's exact moments the
     cracked I therefore still differs at ~0.6 % of the points by up to 0.75 % and Δfps by up to 4 psi (0.4 % of
     the 1000 psi floor): `verify_all.py` checks Δfps and Icr to 0.1 % and reports up to 0.5 % / 1 % as KNOWN.
     Δfps amplifies the moment's round-off, dΔfps/Δfps = [n·M·(ȳcr − y_ps)/Icr / Δfps]·dM/M, about 5.5× near
     20 ksi on that girder, so ACI 24.3.2's crack-control flag follows the round-off where Δfps is within
     ~1e-4 of 20 ksi: that case at x = 0.75L under 1.0D + 0.75L + 0.45W + 0.75R, Eriksson's Mz
     36308032 lb-in against 36308719 exact (−1.9e-5), Δfps 19998.73 psi (no crack control; spacing 16.0010 in)
     against dt_solver's 20000.70 (crack control, 15.9994 in). Both bisections stop at the same depth there
     (20.244140625 in, Icr 40087.4159 in⁴ both): under Eriksson's Mz dt_solver gives 19998.62 psi, and with
     Ec + 1 psi Eriksson itself gives 20001.33 psi and requires crack control (dt_solver 20000.70: the flags
     then agree). `verify_all.py` reports such a flag difference KNOWN (`at_20ksi`: both programs Class C at the
     point, their Δfps on either side of 20 ksi and within the Δfps rows' 0.1 % of each other; that case: 1
     point, KNOWN). The flag's other threshold, the Class T limit (Eriksson's flag is exactly "Class C and Δfps
     > 20 ksi" at all 373571 in-place points of the suite and corpus), follows the same round-off through the
     bottom tension: "DT 60ft class C boundary point load" (the round 4 holdout "HO DT60 pt classC": 60 ft double
     tee, line live load halved, a 4.105 kip live point load at 0.41L) at 0.42L under 1.0D + 1.0L, Eriksson's Mz
     4.3e-6 above statics, its bottom tension 848.5386 psi (Class C, crack control; Δfps 41246.06) against
     dt_solver's 848.5281 under the 848.5281 psi limit (Class T, Δfps 41245.26; 41246.02 under Eriksson's Mz);
     with Ec + 2, + 3, − 2 or − 3 psi Eriksson's own tension falls to 848.48–848.52 psi and it gives Class T
     and no crack control (Ec ± 1, ± 5: 848.53–848.54, Class C). `verify_all.py` reports such a flag
     difference KNOWN too (`at_class_t`: both Δfps above 20 ksi, Eriksson's class following its own bottom
     tension at the point - ServiceClass "C" exactly where Tension > ClassTTensionLimit, not so at 50 points of
     one hogging case whose class another fibre decides - and the two bottom stresses on either side of the
     limit and within 0.1 % of it of each other; that case: 1 point, KNOWN). Every other flag difference fails
     (the corpus's round 3 holdout "DT bars topping", bottom stresses 2.2 psi or 0.26 % apart with Eriksson's
     moment within 5e-6 of statics, still fails).
   - Unsymmetric sections (item 18) get no cracked analysis: "T-Stadium Riser" (Δfps up to 1.3 ksi in
     Eriksson, Class U) reports none.
   - (Resolved) Hogging: beyond a bearing set back from the end and over a cantilever's support Eriksson
     reports Δfps (negative, or positive where strands lie in the cracked top) from a top-cracked section;
     dt_solver reported none there (0 against 1259.9 psi on "HX SP overhang hogging 84"). Now the face
     rule above.
   - (Resolved, option) The cracked deflection at hogging points (an overhang beyond a set-back bearing, a
     cantilever's support). dt_solver took the uncracked section wherever the combination's moment is
     negative; the round-3 holdout ho_it50_cant31 (50 ft inverted tee, untopped, Dnc × 3.1, start bearing
     96 in in: an 8 ft overhang cracked from the top) had its overhang tip 20.9 % off in live deflection
     (0.2656 in vs 0.2198, 1.0D + 0.75L + 0.75R) and 15.6 % in total (1.1331 vs 0.9798 in, 1.0D + 0.6W).
     Where M < 0 Eriksson's `CompositeCracked` is the mirror image of the analysis above: the precast's
     concrete below the neutral axis in compression - no topping concrete and no topping force R, also on a
     topped member -, every bonded strand and bar at its sagging prestrain and displacing the concrete below
     the axis, N = 0 and M the combination's moment, c the height of the axis above the bottom from the same
     bisection over the precast depth, Izz floored at 5 % of the composite I. The point is cracked where the
     uncracked section's top fibre is in tension; a point with M > 0 stays uncracked even with top tension
     (on a topped member Eriksson reports CompositeCracked's Height = c + the topping depth, NonCompositeCracked's = c, and the precast H where uncracked). Its `NonCompositeCracked` under a
     negative non-composite moment (topped members) is the same analysis of the precast alone, with the
     precast's steel, under Mnc (floor 5 % of the precast I). The deflection then takes these sections as in
     sagging - item 2's live Icr(x) and the dead stages' Icr,k above - at the member's cracked fractions
     f_k, which come from the sagging bottom fibre (a hogging point has no fraction of its own: a span that
     stays uncracked leaves a top-cracked overhang uncracked). Read through the API: A, ȳ, Izz at every M < 0
     point of ho_it50_cant31 to 1e-15, of the corpus's "T-Spandrel setback 40 ledge pull 0.05", "CK DT
     cantilever tip wind", "CK LB 36ft setback 30", "DT bars start400", "DT bars31.5" and "T-L Beam H4 36ft
     pattern" to 1e-7, "D4 50ft overhang bars pattern" to 3.5e-4 (a bisection stop); NonCompositeCracked of a
     topped variant to 8e-15 in every combination. Confirmed on Eriksson probes varying one input of
     ho_it50_cant31 - the start bearing 60 / 144 in in, a 12 kip live point load 6 in from the tip, the
     template's topping kept - and on an untopped 60 ft L beam (dead × 1.7, 8 ft overhang) and a spandrel (point
     loads 4.5 × D non-composite, 5 ft overhang): live and total deflection at every point of every combination
     within 0.01 % (were 2.2-427 % / 1.6-80 % off near the tip; the spandrel 0.14 / 0.09 %), and on holdouts
     built after the rule: a topped 50 ft inverted tee with a 10 ft overhang, Dnc × 3.4 and live × 1.5 (121 % /
     114 % → 0.001 %; its Dnc and topping-weight stages alone, Eriksson's `AllCases[Dnc / Dt]`, 16 % / 79 % →
     0.0006 %) and "T-L Beam 60ft fc7000 dnc15" with Dnc × 1.4 and a 6 ft overhang (3.3 % / 1.26 % → 0.0009 %);
     overhangs that stay uncracked (an L beam, a spandrel overhanging at both ends, an inverted tee with both
     ends overhanging) are unchanged. ho_it50_cant31: 0.0007 % / 0.0011 % along the member. dt_solver:
     `criteria.hogging_defl_icr = "eriksson"` (.ebf imports; with `cracked_prestress = "eriksson"` and
     `live_defl_cracked = "bilinear"`): `_hogging_cracked_I` - the face rule's top analysis above, `TransformedCrackedSection.analyse(top=True)`, the same zero-moment round-off gate - in
     `_live_deflection`'s Icr(x) (which the cracked dead stages reuse) and `_nc_cracked_I`; "uncracked" (default)
     keeps the uncracked section there with a message. Verification cases "T-Inverted T untopped overhang96
     dnc31" (ho_it50_cant31) and "T-L Beam 60ft dnc15 overhang72 dnc14" (the holdout; make_api_cases.py).
     "DT bars topping" (a topped 60 ft tee whose cantilever bars lie in the topping, which the .ebf import
     drops, Eriksson keeps) moved 0.008 % the wrong way (live 0.108 → 0.117 %, total 0.094 → 0.102 %): with
     the topping bars kept the hogging section matches and both are within 0.08 %.
   - (Resolved) The total deflection of a member its dead load cracks ("T-Inverted T 60ft fc7000" was 13.5 %
     low). Eriksson cracks each loading stage k after the prestress and self weight - 1 Dnc, 2 the topping
     weight, 3 the sustained composite loads (Dc; R where sustained), 4 the transient loads - and per
     combination Δtotal = Σ_k [multiplier_k·Δ(M_k/Ec I) + f_k·(Δ(M_k/Ec Icr,k(x)) − Δ(M_k/Ec I))]: the cracked
     increment is not scaled by the long-term multipliers, every M_k carries the combination's dead-load factor
     (0.6D: 0.6). Icr,k is its `NonCompositeCracked.Izz` for stages 1 and 2, against the transformed precast I -
     on a topped member this item's analysis of the precast alone (same strand and precast-bar prestrains, no
     topping force) under the whole non-composite moment (Izz exact at every cracked point but one bisection
     stop; no prestress at x = 0: uncracked), on an untopped one the combination's cracked section (below) - and
     the combination's `CompositeCracked.Izz` (item 2's Icr(x)) for stages 3 and 4, against the composite I.
     Untopped members (no composite topping): Eriksson's `NonCompositeCracked` is its `CompositeCracked` - A, ȳ,
     Izz and Height identical at every point of every combination of 10 untopped probes (read through the API,
     `ACI318_2014.GetACI318Parameters(point).SectionProperties`) -, i.e. the cracked section under the
     combination's total moment, its composite dead, live and wind loads included, not the precast under SW +
     Dnc alone; where that section is uncracked the Dnc stage adds nothing. Isolated through Eriksson's own
     Dnc-stage deflection (`AllCases[Dnc].deltaY`: multiplier × Δ(M1/Ec I) plus the f1 increment) this matches
     at every point of every combination to 0.003 % on an untopped 60 ft L beam and inverted tee (dead × 1.7 /
     × 1.4: 9 combinations each), a 30 ft spandrel with its point loads 4.5 × and 5.5 × D non-composite and
     50 ft double tees with Dnc 1320 / 1560 plf (live × 1 and × 3), where the precast under SW + Dnc alone was
     0.2–11 % off - the same in every combination while Eriksson's follows the combination's live and wind
     load. Topped members keep the precast-alone analysis: the stage-1 deflection is exact that way (0.0014 %)
     on "T-L Beam 60ft fc7000 dnc15", the topped 60 ft L beam with 1500 plf of Dnc and the 60 ft double tee
     with Dnc 700 plf. dt_solver: `_dead_stage_cracking` (only with the .ebf import's staged rule) takes the
     combination's Icr(x) for stages 1 and 2 when the member has no composite topping. Totals: "T-L Beam 60ft
     untopped dead17" 7.44 % → 0.008 % along the member (summary 6.48 → 0.002 %), the inverted tee 6.09 →
     0.0003 % (summary 4.38 → 0.0001 %), "T-Spandrel untopped Dnc cracked" 4.83 → 0.001 %.
     The fraction of each stage (`Total.subResults[k].percentCracked`, one per stage and combination):
         f_k = max over the member of (σe − fr)/(σe − σs), 0..1,
     σe the bottom-fibre stress at the end of the stage, σs the stress at its start - the largest at the
     vertices of the precast's outline below the centroid of the transformed composite section (the
     transformed precast's when untopped; stresses
     staged: the non-composite moment on the transformed precast, the composite moment on the composite
     section, the prestress at its eccentricity; points with σe > σs). Where the stage starts sagging, and on
     double tees and hollow cores (no vertex but the bottom below the centroid), σs is the bottom's and f_k =
     (Ma − Mcr)/M_k (item 2's live rule). On an inverted tee or L beam that starts the stage hogging (the
     prestress bending the precast up: the self weight alone before Dnc, or no Dnc) the ledge top has the
     larger start stress and sets f_k (larger than the bottom's (Ma − Mcr)/M_k). Item 18's lateral prestress
     bending is added at every vertex (σe at the worst bottom corner) in every stage of a combination whose
     whole service stress cracks the bottom at the point: the dead-load stages plus the combination's own
     transient load, without the term, above fr (item 18's fb > fr gate, one per combination and point) -
     also in a dead-load stage whose own end stress, or the whole dead load, stays below fr. Where the
     combination's whole stress (without the term) is ≤ fr there is no dead-stage cracking at the point
     (f_k = 0 for its Dnc / topping / Dc stages, whatever their own end stress): a 1.0D combination whose
     dead load stays below fr, or a combination whose negative transient load (uplift, wind suction) keeps
     it below fr; D + L of the same member, which cracks, adds the term to its Dnc / topping / Dc stages
     (the gate's evidence below). Found black-box: the partly cracked Dnc stage of "T-Inverted T 60ft fc7000" fits
     (Ma − Mcr)/(Ma − M0) with M0 linear in P·e and M_SW; varying Dnc, the topping weight, Dc, the pull, the
     strand row, f'c, f'ci, humidity and the unit weight puts the start fibre at y = 11.500 in, the ledge top
     (10.000 in with 10 in ledges). The cut-off is the composite centroid: on holdouts with 40 in girders
     and ledges 19 / 20.4 in high (ledge tops above the transformed precast centroid, 17.17 / 17.21 in, and
     below the composite one, 20.62 / 20.61 in) the ledge top sets f_k as Eriksson (Dnc stage 0.225143 and
     live stages 0.320194 / 0.049363 / 0.158043, 0.329811: were 0.066 and 0.008–0.043 low from the bottom
     with the precast centroid; total deflection 3.7 % and 115–122 % off near the supports, now within
     0.01 %), and with 24 in ledges (above both) the bottom does. Confirmed in Eriksson on 15 probes and 8
     + 5 holdouts (f_k to 1e-6 at every
     loaded stage of every combination, 1e-4 on the hollow cores): the girder with ledges 10 in,
     no Dnc eccentricity, no Dc, no Dnc with Dc × 10 (stage 3 partly cracked from a hogging start: 0.086570,
     0.071365 from the bottom) and with live × 2.5 (stage 4 0.278589 / 0.005862 / 0.114344), an 80 ft girder
     without Dnc (topping stage 0.239217, 0.6D + 0.6W live stage 0.465350); a 60 ft double tee with Dnc 700
     plf and a hollow core with Dnc 650 plf (bottom start); the L beam with Dnc × 1.5 (Dnc stage 0.086048:
     0.025394 without the lateral term, 0.097081 with it at the bottom only); item 18's L-beam and
     inverted-tee holdouts (live stage unchanged); and the cracked-symmetric holdouts (deep-haunch inverted
     tee, harped double tee with manual losses, hollow core with a thick topping, bars at 40 % RH, untopped
     lightweight tee). With Eriksson's stations (item 22) the total deflection of every combination then
     matches at every point: "T-Inverted T 60ft fc7000" −6.074 → −7.01882 in (Eriksson −7.01882; every point
     within 0.0005 %), the holdouts that were +2.5 %, +8.8 % and +14.7 % off within 0.03 %, 0.08 % and 0.008 %.
     The lateral term's gate in the dead-load stages (one per combination, above) was the stage's own end
     stress until the round-3 corpus run: a spandrel with its dead load × 2.6 (composite-dead stage 0.146196
     in D + L and D + 0.75L, 0 in 1.0D; total deflection 14.7 % off, 0.003 % with the combination gate), a
     70 ft L beam with a 4 in topping (topping stage 0.036437 in every combination, also 1.0D, whose whole
     dead load cracks it but not the topping stage's end) and an untopped L beam (Dnc stage 0.012430) - a
     gate on the dead load alone fits the two L beams, not the spandrel. Confirmed on four new Eriksson
     probes, each with 1.0D under fr and the dead load plus the term over it: an untopped L beam with Dnc
     × 2.3, Dc × 0.1 (Dnc stage 0.050113 in every combination with transient load, 0 in 1.0D), the 40 ft
     spandrel with its dead load × 2.4 and live × 0.35 (D + L cracks: 0.074096; D + 0.75L stays 15 psi under
     fr: 0) and × 2.8 (0.207833), and "T-Inverted T eccentric strands" with its dead load × 1.125 (D + L and
     D + 0.75L (+ 0.45W): 0.096144; D + 0.6W stays 29 psi under fr: 0) - f_k to 6e-6 at every stage of every
     combination (were 0.05–0.21 low with the old gate), total deflection 10.5 / 20.6 / 0.54 % off before and
     within 0.01 % now (the untopped L-beam probe's 3.2 % left was the untopped dead stages' cracked I, not f:
     0.002 % with the combination's Icr above). Verification cases "T-Spandrel 40ft dead x2.4 live x0.35" and
     "T-Inverted T eccentric strands dead x1.125". Negative transient loads (round-3 holdouts, where the gate
     first only decided the term): "T-Inverted T eccentric strands" with its dead load × 1.28 and a wind suction
     of −468 plf on every line load (1.0D 777 psi, over fr; 1.0D + 0.6W suction 536 psi, under it) and the 40 ft
     spandrel with its dead load × 3.08 and live × −0.5 (1.0D 628 psi over fr = 581 psi; D + L and D + 0.75L under
     it): Eriksson cracks no stage of the combinations under fr (f = 0) although their dead stages' own end stress
     is over fr - the term-only gate gave f_3 = 0.477 / 0.046 there, total deflection 0.85 % / 8.46 % off; now f_k
     within 5e-6 and total deflection within 0.01 % at every point. An uplift that leaves the combination over fr
     (dead × 1.25, suction −36 plf: 696 psi) cracks its dead stages as 1.0D does (f_2 0.579491, f_3 1: exact); its
     transient stage (Eriksson 0.28021) follows the sub-item "A transient stage that does not sag" below (now
     exact; dt_solver had 0). An L beam with a 4 in topping, Dnc ×
     1.04 and Dc × 0.15 (topping stage 0.408926 in its six transient combinations, 0 in 1.0D) and the girder with
     dead × 2.1 and wind × 2 (0.6D + 0.6W: f_3 0.332319, suction twin 0) match too. Verification case "T-Spandrel
     40ft dead x3.08 live x-0.5". The untopped L beam's Dnc stage is 1.8e-5 high (0.012448): Eriksson's own
     load-case moments at midspan are 1.27e-5 below w·L²/8 for the self weight and the Dnc line load alike (its
     reactions 6.4e-6 below w·L/2, its midspan moment a further 6.2e-6 below what they give), and f moves by the
     change of the whole dead moment over the stage's (312 / 18.6e6 lb-in); with Eriksson's moments the rule gives
     0.0124295 (Eriksson 0.0124297).
     Eriksson's `Cracking.CrackingMoment` (the same in every combination, unfactored loads) is staged the same
     way, max(Sb,nc·(fr + fpe), Mnc + Sb,c·(fr + fpe − Mnc/Sb,nc)): where the non-composite load alone cracks
     the precast its cracking moment is the precast's own (exact at every sagging point of every case but the
     stadium riser - unsymmetric, not found - and "DT 50ft dapped modified"'s dap section cut; at hogging
     points Eriksson still reports this bottom-fibre value, dt_solver its top-fibre one). dt_solver: the
     staged cracking moment with `cracked_prestress = "eriksson"` (the 60 ft girder's midspan Mcr from 2378.8
     to Eriksson's 2514.9 kip-ft, used in 1.2 Mcr ≤ φMn), the ledge-top start of the live stage with `live_defl_cracked = "bilinear"`,
     the cracked dead-load stages (`_dead_stage_cracking`) with those and `total_defl_dead = "combination"`
     (.ebf imports; JSON / GUI models keep the uncracked dead-load deflection with a message). Verification
     cases: "T-Inverted T 60ft nodnc dc10", "T-Inverted T 60ft nodnc live25" and "T-L Beam 60ft fc7000 dnc15"
     (the probes above; were 7.7 %, 7.5 % and 9.4 % low in total deflection), "T-L Beam 60ft untopped dead17"
     and "T-Spandrel untopped Dnc cracked" (the untopped Icr above; make_api_cases.py); `verify_all.py` checks
     every stage's f_k (0.001), the cracking moment (0.1 %) and, on girders, L beams and spandrels, the live and
     total deflection at every point of every combination (0.1 %). (Resolved) Where the dead load has cracked
     the member before the live stage - the Dc × 0 probe ("P IT dc0": Eriksson's live-stage f 0.9930 for D + L
     where the stage rule gives 1; total 0.17 %, live 0.67 % off) and the untopped probes above (f1 and f3
     exact, the live stage not: the double tees with 10 plf of Dc, f = 0.958 / 0.944 with Dnc 1320 plf and
     0.695 / 0.594 / 0.898 with 1560 plf; the spandrel without Dc 0.58 / 0.56, with Dc = 0.5 D 1 / 0.52; all 1
     in dt_solver, total deflection 0.8–9.5 % off and live up to 78 %) - the prestress and the non-composite
     dead load alone exceed fr, and Eriksson measures the live stage from zero stress: the rule of the next
     sub-item, whose gate counts the whole non-composite dead load. f_4 now within 1e-6 on all of them, the
     live and total deflection within 0.002 % at every point, but the total deflection of the two double-tee
     probes that keep the template's topping flag (3.5 % / 2.1 % off, were 2.7 % / 1.6 % with f_4 = 1; their
     ToppingType-None twins exact): open, their dead stages. An upward transient load and a combination without
     one (1.0D): the sub-item "A transient stage that does not sag" below. A dead-load stage without load is
     reported as 1 once the member is cracked (no deflection depends on it; not compared).
   - (Resolved for .ebf imports) Strands above the centroid, the prestress tensioning the bottom ("PR SP
     strands top", r2 probe: live deflection 332–360 % and total 171 % off, f 0.50 off). Two rules: the
     cracked-I floor above, and the start of the live-load stage. At a point where the prestress and the
     whole non-composite dead load - self weight, topping weight and Dnc, the stage's start (item 18's lateral
     term where the stage's end cracks the bottom; the combination's dead-load factor on every dead load) -
     already exceed fr at one of the vertices below the composite centroid, Eriksson measures the live stage
     from zero stress, f_4 = (σe − fr)/σe; elsewhere by the stage rule above. The dead-load stages keep the
     stage rule (f_3 = 1 on these members, where zero stress would give 0.32–0.55). Found on the probe and 12
     Eriksson variants of it (Dc × 0, 0.25, 2, 3; live × 1.6, 1.8, 1.9, 2; Dc × 0 with live × 2 and × 2.8; stem
     strands at 46–54 in, where they precompress the bottom, with Dc × 2.5 and × 4): f_4 to 1e-6 in all 26
     loaded combinations - zero start in the span (0.394077–0.649014, the stage rule gives 1), the stage rule
     0.94·L from the start, where the prestress and self weight stay 5–34 psi below fr (1 in the D + L of live
     × 2 and Dc × 3, 0.861662 with Dc × 0 and live × 2.8), the stage rule throughout with the strands at
     mid-height. Ruled out: the prestress alone as the gate (Dc × 0, live × 2.8: 577 psi < fr = 581 psi at
     0.93·L, yet zero start there), the stage's start stress σs (live × 2: σs = 603 psi > fr at 0.94·L, yet the
     stage rule there), a negative eccentricity alone (the mid-height strands), and the live factor. These
     probes have no Dnc and no topping; first fitted with the self weight alone in the gate, the round-3
     holdouts put the whole non-composite dead load in it: the suite spandrel with its ledge dead load
     non-composite (f_4 0.682295 for D + L; 43 % / 20 % off in live / total deflection with the self weight
     alone), a topped 50 ft inverted tee with 16 strands in the top 10 in of its stem and no Dnc / Dc (the
     topping weight: 0.910836 / 0.871412, 9.3 % / 3.6 % off), an untopped 50 ft L beam with the same strands
     (Dnc × 0.2, wind and 0.6D: 0.702720 / 0.681651 / 0.631510 / 0.698934 / 0.540352) and a topped double tee
     with one strand per stem (the floor) - f_4 within 1e-6 and the live and total deflection within 0.005 %
     at every point - and the corpus Dc × 0 probe and the untopped probes of the Open item above (bottom
     strands, cracked by their Dnc) follow. Eriksson's f is the max over its in-place analysis points: the
     inverted tee's transfer-only points (x/L 0.1198, 0.1199, 0.1202 and their mirror images, which
     dt_solver's in-place stage also runs when `verify_all.py` passes it Eriksson's transfer and in-place
     points) would give 0.913309 for D + L, Eriksson's in-place point 0.12·L gives its 0.910836. dt_solver:
     `DoubleTeeSolver(dt, locations, inplace_locations)` - `verify_all.py` passes Eriksson's in-place points,
     and the in-place cracked fractions (live and dead-load stages) are maxima over them (every station when
     None, as from the CLI and GUI); no other suite or corpus row moves. With the floor and this rule the live
     and total deflection of every probe are within 0.08 % at every point, but those of Dc × 0.25 and of the
     mid-height strands with Dc × 2.5, whose composite-dead stage Eriksson reports cracked (1 / 0.192642)
     where its stage rule gives 0 (total 14 % / 18 % off; with Eriksson's f_3 within 0.08 % too: another rule).
     The empty live stage of the 1.0D combinations also comes out from zero stress on these members
     (0.322496; reported and compared since the next sub-item). Verification cases "T-Spandrel 40ft strands
     top" (the 40 ft spandrel with its stem strands at 80–88 in, loads × 1.2: f_4 = 1 for D + L from the stage
     rule near the ends, 0.645989 for 0.75L from zero at midspan, CompositeCracked at the floor at 114–120 of
     122 points; was 149 % / 126 % off in live / total deflection and f 0.35 off, now within 0.005 % at every
     point), "T-Spandrel 40ft strands top dnc" (the same with its ledge dead load non-composite) and
     "T-Inverted T strands top" (the topped inverted tee above; 0.0046 off in f with the transfer-only points).
   - (Resolved for .ebf imports) A transient stage that does not sag: an upward transient load (wind suction
     entered negative, uplift live load, an upward wind point load) and a combination without transient load
     (1.0D). Eriksson's f_4 is the stage rule at the END of the stage, whatever the sign of its moment: at a
     point whose end stress σe (bottom, with item 18's lateral term where σe > fr) is over fr,
       - from zero stress, (σe − fr)/σe, where the gate of the sub-item above holds (the prestress and the whole
         non-composite dead load alone exceed fr at a vertex below the composite centroid);
       - elsewhere 1: the stage starts and ends cracked (the dead load cracked the point, its composite stage
         or the combination's whole dead load; (σe − fr)/(σe − σs) has σs ≥ σe there);
     and nothing (0) at points where σe ≤ fr, even if the stage started cracked. A downward stage keeps the
     rules above. Found black-box: the untopped 50 ft L beam cracked by its Dnc × 2.9 (round-3 holdouts) with a
     20 / 40 kip upward wind point load at midspan gives 0.552156 / 0.481083 in 1.0D + 0.6W, falling from its
     empty 1.0D stage's 0.569296 as the uplift lowers σe (dt_solver had 0.246979 / 0 from the downward line
     wind's ends alone; total deflection 0.25 % / 2.75 % off), and the eccentric-strand inverted tee with dead ×
     1.25 and a −36 plf suction 0.280210 (1.0D 0.294230; had 0). Confirmed on new Eriksson probes, one input at
     a time: with the gate met, the L beam with the uplift at 0.3·L (40 / 80 kip: 0.539397 / 0.446659), a line
     suction of −600 plf (0.457521) and −3000 plf with live load (1.0D + 0.75L + 0.45W + 0.75R: 0.319549), the
     untopped 50 ft double tee with Dnc 1560 plf and live × −0.3 / −0.6 (0.424607 / 0.429914, 0.402352 /
     0.413691) and the top-strand spandrel ("T-Spandrel 40ft strands top", live × −0.3: 0.319261 / 0.361362) -
     f_4 within 2e-6; without it, "T-Inverted T 60ft nodnc dc10" (cracked by its Dc) with a suction of −50 /
     −100 / −150 / −200 plf and the 40 ft spandrel with dead × 3.5 / × 4 (its composite ledge loads crack it)
     and live × −0.15 / −0.3: Eriksson 1 in every upward combination left over fr, where the zero-stress start
     would give 0.05–0.44 and the stage rule 0 (dt_solver had 0); −300 plf on the girder and D + L of the
     spandrel with dead × 3.5, live × −0.3 end under fr: 0 (as the round-3 spandrel with live × −0.5). Total
     deflection: the gate-met probes 1.9–4.0 % (L beam) and 12.7 % (spandrel) off before, the others 1.2–4.0 %
     (girder) and 13–24 % (spandrel; live 89–91 %), all within 0.012 % now at every point. The empty stage
     (1.0D, no deflection depends on it): the same rule reproduces Eriksson's percentCracked in 812 of the 814
     corpus combinations without transient load (628 at 0, 134 at 1 - the inverted tee and spandrels cracked by
     their composite dead load -, 52 between: 0.425193 on "T-L Beam 60ft fc7000 dnc15", which item 18 had left
     unexplained, 0.322496 on the top-strand spandrels, 0.569296 / 0.294230 above, double tees, L beams); the
     other 2 are the unsymmetric stadium riser (0.720253, item 18's biaxial branch, not modelled: dt_solver
     reports no f there). dt_solver: `_stage_crack_ratio(..., live=True, flat=True)` for the transient stage at
     points where its moment is not sagging, with `live_defl_cracked = "bilinear"` (.ebf imports; the "pci"
     default keeps f = 1 where the sustained load alone cracks a point without transient moment, nothing for an
     upward one), and the stage-4 fraction of a 1.0D combination is reported (`stage_cracked_fraction`) and
     compared by `verify_all.py`'s f_k row. Verification cases "T-L Beam 50ft untopped dnc x2.9 wind uplift 40"
     (the holdout above) and "T-Spandrel 40ft dead x3.5 live x-0.3" (f_4 = 1 for D + 0.75L + 0.75R, D + L under
     fr; was 89 % / 21 % off in live / total deflection).
   - (Resolved for .ebf imports, one boundary open) A transient stage that cracks the topping: where a
     combination puts the TOP of the composite topping over the topping's fr, 7.5√f'c,topping (item 33's
     topping tension; an upward transient load on a topped member), and the precast there is not Class C (its
     tension ≤ 12√f'c), Eriksson's stage fractions at that point take the topping's fr in place of the
     precast's - still on the precast's bottom stresses, with item 18's term where the stage's own end is over
     it - and its dead-load stages are not gated by the combination's whole bottom stress (the gate above, "no
     dead-stage cracking at the point" where it is ≤ fr: the point is cracked at the top).
     The transient stage there: from zero stress, (σe − fr,top)/σe, where the prestress and the non-composite dead
     load alone exceed fr,top at a vertex below the composite centroid, 0 where σe ≤ fr,top; elsewhere 1 if
     the combination's prestress and non-composite dead load exceed fr,top somewhere along the member (its
     bottom cracks under the dead load), else 0. Class C points keep the precast's fr and the rules above.
     Found black-box on the L beam "T-L Beam 60ft fc7000 dnc15" with a line suction of −1200 plf (1.0D + 0.6W
     (suction): topping 493.1 psi > 474.3; Eriksson f = 0.157175 / 1 / 1 / 0 where dt_solver had 0 at every
     stage, total deflection 11.9 % off; with a 3000 psi topping 0.186689, 13.4 % off), Dnc × 4/3 and −1400 plf
     (0.385981 / 1 / 1 / 0.542112 = 1 − fr,top/(σe + term); was 0.334163 / 1 / 1 / 0.394271) and a 130 kip
     upward wind point load at 0.2 L (the topping cracked only at x = 130–173 in, where the gate fails: f_4 = 1),
     and on "T-Inverted T 60ft fc7000" with Dnc × 2 and −1320 plf suction (1.0D + 0.6W (suction) Class C at
     midspan: the precast's fr, 0.613949 / 1 / 1 / 0.797754 as before; 0.6D + 0.6W (suction) Class T: 0.284130 /
     1 / 1 / 1, was 0 everywhere, total deflection 25.5 % off); −1100 plf leaves the topping under its fr (440.5
     psi) and every stage at the rules above. Confirmed on new Eriksson probes with predictions written first:
     the inverted tee with its own Dnc and −1320 plf (0.203773 / 1 / 1 / 1; 16.1 % off before), the L beam with
     −1400 plf (0.157175 / 1 / 1 / 1; 11.4 % off), the topped 50 ft double tee with 1200 plf Dnc and live × −4
     (1.0D + 1.0L 0.042523 / 1 / 1 / 1, 1.0D + 0.75L + 0.75R 0.042523 / 1 / 1 / 0; dt_solver had 0) and with its
     own Dnc (live × −4: the Dnc never cracks the bottom against fr,top, every stage 0 although the topping
     cracks at 822.6 psi). One earlier probe refuted a first candidate (the zero-stress start for any sign of
     σe gave f_4 = 1 on the double tee with live × −2.5, Eriksson 0: σe < 0 under the gate). The 0.6D + 0.6W
     (suction) combinations of the L beams, whose dead load never cracks the bottom against fr,top, stay 0 as in
     Eriksson; the cantilevers whose composite dead load cracks the topping over the support (item 33's corpus
     probes, "DT 60ft cantilever topping5 fc3000 tip80", "... fc8000 tip62") too. f to 1e-6 in 21 of the 22
     topping-cracked combinations probed, total deflection within 0.01 % at every point of the L beams and
     inverted tees (the double tees have no deflection rows along the member). Open: Eriksson's per-point Class C
     boundary - on the inverted tee with Dnc × 1.3 and −1320 plf its ServiceClass is T at x/L 0.39 / 0.61 where
     its own precast tension, 1009.27 psi, exceeds its Class T limit 1003.99 (C from 1039.68 psi at 0.40):
     Eriksson takes the topping's fr there (f_1 0.377140, f_4 0.530017), dt_solver (Class C) the precast's
     (0.369375 / 0.513980; total deflection 0.51 % off, 0.14 % with the branch's lower f_4 offsetting the low
     f_1); with the Class C test moved past that point both match (f to 1e-7, deflection 3e-6) - the rule holds,
     the class boundary is not found. dt_solver: `_topping_crack_fr` / `_nc_dead_cracks_topping` in
     `_stage_crack_ratio`, with `live_defl_cracked = "bilinear"` (.ebf imports; the "pci" default and JSON / GUI
     designs unchanged). Verification case "T-L Beam 60ft fc7000 dnc15 suction -1400" (the L-beam probe above:
     f_4 = 1 in 1.0D + 0.6W (suction), 0 in 0.6D + 0.6W (suction) whose topping also cracks).
   Probe and fitting scripts: the session scratchpad (not kept in the repo).
18. (Resolved) L beams, and the cracked fraction's lateral prestress term (L beams, inverted tees,
   spandrels). Eriksson bends the L beam about its horizontal
   centroidal axis with Izz alone, for loads and in the cracked analysis: its load deflections are Izz
   bending (not I_eff = Izz − Izy²/Iyy, not the principal axes; reproduced to 0.0001 % at every point), and
   its `CompositeCracked` properties at a cracked point are those of the no-tension section clipped at a
   horizontal neutral axis (Izy reported 0; its Cx, Iyy, area and centroid follow). dt_solver does the same:
   the cracked analysis (item 17's for .ebf imports, item 8's staged fibre model otherwise) runs for L beams
   (only the stadium riser's `unsymmetric_bending` stays elastic). One rule concerns the cracked fraction of
   inverted tees, L beams and spandrels whose prestress is off the vertical centroidal axis (every L beam and
   spandrel, inverted tees with an eccentric strand pattern; only these: see the hollow core below):
   Eriksson's cracked fraction f (`percentCracked`, item 2) adds to the
   bottom-fibre stress the lateral bending of the prestress, P·(xc − xp)·(xv − xc)/Iyy at the worst bottom
   corner xv (transformed precast section with the strands bonded at x; xp the lateral line of the prestress
   force, the bonded strands' x weighted by their force A·fse·(transferred fraction) as their height ycg is;
   Izy not coupled; item 17's stage rule adds it at every vertex of the start state too), at the points the
   service stress alone already cracks (fb > fr: the combination's whole service stress, dead and transient
   load, also in item 17's dead-load stages of that combination); its reported service
   stresses and `CrackingMoment` leave the term out. Found on "T-L Beam 60ft fc7000" (its Mcr' = Ma − f·Ml is
   25.21e6 lb-in against its CrackingMoment 26.64e6, the same in every combination) and four Eriksson variants
   of it (live × 1.5, untopped, topping f'c 6000, no Dc): f reproduced to 1e-6 in all 18 cracked combinations,
   and 0 in the others (also with no Dnc, and where the term alone would crack: the no-Dc variant's 0.75L
   combination, "T-L Beam point loads"); it holds on new L-beam sections, with the strands' lateral
   eccentricity of either sign, and on an inverted tee with an eccentric bottom row (holdouts: f to 1e-6 in
   all 9 cracked combinations; verification case "T-Inverted T eccentric strands"). On these members every
   strand has the same pull, so force and area weighting agree. On spandrels they do not: the ledge strands
   carry 0.11 of fpu against the stem's 0.70, which moves the force's line 1.36 in toward the stem side of the
   area centroid on the 40 ft spandrel. Eriksson's f on cracked spandrels (Class C) needs, at midspan,
   236.76 / 95.33 / 266.49 / 244.46 psi more bottom stress than the service stress on four probes built from
   the 40 ft spandrel with its loads × 2.2 - ledge pull 0.11; all pulls 0.70 (where force and area weighting
   coincide); a 10 in stem with a 6 × 16 in ledge, ledge pull 0.25; the stem on the right, ledge pull 0.30 -
   and the term gives 236.755 / 95.324 / 266.495 / 244.451 psi (area weighting: 82.4 psi on the first). The
   probes also showed that a one-column strand group sits midway between its left and right column
   locations (Eriksson's transformed Cx and Iyy; item 24). Then, on a new spandrel built for the check ("T-Spandrel 36ft cracked stem
   right": 9 in stem, 7 × 12 in ledge on the left, pulls 0.75 / 0.65 / 0.15, a one-column ledge group with
   different column locations, f'c 7000, loads × 1.5), Eriksson needs 173.102 psi and the term gives
   173.101 psi (area weighting 81 psi, at the other corner). Verification cases "T-Spandrel 40ft cracked"
   (the first probe) and "T-Spandrel 36ft cracked stem right" hold f to 4e-6 and the live and total deflection
   to 0.007 % at every point (live 16–30 %, total 14–25 % off before, f 0.15–0.23 low). The fb > fr gate
   holds on spandrels too: "T-Spandrel 40ft" / "fc8000 heavy" are 20 / 47 psi under fr where the term
   (235 / 237 psi) would crack them, and Eriksson's f is 0. The term is 0 for strand patterns centred on the
   section, and dt_solver applies it to inverted tees, L beams and spandrels only: on a hollow core slab with
   its strands off centre (holdouts "HO5 HC asym", 7 strands from 6 to 69 in on the 96 in slab, loads × 0.5
   to 1.0) Eriksson's f is not this term - at midspan it needs −37.7 psi in one combination and at least
   +49.7 psi in the other, so no single added stress fits, and the term (+203.6 psi) gave f 0.67–0.70 high
   and the live deflection 142–152 % off. Without it f is 0.25–0.29 high there where Eriksson's is below 1
   (open: Eriksson's rule for an off-centre hollow core is not found; hollow-core patterns are normally
   symmetric, where the term is 0 and f matches). Two limits of the same f: a combination without transient load
   (1.0D) on a member its sustained load alone cracks has f = 1, (Ma − Mcr)/Ml → +∞ (Eriksson's
   percentCracked in the 1.0D combinations of "T-Inverted T 60ft fc7000" and of spandrel holdouts with the
   dead load × 3.0–5.5; no deflection depends on it). Not where the prestress and the non-composite dead load
   alone crack the member: the 1.0D combinations of "T-L Beam 60ft fc7000 dnc15" (cracked by its Dnc, lateral
   term 137 psi) report 0.425193 = 1 − fr/(σb + lateral term), the empty stage from zero stress (item 17's
   sub-item "A transient stage that does not sag", which also covers upward transient loads; dt_solver
   reports and compares these with the .ebf import's options); and an
   unsymmetric (laterally unrestrained, untopped) section takes its Mcr from its biaxial stresses, the moment
   at which the first vertex reaches fr, as its service stresses are (the Class U stadium riser: f = 0 as in
   Eriksson, was 0.22 from the Izz-only bottom stress). This riser rule is approximate (open): the template
   riser is all-lightweight (λ 0.75), and on it with its loads × 2 and × 3 (holdouts, Class C) f is
   0.018–0.036 high in every combination with fr = 7.5λ√f'c (Eriksson's implied Mcr, Ma − f·Ml at midspan,
   2.1 % above the first-vertex one: 2568.5e3 vs 2514.6e3 lb-in) and 0.066–0.132 low with item 23's fr
   without λ (first-vertex Mcr 2769.1e3), which the .ebf import uses - that fr is confirmed on the
   sand-lightweight inverted tee, where fr with λ puts f 0.19 off. Neither fits (the first-vertex rule
   would need fr ≈ 6.0√f'c); also not: Izz only +18 %, Izz plus the lateral term +12.7 %, gross biaxial
   −2.5 %, its CrackingMoment 2732.9e3. The riser's deflection stays elastic either way (item 17). Load
   eccentricity plays no part (probed). Ruled out on the way:
   I_eff/yb·(fr + fpe) (+0.9 %), gross moduli (+3.5 %), the full biaxial prestress stress with Izy at the
   corner (+11.7 %), NC-only moduli, principal-axis moduli, a scaled fr; on spandrels area weighting (82 psi
   of 237) and the biaxial prestress stress minus the Izz-only one (105 psi). dt_solver applies it with
   `criteria.live_defl_cracked = "bilinear"` (.ebf imports) only; verify_all's f_k row checks f on every
   section, its live / total rows on the inverted tees, L beams and spandrels (deflection at every point).
   Live deflection of the 60 ft L beam −14.6 % → +0.40 % with this rule and the staged Icr of item 8
   (0.3–0.8 % below Eriksson's CompositeCracked.Izz), → 0.000 % with item 17's cracked analysis (total
   −3.4 % → 0.000 %; live and total within 0.001 % at every point of every combination). Δfps at the L beams'
   cracked points (Class T, so not checked by the crack-control rows; no Class C L-beam case exists) is
   within 0.015 % with item 17's analysis ("delta fps (all Class C points)").
19. (Resolved for .ebf imports) Flexural strength of girders, L beams and spandrels: φMn along the member was
   0.1–0.9 % off (inverted tee untopped 0.92 %, spandrels 0.18 %, L beams 0.15 %), and the summary φMn / fps
   up to 0.23 %. Found by probing Eriksson (variants of the inverted tee and DT cantilever built through its API;
   per-point `Strength.Flexure.Ap`, `Fps`, `PrestressDepth`, `NeutralAxisDepth`, `Mnz`, `ResistanceFactor`);
   four rules, each a criteria option set by the .ebf import:
   - Strand curve (`strand_curve = "eriksson"`; JSON default "pci"): Eriksson's StrandCurve_PCI is Eps·ε up
     to fpy = 0.9 fpu, then fpu − 0.04/(ε − ε0) ksi with ε0 = fpy/Eps − 0.04/(fpu − fpy) (the PCI power branch
     shifted to meet the straight line at fpy), with ε1 = fse/Eps. Exact (Ap·Fps and prestress depth to 4–5
     digits at Eriksson's c, fully developed strands) on one-row and two-row probes with Eps = 25 000 / 27 000 /
     28 500 / 29 000 / 30 000 ksi, pulls 0.70 / 0.78 and f'c 5000 / 8000; the PCI formula with 28 500 ksi is up
     to 0.5 % off on the same probes (its linear branch ends at 0.0086 whatever Eps).
     The curve gives no stress at a net compressive strain (ε1 + εc ≤ 0: a low-pull strand whose prestrain
     the compression zone overcomes), where the PCI formula gives Eps·ε, a compression; the strand still
     displaces concrete over its developed area (next rule) and Eriksson's `Ap` counts that area. Found on
     the r2 set-back spandrels ("PR SP strands bottom / top", "HC SP topped setback"): their 0.11-pull ledge
     strand (fse ≈ 25 ksi), 2 in above the bottom, lies in the hogging compression zone past a bearing set
     back 36–40 in (ε = −0.0005 to −0.0010). At Eriksson's own c (x = 34 / 38 / 39 / 40.8 in) dt_solver's
     Ap·Fps and prestress depth then equal Eriksson's to 1e-8 and 5 decimals, and the force balance closes to
     0.1 lb (at x = 40.8 in the strand at Eps·ε over its whole area left 3.5 kip, over its developed area
     1.0 kip; at no stress but displacing no concrete 0.3 kip, or over its whole area 0.5 kip). Hogging φMn
     was 0.40 % off (tension depth 7.058 in, Eriksson 6.999),
     and through the hogging shear d of item 5 Vc / Vcw / φVn 1.43 % (untopped, d = the tension depth,
     83.16 vs 81.98 in) and vuh / Av / φVnh 0.30 % (topped, d = h + depth, 0.38 in deep); all now ≤ 0.0025 %.
     Confirmed on new Eriksson probes of "PR SP strands bottom": ledge pull 0.20 (ε = +0.00009 at that strand:
     its 2.6 ksi kept, balance exact), 0.05 (ε = −0.0011: φMn 0.74 % → 0.0005 %) and every strand at 0.70
     (nothing at a compressive strain: 0.0005 % with or without the rule, so the development zone was not the
     cause); a topped variant at 0.05 (vuh / Av / φVnh 0.52 % → ≤ 0.0006 %, φMn 0.10 % → 0.0002 %); and in
     sagging, fully developed, the spandrel's stem rows at pull 0.11, whose top row lies in the compression
     zone at a compressive strain (φMn 0.67 %, fps 3.2 %, Vc / Vcw / φVn 5.8 %, Vci 3.5 % → ≤ 0.009 %). On
     the 227-case corpus every changed row improved (21 rows; the set-back spandrels' φMn 0.03–0.07 % →
     ≤ 0.0025 %, "T-Spandrel setback pads" 0.068 % → 0.0007 %). Suite cases "T-Spandrel stem rows pull 0.11"
     and "T-Spandrel setback 40 ledge pull 0.05" (FAIL without the rule) pin it.
   - Steel inside the compression zone (`comp_zone_steel = "eriksson"`; JSON default "none"): in equilibrium
     Eriksson takes, off every bar and strand above the neutral axis, the stress of the concrete at its level
     on a Popovics curve f = f'c·n·r/(n − 1 + r^n), r = ε/0.003, n = Ec/(Ec − f'c/0.003), over the developed
     area (A·f_dev/fpu for a strand) - the displaced concrete for a compression bar, but also off a strand's
     tension, which raises φMn (not conservative, item 12). Its reported Ap·Fps and prestress depth keep the
     strand's own stress. Seen as an extra compression at exactly the depth of the top strands (probes with
     them at 1 to 20 in below the top: 2.000 / 7.000 / 1.000 / 4.000 / 8.000 / 12.000 / 14.000 in) and none
     without steel above c; the implied stress follows Popovics within 0.0003 f'c (f'c 5000 and 8000, ε 0.00016
     to 0.0027). In hogging (bottom compression zone) Eriksson takes the topping's concrete for this stress when
     the member is composite (DT 60 ft cantilever: the force balance at Eriksson's c closes to 0.0007 kip at
     20 points with the topping's f'c 4000 / Ec, 18 % off with the precast's).
   - φ in the transition zone with undeveloped strands (`phi_dev_transition = "interpolate"`; JSON default
     "min"): φ = 0.65 + (φdev − 0.65)·(εt − 0.002)/0.003, i.e. ACI 21.2.2 interpolated up to the development φ
     of 21.2.3 (lower than the lesser of the two; untopped inverted tee at x/L 0.27: 0.8470 vs Eriksson 0.8474,
     the lesser-of rule 0.8571).
   - Weighting of the strands' development φ (`phi_dev_weight = "area"`; JSON default "force"): by the
     developed area A·f_dev/fpu, not by force (exact at every point of the inverted tee's development zone;
     force weighting 0.0004 low).
   - Summary strand stress (reporting only, no option): Eriksson's summary Fps is its `Strength.Flexure.Fps`
     at the controlling flexure point (largest Mu/φMn), from the analysis that governs there - the hogging
     one where the controlling Mu is negative (an overhang, the span next to a set-back bearing, a
     cantilever). Its `Strength.Flexure.Ap` is the developed area Σ A·min(1, f_dev/fpu) over every bonded
     strand at the point (past its debond point, whatever its strain: the strands in the compression zone
     count too; f_dev is the development ramp of item 4, the debonded strands' lengths doubled), the same in
     sagging and in hogging, and `Fps` is the strand force over it (each strand at its developed
     strain-compatible stress, without the displaced-concrete term above). Both flexure analyses return
     `T`, `fps` = T / area of the strands present, `Ap_dev` and `fps_dev` = T / Ap_dev; the summary carries
     `fps_at_util` (T / Aps), `fps_dev_at_util` (Eriksson's Fps), `Ap_dev_at_util` and `flexure_hogging`
     from the hogging analysis where the controlling Mu < 0. dt_solver took the summary fps from the sagging
     analysis wherever hogging governed: 59 - 115 % off on the ten corpus cases where it does (L beams and
     inverted tees with overhangs and set-back bearings - "HO LB 45ft overhang54", "HC IT overhang torsion",
     "PR LB heavy overhang" ... - and the DT cantilever with an 80 kip tip load), now within 0.0001 %.
     Eriksson's hogging Ap is neither the strands below the neutral axis (0.868 in² on "HO LB 45ft
     overhang54" at 486 in) nor the strands past their transfer length (4.991 in²): it is 3.5803 in², the
     23 strands 54 in from the end at f_dev/fpu 0.7173; on the DT cantilever 1.3464 of 1.530 in² (two strands
     debonded, 36 in into their doubled transfer length, at 0.40); on the suite case "T-Inverted T overhang
     hogging" (10.5 ft overhang, Mu/φMn 0.941 in hogging at the end bearing) 6.3171 of 6.944 in² (four
     strands debonded 96 in, 30 in past their debond point, at 0.278; 28 fully developed), and 5.9306 /
     5.8475 / 4.9099 in² at 503 / 505 / 530 in. Ap matches within 4e-7 at every one of the 1210 hogging
     points of the 62 corpus and suite cases that have them, Fps within 2e-6 at every hogging point of the
     girders, L beams and double tees among them. On spandrels a low-pull strand near the bottom can be
     under a net compressive strain at a hogging point: Eriksson's Fps·Ap there is the strand force with that
     strand at zero stress (at its own neutral axis 305.102 kip on "PR SP strands top" at 40.8 in, 284.932 kip
     on "T-Spandrel setback pads" at 46.8 in) - the strand curve's rule above (no stress at a net compressive
     strain), without which Fps is up to 1.4 % off there; with it every hogging point is within 2e-6. The
     summary shows it where a spandrel's controlling flexure point is hogging: the round-3 holdouts "HX SP
     overhang hogging" and "HX SP overhang hogging 84" (the end bearing 60 / 84 in from the end, a 40 / 30 kip
     tip load; Mu/φMn 1.09 in the overhang's hogging zone, 0.11-pull strands near the bottom) have their
     summary Fps 1.18 % / 1.19 % off without it and exact with it (the corpus and suite spandrels control in
     sagging). verify_all compares `fps_dev_at_util` with Eriksson's
     summary Fps as it is (it used to rescale Eriksson's Fps by its Ap over the strands past their debond
     point and compare the sagging fps).
   Result: φMn along the member within 0.006 % on every girder, L beam and spandrel (0.0003 % on the DT
   cantilever's hogging zone, was 0.55 %, with item 20), summary φMn and fps within 0.0001 % (fps: Eriksson's
   own Fps, above; with debonded strands at the controlling point verify_all once divided the force by the
   whole Aps, 17 % off on the r2 discovery case "T-L Beam D7 24ft heavy ledge stirrups" with the forces
   equal), Mu/φMn within 0.0007 %, discrete-point φMn within 0.0007 %. The stadium riser (biaxial bending,
   inclined neutral axis) stays within 0.042 %.
   Two probe-only differences seen here (a debonded strand's developed fraction at pull 0.60, 0.981 in
   Eriksson vs 0.987, and stacked strand groups transferring one strand less near the ends) were both the
   strand numbering of item 24: the probe's group ID texts did not count the strands in order, so Eriksson
   debonded other strands. Read its way, both probes match (φMn along the member within 0.002 %).
20. (Resolved for .ebf imports) Development length of straight bars (`bar_cover = "section"`; JSON default
   "fixed" = (cb + Ktr)/db = 2.5 and ψt = 1.3 for bars more than 12 in above the section bottom): Eriksson
   develops each bar on its own - cb = distance from the bar centre to the nearest precast surface (a flange bar:
   the top or the underside of the flange; the topping is not counted), (cb + Ktr)/db kept within 1.0 .. 2.5,
   ψt = 1.3 only where more than 12 in of concrete lies directly below the bar (a flange bar between the stems
   has 1.0, one over a stem 1.3), ψs = 0.8 for No. 6 and smaller. Probed on the DT cantilever's top bars (bar
   centre 0.5 / 0.75 / 1.0 / 1.5 in below the top, No. 4 / 5 / 6, 2 / 3 / 6 / 12 bars across): Eriksson's
   developed area `AsTension` exact at every point of every probe and case (DT 50 ft rebar φMn 0.13 % → 0.000 %,
   DT 60 ft cantilever 0.55 % → 0.0003 %). A bar in the composite topping is developed within the topping (its
   f'c, cb and ψt), and a bar in compression over ldc (ACI 25.4.9.2) - item 30.
   Round 4 (closely spaced bars; "T-L Beam R4-04 26ft sand-LW cantilever tip top bars", three #6 top bars 4 in
   apart: Eriksson's ld 15/13 of dt_solver's at release and in place - release As provided 15.4 %, the shear
   d 0.17 % off; "T-Spandrel R4-04 60ft wall mesh partial top bars ACI", two #5 bars 3.2 in from a W4 mesh
   wire: 12.6 %; "T-L Beam R4-07", two #5 ledge bars 3 in apart: φMn 0.77 %) - two more parts of the rule,
   both `bar_cover = "section"`:
   - cb is the lesser of the distance to the nearest precast surface and half the clear distance to the
     nearest other bar or mesh wire, (distance between centres − db/2 − db'/2)/2, among the bars present at
     the bar end the development length is measured from (o.start ≤ x_end ≤ o.end: one that starts or ends
     just there counts, one that ends before it or starts after it does not; strands do not count), so the
     two ends of a bar can have different neighbours and different ld (`Solver._bar_cover(b, at)`): R4-04
     (4 − 0.75)/2 = 1.625 in, K = 2.1667 → ld × 15/13 exactly; the spandrel's bar beside the wire 3.2016 in
     away (3.2016 − 0.3125 − 0.1128)/2 = 1.3881 in, K = 2.2210 exactly. Found by the round-4 holdout "T-L Beam
     HO5 26ft bars partial overlap" (R4-04 with a #6 from 2 in to the end, a #6 1.9 in beside it from 200 in
     on, a #5 from 2 to 100 in and a #5 2 in beside that from 90 in on): counting every bar that overlaps
     somewhere along the member put release As provided 41.9 % and φMn 1.3 % off - Eriksson's developed area
     at the start is that of K 2.5 for both bars there (their neighbours start later), the #5's end at 100 in
     K 1.5 (its neighbour present there), the last #5's end K 2.5 (the first #5 gone); confirmed exactly on
     "T-L Beam HO6" (bars from 40 / 60 in, a #5 ending at 150 in where the next starts: the abutting pair
     counts, K 1.5, not 1.89 as a strict test gives; 43.7 % / 11.6 % off otherwise);
   - ld is the shorter of ACI 25.4.2.3 and ACI Table 25.4.2.2, the table's first row (clear spacing at least
     2 db and clear cover at least db: fy ψt ψe db/(20 λ√f'c) for No. 7 and larger, /25 for No. 6 and
     smaller) being 25.4.2.3 with K = 1.5 and its "other cases" row K = 1.0 - so K = min(2.5, max(cb/db,
     1.5 or 1.0)). The old floor K ≥ 1.0 is the second row.
   Probes on R4-04 without its bars (`probes.py` / `probes2.py` in the round-4 discovery scratch): three #5 3 in
   apart (K 1.9), #6 beside a #6 that ends before it starts (K 2.5: not counted), a #6 2.5 in from a top strand
   (K 2.5: strands not counted), a #4 and a #8 3 in apart (K 2.25 and, clear 2.25 in ≥ 2 db, the table's 1.5
   for the #8 - 25.4.2.3 alone gave 1.125, 33 % longer), a vertical pair, a #8 pair 2.75 in apart
   (clear 1.75 < 2 db: K 1.0, not 1.5) and a #6 pair 1.6 in apart (K 1.0), and - predicted before Eriksson was
   run - a #6 pair 2.5 in apart (25.4.2.3 K 1.1667, table 1.5): release As provided within 1e-13 at every
   point of all eight, φMn and the shear d within 1e-6. Verification cases "T-L Beam 26ft top bars spacing and
   pair" (R4-04 with a #6 pair 2.5 in apart added near the other end) and "T-L Beam 26ft bars staggered and
   abutting" (HO6: the neighbours at each bar end). Also confirmed by the round-4 holdouts on a #8 pair 1.25 in
   below the top (clear cover 0.75 in < db: K = cb/db = 1.125, not the table's 1.5), a #6 pair 1.15 in clear
   with stirrups throughout (K 1.0: Eriksson does not use the table's stirrup alternative) and a double tee's
   #5 flange bars beside the wires of a horizontal flange mesh (K 1.0 / 1.5 / 1.6 by the wire's distance).
   The same rule closes the item-30 probe "PR IT haunch and stem bars stacked" (two #6 in the haunch over
   two #6 in the stem 2 in below them: half the clear spacing (2 − 0.75)/2 = 0.625 in, K = 1.0 for both groups,
   at release too, where the haunch bars count as neighbours though they are not yet cast - the precast-only
   solver of the early stages takes the member's whole bar list for the neighbours, `_neighbour_bars`): 11 of
   its rows over 0.1 % before (release As provided 33 %, horizontal shear Av required 25.6 %, Vcw / φVn /
   φVnh 1.39 %, φMn 0.24 %), 2 with it - the summary Vs req'd (4.8 %) and vuh (2.7 %), item 31's round-off
   end moment of this member (KNOWN on its verification cases), not the bars.
   The girders discovery of round 4 found the same rule independently (item 39: its probes and holdouts,
   the verification cases "T-Inverted T bars neighbour spacing" and "T-Inverted T bars clear spacing table"),
   and that a mesh wire is developed on its cover alone (no neighbour), while it counts as a neighbour of the
   bars beside it.
21. (Resolved) Torque diagram with a bearing set back from the member end: the member is restrained against
   twist at both bearings, so a torque between them divides in inverse proportion to its distance from each,
   and a torque on the overhang goes to the adjacent bearing in full (`SimpleBeam.torque`). The torque was
   taken as the shear diagram of the torque loading, which gives the overhang torque a lever arm (the far
   bearing took −a/span of a torque applied a beyond the near one): on "T-L Beam bearing" (start bearing 6 in
   in) the torque crossed zero at 303.03 in instead of midway between the bearings (303.0 in, Eriksson's Tu
   backed out of its Zia-Hsu Tc and Ati), about 0.015 % off, At/s 0.76 % off. Probes with both bearings set
   back (L beam 18 / 9 in, spandrel 15 / 6 in): Tu now exact at every point (the L beam's
   was 14 % off before, its At/s 6.7 %; 0.46 % left, the shear d of item 9). `verify_all.py`
   checks Tu against Eriksson's `Mx` ("torsion Tu", references that carry it) and pairs Eriksson's strength
   combinations with dt_solver's by moment and torque (pattern live load gives two combinations with one
   moment diagram and opposite torques).
22. (Resolved for .ebf imports) Long-term (PCI multiplier) deflections. Found from Eriksson's
   per-point deflection components (`Service.Deflections.AllCases[i]`: PS, SW, Dnc, Dt, Dc and the transient
   cases with `deflectionMultiplier`, `deltaY`, `thetaZ`; `DeadLoad`, `LiveLoad`, `Total`) and confirmed on six
   probe members not used for fitting (inverted tees of 30, 36 and 44 ft with other strands, f'ci, f'c and
   humidity, a 20 ft spandrel at 60 % RH, a 40 ft L beam with point loads, and the 44 ft tee with roof, seismic
   and wind-suction loads and every combination on; each probe's dead profile within 0.02 %, totals within
   0.005 %):
   - (a) the in-place camber's prestress is fpj − ES − RE at the final transfer length, lt = fse·db/3000 with
     fse after all losses (ACI 318-14 25.4.8.1; ES and RE near the ends follow that lt); only CR and SH are left
     out (with mixed pulls the camber's proportional losses are kept and only lt follows the final stage; their
     fraction is of the mean pull of the strands present at x, item 3 (c)).
     dt_solver took lt from the camber-stage fse (34.4 in instead of 32.3 in on "T-Inverted T 36ft heavy",
     34.8 in instead of 32.5 in on "T-L Beam": transfer-zone curvature 6 % off); the curvature backed out of
     Eriksson's `thetaZ` matches the final lt to 0.0000 % at every point, transfer and debond zones included.
     `criteria.camber_lt = "final"` (.ebf imports); default `"camber"` (lt from the camber stress: a longer
     lt, slightly less camber, the conservative side).
   - (b) Eriksson integrates the curvature at its analysis stations only: rotation by the trapezoidal rule
     between consecutive stations, deflection by the trapezoidal rule on the rotations (1.00000 × its rotation
     on every interval; a debond point counts with the debonded strand in the section), which cuts off the kink
     at the end of a transfer length between stations. `criteria.deflection_integration = "stations"` (.ebf
     imports); default `"exact"` (integrated along the member). Every load component then matches to 0.000 %
     (self weight and Dnc of the L beams 0.0000 % at every point, +0.016 % with 400 equal steps). This holds
     only with Eriksson's own stations: `verify_all.py` passes the reference's analysis points to dt_solver;
     the CLI (`python -m dt_solver file.ebf`) and the GUI integrate over dt_solver's own stations (101 uniform
     points, x/L = 0, 0.01, ... 1, plus any user points), which gives up part of the match (holdouts: "DT 50ft
     harped 2pt" total 0.029 % with Eriksson's stations, 0.115 % with its own, 0.376 % exact; "T-L Beam
     humid50 fci3500" 0.002 / 0.054 / 0.150 %). The in-place deflections take the in-place stage's own
     stations: where the solver is given them (`inplace_locations`, as `verify_all.py` does) a point of the
     transfer stage only is left out of the integration. "T-L Beam R4-03 58ft fc10000 staggered debond
     handling" has transfer points at 59.875, 60.125 and 636 in (its debond points) that its in-place stage
     lacks (it has 60 and 61 in, not 636): integrating over both stages' points put every component 1e-6 to
     8e-6 in off (the total of 0.6D + 0.6W, 0.0095 in, 0.11 % over the 0.01 in floor); over the in-place
     points alone every component is within 1e-8 in.
   - (c) Its live-load deflection (the live check) is that of the floor live load L alone (patterns included);
     roof, wind (pressure and suction) and seismic loads of the combination count in the total only (the probe's
     1.0D + 1.0R: live 0, total with the roof). In a cracked member that L deflection is taken in the cracked
     state of the combination's whole transient load - the same cracked fraction f (`percentCracked`, item 2)
     and Icr(x): on "T-L Beam 60ft fc7000" the live deflection of 1.0D + 0.75L + 0.45W + 0.75R is exact that
     way (f 0.490284 as Eriksson's) and 16 % low with the f of L alone. `criteria.live_defl_cases = "L"`
     (.ebf imports); default `"all"` (every transient load in the live check, conservative; ACI 318-14 Table
     24.2.2 names L for floors, Lr, S or R for roofs).
   - (d) Each combination's total takes its own factors on the long-term dead-load deflections (0.6D: 0.6 ×
     SW, Dnc, Dt and Dc, the camber unscaled; a sustained roof load only in combinations with R, times that
     factor). The cracking check of the live and total deflection (Ma in the cracked fraction f and the
     cracked analysis behind Icr(x)) takes the same factors: a holdout double tee with a sustained roof load,
     Class U but near cracking ("ho_dt44_harp_roofsust_x18"), had its 1.0D + 1.0L live deflection 146 % high
     with the roof load in every combination's Ma (f 0.175, Eriksson 0) and is exact (0.0003 %, total 0) with
     the combination's own. `criteria.total_defl_dead = "combination"` (.ebf imports); default `"full"` (the
     full sustained load in every combination, in the total and in Ma). Never governs the most downward total
     of the verification cases.
   - (e) .ebf loads, found on the same probe: a roof load is case R with the combinations' R factor (transient
     when "treat roof loads as live" is on - it was merged into L, which put 1.0D + 1.0L's Mu, Vu and vuh 8 % high
     and the live deflection 61 %); wind suction acts with the sign it is entered with (downward positive, like
     pressure; it was negated); every seismic combination is run with +E and −E (Eriksson reports both). With
     these every in-place stress, Mu, vuh and Av of every probe combination matches (were 69–290 % off).
   Result: live and total deflection of every Class U case within 0.03 % (were up to 12.7 % on the harped
   double tee, 0.6–8.4 % on L beams, 1.0 % on the 36 ft inverted tee, 0.03–0.26 % on spandrels);
   `verify_all.py` holds Class U deflections to 0.1 %. On the Class T / C inverted tees the remaining
   total-deflection gap was the cracked live-load gap of item 2 to 1e-5 in (dead-load profile within
   0.002 %), closed by item 17's cracked analysis; the live and total deflection of every Class T / C member
   now match too, those cracked by their dead load with item 17's stage rule.
23. (Resolved for .ebf imports) Lightweight concrete, λ. The importer read only `CalculatedLambda`; Eriksson
   uses two λ, probed on 27 combinations of concrete type, λ method and stored values (its per-stage
   `Service.AllStresses[i].Lambda`, transfer tension limit, release-bar development, Vcw, horizontal shear and
   torsion) and confirmed on three new inverted-tee cases (normalweight with user λ 0.6, all-lightweight with a
   stale calculated 1.0, sand-lightweight with user 0.7):
   - in place (shear Vci / Vcw, torsion, horizontal shear, cracking moment, bar development) λ comes from the
     precast's `ConcreteType` alone: normalweight 1.0, sand-lightweight 0.85, all-lightweight 0.75, whatever
     `CalculatedLambda`, `LambdaCalculationMethod` or `UserDefinedLambda` hold (`Concrete.lightweight_lambda`);
   - release and the handling stages take the λ *field* (`UserDefinedLambda` when the method is user defined,
     else `CalculatedLambda`): exactly 1.0 → 1.0, exactly 0.75 → 0.75, anything else → 0.85
     (`Concrete.lambda_initial`; on their tension limits and on the release bars' development);
   - the Class U / T limits (7.5 / 12 √f'c) and the fr of the cracked live / total deflection carry no λ
     (not conservative; `criteria.lambda_rules = "eriksson"`, default `"conservative"` = λ on every tension
     limit and fr = 7.5λ√f'c as ACI 24.2.3.5; the cracked all-lightweight riser of item 18 fits neither
     fr); horizontal shear λ on 80, 260 and 500 psi (item 14); and the slender spandrel's torsion limit
     TuMax = φ·1.13·√f'c·Dw·Lc² (item 10) carries no λ either: "T-Spandrel R4-07 45ft stem right allLW
     debond" (all-lightweight) 25.000 % low with λ 0.75 and the probe "T-Spandrel PS1 sandLW slender" (a
     45 ft sand-lightweight spandrel, stem on the left) 15.000 % low with λ 0.85, both exact without it;
   - bar development λ = 0.75 for any lightweight concrete (ACI Table 25.4.2.4; sand-lightweight too);
   - creep Kcr = 1.6 for sand-lightweight (item 7) in place; the creep term of the relaxation before the
     in-place stage (item 1) takes the release concrete's: 1.6 when its λ is 0.85, else 2.0
     (`losses.Kcr_initial`; normalweight with user λ 0.6 and sand-lightweight with user λ 1.0 each had the
     release relaxation 6.6 % off, now exact);
   - the dap design takes the λ field (dapped ends section).
   Result: the three probe members from 15 / 10 / 22 values beyond 0.1 % to none (release relaxation exact
   too); "T-Inverted T sand lightweight user lambda" (sand-lightweight, user λ 1.0: λ 0.85 in place, 1.0 at
   release, Kcr 1.6 / 2.0) added to the verification cases, 19 values beyond 0.1 % before, none now; the
   holdout "ho_it40_lw85" (17.6 % off) from 15 to one (its total deflection, item 17's dead-load-cracked
   member).
24. (Resolved for .ebf imports) Which strands Eriksson analyses, and their numbers.
   - A strand counts only if the concrete reaches r = d / (2√2) beyond its centre to the left, the right,
     below and above (the four points on the boundary or inside, a core's interior not counting); otherwise
     it is left out of every result (a strand exactly on a face or corner, e.g. the L beam's stem face
     "H1b": prestress 3.7 % low, 33 values off, now none). Pinned by moving strands toward faces: the
     cut-off lies between 0.132 / 0.14 in (3/8 in strand, r = 0.1326), 0.17 / 0.18 (1/2 in, 0.1768),
     0.18 / 0.185 (0.52 in, 0.1838), 0.211 / 0.2125 (0.6 in, 0.2121) and 0.246 / 0.25 (0.7 in, 0.2475); a
     re-entrant corner counts as concrete; the top of the precast counts where a topping or haunch covers it.
   - A strand above the precast (in a haunch or topping; not physical - a pretensioned strand is cast in the
     precast) is in Eriksson's in-place analysis but not at release, stripping, transportation, erection or
     construction. In place it is in every result: the prestress force (Aps 6.944 in² against 6.51 at release
     on the corpus case "HX IT ledges10-16 nodnc live25", two 0.6 in strands at 38 in in its 3 in topping over a
     2 in haunch, the precast 34 in deep), Mzi = P (Cy_nc,gross − ycg of every strand), the in-place losses
     (ES from fcir with every strand: 10,692 psi, fcir 1,580, against the construction stage's 12,239 / 1,809),
     the composite transformed section (the topping strands at (Eps/Ec − n_top) A: CompositeTransformed.Area
     1,252.3338 = 1,223.565 + 26.6155 of the precast strands + 2.1533 = 0.434 × 4.9615 of the two), φMn, the
     cracked analysis, shear and the deflections; NonCompositeTransformed leaves them out. The earlier stages
     are the member without them, but their transfer length is the one the same stage iterates with every
     strand (release lt 35.2927 in, construction 35.342 - the precast strands alone give 34.92 / 35.05, which
     left the release P near the ends 1.0 % high). dt_solver: `criteria.topping_strands = "inplace"` (.ebf
     imports; default "none": a strand outside the precast is an input error) - the in-place stage with every
     strand, the stages before it (and the construction-stage axial shortening) from `precast_solver()` (the
     member without the topping steel, its per-stage lt taken from the full member), warned on import. Before:
     dropped, 38 rows beyond 0.1 % on each of
     "HX IT ledges10-16 nodnc live25" and its mirror "PR IT ledges16-10 nodnc live25" (in-place stresses 659 %,
     total deflection 113 %, horizontal-shear Av 100 %, final P 10.5 %); now 2 each, the summary vuh / Vs
     req'd of item 31's support round-off, as on "PR IT ledges10-16 top32" (the top strands inside the
     precast; unchanged). Verification case "T-Inverted T ledges 10-16 topping strands" (the corpus case).
   - A single strand column sits midway between the group's left and right column locations, as a one-column
     rebar group does (Eriksson's strand list, and its transformed Cx and Iyy on the spandrel probes of item
     18; the importer took the left location before).
   - Debonding and draping name strands by number, and Eriksson numbers each group's strands from the first
     number of its ID text ("21-30" → 21, 22, ...; "22-22" → 22, ...; overlapping ranges reach a strand of
     each group; a text without a dash, e.g. "21" or "", gives the group no numbers), not by counting through
     the groups. A file whose texts are stale after a group was resized therefore debonds other strands than
     the sequential count suggests: a probe with groups "1-4" (2 strands), "5-20", "21-30" debonded 4 strands
     of the third group where the sequential count found 3 (final prestress force 4.16 % and φMn 4.13 % off,
     16 values; now none). The importer numbers strands Eriksson's way (warning when the texts are not
     1..n in order); ebf_api rewrites every group's text after it adds, edits or removes a group, and
     `check()` reports stale texts.
   Verification case "T-L Beam strands near faces" (the L beam with a strand on the stem face, two 0.2 in
   from the right face, one kept at 0.22 in, and a third group whose text starts at 18 with debonding
   17 / 19 / 22 / 24): 29 values beyond 0.1 % before, none now.
25. (Resolved for .ebf imports) Topping as Eriksson analyses it (probed on the inverted tee, L beam,
   spandrel, double tee and hollow core: composite area, centroid and I at the analysis points):
   - width: with `CalculateWidthMethod` "Calculated" (0) Eriksson recomputes it whatever `Width` holds (often
     stale): the top width of the precast (girder / L beam stem, spandrel wall, tee flange, slab) plus an
     overhang min(16t, `MinimumBayWidth`, L/6) when centred, min(6t, bay/2, L/12) when aligned left / right
     or offset (t = mid thickness; inverted tee offset ±10 → 42 in, spandrel offset → 26 in, bay 0 → no
     overhang, hollow core t = 2 → 128 in, DT left → 161.5 in). "User defined" (1) keeps `Width`.
   - placement: left / right put the slab's edge flush with that face of the stem or wall (not the bottom
     flange); "offset" (3) centres it on the stem / wall, shifted by `Eccentricity` (`Topping.offset`).
   - haunch: on inverted tees, L beams and spandrels as wide as the stem / wall whatever `HaunchWidth` says
     (Eriksson resets it); double / single tees and hollow core get no haunch at all (no area, the slab not
     raised; dt_solver's section properties then match exactly).
   - a start / end thickness other than the mid thickness: Eriksson uses the local thickness; dt_solver keeps
     the mid thickness and warns.
   - hollow core: Eriksson's per-foot forces and capacities (Mu, Vu, φMn, φVn, ...) are per foot of the
     topping's width where the topping is wider than the slab, per foot of slab width otherwise. dt_solver's
     `per_foot` follows with `criteria.per_foot_width = "topping"` (.ebf imports; default "slab"; reporting
     only, no check uses it). Holdouts "HO HC right nostrand" / "HO HC center nostrand" (96 in slab, topping
     111 in aligned right / 136 in centred): Mu, Vu, φMn, φVn exactly 111/96 and 136/96 high before (15.6 % /
     41.7 %, and the harness then paired the wrong combinations: 13 / 12 values beyond 0.1 %); now every value
     within 0.1 % but Icr (0.18 %, item 17's round-off bisection stop) and, on the right-aligned slab, Eriksson's summary
     Mu/φMn 0.637, which disagrees with its own Mu and φMn (0.875, as dt_solver; open).
   Result: holdout "HO IT topping haunch" (calculated width 48 % off) from 29 values beyond 0.1 % to one (its
   Class C total deflection, item 17). Verification case "T-Inverted T topping offset" (offset 6 in, bay
   30 in, stored width 100 in and haunch width 30 in, both stale: Eriksson's width 24 + min(18, 15, L/12)
   = 39 in): 28 values beyond 0.1 % before (φMn 15 %), none now.
26. (Resolved) Topping compression. Eriksson checks a composite topping's compression on its own: its
   `AllStresses[1]` at every point are the stress at the top of the topping under the composite loads (total:
   Dc and the transient loads; sustained: the sustained ones, Dc and a sustained roof load; the precast's
   prestress and non-composite loads put none there), n_top times the composite section's stress, against
   0.60 / 0.45 × the topping's f'c (the same `CompressionTotalLoad` / `...SustainedLoad` factors as the
   precast's limits; its transfer limit 0.70 f'c plays no part in place). Its summary compression
   (`ControllingCompressionTotal` / `...Sustained`, with its limit) is the precast's or the topping's,
   whichever is the larger fraction of its own limit, chosen for total and sustained apart. dt_solver did not
   check the topping (not conservative): "T-Inverted T 60ft nodnc dc10" (Dc × 10) has 2961 psi total and
   2115 psi sustained in its topping against 2400 / 1800 psi, which Eriksson's summary flags; its precast
   (3254 / 4200, 2369 / 3150) passed. Now the topping's top stress of every point and combination
   (`topping_comp_total`, `topping_comp_sustained`; ACI 24.5.4.1 with the topping's f'c) gives the summary
   `topping_fc_total_psi` / `topping_fc_sust_psi` against `topping_fc_*_limit_psi`, a check row "topping
   compression" (fails there, with a message) and the controlling summary value Eriksson reports
   (`fc_total_ctrl_psi`, `fc_sust_ctrl_psi`, their limits and `fc_*_ctrl_in` = "precast" / "topping"); the
   precast's own check is unchanged. `verify_all.py` compares the controlling value and its limit with
   Eriksson's summary (the topping controls on "nodnc dc10", both, and "nodnc live25", total 2326 / 2400 psi:
   exact) and the topping's compression at every point of every combination (≤ 1e-7).
27. (Resolved for .ebf imports) Provided stirrup zones (Av provided mode). Eriksson reports
   `Strength.Shear.AvProvided` per foot (Av/s × 12) and its `VsProvided` = Av/s·fy·d. Found on the r2 discovery
   cases "T-Inverted T D5 40ft dapped bars cracked", "T-L Beam D7 24ft heavy ledge stirrups" and "T-Spandrel
   D15 28ft dapped stirrups" (φVn 26 %, 36 % and 37 % low: a symmetric zone longer than half the member, or
   reaching to within 12 in of its mirror, is counted twice by Eriksson) and pinned on two probes with
   non-symmetric zones, gaps and abutting zones ("T-Inverted T P1 40ft stirrup zones", "P5 40ft stirrup gaps",
   2 in point spacing at every zone end):
   - every zone covers its length (start .. start + length) and 12 in past each end, whatever its spacing
     (s = 4, 6, 8, 10 and 12 in: Z2 of P1, start 80 / end 130, credited from 68 to 142 inclusive; 12 in also
     on D5 (81.6 credited, 86.4 not, after a zone ending at 74 in) and D7);
   - a symmetric zone's mirror is a zone of its own, and where zones overlap (a zone and its mirror included)
     their Av/s add up: P1's symmetric zone 200..296 in doubled from 188 to 292 in exactly;
   - where the clear gap between two zones is under 24 in both stop at its middle and the middle point goes to
     the later zone (gaps of 10, 14 and 16 in: P5 45 / 168 in, P1 177 in; a symmetric zone 16 in short of its
     mirror is not doubled); gaps of 24 in or more keep the full 12 in (30 and 42 in seen), and zones that touch
     keep them too (P1 130 in: both zones credited from 118 to 142).
   `criteria.stirrup_credit = "eriksson"` (.ebf imports); default "spacing" (one spacing past the end stirrups,
   overlaps counted once: the stirrups a symmetric zone puts on both sides of midspan are the same bars, and a
   gap without stirrups gets no credit beyond a spacing). Result: φVn of D5, D7 and D15 within 0.1 % (were 26 %,
   36 % and 37 % off) and both probes exact. Points exactly on a boundary go either way in Eriksson by float
   noise (P1 leaves out x = 50.0 in, 12 in past the first zone 2 .. 38 in, but credits the same exact distance at
   142, 292 and 308 in). Eriksson works in fractions of the member length: the point's own fraction x/L against
   from = start/L − 12/L and to = end/L + 12/L (both inclusive), the gap to the next zone's start' tested as
   start'/L − end/L < 24/L (so a gap of exactly 24 in splits or not by float noise: "T-Inverted T H1" 150 in both zones,
   "H12" 441 in the later one only), and at a split the earlier zone stops before (end + start')/2 / L while the
   later starts at (end/L + start'/L)/2 - the middle point goes to the later zone, or to neither when the second
   form rounds up (H12 98 and 481 in, H13 97 in: Av provided 0). The r2 form in feet (x/12 against
   (start − 12)/12 and end/12 + 1) reproduced P1 and P5, whose boundary points all round-trip exactly
   (x/L·L = x), but missed 7 of 23 boundary points on the r3 holdout probes built on points that do not
   ("DT H2 60ft stirrup zone gaps" 372 in, "T-Inverted T H12 60ft stirrup boundary float" 29, 52, 98, 372, 391,
   481 in; φVn 20 to 60 % off there). The fraction form was found on H12 and predicted "T-Inverted T H13 50ft
   stirrup boundary float" exactly (13 of 13 boundary points, the feet form 8), with every point of P1, P5, D5,
   D7, D15, H1 (gaps of 23, 24 and 25 in, zones touching and overlapping, a symmetric zone 4 in short of its
   mirror and overlapping a neighbour) and H2 (double tee). Off the exact boundaries both forms agree.
28. (Resolved for .ebf imports) Class U / T / C. Eriksson classifies by its summary tension, the largest tension
   at any fibre of the precast, not the bottom (precompressed tension zone, ACI 24.5.2.1): "T-Inverted T D4 50ft
   overhang bars pattern" (top 941 psi over the bearing of a 72 in overhang, bottom Class U) and the probe
   "T-Inverted T P2 30ft unloaded fc5000" (no superimposed load: top 603 psi > 7.5√f'c = 530 psi from the
   prestress alone, bottom in compression) are Class T in Eriksson. `criteria.service_class_fibre = "any"` (.ebf
   imports; conservative); default "bottom". The class does not change Eriksson's crack control (bottom face
   only, item 15) or its cracked analysis (item 17). On a composite topping the topping's tension competes,
   each against its own limit (item 33).
29. (Resolved) Pattern live load on ledges with the eccentric live load on one side only: Eriksson repeats a
   live combination only with a pattern that differs from it and keeps some live load - the eccentric live load
   on one side removed when centric live load or live load on the other side remains. Live load on one side
   with centric live load: one variant (the centric live alone; "T-L Beam D8 48ft untopped pattern handling",
   +e side, and the probe "T-Inverted T P7 pattern live one side centric", −e side: 13 combinations = 9 + 4);
   on one side alone: none (probes "P3 pattern live one side", −e, and "P6 pattern live plus side", +e: 9
   combinations); both sides: both variants (as before). dt_solver repeated every live combination twice
   (17 instead of 13 on D8; the duplicate and the dead-only variant changed no envelope, only the bearing
   check's count). In the same probes (no wind load in the model, wind combinations included) Eriksson still
   runs every wind combination a second time with suction; the .ebf import now adds the suction twins whatever
   the wind load (P2: 9 combinations and 9 bearing results; was 6).
   The span / overhang patterns (set-back bearings) follow the same rule: a live combination is repeated with
   the live load on the span alone and on the overhangs alone only where live load L acts on both - with none
   on the overhangs the first is the combination itself and the second has no live load. "T-Spandrel R4-06
   36ft setback pads pattern Dnc" (bearings 18 / 6 in, every live point load between them): 3 strength
   combinations and 3 bearing results in Eriksson, 7 in dt_solver before (the bearing check's count); with a
   live line load over the whole member (probe "T-Spandrel PS3 pattern live on overhangs") the patterns are
   back (`Solver._span_pattern_differs`). No option, as for the ledge patterns above: the variants dropped are
   a duplicate and the combination without its live load, which dt_solver does not run for a member without
   pattern live load either (ASCE 7's "loads not acting" is not investigated in general). Not probed: live
   load on the overhangs only (the same test drops both variants).
30. (Resolved for .ebf imports) Crack-control cover of a bar or strand, the bars that count and negative limits
   (ACI 24.3.2, Table 24.3.2): Eriksson's cc for a
   bonded bar is its clear cover to the nearest precast surface, not to the tension face. Found on the r2
   discovery case "T-Spandrel D13 36ft cracked bars" (#6 bars 1.5 in from the spandrel's face at 7 in: Eriksson's
   spacing is the 12(40000/fs) branch, i.e. cc ≤ 1.13 in = the side cover 1.125 in, not the strands' 1.74 in;
   the spacing limit was 16.8 % low) and confirmed on two probes with #5 bars 1.25 in from the side faces
   ("T-Inverted T P8 60ft side bars crack control" 15.5 % → 0.0000 %, "T-Spandrel P9 36ft side bars crack
   control" 23.7 % → 0.0003 %); every suite case unchanged (bars there have their least cover at the bottom).
   `criteria.crack_control_cover = "nearest"` (.ebf imports; not conservative: a smaller cc allows a larger
   spacing); default "tension_face". The round-3 corpus run (227 Eriksson cases) completed the rule:
   - Strands: cc is the least clear cover of every bonded strand to its nearest precast surface, in any
     direction and in tension or not, as for the bars ("nearest" now covers both). "P IT ledge10" (10 in
     ledges, ledge strands 0.5 in below the ledge top, 0.2 in clear): Eriksson's spacing is 2/3 × 12(40000/fs)
     at all 177 crack-control points, i.e. cc ≤ 1.0 in, where dt_solver took the bottom strands' 1.7 in (17.5 %
     low). Probes built from it, each matched at every point: the ledge strands 1.0 / 1.5 in below the ledge
     top (cc 0.7 / 1.2 in, 177 points each); the corner strands 1 in from the ledge end faces with the ledge
     row at mid-ledge height (cc 0.7 in, their side cover - their vertical covers are 1.7 in and more: 173
     points); the two top strands 1 in below the top of the precast, in the compression zone (cc 0.7 in, 177
     points). Suite case "T-Inverted T side strands crack control" (60 ft, Δfps up to 93 ksi, the side-cover
     probe's strands) pins it. Two refinements from the round-3 holdouts: the surface is the precast's outline
     alone - a hollow core's cores (voids) are none ("HX HC strands near cores x3", the outer strands 2 in
     beside the outer cores' centres at their bottom, 0.84 in clear of a core and 1.74 in of the soffit:
     Eriksson's cc is 1.74 in at all 84 points, the spacing was 92 % off measured to the core; the control
     with the strands 1 in from the slab's side faces keeps cc = their 0.74 in side cover) - and a strand
     counts wherever it is present, at its debond point too ("HX IT side strands debonded x1.3", the corner
     strands with 0.7 in side cover debonded 216 in at each end: at x = 216 in, where their bond is still 0,
     Eriksson's spacing takes their 0.7 in; 7 points were 8–38 % off with the bonded strands only). Both now
     exact at every point, no suite or corpus row moved; suite cases "T-Hollow Core strands near cores x3"
     and "T-Inverted T side strands debonded" (make_api_cases.py).
   - Bars: every bar and mesh wire in the section at the point counts, in tension or in compression and also
     inside its development length - for the 5/6 factor (item 8) and with its cover in cc. "PR DT 60ft cantilever
     x3" (#5 top bars 1 in below the top of the 2 in flange from x = 360 in, in compression over the sagging
     span): past 360 in Eriksson's spacing is 5/6 × the limit with cc = 0.69 in, the bars' cover; dt_solver
     (bars in tension only) took 2/3 and the strands' 1.75 in, 63.5 % low. Probes: the bars 0.25 in higher
     (cc 0.44 in) and starting at 400 in (2/3 and 1.75 in up to 400 in, 5/6 and 0.69 in past it), 67 points
     each, all matched.
   - Bars in the topping (or haunch): Eriksson keeps them, and the .ebf import now does too (it dropped every
     bar outside the precast). They act from the in-place stage on - not at release, handling or construction
     (`precast_solver()`, item 24) - and in every composite check: φMn (sagging and hogging, d from the bottom
     of the precast), the composite transformed section at (Es/Ec − n_top) A, the cracked analysis (Icr, Δfps)
     at (Es/Ec − 1) A, like every other steel there (with n_top Icr was up to 0.7 % off, 0.0000 % with 1.0), the
     5/6 factor and cc of the crack spacing, and the shear and horizontal-shear d. A one-row group sits midway
     between its bottom row (from the bottom) and its top row measured from the top of the PRECAST: the r3 probe
     "DT bars topping" (rows 33.5 in from the bottom and 1.0 in from the top of the 32 in precast) has its bar at
     32.25 in (φMn exact there, 1.4–1.7 % off at 33.5 / 33.75). Rules, found on that probe and two built from it
     (6 in topping, the bar 1 in above the precast "PR DT bars topping6 y33" and 1 in below the topping's top
     "... y37"), each exact at every point:
     - cc: the bar's clear cover to the nearest surface of the topping (and haunch) alone, its interface with
       the precast a surface: 1.0 − 0.3125 = 0.6875 in on both probes (Eriksson's spacing is k(15(40000/fs) −
       2.5 cc) with exactly that cc at every point past 360 in where the 12(40000/fs) branch does not hide it;
       the composite's nearest surface would give 4.6875 in, the bottom face the strands' 1.75 in: 58 % off).
       With a haunch the topping is two polygons (haunch, slab): where they meet there is no surface, but the
       slab's bottom is one where it overhangs the haunch - over an inverted tee's or L beam's ledge, with air
       below (`shapes.surface_distance` splits an edge at every other polygon's vertex on it; it took or left
       out the slab's whole bottom edge by its midpoint, over the haunch, so a bar over the ledge got its cover
       to the slab's top instead). Round-4 holdouts, each exact at every point with the split: "HO IT overhang
       topping bars ledge fc3000" (two #5 1 in above the slab's bottom over the ledges, cb 1.0 in, K 1.6, ld
       25.674 in from Eriksson's AsTension at 14 and 20 in past the bar start; the whole edge left out gave cb
       2.0, ld 16.43 in, hogging φMn 6.8 % high) and two L beams with #4 0.75 in above it ("HO LB overhang
       slab bars ledge y42.75", "... overhang150 ... x1.5": cb 0.75 in, φMn 3.9 % high before); bars over the
       haunch ("HO LB overhang topping bars haunch", 1 in above the haunch's top) have cb = 2.0 in to the
       slab's top, the haunch / slab interface no surface (matched before and after).
     - Development (item 20's `bar_cover = "section"` rules, taken within the topping): the topping's f'c, cb
       to the nearest topping surface, (cb + Ktr)/db within 1.0 .. 2.5, ψt from the topping concrete below the
       bar. The #5 bars' ld: 35.577 in on "DT bars topping" (cb 0.25 in, K held at 1.0, f'c 4000: 0.075 × 60000
       × 0.8 × 0.625 / 63.25), 22.236 on y33 (cb 1.0, K 1.6), fitted from φMn at the points inside it (the
       precast's 5000 psi, K 2.5 and ψt 1.3 gave 16.55 in: φMn 0.75 % off).
     - Bars in compression develop over ldc = max(0.02 fy / (λ√f'c), 0.0003 fy) db × the mild-steel development
       multiplier, at least 8 in (ACI 25.4.9.2; the multiplier as on ld: without it the round-4 holdout "HO LB
       SLW mult1.3 bars" - a sand-lightweight L beam with multiplier 1.3, built by the holdout check of the
       parallel topic on partly developed compression bars - was 0.37 % high in φMn, exact with it), in
       the topping's f'c for a topping bar - every bar, not only the topping's: "T-Inverted T topping bars
       haunch" (two #6 in the haunch 1 in above the precast from 360 in, in the compression zone, c = 13.7 in;
       a holdout of the rules above) gave 14.230 in = 0.02 × 60000 × 0.75 / √4000 (φMn 0.48 % off with the
       tension ld); "PR IT stem bars y33 compression" (the same bars in the stem, 1 in below the top of the
       7000 psi precast) 13.5 in = 0.0003 fy db (Eriksson's AsCompression 0.4693 = 0.88 × 7.2 / 13.5 at 7.2 in
       past the bar end, exact; the tension ld, 31.5 in, was 0.28 % off in φMn). The same rule explains round 3's
       spandrel with #5 top bars from 312 in (corpus "B1 / B2 / B3 SP x3 / x4 / x5": φMn 0.56 % off within about
       20 in of the bar ends, now 0.0023 %) and moves 8 more corpus cases closer, none farther (the L beams
       "HX LB partial top bars x3 / x5" and five "ho_lb50_*", the inverted tee "D4 50ft overhang bars pattern":
       φMn, Vc, horizontal shear and torsion rows from up to 0.025 % to at most 0.0053 %). dt_solver's flexure
       (sagging and hogging) develops each bar over ld where it is in tension and over ldc where it is in
       compression - ACI 318-14, the default too. Open: a hooked bar start in compression, which Eriksson
       counts fully developed some way past the start (the parallel topic's holdout "HO SP hooked 10 fy40
       fc8000": φMn 1.25 % off, as before this item).
     Before: "DT bars topping" 21 rows beyond 0.1 % (hogging φMn −61.8 against 883.9 kip-ft, crack spacing
     67.7 %), now none; the two probes and the holdout none (but item 31's support round-off on the inverted
     tees). Verification cases "T-Inverted T haunch bars compression" (the haunch bars from 360 in, the stem bars
     from 400 in) and "T-Inverted T overhang topping bars ledge fc3000" (the slab's bottom over the ledges a
     surface, topping f'c 3000; round-4 holdout).
   - Sign: Eriksson reports k·min(15(40000/fs) − 2.5 cc, 12(40000/fs)) as computed, negative where
     2.5 cc > 15(40000/fs) (Δfps above about 138 ksi with cc 1.74 in); dt_solver reported 0 (no spacing
     satisfies the limit). Matched at every point of "spd_sec" (−0.01 to −0.32 in), "HO4 SP dead x5.5",
     "P DT dnc700", "P IT 80 nodnc b" (−1.04 in), "PR DT 60ft cantilever x5" and "ho_dt60_nc840" with
     `criteria.crack_spacing_negative = "eriksson"` (.ebf imports; default "zero").
   Suite case "T-Spandrel top bars negative crack spacing" (40 ft, loads × 4, Δfps up to 277 ksi; two #5 bars
   1.5 in below the top over the whole length, in compression: 5/6 and cc 1.19 in; negative limits at 80 of
   its 168 crack-control points) pins the bars' rule and the sign. The eight corpus rows (17.5 % to 100 % off)
   are now within 0.0001 %; no other corpus row changed.
31. (Resolved for .ebf imports) Inverted tees and L beams with unequal ledges, and where the stem sits across
   the flange (below). Eriksson measures `StemHeight` from
   the top of the THINNER ledge: H = StemHeight + min(left, right ledge thickness), the deeper ledge standing up
   beside the stem from the bottom. An L beam's right ledge has no width but keeps its thickness in the file
   (11.5 in in every sample) and counts: a 16 in ledge gives H = 28.5 + 11.5 = 40 in, a 10 in ledge 38.5 in.
   The importer took H = StemHeight + the deeper ledge: 6 in too tall on the corpus case "HX IT ledges10-16 nodnc
   live25" (ledges 10 / 16 in, stem 24 in: 40 in, transformed A 1200.8 in², I 168,695 in⁴, against Eriksson's
   34 in, gross A 1024 in², Cy 14.9375 in, Izz 99,537 in⁴, Cx 20.75 in) and every check followed (42 rows beyond
   0.1 %: Icr 197 %, total deflection 189 %, ft 38 %, Mcr 29 %, φMn 21 %), and 4.5 in too tall on the L beam
   with a 16 in ledge. Probed (Eriksson's NonCompositeGross area, height, Cy, Cx, Izz and Iyy, now exact on all):
   the ledges swapped (16 / 10: H 34 in, Cx 19.25 in - the thinner ledge, not the left one, sets H), the L beam
   with a 16 in ledge (40 in, A 1088 in²) and with a 10 in ledge (38.5 in, A 1004 in²); with the section right
   every row of both L beams and of the inverted tee with its top strands inside the precast is within 0.1 %.
   `LedgerShape.stem_height` stays the height above the deeper ledge (JSON / GUI input unchanged); the importer
   passes StemHeight + thinner − deeper ledge, and refuses a ledge standing above the top of the stem
   (StemHeight + the thinner ledge; Eriksson's bounding Height is then the ledge's: probe "HO IT ledges8-30
   hs20 guard", stem top 28 in, Height 30 in). ebf_api's
   `section_height_in` follows Eriksson. Verification cases "T-Inverted T ledges 10-16 nodnc live25" (the corpus
   case with its two top strands at 32 in instead of 38 and the ledge strands' upper row at 8 in instead of
   9.5) and "T-L Beam ledge16 dnc15". Two summary rows of the inverted tee stay KNOWN: Eriksson's moment at the
   supported ends is round-off, here −1.4e-4 lb-in under 1.2D + 1.6L and −1.1e-4 under 0.9D + 1.0W (about
   −3.9e-10 in × Vu; positive on the equal-ledge base), and below about −1e-4 lb-in (−1.07e-4 was, −9.95e-5
   was not) Eriksson takes the point as hogging, with item 5's d = h = 34 in instead of 0.8h = 27.2 in; its
   summary vuh and Vs req'd then come from the next point, 0.000174 L in (dt_solver, Mu = 0 at the support,
   keeps 0.8h: vuh 556.2 against 521.5 psi, Vs req'd 292.9 against 279.5 kip, conservative; the point rows
   leave the support out and match). The corpus case itself had two other causes: its top strands, 2 in below
   the top of the 40 in base, sit at 38 in in the topping of the 34 in member, which Eriksson analyses in place
   but not at release (item 24, now matched: verification case "T-Inverted T ledges 10-16 topping strands");
   and its ledge strands at 9.5 in, 0.2 in clear below the 10 in ledge's top, which Eriksson's crack-control cc
   takes (item 30's nearest-surface cover of the strands: spacing 11.4 % off on the corpus case with the top
   strands at 32 in without it, within 0.1 % with it).
   Where the stem sits across the flange (an L beam's, or an inverted tee's off centre): Eriksson centres the
   stem at W/2 + `StemEccentricity` as it has it once it has opened the file. `stemLocation` changes nothing
   while e is not 0, and `centerStem` does not centre a stem whose e is not 0; but when it opens a file whose
   uncentred (L beam) stem has e exactly 0, Eriksson re-derives it as e = (W − bw)/2 + stemLocation (e 1e-9 is
   kept). Ledges fill the flange on both sides of the stem (left thickness on the left, right on the right); a
   stem standing out beyond the flange widens the member, with no ledge on that side (item 31's H still takes
   the hidden ledge's thickness). The importer read `stemLocation` (the stem's right face from the right edge)
   and centred every `centerStem` stem; they agree with e in every suite and corpus file save one: the holdout
   "HO LB stemloc4 ledges14-10" (W 32, bw 24, e 0 and stemLocation 4 saved through the API), which Eriksson
   opens with e = 4 + 4 = 8 in - the stem 12..36 standing 4 in out, its NonCompositeGross 36 in wide, A 1092 in²,
   Cx 21.23 in, against the import's 32 in flange with a 4 in right ledge (A 1020 in², Cx 15.78 in) and 41 rows
   0.33 % to 220 % off (release As, in-place tension, torsion Tc / At/s / Aℓ 100 %, live deflection 70 %, Δfps
   63 %, Vcw 35 %). Probed (29 typical sections written field by field, Eriksson's typical section after it
   opens them and its section properties; `ebf_api` / Eriksson's own API leave e and stemLocation as written):
   stemLocation 0 / 2 / 4 / 8 / 0.5 / −2 under e 4 change nothing; e 0 under stemLocation 0 / 2 / 4 / 10 / −2 →
   4 / 6 / 8 / 14 / 2; e 0 with W 40 → 8, with bw 16 → 8, W 40 and bw 16 with stemLocation 4 → 16; centerStem
   with e 0 stays centred, with e 4 or −3 is offset by it (an inverted tee with stemLocation 24 and e 0 left
   uncentred: e 32, stem 40..64 beside the 40 in flange); e 6 / −4 / 2 place the stem by it (34 in wide; a right
   ledge 8 in wide; ledges 6 and 2 in). Every probe's area, width, height, Cx, Cy, Izz and Iyy now within 2e-15.
   Width datums: Eriksson measures strand, bar and mesh positions across the width from the flange's left edge,
   the right datum the member's width further on - the member's own edges, except where the stem stands out
   beyond the flange's LEFT edge, by d: both datums then lie d to the right of the member's edges (probe W 32,
   bw 24, e −6, stem 2 in out on the left: Eriksson's strand list has every strand 2 in right of where the
   member's edges put it, and drops the four that land on its right face, item 24; its Cx is from the flange's
   left edge). dt_solver models the member by its own outline (a stem standing out makes it a wider flange,
   the stem at its edge) and shifts the datums so (`ebf_import.stem_eccentricity`, `datum_shift`); the import
   warns when the file's stemLocation, centerStem or zero e say otherwise. `ebf_api` refuses a
   `stem_location_in` that centres an L beam's stem (its derived e would be 0, which Eriksson re-derives) and
   its `section_width_in` is the member's width. Confirmed on five new cases built through Eriksson's API, every
   row within 0.1 % (before: 31 to 41 rows over, up to 11,911 % on torsion Aℓ): an L beam saved with e 0 and
   stemLocation 2 (point loads; e 6 on opening, the stem 2 in out on the right), the L beam widened to 36 in
   through the API with e left at 4 (ACI torsion; the stem 10..34, a 2 in right ledge, stemLocation 0 stale), an
   inverted tee with centerStem and e 3, an L beam with ledges 14 / 10 and e 2 (ledges 6 and 2 in wide), and
   the L beam with e −6 (the stem out on the left; 4 strands dropped as Eriksson drops them); the holdout's 41
   rows are within 0.1 % too. Suite cases "T-L Beam stem eccentricity 0 location 2" and "T-L Beam flange36
   stale eccentricity" (the first two, `make_api_cases.stem_placement`).
   The one exception to the member's own outline is Eriksson's Calculated Σx²y (item 32: Zia-Hsu torsion,
   XXYCalculationMethod Calculated; every case above has a user-defined XXY), which keeps the file's flange: the
   side where the stem stands out by d is a ledge of negative width −d that keeps its thickness t. It adds
   Eriksson's min(a, t)² max(a, t) of a = −d, i.e. d²·t (also where d > t), to the stem partition (1); it is a
   ledge "with a thickness" for the bottom-flange partition (2), whose depth is the thinner ledge's - this side's
   too - and whose width is the flange W only. Found by the holdout checker on Eriksson's `Strength.Torsion.Xxy`
   of five new cases: girder template uncentred, e 0, stemLocation −17.25 (e −9.25, 1.25 in out on the left):
   25339.28 = 24²·40 + 11.5²·17.25 + 1.25²·11.5, the outline's 25321.31 (Tmin 0.071 % off at every point);
   girder template centred, e 14, a 4 in right ledge (6 in out on the right, d > t): 21773.5 = 18720 + 2909.5 +
   6²·4 (not 4²·6; Tmin 0.66 %); "T-L Beam tall ledge xxy" with e 0, stemLocation 2 (2 in out): 30464 = 32·22² +
   24·26² by (2) over the 32 in flange, the outline's 31432 over 34 in (torsion design required in Eriksson, not
   in dt_solver: At/s, Aℓ, Tc 100 %, Vc 83 %); the same with a 12 in right ledge: 24136 = 24²·38 + 10²·22 + 2²·12;
   W 48, stem 16, StemHeight 18, ledges 24 / 20, 2 in out on the right: 29392 = 16²·38 + 24²·34 + 2²·20 by (1) -
   (2) to the 20 in out side's top is 23808 (to the 24 in ledge's 30784, over the member's 50 in 31936: torsion
   Tc / At/s / Aℓ 100 %, Vc 30 %). `criteria.torsion_xxy_ledges` (signed (protrusion, thickness) of each side,
   `ebf_import.xxy_ledges`, set by .ebf imports where the stem stands out; JSON / GUI default None, the member's
   outline): not conservative (the larger stem partition), named in the result messages when set in a JSON /
   GUI design. All five cases' rows within 0.1 % with it (29 rows over before; two README 17 Icr points within
   the KNOWN envelope); no suite or corpus row moved (the corpus's stem standing out has a user-defined XXY).
   Suite case "T-L Beam stem standing out xxy" (the last; `python verification\test_torsion.py`).
32. (Resolved) Calculated Σx²y of ledger beams and spandrels (PCI Zia-Hsu torsion: Tmin = φ 0.5λ√f'c γ Σx²y,
   T'c, Ct = bw d / Σx²y, φTn,max, and through them Tc, the Vc reduction, At/s and Aℓ). A section that is a
   stem on a wider bottom flange - inverted tee, L beam, spandrel - is divided into rectangles both ways and
   the larger sum taken, each rectangle min(b, h)² max(b, h): (1) the full-height stem plus each ledge's
   protrusion by its thickness, or (2) the bottom flange over the full width up to the ledge top plus the stem
   above it. This is the method's own rule (the component rectangles that maximise Σx²y) and Eriksson's
   "Calculated" XXY (`Strength.Torsion.Xxy`, which Eriksson reports); dt_solver took (1) always, and the wall
   alone on a spandrel. Found on two corpus holdouts with tall ledges (W 40, stem 24, h 40 in): "HX IT ledge24
   nodnc live25" (Xxy 29184 = 40·24² + 24·16², ours 26112 = 24²·40 + 2·8²·24; Tmin 10.5 % low) and "HX IT
   ledge20.4 nodnc live25" (25866.24 against 25651.2; 0.83 %) - on that section (2) wins only past a 20 in
   ledge ("HX IT ledge19" keeps (1), 25472). Confirmed on Eriksson's Xxy of 17 probes: 9 inverted tees (ledges
   12 - 24 in, three with unequal ledges, stems 12 - 24 in, flanges 30 - 60 in, h 30 - 40 in; W 36, stem 12,
   ledges 16 in: (2) 12672 > (1) 10368 with the ledge lower than the stem above it, so not a "ledge taller than
   half the depth" switch; W 30, stem 24, ledges 22 in: (1) 23436 > (2) 22296), 4 L beams with XXYCalculationMethod Calculated (the
   template 23776 by (1); stem 16 in, ledge 20 in: 17920 by (2)) and 4 Zia-Hsu spandrels (the template
   8000 = 16·14² + 8²·76 by (2) - wall and ledge 6656, wall alone 5760; wall 12 in, ledge 6 x 8 in, h 48 in:
   7200 by (1)). Every suite and corpus case's Σx²y now equals Eriksson's, "HX IT ledges10-16" (unequal ledges)
   too with item 31's depth (34 in: 21248 = 24²·34 + 8²·10 + 8²·16 by (1)); the two holdout rows are 3e-9 off
   and no other corpus row moved. Unequal ledges: Eriksson's partition (2) takes the flange to the thinner
   ledge's top and the stem above it and leaves the rest of the taller ledge out (probe W 36, stem 12, ledges
   16 / 20 in, h 40 in: 12672, not 12864; ledges 14 / 18 in keep (1), 15936; holdout "HO IT ledges34-26
   pattern", W 40, stem 24, ledges 34 / 26 in, StemHeight 14, h 40 in by item 31: 31744 = 40·26² + 24·14²,
   not 32256 with the rest of the 34 in ledge) -
   `criteria.torsion_xxy_split = "eriksson"` (.ebf imports; the smaller sum, conservative), default "max" keeps
   that rectangle. JSON / GUI members use the larger partition too (a larger Σx²y than before: higher Tmin, Tc
   and φTn,max - the PCI method's definition). Suite cases "T-L Beam tall ledge xxy" (ledge 22 in, h 48 in:
   30464 by (2), not 29056; torsion design near the supports: Tc / Tmin 4.6 % → 5e-8, At/s 184 % → 9e-7, Aℓ
   3.5 in² where Eriksson needs none → 1e-7, Vc 46.7 % → 7e-8, φVn 39.9 % → 6e-8, Vs req'd 5.3 % → 8e-8) and
   "T-Spandrel ZiaHsu xxy" (8000, not 5760: Tc / Tmin 28 % → 2e-6, At/s 870 % → 4e-5, Aℓ 25 % → 3e-6, Vc 25.6 %
   → 3e-6, φVn 24.7 % → 3e-6, Vs req'd 6.8 % → 1e-6). Two observations: Eriksson places an L beam's stem by
   `StemEccentricity` (stem centre W/2 + e; its Cx 21.705 in on a 40 in flange, stem 16 in, e = 4 in), not by
   `stemLocation` - now the importer's rule too (item 31); and Eriksson's transfer-stage Xxy stays the
   file's stored TorsionXXY (24512 on "HX IT ledge24") - only in-place torsion is compared. A protrusion
   without thickness (an inverted tee entered with one ledge 0 in thick) is no ledge in either partition: the
   bottom flange of (2) is the stem plus the ledges that have a thickness (W 40, stem 24 centred, ledges 20 /
   0 in, h 40 in: (1) 24320 = 24²·40 + 8²·20, (2) 22400 = 32·20² + 24·20², not 25600 over the full 40 in;
   `python verification\test_torsion.py`).
33. (Resolved) Summary tension: the composite topping's under a hogging moment. Eriksson's `AllStresses[1].Tension`
   at every point is the tension at the top of the composite topping (item 26's stress, n_top times the
   composite section's, under Dc and the transient loads), and its summary tension (`ft_psi`, with
   `class_u_limit_psi` / `class_t_limit_psi` and the class) is the precast's largest tension in any fibre (item
   28) or the topping's largest, whichever is the larger fraction of its own concrete's Class U limit 7.5√f'c,
   over every in-place combination and point; the limits and the class are that concrete's. dt_solver had no
   tension in the topping: "HC SP topped setback" (spandrel, precast nowhere in tension, topping 10.77 psi over
   its 36 in set-back bearing) gave 0 psi, and the double-tee cantilever "ho_dtcant_tip80" (80 kip composite
   dead load at the tip of an 8 ft overhang) 651.2 psi, the precast's, where Eriksson reports the topping's
   592.3 psi (592.3 / 474.3 = 1.249 > 651.2 / 530.3 = 1.228; its limits 474 / 759 psi are the f'c 4000
   topping's). Probes on that cantilever separate the candidate rules (DT 60 ft, 5000 psi precast):
   - 5 in topping of f'c 3000, 80 kip: topping 470.94 psi = 1.146 × 411 against the precast's 515.58 psi =
     0.972 × 530: Eriksson reports 470.94 psi, limits 411 / 657, Class T - the topping although its stress is
     the smaller, and the class from it (the precast alone is Class U);
   - topping f'c 8000, 60 kip: topping 528.10 psi = 0.787 × 671 against 477.14 psi = 0.900 × 530: Eriksson
     reports the precast's 477.14 psi, Class U - not the larger stress, nor the largest stress among the points'
     own controlling fibres (482.39 psi, the topping at x/L 0.83);
   - topping f'c = precast f'c = 5000, 80 kip: topping 625.63 psi > precast 619.87 psi, reported 625.63;
   - holdout, hollow core with a 4 ft overhang (topping f'c 3000, 22 kip at the tip): Eriksson's 465.50 psi in
     the topping (1.133 × 411) over its precast's 633.74 psi (1.091 × 581) - the rule holds on Eriksson's own
     numbers (dt_solver's moments there differ: Eriksson spreads a point load on hollow core over a width that
     varies along the slab, not modelled).
   Eriksson's per-point `ServiceClass` follows the same rule ("ho_dtcant_tip80" x/L 0.80: precast 0.768,
   topping 1.039 of its limit → Class T). dt_solver's rows now carry `topping_tension` (equal to Eriksson's
   on all 151 topped corpus cases: worst 4e-6 with a 50 psi floor), the summary `topping_ft_psi` with its
   limits `topping_class_*_limit_psi`, and the controlling tension `ft_ctrl_psi` / `ft_ctrl_in` ("precast" /
   "topping") / `ft_ctrl_u_limit_psi` / `ft_ctrl_t_limit_psi` (reporting, always). With
   `criteria.service_class_fibre = "any"` (.ebf imports, item 28) the class comes from the controlling tension
   against its own limits (conservative: the topping can only raise the class); the default "bottom" keeps
   ACI 24.5.2.1's precompressed tensile zone and the precast's limits. `service_class_ft_psi` /
   `service_class_from` / `service_class_*_limit_psi` give the tension the class comes from. With
   `lambda_rules = "eriksson"` no λ on the topping's limits either (Eriksson's topping limits are exactly
   7.5 / 12 √f'c on every topped corpus case). `verify_all.py` compares the controlling tension and its two
   limits with Eriksson's summary ("ft any fibre", "ft Class U / T limit") and the topping's tension at every
   point of every combination. Verification cases "DT 60ft cantilever topping5 fc3000 tip80" and "DT 60ft
   cantilever topping fc8000 tip62" (the first two probes; 62 kip so that no analysis point sits at the span's
   point of zero moment, where Vci = Vi Mcre / Mmax is ill-conditioned): exact. Both control flexure at the
   cantilever's bearing (Mu/φMn 3.34 / 2.60, matched), where Eriksson's summary Fps (126.3 / 129.3 ksi) is
   its hogging analysis's strand force over the developed area (item 19's summary strand stress): matched
   too, no KNOWN entry left on these cases.
   Result: "HC SP topped setback" 21.5 % → 0, "ho_dtcant_tip80" 9.95 % → 0 (summary tension).
34. (Resolved for .ebf imports) Transfer length where midspan lies inside a debonded strand's transfer length.
   Each stage's lt = fse·db/3000 (ACI 318-14 25.4.8.1) takes the stage's fse at midspan, and that fse depends on
   lt where midspan is within 2·lt of a debond point: the debonded strands' transferred fraction (x − debond) /
   (2 lt) sets the force, hence fcir, ES and CR there. dt_solver iterated toward the fixed point lt = fse(lt)·db
   / 3000 (4 passes from fpj·db/3000). Eriksson makes exactly two passes per stage and analyses the stage with
   the second: pass 1 with every strand present at midspan fully effective (lt = 0), pass 2 with pass 1's lt.
   The result is short of the fixed point (fse at midspan rises with lt). Eriksson's lt is backed out of its
   `reinf.PrestressForce` in the end transfer zones, P = Σ A fse x / lt over the strands bonded there (the
   same lt at every point to 1e-13):
   - "T-L Beam D7 24ft heavy ledge stirrups" (round 2 discovery; 4 strands debonded 96 in, midspan 48 in into
     their 60.4 in zone): release / stripping 35.1153701 in (two passes: 4e-12; fixed point 35.1167101),
     construction 35.0142211 (1e-12; 35.0154627), in place 30.2159728 (3e-8 - the in-place midspan loss
     differs from Eriksson's by 0.005 psi; fixed point 30.2241701, 2.7e-4);
   - probes varying only D7's debonding: "T-L Beam LT1 24ft debond 140" (midspan 4 in past the debond point:
     every stage to 2e-8 with lt = 0 in the first pass, so no positive starting lt above 2 in) and
     "T-L Beam LT2 24ft debond 120 x15" (15 of 27 strands debonded 120 in: lt moves 9.7 % from pass 1 to
     pass 2, 29.9716 → 32.8848 in, and Eriksson still stops there - 32.8848072 in, 5e-8, against 33.0474
     after a third pass and 33.0560 at the fixed point: two passes, no convergence test);
   - holdouts: "T-Inverted T LT3 24ft debond 110" (f'c 7000, loads × 1.2) every stage to 2e-10; "T-Spandrel
     LT4 25ft debond 130" (mixed pulls, two 0.7-pull strands debonded 130 in: each strand's own lt from its
     proportional fse) prestress force along the member to 5e-9 (was 2e-5).
   Debonding unequal at the two ends (round-4 holdout): each strand's lt comes from the fse at the analysis
   station nearest the centre of its own bonded length, (ds + L − de) / 2 - midspan for a strand bonded to both
   ends or debonded equally - and in both passes every debonded strand is counted there at its peak fraction,
   the one at the centre of its bonded length, min(1, (L − ds − de) / 2 / (2 lt)), not at its fraction at that
   station (for equal debonding at midspan the two are the same). With every lt from the midspan fse and the
   debonded strands at their midspan fraction, the prestress force along the member was 0.25-3.9 % off on nine
   such Eriksson members, under either iteration. Matched (every stage, stations away from a debond point):
   - inverted tees 28 ft, one group at 60 / 140, 100 / 130, 130 / 100 in, two groups (110 / 140, 145 / 125)
     with an upward point load: 2e-8 (were 0.25-1.9 %); a symmetric group (120 / 120) with an unequal one
     (100 / 150): 2e-9 (counting the symmetric group at its own fraction at the unequal group's station
     instead: 3e-4);
   - "T-L Beam N1 30ft two asym groups" (80 / 150 and 150 / 110, peak fractions below 1, user points 145.5 and
     200.5 next to the centres 145 and 200), a spandrel with mixed pulls and strands debonded at the start
     only (150 / 0), a double tee with handling stages (180 / 120, 100 / 200), a girder template 140 / 110
     with an upward load and a user point at 195.3: every stage to 4e-8 (were 0.2-3.9 %). The user points
     are stations: with the 1 % stations instead, N1 and the girder are 2.4e-5 / 3.4e-6 off;
   - corpus members whose debonding is unequal but whose midspan is outside every debonded transfer zone
     (only the station moves): "T-L Beam D9 70ft" 144 / 96, "T-Inverted T H8 60ft" 216 / 144, "ho_it40_db48_72"
     48 / 72 to 3e-9 (were 1e-5), "T-Inverted T H1 40ft" 120 / 144 (centre 228 in = 0.475 L, itself one of its
     stations) to 1.4e-7 (was 2.5e-6).
   A station exactly at an end-side debond point (x = L − de) is still a few 1e-4 off in force and stresses (a
   tie in which strands are present there; independent of lt - with the debond point at a station the in-place
   camber of "ho_it40_db48_72" has a 4e-5 in kink there).
   The flexural development ramp (ACI 25.4.8.3, item 19) runs on the midspan fse with the stage's lt. Eriksson
   takes the fse that second pass's lt came from, fse_lt = 3000·lt/db: f_dev = fse_lt·d/lt up to lt, then
   rising to fpu at ld = (fse_lt/3000 + (fpu − fse_lt)/1000)·db. The stage's own midspan fse, recomputed with
   the second lt, is larger: 0.5 % on LT2. At the fixed point the two are the same. With the stage's midspan fse
   φMn along LT2 was 0.40 % high between lt and ld (0.42 % at the fixed point) and its summary φMn 24.2 % off
   (another controlling point).
   With fse_lt: 0.0014 % and 6e-8 (D7 0.021 % → 0.0049 %, LT3 0.019 % → 0.0025 %).
   With unequal debonding the ramp takes each strand's own fse_lt (from its own station): φMn along the members
   above to 0.003 % (were 0.5-3.1 %).
   `criteria.lt_iteration = "eriksson"` (.ebf imports) does all of this; the default "fixed_point" keeps the
   iteration, every lt from the midspan fse and the stage's midspan fse. Not conservative: the shorter lt puts
   more prestress in the transfer zone (flagged in JSON / GUI results). Verification cases LT2, LT3 and N1
   (recipes in `make_api_cases.py`). Result:
   D7 torsion At/s 0.305 % → 0.0005 %, final prestress force 0.027 % → 3e-6 %, in-place stresses
   0.068 % → 0.0011 %. The round-3 holdout "T-Inverted T H11 40ft long debond fps" also improves
   (in-place stresses 0.024 % → 2e-5 %). No other corpus case has midspan inside a debonded transfer length.
   The per-strand station changes the six corpus members with unequal debonding (D9 and its copy, H1, H8,
   "ho_it40_db48_72_h30" and its × 1.5): 131 rows better (D9 At/s 0.025 % → 1.4e-4 %, H8 Icr 0.060 % →
   3e-6 %), 11 a little worse (≤ 4e-5 relative), except the total deflection along "ho_it40_db48_72_h30", 0.096 %
   → 0.116 %: its camber now matches to 1e-9 but for the 4e-5 in kink at its end-side debond station
   (408 in = 0.85 L, above), which the old camber error partly offset.
35. (Resolved for .ebf imports) Vp at a station on a drape point. Vcw's Vp (ACI 22.5.8.3.2) takes the slope of each
   draped strand's segment at the station, and at a drape point the two segments differ (flat between the drape
   points, sloped outside them). dt_solver takes the segment just right of the station
   (`criteria.drape_slope_tie = "right"`, the default: a station within 1e-6 in of a drape point is on it - the
   flat segment at the first drape point, the rising one at the second). Eriksson compares the station's own
   fraction x/L (its analysis point's Location: i/100 for its base stations, the user point's RelativeLocation)
   with the drape points' fractions x_i/L, exactly and half-open: the segment with x_i/L ≤ x/L < x_i+1/L, the last
   one closed at the member end (`"fraction"`, .ebf imports; `Strand.slope_at_fraction`). Float noise of one ulp
   decides. Found on "T-Inverted T D3 64ft harped h80" (r2 discovery: drape points 0.4 × 768 = 307.20000000000005
   in and 0.6 × 768 in, a user point at 307.2 in, x/L = 0.39999999999999997 < 0.4000000000000001): Eriksson's Vp
   there is the sloped segment's 7745 lb, its Vcw 1.12 % above dt_solver's. The candidate rules, separated by the
   corpus's harped double tees and by five probes that vary only the drape points and stations of that girder (18
   station / drape-point ties of two-point drapes on 9 cases; the fraction rule alone reproduces all 18):
   - the sloped segment ("toward the member end") at a tie: no - on three corpus double tees whose base station
     sits exactly on the first drape point (0.3 L = 158.4 in of 528 in, 0.4 L = 240 in of 600 in) Eriksson's Vp is
     0, and on the second (0.7 L, 0.6 L) the rising segment's;
   - inches, the station at (x/L) L or at the user point's AbsoluteLocation, against the drape location: no -
     base stations 0.31 L / 0.6 L of 768 in (238.07999999999998 / 460.79999999999995 in) one ulp below drape
     points typed as 238.08 / 460.8 in, and user points 192.89999999999998 / 430.79999999999995 in one ulp below
     drape points typed as 192.9 / 430.8 in (in all four the fractions tie): Eriksson takes the segment to the
     right (Vp 0 at the first drape point, the rising segment's at the second);
   - feet (x/12 against the drape location / 12): no - on a 50 ft girder (600 in = 12 × 50, so feet and fractions
     round differently) user points one ulp below drape points typed as 200.4 / 384.3 in (fractions below, feet
     tie): Eriksson gives the sloped segment's Vp at the first (Vcw 1.96 % above the segment-to-the-right rule) and
     none at the second (1.85 % below), as the fraction rule predicted before Eriksson was run; base stations
     0.41 / 0.57 L one ulp below drape points typed as 246 / 342 in (fractions tie, feet below): the segment to
     the right.
   Neither side is the conservative one (a hair left of the first drape point it adds Vp, of the second it drops
   it), so the default stays "right" and the option is not flagged; dt_solver's own stations and drape points
   (JSON / GUI) are not float noise apart. Verification cases "T-Inverted T D3 64ft harped h80" (the discovery
   case rebuilt, its reference identical) and "T-Inverted T 50ft harped user points below drape points" (the
   feet probe): Vcw exact. Result: D3 Vcw 1.12 % → 0.
   Holdout (predicted before Eriksson ran, 7 more ties, all reproduced): a drape point measured from the member
   END (Eriksson's default datum for the second one) is at x_i = L − v and its fraction is (L − v)/L, not
   1 − v/L (L beam 52 ft v = 187.2 in, double tee 60 ft v = 403.2 / 223.2 in); base stations i/100 whose inches
   i L/100 equal a drape point's location while its fraction x_i/L is one ulp above i/100 (girder 64 ft, drapes
   276.48 / 552.96 in at 0.36 / 0.72 L; L beam 218.4 in at 0.35 L) take the segment to the LEFT; a user point one
   ulp below a single drape point (spandrel 40 ft, 197.3 in) the descending segment.
36. (Resolved for .ebf imports) The sign of Vp in Vcw. dt_solver counts the draped strands' net vertical prestress
   Vp only where it opposes the shear (`criteria.vp_sign = "oppose"`, the default: Vp = max(0, ±Vp) by the sign
   of Vu). Eriksson adds its magnitude |Σ Vp_i| at every station, whichever way it acts (`"magnitude"`, .ebf
   imports; not conservative, a result message gives the x/L range and the Vcw increase). The two differ only
   where the net slope does not oppose the shear: between an off-centre drape point and the point of zero shear
   (a single drape point off midspan, an asymmetric two-point drape, or loads that move the zero-shear point
   into a sloped segment), or where strands slope opposite ways. Found on a holdout spandrel (40 ft, one drape
   point at 0.41 L: from there to midspan the strands rise toward the far end while Vu > 0; Eriksson's Vcw
   15.8 kip = the rising segment's |Vp| above dt_solver's, 6.6 %). Candidates separated by a spandrel with strand
   9 draped at one point 290.4 in and strand 10 at 170.4 in (between them one descends, the other rises: net
   478 lb against 14.9 kip for Σ|Vp_i|): Eriksson's Vcw = |net Vp| to 0.01 lb at every station on both sides of
   midspan (Vu > 0 and Vu < 0); not the sum of the strands' magnitudes, not Vp only where it opposes Vu. Then
   predicted before Eriksson ran on an L beam (60 ft, asymmetric drape at 120 in from the start and 470 in from
   the end: rising from 250 in while Vu > 0): Vcw 4.8 kip (0.93 %) above the "oppose" value at 0.35-0.49 L,
   matched exactly. No other verification or corpus case has a station where the two rules differ (every
   corpus case with draped strands is unchanged). Verification case "T-Spandrel 40ft opposing single drapes"
   (the opposite-slopes probe): Vcw exact. Result: the holdouts' Vcw 6.6 % / 0.93 % / 0.22 % → 0.
37. (Resolved for .ebf imports) Development of a bar in the flexural compression zone (`bar_dev_compression`;
   JSON default "tension"). In φMn (sagging and hogging) Eriksson develops a bar whose depth is above the neutral
   axis (d < c, the bar in compression at ultimate) over ACI 318-14 25.4.9.2's compression development length
   ldc = max(0.02 fy/(λ√f'c), 0.0003 fy)·db × the mild-steel development multiplier, at least 8 in (√f'c at
   most 100, λ 0.75 for any lightweight concrete): its area is A·min(1, distance from the bar end / ldc), seen
   as Eriksson's `Strength.Flexure.AsCompression`. A bar below the neutral axis keeps the tension ld of item 20
   (`AsTension`). dt_solver took the tension ld for every bar, which can be twice ldc: on round 3's spandrel
   candidates "B1 / B2 / B3 SP x3 / x4 / x5" (40 ft, two #5 bars 1 in below the top from 312 in, f'c 6000)
   φMn just past the bar start was 0.56 % low. Probes on that spandrel (AsCompression at points 1 to 12 in
   past the bar start; implied ldc exact to 4 decimals in every probe): #5 11.25 in (0.0003 fy db), f'c 3000
   13.693 (0.02 fy/√f'c db), #3 8.0 (the minimum), #8 18.0, fy 40 ksi #5 8.0 and #8 12.0, all-lightweight and
   sand-lightweight f'c 3000 18.257 (λ 0.75), multiplier 1.5 16.875. The same in hogging (an inverted tee's
   overhang with #5 bottom bars from 540 in: 11.25 in) and for mesh wires in compression (W4 2 in below the
   spandrel's top: 8 in at cross-wire spacings 6 and 10 in, where a wire in tension develops over 2s, item 19).
   The displaced concrete of item 19 (`comp_zone_steel`) comes off the developed area: off the full area φMn
   stays 0.15 % off at the partly developed points. Bar ends (25.4.1.2: hooks and heads do not count in
   compression): a headed end develops as a straight one in Eriksson; a hooked (90 or 180°) start develops
   linearly over ldc and counts fully developed from 0.8·0.02 fy/(λ√f'c)·db × the multiplier, at least 8 db
   and 6 in (ACI 25.4.3's ldh with a 0.8 factor; probed thresholds #5 7.75, #8 12.39, #3 6.0, f'c 3000 10.95,
   multiplier 1.5 11.62, sand-lightweight 14.61 in, each between two probe points 0.1 to 0.25 in apart); a
   hooked end is ignored. A mechanically anchored end (Eriksson's `MechanicallyAnchored`, imported as
   "mechanical"; it imported as "headed" before) develops the bar fully from the bar end itself, in every
   mode and everywhere bars are developed - φMn in tension and compression, release tension steel, the
   cracked analysis (ACI 25.4.5.1: a device that develops fy). Eriksson the same (holdout: AsCompression = A
   from 0 in past a mechanical start and a mechanical end, AsTension = A at a mechanical start, release As
   provided = A; as "headed" φMn was up to 8.2 % low in tension and 1.27 % in compression, release As
   provided 57 % low, delta fps 17 % off). "aci" = ldc with no credit for hooks or heads (the code's rule; ldc is shorter
   than the tension ld, so it gives more φMn than the conservative default "tension"); "eriksson" = "aci"
   plus the hooked start, not conservative, flagged in the messages when used on JSON input. Release
   (transfer) reinforcement and the cracked analysis keep the tension development. Open: Eriksson develops a
   hooked bar in tension (and at release) differently from 25.4.3 - a probe's hooked top bar in tension gave
   a fraction d/6.76 below 6 in
   and (T + d)/(2T) up to T = 7.75 in (φMn 2.2 % off there), and an L beam's hooked start at release gave
   1.25× dt_solver's As provided; no corpus or suite case has a hooked bar. Verification cases "T-Spandrel top
   bars from 312 in x3" (B1, 0.56 % with "tension") and "T-L Beam compression bars overhang" (untopped,
   f'c 4000: ldc = 0.02 fy/√f'c db = 11.86 in for the top bars from 240 in, sagging, and the bottom bars from
   565 in in the 30 in overhang, hogging; 1.10 % with "tension", 0.14 % with ldc = 0.0003 fy db alone): exact;
   "T-L Beam top bars mechanical ends" (#5 top bars from 12 in to mid-span, mechanically anchored at both
   ends; with the "headed" import release As provided 100 % and φMn 3.1 % off): exact.
   Result: suite "T-Spandrel top bars negative crack spacing" φMn along the member 0.08 % → 0.00 % (and
   "T-Inverted T D4 50ft overhang bars pattern", below); B1 / B2 / B3 0.560 % → 0.0023 %; on the 363-case
   corpus 66 rows changed, all better (the bars'
   cases: "T-Inverted T D4 50ft overhang bars pattern" φMn 0.025 → 0.0006 %, "HX LB partial top bars x3 / x5"
   0.017 → 0.005 % and torsion At/s 0.019 → 0.00002 %, "ho_lb50_*" 0.0026 → 0.0007 % and Vci 0.010 →
   0.0001 %).
38. (Resolved for .ebf imports) Vs of the stirrups provided in φVn. ACI 318-14 22.5.1.2 limits Vu to
   φ(Vc + 8√f'c bw d); dt_solver folded the limit into the capacity, Vs = min(Av fy d / s, 8√f'c bw d).
   Eriksson's `Strength.Shear.Vs` and φVn take Av fy d / s whole: "T-Spandrel R4-08 20ft h60 wall10 heavy
   near supports" (a symmetric #4 two-leg zone at 6 in, 2 to 122 in, overlapping its mirror: with item 27's
   12 in reach Av/s doubled from 106 to 134 in, Vs 384000 lb against 8√f'c bw d = 271529 lb) had φVn 25.5 %
   below Eriksson's there; the probe "T-Spandrel PS2 stirrups over Vs max" (the same spandrel with one
   symmetric #5 zone at 4 in, 2 to 102 in: Vs 446400 lb wherever it is credited) matches Eriksson's φVn at
   all 345 points where Vs exceeds the limit that way. Not conservative: `criteria.vs_cap = "eriksson"` (.ebf
   imports; dt_solver still checks Vs required against 8√f'c bw d either way); default `"cap"`. Verification
   case "T-Spandrel 20ft sandLW Vs over max setback pattern" (R4-08 sand-lightweight on set-back bearings with
   pattern live load: also the slender TuMax without λ, item 23, and the span / overhang patterns, item 29).
39. (Resolved for .ebf imports) Bar spacing in the development length (`bar_cover = "section"`, item 20).
   Eriksson's cb is the lesser of the cover (item 20) and half the CLEAR spacing (centre distance less both
   half diameters) to the nearest other bar or mesh wire of any group (strands do not count) that is present
   at the end the bar develops from; each end of a bar has its own. Found on the r4 discovery case "T-Inverted
   T R4 C5 40ft bars partial top ledge mesh cracked" (inverted tee, #5 top bars 2..120 / 360..478 in at y 37
   beside vertical stem mesh with a wire 2.83 in away): Eriksson's release development length of the top bars
   22.68 in, dt_solver's 17.44 (= 2.5 / 1.922: cb = (2.828 − (0.625 + 0.226)/2)/2 = 1.2015 in to the mesh
   wire, not the 3 in cover); release As provided 25.7 % off, in place the shear d and φMn near the ends
   (Vc / Vcw / φVn 0.86 %, horizontal shear Av 4.1 %, φMn 0.21 %). Probes (inverted tee, f'c 7000 / f'ci
   4500, release ld backed out of `ProvidedTensionSteel`, in place of `AsTension`):
   - two #5 top bars 2.5 in apart, nothing else near: (cb + Ktr)/db = 1.5 - half the clear spacing (0.9375 in),
     not half the centre spacing (2.0) nor the cover (2.5);
   - #4 neighbours 2.5 in beside the #5 bars from 2 to 120 in only: the #5 bars' start develops with K 1.55
     (ld 28.13 in at release), their end at 478 in - no #4 there - with K 2.5 (17.44 in): per bar end;
   - #4 neighbours from 10 to 120 in and from 466 in to the end: the #5 start (no neighbour at 2 in) K 2.5
     although a neighbour starts inside its development length, the #5 end (neighbour present at 478) K 1.55:
     the bars present AT the bar end count.
   All probes and C5 exact at every point afterwards (no row over 0.1 %). JSON default ("fixed", K = 2.5)
   unchanged. Verification case "T-Inverted T bars neighbour spacing" (the third probe plus bottom #6 pairs
   3.5 in apart, K 1.83).
   Holdout correction (r4 holdouts): the lower bound of (cb + Ktr)/db is ACI's simplified Table 25.4.2.2, not a
   fixed 1.0 - Eriksson uses the lesser ld of 25.4.2.3 and the table: K = min(2.5, max(cb/db, Ks)), Ks = 1.5
   (the table's 1/25 for No. 6 and smaller, 1/20 for No. 7 and larger) where the clear spacing to the nearest bar
   present at the bar end is at least 2 db and the clear cover (cover − db/2) at least db, else 1.0 (3/50, 3/40);
   Ktr = 0 and the table's first row (clear spacing ≥ db with code-minimum stirrups) is not used, even with
   stirrups provided. Mesh wires are developed on their cover alone (no neighbour; ld = max(ACI, 2 × cross-wire
   spacing, 8 in) as before); they still count as neighbours of bars. Evidence (release ld backed out of
   `ProvidedTensionSteel`; each holdout varied one thing the investigation's probes held fixed):
   - a vertical stack of two #6 (2.5 in apart, clear 1.75 in = 2.33 db) on an inverted tee: K 1.5 at both ends
     (ld 34.88 in), not half the clear spacing's 1.167 (44.85 in) nor the cover's 2.5;
   - double tee flange bars: #5 bars 2 in from a #4 (clear 1.44 in ≥ 2 db, cover 1.0 in): K 1.5 for both (half
     the clear spacing 1.15 / 1.44); four #4 at 2 in: 1.5 either way;
   - #7 pair 1.5 in apart (clear 0.625 in < db) on an L beam: K 1.0 (half the clear spacing 0.357);
   - #6 pair 1.75 in apart (clear 1.0 in = 1.33 db): K 1.0 - with no stirrups and with #4 stirrups at 6 in
     provided (the table's first row would give 1.5, Ktr = 40 Atr/(s n) about 2.44);
   - a vertical stem mesh wire with a #8 bar 1.0 in from it (L beam) or a #4 bar 0.5 in from it (inverted tee) at
     the wire's end: the wire develops over 12 in (2 × 6 in cross wires) as without the bar; the bars develop
     with K 1.0 from the wire;
   - one #4 beside only one of a pair of #5 bars (inverted tee, at each end): the neighbour sets K for that bar
     alone (per bar, not per group).
   With the per-end fixed floor 1.0 the holdouts were up to 12.9 % off (release As provided; φVn 0.67 %, φMn
   0.22 %); after the correction all of them, the probes, C5 and the corpus are exact (rows identical).
   Verification case "T-Inverted T bars clear spacing table" (the stack, the 1.33 db pair, the wire beside a
   bar). Not probed: bars across a void, lap splices (two bars ending at the same point), Ktr from ties around
   bars in a flange.
40. (Not modelled; warned) A line load entered backwards - its start past its end along the member, e.g. the
   End datum with start 50 / end 400 in. dt_solver applies it over its span (the import swaps the ends);
   Eriksson Beam v5.3 applies it by its analysis points: probes (624 in inverted tee, D 200 + Dnc 1500 plf at
   −16 in) give identical results for "start 224 / end 574 from the start" and "start 400 / end 50 from the
   end" (both exact in dt_solver), and identical - but different - ones for "start 50 / end 400 from the end"
   and "start 574 / end 224 from the start": the torque then takes the load only from the first analysis point
   after 224 in to the last one before 574 in (224.5 .. 573.5 with points every 0.5 in there; 224.64 .. 567.84
   with the default grid), the shear a different amount again (part of the interval before the start). The
   effect depends on the analysis-point grid - no code rule; on the discovery case "T-girder template R4 C16"
   (built that way first) reactions up to 0.6 %, Tu 2.3 % off and every threshold quantity after them
   (torsion design on/off, Vci, horizontal shear). The import warns ("entered backwards ... enter it
   start-to-end"); the discovery case was rebuilt start-to-end (exact).
41. (Resolved for .ebf imports) Strands debonded at one end only or unequally, and the strand development
   multipliers (round 5).
   (a) Development (ACI 25.4.8.3) of a strand debonded at one end only. dt_solver multiplied lt and ld by the
   debonding multiplier (ACI 25.4.8.1(b)) from the nearer bond point of any debonded strand - from its bonded
   member end too. Eriksson multiplies only from the end where the strand is debonded: the strand's developed
   stress is the lesser of its two ends' ramps, each with that end's own lengths - from the debonded end lt and
   ld × the debonding multiplier, from the bonded member end the lengths of a fully bonded strand (× the strand
   development multiplier, (b)). Not the nearer end's ramp alone: near the bonded end of a short bonded length the
   debonded end's longer ramp can govern. A strand debonded at both ends, by any lengths, is the same under
   every rule. It sets φMn in sagging and hogging (the top strands too), the developed area and the strands'
   depth dp, and with dp Vcw / Vci, the torsion steel and the horizontal shear. Corpus (before → after, worst
   relative difference): "MP LB debond start equal" (L beam 55 ft, 4 strands debonded 96 in at the start only)
   φMn along the member 7.8 % → 7e-5, torsion At/s 5.5 % → 8e-7, horizontal-shear Av 3.7 % → 8e-8, Vci 0.55 %
   → 1e-8; "MP LB debond 055 start" (its 0.55-pull strands debonded 120 / 0) φMn 8.2 %, At/s 8.6 %, Av 7.4 % →
   ≤ 7e-5; "T-Spandrel N2 28ft mixed pull one-end debond" φMn 17.8 % → 2e-5; "ck_it50_unt_s96_dnc31_db3132"
   (inverted tee, top strands debonded 132 in at the start, 96 in overhang there) Vs required 11.4 %, Vcw 2.5 %,
   φMn 0.46 % → ≤ 2e-6. New probes varying one input at a time; φMn along the member with the multiplied
   lengths from both ends / this rule / the nearer end's ramp alone:
   - inverted tee 36 ft, 4 strands debonded 120 in at the end only: 6.5 % / 3e-5 / 2.0 %; the same with the
     debonding multiplier 1.5: 4.3 % / 3e-5 / 3e-5;
   - L beam 40 ft, 0.55-pull row with 4 strands at 0 / 110 and 4 0.70 strands at 60 / 150: 9.6 % / 4e-5 /
     2.1 % (At/s 13.6 % / 5e-7 / 5e-7);
   - spandrel 30 ft (mixed pulls), groups at 0 / 140 and 120 / 0: 17 % / 2e-5 / 6.9 %;
   - double tee 40 ft, pairs at 0 / 150 and 100 / 0: 13 % / 9e-7 / 9e-7;
   - girder template untopped, top strands debonded 132 in at the start, 72 in overhang at the end (hogging over
     the support, where they develop from the end face): 20 % / 1.5e-6 / 1.5e-6 (summary φMn 18.5 %);
   - L beam 28 ft, 4 strands at 0 / 170: 7.8 % / 5e-5 / 4.7 %.
   `criteria.debond_dev_ends = "end"` (.ebf imports; default "strand", the conservative reading of ACI:
   flagged in JSON / GUI results when a strand is debonded at one end only).
   (b) The strand development multiplier (Eriksson's StrandDevelopmentMultiplier) scales the transfer length as
   well as ld wherever a strand is bonded from a member end - the transfer of its prestress (force, stresses,
   shear) and the start of its development ramp, lt and ld × the multiplier; from a debonded end lt and ld take
   the debonding multiplier alone, not their product nor the larger of the two. dt_solver applied it to ld only.
   Found on the inverted tee above with the multiplier 1.3 (the transfer-zone force 30 % off, now 9e-9; φMn
   1.5e-5) and confirmed on two holdouts built afterwards: "T-Spandrel HS1 32ft sdm 1.6 ddm 1.25 one-end" (a
   debonded end × 1.25: every stage's force 5e-9; × max(1.6, 1.25): 4.9 %; × 1.6 · 1.25: 8.6 %; the multiplier
   on ld only: 60 %) and "DT HS2 36ft sdm 1.2 one-end pairs handling" (handling stages: 4e-9; on ld only:
   20 %). `criteria.strand_dev_scope = "lt_ld"` (.ebf imports; default "ld"; flagged when the multiplier is
   not 1). No corpus member has a multiplier other than 1.
   (c) With mixed pulls and the proportional split (item 3 (b)) the loss ratio Eriksson reports (Losses.TL) is
   TL over fpu times the transferred-area mean pull at the point - the fraction every strand loses - not TL /
   fpj; the two differ where a strand of another pull is absent or part-way through its transfer length at
   midspan. The solver's loss ratio (`loss_ratio`, the summary and the reports) is that fraction then (TL in
   psi was already exact): N2 (strands 1 2 18 in past their 150 in debond point at midspan) 2.9 % → 2e-8, the
   round-4 probe "T-Spandrel LT4 25ft debond 130" 2.0 % → 6e-8.
   (d) The cracked analysis at an end debond point takes item 17's floating-point test: "T-Spandrel HC 30ft
   debond 150 single pull" Icr 61 % → 4e-14, Δfps 52 % → 2e-5, live and total deflection along the member
   0.38 % / 0.30 % → 1.5e-6; the double tee "DT HO3 65ft cantilever flange mesh bars debond84 Vs" Δfps at its
   hogging points 1.1 % → 3e-8 (its Icr there, 0.12 %, had been taken for item 17's bisection envelope).
   (e) The force near the bonded end (round 4: in place 3.3e-4 low on "MP LB debond start equal") is item 34's
   rule - each strand's lt from the station nearest the centre of its own bonded length - now within 1e-9.
   Verification cases "T-Spandrel N2 28ft mixed pull one-end debond" (the round-4 holdout: (a), (c)) and
   "T-Spandrel HS1 32ft sdm 1.6 ddm 1.25 one-end" ((a), (b), (d)); recipes in `make_api_cases.py`. Corpus: 40
   rows better, none worse, rows over 0.1 % 295 → 255.

Other Eriksson options reproduced: user analysis points (`Settings.AnalysisPoints` → `extra_points_in`, rows
flagged `user_point`; values at the points match Eriksson), pattern live load on ledges
(`StructuralModel.PatternLiveLoads`: each live combination repeated with the eccentric live load on one side
removed — Tu = 1.6·w·e·L/2 exactly as Eriksson; which variants, item 29), the torsion cross-section limit as a check row (Eriksson's
"Section exceeds geometry limit for torsion" / "Tu > Tu,max", evaluated from the support when
CheckShearTorsionWithinCriticalDistance is on, else from the critical section), legacy Eriksson 4.x files
(the shipped templates: ConcreteFinal/ConcreteTopper blocks).

Input checks and defaults:
- `validate.py` rejects impossible input with a one-line message (strands, drape points or bars outside the
  concrete, stems off the flange, bearings/lifts beyond the member, f'ci ≤ 0 or > f'c, non-numeric values,
  unknown JSON keys, load cases with no combination — a warning for Eriksson files, which ignore such loads).
- Pass/fail covers every stage (release with bonded reinforcement, stripping, handling, construction), 1.2Mcr ≤
  φMn, the shear section limit, provided stirrups and Av,min, service class/Δfps, compression and deflections.
- JSON defaults use ACI 318-14 release limits and ASCE 7-16 combinations including snow. Eriksson files keep
  their own limits; a warning is printed when they exceed ACI.
- `.ebf` import refuses dapped ends only (and a ledge standing above the top of the stem, item 31); it warns about
  horizontal point moments, lateral loads, mesh used for Av, stirrups in "Av required" mode, shoring, varying
  topping and ledge design, and about what it reads
  Eriksson's way: strands left out (item 24), group ID texts that do not number the strands in order (item 24),
  a stored topping width that Eriksson recalculates and a haunch it ignores or resizes (item 25). Inputs
  dt_solver does not read (found by comparing every field of the girder, L beam and spandrel files with what
  the importer reads) are warned about when they hold anything but the value every sample and verification
  file holds: time-dependent losses (LossMethod 1; PCI losses are used), a torsion φ other than the shear φ,
  area loads (LoadType / tributary width), and the options listed in `ebf_import.UNREAD` (transient load
  sustained, live-load regain, deflection stiffness multiplier, mild steel in deflections, Ec multipliers,
  flexure ignore distance, shear cover, shear / torsion reduction near supports, flange in shear / torsion,
  treat as slab, non-composite topping, self-weight eccentricity, ignored overhang loads, four-point picks).

Eriksson behaviours reproduced deliberately: roof loads are case R, transient when "treat roof loads as live"
is on, otherwise sustained; shear is also checked inside the critical section; the summary tension is the
largest tension at any fibre of the precast or at the top of a composite topping, whichever is the larger
fraction of its own Class U limit (item 33); the summary shear is the largest positive Vu; the summary Vs
required is the Vs at the point needing the most Av/s for strength (= Vs / (fy d), `Vs_req_at_av_max`; it differs from the
largest Vs, `Vs_req_max`, only next to a bearing with Mu < 0 on a topped member, whose deeper hogging d of
item 5 carries more Vs with less Av/s: "T-L Beam overhang" 92.16 kip at x = 11 in, not 92.73 kip at the
bearing, and three overhang probes); the in-place camber multiplier is
applied to the camber from fpj − ES − RE at the final transfer length (manual losses: half the final loss;
item 22; with mixed pulls the loss is a fraction of the mean pull of the strands present at x, item 3 (c));
deflections are integrated from the curvature at the analysis stations (item 22; it matches
Eriksson's numbers only with Eriksson's own stations, which verify_all passes - the CLI and GUI use dt_solver's);
the floor live load's deflection of a cracked member is taken with the cracked fraction of the whole
combination (item 22); a double-tee strand group fills
the first and last stems only; a one-column strand group sits midway between its left and right column
locations, as a one-column rebar group does (item 24); hollow-core results are reported per foot in Eriksson,
of the topping's width where it is wider than the slab (dt_solver keeps whole-slab values; `per_foot`
converts; item 25).


42. (Resolved for .ebf imports) Eriksson's live-load regain of prestress (LossParameters.IncludeLiveLoadRegain;
   GitHub issue 2). dt_solver read no regain (the input was only warned as unread), so with it on every in-place
   loss was a little high and φMn in the development zones 0.19-0.28 % low (a user's ledged spandrel, 37 ft,
   0.111-pull dummy strands, top and mid-height strands). Eriksson, with the regain on:
   (a) Each load combination's in-place loss has a negative term LR = -n f_cl, n = Eps / Ec and f_cl the
   concrete stress at the prestress centroid (the section of f_cds) of the combination's live loads - L, Lr, S at
   full value whatever their factors, and the roof load R in every combination, the dead-only ones too (its
   1.0D / 1.4D LR is R's alone; 1.0D + 1.0L, which holds no R, has L's and R's). TL is less LR; with mixed
   pulls and the proportional split each strand gains in proportion to its pull over the transferred mean pull
   at x, as the losses are shared. It sets each combination's service stresses, Vci / Vcw (fpe, fpc) and φMn
   (its fse in the strain compatibility; each strength combination has its own capacity, the reported one the
   first combination's).
   (b) The in-place transfer length - so the force near the ends (ES, CR, RE there) and the development ramp -
   comes from the midspan fse plus the largest gain (every regain case). The ramp starts from that higher fse
   with the longer lt: the transfer zone is unchanged and full development comes sooner (the φMn found low).
   Matched with the installed Eriksson engine on the issue's design (16 variants: strand groups removed one at a
   time, all pulls 0.7, dead and live loads scaled; the gap scaled with -LR exactly, 0.999), then on two
   holdouts built afterwards, now suite cases "T-Spandrel 30ft live regain roof" (mixed pulls, untopped) and
   "T-Inverted T 50ft live regain roof" (topped, wind combinations): LR, service stresses, Vc / Vci / Vcw to
   ≤ 2e-6, each combination's φMn to ≤ 3.4e-5; the issue's design: φMn 0.28 % → 2.8e-5, the stresses 0.37 % →
   4e-6. The rule for R in the combinations without it rests on these designs alone (L and R the only live
   loads). `criteria.losses.live_regain` (read from the file; default False, the conservative choice).
   Still open on the issue's design, the same with the regain off: Vc / Vcw 13.8 % at the last station
   (4 in from the end, 1.4D).
43. (Resolved for .ebf imports; option for grades above 60 ksi) Steel grades in shear and torsion (`shear_fy_limit`). dt_solver
   took the transverse (stirrup) grade for everything in torsion; the round-4 holdout "HO SP hooked 10 fy40
   fc8000" (slender spandrel, rebar fy 40 ksi, transverse 60) had torsion Aℓ 33 % low (= 1 − 40/60).
   Eriksson reports `Strength.Torsion.FyTransverse` (its TransverseSteel grade) and `FyLongitudinal` (its
   RebarSteel grade - not the mesh grade: "HO SP mesh W31 fy80" reports 60). Probed on an inverted tee with
   eccentric ledge loads, the L beam and the 30 ft spandrel with rebar fy 40 / 60 / 75 and transverse fy 40 /
   60 / 75, one at a time and crossed (40 / 75, 75 / 40), under Zia-Hsu, ACI, the slender-spandrel method and
   the spandrel template's Σx²y = 0 Zia-Hsu (33 probes; every torsion and shear row exact afterwards):
   - fyt, the transverse grade: Vs, Av required, Av,min, the horizontal-shear ties, the torsion ties At/s of
     every method and the minimum closed ties (Zia-Hsu 50 bw/fyt γ², ACI max(0.75√f'c, 50) bw/fyt);
   - fy, the rebar grade, in the longitudinal steel: ACI Aℓ = (At/s) ph (fyt/fy) cot²θ and Aℓ,min =
     5√f'c Acp/fy − max(At/s, 25 bw/fyt) ph fyt/fy (22.7.6.1, 22.7.5.1); slender spandrel Aℓ = Asv/s · L ·
     fyt/fy (the ties' force carried by the longitudinal steel); Zia-Hsu Aℓ = max(2At(x1+y1)/s, [400 x/fy ·
     Tu/(Tu + Vu/3Ct) − 2At/s](x1+y1)) with 2At/s not less than 50 bw/fy (1 + 12 fpc/f'c) - the Handbook's one fy
     read as the longitudinal steel's in both 400 x/fy and that floor, and 2At(x1+y1)/s as written (no fyt/fy):
     of the 81 ways of placing fyt, fy or 60 ksi in those four places only this one reproduces all seven L-beam
     probes (the next best is 9 % off). Before, ACI and slender Aℓ were off by exactly fy/fyt (0.667 at rebar 40,
     1.25 at 75, 1.5 at transverse 40, 0.8 at 75, 0.533 at 40 / 75), Zia-Hsu Aℓ by 0.36 to 2.7;
   - ACI 22.7.6.1.2's θ = 37.5° where Aps fse ≥ 0.4 (Aps fpu + As fy), and ACI 9.6.3.3's Av,min alternative
     Aps fpu / (80 fyt d) √(d/bw), which applies to the same members only: As are the bars in the lower half
     present at x, whole area however little developed, at the rebar grade (an 8 in ACI spandrel with four #9
     bottom bars: 37.5° with fy 40, 45° with fy 60 and 75; the same bars near the top: 37.5°; #9 bars from 2 in
     count at 2.05 in, not at 1.95 in). dt_solver counted every bar wherever it was, and took the Av,min
     alternative always (not conservative where bars put the member below the 0.4 condition: Eriksson's
     `AvMinimum` there is max(0.75√f'c, 50) bw/fyt; the alternative was 41 % below it on that spandrel).
   Grades above 60 ksi: Eriksson uses them as entered (the 75 ksi probes are exact). ACI 318-14 Table
   20.2.2.4(a) limits fy and fyt to 60 ksi in shear (deformed-bar stirrups; 80 ksi for welded deformed wire)
   and torsion: `criteria.shear_fy_limit = "aci"` (JSON / GUI default) caps both at 60 000 psi (the 80 ksi of
   welded wire is not taken: conservative); "eriksson" (.ebf imports) does not, and is flagged in the
   Eriksson-options message where a grade above 60 ksi is used. JSON takes the transverse grade as
   "stirrups": {"fy_psi"} (default 60 000; to_dict writes it, so a model opened from an .ebf keeps it);
   "mild.fy_psi" stays the bars' grade, which is also the torsion longitudinal steel's.

## Volume-change shortening (`checks/shortening.py`, double tees)

A plug-in design check (see `checks/__init__.py`); formulas and their PCI Design Handbook / ACI 209R sources are
in the module docstring. Matched black-box against Eriksson Beam v5.3's deflection-summary shortening
(Results.Construction.Shortening), which Eriksson reports for every member; dt_solver runs it for double tees
(the vibration analysis was dropped by the user).

- Axial = integral of P/(At Eci) x (1 + Ct) + shrinkage: ACI 209R creep (2.35, t^0.6/(10 + t^0.6),
  1.27 - 0.0067 H, 2/3 (1 + 1.13 e^(-0.54 V/S))) and shrinkage (780e-6, t/(55 + t) whatever the cure,
  1.40 - 0.0102 H / 3.0 - 0.03 H, max(1.23 - 0.152 V/S, 0.2)); RH factors 1.0 at H <= 40 %; V/S = net area /
  perimeter including voids; t = time at loading (days), L = member length.
- Flexure = 2 yb tan(theta) at the bottom, -2 (h - yb) tan(theta) at the top, theta = half the curvature
  integrated over the member (construction prestress about the transformed section, self weight only on the
  in-place bearings, cantilevers included); with manual losses the prestress is fpj (1 - initial / 2).
- With Eriksson's own construction prestress the formulas reproduce its values to 1e-6; end to end (with the
  construction-stage relaxation of item 1) within 0.03 % on the axial and 0.1 % (≤ 0.0002 in) on the small
  flexure terms, the integration of P(x) along the member between the analysis points.
  "Modify concrete extents" daps are not cut from the section (KNOWN, up to 4 % on flexure).
- Verification: `verification\cases_shortening.py` builds humidity / age cases through Eriksson's API,
  `extract_shortening.py` saves Eriksson's results (one case per .venv32 process), `check_shortening.py`
  compares (also inside `python -m dt_solver verify`).
