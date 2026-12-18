# Handoff: precast solver (dt_solver) — Eriksson Beam feature parity

Goal: `dt_solver` should do everything Eriksson Beam v5.3 does for pretensioned precast members, with every
feature checked against Eriksson's own engine. Pure Python solver + local browser GUI; Eriksson is only used
to build and check verification cases.

## C# / Revit port: continue on the work computer (branch `csharp-port`)

Branch `csharp-port` builds on `feature-parity`. It adds `csharp/`, a C# port of the solver, checks, products, GUI API and `ebf_api`, plus a Revit add-in that shows the same GUI pages in WebView2. Read `csharp/README.md` and `csharp/PORTING.md`.

**Status.** Done and pushed:
- 1065/1065 tests pass on net8.0 and on net48. That includes the golden replay of the Python API over 192 designs.
- The add-in builds for Revit 2025 (net8.0-windows) and Revit 2021–2024 (net48) with 0 warnings.

**On the work computer:**
1. Check out the branch:
   ```powershell
   git fetch; git checkout csharp-port
   ```
2. Install the .NET 8 SDK if it is not there. A per-user install needs no admin:
   ```powershell
   & ([scriptblock]::Create((iwr https://dot.net/v1/dotnet-install.ps1 -UseBasicParsing))) -Channel 8.0 -InstallDir "$env:USERPROFILE\.dotnet"
   ```
3. Run the tests:
   ```powershell
   & "$env:USERPROFILE\.dotnet\dotnet.exe" test csharp\PrecastSolver.Tests
   ```
4. Close Revit, then install the add-in. Use the work computer's Revit year:
   ```powershell
   powershell -ExecutionPolicy Bypass -File csharp\PrecastSolver.Revit\deploy.ps1 -RevitYear 2025
   ```
5. In Revit, check:
   - the **Precast** tab and its buttons
   - opening a `.json` and a `.ebf`
   - Analyze
   - Save (the Save As dialog)
   - Export report

**Not yet done or tested:**
- The add-in has never been loaded inside Revit. It has only run in the standalone host (`PrecastSolver.Revit.Host`).
- The net48 build (2021–2024) is only compiled.
- The Revit-model link (reading and writing piece parameters) is not built. `PrecastSolver.Revit/AnalyzeSelectedPieceCommand.cs` is the stub, and its comment maps piece parameters onto the JSON model.
- The add-in compiles against the Nice3point.Revit.Api reference packages, because the Revit 2025.5 API DLLs are built for .NET 10. If the work computer's Revit API DLLs are net8, `-p:RevitApiFromInstall=true` uses them instead.

**When the Python changes,** regenerate the C# reference and re-test:
```powershell
python csharp\golden\make_golden.py
python csharp\golden\checks\make_checks_golden.py
python csharp\golden\foundation\make_foundation_golden.py
python csharp\golden\ebf\make_ebf_golden.py
```
The port is in step with the Python of `wf/integrate-4` (5062bfa), including its new Eriksson-matching
options (`dt_solver\README.md`: `lt_iteration`, `hogging_defl_icr` with the top-face cracked analysis,
`bar_dev_compression` and the `mechanical` bar anchor, `drape_slope_tie`, `vp_sign`, `debond_point_test`,
`vs_cap`, `torsion_xxy_ledges`, `topping_strands` with the precast-only solver of the stages before the
topping, the bearing check's Eriksson service reaction, the `.ebf` stem eccentricity and width datums) and
the `ebf_api` changes (member width with a stem standing out, steel above the precast reported, a
stem location that centres an L beam's stem refused). The strength combinations' Mu / Vu / Tu sums use
`PySumFloats` (`DoubleTeeSolver.InPlace.cs`), CPython 3.12+'s compensated float `sum()`, so that ties at the
two ends of a symmetric member break as in the Python (`Py.Sum` stays the plain sum).
It also carries d1ba7a0 (one-end debonding, README item 41): `debond_dev_ends` and `strand_dev_scope`
(`DevEnds` / `DevStress` / `DevRamp` and `LtBondedMultiplier`), the mixed-pull loss `"ratio"` key and the
cracked analysis's `PastDebond` at an end debond point.
It also carries 639a3e4 (live-load regain, README item 42): `losses.live_regain` (`RegainCases` /
`RegainI` / `RegainStates`, the in-place lt from the midspan fse plus the largest gain), per-combination
prestress states (`PsService`, `PsStrength`) and strength capacities (`CapStrength`).
`TemplatesRebuildIdentically` compares `ebf_api/templates/*.json` byte for byte, so it fails in a checkout
that turned them into CRLF (`core.autocrlf=true`); the repository files are LF.

## State at handoff (updated 2026-12-16, branch `feature-parity`)

Scope set by the user: **double tees, T-girders (inverted tee), L-girders, spandrels** only. Other sections
keep working but are not extended. Dropped by the user: ledge design (PCI edition changed), vibration,
lateral loads on spandrels. Volume change (shortening) for double tees only.

- `python -m dt_solver verify` → **PASS on 69 cases** (every difference within tolerance or a documented
  KNOWN difference; list in `verification\verify_all.py`, reasons in `dt_solver\README.md`).
- Added since the first handoff (all verified against Eriksson unless noted):
  - Check plug-ins (`dt_solver\checks\`): dapped ends (PCI dapped-end design, 7 cases exact; Eriksson mode for
    .ebf, stricter design mode for GUI/JSON), bearing (48 cases exact), double-tee shortening (31 DT cases).
  - Core: horizontal-shear outputs and check row, crack control, torsion ACI / Zia-Hsu / slender spandrel
    (incl. TuMax, CheckLine22, cross-section limit), ledge pattern live load, release steel fs = 0.6fy,
    composite block through the haunch (D8), shear d near IT/L ends, hogging-zone d (Eriksson mode for .ebf),
    user analysis points (Eriksson `Settings.AnalysisPoints`), deflection with set-back supports.
  - `ebf_api\`: read / edit / validate .ebf files from Python or CLI (for agents), verified by opening and
    analysing the edited files in Eriksson.
  - Products (`dt_solver\products\`) and a redesigned single-column GUI: launcher → one app per product,
    stepped inputs, live drawings, Strength / Service summary tabs, analysis locations, 3-way verdict.
  - Policy: where matching Eriksson would be unconservative, that behaviour is used only for .ebf imports;
    GUI / JSON designs get the ACI / conservative choice (see `OVERNIGHT_NOTES.md`).
- Section types: double / single / multi-stem tee, inverted tee, L beam, spandrel (release checked cast flat),
  hollow core (Eriksson reports per foot), stadium riser (biaxial), free polygon.
- Implemented and verified against Eriksson: straight / debonded / harped strands (1–2 drape points, Vp in Vcw);
  rebar + mesh (transformed section, strain-compat flexure with development, shear d from tension steel,
  cracked analysis, release tension steel per ACI 24.5.3.2.1); stirrup zones (Av provided, Av,min); point loads,
  applied point moments, cantilevers with hogging capacity, pattern live load; wind pressure + suction;
  transportation / erection stages; manual losses; lightweight; mixed pulls; torsion (PCI Zia-Hsu / ACI);
  horizontal shear; camber / deflection along the whole member; load tables.
- GUI (`dt_solver\gui`): all inputs above, section drawing, checks table, charts, report, load table.
  `Start GUI.bat` or `python -m dt_solver gui` → http://127.0.0.1:8765/.

## Set up on the other computer

1. Copy this whole folder. Solver and GUI need only Python 3.8+ (no packages):
   `python -m dt_solver gui`, `python -m dt_solver analyze "samples\DT 50ft demo.json"`, `python -m dt_solver verify`.
2. Eriksson scripting (only to build new verification cases): Eriksson Beam v5 installed at
   `C:\Program Files (x86)\Eriksson Software\Eriksson Beam v5` (or set `ERIKSSON_BEAM_DIR`), 32-bit Python 3.12,
   then in this folder: `python -m venv .venv32` (using the 32-bit python) and
   `.venv32\Scripts\pip install pythonnet==3.2.1`. The `.venv32` copied from the old PC will not work.
   Smoke test: `.venv32\Scripts\python.exe -m eriksson_beam report "verification\cases\DT 50ft 750.ebf"`.
3. Run `python -m dt_solver verify` first to confirm the 37-case baseline on the new machine.

## How to add / check a feature (the loop used so far)

1. Probe Eriksson's object model with pythonnet (`.venv32`): open a case with `eriksson_beam.Beam.open(path)`,
   inspect `beam.project` (`clr.GetClrType(T).GetProperties()`), run the analysis
   (`p.InitializeAnalysisWorker(None)`; `p.AnalysisWorker_DoWork(p, DoWorkEventArgs(Stages.Inplace))`) and read
   `p.Results.InPlace` etc.
2. Build a case through Eriksson's API: add a function + entry to `CASES` in `verification\make_api_cases.py`,
   run `.venv32\Scripts\python.exe verification\make_api_cases.py "<name>"` (saves with Eriksson's own Save).
   Gotchas: the typical section is typed as its base class — set its properties with the `setp()` reflection
   helper; some properties are read-only (`TotalArea`, `Topping.IsIncluded` → use `ToppingType`); stirrup `Area`
   only updates when `BarSize` changes; `None` enum members need `getattr(type(x), "None")`; drape
   `SecondLocation` defaults to datum End.
3. Extract Eriksson's results: `.venv32\Scripts\python.exe verification\extract_reference.py "verification\cases\<name>.ebf"`
   (+ `extract_geometry.py` for section-property checks).
4. Implement in `dt_solver` (model.py → ebf_import.py → solver.py → json_input.py → report.py → GUI).
5. Compare: `python verification\compare.py "verification\cases\<name>.ebf"` (point by point, all stages),
   then `python verification\verify_all.py` (gated; exit code ≠ 0 on FAIL). Add KNOWN entries only with a reason.
   Also run `python verification\roundtrip.py` (JSON save/load must give identical results) and
   `python verification\check_geometry.py`.
6. Update `dt_solver\README.md`, rebuild the review page with `python verification\build_review.py --out <folder>`.

## Remaining work for feature parity (priority order)

Everything below is documented as KNOWN (with the reason) in `dt_solver\README.md` "Known differences".

Resolved (README): live deflection of partly cracked members (item 2, 0.1–1.2 %), crack-control Δfps and
spacing with and without bonded bars (item 8, ≤ 1.2 % / 1.5 %; Eriksson's stage-1 prestress Aps·fdc on
import, bar shrinkage + creep compression always), spandrel mixed pulls (item 3: loss split in proportion
to fpj and transfer-weighted mean pull on import; φMn ≤ 0.18 %, force / losses / stresses exact), stem mesh
used for Av ('Av provided' mode) and mesh-wire development (ld = max(ACI, 2 × cross-wire spacing, 8 in)),
stirrups in 'Av required' mode (ignored, as Eriksson), horizontal point moments (Eriksson ignores them unless
lateral loads are included), relaxation before the in-place stage (item 1: PCI relaxation with the stage's
losses × log10(t hr)/5, the 270 ksi low-relaxation constants for every strand, release losses at
transportation / erection, on import; every stage's losses and stresses exact).

1. (moved to Resolved: early relaxation, README item 1)
2. **Flange bar development** — no case isolates it (DT overhang development zone only; ~4 % longer in Eriksson,
   possibly (cb + Ktr)/db = 2.4 for flange bars - untested).
3. **Dap "modify concrete extents"** — recess not cut from the member analysis; Eriksson's own output for it
   degenerates (summary φMn 0).
4. Lateral loads (`IncludeLateralLoads`, incl. horizontal point moments): Eriksson then runs a biaxial (Mx / Mz)
   analysis with extra points; not modelled (warned).
5. Not modelled at all: provided interface ties for horizontal shear (only the requirement is reported), provided
   torsion ties / longitudinal torsion steel, pattern for eccentric roof / snow (Eriksson patterns L only).
6. JSON / GUI: `MildBar.cross_spacing` (mesh development) is not written by `json_input.to_dict` (not in this
   change's scope); JSON mesh keeps the 12 in bar minimum (conservative).

## Eriksson behaviours already matched (don't "fix" these)

Roof load is always load case R, factored with the combinations' R factor (not merged into L): transient when
"treat roof loads as live" is on, sustained (losses, long-term deflection) when off; combinations use the file's include flags,
and every included wind combination is also run with suction when wind load exists; summary shear = largest
positive Vu; summary tension = any fibre; deflection summaries = most downward point along the member;
manual losses: initial through construction, final = total final loss split 40/25/25/10 (ES/CR/SH/RE);
camber uses fpj − ES − RE; double-tee strand group fills the first and last stems only; rebar rows/columns
spread evenly, a single row sits midway; mesh wires centred in their range; stirrup zone credited from one
spacing before its first stirrup to one past its last; point moment +M0 drops the sagging moment across x;
hollow core forces per foot in Eriksson (ours whole slab, `per_foot` converts).

## Key files

`dt_solver\solver.py` (analysis), `model.py`, `ebf_import.py`, `json_input.py`, `validate.py`, `report.py`,
`cracked.py`, `statics.py`, `shapes.py`, `section.py`; `checks\` (dap, bearing, shortening plug-ins);
`products\` (one module per product, `results.py` verdict/highlights, `stations.py` analysis locations);
`gui\server.py`, `gui\home.html`, `gui\app.html`, `gui\static\`; `ebf_api\` (.ebf editing API + CLI);
`verification\check_*.py` / `extract_*.py` / `cases_*.py` per plug-in, `test_dap.py`;
`verification\verify_all.py` (KNOWN list, tolerances), `compare.py`, `make_api_cases.py`, `make_cases.py`,
`extract_reference.py`, `results.md`; `FINDINGS.md` (Eriksson scripting notes).
