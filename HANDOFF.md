# Handoff: precast solver (dt_solver) — Eriksson Beam feature parity

Goal: `dt_solver` should do everything Eriksson Beam v5.3 does for pretensioned precast members, with every
feature checked against Eriksson's own engine. Pure Python solver + local browser GUI; Eriksson is only used
to build and check verification cases.

## State at handoff

- `python -m dt_solver verify` → **PASS on 37 cases**: every difference within tolerance or a documented
  KNOWN difference (list in `verification\verify_all.py`, reasons in `dt_solver\README.md`).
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

1. **Dapped ends (PCI 5.6)** — not modelled; `ebf_import.unsupported` refuses files with `StructuralModel.Dap.Dapped`.
   Probe `DapInformation`, build dapped DT/IT cases, implement the dap checks Eriksson reports, then remove the refusal.
2. **Ledge design (PCI 5.5: hanger, punching, ledge flexure/shear)** — `StructuralModel.Ledge` (`LedgeDesignOptions`);
   only torsion from eccentric ledge loads is checked now. Inverted tee / L beam templates carry ledge loads.
3. **Live deflection of partly cracked members (D7)** — Eriksson's cracked fraction = PCI 1 − Mcr/Ma at midspan
   (reproduced exactly), but its deflection rule isn't Branson Ie or PCI bilinear with cracked Icr (probe results
   in README known difference 2). Ours is conservative except the 3-strand 2 ft hollow core (21 % low).
4. **Composite block through haunch + weaker topping (D8)** — φMn 0.3–1.4 % high on IT / L beam.
5. **Hogging zone**: Eriksson's negative cracking moment not reproduced; its shear d = h + tension depth (we keep
   max(d, 0.8h), conservative — probably leave, document).
6. **Early relaxation** (transfer / construction RE ~30 % different; Magura used) — find Eriksson's time function.
7. **Flange bar development** — Eriksson ~4 % longer for DT flange bars (fits (cb+Ktr)/db = 2.4, not 2.5).
8. Not yet read from `.ebf` (warned): mesh `UseForAv` (cross wires as Av), stirrups in "Av required" mode,
   horizontal point moments, lateral loads (`IncludeLateralLoads`), stadium-riser barriers (refused).
9. Done (verified point by point): horizontal-shear outputs (`Strength.HorizontalShear.*`, all
   demand/method/μe options), crack control (`Service.CrackControlRequired`, Δfps, spacing limit; Eriksson's crack
   width is 0 in every case), torsion details for ACI / Zia-Hsu / slender spandrel (At/s, Aℓ, Tc, Tmin, φTn,max),
   release steel fs = 0.6fy ≤ 30 ksi. Still open there: slender-spandrel CheckLine22 / TuMax, ACI torsion
   cross-section limit not yet compared, Zia-Hsu with Vu > φVn,max untested.
10. GUI polish for new features as they land; optional independent re-review of the new features
    (`verification\fable_review.md` holds the first review).

## Eriksson behaviours already matched (don't "fix" these)

Roof load is live when "treat roof as live", else sustained case R; combinations use the file's include flags,
and every included wind combination is also run with suction when wind load exists; summary shear = largest
positive Vu; summary tension = any fibre; deflection summaries = most downward point along the member;
manual losses: initial through construction, final = total final loss split 40/25/25/10 (ES/CR/SH/RE);
camber uses fpj − ES − RE; double-tee strand group fills the first and last stems only; rebar rows/columns
spread evenly, a single row sits midway; mesh wires centred in their range; stirrup zone credited from one
spacing before its first stirrup to one past its last; point moment +M0 drops the sagging moment across x;
hollow core forces per foot in Eriksson (ours whole slab, `per_foot` converts).

## Key files

`dt_solver\solver.py` (analysis), `model.py`, `ebf_import.py`, `json_input.py`, `validate.py`, `report.py`,
`cracked.py`, `statics.py`, `shapes.py`, `section.py`, `gui\server.py`, `gui\index.html`;
`verification\verify_all.py` (KNOWN list, tolerances), `compare.py`, `make_api_cases.py`, `make_cases.py`,
`extract_reference.py`, `results.md`; `FINDINGS.md` (Eriksson scripting notes).
