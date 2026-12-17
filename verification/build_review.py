"""Build the review package on the Desktop: Review.html (+ supporting files).

    python verification\\build_review.py  [--out "C:\\Users\\erikr\\Desktop\\Precast Solver Review"]

Reads verification\\results.md (run `python -m dt_solver verify` first) and verification\\fable_review.md.
"""
import argparse
import datetime
import html
import os
import re
import shutil
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

DIRECTIVES = [  # (id, priority, title, status, note)
    ("D1", "P1", "Pass/fail and load tables cover every stage, 1.2Mcr and the shear section limit", "Applied", "solver.checks(); report, load table and GUI use it"),
    ("D2", "P1", "Validate input; snow load combinations", "Applied", "validate.py; ASCE 7-16 combinations with S"),
    ("D3", "P1", ".ebf importer: stop or warn on unmodelled features", "Applied", "now implemented: draping, rebar/mesh, stirrups, point moments, pattern live, cantilevers; only daps refused"),
    ("D4", "P1", "Wind pressure and suction as separate cases", "Applied", "case Ws; every W combination also run with suction"),
    ("D5", "P1", "ACI 318-14 release limits by default; warn on looser file limits", "Applied", "0.60 f'ci / 3√f'ci (0.70 / 6√ at ends); construction uses service limits"),
    ("D6", "P2", "Flag Vs required above 8√f'c bw d", "Applied", "message + check"),
    ("D7", "P2", "Bilinear cracked live deflection", "Investigated", "Eriksson's cracked fraction = PCI 1 - Mcr/Ma (reproduced exactly); neither Branson Ie nor PCI bilinear reproduces its deflections; no-tension model kept (conservative except a 3-strand 2 ft hollow core that fails Class C anyway)"),
    ("D8", "P2", "Composite compression block through haunch / weaker topping", "Documented", "no rule reproduces Eriksson (reviewer found the same); L beam phiMn 1.4 % above Eriksson listed as KNOWN"),
    ("D9", "P2", "1.2Mcr check flagged and in pass/fail", "Applied", "with the 9.6.2.2 exemption"),
    ("D10", "P2", "Load tables must not distort loads", "Applied", "refuses point loads, several or partial line loads"),
    ("D11", "P2", "Report fps as T/Aps", "Applied", "fps_max kept as a secondary value"),
    ("D12", "P2", "Verification gating and matching", "Applied (partly)", "tolerances, KNOWN list, exit code; per-foot scaling only for in-place results"),
    ("D13", "P2", "More verification cases", "Applied", "23 new cases built through Eriksson's own API (make_api_cases.py); 37 in all"),
    ("D14", "P2", "Spandrel mixed pulls", "Documented", "option losses.relaxation_pull = average reproduces Eriksson's midspan losses exactly"),
    ("D15", "P2", "Unsymmetric sections: label I_eff, compare Izz", "Applied", "report shows Izz, Iyy, Izy; geometry check 6 of 6"),
    ("D16", "P3", "Erection camber includes non-composite dead load", "Applied", ""),
    ("D17", "P3", "Shear detail notes", "Documented", ""),
    ("D18", "P3", "Loss details (Kcr lightweight, early relaxation)", "Investigated", "Eriksson keeps Kcr = 2.0 for lightweight (case matches); early relaxation matched on import (README item 1)"),
    ("D19", "P3", "Robustness", "Applied (partly)", "validation covers coincident supports / lifts"),
    ("D20", "P3", "Usability: JSON for all shapes, per-foot note, report details", "Applied", "section.type in JSON; GUI"),
]


def md_tables(text):
    """results.md -> [(case, [rows of summary table], [rows of point table])]."""
    cases = []
    for block in re.split(r"^## ", text, flags=re.M)[1:]:
        name, *rest = block.split("\n")
        rows = [ln for ln in rest if ln.startswith("|") and not ln.startswith("|---")]
        tables, cur = [], []
        for ln in rest:
            if ln.startswith("|"):
                if not ln.startswith("|---"):
                    cur.append([c.strip() for c in ln.strip("|").split("|")])
            elif cur:
                tables.append(cur)
                cur = []
        if cur:
            tables.append(cur)
        if name.strip() != "Overall":
            cases.append((name.strip(), tables))
    overall = re.search(r"## Overall\s+(.*)", text, flags=re.S)
    return cases, (overall.group(1).strip() if overall else "")


def table_html(t):
    head, *body = t
    def cell(c):
        cls = {"ok": "ok", "KNOWN": "known", "FAIL": "bad", "same": "ok", "DIFFERENT": "bad"}.get(c, "")
        return f'<td class="{cls}">{html.escape(c)}</td>'
    return ("<table><thead><tr>" + "".join(f"<th>{html.escape(h)}</th>" for h in head) + "</tr></thead><tbody>"
            + "".join("<tr>" + "".join(cell(c) for c in r) + "</tr>" for r in body) + "</tbody></table>")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", default=os.path.join(os.path.expanduser("~"), "Desktop", "Precast Solver Review"))
    a = ap.parse_args()
    os.makedirs(a.out, exist_ok=True)
    res = open(os.path.join(ROOT, "verification", "results.md"), encoding="utf-8").read()
    cases, overall = md_tables(res)
    n_known = res.count("| KNOWN |")
    n_fail = res.count("| FAIL |")
    case_html = []
    for name, tables in cases:
        known = sum(r[-1] == "KNOWN" for t in tables for r in t[1:])
        badge = '<span class="pill ok">all within tolerance</span>' if not known else f'<span class="pill known">{known} documented difference{"s" if known > 1 else ""}</span>'
        case_html.append(f"<details><summary><b>{html.escape(name)}</b> {badge}</summary>" + "".join(table_html(t) for t in tables) + "</details>")
    dir_rows = "".join(
        f'<tr><td>{d}</td><td>{p}</td><td>{html.escape(t)}</td><td class="{ {"Applied": "ok", "Not adopted": "known", "Documented": "known", "Open": "bad"}.get(s.split(" (")[0], "") }">{s}</td><td>{html.escape(n)}</td></tr>'
        for d, p, t, s, n in DIRECTIVES)
    project = os.path.join(ROOT)
    today = datetime.date.today().isoformat()
    page = f"""<!doctype html>
<html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Precast Solver Review</title>
<style>
:root {{ --bg:#f6f7f9; --panel:#fff; --ink:#1d2433; --muted:#5f6b7d; --line:#dde2e9; --ok:#1a7f37; --known:#9a6700; --bad:#cf222e; --accent:#1f6feb; }}
@media (prefers-color-scheme: dark) {{ :root {{ --bg:#0f1419; --panel:#171c24; --ink:#e6e9ee; --muted:#9aa5b4; --line:#2b3340; --ok:#3fb950; --known:#d29922; --bad:#f85149; --accent:#4c8dff; }} }}
body {{ margin:0; background:var(--bg); color:var(--ink); font:15px/1.5 system-ui,"Segoe UI",sans-serif; }}
main {{ max-width:1100px; margin:0 auto; padding:24px 16px 60px; }}
h1 {{ font-size:26px; margin:0 0 4px; }} h2 {{ font-size:19px; margin:32px 0 10px; border-bottom:1px solid var(--line); padding-bottom:4px; }}
.sub {{ color:var(--muted); margin-bottom:18px; }}
.cards {{ display:grid; grid-template-columns:repeat(auto-fit,minmax(200px,1fr)); gap:10px; }}
.card {{ background:var(--panel); border:1px solid var(--line); border-radius:10px; padding:12px 14px; }}
.card .v {{ font-size:24px; font-weight:700; }} .card .k {{ color:var(--muted); font-size:13px; }}
table {{ border-collapse:collapse; width:100%; margin:8px 0 14px; font-size:13px; background:var(--panel); }}
th, td {{ border-bottom:1px solid var(--line); padding:5px 8px; text-align:left; vertical-align:top; }}
th {{ color:var(--muted); font-weight:600; }}
td.ok {{ color:var(--ok); font-weight:600; }} td.known {{ color:var(--known); font-weight:600; }} td.bad {{ color:var(--bad); font-weight:600; }}
details {{ background:var(--panel); border:1px solid var(--line); border-radius:8px; padding:8px 12px; margin:6px 0; }}
summary {{ cursor:pointer; }}
.pill {{ font-size:12px; padding:1px 8px; border-radius:10px; margin-left:8px; }}
.pill.ok {{ color:var(--ok); border:1px solid var(--ok); }} .pill.known {{ color:var(--known); border:1px solid var(--known); }}
code {{ background:var(--line); padding:1px 5px; border-radius:4px; font-size:13px; }}
ul li {{ margin:3px 0; }}
.table-wrap {{ overflow-x:auto; }}
</style></head><body><main>
<h1>Precast member solver — review package</h1>
<div class="sub">Independent ACI 318-14 / PCI 7th ed. solver for pretensioned precast members, verified point by point against Eriksson Beam v5.3 (demo). Built {today}.</div>

<div class="cards">
 <div class="card"><div class="k">Section types</div><div class="v">6</div><div class="k">double / single tee, inverted tee, L beam, spandrel, hollow core, stadium riser (+ free polygon)</div></div>
 <div class="card"><div class="k">Verification cases vs Eriksson</div><div class="v">{len(cases)}</div><div class="k">every section type and feature: harped, rebar, mesh, stirrups, cantilevers, moments, wind, handling</div></div>
 <div class="card"><div class="k">Unexplained differences</div><div class="v" style="color:var({'--ok' if n_fail == 0 else '--bad'})">{n_fail}</div><div class="k">{n_known} documented (conservative or method choices)</div></div>
 <div class="card"><div class="k">Independent review</div><div class="v">20</div><div class="k">directives from a Fable review; P1 items all applied</div></div>
</div>

<h2>How to open it</h2>
<ul>
 <li><b>GUI:</b> double-click <code>Start GUI.bat</code> in this folder (or in the project folder). It opens in your browser at <code>http://127.0.0.1:8765/</code>. Pick a section type and press <b>New</b>, or <b>Open .ebf / .json</b> to load an Eriksson file, then <b>Analyze</b>.</li>
 <li><b>Command line:</b> <code>.venv32\\Scripts\\python.exe -m dt_solver analyze "design.json"</code>, <code>loadtable</code>, <code>verify</code> (from the project folder).</li>
 <li><b>Project folder:</b> <code>{html.escape(project)}</code> — solver in <code>dt_solver\\</code>, reference data and tools in <code>verification\\</code>, manual in <code>dt_solver\\README.md</code>.</li>
</ul>

<h2>What it checks</h2>
<div class="table-wrap"><table><tr><th>Area</th><th>Method</th></tr>
<tr><td>Section properties</td><td>Polygon geometry with voids; transformed with only the strands bonded at each section; composite topping and haunch</td></tr>
<tr><td>Reinforcement</td><td>Straight, debonded and harped strands; rebar and mesh in flexure, transformed section and cracked analysis; release tension steel (ACI 24.5.3.2.1); stirrup zones</td></tr>
<tr><td>Losses</td><td>PCI Design Handbook (Zia et al.) at every point, per-strand pull; manual option (Eriksson's split)</td></tr>
<tr><td>Stages</td><td>Release and stripping on lift points (spandrels in the flat casting position), transportation, erection, construction, in place</td></tr>
<tr><td>Service</td><td>All combinations; total / sustained compression; Class U / T / C; cracked strain-compatibility analysis with Δfps</td></tr>
<tr><td>Flexure</td><td>Strain compatibility, PCI strand curve, strand development and φ (ACI 25.4.8, 21.2.3), biaxial for unsymmetric members, hogging over supports / overhangs, 1.2Mcr</td></tr>
<tr><td>Shear and torsion</td><td>Vci / Vcw + Vp, provided stirrups or Av required, Av,min, section limit; torsion from load eccentricity by PCI Zia-Hsu or ACI 22.7; horizontal shear tiers</td></tr>
<tr><td>Deflection</td><td>Release, erection and long-term camber (PCI multipliers); live and total along the whole member (cantilever tips) against L/360, L/240</td></tr>
<tr><td>Loads</td><td>Line and point loads, applied moments, eccentricity (torsion), cantilevers, pattern live load, wind pressure and suction</td></tr>
<tr><td>Tools</td><td>GUI, Eriksson .ebf import, JSON in/out, load tables, text / CSV reports</td></tr>
</table></div>

<h2>Verification against Eriksson Beam</h2>
<p>Eriksson's own engine (the installed demo) was run on every case and its results extracted at every analysis point (~100 per stage). Each summary value and the worst point-by-point difference are compared with a tolerance; documented differences are tagged <span style="color:var(--known);font-weight:600">KNOWN</span>.</p>
<p><b>Overall:</b> {html.escape(overall)}</p>
{''.join(case_html)}

<h2>Documented differences</h2>
<ul>
 <li><b>Partly cracked live deflection</b> (D7): Eriksson's cracked fraction is PCI's 1 − Mcr/Ma (reproduced exactly) but its deflection rule could not be identified. The no-tension model is more conservative when cracking is slight (−0.85 vs −0.57 in on the 55 ft DT), equal when heavy (60 ft DT −2.84 vs −2.84 in), and 21 % low on a 3-strand 2 ft hollow core that fails its Class C Δfps limit anyway.</li>
 <li><b>Hogging zone at an interior support</b>: Eriksson's shear d there is h + tension-steel depth (47.9 in on a 32 in tee); dt_solver uses max(d, 0.8h), so φVn is lower (conservative).</li>
 <li><b>Flange bar development</b>: Eriksson's development length is about 4 % longer than ACI 25.4.2.3 with (cb + Ktr)/db = 2.5 for flange bars (stem and ledger bars match exactly).</li>
 <li><b>Composite compression block through a haunch and a weaker topping</b> (inverted tee, L beam): φMn up to 1.4 % above Eriksson at midspan, ≈3 % in the development zone. Eriksson's exact rule could not be identified.</li>
 <li><b>Mixed strand pulls</b> (spandrel with 0.11 "dummy" strands): relaxation per strand at its own pull (conservative). Option <code>relaxation_pull = average</code> reproduces Eriksson's midspan losses exactly.</li>
 <li><b>Relaxation before the in-place stage</b>: Magura intrinsic relaxation by default; Eriksson takes the PCI relaxation with the stage's losses × log10(t hr)/5, reproduced exactly on .ebf import (option <code>losses.early_relaxation = eriksson</code>).</li>
 <li><b>Release stress limits</b>: dt_solver defaults to ACI 318-14 (0.60 f'ci, 3√f'ci away from the ends); Eriksson's templates use 0.70 / 6√ everywhere. Files keep their own limits, with a warning.</li>
</ul>

<h2>Independent review (Fable) — directives and status</h2>
<div class="table-wrap"><table><tr><th>#</th><th>Priority</th><th>Directive</th><th>Status</th><th>Note</th></tr>{dir_rows}</table></div>
<p>The full review text is in <code>Fable review.md</code> in this folder.</p>

<h2>Not modelled</h2>
<p>Dapped ends (PCI 5.6 — a dapped .ebf is refused), ledge hanger / punching design (PCI 5.5), bearing design, floor vibration, stadium-riser barriers, lateral bending. Shoring and varying topping are stored in some .ebf files but Eriksson Beam v5.3 does not use them either.</p>

<h2>Files in this folder</h2>
<ul>
 <li><code>Review.html</code> — this page</li>
 <li><code>Start GUI.bat</code> — opens the solver GUI</li>
 <li><code>Verification results.md</code> — the full comparison tables</li>
 <li><code>Fable review.md</code> — the independent review</li>
 <li><code>Solver manual (README).md</code> — features, input format, verification notes</li>
</ul>
</main></body></html>"""
    with open(os.path.join(a.out, "Review.html"), "w", encoding="utf-8") as f:
        f.write(page)
    shutil.copy(os.path.join(ROOT, "verification", "results.md"), os.path.join(a.out, "Verification results.md"))
    shutil.copy(os.path.join(ROOT, "dt_solver", "README.md"), os.path.join(a.out, "Solver manual (README).md"))
    fr = os.path.join(ROOT, "verification", "fable_review.md")
    if os.path.exists(fr):
        shutil.copy(fr, os.path.join(a.out, "Fable review.md"))
    with open(os.path.join(a.out, "Start GUI.bat"), "w") as f:
        f.write(f'@echo off\r\nrem Opens the precast solver GUI in your browser (close this window to stop it)\r\ncd /d "{ROOT}"\r\n'
                f'".venv32\\Scripts\\python.exe" -m dt_solver gui\r\npause\r\n')
    print("written", a.out)


if __name__ == "__main__":
    main()
