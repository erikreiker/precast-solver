# Precast Solver (dt_solver)

Independent ACI 318-14 / PCI 7th ed. solver for pretensioned precast members: double, single and
multi-stem tees, inverted tees, L beams, spandrels, hollow core, stadium risers and free polygons.
Every feature is checked against Eriksson Beam v5.3 on 37 verification cases.

The solver and its browser GUI are pure Python 3.8+ with no packages. Eriksson Beam is **not**
needed to run it, only to build new verification cases.

## Quick start

```powershell
python -m dt_solver gui                                   # GUI at http://127.0.0.1:8765/
python -m dt_solver analyze "samples\DT 50ft demo.json"
python -m dt_solver loadtable "samples\DT 50ft demo.json" --spans 40:64:4
python -m dt_solver verify                                # compare with Eriksson on all 37 cases
```

On Windows you can also double-click `Start GUI.bat`.

## Layout

| Folder | Contents |
|---|---|
| `dt_solver/` | the solver and GUI (`dt_solver/gui`); `dt_solver/README.md` is the manual |
| `verification/` | the Eriksson cases (`cases/`), Eriksson's saved results (`reference/`), comparison tools |
| `eriksson_beam/` | scripting for Eriksson Beam (needs a licensed install, 32-bit Python + pythonnet) |
| `samples/` | example designs |

See [HANDOFF.md](HANDOFF.md) for project state and remaining work, `READ ME FIRST.txt` and
`HOW TO USE.txt` for more detail, and [FINDINGS.md](FINDINGS.md) for Eriksson scripting notes.

## Eriksson scripting setup (optional)

Install Eriksson Beam v5 (or set `ERIKSSON_BEAM_DIR`) and 32-bit Python 3.12, then:

```powershell
python -m venv .venv32
.venv32\Scripts\pip install pythonnet==3.2.1
```

Eriksson Beam is commercial software and is not included in this repository.
