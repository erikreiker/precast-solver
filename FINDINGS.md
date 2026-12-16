# Eriksson Beam v5 – reverse-engineering notes

Target: `C:\Program Files (x86)\Eriksson Software\Eriksson Beam v5\`
Done under permission the user reports having from Eriksson / their legal team (the shipped EULA otherwise prohibits decompiling).

## Tooling set up (2026-10-24)

| Tool | Location |
|---|---|
| Node 22.23.4 (portable, for REA) | `%LOCALAPPDATA%\Programs\node-v22.23.4-win-x64` |
| REA `rea-agents` 6.7.0 (morluto/rea) | global under that Node; MCP registered in `~/.claude.json` (backup `~/.claude.json.rea.backup`), skill in `~/.claude/skills/reverse-engineer-anything` |
| .NET SDK 8.0.426 (portable) | `%LOCALAPPDATA%\Programs\dotnet` |
| ilspycmd 9.1.0.7988 | `%LOCALAPPDATA%\Programs\ilspycmd` (needs `DOTNET_ROOT` set to the dotnet folder) |

System Node 16 on PATH was left untouched.

## Outputs in this folder

- `decompiled/ErikssonBeam/` – C# project, 208 files (WPF UI: Input, Output, Tables, Print).
- `decompiled/ErikssonDataStructure/` – C# project, 1,841 files (engine/data model).
- `rea-evidence/*.inspect.json` – REA managed-artifact metadata (references, resources, attributes). Evidence ID for the DataStructure dll: `ev_5f109f75…85ee`. Static only; REA notes partial coverage of metadata/resources.
- `tools/ebf_codec.py` – `.ebf` ⇄ JSON converter.

## Architecture

- **ErikssonBeam.exe** is a thin WPF shell (DevExpress 16.1 UI, Eyeshot 2021 3D, ODA/Teigha 22.7 for DWG/PDF).
- **ErikssonDataStructure.dll** is shared across the whole Eriksson suite: namespaces for `Project.Beam`, `Girder`, `Column`, `Wall`, `Connect`, `Culvert`, `Foundation.Pile`, `Brick`, plus `DesignCodes`, `Compliance.ACI318`, `Reinforcement`, `Section`, `Force`, `Members`.
- `BeamProject` (`Eriksson/Core/Project/Beam/BeamProject.cs`) top-level members: `Settings`, `StructuralModel`, `ConcreteExtents`, `DesignCriteria`, `Reinforcement`, `OutputOptions`, `FileName`, `FileVersion`.
- Section types (`Sync.Enums.BeamTypes`): `T, IT, L, FS, HCS, Polygon`.
- **`Eriksson.Sync`** is a BIM bridge (`IBimComponent<T,Q>`, `ObjectMap` with parameter/constant mappings, lifter / reinforcement placement settings) covering Wall, Beam, Column, Connect, Brick. Probably the most useful hook for Revit integration; not traced yet.

## Obfuscation

Both assemblies are obfuscated: control-flow flattening (switch-dispatch state machines), string encryption, and an AES/Rijndael resource decryptor in the root `-.cs` file. Type and member names in the domain model are **not** renamed, so the data model reads fine; method bodies are noisy but tractable. Shipping `.pdb` files did not undo the flattening.

Licensing code (`Eriksson.Licensing.*`, SoftwareKey/CCNFL) is present; deliberately not analysed.

## .ebf project file format (observed in code)

- **Save** (`BeamProject` save method): Newtonsoft `SerializeObject(project, Formatting.None)` with `TypeNameHandling.All`, `TypeNameAssemblyFormatHandling.Full`, `PreserveReferencesHandling.Objects`, `ReferenceLoopHandling.Serialize`, `ObjectCreationHandling.Replace`, `NullValueHandling.Include`. Then `Shift(text, JsonShift)` with `JsonShift = 14`, and written with `StreamWriter` (UTF-8).
- **Shift**: each char → `c + shift`; if > 0xFFFF subtract 0xFFFF, if < 0 add 0xFFFF.
- **Open** (`OpenBeamStream`): if `Peek() - 14 == '{'` it un-shifts and deserializes JSON (adding a `BeamInformationConverter`); otherwise it falls back to `BinaryFormatter` (legacy files). Either path falls back to the other on exception.
- An `ErrorReport` wrapper (`ErrorReport.ProjectFile`) uses the same shift.
- The same scheme (shift 14) is used by Column, Wall, Culvert, Pile and Girder projects and by the print temp file.
- Settings files `.ebf.settings` use `BinaryFormatter`.

Because of `$type` with full assembly names and `$id`/`$ref` references, any generated file must keep the type names, assembly versions and reference IDs intact. Edit a decoded real file rather than writing one from scratch.

## Verified on a real file (`Desktop\Test File.ebf`, 60,761 bytes)

- Decodes with `ebf_codec.py`; decoded copy in `samples/Test File.json`.
- `decode` → `encode` reproduces the original **byte for byte** (SHA-256 `BD5D5834…73BF`). The codec only re-indents, never re-serializes, so Newtonsoft number spellings like `6E-06` survive.
- No BOM; UTF-8; only 2 non-ASCII chars in the JSON.
- `FileVersion` is `5.3.0.0`, but `$type` names say `ErikssonDataStructure, Version=5.1.2.0`. Keep both as found.
- 81 distinct `$type`s; root keys: `ConcreteExtents, DesignCriteria, FileName, FileVersion, OutputOptions, Reinforcement, Settings, StructuralModel, ID, Label`.

### What the sample contains (a 12DT32-style double tee)

| Path | Values seen |
|---|---|
| `ConcreteExtents.Length` | 600.0 (inches → 50 ft) |
| `ConcreteExtents.TypicalSection` (`TBeamSection`) | FlangeWidth 143.5, FlangeThickness 2.0, StemHeight 30.0, StemQuantity 2, StemSpacing 72.0, FirstStemLocation 35.75, StemBottomWidth 5.75, fillets 0.5 |
| `…TypicalSection.Material` (`Concrete`) | Fc 5000, UnitWeight 150, ElasticModulus 4,286,830 (psi) |
| `…TypicalSection.SectionProperties` | Area 692, Cyb 22.07, Height 32, Izz 69,359, Sb 3,142.8, St 6,984.4 (computed and stored in the file) |
| `ConcreteExtents.Sections[0]` | `iEnd` section plus `jEnd` = `$ref` to the same object (prismatic) |
| `ConcreteExtents.Topping` | 3.0 in thick, width 144.0, included |
| `Reinforcement.StrandGroups[0]` (`DoubleTStrand`) | ID `"1-10"`, 0.5" dia, 5 rows @ 2.0, bottom row 2.0 from datum, 0.70 pull, TotalArea 1.53 |
| `Reinforcement.Debonding[0]` | 60.0 at each end, `StrandIDs` list of 2 |
| `StructuralModel.DistributedLoads[0]` (`L1`) | Start/End `ConcentratedLoad`: DeadComposite 120.0, Live 750.0 (units not yet confirmed) |
| `StructuralModel.Bearing` | 2 bearings, 6×6, friction 1.4 |
| `StructuralModel.SHOptions` | strip/handle/erect lift points at 24.0, multipliers 1.4/1.5/1.2 |
| `DesignCriteria.LossParameters` | RH 70, manual losses 0.15 / 0.08 |
| `DesignCriteria.*Steel` | fy 60,000, fu 90,000, Es 29e6 |

Locations use a `Datum` + `Location` pair (`DatumedLengthLocation` etc.); Datum 0 / 1 appear to mean start / end (or bottom / top) of the member. Shared objects are written once with `$id` and then referenced via `$ref`.

### Edited file accepted by Eriksson Beam (2026-10-24)

`Desktop\Test File - 60ft span.ebf` was made from the sample by changing only `ConcreteExtents.Length` 600.0 → 720.0, both `L1` `Live` values 750.0 → 500.0, and `FileName` to the new path, then re-encoding with `ebf_codec.py`. The user opened it in Eriksson Beam v5: it loaded without error, showed a 60 ft span and 500 live load, and the **results recomputed**. Hand-edited `.ebf` files work, and analysis results are not taken from the file. Span follows `Length` when both bearings sit at Location 0 from their datums.

## Eriksson.Sync – how BIM hand-off works

### Two different things called "sync"

1. **In-app "Sync Data"** (`MainWindowMethods.SyncData`, `winSyncData`, `SyncDataViewModel`) copies inputs from one open beam project to other open beam projects: concrete (base geometry, topping, booleans), design criteria (load combos, material, project info, settings), handling (stripping, transportation, erection), reinforcement (strand, rebar, mesh, interrupts) and structural model (bearing, dap, loading, vibration). It has nothing to do with BIM.
2. **`Eriksson.Sync` namespace** in `ErikssonDataStructure.dll`: the shared contract for Eriksson's separate BIM add-in, **Eriksson Sync** (paths also reference **Eriksson BIMpak**). The add-in itself is **not installed** on this machine: no Eriksson Revit `.addin` and no Tekla extension. Only Beam v5 and Eriksson Hub (a launcher/updater) are installed. So the BIM-side code (Revit API calls) isn't available to read; what follows is the contract it's built against.

### The contract

- **`IBimComponent<T, Q>`**: T = Eriksson project (e.g. `BeamProject`), Q = BIM element type (e.g. a Revit `Element`).
  `IsValid(Q)`, `GetSelectedComponent(out Q)`, `GetConcreteExtents / GetReinforcement / GetDesignCriteria / GetStructuralModel / GetHandling(FactoryData<Q>)`, `T GetProject(FactoryData<Q>)`, `bool SetReinforcement(T project, FactoryData<Q>)`.
  These are the same top-level sections as the `.ebf` root, so the add-in builds a `BeamProject` section by section from the element.
- **`FactoryData<Q>`** = `{ component, SyncSettings settings, ObjectMap map, EntityList solid }`. The element, user options, the parameter map, and its Eyeshot solid geometry. `SectionBuilderData` and `BooleanBoxFactory` slice the solid into a cross-section polygon (horizontal/vertical cuts) and voids.
- **`ObjectMap`** → list of `ObjectMapEntry { Type, Name, Label, properties[] }` → `ObjectMapProperty { SyncProperty, BIMProperty, Constant, ParameterType (Parameter|Constant) }`. It maps Eriksson property names to BIM parameter names or fixed values. Saved as JSON (`object map.json`).
- **`SyncSettings`** (JSON):
  - `DesignPart`: what to push into the design. Strand, rebar, mesh, transverse, lifters, concrete; `ModifyDesignFile`; slab direction; solid zones.
  - `ReinforcePart`: what to write back to the model. Insert/remove strand, rebar, mesh, transverse, stirrups; replace = `Remove|Move`; positioning, rounding, mirroring.
  - `AddLifters` / `AutoLifters`.
- **Design Manager** (`Interface/Sync/DesignManagerViewModel`) tracks one design file per BIM element. It has commands New/Open design, Open design software, Design part, Reinforce parts, Add lifters, Edit cross-section, Clear design, Refresh database, and a `GetControlNumber(guid)` hook.

### Hand-off mechanism (all file-based)

1. The add-in builds a project from the element and writes it with the normal `.ebf` save (same shift-14 JSON).
2. `SoftwareLauncher.OpenSoftware(file, locations)` starts the matching program by extension (`.ebf`→Beam, `.ecf`→Column, `.ewf`→Wall, `.exf`→Connect, `.ebp`→Brick) with the quoted path as the only argument. Exe paths come from `Locations.AppLocations`; the defaults point at un-versioned folders like `…\Eriksson Beam\ErikssonBeam.exe`, which doesn't match this v5 install path.
3. ErikssonBeam.exe startup (`App.OnAppStartup_UpdateThemeName`) treats each argument as file paths (also split on `*`) and opens every one that exists. `-p <tmp>` is a separate print-only mode.
4. Reinforce Part (inferred): the add-in re-reads the saved `.ebf` and calls `SetReinforcement` to place strand, rebar and mesh in the model.

No IPC was found in either assembly: no named pipes, sockets, WCF, file watchers, memory-mapped files or COM. The `.ebf` file is the whole interface.

### File locations used by Sync (from `Locations`)

| What | Path |
|---|---|
| Settings | `%APPDATA%\Eriksson Software\Eriksson Sync\<program>\settings.json` |
| Object map | `%APPDATA%\Eriksson Software\Eriksson Sync\<program>\object map.json` |
| BIMpak settings | `%APPDATA%\Eriksson Software\Eriksson BIMpak\BIMpak Settings.json` (+ `Sheet Properties Maps`, `Modify Family Library`) |
| Ticket layouts | `<base>\Ticket Layouts` |
| Design Manager files | `%PROGRAMDATA%\Eriksson Software\Erisson Sync\Design Manager Files` (the "Erisson" typo is in their code) |

### What this means for a Revit integration of our own

Eriksson's own add-in uses only a file and a process launch, and hand-edited `.ebf` files are confirmed to load and recompute. So a MetroCast-side tool can do the same thing:
- Build a `.ebf` from a Revit element by filling a template file decoded from a real save.
- Launch `ErikssonBeam.exe "<path>"`.
- After the engineer saves, decode the `.ebf` again and read `Reinforcement` (strand groups, debonding, rebar) back into Revit.

Analysis results are not stored in the file, so anything you want out of the analysis (capacities, stresses, camber) has to come from Beam's printed or exported reports, not from the `.ebf`.

## Headless analysis – `tools/EbfRunner` (proof of concept, 2026-10-24)

32-bit .NET 4.8 console app that references `ErikssonDataStructure.dll` in place (nothing copied out of the install folder). Build with the portable SDK: `dotnet build tools\EbfRunner\EbfRunner.csproj -c Release`; run `EbfRunner.exe <file.ebf> [...]`.

1. **Licence first.** It runs the same check ErikssonBeam.exe runs at startup: `new DRMSoftwareKey(Documents\Eriksson Software\Eriksson Beam, %APPDATA%\Eriksson Software\Eriksson Beam, "Eriksson Beam", DRMProductID, DRMManualActionIV, DRMManualActionKey, DRMRegKey2Seed, DRMTriggerCodeSeed, <ErikssonBeam.exe assembly>).VerifyLicense()`, with the DRM values read from `ErikssonBeam.exe.config` (never printed). If the check fails, the runner exits with code 3. If the licence is missing, Eriksson's own licence dialogs appear.
2. **Analysis.** It uses the same calls as Beam's load-table feature (`LoadTableViewModel.RunAnalysis`): `BeamProject.OpenBeamStream(fs)` → `InitializeAnalysisWorker(null)` → `AnalysisWorker_DoWork(project, new DoWorkEventArgs(Stages.Inplace))`. This is synchronous, with no UI.
3. **Results.** `project.Results.InPlace.{StrengthResults, ServiceResults, AnalysisMessages}`, summarised with `BeamStrengthResultsSummary.Create` / `BeamServiceResultsSummary.Create`, the same summaries load tables use.

**Licence state on this machine:** `VerifyLicense()` returns true but `DemoMode = true`, LicenseID 0, no company. Beam itself wrote the same values into its `user.config` at its last launch, and `LicenseInfo.txt` says `Type Individual`. So the installed Beam is running as a demo/unactivated copy; the runner just mirrors it.

### First run: `Test File - 60ft span.ebf` (9.5 s, output in `results/`)

| Check | Value | Where / combo |
|---|---|---|
| Flexure Mu/φMn | **1.196 (fails)** | midspan, 1.2D + 1.6L + 0.5R |
| Max Mu | 1.268e7 lb·in = 1,057 kip·ft | midspan |
| Max Vu | 70.5 kip | support |
| Shear (controlling value) | 0.039 | support; meaning of value not yet confirmed |
| Horizontal shear | 19.18 | end; units not yet confirmed |
| Service class | **C** | |
| Tension (controlling value) | 2.014 | midspan, D + L; units not yet confirmed |
| Total / sustained compression | 0.295 / 0.393 | x = 0.04L; units not yet confirmed |
| Total deflection | −3.62 in | midspan |
| Live-load deflection | −2.84 in (≈ L/253) | midspan |

Messages: flexure utilization > 1.0, live-load and total deflection over limits, Class C ΔFps > 36 ksi.

**Load units confirmed as plf** (inferred from equilibrium): wu = 8·Mu/L² = 2.35 klf, which matches 1.2 × (self-weight + 3" topping ≈ 1.17 klf) + 1.2 × 120 + 1.6 × 500 plf.

**The user confirmed these values match Beam's screen.**

### Code-specific details

`DesignParameters.Strength` / `.Service` are empty on the controlling points. The ACI values come from `ACI318_2014.GetACI318Parameters(entry.ControllingParameter)` → `ACI318Parameters { Strength.{Flexure, Shear, HorizontalShear, Torsion, …}, Service.{ControllingTension, ControllingCompressionTotal, ControllingCompressionSustained, Deflections, ServiceClass, DeltaFps}, Losses, Loads, Cracking }`. Beam's `LoadTableViewModel` reads them the same way.

The summary `ControllingValue` means different things per entry:

| Entry | ControllingValue is | 60 ft sample |
|---|---|---|
| `Flexure` | Mu/φMn | 1.196 (φMn = `Strength.Flexure.PhiMnz` 1.0607e7 lb·in = 883.9 kip·ft; fps 269.5 ksi) |
| `PureShear` | Av required (`AvStrength`), **not** a ratio | 0.0386; the real ratio is `Strength.Shear.Utilization` 1.056 (φVn 66.8 kip vs Vu 70.5 kip, Vs req'd 4.9 kip) |
| `HorizontalShear` | vuh (psi) | 19.2 psi, below the 60 psi lower limit |
| `Tension` | ft / Class U limit | 2.01 = 1,068 / 530 psi; Class T limit 849 psi → Class C |
| `TotalCompression` / `SustainedCompression` | stress / limit | 885 / 3,000 = 0.295; 885 / 2,250 = 0.393 |
| Deflection entries | inches | allowables `Service.Deflections`: live 2.0 in (L/360), total 3.0 in (L/240) |

Units inside Eriksson's objects are lb, in and psi (moments in lb·in). Losses: `Losses.TL` is a fraction (7.05%), with ES 3.4 ksi, SH 6.4 ksi, RE 3.5 ksi, CR 0.

The licence window came up on one run while Eriksson Beam was open at the same time. The runner waited on it until the user dealt with it. Don't run the batch with Beam open.

### Batch mode

`EbfRunner.exe --batch spans.csv --template T.ebf --out DIR`. For each row it re-opens the template, sets `ConcreteExtents.Length = span_ft × 12`, and optionally sets `Live` / `DeadComposite` (plf) on the template's single uniform load. These are the same edits Beam's load tables make. It saves the file with Eriksson's own `BeamProject.Save`, re-opens the saved file, analyses it, and writes `DIR\results.csv` (one row per span), so every CSV row can be opened in Beam as a real `.ebf`. PASS requires flexure ≤ 1.0, service class not C, compression within limits, and both deflections within allowables. Shear utilization above 1.0 is reported as "stirrups required" through `Vs_req_k`, not as a failure.

Sample batch (`samples/spans.csv` → `results/batch-sample/`, template `Test File.ebf`, 6 rows in 20 s including the licence check). The 60 ft row reproduces the Beam-confirmed values exactly.

| Row | Status | Mu/φMn | Mu (kip·ft) | Vu/φVn | Class | ft (psi) | Live Δ (in) |
|---|---|---|---|---|---|---|---|
| 40 ft, 500 plf | PASS | 0.532 | 469.8 | 0.545 | U | 55 | 0.06 |
| 45 ft, 500 plf | PASS | 0.673 | 594.6 | 0.677 | U | 45 | 0.10 |
| 50 ft, 500 plf | PASS | 0.831 | 734.1 | 0.815 | U | 276 | 0.16 |
| 55 ft, 500 plf | FAIL | 1.005 | 888.2 | 0.954 | T | 640 | 0.57 |
| 60 ft, 500 plf | FAIL | 1.196 | 1057.0 | 1.056 | C | 1068 | 2.84 |
| 50 ft, 750 plf (original) | PASS | 0.972 | 859.1 | 1.029 (Vs 2.6 k) | U | 506 | 0.23 |

φMn = 883.9 kip·ft for every row (same section and strands). Width is not a batch input yet; it needs one template per width.

## Python package – `tools/eriksson_beam` (2026-10-31, replaces the C# runner for scripting)

32-bit Python 3.12.10 (python.org `pythonx86` NuGet package, hash-verified, at `%LOCALAPPDATA%\Programs\python312-x86`) plus a venv `.venv32` with `pythonnet==3.2.1` loading the .NET Framework 4.8 runtime (`pythonnet.load("netfx")`). Same licence check and same analysis calls as the C# runner; see `tools/eriksson_beam/README.md`.

- `Beam.open(path)` → `.span_ft`, `.live_plf`, `.sdl_plf`, `.analyse()` → `Results`, `.save(path)`; `.project` is the raw `BeamProject`.
- `run_batch(csv_or_rows, template, out_dir)`; CLI `python -m eriksson_beam report|batch|decode|encode`.
- `eriksson_beam.codec` is the pure-Python `.ebf` codec (same as `tools/ebf_codec.py`).
- Setup details: STA apartment via `CoInitializeEx` before loading the CLR (for WPF licence dialogs), `SetDllDirectoryW` for the native DLLs, and an `AssemblyResolve` handler pointing at the install folder.

**Verified:** codec round trip byte-identical; sample batch `results.csv` **identical** to the C# runner's (`results/batch-sample-py/`), 34 s for 6 rows.

**Licence window auto-close (2026-10-31, user's request):** while `VerifyLicense()` runs, the helper `_licence_window.py` watches the script's own process. It sends WM_CLOSE (equivalent to clicking X, giving `DialogResult.Cancel`) to a visible window titled exactly `License` after 0.5 s. Eriksson's return value is still honoured, so a failed check still raises `LicenceError`. Tested against a stand-in modal dialog (closed at 0.50 s; other titles untouched) and on a real run where Eriksson's window appeared with Beam open: auto-closed, then demo mode as before, results unchanged. Configurable through `auto_close_after` / `ERIKSSON_LICENCE_AUTOCLOSE`. The C# runner does not have this.

**C# runner bug found by the comparison:** `BeamProject.Save` stamps `FileVersion` from the running program, so `EbfRunner.exe` wrote `"FileVersion": "1.0.0.0"` while Python (and Beam itself) write `"5.3.0.0"`. The `.ebf` files in `results/batch-sample/` therefore carry the wrong version. Use the Python output, or fix the C# runner before relying on its files.

## Still open

- Load units (120 / 750 look like plf, or psf × tributary width). Confirm by changing one load in the UI and diffing.
- Whether the app recomputes stored `SectionProperties` on open or trusts them. This matters when generating files.
- `BeamInformationConverter`: the sample round-trips, but the converter isn't traced.
- The Eriksson Sync / BIMpak add-in itself (the Revit side of `IBimComponent`) isn't installed, so its element→project mapping and default `object map.json` haven't been seen.
- Whether results are stored anywhere (the `ResultsOld` property exists on `BeamProject` but wasn't in the sample) or only shown in reports.
