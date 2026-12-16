# eriksson_beam

Script Eriksson Beam v5 from Python: read/write `.ebf` files, change spans and loads, run Eriksson's own analysis headlessly, and get results back as Python objects or CSV.

The analysis is Eriksson's engine (`ErikssonDataStructure.dll`), loaded in place from the install folder through pythonnet. Every run first performs the same licence check `ErikssonBeam.exe` does at startup, and stops if it fails.

## Setup (already done on this machine)

Eriksson Beam is 32-bit, so this needs **32-bit Python** (≥ 3.11):

```bash
%LOCALAPPDATA%\Programs\python312-x86\python.exe -m venv .venv32
.venv32\Scripts\python.exe -m pip install pythonnet==3.2.1
```

Then put the `tools` folder on `PYTHONPATH` (or run from inside it). If Beam isn't installed in the default place, set `ERIKSSON_BEAM_DIR`.

### Eriksson's "License" window

If Eriksson's licence-management window ("License") appears during the licence check, it is **closed automatically after 0.5 s**, the same as clicking its X / Close. Eriksson's code then decides the outcome: on this machine that's demo mode. If the check fails after the window closes (for example, once the demo period is over), the run stops with `LicenceError`, exactly as before. The status line says when this happened, e.g. `Licence: valid (, licence 0, DEMO MODE); Eriksson licence window auto-closed 'License' window after 0.50 s`.

Only a window titled exactly `License` belonging to the script's own process is closed. Nothing in it is clicked or filled in, and Eriksson Beam itself is never touched. A small helper process (`_licence_window.py`) does the closing, because Python is blocked inside Eriksson's dialog while it is open.

To change it: `verify_licence(auto_close_after=2.0)`, or set env `ERIKSSON_LICENCE_AUTOCLOSE` (seconds; `0` / `off` leaves the window for you to answer).

## Scripting

```python
from eriksson_beam import Beam, run_batch

beam = Beam.open(r"C:\Users\erikr\Desktop\Test File.ebf")
beam.span_ft = 60          # ConcreteExtents.Length / 12
beam.live_plf = 500        # Live on the single uniform load (plf)
beam.sdl_plf = 120         # DeadComposite on the same load (plf)
r = beam.analyse()

print(r.status, r.flexure_util, r.mu_kft, r.phi_mn_kft)
print(r.service_class, r.ft_psi, r.defl_live_in, r.live_span_ratio)
beam.save(r"C:\temp\60ft.ebf")   # Eriksson's own BeamProject.Save

# A span sweep without writing a CSV first
rows = [{"name": f"DT {s}ft", "span_ft": s, "live_plf": 500} for s in range(40, 66, 5)]
for name, res in run_batch(rows, r"C:\Users\erikr\Desktop\Test File.ebf", r"C:\temp\sweep"):
    print(name, res.status, round(res.flexure_util, 3))
```

`r.as_dict()` gives a plain dict (handy for `pandas.DataFrame([...])`). `beam.project` is the raw Eriksson `BeamProject` for anything not wrapped.

### Results fields

| Field | Meaning |
|---|---|
| `status` / `passes` | PASS = flexure ≤ 1.0, class U/T, compression within limits, both deflections within allowables |
| `flexure_util`, `mu_kft`, `phi_mn_kft`, `fps_ksi` | Mu/φMn, factored moment, capacity, strand stress |
| `shear_util`, `vu_k`, `phi_vn_k`, `vs_req_k` | Vu/φVn, factored shear, capacity, Vs required. Over 1.0 means stirrups are needed; it is not counted as a failure |
| `vuh_psi` | horizontal shear stress |
| `service_class`, `ft_psi`, `class_u_limit_psi`, `class_t_limit_psi` | tension class and stresses |
| `fc_total_psi` / `fc_sust_psi` (+ `_limit_psi`) | compression stresses and limits |
| `defl_total_in`, `defl_live_in` (+ `_allow_in`), `live_span_ratio` | deflections (negative = down) |
| `losses_pct` | total prestress loss at the flexure point |
| `messages` | Eriksson's analysis messages, de-duplicated |

## Command line

```bash
python -m eriksson_beam report "Test File.ebf"
python -m eriksson_beam batch spans.csv --template "Test File.ebf" --out results\run1
python -m eriksson_beam decode "Test File.ebf" "Test File.json"
python -m eriksson_beam encode "Test File.json" "Test File.ebf"
```

`spans.csv` needs a header with `span_ft`, plus optional `name`, `live_plf` and `sdl_plf`. A blank cell keeps the template's value. Batch writes one `.ebf` per row (open any of them in Beam) and `results.csv`. `decode` / `encode` are pure Python and work without .NET or Beam, and the round trip is byte-identical.

## Limits

- Width is not an input: use one template `.ebf` per DT width.
- Load inputs assume the template has exactly one uniform (distributed) load.
- Results are only as valid as Eriksson's licence state. On this machine Beam reports demo mode.
