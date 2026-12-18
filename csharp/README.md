# Precast Solver: C# / Revit

This is a C# port of `dt_solver` (the solver, checks, products and GUI API) and of `ebf_api`. It runs inside Revit and shows the same one-column GUI pages in a WebView2 panel.

| Project | What it is | Targets |
|---|---|---|
| `PrecastSolver.Core` | Solver, dap / bearing / shortening checks, products, results, report, load tables, `ApiService` (the GUI API, in process) | netstandard2.0 (Revit 2021–2024) and net8.0 (Revit 2025+) |
| `PrecastSolver.Ebf` | Transactional read, edit and validate of Eriksson `.ebf` files (`EbfDocument`, `BeamFile`, the 53 ops). The round trip is byte-identical. | netstandard2.0, net8.0 |
| `PrecastSolver.Ebf.Cli` | The `ebf` command line, with the same commands and JSON as `python -m ebf_api` | net8.0 |
| `PrecastSolver.Revit` | Revit add-in. It adds a **Precast** tab with Precast Solver, Double Tee, T-Girder, L-Girder and Spandrel buttons. | net8.0-windows (2025), net48 (2021–2024) |
| `PrecastSolver.Revit.Host` | The same window as a standalone exe, for testing without Revit | net8.0-windows |
| `PrecastSolver.Tests` | 1065 xunit tests | net8.0 and net48 |

## Build, test, install

The .NET 8 SDK is installed per-user, at `%USERPROFILE%\.dotnet\dotnet.exe`.

```powershell
& "$env:USERPROFILE\.dotnet\dotnet.exe" test csharp\PrecastSolver.Tests                    # both runtimes
& "$env:USERPROFILE\.dotnet\dotnet.exe" run --project csharp\PrecastSolver.Revit.Host       # GUI without Revit
powershell -ExecutionPolicy Bypass -File csharp\PrecastSolver.Revit\deploy.ps1 -RevitYear 2025   # close Revit first
```

## How it is kept equal to the Python

- `golden/make_golden.py` records the Python GUI API's answers (open, validate, preview, analyze, loadtable) over 192 designs: 170 Eriksson cases, 6 templates, the samples and each product template.
- `GoldenTests` requires the C# to give the same answers within 1e-6, with report text compared line by line.
- The checks, foundation, products and ebf tests have their own golden data under `golden/`.
- When the Python changes, run `python csharp\golden\make_golden.py` and the tests again.
- `PORTING.md` has the translation rules. The `Py`, `PyDict` and `PyJson` helpers reproduce Python's formatting, rounding, dict order and JSON on .NET 8 and on .NET Framework 4.8.

## Notes

- The add-in compiles against reference copies of the Revit API from NuGet (Nice3point.Revit.Api 2025 / 2024), because Revit 2025.5's own DLLs are built for .NET 10. At run time Revit's own DLLs are used.
- Requests are answered in process at `https://precast-solver.invalid/` (a name that never resolves). At most 2 solver requests run at a time.
- Linking to Revit pieces (reading and writing piece parameters) is not built yet. `AnalyzeSelectedPieceCommand` marks where it goes.
