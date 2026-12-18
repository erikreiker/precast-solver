# dt_solver vs Eriksson Beam v5.3 (demo) - verification results

Status: ok = within tolerance; KNOWN = documented difference (README); FAIL = unexplained.

## 3-stem tee 50ft

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 938.6 | 938.6 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | +0.0 | ok |
| Mu/phiMn | 1.062 | 1.062 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 75.1 | 75.1 | +0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 20.4 | 20.4 | +0.0 | ok |
| ft any fibre (psi) | 556 | 556 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 847 | 847 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 847 | 847 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -0.28 | -0.28 | -0.00 | ok |
| total defl (in) | -0.48 | -0.48 | -0.00 | ok |
| losses (%) | 6.7 | 6.7 | -0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.03% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.63e+04 | 2.63e+04 | +0.002665 | ok - worst: end, 1.4D |
| Vu sustained (lb) | 2.254e+04 | 2.254e+04 | +0.002285 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| service reaction (lb) | 1.879e+04 | 1.879e+04 | +0.001904 | ok - worst: end, 1.4D |
| Nu (lb) | 5260 | 5260 | +0.0005331 | ok - worst: end, 1.4D |
| A1 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| Cr | 0.6891 | 0.6891 | -1.033e-08 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 6.853e+04 | 6.853e+04 | -0.001027 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Utilization | -2.034 | -2.034 | +2.061e-07 | ok - worst: end, 1.4D |
| Acr vertical crack (in2) | 2084 | 2084 | -5.959e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 1250 | 1250 | -2.743e-08 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.1719 | 0.1719 | +1.742e-08 | ok - worst: end, 1.4D |
| An (in2) | 0.1169 | 0.1169 | +1.185e-08 | ok - worst: end, 1.4D |
| Ash (in2) | 0.08493 | 0.08493 | +8.608e-09 | ok - worst: end, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## CK IT 40ft wind point

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 2462.4 | 2462.4 | -0.0 | ok |
| phiMn (kip-ft) | 4616.9 | 4616.9 | +0.0 | ok |
| Mu/phiMn | 0.532 | 0.532 | -0.000 | ok |
| fps (ksi) | 253.1 | 253.1 | +0.0 | ok |
| Vu (kip) | 304.5 | 304.5 | -0.0 | ok |
| Vs req'd (kip) | 165.5 | 165.5 | -0.0 | ok |
| vuh (psi) | 396.4 | 396.4 | -0.0 | ok |
| ft any fibre (psi) | 362 | 362 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 1723 | 1723 | -0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 1691 | 1691 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.09 | -0.09 | +0.00 | ok |
| total defl (in) | -0.07 | -0.07 | +0.00 | ok |
| losses (%) | 15.6 | 15.6 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## DT 40ft

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 469.8 | 469.8 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | +0.0 | ok |
| Mu/phiMn | 0.532 | 0.532 | +0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 47.0 | 47.0 | +0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 12.8 | 12.8 | -0.0 | ok |
| ft any fibre (psi) | 55 | 55 | -0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 1005 | 1005 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 1005 | 1005 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -0.06 | -0.06 | +0.00 | ok |
| total defl (in) | 0.00 | 0.00 | +0.00 | ok |
| losses (%) | 13.3 | 13.3 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.349e+04 | 2.349e+04 | -0.001452 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Vu sustained (lb) | 1.549e+04 | 1.549e+04 | +0.0007258 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| service reaction (lb) | 1.791e+04 | 1.791e+04 | -0.0009796 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Nu (lb) | 3098 | 3098 | +0.0001452 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| A1 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| Cr | 0.6643 | 0.6643 | -1.149e-08 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 6.607e+04 | 6.607e+04 | -0.001143 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Utilization | -2.96 | -2.96 | +1.387e-07 | ok - worst: start, 1.4D |
| Acr vertical crack (in2) | 1462 | 1462 | -4.18e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 877.2 | 877.2 | -1.515e-08 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.1535 | 0.1535 | -9.491e-09 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| An (in2) | 0.08032 | 0.08032 | +3.763e-09 | ok - worst: start, 1.4D |
| Ash (in2) | 0.0654 | 0.0654 | -3.243e-09 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

| shortening | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| axial (centroid) shortening (in) | 0.1706 | 0.1706 | +1.931e-05 | ok - integration of P(x) between the analysis points |
| flexure at top (in) | -0.04898 | -0.04897 | -1.298e-05 | ok - integration of P(x) between the analysis points |
| flexure at bottom (in) | 0.1089 | 0.1088 | +2.884e-05 | ok - integration of P(x) between the analysis points |
| total at top (in) | 0.1216 | 0.1216 | +6.337e-06 | ok |
| total at bottom (in) | 0.2794 | 0.2794 | +4.815e-05 | ok - integration of P(x) between the analysis points |
| axial (centroid) shortening (in) (Eriksson P) | 0.1706 | 0.1706 | -5.551e-17 | ok - same formulas, Eriksson's prestress |
| flexure at top (in) (Eriksson P) | -0.04897 | -0.04897 | +2.832e-10 | ok - same formulas, Eriksson's prestress |
| flexure at bottom (in) (Eriksson P) | 0.1088 | 0.1088 | -6.294e-10 | ok - same formulas, Eriksson's prestress |
| total at top (in) (Eriksson P) | 0.1216 | 0.1216 | +2.832e-10 | ok - same formulas, Eriksson's prestress |
| total at bottom (in) (Eriksson P) | 0.2794 | 0.2794 | -6.294e-10 | ok - same formulas, Eriksson's prestress |

## DT 45ft

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 594.6 | 594.6 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | +0.0 | ok |
| Mu/phiMn | 0.673 | 0.673 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 52.9 | 52.9 | +0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 14.4 | 14.4 | +0.0 | ok |
| ft any fibre (psi) | 45 | 45 | -0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 960 | 960 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 960 | 960 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -0.10 | -0.10 | -0.00 | ok |
| total defl (in) | -0.00 | 0.00 | -0.00 | ok |
| losses (%) | 11.6 | 11.6 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.033e+04 | 2.033e+04 | +0.002402 | ok - worst: end, 1.4D |
| Vu sustained (lb) | 2.033e+04 | 2.033e+04 | +0.002402 | ok - worst: end, 1.4D |
| service reaction (lb) | 1.452e+04 | 1.452e+04 | +0.001716 | ok - worst: end, 1.4D |
| Nu (lb) | 3485 | 3485 | +0.0004117 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| A1 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| Cr | 0.6643 | 0.6643 | -1.114e-08 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 6.607e+04 | 6.607e+04 | -0.001108 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Utilization | -2.631 | -2.631 | +3.108e-07 | ok - worst: end, 1.4D |
| Acr vertical crack (in2) | 1462 | 1462 | -4.18e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 877.2 | 877.2 | -1.515e-08 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.1329 | 0.1329 | +1.57e-08 | ok - worst: end, 1.4D |
| An (in2) | 0.07745 | 0.07745 | +9.149e-09 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Ash (in2) | 0.06566 | 0.06566 | +7.756e-09 | ok - worst: end, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

| shortening | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| axial (centroid) shortening (in) | 0.1936 | 0.1935 | +3.984e-05 | ok - integration of P(x) between the analysis points |
| flexure at top (in) | -0.05022 | -0.05019 | -2.68e-05 | ok - integration of P(x) between the analysis points |
| flexure at bottom (in) | 0.1116 | 0.1116 | +5.956e-05 | ok - integration of P(x) between the analysis points |
| total at top (in) | 0.1433 | 0.1433 | +1.304e-05 | ok |
| total at bottom (in) | 0.3052 | 0.3051 | +9.939e-05 | ok - integration of P(x) between the analysis points |
| axial (centroid) shortening (in) (Eriksson P) | 0.1935 | 0.1935 | -1.11e-16 | ok - same formulas, Eriksson's prestress |
| flexure at top (in) (Eriksson P) | -0.05019 | -0.05019 | +8.27e-12 | ok - same formulas, Eriksson's prestress |
| flexure at bottom (in) (Eriksson P) | 0.1116 | 0.1116 | -1.838e-11 | ok - same formulas, Eriksson's prestress |
| total at top (in) (Eriksson P) | 0.1433 | 0.1433 | +8.27e-12 | ok - same formulas, Eriksson's prestress |
| total at bottom (in) (Eriksson P) | 0.3051 | 0.3051 | -1.838e-11 | ok - same formulas, Eriksson's prestress |

## DT 48ft pull75 fci4500

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 676.5 | 676.5 | +0.0 | ok |
| phiMn (kip-ft) | 734.2 | 734.2 | +0.0 | ok |
| Mu/phiMn | 0.921 | 0.921 | -0.000 | ok |
| fps (ksi) | 269.6 | 269.6 | -0.0 | ok |
| Vu (kip) | 56.4 | 56.4 | +0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 15.3 | 15.3 | +0.0 | ok |
| ft any fibre (psi) | 275 | 275 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 1083 | 1083 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 1083 | 1083 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -0.13 | -0.13 | -0.00 | ok |
| total defl (in) | -0.09 | -0.09 | -0.00 | ok |
| losses (%) | 8.7 | 8.7 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.169e+04 | 2.169e+04 | +0.002578 | ok - worst: start, 1.4D |
| Vu sustained (lb) | 2.169e+04 | 2.169e+04 | +0.002578 | ok - worst: start, 1.4D |
| service reaction (lb) | 1.549e+04 | 1.549e+04 | +0.001841 | ok - worst: start, 1.4D |
| Nu (lb) | 3718 | 3718 | +0.0004419 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| A1 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| Cr | 0.6643 | 0.6643 | -1.084e-08 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 6.607e+04 | 6.607e+04 | -0.001078 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Utilization | -2.466 | -2.466 | +2.932e-07 | ok - worst: start, 1.4D |
| Acr vertical crack (in2) | 1462 | 1462 | -4.18e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 877.2 | 877.2 | -1.515e-08 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.1417 | 0.1417 | +1.685e-08 | ok - worst: start, 1.4D |
| An (in2) | 0.08261 | 0.08261 | +9.821e-09 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Ash (in2) | 0.07004 | 0.07004 | +8.326e-09 | ok - worst: start, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

| shortening | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| axial (centroid) shortening (in) | 0.1873 | 0.1872 | +3.581e-05 | ok - integration of P(x) between the analysis points |
| flexure at top (in) | -0.04207 | -0.04204 | -2.972e-05 | ok - integration of P(x) between the analysis points |
| flexure at bottom (in) | 0.09349 | 0.09343 | +6.606e-05 | ok - integration of P(x) between the analysis points |
| total at top (in) | 0.1452 | 0.1452 | +6.082e-06 | ok |
| total at bottom (in) | 0.2808 | 0.2807 | +0.0001019 | ok - integration of P(x) between the analysis points |
| axial (centroid) shortening (in) (Eriksson P) | 0.1872 | 0.1872 | +0 | ok - same formulas, Eriksson's prestress |
| flexure at top (in) (Eriksson P) | -0.04204 | -0.04204 | +2.359e-11 | ok - same formulas, Eriksson's prestress |
| flexure at bottom (in) (Eriksson P) | 0.09343 | 0.09343 | -5.243e-11 | ok - same formulas, Eriksson's prestress |
| total at top (in) (Eriksson P) | 0.1452 | 0.1452 | +2.359e-11 | ok - same formulas, Eriksson's prestress |
| total at bottom (in) (Eriksson P) | 0.2807 | 0.2807 | -5.243e-11 | ok - same formulas, Eriksson's prestress |

## DT 50ft 0.6 strands

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 859.1 | 859.1 | +0.0 | ok |
| phiMn (kip-ft) | 1035.8 | 1035.8 | +0.0 | ok |
| Mu/phiMn | 0.829 | 0.829 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 68.7 | 68.7 | +0.0 | ok |
| Vs req'd (kip) | 2.6 | 2.6 | +0.0 | ok |
| vuh (psi) | 18.7 | 18.7 | +0.0 | ok |
| ft any fibre (psi) | 253 | 253 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 1017 | 1017 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 1017 | 1017 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -0.23 | -0.23 | -0.00 | ok |
| total defl (in) | 0.00 | 0.00 | +0.00 | ok |
| losses (%) | 12.5 | 12.5 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.259e+04 | 2.259e+04 | +0.002707 | ok - worst: start, 1.4D |
| Vu sustained (lb) | 2.259e+04 | 2.259e+04 | +0.002707 | ok - worst: start, 1.4D |
| service reaction (lb) | 1.614e+04 | 1.614e+04 | +0.001934 | ok - worst: start, 1.4D |
| Nu (lb) | 4518 | 4518 | +0.0005414 | ok - worst: start, 1.4D |
| A1 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| Cr | 0.7051 | 0.7051 | -1.236e-08 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 7.012e+04 | 7.012e+04 | -0.00123 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Utilization | -2.368 | -2.368 | +2.837e-07 | ok - worst: start, 1.4D |
| Acr vertical crack (in2) | 1462 | 1462 | -4.18e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 877.2 | 877.2 | -1.515e-08 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.1476 | 0.1476 | +1.769e-08 | ok - worst: start, 1.4D |
| An (in2) | 0.1004 | 0.1004 | +1.203e-08 | ok - worst: start, 1.4D |
| Ash (in2) | 0.07295 | 0.07295 | +8.742e-09 | ok - worst: start, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

| shortening | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| axial (centroid) shortening (in) | 0.2264 | 0.2264 | +6.081e-06 | ok |
| flexure at top (in) | -0.06358 | -0.06357 | -7.95e-06 | ok - integration of P(x) between the analysis points |
| flexure at bottom (in) | 0.1413 | 0.1413 | +1.767e-05 | ok - integration of P(x) between the analysis points |
| total at top (in) | 0.1628 | 0.1628 | -1.869e-06 | ok |
| total at bottom (in) | 0.3677 | 0.3677 | +2.375e-05 | ok |
| axial (centroid) shortening (in) (Eriksson P) | 0.2264 | 0.2264 | +5.551e-17 | ok - same formulas, Eriksson's prestress |
| flexure at top (in) (Eriksson P) | -0.06357 | -0.06357 | +1.676e-11 | ok - same formulas, Eriksson's prestress |
| flexure at bottom (in) (Eriksson P) | 0.1413 | 0.1413 | -3.726e-11 | ok - same formulas, Eriksson's prestress |
| total at top (in) (Eriksson P) | 0.1628 | 0.1628 | +1.676e-11 | ok - same formulas, Eriksson's prestress |
| total at bottom (in) (Eriksson P) | 0.3677 | 0.3677 | -3.726e-11 | ok - same formulas, Eriksson's prestress |

## DT 50ft 750

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 859.1 | 859.1 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | +0.0 | ok |
| Mu/phiMn | 0.972 | 0.972 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 68.7 | 68.7 | +0.0 | ok |
| Vs req'd (kip) | 2.6 | 2.6 | +0.0 | ok |
| vuh (psi) | 18.7 | 18.7 | +0.0 | ok |
| ft any fibre (psi) | 506 | 506 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 944 | 944 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 944 | 944 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -0.23 | -0.23 | -0.00 | ok |
| total defl (in) | -0.12 | -0.12 | -0.00 | ok |
| losses (%) | 9.7 | 9.7 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.259e+04 | 2.259e+04 | +0.002707 | ok - worst: start, 1.4D |
| Vu sustained (lb) | 2.259e+04 | 2.259e+04 | +0.002707 | ok - worst: start, 1.4D |
| service reaction (lb) | 1.614e+04 | 1.614e+04 | +0.001934 | ok - worst: start, 1.4D |
| Nu (lb) | 4518 | 4518 | +0.0005414 | ok - worst: start, 1.4D |
| A1 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| Cr | 0.7051 | 0.7051 | -1.236e-08 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 7.012e+04 | 7.012e+04 | -0.00123 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Utilization | -2.368 | -2.368 | +2.837e-07 | ok - worst: start, 1.4D |
| Acr vertical crack (in2) | 1462 | 1462 | -4.18e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 877.2 | 877.2 | -1.515e-08 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.1476 | 0.1476 | +1.769e-08 | ok - worst: start, 1.4D |
| An (in2) | 0.1004 | 0.1004 | +1.203e-08 | ok - worst: start, 1.4D |
| Ash (in2) | 0.07295 | 0.07295 | +8.742e-09 | ok - worst: start, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

| shortening | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| axial (centroid) shortening (in) | 0.2167 | 0.2167 | +1.22e-05 | ok |
| flexure at top (in) | -0.04929 | -0.04928 | -1.05e-05 | ok - integration of P(x) between the analysis points |
| flexure at bottom (in) | 0.1095 | 0.1095 | +2.334e-05 | ok - integration of P(x) between the analysis points |
| total at top (in) | 0.1674 | 0.1674 | +1.694e-06 | ok |
| total at bottom (in) | 0.3262 | 0.3262 | +3.554e-05 | ok - integration of P(x) between the analysis points |
| axial (centroid) shortening (in) (Eriksson P) | 0.2167 | 0.2167 | -2.776e-17 | ok - same formulas, Eriksson's prestress |
| flexure at top (in) (Eriksson P) | -0.04928 | -0.04928 | +1.691e-11 | ok - same formulas, Eriksson's prestress |
| flexure at bottom (in) (Eriksson P) | 0.1095 | 0.1095 | -3.757e-11 | ok - same formulas, Eriksson's prestress |
| total at top (in) (Eriksson P) | 0.1674 | 0.1674 | +1.691e-11 | ok - same formulas, Eriksson's prestress |
| total at bottom (in) (Eriksson P) | 0.3262 | 0.3262 | -3.757e-11 | ok - same formulas, Eriksson's prestress |

## DT 50ft bearing pads

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 859.1 | 859.1 | -0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | +0.0 | ok |
| Mu/phiMn | 0.972 | 0.972 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 68.7 | 68.7 | +0.0 | ok |
| Vs req'd (kip) | 2.6 | 2.6 | -0.0 | ok |
| vuh (psi) | 18.7 | 18.7 | -0.0 | ok |
| ft any fibre (psi) | 506 | 506 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 944 | 944 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 944 | 944 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -0.23 | -0.23 | +0.00 | ok |
| total defl (in) | -0.12 | -0.12 | -0.00 | ok |
| losses (%) | 9.7 | 9.7 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 3.436e+04 | 3.436e+04 | -0.03752 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Vu sustained (lb) | 2.259e+04 | 2.259e+04 | -0.02349 | ok - worst: end, 1.4D |
| service reaction (lb) | 2.551e+04 | 2.551e+04 | -0.02764 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Nu (lb) | 6777 | 6777 | -0.007047 | ok - worst: end, 1.4D |
| A1 (in2) | 12 | 12 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 24 | 24 | +0 | ok - worst: start, 1.4D |
| Cr | 0.5266 | 0.5266 | -1.541e-08 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 2.469e+04 | 2.469e+04 | -0.0007225 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Utilization | 0.6077 | 0.6077 | -1.166e-06 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Acr vertical crack (in2) | 1462 | 1462 | -4.18e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 877.2 | 877.2 | -1.515e-08 | ok - worst: start, 1.4D |
| mu_e (Avf) | 1.596 | 1.596 | +1.696e-06 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| mu_e (Ash) | 1.596 | 1.596 | +1.696e-06 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Avf (in2) | 0.4786 | 0.4786 | -1.031e-06 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| An (in2) | 0.1506 | 0.1506 | -1.566e-07 | ok - worst: end, 1.4D |
| Ash (in2) | 0.3808 | 0.3808 | -1.135e-06 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | True | True | same | ok |
| confinement required | False | False | same | ok |

| shortening | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| axial (centroid) shortening (in) | 0.2167 | 0.2167 | +1.239e-05 | ok |
| flexure at top (in) | -0.04929 | -0.04928 | -1.063e-05 | ok - integration of P(x) between the analysis points |
| flexure at bottom (in) | 0.1095 | 0.1095 | +2.363e-05 | ok - integration of P(x) between the analysis points |
| total at top (in) | 0.1674 | 0.1674 | +1.761e-06 | ok |
| total at bottom (in) | 0.3262 | 0.3262 | +3.602e-05 | ok - integration of P(x) between the analysis points |
| axial (centroid) shortening (in) (Eriksson P) | 0.2167 | 0.2167 | -2.776e-17 | ok - same formulas, Eriksson's prestress |
| flexure at top (in) (Eriksson P) | -0.04928 | -0.04928 | +3.758e-10 | ok - same formulas, Eriksson's prestress |
| flexure at bottom (in) (Eriksson P) | 0.1095 | 0.1095 | -8.351e-10 | ok - same formulas, Eriksson's prestress |
| total at top (in) (Eriksson P) | 0.1674 | 0.1674 | +3.758e-10 | ok - same formulas, Eriksson's prestress |
| total at bottom (in) (Eriksson P) | 0.3262 | 0.3262 | -8.351e-10 | ok - same formulas, Eriksson's prestress |

## DT 50ft dapped deck held back

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1034.1 | 1034.1 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | +0.0 | ok |
| Mu/phiMn | 1.170 | 1.170 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 82.7 | 82.7 | +0.0 | ok |
| Vs req'd (kip) | 110.3 | 110.3 | +0.0 | ok |
| vuh (psi) | 22.5 | 22.5 | +0.0 | ok |
| ft any fibre (psi) | 829 | 829 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 944 | 944 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 944 | 944 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -1.27 | -1.27 | -0.00 | ok |
| total defl (in) | -1.16 | -1.16 | -0.00 | ok |
| losses (%) | 9.7 | 9.7 | -0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| dap | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| start: Vu (lb) | 4.136e+04 | 4.136e+04 | +0.002385 | ok |
| start: Nu (lb) | 4518 | 4518 | +0.0005414 | ok |
| start: nib h (in) | 16 | 16 | +0 | ok |
| start: d (in) | 15.19 | 15.19 | +0 | ok |
| start: bn (in) | 7.217 | 7.217 | +0 | ok |
| start: mu | 1.4 | 1.4 | +0 | ok |
| start: mu_e | 2.931 | 2.931 | -1.69e-07 | ok |
| start: fc (psi) | 5000 | 5000 | +0 | ok |
| start: fy (psi) | 6e+04 | 6e+04 | +0 | ok |
| start: An req (in2) | 0.1004 | 0.1004 | +1.203e-08 | ok |
| start: As flexure req (in2) | 0.1247 | 0.1247 | +1.377e-08 | ok |
| start: As shear req (in2) | 0.3095 | 0.3095 | +3.614e-08 | ok |
| start: Ah req (in2) | 0.1045 | 0.1045 | +1.206e-08 | ok |
| start: Ash req (in2) | 0.9192 | 0.9192 | +5.301e-08 | ok |
| start: Av req (in2) | 0.3304 | 0.3304 | +2.65e-08 | ok |
| start: phiVn (kip) | 29.06 | 29.06 | +0 | ok |
| start: phiVn thin-web limit (kip) | 29.06 | 29.06 | +0 | ok |
| start: As provided (in2) | 0.31 | 0.31 | +0 | ok |
| start: Ah provided (in2) | 0.8 | 0.8 | +0 | ok |
| start: Ash provided (in2) | 0.6 | 0.6 | +0 | ok |
| start: Av provided (in2) | 0.31 | 0.31 | +0 | ok |
| start: As crack location (in) | 14.81 | 14.81 | +0 | ok |
| start: Ash crack location (in) | 0.3125 | 0.3125 | +0 | ok |
| start: As development (in) | 27.58 | 27.58 | +0 | ok |
| start: Ah development (in) | 10.61 | 10.61 | +1.776e-15 | ok |
| start: Ash development (in) | 10.61 | 10.61 | +1.776e-15 | ok |
| start: As utilization | 0.9982 | 0.9982 | +1.166e-07 | ok - Eriksson's unrounded required / provided (shown 1.00) |
| start: Ah utilization | 0.1307 | 0.1307 | +1.507e-08 | ok - Eriksson's unrounded required / provided (shown 0.13) |
| start: Ash utilization | 1.532 | 1.532 | +8.835e-08 | ok - Eriksson's unrounded required / provided (shown 1.53) |
| start: Av utilization | 1.066 | 1.066 | +8.55e-08 | ok - Eriksson's unrounded required / provided (shown 1.07) |
| start: shear utilization | 1.423 | 1.423 | +8.208e-08 | ok - Eriksson's unrounded required / provided (shown 1.42) |
| end: Vu (lb) | 4.136e+04 | 4.136e+04 | +0.00216 | ok |
| end: Nu (lb) | 4518 | 4518 | +0.0005115 | ok |
| end: nib h (in) | 14 | 14 | +0 | ok |
| end: d (in) | 13.19 | 13.19 | +0 | ok |
| end: bn (in) | 7.283 | 7.283 | +0 | ok |
| end: mu | 1.4 | 1.4 | +0 | ok |
| end: mu_e | 2.588 | 2.588 | -1.351e-07 | ok |
| end: fc (psi) | 5000 | 5000 | +0 | ok |
| end: fy (psi) | 6e+04 | 6e+04 | +0 | ok |
| end: An req (in2) | 0.1004 | 0.1004 | +1.137e-08 | ok |
| end: As flexure req (in2) | 0.1284 | 0.1284 | +1.32e-08 | ok |
| end: As shear req (in2) | 0.3371 | 0.3371 | +3.609e-08 | ok |
| end: Ah req (in2) | 0.1184 | 0.1184 | +1.236e-08 | ok |
| end: Ash req (in2) | 0.9192 | 0.9192 | +4.799e-08 | ok |
| end: Av req (in2) | 0.3464 | 0.3464 | +2.4e-08 | ok |
| end: phiVn (kip) | 25.47 | 25.47 | +0 | ok |
| end: phiVn thin-web limit (kip) | 25.47 | 25.47 | +0 | ok |
| end: As provided (in2) | 0.31 | 0.31 | +0 | ok |
| end: Ah provided (in2) | 0.8 | 0.8 | +0 | ok |
| end: Ash provided (in2) | 0.6 | 0.6 | +0 | ok |
| end: Av provided (in2) | 0.31 | 0.31 | +0 | ok |
| end: As crack location (in) | 16.81 | 16.81 | +0 | ok |
| end: Ash crack location (in) | 0.3125 | 0.3125 | +0 | ok |
| end: As development (in) | 27.58 | 27.58 | +0 | ok |
| end: Ah development (in) | 10.61 | 10.61 | +1.776e-15 | ok |
| end: Ash development (in) | 10.61 | 10.61 | +1.776e-15 | ok |
| end: As utilization | 1.088 | 1.088 | +1.164e-07 | ok - Eriksson's unrounded required / provided (shown 1.09) |
| end: Ah utilization | 0.148 | 0.148 | +1.545e-08 | ok - Eriksson's unrounded required / provided (shown 0.15) |
| end: Ash utilization | 1.532 | 1.532 | +7.998e-08 | ok - Eriksson's unrounded required / provided (shown 1.53) |
| end: Av utilization | 1.117 | 1.117 | +7.74e-08 | ok - Eriksson's unrounded required / provided (shown 1.12) |
| end: shear utilization | 1.624 | 1.624 | +8.479e-08 | ok - Eriksson's unrounded required / provided (shown 1.62) |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.259e+04 | 2.259e+04 | +0.002707 | ok - worst: start, 1.4D |
| Vu sustained (lb) | 2.259e+04 | 2.259e+04 | +0.002707 | ok - worst: start, 1.4D |
| service reaction (lb) | 1.614e+04 | 1.614e+04 | +0.001934 | ok - worst: start, 1.4D |
| Nu (lb) | 4518 | 4518 | +0.0005414 | ok - worst: start, 1.4D |
| A1 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| Cr | 0.748 | 0.748 | -1.35e-08 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 7.439e+04 | 7.439e+04 | -0.001343 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Utilization | -2.368 | -2.368 | +2.837e-07 | ok - worst: start, 1.4D |
| Acr vertical crack (in2) | 1462 | 1462 | -4.18e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 877.2 | 877.2 | -1.515e-08 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.1476 | 0.1476 | +1.769e-08 | ok - worst: start, 1.4D |
| An (in2) | 0.1004 | 0.1004 | +1.203e-08 | ok - worst: start, 1.4D |
| Ash (in2) | 0.07295 | 0.07295 | +8.742e-09 | ok - worst: start, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

| shortening | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| axial (centroid) shortening (in) | 0.2167 | 0.2167 | +1.22e-05 | ok |
| flexure at top (in) | -0.04929 | -0.04928 | -1.05e-05 | ok - integration of P(x) between the analysis points |
| flexure at bottom (in) | 0.1095 | 0.1095 | +2.334e-05 | ok - integration of P(x) between the analysis points |
| total at top (in) | 0.1674 | 0.1674 | +1.694e-06 | ok |
| total at bottom (in) | 0.3262 | 0.3262 | +3.554e-05 | ok - integration of P(x) between the analysis points |
| axial (centroid) shortening (in) (Eriksson P) | 0.2167 | 0.2167 | -2.776e-17 | ok - same formulas, Eriksson's prestress |
| flexure at top (in) (Eriksson P) | -0.04928 | -0.04928 | +1.691e-11 | ok - same formulas, Eriksson's prestress |
| flexure at bottom (in) (Eriksson P) | 0.1095 | 0.1095 | -3.757e-11 | ok - same formulas, Eriksson's prestress |
| total at top (in) (Eriksson P) | 0.1674 | 0.1674 | +1.691e-11 | ok - same formulas, Eriksson's prestress |
| total at bottom (in) (Eriksson P) | 0.3262 | 0.3262 | -3.757e-11 | ok - same formulas, Eriksson's prestress |

## DT 50ft dapped modified

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 859.1 | 859.0 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 0.0 | +883.9 | KNOWN |
| Mu/phiMn | 0.972 | 99.000 | -98.028 (-99.0%) | KNOWN |
| fps (ksi) | 269.5 | 0.0 | +269.5 | KNOWN |
| Vu (kip) | 68.7 | 68.6 | +0.1 (+0.2%) | KNOWN |
| Vs req'd (kip) | 2.6 | 61.3 | -58.7 (-95.7%) | KNOWN |
| vuh (psi) | 18.7 | 33.2 | -14.5 (-43.6%) | KNOWN |
| ft any fibre (psi) | 506 | 506 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 944 | 881 | +63 (+7.2%) | KNOWN |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 944 | 881 | +63 (+7.2%) | KNOWN |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -0.23 | -0.23 | +0.00 | ok |
| total defl (in) | -0.12 | -0.13 | +0.00 | KNOWN |
| losses (%) | 9.7 | 9.7 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 557.77% | KNOWN |
| transfer..construction stresses | 557.77% | KNOWN |
| in-place stresses | 709.71% | KNOWN |
| topping compression (every combination) | 39.06% | KNOWN |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 1252.87% | KNOWN |
| phiVn along member | 211.90% | KNOWN |
| final prestress force | 5995.12% | KNOWN |
| horizontal shear vuh | 43.75% | KNOWN |
| horizontal shear Av required | 43.75% | KNOWN |
| horizontal shear phiVnh max | 77.78% | KNOWN |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 385.07% | KNOWN |
| delta fps (all Class C points) | 0.20% | KNOWN |
| Icr (cracked points) | 0.74% | KNOWN |
| in-place losses ES/CR/SH/RE | 3.39% | KNOWN |
| transfer..construction loss ES | 1.12% | KNOWN |
| transfer..construction loss RE | 1.09% | KNOWN |
| Mu along member (every combination) | 0.31% | KNOWN |
| Vc along member (every combination) | 211.90% | KNOWN |
| Vci along member (every combination) | 1386067.81% | KNOWN |
| Vcw along member (every combination) | 9393.03% | KNOWN |

| dap | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| start: Vu (lb) | 3.429e+04 | 3.429e+04 | -1.684e-05 | ok |
| start: Nu (lb) | 4501 | 4501 | -3.929e-06 | ok |
| start: nib h (in) | 18 | 18 | +0 | ok |
| start: d (in) | 17.5 | 17.5 | +0 | ok |
| start: bn (in) | 7.217 | 7.217 | +0 | ok |
| start: mu | 1.4 | 1.4 | +0 | ok |
| start: mu_e | 3.4 | 3.4 | +0 | ok |
| start: fc (psi) | 5000 | 5000 | +0 | ok |
| start: fy (psi) | 6e+04 | 6e+04 | +0 | ok |
| start: An req (in2) | 0.1 | 0.1 | -8.732e-11 | ok |
| start: As flexure req (in2) | 0.1029 | 0.1029 | -8.982e-11 | ok |
| start: As shear req (in2) | 0.2494 | 0.2494 | -1.607e-10 | ok |
| start: Ah req (in2) | 0.07471 | 0.07471 | -3.669e-11 | ok |
| start: Ash req (in2) | 0.762 | 0.762 | -3.742e-10 | ok |
| start: Av req (in2) | 0.2322 | 0.2322 | -1.871e-10 | ok |
| start: phiVn (kip) | 27.2 | 27.2 | -1.007e-08 | ok |
| start: phiVn thin-web limit (kip) | 0 | 0 | +0 | ok |
| start: As provided (in2) | 0.31 | 0.31 | +0 | ok |
| start: Ah provided (in2) | 0.8 | 0.8 | +0 | ok |
| start: Ash provided (in2) | 0.6 | 0.6 | +0 | ok |
| start: Av provided (in2) | 0.31 | 0.31 | +0 | ok |
| start: As crack location (in) | 14.5 | 14.5 | +0 | ok |
| start: Ash crack location (in) | 0 | 0 | +0 | ok |
| start: As development (in) | 12 | 12 | +0 | ok |
| start: Ah development (in) | 6 | 6 | +0 | ok |
| start: Ash development (in) | 6 | 6 | +0 | ok |
| start: As utilization | 0.8046 | 0.8046 | -5.184e-10 | ok - Eriksson's unrounded required / provided (shown 0.80) |
| start: Ah utilization | 0.09338 | 0.09338 | -4.586e-11 | ok - Eriksson's unrounded required / provided (shown 0.09) |
| start: Ash utilization | 1.27 | 1.27 | -6.237e-10 | ok - Eriksson's unrounded required / provided (shown 1.27) |
| start: Av utilization | 0.7489 | 0.7489 | -6.036e-10 | ok - Eriksson's unrounded required / provided (shown 0.75) |
| start: shear utilization | 1.26 | 1.26 | -1.524e-10 | ok - Eriksson's unrounded required / provided (shown 1.26) |
| end: Vu (lb) | 3.429e+04 | 3.429e+04 | -3.363e-05 | ok |
| end: Nu (lb) | 4501 | 4501 | -4.998e-06 | ok |
| end: nib h (in) | 18 | 18 | +0 | ok |
| end: d (in) | 17.5 | 17.5 | +0 | ok |
| end: bn (in) | 7.217 | 7.217 | +0 | ok |
| end: mu | 1.4 | 1.4 | +0 | ok |
| end: mu_e | 3.4 | 3.4 | +0 | ok |
| end: fc (psi) | 5000 | 5000 | +0 | ok |
| end: fy (psi) | 6e+04 | 6e+04 | +0 | ok |
| end: An req (in2) | 0.1 | 0.1 | -1.111e-10 | ok |
| end: As flexure req (in2) | 0.1029 | 0.1029 | -1.142e-10 | ok |
| end: As shear req (in2) | 0.2494 | 0.2494 | -2.576e-10 | ok |
| end: Ah req (in2) | 0.07471 | 0.07471 | -7.326e-11 | ok |
| end: Ash req (in2) | 0.762 | 0.762 | -7.472e-10 | ok |
| end: Av req (in2) | 0.2322 | 0.2322 | -3.736e-10 | ok |
| end: phiVn (kip) | 27.2 | 27.2 | -2.011e-08 | ok |
| end: phiVn thin-web limit (kip) | 0 | 0 | +0 | ok |
| end: As provided (in2) | 0.31 | 0.31 | +0 | ok |
| end: Ah provided (in2) | 0.8 | 0.8 | +0 | ok |
| end: Ash provided (in2) | 0.6 | 0.6 | +0 | ok |
| end: Av provided (in2) | 0.31 | 0.31 | +0 | ok |
| end: As crack location (in) | 14.5 | 14.5 | +0 | ok |
| end: Ash crack location (in) | 0 | 0 | +0 | ok |
| end: As development (in) | 12 | 12 | +0 | ok |
| end: Ah development (in) | 6 | 6 | +0 | ok |
| end: Ash development (in) | 6 | 6 | +0 | ok |
| end: As utilization | 0.8046 | 0.8046 | -8.309e-10 | ok - Eriksson's unrounded required / provided (shown 0.80) |
| end: Ah utilization | 0.09338 | 0.09338 | -9.157e-11 | ok - Eriksson's unrounded required / provided (shown 0.09) |
| end: Ash utilization | 1.27 | 1.27 | -1.245e-09 | ok - Eriksson's unrounded required / provided (shown 1.27) |
| end: Av utilization | 0.7489 | 0.7489 | -1.205e-09 | ok - Eriksson's unrounded required / provided (shown 0.75) |
| end: shear utilization | 1.26 | 1.26 | -3.043e-10 | ok - Eriksson's unrounded required / provided (shown 1.26) |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.25e+04 | 2.25e+04 | -2.499e-05 | ok - worst: end, 1.4D |
| Vu sustained (lb) | 2.25e+04 | 2.25e+04 | -2.499e-05 | ok - worst: end, 1.4D |
| service reaction (lb) | 1.607e+04 | 1.607e+04 | -1.785e-05 | ok - worst: end, 1.4D |
| Nu (lb) | 4501 | 4501 | -4.998e-06 | ok - worst: end, 1.4D |
| A1 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| Cr | 0.7055 | 0.7055 | +9.4e-11 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 7.016e+04 | 7.016e+04 | +9.348e-06 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Utilization | -2.377 | -2.377 | -2.639e-09 | ok - worst: end, 1.4D |
| Acr vertical crack (in2) | 896.6 | 896.6 | -5.654e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 896.6 | 896.6 | -1.384e-05 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.1471 | 0.1471 | -1.633e-10 | ok - worst: end, 1.4D |
| An (in2) | 0.1 | 0.1 | -1.111e-10 | ok - worst: end, 1.4D |
| Ash (in2) | 0.07268 | 0.07268 | -8.07e-11 | ok - worst: end, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

| shortening | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| axial (centroid) shortening (in) | 0.2167 | 0.2142 | +0.00243 | KNOWN - integration of P(x) between the analysis points |
| flexure at top (in) | -0.04929 | -0.04696 | -0.00233 | KNOWN - integration of P(x) between the analysis points |
| flexure at bottom (in) | 0.1095 | 0.1044 | +0.005178 | KNOWN - integration of P(x) between the analysis points |
| total at top (in) | 0.1674 | 0.1673 | +0.0001004 | ok - integration of P(x) between the analysis points |
| total at bottom (in) | 0.3262 | 0.3186 | +0.007608 | KNOWN - integration of P(x) between the analysis points |
| axial (centroid) shortening (in) (Eriksson P) | 0.2141 | 0.2142 | -0.0001345 | KNOWN - same formulas, Eriksson's prestress |
| flexure at top (in) (Eriksson P) | -0.04695 | -0.04696 | +1.192e-05 | ok - same formulas, Eriksson's prestress |
| flexure at bottom (in) (Eriksson P) | 0.1043 | 0.1044 | -2.649e-05 | ok - same formulas, Eriksson's prestress |
| total at top (in) (Eriksson P) | 0.1672 | 0.1673 | -0.0001226 | KNOWN - same formulas, Eriksson's prestress |
| total at bottom (in) (Eriksson P) | 0.3184 | 0.3186 | -0.000161 | KNOWN - same formulas, Eriksson's prestress |

## DT 50ft dapped one end ecc

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 859.1 | 859.1 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | +0.0 | ok |
| Mu/phiMn | 0.972 | 0.972 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 68.7 | 68.7 | +0.0 | ok |
| Vs req'd (kip) | 2.6 | 2.6 | +0.0 | ok |
| vuh (psi) | 18.7 | 18.7 | +0.0 | ok |
| ft any fibre (psi) | 506 | 506 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 944 | 944 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 944 | 944 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -0.23 | -0.23 | -0.00 | ok |
| total defl (in) | -0.12 | -0.12 | -0.00 | ok |
| losses (%) | 9.7 | 9.7 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| dap | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| start: Vu (lb) | 3.436e+04 | 3.436e+04 | +0.002394 | ok |
| start: Nu (lb) | 5647 | 5647 | +0.0006768 | ok |
| start: nib h (in) | 20 | 20 | +0 | ok |
| start: d (in) | 19.12 | 19.12 | +0 | ok |
| start: bn (in) | 7.15 | 7.15 | +0 | ok |
| start: mu | 1.4 | 1.4 | +0 | ok |
| start: mu_e | 3.4 | 3.4 | +0 | ok |
| start: fc (psi) | 5000 | 5000 | +0 | ok |
| start: fy (psi) | 6e+04 | 6e+04 | +0 | ok |
| start: An req (in2) | 0.1255 | 0.1255 | +1.504e-08 | ok |
| start: As flexure req (in2) | 0.266 | 0.266 | +2.511e-08 | ok |
| start: As shear req (in2) | 0.2752 | 0.2752 | +2.547e-08 | ok |
| start: Ah req (in2) | 0.07486 | 0.07486 | +5.215e-09 | ok |
| start: Ash req (in2) | 0.7636 | 0.7636 | +5.319e-08 | ok |
| start: Av req (in2) | 0.2207 | 0.2207 | +2.66e-08 | ok |
| start: phiVn (kip) | 27.8 | 27.8 | +1.431e-06 | ok |
| start: phiVn thin-web limit (kip) | 0 | 0 | +0 | ok |
| start: As provided (in2) | 0.31 | 0.31 | +0 | ok |
| start: Ah provided (in2) | 0.8 | 0.8 | +0 | ok |
| start: Ash provided (in2) | 0.6 | 0.6 | +0 | ok |
| start: Av provided (in2) | 0.31 | 0.31 | +0 | ok |
| start: As crack location (in) | 12.88 | 12.88 | +0 | ok |
| start: Ash crack location (in) | 1.375 | 1.375 | +0 | ok |
| start: As development (in) | 33.09 | 33.09 | -7.105e-15 | ok |
| start: Ah development (in) | 12.73 | 12.73 | +1.776e-15 | ok |
| start: Ash development (in) | 12.73 | 12.73 | +1.776e-15 | ok |
| start: As utilization | 0.8878 | 0.8878 | +8.216e-08 | ok - Eriksson's unrounded required / provided (shown 0.89) |
| start: Ah utilization | 0.09358 | 0.09358 | +6.518e-09 | ok - Eriksson's unrounded required / provided (shown 0.09) |
| start: Ash utilization | 1.273 | 1.273 | +8.865e-08 | ok - Eriksson's unrounded required / provided (shown 1.27) |
| start: Av utilization | 0.7118 | 0.7118 | +8.579e-08 | ok - Eriksson's unrounded required / provided (shown 0.71) |
| start: shear utilization | 1.236 | 1.236 | +2.246e-08 | ok - Eriksson's unrounded required / provided (shown 1.24) |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.259e+04 | 2.259e+04 | +0.002707 | ok - worst: start, 1.4D |
| Vu sustained (lb) | 2.259e+04 | 2.259e+04 | +0.002707 | ok - worst: start, 1.4D |
| service reaction (lb) | 1.614e+04 | 1.614e+04 | +0.001934 | ok - worst: start, 1.4D |
| Nu (lb) | 4518 | 4518 | +0.0005414 | ok - worst: start, 1.4D |
| A1 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| Cr | 0.7051 | 0.7051 | -1.236e-08 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 7.012e+04 | 7.012e+04 | -0.00123 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Utilization | -2.368 | -2.368 | +2.837e-07 | ok - worst: start, 1.4D |
| Acr vertical crack (in2) | 1462 | 1462 | -4.18e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 877.2 | 877.2 | -1.515e-08 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.1476 | 0.1476 | +1.769e-08 | ok - worst: start, 1.4D |
| An (in2) | 0.1004 | 0.1004 | +1.203e-08 | ok - worst: start, 1.4D |
| Ash (in2) | 0.07295 | 0.07295 | +8.742e-09 | ok - worst: start, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

| shortening | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| axial (centroid) shortening (in) | 0.2167 | 0.2167 | +1.22e-05 | ok |
| flexure at top (in) | -0.04929 | -0.04928 | -1.05e-05 | ok - integration of P(x) between the analysis points |
| flexure at bottom (in) | 0.1095 | 0.1095 | +2.334e-05 | ok - integration of P(x) between the analysis points |
| total at top (in) | 0.1674 | 0.1674 | +1.694e-06 | ok |
| total at bottom (in) | 0.3262 | 0.3262 | +3.554e-05 | ok - integration of P(x) between the analysis points |
| axial (centroid) shortening (in) (Eriksson P) | 0.2167 | 0.2167 | -2.776e-17 | ok - same formulas, Eriksson's prestress |
| flexure at top (in) (Eriksson P) | -0.04928 | -0.04928 | +1.691e-11 | ok - same formulas, Eriksson's prestress |
| flexure at bottom (in) (Eriksson P) | 0.1095 | 0.1095 | -3.757e-11 | ok - same formulas, Eriksson's prestress |
| total at top (in) (Eriksson P) | 0.1674 | 0.1674 | +1.691e-11 | ok - same formulas, Eriksson's prestress |
| total at bottom (in) (Eriksson P) | 0.3262 | 0.3262 | -3.757e-11 | ok - same formulas, Eriksson's prestress |

## DT 50ft dapped

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 859.1 | 859.1 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | +0.0 | ok |
| Mu/phiMn | 0.972 | 0.972 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 68.7 | 68.7 | +0.0 | ok |
| Vs req'd (kip) | 2.6 | 2.6 | +0.0 | ok |
| vuh (psi) | 18.7 | 18.7 | +0.0 | ok |
| ft any fibre (psi) | 506 | 506 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 944 | 944 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 944 | 944 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -0.23 | -0.23 | -0.00 | ok |
| total defl (in) | -0.12 | -0.12 | -0.00 | ok |
| losses (%) | 9.7 | 9.7 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| dap | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| start: Vu (lb) | 3.436e+04 | 3.436e+04 | +0.002394 | ok |
| start: Nu (lb) | 4518 | 4518 | +0.0005414 | ok |
| start: nib h (in) | 18 | 18 | +0 | ok |
| start: d (in) | 17.5 | 17.5 | +0 | ok |
| start: bn (in) | 7.217 | 7.217 | +0 | ok |
| start: mu | 1.4 | 1.4 | +0 | ok |
| start: mu_e | 3.4 | 3.4 | +0 | ok |
| start: fc (psi) | 5000 | 5000 | +0 | ok |
| start: fy (psi) | 6e+04 | 6e+04 | +0 | ok |
| start: An req (in2) | 0.1004 | 0.1004 | +1.203e-08 | ok |
| start: As flexure req (in2) | 0.1033 | 0.1033 | +1.238e-08 | ok |
| start: As shear req (in2) | 0.2501 | 0.2501 | +2.246e-08 | ok |
| start: Ah req (in2) | 0.07486 | 0.07486 | +5.215e-09 | ok |
| start: Ash req (in2) | 0.7636 | 0.7636 | +5.319e-08 | ok |
| start: Av req (in2) | 0.233 | 0.233 | +2.66e-08 | ok |
| start: phiVn (kip) | 27.25 | 27.25 | +1.431e-06 | ok |
| start: phiVn thin-web limit (kip) | 0 | 0 | +0 | ok |
| start: As provided (in2) | 0.31 | 0.31 | +0 | ok |
| start: Ah provided (in2) | 0.8 | 0.8 | +0 | ok |
| start: Ash provided (in2) | 0.6 | 0.6 | +0 | ok |
| start: Av provided (in2) | 0.31 | 0.31 | +0 | ok |
| start: As crack location (in) | 14.5 | 14.5 | +0 | ok |
| start: Ash crack location (in) | 0 | 0 | +0 | ok |
| start: As development (in) | 12 | 12 | +0 | ok |
| start: Ah development (in) | 6 | 6 | +0 | ok |
| start: Ash development (in) | 6 | 6 | +0 | ok |
| start: As utilization | 0.8069 | 0.8069 | +7.245e-08 | ok - Eriksson's unrounded required / provided (shown 0.81) |
| start: Ah utilization | 0.09358 | 0.09358 | +6.518e-09 | ok - Eriksson's unrounded required / provided (shown 0.09) |
| start: Ash utilization | 1.273 | 1.273 | +8.865e-08 | ok - Eriksson's unrounded required / provided (shown 1.27) |
| start: Av utilization | 0.7515 | 0.7515 | +8.579e-08 | ok - Eriksson's unrounded required / provided (shown 0.75) |
| start: shear utilization | 1.261 | 1.261 | +2.159e-08 | ok - Eriksson's unrounded required / provided (shown 1.26) |
| end: Vu (lb) | 3.436e+04 | 3.436e+04 | +0.002217 | ok |
| end: Nu (lb) | 4518 | 4518 | +0.0005115 | ok |
| end: nib h (in) | 18 | 18 | +0 | ok |
| end: d (in) | 17.5 | 17.5 | +0 | ok |
| end: bn (in) | 7.217 | 7.217 | +0 | ok |
| end: mu | 1.4 | 1.4 | +0 | ok |
| end: mu_e | 3.4 | 3.4 | +0 | ok |
| end: fc (psi) | 5000 | 5000 | +0 | ok |
| end: fy (psi) | 6e+04 | 6e+04 | +0 | ok |
| end: An req (in2) | 0.1004 | 0.1004 | +1.137e-08 | ok |
| end: As flexure req (in2) | 0.1033 | 0.1033 | +1.169e-08 | ok |
| end: As shear req (in2) | 0.2501 | 0.2501 | +2.102e-08 | ok |
| end: Ah req (in2) | 0.07486 | 0.07486 | +4.829e-09 | ok |
| end: Ash req (in2) | 0.7636 | 0.7636 | +4.926e-08 | ok |
| end: Av req (in2) | 0.233 | 0.233 | +2.463e-08 | ok |
| end: phiVn (kip) | 27.25 | 27.25 | +1.326e-06 | ok |
| end: phiVn thin-web limit (kip) | 0 | 0 | +0 | ok |
| end: As provided (in2) | 0.31 | 0.31 | +0 | ok |
| end: Ah provided (in2) | 0.8 | 0.8 | +0 | ok |
| end: Ash provided (in2) | 0.6 | 0.6 | +0 | ok |
| end: Av provided (in2) | 0.31 | 0.31 | +0 | ok |
| end: As crack location (in) | 14.5 | 14.5 | +0 | ok |
| end: Ash crack location (in) | 0 | 0 | +0 | ok |
| end: As development (in) | 12 | 12 | +0 | ok |
| end: Ah development (in) | 6 | 6 | +0 | ok |
| end: Ash development (in) | 6 | 6 | +0 | ok |
| end: As utilization | 0.8069 | 0.8069 | +6.782e-08 | ok - Eriksson's unrounded required / provided (shown 0.81) |
| end: Ah utilization | 0.09358 | 0.09358 | +6.036e-09 | ok - Eriksson's unrounded required / provided (shown 0.09) |
| end: Ash utilization | 1.273 | 1.273 | +8.209e-08 | ok - Eriksson's unrounded required / provided (shown 1.27) |
| end: Av utilization | 0.7515 | 0.7515 | +7.945e-08 | ok - Eriksson's unrounded required / provided (shown 0.75) |
| end: shear utilization | 1.261 | 1.261 | +2e-08 | ok - Eriksson's unrounded required / provided (shown 1.26) |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.259e+04 | 2.259e+04 | +0.002707 | ok - worst: start, 1.4D |
| Vu sustained (lb) | 2.259e+04 | 2.259e+04 | +0.002707 | ok - worst: start, 1.4D |
| service reaction (lb) | 1.614e+04 | 1.614e+04 | +0.001934 | ok - worst: start, 1.4D |
| Nu (lb) | 4518 | 4518 | +0.0005414 | ok - worst: start, 1.4D |
| A1 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| Cr | 0.7051 | 0.7051 | -1.236e-08 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 7.012e+04 | 7.012e+04 | -0.00123 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Utilization | -2.368 | -2.368 | +2.837e-07 | ok - worst: start, 1.4D |
| Acr vertical crack (in2) | 1462 | 1462 | -4.18e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 877.2 | 877.2 | -1.515e-08 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.1476 | 0.1476 | +1.769e-08 | ok - worst: start, 1.4D |
| An (in2) | 0.1004 | 0.1004 | +1.203e-08 | ok - worst: start, 1.4D |
| Ash (in2) | 0.07295 | 0.07295 | +8.742e-09 | ok - worst: start, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

| shortening | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| axial (centroid) shortening (in) | 0.2167 | 0.2167 | +1.22e-05 | ok |
| flexure at top (in) | -0.04929 | -0.04928 | -1.05e-05 | ok - integration of P(x) between the analysis points |
| flexure at bottom (in) | 0.1095 | 0.1095 | +2.334e-05 | ok - integration of P(x) between the analysis points |
| total at top (in) | 0.1674 | 0.1674 | +1.694e-06 | ok |
| total at bottom (in) | 0.3262 | 0.3262 | +3.554e-05 | ok - integration of P(x) between the analysis points |
| axial (centroid) shortening (in) (Eriksson P) | 0.2167 | 0.2167 | -2.776e-17 | ok - same formulas, Eriksson's prestress |
| flexure at top (in) (Eriksson P) | -0.04928 | -0.04928 | +1.691e-11 | ok - same formulas, Eriksson's prestress |
| flexure at bottom (in) (Eriksson P) | 0.1095 | 0.1095 | -3.757e-11 | ok - same formulas, Eriksson's prestress |
| total at top (in) (Eriksson P) | 0.1674 | 0.1674 | +1.691e-11 | ok - same formulas, Eriksson's prestress |
| total at bottom (in) (Eriksson P) | 0.3262 | 0.3262 | -3.757e-11 | ok - same formulas, Eriksson's prestress |

## DT 50ft handling

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 859.1 | 859.1 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | +0.0 | ok |
| Mu/phiMn | 0.972 | 0.972 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 68.7 | 68.7 | +0.0 | ok |
| Vs req'd (kip) | 2.6 | 2.6 | +0.0 | ok |
| vuh (psi) | 18.7 | 18.7 | +0.0 | ok |
| ft any fibre (psi) | 506 | 506 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 944 | 944 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 944 | 944 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -0.23 | -0.23 | -0.00 | ok |
| total defl (in) | -0.12 | -0.12 | -0.00 | ok |
| losses (%) | 9.7 | 9.7 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.259e+04 | 2.259e+04 | +0.002707 | ok - worst: start, 1.4D |
| Vu sustained (lb) | 2.259e+04 | 2.259e+04 | +0.002707 | ok - worst: start, 1.4D |
| service reaction (lb) | 1.614e+04 | 1.614e+04 | +0.001934 | ok - worst: start, 1.4D |
| Nu (lb) | 4518 | 4518 | +0.0005414 | ok - worst: start, 1.4D |
| A1 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| Cr | 0.7051 | 0.7051 | -1.236e-08 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 7.012e+04 | 7.012e+04 | -0.00123 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Utilization | -2.368 | -2.368 | +2.837e-07 | ok - worst: start, 1.4D |
| Acr vertical crack (in2) | 1462 | 1462 | -4.18e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 877.2 | 877.2 | -1.515e-08 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.1476 | 0.1476 | +1.769e-08 | ok - worst: start, 1.4D |
| An (in2) | 0.1004 | 0.1004 | +1.203e-08 | ok - worst: start, 1.4D |
| Ash (in2) | 0.07295 | 0.07295 | +8.742e-09 | ok - worst: start, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

| shortening | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| axial (centroid) shortening (in) | 0.2167 | 0.2167 | +1.22e-05 | ok |
| flexure at top (in) | -0.04929 | -0.04928 | -1.05e-05 | ok - integration of P(x) between the analysis points |
| flexure at bottom (in) | 0.1095 | 0.1095 | +2.334e-05 | ok - integration of P(x) between the analysis points |
| total at top (in) | 0.1674 | 0.1674 | +1.694e-06 | ok |
| total at bottom (in) | 0.3262 | 0.3262 | +3.554e-05 | ok - integration of P(x) between the analysis points |
| axial (centroid) shortening (in) (Eriksson P) | 0.2167 | 0.2167 | -2.776e-17 | ok - same formulas, Eriksson's prestress |
| flexure at top (in) (Eriksson P) | -0.04928 | -0.04928 | +1.691e-11 | ok - same formulas, Eriksson's prestress |
| flexure at bottom (in) (Eriksson P) | 0.1095 | 0.1095 | -3.757e-11 | ok - same formulas, Eriksson's prestress |
| total at top (in) (Eriksson P) | 0.1674 | 0.1674 | +1.691e-11 | ok - same formulas, Eriksson's prestress |
| total at bottom (in) (Eriksson P) | 0.3262 | 0.3262 | -3.757e-11 | ok - same formulas, Eriksson's prestress |

## DT 50ft harped 2pt

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 859.1 | 859.1 | +0.0 | ok |
| phiMn (kip-ft) | 927.3 | 927.3 | -0.0 | ok |
| Mu/phiMn | 0.926 | 0.926 | +0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 68.7 | 68.7 | +0.0 | ok |
| Vs req'd (kip) | 2.6 | 2.6 | +0.0 | ok |
| vuh (psi) | 18.7 | 18.7 | +0.0 | ok |
| ft any fibre (psi) | 411 | 411 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 954 | 954 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 954 | 954 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -0.23 | -0.23 | -0.00 | ok |
| total defl (in) | -0.01 | -0.01 | -0.00 | ok |
| losses (%) | 10.7 | 10.7 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.259e+04 | 2.259e+04 | +0.002707 | ok - worst: start, 1.4D |
| Vu sustained (lb) | 2.259e+04 | 2.259e+04 | +0.002707 | ok - worst: start, 1.4D |
| service reaction (lb) | 1.614e+04 | 1.614e+04 | +0.001934 | ok - worst: start, 1.4D |
| Nu (lb) | 4518 | 4518 | +0.0005414 | ok - worst: start, 1.4D |
| A1 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| Cr | 0.7051 | 0.7051 | -1.236e-08 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 7.012e+04 | 7.012e+04 | -0.00123 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Utilization | -2.368 | -2.368 | +2.837e-07 | ok - worst: start, 1.4D |
| Acr vertical crack (in2) | 1462 | 1462 | -4.18e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 877.2 | 877.2 | -1.515e-08 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.1476 | 0.1476 | +1.769e-08 | ok - worst: start, 1.4D |
| An (in2) | 0.1004 | 0.1004 | +1.203e-08 | ok - worst: start, 1.4D |
| Ash (in2) | 0.07295 | 0.07295 | +8.742e-09 | ok - worst: start, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

| shortening | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| axial (centroid) shortening (in) | 0.2164 | 0.2163 | +7.094e-06 | ok |
| flexure at top (in) | -0.05415 | -0.05414 | -5.751e-06 | ok - integration of P(x) between the analysis points |
| flexure at bottom (in) | 0.1203 | 0.1203 | +1.278e-05 | ok - integration of P(x) between the analysis points |
| total at top (in) | 0.1622 | 0.1622 | +1.344e-06 | ok |
| total at bottom (in) | 0.3367 | 0.3367 | +1.987e-05 | ok |
| axial (centroid) shortening (in) (Eriksson P) | 0.2163 | 0.2163 | -2.776e-17 | ok - same formulas, Eriksson's prestress |
| flexure at top (in) (Eriksson P) | -0.05414 | -0.05414 | +1.683e-11 | ok - same formulas, Eriksson's prestress |
| flexure at bottom (in) (Eriksson P) | 0.1203 | 0.1203 | -3.741e-11 | ok - same formulas, Eriksson's prestress |
| total at top (in) (Eriksson P) | 0.1622 | 0.1622 | +1.683e-11 | ok - same formulas, Eriksson's prestress |
| total at bottom (in) (Eriksson P) | 0.3367 | 0.3367 | -3.741e-11 | ok - same formulas, Eriksson's prestress |

## DT 50ft horizontal moment

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 859.1 | 859.1 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | +0.0 | ok |
| Mu/phiMn | 0.972 | 0.972 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 68.7 | 68.7 | +0.0 | ok |
| Vs req'd (kip) | 2.6 | 2.6 | +0.0 | ok |
| vuh (psi) | 18.7 | 18.7 | +0.0 | ok |
| ft any fibre (psi) | 506 | 506 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 944 | 944 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 944 | 944 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -0.23 | -0.23 | -0.00 | ok |
| total defl (in) | -0.12 | -0.12 | -0.00 | ok |
| losses (%) | 9.7 | 9.7 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## DT 50ft humid 90 60 days

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 859.1 | 859.1 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | +0.0 | ok |
| Mu/phiMn | 0.972 | 0.972 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 68.7 | 68.7 | +0.0 | ok |
| Vs req'd (kip) | 2.6 | 2.6 | +0.0 | ok |
| vuh (psi) | 18.7 | 18.7 | +0.0 | ok |
| ft any fibre (psi) | 466 | 466 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 976 | 976 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 976 | 976 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -0.23 | -0.23 | -0.00 | ok |
| total defl (in) | -0.12 | -0.12 | -0.00 | ok |
| losses (%) | 7.5 | 7.5 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| shortening | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| axial (centroid) shortening (in) | 0.1791 | 0.179 | +1.083e-05 | ok |
| flexure at top (in) | -0.04916 | -0.04916 | -9.186e-06 | ok - integration of P(x) between the analysis points |
| flexure at bottom (in) | 0.1093 | 0.1092 | +2.042e-05 | ok - integration of P(x) between the analysis points |
| total at top (in) | 0.1299 | 0.1299 | +1.643e-06 | ok |
| total at bottom (in) | 0.2883 | 0.2883 | +3.124e-05 | ok - integration of P(x) between the analysis points |
| axial (centroid) shortening (in) (Eriksson P) | 0.179 | 0.179 | +1.11e-16 | ok - same formulas, Eriksson's prestress |
| flexure at top (in) (Eriksson P) | -0.04916 | -0.04916 | +1.691e-11 | ok - same formulas, Eriksson's prestress |
| flexure at bottom (in) (Eriksson P) | 0.1092 | 0.1092 | -3.757e-11 | ok - same formulas, Eriksson's prestress |
| total at top (in) (Eriksson P) | 0.1299 | 0.1299 | +1.691e-11 | ok - same formulas, Eriksson's prestress |
| total at bottom (in) (Eriksson P) | 0.2883 | 0.2883 | -3.757e-11 | ok - same formulas, Eriksson's prestress |

## DT 50ft lightweight

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 805.0 | 805.0 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | +0.0 | ok |
| Mu/phiMn | 0.911 | 0.911 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 64.4 | 64.4 | +0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 17.5 | 17.5 | +0.0 | ok |
| ft any fibre (psi) | 372 | 372 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 907 | 907 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 907 | 907 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -0.30 | -0.30 | -0.00 | ok |
| total defl (in) | -0.00 | 0.00 | -0.00 | ok |
| losses (%) | 13.2 | 13.2 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.007e+04 | 2.007e+04 | +0.002587 | ok - worst: start, 1.4D |
| Vu sustained (lb) | 1.72e+04 | 1.72e+04 | +0.002217 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| service reaction (lb) | 1.433e+04 | 1.433e+04 | +0.001848 | ok - worst: start, 1.4D |
| Nu (lb) | 4013 | 4013 | +0.0005173 | ok - worst: start, 1.4D |
| A1 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| Cr | 0.718 | 0.718 | -1.446e-08 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 7.14e+04 | 7.14e+04 | -0.001438 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Utilization | -2.665 | -2.665 | +3.436e-07 | ok - worst: start, 1.4D |
| Acr vertical crack (in2) | 1462 | 1462 | -4.18e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 877.2 | 877.2 | -1.515e-08 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.1312 | 0.1312 | +1.691e-08 | ok - worst: start, 1.4D |
| An (in2) | 0.08919 | 0.08919 | +1.15e-08 | ok - worst: start, 1.4D |
| Ash (in2) | 0.06481 | 0.06481 | +8.353e-09 | ok - worst: start, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

| shortening | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| axial (centroid) shortening (in) | 0.2558 | 0.2558 | +1.743e-05 | ok |
| flexure at top (in) | -0.07672 | -0.0767 | -1.869e-05 | ok - integration of P(x) between the analysis points |
| flexure at bottom (in) | 0.1705 | 0.1705 | +4.154e-05 | ok - integration of P(x) between the analysis points |
| total at top (in) | 0.1791 | 0.1791 | -1.261e-06 | ok |
| total at bottom (in) | 0.4263 | 0.4262 | +5.897e-05 | ok - integration of P(x) between the analysis points |
| axial (centroid) shortening (in) (Eriksson P) | 0.2558 | 0.2558 | +0 | ok - same formulas, Eriksson's prestress |
| flexure at top (in) (Eriksson P) | -0.0767 | -0.0767 | +8.058e-12 | ok - same formulas, Eriksson's prestress |
| flexure at bottom (in) (Eriksson P) | 0.1705 | 0.1705 | -1.791e-11 | ok - same formulas, Eriksson's prestress |
| total at top (in) (Eriksson P) | 0.1791 | 0.1791 | +8.058e-12 | ok - same formulas, Eriksson's prestress |
| total at bottom (in) (Eriksson P) | 0.4262 | 0.4262 | -1.791e-11 | ok - same formulas, Eriksson's prestress |

## DT 50ft manual losses

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 859.1 | 859.1 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | -0.0 | ok |
| Mu/phiMn | 0.972 | 0.972 | +0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 68.7 | 68.7 | +0.0 | ok |
| Vs req'd (kip) | 2.6 | 2.6 | +0.0 | ok |
| vuh (psi) | 18.7 | 18.7 | +0.0 | ok |
| ft any fibre (psi) | 547 | 547 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 980 | 980 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 980 | 980 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -0.27 | -0.27 | -0.00 | ok |
| total defl (in) | -0.18 | -0.18 | -0.00 | ok |
| losses (%) | 12.0 | 12.0 | +0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.259e+04 | 2.259e+04 | +0.002707 | ok - worst: start, 1.4D |
| Vu sustained (lb) | 2.259e+04 | 2.259e+04 | +0.002707 | ok - worst: start, 1.4D |
| service reaction (lb) | 1.614e+04 | 1.614e+04 | +0.001934 | ok - worst: start, 1.4D |
| Nu (lb) | 4518 | 4518 | +0.0005414 | ok - worst: start, 1.4D |
| A1 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| Cr | 0.7051 | 0.7051 | -1.236e-08 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 7.012e+04 | 7.012e+04 | -0.00123 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Utilization | -2.368 | -2.368 | +2.837e-07 | ok - worst: start, 1.4D |
| Acr vertical crack (in2) | 1462 | 1462 | -4.18e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 877.2 | 877.2 | -1.515e-08 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.1476 | 0.1476 | +1.769e-08 | ok - worst: start, 1.4D |
| An (in2) | 0.1004 | 0.1004 | +1.203e-08 | ok - worst: start, 1.4D |
| Ash (in2) | 0.07295 | 0.07295 | +8.742e-09 | ok - worst: start, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

| shortening | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| axial (centroid) shortening (in) | 0.2163 | 0.2162 | +4.776e-05 | ok - integration of P(x) between the analysis points |
| flexure at top (in) | -0.04897 | -0.04893 | -4.085e-05 | ok - integration of P(x) between the analysis points |
| flexure at bottom (in) | 0.1088 | 0.1087 | +9.079e-05 | ok - integration of P(x) between the analysis points |
| total at top (in) | 0.1673 | 0.1673 | +6.902e-06 | ok |
| total at bottom (in) | 0.3251 | 0.325 | +0.0001385 | ok - integration of P(x) between the analysis points |
| axial (centroid) shortening (in) (Eriksson P) | 0.2162 | 0.2162 | +0 | ok - same formulas, Eriksson's prestress |
| flexure at top (in) (Eriksson P) | -0.04893 | -0.04893 | +1.691e-11 | ok - same formulas, Eriksson's prestress |
| flexure at bottom (in) (Eriksson P) | 0.1087 | 0.1087 | -3.757e-11 | ok - same formulas, Eriksson's prestress |
| total at top (in) (Eriksson P) | 0.1673 | 0.1673 | +1.691e-11 | ok - same formulas, Eriksson's prestress |
| total at bottom (in) (Eriksson P) | 0.325 | 0.325 | -3.757e-11 | ok - same formulas, Eriksson's prestress |

## DT 50ft mesh

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 859.1 | 859.1 | +0.0 | ok |
| phiMn (kip-ft) | 906.2 | 906.2 | +0.0 | ok |
| Mu/phiMn | 0.948 | 0.948 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 68.7 | 68.7 | +0.0 | ok |
| Vs req'd (kip) | 2.6 | 2.6 | +0.0 | ok |
| vuh (psi) | 18.7 | 18.7 | +0.0 | ok |
| ft any fibre (psi) | 504 | 504 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 942 | 942 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 942 | 942 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -0.23 | -0.23 | -0.00 | ok |
| total defl (in) | -0.12 | -0.12 | -0.00 | ok |
| losses (%) | 9.7 | 9.7 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.259e+04 | 2.259e+04 | +0.002707 | ok - worst: start, 1.4D |
| Vu sustained (lb) | 2.259e+04 | 2.259e+04 | +0.002707 | ok - worst: start, 1.4D |
| service reaction (lb) | 1.614e+04 | 1.614e+04 | +0.001934 | ok - worst: start, 1.4D |
| Nu (lb) | 4518 | 4518 | +0.0005414 | ok - worst: start, 1.4D |
| A1 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| Cr | 0.7051 | 0.7051 | -1.236e-08 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 7.012e+04 | 7.012e+04 | -0.00123 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Utilization | -2.368 | -2.368 | +2.837e-07 | ok - worst: start, 1.4D |
| Acr vertical crack (in2) | 1462 | 1462 | -4.18e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 877.2 | 877.2 | -1.515e-08 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.1476 | 0.1476 | +1.769e-08 | ok - worst: start, 1.4D |
| An (in2) | 0.1004 | 0.1004 | +1.203e-08 | ok - worst: start, 1.4D |
| Ash (in2) | 0.07295 | 0.07295 | +8.742e-09 | ok - worst: start, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

| shortening | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| axial (centroid) shortening (in) | 0.2161 | 0.2161 | +1.243e-05 | ok |
| flexure at top (in) | -0.0492 | -0.04919 | -1.054e-05 | ok - integration of P(x) between the analysis points |
| flexure at bottom (in) | 0.1093 | 0.1093 | +2.343e-05 | ok - integration of P(x) between the analysis points |
| total at top (in) | 0.1669 | 0.1669 | +1.887e-06 | ok |
| total at bottom (in) | 0.3255 | 0.3254 | +3.586e-05 | ok - integration of P(x) between the analysis points |
| axial (centroid) shortening (in) (Eriksson P) | 0.2161 | 0.2161 | +5.551e-17 | ok - same formulas, Eriksson's prestress |
| flexure at top (in) (Eriksson P) | -0.04919 | -0.04919 | +1.683e-11 | ok - same formulas, Eriksson's prestress |
| flexure at bottom (in) (Eriksson P) | 0.1093 | 0.1093 | -3.74e-11 | ok - same formulas, Eriksson's prestress |
| total at top (in) (Eriksson P) | 0.1669 | 0.1669 | +1.683e-11 | ok - same formulas, Eriksson's prestress |
| total at bottom (in) (Eriksson P) | 0.3254 | 0.3254 | -3.74e-11 | ok - same formulas, Eriksson's prestress |

## DT 50ft point loads

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1079.1 | 1079.1 | -0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | +0.0 | ok |
| Mu/phiMn | 1.221 | 1.221 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 81.9 | 81.9 | -0.0 | ok |
| Vs req'd (kip) | 20.2 | 20.2 | -0.0 | ok |
| vuh (psi) | 22.3 | 22.3 | -0.0 | ok |
| ft any fibre (psi) | 935 | 935 | -0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 930 | 930 | +0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 930 | 930 | +0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -1.56 | -1.56 | +0.00 | ok |
| total defl (in) | -1.58 | -1.58 | +0.00 | ok |
| losses (%) | 8.9 | 8.9 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.04% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.02% | ok |
| horizontal shear Av required | 0.01% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.01% | ok |
| crack spacing limit | 0.01% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.04% | ok |
| Icr (cracked points) | 0.72% | KNOWN |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 4.096e+04 | 4.096e+04 | -0.5051 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Vu sustained (lb) | 2.469e+04 | 2.469e+04 | -0.3018 | ok - worst: start, 1.4D |
| service reaction (lb) | 3.001e+04 | 3.001e+04 | -0.3696 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Nu (lb) | 4232 | 4233 | -0.05174 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| A1 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| Cr | 0.7196 | 0.7196 | -8.268e-08 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 7.157e+04 | 7.157e+04 | -0.008223 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Utilization | -1.762 | -1.762 | -2.167e-05 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Acr vertical crack (in2) | 1462 | 1462 | -4.18e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 877.2 | 877.2 | -1.515e-08 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.2677 | 0.2677 | -3.301e-06 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| An (in2) | 0.1097 | 0.1097 | -1.341e-06 | ok - worst: start, 1.4D |
| Ash (in2) | 0.1064 | 0.1064 | -1.309e-06 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

| shortening | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| axial (centroid) shortening (in) | 0.2167 | 0.2167 | +1.22e-05 | ok |
| flexure at top (in) | -0.04929 | -0.04928 | -1.05e-05 | ok - integration of P(x) between the analysis points |
| flexure at bottom (in) | 0.1095 | 0.1095 | +2.334e-05 | ok - integration of P(x) between the analysis points |
| total at top (in) | 0.1674 | 0.1674 | +1.694e-06 | ok |
| total at bottom (in) | 0.3262 | 0.3262 | +3.554e-05 | ok - integration of P(x) between the analysis points |
| axial (centroid) shortening (in) (Eriksson P) | 0.2167 | 0.2167 | -2.776e-17 | ok - same formulas, Eriksson's prestress |
| flexure at top (in) (Eriksson P) | -0.04928 | -0.04928 | +1.691e-11 | ok - same formulas, Eriksson's prestress |
| flexure at bottom (in) (Eriksson P) | 0.1095 | 0.1095 | -3.757e-11 | ok - same formulas, Eriksson's prestress |
| total at top (in) (Eriksson P) | 0.1674 | 0.1674 | +1.691e-11 | ok - same formulas, Eriksson's prestress |
| total at bottom (in) (Eriksson P) | 0.3262 | 0.3262 | -3.757e-11 | ok - same formulas, Eriksson's prestress |

## DT 50ft point moment

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 840.8 | 840.8 | -0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | +0.0 | ok |
| Mu/phiMn | 0.951 | 0.951 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 69.5 | 69.5 | -0.0 | ok |
| Vs req'd (kip) | 3.6 | 3.6 | -0.0 | ok |
| vuh (psi) | 18.9 | 18.9 | -0.0 | ok |
| ft any fibre (psi) | 470 | 470 | -0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 945 | 945 | +0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 945 | 945 | +0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -0.23 | -0.23 | +0.00 | ok |
| total defl (in) | -0.11 | -0.11 | +0.00 | ok |
| losses (%) | 9.8 | 9.8 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.03% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.01% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.03% | ok |
| Icr (cracked points) | 0.41% | KNOWN |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.271e+04 | 2.271e+04 | -0.1485 | ok - worst: start, 1.4D |
| Vu sustained (lb) | 1.946e+04 | 1.946e+04 | -0.1273 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| service reaction (lb) | 1.622e+04 | 1.622e+04 | -0.106 | ok - worst: start, 1.4D |
| Nu (lb) | 3892 | 3893 | -0.02545 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| A1 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| Cr | 0.7037 | 0.7037 | -1.127e-08 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 6.998e+04 | 6.998e+04 | -0.00112 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Utilization | -2.356 | -2.356 | -1.54e-05 | ok - worst: start, 1.4D |
| Acr vertical crack (in2) | 1462 | 1462 | -4.18e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 877.2 | 877.2 | -1.515e-08 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.1484 | 0.1484 | -9.703e-07 | ok - worst: start, 1.4D |
| An (in2) | 0.1009 | 0.1009 | -6.598e-07 | ok - worst: start, 1.4D |
| Ash (in2) | 0.07333 | 0.07333 | -4.795e-07 | ok - worst: start, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

| shortening | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| axial (centroid) shortening (in) | 0.2167 | 0.2167 | +1.22e-05 | ok |
| flexure at top (in) | -0.04929 | -0.04928 | -1.05e-05 | ok - integration of P(x) between the analysis points |
| flexure at bottom (in) | 0.1095 | 0.1095 | +2.334e-05 | ok - integration of P(x) between the analysis points |
| total at top (in) | 0.1674 | 0.1674 | +1.694e-06 | ok |
| total at bottom (in) | 0.3262 | 0.3262 | +3.554e-05 | ok - integration of P(x) between the analysis points |
| axial (centroid) shortening (in) (Eriksson P) | 0.2167 | 0.2167 | -2.776e-17 | ok - same formulas, Eriksson's prestress |
| flexure at top (in) (Eriksson P) | -0.04928 | -0.04928 | +1.691e-11 | ok - same formulas, Eriksson's prestress |
| flexure at bottom (in) (Eriksson P) | 0.1095 | 0.1095 | -3.757e-11 | ok - same formulas, Eriksson's prestress |
| total at top (in) (Eriksson P) | 0.1674 | 0.1674 | +1.691e-11 | ok - same formulas, Eriksson's prestress |
| total at bottom (in) (Eriksson P) | 0.3262 | 0.3262 | -3.757e-11 | ok - same formulas, Eriksson's prestress |

## DT 50ft pull75

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 859.1 | 859.1 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | +0.0 | ok |
| Mu/phiMn | 0.972 | 0.972 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 68.7 | 68.7 | +0.0 | ok |
| Vs req'd (kip) | 2.6 | 2.6 | +0.0 | ok |
| vuh (psi) | 18.7 | 18.7 | +0.0 | ok |
| ft any fibre (psi) | 406 | 406 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 1021 | 1021 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 1021 | 1021 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -0.23 | -0.23 | -0.00 | ok |
| total defl (in) | -0.02 | -0.02 | -0.00 | ok |
| losses (%) | 10.6 | 10.6 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.259e+04 | 2.259e+04 | +0.002707 | ok - worst: start, 1.4D |
| Vu sustained (lb) | 2.259e+04 | 2.259e+04 | +0.002707 | ok - worst: start, 1.4D |
| service reaction (lb) | 1.614e+04 | 1.614e+04 | +0.001934 | ok - worst: start, 1.4D |
| Nu (lb) | 4518 | 4518 | +0.0005414 | ok - worst: start, 1.4D |
| A1 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| Cr | 0.7051 | 0.7051 | -1.236e-08 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 7.012e+04 | 7.012e+04 | -0.00123 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Utilization | -2.368 | -2.368 | +2.837e-07 | ok - worst: start, 1.4D |
| Acr vertical crack (in2) | 1462 | 1462 | -4.18e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 877.2 | 877.2 | -1.515e-08 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.1476 | 0.1476 | +1.769e-08 | ok - worst: start, 1.4D |
| An (in2) | 0.1004 | 0.1004 | +1.203e-08 | ok - worst: start, 1.4D |
| Ash (in2) | 0.07295 | 0.07295 | +8.742e-09 | ok - worst: start, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

| shortening | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| axial (centroid) shortening (in) | 0.2234 | 0.2233 | +5.116e-05 | ok - integration of P(x) between the analysis points |
| flexure at top (in) | -0.05502 | -0.05498 | -4.387e-05 | ok - integration of P(x) between the analysis points |
| flexure at bottom (in) | 0.1223 | 0.1222 | +9.75e-05 | ok - integration of P(x) between the analysis points |
| total at top (in) | 0.1684 | 0.1684 | +7.284e-06 | ok |
| total at bottom (in) | 0.3457 | 0.3455 | +0.0001487 | ok - integration of P(x) between the analysis points |
| axial (centroid) shortening (in) (Eriksson P) | 0.2233 | 0.2233 | -5.551e-17 | ok - same formulas, Eriksson's prestress |
| flexure at top (in) (Eriksson P) | -0.05498 | -0.05498 | +1.691e-11 | ok - same formulas, Eriksson's prestress |
| flexure at bottom (in) (Eriksson P) | 0.1222 | 0.1222 | -3.757e-11 | ok - same formulas, Eriksson's prestress |
| total at top (in) (Eriksson P) | 0.1684 | 0.1684 | +1.691e-11 | ok - same formulas, Eriksson's prestress |
| total at bottom (in) (Eriksson P) | 0.3455 | 0.3455 | -3.757e-11 | ok - same formulas, Eriksson's prestress |

## DT 50ft rebar

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 859.1 | 859.1 | +0.0 | ok |
| phiMn (kip-ft) | 1022.6 | 1022.6 | +0.0 | ok |
| Mu/phiMn | 0.840 | 0.840 | -0.000 | ok |
| fps (ksi) | 269.4 | 269.4 | -0.0 | ok |
| Vu (kip) | 68.7 | 68.7 | +0.0 | ok |
| Vs req'd (kip) | 2.6 | 2.6 | +0.0 | ok |
| vuh (psi) | 18.7 | 18.7 | +0.0 | ok |
| ft any fibre (psi) | 488 | 488 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 918 | 918 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 918 | 918 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -0.23 | -0.23 | -0.00 | ok |
| total defl (in) | -0.12 | -0.12 | -0.00 | ok |
| losses (%) | 9.6 | 9.6 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.259e+04 | 2.259e+04 | +0.002707 | ok - worst: start, 1.4D |
| Vu sustained (lb) | 2.259e+04 | 2.259e+04 | +0.002707 | ok - worst: start, 1.4D |
| service reaction (lb) | 1.614e+04 | 1.614e+04 | +0.001934 | ok - worst: start, 1.4D |
| Nu (lb) | 4518 | 4518 | +0.0005414 | ok - worst: start, 1.4D |
| A1 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| Cr | 0.7051 | 0.7051 | -1.236e-08 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 7.012e+04 | 7.012e+04 | -0.00123 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Utilization | -2.368 | -2.368 | +2.837e-07 | ok - worst: start, 1.4D |
| Acr vertical crack (in2) | 1462 | 1462 | -4.18e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 877.2 | 877.2 | -1.515e-08 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.1476 | 0.1476 | +1.769e-08 | ok - worst: start, 1.4D |
| An (in2) | 0.1004 | 0.1004 | +1.203e-08 | ok - worst: start, 1.4D |
| Ash (in2) | 0.07295 | 0.07295 | +8.742e-09 | ok - worst: start, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

| shortening | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| axial (centroid) shortening (in) | 0.215 | 0.215 | +1.6e-05 | ok |
| flexure at top (in) | -0.04753 | -0.04752 | -1.115e-05 | ok - integration of P(x) between the analysis points |
| flexure at bottom (in) | 0.1056 | 0.1056 | +2.479e-05 | ok - integration of P(x) between the analysis points |
| total at top (in) | 0.1674 | 0.1674 | +4.847e-06 | ok |
| total at bottom (in) | 0.3206 | 0.3206 | +4.079e-05 | ok - integration of P(x) between the analysis points |
| axial (centroid) shortening (in) (Eriksson P) | 0.215 | 0.215 | -2.776e-17 | ok - same formulas, Eriksson's prestress |
| flexure at top (in) (Eriksson P) | -0.04752 | -0.04752 | +1.636e-11 | ok - same formulas, Eriksson's prestress |
| flexure at bottom (in) (Eriksson P) | 0.1056 | 0.1056 | -3.637e-11 | ok - same formulas, Eriksson's prestress |
| total at top (in) (Eriksson P) | 0.1674 | 0.1674 | +1.636e-11 | ok - same formulas, Eriksson's prestress |
| total at bottom (in) (Eriksson P) | 0.3206 | 0.3206 | -3.637e-11 | ok - same formulas, Eriksson's prestress |

## DT 50ft untopped

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 324.1 | 324.1 | +0.0 | ok |
| phiMn (kip-ft) | 793.7 | 793.7 | +0.0 | ok |
| Mu/phiMn | 0.408 | 0.408 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 25.9 | 25.9 | -0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 75 | 75 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 1054 | 1054 | +0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 1054 | 1054 | +0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -0.05 | -0.05 | -0.00 | ok |
| total defl (in) | 0.00 | 0.00 | +0.00 | ok |
| losses (%) | 12.9 | 12.9 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 1.296e+04 | 1.296e+04 | -1.386e-05 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Vu sustained (lb) | 1.279e+04 | 1.279e+04 | -1.142e-05 | ok - worst: start, 1.4D |
| service reaction (lb) | 1.039e+04 | 1.039e+04 | -1.07e-05 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Nu (lb) | 2558 | 2558 | -2.285e-06 | ok - worst: start, 1.4D |
| A1 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| Cr | 0.5918 | 0.5918 | +1.646e-10 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 5.886e+04 | 5.886e+04 | +1.637e-05 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Utilization | -4.541 | -4.541 | -4.436e-09 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Acr vertical crack (in2) | 1337 | 1337 | -5.039e-10 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 877.2 | 877.2 | -3.307e-10 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.08472 | 0.08472 | -9.059e-11 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| An (in2) | 0.05684 | 0.05684 | -5.077e-11 | ok - worst: start, 1.4D |
| Ash (in2) | 0.03925 | 0.03925 | -3.944e-11 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

| shortening | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| axial (centroid) shortening (in) | 0.2167 | 0.2167 | +1.22e-05 | ok |
| flexure at top (in) | -0.04929 | -0.04928 | -1.05e-05 | ok - integration of P(x) between the analysis points |
| flexure at bottom (in) | 0.1095 | 0.1095 | +2.334e-05 | ok - integration of P(x) between the analysis points |
| total at top (in) | 0.1674 | 0.1674 | +1.694e-06 | ok |
| total at bottom (in) | 0.3262 | 0.3262 | +3.554e-05 | ok - integration of P(x) between the analysis points |
| axial (centroid) shortening (in) (Eriksson P) | 0.2167 | 0.2167 | -2.776e-17 | ok - same formulas, Eriksson's prestress |
| flexure at top (in) (Eriksson P) | -0.04928 | -0.04928 | +1.691e-11 | ok - same formulas, Eriksson's prestress |
| flexure at bottom (in) (Eriksson P) | 0.1095 | 0.1095 | -3.757e-11 | ok - same formulas, Eriksson's prestress |
| total at top (in) (Eriksson P) | 0.1674 | 0.1674 | +1.691e-11 | ok - same formulas, Eriksson's prestress |
| total at bottom (in) (Eriksson P) | 0.3262 | 0.3262 | -3.757e-11 | ok - same formulas, Eriksson's prestress |

## DT 50ft user points

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 859.1 | 859.1 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | +0.0 | ok |
| Mu/phiMn | 0.972 | 0.972 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 68.7 | 68.7 | +0.0 | ok |
| Vs req'd (kip) | 2.6 | 2.6 | +0.0 | ok |
| vuh (psi) | 18.7 | 18.7 | +0.0 | ok |
| ft any fibre (psi) | 506 | 506 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 944 | 944 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 944 | 944 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -0.23 | -0.23 | -0.00 | ok |
| total defl (in) | -0.12 | -0.12 | -0.00 | ok |
| losses (%) | 9.7 | 9.7 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## DT 50ft wind pressure suction

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 859.1 | 859.1 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | +0.0 | ok |
| Mu/phiMn | 0.972 | 0.972 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 68.7 | 68.7 | +0.0 | ok |
| Vs req'd (kip) | 2.6 | 2.6 | +0.0 | ok |
| vuh (psi) | 18.7 | 18.7 | +0.0 | ok |
| ft any fibre (psi) | 506 | 506 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 944 | 944 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 944 | 944 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -0.23 | -0.23 | -0.00 | ok |
| total defl (in) | -0.12 | -0.12 | -0.00 | ok |
| losses (%) | 9.7 | 9.7 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.259e+04 | 2.259e+04 | +0.002707 | ok - worst: start, 1.4D |
| Vu sustained (lb) | 2.259e+04 | 2.259e+04 | +0.002707 | ok - worst: start, 1.4D |
| service reaction (lb) | 1.614e+04 | 1.614e+04 | +0.001934 | ok - worst: start, 1.4D |
| Nu (lb) | 4518 | 4518 | +0.0005414 | ok - worst: start, 1.4D |
| A1 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| Cr | 0.7051 | 0.7051 | -1.236e-08 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 7.012e+04 | 7.012e+04 | -0.00123 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Utilization | -2.368 | -2.368 | +2.837e-07 | ok - worst: start, 1.4D |
| Acr vertical crack (in2) | 1462 | 1462 | -4.18e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 877.2 | 877.2 | -1.515e-08 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.1476 | 0.1476 | +1.769e-08 | ok - worst: start, 1.4D |
| An (in2) | 0.1004 | 0.1004 | +1.203e-08 | ok - worst: start, 1.4D |
| Ash (in2) | 0.07295 | 0.07295 | +8.742e-09 | ok - worst: start, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

| shortening | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| axial (centroid) shortening (in) | 0.2167 | 0.2167 | +1.22e-05 | ok |
| flexure at top (in) | -0.04929 | -0.04928 | -1.05e-05 | ok - integration of P(x) between the analysis points |
| flexure at bottom (in) | 0.1095 | 0.1095 | +2.334e-05 | ok - integration of P(x) between the analysis points |
| total at top (in) | 0.1674 | 0.1674 | +1.694e-06 | ok |
| total at bottom (in) | 0.3262 | 0.3262 | +3.554e-05 | ok - integration of P(x) between the analysis points |
| axial (centroid) shortening (in) (Eriksson P) | 0.2167 | 0.2167 | -2.776e-17 | ok - same formulas, Eriksson's prestress |
| flexure at top (in) (Eriksson P) | -0.04928 | -0.04928 | +1.691e-11 | ok - same formulas, Eriksson's prestress |
| flexure at bottom (in) (Eriksson P) | 0.1095 | 0.1095 | -3.757e-11 | ok - same formulas, Eriksson's prestress |
| total at top (in) (Eriksson P) | 0.1674 | 0.1674 | +1.691e-11 | ok - same formulas, Eriksson's prestress |
| total at bottom (in) (Eriksson P) | 0.3262 | 0.3262 | -3.757e-11 | ok - same formulas, Eriksson's prestress |

## DT 55ft

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 888.2 | 888.2 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | +0.0 | ok |
| Mu/phiMn | 1.005 | 1.005 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 64.6 | 64.6 | +0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 17.6 | 17.6 | +0.0 | ok |
| ft any fibre (psi) | 640 | 640 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 891 | 891 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 891 | 891 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -0.57 | -0.57 | -0.00 | ok |
| total defl (in) | -0.81 | -0.81 | -0.00 | ok |
| losses (%) | 7.7 | 7.7 | -0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.485e+04 | 2.485e+04 | +0.00294 | ok - worst: start, 1.4D |
| Vu sustained (lb) | 2.13e+04 | 2.13e+04 | +0.00252 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| service reaction (lb) | 1.775e+04 | 1.775e+04 | +0.0021 | ok - worst: start, 1.4D |
| Nu (lb) | 4260 | 4260 | +0.000504 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| A1 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| Cr | 0.6643 | 0.6643 | -1.081e-08 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 6.607e+04 | 6.607e+04 | -0.001075 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Utilization | -2.153 | -2.153 | +2.547e-07 | ok - worst: start, 1.4D |
| Acr vertical crack (in2) | 1462 | 1462 | -4.18e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 877.2 | 877.2 | -1.515e-08 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.1624 | 0.1624 | +1.922e-08 | ok - worst: start, 1.4D |
| An (in2) | 0.09466 | 0.09466 | +1.12e-08 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Ash (in2) | 0.08025 | 0.08025 | +9.496e-09 | ok - worst: start, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

| shortening | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| axial (centroid) shortening (in) | 0.2399 | 0.2398 | +5.487e-05 | ok - integration of P(x) between the analysis points |
| flexure at top (in) | -0.04596 | -0.04592 | -3.663e-05 | ok - integration of P(x) between the analysis points |
| flexure at bottom (in) | 0.1021 | 0.1021 | +8.14e-05 | ok - integration of P(x) between the analysis points |
| total at top (in) | 0.1939 | 0.1939 | +1.824e-05 | ok |
| total at bottom (in) | 0.342 | 0.3419 | +0.0001363 | ok - integration of P(x) between the analysis points |
| axial (centroid) shortening (in) (Eriksson P) | 0.2398 | 0.2398 | +0 | ok - same formulas, Eriksson's prestress |
| flexure at top (in) (Eriksson P) | -0.04592 | -0.04592 | -6.998e-13 | ok - same formulas, Eriksson's prestress |
| flexure at bottom (in) (Eriksson P) | 0.1021 | 0.1021 | +1.555e-12 | ok - same formulas, Eriksson's prestress |
| total at top (in) (Eriksson P) | 0.1939 | 0.1939 | -6.997e-13 | ok - same formulas, Eriksson's prestress |
| total at bottom (in) (Eriksson P) | 0.3419 | 0.3419 | +1.555e-12 | ok - same formulas, Eriksson's prestress |

## DT 56ft bearing offset roof

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 894.0 | 894.0 | +0.0 | ok |
| phiMn (kip-ft) | 1020.0 | 1020.0 | +0.0 | ok |
| Mu/phiMn | 0.876 | 0.876 | -0.000 | ok |
| fps (ksi) | 269.4 | 269.4 | -0.0 | ok |
| Vu (kip) | 65.0 | 65.0 | +0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 17.7 | 17.7 | +0.0 | ok |
| ft any fibre (psi) | 449 | 449 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 1124 | 1124 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 1124 | 1124 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | 0.00 | 0.00 | +0.00 | ok |
| total defl (in) | -0.72 | -0.72 | -0.00 | ok |
| losses (%) | 8.3 | 8.3 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| delta fps (hogging points) | 0.00% | ok |
| Icr (hogging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.687e+04 | 2.687e+04 | +0.003004 | ok - worst: end, 1.4D |
| Vu sustained (lb) | 2.687e+04 | 2.687e+04 | +0.003004 | ok - worst: end, 1.4D |
| service reaction (lb) | 2.549e+04 | 2.549e+04 | +0.002145 | ok - worst: end, 1.4D |
| Nu (lb) | 5374 | 5374 | +0.0006007 | ok - worst: end, 1.4D |
| A1 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| Cr | 0.5378 | 0.5378 | +1.11e-16 | ok - worst: end, 1.4D |
| phiBn (lb) | 5.349e+04 | 5.349e+04 | +1.455e-11 | ok - worst: end, 1.4D |
| Utilization | -1.991 | -1.991 | +2.225e-07 | ok - worst: end, 1.4D |
| Acr vertical crack (in2) | 1462 | 1462 | -4.18e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 877.2 | 877.2 | -1.515e-08 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.1756 | 0.1756 | +1.963e-08 | ok - worst: end, 1.4D |
| An (in2) | 0.1194 | 0.1194 | +1.335e-08 | ok - worst: end, 1.4D |
| Ash (in2) | 0.08677 | 0.08677 | +9.7e-09 | ok - worst: end, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

| shortening | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| axial (centroid) shortening (in) | 0.2686 | 0.2685 | +7.966e-05 | ok - integration of P(x) between the analysis points |
| flexure at top (in) | -0.06056 | -0.0605 | -6.138e-05 | ok - integration of P(x) between the analysis points |
| flexure at bottom (in) | 0.1346 | 0.1344 | +0.0001364 | ok - integration of P(x) between the analysis points |
| total at top (in) | 0.208 | 0.208 | +1.827e-05 | ok |
| total at bottom (in) | 0.4032 | 0.403 | +0.0002161 | ok - integration of P(x) between the analysis points |
| axial (centroid) shortening (in) (Eriksson P) | 0.2685 | 0.2685 | +0 | ok - same formulas, Eriksson's prestress |
| flexure at top (in) (Eriksson P) | -0.0605 | -0.0605 | +1.255e-11 | ok - same formulas, Eriksson's prestress |
| flexure at bottom (in) (Eriksson P) | 0.1344 | 0.1344 | -2.789e-11 | ok - same formulas, Eriksson's prestress |
| total at top (in) (Eriksson P) | 0.208 | 0.208 | +1.255e-11 | ok - same formulas, Eriksson's prestress |
| total at bottom (in) (Eriksson P) | 0.403 | 0.403 | -2.789e-11 | ok - same formulas, Eriksson's prestress |

## DT 60ft cantilever pattern

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 769.3 | 769.3 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | +0.0 | ok |
| Mu/phiMn | 0.870 | 0.870 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 60.1 | 60.1 | +0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 16.4 | 16.4 | +0.0 | ok |
| ft any fibre (psi) | 352 | 352 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 1538 | 1538 | +0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 1491 | 1491 | +0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -0.18 | -0.18 | -0.00 | ok |
| total defl (in) | -0.46 | -0.46 | +0.00 | ok |
| losses (%) | 9.8 | 9.8 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| delta fps (hogging points) | 0.00% | ok |
| Icr (hogging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 1.941e+04 | 1.941e+04 | +0.002311 | ok - worst: start, 1.2D + 1.6L + 0.5R (live on overhangs) |
| Vu sustained (lb) | 2.294e+04 | 2.294e+04 | +0.002697 | ok - worst: start, 1.4D |
| service reaction (lb) | 1.623e+04 | 1.623e+04 | +0.001926 | ok - worst: start, 1.2D + 1.6L + 0.5R (live on overhangs) |
| Nu (lb) | 4587 | 4587 | +0.0005395 | ok - worst: start, 1.4D |
| A1 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| Cr | 0.6396 | 0.6396 | -1.144e-08 | ok - worst: end, 1.2D + 1.6L + 0.5R (live on span) |
| phiBn (lb) | 6.361e+04 | 6.361e+04 | -0.001138 | ok - worst: end, 1.2D + 1.6L + 0.5R (live on span) |
| Utilization | -2.733 | -2.733 | +3.229e-07 | ok - worst: start, 1.2D + 1.6L + 0.5R (live on overhangs) |
| Acr vertical crack (in2) | 1462 | 1462 | -4.18e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 877.2 | 877.2 | -1.515e-08 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.1269 | 0.1269 | +1.51e-08 | ok - worst: start, 1.2D + 1.6L + 0.5R (live on overhangs) |
| An (in2) | 0.08738 | 0.08738 | +1.028e-08 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Ash (in2) | 0.06302 | 0.06302 | +7.465e-09 | ok - worst: start, 1.2D + 1.6L + 0.5R (live on overhangs) |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

| shortening | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| axial (centroid) shortening (in) | 0.261 | 0.2609 | +5.252e-05 | ok - integration of P(x) between the analysis points |
| flexure at top (in) | -0.06778 | -0.06775 | -2.437e-05 | ok - integration of P(x) between the analysis points |
| flexure at bottom (in) | 0.1506 | 0.1506 | +5.415e-05 | ok - integration of P(x) between the analysis points |
| total at top (in) | 0.1932 | 0.1932 | +2.816e-05 | ok - integration of P(x) between the analysis points |
| total at bottom (in) | 0.4116 | 0.4115 | +0.0001067 | ok - integration of P(x) between the analysis points |
| axial (centroid) shortening (in) (Eriksson P) | 0.2609 | 0.2609 | +0 | ok - same formulas, Eriksson's prestress |
| flexure at top (in) (Eriksson P) | -0.06775 | -0.06775 | +4.778e-08 | ok - same formulas, Eriksson's prestress |
| flexure at bottom (in) (Eriksson P) | 0.1506 | 0.1506 | -1.062e-07 | ok - same formulas, Eriksson's prestress |
| total at top (in) (Eriksson P) | 0.1932 | 0.1932 | +4.778e-08 | ok - same formulas, Eriksson's prestress |
| total at bottom (in) (Eriksson P) | 0.4115 | 0.4115 | -1.062e-07 | ok - same formulas, Eriksson's prestress |

## DT 60ft cantilever topping fc8000 tip62

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 496.6 | 496.6 | +0.0 | ok |
| phiMn (kip-ft) | -287.0 | -287.0 | -0.0 | ok |
| Mu/phiMn | 2.596 | 2.596 | -0.000 | ok |
| fps (ksi) | 129.3 | 129.3 | -0.0 | ok |
| Vu (kip) | 101.3 | 101.3 | +0.0 | ok |
| Vs req'd (kip) | 36.3 | 36.3 | +0.0 | ok |
| vuh (psi) | 15.7 | 15.7 | +0.0 | ok |
| ft any fibre (psi) | 485 | 485 | -0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 2816 | 2816 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 2770 | 2770 | +0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -0.16 | -0.16 | -0.00 | ok |
| total defl (in) | -1.29 | -1.29 | -0.00 | ok |
| losses (%) | 14.1 | 14.1 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (hogging points) | 0.00% | ok |
| Icr (hogging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.01% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.01% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## DT 60ft cantilever topping5 fc3000 tip80

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 541.2 | 541.2 | +0.0 | ok |
| phiMn (kip-ft) | -286.5 | -286.5 | -0.0 | ok |
| Mu/phiMn | 3.344 | 3.344 | -0.000 | ok |
| fps (ksi) | 126.3 | 126.3 | -0.0 | ok |
| Vu (kip) | 129.8 | 129.8 | -0.0 | ok |
| Vs req'd (kip) | 65.6 | 65.6 | -0.0 | ok |
| vuh (psi) | 20.3 | 20.3 | -0.0 | ok |
| ft any fibre (psi) | 471 | 471 | -0 | ok |
| ft Class U limit (psi) | 411 | 411 | +0 | ok |
| ft Class T limit (psi) | 657 | 657 | +0 | ok |
| fc total (psi) | 3123 | 3123 | +0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 3080 | 3080 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -0.15 | -0.15 | +0.00 | ok |
| total defl (in) | -1.30 | -1.30 | +0.00 | ok |
| losses (%) | 13.4 | 13.4 | +0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (hogging points) | 0.00% | ok |
| Icr (hogging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.01% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.03% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## DT 60ft cantilever

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 756.8 | 756.8 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | +0.0 | ok |
| Mu/phiMn | 0.856 | 0.856 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 59.6 | 59.6 | +0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 16.2 | 16.2 | +0.0 | ok |
| ft any fibre (psi) | 329 | 329 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 1538 | 1538 | +0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 1491 | 1491 | +0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -0.17 | -0.17 | -0.00 | ok |
| total defl (in) | -0.45 | -0.45 | +0.00 | ok |
| losses (%) | 9.8 | 9.8 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| delta fps (hogging points) | 0.00% | ok |
| Icr (hogging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.294e+04 | 2.294e+04 | +0.002697 | ok - worst: start, 1.4D |
| Vu sustained (lb) | 2.294e+04 | 2.294e+04 | +0.002697 | ok - worst: start, 1.4D |
| service reaction (lb) | 1.638e+04 | 1.638e+04 | +0.001927 | ok - worst: start, 1.4D |
| Nu (lb) | 4587 | 4587 | +0.0005395 | ok - worst: start, 1.4D |
| A1 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| Cr | 0.6643 | 0.6643 | -1.087e-08 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 6.607e+04 | 6.607e+04 | -0.001081 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Utilization | -2.332 | -2.332 | +2.742e-07 | ok - worst: start, 1.4D |
| Acr vertical crack (in2) | 1462 | 1462 | -4.18e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 877.2 | 877.2 | -1.515e-08 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.1499 | 0.1499 | +1.763e-08 | ok - worst: start, 1.4D |
| An (in2) | 0.08738 | 0.08738 | +1.028e-08 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Ash (in2) | 0.07408 | 0.07408 | +8.711e-09 | ok - worst: start, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

| shortening | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| axial (centroid) shortening (in) | 0.261 | 0.2609 | +5.252e-05 | ok - integration of P(x) between the analysis points |
| flexure at top (in) | -0.06778 | -0.06775 | -2.437e-05 | ok - integration of P(x) between the analysis points |
| flexure at bottom (in) | 0.1506 | 0.1506 | +5.415e-05 | ok - integration of P(x) between the analysis points |
| total at top (in) | 0.1932 | 0.1932 | +2.816e-05 | ok - integration of P(x) between the analysis points |
| total at bottom (in) | 0.4116 | 0.4115 | +0.0001067 | ok - integration of P(x) between the analysis points |
| axial (centroid) shortening (in) (Eriksson P) | 0.2609 | 0.2609 | +0 | ok - same formulas, Eriksson's prestress |
| flexure at top (in) (Eriksson P) | -0.06775 | -0.06775 | +4.778e-08 | ok - same formulas, Eriksson's prestress |
| flexure at bottom (in) (Eriksson P) | 0.1506 | 0.1506 | -1.062e-07 | ok - same formulas, Eriksson's prestress |
| total at top (in) (Eriksson P) | 0.1932 | 0.1932 | +4.778e-08 | ok - same formulas, Eriksson's prestress |
| total at bottom (in) (Eriksson P) | 0.4115 | 0.4115 | -1.062e-07 | ok - same formulas, Eriksson's prestress |

## DT 60ft class C boundary point load

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 959.7 | 959.7 | -0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | +0.0 | ok |
| Mu/phiMn | 1.086 | 1.086 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 62.3 | 62.3 | -0.0 | ok |
| Vs req'd (kip) | 0.5 | 0.5 | -0.0 | ok |
| vuh (psi) | 17.0 | 17.0 | -0.0 | ok |
| ft any fibre (psi) | 887 | 887 | -0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 885 | 885 | +0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 885 | 885 | +0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -1.74 | -1.74 | +0.00 | ok |
| total defl (in) | -2.52 | -2.52 | +0.00 | ok |
| losses (%) | 7.1 | 7.1 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.01% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 1 | KNOWN |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.01% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## DT 60ft creep

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1109.2 | 1109.3 | -0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | +0.0 | ok |
| Mu/phiMn | 1.255 | 1.255 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 73.9 | 73.9 | +0.0 | ok |
| Vs req'd (kip) | 9.6 | 9.6 | +0.0 | ok |
| vuh (psi) | 20.1 | 20.1 | -0.0 | ok |
| ft any fibre (psi) | 945 | 945 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 986 | 986 | +0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 986 | 986 | +0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -2.62 | -2.62 | -0.00 | ok |
| total defl (in) | -2.17 | -2.17 | -0.00 | ok |
| losses (%) | 13.3 | 13.3 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## DT 60ft dry 35 10 days

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1057.0 | 1057.0 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | +0.0 | ok |
| Mu/phiMn | 1.196 | 1.196 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 70.5 | 70.5 | +0.0 | ok |
| Vs req'd (kip) | 5.5 | 5.5 | +0.0 | ok |
| vuh (psi) | 19.2 | 19.2 | +0.0 | ok |
| ft any fibre (psi) | 1138 | 1138 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 874 | 874 | +0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 848 | 848 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -3.25 | -3.25 | -0.00 | ok |
| total defl (in) | -4.02 | -4.02 | -0.00 | ok |
| losses (%) | 10.9 | 10.9 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| shortening | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| axial (centroid) shortening (in) | 0.2047 | 0.2047 | +4.399e-05 | ok - integration of P(x) between the analysis points |
| flexure at top (in) | -0.04022 | -0.04019 | -3.02e-05 | ok - integration of P(x) between the analysis points |
| flexure at bottom (in) | 0.08939 | 0.08932 | +6.712e-05 | ok - integration of P(x) between the analysis points |
| total at top (in) | 0.1645 | 0.1645 | +1.379e-05 | ok |
| total at bottom (in) | 0.2941 | 0.294 | +0.0001111 | ok - integration of P(x) between the analysis points |
| axial (centroid) shortening (in) (Eriksson P) | 0.2047 | 0.2047 | +8.327e-17 | ok - same formulas, Eriksson's prestress |
| flexure at top (in) (Eriksson P) | -0.04019 | -0.04019 | +1.966e-12 | ok - same formulas, Eriksson's prestress |
| flexure at bottom (in) (Eriksson P) | 0.08932 | 0.08932 | -4.369e-12 | ok - same formulas, Eriksson's prestress |
| total at top (in) (Eriksson P) | 0.1645 | 0.1645 | +1.966e-12 | ok - same formulas, Eriksson's prestress |
| total at bottom (in) (Eriksson P) | 0.294 | 0.294 | -4.369e-12 | ok - same formulas, Eriksson's prestress |

## DT 60ft harped 1pt

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1057.0 | 1057.0 | +0.0 | ok |
| phiMn (kip-ft) | 955.3 | 955.3 | -0.0 | ok |
| Mu/phiMn | 1.105 | 1.105 | +0.000 | ok |
| fps (ksi) | 269.6 | 269.6 | -0.0 | ok |
| Vu (kip) | 70.5 | 70.5 | +0.0 | ok |
| Vs req'd (kip) | 4.9 | 4.9 | +0.0 | ok |
| vuh (psi) | 19.2 | 19.2 | +0.0 | ok |
| ft any fibre (psi) | 879 | 879 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 904 | 904 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 904 | 904 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -1.73 | -1.73 | -0.00 | ok |
| total defl (in) | -2.27 | -2.27 | -0.00 | ok |
| losses (%) | 7.7 | 7.7 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.711e+04 | 2.711e+04 | +0.003211 | ok - worst: start, 1.4D |
| Vu sustained (lb) | 2.711e+04 | 2.711e+04 | +0.003211 | ok - worst: start, 1.4D |
| service reaction (lb) | 1.936e+04 | 1.936e+04 | +0.002293 | ok - worst: start, 1.4D |
| Nu (lb) | 4647 | 4647 | +0.0005504 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| A1 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| Cr | 0.6643 | 0.6643 | -1.114e-08 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 6.607e+04 | 6.607e+04 | -0.001108 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Utilization | -1.973 | -1.973 | +2.337e-07 | ok - worst: start, 1.4D |
| Acr vertical crack (in2) | 1462 | 1462 | -4.18e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 877.2 | 877.2 | -1.515e-08 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.1772 | 0.1772 | +2.099e-08 | ok - worst: start, 1.4D |
| An (in2) | 0.1033 | 0.1033 | +1.223e-08 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Ash (in2) | 0.08754 | 0.08754 | +1.037e-08 | ok - worst: start, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

| shortening | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| axial (centroid) shortening (in) | 0.2628 | 0.2627 | +4.435e-05 | ok - integration of P(x) between the analysis points |
| flexure at top (in) | -0.04854 | -0.04852 | -2.725e-05 | ok - integration of P(x) between the analysis points |
| flexure at bottom (in) | 0.1079 | 0.1078 | +6.056e-05 | ok - integration of P(x) between the analysis points |
| total at top (in) | 0.2142 | 0.2142 | +1.71e-05 | ok |
| total at bottom (in) | 0.3706 | 0.3705 | +0.0001049 | ok - integration of P(x) between the analysis points |
| axial (centroid) shortening (in) (Eriksson P) | 0.2627 | 0.2627 | +0 | ok - same formulas, Eriksson's prestress |
| flexure at top (in) (Eriksson P) | -0.04852 | -0.04852 | +1.957e-12 | ok - same formulas, Eriksson's prestress |
| flexure at bottom (in) (Eriksson P) | 0.1078 | 0.1078 | -4.349e-12 | ok - same formulas, Eriksson's prestress |
| total at top (in) (Eriksson P) | 0.2142 | 0.2142 | +1.957e-12 | ok - same formulas, Eriksson's prestress |
| total at bottom (in) (Eriksson P) | 0.3705 | 0.3705 | -4.349e-12 | ok - same formulas, Eriksson's prestress |

## DT 60ft mesh Av provided

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1057.0 | 1057.0 | +0.0 | ok |
| phiMn (kip-ft) | 916.4 | 916.4 | +0.0 | ok |
| Mu/phiMn | 1.153 | 1.153 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 70.5 | 70.5 | +0.0 | ok |
| Vs req'd (kip) | 4.9 | 4.9 | +0.0 | ok |
| vuh (psi) | 19.2 | 19.2 | +0.0 | ok |
| ft any fibre (psi) | 1064 | 1064 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 881 | 881 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 881 | 881 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -2.59 | -2.59 | -0.00 | ok |
| total defl (in) | -3.36 | -3.36 | -0.00 | ok |
| losses (%) | 7.0 | 7.0 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## DT 60ft mesh Av

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1057.0 | 1057.0 | +0.0 | ok |
| phiMn (kip-ft) | 916.4 | 916.4 | +0.0 | ok |
| Mu/phiMn | 1.153 | 1.153 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 70.5 | 70.5 | +0.0 | ok |
| Vs req'd (kip) | 4.9 | 4.9 | +0.0 | ok |
| vuh (psi) | 19.2 | 19.2 | +0.0 | ok |
| ft any fibre (psi) | 1064 | 1064 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 881 | 881 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 881 | 881 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -2.59 | -2.59 | -0.00 | ok |
| total defl (in) | -3.36 | -3.36 | -0.00 | ok |
| losses (%) | 7.0 | 7.0 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## DT 60ft rebar creep h70

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1109.2 | 1109.3 | -0.0 | ok |
| phiMn (kip-ft) | 1051.5 | 1051.5 | +0.0 | ok |
| Mu/phiMn | 1.055 | 1.055 | -0.000 | ok |
| fps (ksi) | 269.4 | 269.4 | -0.0 | ok |
| Vu (kip) | 73.9 | 73.9 | +0.0 | ok |
| Vs req'd (kip) | 9.6 | 9.6 | +0.0 | ok |
| vuh (psi) | 20.1 | 20.1 | -0.0 | ok |
| ft any fibre (psi) | 851 | 851 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 994 | 994 | +0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 994 | 994 | +0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -1.46 | -1.46 | -0.00 | ok |
| total defl (in) | -1.06 | -1.06 | -0.00 | ok |
| losses (%) | 9.8 | 9.8 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## DT 60ft rebar creep

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1109.2 | 1109.3 | -0.0 | ok |
| phiMn (kip-ft) | 1051.4 | 1051.4 | +0.0 | ok |
| Mu/phiMn | 1.055 | 1.055 | -0.000 | ok |
| fps (ksi) | 269.4 | 269.4 | -0.0 | ok |
| Vu (kip) | 73.9 | 73.9 | +0.0 | ok |
| Vs req'd (kip) | 9.6 | 9.6 | +0.0 | ok |
| vuh (psi) | 20.1 | 20.1 | -0.0 | ok |
| ft any fibre (psi) | 908 | 908 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 949 | 949 | +0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 949 | 949 | +0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -1.65 | -1.65 | -0.00 | ok |
| total defl (in) | -1.24 | -1.24 | -0.00 | ok |
| losses (%) | 13.1 | 13.1 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## DT 60ft rebar h40

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1057.0 | 1057.0 | +0.0 | ok |
| phiMn (kip-ft) | 1051.5 | 1051.4 | +0.0 | ok |
| Mu/phiMn | 1.005 | 1.005 | -0.000 | ok |
| fps (ksi) | 269.4 | 269.4 | -0.0 | ok |
| Vu (kip) | 70.5 | 70.5 | +0.0 | ok |
| Vs req'd (kip) | 4.9 | 4.9 | +0.0 | ok |
| vuh (psi) | 19.2 | 19.2 | +0.0 | ok |
| ft any fibre (psi) | 1085 | 1085 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 868 | 868 | +0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 824 | 824 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -1.81 | -1.81 | -0.00 | ok |
| total defl (in) | -2.58 | -2.58 | -0.00 | ok |
| losses (%) | 10.3 | 10.3 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## DT 60ft rebar

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1057.0 | 1057.0 | +0.0 | ok |
| phiMn (kip-ft) | 1051.5 | 1051.5 | +0.0 | ok |
| Mu/phiMn | 1.005 | 1.005 | -0.000 | ok |
| fps (ksi) | 269.4 | 269.4 | -0.0 | ok |
| Vu (kip) | 70.5 | 70.5 | +0.0 | ok |
| Vs req'd (kip) | 4.9 | 4.9 | +0.0 | ok |
| vuh (psi) | 19.2 | 19.2 | +0.0 | ok |
| ft any fibre (psi) | 1028 | 1028 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 861 | 861 | +0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 851 | 851 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -1.60 | -1.60 | -0.00 | ok |
| total defl (in) | -2.37 | -2.37 | -0.00 | ok |
| losses (%) | 7.0 | 7.0 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.711e+04 | 2.711e+04 | +0.003211 | ok - worst: start, 1.4D |
| Vu sustained (lb) | 2.711e+04 | 2.711e+04 | +0.003211 | ok - worst: start, 1.4D |
| service reaction (lb) | 1.936e+04 | 1.936e+04 | +0.002293 | ok - worst: start, 1.4D |
| Nu (lb) | 4647 | 4647 | +0.0005504 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| A1 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| Cr | 0.6643 | 0.6643 | -1.114e-08 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 6.607e+04 | 6.607e+04 | -0.001108 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Utilization | -1.973 | -1.973 | +2.337e-07 | ok - worst: start, 1.4D |
| Acr vertical crack (in2) | 1462 | 1462 | -4.18e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 877.2 | 877.2 | -1.515e-08 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.1772 | 0.1772 | +2.099e-08 | ok - worst: start, 1.4D |
| An (in2) | 0.1033 | 0.1033 | +1.223e-08 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Ash (in2) | 0.08754 | 0.08754 | +1.037e-08 | ok - worst: start, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

| shortening | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| axial (centroid) shortening (in) | 0.2621 | 0.262 | +4.719e-05 | ok - integration of P(x) between the analysis points |
| flexure at top (in) | -0.0375 | -0.03747 | -2.912e-05 | ok - integration of P(x) between the analysis points |
| flexure at bottom (in) | 0.08334 | 0.08327 | +6.472e-05 | ok - integration of P(x) between the analysis points |
| total at top (in) | 0.2246 | 0.2246 | +1.807e-05 | ok |
| total at bottom (in) | 0.3454 | 0.3453 | +0.0001119 | ok - integration of P(x) between the analysis points |
| axial (centroid) shortening (in) (Eriksson P) | 0.262 | 0.262 | -5.551e-17 | ok - same formulas, Eriksson's prestress |
| flexure at top (in) (Eriksson P) | -0.03747 | -0.03747 | +1.901e-12 | ok - same formulas, Eriksson's prestress |
| flexure at bottom (in) (Eriksson P) | 0.08327 | 0.08327 | -4.225e-12 | ok - same formulas, Eriksson's prestress |
| total at top (in) (Eriksson P) | 0.2246 | 0.2246 | +1.901e-12 | ok - same formulas, Eriksson's prestress |
| total at bottom (in) (Eriksson P) | 0.3453 | 0.3453 | -4.225e-12 | ok - same formulas, Eriksson's prestress |

## DT 60ft stem mesh s4

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1057.0 | 1057.0 | +0.0 | ok |
| phiMn (kip-ft) | 916.4 | 916.4 | +0.0 | ok |
| Mu/phiMn | 1.153 | 1.153 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 70.5 | 70.5 | +0.0 | ok |
| Vs req'd (kip) | 4.9 | 4.9 | +0.0 | ok |
| vuh (psi) | 19.2 | 19.2 | +0.0 | ok |
| ft any fibre (psi) | 1064 | 1064 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 881 | 881 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 881 | 881 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -2.59 | -2.59 | -0.00 | ok |
| total defl (in) | -3.36 | -3.36 | -0.00 | ok |
| losses (%) | 7.0 | 7.0 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## DT 60ft stem mesh s5

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1057.0 | 1057.0 | +0.0 | ok |
| phiMn (kip-ft) | 916.4 | 916.4 | +0.0 | ok |
| Mu/phiMn | 1.153 | 1.153 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 70.5 | 70.5 | +0.0 | ok |
| Vs req'd (kip) | 4.9 | 4.9 | +0.0 | ok |
| vuh (psi) | 19.2 | 19.2 | +0.0 | ok |
| ft any fibre (psi) | 1064 | 1064 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 881 | 881 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 881 | 881 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -2.59 | -2.59 | -0.00 | ok |
| total defl (in) | -3.36 | -3.36 | -0.00 | ok |
| losses (%) | 7.0 | 7.0 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## DT 60ft stem mesh s6

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1057.0 | 1057.0 | +0.0 | ok |
| phiMn (kip-ft) | 916.4 | 916.4 | +0.0 | ok |
| Mu/phiMn | 1.153 | 1.153 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 70.5 | 70.5 | +0.0 | ok |
| Vs req'd (kip) | 4.9 | 4.9 | +0.0 | ok |
| vuh (psi) | 19.2 | 19.2 | +0.0 | ok |
| ft any fibre (psi) | 1064 | 1064 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 881 | 881 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 881 | 881 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -2.59 | -2.59 | -0.00 | ok |
| total defl (in) | -3.36 | -3.36 | -0.00 | ok |
| losses (%) | 7.0 | 7.0 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## DT 60ft stem mesh s8

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1057.0 | 1057.0 | +0.0 | ok |
| phiMn (kip-ft) | 916.4 | 916.4 | +0.0 | ok |
| Mu/phiMn | 1.153 | 1.153 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 70.5 | 70.5 | +0.0 | ok |
| Vs req'd (kip) | 4.9 | 4.9 | +0.0 | ok |
| vuh (psi) | 19.2 | 19.2 | +0.0 | ok |
| ft any fibre (psi) | 1064 | 1064 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 881 | 881 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 881 | 881 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -2.59 | -2.59 | -0.00 | ok |
| total defl (in) | -3.36 | -3.36 | -0.00 | ok |
| losses (%) | 7.0 | 7.0 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## DT 60ft stirrups Av required

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1057.0 | 1057.0 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | +0.0 | ok |
| Mu/phiMn | 1.196 | 1.196 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 70.5 | 70.5 | +0.0 | ok |
| Vs req'd (kip) | 4.9 | 4.9 | +0.0 | ok |
| vuh (psi) | 19.2 | 19.2 | +0.0 | ok |
| ft any fibre (psi) | 1068 | 1068 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 885 | 885 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 885 | 885 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -2.84 | -2.84 | -0.00 | ok |
| total defl (in) | -3.62 | -3.62 | -0.00 | ok |
| losses (%) | 7.1 | 7.1 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.01% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## DT 60ft stirrups

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1057.0 | 1057.0 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | +0.0 | ok |
| Mu/phiMn | 1.196 | 1.196 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 70.5 | 70.5 | +0.0 | ok |
| Vs req'd (kip) | 4.9 | 4.9 | +0.0 | ok |
| vuh (psi) | 19.2 | 19.2 | +0.0 | ok |
| ft any fibre (psi) | 1068 | 1068 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 885 | 885 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 885 | 885 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -2.84 | -2.84 | -0.00 | ok |
| total defl (in) | -3.62 | -3.62 | -0.00 | ok |
| losses (%) | 7.1 | 7.1 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.01% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.711e+04 | 2.711e+04 | +0.003211 | ok - worst: start, 1.4D |
| Vu sustained (lb) | 2.711e+04 | 2.711e+04 | +0.003211 | ok - worst: start, 1.4D |
| service reaction (lb) | 1.936e+04 | 1.936e+04 | +0.002293 | ok - worst: start, 1.4D |
| Nu (lb) | 4647 | 4647 | +0.0005504 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| A1 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| Cr | 0.6643 | 0.6643 | -1.114e-08 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 6.607e+04 | 6.607e+04 | -0.001108 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Utilization | -1.973 | -1.973 | +2.337e-07 | ok - worst: start, 1.4D |
| Acr vertical crack (in2) | 1462 | 1462 | -4.18e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 877.2 | 877.2 | -1.515e-08 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.1772 | 0.1772 | +2.099e-08 | ok - worst: start, 1.4D |
| An (in2) | 0.1033 | 0.1033 | +1.223e-08 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Ash (in2) | 0.08754 | 0.08754 | +1.037e-08 | ok - worst: start, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

| shortening | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| axial (centroid) shortening (in) | 0.2632 | 0.2632 | +4.726e-05 | ok - integration of P(x) between the analysis points |
| flexure at top (in) | -0.03998 | -0.03995 | -2.978e-05 | ok - integration of P(x) between the analysis points |
| flexure at bottom (in) | 0.08885 | 0.08879 | +6.619e-05 | ok - integration of P(x) between the analysis points |
| total at top (in) | 0.2233 | 0.2232 | +1.748e-05 | ok |
| total at bottom (in) | 0.3521 | 0.352 | +0.0001135 | ok - integration of P(x) between the analysis points |
| axial (centroid) shortening (in) (Eriksson P) | 0.2632 | 0.2632 | +5.551e-17 | ok - same formulas, Eriksson's prestress |
| flexure at top (in) (Eriksson P) | -0.03995 | -0.03995 | +1.966e-12 | ok - same formulas, Eriksson's prestress |
| flexure at bottom (in) (Eriksson P) | 0.08879 | 0.08879 | -4.37e-12 | ok - same formulas, Eriksson's prestress |
| total at top (in) (Eriksson P) | 0.2232 | 0.2232 | +1.966e-12 | ok - same formulas, Eriksson's prestress |
| total at bottom (in) (Eriksson P) | 0.352 | 0.352 | -4.37e-12 | ok - same formulas, Eriksson's prestress |

## DT 60ft

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1057.0 | 1057.0 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | +0.0 | ok |
| Mu/phiMn | 1.196 | 1.196 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 70.5 | 70.5 | +0.0 | ok |
| Vs req'd (kip) | 4.9 | 4.9 | +0.0 | ok |
| vuh (psi) | 19.2 | 19.2 | +0.0 | ok |
| ft any fibre (psi) | 1068 | 1068 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 885 | 885 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 885 | 885 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -2.84 | -2.84 | -0.00 | ok |
| total defl (in) | -3.62 | -3.62 | -0.00 | ok |
| losses (%) | 7.1 | 7.1 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.01% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.711e+04 | 2.711e+04 | +0.003211 | ok - worst: start, 1.4D |
| Vu sustained (lb) | 2.711e+04 | 2.711e+04 | +0.003211 | ok - worst: start, 1.4D |
| service reaction (lb) | 1.936e+04 | 1.936e+04 | +0.002293 | ok - worst: start, 1.4D |
| Nu (lb) | 4647 | 4647 | +0.0005504 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| A1 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| Cr | 0.6643 | 0.6643 | -1.114e-08 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 6.607e+04 | 6.607e+04 | -0.001108 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Utilization | -1.973 | -1.973 | +2.337e-07 | ok - worst: start, 1.4D |
| Acr vertical crack (in2) | 1462 | 1462 | -4.18e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 877.2 | 877.2 | -1.515e-08 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.1772 | 0.1772 | +2.099e-08 | ok - worst: start, 1.4D |
| An (in2) | 0.1033 | 0.1033 | +1.223e-08 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Ash (in2) | 0.08754 | 0.08754 | +1.037e-08 | ok - worst: start, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

| shortening | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| axial (centroid) shortening (in) | 0.2632 | 0.2632 | +4.726e-05 | ok - integration of P(x) between the analysis points |
| flexure at top (in) | -0.03998 | -0.03995 | -2.978e-05 | ok - integration of P(x) between the analysis points |
| flexure at bottom (in) | 0.08885 | 0.08879 | +6.619e-05 | ok - integration of P(x) between the analysis points |
| total at top (in) | 0.2233 | 0.2232 | +1.748e-05 | ok |
| total at bottom (in) | 0.3521 | 0.352 | +0.0001135 | ok - integration of P(x) between the analysis points |
| axial (centroid) shortening (in) (Eriksson P) | 0.2632 | 0.2632 | +5.551e-17 | ok - same formulas, Eriksson's prestress |
| flexure at top (in) (Eriksson P) | -0.03995 | -0.03995 | +1.966e-12 | ok - same formulas, Eriksson's prestress |
| flexure at bottom (in) (Eriksson P) | 0.08879 | 0.08879 | -4.37e-12 | ok - same formulas, Eriksson's prestress |
| total at top (in) (Eriksson P) | 0.2232 | 0.2232 | +1.966e-12 | ok - same formulas, Eriksson's prestress |
| total at bottom (in) (Eriksson P) | 0.352 | 0.352 | -4.37e-12 | ok - same formulas, Eriksson's prestress |

## DT 62ft 16 strands

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1051.8 | 1051.8 | +0.0 | ok |
| phiMn (kip-ft) | 1251.4 | 1251.4 | +0.0 | ok |
| Mu/phiMn | 0.841 | 0.841 | +0.000 | ok |
| fps (ksi) | 269.1 | 269.1 | -0.0 | ok |
| Vu (kip) | 67.9 | 67.9 | +0.0 | ok |
| Vs req'd (kip) | 1.5 | 1.5 | +0.0 | ok |
| vuh (psi) | 18.5 | 18.5 | +0.0 | ok |
| ft any fibre (psi) | 575 | 575 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 1608 | 1608 | -0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 1608 | 1608 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -0.36 | -0.36 | -0.00 | ok |
| total defl (in) | -0.67 | -0.67 | -0.00 | ok |
| losses (%) | 10.2 | 10.2 | -0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.801e+04 | 2.801e+04 | +0.003396 | ok - worst: start, 1.4D |
| Vu sustained (lb) | 2.401e+04 | 2.401e+04 | +0.002911 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| service reaction (lb) | 2.001e+04 | 2.001e+04 | +0.002426 | ok - worst: start, 1.4D |
| Nu (lb) | 4802 | 4802 | +0.0005822 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| A1 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| Cr | 0.6448 | 0.6448 | -9.555e-09 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 6.412e+04 | 6.412e+04 | -0.0009503 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Utilization | -1.909 | -1.909 | +2.315e-07 | ok - worst: start, 1.4D |
| Acr vertical crack (in2) | 1462 | 1462 | -4.18e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 877.2 | 877.2 | -1.515e-08 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.1831 | 0.1831 | +2.22e-08 | ok - worst: start, 1.4D |
| An (in2) | 0.1067 | 0.1067 | +1.294e-08 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Ash (in2) | 0.09046 | 0.09046 | +1.097e-08 | ok - worst: start, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

| shortening | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| axial (centroid) shortening (in) | 0.3581 | 0.3581 | +3.678e-05 | ok - integration of P(x) between the analysis points |
| flexure at top (in) | -0.07495 | -0.07493 | -1.812e-05 | ok - integration of P(x) between the analysis points |
| flexure at bottom (in) | 0.1666 | 0.1665 | +4.027e-05 | ok - integration of P(x) between the analysis points |
| total at top (in) | 0.2832 | 0.2831 | +1.866e-05 | ok |
| total at bottom (in) | 0.5247 | 0.5246 | +7.705e-05 | ok - integration of P(x) between the analysis points |
| axial (centroid) shortening (in) (Eriksson P) | 0.3581 | 0.3581 | +0 | ok - same formulas, Eriksson's prestress |
| flexure at top (in) (Eriksson P) | -0.07493 | -0.07493 | +3.118e-12 | ok - same formulas, Eriksson's prestress |
| flexure at bottom (in) (Eriksson P) | 0.1665 | 0.1665 | -6.93e-12 | ok - same formulas, Eriksson's prestress |
| total at top (in) (Eriksson P) | 0.2831 | 0.2831 | +3.119e-12 | ok - same formulas, Eriksson's prestress |
| total at bottom (in) (Eriksson P) | 0.5246 | 0.5246 | -6.93e-12 | ok - same formulas, Eriksson's prestress |

## Single tee 50ft

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 639.7 | 639.7 | +0.0 | ok |
| phiMn (kip-ft) | 869.1 | 869.1 | +0.0 | ok |
| Mu/phiMn | 0.736 | 0.736 | -0.000 | ok |
| fps (ksi) | 269.0 | 269.0 | -0.0 | ok |
| Vu (kip) | 51.2 | 51.2 | +0.0 | ok |
| Vs req'd (kip) | 23.7 | 23.7 | +0.0 | ok |
| vuh (psi) | 27.8 | 27.8 | +0.0 | ok |
| ft any fibre (psi) | 206 | 206 | +1 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 2146 | 2140 | +7 (+0.3%) | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 2146 | 2140 | +7 (+0.3%) | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -0.45 | -0.45 | -0.00 | ok |
| total defl (in) | 0.00 | 0.00 | +0.00 | ok |
| losses (%) | 22.6 | 22.6 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 1.235e+04 | 1.235e+04 | +0.00133 | ok - worst: end, 1.4D |
| Vu sustained (lb) | 1.235e+04 | 1.235e+04 | +0.00133 | ok - worst: end, 1.4D |
| service reaction (lb) | 8824 | 8824 | +0.0009501 | ok - worst: end, 1.4D |
| Nu (lb) | 2471 | 2471 | +0.000266 | ok - worst: end, 1.4D |
| A1 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 36 | 36 | +0 | ok - worst: start, 1.4D |
| Cr | 0.7197 | 0.7197 | -1.197e-08 | ok - worst: end, 1.2D + 1.0L + 1.6R |
| phiBn (lb) | 7.157e+04 | 7.157e+04 | -0.00119 | ok - worst: end, 1.2D + 1.0L + 1.6R |
| Utilization | -4.33 | -4.33 | +4.661e-07 | ok - worst: end, 1.4D |
| Acr vertical crack (in2) | 101 | 101 | -2.898e-06 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 60.62 | 60.62 | -7.013e-09 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.08074 | 0.08074 | +8.693e-09 | ok - worst: end, 1.4D |
| An (in2) | 0.05491 | 0.05491 | +5.911e-09 | ok - worst: end, 1.4D |
| Ash (in2) | 0.0399 | 0.0399 | +4.296e-09 | ok - worst: end, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-Hollow Core 2ft

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 52.4 | 52.4 | +0.0 | ok |
| phiMn (kip-ft) | 35.9 | 35.9 | +0.0 | ok |
| Mu/phiMn | 1.463 | 1.463 | +0.000 | ok |
| fps (ksi) | 265.6 | 265.6 | -0.0 | ok |
| Vu (kip) | 7.0 | 7.0 | +0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 91.1 | 91.1 | +0.0 | ok |
| ft any fibre (psi) | 1529 | 1529 | +0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 2038 | 2038 | +0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 1307 | 1307 | +0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -5.54 | -5.54 | -0.00 | ok |
| total defl (in) | -7.05 | -7.05 | -0.00 | ok |
| losses (%) | 6.9 | 6.9 | -0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.01% | ok |
| in-place stresses | 0.04% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.03% | ok |
| Icr (cracked points) | 0.09% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 7358 | 7358 | +0.08431 | ok - worst: start, 1.4D |
| Vu sustained (lb) | 6307 | 6307 | +0.07227 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| service reaction (lb) | 5256 | 5255 | +0.06022 | ok - worst: start, 1.4D |
| Nu (lb) | 1472 | 1472 | +0.01686 | ok - worst: start, 1.4D |
| A1 (in2) | 573 | 573 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 573 | 573 | +0 | ok - worst: start, 1.4D |
| Cr | 0.756 | 0.756 | -1.329e-06 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 1.436e+06 | 1.436e+06 | -2.525 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Utilization | -138.8 | -138.8 | +0.001591 | ok - worst: start, 1.4D |
| Acr vertical crack (in2) | 240 | 240 | -2.4e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 504 | 504 | -5.548e-11 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.04809 | 0.04809 | +5.51e-07 | ok - worst: start, 1.4D |
| An (in2) | 0.0327 | 0.0327 | +3.747e-07 | ok - worst: start, 1.4D |
| Ash (in2) | 0.02376 | 0.02376 | +2.723e-07 | ok - worst: start, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 6000 | 6000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-Hollow Core Slab

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 24.8 | 24.8 | +0.0 | ok |
| phiMn (kip-ft) | 27.8 | 27.8 | +0.0 | ok |
| Mu/phiMn | 0.892 | 0.892 | +0.000 | ok |
| fps (ksi) | 267.0 | 267.0 | -0.0 | ok |
| Vu (kip) | 3.3 | 3.3 | +0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 43.0 | 43.0 | +0.0 | ok |
| ft any fibre (psi) | 652 | 652 | +0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 1333 | 1333 | +0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 1150 | 1150 | +0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.37 | -0.37 | -0.00 | ok |
| total defl (in) | -1.76 | -1.76 | -0.00 | ok |
| losses (%) | 5.8 | 5.8 | -0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.05% | ok |
| in-place stresses | 0.04% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.01% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.03% | ok |
| Icr (cracked points) | 0.08% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.187e+04 | 2.187e+04 | +0.3371 | ok - worst: end, 1.4D |
| Vu sustained (lb) | 2.187e+04 | 2.187e+04 | +0.3371 | ok - worst: end, 1.4D |
| service reaction (lb) | 1.562e+04 | 1.562e+04 | +0.2408 | ok - worst: end, 1.4D |
| Nu (lb) | 3749 | 3749 | +0.05779 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| A1 (in2) | 573 | 573 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 573 | 573 | +0 | ok - worst: start, 1.4D |
| Cr | 0.6441 | 0.6441 | -1.269e-06 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 1.223e+06 | 1.223e+06 | -2.411 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Utilization | -46.71 | -46.71 | +0.00072 | ok - worst: end, 1.4D |
| Acr vertical crack (in2) | 960 | 960 | -9.6e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 2016 | 2016 | -2.219e-10 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.1429 | 0.1429 | +2.203e-06 | ok - worst: end, 1.4D |
| An (in2) | 0.0972 | 0.0972 | +1.498e-06 | ok - worst: end, 1.4D |
| Ash (in2) | 0.07063 | 0.07063 | +1.089e-06 | ok - worst: end, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 6000 | 6000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-Hollow Core strands near cores x3

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 43.2 | 43.2 | +0.0 | ok |
| phiMn (kip-ft) | 27.8 | 27.8 | +0.0 | ok |
| Mu/phiMn | 1.556 | 1.556 | +0.000 | ok |
| fps (ksi) | 267.0 | 267.0 | -0.0 | ok |
| Vu (kip) | 5.8 | 5.8 | +0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 75.0 | 75.0 | +0.0 | ok |
| ft any fibre (psi) | 1445 | 1445 | +0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 1836 | 1836 | +0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 1287 | 1287 | +0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -6.60 | -6.60 | -0.00 | ok |
| total defl (in) | -8.38 | -8.38 | -0.00 | ok |
| losses (%) | 5.8 | 5.8 | -0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.05% | ok |
| in-place stresses | 0.03% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.01% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.03% | ok |
| Icr (cracked points) | 0.09% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-Inverted T 36ft heavy

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3020.2 | 3020.2 | -0.0 | ok |
| phiMn (kip-ft) | 4580.1 | 4580.1 | +0.0 | ok |
| Mu/phiMn | 0.658 | 0.658 | -0.000 | ok |
| fps (ksi) | 253.4 | 253.4 | +0.0 | ok |
| Vu (kip) | 335.6 | 335.6 | -0.0 | ok |
| Vs req'd (kip) | 207.0 | 207.0 | -0.0 | ok |
| vuh (psi) | 437.0 | 437.0 | -0.0 | ok |
| ft any fibre (psi) | 263 | 263 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 2243 | 2243 | -0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 1716 | 1716 | -0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.10 | -0.10 | +0.00 | ok |
| total defl (in) | -0.28 | -0.28 | +0.00 | ok |
| losses (%) | 14.5 | 14.5 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Inverted T 50ft harped user points below drape points

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 4342.1 | 4342.1 | +0.0 | ok |
| phiMn (kip-ft) | 4948.5 | 4948.5 | -0.0 | ok |
| Mu/phiMn | 0.874 | 0.874 | +0.000 | ok |
| fps (ksi) | 261.9 | 261.9 | +0.0 | ok |
| Vu (kip) | 347.4 | 347.4 | +0.0 | ok |
| Vs req'd (kip) | 222.7 | 222.7 | +0.0 | ok |
| vuh (psi) | 452.3 | 452.3 | +0.0 | ok |
| ft any fibre (psi) | 1055 | 1055 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 3308 | 3308 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 2574 | 2574 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.46 | -0.46 | -0.00 | ok |
| total defl (in) | -1.84 | -1.84 | -0.00 | ok |
| losses (%) | 10.1 | 10.1 | -0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.01% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.01% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.351e+05 | 2.351e+05 | +0.06652 | ok - worst: end, 1.2D + 0.5W + 1.6R (suction) |
| Vu sustained (lb) | 2.351e+05 | 2.351e+05 | +0.06652 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| service reaction (lb) | 1.959e+05 | 1.959e+05 | +0.05544 | ok - worst: end, 1.4D |
| Nu (lb) | 5.486e+04 | 5.486e+04 | +0.01552 | ok - worst: end, 1.4D |
| A1 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| Cr | 0.6572 | 0.6572 | -5.626e-10 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 6.884e+05 | 6.884e+05 | -0.0005893 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Utilization | -2.396 | -2.396 | +6.779e-07 | ok - worst: end, 1.2D + 0.5W + 1.6R (suction) |
| Acr vertical crack (in2) | 1800 | 1800 | -4e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 840 | 840 | -4.655e-10 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 1.537 | 1.537 | +4.348e-07 | ok - worst: end, 1.2D + 0.5W + 1.6R (suction) |
| An (in2) | 1.219 | 1.219 | +3.449e-07 | ok - worst: end, 1.4D |
| Ash (in2) | 0.7594 | 0.7594 | +2.148e-07 | ok - worst: end, 1.2D + 0.5W + 1.6R (suction) |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 8000 | 8000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-Inverted T 50ft live regain roof

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3941.2 | 3941.3 | -0.0 | ok |
| phiMn (kip-ft) | 4760.9 | 4760.9 | -0.0 | ok |
| Mu/phiMn | 0.828 | 0.828 | -0.000 | ok |
| fps (ksi) | 254.0 | 254.0 | +0.0 | ok |
| Vu (kip) | 315.3 | 315.3 | -0.0 | ok |
| Vs req'd (kip) | 180.0 | 180.0 | -0.0 | ok |
| vuh (psi) | 410.5 | 410.5 | -0.0 | ok |
| ft any fibre (psi) | 962 | 962 | -0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 3198 | 3198 | -0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 2489 | 2489 | -0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.30 | -0.30 | +0.00 | ok |
| total defl (in) | -1.44 | -1.44 | +0.00 | ok |
| losses (%) | 11.2 | 11.2 | +0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 3.153e+05 | 3.153e+05 | -0.006935 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Vu sustained (lb) | 1.576e+05 | 1.577e+05 | -0.00308 | ok - worst: end, 0.9D + 1.0W |
| service reaction (lb) | 2.512e+05 | 2.512e+05 | -0.005399 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Nu (lb) | 3.153e+04 | 3.153e+04 | -0.000616 | ok - worst: end, 0.9D + 1.0W |
| A1 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| Cr | 0.6613 | 0.6613 | -6.718e-10 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 6.928e+05 | 6.928e+05 | -0.0007038 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Utilization | -2.197 | -2.197 | -4.609e-08 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Acr vertical crack (in2) | 1800 | 1800 | -4e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 840 | 840 | -4.655e-10 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 2.061 | 2.061 | -4.532e-08 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| An (in2) | 0.9342 | 0.9342 | -1.825e-08 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Ash (in2) | 0.8809 | 0.8809 | -1.87e-08 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 8000 | 8000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-Inverted T 60ft fc7000

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 5540.4 | 5540.4 | +0.0 | ok |
| phiMn (kip-ft) | 4727.6 | 4727.6 | +0.0 | ok |
| Mu/phiMn | 1.172 | 1.172 | -0.000 | ok |
| fps (ksi) | 253.4 | 253.4 | -0.0 | ok |
| Vu (kip) | 369.4 | 369.4 | +0.0 | ok |
| Vs req'd (kip) | 267.6 | 267.6 | +0.0 | ok |
| vuh (psi) | 480.9 | 480.9 | +0.0 | ok |
| ft any fibre (psi) | 2310 | 2310 | +0 | ok |
| ft Class U limit (psi) | 627 | 627 | +0 | ok |
| ft Class T limit (psi) | 1004 | 1004 | +0 | ok |
| fc total (psi) | 4835 | 4835 | +0 | ok |
| fc total limit (psi) | 4200 | 4200 | +0 | ok |
| fc sustained (psi) | 3950 | 3950 | +0 | ok |
| fc sustained limit (psi) | 3150 | 3150 | +0 | ok |
| live defl (in) | -2.11 | -2.11 | -0.00 | ok |
| total defl (in) | -7.02 | -7.02 | -0.00 | ok |
| losses (%) | 9.5 | 9.5 | -0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Inverted T 60ft nodnc dc10

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 5842.8 | 5842.8 | +0.0 | ok |
| phiMn (kip-ft) | 4727.6 | 4727.6 | +0.0 | ok |
| Mu/phiMn | 1.236 | 1.236 | -0.000 | ok |
| fps (ksi) | 253.4 | 253.4 | -0.0 | ok |
| Vu (kip) | 389.5 | 389.5 | +0.0 | ok |
| Vs req'd (kip) | 294.5 | 294.5 | +0.0 | ok |
| vuh (psi) | 507.2 | 507.2 | +0.0 | ok |
| ft any fibre (psi) | 1790 | 1790 | +0 | ok |
| ft Class U limit (psi) | 627 | 627 | +0 | ok |
| ft Class T limit (psi) | 1004 | 1004 | +0 | ok |
| fc total (psi) | 2961 | 2961 | +0 | ok |
| fc total limit (psi) | 2400 | 2400 | +0 | ok |
| fc sustained (psi) | 2115 | 2115 | +0 | ok |
| fc sustained limit (psi) | 1800 | 1800 | +0 | ok |
| live defl (in) | -2.24 | -2.24 | -0.00 | ok |
| total defl (in) | -4.90 | -4.90 | -0.00 | ok |
| losses (%) | 9.5 | 9.5 | -0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Inverted T 60ft nodnc live25

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 5513.4 | 5513.4 | +0.0 | ok |
| phiMn (kip-ft) | 4717.8 | 4717.8 | +0.0 | ok |
| Mu/phiMn | 1.169 | 1.169 | +0.000 | ok |
| fps (ksi) | 251.8 | 251.8 | +0.0 | ok |
| Vu (kip) | 367.6 | 367.6 | +0.0 | ok |
| Vs req'd (kip) | 265.2 | 265.2 | +0.0 | ok |
| vuh (psi) | 478.6 | 478.6 | +0.0 | ok |
| ft any fibre (psi) | 1254 | 1254 | +0 | ok |
| ft Class U limit (psi) | 627 | 627 | +0 | ok |
| ft Class T limit (psi) | 1004 | 1004 | +0 | ok |
| fc total (psi) | 2326 | 2326 | +0 | ok |
| fc total limit (psi) | 2400 | 2400 | +0 | ok |
| fc sustained (psi) | 1809 | 1809 | -0 | ok |
| fc sustained limit (psi) | 3150 | 3150 | +0 | ok |
| live defl (in) | -2.12 | -2.12 | -0.00 | ok |
| total defl (in) | -1.04 | -1.04 | -0.00 | ok |
| losses (%) | 16.9 | 16.9 | -0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Inverted T D3 64ft harped h80

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 7114.1 | 7114.1 | +0.0 | ok |
| phiMn (kip-ft) | 5009.7 | 5009.7 | +0.0 | ok |
| Mu/phiMn | 1.420 | 1.420 | -0.000 | ok |
| fps (ksi) | 261.8 | 261.8 | -0.0 | ok |
| Vu (kip) | 444.6 | 444.6 | +0.0 | ok |
| Vs req'd (kip) | 352.4 | 352.4 | +0.0 | ok |
| vuh (psi) | 579.0 | 578.9 | +0.0 | ok |
| ft any fibre (psi) | 3438 | 3438 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 6193 | 6193 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 4991 | 4991 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -3.53 | -3.53 | -0.00 | ok |
| total defl (in) | -12.57 | -12.57 | -0.00 | ok |
| losses (%) | 9.3 | 9.3 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.257e+05 | 2.257e+05 | +0.001227 | ok - worst: start, 0.9D + 1.0W (suction) |
| Vu sustained (lb) | 2.257e+05 | 2.257e+05 | +0.001227 | ok - worst: start, 0.9D + 1.0W |
| service reaction (lb) | 2.508e+05 | 2.508e+05 | +0.001363 | ok - worst: start, 1.4D |
| Nu (lb) | 7.023e+04 | 7.023e+04 | +0.0003816 | ok - worst: start, 1.4D |
| A1 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| Cr | 0.6451 | 0.6451 | -6.34e-10 | ok - worst: start, 1.2D + 1.0L + 1.0W + 0.5R |
| phiBn (lb) | 6.758e+05 | 6.758e+05 | -0.0006641 | ok - worst: start, 1.2D + 1.0L + 1.0W + 0.5R |
| Utilization | -1.872 | -1.872 | +1.017e-08 | ok - worst: start, 1.2D + 0.5W + 1.6R (suction) |
| Acr vertical crack (in2) | 1800 | 1800 | -4e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 840 | 840 | -4.655e-10 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 2.295 | 2.295 | +1.247e-08 | ok - worst: start, 1.4D |
| An (in2) | 1.561 | 1.561 | +8.481e-09 | ok - worst: start, 1.4D |
| Ash (in2) | 1.134 | 1.134 | +6.163e-09 | ok - worst: start, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 8000 | 8000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-Inverted T D4 50ft overhang bars pattern

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 2790.0 | 2790.0 | -0.0 | ok |
| phiMn (kip-ft) | 4668.7 | 4668.7 | +0.0 | ok |
| Mu/phiMn | 0.596 | 0.596 | -0.000 | ok |
| fps (ksi) | 253.2 | 253.2 | -0.0 | ok |
| Vu (kip) | 262.2 | 262.2 | -0.0 | ok |
| Vs req'd (kip) | 45.7 | 45.7 | -0.0 | ok |
| vuh (psi) | 316.6 | 316.6 | -0.0 | ok |
| ft any fibre (psi) | 941 | 941 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 2135 | 2135 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 2065 | 2065 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.13 | -0.13 | +0.00 | ok |
| total defl (in) | -0.54 | -0.54 | -0.00 | ok |
| losses (%) | 14.9 | 14.9 | +0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (hogging points) | 0.00% | ok |
| Icr (hogging points) | 0.03% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.01% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.02% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.01% | ok |
| discrete points: final losses | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 3.279e+05 | 3.279e+05 | +0.3191 | ok - worst: end, 1.2D + 1.6L + 0.5R (live on span) |
| Vu sustained (lb) | 2.435e+05 | 2.435e+05 | +0.2103 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| service reaction (lb) | 2.557e+05 | 2.557e+05 | +0.2432 | ok - worst: end, 1.2D + 1.6L + 0.5R (live on span) |
| Nu (lb) | 4.87e+04 | 4.87e+04 | +0.04206 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| A1 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| Cr | 0.5877 | 0.5877 | -5.566e-08 | ok - worst: end, 1.2D + 1.6L + 0.5R (live on overhangs) |
| phiBn (lb) | 6.156e+05 | 6.156e+05 | -0.05831 | ok - worst: end, 1.2D + 1.6L + 0.5R (live on overhangs) |
| Utilization | -2.016 | -2.016 | +1.86e-06 | ok - worst: end, 1.2D + 1.6L + 0.5R (live on span) |
| Acr vertical crack (in2) | 1800 | 1800 | -4e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 840 | 840 | -4.655e-10 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 2.143 | 2.143 | +2.086e-06 | ok - worst: end, 1.2D + 1.6L + 0.5R (live on span) |
| An (in2) | 0.8117 | 0.8117 | +7.01e-07 | ok - worst: end, 0.9D + 1.0W |
| Ash (in2) | 0.9487 | 0.9487 | +8.883e-07 | ok - worst: end, 1.2D + 1.6L + 0.5R (live on span) |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 8000 | 8000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-Inverted T D5 40ft dapped bars cracked

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3728.6 | 3728.6 | +0.0 | ok |
| phiMn (kip-ft) | 4843.6 | 4843.6 | +0.0 | ok |
| Mu/phiMn | 0.769 | 0.769 | -0.000 | ok |
| fps (ksi) | 252.5 | 252.5 | -0.0 | ok |
| Vu (kip) | 372.9 | 372.9 | +0.0 | ok |
| Vs req'd (kip) | 256.7 | 256.7 | +0.0 | ok |
| vuh (psi) | 485.5 | 485.5 | +0.0 | ok |
| ft any fibre (psi) | 811 | 811 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 2955 | 2955 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 2304 | 2304 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.18 | -0.18 | -0.00 | ok |
| total defl (in) | -0.71 | -0.71 | -0.00 | ok |
| losses (%) | 12.8 | 12.8 | -0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

| dap | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| start: Vu (lb) | 3.729e+05 | 3.729e+05 | +0.0009576 | ok |
| start: Nu (lb) | 5.785e+04 | 5.785e+04 | +0.0002396 | ok |
| start: nib h (in) | 24 | 24 | +0 | ok |
| start: d (in) | 23.06 | 23.06 | +0 | ok |
| start: bn (in) | 24 | 24 | +0 | ok |
| start: mu | 1.4 | 1.4 | +0 | ok |
| start: mu_e | 1.622 | 1.622 | -4.166e-09 | ok |
| start: fc (psi) | 8000 | 8000 | +0 | ok |
| start: fy (psi) | 6e+04 | 6e+04 | +0 | ok |
| start: An req (in2) | 1.286 | 1.286 | +5.324e-09 | ok |
| start: As flexure req (in2) | 1.854 | 1.854 | +6.867e-09 | ok |
| start: As shear req (in2) | 4.691 | 4.691 | +2.282e-08 | ok |
| start: Ah req (in2) | 1.703 | 1.703 | +8.747e-09 | ok |
| start: Ash req (in2) | 8.286 | 8.286 | +2.128e-08 | ok |
| start: Av req (in2) | 3.318 | 3.318 | +1.064e-08 | ok |
| start: phiVn (kip) | 300.2 | 300.2 | +8.724e-07 | ok |
| start: phiVn thin-web limit (kip) | 0 | 0 | +0 | ok |
| start: As provided (in2) | 0.31 | 0.31 | +0 | ok |
| start: Ah provided (in2) | 0.8 | 0.8 | +0 | ok |
| start: Ash provided (in2) | 0.6 | 0.6 | +0 | ok |
| start: Av provided (in2) | 0.31 | 0.31 | +0 | ok |
| start: As crack location (in) | 16.94 | 16.94 | +0 | ok |
| start: Ash crack location (in) | 1.438 | 1.438 | +0 | ok |
| start: As development (in) | 38.15 | 38.15 | -7.105e-15 | ok |
| start: Ah development (in) | 11.74 | 11.74 | +0 | ok |
| start: Ash development (in) | 11.74 | 11.74 | +0 | ok |
| start: As utilization | 15.13 | 15.13 | +7.36e-08 | ok - Eriksson's unrounded required / provided (shown 15.13) |
| start: Ah utilization | 2.128 | 2.128 | +1.093e-08 | ok - Eriksson's unrounded required / provided (shown 2.13) |
| start: Ash utilization | 13.81 | 13.81 | +3.547e-08 | ok - Eriksson's unrounded required / provided (shown 13.81) |
| start: Av utilization | 10.7 | 10.7 | +3.432e-08 | ok - Eriksson's unrounded required / provided (shown 10.70) |
| start: shear utilization | 1.242 | 1.242 | -4.197e-10 | ok - Eriksson's unrounded required / provided (shown 1.24) |
| end: Vu (lb) | 3.729e+05 | 3.729e+05 | +0.001303 | ok |
| end: Nu (lb) | 5.785e+04 | 5.785e+04 | +0.0002703 | ok |
| end: nib h (in) | 24 | 24 | +0 | ok |
| end: d (in) | 23.06 | 23.06 | +0 | ok |
| end: bn (in) | 24 | 24 | +0 | ok |
| end: mu | 1.4 | 1.4 | +0 | ok |
| end: mu_e | 1.622 | 1.622 | -5.668e-09 | ok |
| end: fc (psi) | 8000 | 8000 | +0 | ok |
| end: fy (psi) | 6e+04 | 6e+04 | +0 | ok |
| end: An req (in2) | 1.286 | 1.286 | +6.007e-09 | ok |
| end: As flexure req (in2) | 1.854 | 1.854 | +8.055e-09 | ok |
| end: As shear req (in2) | 4.691 | 4.691 | +2.981e-08 | ok |
| end: Ah req (in2) | 1.703 | 1.703 | +1.19e-08 | ok |
| end: Ash req (in2) | 8.286 | 8.286 | +2.895e-08 | ok |
| end: Av req (in2) | 3.318 | 3.318 | +1.448e-08 | ok |
| end: phiVn (kip) | 300.2 | 300.2 | +1.187e-06 | ok |
| end: phiVn thin-web limit (kip) | 0 | 0 | +0 | ok |
| end: As provided (in2) | 0.31 | 0.31 | +0 | ok |
| end: Ah provided (in2) | 0.8 | 0.8 | +0 | ok |
| end: Ash provided (in2) | 0.6 | 0.6 | +0 | ok |
| end: Av provided (in2) | 0.31 | 0.31 | +0 | ok |
| end: As crack location (in) | 16.94 | 16.94 | +0 | ok |
| end: Ash crack location (in) | 1.438 | 1.438 | +0 | ok |
| end: As development (in) | 38.15 | 38.15 | -7.105e-15 | ok |
| end: Ah development (in) | 11.74 | 11.74 | +0 | ok |
| end: Ash development (in) | 11.74 | 11.74 | +0 | ok |
| end: As utilization | 15.13 | 15.13 | +9.615e-08 | ok - Eriksson's unrounded required / provided (shown 15.13) |
| end: Ah utilization | 2.128 | 2.128 | +1.487e-08 | ok - Eriksson's unrounded required / provided (shown 2.13) |
| end: Ash utilization | 13.81 | 13.81 | +4.825e-08 | ok - Eriksson's unrounded required / provided (shown 13.81) |
| end: Av utilization | 10.7 | 10.7 | +4.67e-08 | ok - Eriksson's unrounded required / provided (shown 10.70) |
| end: shear utilization | 1.242 | 1.242 | -5.71e-10 | ok - Eriksson's unrounded required / provided (shown 1.24) |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.479e+05 | 2.479e+05 | +0.001158 | ok - worst: end, 1.2D + 0.5W + 1.6R (suction) |
| Vu sustained (lb) | 2.479e+05 | 2.479e+05 | +0.001158 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| service reaction (lb) | 2.066e+05 | 2.066e+05 | +0.0009654 | ok - worst: end, 1.4D |
| Nu (lb) | 4.959e+04 | 4.959e+04 | +0.0002317 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| A1 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| Cr | 0.662 | 0.662 | -4.295e-10 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 6.935e+05 | 6.935e+05 | -0.0004499 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Utilization | -2.272 | -2.272 | +1.062e-08 | ok - worst: end, 1.2D + 0.5W + 1.6R (suction) |
| Acr vertical crack (in2) | 1800 | 1800 | -4e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 840 | 840 | -4.655e-10 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 1.215 | 1.215 | +5.679e-09 | ok - worst: end, 0.9D + 1.0W (suction) |
| An (in2) | 1.102 | 1.102 | +5.149e-09 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Ash (in2) | 0.6005 | 0.6005 | +2.806e-09 | ok - worst: end, 0.9D + 1.0W (suction) |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 8000 | 8000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-Inverted T LT3 24ft debond 110

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1038.4 | 1038.4 | -0.0 | ok |
| phiMn (kip-ft) | 4319.4 | 4319.4 | +0.0 | ok |
| Mu/phiMn | 0.240 | 0.240 | -0.000 | ok |
| fps (ksi) | 252.6 | 252.6 | -0.0 | ok |
| Vu (kip) | 173.1 | 173.1 | -0.0 | ok |
| Vs req'd (kip) | 5.9 | 5.9 | -0.0 | ok |
| vuh (psi) | 225.3 | 225.4 | -0.0 | ok |
| ft any fibre (psi) | 479 | 479 | +0 | ok |
| ft Class U limit (psi) | 627 | 627 | +0 | ok |
| ft Class T limit (psi) | 1004 | 1004 | +0 | ok |
| fc total (psi) | 1767 | 1767 | +0 | ok |
| fc total limit (psi) | 4200 | 4200 | +0 | ok |
| fc sustained (psi) | 1767 | 1767 | +0 | ok |
| fc sustained limit (psi) | 3150 | 3150 | +0 | ok |
| live defl (in) | -0.02 | -0.02 | -0.00 | ok |
| total defl (in) | 0.00 | 0.00 | +0.00 | ok |
| losses (%) | 18.6 | 18.6 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 1.169e+05 | 1.169e+05 | +0.004196 | ok - worst: end, 1.2D + 0.5W + 1.6R (suction) |
| Vu sustained (lb) | 8.764e+04 | 8.764e+04 | +0.003147 | ok - worst: end, 0.9D + 1.0W |
| service reaction (lb) | 9.738e+04 | 9.738e+04 | +0.003497 | ok - worst: end, 1.4D |
| Nu (lb) | 1.753e+04 | 1.753e+04 | +0.0006294 | ok - worst: end, 0.9D + 1.0W |
| A1 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| Cr | 0.6448 | 0.6448 | -3.147e-10 | ok - worst: start, 1.2D + 1.0L + 1.0W + 0.5R |
| phiBn (lb) | 5.91e+05 | 5.91e+05 | -0.0002885 | ok - worst: start, 1.2D + 1.0L + 1.0W + 0.5R |
| Utilization | -5.625 | -5.625 | +2.02e-07 | ok - worst: end, 0.9D + 1.0W (suction) |
| Acr vertical crack (in2) | 1800 | 1800 | -4e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 840 | 840 | -4.655e-10 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.5728 | 0.5728 | +2.057e-08 | ok - worst: end, 0.9D + 1.0W (suction) |
| An (in2) | 0.3895 | 0.3895 | +1.399e-08 | ok - worst: end, 0.9D + 1.0W |
| Ash (in2) | 0.3774 | 0.3774 | +1.355e-08 | ok - worst: end, 1.2D + 0.5W + 1.6R (suction) |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 7000 | 7000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-Inverted T bars clear spacing table

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3517.6 | 3517.6 | +0.0 | ok |
| phiMn (kip-ft) | 4748.3 | 4748.3 | +0.0 | ok |
| Mu/phiMn | 0.740 | 0.740 | +0.000 | ok |
| fps (ksi) | 252.0 | 252.0 | +0.0 | ok |
| Vu (kip) | 351.8 | 351.8 | +0.0 | ok |
| Vs req'd (kip) | 244.1 | 244.1 | +0.0 | ok |
| vuh (psi) | 458.0 | 458.0 | +0.0 | ok |
| ft any fibre (psi) | 624 | 624 | +0 | ok |
| ft Class U limit (psi) | 627 | 627 | +0 | ok |
| ft Class T limit (psi) | 1004 | 1004 | +0 | ok |
| fc total (psi) | 2720 | 2720 | +0 | ok |
| fc total limit (psi) | 4200 | 4200 | +0 | ok |
| fc sustained (psi) | 2130 | 2130 | +0 | ok |
| fc sustained limit (psi) | 3150 | 3150 | +0 | ok |
| live defl (in) | -0.15 | -0.15 | -0.00 | ok |
| total defl (in) | -0.76 | -0.76 | -0.00 | ok |
| losses (%) | 12.9 | 12.9 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 1.979e+05 | 1.979e+05 | +0.002747 | ok - worst: start, 0.9D + 1.0W |
| Vu sustained (lb) | 2.737e+05 | 2.737e+05 | +0.003784 | ok - worst: start, 1.4D |
| service reaction (lb) | 2.175e+05 | 2.175e+05 | +0.003017 | ok - worst: start, 1.2D + 0.5W + 1.6R |
| Nu (lb) | 5.475e+04 | 5.475e+04 | +0.0007567 | ok - worst: start, 1.4D |
| A1 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| Cr | 0.6432 | 0.6432 | -3.151e-10 | ok - worst: end, 1.2D + 1.0L + 1.0W + 0.5R |
| phiBn (lb) | 5.896e+05 | 5.896e+05 | -0.0002889 | ok - worst: end, 1.2D + 1.0L + 1.0W + 0.5R |
| Utilization | -2.668 | -2.668 | +3.694e-08 | ok - worst: start, 0.9D + 1.0W |
| Acr vertical crack (in2) | 1800 | 1800 | -4e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 840 | 840 | -4.655e-10 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 1.294 | 1.294 | +1.795e-08 | ok - worst: start, 0.9D + 1.0W |
| An (in2) | 1.217 | 1.217 | +1.682e-08 | ok - worst: start, 1.4D |
| Ash (in2) | 0.6105 | 0.6105 | +8.46e-09 | ok - worst: start, 0.9D + 1.0W |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 7000 | 7000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-Inverted T bars neighbour spacing

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3517.6 | 3517.6 | +0.0 | ok |
| phiMn (kip-ft) | 4805.1 | 4805.1 | +0.0 | ok |
| Mu/phiMn | 0.731 | 0.731 | +0.000 | ok |
| fps (ksi) | 252.0 | 252.0 | +0.0 | ok |
| Vu (kip) | 351.8 | 351.8 | -0.0 | ok |
| Vs req'd (kip) | 244.1 | 244.1 | -0.0 | ok |
| vuh (psi) | 458.0 | 458.0 | -0.0 | ok |
| ft any fibre (psi) | 617 | 617 | +0 | ok |
| ft Class U limit (psi) | 627 | 627 | +0 | ok |
| ft Class T limit (psi) | 1004 | 1004 | +0 | ok |
| fc total (psi) | 2698 | 2698 | +0 | ok |
| fc total limit (psi) | 4200 | 4200 | +0 | ok |
| fc sustained (psi) | 2111 | 2111 | +0 | ok |
| fc sustained limit (psi) | 3150 | 3150 | +0 | ok |
| live defl (in) | -0.15 | -0.15 | -0.00 | ok |
| total defl (in) | -0.75 | -0.75 | -0.00 | ok |
| losses (%) | 12.8 | 12.8 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 3.518e+05 | 3.518e+05 | +0.03089 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Vu sustained (lb) | 1.76e+05 | 1.76e+05 | +0.01545 | ok - worst: end, 0.9D + 1.0W |
| service reaction (lb) | 2.687e+05 | 2.687e+05 | +0.0236 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Nu (lb) | 5.475e+04 | 5.475e+04 | +0.004806 | ok - worst: end, 1.4D |
| A1 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| Cr | 0.6612 | 0.6612 | -6.343e-10 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 6.06e+05 | 6.06e+05 | -0.0005814 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Utilization | -1.723 | -1.723 | +1.513e-07 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Acr vertical crack (in2) | 1800 | 1800 | -4e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 840 | 840 | -4.655e-10 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 2.299 | 2.299 | +2.019e-07 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| An (in2) | 1.043 | 1.043 | +9.155e-08 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Ash (in2) | 0.9829 | 0.9829 | +8.631e-08 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 7000 | 7000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-Inverted T bearing roof seismic

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1434.0 | 1434.0 | -0.0 | ok |
| phiMn (kip-ft) | 4538.1 | 4538.1 | -0.0 | ok |
| Mu/phiMn | 0.315 | 0.315 | +0.000 | ok |
| fps (ksi) | 251.9 | 251.9 | +0.0 | ok |
| Vu (kip) | 159.3 | 159.3 | -0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 207.5 | 207.5 | -0.0 | ok |
| ft any fibre (psi) | 500 | 500 | -0 | ok |
| ft Class U limit (psi) | 627 | 627 | +0 | ok |
| ft Class T limit (psi) | 1004 | 1004 | +0 | ok |
| fc total (psi) | 1780 | 1780 | +0 | ok |
| fc total limit (psi) | 4200 | 4200 | +0 | ok |
| fc sustained (psi) | 1765 | 1765 | +0 | ok |
| fc sustained limit (psi) | 3150 | 3150 | +0 | ok |
| live defl (in) | -0.04 | -0.04 | -0.00 | ok |
| total defl (in) | -0.00 | 0.00 | -0.00 | ok |
| losses (%) | 18.4 | 18.4 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 1.531e+05 | 1.531e+05 | -0.007712 | ok - worst: start, 1.2D + 1.0L + 1.6R |
| Vu sustained (lb) | 7.916e+04 | 7.916e+04 | -0.003876 | ok - worst: start, 0.9D + 1.0W |
| service reaction (lb) | 1.2e+05 | 1.2e+05 | -0.006056 | ok - worst: start, 1.2D + 1.0L + 1.0E + 0.2R (-E) |
| Nu (lb) | 1.583e+04 | 1.583e+04 | -0.0007753 | ok - worst: start, 0.9D + 1.0W |
| A1 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| Cr | 0.6631 | 0.6631 | -4.903e-10 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 6.078e+05 | 6.078e+05 | -0.0004494 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Utilization | -3.904 | -3.904 | -1.943e-07 | ok - worst: start, 1.2D + 1.0L + 1.6R |
| Acr vertical crack (in2) | 1800 | 1800 | -4e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 840 | 840 | -4.655e-10 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 1 | 1 | -5.04e-08 | ok - worst: start, 1.2D + 1.0L + 1.6R |
| An (in2) | 0.4691 | 0.4691 | -2.297e-08 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Ash (in2) | 0.4322 | 0.4322 | -2.158e-08 | ok - worst: start, 1.2D + 1.0L + 1.6R |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 7000 | 7000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-Inverted T bearing

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3692.1 | 3692.1 | +0.0 | ok |
| phiMn (kip-ft) | 4733.2 | 4733.2 | +0.0 | ok |
| Mu/phiMn | 0.777 | 0.777 | -0.000 | ok |
| fps (ksi) | 253.6 | 253.6 | +0.0 | ok |
| Vu (kip) | 301.5 | 301.5 | +0.0 | ok |
| Vs req'd (kip) | 161.6 | 161.6 | +0.0 | ok |
| vuh (psi) | 392.6 | 392.6 | +0.0 | ok |
| ft any fibre (psi) | 794 | 794 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 2971 | 2971 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 2361 | 2361 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.25 | -0.25 | -0.00 | ok |
| total defl (in) | -1.13 | -1.13 | -0.00 | ok |
| losses (%) | 12.0 | 12.0 | -0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| delta fps (hogging points) | 0.00% | ok |
| Icr (hogging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.402e+05 | 2.402e+05 | +0.001127 | ok - worst: start, 1.4D |
| Vu sustained (lb) | 1.544e+05 | 1.544e+05 | +0.0007243 | ok - worst: start, 0.9D + 1.0W |
| service reaction (lb) | 1.716e+05 | 1.716e+05 | +0.0008047 | ok - worst: start, 1.4D |
| Nu (lb) | 3.089e+04 | 3.089e+04 | +0.0001449 | ok - worst: start, 0.9D + 1.0W |
| A1 (in2) | 33 | 33 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 16.5 | 16.5 | +0 | ok - worst: start, 1.4D |
| Cr | 0.5956 | 0.5956 | -4.711e-10 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 6.143e+04 | 6.143e+04 | -4.859e-05 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Utilization | 3.263 | 3.263 | +7.285e-08 | ok - worst: start, 1.2D + 1.0L + 1.0W + 0.5R |
| Acr vertical crack (in2) | 1800 | 1800 | -4e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 840 | 840 | -4.655e-10 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.372 | 3.372 | -9.074e-08 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.372 | 3.372 | -9.074e-08 | ok - worst: start, 1.4D |
| Avf (in2) | 1.583 | 1.583 | +5.003e-08 | ok - worst: start, 1.4D |
| An (in2) | 0.6864 | 0.6864 | +3.219e-09 | ok - worst: start, 0.9D + 1.0W |
| Ash (in2) | 1.179 | 1.179 | +5.661e-08 | ok - worst: start, 1.2D + 1.0L + 1.0W + 0.5R |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 8000 | 8000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | True | True | same | ok |
| confinement required | False | False | same | ok |

## T-Inverted T dapped

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3847.5 | 3847.5 | +0.0 | ok |
| phiMn (kip-ft) | 4758.9 | 4758.9 | -0.0 | ok |
| Mu/phiMn | 0.808 | 0.808 | +0.000 | ok |
| fps (ksi) | 253.7 | 253.7 | +0.0 | ok |
| Vu (kip) | 307.8 | 307.8 | +0.0 | ok |
| Vs req'd (kip) | 170.0 | 170.0 | +0.0 | ok |
| vuh (psi) | 400.8 | 400.8 | +0.0 | ok |
| ft any fibre (psi) | 917 | 917 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 3129 | 3129 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 2493 | 2493 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.33 | -0.33 | -0.00 | ok |
| total defl (in) | -1.39 | -1.39 | -0.00 | ok |
| losses (%) | 11.5 | 11.5 | -0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| dap | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| start: Vu (lb) | 3.078e+05 | 3.078e+05 | +0.00113 | ok |
| start: Nu (lb) | 4.905e+04 | 4.905e+04 | +0.0002327 | ok |
| start: nib h (in) | 24 | 24 | +0 | ok |
| start: d (in) | 23 | 23 | +0 | ok |
| start: bn (in) | 24 | 24 | +0 | ok |
| start: mu | 1.4 | 1.4 | +0 | ok |
| start: mu_e | 1.965 | 1.965 | -7.212e-09 | ok |
| start: fc (psi) | 8000 | 8000 | +0 | ok |
| start: fy (psi) | 6e+04 | 6e+04 | +0 | ok |
| start: An req (in2) | 1.09 | 1.09 | +5.172e-09 | ok |
| start: As flexure req (in2) | 1.732 | 1.732 | +7.58e-09 | ok |
| start: As shear req (in2) | 3.411 | 3.411 | +2.221e-08 | ok |
| start: Ah req (in2) | 1.16 | 1.16 | +8.517e-09 | ok |
| start: Ash req (in2) | 6.84 | 6.84 | +2.51e-08 | ok |
| start: Av req (in2) | 2.597 | 2.597 | +1.255e-08 | ok |
| start: phiVn (kip) | 243.1 | 243.1 | +9.481e-07 | ok |
| start: phiVn thin-web limit (kip) | 0 | 0 | +0 | ok |
| start: As provided (in2) | 0.31 | 0.31 | +0 | ok |
| start: Ah provided (in2) | 0.8 | 0.8 | +0 | ok |
| start: Ash provided (in2) | 0.6 | 0.6 | +0 | ok |
| start: Av provided (in2) | 0.31 | 0.31 | +0 | ok |
| start: As crack location (in) | 17 | 17 | +0 | ok |
| start: Ash crack location (in) | 2 | 2 | +0 | ok |
| start: As development (in) | 43.6 | 43.6 | +0 | ok |
| start: Ah development (in) | 13.42 | 13.42 | +0 | ok |
| start: Ash development (in) | 13.42 | 13.42 | +0 | ok |
| start: As utilization | 11 | 11 | +7.164e-08 | ok - Eriksson's unrounded required / provided (shown 11.00) |
| start: Ah utilization | 1.45 | 1.45 | +1.065e-08 | ok - Eriksson's unrounded required / provided (shown 1.45) |
| start: Ash utilization | 11.4 | 11.4 | +4.184e-08 | ok - Eriksson's unrounded required / provided (shown 11.40) |
| start: Av utilization | 8.378 | 8.378 | +4.049e-08 | ok - Eriksson's unrounded required / provided (shown 8.38) |
| start: shear utilization | 1.266 | 1.266 | -2.902e-10 | ok - Eriksson's unrounded required / provided (shown 1.27) |
| end: Vu (lb) | 3.078e+05 | 3.078e+05 | +0.0005464 | ok |
| end: Nu (lb) | 4.905e+04 | 4.905e+04 | +0.0001465 | ok |
| end: nib h (in) | 24 | 24 | +0 | ok |
| end: d (in) | 23 | 23 | +0 | ok |
| end: bn (in) | 24 | 24 | +0 | ok |
| end: mu | 1.4 | 1.4 | +0 | ok |
| end: mu_e | 1.965 | 1.965 | -3.488e-09 | ok |
| end: fc (psi) | 8000 | 8000 | +0 | ok |
| end: fy (psi) | 6e+04 | 6e+04 | +0 | ok |
| end: An req (in2) | 1.09 | 1.09 | +3.255e-09 | ok |
| end: As flexure req (in2) | 1.732 | 1.732 | +4.453e-09 | ok |
| end: As shear req (in2) | 3.411 | 3.411 | +1.149e-08 | ok |
| end: Ah req (in2) | 1.16 | 1.16 | +4.12e-09 | ok |
| end: Ash req (in2) | 6.84 | 6.84 | +1.214e-08 | ok |
| end: Av req (in2) | 2.597 | 2.597 | +6.071e-09 | ok |
| end: phiVn (kip) | 243.1 | 243.1 | +4.586e-07 | ok |
| end: phiVn thin-web limit (kip) | 0 | 0 | +0 | ok |
| end: As provided (in2) | 0.31 | 0.31 | +0 | ok |
| end: Ah provided (in2) | 0.8 | 0.8 | +0 | ok |
| end: Ash provided (in2) | 0.6 | 0.6 | +0 | ok |
| end: Av provided (in2) | 0.31 | 0.31 | +0 | ok |
| end: As crack location (in) | 17 | 17 | +0 | ok |
| end: Ash crack location (in) | 2 | 2 | +0 | ok |
| end: As development (in) | 43.6 | 43.6 | +0 | ok |
| end: Ah development (in) | 13.42 | 13.42 | +0 | ok |
| end: Ash development (in) | 13.42 | 13.42 | +0 | ok |
| end: As utilization | 11 | 11 | +3.708e-08 | ok - Eriksson's unrounded required / provided (shown 11.00) |
| end: Ah utilization | 1.45 | 1.45 | +5.15e-09 | ok - Eriksson's unrounded required / provided (shown 1.45) |
| end: Ash utilization | 11.4 | 11.4 | +2.024e-08 | ok - Eriksson's unrounded required / provided (shown 11.40) |
| end: Av utilization | 8.378 | 8.378 | +1.958e-08 | ok - Eriksson's unrounded required / provided (shown 8.38) |
| end: shear utilization | 1.266 | 1.266 | -1.404e-10 | ok - Eriksson's unrounded required / provided (shown 1.27) |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.102e+05 | 2.102e+05 | +0.0009974 | ok - worst: start, 1.2D + 0.5W + 1.6R (suction) |
| Vu sustained (lb) | 2.102e+05 | 2.102e+05 | +0.0009974 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| service reaction (lb) | 1.752e+05 | 1.752e+05 | +0.0008312 | ok - worst: start, 1.4D |
| Nu (lb) | 4.204e+04 | 4.204e+04 | +0.0001995 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| A1 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| Cr | 0.6463 | 0.6463 | -3.761e-10 | ok - worst: start, 1.2D + 1.0L + 1.0W + 0.5R |
| phiBn (lb) | 6.77e+05 | 6.77e+05 | -0.0003939 | ok - worst: start, 1.2D + 1.0L + 1.0W + 0.5R |
| Utilization | -3.574 | -3.574 | +1.696e-08 | ok - worst: start, 0.9D + 1.0W (suction) |
| Acr vertical crack (in2) | 1800 | 1800 | -4e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 840 | 840 | -4.655e-10 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 1.374 | 1.374 | +6.519e-09 | ok - worst: start, 1.2D + 0.5W + 1.6R (suction) |
| An (in2) | 0.9342 | 0.9342 | +4.433e-09 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Ash (in2) | 0.5091 | 0.5091 | +2.416e-09 | ok - worst: start, 0.9D + 1.0W (suction) |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 8000 | 8000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-Inverted T eccentric strands dead x1.125

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 4107.2 | 4107.2 | +0.0 | ok |
| phiMn (kip-ft) | 4759.9 | 4759.9 | +0.0 | ok |
| Mu/phiMn | 0.863 | 0.863 | -0.000 | ok |
| fps (ksi) | 253.9 | 253.9 | -0.0 | ok |
| Vu (kip) | 328.6 | 328.6 | -0.0 | ok |
| Vs req'd (kip) | 197.7 | 197.7 | -0.0 | ok |
| vuh (psi) | 427.8 | 427.8 | -0.0 | ok |
| ft any fibre (psi) | 1151 | 1151 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 3450 | 3450 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 2814 | 2814 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.63 | -0.63 | -0.00 | ok |
| total defl (in) | -2.00 | -2.00 | -0.00 | ok |
| losses (%) | 10.6 | 10.6 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Inverted T eccentric strands

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3847.5 | 3847.5 | +0.0 | ok |
| phiMn (kip-ft) | 4758.9 | 4758.9 | -0.0 | ok |
| Mu/phiMn | 0.808 | 0.808 | +0.000 | ok |
| fps (ksi) | 253.7 | 253.7 | +0.0 | ok |
| Vu (kip) | 307.8 | 307.8 | -0.0 | ok |
| Vs req'd (kip) | 170.0 | 170.0 | -0.0 | ok |
| vuh (psi) | 400.8 | 400.8 | -0.0 | ok |
| ft any fibre (psi) | 917 | 917 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 3129 | 3129 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 2493 | 2493 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.43 | -0.43 | -0.00 | ok |
| total defl (in) | -1.48 | -1.48 | -0.00 | ok |
| losses (%) | 11.5 | 11.5 | -0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Inverted T haunch bars compression

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 5445.9 | 5445.9 | -0.0 | ok |
| phiMn (kip-ft) | 3926.4 | 3926.4 | +0.0 | ok |
| Mu/phiMn | 1.387 | 1.387 | -0.000 | ok |
| fps (ksi) | 248.7 | 248.7 | +0.0 | ok |
| Vu (kip) | 363.1 | 363.1 | -0.0 | ok |
| Vs req'd (kip) | 292.9 | 279.5 | +13.4 (+4.8%) | KNOWN |
| vuh (psi) | 556.2 | 545.0 | +11.1 (+2.0%) | KNOWN |
| ft any fibre (psi) | 1992 | 1992 | -0 | ok |
| ft Class U limit (psi) | 627 | 627 | +0 | ok |
| ft Class T limit (psi) | 1004 | 1004 | +0 | ok |
| fc total (psi) | 3013 | 3013 | -0 | ok |
| fc total limit (psi) | 2400 | 2400 | +0 | ok |
| fc sustained (psi) | 1956 | 1956 | +0 | ok |
| fc sustained limit (psi) | 3150 | 3150 | +0 | ok |
| live defl (in) | -4.80 | -4.80 | +0.00 | ok |
| total defl (in) | -3.67 | -3.67 | +0.00 | ok |
| losses (%) | 17.4 | 17.4 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.01% | ok |
| release As required | 0.01% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.01% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Inverted T hs PCI

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3847.5 | 3847.5 | +0.0 | ok |
| phiMn (kip-ft) | 4758.9 | 4758.9 | -0.0 | ok |
| Mu/phiMn | 0.808 | 0.808 | +0.000 | ok |
| fps (ksi) | 253.7 | 253.7 | +0.0 | ok |
| Vu (kip) | 307.8 | 307.8 | +0.0 | ok |
| Vs req'd (kip) | 170.0 | 170.0 | +0.0 | ok |
| vuh (psi) | 124.7 | 124.7 | +0.0 | ok |
| ft any fibre (psi) | 917 | 917 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 3129 | 3129 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 2493 | 2493 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.33 | -0.33 | -0.00 | ok |
| total defl (in) | -1.39 | -1.39 | -0.00 | ok |
| losses (%) | 11.5 | 11.5 | -0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-Inverted T hs composite

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3847.5 | 3847.5 | +0.0 | ok |
| phiMn (kip-ft) | 4758.9 | 4758.9 | -0.0 | ok |
| Mu/phiMn | 0.808 | 0.808 | +0.000 | ok |
| fps (ksi) | 253.7 | 253.7 | +0.0 | ok |
| Vu (kip) | 307.8 | 307.8 | +0.0 | ok |
| Vs req'd (kip) | 170.0 | 170.0 | +0.0 | ok |
| vuh (psi) | 150.9 | 150.9 | -0.0 | ok |
| ft any fibre (psi) | 917 | 917 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 3129 | 3129 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 2493 | 2493 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.33 | -0.33 | -0.00 | ok |
| total defl (in) | -1.39 | -1.39 | -0.00 | ok |
| losses (%) | 11.5 | 11.5 | -0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-Inverted T hs mue

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3847.5 | 3847.5 | +0.0 | ok |
| phiMn (kip-ft) | 4758.9 | 4758.9 | -0.0 | ok |
| Mu/phiMn | 0.808 | 0.808 | +0.000 | ok |
| fps (ksi) | 253.7 | 253.7 | +0.0 | ok |
| Vu (kip) | 307.8 | 307.8 | +0.0 | ok |
| Vs req'd (kip) | 170.0 | 170.0 | +0.0 | ok |
| vuh (psi) | 400.8 | 400.8 | +0.0 | ok |
| ft any fibre (psi) | 917 | 917 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 3129 | 3129 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 2493 | 2493 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.33 | -0.33 | -0.00 | ok |
| total defl (in) | -1.39 | -1.39 | -0.00 | ok |
| losses (%) | 11.5 | 11.5 | -0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-Inverted T humid50 fci3500

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3847.5 | 3847.5 | -0.0 | ok |
| phiMn (kip-ft) | 4756.6 | 4756.6 | -0.0 | ok |
| Mu/phiMn | 0.809 | 0.809 | -0.000 | ok |
| fps (ksi) | 253.3 | 253.3 | +0.0 | ok |
| Vu (kip) | 307.8 | 307.8 | -0.0 | ok |
| Vs req'd (kip) | 170.0 | 170.0 | -0.0 | ok |
| vuh (psi) | 400.8 | 400.8 | -0.0 | ok |
| ft any fibre (psi) | 972 | 972 | -0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 3150 | 3150 | -0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 2513 | 2513 | -0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.37 | -0.37 | +0.00 | ok |
| total defl (in) | -1.29 | -1.29 | +0.00 | ok |
| losses (%) | 13.5 | 13.5 | +0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Inverted T ledges 10-16 nodnc live25

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 5445.9 | 5445.9 | -0.0 | ok |
| phiMn (kip-ft) | 3926.4 | 3926.4 | +0.0 | ok |
| Mu/phiMn | 1.387 | 1.387 | -0.000 | ok |
| fps (ksi) | 248.7 | 248.7 | +0.0 | ok |
| Vu (kip) | 363.1 | 363.1 | -0.0 | ok |
| Vs req'd (kip) | 292.9 | 279.5 | +13.4 (+4.8%) | KNOWN |
| vuh (psi) | 556.2 | 521.5 | +34.7 (+6.7%) | KNOWN |
| ft any fibre (psi) | 1994 | 1994 | -0 | ok |
| ft Class U limit (psi) | 627 | 627 | +0 | ok |
| ft Class T limit (psi) | 1004 | 1004 | +0 | ok |
| fc total (psi) | 3014 | 3014 | -0 | ok |
| fc total limit (psi) | 2400 | 2400 | +0 | ok |
| fc sustained (psi) | 1956 | 1956 | +0 | ok |
| fc sustained limit (psi) | 3150 | 3150 | +0 | ok |
| live defl (in) | -4.81 | -4.81 | +0.00 | ok |
| total defl (in) | -3.68 | -3.68 | +0.00 | ok |
| losses (%) | 17.4 | 17.4 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Inverted T ledges 10-16 topping strands

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 5445.9 | 5445.9 | -0.0 | ok |
| phiMn (kip-ft) | 3907.6 | 3907.6 | +0.0 | ok |
| Mu/phiMn | 1.394 | 1.394 | -0.000 | ok |
| fps (ksi) | 246.6 | 246.6 | +0.0 | ok |
| Vu (kip) | 363.1 | 363.1 | -0.0 | ok |
| Vs req'd (kip) | 292.9 | 283.2 | +9.7 (+3.4%) | KNOWN |
| vuh (psi) | 556.2 | 531.2 | +24.9 (+4.7%) | KNOWN |
| ft any fibre (psi) | 2043 | 2043 | -0 | ok |
| ft Class U limit (psi) | 627 | 627 | +0 | ok |
| ft Class T limit (psi) | 1004 | 1004 | +0 | ok |
| fc total (psi) | 3006 | 3006 | -0 | ok |
| fc total limit (psi) | 2400 | 2400 | +0 | ok |
| fc sustained (psi) | 1911 | 1911 | +0 | ok |
| fc sustained limit (psi) | 3150 | 3150 | +0 | ok |
| live defl (in) | -4.88 | -4.88 | +0.00 | ok |
| total defl (in) | -3.93 | -3.93 | +0.00 | ok |
| losses (%) | 16.8 | 16.8 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Inverted T overhang hogging

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1246.7 | 1246.7 | +0.0 | ok |
| phiMn (kip-ft) | -433.7 | -433.7 | +0.0 | ok |
| Mu/phiMn | 0.941 | 0.941 | +0.000 | ok |
| fps (ksi) | 128.6 | 128.6 | -0.0 | ok |
| Vu (kip) | 135.9 | 135.9 | +0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 176.9 | 176.9 | +0.0 | ok |
| ft any fibre (psi) | 1146 | 1146 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 2336 | 2336 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 2265 | 2265 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.04 | -0.04 | -0.00 | ok |
| total defl (in) | -1.49 | -1.49 | +0.00 | ok |
| losses (%) | 19.4 | 19.4 | -0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (hogging points) | 0.00% | ok |
| Icr (hogging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Inverted T overhang topping bars ledge fc3000

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1246.7 | 1246.7 | +0.0 | ok |
| phiMn (kip-ft) | -543.1 | -543.1 | +0.0 | ok |
| Mu/phiMn | 0.751 | 0.751 | +0.000 | ok |
| fps (ksi) | 126.7 | 126.7 | -0.0 | ok |
| Vu (kip) | 135.9 | 135.9 | +0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 176.9 | 176.9 | +0.0 | ok |
| ft any fibre (psi) | 1151 | 1151 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 2338 | 2338 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 2265 | 2265 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.04 | -0.04 | -0.00 | ok |
| total defl (in) | -1.49 | -1.49 | +0.00 | ok |
| losses (%) | 19.4 | 19.4 | -0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (hogging points) | 0.00% | ok |
| Icr (hogging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Inverted T point loads

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 4673.2 | 4673.2 | -0.0 | ok |
| phiMn (kip-ft) | 4711.0 | 4711.0 | +0.0 | ok |
| Mu/phiMn | 0.986 | 0.986 | -0.000 | ok |
| fps (ksi) | 253.9 | 253.9 | -0.0 | ok |
| Vu (kip) | 368.6 | 368.6 | -0.0 | ok |
| Vs req'd (kip) | 251.1 | 251.1 | -0.0 | ok |
| vuh (psi) | 480.0 | 480.0 | -0.0 | ok |
| ft any fibre (psi) | 1411 | 1412 | -0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 3591 | 3591 | -0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 2642 | 2642 | -0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.92 | -0.92 | +0.00 | ok |
| total defl (in) | -2.15 | -2.15 | +0.00 | ok |
| losses (%) | 10.8 | 10.8 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.02% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.01% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.02% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.01% | ok |
| Icr (cracked points) | 0.18% | KNOWN |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Inverted T sand lightweight user lambda

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3847.5 | 3847.5 | +0.0 | ok |
| phiMn (kip-ft) | 4780.5 | 4780.5 | -0.0 | ok |
| Mu/phiMn | 0.805 | 0.805 | +0.000 | ok |
| fps (ksi) | 254.3 | 254.3 | +0.0 | ok |
| Vu (kip) | 307.8 | 307.8 | +0.0 | ok |
| Vs req'd (kip) | 206.0 | 206.0 | +0.0 | ok |
| vuh (psi) | 400.8 | 400.8 | +0.0 | ok |
| ft any fibre (psi) | 888 | 888 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 3058 | 3058 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 2429 | 2429 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.32 | -0.32 | -0.00 | ok |
| total defl (in) | -1.33 | -1.33 | -0.00 | ok |
| losses (%) | 11.4 | 11.4 | -0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-Inverted T setback 20 7

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 2404.6 | 2404.6 | +0.0 | ok |
| phiMn (kip-ft) | 4579.7 | 4579.7 | -0.0 | ok |
| Mu/phiMn | 0.524 | 0.524 | +0.000 | ok |
| fps (ksi) | 252.9 | 252.9 | +0.0 | ok |
| Vu (kip) | 244.9 | 244.9 | +0.0 | ok |
| Vs req'd (kip) | 39.2 | 39.2 | +0.0 | ok |
| vuh (psi) | 302.7 | 302.7 | +0.0 | ok |
| ft any fibre (psi) | 566 | 566 | -0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 1814 | 1814 | -0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 1814 | 1814 | -0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.09 | -0.09 | -0.00 | ok |
| total defl (in) | -0.12 | -0.12 | +0.00 | ok |
| losses (%) | 17.0 | 17.0 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (hogging points) | 0.00% | ok |
| Icr (hogging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Inverted T side strands crack control

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 6964.9 | 6964.9 | +0.0 | ok |
| phiMn (kip-ft) | 4795.9 | 4795.9 | -0.0 | ok |
| Mu/phiMn | 1.452 | 1.452 | +0.000 | ok |
| fps (ksi) | 254.1 | 254.1 | +0.0 | ok |
| Vu (kip) | 464.3 | 464.3 | -0.0 | ok |
| Vs req'd (kip) | 378.7 | 378.7 | +0.0 | ok |
| vuh (psi) | 604.6 | 604.6 | +0.0 | ok |
| ft any fibre (psi) | 3521 | 3521 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 6261 | 6261 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 5070 | 5070 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -3.16 | -3.16 | -0.00 | ok |
| total defl (in) | -11.14 | -11.14 | -0.00 | ok |
| losses (%) | 10.1 | 10.1 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-Inverted T side strands debonded

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 6964.9 | 6964.9 | +0.0 | ok |
| phiMn (kip-ft) | 4635.3 | 4635.3 | -0.0 | ok |
| Mu/phiMn | 1.493 | 1.493 | +0.000 | ok |
| fps (ksi) | 254.3 | 254.3 | +0.0 | ok |
| Vu (kip) | 464.3 | 464.3 | -0.0 | ok |
| Vs req'd (kip) | 378.7 | 378.7 | +0.0 | ok |
| vuh (psi) | 604.6 | 604.6 | +0.0 | ok |
| ft any fibre (psi) | 3521 | 3521 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 6261 | 6261 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 5070 | 5070 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -3.34 | -3.34 | -0.00 | ok |
| total defl (in) | -11.87 | -11.87 | -0.00 | ok |
| losses (%) | 10.1 | 10.1 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-Inverted T strands top

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1274.4 | 1274.4 | -0.0 | ok |
| phiMn (kip-ft) | 492.5 | 492.5 | -0.0 | ok |
| Mu/phiMn | 2.578 | 2.578 | +0.000 | ok |
| fps (ksi) | 234.3 | 234.3 | +0.0 | ok |
| Vu (kip) | 101.9 | 102.0 | -0.0 | ok |
| Vs req'd (kip) | 6.9 | 6.9 | -0.0 | ok |
| vuh (psi) | 132.7 | 132.7 | -0.0 | ok |
| ft any fibre (psi) | 1522 | 1522 | -0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 2683 | 2683 | -0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 2316 | 2316 | -0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -2.16 | -2.16 | +0.00 | ok |
| total defl (in) | -5.56 | -5.56 | +0.00 | ok |
| losses (%) | 23.6 | 23.6 | -0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Inverted T top steel fy40

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3847.5 | 3847.5 | +0.0 | ok |
| phiMn (kip-ft) | 4780.3 | 4780.3 | -0.0 | ok |
| Mu/phiMn | 0.805 | 0.805 | +0.000 | ok |
| fps (ksi) | 254.2 | 254.2 | +0.0 | ok |
| Vu (kip) | 307.8 | 307.8 | +0.0 | ok |
| Vs req'd (kip) | 170.0 | 170.0 | +0.0 | ok |
| vuh (psi) | 400.8 | 400.8 | +0.0 | ok |
| ft any fibre (psi) | 894 | 894 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 3060 | 3060 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 2431 | 2431 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.32 | -0.32 | -0.00 | ok |
| total defl (in) | -1.33 | -1.33 | -0.00 | ok |
| losses (%) | 11.6 | 11.6 | -0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-Inverted T top steel fy75

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3847.5 | 3847.5 | +0.0 | ok |
| phiMn (kip-ft) | 4780.3 | 4780.3 | -0.0 | ok |
| Mu/phiMn | 0.805 | 0.805 | +0.000 | ok |
| fps (ksi) | 254.2 | 254.2 | +0.0 | ok |
| Vu (kip) | 307.8 | 307.8 | +0.0 | ok |
| Vs req'd (kip) | 170.0 | 170.0 | +0.0 | ok |
| vuh (psi) | 400.8 | 400.8 | +0.0 | ok |
| ft any fibre (psi) | 894 | 894 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 3060 | 3060 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 2431 | 2431 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.32 | -0.32 | -0.00 | ok |
| total defl (in) | -1.33 | -1.33 | -0.00 | ok |
| losses (%) | 11.6 | 11.6 | -0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-Inverted T top steel

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3847.5 | 3847.5 | +0.0 | ok |
| phiMn (kip-ft) | 4780.3 | 4780.3 | -0.0 | ok |
| Mu/phiMn | 0.805 | 0.805 | +0.000 | ok |
| fps (ksi) | 254.2 | 254.2 | +0.0 | ok |
| Vu (kip) | 307.8 | 307.8 | +0.0 | ok |
| Vs req'd (kip) | 170.0 | 170.0 | +0.0 | ok |
| vuh (psi) | 400.8 | 400.8 | +0.0 | ok |
| ft any fibre (psi) | 894 | 894 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 3060 | 3060 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 2431 | 2431 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.32 | -0.32 | -0.00 | ok |
| total defl (in) | -1.33 | -1.33 | -0.00 | ok |
| losses (%) | 11.6 | 11.6 | -0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.102e+05 | 2.102e+05 | +0.0009974 | ok - worst: start, 1.2D + 0.5W + 1.6R (suction) |
| Vu sustained (lb) | 2.102e+05 | 2.102e+05 | +0.0009974 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| service reaction (lb) | 1.752e+05 | 1.752e+05 | +0.0008312 | ok - worst: start, 1.4D |
| Nu (lb) | 4.204e+04 | 4.204e+04 | +0.0001995 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| A1 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| Cr | 0.6463 | 0.6463 | -3.761e-10 | ok - worst: start, 1.2D + 1.0L + 1.0W + 0.5R |
| phiBn (lb) | 6.77e+05 | 6.77e+05 | -0.0003939 | ok - worst: start, 1.2D + 1.0L + 1.0W + 0.5R |
| Utilization | -3.574 | -3.574 | +1.696e-08 | ok - worst: start, 0.9D + 1.0W (suction) |
| Acr vertical crack (in2) | 1800 | 1800 | -4e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 840 | 840 | -4.655e-10 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 1.374 | 1.374 | +6.519e-09 | ok - worst: start, 1.2D + 0.5W + 1.6R (suction) |
| An (in2) | 0.9342 | 0.9342 | +4.433e-09 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Ash (in2) | 0.5091 | 0.5091 | +2.416e-09 | ok - worst: start, 0.9D + 1.0W (suction) |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 8000 | 8000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-Inverted T top strands overhang hogging 96

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 921.2 | 921.2 | +0.0 | ok |
| phiMn (kip-ft) | -1712.9 | -1712.9 | +0.0 | ok |
| Mu/phiMn | 1.905 | 1.905 | +0.000 | ok |
| fps (ksi) | 175.4 | 175.4 | -0.0 | ok |
| Vu (kip) | 448.3 | 448.3 | +0.0 | ok |
| Vs req'd (kip) | 304.7 | 304.7 | +0.0 | ok |
| vuh (psi) | 294.0 | 294.0 | +0.0 | ok |
| ft any fibre (psi) | 1530 | 1530 | +0 | ok |
| ft Class U limit (psi) | 474 | 474 | +0 | ok |
| ft Class T limit (psi) | 759 | 759 | +0 | ok |
| fc total (psi) | 3095 | 3095 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 2235 | 2235 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.21 | -0.21 | -0.00 | ok |
| total defl (in) | -0.79 | -0.79 | -0.00 | ok |
| losses (%) | 13.9 | 13.9 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| delta fps (hogging points) | 0.00% | ok |
| Icr (hogging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Inverted T topping offset

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3808.8 | 3808.8 | +0.0 | ok |
| phiMn (kip-ft) | 4323.4 | 4323.4 | +0.0 | ok |
| Mu/phiMn | 0.881 | 0.881 | -0.000 | ok |
| fps (ksi) | 249.0 | 249.0 | +0.0 | ok |
| Vu (kip) | 304.7 | 304.7 | +0.0 | ok |
| Vs req'd (kip) | 165.9 | 165.9 | +0.0 | ok |
| vuh (psi) | 396.8 | 396.8 | +0.0 | ok |
| ft any fibre (psi) | 959 | 959 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 3264 | 3264 | -0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 2479 | 2479 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.41 | -0.41 | -0.00 | ok |
| total defl (in) | -1.45 | -1.45 | -0.00 | ok |
| losses (%) | 11.6 | 11.6 | -0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.01% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-Inverted T torsion ACI

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3847.5 | 3847.5 | +0.0 | ok |
| phiMn (kip-ft) | 4758.9 | 4758.9 | -0.0 | ok |
| Mu/phiMn | 0.808 | 0.808 | +0.000 | ok |
| fps (ksi) | 253.7 | 253.7 | +0.0 | ok |
| Vu (kip) | 307.8 | 307.8 | +0.0 | ok |
| Vs req'd (kip) | 170.0 | 170.0 | +0.0 | ok |
| vuh (psi) | 400.8 | 400.8 | +0.0 | ok |
| ft any fibre (psi) | 917 | 917 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 3129 | 3129 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 2493 | 2493 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.33 | -0.33 | -0.00 | ok |
| total defl (in) | -1.39 | -1.39 | -0.00 | ok |
| losses (%) | 11.5 | 11.5 | -0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (ACI, Eriksson Ao) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-Inverted T untopped Dnc point loads

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 5693.4 | 5693.3 | +0.1 (+0.0%) | ok |
| phiMn (kip-ft) | 3589.3 | 3589.3 | +0.0 | ok |
| Mu/phiMn | 1.586 | 1.586 | +0.000 | ok |
| fps (ksi) | 245.7 | 245.7 | +0.0 | ok |
| Vu (kip) | 370.8 | 370.8 | +0.0 | ok |
| Vs req'd (kip) | 277.6 | 277.6 | +0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 2961 | 2961 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 6148 | 6148 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 4328 | 4328 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -2.56 | -2.56 | -0.00 | ok |
| total defl (in) | -6.53 | -6.53 | -0.00 | ok |
| losses (%) | 10.6 | 10.6 | -0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.07% | ok |
| in-place stresses | 0.09% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 1 | KNOWN |
| delta fps (crack-control points) | 0.01% | ok |
| crack spacing limit | 0.01% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.05% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.05% | ok |
| Icr (cracked points) | 0.20% | KNOWN |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.01% | ok |
| Vci along member (every combination) | 0.09% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-Inverted T untopped overhang96 dnc31

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 4869.2 | 4869.2 | +0.0 | ok |
| phiMn (kip-ft) | -435.6 | -435.6 | +0.0 | ok |
| Mu/phiMn | 1.793 | 1.793 | +0.000 | ok |
| fps (ksi) | 130.2 | 130.2 | -0.0 | ok |
| Vu (kip) | 525.2 | 525.2 | +0.0 | ok |
| Vs req'd (kip) | 343.7 | 343.7 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 2385 | 2385 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 5389 | 5389 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 4603 | 4603 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.71 | -0.71 | -0.00 | ok |
| total defl (in) | -3.79 | -3.79 | -0.00 | ok |
| losses (%) | 11.0 | 11.0 | -0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| delta fps (hogging points) | 0.00% | ok |
| Icr (hogging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-Inverted T untopped top strands 0.15

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3744.4 | 3744.4 | -0.0 | ok |
| phiMn (kip-ft) | 3702.1 | 3702.1 | -0.0 | ok |
| Mu/phiMn | 1.011 | 1.011 | +0.000 | ok |
| fps (ksi) | 239.8 | 239.8 | -0.0 | ok |
| Vu (kip) | 299.5 | 299.5 | +0.0 | ok |
| Vs req'd (kip) | 159.0 | 159.0 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 1068 | 1068 | -0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 3535 | 3535 | -0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 2304 | 2304 | -0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.66 | -0.66 | +0.00 | ok |
| total defl (in) | -1.38 | -1.38 | +0.00 | ok |
| losses (%) | 12.2 | 12.2 | +0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Inverted T untopped

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3744.4 | 3744.4 | -0.0 | ok |
| phiMn (kip-ft) | 3616.7 | 3616.7 | -0.0 | ok |
| Mu/phiMn | 1.035 | 1.035 | +0.000 | ok |
| fps (ksi) | 244.9 | 244.9 | -0.0 | ok |
| Vu (kip) | 299.5 | 299.5 | +0.0 | ok |
| Vs req'd (kip) | 159.0 | 159.0 | +0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 1128 | 1128 | -0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 3735 | 3735 | -0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 2505 | 2505 | -0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.71 | -0.71 | +0.00 | ok |
| total defl (in) | -1.61 | -1.61 | +0.00 | ok |
| losses (%) | 11.7 | 11.7 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 1.515e+05 | 1.515e+05 | -0.0005063 | ok - worst: end, 0.9D + 1.0W (suction) |
| Vu sustained (lb) | 1.515e+05 | 1.515e+05 | -0.0005063 | ok - worst: end, 0.9D + 1.0W |
| service reaction (lb) | 1.683e+05 | 1.683e+05 | -0.0005626 | ok - worst: end, 1.4D |
| Nu (lb) | 4.039e+04 | 4.039e+04 | -0.000135 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| A1 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| Cr | 0.6497 | 0.6497 | +4.828e-10 | ok - worst: end, 1.2D + 1.0L + 1.0W + 0.5R |
| phiBn (lb) | 6.805e+05 | 6.805e+05 | +0.0005058 | ok - worst: end, 1.2D + 1.0L + 1.0W + 0.5R |
| Utilization | -2.79 | -2.79 | -9.326e-09 | ok - worst: end, 1.2D + 0.5W + 1.6R (suction) |
| Acr vertical crack (in2) | 1600 | 1600 | +5.343e-10 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 840 | 840 | +2.806e-10 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.99 | 0.99 | -3.309e-09 | ok - worst: end, 0.9D + 1.0W (suction) |
| An (in2) | 0.8976 | 0.8976 | -3e-09 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Ash (in2) | 0.4892 | 0.4892 | -1.635e-09 | ok - worst: end, 0.9D + 1.0W (suction) |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 8000 | 8000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-Inverted T user points

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3847.5 | 3847.5 | -0.0 | ok |
| phiMn (kip-ft) | 4758.9 | 4758.9 | -0.0 | ok |
| Mu/phiMn | 0.808 | 0.808 | -0.000 | ok |
| fps (ksi) | 253.7 | 253.7 | +0.0 | ok |
| Vu (kip) | 307.8 | 307.8 | -0.0 | ok |
| Vs req'd (kip) | 170.0 | 170.0 | -0.0 | ok |
| vuh (psi) | 400.8 | 400.8 | -0.0 | ok |
| ft any fibre (psi) | 917 | 917 | -0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 3129 | 3129 | -0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 2493 | 2493 | -0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.33 | -0.33 | +0.00 | ok |
| total defl (in) | -1.39 | -1.39 | +0.00 | ok |
| losses (%) | 11.5 | 11.5 | +0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Inverted T

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3847.5 | 3847.5 | +0.0 | ok |
| phiMn (kip-ft) | 4758.9 | 4758.9 | -0.0 | ok |
| Mu/phiMn | 0.808 | 0.808 | +0.000 | ok |
| fps (ksi) | 253.7 | 253.7 | +0.0 | ok |
| Vu (kip) | 307.8 | 307.8 | +0.0 | ok |
| Vs req'd (kip) | 170.0 | 170.0 | +0.0 | ok |
| vuh (psi) | 400.8 | 400.8 | +0.0 | ok |
| ft any fibre (psi) | 917 | 917 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 3129 | 3129 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 2493 | 2493 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.33 | -0.33 | -0.00 | ok |
| total defl (in) | -1.39 | -1.39 | -0.00 | ok |
| losses (%) | 11.5 | 11.5 | -0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.102e+05 | 2.102e+05 | +0.0009974 | ok - worst: start, 1.2D + 0.5W + 1.6R (suction) |
| Vu sustained (lb) | 2.102e+05 | 2.102e+05 | +0.0009974 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| service reaction (lb) | 1.752e+05 | 1.752e+05 | +0.0008312 | ok - worst: start, 1.4D |
| Nu (lb) | 4.204e+04 | 4.204e+04 | +0.0001995 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| A1 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| Cr | 0.6463 | 0.6463 | -3.761e-10 | ok - worst: start, 1.2D + 1.0L + 1.0W + 0.5R |
| phiBn (lb) | 6.77e+05 | 6.77e+05 | -0.0003939 | ok - worst: start, 1.2D + 1.0L + 1.0W + 0.5R |
| Utilization | -3.574 | -3.574 | +1.696e-08 | ok - worst: start, 0.9D + 1.0W (suction) |
| Acr vertical crack (in2) | 1800 | 1800 | -4e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 840 | 840 | -4.655e-10 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 1.374 | 1.374 | +6.519e-09 | ok - worst: start, 1.2D + 0.5W + 1.6R (suction) |
| An (in2) | 0.9342 | 0.9342 | +4.433e-09 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Ash (in2) | 0.5091 | 0.5091 | +2.416e-09 | ok - worst: start, 0.9D + 1.0W (suction) |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 8000 | 8000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-L Beam 26ft bars staggered and abutting

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 142.4 | 142.4 | +0.0 | ok |
| phiMn (kip-ft) | -337.2 | -337.2 | +0.0 | ok |
| Mu/phiMn | 0.275 | 0.275 | +0.000 | ok |
| fps (ksi) | 158.1 | 158.1 | +0.0 | ok |
| Vu (kip) | 31.7 | 31.7 | +0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 52.5 | 52.5 | +0.0 | ok |
| ft any fibre (psi) | 406 | 406 | +0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 1433 | 1433 | +0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 1388 | 1388 | +0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.00 | -0.00 | -0.00 | ok |
| total defl (in) | -0.32 | -0.32 | -0.00 | ok |
| losses (%) | 16.8 | 16.8 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (hogging points) | 0.00% | ok |
| Icr (hogging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.592e+04 | 2.592e+04 | +0.007029 | ok - worst: start, 1.4D |
| Vu sustained (lb) | 2.592e+04 | 2.592e+04 | +0.007029 | ok - worst: start, 1.4D |
| service reaction (lb) | 1.851e+04 | 1.851e+04 | +0.005021 | ok - worst: start, 1.4D |
| Nu (lb) | 5184 | 5184 | +0.001406 | ok - worst: start, 1.4D |
| A1 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| Cr | 0.6886 | 0.6886 | -1.243e-08 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 5.41e+05 | 5.41e+05 | -0.009767 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Utilization | -25.36 | -25.36 | +6.876e-06 | ok - worst: start, 0.9D + 1.0W |
| Acr vertical crack (in2) | 1066 | 1066 | -2.6e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 546 | 546 | -1.534e-10 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.1694 | 0.1694 | +4.594e-08 | ok - worst: start, 1.4D |
| An (in2) | 0.1152 | 0.1152 | +3.124e-08 | ok - worst: start, 1.4D |
| Ash (in2) | 0.07175 | 0.07175 | +1.946e-08 | ok - worst: start, 1.2D + 0.5W + 1.6R |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 6000 | 6000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-L Beam 26ft top bars spacing and pair

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 142.4 | 142.4 | -0.0 | ok |
| phiMn (kip-ft) | -375.2 | -375.2 | +0.0 | ok |
| Mu/phiMn | 0.247 | 0.247 | +0.000 | ok |
| fps (ksi) | 155.9 | 155.9 | +0.0 | ok |
| Vu (kip) | 31.7 | 31.7 | +0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 52.5 | 52.5 | -0.0 | ok |
| ft any fibre (psi) | 406 | 406 | +0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 1433 | 1433 | +0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 1388 | 1388 | +0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.00 | -0.00 | +0.00 | ok |
| total defl (in) | -0.32 | -0.32 | -0.00 | ok |
| losses (%) | 16.8 | 16.8 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (hogging points) | 0.00% | ok |
| Icr (hogging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.222e+04 | 2.222e+04 | -0.001755 | ok - worst: start, 1.2D + 0.5W + 1.6R |
| Vu sustained (lb) | 2.222e+04 | 2.222e+04 | -0.001755 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| service reaction (lb) | 1.851e+04 | 1.851e+04 | -0.001462 | ok - worst: start, 1.4D |
| Nu (lb) | 5184 | 5184 | -0.0004094 | ok - worst: start, 1.4D |
| A1 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| Cr | 0.6886 | 0.6886 | -7.051e-09 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 5.41e+05 | 5.41e+05 | -0.00554 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Utilization | -19.02 | -19.02 | -1.502e-06 | ok - worst: start, 1.2D + 0.5W + 1.6R |
| Acr vertical crack (in2) | 1066 | 1066 | -2.6e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 546 | 546 | -1.534e-10 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.1452 | 0.1452 | -1.147e-08 | ok - worst: start, 1.2D + 0.5W + 1.6R |
| An (in2) | 0.09875 | 0.09875 | -7.799e-09 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Ash (in2) | 0.07175 | 0.07175 | -5.667e-09 | ok - worst: start, 1.2D + 0.5W + 1.6R |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 6000 | 6000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-L Beam 36ft heavy fy75 ties fy40

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1635.5 | 1635.5 | -0.0 | ok |
| phiMn (kip-ft) | 3659.4 | 3659.4 | +0.0 | ok |
| Mu/phiMn | 0.445 | 0.445 | -0.000 | ok |
| fps (ksi) | 250.4 | 250.4 | +0.0 | ok |
| Vu (kip) | 181.7 | 181.7 | +0.0 | ok |
| Vs req'd (kip) | 159.1 | 159.1 | -0.0 | ok |
| vuh (psi) | 236.6 | 236.6 | -0.0 | ok |
| ft any fibre (psi) | 361 | 361 | -0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 1648 | 1648 | -0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 1648 | 1648 | -0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.06 | -0.06 | +0.00 | ok |
| total defl (in) | 0.00 | 0.00 | -0.00 | ok |
| losses (%) | 16.5 | 16.5 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.01% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-L Beam 36ft heavy

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1635.5 | 1635.5 | -0.0 | ok |
| phiMn (kip-ft) | 3659.4 | 3659.4 | +0.0 | ok |
| Mu/phiMn | 0.445 | 0.445 | -0.000 | ok |
| fps (ksi) | 250.4 | 250.4 | +0.0 | ok |
| Vu (kip) | 181.7 | 181.7 | +0.0 | ok |
| Vs req'd (kip) | 159.1 | 159.1 | -0.0 | ok |
| vuh (psi) | 236.6 | 236.6 | -0.0 | ok |
| ft any fibre (psi) | 361 | 361 | -0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 1648 | 1648 | -0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 1648 | 1648 | -0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.06 | -0.06 | +0.00 | ok |
| total defl (in) | 0.00 | 0.00 | -0.00 | ok |
| losses (%) | 16.5 | 16.5 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.01% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-L Beam 50ft untopped dnc x2.9 wind uplift 40

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 4154.8 | 4154.7 | +0.0 | ok |
| phiMn (kip-ft) | 3570.9 | 3570.9 | +0.0 | ok |
| Mu/phiMn | 1.163 | 1.163 | +0.000 | ok |
| fps (ksi) | 247.4 | 247.4 | -0.0 | ok |
| Vu (kip) | 332.4 | 332.4 | +0.0 | ok |
| Vs req'd (kip) | 365.0 | 365.0 | +0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 2264 | 2264 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 4632 | 4632 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 3647 | 3647 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -1.28 | -1.28 | -0.00 | ok |
| total defl (in) | -4.60 | -4.60 | -0.00 | ok |
| losses (%) | 10.1 | 10.1 | -0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.02% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.06% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.02% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.01% | ok |
| Icr (cracked points) | 0.06% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-L Beam 58ft end debond point fraction

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3120.0 | 3120.0 | +0.0 | ok |
| phiMn (kip-ft) | 3847.2 | 3847.2 | +0.0 | ok |
| Mu/phiMn | 0.803 | 0.803 | -0.000 | ok |
| fps (ksi) | 252.1 | 252.1 | -0.0 | ok |
| Vu (kip) | 215.2 | 215.2 | -0.0 | ok |
| Vs req'd (kip) | 188.3 | 188.3 | -0.0 | ok |
| vuh (psi) | 280.2 | 280.2 | -0.0 | ok |
| ft any fibre (psi) | 884 | 884 | +0 | ok |
| ft Class U limit (psi) | 750 | 750 | +0 | ok |
| ft Class T limit (psi) | 1200 | 1200 | +0 | ok |
| fc total (psi) | 2818 | 2818 | +0 | ok |
| fc total limit (psi) | 6000 | 6000 | +0 | ok |
| fc sustained (psi) | 2179 | 2179 | +0 | ok |
| fc sustained limit (psi) | 4500 | 4500 | +0 | ok |
| live defl (in) | -0.43 | -0.43 | -0.00 | ok |
| total defl (in) | -1.75 | -1.75 | -0.00 | ok |
| losses (%) | 10.7 | 10.7 | -0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 1.76e+05 | 1.76e+05 | +0.01727 | ok - worst: end, 1.4D |
| Vu sustained (lb) | 1.76e+05 | 1.76e+05 | +0.01727 | ok - worst: end, 1.4D |
| service reaction (lb) | 1.257e+05 | 1.257e+05 | +0.01233 | ok - worst: end, 1.4D |
| Nu (lb) | 3.52e+04 | 3.52e+04 | +0.003454 | ok - worst: end, 1.4D |
| A1 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| Cr | 0.637 | 0.637 | -6.981e-10 | ok - worst: end, 1.2D + 1.0L + 1.0W + 0.5R |
| phiBn (lb) | 8.342e+05 | 8.342e+05 | -0.0009141 | ok - worst: end, 1.2D + 1.0L + 1.0W + 0.5R |
| Utilization | -4.001 | -4.001 | +3.926e-07 | ok - worst: end, 1.4D |
| Acr vertical crack (in2) | 1440 | 1440 | -3.2e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 672 | 672 | -7.401e-11 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 1.15 | 1.15 | +1.129e-07 | ok - worst: end, 1.4D |
| An (in2) | 0.7822 | 0.7822 | +7.675e-08 | ok - worst: end, 1.4D |
| Ash (in2) | 0.5684 | 0.5684 | +5.577e-08 | ok - worst: end, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 1e+04 | 1e+04 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-L Beam 60ft dnc15 overhang72 dnc14

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3535.9 | 3535.9 | -0.0 | ok |
| phiMn (kip-ft) | 3820.2 | 3820.2 | +0.0 | ok |
| Mu/phiMn | 0.926 | 0.926 | -0.000 | ok |
| fps (ksi) | 251.1 | 251.1 | +0.0 | ok |
| Vu (kip) | 274.6 | 274.6 | -0.0 | ok |
| Vs req'd (kip) | 264.2 | 264.2 | -0.0 | ok |
| vuh (psi) | 330.8 | 330.8 | -0.0 | ok |
| ft any fibre (psi) | 1445 | 1445 | -0 | ok |
| ft Class U limit (psi) | 627 | 627 | +0 | ok |
| ft Class T limit (psi) | 1004 | 1004 | +0 | ok |
| fc total (psi) | 3537 | 3537 | -0 | ok |
| fc total limit (psi) | 4200 | 4200 | +0 | ok |
| fc sustained (psi) | 3090 | 3090 | -0 | ok |
| fc sustained limit (psi) | 3150 | 3150 | +0 | ok |
| live defl (in) | -0.64 | -0.64 | +0.00 | ok |
| total defl (in) | -3.34 | -3.34 | +0.00 | ok |
| losses (%) | 9.5 | 9.5 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| delta fps (hogging points) | 0.00% | ok |
| Icr (hogging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-L Beam 60ft fc7000 dnc15 suction -1400

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3763.6 | 3763.6 | +0.0 | ok |
| phiMn (kip-ft) | 3820.6 | 3820.6 | +0.0 | ok |
| Mu/phiMn | 0.985 | 0.985 | -0.000 | ok |
| fps (ksi) | 251.2 | 251.2 | +0.0 | ok |
| Vu (kip) | 250.9 | 250.9 | -0.0 | ok |
| Vs req'd (kip) | 254.5 | 254.5 | -0.0 | ok |
| vuh (psi) | 326.7 | 326.7 | -0.0 | ok |
| ft any fibre (psi) | 1598 | 1598 | +0 | ok |
| ft Class U limit (psi) | 627 | 627 | +0 | ok |
| ft Class T limit (psi) | 1004 | 1004 | +0 | ok |
| fc total (psi) | 3676 | 3676 | -0 | ok |
| fc total limit (psi) | 4200 | 4200 | +0 | ok |
| fc sustained (psi) | 3098 | 3098 | +0 | ok |
| fc sustained limit (psi) | 3150 | 3150 | +0 | ok |
| live defl (in) | -1.14 | -1.14 | -0.00 | ok |
| total defl (in) | -4.60 | -4.60 | -0.00 | ok |
| losses (%) | 9.1 | 9.1 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.01% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-L Beam 60ft fc7000 dnc15

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3763.6 | 3763.6 | +0.0 | ok |
| phiMn (kip-ft) | 3820.6 | 3820.6 | +0.0 | ok |
| Mu/phiMn | 0.985 | 0.985 | -0.000 | ok |
| fps (ksi) | 251.2 | 251.2 | +0.0 | ok |
| Vu (kip) | 250.9 | 250.9 | -0.0 | ok |
| Vs req'd (kip) | 254.5 | 254.5 | -0.0 | ok |
| vuh (psi) | 326.7 | 326.7 | -0.0 | ok |
| ft any fibre (psi) | 1598 | 1598 | +0 | ok |
| ft Class U limit (psi) | 627 | 627 | +0 | ok |
| ft Class T limit (psi) | 1004 | 1004 | +0 | ok |
| fc total (psi) | 3676 | 3676 | -0 | ok |
| fc total limit (psi) | 4200 | 4200 | +0 | ok |
| fc sustained (psi) | 3098 | 3098 | +0 | ok |
| fc sustained limit (psi) | 3150 | 3150 | +0 | ok |
| live defl (in) | -1.14 | -1.14 | -0.00 | ok |
| total defl (in) | -4.60 | -4.60 | -0.00 | ok |
| losses (%) | 9.1 | 9.1 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.01% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-L Beam 60ft fc7000

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3098.0 | 3098.0 | +0.0 | ok |
| phiMn (kip-ft) | 3819.4 | 3819.4 | +0.0 | ok |
| Mu/phiMn | 0.811 | 0.811 | -0.000 | ok |
| fps (ksi) | 251.0 | 251.0 | +0.0 | ok |
| Vu (kip) | 206.5 | 206.5 | -0.0 | ok |
| Vs req'd (kip) | 191.4 | 191.4 | -0.0 | ok |
| vuh (psi) | 268.9 | 268.9 | -0.0 | ok |
| ft any fibre (psi) | 823 | 823 | +0 | ok |
| ft Class U limit (psi) | 627 | 627 | +0 | ok |
| ft Class T limit (psi) | 1004 | 1004 | +0 | ok |
| fc total (psi) | 2746 | 2746 | +0 | ok |
| fc total limit (psi) | 4200 | 4200 | +0 | ok |
| fc sustained (psi) | 2168 | 2168 | +0 | ok |
| fc sustained limit (psi) | 3150 | 3150 | +0 | ok |
| live defl (in) | -0.51 | -0.51 | -0.00 | ok |
| total defl (in) | -2.14 | -2.14 | -0.00 | ok |
| losses (%) | 10.1 | 10.1 | -0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.01% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-L Beam 60ft untopped dead17

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 5011.0 | 5010.9 | +0.1 | ok |
| phiMn (kip-ft) | 3282.8 | 3282.8 | -0.0 | ok |
| Mu/phiMn | 1.526 | 1.526 | +0.000 | ok |
| fps (ksi) | 246.8 | 246.8 | +0.0 | ok |
| Vu (kip) | 302.1 | 302.1 | +0.0 | ok |
| Vs req'd (kip) | 317.9 | 317.9 | +0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 3034 | 3034 | +0 | ok |
| ft Class U limit (psi) | 627 | 627 | +0 | ok |
| ft Class T limit (psi) | 1004 | 1004 | +0 | ok |
| fc total (psi) | 5576 | 5576 | +0 | ok |
| fc total limit (psi) | 4200 | 4200 | +0 | ok |
| fc sustained (psi) | 3599 | 3599 | +0 | ok |
| fc sustained limit (psi) | 3150 | 3150 | +0 | ok |
| live defl (in) | -4.10 | -4.10 | -0.00 | ok |
| total defl (in) | -9.63 | -9.63 | -0.00 | ok |
| losses (%) | 9.1 | 9.1 | -0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.06% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.09% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.01% | ok |
| crack spacing limit | 0.01% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.01% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.02% | ok |
| Icr (cracked points) | 0.06% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-L Beam D8 48ft untopped pattern handling

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 2299.6 | 2299.6 | -0.0 | ok |
| phiMn (kip-ft) | 3332.4 | 3332.4 | -0.0 | ok |
| Mu/phiMn | 0.686 | 0.686 | +0.000 | ok |
| fps (ksi) | 246.8 | 246.8 | +0.0 | ok |
| Vu (kip) | 178.6 | 178.6 | +0.0 | ok |
| Vs req'd (kip) | 169.9 | 169.9 | +0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 357 | 357 | -0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 2151 | 2151 | -0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 1668 | 1668 | -0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.26 | -0.26 | +0.00 | ok |
| total defl (in) | -0.11 | -0.11 | +0.00 | ok |
| losses (%) | 13.7 | 13.7 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 1.2e+05 | 1.2e+05 | +0.0006169 | ok - worst: start, 1.2D + 1.6L + 0.5R (eccentric live on -e side only) |
| Vu sustained (lb) | 1.169e+05 | 1.169e+05 | +0.0005904 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| service reaction (lb) | 9.932e+04 | 9.932e+04 | +0.0005086 | ok - worst: start, 1.2D + 1.6L + 0.5R (eccentric live on -e side only) |
| Nu (lb) | 2.338e+04 | 2.338e+04 | +0.0001181 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| A1 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| Cr | 0.6513 | 0.6513 | -1.759e-10 | ok - worst: start, 1.2D + 1.0L + 1.0W + 0.5R |
| phiBn (lb) | 6.823e+05 | 6.823e+05 | -0.0001842 | ok - worst: start, 1.2D + 1.0L + 1.0W + 0.5R |
| Utilization | -4.772 | -4.772 | +2.428e-08 | ok - worst: start, 1.2D + 1.6L + 0.5R (eccentric live on -e side only) |
| Acr vertical crack (in2) | 1280 | 1280 | -1.41e-10 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 672 | 672 | -7.401e-11 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.784 | 0.784 | +4.032e-09 | ok - worst: start, 1.2D + 1.6L + 0.5R (eccentric live on -e side only) |
| An (in2) | 0.5195 | 0.5195 | +2.624e-09 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Ash (in2) | 0.3834 | 0.3834 | +1.958e-09 | ok - worst: start, 1.2D + 1.6L + 0.5R (eccentric live on -e side only) |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 8000 | 8000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-L Beam LT2 24ft debond 120 x15

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1359.7 | 1359.7 | -0.0 | ok |
| phiMn (kip-ft) | 1344.6 | 1344.6 | -0.0 | ok |
| Mu/phiMn | 0.758 | 0.758 | -0.000 | ok |
| fps (ksi) | 255.5 | 255.5 | -0.0 | ok |
| Vu (kip) | 190.6 | 190.6 | -0.0 | ok |
| Vs req'd (kip) | 187.1 | 187.1 | -0.0 | ok |
| vuh (psi) | 248.2 | 248.2 | -0.0 | ok |
| ft any fibre (psi) | 258 | 258 | -0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 727 | 727 | -0 | ok |
| fc total limit (psi) | 2400 | 2400 | +0 | ok |
| fc sustained (psi) | 964 | 964 | +0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.04 | -0.04 | +0.00 | ok |
| total defl (in) | -0.07 | -0.07 | +0.00 | ok |
| losses (%) | 12.6 | 12.6 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.01% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 1.906e+05 | 1.906e+05 | -0.2292 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Vu sustained (lb) | 7.082e+04 | 7.082e+04 | -0.0814 | ok - worst: end, 0.9D + 1.0W |
| service reaction (lb) | 1.388e+05 | 1.388e+05 | -0.1659 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Nu (lb) | 1.416e+04 | 1.416e+04 | -0.01628 | ok - worst: end, 0.9D + 1.0W |
| A1 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| Cr | 0.7355 | 0.7355 | -1.203e-08 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 5.778e+05 | 5.778e+05 | -0.009449 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Utilization | -3.031 | -3.031 | -3.596e-06 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Acr vertical crack (in2) | 1440 | 1440 | -3.2e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 672 | 672 | -7.401e-11 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 1.246 | 1.246 | -1.498e-06 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| An (in2) | 0.3147 | 0.3147 | -3.618e-07 | ok - worst: end, 0.9D + 1.0W |
| Ash (in2) | 0.4899 | 0.4899 | -5.825e-07 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 6000 | 6000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-L Beam N1 30ft two asym groups

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1524.5 | 1524.5 | -0.0 | ok |
| phiMn (kip-ft) | 2682.6 | 2682.6 | -0.0 | ok |
| Mu/phiMn | 0.568 | 0.568 | -0.000 | ok |
| fps (ksi) | 251.5 | 251.5 | +0.0 | ok |
| Vu (kip) | 178.3 | 178.3 | -0.0 | ok |
| Vs req'd (kip) | 157.4 | 157.4 | -0.0 | ok |
| vuh (psi) | 232.1 | 232.1 | -0.0 | ok |
| ft any fibre (psi) | 130 | 130 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 657 | 657 | -0 | ok |
| fc total limit (psi) | 2400 | 2400 | +0 | ok |
| fc sustained (psi) | 1306 | 1306 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.06 | -0.06 | +0.00 | ok |
| total defl (in) | -0.00 | 0.00 | -0.00 | ok |
| losses (%) | 13.5 | 13.5 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 1.783e+05 | 1.783e+05 | -0.1151 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Vu sustained (lb) | 7.502e+04 | 7.502e+04 | -0.04668 | ok - worst: start, 0.9D + 1.0W |
| service reaction (lb) | 1.323e+05 | 1.323e+05 | -0.0849 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Nu (lb) | 2.001e+04 | 2.001e+04 | -0.01245 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| A1 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| Cr | 0.7061 | 0.7061 | -5.721e-09 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 7.397e+05 | 7.397e+05 | -0.005993 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Utilization | -4.149 | -4.149 | -2.645e-06 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Acr vertical crack (in2) | 1440 | 1440 | -3.2e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 672 | 672 | -7.401e-11 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 1.165 | 1.165 | -7.522e-07 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| An (in2) | 0.4446 | 0.4446 | -2.766e-07 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Ash (in2) | 0.4734 | 0.4734 | -3.026e-07 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 8000 | 8000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-L Beam bearing

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 2108.0 | 2108.0 | +0.0 | ok |
| phiMn (kip-ft) | 3802.1 | 3802.1 | +0.0 | ok |
| Mu/phiMn | 0.550 | 0.550 | +0.000 | ok |
| fps (ksi) | 250.7 | 250.7 | +0.0 | ok |
| Vu (kip) | 170.4 | 170.4 | +0.0 | ok |
| Vs req'd (kip) | 137.4 | 137.4 | +0.0 | ok |
| vuh (psi) | 221.8 | 221.8 | +0.0 | ok |
| ft any fibre (psi) | 390 | 390 | -0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 1675 | 1675 | -0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 1675 | 1675 | -0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.14 | -0.14 | +0.00 | ok |
| total defl (in) | -0.13 | -0.13 | -0.00 | ok |
| losses (%) | 14.2 | 14.2 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (hogging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 1.205e+05 | 1.205e+05 | +0.0009886 | ok - worst: end, 1.2D + 0.5W + 1.6R (suction) |
| Vu sustained (lb) | 9.036e+04 | 9.036e+04 | +0.0007415 | ok - worst: end, 0.9D + 1.0W |
| service reaction (lb) | 1.004e+05 | 1.004e+05 | +0.0008238 | ok - worst: end, 1.4D |
| Nu (lb) | 4.518e+04 | 4.518e+04 | +0.0003707 | ok - worst: end, 0.9D + 1.0W |
| A1 (in2) | 100 | 100 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 100 | 100 | +0 | ok - worst: start, 1.4D |
| Cr | 0.334 | 0.334 | -1.438e-09 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 1.476e+05 | 1.476e+05 | -0.0006357 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Utilization | -1.084 | -1.084 | +9.174e-09 | ok - worst: start, 0.9D + 1.0W |
| Acr vertical crack (in2) | 1440 | 1440 | -3.2e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 672 | 672 | -7.401e-11 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.9187 | 0.9187 | +7.538e-09 | ok - worst: end, 1.4D |
| An (in2) | 1.339 | 1.339 | +1.098e-08 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Ash (in2) | 0.469 | 0.469 | +3.848e-09 | ok - worst: end, 0.9D + 1.0W (suction) |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 8000 | 8000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | True | True | same | ok |
| confinement required | False | False | same | ok |

## T-L Beam bottom row 0.5in pull 0.55

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 2603.2 | 2603.2 | +0.0 | ok |
| phiMn (kip-ft) | 3383.9 | 3383.9 | +0.0 | ok |
| Mu/phiMn | 0.769 | 0.769 | +0.000 | ok |
| fps (ksi) | 251.5 | 251.5 | +0.0 | ok |
| Vu (kip) | 189.3 | 189.3 | +0.0 | ok |
| Vs req'd (kip) | 168.4 | 168.4 | +0.0 | ok |
| vuh (psi) | 246.5 | 246.5 | +0.0 | ok |
| ft any fibre (psi) | 803 | 803 | +0 | ok |
| ft Class U limit (psi) | 627 | 627 | +0 | ok |
| ft Class T limit (psi) | 1004 | 1004 | +0 | ok |
| fc total (psi) | 2418 | 2418 | +0 | ok |
| fc total limit (psi) | 4200 | 4200 | +0 | ok |
| fc sustained (psi) | 1931 | 1931 | +0 | ok |
| fc sustained limit (psi) | 3150 | 3150 | +0 | ok |
| live defl (in) | -0.38 | -0.38 | -0.00 | ok |
| total defl (in) | -1.71 | -1.71 | -0.00 | ok |
| losses (%) | 8.5 | 8.5 | -0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-L Beam compression bars overhang

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1797.1 | 1797.1 | +0.0 | ok |
| phiMn (kip-ft) | 2226.2 | 2226.2 | +0.0 | ok |
| Mu/phiMn | 0.783 | 0.783 | +0.000 | ok |
| fps (ksi) | 226.4 | 226.4 | +0.0 | ok |
| Vu (kip) | 154.9 | 154.9 | +0.0 | ok |
| Vs req'd (kip) | 106.4 | 106.4 | +0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 572 | 572 | -0 | ok |
| ft Class U limit (psi) | 474 | 474 | +0 | ok |
| ft Class T limit (psi) | 759 | 759 | +0 | ok |
| fc total (psi) | 1707 | 1707 | -0 | ok |
| fc total limit (psi) | 2400 | 2400 | +0 | ok |
| fc sustained (psi) | 1702 | 1702 | -0 | ok |
| fc sustained limit (psi) | 1800 | 1800 | +0 | ok |
| live defl (in) | -0.22 | -0.22 | -0.00 | ok |
| total defl (in) | -0.24 | -0.24 | +0.00 | ok |
| losses (%) | 17.7 | 17.7 | -0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (hogging points) | 0.00% | ok |
| Icr (hogging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-L Beam dapped

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 2151.4 | 2151.4 | +0.0 | ok |
| phiMn (kip-ft) | 3815.9 | 3815.9 | +0.0 | ok |
| Mu/phiMn | 0.560 | 0.560 | -0.000 | ok |
| fps (ksi) | 250.7 | 250.7 | +0.0 | ok |
| Vu (kip) | 172.1 | 172.1 | +0.0 | ok |
| Vs req'd (kip) | 139.7 | 139.7 | +0.0 | ok |
| vuh (psi) | 224.1 | 224.1 | +0.0 | ok |
| ft any fibre (psi) | 343 | 343 | -0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 1703 | 1703 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 1640 | 1640 | -0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.15 | -0.15 | +0.00 | ok |
| total defl (in) | -0.18 | -0.18 | -0.00 | ok |
| losses (%) | 14.1 | 14.1 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.01% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| dap | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| start: Vu (lb) | 1.721e+05 | 1.721e+05 | +0.0004082 | ok |
| start: Nu (lb) | 2.84e+04 | 2.84e+04 | +0.0001052 | ok |
| start: nib h (in) | 26 | 26 | +0 | ok |
| start: d (in) | 25.06 | 25.06 | +0 | ok |
| start: bn (in) | 24 | 24 | +0 | ok |
| start: mu | 1.4 | 1.4 | +0 | ok |
| start: mu_e | 3.4 | 3.4 | +0 | ok |
| start: fc (psi) | 8000 | 8000 | +0 | ok |
| start: fy (psi) | 6e+04 | 6e+04 | +0 | ok |
| start: An req (in2) | 0.6311 | 0.6311 | +2.338e-09 | ok |
| start: As flexure req (in2) | 0.9504 | 0.9504 | +3.127e-09 | ok |
| start: As shear req (in2) | 1.381 | 1.381 | +4.117e-09 | ok |
| start: Ah req (in2) | 0.375 | 0.375 | +8.893e-10 | ok |
| start: Ash req (in2) | 3.825 | 3.825 | +9.071e-09 | ok |
| start: Av req (in2) | 1.016 | 1.016 | +4.536e-09 | ok |
| start: phiVn (kip) | 143.3 | 143.3 | +2.441e-07 | ok |
| start: phiVn thin-web limit (kip) | 0 | 0 | +0 | ok |
| start: As provided (in2) | 0.31 | 0.31 | +0 | ok |
| start: Ah provided (in2) | 0.8 | 0.8 | +0 | ok |
| start: Ash provided (in2) | 0.6 | 0.6 | +0 | ok |
| start: Av provided (in2) | 0.31 | 0.31 | +0 | ok |
| start: As crack location (in) | 14.94 | 14.94 | +0 | ok |
| start: Ash crack location (in) | 0.4375 | 0.4375 | +0 | ok |
| start: As development (in) | 38.15 | 38.15 | -7.105e-15 | ok |
| start: Ah development (in) | 11.74 | 11.74 | +0 | ok |
| start: Ash development (in) | 11.74 | 11.74 | +0 | ok |
| start: As utilization | 4.455 | 4.455 | +1.328e-08 | ok - Eriksson's unrounded required / provided (shown 4.45) |
| start: Ah utilization | 0.4687 | 0.4687 | +1.112e-09 | ok - Eriksson's unrounded required / provided (shown 0.47) |
| start: Ash utilization | 6.375 | 6.375 | +1.512e-08 | ok - Eriksson's unrounded required / provided (shown 6.37) |
| start: Av utilization | 3.276 | 3.276 | +1.463e-08 | ok - Eriksson's unrounded required / provided (shown 3.28) |
| start: shear utilization | 1.201 | 1.201 | +8.023e-10 | ok - Eriksson's unrounded required / provided (shown 1.20) |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 1.217e+05 | 1.217e+05 | +0.0004509 | ok - worst: start, 1.2D + 0.5W + 1.6R (suction) |
| Vu sustained (lb) | 1.217e+05 | 1.217e+05 | +0.0004509 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| service reaction (lb) | 1.014e+05 | 1.014e+05 | +0.0003758 | ok - worst: start, 1.4D |
| Nu (lb) | 2.84e+04 | 2.84e+04 | +0.0001052 | ok - worst: start, 1.4D |
| A1 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| Cr | 0.637 | 0.637 | -3.952e-10 | ok - worst: start, 1.2D + 1.0L + 1.0W + 0.5R |
| phiBn (lb) | 6.673e+05 | 6.673e+05 | -0.000414 | ok - worst: start, 1.2D + 1.0L + 1.0W + 0.5R |
| Utilization | -4.629 | -4.629 | +1.715e-08 | ok - worst: start, 1.2D + 0.5W + 1.6R (suction) |
| Acr vertical crack (in2) | 1440 | 1440 | -3.2e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 672 | 672 | -7.401e-11 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.7955 | 0.7955 | +2.947e-09 | ok - worst: start, 1.2D + 0.5W + 1.6R (suction) |
| An (in2) | 0.6311 | 0.6311 | +2.338e-09 | ok - worst: start, 1.4D |
| Ash (in2) | 0.2948 | 0.2948 | +1.092e-09 | ok - worst: start, 0.9D + 1.0W (suction) |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 8000 | 8000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-L Beam flange36 stale eccentricity

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 2169.4 | 2169.4 | +0.0 | ok |
| phiMn (kip-ft) | 3820.0 | 3820.0 | +0.0 | ok |
| Mu/phiMn | 0.564 | 0.564 | +0.000 | ok |
| fps (ksi) | 250.9 | 250.9 | +0.0 | ok |
| Vu (kip) | 173.5 | 173.5 | +0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 226.0 | 226.0 | +0.0 | ok |
| ft any fibre (psi) | 291 | 291 | -0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 1735 | 1735 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 1516 | 1516 | -0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.14 | -0.14 | +0.00 | ok |
| total defl (in) | -0.26 | -0.26 | -0.00 | ok |
| losses (%) | 13.1 | 13.1 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.01% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (ACI, Eriksson Ao) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-L Beam humid50 fci3500

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 2151.4 | 2151.4 | +0.0 | ok |
| phiMn (kip-ft) | 3807.5 | 3807.5 | +0.0 | ok |
| Mu/phiMn | 0.561 | 0.561 | +0.000 | ok |
| fps (ksi) | 250.3 | 250.3 | +0.0 | ok |
| Vu (kip) | 172.1 | 172.1 | +0.0 | ok |
| Vs req'd (kip) | 139.7 | 139.7 | +0.0 | ok |
| vuh (psi) | 224.1 | 224.1 | +0.0 | ok |
| ft any fibre (psi) | 340 | 340 | -0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 1721 | 1721 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 1596 | 1596 | -0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.15 | -0.15 | -0.00 | ok |
| total defl (in) | -0.05 | -0.05 | -0.00 | ok |
| losses (%) | 16.0 | 16.0 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.01% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-L Beam ledge16 dnc15

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3783.8 | 3783.8 | +0.0 | ok |
| phiMn (kip-ft) | 3820.9 | 3820.9 | +0.0 | ok |
| Mu/phiMn | 0.990 | 0.990 | +0.000 | ok |
| fps (ksi) | 251.3 | 251.3 | +0.0 | ok |
| Vu (kip) | 252.3 | 252.3 | +0.0 | ok |
| Vs req'd (kip) | 255.9 | 255.9 | +0.0 | ok |
| vuh (psi) | 328.5 | 328.5 | +0.0 | ok |
| ft any fibre (psi) | 1625 | 1625 | +0 | ok |
| ft Class U limit (psi) | 627 | 627 | +0 | ok |
| ft Class T limit (psi) | 1004 | 1004 | +0 | ok |
| fc total (psi) | 3698 | 3698 | +0 | ok |
| fc total limit (psi) | 4200 | 4200 | +0 | ok |
| fc sustained (psi) | 3119 | 3119 | +0 | ok |
| fc sustained limit (psi) | 3150 | 3150 | +0 | ok |
| live defl (in) | -1.15 | -1.15 | -0.00 | ok |
| total defl (in) | -4.63 | -4.63 | -0.00 | ok |
| losses (%) | 8.8 | 8.8 | -0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.01% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-L Beam overhang

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1855.9 | 1855.9 | +0.0 | ok |
| phiMn (kip-ft) | 3798.2 | 3798.2 | +0.0 | ok |
| Mu/phiMn | 0.486 | 0.486 | +0.000 | ok |
| fps (ksi) | 250.5 | 250.5 | +0.0 | ok |
| Vu (kip) | 160.0 | 160.0 | +0.0 | ok |
| Vs req'd (kip) | 92.2 | 92.2 | +0.0 | ok |
| vuh (psi) | 196.7 | 196.7 | +0.0 | ok |
| ft any fibre (psi) | 612 | 612 | -0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 1848 | 1848 | -0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 1844 | 1844 | -0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.11 | -0.11 | -0.00 | ok |
| total defl (in) | -0.22 | -0.22 | +0.00 | ok |
| losses (%) | 15.2 | 15.2 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (hogging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-L Beam point loads

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 2980.9 | 2980.9 | -0.0 | ok |
| phiMn (kip-ft) | 3767.6 | 3767.6 | -0.0 | ok |
| Mu/phiMn | 0.786 | 0.786 | -0.000 | ok |
| fps (ksi) | 251.0 | 251.0 | -0.0 | ok |
| Vu (kip) | 233.0 | 233.0 | -0.0 | ok |
| Vs req'd (kip) | 195.6 | 195.6 | -0.0 | ok |
| vuh (psi) | 303.3 | 303.3 | -0.0 | ok |
| ft any fibre (psi) | 572 | 572 | -0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 2286 | 2286 | -0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 1624 | 1624 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.29 | -0.29 | +0.00 | ok |
| total defl (in) | -0.53 | -0.53 | +0.00 | ok |
| losses (%) | 13.2 | 13.2 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.03% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.01% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.05% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.03% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.04% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.02% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-L Beam stem eccentricity 0 location 2

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 2989.9 | 2989.9 | +0.0 | ok |
| phiMn (kip-ft) | 3769.3 | 3769.3 | -0.0 | ok |
| Mu/phiMn | 0.788 | 0.788 | +0.000 | ok |
| fps (ksi) | 251.1 | 251.1 | +0.0 | ok |
| Vu (kip) | 233.7 | 233.7 | -0.0 | ok |
| Vs req'd (kip) | 196.2 | 196.2 | -0.0 | ok |
| vuh (psi) | 304.3 | 304.3 | -0.0 | ok |
| ft any fibre (psi) | 563 | 563 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 2297 | 2297 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 1560 | 1560 | -0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.28 | -0.28 | -0.00 | ok |
| total defl (in) | -0.57 | -0.57 | -0.00 | ok |
| losses (%) | 12.8 | 12.8 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.01% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.01% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-L Beam stem standing out xxy

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 2281.1 | 2281.1 | -0.0 | ok |
| phiMn (kip-ft) | 2858.6 | 2858.6 | +0.0 | ok |
| Mu/phiMn | 0.798 | 0.798 | -0.000 | ok |
| fps (ksi) | 242.0 | 242.0 | -0.0 | ok |
| Vu (kip) | 182.5 | 182.5 | -0.0 | ok |
| Vs req'd (kip) | 131.7 | 131.7 | -0.0 | ok |
| vuh (psi) | 375.2 | 375.2 | -0.0 | ok |
| ft any fibre (psi) | 488 | 488 | -0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 2431 | 2431 | -0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 1906 | 1906 | -0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.17 | -0.17 | +0.00 | ok |
| total defl (in) | -1.03 | -1.03 | +0.00 | ok |
| losses (%) | 8.4 | 8.4 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.01% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-L Beam strands near faces

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 2151.4 | 2151.4 | +0.0 | ok |
| phiMn (kip-ft) | 3621.0 | 3621.0 | +0.0 | ok |
| Mu/phiMn | 0.594 | 0.594 | +0.000 | ok |
| fps (ksi) | 257.0 | 257.0 | +0.0 | ok |
| Vu (kip) | 172.1 | 172.1 | +0.0 | ok |
| Vs req'd (kip) | 139.7 | 139.7 | +0.0 | ok |
| vuh (psi) | 224.1 | 224.1 | +0.0 | ok |
| ft any fibre (psi) | 442 | 442 | -0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 1629 | 1629 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 1606 | 1606 | -0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.15 | -0.15 | +0.00 | ok |
| total defl (in) | -0.19 | -0.19 | -0.00 | ok |
| losses (%) | 13.1 | 13.1 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-L Beam tall ledge xxy

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 2259.2 | 2259.2 | -0.0 | ok |
| phiMn (kip-ft) | 4734.0 | 4734.0 | +0.0 | ok |
| Mu/phiMn | 0.474 | 0.474 | -0.000 | ok |
| fps (ksi) | 256.4 | 256.4 | +0.0 | ok |
| Vu (kip) | 180.7 | 180.7 | -0.0 | ok |
| Vs req'd (kip) | 95.6 | 95.6 | -0.0 | ok |
| vuh (psi) | 196.1 | 196.1 | -0.0 | ok |
| ft any fibre (psi) | 438 | 438 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 1459 | 1459 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 1459 | 1459 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.09 | -0.09 | +0.00 | ok |
| total defl (in) | 0.00 | 0.00 | -0.00 | ok |
| losses (%) | 13.1 | 13.1 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-L Beam top bars mechanical ends

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 2083.4 | 2083.4 | -0.0 | ok |
| phiMn (kip-ft) | 2233.8 | 2233.8 | +0.0 | ok |
| Mu/phiMn | 0.932 | 0.932 | -0.000 | ok |
| fps (ksi) | 226.2 | 226.2 | -0.0 | ok |
| Vu (kip) | 166.7 | 166.7 | -0.0 | ok |
| Vs req'd (kip) | 160.5 | 160.5 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 319 | 319 | +0 | ok |
| ft Class U limit (psi) | 474 | 474 | +0 | ok |
| ft Class T limit (psi) | 759 | 759 | +0 | ok |
| fc total (psi) | 1941 | 1941 | -0 | ok |
| fc total limit (psi) | 2400 | 2400 | +0 | ok |
| fc sustained (psi) | 1532 | 1532 | +0 | ok |
| fc sustained limit (psi) | 1800 | 1800 | +0 | ok |
| live defl (in) | -0.30 | -0.30 | +0.00 | ok |
| total defl (in) | -0.61 | -0.61 | +0.00 | ok |
| losses (%) | 16.3 | 16.3 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-L Beam top steel

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 2151.4 | 2151.4 | +0.0 | ok |
| phiMn (kip-ft) | 3828.0 | 3828.0 | -0.0 | ok |
| Mu/phiMn | 0.558 | 0.558 | +0.000 | ok |
| fps (ksi) | 251.1 | 251.1 | +0.0 | ok |
| Vu (kip) | 172.1 | 172.1 | +0.0 | ok |
| Vs req'd (kip) | 139.7 | 139.7 | +0.0 | ok |
| vuh (psi) | 224.1 | 224.1 | +0.0 | ok |
| ft any fibre (psi) | 339 | 339 | -0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 1682 | 1682 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 1639 | 1639 | -0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.15 | -0.15 | +0.00 | ok |
| total defl (in) | -0.16 | -0.16 | -0.00 | ok |
| losses (%) | 14.1 | 14.1 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.01% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 1.217e+05 | 1.217e+05 | +0.0004509 | ok - worst: start, 1.2D + 0.5W + 1.6R (suction) |
| Vu sustained (lb) | 1.217e+05 | 1.217e+05 | +0.0004509 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| service reaction (lb) | 1.014e+05 | 1.014e+05 | +0.0003758 | ok - worst: start, 1.4D |
| Nu (lb) | 2.84e+04 | 2.84e+04 | +0.0001052 | ok - worst: start, 1.4D |
| A1 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| Cr | 0.637 | 0.637 | -3.952e-10 | ok - worst: start, 1.2D + 1.0L + 1.0W + 0.5R |
| phiBn (lb) | 6.673e+05 | 6.673e+05 | -0.000414 | ok - worst: start, 1.2D + 1.0L + 1.0W + 0.5R |
| Utilization | -4.629 | -4.629 | +1.715e-08 | ok - worst: start, 1.2D + 0.5W + 1.6R (suction) |
| Acr vertical crack (in2) | 1440 | 1440 | -3.2e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 672 | 672 | -7.401e-11 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.7955 | 0.7955 | +2.947e-09 | ok - worst: start, 1.2D + 0.5W + 1.6R (suction) |
| An (in2) | 0.6311 | 0.6311 | +2.338e-09 | ok - worst: start, 1.4D |
| Ash (in2) | 0.2948 | 0.2948 | +1.092e-09 | ok - worst: start, 0.9D + 1.0W (suction) |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 8000 | 8000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-L Beam torsion ACI

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 2151.4 | 2151.4 | +0.0 | ok |
| phiMn (kip-ft) | 3815.9 | 3815.9 | +0.0 | ok |
| Mu/phiMn | 0.560 | 0.560 | -0.000 | ok |
| fps (ksi) | 250.7 | 250.7 | +0.0 | ok |
| Vu (kip) | 172.1 | 172.1 | +0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 224.1 | 224.1 | +0.0 | ok |
| ft any fibre (psi) | 343 | 343 | -0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 1703 | 1703 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 1640 | 1640 | -0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.15 | -0.15 | +0.00 | ok |
| total defl (in) | -0.18 | -0.18 | -0.00 | ok |
| losses (%) | 14.1 | 14.1 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.01% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (ACI, Eriksson Ao) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-L Beam untopped

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 2083.4 | 2083.4 | -0.0 | ok |
| phiMn (kip-ft) | 3361.7 | 3361.7 | -0.0 | ok |
| Mu/phiMn | 0.616 | 0.616 | +0.000 | ok |
| fps (ksi) | 246.5 | 246.5 | +0.0 | ok |
| Vu (kip) | 166.7 | 166.7 | -0.0 | ok |
| Vs req'd (kip) | 134.9 | 134.9 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 347 | 347 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 1929 | 1929 | -0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 1646 | 1646 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.21 | -0.21 | +0.00 | ok |
| total defl (in) | -0.06 | -0.06 | +0.00 | ok |
| losses (%) | 14.3 | 14.3 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 8.721e+04 | 8.721e+04 | -0.0002519 | ok - worst: end, 0.9D + 1.0W (suction) |
| Vu sustained (lb) | 8.721e+04 | 8.721e+04 | -0.0002519 | ok - worst: end, 0.9D + 1.0W |
| service reaction (lb) | 9.69e+04 | 9.69e+04 | -0.0002799 | ok - worst: end, 1.4D |
| Nu (lb) | 2.326e+04 | 2.326e+04 | -6.716e-05 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| A1 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| Cr | 0.6488 | 0.6488 | +1.526e-10 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 6.796e+05 | 6.796e+05 | +0.0001599 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Utilization | -4.845 | -4.845 | -1.399e-08 | ok - worst: end, 1.2D + 0.5W + 1.6R (suction) |
| Acr vertical crack (in2) | 1280 | 1280 | -1.41e-10 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 672 | 672 | -7.401e-11 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.57 | 0.57 | -1.646e-09 | ok - worst: end, 0.9D + 1.0W (suction) |
| An (in2) | 0.5168 | 0.5168 | -1.493e-09 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Ash (in2) | 0.2816 | 0.2816 | -8.134e-10 | ok - worst: end, 0.9D + 1.0W (suction) |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 8000 | 8000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-L Beam

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 2151.4 | 2151.4 | +0.0 | ok |
| phiMn (kip-ft) | 3815.9 | 3815.9 | +0.0 | ok |
| Mu/phiMn | 0.560 | 0.560 | -0.000 | ok |
| fps (ksi) | 250.7 | 250.7 | +0.0 | ok |
| Vu (kip) | 172.1 | 172.1 | +0.0 | ok |
| Vs req'd (kip) | 139.7 | 139.7 | +0.0 | ok |
| vuh (psi) | 224.1 | 224.1 | +0.0 | ok |
| ft any fibre (psi) | 343 | 343 | -0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 1703 | 1703 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 1640 | 1640 | -0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.15 | -0.15 | +0.00 | ok |
| total defl (in) | -0.18 | -0.18 | -0.00 | ok |
| losses (%) | 14.1 | 14.1 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.01% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 1.217e+05 | 1.217e+05 | +0.0004509 | ok - worst: start, 1.2D + 0.5W + 1.6R (suction) |
| Vu sustained (lb) | 1.217e+05 | 1.217e+05 | +0.0004509 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| service reaction (lb) | 1.014e+05 | 1.014e+05 | +0.0003758 | ok - worst: start, 1.4D |
| Nu (lb) | 2.84e+04 | 2.84e+04 | +0.0001052 | ok - worst: start, 1.4D |
| A1 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 237 | 237 | +0 | ok - worst: start, 1.4D |
| Cr | 0.637 | 0.637 | -3.952e-10 | ok - worst: start, 1.2D + 1.0L + 1.0W + 0.5R |
| phiBn (lb) | 6.673e+05 | 6.673e+05 | -0.000414 | ok - worst: start, 1.2D + 1.0L + 1.0W + 0.5R |
| Utilization | -4.629 | -4.629 | +1.715e-08 | ok - worst: start, 1.2D + 0.5W + 1.6R (suction) |
| Acr vertical crack (in2) | 1440 | 1440 | -3.2e-05 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 672 | 672 | -7.401e-11 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.7955 | 0.7955 | +2.947e-09 | ok - worst: start, 1.2D + 0.5W + 1.6R (suction) |
| An (in2) | 0.6311 | 0.6311 | +2.338e-09 | ok - worst: start, 1.4D |
| Ash (in2) | 0.2948 | 0.2948 | +1.092e-09 | ok - worst: start, 0.9D + 1.0W (suction) |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 8000 | 8000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-Spandrel 20ft sandLW Vs over max setback pattern

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 490.5 | 490.5 | +0.0 | ok |
| phiMn (kip-ft) | 1301.1 | 1301.1 | +0.0 | ok |
| Mu/phiMn | 0.317 | 0.317 | +0.000 | ok |
| fps (ksi) | 229.6 | 229.6 | +0.0 | ok |
| Vu (kip) | 124.4 | 124.4 | +0.0 | ok |
| Vs req'd (kip) | 35.9 | 35.9 | +0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 0 | 0 | +0 | ok |
| ft Class U limit (psi) | 530 | 530 | +0 | ok |
| ft Class T limit (psi) | 849 | 849 | +0 | ok |
| fc total (psi) | 826 | 826 | +0 | ok |
| fc total limit (psi) | 3000 | 3000 | +0 | ok |
| fc sustained (psi) | 624 | 624 | -0 | ok |
| fc sustained limit (psi) | 2250 | 2250 | +0 | ok |
| live defl (in) | -0.01 | -0.01 | -0.00 | ok |
| total defl (in) | -0.01 | -0.01 | -0.00 | ok |
| losses (%) | 12.7 | 12.7 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 1.251e+05 | 1.251e+05 | +0.0126 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Vu sustained (lb) | 5.731e+04 | 5.731e+04 | +0.005757 | ok - worst: start, 1.4D |
| service reaction (lb) | 8.843e+04 | 8.843e+04 | +0.008902 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Nu (lb) | 1.146e+04 | 1.146e+04 | +0.001151 | ok - worst: start, 1.4D |
| A1 (in2) | 93 | 93 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 93 | 93 | +0 | ok - worst: start, 1.4D |
| Cr | 0.7296 | 0.7296 | +6.847e-11 | ok - worst: end, 1.2D + 1.0L + 1.6R |
| phiBn (lb) | 1.874e+05 | 1.874e+05 | +1.759e-05 | ok - worst: end, 1.2D + 1.0L + 1.6R |
| Utilization | -1.61 | -1.61 | +1.62e-07 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Acr vertical crack (in2) | 1080 | 1080 | -3.854e-10 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 378 | 378 | -1.349e-10 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.8178 | 0.8178 | +8.234e-08 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| An (in2) | 0.2547 | 0.2547 | +2.559e-08 | ok - worst: start, 1.4D |
| Ash (in2) | 0.3047 | 0.3047 | +3.067e-08 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 5000 | 5000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-Spandrel 24ft

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1201.7 | 1201.7 | -0.0 | ok |
| phiMn (kip-ft) | 2251.5 | 2251.5 | +0.0 | ok |
| Mu/phiMn | 0.533 | 0.533 | -0.000 | ok |
| fps (ksi) | 236.6 | 236.6 | -0.0 | ok |
| Vu (kip) | 200.3 | 200.3 | -0.0 | ok |
| Vs req'd (kip) | 110.9 | 110.9 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 97 | 97 | -0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 923 | 923 | -0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 450 | 450 | -0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.02 | -0.02 | +0.00 | ok |
| total defl (in) | -0.02 | -0.02 | +0.00 | ok |
| losses (%) | 8.7 | 8.7 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Spandrel 30ft live regain roof

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1548.0 | 1548.0 | +0.0 | ok |
| phiMn (kip-ft) | 2292.7 | 2292.7 | +0.0 | ok |
| Mu/phiMn | 0.675 | 0.675 | +0.000 | ok |
| fps (ksi) | 237.0 | 237.0 | -0.0 | ok |
| Vu (kip) | 206.4 | 206.4 | +0.0 | ok |
| Vs req'd (kip) | 119.0 | 119.0 | +0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 264 | 264 | +0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 1139 | 1139 | +0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 548 | 548 | +0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.03 | -0.03 | -0.00 | ok |
| total defl (in) | -0.06 | -0.06 | -0.00 | ok |
| losses (%) | 8.5 | 8.5 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.064e+05 | 2.064e+05 | +0.3018 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Vu sustained (lb) | 6.96e+04 | 6.96e+04 | +0.1016 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| service reaction (lb) | 1.476e+05 | 1.476e+05 | +0.2158 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Nu (lb) | 1.392e+04 | 1.392e+04 | +0.02032 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| A1 (in2) | 93 | 93 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 93 | 93 | +0 | ok - worst: start, 1.4D |
| Cr | 0.7671 | 0.7671 | -7.304e-10 | ok - worst: start, 1.2D + 1.0L + 1.6R |
| phiBn (lb) | 2.365e+05 | 2.365e+05 | -0.0002252 | ok - worst: start, 1.2D + 1.0L + 1.6R |
| Utilization | -1.212 | -1.212 | +1.771e-06 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Acr vertical crack (in2) | 1440 | 1440 | -1.587e-10 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 336 | 336 | -3.701e-11 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 1.349 | 1.349 | +1.973e-06 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| An (in2) | 0.3093 | 0.3093 | +4.515e-07 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Ash (in2) | 0.4878 | 0.4878 | +7.13e-07 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 6000 | 6000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-Spandrel 36ft cracked stem right

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 2690.8 | 2690.8 | -0.0 | ok |
| phiMn (kip-ft) | 1941.2 | 1941.2 | +0.0 | ok |
| Mu/phiMn | 1.386 | 1.386 | -0.000 | ok |
| fps (ksi) | 237.9 | 237.9 | -0.0 | ok |
| Vu (kip) | 299.0 | 299.0 | -0.0 | ok |
| Vs req'd (kip) | 238.4 | 238.4 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 1219 | 1219 | -0 | ok |
| ft Class U limit (psi) | 627 | 627 | +0 | ok |
| ft Class T limit (psi) | 1004 | 1004 | +0 | ok |
| fc total (psi) | 2331 | 2331 | -0 | ok |
| fc total limit (psi) | 4200 | 4200 | +0 | ok |
| fc sustained (psi) | 970 | 970 | -0 | ok |
| fc sustained limit (psi) | 3150 | 3150 | +0 | ok |
| live defl (in) | -1.06 | -1.06 | +0.00 | ok |
| total defl (in) | -1.21 | -1.21 | +0.00 | ok |
| losses (%) | 7.6 | 7.6 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Spandrel 40ft cracked

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 4339.6 | 4339.6 | -0.0 | ok |
| phiMn (kip-ft) | 2292.6 | 2292.6 | +0.0 | ok |
| Mu/phiMn | 1.893 | 1.893 | -0.000 | ok |
| fps (ksi) | 237.2 | 237.2 | -0.0 | ok |
| Vu (kip) | 434.0 | 434.0 | -0.0 | ok |
| Vs req'd (kip) | 422.5 | 422.5 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 1707 | 1707 | -0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 2969 | 2969 | -0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 1235 | 1235 | -0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -2.25 | -2.25 | +0.00 | ok |
| total defl (in) | -2.50 | -2.50 | +0.00 | ok |
| losses (%) | 7.5 | 7.5 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.01% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.01% | ok |
| Icr (cracked points) | 0.08% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Spandrel 40ft dead x2.4 live x0.35

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1972.3 | 1972.3 | -0.0 | ok |
| phiMn (kip-ft) | 2292.5 | 2292.5 | +0.0 | ok |
| Mu/phiMn | 0.860 | 0.860 | -0.000 | ok |
| fps (ksi) | 237.3 | 237.3 | -0.0 | ok |
| Vu (kip) | 197.2 | 197.2 | -0.0 | ok |
| Vs req'd (kip) | 106.8 | 106.8 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 620 | 620 | -0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 1596 | 1596 | -0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 1320 | 1320 | -0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.26 | -0.26 | +0.00 | ok |
| total defl (in) | -0.61 | -0.61 | +0.00 | ok |
| losses (%) | 7.4 | 7.4 | +0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.01% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.01% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-Spandrel 40ft dead x3.08 live x-0.5

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 2183.1 | 2183.1 | -0.0 | ok |
| phiMn (kip-ft) | 2292.4 | 2292.4 | +0.0 | ok |
| Mu/phiMn | 0.952 | 0.952 | -0.000 | ok |
| fps (ksi) | 237.4 | 237.4 | -0.0 | ok |
| Vu (kip) | 218.3 | 218.3 | -0.0 | ok |
| Vs req'd (kip) | 134.9 | 134.9 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 628 | 628 | -0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 1609 | 1609 | -0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 1609 | 1609 | -0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | 0.00 | 0.00 | +0.00 | ok |
| total defl (in) | -0.69 | -0.69 | +0.00 | ok |
| losses (%) | 7.0 | 7.0 | +0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.01% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.01% | ok |
| Icr (cracked points) | 0.02% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-Spandrel 40ft dead x3.5 live x-0.3

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 2447.7 | 2447.7 | -0.0 | ok |
| phiMn (kip-ft) | 2292.3 | 2292.3 | +0.0 | ok |
| Mu/phiMn | 1.068 | 1.068 | -0.000 | ok |
| fps (ksi) | 237.5 | 237.5 | -0.0 | ok |
| Vu (kip) | 244.8 | 244.8 | -0.0 | ok |
| Vs req'd (kip) | 170.2 | 170.2 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 767 | 767 | -0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 1788 | 1788 | -0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 1788 | 1788 | -0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | 0.00 | 0.00 | +0.00 | ok |
| total defl (in) | -0.96 | -0.96 | +0.00 | ok |
| losses (%) | 6.7 | 6.7 | +0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.01% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.01% | ok |
| Icr (cracked points) | 0.02% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-Spandrel 40ft opposing single drapes

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 2086.0 | 2086.0 | -0.0 | ok |
| phiMn (kip-ft) | 2653.7 | 2653.7 | -0.0 | ok |
| Mu/phiMn | 0.786 | 0.786 | -0.000 | ok |
| fps (ksi) | 263.7 | 263.7 | -0.0 | ok |
| Vu (kip) | 208.6 | 208.6 | -0.0 | ok |
| Vs req'd (kip) | 122.0 | 122.0 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 347 | 347 | -0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 1241 | 1241 | -0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 446 | 446 | -0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.08 | -0.08 | +0.00 | ok |
| total defl (in) | -0.09 | -0.09 | +0.00 | ok |
| losses (%) | 9.0 | 9.0 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.01% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.01% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.01% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 8.727e+04 | 8.727e+04 | -0.3603 | ok - worst: start, 1.4D |
| Vu sustained (lb) | 8.727e+04 | 8.727e+04 | -0.3603 | ok - worst: start, 1.4D |
| service reaction (lb) | 6.233e+04 | 6.233e+04 | -0.2574 | ok - worst: start, 1.4D |
| Nu (lb) | 1.745e+04 | 1.745e+04 | -0.07207 | ok - worst: start, 1.4D |
| A1 (in2) | 93 | 93 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 93 | 93 | +0 | ok - worst: start, 1.4D |
| Cr | 0.7461 | 0.7461 | +8.046e-09 | ok - worst: start, 1.2D + 1.0L + 1.6R |
| phiBn (lb) | 2.3e+05 | 2.3e+05 | +0.002481 | ok - worst: start, 1.2D + 1.0L + 1.6R |
| Utilization | -1.9 | -1.9 | -7.845e-06 | ok - worst: start, 1.4D |
| Acr vertical crack (in2) | 1440 | 1440 | -1.587e-10 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 336 | 336 | -3.701e-11 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.5704 | 0.5704 | -2.355e-06 | ok - worst: start, 1.4D |
| An (in2) | 0.3324 | 0.3324 | -1.373e-06 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Ash (in2) | 0.2818 | 0.2818 | -1.164e-06 | ok - worst: start, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 6000 | 6000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-Spandrel 40ft strands top dnc

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 2461.6 | 2461.6 | -0.0 | ok |
| phiMn (kip-ft) | 581.1 | 581.1 | +0.0 | ok |
| Mu/phiMn | 4.236 | 4.236 | -0.000 | ok |
| fps (ksi) | 141.3 | 141.3 | +0.0 | ok |
| Vu (kip) | 246.2 | 246.2 | -0.0 | ok |
| Vs req'd (kip) | 222.5 | 222.5 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 1632 | 1632 | -0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 2679 | 2679 | -0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 1753 | 1753 | -0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -1.34 | -1.34 | +0.00 | ok |
| total defl (in) | -2.92 | -2.92 | +0.00 | ok |
| losses (%) | 23.1 | 23.1 | -0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Spandrel 40ft strands top

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 2461.6 | 2461.6 | -0.0 | ok |
| phiMn (kip-ft) | 581.1 | 581.1 | +0.0 | ok |
| Mu/phiMn | 4.236 | 4.236 | -0.000 | ok |
| fps (ksi) | 141.3 | 141.3 | +0.0 | ok |
| Vu (kip) | 246.2 | 246.2 | -0.0 | ok |
| Vs req'd (kip) | 222.5 | 222.5 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 1632 | 1632 | -0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 2679 | 2679 | -0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 1753 | 1753 | -0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -1.93 | -1.93 | +0.00 | ok |
| total defl (in) | -3.50 | -3.50 | +0.00 | ok |
| losses (%) | 23.1 | 23.1 | -0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Spandrel 40ft

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 2086.0 | 2086.0 | -0.0 | ok |
| phiMn (kip-ft) | 2292.8 | 2292.8 | +0.0 | ok |
| Mu/phiMn | 0.910 | 0.910 | -0.000 | ok |
| fps (ksi) | 237.0 | 237.0 | -0.0 | ok |
| Vu (kip) | 208.6 | 208.6 | -0.0 | ok |
| Vs req'd (kip) | 122.0 | 122.0 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 561 | 561 | -0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 1513 | 1513 | -0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 725 | 725 | -0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.08 | -0.08 | +0.00 | ok |
| total defl (in) | -0.18 | -0.18 | +0.00 | ok |
| losses (%) | 8.2 | 8.2 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.01% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.01% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Spandrel HS1 32ft sdm 1.6 ddm 1.25 one-end

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1635.5 | 1635.5 | +0.0 | ok |
| phiMn (kip-ft) | 374.6 | 374.6 | -0.0 | ok |
| Mu/phiMn | 1.445 | 1.445 | -0.000 | ok |
| fps (ksi) | 230.7 | 230.7 | +0.0 | ok |
| Vu (kip) | 204.4 | 204.4 | -0.0 | ok |
| Vs req'd (kip) | 116.4 | 116.4 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 432 | 432 | +0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 1228 | 1228 | +0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 630 | 630 | +0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.04 | -0.04 | -0.00 | ok |
| total defl (in) | -0.10 | -0.10 | +0.00 | ok |
| losses (%) | 8.5 | 8.5 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.044e+05 | 2.044e+05 | +0.3059 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Vu sustained (lb) | 7.064e+04 | 7.064e+04 | +0.1055 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| service reaction (lb) | 1.425e+05 | 1.425e+05 | +0.2132 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Nu (lb) | 1.648e+04 | 1.648e+04 | +0.02462 | ok - worst: end, 1.4D |
| A1 (in2) | 93 | 93 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 93 | 93 | +0 | ok - worst: start, 1.4D |
| Cr | 0.7528 | 0.7528 | +4.91e-10 | ok - worst: end, 1.2D + 1.0L + 1.6R |
| phiBn (lb) | 2.321e+05 | 2.321e+05 | +0.0001514 | ok - worst: end, 1.2D + 1.0L + 1.6R |
| Utilization | -1.217 | -1.217 | +1.821e-06 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Acr vertical crack (in2) | 1440 | 1440 | -1.587e-10 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 336 | 336 | -3.701e-11 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 1.336 | 1.336 | +2e-06 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| An (in2) | 0.3663 | 0.3663 | +5.471e-07 | ok - worst: end, 1.4D |
| Ash (in2) | 0.4853 | 0.4853 | +7.26e-07 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 6000 | 6000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-Spandrel N2 28ft mixed pull one-end debond

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1416.5 | 1416.5 | -0.0 | ok |
| phiMn (kip-ft) | 812.2 | 812.2 | -0.0 | ok |
| Mu/phiMn | 0.984 | 0.984 | -0.000 | ok |
| fps (ksi) | 224.1 | 224.1 | +0.0 | ok |
| Vu (kip) | 202.4 | 202.4 | -0.0 | ok |
| Vs req'd (kip) | 113.7 | 113.7 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 412 | 412 | -0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 1170 | 1170 | -0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 617 | 617 | -0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.03 | -0.03 | +0.00 | ok |
| total defl (in) | -0.08 | -0.08 | +0.00 | ok |
| losses (%) | 7.8 | 7.8 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.024e+05 | 2.024e+05 | -0.1535 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Vu sustained (lb) | 6.856e+04 | 6.856e+04 | -0.05135 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| service reaction (lb) | 1.408e+05 | 1.408e+05 | -0.1066 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Nu (lb) | 1.371e+04 | 1.371e+04 | -0.01027 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| A1 (in2) | 93 | 93 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 93 | 93 | +0 | ok - worst: start, 1.4D |
| Cr | 0.7562 | 0.7562 | -1.694e-09 | ok - worst: start, 1.2D + 1.0L + 1.6R |
| phiBn (lb) | 2.331e+05 | 2.331e+05 | -0.0005223 | ok - worst: start, 1.2D + 1.0L + 1.6R |
| Utilization | -1.235 | -1.235 | -9.343e-07 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Acr vertical crack (in2) | 1440 | 1440 | -1.587e-10 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 336 | 336 | -3.701e-11 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 1.323 | 1.323 | -1.003e-06 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| An (in2) | 0.3047 | 0.3047 | -2.282e-07 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Ash (in2) | 0.4786 | 0.4786 | -3.622e-07 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 6000 | 6000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-Spandrel ZiaHsu xxy

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1525.5 | 1525.5 | -0.0 | ok |
| phiMn (kip-ft) | 2292.9 | 2292.9 | +0.0 | ok |
| Mu/phiMn | 0.665 | 0.665 | -0.000 | ok |
| fps (ksi) | 236.9 | 236.9 | -0.0 | ok |
| Vu (kip) | 203.4 | 203.4 | +0.0 | ok |
| Vs req'd (kip) | 214.4 | 214.4 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 266 | 266 | -0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 1138 | 1138 | -0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 547 | 547 | -0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.03 | -0.03 | -0.00 | ok |
| total defl (in) | -0.06 | -0.06 | -0.00 | ok |
| losses (%) | 8.5 | 8.5 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-Spandrel bearing

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1525.5 | 1525.5 | +0.0 | ok |
| phiMn (kip-ft) | 2292.9 | 2292.9 | +0.0 | ok |
| Mu/phiMn | 0.665 | 0.665 | -0.000 | ok |
| fps (ksi) | 236.9 | 236.9 | -0.0 | ok |
| Vu (kip) | 203.4 | 203.4 | -0.0 | ok |
| Vs req'd (kip) | 115.0 | 115.0 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 266 | 266 | +0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 1138 | 1138 | +0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 547 | 547 | +0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.03 | -0.03 | -0.00 | ok |
| total defl (in) | -0.06 | -0.06 | -0.00 | ok |
| losses (%) | 8.5 | 8.5 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 2.034e+05 | 2.034e+05 | +0.1571 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Vu sustained (lb) | 8.12e+04 | 8.12e+04 | +0.06261 | ok - worst: end, 1.4D |
| service reaction (lb) | 1.416e+05 | 1.416e+05 | +0.1094 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Nu (lb) | 2.03e+04 | 2.03e+04 | +0.01565 | ok - worst: end, 1.4D |
| A1 (in2) | 40 | 40 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 40 | 40 | +0 | ok - worst: start, 1.4D |
| Cr | 0.7 | 0.7 | +0 | ok - worst: start, 1.4D |
| phiBn (lb) | 9.282e+04 | 9.282e+04 | +0 | ok - worst: start, 1.4D |
| Utilization | 1.716 | 1.716 | +1.325e-06 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Acr vertical crack (in2) | 1440 | 1440 | -1.587e-10 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 336 | 336 | -3.701e-11 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 1.329 | 1.329 | +1.027e-06 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| An (in2) | 0.4511 | 0.4511 | +3.478e-07 | ok - worst: end, 1.4D |
| Ash (in2) | 0.5047 | 0.5047 | +3.897e-07 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 6000 | 6000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-Spandrel dapped

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1525.5 | 1525.5 | -0.0 | ok |
| phiMn (kip-ft) | 2292.9 | 2292.9 | +0.0 | ok |
| Mu/phiMn | 0.665 | 0.665 | -0.000 | ok |
| fps (ksi) | 236.9 | 236.9 | -0.0 | ok |
| Vu (kip) | 203.4 | 203.4 | +0.0 | ok |
| Vs req'd (kip) | 115.0 | 115.0 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 266 | 266 | -0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 1138 | 1138 | -0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 547 | 547 | -0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.03 | -0.03 | -0.00 | ok |
| total defl (in) | -0.06 | -0.06 | -0.00 | ok |
| losses (%) | 8.5 | 8.5 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| dap | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| start: Vu (lb) | 2.034e+05 | 2.034e+05 | +0.1203 | ok |
| start: Nu (lb) | 2.436e+04 | 2.436e+04 | +0.01479 | ok |
| start: nib h (in) | 70 | 70 | +0 | ok |
| start: d (in) | 69.25 | 69.25 | +0 | ok |
| start: bn (in) | 8 | 8 | +0 | ok |
| start: mu | 1.4 | 1.4 | +0 | ok |
| start: mu_e | 2.891 | 2.891 | -1.71e-06 | ok |
| start: fc (psi) | 6000 | 6000 | +0 | ok |
| start: fy (psi) | 6e+04 | 6e+04 | +0 | ok |
| start: An req (in2) | 0.5413 | 0.5413 | +3.286e-07 | ok |
| start: As flexure req (in2) | 0.5635 | 0.5635 | +3.418e-07 | ok |
| start: As shear req (in2) | 1.584 | 1.584 | +1.562e-06 | ok |
| start: Ah req (in2) | 0.5212 | 0.5212 | +6.165e-07 | ok |
| start: Ash req (in2) | 4.52 | 4.52 | +2.673e-06 | ok |
| start: Av req (in2) | 1.545 | 1.545 | +1.337e-06 | ok |
| start: phiVn (kip) | 157.3 | 157.3 | +8.789e-05 | ok |
| start: phiVn thin-web limit (kip) | 0 | 0 | +0 | ok |
| start: As provided (in2) | 0.31 | 0.31 | +0 | ok |
| start: Ah provided (in2) | 0.8 | 0.8 | +0 | ok |
| start: Ash provided (in2) | 0.6 | 0.6 | +0 | ok |
| start: Av provided (in2) | 0.31 | 0.31 | +0 | ok |
| start: As crack location (in) | 20.75 | 20.75 | +0 | ok |
| start: Ash crack location (in) | 0.25 | 0.25 | +0 | ok |
| start: As development (in) | 20.14 | 20.14 | +0 | ok |
| start: Ah development (in) | 7.746 | 7.746 | +0 | ok |
| start: Ash development (in) | 7.746 | 7.746 | +0 | ok |
| start: As utilization | 5.109 | 5.109 | +5.038e-06 | ok - Eriksson's unrounded required / provided (shown 5.11) |
| start: Ah utilization | 0.6515 | 0.6515 | +7.706e-07 | ok - Eriksson's unrounded required / provided (shown 0.65) |
| start: Ash utilization | 7.533 | 7.533 | +4.456e-06 | ok - Eriksson's unrounded required / provided (shown 7.53) |
| start: Av utilization | 4.983 | 4.983 | +4.312e-06 | ok - Eriksson's unrounded required / provided (shown 4.98) |
| start: shear utilization | 1.293 | 1.293 | +4.243e-08 | ok - Eriksson's unrounded required / provided (shown 1.29) |
| end: Vu (lb) | 2.034e+05 | 2.034e+05 | -0.02076 | ok |
| end: Nu (lb) | 2.436e+04 | 2.436e+04 | -0.002486 | ok |
| end: nib h (in) | 72 | 72 | +0 | ok |
| end: d (in) | 71.25 | 71.25 | +0 | ok |
| end: bn (in) | 8 | 8 | +0 | ok |
| end: mu | 1.4 | 1.4 | +0 | ok |
| end: mu_e | 2.973 | 2.973 | +3.034e-07 | ok |
| end: fc (psi) | 6000 | 6000 | +0 | ok |
| end: fy (psi) | 6e+04 | 6e+04 | +0 | ok |
| end: An req (in2) | 0.5413 | 0.5413 | -5.524e-08 | ok |
| end: As flexure req (in2) | 0.5629 | 0.5629 | -5.744e-08 | ok |
| end: As shear req (in2) | 1.555 | 1.555 | -2.621e-07 | ok |
| end: Ah req (in2) | 0.5067 | 0.5067 | -1.034e-07 | ok |
| end: Ash req (in2) | 4.52 | 4.52 | -4.612e-07 | ok |
| end: Av req (in2) | 1.524 | 1.524 | -2.306e-07 | ok |
| end: phiVn (kip) | 157.6 | 157.6 | -1.503e-05 | ok |
| end: phiVn thin-web limit (kip) | 0 | 0 | +0 | ok |
| end: As provided (in2) | 0.31 | 0.31 | +0 | ok |
| end: Ah provided (in2) | 0.8 | 0.8 | +0 | ok |
| end: Ash provided (in2) | 0.6 | 0.6 | +0 | ok |
| end: Av provided (in2) | 0.31 | 0.31 | +0 | ok |
| end: As crack location (in) | 18.75 | 18.75 | +0 | ok |
| end: Ash crack location (in) | 0.25 | 0.25 | +0 | ok |
| end: As development (in) | 20.14 | 20.14 | +0 | ok |
| end: Ah development (in) | 7.746 | 7.746 | +0 | ok |
| end: Ash development (in) | 7.746 | 7.746 | +0 | ok |
| end: As utilization | 5.015 | 5.015 | -8.453e-07 | ok - Eriksson's unrounded required / provided (shown 5.02) |
| end: Ah utilization | 0.6334 | 0.6334 | -1.293e-07 | ok - Eriksson's unrounded required / provided (shown 0.63) |
| end: Ash utilization | 7.533 | 7.533 | -7.687e-07 | ok - Eriksson's unrounded required / provided (shown 7.53) |
| end: Av utilization | 4.917 | 4.917 | -7.439e-07 | ok - Eriksson's unrounded required / provided (shown 4.92) |
| end: shear utilization | 1.29 | 1.29 | -8.616e-09 | ok - Eriksson's unrounded required / provided (shown 1.29) |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 8.12e+04 | 8.12e+04 | +0.04929 | ok - worst: start, 1.4D |
| Vu sustained (lb) | 8.12e+04 | 8.12e+04 | +0.04929 | ok - worst: start, 1.4D |
| service reaction (lb) | 5.8e+04 | 5.8e+04 | +0.03521 | ok - worst: start, 1.4D |
| Nu (lb) | 1.624e+04 | 1.624e+04 | +0.009858 | ok - worst: start, 1.4D |
| A1 (in2) | 93 | 93 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 93 | 93 | +0 | ok - worst: start, 1.4D |
| Cr | 0.7545 | 0.7545 | -2.748e-09 | ok - worst: start, 1.2D + 1.0L + 1.6R |
| phiBn (lb) | 2.326e+05 | 2.326e+05 | -0.0008473 | ok - worst: start, 1.2D + 1.0L + 1.6R |
| Utilization | -2.042 | -2.042 | +1.24e-06 | ok - worst: start, 1.4D |
| Acr vertical crack (in2) | 1440 | 1440 | -1.587e-10 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 336 | 336 | -3.701e-11 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.5307 | 0.5307 | +3.222e-07 | ok - worst: start, 1.4D |
| An (in2) | 0.3093 | 0.3093 | +1.878e-07 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Ash (in2) | 0.2622 | 0.2622 | +1.592e-07 | ok - worst: start, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 6000 | 6000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-Spandrel end region boundary h76

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1312.6 | 1312.6 | +0.0 | ok |
| phiMn (kip-ft) | 1862.5 | 1862.5 | -0.0 | ok |
| Mu/phiMn | 0.705 | 0.705 | +0.000 | ok |
| fps (ksi) | 234.7 | 234.7 | +0.0 | ok |
| Vu (kip) | 203.7 | 203.7 | +0.0 | ok |
| Vs req'd (kip) | 105.0 | 105.0 | +0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 349 | 349 | +0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 1385 | 1385 | +0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 672 | 672 | +0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.04 | -0.04 | -0.00 | ok |
| total defl (in) | -0.08 | -0.08 | -0.00 | ok |
| losses (%) | 9.1 | 9.1 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Spandrel fc8000 heavy

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 2229.8 | 2229.7 | +0.0 | ok |
| phiMn (kip-ft) | 2351.7 | 2351.7 | +0.0 | ok |
| Mu/phiMn | 0.948 | 0.948 | -0.000 | ok |
| fps (ksi) | 238.4 | 238.4 | -0.0 | ok |
| Vu (kip) | 297.3 | 297.3 | +0.0 | ok |
| Vs req'd (kip) | 216.1 | 216.1 | +0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 624 | 624 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 1597 | 1597 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 708 | 708 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.04 | -0.04 | -0.00 | ok |
| total defl (in) | -0.09 | -0.09 | -0.00 | ok |
| losses (%) | 7.7 | 7.7 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Spandrel flexure region boundary h76

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1670.5 | 1670.5 | -0.0 | ok |
| phiMn (kip-ft) | 1862.3 | 1862.3 | +0.0 | ok |
| Mu/phiMn | 0.897 | 0.897 | -0.000 | ok |
| fps (ksi) | 235.0 | 235.0 | -0.0 | ok |
| Vu (kip) | 116.8 | 116.8 | -0.0 | ok |
| Vs req'd (kip) | 17.3 | 17.3 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 633 | 633 | -0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 1762 | 1762 | -0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 1004 | 1004 | -0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.95 | -0.95 | +0.00 | ok |
| total defl (in) | -1.39 | -1.39 | +0.00 | ok |
| losses (%) | 8.5 | 8.5 | +0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.01% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.01% | ok |
| Icr (cracked points) | 0.08% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Spandrel horizontal moment

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1525.5 | 1525.5 | -0.0 | ok |
| phiMn (kip-ft) | 2292.9 | 2292.9 | +0.0 | ok |
| Mu/phiMn | 0.665 | 0.665 | -0.000 | ok |
| fps (ksi) | 236.9 | 236.9 | -0.0 | ok |
| Vu (kip) | 203.4 | 203.4 | +0.0 | ok |
| Vs req'd (kip) | 115.0 | 115.0 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 266 | 266 | -0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 1138 | 1138 | -0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 547 | 547 | -0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.03 | -0.03 | -0.00 | ok |
| total defl (in) | -0.06 | -0.06 | -0.00 | ok |
| losses (%) | 8.5 | 8.5 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-Spandrel humid50

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1525.5 | 1525.5 | +0.0 | ok |
| phiMn (kip-ft) | 2293.5 | 2293.5 | +0.0 | ok |
| Mu/phiMn | 0.665 | 0.665 | +0.000 | ok |
| fps (ksi) | 236.1 | 236.1 | -0.0 | ok |
| Vu (kip) | 203.4 | 203.4 | +0.0 | ok |
| Vs req'd (kip) | 115.0 | 115.0 | +0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 279 | 279 | +0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 1135 | 1135 | +0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 544 | 544 | +0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.03 | -0.03 | -0.00 | ok |
| total defl (in) | -0.06 | -0.06 | -0.00 | ok |
| losses (%) | 10.7 | 10.7 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Spandrel overhang hogging 72 top bars

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 5.6 | 5.6 | -0.0 | ok |
| phiMn (kip-ft) | -1111.6 | -1111.6 | +0.0 | ok |
| Mu/phiMn | 1.709 | 1.709 | -0.000 | ok |
| fps (ksi) | 191.3 | 191.3 | +0.0 | ok |
| Vu (kip) | 355.0 | 355.0 | -0.0 | ok |
| Vs req'd (kip) | 270.3 | 270.3 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 1072 | 1072 | -0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 1479 | 1479 | -0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 847 | 847 | -0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.03 | -0.03 | +0.00 | ok |
| total defl (in) | -0.10 | -0.10 | +0.00 | ok |
| losses (%) | 9.3 | 9.3 | -0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| delta fps (hogging points) | 0.00% | ok |
| Icr (hogging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Spandrel overhang hogging 72

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 5.6 | 5.6 | -0.0 | ok |
| phiMn (kip-ft) | -886.7 | -886.7 | -0.0 | ok |
| Mu/phiMn | 2.142 | 2.142 | -0.000 | ok |
| fps (ksi) | 194.5 | 194.5 | +0.0 | ok |
| Vu (kip) | 355.0 | 355.0 | -0.0 | ok |
| Vs req'd (kip) | 270.3 | 270.3 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 1089 | 1089 | -0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 1485 | 1485 | -0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 848 | 848 | -0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.03 | -0.03 | +0.00 | ok |
| total defl (in) | -0.10 | -0.10 | +0.00 | ok |
| losses (%) | 9.3 | 9.3 | -0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| delta fps (hogging points) | 0.00% | ok |
| Icr (hogging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Spandrel setback 40 ledge pull 0.05

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1375.9 | 1375.9 | -0.0 | ok |
| phiMn (kip-ft) | 3083.7 | 3083.7 | +0.0 | ok |
| Mu/phiMn | 0.446 | 0.446 | -0.000 | ok |
| fps (ksi) | 265.3 | 265.3 | -0.0 | ok |
| Vu (kip) | 158.7 | 158.7 | -0.0 | ok |
| Vs req'd (kip) | 49.9 | 49.9 | +0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 421 | 421 | -0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 903 | 903 | -0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 893 | 893 | -0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.03 | -0.03 | +0.00 | ok |
| total defl (in) | -0.06 | -0.06 | -0.00 | ok |
| losses (%) | 12.9 | 12.9 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (hogging points) | 0.00% | ok |
| Icr (hogging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Spandrel setback pads

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1114.5 | 1114.5 | +0.0 | ok |
| phiMn (kip-ft) | 2292.9 | 2292.9 | +0.0 | ok |
| Mu/phiMn | 0.486 | 0.486 | -0.000 | ok |
| fps (ksi) | 236.8 | 236.8 | -0.0 | ok |
| Vu (kip) | 158.9 | 158.9 | +0.0 | ok |
| Vs req'd (kip) | 64.7 | 64.7 | +0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 54 | 54 | +0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 868 | 868 | +0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 536 | 536 | +0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.02 | -0.02 | -0.00 | ok |
| total defl (in) | -0.02 | -0.02 | -0.00 | ok |
| losses (%) | 8.7 | 8.7 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Spandrel slender fc8000

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1525.5 | 1525.5 | -0.0 | ok |
| phiMn (kip-ft) | 2351.9 | 2351.9 | +0.0 | ok |
| Mu/phiMn | 0.649 | 0.649 | -0.000 | ok |
| fps (ksi) | 238.1 | 238.1 | -0.0 | ok |
| Vu (kip) | 203.4 | 203.4 | +0.0 | ok |
| Vs req'd (kip) | 90.9 | 90.9 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 266 | 266 | -0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 1138 | 1138 | -0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 547 | 547 | -0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.03 | -0.03 | -0.00 | ok |
| total defl (in) | -0.06 | -0.06 | -0.00 | ok |
| losses (%) | 8.5 | 8.5 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-Spandrel slender loc6 only

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1525.5 | 1525.5 | -0.0 | ok |
| phiMn (kip-ft) | 2292.9 | 2292.9 | +0.0 | ok |
| Mu/phiMn | 0.665 | 0.665 | -0.000 | ok |
| fps (ksi) | 236.9 | 236.9 | -0.0 | ok |
| Vu (kip) | 203.4 | 203.4 | +0.0 | ok |
| Vs req'd (kip) | 115.0 | 115.0 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 266 | 266 | -0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 1138 | 1138 | -0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 547 | 547 | -0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.03 | -0.03 | -0.00 | ok |
| total defl (in) | -0.06 | -0.06 | -0.00 | ok |
| losses (%) | 8.5 | 8.5 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-Spandrel slender s36 loc24

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1525.5 | 1525.5 | -0.0 | ok |
| phiMn (kip-ft) | 2292.9 | 2292.9 | +0.0 | ok |
| Mu/phiMn | 0.665 | 0.665 | -0.000 | ok |
| fps (ksi) | 236.9 | 236.9 | -0.0 | ok |
| Vu (kip) | 203.4 | 203.4 | +0.0 | ok |
| Vs req'd (kip) | 115.0 | 115.0 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 266 | 266 | -0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 1138 | 1138 | -0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 547 | 547 | -0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.03 | -0.03 | -0.00 | ok |
| total defl (in) | -0.06 | -0.06 | -0.00 | ok |
| losses (%) | 8.5 | 8.5 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-Spandrel slender s48 only

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1525.5 | 1525.5 | -0.0 | ok |
| phiMn (kip-ft) | 2292.9 | 2292.9 | +0.0 | ok |
| Mu/phiMn | 0.665 | 0.665 | -0.000 | ok |
| fps (ksi) | 236.9 | 236.9 | -0.0 | ok |
| Vu (kip) | 203.4 | 203.4 | +0.0 | ok |
| Vs req'd (kip) | 115.0 | 115.0 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 266 | 266 | -0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 1138 | 1138 | -0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 547 | 547 | -0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.03 | -0.03 | -0.00 | ok |
| total defl (in) | -0.06 | -0.06 | -0.00 | ok |
| losses (%) | 8.5 | 8.5 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-Spandrel slender s48

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1525.5 | 1525.5 | -0.0 | ok |
| phiMn (kip-ft) | 2292.9 | 2292.9 | +0.0 | ok |
| Mu/phiMn | 0.665 | 0.665 | -0.000 | ok |
| fps (ksi) | 236.9 | 236.9 | -0.0 | ok |
| Vu (kip) | 203.4 | 203.4 | +0.0 | ok |
| Vs req'd (kip) | 115.0 | 115.0 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 266 | 266 | -0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 1138 | 1138 | -0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 547 | 547 | -0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.03 | -0.03 | -0.00 | ok |
| total defl (in) | -0.06 | -0.06 | -0.00 | ok |
| losses (%) | 8.5 | 8.5 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-Spandrel slender s60

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1525.5 | 1525.5 | -0.0 | ok |
| phiMn (kip-ft) | 2292.9 | 2292.9 | +0.0 | ok |
| Mu/phiMn | 0.665 | 0.665 | -0.000 | ok |
| fps (ksi) | 236.9 | 236.9 | -0.0 | ok |
| Vu (kip) | 203.4 | 203.4 | +0.0 | ok |
| Vs req'd (kip) | 115.0 | 115.0 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 266 | 266 | -0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 1138 | 1138 | -0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 547 | 547 | -0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.03 | -0.03 | -0.00 | ok |
| total defl (in) | -0.06 | -0.06 | -0.00 | ok |
| losses (%) | 8.5 | 8.5 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-Spandrel stem rows pull 0.11

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1525.5 | 1525.5 | -0.0 | ok |
| phiMn (kip-ft) | 2268.1 | 2268.1 | +0.0 | ok |
| Mu/phiMn | 0.673 | 0.673 | -0.000 | ok |
| fps (ksi) | 209.8 | 209.8 | -0.0 | ok |
| Vu (kip) | 203.4 | 203.4 | +0.0 | ok |
| Vs req'd (kip) | 115.0 | 115.0 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 364 | 364 | -0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 853 | 853 | -0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 312 | 312 | -0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.03 | -0.03 | -0.00 | ok |
| total defl (in) | -0.03 | -0.03 | -0.00 | ok |
| losses (%) | 12.0 | 12.0 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.01% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-Spandrel top bars from 312 in x3

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 5842.0 | 5842.0 | -0.0 | ok |
| phiMn (kip-ft) | 2292.4 | 2292.4 | +0.0 | ok |
| Mu/phiMn | 2.548 | 2.548 | -0.000 | ok |
| fps (ksi) | 237.4 | 237.4 | -0.0 | ok |
| Vu (kip) | 584.2 | 584.2 | -0.0 | ok |
| Vs req'd (kip) | 622.8 | 622.8 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 2471 | 2471 | -0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 3940 | 3940 | -0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 1575 | 1575 | -0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -3.14 | -3.14 | +0.00 | ok |
| total defl (in) | -3.90 | -3.90 | +0.00 | ok |
| losses (%) | 7.0 | 7.0 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.01% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.01% | ok |
| Icr (cracked points) | 0.17% | KNOWN |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-Spandrel top bars negative crack spacing

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 7720.0 | 7720.0 | -0.0 | ok |
| phiMn (kip-ft) | 2320.4 | 2320.4 | +0.0 | ok |
| Mu/phiMn | 3.327 | 3.327 | -0.000 | ok |
| fps (ksi) | 238.2 | 238.2 | -0.0 | ok |
| Vu (kip) | 772.0 | 772.0 | -0.0 | ok |
| Vs req'd (kip) | 873.2 | 873.2 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 3396 | 3396 | -0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 5074 | 5074 | -0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 1969 | 1969 | -0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -4.19 | -4.19 | +0.00 | ok |
| total defl (in) | -5.59 | -5.59 | +0.00 | ok |
| losses (%) | 6.4 | 6.4 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.01% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.01% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-Spandrel torsion ACI bars fy40 ties fy75

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1525.5 | 1525.5 | +0.0 | ok |
| phiMn (kip-ft) | 3492.9 | 3492.9 | +0.0 | ok |
| Mu/phiMn | 0.437 | 0.437 | +0.000 | ok |
| fps (ksi) | 228.8 | 228.8 | -0.0 | ok |
| Vu (kip) | 203.4 | 203.4 | +0.0 | ok |
| Vs req'd (kip) | 115.0 | 115.0 | +0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 249 | 249 | +0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 1131 | 1131 | +0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 556 | 556 | +0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.03 | -0.03 | -0.00 | ok |
| total defl (in) | -0.06 | -0.06 | -0.00 | ok |
| losses (%) | 8.3 | 8.3 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (ACI, Eriksson Ao) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-Spandrel torsion ACI

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1525.5 | 1525.5 | -0.0 | ok |
| phiMn (kip-ft) | 2292.9 | 2292.9 | +0.0 | ok |
| Mu/phiMn | 0.665 | 0.665 | -0.000 | ok |
| fps (ksi) | 236.9 | 236.9 | -0.0 | ok |
| Vu (kip) | 203.4 | 203.4 | +0.0 | ok |
| Vs req'd (kip) | 115.0 | 115.0 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 266 | 266 | -0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 1138 | 1138 | -0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 547 | 547 | -0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.03 | -0.03 | -0.00 | ok |
| total defl (in) | -0.06 | -0.06 | -0.00 | ok |
| losses (%) | 8.5 | 8.5 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (ACI, Eriksson Ao) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-Spandrel torsion ZiaHsu

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1525.5 | 1525.5 | -0.0 | ok |
| phiMn (kip-ft) | 2292.9 | 2292.9 | +0.0 | ok |
| Mu/phiMn | 0.665 | 0.665 | -0.000 | ok |
| fps (ksi) | 236.9 | 236.9 | -0.0 | ok |
| Vu (kip) | 203.4 | 203.4 | +0.0 | ok |
| Vs req'd (kip) | 271.2 | 271.2 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 266 | 266 | -0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 1138 | 1138 | -0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 547 | 547 | -0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.03 | -0.03 | -0.00 | ok |
| total defl (in) | -0.06 | -0.06 | -0.00 | ok |
| losses (%) | 8.5 | 8.5 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-Spandrel untopped Dnc cracked

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 2499.0 | 2499.0 | -0.0 | ok |
| phiMn (kip-ft) | 2292.3 | 2292.3 | +0.0 | ok |
| Mu/phiMn | 1.090 | 1.090 | -0.000 | ok |
| fps (ksi) | 237.5 | 237.5 | -0.0 | ok |
| Vu (kip) | 333.2 | 333.2 | +0.0 | ok |
| Vs req'd (kip) | 288.1 | 288.1 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 795 | 795 | -0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 1822 | 1822 | -0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 1822 | 1822 | -0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | 0.00 | 0.00 | +0.00 | ok |
| total defl (in) | -0.58 | -0.58 | +0.00 | ok |
| losses (%) | 6.8 | 6.8 | +0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-Spandrel

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1525.5 | 1525.5 | -0.0 | ok |
| phiMn (kip-ft) | 2292.9 | 2292.9 | +0.0 | ok |
| Mu/phiMn | 0.665 | 0.665 | -0.000 | ok |
| fps (ksi) | 236.9 | 236.9 | -0.0 | ok |
| Vu (kip) | 203.4 | 203.4 | +0.0 | ok |
| Vs req'd (kip) | 115.0 | 115.0 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 266 | 266 | -0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 1138 | 1138 | -0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 547 | 547 | -0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.03 | -0.03 | -0.00 | ok |
| total defl (in) | -0.06 | -0.06 | -0.00 | ok |
| losses (%) | 8.5 | 8.5 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| torsion TuMax (slender) | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 8.12e+04 | 8.12e+04 | +0.04929 | ok - worst: start, 1.4D |
| Vu sustained (lb) | 8.12e+04 | 8.12e+04 | +0.04929 | ok - worst: start, 1.4D |
| service reaction (lb) | 5.8e+04 | 5.8e+04 | +0.03521 | ok - worst: start, 1.4D |
| Nu (lb) | 1.624e+04 | 1.624e+04 | +0.009858 | ok - worst: start, 1.4D |
| A1 (in2) | 93 | 93 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 93 | 93 | +0 | ok - worst: start, 1.4D |
| Cr | 0.7545 | 0.7545 | -2.748e-09 | ok - worst: start, 1.2D + 1.0L + 1.6R |
| phiBn (lb) | 2.326e+05 | 2.326e+05 | -0.0008473 | ok - worst: start, 1.2D + 1.0L + 1.6R |
| Utilization | -2.042 | -2.042 | +1.24e-06 | ok - worst: start, 1.4D |
| Acr vertical crack (in2) | 1440 | 1440 | -1.587e-10 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 336 | 336 | -3.701e-11 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.5307 | 0.5307 | +3.222e-07 | ok - worst: start, 1.4D |
| An (in2) | 0.3093 | 0.3093 | +1.878e-07 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Ash (in2) | 0.2622 | 0.2622 | +1.592e-07 | ok - worst: start, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 6000 | 6000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-Stadium Riser

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 273.6 | 273.6 | -0.0 | ok |
| phiMn (kip-ft) | 319.5 | 319.5 | +0.1 | ok |
| Mu/phiMn | 0.856 | 0.857 | -0.000 | ok |
| fps (ksi) | 266.8 | 266.8 | -0.0 | ok |
| Vu (kip) | 31.3 | 31.3 | -0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 377 | 377 | -0 | ok |
| ft Class U limit (psi) | 581 | 581 | +0 | ok |
| ft Class T limit (psi) | 930 | 930 | +0 | ok |
| fc total (psi) | 748 | 748 | +0 | ok |
| fc total limit (psi) | 3600 | 3600 | +0 | ok |
| fc sustained (psi) | 748 | 748 | +0 | ok |
| fc sustained limit (psi) | 2700 | 2700 | +0 | ok |
| live defl (in) | -0.10 | -0.10 | +0.00 | ok |
| total defl (in) | 0.00 | 0.00 | +0.00 | ok |
| losses (%) | 8.0 | 8.0 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.04% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 25.75% | KNOWN |
| delta fps (all Class C points) | 100.00% | KNOWN |
| Icr (cracked points) | 100.00% | KNOWN |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

| bearing | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Vu (lb) | 1.852e+04 | 1.852e+04 | -1.573e-05 | ok - worst: start, 1.4D |
| Vu sustained (lb) | 1.852e+04 | 1.852e+04 | -1.573e-05 | ok - worst: start, 1.4D |
| service reaction (lb) | 1.323e+04 | 1.323e+04 | -1.123e-05 | ok - worst: start, 1.4D |
| Nu (lb) | 3703 | 3703 | -3.145e-06 | ok - worst: start, 1.4D |
| A1 (in2) | 69 | 69 | +0 | ok - worst: start, 1.4D |
| A2 (in2) | 69 | 69 | +0 | ok - worst: start, 1.4D |
| Cr | 0.73 | 0.73 | -1.269e-10 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| phiBn (lb) | 1.67e+05 | 1.67e+05 | -2.902e-05 | ok - worst: end, 1.2D + 1.6L + 0.5R |
| Utilization | -6.644 | -6.644 | -5.643e-09 | ok - worst: start, 1.4D |
| Acr vertical crack (in2) | 238.8 | 238.8 | -4.421e-10 | ok - worst: start, 1.4D |
| Acr horizontal crack (in2) | 105.6 | 105.6 | -1.955e-10 | ok - worst: start, 1.4D |
| mu_e (Avf) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| mu_e (Ash) | 3.4 | 3.4 | +0 | ok - worst: start, 1.4D |
| Avf (in2) | 0.121 | 0.121 | -1.028e-10 | ok - worst: start, 1.4D |
| An (in2) | 0.07054 | 0.07054 | -5.99e-11 | ok - worst: start, 1.2D + 1.6L + 0.5R |
| Ash (in2) | 0.0598 | 0.0598 | -5.078e-11 | ok - worst: start, 1.4D |
| ld (in) | 21 | 21 | +0 | ok - worst: start, 1.4D |
| fy (psi) | 6e+04 | 6e+04 | +0 | ok - worst: start, 1.4D |
| f'c (psi) | 6000 | 6000 | +0 | ok - worst: start, 1.4D |
| reinforcement required | False | False | same | ok |
| confinement required | False | False | same | ok |

## T-girder template manual losses mixed pulls

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3847.5 | 3847.5 | +0.0 | ok |
| phiMn (kip-ft) | 4087.6 | 4087.6 | -0.0 | ok |
| Mu/phiMn | 0.935 | 0.935 | +0.000 | ok |
| fps (ksi) | 246.0 | 246.0 | +0.0 | ok |
| Vu (kip) | 307.8 | 307.8 | +0.0 | ok |
| Vs req'd (kip) | 170.0 | 170.0 | +0.0 | ok |
| vuh (psi) | 400.8 | 400.8 | +0.0 | ok |
| ft any fibre (psi) | 1506 | 1506 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 3266 | 3266 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 2627 | 2627 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -1.07 | -1.07 | -0.00 | ok |
| total defl (in) | -2.71 | -2.71 | -0.00 | ok |
| losses (%) | 12.0 | 12.0 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.01% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| delta fps (crack-control points) | 0.00% | ok |
| crack spacing limit | 0.00% | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |
| discrete points: Mu, Vc, phiMn | 0.00% | ok |
| discrete points: final losses | 0.00% | ok |

## T-girder template pattern

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3847.5 | 3847.5 | +0.0 | ok |
| phiMn (kip-ft) | 4758.9 | 4758.9 | -0.0 | ok |
| Mu/phiMn | 0.808 | 0.808 | +0.000 | ok |
| fps (ksi) | 253.7 | 253.7 | +0.0 | ok |
| Vu (kip) | 307.8 | 307.8 | +0.0 | ok |
| Vs req'd (kip) | 170.0 | 170.0 | +0.0 | ok |
| vuh (psi) | 400.8 | 400.8 | +0.0 | ok |
| ft any fibre (psi) | 917 | 917 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 3129 | 3129 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 2493 | 2493 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.33 | -0.33 | -0.00 | ok |
| total defl (in) | -1.39 | -1.39 | -0.00 | ok |
| losses (%) | 11.5 | 11.5 | -0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## T-girder template

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3847.5 | 3847.5 | +0.0 | ok |
| phiMn (kip-ft) | 4758.9 | 4758.9 | -0.0 | ok |
| Mu/phiMn | 0.808 | 0.808 | +0.000 | ok |
| fps (ksi) | 253.7 | 253.7 | +0.0 | ok |
| Vu (kip) | 307.8 | 307.8 | +0.0 | ok |
| Vs req'd (kip) | 170.0 | 170.0 | +0.0 | ok |
| vuh (psi) | 400.8 | 400.8 | +0.0 | ok |
| ft any fibre (psi) | 917 | 917 | +0 | ok |
| ft Class U limit (psi) | 671 | 671 | +0 | ok |
| ft Class T limit (psi) | 1073 | 1073 | +0 | ok |
| fc total (psi) | 3129 | 3129 | +0 | ok |
| fc total limit (psi) | 4800 | 4800 | +0 | ok |
| fc sustained (psi) | 2493 | 2493 | +0 | ok |
| fc sustained limit (psi) | 3600 | 3600 | +0 | ok |
| live defl (in) | -0.33 | -0.33 | -0.00 | ok |
| total defl (in) | -1.39 | -1.39 | -0.00 | ok |
| losses (%) | 11.5 | 11.5 | -0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| transfer..construction stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| topping compression (every combination) | 0.00% | ok |
| topping tension (every combination) | 0.00% | ok |
| phiMn along member | 0.00% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |
| horizontal shear vuh | 0.00% | ok |
| horizontal shear Av required | 0.00% | ok |
| horizontal shear phiVnh max | 0.00% | ok |
| torsion At/s required | 0.00% | ok |
| torsion Al required | 0.00% | ok |
| torsion Tc / Tmin | 0.00% | ok |
| torsion Tu | 0.00% | ok |
| crack control required (points differing) | 0 | ok |
| cracked fraction f_k (every stage and combination) | 0.00% | ok |
| live deflection along member (every combination) | 0.00% | ok |
| total deflection along member (every combination) | 0.00% | ok |
| cracking moment Mcr (sagging points) | 0.00% | ok |
| delta fps (all Class C points) | 0.00% | ok |
| Icr (cracked points) | 0.00% | ok |
| in-place losses ES/CR/SH/RE | 0.00% | ok |
| transfer..construction loss ES | 0.00% | ok |
| transfer..construction loss RE | 0.00% | ok |
| Mu along member (every combination) | 0.00% | ok |
| Vc along member (every combination) | 0.00% | ok |
| Vci along member (every combination) | 0.00% | ok |
| Vcw along member (every combination) | 0.00% | ok |

## Overall

PASS: every difference is within tolerance or documented.

