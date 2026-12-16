# Independent review of dt_solver (Fable) — directives for Opus 5.5

Reviewer method: read every module in `dt_solver\` and `verification\`; ran `analyze`, `compare.py` on Inverted T,
L Beam, Spandrel, Hollow Core and the 56 ft bearing-offset case, `check_geometry.py`, `loadtable`, and ~20 ad-hoc
probes against the reference JSONs. Status of each directive after it was worked through is given in `Review.html`.

## P1 — must fix

**D1. RESULT: PASS / load tables ignore transfer, stripping, construction stress failures, shear-section limits and 1.2Mcr.**
`report._passes` and `loadtable.evaluate` looked only at the in-place summary. Pass/fail must consume every stage,
Vs,req ≤ Vs,max, 1.2Mcr ≤ φMn, and report shear util > 1 as "PASS – stirrups required".

**D2. JSON input silently drops loads and accepts garbage.** Snow mapped to case S but default combinations had no S;
unknown keys ignored; strands outside the section accepted; stems outside the flange; bearings beyond the member;
f'ci = 0 → ZeroDivisionError; string φ → TypeError. Add a validator and snow combinations.

**D3. .ebf importer silently ignores features that change the answer** (draping, rebar, mesh, stirrups, daps,
torsion, point moments, pattern live load, shoring, varying topping, lateral loads). Implement, refuse, or warn.

**D4. Wind pressure and suction are netted into one case;** Eriksson runs them as separate cases. Carry them
separately and expand wind combinations.

**D5. Transfer stress-limit defaults (JSON path) are not ACI 318-14** (0.70 f'ci / 6√f'ci everywhere; ACI: 0.60 / 3√
except at ends of simply supported members). Matches Eriksson but is unconservative. Default to ACI; warn on looser
file limits; construction stage should use service limits.

## P2 — should fix

- **D6.** Flag Vs,req above 8√f'c bw d (ACI 22.5.1.2).
- **D7.** Live-load deflection of cracked members: use a bilinear approach instead of no-tension for the whole
  composite moment (DT 55 ft −0.85 vs −0.57 in).
- **D8.** Composite compression block through two concretes: φMn 1.4 % above Eriksson on the L beam; offer a
  conservative "topping strength" option and report c and a.
- **D9.** 1.2Mcr ≤ φMn computed but not flagged or part of pass/fail.
- **D10.** Load tables replace all loads with one uniform load; refuse designs where that distorts the loading.
- **D11.** Report fps as T/Aps (Eriksson's definition), keep fps_max secondary.
- **D12.** Verification harness: injective combination matching, tolerances with PASS/FAIL and exit code,
  per-foot scaling only for in-place hollow-core results, compare more quantities.
- **D13.** Additional verification cases to generate when Eriksson is available (pressure+suction, 0.6 in strands,
  lightweight, point loads on a DT, roof as sustained, stirrups, transportation/erection, cantilevers, mixed vs
  same pull, manual losses, untopped IT/L, non-composite topping, 2 ft hollow core, 3-stem and single tee,
  Class C DT, varying topping).
- **D14.** Spandrel mixed pulls: the remaining near-end P difference is a transfer-length effect; keep per-strand C.
- **D15.** Unsymmetric sections print I_eff under "I"; label it and compare Izz in the geometry check.

## P3 — nice to have

- **D16.** Erection camber should include non-composite dead load (×1.85).
- **D17.** Shear notes: d from the precast (conservative), web/flange junction clause for fpc, Av,min with bonded Aps.
- **D18.** Losses: Kcr = 1.6 for sand-lightweight; early relaxation conservative vs Eriksson; decompression strain.
- **D19.** Robustness: coincident supports, unsymmetric stress lt, empty combination lists.
- **D20.** Usability: JSON for all shapes, per-foot notes for hollow core, report Av/s with spacing, transfer limit
  basis, active combinations, fps definition, horizontal-shear tiers.

## Verdict (reviewer)

For straight-strand double tees analysed from .ebf files the engine reproduces Eriksson to display precision on 9
cases and the few deviations are conservative. Before unsupervised use it needed D1–D5 (and D6/D9); ledger beams
need D8 resolved, spandrels D14 and torsion, and Class T/C deflection D7 before the deflection check can be relied
on for anything but a conservative screen.
