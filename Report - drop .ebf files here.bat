@echo off
rem Drag one or more .ebf files onto this file to analyse them and show the results.
set "PYTHONPATH=%~dp0"
if "%~1"=="" (
  echo Drag one or more .ebf files onto this file.
  pause
  exit /b 1
)
"%~dp0.venv32\Scripts\python.exe" -m eriksson_beam report %*
echo.
pause
