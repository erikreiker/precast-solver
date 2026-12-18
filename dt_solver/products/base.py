"""Product base class, form-schema helpers and the shared form sections.

A product is one kind of precast member (double tee, inverted tee girder, ...) treated as its own
sub-application, as Eriksson Beam's "new project -> section type": its own starting design, its own
single-column input form (wording, units, tables), the design-check modules that apply, the result
highlights shown first, and input sanity checks.

Form schema (served to the GUI at /api/product/<key>, also usable by scripts):

    [{"id": "section", "title": "Cross-section", "intro": "...", "fields": [field, ...]}, ...]

    field = {"path": "section.flange_width_in"  (dotted path into the JSON model),
             "label", "unit", "type": number | int | text | bool | choice | table | widget | note,
             "choices", "default", "help", "min", "max", "nullable" (blank allowed: means `blank`),
             "blank" (what blank means), "advanced" (collapsed under "More options"),
             "show_if": {"path", "eq" | "ne" | "in" | "truthy" | "gt"}}
    table  = field + {"columns": [{"key", "label", "unit", "type", "choices", "group", "help"}],
                      "blank": {new row}, "row_label", "groups": [{"id", "label"}] (optional column sets)}
    widget = field + {"widget": stem_rows | strand_pattern | bar_row | ledge_load | point_series | polygon,
                      "options": {...}}
"""
import copy
import json
import os
import re

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SAMPLES = os.path.join(ROOT, "samples")

CASES = ("D", "Dnc", "L", "Lr", "S", "R", "W", "E")
CASE_NAMES = {"D": "Superimposed dead (composite)", "Dnc": "Dead, non-composite", "L": "Live", "Lr": "Roof live",
              "S": "Snow", "R": "Roof / rain", "W": "Wind", "E": "Seismic"}
# uniform-load keys of the JSON format (json_input.LOAD_KEYS) -> case
UNIFORM_KEYS = {"sdl": "D", "dnc": "Dnc", "live": "L", "roof_live": "Lr", "snow": "S", "roof": "R"}
STRAND_SIZES = {0.375: 0.085, 0.4375: 0.115, 0.5: 0.153, 0.52: 0.167, 0.6: 0.217, 0.7: 0.294}
BAR_SIZES = {3: (0.11, 0.375), 4: (0.20, 0.5), 5: (0.31, 0.625), 6: (0.44, 0.75), 7: (0.60, 0.875),
             8: (0.79, 1.0), 9: (1.00, 1.128), 10: (1.27, 1.27), 11: (1.56, 1.41)}


# ---------------------------------------------------------------- model paths

def get_path(o, path, default=None):
    for k in path.split("."):
        if not isinstance(o, dict) or k not in o:
            return default
        o = o[k]
    return o


def set_path(o, path, value):
    ks = path.split(".")
    for k in ks[:-1]:
        if not isinstance(o.get(k), dict):
            o[k] = {}
        o = o[k]
    o[ks[-1]] = value


# ---------------------------------------------------------------- field helpers

def _field(path, label, type_, unit="", help="", **kw):
    f = {"path": path, "label": label, "type": type_, "unit": unit, "help": help}
    f.update({k: v for k, v in kw.items() if v is not None})
    return f


def num(path, label, unit="", help="", **kw):
    return _field(path, label, "number", unit, help, **kw)


def integer(path, label, unit="", help="", **kw):
    return _field(path, label, "int", unit, help, **kw)


def text(path, label, help="", **kw):
    return _field(path, label, "text", "", help, **kw)


def boolean(path, label, help="", **kw):
    return _field(path, label, "bool", "", help, **kw)


def choice(path, label, choices, help="", **kw):
    """choices: list of values or (value, label) pairs."""
    ch = [list(c) if isinstance(c, (tuple, list)) else [c, str(c)] for c in choices]
    return _field(path, label, "choice", "", help, choices=ch, **kw)


def note(text_, **kw):
    return {"type": "note", "text": text_, **kw}


def col(key, label, unit="", type="number", **kw):
    c = {"key": key, "label": label, "unit": unit, "type": type}
    c.update({k: v for k, v in kw.items() if v is not None})
    return c


def table(path, label, columns, blank, help="", row_label="row", **kw):
    return _field(path, label, "table", "", help, columns=columns, blank=blank, row_label=row_label, **kw)


def widget(name, label, help="", options=None, **kw):
    return _field(kw.pop("path", ""), label, "widget", "", help, widget=name, options=options or {}, **kw)


def section(id_, title, intro="", fields=(), **kw):
    s = {"id": id_, "title": title, "intro": intro, "fields": list(fields)}
    s.update(kw)
    return s


# ---------------------------------------------------------------- shared sections

def member_section(length_help="Overall length of the precast piece, end to end.", extra=()):
    return section("member", "Member and supports",
                   "Name the design and place the supports. Distances are measured from each end of the piece.", [
        text("name", "Design name", "Shown on the report and used as the file name."),
        num("length_ft", "Overall length", "ft", length_help, min=1),
        num("bearing.start_in", "Left support from left end", "in",
            "0 = bears at the end. A larger value makes the end a cantilever.", min=0, default=0),
        num("bearing.end_in", "Right support from right end", "in", "0 = bears at the end.", min=0, default=0),
        num("bearing.length_in", "Bearing length", "in", "Used for the shear critical section and the bearing check.",
            min=0, default=6),
        num("bearing.length_end_in", "Right bearing length", "in",
            "Blank = the same as the left. Each support's own pad sets its h/2 critical section and the "
            "slender-spandrel end region.", min=0, nullable=True, blank="same as left", advanced=True),
        *extra,
    ], keywords=["length", "bearing"])


ROOF_AS_LIVE = boolean("roof_as_live", "Treat roof loads (R) as live load",
                       "Off: case R is a sustained superimposed load (as Eriksson's option).", advanced=True, default=True)
UNSYMMETRIC = boolean("unsymmetric_bending", "Unsymmetric bending (laterally unrestrained)",
                      "Biaxial bending with an inclined neutral axis; on for stadium risers.", advanced=True, default=False)


def topping_section(haunch=False, intro=None, alignment=True):
    fields = [
        num("topping.thickness_in", "Topping thickness", "in", "Cast-in-place slab on top. 0 = untopped.", min=0,
            default=0),
        num("topping.width_in", "Topping width", "in", "Effective width of the composite slab.", min=0,
            show_if={"path": "topping.thickness_in", "gt": 0}),
        num("topping.fc_psi", "Topping f'c", "psi", min=1000, default=4000, show_if={"path": "topping.thickness_in", "gt": 0}),
    ]
    fields += [   # girders: in the main form; other products: under "More options"
        num("topping.haunch_in", "Haunch (build-up) thickness", "in",
            "Concrete between the top of the precast and the underside of the slab.", min=0, default=0,
            advanced=not haunch, show_if={"path": "topping.thickness_in", "gt": 0}),
        num("topping.haunch_width_in", "Haunch width", "in", "Blank or 0 = the stem width.", min=0, nullable=True,
            blank="stem width", advanced=not haunch, show_if={"path": "topping.thickness_in", "gt": 0}),
    ]
    if alignment:
        fields.append(choice("topping.alignment", "Topping alignment",
                             [("center", "Centred"), ("left", "Left edge"), ("right", "Right edge")],
                             "Where the slab sits on the section.", default="center", advanced=not haunch,
                             show_if={"path": "topping.thickness_in", "gt": 0}))
    fields += [
        num("topping.unit_weight_pcf", "Topping unit weight", "pcf", min=50, max=200, default=150, advanced=True,
            show_if={"path": "topping.thickness_in", "gt": 0}),
        num("topping.Ec_psi", "Topping Ec", "ksi", "Blank = 33 w^1.5 sqrt(f'c).", scale=0.001, nullable=True, blank="computed",
            advanced=True, show_if={"path": "topping.thickness_in", "gt": 0}),
        boolean("topping.composite", "Composite with the precast", default=True, advanced=True,
                show_if={"path": "topping.thickness_in", "gt": 0}),
        boolean("topping.add_weight", "Add the topping weight as non-composite dead load", default=True, advanced=True,
                show_if={"path": "topping.thickness_in", "gt": 0}),
    ]
    return section("topping", "Composite topping",
                   intro or "A cast-in-place slab acting compositely with the precast for superimposed loads.",
                   fields, keywords=["topping"])


def materials_section():
    return section("materials", "Materials", "Concrete and prestressing steel.", [
        num("concrete.fc_psi", "Concrete f'c (28 day)", "psi", min=1000, max=30000, default=5000),
        num("concrete.fci_psi", "Concrete f'ci at release", "psi", "Strength when the strands are cut.", min=1,
            default=3500),
        num("concrete.unit_weight_pcf", "Unit weight", "pcf", "150 normal weight, about 115-120 lightweight.",
            min=50, max=200, default=150),
        num("concrete.lambda", "Lightweight factor λ", "", "1.0 normal weight, 0.85 sand-lightweight, 0.75 all-lightweight.",
            min=0.5, max=1.0, default=1.0, advanced=True),
        num("concrete.Ec_psi", "Ec", "ksi", "Blank = 33 w^1.5 sqrt(f'c).", scale=0.001, nullable=True, blank="computed", advanced=True),
        num("concrete.Eci_psi", "Eci", "ksi", "Blank = 33 w^1.5 sqrt(f'ci).", scale=0.001, nullable=True, blank="computed",
            advanced=True),
        num("strands.fpu_psi", "Strand fpu", "ksi", "Grade 270 = 270 ksi.", scale=0.001, min=150000, max=300000, default=270000),
        num("strands.pull", "Jacking pull (fpj / fpu)", "", "Default pull for every strand; a strand row can override it.",
            min=0, max=0.85, default=0.70),
        boolean("strands.low_relaxation", "Low-relaxation strand", default=True),
        num("strands.Eps_psi", "Strand Eps", "ksi", scale=0.001, min=1e6, default=29e6, advanced=True),
        num("mild.fy_psi", "Rebar fy", "ksi", scale=0.001, min=1, default=60000, advanced=True),
        num("mild.mesh_fy_psi", "Mesh (WWR) fy", "ksi", scale=0.001, min=1, default=60000, advanced=True),
        num("stirrups.fy_psi", "Stirrup fy", "ksi", "Transverse steel: stirrups, closed torsion ties and "
            "horizontal-shear ties. Rebar fy is the torsion longitudinal steel's.", scale=0.001, min=1,
            default=60000, advanced=True),
        num("mild.Es_psi", "Mild steel Es", "ksi", scale=0.001, min=1e6, default=29e6, advanced=True),
    ], keywords=["concrete", "f'c", "f'ci", "unit weight", "Ec", "Eci", "lightweight", "fpu", "Eps"])


STRAND_COLUMNS = [
    col("x_in", "x", "in", help="From the left edge of the section"),
    col("y_in", "y", "in", help="Height above the bottom of the precast (at the member ends if draped)"),
    col("diameter_in", "Strand size", "in", type="strand_size", help="Nominal diameter; sets the area"),
    col("area_in2", "Area", "in²", help="Set by the strand size; edit for a special strand"),
    col("pull", "Pull", "× fpu", help="Jacking stress / fpu"),
    col("debond_start_in", "Debond left", "in", group="debond", help="Debonded (sheathed) length from the left end"),
    col("debond_end_in", "Debond right", "in", group="debond", help="Debonded length from the right end"),
    col("drape_x1_ft", "Drape 1 at", "ft", group="drape", help="Harped strand: first hold-down point from the left end"),
    col("drape_y1_in", "Drape 1 height", "in", group="drape"),
    col("drape_x2_ft", "Drape 2 at", "ft", group="drape", help="Second hold-down point (blank = one-point drape)"),
    col("drape_y2_in", "Drape 2 height", "in", group="drape"),
    col("profile", "Profile points (more than two drape points)", "x in, y in", type="points", group="drape",
        help="x from the member start and height y, one point per line or separated by ';'. Replaces the drape "
             "columns; include the end points."),
]
STRAND_GROUPS = [{"id": "debond", "label": "Debonding"}, {"id": "drape", "label": "Draping (harped)"}]


def strand_table(advanced=False, label="Individual strands"):
    return table("strands.list", label, STRAND_COLUMNS,
                 {"x_in": 0, "y_in": 2, "area_in2": 0.153, "diameter_in": 0.5, "pull": 0.7, "debond_start_in": 0,
                  "debond_end_in": 0},
                 "Every strand with its position, debonding and drape points. x from the left edge, y from the bottom.",
                 row_label="strand", groups=STRAND_GROUPS, advanced=advanced, summary="strands")


def strands_section(intro, primary_widget=None, pattern_modes=("grid",), table_advanced=False):
    fields = []
    if primary_widget:
        fields.append(primary_widget)
    fields.append(strand_table(advanced=table_advanced))
    fields.append(table("strands.draping", "Draping by strand number", [
        col("strand_ids", "Strand numbers", "", type="intlist", help="Strands as numbered in the list, e.g. 9, 10"),
        col("points", "Drape points (x in, y in)", "", type="points",
            help="Hold-down points: x from the member start, height y; the strands keep their listed height at the ends")],
        {"strand_ids": [], "points": []},
        "Eriksson-style draping: hold-down points applied to several strands at once.", row_label="drape group",
        advanced=True))
    fields.append(widget("strand_pattern", "Add a strand pattern",
                         "Generate rows of strands and append them or replace the layout.",
                         options={"modes": list(pattern_modes)}, advanced=True))
    return section("strands", "Prestressing strands", intro, fields, keywords=["strand", "drape", "debond"])


BAR_SIZE_CHOICES = ["#3", "#4", "#5", "#6", "#7", "#8", "#9", "#10", "#11"]
BAR_COLUMNS = [
    col("x_in", "x", "in", help="From the left edge of the section"),
    col("y_in", "y", "in", help="Height above the bottom of the precast"),
    col("size", "Bar size", "", type="bar_size", help="Sets the area and diameter"),
    col("area_in2", "Area", "in²"), col("diameter_in", "Diameter", "in"),
    col("start_ft", "From", "ft"), col("end_ft", "To", "ft"),
    col("start_anchor", "Left end", "", type="choice", choices=["straight", "hook", "headed", "mechanical"],
        group="anchor"),
    col("end_anchor", "Right end", "", type="choice", choices=["straight", "hook", "headed", "mechanical"],
        group="anchor"),
]
WIRE_COLUMNS = [col("x_in", "x", "in"), col("y_in", "y", "in"), col("area_in2", "Area", "in²"),
                col("start_ft", "From", "ft"), col("end_ft", "To", "ft"),
                col("use_for_flexure", "In φMn", type="bool")]
GROUP_COLUMNS = [col("size", "Bar size", "", type="choice", choices=BAR_SIZE_CHOICES),
                 col("rows", "Rows", "", type="int"), col("columns", "Bars per row", "", type="int"),
                 col("bottom_in", "Bottom row height", "in"), col("top_in", "Top row height", "in"),
                 col("x_left_in", "First bar x", "in"), col("x_right_in", "Last bar x", "in"),
                 col("start_ft", "From", "ft"), col("end_ft", "To", "ft")]
MESH_COLUMNS = [col("orientation", "Wires", "", type="choice", choices=["horizontal", "vertical"],
                    help="horizontal: a layer of wires at one height; vertical: a column of wires at one x"),
                col("at_in", "At (height, or x for vertical)", "in"), col("from_in", "From", "in"),
                col("to_in", "To", "in"), col("spacing_in", "Wire spacing", "in"),
                col("wire_area_in2", "Wire area", "in²"), col("start_ft", "Along the member from", "ft"),
                col("end_ft", "Along the member to", "ft"), col("use_for_flexure", "Count in φMn", type="bool")]
ZONE_COLUMNS = [col("start_in", "Start", "in", help="From the left end"), col("length_in", "Zone length", "in"),
                col("spacing_in", "Spacing", "in"),
                col("av_in2", "Av per set", "in²", help="All legs of one stirrup set, across all webs"),
                col("symmetric", "Both ends", type="bool", help="Mirror the zone about midspan")]


def reinforcement_section(intro=None, stirrup_help=None):
    return section("reinforcement", "Reinforcement",
                   intro or "Longitudinal bars and mesh (flexure, release tension, cracked section) and stirrups (shear).", [
        table("mild.bars", "Longitudinal bars", BAR_COLUMNS,
              {"x_in": 0, "y_in": 2, "area_in2": 0.31, "diameter_in": 0.625, "start_ft": 0, "end_ft": None,
               "start_anchor": "straight", "end_anchor": "straight"},
              "Bars count in flexure (developed from each end, ACI 25.4.2.3), the transformed section and as bonded "
              "reinforcement for release tension. Blank 'To' = the full length.",
              row_label="bar", groups=[{"id": "anchor", "label": "End anchorage"}], summary="bars"),
        widget("bar_row", "Add a row of bars", "Place several bars of one size at one height.", advanced=True),
        table("mild.groups", "Bar groups (rows × columns)", GROUP_COLUMNS,
              {"size": "#5", "rows": 1, "columns": 2, "bottom_in": 2, "top_in": 2, "x_left_in": None,
               "x_right_in": None, "start_ft": 0, "end_ft": None},
              "Eriksson-style bar groups: rows between the bottom and top heights, bars spread between the first and "
              "last x. Added to the bars above.", row_label="bar group", advanced=True),
        table("mild.mesh", "Mesh sheets (WWR)", MESH_COLUMNS,
              {"orientation": "horizontal", "at_in": 1, "from_in": None, "to_in": None, "spacing_in": 6,
               "wire_area_in2": 0.04, "start_ft": 0, "end_ft": None, "use_for_flexure": True},
              "A sheet of wires at a spacing (e.g. flange mesh). Added to the wires below.", row_label="mesh sheet",
              advanced=True),
        table("mild.wires", "Mesh wires (WWR)", WIRE_COLUMNS,
              {"x_in": 0, "y_in": 1, "area_in2": 0.04, "start_ft": 0, "end_ft": None, "use_for_flexure": True},
              "Individual longitudinal wires of welded wire reinforcement.", row_label="wire", advanced=True),
        num("stirrups.av_in2_per_ft", "Uniform stirrups Av over the whole member", "in²/ft",
            "Added to the zones below. 0 = none.", min=0, default=0),
        table("stirrups.zones", "Stirrup zones", ZONE_COLUMNS,
              {"start_in": 2, "length_in": 72, "spacing_in": 6, "av_in2": 0.22, "symmetric": True},
              stirrup_help or "Provided stirrups are credited from one spacing before the first to one past the last "
              "(as Eriksson). Leave empty to get Av required.", row_label="zone"),
    ], keywords=["bar", "mesh", "stirrup", "rebar"])


def line_load_table(label="Line loads", help=None, advanced=False, ecc_help="Horizontal eccentricity from the section "
                    "centre line; produces torsion."):
    cols = [col("start_ft", "From", "ft"), col("end_ft", "To", "ft")]
    cols += [col(c + "_plf", c, "plf", group="case-" + c, help=CASE_NAMES[c]) for c in CASES]
    cols += [col(c + "_plf_end", c + " at 'To'", "plf", group="vary", help="Value at 'To' for a varying load (blank = uniform)")
             for c in CASES]
    cols += [col("ecc_in", "Ecc.", "in", group="ecc", help=ecc_help),
             col("ecc_end_in", "Ecc. at end", "in", group="ecc", help="Blank = constant eccentricity")]
    return table("loads.lines", label, cols, {"start_ft": 0, "end_ft": None, "D_plf": 0, "L_plf": 0, "ecc_in": 0},
                 help or "Line loads in plf over a range of the member. Self weight and topping are added automatically.",
                 row_label="load", groups=case_groups() + [{"id": "ecc", "label": "Eccentricity"},
                                                          {"id": "vary", "label": "Varying"}],
                 advanced=advanced)


def point_load_table(label="Point loads", help=None, advanced=False):
    cols = [col("x_ft", "At", "ft")] + [col(c + "_k", c, "kip", group="case-" + c, help=CASE_NAMES[c]) for c in CASES]
    cols.append(col("ecc_in", "Ecc.", "in", group="ecc", help="Horizontal eccentricity (torsion)"))
    return table("loads.points", label, cols, {"x_ft": None, "D_k": 0, "L_k": 0, "ecc_in": 0},
                 help or "Concentrated loads in kip.", row_label="load",
                 groups=case_groups() + [{"id": "ecc", "label": "Eccentricity"}], advanced=advanced)


def moment_table(advanced=True):
    cols = [col("x_ft", "At", "ft")] + [col(c + "_kft", c, "kip-ft", group="case-" + c, help=CASE_NAMES[c])
                                        for c in CASES]
    return table("loads.moments", "Applied moments", cols, {"x_ft": None, "D_kft": 0, "L_kft": 0},
                 "Positive drops the sagging moment across the point (Eriksson's sign).", row_label="moment",
                 groups=case_groups(), advanced=advanced)


def case_groups():
    return [{"id": "case-" + c, "label": c, "help": CASE_NAMES[c], "case": True} for c in CASES]


def uniform_psf_fields(width_note):
    return [num(f"loads.{k}_psf", CASE_NAMES[c], "psf", width_note if k == "sdl" else "", min=0, nullable=True,
                blank="none", advanced=k in ("roof", "dnc"))
            for k, c in UNIFORM_KEYS.items()]


def handling_section(intro=None, cast_flat_note=None):
    f = []
    for key, title, mult, inc_help in (
            ("stripping", "Stripping (lifting from the form)", 1.4, "Release is checked on these lift points."),
            ("transportation", "Transportation", 1.5, "Supported at the dunnage points with an impact multiplier."),
            ("erection", "Erection", 1.2, "Lifted at the erection lift points.")):
        cond = {"path": key + ".include", "truthy": True}
        f += [
            {"type": "subhead", "text": title},
            boolean(key + ".include", "Check this stage", inc_help, default=key == "stripping"),
            num(key + ".left_in", "Left lift / support from left end", "in", min=0, default=24, show_if=cond),
            num(key + ".right_in", "Right lift / support from right end", "in", min=0, default=24, show_if=cond),
            num(key + ".multiplier", "Self-weight multiplier", "", "Dynamic / form suction factor.", min=0, default=mult,
                show_if=cond),
        ]
    if cast_flat_note:
        f.insert(0, note(cast_flat_note))
    return section("handling", "Handling stages",
                   intro or "Stresses while the piece is stripped, shipped and erected (self weight × multiplier).",
                   f, keywords=["stripping", "transportation", "erection", "lift"])


COMBO_COLUMNS = [col("label", "Label", type="text")] + [col("factors." + c, c, "") for c in CASES if c != "Dnc"] + \
                [col("include", "Use", type="bool")]


def criteria_section():
    adv = True
    return section("criteria", "Design criteria",
                   "Code limits, losses and load combinations. Defaults follow ACI 318-14, the PCI Design Handbook and ASCE 7-16.", [
        {"type": "subhead", "text": "Stress limits"},
        choice("criteria.transfer_supports", "Supports at release", [("lifts", "On the stripping lift points"),
                                                                     ("ends", "At the member ends")], default="lifts"),
        num("criteria.transfer_compression", "Release compression", "× f'ci", "ACI 318-14: 0.60.", min=0, default=0.60),
        num("criteria.transfer_compression_end", "Release compression at the ends", "× f'ci", "ACI 318-14: 0.70.",
            min=0, default=0.70, advanced=adv),
        num("criteria.transfer_tension", "Release tension", "× √f'ci", "ACI 318-14: 3.", min=0, default=3.0),
        num("criteria.transfer_tension_end", "Release tension at the ends", "× √f'ci", "ACI 318-14: 6.", min=0,
            default=6.0, advanced=adv),
        num("criteria.service_comp_total", "Service compression, total load", "× f'c", min=0, default=0.60),
        num("criteria.service_comp_sustained", "Service compression, sustained load", "× f'c", min=0, default=0.45),
        num("criteria.class_u", "Class U tension limit", "× √f'c", min=0, default=7.5),
        num("criteria.class_t", "Class T tension limit", "× √f'c", min=0, default=12.0),
        num("criteria.fr", "Modulus of rupture", "× √f'c", min=0, default=7.5, advanced=adv),
        {"type": "subhead", "text": "Deflection limits"},
        num("criteria.defl_live_limit", "Live load deflection limit", "span /", min=0, default=360),
        num("criteria.defl_total_limit", "Total deflection limit", "span /", min=0, default=240),
        {"type": "subhead", "text": "Strength"},
        num("criteria.phi_flexure", "φ flexure (tension controlled)", "", min=0.5, max=1.0, default=0.90),
        num("criteria.phi_shear", "φ shear and torsion", "", min=0.5, max=1.0, default=0.75),
        num("criteria.phi_compression", "φ compression controlled", "", min=0.5, max=1.0, default=0.65, advanced=adv),
        num("criteria.ecu", "Concrete crushing strain εcu", "", min=0, default=0.003, advanced=adv),
        choice("criteria.live_defl_cracked", "Cracked live-load deflection (Class T / C)",
               [("pci", "PCI Handbook bilinear, one cracked I (conservative)"),
                ("bilinear", "Bilinear, cracked I along the member (Eriksson)"),
                ("fibre", "No-tension curvature integration")],
               "ACI 318-14 24.2.3.9. Files opened from Eriksson use its method.", default="pci", advanced=True),
        choice("criteria.hogging_defl_icr", "Cracked deflection at hogging points (overhangs)",
               [("uncracked", "Uncracked section there (a top crack is reported by a message)"),
                ("eriksson", "Top-cracked section at the member's cracked fraction (Eriksson)")],
               "With the bilinear Icr(x) and Eriksson's cracked analysis.", default="uncracked", advanced=True),
        choice("criteria.crack_control_bars", "Crack-control spacing factor with bars",
               [("tension_layer", "5/6 only for developed bars in the tension-face layer (ACI)"),
                ("any", "5/6 with any bar or mesh in the section, in tension or not (Eriksson)")],
               "ACI 318-14 Table 24.3.2.", default="tension_layer", advanced=True),
        choice("criteria.crack_control_cover", "Crack-control cover cc",
               [("tension_face", "Clear cover to the tension face (ACI)"),
                ("nearest", "Each strand's and bar's cover to its nearest surface (Eriksson, not conservative)")],
               "ACI 318-14 24.3.2.", default="tension_face", advanced=True),
        choice("criteria.crack_spacing_negative", "Negative crack-control spacing",
               [("zero", "Reported as 0: no spacing satisfies the limit"),
                ("eriksson", "The negative value as computed (Eriksson)")],
               "ACI 318-14 Table 24.3.2.", default="zero", advanced=True),
        choice("criteria.cracked_prestress", "Cracked-section analysis",
               [("consistent", "Staged, Aps·min(fse, decompression) (conservative)"),
                ("eriksson", "Eriksson Beam's single-profile analysis")],
               "", default="consistent", advanced=True),
        choice("criteria.strand_curve", "Strand stress-strain curve (flexure)",
               [("pci", "PCI Design Handbook power formula"),
                ("eriksson", "Eps·ε to 0.9 fpu, power branch shifted to meet it, no compression (Eriksson)")],
               "", default="pci", advanced=True),
        choice("criteria.comp_zone_steel", "Steel inside the flexural compression zone",
               [("none", "Each bar or strand at its own strain (conservative)"),
                ("eriksson", "Less the concrete stress at its level, also off strands (Eriksson)")],
               "", default="none", advanced=True),
        choice("criteria.phi_dev_transition", "φ with undeveloped strands in the transition zone",
               [("min", "Lesser of the development φ and the transition φ"),
                ("interpolate", "0.65 up to the development φ (Eriksson)")],
               "ACI 318-14 21.2.2 and 21.2.3.", default="min", advanced=True),
        choice("criteria.phi_dev_weight", "Weighting of the strands' development φ",
               [("force", "By strand force"), ("area", "By developed strand area (Eriksson)")],
               "ACI 318-14 21.2.3.", default="force", advanced=True),
        choice("criteria.bar_cover", "Bar development length (straight bars)",
               [("fixed", "(cb + Ktr)/db = 2.5, ψt from the bar height"),
                ("section", "Each bar's cover cb, (cb + Ktr)/db 1.0 to 2.5, ψt from the concrete below it (Eriksson)")],
               "ACI 318-14 25.4.2.3.", default="fixed", advanced=True),
        choice("criteria.bar_dev_compression", "Development of bars in the flexural compression zone",
               [("tension", "Tension development length, as every bar (conservative)"),
                ("aci", "Compression development length ldc (ACI 25.4.9), hooks and heads not counted"),
                ("eriksson", "ldc, a hooked start fully developed from 0.8 ldh (Eriksson, not conservative)")],
               "ACI 318-14 25.4.9.", default="tension", advanced=True),
        choice("criteria.topping_strands", "Strands in the composite topping",
               [("none", "An input error: a pretensioned strand is cast in the precast"),
                ("inplace", "Counted in place only, not at release (Eriksson, not conservative)")],
               "Bars in the topping always count, from the in-place stage on. Files opened from Eriksson use its "
               "rule.",
               default="none", advanced=True),
        choice("criteria.vci_mcre", "Vci where dead load alone cracks the bottom (Mcre < 0)",
               [("aci", "Keep ACI's negative Mcre: Vci = 1.7λ√f'c bw d (conservative)"),
                ("eriksson", "Mcre = |Mcr − Md| (Eriksson, not conservative)")],
               "ACI 318-14 22.5.8.3.1. Files opened from Eriksson use its rule.", default="aci", advanced=True),
        choice("criteria.vci_vi", "Vci where |Mu| > |Md| but |Vu| < |Vd| (Vi < 0)",
               [("aci", "Vi = 0: Vci = 0.6λ√f'c bw d + Vd (conservative)"),
                ("eriksson", "Vi = | |Vu| − |Vd| | (Eriksson, not conservative)")],
               "ACI 318-14 22.5.8.3.1. Files opened from Eriksson use its rule.", default="aci", advanced=True),
        choice("criteria.stirrup_credit", "Stirrup zones in Vs",
               [("spacing", "One spacing past the end stirrups, overlaps counted once (conservative)"),
                ("eriksson", "12 in past each zone end, overlapping zones summed (Eriksson, not conservative)")],
               "Files opened from Eriksson use its rule.", default="spacing", advanced=True),
        choice("criteria.drape_slope_tie", "Vp at a station on a drape point",
               [("right", "Strand slope just right of the station (on the drape point within 1e-6 in)"),
                ("fraction", "Segment holding the station's x/L, compared exactly (Eriksson)")],
               "ACI 318-14 22.5.8.3.2. Files opened from Eriksson use its rule.", default="right", advanced=True),
        choice("criteria.vp_sign", "Vp of draped strands in Vcw",
               [("oppose", "Only where it opposes the shear (conservative)"),
                ("magnitude", "Its magnitude at every station (Eriksson, not conservative)")],
               "ACI 318-14 22.5.8.3.2. Files opened from Eriksson use its rule.", default="oppose", advanced=True),
        choice("criteria.vs_cap", "Vs of the stirrups in φVn",
               [("cap", "At most 8√f'c bw d (conservative)"),
                ("eriksson", "Av fy d / s, no cap; the 8√f'c bw d limit on Vs required only (Eriksson, not "
                             "conservative)")],
               "ACI 318-14 22.5.1.2 / 22.5.10.5.3. Files opened from Eriksson use its rule.", default="cap",
               advanced=True),
        choice("criteria.shear_fy_limit", "Steel yield strength in shear and torsion design",
               [("aci", "At most 60 ksi for stirrups, ties and torsion bars (conservative)"),
                ("eriksson", "The grades as entered, e.g. 75 ksi (Eriksson, not conservative above 60 ksi)")],
               "ACI 318-14 Table 20.2.2.4(a). Stirrups use the transverse steel grade, the torsion "
               "longitudinal steel the rebar grade. Files opened from Eriksson use its rule.", default="aci",
               advanced=True),
        choice("criteria.debond_point_test", "Debonded strand exactly at its debond point",
               [("distance", "In the section from its debond point on (measured in inches)"),
                ("fraction", "Tested on x/L in floating point, as Eriksson (can leave it out at an end)")],
               "Files opened from Eriksson use its rule.", default="distance", advanced=True),
        choice("criteria.service_class_fibre", "Class U / T / C from",
               [("bottom", "Tension in the precompressed tension zone (bottom; ACI 24.5.2.1)"),
                ("any", "Largest tension in any fibre, or in a composite topping against its own f'c "
                        "(Eriksson, conservative)")],
               "Files opened from Eriksson use its rule.", default="bottom", advanced=True),
        choice("criteria.per_foot_width", "Hollow core: per-foot results per",
               [("slab", "Foot of slab width"),
                ("topping", "Foot of topping width where it is wider than the slab (Eriksson)")],
               "Reporting only. Files opened from Eriksson use its rule.", default="slab", advanced=True),
        choice("criteria.torsion_method", "Torsion design method", [("ACI", "ACI 318-14 22.7"),
                                                                   ("PCI", "PCI Zia-Hsu (reduces Vc)"),
                                                                   ("Slender", "Slender spandrel (PCI)")], default="ACI"),
        num("criteria.torsion_cover", "Cover to the torsion ties", "in", min=0, default=1.0, advanced=adv),
        num("criteria.torsion_xxy", "Σx²y for torsion", "in⁴", "Blank = calculated from the section.", min=0,
            nullable=True, blank="calculated", advanced=True),
        choice("criteria.torsion_xxy_split", "Calculated Σx²y with unequal ledges",
               [("max", "Every rectangle of the larger partition"),
                ("eriksson", "Rest of the taller ledge left out (Eriksson, conservative)")],
               "Files opened from Eriksson use its rule.", default="max", advanced=True,
               show_if={"path": "criteria.torsion_method", "eq": "PCI"}),
        num("criteria.torsion_support_location", "Bottom tieback height", "in",
            "Slender spandrel: height of the bottom tieback above the bottom.", min=0, default=12.0, advanced=True,
            show_if={"path": "criteria.torsion_method", "eq": "Slender"}),
        num("criteria.torsion_support_spacing", "Bottom to top tieback", "in",
            "Slender spandrel: distance between the bottom and top tiebacks.", min=0, default=72.0, advanced=True,
            show_if={"path": "criteria.torsion_method", "eq": "Slender"}),
        choice("criteria.slender_flexure_region", "Slender spandrel flexure region",
               [("none", "Transition-region design beyond the end regions (conservative)"),
                ("eriksson", "No torsion steel 3h or more from the bearings, an overhang more than h past its "
                             "bearing out of the end region (Eriksson, not conservative)")],
               "Files opened from Eriksson use its rule.", default="none", advanced=True,
               show_if={"path": "criteria.torsion_method", "eq": "Slender"}),
        boolean("criteria.check_shear_within_critical", "Also check shear between the support and h/2", default=True,
                advanced=adv),
        num("criteria.strand_dev_multiplier", "Strand development multiplier", "", min=0, default=1.0, advanced=adv),
        choice("criteria.strand_dev_scope", "Strand development multiplier applies to",
               [("ld", "The development length ld"),
                ("lt_ld", "The transfer length lt and ld (Eriksson)")],
               "With \"lt and ld\" a multiplier above 1 lengthens the transfer of prestress from a bonded end (less "
               "prestress near the ends). Files opened from Eriksson use its rule.", default="ld", advanced=True),
        num("criteria.debond_dev_multiplier", "Debonded strand development multiplier", "", min=0, default=2.0,
            advanced=adv),
        choice("criteria.debond_dev_ends", "Development of a strand debonded at one end",
               [("strand", "Multiplied lengths from both ends (conservative)"),
                ("end", "Multiplied only from a debonded end (Eriksson, not conservative)")],
               "ACI 318-14 25.4.8.1(b). Differs only near the bonded end of a strand debonded at the other end only. "
               "Files opened from Eriksson use its rule.", default="strand",
               advanced=True),
        choice("criteria.lt_iteration", "Transfer length from the midspan fse",
               [("fixed_point", "Iterated to lt = fse(lt)·db/3000"),
                ("eriksson", "Two passes, the first with every strand fully effective (Eriksson, not conservative)")],
               "ACI 318-14 25.4.8.1. Differs only where midspan lies inside a debonded strand's transfer length. "
               "Files opened from Eriksson use its rule.", default="fixed_point", advanced=True),
        num("criteria.mild_dev_multiplier", "Bar development multiplier", "", min=0, default=1.0, advanced=adv),
        {"type": "subhead", "text": "Horizontal shear (composite topping)"},
        choice("criteria.hs_method", "Horizontal shear method", [("ACI", "ACI 318-14 16.4 (vuh = Vu / bv d)"),
                                                                ("PCI", "PCI Design Handbook (Fh over lvh)")],
               default="ACI", advanced=adv),
        choice("criteria.hs_demand", "Horizontal shear demand", [("total", "Vu of all loads"),
                                                                ("composite", "Vu of the loads on the composite section")],
               default="total", advanced=adv),
        boolean("criteria.hs_mue", "Roughened interface: shear friction with μe (PCI)", default=False, advanced=adv),
        choice("criteria.hs_fc", "f'c for the interface limits", [("precast", "Precast"),
                                                                  ("weakest", "Weaker of precast and topping")],
               default="precast", advanced=adv),
        {"type": "subhead", "text": "Prestress losses"},
        choice("criteria.losses.method", "Loss method", [("PCI", "PCI Design Handbook (Zia et al.)"),
                                                          ("MANUAL", "Manual percentages")], default="PCI"),
        num("criteria.losses.humidity", "Relative humidity", "%", min=0, max=100, default=70,
            show_if={"path": "criteria.losses.method", "eq": "PCI"}),
        num("criteria.losses.manual_initial", "Initial loss", "fraction of fpj", min=0, max=1, default=0.15,
            show_if={"path": "criteria.losses.method", "eq": "MANUAL"}),
        num("criteria.losses.manual_final", "Total final loss", "fraction of fpj", min=0, max=1, default=0.20,
            show_if={"path": "criteria.losses.method", "eq": "MANUAL"}),
        num("criteria.losses.time_release_hr", "Time to release (hours)", "hr", min=0, default=8, advanced=adv),
        num("criteria.losses.time_erection_hr", "Time to erection (hours; 720 = 30 days)", "hr", min=0, default=720, advanced=adv),
        choice("criteria.losses.relaxation_pull", "Relaxation with mixed pulls",
               [("strand", "Each strand at its own pull"),
                ("average", "Mean pull of the strands transferred at each point (Eriksson; lower loss)")],
               default="strand", advanced=adv),
        boolean("criteria.losses.live_regain", "Live-load regain of prestress",
                "The in-place loss of each combination less the elastic gain n·fcl of its live loads (Eriksson's "
                "Include live load regain; not conservative)", default=False, advanced=adv),
        choice("criteria.losses.early_relaxation", "Relaxation before the in-place stage",
               [("magura", "Intrinsic relaxation to the stage's age (Magura)"),
                ("eriksson", "PCI relaxation x log10(t hr) / 5 (Eriksson)")],
               default="magura", advanced=adv),
        choice("criteria.losses.relaxation_constants", "Relaxation constants Kre, J, C",
               [("pci", "PCI table for the strand type and grade"),
                ("eriksson", "270 ksi low-relaxation for every strand (Eriksson)")],
               default="pci", advanced=adv),
        choice("criteria.losses.handling_losses", "Losses at transportation / erection",
               [("construction", "As at the construction stage"),
                ("release", "Release losses with the stage's own self weight (Eriksson)")],
               default="construction", advanced=adv),
        num("criteria.losses.Kes", "Kes", "", default=1.0, advanced=adv),
        num("criteria.losses.Kcir", "Kcir", "", default=0.9, advanced=adv),
        num("criteria.losses.Kcr", "Kcr", "", default=2.0, advanced=adv),
        num("criteria.losses.Ksh", "Ksh", "", default=1.0, advanced=adv),
        {"type": "subhead", "text": "Long-term deflection multipliers (PCI)", "advanced": True},
        *[num("criteria.deflection." + k, lab, "", min=0, default=dflt, advanced=True) for k, lab, dflt in (
            ("erection_camber", "Erection: camber", 1.80), ("erection_sw", "Erection: self weight", 1.85),
            ("inplace_camber", "In place: camber (untopped)", 2.45),
            ("inplace_camber_topped", "In place: camber (topped)", 2.20),
            ("inplace_sw", "In place: self weight (untopped)", 2.70),
            ("inplace_sw_topped", "In place: self weight (topped)", 2.40),
            ("inplace_topping", "In place: topping", 2.30), ("inplace_dl", "In place: superimposed dead", 3.00))],
        {"type": "subhead", "text": "Load combinations"},
        table("criteria.service_combos", "Service combinations", COMBO_COLUMNS,
              {"label": "1.0D + 1.0L", "factors": {"D": 1, "L": 1}, "include": True},
              "Factors by load case. D applies to every dead case.", row_label="combination"),
        table("criteria.strength_combos", "Strength combinations", COMBO_COLUMNS,
              {"label": "1.2D + 1.6L", "factors": {"D": 1.2, "L": 1.6}, "include": True}, row_label="combination"),
    ], keywords=["criteria", "combination", "load case"])


# ---------------------------------------------------------------- check modules (dt_solver.checks) as form sections

DEFAULT_FROM = {"bearing": {"start.length_in": "bearing.length_in", "end.length_in": "bearing.length_in"}}
def points_section():
    return section("points", "Analysis locations",
                   "The results always include the supports, h/2 critical sections, strand transfer lengths, harp "
                   "points, point loads and midspan. Add your own points here (as Eriksson's user points): they "
                   "appear in the Strength and Service tables and are marked on the elevation.",
                   [table("analysis_points", "User analysis points",
                          [col("x_ft", "Distance from the left end", "ft", min=0, help="Measured from the member's left end."),
                           col("label", "Label", "", type="text", help="Optional name shown in the tables.")],
                          {"x_ft": None, "label": ""}, row_label="point"),
                    widget("points_quick", "Quick add",
                           "Adds points at common locations; edit or delete them above.")],
                   keywords=["location", "point", "station"])


SHORT_TITLES = {"dap": "Dapped ends", "bearing": "Bearing", "shortening": "Volume change"}
_PRETTY = [(r"\bphi\b", "φ"), (r"\bmu_e\b", "μe"), (r"\bmu\b", "μ"), (r"\bin2\b", "in²"), (r"\blambda\b", "λ"),
           (r"sqrt\(f'c\)", "√f'c")]


def pretty(s):
    for a, b in _PRETTY:
        s = re.sub(a, b, s or "")
    return s


def check_section(name, mod, overrides=None):
    """A dt_solver.checks module (FIELDS) as a form section. overrides: product-specific defaults
    {field key: value}. Units: '-' is dropped; strengths and moduli are shown in ksi as in the Materials step."""
    overrides = overrides or {}
    default_from = DEFAULT_FROM.get(name, {})
    fields = []
    group = None
    on = {"path": "extras." + name, "truthy": True}
    for f in getattr(mod, "FIELDS", []):
        g = f.get("group")
        if g and g != group:
            fields.append({"type": "subhead", "text": pretty(g), "show_if": on})
            group = g
        t = f.get("type", "number")
        unit = f.get("unit", "")
        fd = {"path": f"extras.{name}.{f['key']}", "label": pretty(f.get("label", f["key"])),
              "unit": "" if unit in ("-", "[-]") else unit, "type": {"float": "number"}.get(t, t),
              "help": pretty(f.get("help", "")), "show_if": f.get("show_if_abs") or on}
        for k in ("choices", "default", "min", "max", "advanced", "nullable", "blank", "default_from"):
            if k in f:
                fd[k] = f[k]
        if f["key"] in overrides:
            fd["default"] = overrides[f["key"]]
        if fd["type"] in ("number", "int") and fd.get("default", 0) is None:   # blank allowed (means the help's default)
            fd["nullable"] = True
            m = re.search(r"blank\s*=\s*([^.;]+)", fd["help"], re.I)
            fd.setdefault("blank", m.group(1).strip() if m else "default")
        if f["key"] in default_from:
            fd["default_from"] = default_from[f["key"]]
            fd["help"] = (fd["help"] + " " if fd["help"] else "") + "Starts from the member's bearing length."
        if fd["type"] == "choice" and fd.get("choices"):
            fd["choices"] = [list(c) if isinstance(c, (list, tuple)) else [c, str(c)] for c in fd["choices"]]
        if f.get("show_if"):   # relative to the check's own dict
            s = dict(f["show_if"])
            s["path"] = f"extras.{name}.{s['path']}"
            fd["show_if"] = s
        fields.append(fd)
    defaults = {}
    for f in fields:
        if f.get("path", "").startswith(f"extras.{name}.") and "default" in f:
            set_path(defaults, f["path"][len(f"extras.{name}."):], f["default"])
    title = getattr(mod, "TITLE", name)
    intro = getattr(mod, "INTRO", "") or (mod.__doc__ or "").strip().split("\n")[0]
    return section("x-" + name, SHORT_TITLES.get(name, title), pretty(f"{title}. {intro}" if title not in intro else intro),
                   [{"type": "check_toggle", "path": "extras." + name, "label": "Include this check",
                     "check": name, "defaults": defaults,
                     "default_from": {k: v for k, v in ((f["path"], f.get("default_from")) for f in fields
                                                         if f.get("default_from"))}}] + fields,
                   check=name, keywords=[name])


# ---------------------------------------------------------------- error message -> model path

ERROR_PATHS = [
    (r"^length", "length_ft"), (r"bearing", "bearing.start_in"),
    (r"concrete f'ci", "concrete.fci_psi"), (r"concrete f'c", "concrete.fc_psi"),
    (r"concrete unit weight", "concrete.unit_weight_pcf"), (r"concrete Eci", "concrete.Eci_psi"),
    (r"concrete Ec", "concrete.Ec_psi"), (r"lightweight", "concrete.lambda"),
    (r"strand fpu", "strands.fpu_psi"), (r"strand Eps", "strands.Eps_psi"),
    (r"topping f'c", "topping.fc_psi"), (r"topping width", "topping.width_in"),
    (r"^stems|^stem \d", "section.stems"), (r"section outline|section type", "section"),
    (r"no strands", "strands.list"), (r"^strand (\d+)", "strands.list"), (r"draping", "strands.list"),
    (r"^bar (\d+)", "mild.bars"), (r"bar size", "mild.bars"), (r"^line load (\d+)", "loads.lines"),
    (r"^point load (\d+)", "loads.points"),
    (r"^(stripping|transportation|erection)", None), (r"^criteria\.([\w.]+)", None),
    (r"strength load combinations|load case", "criteria.strength_combos"),
    (r"service load combinations", "criteria.service_combos"), (r"release limits", "criteria.transfer_tension"),
    (r"strand pull", "strands.pull"), (r"unknown load key", "loads.lines"), (r"mild key", "mild.bars"),
]


def path_for_message(msg):
    """Best guess of the model path (and table row) an input message refers to."""
    for pat, path in ERROR_PATHS:
        m = re.search(pat, msg)
        if not m:
            continue
        row = None
        if path is None:
            g = m.group(1)
            path = (g + ".left_in") if g in ("stripping", "transportation", "erection") else "criteria." + g
        elif m.groups() and m.group(1) and m.group(1).isdigit():
            row = int(m.group(1)) - 1
        return path, row
    return None, None


# ---------------------------------------------------------------- the product class

class Product:
    key = ""
    title = ""
    short = ""                 # one-line description for the launcher card
    kinds = ()                 # shape.kind values (and JSON section.type values) handled by this product
    sample = ""                # starting design in samples\
    primary = False            # one of the main products (shown first)
    icon = ""                  # SVG markup (viewBox 0 0 120 60) of a sketch of the section

    # ---- starting design and model helpers
    def template(self):
        """Starting JSON model (explicit form: every strand listed)."""
        from ..json_input import from_dict, to_dict
        with open(os.path.join(SAMPLES, self.sample), encoding="utf-8") as f:
            d = json.load(f)
        name = d.get("name")
        out = to_dict(from_dict(d))
        out["name"] = name or self.title
        return self.normalize(out)

    def normalize(self, model):
        """Bring a model (e.g. read from an .ebf) into the form this product's inputs edit; must not
        change the analysis. Default: unchanged."""
        return model

    def new(self, length_ft=None, name=None, fc_psi=None, fci_psi=None, overrides=None, **kw):
        """New design from the template. Products add their own keyword arguments; any model value can be
        set with overrides={"dotted.path": value}."""
        if kw:
            raise TypeError(f"{self.key}.new() got unexpected argument(s): {', '.join(sorted(kw))}")
        m = self.template()
        self._common(m, length_ft, name, fc_psi, fci_psi)
        return self._finish(m, overrides)

    def _common(self, m, length_ft=None, name=None, fc_psi=None, fci_psi=None):
        if length_ft is not None:
            old = m["length_ft"]
            m["length_ft"] = float(length_ft)
            _rescale_lengths(m, old, float(length_ft))
        if name is not None:
            m["name"] = name
        if fc_psi is not None:
            m["concrete"]["fc_psi"] = float(fc_psi)
        if fci_psi is not None:
            m["concrete"]["fci_psi"] = float(fci_psi)
        if name is None and length_ft is not None:
            m["name"] = f"{self.title} {float(length_ft):g} ft"

    def _finish(self, m, overrides):
        for p, v in (overrides or {}).items():
            set_path(m, p, v)
        return m

    # ---- form
    def section_form(self):
        raise NotImplementedError

    def form(self):
        """Ordered single-column form: list of sections."""
        secs = self.sections()
        paths = {f.get("path") for s in secs for f in s["fields"]}
        for fld, target in ((ROOF_AS_LIVE, "loads"), (UNSYMMETRIC, "criteria")):
            if fld["path"] not in paths:
                for s in secs:
                    if s["id"] == target:
                        s["fields"].append(dict(fld))
        extra = [check_section(n, mod, self.check_defaults(n)) for n, mod in self.check_modules()]
        # check modules go after the loads (before handling / criteria)
        i = next((k for k, s in enumerate(secs) if s["id"] == "handling"), len(secs))
        secs = secs[:i] + extra + secs[i:]
        if not any(s["id"] == "points" for s in secs):
            j = next((k for k, s in enumerate(secs) if s["id"] == "criteria"), len(secs))
            secs.insert(j, points_section())
        return secs

    def sections(self):
        return [member_section(), self.section_form(), topping_section(), materials_section(),
                strands_section("Strand positions in the section."), reinforcement_section(), self.loads_form(),
                handling_section(), criteria_section()]

    def loads_form(self):
        return section("loads", "Loads", "Self weight and topping are included automatically.",
                       [line_load_table(), point_load_table(), moment_table(),
                        boolean("pattern_live", "Pattern live load (span and overhangs, and each ledge, loaded separately)",
                                advanced=True)], keywords=["load"])

    # product-specific starting values of the check modules' inputs {module: {field key: value}}
    CHECK_DEFAULTS = {}

    def check_defaults(self, name):
        d = {"bearing": {"start.length_in": 6.0, "end.length_in": 6.0}}.get(name, {})
        d = dict(d)
        d.update(self.CHECK_DEFAULTS.get(name, {}))
        return d

    def check_modules(self):
        """dt_solver.checks modules whose APPLIES_TO includes this product's section kinds (None = all)."""
        from .. import checks
        out = []
        for name, mod in checks.modules():
            ap = getattr(mod, "APPLIES_TO", None)
            if ap is None or any(k in ap for k in self.kinds) or any(k.lower() in [a.lower() for a in ap]
                                                                     for k in self.kinds):
                out.append((name, mod))
        return out

    # ---- input sanity checks (beyond dt_solver.validate)
    def validate(self, model):
        """[{"path", "message", "level": error | warning | info, "row"}]"""
        return []

    # ---- results
    highlight_keys = ("flexure", "shear", "service", "camber", "live_deflection")

    def highlights(self, dt, solver, res):
        from .results import highlight
        return [h for h in (highlight(k, dt, solver, res) for k in self.highlight_keys) if h]

    def describe(self):
        return {"key": self.key, "title": self.title, "short": self.short, "kinds": list(self.kinds),
                "primary": self.primary, "icon": self.icon}

    def schema(self):
        d = self.describe()
        d["form"] = self.form()
        d["checks"] = [{"name": n, "title": getattr(m, "TITLE", n)} for n, m in self.check_modules()]
        d["highlights"] = list(self.highlight_keys)
        d["ledge"] = self.ledge_info()
        return d

    def ledge_info(self):
        """Ledges carrying eccentric loads: {"sides", "sign" {side: +1 | -1}, ...} or None."""
        return None


def _rescale_lengths(m, old, new):
    """Changing the length: full-length loads and bars follow the new length."""
    for ln in get_path(m, "loads.lines", []) or []:
        if abs((ln.get("end_ft") or old) - old) < 1e-6:
            ln["end_ft"] = new
    for b in (get_path(m, "mild.bars", []) or []) + (get_path(m, "mild.wires", []) or []):
        if abs((b.get("end_ft") or old) - old) < 1e-6:
            b["end_ft"] = new
    for s in get_path(m, "strands.list", []) or []:
        for k in ("drape_x1_ft", "drape_x2_ft"):
            if s.get(k) is not None:
                s[k] = s[k] * new / old


def strand_area(dia):
    return STRAND_SIZES.get(round(float(dia), 4), round(3.14159265 / 4 * float(dia) ** 2 * 0.78, 3))


def strands_from_rows(rows, xs_for_row, dia=0.5, pull=0.70, area=None):
    """[{"y_in", "debond_in" | "debond_start_in"/"debond_end_in", ...}] -> strand list, one strand per x."""
    a = area or strand_area(dia)
    out = []
    for r in rows:
        if isinstance(r, (int, float)):
            r = {"y_in": r}
        for x in xs_for_row(r):
            out.append({"x_in": round(x, 4), "y_in": r["y_in"], "area_in2": r.get("area_in2", a),
                        "diameter_in": r.get("diameter_in", dia), "pull": r.get("pull", pull),
                        "debond_start_in": r.get("debond_start_in", r.get("debond_in", 0.0)),
                        "debond_end_in": r.get("debond_end_in", r.get("debond_in", 0.0))})
    return out


def spread(x0, x1, n):
    return [x0] if n == 1 else [x0 + (x1 - x0) * i / (n - 1) for i in range(n)]


def deep(o):
    return copy.deepcopy(o)
