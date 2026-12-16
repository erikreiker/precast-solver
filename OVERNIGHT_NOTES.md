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

## Added at your request (done, pushed 567c804)
- **Strength tab** (first Results tab): one row per location (supports, h/2, transfer lengths incl. debonded, harp points, point loads, midspan, your points), with Flexure / Shear / Horizontal shear / Torsion groups so it fits the column; becomes cards below 1180 px; governing value per column highlighted. **Service tab**: top/bottom stresses per stage per location.
- **Analysis locations step**: row cards (distance in ft + label), quick-add for midspan, quarter/tenth points, h from supports, each point load; drawn on the elevation as P1, P2…; saved in JSON as `analysis_points`. Locations are exact solver stations, not interpolated.
- Decision: shear and torsion at the support itself (inside h/2) are shown greyed as "not checked" (ACI 22.5.3.2) unless a point load or dap is in that zone, matching how they count toward the verdict.
- Decision: the ACI 22.7.7.1 shear + torsion cross-section limit is now a pass/fail check. Eriksson checks it right from the support when "check shear within critical distance" is on (as in its files), so we follow that option. Consequence: the spandrel template failed (ratio 1.12), so the template is being made a realistic passing design (thicker wall) rather than weakening the check.
- **Policy (applies everywhere):** where matching Eriksson would be unconservative, that behaviour is used only for files opened from Eriksson (.ebf) so verification still matches; designs made in the GUI / JSON get the ACI or conservative choice. Applies to: dap check, hogging-zone shear depth, horizontal-shear ties with lightweight concrete.
- Decision: Eriksson's double-tee files say "slender spandrel" torsion; that method is used only for spandrels, other sections fall back to ACI with a warning.
- Decision (revised after Fable's final review): cracked live deflection (Class T / C). Eriksson uses a bilinear method with a cracked I that varies along the member; it's ACI-permitted but 15–26 % lighter than the PCI Handbook hand method on double tees. So: `.ebf` imports use Eriksson's method (matches it within ~1 %); GUI / JSON designs default to the PCI Handbook bilinear with one cracked I over the whole length (more conservative). The older no-tension curvature method stays available as `criteria.live_defl_cracked = "fibre"`.
- Decision: crack-control spacing uses ACI's 5/6 factor only when deformed bars sit in the tension-face layer; otherwise 2/3. Stem mesh counts as shear steel only when it spans the stem depth and meets ACI 25.7.1.4/9.7.6.2.2.
- Decision: ledge pattern live load matches Eriksson's option (each live combination repeated with the eccentric live load on one side only).
- Decision: deflection — a support set back less than the member depth is not treated as a cantilever (Eriksson applies span/n everywhere; real cantilevers longer than the depth use 2a/n, which is stricter than Eriksson, documented as known difference 11).
- Decision: double tee template live load changed from 62.5 to a typical 50 psf.

## In progress
- Core solver: IT/L composite block (D8), shear d near IT/L ends, cracked live deflection (D7), crack-control Δfps with bars, mesh as Av, relaxation, flange bar development, DT cantilever hogging, dap ModifyConcreteExtents, Eriksson template import error.
- Shortening for double tees; vibration removal.
- Second Fable GUI review.
