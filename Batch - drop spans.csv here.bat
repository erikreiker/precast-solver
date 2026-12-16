@echo off
rem Drag a spans CSV (columns: name, span_ft, live_plf, sdl_plf) onto this file.
rem You'll be asked for the template .ebf; results go to "results\<csv name> <date time>" in this folder.
setlocal
set "PYTHONPATH=%~dp0"
if "%~1"=="" (
  echo Drag a spans .csv file onto this file. See samples\spans.csv for the format.
  pause
  exit /b 1
)
set "TEMPLATE=%USERPROFILE%\Desktop\Test File.ebf"
echo Template .ebf [Enter = %TEMPLATE%]:
set /p "TEMPLATE_IN="
if not "%TEMPLATE_IN%"=="" set "TEMPLATE=%TEMPLATE_IN:"=%"
for /f %%t in ('powershell -NoProfile -Command "Get-Date -Format yyyy-MM-dd_HHmm"') do set "STAMP=%%t"
set "OUT=%~dp0results\%~n1 %STAMP%"
"%~dp0.venv32\Scripts\python.exe" -m eriksson_beam batch "%~1" --template "%TEMPLATE%" --out "%OUT%"
if exist "%OUT%\results.csv" explorer "%OUT%"
echo.
pause
