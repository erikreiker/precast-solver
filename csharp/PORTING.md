# Porting rules (Python `dt_solver` / `ebf_api` → C#)

Every agent porting a module follows these, so files written in parallel fit together without anyone seeing the other's code.

## Goal

The C# must give the **same answers** as the Python: the same numbers, the same strings and the same JSON. It is a line-by-line translation. Do not redesign, "fix" or simplify the engineering.

- Keep every branch, every Eriksson-matching option and every comment that explains *why*.
- If the Python looks wrong, port it as it is and add a `// PY-NOTE:` comment.

Acceptance test: `PrecastSolver.Tests` replays `csharp/golden/out/*.json`. That is every GUI API call over 132 designs, recorded from the Python by `csharp/golden/make_golden.py`. The C# must reproduce it within the tolerance in `GoldenCompare`.

## Layout

| Python | C# project / folder | Namespace |
|---|---|---|
| `dt_solver/{shapes,section,model,statics,cracked,validate,json_input,ebf_import}.py`, `eriksson_beam/codec.py` | `PrecastSolver.Core/` | `PrecastSolver` |
| `dt_solver/solver.py` | `PrecastSolver.Core/Solver/` (partial class `DoubleTeeSolver` split over files) | `PrecastSolver` |
| `dt_solver/{loadtable,report}.py` | `PrecastSolver.Core/` | `PrecastSolver` |
| `dt_solver/checks/*.py` | `PrecastSolver.Core/Checks/` | `PrecastSolver.Checks` |
| `dt_solver/products/*.py` | `PrecastSolver.Core/Products/` | `PrecastSolver.Products` |
| `dt_solver/gui/server.py` (everything except the HTTP plumbing) | `PrecastSolver.Core/Api/ApiService.cs` | `PrecastSolver.Api` |
| `ebf_api/*.py` | `PrecastSolver.Ebf/` (library) and `PrecastSolver.Ebf.Cli/` (exe `ebf`) | `PrecastSolver.Ebf` |
| GUI host in Revit | `PrecastSolver.Revit/` (Revit 2025, net8.0-windows, WebView2) | `PrecastSolver.Revit` |
| tests | `PrecastSolver.Tests/` (xunit, net8.0) | `PrecastSolver.Tests` |

Target frameworks:
- **Core and Ebf target `netstandard2.0;net8.0`**, so one library loads in every Revit year: 2021–2024 run on .NET Framework 4.8, and 2025 and later on .NET 8.
- `LangVersion` is `latest`. PolySharp supplies the newer-language attributes (records, `init`, ...) on netstandard2.0.
- APIs missing from netstandard2.0 (`Math.Clamp`, `string.Contains(char)`, `HashCode`, `Index`/`Range` on arrays, ...) go through `Py.*` helpers or are written out. **Build both targets before you report done.**

## Naming (mechanical: other agents rely on it)

- Python module `foo.py`: a C# file `Foo.cs`. A module of free functions becomes a `static class Foo`, e.g. `section.py` → `static class Section`, and `section.props(...)` → `Section.Props(...)`.
- `snake_case` functions, methods and attributes become `PascalCase`: `section_at` → `SectionAt`, `self.xr` → `Xr`, `dt.strand_steel.fpu` → `Dt.StrandSteel.Fpu`.
  - Single-letter or engineering names keep their letters, with only the first letter capitalised: `Ec` → `Ec`, `fpu` → `Fpu`, `Aps` → `Aps`, `fci` → `Fci`, `L` → `L`.
  - Leading underscore = private: `_beyond_critical` → `BeyondCritical` (private).
- Dataclasses become `sealed class` with public mutable properties and the same defaults, plus a `Clone()` where the Python uses `copy`/`replace`. `Optional[float]` becomes `double?`.
- Python `@property` becomes a C# get-only property. A Python method stays a method, even if it takes no arguments (`ec()` → `Ec()`). If that clashes with a property name, add `Value` to the method name: `EcValue()`.
- **Results that the Python keeps in dicts stay dicts**, as `PyDict` (ordered, string → object, same keys, same insertion order). This covers summary, rows, combos, check details and the API bodies, so the JSON comes out identical.
  - Read values with `d.D("key")` (double), `d.Get<T>("key")`, `d.Has("key")`, `d.Get("key", fallback)`.
  - Lists of rows are `List<PyDict>`.
- Tuples become `ValueTuple`s, or small records where they are named.
- `inf`/`nan` stay `double.PositiveInfinity`/`double.NaN`. `None` → `null`.

### Fixed names across agents (use exactly these)

| Python | C# |
|---|---|
| `section.py` functions | `static class Section` (`Section.Props`, ...) |
| `shapes.py` classes | same class names (`DoubleTeeShape`, `SpandrelShape`, ...) |
| `model.py` dataclasses | same class names (`DoubleTee`, `Concrete`, `Strand`, `MildBar`, `StirrupZone`, `HandlingStage`, `Criteria`, ...) |
| `statics.py` | classes `Loading`, `SimpleBeam` |
| `cracked.py` functions | `static class Cracked` |
| `validate.validate(dt)` | `Validation.Validate(dt)` → `List<string>` |
| `json_input.py` | `static class JsonInput`: `FromDict(PyDict)`, `ToDict(DoubleTee)`, `LoadAny(path)`, `MildFromDict(...)` |
| `ebf_import.load_ebf(path)` | `EbfImport.LoadEbf(string path)`, plus `EbfImport.LoadEbfBytes(byte[])` |
| `eriksson_beam/codec.py` | `static class EbfCodec` |
| `solver.py` class | `partial class DoubleTeeSolver` (files `Solver/DoubleTeeSolver.*.cs`) |
| `solver.py` module functions (`strand_stress`, `beta1`, `checks`, `_defl_detail`, ...) | `static partial class Solver` (`Solver.StrandStress`, `Solver.Beta1`, `Solver.Checks(res)`) |
| `solver.py` `Point`, `StageResult`, `CheckRow` | classes `Point`, `StageResult`, `CheckRow` (namespace `PrecastSolver`) |
| run() result dict | `PyDict` with `StageResult` values under "transfer", "inplace", ... and a `PyDict` under "extras" |
| `checks/__init__.py` functions | `static class CheckModules` in namespace `PrecastSolver.Checks` (`CheckModules.RunAll`, `.CheckRows`, `.Modules()`, `.Get(name)`, ...) |
| a check module (`dap.py`, ...) | `sealed class DapCheck : ICheckModule` (`BearingCheck`, `ShorteningCheck`) |
| `products/__init__.py` | `static class ProductRegistry` (`ForModel`, `ForMember`, `Get`, `ListProducts`, `Products`) |
| `products/base.py` | `abstract class Product` + `static class ProductBase` (free functions: `num`, `choice`, `get_path`, `path_for_message`, ...) |
| `products/results.py` / `stations.py` / `loads.py` | `static class Results` (`Summarize`) / `Stations` / `Loads` |
| a product module (`double_tee.py`, ...) | `sealed class DoubleTeeProduct : Product` (`InvertedTeeProduct` / `Girder`, `LBeamProduct`, `SpandrelProduct`, `HollowCoreProduct`, `PolygonProduct`, `StadiumRiserProduct`) |
| `report.py` | `static class Report` (`Report.TextReport(dt, s, res)`) |
| `loadtable.load_table` | `LoadTables.LoadTable(...)` |
| `gui/server.py` | `static class PrecastSolver.Api.ApiService` (see below) |

**`ApiService` contract**, used by the tests and by the Revit host:

```csharp
public static object OpenFile(byte[] raw, string name);   // POST /api/open
public static PyDict ValidateModel(PyDict model);         // POST /api/validate
public static PyDict Preview(PyDict model);               // POST /api/preview
public static PyDict Analyze(PyDict model);               // POST /api/analyze
public static object LoadTable(PyDict body);              // POST /api/loadtable
public static object ListProducts();                      // GET /api/products
public static object ProductSchema(string key);           // GET /api/product/<key>
public static object ProductTemplate(string key);         // GET /api/product/<key>/template
public static ApiResponse Handle(string method, string pathAndQuery, byte[] body);   // every route of Handler.do_GET/do_POST,
    // static files included (from the embedded resources "Gui/home.html", "Gui/app.html", "Gui/static/<file>")
public sealed class ApiResponse { public int Status; public string ContentType; public byte[] Body; }
```

## Python semantics to keep

- `round(x, n)` is half-even on the binary value: use `Py.Round(x, n)`.
- `int(x)` truncates: `(int)x`. `//` and `%` on negatives follow Python: `Py.FloorDiv` and `Py.Mod`.
- `min`/`max` over an empty sequence raises; with a `key`, keep the **first** of equal items (`Py.MinBy` and `Py.MaxBy` do).
- `sorted` is stable: use `Py.Sorted` or `OrderBy` (stable), never `List.Sort` (unstable).
- f-string formats go through `Py.F(value, "spec")`, e.g. `f"{x:.3f}"` → `Py.F(x, ".3f")`. It handles `.Nf`, `.Ng`, `g`, `,`, `+`, `%`, `d` and widths.
  - `str(float)` and `repr(float)` → `Py.Str(x)` (gives "1.0", "1e-05", "inf").
  - Never use `x.ToString()` without `CultureInfo.InvariantCulture`.
- Truthiness: `if x:` on a number means `x != 0`. On a string or list it means non-empty. On an Optional it means not null and not zero. Write it out.
- `dict.get(k, d)` → `d.Get(k, fallback)`. `"k" in d` → `d.Has("k")`.
- Exceptions: raise the same category with the same message text. The golden files record `"error": "ValueError: <message>"`. Map `ValueError` → `PyValueError`, `KeyError` → `PyKeyError`, `TypeError` → `PyTypeError`, and `ZeroDivisionError` → `PyZeroDivisionError`, all in `Py.cs`. Each `ToString` matches Python's `Type: message`.

## Rules for parallel work

- Write only your own files. If you need something from a module another agent owns, call it by the name the naming rules give it. If it does not exist yet, add a `TODO-PORT:` comment, and do **not** create a stub of someone else's file.
- Do not commit; the coordinator commits.
- Do not edit `Py.cs`, `PyDict.cs` or `PyJson.cs`. If you need a helper there, put it in a private helper in your own file and mention it in your report.
