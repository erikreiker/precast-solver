# Handoff: precast solver (dt_solver) — Eriksson Beam feature parity

Goal: `dt_solver` should do everything Eriksson Beam v5.3 does for pretensioned precast members, with every
feature checked against Eriksson's own engine. Pure Python solver + local browser GUI; Eriksson is only used
to build and check verification cases.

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

1. **Live deflection of partly cracked members (D7)** — resolved (README known difference 2): PCI bilinear,
   f = max (Ma − Mcr)/Ml, with Icr of the cracked transformed section varying along the member (Eriksson's
   `SectionProperties.CompositeCracked` per point); 0.2–2.6 % from Eriksson. Left: our no-tension state is a
   little more cracked than Eriksson's where cracking is light (Icr 3–11 % low there; exact when heavily cracked).
2. **Crack-control Δfps with bonded bars** — 9–11 % low (strands only: 1–3 %). The required/not flag matches.
   The cracked section properties match Eriksson's with the bars, so the gap is in its Δfps definition
   (candidates ruled out in README item 8).
3. **Spandrel mixed-pull φMn near the ends** — 3.67 % (README known difference 3).
4. **Early relaxation** (construction stage, ~0.1–0.3 % on prestress force; Magura used).
5. **Flange bar development** — no case isolates it (DT overhang development zone only).
6. **Dap "modify concrete extents"** — recess not cut from the member analysis; Eriksson's own output for it
   degenerates (summary φMn 0).
7. Not read from `.ebf` (warned): mesh `UseForAv`, stirrups in "Av required" mode, horizontal point moments
   (lateral loads dropped by the user).
8. Not modelled at all: provided interface ties for horizontal shear (only the requirement is reported), provided
   torsion ties / longitudinal torsion steel, pattern for eccentric roof / snow (Eriksson patterns L only).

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
`cracked.py`, `statics.py`, `shapes.py`, `section.py`; `checks\` (dap, bearing, shortening plug-ins);
`products\` (one module per product, `results.py` verdict/highlights, `stations.py` analysis locations);
`gui\server.py`, `gui\home.html`, `gui\app.html`, `gui\static\`; `ebf_api\` (.ebf editing API + CLI);
`verification\check_*.py` / `extract_*.py` / `cases_*.py` per plug-in, `test_dap.py`;
`verification\verify_all.py` (KNOWN list, tolerances), `compare.py`, `make_api_cases.py`, `make_cases.py`,
`extract_reference.py`, `results.md`; `FINDINGS.md` (Eriksson scripting notes).
