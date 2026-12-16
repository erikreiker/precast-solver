@echo off
rem Double tee solver: drag .json or .ebf design files onto this file.
cd /d "%~dp0"
if "%~1"=="" (
  echo Drag one or more .json or .ebf double tee files onto this file.
  pause
  exit /b
)
:next
if "%~1"=="" goto done
".venv32\Scripts\python.exe" -m dt_solver analyze "%~1" --csv "%~dpn1 - points.csv"
echo.
shift
goto next
:done
pause
