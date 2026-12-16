# Overnight notes (2026-12-15 → 16)

Decisions and assumptions made while you were away. Branch `feature-parity`, pushed to GitHub after each
checked piece; `main` is untouched. Last check: `python -m dt_solver verify` **PASS on 82 Eriksson cases**,
JSON save/reopen identical on every case, `.ebf` API 46 tests, dap 6 tests, geometry 10/10.

## Status: feature parity for your four products is done
Double tee, T-girder (inverted tee), L-girder and spandrel match Eriksson Beam on everything it reports for
them, except the small documented gaps below. Every piece was reviewed by Fable and the findings fixed.

Remaining, documented differences (`dt_solver\README.md` "Known differences", `HANDOFF.md`):
- Early relaxation: Eriksson's relaxation loss at 8 h / 720 h is ~25 % lower than ours (≈0.1–0.3 % of prestress force).
- Double-tee flange bar development: no test case isolates it.
- Dap "modify concrete extents": recess not cut from the member analysis (Eriksson's own output for it breaks down).
- Not modelled: provided horizontal-shear interface ties and provided torsion ties (only what is *required* is reported); Eriksson's separate lateral (biaxial) analysis for spandrels (you dropped lateral loads).

## Needs your decision
- **Merge to `main`?** Everything is on `feature-parity`. Say the word and I'll open a pull request or merge.
- **Out-of-scope samples still FAIL as shipped** (old `samples\Inverted T 50ft.json`, hollow core, polygon, stadium riser). Left alone per your scope; I can delete the old IT sample or fix them if you want.

## Scope you set
- Products: double tee, T-girder, L-girder, spandrel only. Hollow core, stadium riser, single / 3-stem tee and polygon apps still work but were not extended.
- Dropped: ledge design (PCI edition changed), vibration, lateral loads on spandrels. Shortening: double tees only.

## Policy used throughout
Where matching Eriksson would be **unconservative**, that behaviour is switched on only for files opened from
Eriksson (`.ebf`), so verification still matches; designs made in the GUI or JSON get the ACI / conservative
choice. A results message lists any Eriksson-only options active on a GUI/JSON design. Applies to: dap check,
hogging-zone shear depth, cracked live deflection, crack-control spacing factor, cracked-section prestress,
mixed-pull loss split, relaxation pull.

## Decisions and assumptions
1. **Dap check, two modes.** `.ebf`: exactly Eriksson (incl. reaction halved per web even for a single tee, φVn from *required* Av/Ah, shear span a = 0). GUI/JSON: real stem count, provided bars, geometric shear span, plus checks Eriksson doesn't run (shear-friction limit ACI Table 22.9.4.4, a/d ≤ 1). Eriksson's code class is literally `PciDesignHandbook_7th.DapChecks`, so the 7th-edition method is what it uses.
2. **Bearing:** plain-concrete capacity exceeded is shown as "end reinforcement required (As, Ash)", like "stirrups required", not as FAIL. Eriksson's quirks (Cr from min(lb²/2, 9 in²), crack length fixed 21 in, tee web width from a stem-count formula) reproduced and documented.
3. **Release steel:** fs = 0.6 fy ≤ 30 ksi (ACI R24.5.3.2; Eriksson matches at fy 40/60/75).
4. **GUI verdict:** PASS / PASS – reinforcement required (stirrups, torsion At/s & Aℓ, slender Asv/s, horizontal-shear ties, crack-control spacing, bearing As/Ash listed) / FAIL.
5. **Shear and torsion inside h/2 of a support** are shown greyed "not checked" (ACI 9.4.3.2) unless a point load or dap is inside that zone.
6. **Shear + torsion cross-section limit (ACI 22.7.7.1)** is a pass/fail check, from the support when "check shear within critical distance" is on (as Eriksson does). The spandrel template failed it (1.12), so I made the template a realistic passing design (10 in wall instead of 8 in) rather than weaken the check.
7. **Torsion method:** Eriksson double-tee files say "slender spandrel"; that method is used only for spandrels, others fall back to ACI with a warning. Slender-spandrel rules (Asv/s, TuMax, CheckLine22) were inferred by probing Eriksson, not from the PCI text — they match exactly on 9 cases.
8. **Cracked live deflection (Class T / C):** `.ebf` uses Eriksson's bilinear method with cracked I varying along the member (within ~1 %); GUI/JSON default is the PCI Handbook bilinear with one cracked I (15–25 % more deflection on lightly cracked tees). Option "Cracked live-load deflection" under Design criteria → More options.
9. **Crack control:** ACI 5/6 spacing factor only when deformed bars are in the tension-face layer (Eriksson applies it when any bonded bar or mesh is in tension — `.ebf` only). Stem mesh counts as shear steel only when it spans the stem and meets ACI 25.7.1.4 / 9.7.6.2.2.
10. **Deflection limits:** a support set back less than the member depth isn't treated as a cantilever; real cantilevers use 2a/n (stricter than Eriksson, which uses span/n everywhere).
11. **Ledges:** pattern live load matches Eriksson (each live combination repeated with eccentric live on one side only; Eriksson patterns live load L only, not roof/snow). Sign: T-girder + = right ledge; L-girder and spandrel + = toward the ledge.
12. **Templates:** double tee live load 62.5 → typical 50 psf; T- and L-girder templates got top bars so release passes. All four open as "PASS – reinforcement required".
13. **JSON key names** for T-girder / L-girder / spandrel sections (`flange_width`, …) have no `_in` suffix unlike the double tee — left as is so saved files keep working.
14. **"System out of memory" dialogs** came from the 32-bit Python running Eriksson when several runs overlapped. Eriksson runs are now one case per process; a watcher script clicked OK on those dialogs only while I worked (stopped now).

## What's new (all pushed)
- **Product apps + GUI**: launcher → one app per product; numbered input steps in one column (tables are row cards, no sideways scrolling); live section and elevation drawings; Strength and Service summary tabs (one row per location); **Analysis locations** step (your own points, quick-add midspan / tenth points / h from supports / point loads; also read from Eriksson files); 3-way verdict; undo (Ctrl+Z); keyboard-safe entry. Screenshots in `docs\screenshots\`. Start with `Start GUI.bat` or `python -m dt_solver gui`.
- **Check plug-ins** (`dt_solver\checks\`): dapped ends, bearing, double-tee shortening.
- **Core**: horizontal shear (check row + ties), crack control, torsion (ACI / Zia-Hsu / slender spandrel), ledge pattern live load, composite block through the haunch, shear depth near girder ends, cracked deflection, mixed pulls, mesh rules.
- **`ebf_api\`**: read / edit / validate `.ebf` files from Python or CLI for other agents (`python -m ebf_api --help`, `ebf_api\README.md`); every edit is all-or-nothing and was verified by opening the result in Eriksson.
