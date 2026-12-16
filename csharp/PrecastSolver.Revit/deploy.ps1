<#
Builds the Precast Solver Revit 2025 add-in and installs it for the current user (no admin rights):
  %APPDATA%\Autodesk\Revit\Addins\2025\PrecastSolver.addin
  %APPDATA%\Autodesk\Revit\Addins\2025\PrecastSolver\   (PrecastSolver.Revit.dll, PrecastSolver.Core.dll, ...)

  powershell -ExecutionPolicy Bypass -File csharp\PrecastSolver.Revit\deploy.ps1 [-Configuration Release] [-NoBuild]

Close Revit first: it locks the DLLs while it runs.
#>
param(
    [string]$Configuration = "Release",
    [switch]$NoBuild,
    [string]$RevitYear = "2025"
)
$ErrorActionPreference = "Stop"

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

$out = Join-Path $artifacts "bin\PrecastSolver.Revit\$($Configuration.ToLowerInvariant())"
if (-not $NoBuild) {
    & $dotnet build $proj -c $Configuration --artifacts-path $artifacts -nologo -v q
    if ($LASTEXITCODE -ne 0) { throw "build failed ($LASTEXITCODE)" }
}
if (-not (Test-Path (Join-Path $out "PrecastSolver.Revit.dll"))) { throw "build output not found in $out" }

New-Item -ItemType Directory -Force $target | Out-Null
# Everything the build produced except Revit's own assemblies (those are Private=false, so not in the output anyway).
Get-ChildItem $out -File | Where-Object { $_.Extension -in ".dll", ".pdb", ".json" } |
    Copy-Item -Destination $target -Force
Copy-Item (Join-Path $here "PrecastSolver.addin") (Join-Path $addinsRoot "PrecastSolver.addin") -Force

Write-Host "Installed Precast Solver for Revit $RevitYear"
Write-Host "  manifest: $(Join-Path $addinsRoot 'PrecastSolver.addin')"
Write-Host "  files:    $target"
Get-ChildItem $target -File | ForEach-Object { Write-Host "            $($_.Name)" }
