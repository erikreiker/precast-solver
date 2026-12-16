"""Batch runs: one .ebf + one results row per line of a spans CSV.

spans.csv columns (header required, any order): name, span_ft, live_plf, sdl_plf.
live_plf / sdl_plf are optional; blank keeps the template's value.
"""
import csv
import os

from .beam import Beam
from .results import Results


def read_spans(path):
    with open(path, newline="", encoding="utf-8-sig") as f:
        rows = [{(k or "").strip().lower(): (v or "").strip() for k, v in row.items()} for row in csv.DictReader(f)]
    if rows and "span_ft" not in rows[0]:
        raise ValueError(f"{path}: header must include span_ft")
    return [r for r in rows if r.get("span_ft")]


def _safe(name):
    return "".join("_" if c in '<>:"/\\|?*' else c for c in name)


def run_batch(spans, template, out_dir, on_row=None):
    """Run every row of `spans` (a CSV path or a list of dicts) against `template`.

    Writes <out_dir>/<name>.ebf per row and <out_dir>/results.csv; returns a list of
    (name, Results or Exception).
    """
    rows = read_spans(spans) if isinstance(spans, (str, os.PathLike)) else list(spans)
    os.makedirs(out_dir, exist_ok=True)
    outcomes = []
    with open(os.path.join(out_dir, "results.csv"), "w", newline="", encoding="utf-8") as f:
        w = csv.writer(f, lineterminator="\n")
        w.writerow(["name", "file"] + Results.CSV_HEADER)
        for row in rows:
            row = {k: ("" if v is None else str(v)) for k, v in row.items()}
            name = row.get("name") or f"span {row['span_ft']}"
            ebf = os.path.join(os.path.abspath(out_dir), _safe(name) + ".ebf")
            try:
                beam = Beam.open(template)
                beam.span_ft = float(row["span_ft"])
                if row.get("live_plf"):
                    beam.live_plf = float(row["live_plf"])
                if row.get("sdl_plf"):
                    beam.sdl_plf = float(row["sdl_plf"])
                beam.save(ebf)
                # Analyse what was written, so each row always describes the saved file.
                result = Beam.open(ebf).analyse()
                w.writerow([name, os.path.basename(ebf)] + result.csv_values())
                outcomes.append((name, result))
            except Exception as ex:  # keep going; record the failure in the CSV
                w.writerow([name, "", f"ERROR: {ex}"])
                outcomes.append((name, ex))
            f.flush()
            if on_row:
                on_row(name, outcomes[-1][1])
    return outcomes
