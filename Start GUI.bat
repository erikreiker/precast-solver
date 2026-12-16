@echo off
rem Precast member solver GUI: opens in your web browser at http://127.0.0.1:8765/
rem Close this window to stop it.
cd /d "%~dp0"
python -m dt_solver gui
pause
