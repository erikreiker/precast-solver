"""Design checks that sit on top of the member analysis (dapped ends, ledges, bearings, ...).

Every module listed in REGISTRY exposes the same small interface, so the solver, the .ebf importer,
the JSON format, the report, the GUI and the verification all pick it up without knowing it:

    NAME = "dap"                       key: member.extras[NAME], results["extras"][NAME], JSON "extras"[NAME]
    TITLE = "Dapped ends (PCI 5.6)"    shown in reports and the GUI
    Options                            dataclass with the check's inputs (plain floats/ints/bools/str; lb, in, psi)
    def from_ebf(p, member)            -> Options | None. p: the resolved .ebf project dict
                                          (ebf_import._resolve); None when the file does not use the feature
    def to_dict(opts) -> dict          JSON form (everyday units allowed; must round-trip through from_dict)
    def from_dict(d) -> Options
    def run(solver, res, opts) -> dict results (plain dict, lb / in / psi); res = DoubleTeeSolver.run() output
                                          without "extras" (in-place reactions, sections, ... are available)
    def checks(out) -> list            [(name, ok, detail)] rows for the pass/fail table
    def report(out) -> list[str]       lines for the text report

Modules may also define `prepare(member, opts)` (called once before the analysis, e.g. to modify the
concrete extents at a dap) — optional.
"""
import importlib

REGISTRY = ["dap", "ledge", "bearing"]


def modules():
    """(name, module) for every check module that is present (a missing module is skipped)."""
    out = []
    for name in REGISTRY:
        try:
            out.append((name, importlib.import_module(f"{__name__}.{name}")))
        except ModuleNotFoundError as e:
            if e.name != f"{__name__}.{name}":
                raise
    return out


def module(name):
    return dict(modules())[name]


def from_ebf(p, member):
    """Read every check's options from a resolved .ebf project onto member.extras."""
    for name, mod in modules():
        opts = mod.from_ebf(p, member)
        if opts is not None:
            member.extras[name] = opts


def prepare(member):
    for name, mod in modules():
        if name in member.extras and hasattr(mod, "prepare"):
            mod.prepare(member, member.extras[name])


def run_all(solver, res):
    out = {}
    for name, mod in modules():
        opts = solver.dt.extras.get(name)
        if opts is not None:
            out[name] = mod.run(solver, res, opts)
    return out


def check_rows(res):
    rows = []
    for name, mod in modules():
        if name in res.get("extras", {}):
            rows += mod.checks(res["extras"][name])
    return rows


def report_lines(res):
    lines = []
    for name, mod in modules():
        if name in res.get("extras", {}):
            lines += ["", mod.TITLE, "-" * len(mod.TITLE)] + mod.report(res["extras"][name])
    return lines


def to_dict(member):
    out = {}
    for name, mod in modules():
        if name in member.extras:
            out[name] = mod.to_dict(member.extras[name])
    return out


def from_dict(d, member):
    for name, mod in modules():
        if name in (d or {}):
            member.extras[name] = mod.from_dict(d[name])
