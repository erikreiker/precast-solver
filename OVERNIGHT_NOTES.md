# Overnight notes (2026-12-15 → 16)

Running log of decisions and assumptions made while you were away. Branch: `feature-parity` (pushed to GitHub after each checked piece). `main` is untouched.

## Needs your decision
_(none yet)_

## Scope you set
- Products: double tee, T-girder (inverted tee), L-girder, spandrel only. Hollow core, stadium riser, single / 3-stem tee and polygon apps are left working as they are, not extended.
- Dropped: ledge design (PCI edition changed), vibration, lateral loads on spandrels.
- Shortening: double tees only.

## Decisions and assumptions
1. **Dap check, two modes.** Files opened from Eriksson (`.ebf`) reproduce Eriksson exactly (incl. its unconservative habits: reaction halved per web even for a single tee, φVn from *required* Av/Ah, shear span a = 0 by default). Designs made in the GUI / JSON use a stricter "design" mode: real stem count, provided bars, geometric shear span, plus two checks Eriksson doesn't run (shear-friction limit ACI 318-14 Table 22.9.4.4, a/d ≤ 1). Switch with the advanced `eriksson` option.
2. **Bearing:** plain-concrete capacity exceeded is shown as "end reinforcement REQUIRED (As, Ash)" rather than a FAIL, the same way shear shows "stirrups required". Eriksson's quirks (Cr from min(lb²/2, 9 in²), crack length fixed at 21 in, tee web width from a stem-count formula) are reproduced and documented in `dt_solver/checks/bearing.py`.
3. **Release steel:** Eriksson uses fs = 0.6 fy ≤ 30 ksi (verified at fy 40/60/75); we now match.
4. **GUI verdict:** three states — PASS, PASS – reinforcement required (stirrups, torsion At/s and Aℓ, slender-spandrel Asv/s, crack-control spacing, bearing As/Ash listed in the banner), FAIL.
5. **Ledge-load sign:** T-girder + = right ledge; L-girder and spandrel + = toward the ledge (matches Eriksson import).
6. **Slender-spandrel torsion** formula was inferred by probing Eriksson with 6 tieback layouts (not from the PCI text). Two of its limit checks (CheckLine22, TuMax) not yet reproduced.
7. **Section key names** for T-girder / L-girder / spandrel JSON (`flange_width`, `stem_width`…) have no `_in` suffix unlike double tee. Left as is to avoid breaking saved files.
8. **"System out of memory" dialogs** come from the 32-bit Python running Eriksson. A watcher script (scratchpad `dismiss_oom.ps1`) clicks OK on those dialogs only, and Eriksson runs are now one case per process.

## Done (pushed)
- Plug-in check framework, Eriksson probe tool
- `ebf_api`: edit .ebf files from Python / CLI (46 tests, verified in Eriksson), Fable-reviewed and fixed
- Dapped ends (7 cases exact) + Fable fixes
- Bearing design (48 cases exact)
- Product apps + single-column GUI, Fable-reviewed and fixed
- Core: horizontal shear, crack control flag, torsion (ACI, Zia-Hsu, slender spandrel), release fs

## In progress
- Core solver: IT/L composite block (D8), shear d near IT/L ends, cracked live deflection (D7), crack-control Δfps with bars, mesh as Av, relaxation, flange bar development, DT cantilever hogging, dap ModifyConcreteExtents, Eriksson template import error.
- Shortening for double tees; vibration removal.
- Second Fable GUI review.
