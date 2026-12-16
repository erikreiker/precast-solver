# dt_solver vs Eriksson Beam v5.3 (demo) - verification results

Status: ok = within tolerance; KNOWN = documented difference (README); FAIL = unexplained.

## DT 50ft 750

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 859.1 | 859.1 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | -0.0 | ok |
| Mu/phiMn | 0.972 | 0.972 | +0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 68.7 | 68.7 | +0.0 | ok |
| Vs req'd (kip) | 2.6 | 2.6 | +0.0 | ok |
| vuh (psi) | 18.7 | 18.7 | +0.0 | ok |
| ft any fibre (psi) | 506 | 506 | +0 | ok |
| fc total (psi) | 944 | 944 | -0 | ok |
| fc sustained (psi) | 944 | 944 | -0 | ok |
| live defl (in) | -0.23 | -0.23 | -0.00 | ok |
| total defl (in) | -0.12 | -0.12 | -0.00 | ok |
| losses (%) | 9.7 | 9.7 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.18% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.19% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |

## T-Inverted T

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3847.5 | 3847.5 | +0.0 | ok |
| phiMn (kip-ft) | 4775.1 | 4758.9 | +16.2 (+0.3%) | ok |
| Mu/phiMn | 0.806 | 0.808 | -0.003 (-0.3%) | ok |
| fps (ksi) | 255.0 | 253.7 | +1.4 (+0.5%) | ok |
| Vu (kip) | 307.8 | 307.8 | +0.0 | ok |
| Vs req'd (kip) | 170.0 | 170.0 | +0.0 | ok |
| vuh (psi) | 400.8 | 400.8 | +0.0 | ok |
| ft any fibre (psi) | 917 | 917 | +0 | ok |
| fc total (psi) | 3129 | 3129 | +0 | ok |
| fc sustained (psi) | 2493 | 2493 | +0 | ok |
| live defl (in) | -0.36 | -0.33 | -0.03 (+8.7%) | KNOWN |
| total defl (in) | -1.42 | -1.39 | -0.03 (+2.2%) | ok |
| losses (%) | 11.5 | 11.5 | -0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.10% | ok |
| release As required | 0.17% | ok |
| release As provided | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 2.71% | KNOWN |
| phiVn along member | 2.29% | KNOWN |
| final prestress force | 0.00% | ok |

## Overall

PASS: every difference is within tolerance or documented.

