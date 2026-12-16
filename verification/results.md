# dt_solver vs Eriksson Beam v5.3 (demo) - verification results

Status: ok = within tolerance; KNOWN = documented difference (README); FAIL = unexplained.

## 3-stem tee 50ft

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 938.6 | 938.6 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | -0.0 | ok |
| Mu/phiMn | 1.062 | 1.062 | +0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 75.1 | 75.1 | +0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 20.4 | 20.4 | +0.0 | ok |
| ft any fibre (psi) | 556 | 556 | +0 | ok |
| fc total (psi) | 847 | 847 | -0 | ok |
| fc sustained (psi) | 847 | 847 | -0 | ok |
| live defl (in) | -0.57 | -0.28 | -0.30 (+107.1%) | KNOWN |
| total defl (in) | -0.77 | -0.48 | -0.30 (+62.5%) | KNOWN |
| losses (%) | 6.7 | 6.7 | -0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.23% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.24% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |

## DT 40ft

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 469.8 | 469.8 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | -0.0 | ok |
| Mu/phiMn | 0.532 | 0.532 | +0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 47.0 | 47.0 | +0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 12.8 | 12.8 | -0.0 | ok |
| ft any fibre (psi) | 55 | 55 | -0 | ok |
| fc total (psi) | 1005 | 1005 | -0 | ok |
| fc sustained (psi) | 1005 | 1005 | -0 | ok |
| live defl (in) | -0.06 | -0.06 | -0.00 | ok |
| total defl (in) | 0.00 | 0.00 | +0.00 | ok |
| losses (%) | 13.3 | 13.3 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.14% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.20% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |

## DT 45ft

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 594.6 | 594.6 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | -0.0 | ok |
| Mu/phiMn | 0.673 | 0.673 | +0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 52.9 | 52.9 | +0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 14.4 | 14.4 | +0.0 | ok |
| ft any fibre (psi) | 45 | 45 | -0 | ok |
| fc total (psi) | 960 | 960 | -0 | ok |
| fc sustained (psi) | 960 | 960 | -0 | ok |
| live defl (in) | -0.10 | -0.10 | -0.00 | ok |
| total defl (in) | 0.00 | 0.00 | +0.00 | ok |
| losses (%) | 11.6 | 11.6 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.15% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.20% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |

## DT 48ft pull75 fci4500

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 676.5 | 676.5 | +0.0 | ok |
| phiMn (kip-ft) | 734.2 | 734.2 | -0.0 | ok |
| Mu/phiMn | 0.921 | 0.921 | +0.000 | ok |
| fps (ksi) | 269.6 | 269.6 | -0.0 | ok |
| Vu (kip) | 56.4 | 56.4 | +0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 15.3 | 15.3 | +0.0 | ok |
| ft any fibre (psi) | 275 | 275 | +0 | ok |
| fc total (psi) | 1083 | 1083 | -0 | ok |
| fc sustained (psi) | 1083 | 1083 | -0 | ok |
| live defl (in) | -0.13 | -0.13 | -0.00 | ok |
| total defl (in) | -0.09 | -0.09 | -0.00 | ok |
| losses (%) | 8.7 | 8.7 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.24% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.19% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |

## DT 50ft 0.6 strands

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 859.1 | 859.1 | +0.0 | ok |
| phiMn (kip-ft) | 1035.8 | 1035.8 | -0.0 | ok |
| Mu/phiMn | 0.829 | 0.829 | +0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 68.7 | 68.7 | +0.0 | ok |
| Vs req'd (kip) | 2.6 | 2.6 | +0.0 | ok |
| vuh (psi) | 18.7 | 18.7 | +0.0 | ok |
| ft any fibre (psi) | 253 | 253 | +0 | ok |
| fc total (psi) | 1017 | 1017 | -0 | ok |
| fc sustained (psi) | 1017 | 1017 | -0 | ok |
| live defl (in) | -0.23 | -0.23 | -0.00 | ok |
| total defl (in) | -0.00 | 0.00 | -0.00 | ok |
| losses (%) | 12.5 | 12.5 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.16% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.21% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |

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

## DT 50ft handling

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
| fc total (psi) | 954 | 954 | -0 | ok |
| fc sustained (psi) | 954 | 954 | -0 | ok |
| live defl (in) | -0.23 | -0.23 | -0.00 | ok |
| total defl (in) | -0.02 | -0.01 | -0.00 | ok |
| losses (%) | 10.7 | 10.7 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.17% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.20% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |

## DT 50ft lightweight

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 805.0 | 805.0 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | -0.0 | ok |
| Mu/phiMn | 0.911 | 0.911 | +0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 64.4 | 64.4 | +0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 17.5 | 17.5 | +0.0 | ok |
| ft any fibre (psi) | 372 | 372 | +0 | ok |
| fc total (psi) | 907 | 907 | -0 | ok |
| fc sustained (psi) | 907 | 907 | -0 | ok |
| live defl (in) | -0.30 | -0.30 | -0.00 | ok |
| total defl (in) | 0.00 | 0.00 | +0.00 | ok |
| losses (%) | 13.2 | 13.2 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.15% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.20% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |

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
| fc total (psi) | 980 | 980 | -0 | ok |
| fc sustained (psi) | 980 | 980 | -0 | ok |
| live defl (in) | -0.43 | -0.27 | -0.16 (+57.9%) | KNOWN |
| total defl (in) | -0.34 | -0.18 | -0.16 (+88.9%) | KNOWN |
| losses (%) | 12.0 | 12.0 | +0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.21% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |

## DT 50ft mesh

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 859.1 | 859.1 | +0.0 | ok |
| phiMn (kip-ft) | 906.2 | 906.2 | -0.0 | ok |
| Mu/phiMn | 0.948 | 0.948 | +0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 68.7 | 68.7 | +0.0 | ok |
| Vs req'd (kip) | 2.6 | 2.6 | +0.0 | ok |
| vuh (psi) | 18.7 | 18.7 | +0.0 | ok |
| ft any fibre (psi) | 504 | 504 | +0 | ok |
| fc total (psi) | 942 | 942 | -0 | ok |
| fc sustained (psi) | 942 | 942 | -0 | ok |
| live defl (in) | -0.23 | -0.23 | -0.00 | ok |
| total defl (in) | -0.12 | -0.12 | -0.00 | ok |
| losses (%) | 9.7 | 9.7 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.18% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.21% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |

## DT 50ft point loads

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1079.1 | 1079.1 | -0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | -0.0 | ok |
| Mu/phiMn | 1.221 | 1.221 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 81.9 | 81.9 | -0.0 | ok |
| Vs req'd (kip) | 20.2 | 20.2 | -0.0 | ok |
| vuh (psi) | 22.3 | 22.3 | -0.0 | ok |
| ft any fibre (psi) | 935 | 935 | -0 | ok |
| fc total (psi) | 930 | 930 | +0 | ok |
| fc sustained (psi) | 930 | 930 | +0 | ok |
| live defl (in) | -1.74 | -1.56 | -0.18 (+11.8%) | KNOWN |
| total defl (in) | -1.76 | -1.58 | -0.18 (+11.7%) | KNOWN |
| losses (%) | 8.9 | 8.9 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.18% | ok |
| in-place stresses | 0.04% | ok |
| phiMn along member | 0.19% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |

## DT 50ft point moment

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 840.8 | 840.8 | -0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | -0.0 | ok |
| Mu/phiMn | 0.951 | 0.951 | -0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 69.5 | 69.5 | -0.0 | ok |
| Vs req'd (kip) | 3.6 | 3.6 | -0.0 | ok |
| vuh (psi) | 18.9 | 18.9 | -0.0 | ok |
| ft any fibre (psi) | 470 | 470 | -0 | ok |
| fc total (psi) | 945 | 945 | +0 | ok |
| fc sustained (psi) | 945 | 945 | +0 | ok |
| live defl (in) | -0.23 | -0.23 | +0.00 | ok |
| total defl (in) | -0.11 | -0.11 | -0.00 | ok |
| losses (%) | 9.8 | 9.8 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.18% | ok |
| in-place stresses | 0.03% | ok |
| phiMn along member | 0.19% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |

## DT 50ft pull75

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 859.1 | 859.1 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | -0.0 | ok |
| Mu/phiMn | 0.972 | 0.972 | +0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 68.7 | 68.7 | +0.0 | ok |
| Vs req'd (kip) | 2.6 | 2.6 | +0.0 | ok |
| vuh (psi) | 18.7 | 18.7 | +0.0 | ok |
| ft any fibre (psi) | 406 | 406 | +0 | ok |
| fc total (psi) | 1021 | 1021 | -0 | ok |
| fc sustained (psi) | 1021 | 1021 | -0 | ok |
| live defl (in) | -0.23 | -0.23 | -0.00 | ok |
| total defl (in) | -0.02 | -0.02 | -0.00 | ok |
| losses (%) | 10.6 | 10.6 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.23% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.21% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |

## DT 50ft rebar

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 859.1 | 859.1 | +0.0 | ok |
| phiMn (kip-ft) | 1022.6 | 1022.6 | -0.0 | ok |
| Mu/phiMn | 0.840 | 0.840 | +0.000 | ok |
| fps (ksi) | 269.4 | 269.4 | -0.0 | ok |
| Vu (kip) | 68.7 | 68.7 | +0.0 | ok |
| Vs req'd (kip) | 2.6 | 2.6 | +0.0 | ok |
| vuh (psi) | 18.7 | 18.7 | +0.0 | ok |
| ft any fibre (psi) | 488 | 488 | +0 | ok |
| fc total (psi) | 918 | 918 | -0 | ok |
| fc sustained (psi) | 918 | 918 | -0 | ok |
| live defl (in) | -0.23 | -0.23 | -0.00 | ok |
| total defl (in) | -0.13 | -0.12 | -0.00 | ok |
| losses (%) | 9.6 | 9.6 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.18% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.24% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |

## DT 50ft untopped

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 324.1 | 324.1 | +0.0 | ok |
| phiMn (kip-ft) | 793.7 | 793.7 | -0.0 | ok |
| Mu/phiMn | 0.408 | 0.408 | +0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 25.9 | 25.9 | -0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 75 | 75 | +0 | ok |
| fc total (psi) | 1054 | 1054 | +0 | ok |
| fc sustained (psi) | 1054 | 1054 | +0 | ok |
| live defl (in) | -0.05 | -0.05 | -0.00 | ok |
| total defl (in) | 0.00 | 0.00 | +0.00 | ok |
| losses (%) | 12.9 | 12.9 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.18% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.19% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |

## DT 50ft wind pressure suction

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

## DT 55ft

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 888.2 | 888.2 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | -0.0 | ok |
| Mu/phiMn | 1.005 | 1.005 | +0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 64.6 | 64.6 | +0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 17.6 | 17.6 | +0.0 | ok |
| ft any fibre (psi) | 640 | 640 | +0 | ok |
| fc total (psi) | 891 | 891 | -0 | ok |
| fc sustained (psi) | 891 | 891 | -0 | ok |
| live defl (in) | -0.85 | -0.57 | -0.28 (+48.1%) | KNOWN |
| total defl (in) | -1.09 | -0.81 | -0.28 (+34.0%) | KNOWN |
| losses (%) | 7.7 | 7.7 | -0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.21% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.20% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |

## DT 56ft bearing offset roof

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 894.0 | 894.0 | +0.0 | ok |
| phiMn (kip-ft) | 1020.0 | 1020.0 | -0.0 | ok |
| Mu/phiMn | 0.876 | 0.876 | +0.000 | ok |
| fps (ksi) | 269.4 | 269.4 | -0.0 | ok |
| Vu (kip) | 65.0 | 65.0 | +0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 17.7 | 17.7 | +0.0 | ok |
| ft any fibre (psi) | 449 | 449 | +0 | ok |
| fc total (psi) | 1124 | 1124 | -0 | ok |
| fc sustained (psi) | 1124 | 1124 | -0 | ok |
| live defl (in) | 0.00 | 0.00 | +0.00 | ok |
| total defl (in) | -0.72 | -0.72 | -0.00 | ok |
| losses (%) | 8.3 | 8.3 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.19% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.26% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |

## DT 60ft cantilever pattern

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 769.3 | 769.3 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | -0.0 | ok |
| Mu/phiMn | 0.870 | 0.870 | +0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 60.1 | 60.1 | +0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 17.0 | 16.4 | +0.6 (+3.9%) | KNOWN |
| ft any fibre (psi) | 352 | 352 | +0 | ok |
| fc total (psi) | 1538 | 1538 | +0 | ok |
| fc sustained (psi) | 1491 | 1491 | +0 | ok |
| live defl (in) | -0.18 | -0.18 | -0.00 | ok |
| total defl (in) | -0.46 | -0.46 | +0.00 | ok |
| losses (%) | 9.8 | 9.8 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.26% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.81% | ok |
| phiVn along member | 17.51% | KNOWN |
| final prestress force | 0.00% | ok |

## DT 60ft cantilever

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 756.8 | 756.8 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | -0.0 | ok |
| Mu/phiMn | 0.856 | 0.856 | +0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 59.6 | 59.6 | +0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 17.0 | 16.2 | +0.8 (+4.8%) | KNOWN |
| ft any fibre (psi) | 329 | 329 | +0 | ok |
| fc total (psi) | 1538 | 1538 | +0 | ok |
| fc sustained (psi) | 1491 | 1491 | +0 | ok |
| live defl (in) | -0.17 | -0.17 | -0.00 | ok |
| total defl (in) | -0.45 | -0.45 | +0.00 | ok |
| losses (%) | 9.8 | 9.8 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.26% | ok |
| release As required | 0.00% | ok |
| release As provided | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.81% | ok |
| phiVn along member | 17.51% | KNOWN |
| final prestress force | 0.00% | ok |

## DT 60ft harped 1pt

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1057.0 | 1057.0 | +0.0 | ok |
| phiMn (kip-ft) | 955.3 | 955.3 | -0.0 | ok |
| Mu/phiMn | 1.105 | 1.105 | +0.000 | ok |
| fps (ksi) | 269.6 | 269.6 | +0.0 | ok |
| Vu (kip) | 70.5 | 70.5 | +0.0 | ok |
| Vs req'd (kip) | 4.9 | 4.9 | +0.0 | ok |
| vuh (psi) | 19.2 | 19.2 | +0.0 | ok |
| ft any fibre (psi) | 879 | 879 | +0 | ok |
| fc total (psi) | 904 | 904 | -0 | ok |
| fc sustained (psi) | 904 | 904 | -0 | ok |
| live defl (in) | -1.99 | -1.73 | -0.26 (+14.8%) | KNOWN |
| total defl (in) | -2.53 | -2.27 | -0.26 (+11.3%) | KNOWN |
| losses (%) | 7.7 | 7.7 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.23% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.19% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |

## DT 60ft rebar

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1057.0 | 1057.0 | +0.0 | ok |
| phiMn (kip-ft) | 1051.5 | 1051.5 | -0.0 | ok |
| Mu/phiMn | 1.005 | 1.005 | +0.000 | ok |
| fps (ksi) | 269.4 | 269.4 | -0.0 | ok |
| Vu (kip) | 70.5 | 70.5 | +0.0 | ok |
| Vs req'd (kip) | 4.9 | 4.9 | +0.0 | ok |
| vuh (psi) | 19.2 | 19.2 | +0.0 | ok |
| ft any fibre (psi) | 1028 | 1028 | +0 | ok |
| fc total (psi) | 861 | 861 | +0 | ok |
| fc sustained (psi) | 851 | 851 | -0 | ok |
| live defl (in) | -1.62 | -1.60 | -0.02 (+1.2%) | ok |
| total defl (in) | -2.39 | -2.37 | -0.02 (+0.9%) | ok |
| losses (%) | 7.0 | 7.0 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.26% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.21% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |

## DT 60ft stirrups

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1057.0 | 1057.0 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | -0.0 | ok |
| Mu/phiMn | 1.196 | 1.196 | +0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 70.5 | 70.5 | +0.0 | ok |
| Vs req'd (kip) | 4.9 | 4.9 | +0.0 | ok |
| vuh (psi) | 19.2 | 19.2 | +0.0 | ok |
| ft any fibre (psi) | 1068 | 1068 | +0 | ok |
| fc total (psi) | 885 | 885 | -0 | ok |
| fc sustained (psi) | 885 | 885 | -0 | ok |
| live defl (in) | -2.84 | -2.84 | +0.01 | ok |
| total defl (in) | -3.61 | -3.62 | +0.01 | ok |
| losses (%) | 7.1 | 7.1 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.26% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.20% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |

## DT 60ft

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1057.0 | 1057.0 | +0.0 | ok |
| phiMn (kip-ft) | 883.9 | 883.9 | -0.0 | ok |
| Mu/phiMn | 1.196 | 1.196 | +0.000 | ok |
| fps (ksi) | 269.5 | 269.5 | -0.0 | ok |
| Vu (kip) | 70.5 | 70.5 | +0.0 | ok |
| Vs req'd (kip) | 4.9 | 4.9 | +0.0 | ok |
| vuh (psi) | 19.2 | 19.2 | +0.0 | ok |
| ft any fibre (psi) | 1068 | 1068 | +0 | ok |
| fc total (psi) | 885 | 885 | -0 | ok |
| fc sustained (psi) | 885 | 885 | -0 | ok |
| live defl (in) | -2.84 | -2.84 | +0.01 | ok |
| total defl (in) | -3.61 | -3.62 | +0.01 | ok |
| losses (%) | 7.1 | 7.1 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.26% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.20% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |

## DT 62ft 16 strands

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1051.8 | 1051.8 | +0.0 | ok |
| phiMn (kip-ft) | 1251.4 | 1251.4 | -0.0 | ok |
| Mu/phiMn | 0.841 | 0.841 | +0.000 | ok |
| fps (ksi) | 269.1 | 269.1 | -0.0 | ok |
| Vu (kip) | 67.9 | 67.9 | +0.0 | ok |
| Vs req'd (kip) | 1.5 | 1.5 | +0.0 | ok |
| vuh (psi) | 18.5 | 18.5 | +0.0 | ok |
| ft any fibre (psi) | 575 | 575 | +0 | ok |
| fc total (psi) | 1608 | 1608 | -0 | ok |
| fc sustained (psi) | 1608 | 1608 | -0 | ok |
| live defl (in) | -0.46 | -0.36 | -0.10 (+28.4%) | KNOWN |
| total defl (in) | -0.78 | -0.67 | -0.10 (+15.3%) | KNOWN |
| losses (%) | 10.2 | 10.2 | -0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.20% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.44% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |

## Single tee 50ft

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 639.7 | 639.7 | +0.0 | ok |
| phiMn (kip-ft) | 869.1 | 869.1 | -0.0 | ok |
| Mu/phiMn | 0.736 | 0.736 | +0.000 | ok |
| fps (ksi) | 269.0 | 269.0 | -0.0 | ok |
| Vu (kip) | 51.2 | 51.2 | +0.0 | ok |
| Vs req'd (kip) | 23.7 | 23.7 | +0.0 | ok |
| vuh (psi) | 27.8 | 27.8 | +0.0 | ok |
| ft any fibre (psi) | 206 | 206 | +1 | ok |
| fc total (psi) | 2146 | 2140 | +7 (+0.3%) | ok |
| fc sustained (psi) | 2146 | 2140 | +7 (+0.3%) | ok |
| live defl (in) | -0.45 | -0.45 | -0.00 | ok |
| total defl (in) | 0.00 | 0.00 | +0.00 | ok |
| losses (%) | 22.6 | 22.6 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.13% | ok |
| release As required | 0.12% | ok |
| release As provided | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 0.49% | ok |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |

## T-Hollow Core 2ft

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 52.4 | 52.4 | +0.0 | ok |
| phiMn (kip-ft) | 35.8 | 35.9 | -0.0 | ok |
| Mu/phiMn | 1.463 | 1.463 | +0.000 | ok |
| fps (ksi) | 265.6 | 265.6 | -0.0 | ok |
| Vu (kip) | 7.0 | 7.0 | +0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 91.1 | 91.1 | +0.0 | ok |
| ft any fibre (psi) | 1529 | 1529 | +0 | ok |
| fc total (psi) | 2038 | 2038 | +0 | ok |
| fc sustained (psi) | 1307 | 1307 | +0 | ok |
| live defl (in) | -4.35 | -5.54 | +1.19 (-21.4%) | KNOWN |
| total defl (in) | -5.86 | -7.05 | +1.19 (-16.8%) | KNOWN |
| losses (%) | 6.9 | 6.9 | -0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.30% | ok |
| in-place stresses | 0.04% | ok |
| phiMn along member | 2.32% | KNOWN |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |

## T-Hollow Core Slab

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 24.8 | 24.8 | +0.0 | ok |
| phiMn (kip-ft) | 27.8 | 27.8 | -0.0 | ok |
| Mu/phiMn | 0.892 | 0.892 | +0.000 | ok |
| fps (ksi) | 267.0 | 267.0 | -0.0 | ok |
| Vu (kip) | 3.3 | 3.3 | +0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 43.0 | 43.0 | +0.0 | ok |
| ft any fibre (psi) | 652 | 652 | +0 | ok |
| fc total (psi) | 1333 | 1333 | +0 | ok |
| fc sustained (psi) | 1150 | 1150 | +0 | ok |
| live defl (in) | -0.58 | -0.37 | -0.21 (+57.8%) | KNOWN |
| total defl (in) | -1.97 | -1.76 | -0.21 (+12.1%) | KNOWN |
| losses (%) | 5.8 | 5.8 | -0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.33% | ok |
| in-place stresses | 0.04% | ok |
| phiMn along member | 1.64% | KNOWN |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |

## T-Inverted T top steel

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3847.5 | 3847.5 | +0.0 | ok |
| phiMn (kip-ft) | 4795.5 | 4780.3 | +15.2 (+0.3%) | ok |
| Mu/phiMn | 0.802 | 0.805 | -0.003 (-0.3%) | ok |
| fps (ksi) | 255.5 | 254.2 | +1.3 (+0.5%) | ok |
| Vu (kip) | 307.8 | 307.8 | +0.0 | ok |
| Vs req'd (kip) | 170.0 | 170.0 | +0.0 | ok |
| vuh (psi) | 400.8 | 400.8 | +0.0 | ok |
| ft any fibre (psi) | 894 | 894 | +0 | ok |
| fc total (psi) | 3060 | 3060 | +0 | ok |
| fc sustained (psi) | 2431 | 2431 | +0 | ok |
| live defl (in) | -0.35 | -0.32 | -0.03 (+9.7%) | KNOWN |
| total defl (in) | -1.36 | -1.33 | -0.03 (+2.4%) | ok |
| losses (%) | 11.6 | 11.6 | -0.0 | ok |
| service class | T | T | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.10% | ok |
| release As required | 0.17% | ok |
| release As provided | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 2.58% | KNOWN |
| phiVn along member | 2.18% | KNOWN |
| final prestress force | 0.00% | ok |

## T-Inverted T untopped

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 3744.4 | 3744.4 | -0.0 | ok |
| phiMn (kip-ft) | 3608.4 | 3616.7 | -8.4 (-0.2%) | ok |
| Mu/phiMn | 1.038 | 1.035 | +0.002 (+0.2%) | ok |
| fps (ksi) | 244.4 | 244.9 | -0.4 (-0.2%) | ok |
| Vu (kip) | 299.5 | 299.5 | +0.0 | ok |
| Vs req'd (kip) | 159.0 | 159.0 | +0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 1128 | 1128 | -0 | ok |
| fc total (psi) | 3735 | 3735 | -0 | ok |
| fc sustained (psi) | 2505 | 2505 | -0 | ok |
| live defl (in) | -0.69 | -0.71 | +0.02 (-2.5%) | ok |
| total defl (in) | -1.59 | -1.61 | +0.02 (-1.0%) | ok |
| losses (%) | 11.7 | 11.7 | +0.0 | ok |
| service class | C | C | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.10% | ok |
| release As required | 0.17% | ok |
| release As provided | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 4.94% | KNOWN |
| phiVn along member | 3.84% | KNOWN |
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

## T-L Beam top steel

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 2151.4 | 2151.4 | +0.0 | ok |
| phiMn (kip-ft) | 3879.3 | 3828.0 | +51.3 (+1.3%) | KNOWN |
| Mu/phiMn | 0.555 | 0.558 | -0.004 (-0.7%) | KNOWN |
| fps (ksi) | 253.0 | 251.1 | +1.9 (+0.8%) | ok |
| Vu (kip) | 172.1 | 172.1 | +0.0 | ok |
| Vs req'd (kip) | 139.7 | 139.7 | +0.0 | ok |
| vuh (psi) | 224.1 | 224.1 | +0.0 | ok |
| ft any fibre (psi) | 339 | 339 | -0 | ok |
| fc total (psi) | 1682 | 1682 | +0 | ok |
| fc sustained (psi) | 1639 | 1639 | -0 | ok |
| live defl (in) | -0.15 | -0.15 | -0.00 | ok |
| total defl (in) | -0.17 | -0.16 | -0.00 | ok |
| losses (%) | 14.1 | 14.1 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.11% | ok |
| release As required | 0.18% | ok |
| release As provided | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 2.93% | KNOWN |
| phiVn along member | 0.67% | ok |
| final prestress force | 0.00% | ok |

## T-L Beam untopped

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 2083.4 | 2083.4 | -0.0 | ok |
| phiMn (kip-ft) | 3383.9 | 3361.7 | +22.2 (+0.7%) | KNOWN |
| Mu/phiMn | 0.616 | 0.616 | -0.000 | ok |
| fps (ksi) | 246.2 | 246.5 | -0.4 (-0.1%) | ok |
| Vu (kip) | 166.7 | 166.7 | -0.0 | ok |
| Vs req'd (kip) | 134.9 | 134.9 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 347 | 347 | +0 | ok |
| fc total (psi) | 1929 | 1929 | -0 | ok |
| fc sustained (psi) | 1646 | 1646 | +0 | ok |
| live defl (in) | -0.21 | -0.21 | -0.00 | ok |
| total defl (in) | -0.07 | -0.06 | -0.00 | ok |
| losses (%) | 14.3 | 14.3 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.11% | ok |
| release As required | 0.18% | ok |
| release As provided | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 3.61% | KNOWN |
| phiVn along member | 0.76% | ok |
| final prestress force | 0.00% | ok |

## T-L Beam

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 2151.4 | 2151.4 | +0.0 | ok |
| phiMn (kip-ft) | 3867.9 | 3815.9 | +52.1 (+1.4%) | KNOWN |
| Mu/phiMn | 0.556 | 0.560 | -0.004 (-0.7%) | KNOWN |
| fps (ksi) | 252.8 | 250.7 | +2.0 (+0.8%) | ok |
| Vu (kip) | 172.1 | 172.1 | +0.0 | ok |
| Vs req'd (kip) | 139.7 | 139.7 | +0.0 | ok |
| vuh (psi) | 224.1 | 224.1 | +0.0 | ok |
| ft any fibre (psi) | 343 | 343 | -0 | ok |
| fc total (psi) | 1703 | 1703 | +0 | ok |
| fc sustained (psi) | 1640 | 1640 | -0 | ok |
| live defl (in) | -0.15 | -0.15 | -0.00 | ok |
| total defl (in) | -0.18 | -0.18 | -0.00 | ok |
| losses (%) | 14.1 | 14.1 | -0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.11% | ok |
| release As required | 0.18% | ok |
| release As provided | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 2.93% | KNOWN |
| phiVn along member | 0.67% | ok |
| final prestress force | 0.00% | ok |

## T-Spandrel

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 1525.5 | 1525.5 | -0.0 | ok |
| phiMn (kip-ft) | 2290.1 | 2292.9 | -2.8 (-0.1%) | ok |
| Mu/phiMn | 0.666 | 0.665 | +0.001 | ok |
| fps (ksi) | 236.8 | 236.9 | -0.1 | ok |
| Vu (kip) | 203.4 | 203.4 | +0.0 | ok |
| Vs req'd (kip) | 115.0 | 115.0 | -0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 276 | 266 | +10 (+3.6%) | KNOWN |
| fc total (psi) | 1143 | 1138 | +5 (+0.4%) | ok |
| fc sustained (psi) | 552 | 547 | +5 (+0.9%) | ok |
| live defl (in) | -0.03 | -0.03 | -0.00 | ok |
| total defl (in) | -0.06 | -0.06 | -0.00 | ok |
| losses (%) | 9.3 | 8.5 | +0.8 (+9.7%) | KNOWN |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 7.14% | KNOWN |
| in-place stresses | 19.41% | KNOWN |
| phiMn along member | 2.32% | KNOWN |
| phiVn along member | 0.86% | ok |
| final prestress force | 6.69% | KNOWN |

## T-Stadium Riser

| Quantity | dt_solver | Eriksson | Diff | Status |
|---|---:|---:|---:|---|
| Mu (kip-ft) | 273.6 | 273.6 | -0.0 | ok |
| phiMn (kip-ft) | 319.5 | 319.5 | +0.0 | ok |
| Mu/phiMn | 0.856 | 0.857 | -0.000 | ok |
| fps (ksi) | 266.8 | 266.8 | -0.0 | ok |
| Vu (kip) | 31.3 | 31.3 | -0.0 | ok |
| Vs req'd (kip) | 0.0 | 0.0 | +0.0 | ok |
| vuh (psi) | 0.0 | 0.0 | +0.0 | ok |
| ft any fibre (psi) | 377 | 377 | -0 | ok |
| fc total (psi) | 748 | 748 | +0 | ok |
| fc sustained (psi) | 748 | 748 | +0 | ok |
| live defl (in) | -0.10 | -0.10 | -0.00 | ok |
| total defl (in) | 0.00 | 0.00 | +0.00 | ok |
| losses (%) | 8.0 | 8.0 | +0.0 | ok |
| service class | U | U | same | ok |

| Point-by-point (worst over all analysis points) | Difference | Status |
|---|---:|---|
| transfer stresses | 0.20% | ok |
| release As required | 0.24% | ok |
| release As provided | 0.00% | ok |
| in-place stresses | 0.00% | ok |
| phiMn along member | 1.58% | KNOWN |
| phiVn along member | 0.00% | ok |
| final prestress force | 0.00% | ok |

## Overall

PASS: every difference is within tolerance or documented.

