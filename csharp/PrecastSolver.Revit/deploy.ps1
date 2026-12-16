<#
Builds the Precast Solver Revit add-in and installs it for the current user (no admin rights):
  %APPDATA%\Autodesk\Revit\Addins\<year>\PrecastSolver.addin
  %APPDATA%\Autodesk\Revit\Addins\<year>\PrecastSolver\   (PrecastSolver.Revit.dll, PrecastSolver.Core.dll, ...)

  powershell -ExecutionPolicy Bypass -File csharp\PrecastSolver.Revit\deploy.ps1 -RevitYear 2025 [-Configuration Release] [-NoBuild]

  -RevitYear 2025         the net8.0-windows build (Revit 2025 runs on .NET 8)
  -RevitYear 2021..2024   the net48 build (.NET Framework 4.8, compiled against the Revit 2024 API, using only API that
                          Revit 2021 already had), plus the WebView2 SDK it needs, which those Revits don't ship

Close Revit first: it locks the DLLs while it runs.
#>
param(
    [string]$Configuration = "Release",
    [switch]$NoBuild,
    [ValidateSet("2021", "2022", "2023", "2024", "2025")]
    [string]$RevitYear = "2025"
)
$ErrorActionPreference = "Stop"

$tfm = if ([int]$RevitYear -ge 2025) { "net8.0-windows" } else { "net48" }

$here = $PSScriptRoot
$proj = Join-Path $here "PrecastSolver.Revit.csproj"
$artifacts = Join-Path $env:TEMP "PrecastSolver.Revit.deploy"
$addinsRoot = Join-Path $env:APPDATA "Autodesk\Revit\Addins\$RevitYear"
$target = Join-Path $addinsRoot "PrecastSolver"

$dotnet = Join-Path $env:USERPROFILE ".dotnet\dotnet.exe"
if (-not (Test-Path $dotnet)) { $dotnet = "dotnet" }

if (Get-Process -Name Revit -ErrorAction SilentlyContinue) {
    Write-Warning "Revit is running; the copy fails if it has the add-in loaded. Close Revit and run this again if it does."
}

$out = Join-Path $artifacts "bin\PrecastSolver.Revit\$($Configuration.ToLowerInvariant())_$tfm"
if (-not $NoBuild) {
    & $dotnet build $proj -c $Configuration -f $tfm --artifacts-path $artifacts -nologo -v q
    if ($LASTEXITCODE -ne 0) { throw "build failed ($LASTEXITCODE)" }
}
if (-not (Test-Path (Join-Path $out "PrecastSolver.Revit.dll"))) { throw "build output not found in $out" }

New-Item -ItemType Directory -Force $target | Out-Null
# Everything the build produced (Revit's own assemblies are reference-only, so not in the output). Keeps the folder
# layout: the net48 build has the native WebView2Loader.dll under runtimes\win-x64\native\.
Get-ChildItem $out -File -Recurse | Where-Object { $_.Extension -in ".dll", ".pdb", ".json" } | ForEach-Object {
    $rel = $_.FullName.Substring($out.Length).TrimStart('\')
    $dest = Join-Path $target $rel
    New-Item -ItemType Directory -Force (Split-Path $dest) | Out-Null
    Copy-Item $_.FullName -Destination $dest -Force
}
Copy-Item (Join-Path $here "PrecastSolver.addin") (Join-Path $addinsRoot "PrecastSolver.addin") -Force

Write-Host "Installed Precast Solver for Revit $RevitYear ($tfm build)"
Write-Host "  manifest: $(Join-Path $addinsRoot 'PrecastSolver.addin')"
Write-Host "  files:    $target"
Get-ChildItem $target -File -Recurse | ForEach-Object { Write-Host "            $($_.FullName.Substring($target.Length).TrimStart('\'))" }
