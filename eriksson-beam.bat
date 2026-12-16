@echo off
rem Command-line entry point:  eriksson-beam report FILE.ebf | batch SPANS.csv --template T.ebf --out DIR | decode | encode
set "PYTHONPATH=%~dp0"
"%~dp0.venv32\Scripts\python.exe" -m eriksson_beam %*
