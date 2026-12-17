"""High-level, validated edits of an Eriksson Beam .ebf in engineering units (pure Python).

    from ebf_api import BeamFile
    b = BeamFile.open("DT 50ft 750.ebf")
    b.set_span_ft(60)
    b.set_uniform_load(loads_plf={"L": 500})
    b.add_strand_group(rows=1, diameter_in=0.5, bottom_in=8.0)
    b.add_debonding(strand_ids=[11, 12], length_ft=5)
    b.save("DT 60ft.ebf")

Units (stated in every parameter name):
  * along the member: ``*_ft`` or ``*_in`` (either may be given; inches are stored);
  * section dimensions, heights, offsets, eccentricities: ``*_in``;
  * stresses ``*_psi``, unit weight ``*_pcf``;
  * line loads ``plf`` (lb/ft, as stored), point loads ``kips``, point moments ``kip_ft``.
Load cases are named D (superimposed dead, composite), Dnc (dead, non-composite), L (live),
Lr (roof), E (seismic), W (wind pressure), Ws (wind suction); the Eriksson field names
(DeadComposite, DeadNonComposite, Live, Roof, Seismic, Pressure, Suction) work as well.

Datums follow Eriksson (see dt_solver/ebf_import.py ``_loc`` / ``_height``): lengths along the
member are measured from the start (Datum 0) or the end (Datum 1); heights from the bottom
(Datum 1) or the top (Datum 0); column positions from the left (Datum 0) or the right (Datum 1).

Every operation is also callable by name through :meth:`BeamFile.apply` and listed with its
parameters by :func:`schema` (what ``python -m ebf_api schema`` prints).
"""
import functools
import inspect
import math
import os
import re

from .document import EbfDocument, EbfError, format_path, parse_path, short_type

# ---------------------------------------------------------------- tables (from Eriksson's enums)

STRAND_SIZES = {  # nominal diameter -> (StrandDiameters enum, area in^2)
    0.375: (0, 0.085), 0.438: (1, 0.115), 0.4375: (1, 0.115), 0.5: (2, 0.153), 0.52: (3, 0.167),
    0.563: (4, 0.192), 0.5625: (4, 0.192), 0.6: (5, 0.217), 0.7: (6, 0.294)}
STRAND_DIAMETER_OF_ENUM = {0: 0.375, 1: 0.438, 2: 0.5, 3: 0.52, 4: 0.563, 5: 0.6, 6: 0.7}

BAR_SIZES = {  # "#n" -> (MildSizes enum, diameter in, area in^2)
    "#3": (0, 0.375, 0.11), "#4": (1, 0.5, 0.2), "#5": (2, 0.625, 0.31), "#6": (3, 0.75, 0.44),
    "#7": (4, 0.875, 0.6), "#8": (5, 1.0, 0.79), "#9": (6, 1.128, 1.0), "#10": (7, 1.27, 1.27),
    "#11": (8, 1.41, 1.56)}
BAR_OF_ENUM = {v[0]: k for k, v in BAR_SIZES.items()}

ANCHORAGES = {"straight": 0, "headed": 1, "hook90": 2, "hook180": 3, "mechanical": 4}
STIRRUP_SHAPES = {"closed": 0, "u_open_up": 1, "u_open_down": 2, "u_open_left": 3, "u_open_right": 4,
                  "vertical": 5, "horizontal": 6, "c_laps_top_bottom": 7, "c_laps_left_right": 8,
                  "spiral": 9, "diamond": 10, "closed_with_diamond": 11}
LOSS_METHODS = {"pci": 0, "time_dependent": 1, "manual": 2}
HANDLING_STAGES = {"stripping": "StrippingConfiguration", "transportation": "HandlingConfiguration",
                   "handling": "HandlingConfiguration", "erection": "ErectionConfiguration"}
PICK_POINTS = {2: 0, 3: 1, 4: 2}                                       # PickPointTypes
CURE_METHODS = {"moist": 0, "accelerated": 1}                          # CureMethods
SUPPORT_TYPES = {"pin": 0, "fixed": 1}                                 # BeamSupportTypes
TRANSFER_SUPPORT = {"simply_supported": 0, "stripping_locations": 1}   # TransferSupportTypes
TRANSFER_END_ZONE = {"transfer_length": 0, "double_transfer_length": 1}  # TransferEndZoneLengths
CONCRETE_TYPES = {"all_lightweight": 0, "sand_lightweight": 1, "normalweight": 2}  # ConcreteTypes
CONCRETE_LAMBDA = {0: 0.75, 1: 0.85, 2: 1.0}                           # ACI 318 Table 19.2.4.2
TRANSVERSE = "Reinforcement.TransverseReinforcement.TransverseEntity"

CASE_FIELDS = {
    "D": "DeadComposite", "SDL": "DeadComposite", "DeadComposite": "DeadComposite",
    "Dnc": "DeadNonComposite", "DeadNonComposite": "DeadNonComposite",
    "L": "Live", "Live": "Live", "Lr": "Roof", "R": "Roof", "Roof": "Roof",
    "E": "Seismic", "Seismic": "Seismic", "W": "Pressure", "Pressure": "Pressure",
    "Ws": "Suction", "Suction": "Suction", "Topping": "Topping"}
LOAD_FIELDS = ("DeadComposite", "DeadNonComposite", "Live", "Roof", "Seismic", "Pressure", "Suction", "Topping")
SHORT_CASE = {"DeadComposite": "D", "DeadNonComposite": "Dnc", "Live": "L", "Roof": "Lr", "Seismic": "E",
              "Pressure": "W", "Suction": "Ws", "Topping": "Topping"}
COMBO_FACTORS = ("D", "L", "Lr", "R", "W", "E", "T", "O", "H_Max", "H_Min")

SECTION_FIELDS = {
    "TBeamSection": {
        "flange_width_in": "FlangeWidth", "flange_thickness_in": "FlangeThickness", "stem_height_in": "StemHeight",
        "stem_top_width_in": "StemTopWidth", "stem_bottom_width_in": "StemBottomWidth",
        "stem_spacing_in": "StemSpacing", "stem_count": "StemQuantity", "center_stems": "CenterLegs",
        "first_stem_in": "FirstStemLocation"},
    "InvertedTSection": {
        "flange_width_in": "FlangeWidth", "flange_left_thickness_in": "FlangeLeftThickness",
        "flange_right_thickness_in": "FlangeRightThickness", "stem_height_in": "StemHeight",
        "stem_width_in": "StemWidth", "center_stem": "centerStem", "stem_location_in": "stemLocation",
        "ledge_draft_in": "LedgeDraft"},
    "SpandrelSection": {
        "stem_height_in": "StemHeight", "stem_thickness_in": "StemThickness", "flange_width_in": "FlangeWidth",
        "flange_thickness_in": "FlangeThickness", "flange_draft_in": "FlangeDraft", "stem_side": "StemSide"},
    "HollowCoreSection": {
        "slab_width_in": "SlabWidth", "slab_thickness_in": "SlabThickness", "core_count": "CoreQuantity",
        "core_width_in": "CoreWidth", "core_height_in": "CoreHeight", "core_depth_in": "CoreDepth",
        "first_core_from_left_in": "FirstCoreFromLeft", "last_core_from_right_in": "LastCoreFromRight",
        "core_shape": "CoreShape"},
    "StadiumRiserSection": {
        "rises": "NumberOfRises", "rise_height_in": "RiseHeight", "top_rise_height_in": "TopRiseHeight",
        "deck_length_in": "DeckLength", "deck_thickness_in": "DeckThickness", "deck_slope": "DeckSlope",
        "leg_width_in": "LegWidth", "leg_slope": "LegSlope", "leg_extension_in": "LegExtension"},
}
ENUM_WORDS = {"stem_side": {"left": 0, "right": 1}, "core_shape": {"ellipse": 0, "rectangle": 1}}

LEDGE_FIELDS = {
    "perform_analysis": "PerformAnalysis", "cover_in": "Cover", "closed_ties": "ClosedTiesUsedForLedgeReinforcement",
    "ecc_left_in": "EccLeft", "ecc_right_in": "EccRight", "end_distribution_width_in": "EndDistributionWidth",
    "mid_distribution_width_in": "MidDistributionWidth", "load_bearing_width_in": "LoadBearingWidth",
    "loads_closely_spaced": "LoadsCloselySpacedOrUniform", "load_spacing_in": "LoadSpacing",
    "nu_vu_ratio": "NuVuRatio", "vu_left_kips": "VuLeft", "vu_right_kips": "VuRight"}

PROJECT_FIELDS = {
    "design_number": "DesignNumber", "job_number": "JobNumber", "project": "Project", "description": "Description",
    "designer": "Designer", "checker": "Checker", "client": "Client", "location": "Location", "task": "Task",
    "concrete_mix": "ConcreteMix", "strip_with": "StripWith", "erect_with": "ErectWith", "revision": "Revision"}


# ---------------------------------------------------------------- operation registry

OPS = {}


def op(description, **param_help):
    """Register a BeamFile method as a high-level operation (for apply() and schema()). Every
    operation is transactional: if it raises, the document is left exactly as it was."""
    def deco(fn):
        @functools.wraps(fn)
        def run(self, *args, **kwargs):
            with self.doc.transaction():
                return fn(self, *args, **kwargs)
        run._op = {"description": description, "params": param_help}
        OPS[fn.__name__] = run
        return run
    return deco


def schema():
    """The high-level operations with their parameters, as plain JSON-able data."""
    out = []
    for name, fn in OPS.items():
        sig = inspect.signature(fn)
        params = []
        for pname, p in list(sig.parameters.items())[1:]:
            t = p.annotation
            entry = {"name": pname,
                     "type": getattr(t, "__name__", str(t)) if t is not inspect.Parameter.empty else "any",
                     "required": p.default is inspect.Parameter.empty}
            if p.default is not inspect.Parameter.empty:
                entry["default"] = p.default
            if pname in fn._op["params"]:
                entry["help"] = fn._op["params"][pname]
            params.append(entry)
        out.append({"op": name, "description": fn._op["description"], "params": params})
    return {
        "operations": out,
        "low_level": [
            {"op": "set", "params": ["path", "value"], "description": "set one scalar (or a list of scalars) at a path"},
            {"op": "add", "params": ["path", "value (optional dict of relative path -> value)", "index (optional)"],
             "description": "append a new item to the list at path (from the bundled template Eriksson wrote for "
                            "that list, else a clone of the list's last item); loads, load factors and strand ids "
                            "start at 0 / empty, a combination starts included; then the given fields are set"},
            {"op": "remove", "params": ["path"], "description": "remove the list item at path, e.g. Reinforcement.Rebar[1]"},
            {"op": "clear", "params": ["path"], "description": "remove every item of the list at path"},
        ],
        "transactions": "every op is all-or-nothing; apply() is all-or-nothing for the whole list",
        "units": "along member *_ft or *_in; section/heights *_in; *_psi; *_pcf; line loads plf; point loads kips; "
                 "moments kip_ft",
        "load_cases": {"D": "DeadComposite (superimposed dead)", "Dnc": "DeadNonComposite", "L": "Live",
                       "Lr": "Roof", "E": "Seismic", "W": "Pressure (wind, downward)",
                       "Ws": "Suction (wind; Eriksson applies it with the sign entered, positive downward like "
                             "pressure: enter uplift as a negative number)",
                       "Topping": "Topping"},
        "load_case_alternates": {k: v for k, v in CASE_FIELDS.items() if k != v},
        "enums": {
            "bar_sizes": list(BAR_SIZES), "strand_diameters_in": sorted({0.375, 0.438, 0.5, 0.52, 0.563, 0.6, 0.7}),
            "wire_sizes": "D or W followed by the area in 0.01 in^2 (D1 .. D50, W1.4 .. W31); D = deformed",
            "anchorages": list(ANCHORAGES), "stirrup_shapes": list(STIRRUP_SHAPES), "loss_methods": list(LOSS_METHODS),
            "handling_stages": list(HANDLING_STAGES), "pick_points": list(PICK_POINTS), "cure": list(CURE_METHODS),
            "support": list(SUPPORT_TYPES), "transfer_support": list(TRANSFER_SUPPORT), "concrete_types": list(CONCRETE_TYPES),
            "topping_alignment": ["left", "center", "right"], "mesh_orientation": ["horizontal", "vertical"],
            "dap_end": ["start", "end", "both"], "combination_kind": ["service", "strength"],
            "combination_factors": list(COMBO_FACTORS), "datums": {"along member": "start / end",
                                                                    "height": "bottom / top",
                                                                    "width": "left / right"},
            **{k: list(v) for k, v in ENUM_WORDS.items()}},
        "section_dimensions": {k: list(v) for k, v in SECTION_FIELDS.items()},
        "labels": "line loads get a unique ID L<n> unless label is given; point loads take an optional label",
    }


# ---------------------------------------------------------------- helpers

def _length(ft, inch, name, required=False, default=None):
    if ft is not None and inch is not None:
        raise EbfError(f"give {name}_ft or {name}_in, not both")
    if ft is not None:
        return _finite(ft, name + "_ft") * 12.0
    if inch is not None:
        return _finite(inch, name + "_in")
    if required:
        raise EbfError(f"{name}_ft or {name}_in is required")
    return default


def _finite(v, name):
    if isinstance(v, bool) or not isinstance(v, (int, float)) or not math.isfinite(float(v)):
        raise EbfError(f"{name} must be a number, got {v!r}")
    return float(v)


def _positive(v, name, allow_zero=False):
    v = _finite(v, name)
    if v < 0 or (v == 0 and not allow_zero):
        raise EbfError(f"{name} must be {'>= 0' if allow_zero else '> 0'}, got {v}")
    return v


def _count(v, name, minimum=1):
    if isinstance(v, bool) or not isinstance(v, (int, float)) or float(v) != int(v) or int(v) < minimum:
        raise EbfError(f"{name} must be a whole number >= {minimum}, got {v!r}")
    return int(v)


def _range(v, name, lo, hi):
    v = _finite(v, name)
    if not lo <= v <= hi:
        raise EbfError(f"{name} must be between {lo} and {hi}, got {v}")
    return v


def _bar(size):
    key = str(size).strip().upper().replace("NO.", "#").replace(" ", "")
    if not key.startswith("#"):
        key = "#" + key
    if key not in BAR_SIZES:
        raise EbfError(f"bar size {size!r} not one of {', '.join(BAR_SIZES)}")
    return key, BAR_SIZES[key]


def _strand(diameter_in):
    d = _finite(diameter_in, "diameter_in")
    for k, v in STRAND_SIZES.items():
        if abs(k - d) < 1e-3:
            return STRAND_DIAMETER_OF_ENUM[v[0]], v[0], v[1]
    raise EbfError(f"strand diameter {diameter_in} not one of 0.375, 0.438, 0.5, 0.52, 0.563, 0.6, 0.7 in")


def _wire(size):
    m = re.fullmatch(r"([DW])\s*(\d+(?:\.\d+)?)", str(size).strip().upper())
    if not m:
        raise EbfError(f"wire size {size!r} should look like D4 or W2.9")
    area = float(m.group(2)) / 100.0
    if not 0.01 <= area <= 0.5:
        raise EbfError(f"wire size {size!r} out of range")
    return area, math.sqrt(4 * area / math.pi), 1 if m.group(1) == "D" else 0


def _ec(fc, wc):
    """ACI 318 Ec = 33 wc^1.5 sqrt(f'c), rounded to 10 psi as Eriksson stores it."""
    return float(round(33.0 * wc ** 1.5 * math.sqrt(fc), -1))


def _cases(loads, scale, name):
    out = {}
    for k, v in (loads or {}).items():
        if k not in CASE_FIELDS:
            raise EbfError(f"{name}: unknown load case {k!r} (use {', '.join(sorted(set(SHORT_CASE.values())))})")
        out[CASE_FIELDS[k]] = out.get(CASE_FIELDS[k], 0.0) + _finite(v, f"{name}[{k}]") * scale
    return out


# ---------------------------------------------------------------- the file

class BeamFile:
    """Typed, validated edits over an :class:`EbfDocument`. ``self.doc`` is the raw document."""

    def __init__(self, doc):
        self.doc = doc
        t = short_type(doc.type_of("ConcreteExtents.TypicalSection") or "")
        if not t:
            raise EbfError("not an Eriksson Beam project (no ConcreteExtents.TypicalSection)")

    @classmethod
    def open(cls, path):
        return cls(EbfDocument.open(path))

    @classmethod
    def from_bytes(cls, data):
        return cls(EbfDocument.from_bytes(data))

    def save(self, path=None, stamp_filename=False):
        """Write the file. stamp_filename=True also sets the project's FileName to the new path
        (as Eriksson's own Save does); off by default so an untouched file saves unchanged."""
        if stamp_filename and (path or self.doc.path):
            self.doc.set("FileName", os.path.abspath(path or self.doc.path))
        return self.doc.save(path)

    def to_bytes(self):
        return self.doc.to_bytes()

    # ---- small accessors
    def _g(self, path, default=Ellipsis):
        return self.doc.get(path, default)

    def _s(self, path, value):
        self.doc.set(path, value)

    @property
    def section_class(self):
        return short_type(self.doc.type_of("ConcreteExtents.TypicalSection"))

    @property
    def section_type(self):
        t, ts = self.section_class, "ConcreteExtents.TypicalSection"
        if t == "TBeamSection":
            n = int(self._g(ts + ".StemQuantity"))
            return {1: "single tee", 2: "double tee"}.get(n, "multi-stem tee")
        if t == "InvertedTSection":
            return "inverted tee" if self._g(ts + ".centerStem", self._g(ts + ".CenterStem", True)) else "L beam"
        return {"SpandrelSection": "spandrel", "HollowCoreSection": "hollow core",
                "StadiumRiserSection": "stadium riser"}.get(t, t)

    @property
    def length_in(self):
        return float(self._g("ConcreteExtents.Length"))

    def _sec_key(self, field):
        """Eriksson field name as stored in this file (older hollow-core files use _camelCase)."""
        ts = self.doc.node("ConcreteExtents.TypicalSection")
        if field in ts:
            return field
        alt = "_" + field[0].lower() + field[1:]
        for k in (alt, alt.lower(), field[0].lower() + field[1:]):
            if k in ts:
                return k
        raise EbfError(f"section field {field} not in this file's {self.section_class}")

    def _sec(self, field, default=Ellipsis):
        try:
            return self._g("ConcreteExtents.TypicalSection." + self._sec_key(field))
        except EbfError:
            if default is not Ellipsis:
                return default
            raise

    def section_height_in(self):
        t = self.section_class
        if t == "TBeamSection":
            return self._sec("FlangeThickness") + self._sec("StemHeight")
        if t == "InvertedTSection":
            # Eriksson measures StemHeight from the top of the thinner ledge (also an L beam's right ledge, which
            # has no width), the deeper ledge standing up beside the stem (dt_solver README item 31)
            return self._sec("StemHeight") + min(self._sec("FlangeLeftThickness"), self._sec("FlangeRightThickness"))
        if t == "SpandrelSection":
            return self._sec("StemHeight") + self._sec("FlangeThickness")
        if t == "HollowCoreSection":
            return self._sec("SlabThickness")
        if t == "StadiumRiserSection":
            n = int(self._sec("NumberOfRises"))
            return (self._sec("LegExtension") + (n - 1) * (self._sec("RiseHeight") + self._sec("DeckThickness"))
                    + self._sec("DeckThickness") + self._sec("TopRiseHeight"))
        return self._g("ConcreteExtents.TypicalSection.SectionProperties.BoundingBox.Height", None)

    def section_width_in(self):
        t = self.section_class
        if t == "InvertedTSection":
            # the flange, or wider where the stem stands out beyond it: Eriksson centres the stem at W / 2 +
            # StemEccentricity (re-derived on opening when an L beam's is 0; dt_solver README item 31) - as
            # dt_solver's shape_from
            from dt_solver.ebf_import import stem_eccentricity
            W, bw = self._sec("FlangeWidth"), self._sec("StemWidth")
            e = stem_eccentricity(self._g("ConcreteExtents.TypicalSection"))[0]
            return max(W, W / 2.0 + e + bw / 2.0) - min(0.0, W / 2.0 + e - bw / 2.0)
        if t == "TBeamSection":
            return self._sec("FlangeWidth")
        if t == "SpandrelSection":
            return self._sec("StemThickness") + self._sec("FlangeWidth")
        if t == "HollowCoreSection":
            return self._sec("SlabWidth")
        if t == "StadiumRiserSection":
            return int(self._sec("NumberOfRises")) * self._sec("DeckLength") + self._sec("LegWidth")
        return self._g("ConcreteExtents.TypicalSection.SectionProperties.BoundingBox.Width", None)

    # ================================================================ geometry

    @op("Set the member length (span between member ends) in feet. Bearings, lifts, dap and debonding stay "
        "measured from their ends. scale=false (default): items measured from the start keep their position "
        "(check() then reports anything past the new end). scale=true: loads, drape points, stirrup zones and "
        "rebar start / end positions measured along the member are stretched in proportion.",
        value="new length, ft", scale="stretch along-member positions in proportion (default false)")
    def set_span_ft(self, value: float, scale: bool = False):
        self.set_length_in(_positive(value, "span_ft") * 12.0, scale=scale)

    @op("Set the member length in inches (scale as set_span_ft).", value="new length, in")
    def set_length_in(self, value: float, scale: bool = False):
        v = _positive(value, "length_in")
        if not 60.0 <= v <= 2400.0:
            raise EbfError(f"length {v} in is outside 5 ft .. 200 ft")
        if not isinstance(scale, bool):
            raise EbfError("scale must be true/false")
        old = self.length_in
        self._s("ConcreteExtents.Length", v)
        if scale and old > 0:
            self._scale_positions(v / old)

    def _scale_positions(self, r):
        def loc(p):
            if self.doc.exists(p + ".Location") and self._g(p + ".Datum", 0) in (0, 1):
                self._s(p + ".Location", float(self._g(p + ".Location")) * r)
        for p in self._paths("StructuralModel.ConcentratedLoads") + self._paths("StructuralModel.PointMoments"):
            loc(p)
        for p in self._paths("StructuralModel.DistributedLoads"):
            loc(p + ".StartLoad")
            loc(p + ".EndLoad")
        for p in self._paths("Reinforcement.Draping"):
            loc(p + ".FirstLocation")
            if self._g(p + ".DrapePoints") > 1:
                loc(p + ".SecondLocation")
        for p in self._paths("Reinforcement.Rebar"):
            loc(p + ".StartPosition")
            loc(p + ".EndPosition")
        for p in self._paths(TRANSVERSE):
            loc(p + ".StartLocation")
            sp = float(self._g(p + ".Spacing"))
            q = int(math.floor(float(self._g(p + ".ZoneLength")) * r / sp + 1e-9)) + 1 if sp > 0 else 1
            self._s(p + ".Quantity", q)
            self._s(p + ".ZoneLength", (q - 1) * sp)

    def _paths(self, lst):
        return [f"{lst}[{i}]" for i in range(self.doc.list_len(lst))]

    @op("Change cross-section dimensions of the file's section type (only the dimensions given change). "
        "See schema['section_dimensions'] for the names per type. Kept consistent the way Eriksson does: tees "
        "with centred stems get the first stem recomputed and MultipleLegs follows the stem count; inverted tees "
        "/ L beams get StemEccentricity from the flange width, stem width and stem_location_in (L beams: stem "
        "from the right edge; center_stem=true makes an inverted tee); a constant-width topping that matched the "
        "old flange width follows it; flange mesh of a tee stays the same distance below the top and stem mesh "
        "moves with its stem; the stored end sections are synced. Returns check() warnings about steel now "
        "outside the concrete or above the precast (in the topping).",
        dims="dimension name -> value, e.g. {'stem_height_in': 26, 'flange_width_in': 120}")
    def set_section(self, dims: dict):
        t = self.section_class
        fields = SECTION_FIELDS.get(t)
        if fields is None:
            raise EbfError(f"section type {t} has no editable dimensions in this API")
        if not isinstance(dims, dict) or not dims:
            raise EbfError("dims must be a non-empty object of dimension name -> value")
        unknown = [k for k in dims if k not in fields]
        if unknown:
            hint = " (stem_eccentricity_in is derived; set stem_location_in / center_stem)" \
                if "stem_eccentricity_in" in unknown else ""
            raise EbfError(f"{t}: unknown dimension(s) {unknown}; valid: {list(fields)}{hint}")
        base = "ConcreteExtents.TypicalSection."
        new = {}
        for k, v in dims.items():          # validate every value before writing any
            if k in ENUM_WORDS:
                v = ENUM_WORDS[k].get(str(v).lower(), v)
                if isinstance(v, bool) or v not in ENUM_WORDS[k].values():
                    raise EbfError(f"{k} must be one of {list(ENUM_WORDS[k])}")
            elif k in ("stem_count", "core_count", "rises"):
                v = _count(v, k)
            elif k in ("center_stems", "center_stem"):
                if not isinstance(v, bool):
                    raise EbfError(f"{k} must be true/false")
            elif k in ("deck_slope", "leg_slope", "ledge_draft_in", "flange_draft_in"):
                v = _finite(v, k)
            elif k in ("stem_location_in", "first_stem_in"):
                v = _positive(v, k, allow_zero=True)
            else:
                v = _positive(v, k, allow_zero=k in ("core_depth_in",))
            new[self._sec_key(fields[k])] = v
        old_H, old_W = self.section_height_in(), self.section_width_in()
        old_stems = self._stem_centres()
        old_tf = self._sec("FlangeThickness", 0.0) if t == "TBeamSection" else 0.0
        for key, v in new.items():
            self._s(base + key, v)
        self._check_section()
        H, W = self.section_height_in(), self.section_width_in()
        # constant-width topping that matched the flange (Eriksson's default) follows it
        tp = "ConcreteExtents.Topping."
        if self._g(tp + "CalculateWidthMethod", 1) == 1 and old_W and W and abs(W - old_W) > 1e-9:
            tw = float(self._g(tp + "Width", 0.0) or 0.0)
            if -1e-6 <= tw - old_W <= 1.0 + 1e-6:          # equal, or flange + joint (143.5 -> 144)
                self._s(tp + "Width", tw + (W - old_W))
        if self._g(tp + "IsIncluded", False) and self._g(tp + "CalculateWidthMethod", 1) == 0:
            self._s(tp + "Width", self._calculated_topping_width())
        # mesh that belongs to the flange / a stem of a tee
        if t == "TBeamSection":
            new_stems = self._stem_centres()
            for p in self._paths("Reinforcement.Mesh"):
                m = self._g(p)
                if m["Orientation"] == 1 and m["Elevation"] >= old_H - old_tf - 1e-6 and abs(H - old_H) > 1e-9:
                    self._s(p + ".Elevation", H - (old_H - m["Elevation"]))
                elif m["Orientation"] == 0:
                    for k, x in enumerate(old_stems):
                        if abs(m["Elevation"] - x) < 1e-6:
                            # stem k -> new stem k; the last stem stays the last stem
                            j = len(new_stems) - 1 if k == len(old_stems) - 1 else min(k, len(new_stems) - 1)
                            self._s(p + ".Elevation", new_stems[j])
                            break
        self._sync_end_sections()
        return [w for w in self.check() if "outside the concrete" in w or "outside the section" in w
                or "above the precast" in w]

    def _stem_centres(self):
        if self.section_class != "TBeamSection":
            return []
        n, s, x0 = int(self._sec("StemQuantity")), self._sec("StemSpacing"), self._sec("FirstStemLocation")
        return [x0 + k * s for k in range(n)]

    def _calculated_topping_width(self):
        """Eriksson's calculated (CalculateWidthMethod 0) topping width, which it recomputes on analysis
        whatever Width holds: the top width of the precast (stem / wall / flange / slab) plus
        min(16 t, MinimumBayWidth, L/6) when centred, min(6 t, bay/2, L/12) when aligned left / right or
        offset (probed; dt_solver README item 25)."""
        from dt_solver.ebf_import import shape_from, topping_from
        tp = dict(self._g("ConcreteExtents.Topping"))
        tp["CalculateWidthMethod"] = 0
        shape = shape_from(self._g("ConcreteExtents.TypicalSection"))
        return topping_from(tp, shape, float(self._g("ConcreteExtents.Length")), []).width

    def _sync_end_sections(self):
        """ConcreteExtents.Sections[*].iEnd / jEnd are copies of the typical section; keep their
        dimensions equal to it (Eriksson rebuilds them from the typical section when it opens a file)."""
        ts = self.doc.node("ConcreteExtents.TypicalSection")
        for p in self._paths("ConcreteExtents.Sections"):
            for end in ("iEnd", "jEnd"):
                if not self.doc.exists(f"{p}.{end}"):
                    continue
                e = self.doc.node(f"{p}.{end}")
                if e is ts or not isinstance(e, dict) or e.get("$type") != ts.get("$type"):
                    continue
                for k, v in ts.items():
                    if k.startswith("$") or isinstance(v, (dict, list)) or k not in e or isinstance(e[k], (dict, list)):
                        continue
                    if e[k] != v:
                        self.doc.set(f"{p}.{end}.{k}", v)

    def _check_section(self):
        t = self.section_class
        base = "ConcreteExtents.TypicalSection."
        if t == "TBeamSection":
            n, w, s = int(self._sec("StemQuantity")), self._sec("FlangeWidth"), self._sec("StemSpacing")
            if self._sec("CenterLegs"):
                self._s(base + "FirstStemLocation", (w - (n - 1) * s) / 2.0 if n > 1 else w / 2.0)
            if self.doc.exists(base + "MultipleLegs"):
                self._s(base + "MultipleLegs", n > 1)
            x0 = self._sec("FirstStemLocation")
            half = max(self._sec("StemTopWidth"), self._sec("StemBottomWidth")) / 2.0
            if x0 - half < -1e-6 or x0 + (n - 1) * s + half > w + 1e-6:
                raise EbfError(f"stems do not fit in the {w} in flange (first stem {x0}, spacing {s}, {n} stems)")
        elif t == "HollowCoreSection":
            th, n = self._sec("SlabThickness"), int(self._sec("CoreQuantity"))
            if self._sec("CoreDepth") + self._sec("CoreHeight") >= th:
                raise EbfError("cores do not fit in the slab thickness")
            room = self._sec("SlabWidth") - self._sec("FirstCoreFromLeft") - self._sec("LastCoreFromRight")
            if room < -1e-6 or (n > 1 and room / (n - 1) < self._sec("CoreWidth")):
                raise EbfError("cores overlap or do not fit across the slab width")
        elif t == "InvertedTSection":
            fw, sw = self._sec("FlangeWidth"), self._sec("StemWidth")
            if sw > fw:
                raise EbfError("stem wider than the flange")
            centred = bool(self._sec("centerStem", True))
            if not centred:
                loc = self._sec("stemLocation", 0.0)
                if loc > fw - sw + 1e-6:
                    raise EbfError(f"stem_location_in {loc} puts the {sw} in stem outside the {fw} in flange")
            # StemEccentricity = offset of the stem centre from the flange centre (sample L beam:
            # flange 32, stem 24, stemLocation 0 -> 4.0); 0 for a centred stem. Eriksson places the stem by it
            # alone, and re-derives an L beam's 0 as (W - bw) / 2 + stemLocation when it opens the file
            # (dt_solver README item 31): a mid-flange stem location cannot be saved as an L beam
            ecc = 0.0 if centred else (fw - sw) / 2.0 - self._sec("stemLocation", 0.0)
            if not centred and ecc == 0.0 and self._sec("stemLocation", 0.0):
                raise EbfError(f"stem_location_in {self._sec('stemLocation', 0.0):g} centres the {sw:g} in stem on the "
                               f"{fw:g} in flange: Eriksson Beam would re-derive its StemEccentricity 0 as "
                               f"{(fw - sw) / 2.0 + self._sec('stemLocation', 0.0):g} in when it opens the file; "
                               "set center_stem true for a centred stem")
            try:
                self._s(base + self._sec_key("StemEccentricity"), ecc)
            except EbfError:
                pass

    # ================================================================ concrete

    @op("Set precast concrete strengths and unit weight. Ec / Eci are recomputed (ACI 33 wc^1.5 sqrt f'c, "
        "rounded to 10 psi as Eriksson stores it: 5000 psi / 150 pcf -> 4286830) unless given or "
        "recompute_modulus is false. concrete_type sets the lightweight factor lambda Eriksson uses "
        "(all_lightweight 0.75, sand_lightweight 0.85, normalweight 1.0); lambda_value overrides it "
        "(Eriksson's 'user defined' lambda).",
        fc_psi="28-day f'c", fci_psi="release f'ci", unit_weight_pcf="wc", ec_psi="Ec override",
        eci_psi="Eci override", recompute_modulus="recompute Ec/Eci from f'c and wc",
        concrete_type="all_lightweight / sand_lightweight / normalweight",
        lambda_value="user-defined lambda 0.75 .. 1.0 (omit to use the calculated one)")
    def set_concrete(self, fc_psi: float = None, fci_psi: float = None, unit_weight_pcf: float = None,
                     ec_psi: float = None, eci_psi: float = None, recompute_modulus: bool = True,
                     concrete_type: str = None, lambda_value: float = None):
        p = "DesignCriteria.Concrete.Precast."
        fc = _range(fc_psi, "fc_psi", 2500, 20000) if fc_psi is not None else self._g(p + "Fc")
        fci = _range(fci_psi, "fci_psi", 1500, 20000) if fci_psi is not None else self._g(p + "Fci")
        wc = _range(unit_weight_pcf, "unit_weight_pcf", 90, 160) if unit_weight_pcf is not None else self._g(p + "Wc")
        if fci > fc:
            raise EbfError(f"f'ci {fci} psi exceeds f'c {fc} psi")
        ct = None
        if concrete_type is not None:
            ct = CONCRETE_TYPES.get(str(concrete_type).lower())
            if ct is None:
                raise EbfError(f"concrete_type must be one of {list(CONCRETE_TYPES)}")
        lam = _range(lambda_value, "lambda_value", 0.75, 1.0) if lambda_value is not None else None
        if ct is not None:
            self._s(p + "ConcreteType", ct)
            self._s(p + "CalculatedLambda", CONCRETE_LAMBDA[ct])
        if lam is not None:
            self._s(p + "LambdaCalculationMethod", 1)
            self._s(p + "UserDefinedLambda", lam)
        elif ct is not None:
            self._s(p + "LambdaCalculationMethod", 0)
        self._s(p + "Fc", fc)
        self._s(p + "Fci", fci)
        self._s(p + "Wc", wc)
        if ec_psi is not None:
            self._s(p + "Ec", _range(ec_psi, "ec_psi", 1e6, 1e7))
        elif recompute_modulus and (fc_psi is not None or unit_weight_pcf is not None):
            self._s(p + "Ec", _ec(fc, wc))
        if eci_psi is not None:
            self._s(p + "Eci", _range(eci_psi, "eci_psi", 1e6, 1e7))
        elif recompute_modulus and (fci_psi is not None or unit_weight_pcf is not None):
            self._s(p + "Eci", _ec(fci, wc))

    @op("Add or change a cast-in-place composite topping (constant thickness).",
        thickness_in="topping thickness",
        width_in="topping width, user defined (default: keep; with Eriksson's calculated width the stored width is "
                 "recomputed: top width + min(16t, bay, L/6) centred, min(6t, bay/2, L/12) left / right)",
        fc_psi="topping f'c", unit_weight_pcf="topping wc", haunch_thickness_in="haunch thickness",
        haunch_width_in="haunch width (Eriksson uses the stem / wall width whatever is stored; no haunch on tees "
                        "and hollow core)",
        alignment="left / center / right (left / right: slab edge flush with the stem face)",
        add_weight="add the topping weight to the dead load")
    def set_topping(self, thickness_in: float, width_in: float = None, fc_psi: float = None,
                    unit_weight_pcf: float = None, haunch_thickness_in: float = None, haunch_width_in: float = None,
                    alignment: str = None, add_weight: bool = True):
        t = "ConcreteExtents.Topping."
        th = _range(thickness_in, "thickness_in", 0.5, 12)
        for k in ("StartThickness", "MidThickness", "EndThickness"):
            self._s(t + k, th)
        self._s(t + "ToppingType", 1)
        self._s(t + "IsIncluded", True)
        if haunch_thickness_in is not None:
            self._s(t + "HaunchThickness", _positive(haunch_thickness_in, "haunch_thickness_in", True))
        if haunch_width_in is not None:
            self._s(t + "HaunchWidth", _positive(haunch_width_in, "haunch_width_in", True))
        if alignment is not None:
            al = {"left": 0, "center": 1, "centre": 1, "right": 2}.get(str(alignment).lower())
            if al is None:
                raise EbfError("alignment must be left, center or right")
            self._s(t + "ToppingAlignment", al)
        if width_in is not None:
            self._s(t + "Width", _positive(width_in, "width_in"))
            self._s(t + "CalculateWidthMethod", 1)
        elif self._g(t + "CalculateWidthMethod", 1) == 0:
            self._s(t + "Width", self._calculated_topping_width())   # Eriksson's calculated width
        elif not self._g(t + "Width"):
            self._s(t + "Width", float(self.section_width_in() or 0.0))
            self._s(t + "CalculateWidthMethod", 1)
        c = "DesignCriteria.Concrete.Topping."
        if fc_psi is not None or unit_weight_pcf is not None:
            fc = _range(fc_psi, "fc_psi", 2500, 12000) if fc_psi is not None else self._g(c + "Fc")
            wc = _range(unit_weight_pcf, "unit_weight_pcf", 90, 160) if unit_weight_pcf is not None else self._g(c + "Wc")
            self._s(c + "Fc", fc)
            self._s(c + "Wc", wc)
            self._s(c + "Ec", _ec(fc, wc))
        self._s("StructuralModel.AutoAddToppingWeight", bool(add_weight))

    @op("Remove the topping (as Eriksson saves an untopped member).")
    def remove_topping(self):
        t = "ConcreteExtents.Topping."
        for k in ("StartThickness", "MidThickness", "EndThickness"):
            self._s(t + k, 0.0)
        self._s(t + "IsIncluded", False)
        self._s("StructuralModel.AutoAddToppingWeight", False)

    # ================================================================ strands

    def _groups(self):
        return self.doc.items_of(self.doc.node("Reinforcement.StrandGroups"))

    def strand_counts(self):
        """Strands per group in Eriksson's numbering (a double-tee group counts both stems)."""
        out = []
        for g in self._groups():
            g = self.doc.deref(g)
            n = int(g["RowQuantity"]) * int(g.get("ColumnQuantity", 1))
            out.append(n * (2 if short_type(g.get("$type")) == "DoubleTStrand" else 1))
        return out

    def strand_count(self):
        return sum(self.strand_counts())

    def strand_ranges(self):
        """(first id, last id) of each group, numbered in order through the groups. Eriksson itself numbers
        a group's strands from the first number of its ID text ("21-30" -> 21, 22, ...; probed), so every
        edit here rewrites the groups' ID texts to these ranges (`check()` warns when a file's are stale)."""
        out, s = [], 1
        for n in self.strand_counts():
            out.append((s, s + n - 1))
            s += n
        return out

    def _renumber_group_ids(self):
        """Write the computed id ranges into every group's ID text ("a-b" texts and blank ones), so that
        Eriksson's numbering (from the text) and this API's agree after groups change."""
        for i, (a, b) in enumerate(self.strand_ranges()):
            p = f"Reinforcement.StrandGroups[{i}].ID"
            cur = self._g(p, None)
            if cur is None or (cur and not re.fullmatch(r"\s*\d+\s*-\s*\d+\s*", str(cur))):
                continue
            if cur != f"{a}-{b}":
                self._s(p, f"{a}-{b}")

    def _stale_group_ids(self):
        """Groups whose ID text does not start at the computed first id (Eriksson numbers from the text)."""
        out = []
        for i, (a, b) in enumerate(self.strand_ranges()):
            cur = self._g(f"Reinforcement.StrandGroups[{i}].ID", None)
            m = re.fullmatch(r"\s*(\d+)\s*-\s*\d+\s*", str(cur)) if cur is not None else None
            if cur is not None and (m is None or int(m.group(1)) != a):
                out.append(f"strand group {i}: ID text {cur!r} but its strands are {a}-{b} in order; Eriksson numbers "
                           "them from the text (" + ("no numbers: debonding / draping cannot reach them" if m is None
                                                     else f"{m.group(1)}, {int(m.group(1)) + 1}, ...") + ")")
        return out

    def strands(self):
        """Every strand: id, x / y (in; x from the left edge of the section, y from the bottom),
        group index, diameter, whether debonded (start / end lengths) and draped. Positions follow
        Eriksson's layout as dt_solver models it; x / y are None if the section cannot be laid out."""
        counts = self.strand_counts()
        groups = self._g("Reinforcement.StrandGroups")
        pos = self._strand_positions()
        deb, drp = {}, {}
        for k, d in enumerate(self._g("Reinforcement.Debonding")):
            for sid in d["StrandIDs"]:
                deb[sid] = {"entry": k, "start_in": d["StartDebondingLength"], "end_in": d["EndDebondingLength"]}
        for k, d in enumerate(self._g("Reinforcement.Draping")):
            for sid in d["StrandIDs"]:
                drp[sid] = k
        out, sid = [], 1
        for gi, n in enumerate(counts):
            for _ in range(n):
                x, y = pos[sid - 1] if pos and sid - 1 < len(pos) else (None, None)
                out.append({"id": sid, "group": gi, "x_in": x, "y_in": y, "diameter_in": groups[gi]["Diameter"],
                            "debonded": sid in deb, "debond": deb.get(sid), "draped": sid in drp,
                            "drape_entry": drp.get(sid)})
                sid += 1
        return out

    def _remap_strand_ids(self, old_counts, new_counts, removed=None, reshaped=None):
        """Keep debonding / draping on the same physical strands after groups change.
        reshaped = (group, old_rows, old_cols, new_rows, new_cols, stems) for an edited group:
        strands are numbered row by row, within a row stem by stem, within a stem column by column."""
        old_start, s1 = [], 1
        for n in old_counts:
            old_start.append(s1)
            s1 += n
        new_index = [i for i in range(len(old_counts)) if i != removed]

        def remap(sid):
            for gi, st in enumerate(old_start):
                if st <= sid < st + old_counts[gi]:
                    if gi == removed:
                        return None
                    ni = new_index.index(gi)
                    local = sid - st
                    if reshaped and reshaped[0] == gi:
                        _, r0, c0, r1, c1, stems = reshaped
                        r, rest = divmod(local, c0 * stems)
                        s, c = divmod(rest, c0)
                        if r >= r1 or c >= c1:
                            return None
                        local = r * c1 * stems + s * c1 + c
                    if local >= new_counts[ni]:
                        return None
                    return sum(new_counts[:ni]) + 1 + local
            return None
        for lst in ("Reinforcement.Debonding", "Reinforcement.Draping"):
            n = self.doc.list_len(lst)
            for k in range(n - 1, -1, -1):
                p = f"{lst}[{k}].StrandIDs"
                ids = self._g(p)
                new = [r for r in (remap(i) for i in ids) if r is not None]
                if new != ids:
                    if new:
                        self._s(p, new)
                    else:
                        self.doc.remove(f"{lst}[{k}]")

    def _strand_values(self, g, is_dt, rows, columns, diameter_in, bottom_in, row_spacing_in, left_in,
                       right_in, column_spacing_in, pull, bottom_from):
        """Merge the given parameters into group dict g (plain values), validating them; nothing is
        written. Returns {relative path: value} to write."""
        H, W = self.section_height_in(), self.section_width_in()
        out = {}
        if is_dt and (left_in is not None or right_in is not None or column_spacing_in is not None):
            raise EbfError("a double-tee strand group sits at the stems: left_in / right_in / column_spacing_in "
                           "do not apply (Eriksson places the columns at each stem)")
        if rows is not None:
            out["RowQuantity"] = _count(rows, "rows")
        if columns is not None:
            out["ColumnQuantity"] = _count(columns, "columns")
        if diameter_in is not None:
            d, enum, _ = _strand(diameter_in)
            out["Diameter"], out["StrandDiameter"] = d, enum
        if bottom_from is not None:
            if bottom_from not in ("bottom", "top"):
                raise EbfError("bottom_from must be 'bottom' or 'top'")
            out["BottomRowLocation.Datum"] = 1 if bottom_from == "bottom" else 0
        if bottom_in is not None:
            out["BottomRowLocation.Location"] = _positive(bottom_in, "bottom_in")
        if row_spacing_in is not None:
            out["RowSpacing"] = _positive(row_spacing_in, "row_spacing_in")
        if pull is not None:
            out["PercentPull"] = _range(pull, "pull", 0.01, 0.85)
        cols = out.get("ColumnQuantity", int(g["ColumnQuantity"]))
        if left_in is not None:
            out["LeftColumnLocation.Datum"] = 0
            out["LeftColumnLocation.Location"] = _positive(left_in, "left_in", True)
        if column_spacing_in is not None:
            if cols < 2:
                raise EbfError("column_spacing_in needs columns > 1")
            if right_in is not None:
                raise EbfError("give right_in or column_spacing_in, not both")
            xl = out.get("LeftColumnLocation.Location")
            if xl is None:
                lc = g["LeftColumnLocation"]
                xl = lc["Location"] if lc.get("Datum", 0) == 0 else W - lc["Location"]
            right_in = W - xl - (cols - 1) * _positive(column_spacing_in, "column_spacing_in")
        if right_in is not None:
            out["RightColumnLocation.Datum"] = 1
            out["RightColumnLocation.Location"] = _finite(right_in, "right_in")
        elif not is_dt and cols == 1 and left_in is not None and W:
            out["RightColumnLocation.Datum"] = 1        # one column: both edges name the same x
            out["RightColumnLocation.Location"] = W - out["LeftColumnLocation.Location"]

        def val(rel):
            if rel in out:
                return out[rel]
            a, _, b = rel.partition(".")
            return g[a][b] if b else g[a]
        rows_, cols_ = int(val("RowQuantity")), int(val("ColumnQuantity"))
        _, _, area = _strand(val("Diameter"))
        out["TotalArea"] = round(rows_ * cols_ * (2 if is_dt else 1) * area, 6)   # whole group, as Eriksson stores it
        y0 = val("BottomRowLocation.Location")
        y0 = H - y0 if val("BottomRowLocation.Datum") == 0 and H else y0
        top = y0 + (rows_ - 1) * val("RowSpacing")
        if H and (y0 <= 0 or top >= H):
            raise EbfError(f"strand rows from {y0:.2f} to {top:.2f} in are outside the {H:.2f} in section")
        if not is_dt and W:
            lc_d, lc = val("LeftColumnLocation.Datum"), val("LeftColumnLocation.Location")
            rc_d, rc = val("RightColumnLocation.Datum"), val("RightColumnLocation.Location")
            xl = lc if lc_d == 0 else W - lc
            xr = W - rc if rc_d == 1 else rc
            if xl < 0 or xr > W or xr < 0 or xl > W or (cols_ > 1 and xr <= xl):
                raise EbfError(f"strand columns from x={xl:.2f} to {xr:.2f} in do not fit the {W:.2f} in width")
        return out

    def _check_group_in_concrete(self, gi):
        bad = [m for m in self._outside_concrete() if m.startswith(f"strand group {gi}:")]
        if bad:
            raise EbfError(bad[0] + " (strand outside the concrete)")

    @op("Add a strand group. Double tees: rows x columns per stem, placed at the stems (left/right ignored). "
        "Other sections: columns spread evenly from left_in (from the left edge) to right_in (from the right edge) "
        "or at column_spacing_in. Strand IDs of later groups shift; debonding and draping stay on the same strands. "
        "Strands outside the concrete are refused.",
        rows="number of rows", columns="number of columns (per stem for tees)", diameter_in="0.375 .. 0.7",
        bottom_in="bottom row height", row_spacing_in="spacing between rows", left_in="first column from the left edge",
        right_in="last column from the right edge", column_spacing_in="column spacing (instead of right_in)",
        pull="fraction of fpu (e.g. 0.75)",
        bottom_from="'bottom' (default) or 'top': datum of bottom_in", index="insert position (default: last)")
    def add_strand_group(self, rows: int, bottom_in: float, columns: int = 1, diameter_in: float = 0.5,
                         row_spacing_in: float = 2.0, left_in: float = None, right_in: float = None,
                         pull: float = 0.75, bottom_from: str = "bottom", index: int = None,
                         column_spacing_in: float = None):
        is_dt = self.section_class == "TBeamSection"
        columns = _count(columns, "columns")
        if not is_dt and left_in is None:
            raise EbfError("left_in is required for this section type")
        if not is_dt and columns > 1 and right_in is None and column_spacing_in is None:
            raise EbfError("right_in or column_spacing_in is required when columns > 1")
        old = self.strand_counts()
        n = len(old)
        if index is not None and (isinstance(index, bool) or not isinstance(index, int)):
            raise EbfError("index must be a whole number")
        idx = n if index is None else (index + n + 1 if index < 0 else index)
        if not 0 <= idx <= n:
            raise EbfError(f"index {index} out of range")
        tname = "DoubleTStrand" if is_dt else "StrandGroup"
        obj = self.doc.new_object(None, tname)
        base = self.doc.plain(obj)
        vals = self._strand_values(base, is_dt, rows, columns, diameter_in, bottom_in, row_spacing_in, left_in,
                                   right_in, column_spacing_in, pull, bottom_from)   # validates before writing
        self.doc.add("Reinforcement.StrandGroups", obj=obj, index=idx)
        path = f"Reinforcement.StrandGroups[{idx}]"
        for k, v in (("StartDebondingLength", 0.0), ("EndDebondingLength", 0.0), ("DrapingID", 0)):
            if self.doc.exists(f"{path}.{k}"):
                self._s(f"{path}.{k}", v)
        if is_dt:
            self._s(path + ".LeftColumnLocation.Datum", 0)
            self._s(path + ".LeftColumnLocation.Location", 0.0)
            self._s(path + ".RightColumnLocation.Datum", 1)
            self._s(path + ".RightColumnLocation.Location", float(self.section_width_in()))
        for k, v in vals.items():
            self._s(f"{path}.{k}", v)
        if self._g(path + ".ID", None) is not None:
            self._s(path + ".ID", "1-1")
        self._remap_inserted(old, self.strand_counts(), idx)
        self._renumber_group_ids()
        self._check_group_in_concrete(idx)
        return idx

    def _remap_inserted(self, old, new, idx):
        shift_from = sum(old[:idx]) + 1
        k = new[idx]
        for lst in ("Reinforcement.Debonding", "Reinforcement.Draping"):
            for j in range(self.doc.list_len(lst)):
                p = f"{lst}[{j}].StrandIDs"
                ids = self._g(p)
                new_ids = [i + k if i >= shift_from else i for i in ids]
                if new_ids != ids:
                    self._s(p, new_ids)

    @op("Edit a strand group (only the parameters given change). Debonding / draping stay on the same strands; "
        "ids of strands that no longer exist are dropped. left_in / right_in / column_spacing_in do not apply "
        "to double-tee groups (error).",
        index="group index (0-based)")
    def edit_strand_group(self, index: int, rows: int = None, columns: int = None, diameter_in: float = None,
                          bottom_in: float = None, row_spacing_in: float = None, left_in: float = None,
                          right_in: float = None, pull: float = None, bottom_from: str = None,
                          column_spacing_in: float = None):
        path = self._item("Reinforcement.StrandGroups", index)
        is_dt = short_type(self.doc.type_of(path)) == "DoubleTStrand"
        old = self.strand_counts()
        g0 = self._g(path)
        vals = self._strand_values(g0, is_dt, rows, columns, diameter_in, bottom_in, row_spacing_in, left_in,
                                   right_in, column_spacing_in, pull, bottom_from)
        for k, v in vals.items():
            self._s(f"{path}.{k}", v)
        g1 = self._g(path)
        i = int(parse_path(path)[-1])
        self._remap_strand_ids(old, self.strand_counts(), reshaped=(
            i, int(g0["RowQuantity"]), int(g0["ColumnQuantity"]), int(g1["RowQuantity"]), int(g1["ColumnQuantity"]),
            2 if is_dt else 1))
        self._renumber_group_ids()
        self._check_group_in_concrete(i)

    @op("Remove a strand group; its debonding / draping ids are dropped and later ids shift down.",
        index="group index (0-based)")
    def remove_strand_group(self, index: int):
        path = self._item("Reinforcement.StrandGroups", index)
        old = self.strand_counts()
        i = int(parse_path(path)[-1])
        self.doc.remove(path)
        self._remap_strand_ids(old, self.strand_counts(), removed=i)
        self._renumber_group_ids()

    @op("Set the jacking stress (fraction of fpu) of every strand group.", pull="e.g. 0.75")
    def set_strand_pull(self, pull: float):
        p = _range(pull, "pull", 0.01, 0.85)
        for i in range(len(self._groups())):
            self._s(f"Reinforcement.StrandGroups[{i}].PercentPull", p)

    @op("Set strand steel grade.", fpu_ksi="250 or 270", low_relaxation="low-relaxation (true) or stress-relieved")
    def set_strand_steel(self, fpu_ksi: float = None, low_relaxation: bool = None):
        s = "DesignCriteria.StrandSteel."
        if fpu_ksi is not None:
            if fpu_ksi not in (250, 270):
                raise EbfError("fpu_ksi must be 250 or 270")
            self._s(s + "Ultimate", fpu_ksi * 1000.0)
            self._s(s + "FpuEnum", 0 if fpu_ksi == 250 else 1)
            if self.doc.exists(s + "StrainCurve.fpu"):
                self._s(s + "StrainCurve.fpu", fpu_ksi * 1000.0)
        if low_relaxation is not None:
            self._s(s + "StrandType", 0 if low_relaxation else 1)
            self._s("DesignCriteria.LossParameters.StrandType", 0 if low_relaxation else 1)

    # ---- debonding

    def _check_ids(self, ids, what):
        n = self.strand_count()
        if not isinstance(ids, (list, tuple)) or not ids:
            raise EbfError(f"{what}: strand_ids must be a non-empty list")
        bad = [i for i in ids if isinstance(i, bool) or not isinstance(i, int) or not 1 <= i <= n]
        if bad:
            raise EbfError(f"{what}: strand ids {bad} not in 1..{n}")
        if len(set(ids)) != len(ids):
            raise EbfError(f"{what}: repeated strand ids")
        return [int(i) for i in ids]

    def _taken(self, lst, skip=None):
        return {i for k, d in enumerate(self._g(lst)) if k != skip for i in d["StrandIDs"]}

    def _debond_lengths(self, s, e):
        for v, nm in ((s, "length"), (e, "end_length")):
            if not 0 <= v <= self.length_in / 2:
                raise EbfError(f"{nm} {v} in must be within half the member length")

    @op("Debond strands (shield them) from each end. Strand ids are Eriksson's numbers "
        "(row by row, group by group; a double-tee group numbers both stems; see strands()).",
        strand_ids="list of strand ids", length_ft="debonded length at the start (also at the end unless given)",
        end_length_ft="debonded length at the end")
    def add_debonding(self, strand_ids: list, length_ft: float = None, length_in: float = None,
                      end_length_ft: float = None, end_length_in: float = None):
        ids = self._check_ids(strand_ids, "add_debonding")
        taken = self._taken("Reinforcement.Debonding")
        if taken & set(ids):
            raise EbfError(f"strands {sorted(taken & set(ids))} are already debonded; edit or remove that entry")
        s = _length(length_ft, length_in, "length", required=True)
        e = _length(end_length_ft, end_length_in, "end_length", default=s)
        self._debond_lengths(s, e)
        i = self.doc.add("Reinforcement.Debonding", type_name="Debonding")
        p = f"Reinforcement.Debonding[{i}]"
        self._s(p + ".StartDebondingLength", s)
        self._s(p + ".EndDebondingLength", e)
        self._s(p + ".StrandIDs", ids)
        return i

    @op("Change a debonding entry (only what is given changes).", index="entry index (0-based)",
        strand_ids="new list of strand ids", length_ft="debonded length at the start", end_length_ft="at the end")
    def edit_debonding(self, index: int, strand_ids: list = None, length_ft: float = None, length_in: float = None,
                       end_length_ft: float = None, end_length_in: float = None):
        p = self._item("Reinforcement.Debonding", index)
        i = int(parse_path(p)[-1])
        cur = self._g(p)
        ids = self._check_ids(strand_ids, "edit_debonding") if strand_ids is not None else cur["StrandIDs"]
        taken = self._taken("Reinforcement.Debonding", skip=i)
        if taken & set(ids):
            raise EbfError(f"strands {sorted(taken & set(ids))} are debonded by another entry")
        s = _length(length_ft, length_in, "length", default=cur["StartDebondingLength"])
        e = _length(end_length_ft, end_length_in, "end_length", default=cur["EndDebondingLength"])
        self._debond_lengths(s, e)
        self._s(p + ".StartDebondingLength", s)
        self._s(p + ".EndDebondingLength", e)
        self._s(p + ".StrandIDs", ids)

    @op("Remove one debonding entry.", index="entry index (0-based)")
    def remove_debonding(self, index: int):
        self.doc.remove(self._item("Reinforcement.Debonding", index))

    @op("Remove all debonding.")
    def clear_debonding(self):
        self.doc.clear("Reinforcement.Debonding")

    # ---- draping

    def _drape_points(self, x1, h1, x2, h2):
        L, H = self.length_in, self.section_height_in()
        pts = [(x1, h1)] + ([(x2, h2 if h2 is not None else h1)] if x2 is not None else [])
        out = []
        for x, h in pts:
            if not 0 < x < L:
                raise EbfError(f"hold-down at {x} in is not inside the {L} in member")
            h = _positive(h, "height_in")
            if H and h >= H:
                raise EbfError(f"drape height {h} in is above the {H} in section")
            out.append((x, h))
        if len(out) == 2 and out[1][0] <= out[0][0]:
            raise EbfError("the second hold-down must be after the first")
        return out

    def _write_drape(self, p, pts, ids):
        self._s(p + ".DrapePoints", len(pts))
        self._s(p + ".FirstLocation.Datum", 0)
        self._s(p + ".FirstLocation.Location", pts[0][0])
        self._s(p + ".FirstHeight", float(pts[0][1]))
        self._s(p + ".FirstPointEnabled", True)
        self._s(p + ".SecondPointEnabled", len(pts) > 1)
        if len(pts) > 1:
            self._s(p + ".SecondLocation.Datum", 0)
            self._s(p + ".SecondLocation.Location", pts[1][0])
            self._s(p + ".SecondHeight", float(pts[1][1]))
        else:                                   # as Eriksson saves a one-point drape
            self._s(p + ".SecondLocation.Datum", 1)
            self._s(p + ".SecondLocation.Location", 0.0)
            self._s(p + ".SecondHeight", 0.0)
        self._s(p + ".StrandIDs", ids)

    @op("Drape (harp) strands: one or two hold-down points; heights are the strand height above the bottom "
        "at the hold-down. The strands keep their group position at the member ends.",
        strand_ids="strand ids to drape", first_ft="first hold-down from the start", first_height_in="strand height there",
        second_ft="second hold-down from the start (two-point drape)", second_height_in="strand height there")
    def add_drape(self, strand_ids: list, first_height_in: float, first_ft: float = None, first_in: float = None,
                  second_ft: float = None, second_in: float = None, second_height_in: float = None):
        ids = self._check_ids(strand_ids, "add_drape")
        taken = self._taken("Reinforcement.Draping")
        if taken & set(ids):
            raise EbfError(f"strands {sorted(taken & set(ids))} are already draped")
        pts = self._drape_points(_length(first_ft, first_in, "first", required=True), first_height_in,
                                 _length(second_ft, second_in, "second"), second_height_in)
        i = self.doc.add("Reinforcement.Draping", type_name="StrandDraping")
        self._write_drape(f"Reinforcement.Draping[{i}]", pts, ids)
        return i

    @op("Change a drape entry (only what is given changes; one_point=true drops the second hold-down).",
        index="entry index (0-based)")
    def edit_drape(self, index: int, strand_ids: list = None, first_ft: float = None, first_in: float = None,
                   first_height_in: float = None, second_ft: float = None, second_in: float = None,
                   second_height_in: float = None, one_point: bool = False):
        p = self._item("Reinforcement.Draping", index)
        i = int(parse_path(p)[-1])
        d = self._g(p)
        L = self.length_in

        def at(loc):
            return loc["Location"] if loc.get("Datum", 0) == 0 else L - loc["Location"]
        ids = self._check_ids(strand_ids, "edit_drape") if strand_ids is not None else d["StrandIDs"]
        taken = self._taken("Reinforcement.Draping", skip=i)
        if taken & set(ids):
            raise EbfError(f"strands {sorted(taken & set(ids))} are draped by another entry")
        x1 = _length(first_ft, first_in, "first", default=at(d["FirstLocation"]))
        h1 = first_height_in if first_height_in is not None else d["FirstHeight"]
        two = d["DrapePoints"] > 1
        x2 = _length(second_ft, second_in, "second", default=at(d["SecondLocation"]) if two else None)
        h2 = second_height_in if second_height_in is not None else (d["SecondHeight"] if two else None)
        if one_point:
            x2 = h2 = None
        self._write_drape(p, self._drape_points(x1, h1, x2, h2), ids)

    @op("Remove one drape entry.", index="entry index (0-based)")
    def remove_drape(self, index: int):
        self.doc.remove(self._item("Reinforcement.Draping", index))

    # ================================================================ mild steel

    def _update_contains_mild(self):
        has = self.doc.list_len("Reinforcement.Rebar") > 0 or self.doc.list_len("Reinforcement.Mesh") > 0
        self._s("Reinforcement.ContainsMild", has)

    def _rebar_values(self, size, bottom_in, left_in, rows, columns, top_in, right_in, bottom_from, top_from,
                      s, e, start_anchor, end_anchor):
        key, (enum, dia, area) = _bar(size)
        rows, columns = _count(rows, "rows"), _count(columns, "columns")
        H, W, L = self.section_height_in(), self.section_width_in(), self.length_in
        if bottom_from not in ("bottom", "top") or top_from not in ("bottom", "top"):
            raise EbfError("bottom_from / top_from must be 'bottom' or 'top'")
        yb = _positive(bottom_in, "bottom_in", True)
        left_in = _positive(left_in, "left_in", True)
        yb_abs = yb if bottom_from == "bottom" else H - yb
        if rows == 1 and top_in is None:       # one row: top row = bottom row, same datum (moves together)
            top_in, top_from = yb, bottom_from
        if top_in is None:
            raise EbfError("top_in is required when rows > 1")
        top_in = _positive(top_in, "top_in", True)
        yt_abs = top_in if top_from == "bottom" else H - top_in
        if columns == 1 and right_in is None:
            right_in = W - left_in
        if right_in is None:
            raise EbfError("right_in is required when columns > 1")
        right_in = _positive(right_in, "right_in", True)
        for y in (yb_abs, yt_abs):
            if not 0 < y < H:
                raise EbfError(f"bar height {y} in is outside the {H} in section")
        if rows > 1 and yt_abs <= yb_abs:
            raise EbfError(f"top row ({yt_abs} in) must be above the bottom row ({yb_abs} in)")
        if not left_in <= W or not right_in <= W or (columns > 1 and W - right_in <= left_in):
            raise EbfError(f"bar columns {left_in} in from the left .. {right_in} in from the right do not fit "
                           f"the {W} in width")
        if s < 0 or e < 0 or s + e >= L:
            raise EbfError(f"bar from {s} in (start) to {e} in (from the end) does not fit the {L} in member")
        anchors = []
        for a in (start_anchor, end_anchor):
            if str(a).lower() not in ANCHORAGES:
                raise EbfError(f"anchorage {a!r} not one of {list(ANCHORAGES)}")
            anchors.append(ANCHORAGES[str(a).lower()])
        return {"Size": enum, "Diameter": dia, "Area": area, "RowQuantity": rows, "ColumnQuantity": columns,
                "BottomRowLocation.Datum": 1 if bottom_from == "bottom" else 0, "BottomRowLocation.Location": yb,
                "TopRowLocation.Datum": 1 if top_from == "bottom" else 0, "TopRowLocation.Location": float(top_in),
                "LeftColumnLocation.Datum": 0, "LeftColumnLocation.Location": float(left_in),
                "RightColumnLocation.Datum": 1, "RightColumnLocation.Location": float(right_in),
                "StartPosition.Datum": 0, "StartPosition.Location": s, "EndPosition.Datum": 1, "EndPosition.Location": e,
                "StartCondition": anchors[0], "EndCondition": anchors[1]}

    def _write_checked(self, p, vals, kind, i):
        for k, v in vals.items():
            self._s(f"{p}.{k}", v)
        self._update_contains_mild()
        # a bar or mesh wire in the composite topping is allowed (Eriksson analyses it from the in-place stage on,
        # dt_solver README item 30); check() still reports it
        bad = [m for m in self._outside_concrete() if m.startswith(f"{kind} {i}:") and "above the precast" not in m]
        if bad:
            raise EbfError(bad[0])

    @op("Add a longitudinal rebar group: rows spread from bottom_in to top_in (one row sits at bottom_in), "
        "columns from left_in (from the left edge) to right_in (from the right edge; one column sits at left_in), "
        "running from start (measured from the member start) to end (measured back from the member end). "
        "Bars outside the concrete are refused.",
        size="#3 .. #11", rows="rows", columns="columns", bottom_in="bottom row height",
        top_in="top row (for rows > 1)", top_from="datum of top_in: 'top' (default) or 'bottom'",
        bottom_from="datum of bottom_in: 'bottom' (default) or 'top'", left_in="first column from the left edge",
        right_in="last column from the right edge", start_ft="bar start, from the member start",
        end_ft="bar end, measured back from the member end", start_anchor="straight/headed/hook90/hook180/mechanical",
        end_anchor="as start_anchor")
    def add_rebar(self, size: str, bottom_in: float, left_in: float, rows: int = 1, columns: int = 1,
                  top_in: float = None, right_in: float = None, bottom_from: str = "bottom", top_from: str = "top",
                  start_ft: float = None, start_in: float = None, end_ft: float = None, end_in: float = None,
                  start_anchor: str = "straight", end_anchor: str = "straight"):
        vals = self._rebar_values(size, bottom_in, left_in, rows, columns, top_in, right_in, bottom_from, top_from,
                                  _length(start_ft, start_in, "start", default=2.0),
                                  _length(end_ft, end_in, "end", default=2.0), start_anchor, end_anchor)
        i = self.doc.add("Reinforcement.Rebar", type_name="Rebar")
        self._write_checked(f"Reinforcement.Rebar[{i}]", vals, "rebar", i)
        return i

    @op("Change a rebar group (only what is given changes; the others keep their current values, positions "
        "re-expressed with the default datums). Same parameters as add_rebar.", index="group index (0-based)")
    def edit_rebar(self, index: int, size: str = None, bottom_in: float = None, left_in: float = None,
                   rows: int = None, columns: int = None, top_in: float = None, right_in: float = None,
                   bottom_from: str = None, top_from: str = None, start_ft: float = None, start_in: float = None,
                   end_ft: float = None, end_in: float = None, start_anchor: str = None, end_anchor: str = None):
        p = self._item("Reinforcement.Rebar", index)
        i = int(parse_path(p)[-1])
        r = self._g(p)
        W, L = self.section_width_in(), self.length_in
        inv_anchor = {v: k for k, v in ANCHORAGES.items()}
        cur_bottom_from = "bottom" if r["BottomRowLocation"].get("Datum", 1) == 1 else "top"
        cur_top_from = "bottom" if r["TopRowLocation"].get("Datum", 1) == 1 else "top"
        lc, rc = r["LeftColumnLocation"], r["RightColumnLocation"]
        cur_left = lc["Location"] if lc.get("Datum", 0) == 0 else W - lc["Location"]
        cur_right = rc["Location"] if rc.get("Datum", 1) == 1 else W - rc["Location"]
        sp, ep = r["StartPosition"], r["EndPosition"]
        cur_s = sp["Location"] if sp.get("Datum", 0) == 0 else L - sp["Location"]
        cur_e = ep["Location"] if ep.get("Datum", 1) == 1 else L - ep["Location"]
        nrows = rows if rows is not None else r["RowQuantity"]
        ncols = columns if columns is not None else r["ColumnQuantity"]
        keep_top = top_in is None and not (nrows == 1 and (bottom_in is not None or bottom_from is not None))
        keep_right = right_in is None and not (ncols == 1 and left_in is not None)
        vals = self._rebar_values(
            size if size is not None else BAR_OF_ENUM.get(r["Size"], "#4"),
            bottom_in if bottom_in is not None else r["BottomRowLocation"]["Location"],
            left_in if left_in is not None else cur_left, nrows, ncols,
            top_in if top_in is not None else (r["TopRowLocation"]["Location"] if keep_top else None),
            right_in if right_in is not None else (cur_right if keep_right else None),
            bottom_from or cur_bottom_from, top_from or (cur_top_from if keep_top or top_in is not None else "top"),
            _length(start_ft, start_in, "start", default=cur_s), _length(end_ft, end_in, "end", default=cur_e),
            start_anchor or inv_anchor.get(r.get("StartCondition", 0), "straight"),
            end_anchor or inv_anchor.get(r.get("EndCondition", 0), "straight"))
        self._write_checked(p, vals, "rebar", i)

    @op("Remove a rebar group.", index="group index (0-based)")
    def remove_rebar(self, index: int):
        self.doc.remove(self._item("Reinforcement.Rebar", index))
        self._update_contains_mild()

    def _mesh_values(self, orientation, elevation_in, spacing_in, wire, cross_wire, cross_spacing_in,
                     start_in_section_in, end_in_section_in, s, e, use_for_flexure, use_for_av):
        o = {"horizontal": 1, "vertical": 0}.get(str(orientation).lower())
        if o is None:
            raise EbfError("orientation must be 'horizontal' or 'vertical'")
        a, d, bt = _wire(wire)
        ca, cd, cbt = _wire(cross_wire or wire)
        sp = _positive(spacing_in, "spacing_in")
        csp = _positive(cross_spacing_in if cross_spacing_in is not None else sp, "cross_spacing_in")
        el = _finite(elevation_in, "elevation_in")
        lim = self.section_height_in() if o == 1 else self.section_width_in()
        if lim and not 0 < el < lim:
            raise EbfError(f"elevation {el} in outside the section")
        a0 = _positive(start_in_section_in, "start_in_section_in", True)
        a1 = _positive(end_in_section_in, "end_in_section_in", True)
        across = self.section_width_in() if o == 1 else self.section_height_in()
        if across and a0 + a1 >= across:
            raise EbfError(f"mesh extents {a0} + {a1} in leave no room across the {across} in section")
        if s < 0 or e < 0 or s + e >= self.length_in:
            raise EbfError("mesh start / end do not fit the member")
        return {"Orientation": o, "Elevation": el, "BarType": bt,
                "LineWire.Area": a, "LineWire.Diameter": d, "LineWire.BarType": bt, "LineWire.Spacing": sp,
                "CrossWire.Area": ca, "CrossWire.Diameter": cd, "CrossWire.BarType": cbt, "CrossWire.Spacing": csp,
                "StartPositionInCrossSection": a0, "EndPositionInCrossSection": a1,
                "StartPositionDownLength": s, "EndPositionDownLength": e,
                "UseLineWiresPhiMn": bool(use_for_flexure), "UseForAv": bool(use_for_av)}

    @op("Add welded wire mesh. Horizontal mesh: line wires across the width at elevation_in. Vertical mesh: "
        "line wires up a stem whose centre is at x = elevation_in. Wires outside the concrete are refused.",
        orientation="'horizontal' or 'vertical'", elevation_in="height (horizontal) or x of the stem (vertical)",
        wire="line wire size, e.g. D4 (deformed) or W2.9 (smooth)", spacing_in="line wire spacing",
        cross_wire="cross wire size", cross_spacing_in="cross wire spacing",
        start_in_section_in="clear distance from the left edge / bottom",
        end_in_section_in="clear distance from the right edge / top", start_ft="mesh start, from the member start",
        end_ft="mesh end, back from the member end", use_for_flexure="count line wires in phiMn",
        use_for_av="count as shear reinforcement")
    def add_mesh(self, orientation: str, elevation_in: float, spacing_in: float, wire: str = "D4",
                 cross_wire: str = None, cross_spacing_in: float = None, start_in_section_in: float = 0.0,
                 end_in_section_in: float = 0.0, start_ft: float = None, start_in: float = None,
                 end_ft: float = None, end_in: float = None, use_for_flexure: bool = True, use_for_av: bool = False):
        vals = self._mesh_values(orientation, elevation_in, spacing_in, wire, cross_wire, cross_spacing_in,
                                 start_in_section_in, end_in_section_in,
                                 _length(start_ft, start_in, "start", default=0.0),
                                 _length(end_ft, end_in, "end", default=0.0), use_for_flexure, use_for_av)
        i = self.doc.add("Reinforcement.Mesh", type_name="Mesh")
        self._write_checked(f"Reinforcement.Mesh[{i}]", vals, "mesh", i)
        return i

    @op("Change a mesh (only what is given changes). Same parameters as add_mesh.", index="mesh index (0-based)")
    def edit_mesh(self, index: int, orientation: str = None, elevation_in: float = None, spacing_in: float = None,
                  wire: str = None, cross_wire: str = None, cross_spacing_in: float = None,
                  start_in_section_in: float = None, end_in_section_in: float = None, start_ft: float = None,
                  start_in: float = None, end_ft: float = None, end_in: float = None, use_for_flexure: bool = None,
                  use_for_av: bool = None):
        p = self._item("Reinforcement.Mesh", index)
        i = int(parse_path(p)[-1])
        m = self._g(p)

        def wire_name(w):
            return ("D" if w.get("BarType", 0) == 1 else "W") + f"{round(w['Area'] * 100, 2):g}"
        vals = self._mesh_values(
            orientation or ("horizontal" if m["Orientation"] == 1 else "vertical"),
            elevation_in if elevation_in is not None else m["Elevation"],
            spacing_in if spacing_in is not None else m["LineWire"]["Spacing"],
            wire or wire_name(m["LineWire"]), cross_wire or (wire if wire else wire_name(m["CrossWire"])),
            cross_spacing_in if cross_spacing_in is not None else m["CrossWire"]["Spacing"],
            start_in_section_in if start_in_section_in is not None else m["StartPositionInCrossSection"],
            end_in_section_in if end_in_section_in is not None else m["EndPositionInCrossSection"],
            _length(start_ft, start_in, "start", default=m["StartPositionDownLength"]),
            _length(end_ft, end_in, "end", default=m["EndPositionDownLength"]),
            m.get("UseLineWiresPhiMn", True) if use_for_flexure is None else use_for_flexure,
            m.get("UseForAv", False) if use_for_av is None else use_for_av)
        self._write_checked(p, vals, "mesh", i)

    @op("Remove a mesh.", index="mesh index (0-based)")
    def remove_mesh(self, index: int):
        self.doc.remove(self._item("Reinforcement.Mesh", index))
        self._update_contains_mild()

    # ---- stirrups

    def _stirrup_values(self, size, spacing_in, legs, start, zl, quantity, symmetric, shape, from_end,
                        use_for_shear, use_for_torsion):
        key, (enum, dia, area) = _bar(size)
        legs = _count(legs, "legs")
        sp = _range(spacing_in, "spacing_in", 1.0, 48.0)
        if zl is None and quantity is None:
            raise EbfError("give length_ft / length_in or quantity")
        if zl is not None and quantity is not None:
            raise EbfError("give a zone length or quantity, not both")
        # Eriksson: Quantity = ZoneLength / Spacing + 1; whole stirrups only, the zone ends on the last one
        q = _count(quantity, "quantity") if zl is None else int(math.floor(_positive(zl, "length", True) / sp + 1e-9)) + 1
        zl = (q - 1) * sp
        if str(shape).lower() not in STIRRUP_SHAPES:
            raise EbfError(f"shape must be one of {list(STIRRUP_SHAPES)}")
        start = _positive(start, "start", True)
        L = self.length_in
        if start + zl > L + 1e-6:
            raise EbfError(f"zone {start}..{start + zl} in from the {'end' if from_end else 'start'} does not fit "
                           f"the {L} in member")
        if symmetric and start + zl > L / 2 + 1e-6:
            raise EbfError(f"symmetric zone {start}..{start + zl} in from the {'end' if from_end else 'start'} "
                           f"must end by midspan ({L / 2} in)")
        return {"BarSize": enum, "_barArea": area, "Area": round(area * legs, 6), "Legs": legs, "Spacing": sp,
                "ZoneLength": zl, "Quantity": q,
                "StartLocation.Datum": 1 if from_end else 0, "StartLocation.Location": start,
                "Symmetric": bool(symmetric), "Shape": STIRRUP_SHAPES[str(shape).lower()],
                "UseForShear": bool(use_for_shear), "UseForInnerTorsion": bool(use_for_torsion),
                "UseForOuterTorsion": bool(use_for_torsion)}

    @op("Add a stirrup (transverse reinforcement) zone and switch Eriksson to 'Av provided'. Quantity follows "
        "Eriksson: length / spacing + 1, rounded down to whole stirrups, and the zone length is snapped to "
        "(quantity - 1) x spacing. symmetric=true mirrors the zone at the other end (must end by midspan). "
        "from_end=true measures start from the member end; the zone then runs toward the start.",
        size="#3 .. #11", legs="legs per stirrup set (all webs)", spacing_in="spacing",
        start_ft="zone start (from the start, or from the end with from_end)", length_ft="zone length",
        quantity="number of stirrups (instead of a length)", symmetric="mirror at the other end",
        shape="vertical / closed / u_open_up / ...", from_end="measure start from the member end",
        use_for_shear="use in shear", use_for_torsion="use for torsion (inner and outer)")
    def add_stirrup_zone(self, size: str, spacing_in: float, legs: int = 2, start_ft: float = None,
                         start_in: float = None, length_ft: float = None, length_in: float = None,
                         quantity: int = None, symmetric: bool = True, shape: str = "vertical",
                         from_end: bool = False, use_for_shear: bool = True, use_for_torsion: bool = False):
        vals = self._stirrup_values(size, spacing_in, legs, _length(start_ft, start_in, "start", default=2.0),
                                    _length(length_ft, length_in, "length"), quantity, symmetric, shape, from_end,
                                    use_for_shear, use_for_torsion)
        i = self.doc.add(TRANSVERSE, type_name="TransverseReinforcementEntity")
        p = f"{TRANSVERSE}[{i}]"
        for k, v in vals.items():
            if self.doc.exists(f"{p}.{k}"):
                self._s(f"{p}.{k}", v)
        self._s("Reinforcement.TransverseReinforcement.TransverseMode", 1)
        return i

    @op("Change a stirrup zone (only what is given changes; give length or quantity). Same parameters as "
        "add_stirrup_zone.", index="zone index (0-based)")
    def edit_stirrup_zone(self, index: int, size: str = None, spacing_in: float = None, legs: int = None,
                          start_ft: float = None, start_in: float = None, length_ft: float = None,
                          length_in: float = None, quantity: int = None, symmetric: bool = None, shape: str = None,
                          from_end: bool = None, use_for_shear: bool = None, use_for_torsion: bool = None):
        p = self._item(TRANSVERSE, index)
        t = self._g(p)
        inv_shape = {v: k for k, v in STIRRUP_SHAPES.items()}
        zl = _length(length_ft, length_in, "length")
        if zl is None and quantity is None:
            if spacing_in is not None:      # keep the zone length, re-fit the stirrups
                zl = t["ZoneLength"]
            else:
                quantity = t["Quantity"]
        vals = self._stirrup_values(
            size or BAR_OF_ENUM.get(t["BarSize"], "#3"), spacing_in if spacing_in is not None else t["Spacing"],
            legs if legs is not None else t["Legs"],
            _length(start_ft, start_in, "start", default=t["StartLocation"]["Location"]), zl, quantity,
            t["Symmetric"] if symmetric is None else symmetric, shape or inv_shape.get(t["Shape"], "vertical"),
            (t["StartLocation"].get("Datum", 0) == 1) if from_end is None else from_end,
            t.get("UseForShear", True) if use_for_shear is None else use_for_shear,
            t.get("UseForInnerTorsion", False) if use_for_torsion is None else use_for_torsion)
        for k, v in vals.items():
            if self.doc.exists(f"{p}.{k}"):
                self._s(f"{p}.{k}", v)

    @op("Remove a stirrup zone.", index="zone index (0-based)")
    def remove_stirrup_zone(self, index: int):
        self.doc.remove(self._item(TRANSVERSE, index))

    @op("Eriksson's transverse design mode: 'provided' (check the stirrup zones) or 'required' (report Av required).",
        mode="'provided' or 'required'")
    def set_stirrup_mode(self, mode: str):
        m = {"provided": 1, "required": 0}.get(str(mode).lower())
        if m is None:
            raise EbfError("mode must be 'provided' or 'required'")
        self._s("Reinforcement.TransverseReinforcement.TransverseMode", m)

    # ================================================================ loads

    def _write_cases(self, path, values, zero_others):
        for f in LOAD_FIELDS:
            if not self.doc.exists(f"{path}.{f}"):
                continue
            if f in values:
                self._s(f"{path}.{f}", values[f])
            elif zero_others:
                self._s(f"{path}.{f}", 0.0)

    @op("Set load case values on an existing line (distributed) load, both ends alike unless end_loads_plf is "
        "given; other cases keep their values.",
        loads_plf="case -> plf, e.g. {'L': 500, 'D': 120}", end_loads_plf="case -> plf at the end (tapered)",
        index="line load index (0-based, default the first)")
    def set_uniform_load(self, loads_plf: dict, end_loads_plf: dict = None, index: int = 0):
        p = self._item("StructuralModel.DistributedLoads", index)
        s = _cases(loads_plf, 1.0, "loads_plf")
        e = _cases(end_loads_plf, 1.0, "end_loads_plf") if end_loads_plf is not None else s
        self._write_cases(p + ".StartLoad", s, False)
        self._write_cases(p + ".EndLoad", e, False)

    @op("Live load on the first line load, plf.", value="plf")
    def set_live_load_plf(self, value: float):
        self.set_uniform_load({"L": value})

    @op("Superimposed (composite) dead load on the first line load, plf.", value="plf")
    def set_superimposed_dead_load_plf(self, value: float):
        self.set_uniform_load({"D": value})

    def _line_extent(self, x0, x1):
        L = self.length_in
        if not 0 <= x0 < L or (x1 is not None and not x0 < x1 <= L + 1e-6):
            raise EbfError(f"line load {x0}..{x1} in is not inside the {L} in member")

    def _write_line_extent(self, p, x0, x1):
        L = self.length_in
        self._s(p + ".StartLoad.Datum", 0)
        self._s(p + ".StartLoad.Location", x0)
        if x1 is None or abs(x1 - L) < 1e-6:
            self._s(p + ".EndLoad.Datum", 1)       # to the member end: follows the end if the span changes
            self._s(p + ".EndLoad.Location", 0.0)
        else:
            self._s(p + ".EndLoad.Datum", 0)
            self._s(p + ".EndLoad.Location", x1)

    def _unique_label(self, lst, field, prefix, skip=None):
        used = {str(d.get(field, "")) for k, d in enumerate(self._g(lst)) if k != skip}
        n = len(used) + 1
        while f"{prefix}{n}" in used:
            n += 1
        return f"{prefix}{n}"

    @op("Add a line load from start to end (default the full member).",
        loads_plf="case -> plf at the start (Ws = wind suction: positive acts downward, as Eriksson applies it; "
                  "uplift is negative)",
        end_loads_plf="case -> plf at the end (default = start)",
        start_ft="start, from the member start", end_ft="end, from the member start (default: member end)",
        eccentricity_in="eccentricity (torsion)", label="ID shown in Eriksson (default: a unique L<n>)")
    def add_line_load(self, loads_plf: dict, end_loads_plf: dict = None, start_ft: float = None,
                      start_in: float = None, end_ft: float = None, end_in: float = None,
                      eccentricity_in: float = 0.0, label: str = None):
        x0 = _length(start_ft, start_in, "start", default=0.0)
        x1 = _length(end_ft, end_in, "end")
        self._line_extent(x0, x1)
        s = _cases(loads_plf, 1.0, "loads_plf")
        e = _cases(end_loads_plf, 1.0, "end_loads_plf") if end_loads_plf is not None else s
        ecc = _finite(eccentricity_in, "eccentricity_in")
        lst = "StructuralModel.DistributedLoads"
        if label is not None and str(label) in {str(d.get("ID", "")) for d in self._g(lst)}:
            raise EbfError(f"a line load labelled {label!r} already exists")
        lab = str(label) if label is not None else self._unique_label(lst, "ID", "L")
        i = self.doc.add(lst, type_name="DistributedLoad")
        p = f"{lst}[{i}]"
        self._write_line_extent(p, x0, x1)
        for end in ("StartLoad", "EndLoad"):
            self._s(f"{p}.{end}.Eccentricity", ecc)
            self._s(f"{p}.{end}.Orientation", 0)
        self._s(p + ".Orientation", 0)
        self._s(p + ".LoadType", 0)
        self._write_cases(p + ".StartLoad", s, True)
        self._write_cases(p + ".EndLoad", e, True)
        self._s(p + ".ID", lab)
        return i

    @op("Change a line load: extent, eccentricity, label, and / or case values (cases given replace those "
        "cases; with replace_loads=true every other case is set to 0).", index="line load index (0-based)")
    def edit_line_load(self, index: int, loads_plf: dict = None, end_loads_plf: dict = None,
                       start_ft: float = None, start_in: float = None, end_ft: float = None, end_in: float = None,
                       eccentricity_in: float = None, label: str = None, replace_loads: bool = False):
        lst = "StructuralModel.DistributedLoads"
        p = self._item(lst, index)
        i = int(parse_path(p)[-1])
        d = self._g(p)
        L = self.length_in

        def at(loc):
            return loc["Location"] if loc.get("Datum", 0) == 0 else L - loc["Location"]
        x0 = _length(start_ft, start_in, "start", default=at(d["StartLoad"]))
        x1 = _length(end_ft, end_in, "end", default=at(d["EndLoad"]))
        self._line_extent(x0, x1)
        if label is not None and str(label) in {str(x.get("ID", "")) for k, x in enumerate(self._g(lst)) if k != i}:
            raise EbfError(f"a line load labelled {label!r} already exists")
        s = _cases(loads_plf, 1.0, "loads_plf") if loads_plf is not None else None
        e = _cases(end_loads_plf, 1.0, "end_loads_plf") if end_loads_plf is not None else s
        ecc = _finite(eccentricity_in, "eccentricity_in") if eccentricity_in is not None else None
        if start_ft is not None or start_in is not None or end_ft is not None or end_in is not None:
            self._write_line_extent(p, x0, x1)
        if ecc is not None:
            for end in ("StartLoad", "EndLoad"):
                self._s(f"{p}.{end}.Eccentricity", ecc)
        if s is not None:
            self._write_cases(p + ".StartLoad", s, replace_loads)
            self._write_cases(p + ".EndLoad", e, replace_loads)
        if label is not None:
            self._s(p + ".ID", str(label))

    @op("Remove a line load.", index="line load index (0-based)")
    def remove_line_load(self, index: int):
        self.doc.remove(self._item("StructuralModel.DistributedLoads", index))

    def _point_x(self, x):
        if not 0 <= x <= self.length_in:
            raise EbfError(f"location {x} in is outside the {self.length_in} in member")
        return x

    @op("Add a concentrated (point) load.", x_ft="location, from the start (or the end with from_end)",
        loads_kips="case -> kips, e.g. {'D': 2, 'L': 4} (Ws: positive acts downward; uplift is negative)",
        eccentricity_in="eccentricity (torsion)", from_end="measure x from the member end")
    def add_point_load(self, loads_kips: dict, x_ft: float = None, x_in: float = None,
                       eccentricity_in: float = 0.0, from_end: bool = False, label: str = ""):
        x = self._point_x(_length(x_ft, x_in, "x", required=True))
        vals = _cases(loads_kips, 1000.0, "loads_kips")
        ecc = _finite(eccentricity_in, "eccentricity_in")
        i = self.doc.add("StructuralModel.ConcentratedLoads", type_name="ConcentratedLoad")
        p = f"StructuralModel.ConcentratedLoads[{i}]"
        self._s(p + ".Datum", 1 if from_end else 0)
        self._s(p + ".Location", x)
        self._s(p + ".Eccentricity", ecc)
        self._s(p + ".Orientation", 0)
        self._s(p + ".Label", str(label))
        self._write_cases(p, vals, True)
        return i

    def _edit_point(self, lst, index, values, scale, name, x, from_end, eccentricity_in, label, replace):
        p = self._item(lst, index)
        c = self._g(p)
        fe = (c.get("Datum", 0) == 1) if from_end is None else bool(from_end)
        if x is None and from_end is not None and fe != (c.get("Datum", 0) == 1):
            x = self.length_in - c["Location"]       # same point, other datum
        if x is not None:
            self._point_x(x)
        vals = _cases(values, scale, name) if values is not None else None
        ecc = _finite(eccentricity_in, "eccentricity_in") if eccentricity_in is not None else None
        if x is not None:
            self._s(p + ".Datum", 1 if fe else 0)
            self._s(p + ".Location", x)
        if ecc is not None:
            self._s(p + ".Eccentricity", ecc)
        if label is not None:
            self._s(p + ".Label", str(label))
        if vals is not None:
            self._write_cases(p, vals, replace)

    @op("Change a point load (only what is given changes; cases given replace those cases, replace_loads=true "
        "zeroes the others).", index="point load index (0-based)")
    def edit_point_load(self, index: int, loads_kips: dict = None, x_ft: float = None, x_in: float = None,
                        from_end: bool = None, eccentricity_in: float = None, label: str = None,
                        replace_loads: bool = False):
        self._edit_point("StructuralModel.ConcentratedLoads", index, loads_kips, 1000.0, "loads_kips",
                         _length(x_ft, x_in, "x"), from_end, eccentricity_in, label, replace_loads)

    @op("Remove a point load.", index="point load index (0-based)")
    def remove_point_load(self, index: int):
        self.doc.remove(self._item("StructuralModel.ConcentratedLoads", index))

    @op("Add an applied (vertical-plane) moment; positive values as Eriksson (stored in lb-in).",
        x_ft="location from the start", moments_kip_ft="case -> kip-ft, e.g. {'D': 8.3}")
    def add_point_moment(self, moments_kip_ft: dict, x_ft: float = None, x_in: float = None, from_end: bool = False):
        x = self._point_x(_length(x_ft, x_in, "x", required=True))
        vals = _cases(moments_kip_ft, 12000.0, "moments_kip_ft")
        i = self.doc.add("StructuralModel.PointMoments", type_name="ConcentratedLoad")
        p = f"StructuralModel.PointMoments[{i}]"
        self._s(p + ".Datum", 1 if from_end else 0)
        self._s(p + ".Location", x)
        self._s(p + ".Eccentricity", 0.0)
        self._s(p + ".Orientation", 0)
        self._write_cases(p, vals, True)
        return i

    @op("Change an applied moment (only what is given changes).", index="moment index (0-based)")
    def edit_point_moment(self, index: int, moments_kip_ft: dict = None, x_ft: float = None, x_in: float = None,
                          from_end: bool = None, replace_loads: bool = False):
        self._edit_point("StructuralModel.PointMoments", index, moments_kip_ft, 12000.0, "moments_kip_ft",
                         _length(x_ft, x_in, "x"), from_end, None, None, replace_loads)

    @op("Remove an applied moment.", index="moment index (0-based)")
    def remove_point_moment(self, index: int):
        self.doc.remove(self._item("StructuralModel.PointMoments", index))

    @op("Global load options (only the ones given change).",
        roof_as_live="treat roof loads as live", pattern_live="pattern live loads (cantilevers)",
        self_weight_multiplier="self-weight factor", auto_add_topping_weight="add topping weight automatically",
        contains_torsion="analyse torsion from eccentric loads", include_lateral="include lateral loads")
    def set_load_options(self, roof_as_live: bool = None, pattern_live: bool = None,
                         self_weight_multiplier: float = None, auto_add_topping_weight: bool = None,
                         contains_torsion: bool = None, include_lateral: bool = None):
        sm = "StructuralModel."
        for v, f in ((roof_as_live, "TreatRoofLoadsAsLiveLoads"), (pattern_live, "PatternLiveLoads"),
                     (auto_add_topping_weight, "AutoAddToppingWeight"), (contains_torsion, "ContainsTorsion"),
                     (include_lateral, "IncludeLateralLoads")):
            if v is not None:
                self._s(sm + f, bool(v))
        if self_weight_multiplier is not None:
            self._s(sm + "SelfWeightMultiplier", _range(self_weight_multiplier, "self_weight_multiplier", 0.0, 2.0))

    # ================================================================ supports and handling

    @op("Bearing location and size. offset is from the member end the bearing belongs to "
        "(start bearing from the start, end bearing from the end).",
        end="'start', 'end' or 'both'", offset_in="centre of bearing from that member end",
        length_in="bearing length along the member", width_in="bearing width", support="'pin' or 'fixed'")
    def set_bearing(self, end: str = "both", offset_in: float = None, offset_ft: float = None,
                    length_in: float = None, width_in: float = None, support: str = None):
        ends = {"start": ["StartBearing"], "end": ["EndBearing"], "both": ["StartBearing", "EndBearing"]}.get(end)
        if ends is None:
            raise EbfError("end must be 'start', 'end' or 'both'")
        off = _length(offset_ft, offset_in, "offset")
        ln = _range(length_in, "length_in", 0.5, 48) if length_in is not None else None
        wd = _range(width_in, "width_in", 0.5, 200) if width_in is not None else None
        st = None
        if support is not None:
            st = SUPPORT_TYPES.get(str(support).lower())
            if st is None:
                raise EbfError(f"support must be one of {list(SUPPORT_TYPES)}")
        for b in ends:
            p = "StructuralModel.Bearing." + b
            o = off if off is not None else self._g(p + ".Location.Location")
            bl = ln if ln is not None else self._g(p + ".Length")
            if not 0 <= o < self.length_in / 2 or o + bl / 2 > self.length_in / 2:
                raise EbfError(f"bearing at {o} in ({bl} in long) must lie within half the {self.length_in} in member")
        for b in ends:
            p = "StructuralModel.Bearing." + b
            if off is not None:
                self._s(p + ".Location.Datum", 0 if b == "StartBearing" else 1)
                self._s(p + ".Location.Location", off)
            if ln is not None:
                self._s(p + ".Length", ln)
            if wd is not None:
                self._s(p + ".Width", wd)
            if st is not None:
                self._s(p + ".SupportType", st)

    @op("Stripping / transportation / erection stage: lift points measured from each end.",
        stage="'stripping', 'transportation' or 'erection'", include="analyse this stage",
        left_ft="lift point from the start", right_ft="lift point from the end (default = left)",
        multiplier="dynamic / impact load multiplier", pick_points="2, 3 or 4")
    def set_handling(self, stage: str, include: bool = None, left_ft: float = None, left_in: float = None,
                     right_ft: float = None, right_in: float = None, multiplier: float = None, pick_points: int = None):
        key = HANDLING_STAGES.get(str(stage).lower())
        if key is None:
            raise EbfError(f"stage must be one of {list(HANDLING_STAGES)}")
        p = "StructuralModel.SHOptions." + key
        left = _length(left_ft, left_in, "left")
        right = _length(right_ft, right_in, "right", default=left)
        L = self.length_in
        for v in (left, right):
            if v is not None and not 0 <= v < L / 2:
                raise EbfError(f"lift point {v} in must be within half the member length")
        mult = _range(multiplier, "multiplier", 0.5, 3.0) if multiplier is not None else None
        if pick_points is not None and (isinstance(pick_points, bool) or pick_points not in PICK_POINTS):
            raise EbfError("pick_points must be 2, 3 or 4")
        for v, f in ((left, "LeftLiftLocation"), (right, "RightLiftLocation")):
            if v is not None:
                self._s(f"{p}.{f}", v)
        if include is not None:
            self._s(p + ".IncludeStage", bool(include))
        if mult is not None:
            self._s(p + ".LoadMultiplier", mult)
        if pick_points is not None:
            self._s(p + ".PickPoints", PICK_POINTS[pick_points])

    # ================================================================ dap and ledge

    def _dap_depth_parts(self):
        """(precast height, flange thickness removed when the deck is held back)."""
        H = self.section_height_in()
        tf = self._sec("FlangeThickness", 0.0) if self.section_class == "TBeamSection" else 0.0
        return H, tf

    @op("Dap one or both ends. Eriksson's dap Height is the RECESS height: the notch cut out of the bottom "
        "of the member end (dt_solver/checks/dap.py). The nib that carries the reaction is the remaining depth "
        "above it: nib = section height - recess height (- flange thickness if the deck is held back). Give "
        "recess_height_in, or nib_height_in and it is converted. Turns Eriksson's dap design on.",
        end="'start', 'end' or 'both'", length_in="recess length along the member, from the member end",
        recess_height_in="height of the recess (notch) from the bottom of the member",
        nib_height_in="depth of the nib above the recess (instead of recess_height_in)",
        deck_held_back="flange / deck held back at the dap (its thickness is not part of the nib)",
        load_eccentricity_in="reaction eccentricity", nu_vu="Nu / Vu ratio", ash_cover_in="cover to Ash",
        assumed_bar_diameter_in="assumed bar diameter for the dap design (0 = Eriksson's default)",
        thin_webbed="ThinWebbedMember (thin-webbed member provisions)")
    def set_dap(self, end: str, length_in: float, recess_height_in: float = None, nib_height_in: float = None,
                deck_held_back: bool = False, load_eccentricity_in: float = None, nu_vu: float = None,
                ash_cover_in: float = None, assumed_bar_diameter_in: float = None, thin_webbed: bool = None):
        ends = {"start": ["StartDap"], "end": ["EndDap"], "both": ["StartDap", "EndDap"]}.get(end)
        if ends is None:
            raise EbfError("end must be 'start', 'end' or 'both'")
        if (recess_height_in is None) == (nib_height_in is None):
            raise EbfError("give recess_height_in (Eriksson's dap height, from the bottom) or nib_height_in, not both")
        if not isinstance(deck_held_back, bool):
            raise EbfError("deck_held_back must be true/false")
        H, tf = self._dap_depth_parts()
        top = H - (tf if deck_held_back else 0.0)      # top of the nib
        ln = _range(length_in, "length_in", 1.0, self.length_in / 4)
        if recess_height_in is not None:
            h = _positive(recess_height_in, "recess_height_in")
        else:
            nib = _positive(nib_height_in, "nib_height_in")
            h = top - nib
        if not 0 < h < H - tf:                          # the recess stays in the web, below any flange
            raise EbfError(f"recess height {h:g} in must be between 0 and {H - tf:g} in (section height {H:g} in"
                           + (f" less the {tf:g} in flange" if tf else "")
                           + f"); the nib would be {top - h:g} in deep")
        d = "StructuralModel.Dap."
        extra = []
        if load_eccentricity_in is not None:
            extra.append(("LoadEccentricity", _finite(load_eccentricity_in, "load_eccentricity_in")))
        if nu_vu is not None:
            extra.append(("NuVu", _range(nu_vu, "nu_vu", 0.0, 1.0)))
        if ash_cover_in is not None:
            extra.append(("AshCover", _positive(ash_cover_in, "ash_cover_in", True)))
        if assumed_bar_diameter_in is not None:
            extra.append(("AssumedBarDiameter", _range(assumed_bar_diameter_in, "assumed_bar_diameter_in", 0.0, 2.0)))
        if thin_webbed is not None:
            if not isinstance(thin_webbed, bool):
                raise EbfError("thin_webbed must be true/false")
            extra.append(("ThinWebbedMember", thin_webbed))
        for e in ends:
            self._s(d + e + ".DapEnd", True)
            self._s(d + e + ".Length", ln)
            self._s(d + e + ".Height", h)
            self._s(d + e + ".DeckHeldback", deck_held_back)
        self._s(d + "Dapped", True)
        for k, v in extra:
            self._s(d + k, v)
        return {"recess_height_in": h, "nib_height_in": top - h}

    @op("Remove the dap at one or both ends.", end="'start', 'end' or 'both'")
    def remove_dap(self, end: str = "both"):
        ends = {"start": ["StartDap"], "end": ["EndDap"], "both": ["StartDap", "EndDap"]}.get(end)
        if ends is None:
            raise EbfError("end must be 'start', 'end' or 'both'")
        d = "StructuralModel.Dap."
        for e in ends:
            self._s(d + e + ".DapEnd", False)
            self._s(d + e + ".Length", 0.0)
            self._s(d + e + ".Height", 0.0)
            self._s(d + e + ".DeckHeldback", False)
        self._s(d + "Dapped", bool(self._g(d + "StartDap.DapEnd") or self._g(d + "EndDap.DapEnd")))

    @op("Ledge design options (inverted tees, L beams, spandrels). Only the options given change. Note: the "
        "ledge provisions changed in recent PCI editions; check ledge results independently.",
        options="name -> value: " + ", ".join(LEDGE_FIELDS))
    def set_ledge_options(self, options: dict):
        vals = []
        for k, v in options.items():
            if k not in LEDGE_FIELDS:
                raise EbfError(f"unknown ledge option {k!r}; valid: {list(LEDGE_FIELDS)}")
            f = "StructuralModel.Ledge." + LEDGE_FIELDS[k]
            if isinstance(self._g(f), bool):
                if not isinstance(v, bool):
                    raise EbfError(f"{k} must be true/false")
                vals.append((f, v))
            else:
                v = _positive(v, k, allow_zero=True)
                vals.append((f, v * 1000.0 if k.endswith("_kips") else v))
        for f, v in vals:
            self._s(f, v)

    # ================================================================ criteria

    def _combo_list(self, kind):
        k = {"service": "DesignCriteria.ServiceCombinations", "strength": "DesignCriteria.StrengthCombinations"}.get(kind)
        if k is None:
            raise EbfError("kind must be 'service' or 'strength'")
        return k

    def _combo_index(self, lst, index, label):
        if label is not None:
            for i, c in enumerate(self._g(lst)):
                if c.get("Label") == label:
                    return i
            raise EbfError(f"no combination labelled {label!r} in {lst}")
        if index is None:
            raise EbfError("give index or label")
        return int(parse_path(self._item(lst, index))[-1])

    def _factors(self, factors):
        out = {}
        if factors is None:
            return out
        if not isinstance(factors, dict):
            raise EbfError("factors must be an object of factor name -> value")
        for k, v in factors.items():
            if k not in COMBO_FACTORS:
                raise EbfError(f"unknown load factor {k!r}; valid: {list(COMBO_FACTORS)}")
            out[k] = _range(v, k, -2.0, 3.0)
        return out

    @op("Add a load combination; factors not given are 0 (the new combination does not inherit anything "
        "from existing ones).",
        kind="'service' or 'strength'", label="e.g. '1.2D + 1.6L'", factors="factor name -> value: D L Lr R W E T O H_Max H_Min",
        include="include it in the analysis")
    def add_load_combination(self, kind: str, label: str, factors: dict, include: bool = True):
        lst = self._combo_list(kind)
        f = self._factors(factors)
        if any(c.get("Label") == str(label) for c in self._g(lst)):
            raise EbfError(f"a {kind} combination labelled {label!r} already exists")
        i = self.doc.add(lst, type_name="LoadCombination")
        p = f"{lst}[{i}]"
        for k in COMBO_FACTORS:
            if self.doc.exists(f"{p}.{k}"):
                self._s(f"{p}.{k}", f.get(k, 0.0))
        self._s(p + ".Label", str(label))
        self._s(p + ".IncludeCombination", bool(include))
        return i

    @op("Change a load combination's factors, label or include flag (find it by index or label).")
    def edit_load_combination(self, kind: str, index: int = None, label: str = None, factors: dict = None,
                              include: bool = None, new_label: str = None):
        lst = self._combo_list(kind)
        p = f"{lst}[{self._combo_index(lst, index, label)}]"
        f = self._factors(factors)
        for k, v in f.items():
            self._s(f"{p}.{k}", v)
        if include is not None:
            self._s(p + ".IncludeCombination", bool(include))
        if new_label is not None:
            self._s(p + ".Label", str(new_label))

    @op("Remove a load combination (by index or label).")
    def remove_load_combination(self, kind: str, index: int = None, label: str = None):
        lst = self._combo_list(kind)
        self.doc.remove(f"{lst}[{self._combo_index(lst, index, label)}]")

    @op("Allowable concrete stresses (ACI 318 / PCI; only those given change). Compression as a fraction of "
        "f'c (f'ci at transfer), tension as a multiple of sqrt(f'c) (sqrt(f'ci) at transfer).",
        service_compression_sustained="sustained-load compression, x f'c (e.g. 0.45)",
        service_compression_total="total-load compression, x f'c (e.g. 0.60)",
        service_tension_class_u="class U tension limit, x sqrt(f'c) (e.g. 7.5)",
        service_tension_class_c="class C limit, x sqrt(f'c) (e.g. 12)",
        transfer_compression_ends="transfer compression at the ends of simply supported members, x f'ci",
        transfer_compression_other="transfer compression elsewhere, x f'ci",
        transfer_tension_ends="transfer tension at the ends, x sqrt(f'ci)",
        transfer_tension_other="transfer tension elsewhere, x sqrt(f'ci)",
        transfer_support="'simply_supported' or 'stripping_locations' (support at transfer)",
        transfer_end_zone="'transfer_length' or 'double_transfer_length'",
        deflection_limit="total deflection limit, span / n", live_load_deflection_limit="live-load limit, span / n")
    def set_allowable_stresses(self, service_compression_sustained: float = None,
                               service_compression_total: float = None, service_tension_class_u: float = None,
                               service_tension_class_c: float = None, transfer_compression_ends: float = None,
                               transfer_compression_other: float = None, transfer_tension_ends: float = None,
                               transfer_tension_other: float = None, transfer_support: str = None,
                               transfer_end_zone: str = None, deflection_limit: float = None,
                               live_load_deflection_limit: float = None):
        sr = "DesignCriteria.ServiceabilityRequirements."
        vals = []
        for v, f, lo, hi in (
                (service_compression_sustained, "Service.CompressionSustainedLoad", 0.2, 0.8),
                (service_compression_total, "Service.CompressionTotalLoad", 0.2, 0.8),
                (service_tension_class_u, "Service.TensionClassULimit", 0.0, 15.0),
                (service_tension_class_c, "Service.TensionClassCLimit", 0.0, 15.0),
                (transfer_compression_ends, "Transfer.CompressionEndOfSimplySuported", 0.2, 0.8),
                (transfer_compression_other, "Transfer.CompressionAllOtherLocations", 0.2, 0.8),
                (transfer_tension_ends, "Transfer.TensionEndOfSimplySuported", 0.0, 15.0),
                (transfer_tension_other, "Transfer.TensionAllOtherLocations", 0.0, 15.0),
                (deflection_limit, "DeflectionLimit", 60.0, 2000.0),
                (live_load_deflection_limit, "LLDeflectionLimit", 60.0, 2000.0)):
            if v is not None:
                vals.append((sr + f, _range(v, f.split(".")[-1], lo, hi)))
        for v, f, table, name in ((transfer_support, "Transfer.SupportType", TRANSFER_SUPPORT, "transfer_support"),
                                  (transfer_end_zone, "Transfer.EndZoneLength", TRANSFER_END_ZONE, "transfer_end_zone")):
            if v is not None:
                e = table.get(str(v).lower())
                if e is None:
                    raise EbfError(f"{name} must be one of {list(table)}")
                vals.append((sr + f, e))
        for p, v in vals:
            self._s(p, v)

    @op("Strength reduction (phi) factors; only those given change.", tension="phi, tension-controlled (0.9)",
        compression="phi, compression-controlled (0.65)", shear="phi, shear (0.75)", torsion="phi, torsion (0.75)")
    def set_resistance_factors(self, tension: float = None, compression: float = None, shear: float = None,
                               torsion: float = None):
        rf = "DesignCriteria.ResistanceFactors."
        vals = [(rf + f, _range(v, f.lower(), 0.5, 1.0)) for v, f in
                ((tension, "Tension"), (compression, "Compression"), (shear, "Shear"), (torsion, "Torsion"))
                if v is not None]
        for p, v in vals:
            self._s(p, v)

    @op("Prestress loss parameters (only those given change).",
        method="'pci', 'time_dependent' or 'manual'", initial="manual initial loss fraction (e.g. 0.10)",
        final="manual final (long-term) loss fraction", humidity_pct="relative humidity %",
        release_days="age at release (stripping), days", loading_days="age at loading, days",
        cure="'moist' or 'accelerated'", everywhere="compute losses everywhere (false: midspan only)")
    def set_losses(self, method: str = None, initial: float = None, final: float = None, humidity_pct: float = None,
                   release_days: float = None, loading_days: float = None, cure: str = None, everywhere: bool = None):
        lp = "DesignCriteria.LossParameters."
        vals = []
        if method is not None:
            m = LOSS_METHODS.get(str(method).lower())
            if m is None:
                raise EbfError(f"method must be one of {list(LOSS_METHODS)}")
            vals.append(("LossMethod", m))
        for v, f, nm, lo, hi in ((initial, "ManualInitialLosses", "initial", 0.0, 0.5),
                                 (final, "ManualFinalLosses", "final", 0.0, 0.5),
                                 (humidity_pct, "Humidity", "humidity_pct", 0.0, 100.0),
                                 (release_days, "TimeAtStripping", "release_days", 0.01, 60.0),
                                 (loading_days, "TimeAtLoading", "loading_days", 0.1, 3650.0)):
            if v is not None:
                vals.append((f, _range(v, nm, lo, hi)))
        if cure is not None:
            c = CURE_METHODS.get(str(cure).lower())
            if c is None:
                raise EbfError(f"cure must be one of {list(CURE_METHODS)}")
            vals.append(("CureMethod", c))
        if everywhere is not None:
            vals.append(("LossLocations", 1 if everywhere else 0))
        for f, v in vals:
            self._s(lp + f, v)

    @op("Title-block / project text (design number, job number, ...).",
        fields="name -> text: " + ", ".join(PROJECT_FIELDS))
    def set_project_info(self, fields: dict):
        for k in fields:
            if k not in PROJECT_FIELDS:
                raise EbfError(f"unknown project field {k!r}; valid: {list(PROJECT_FIELDS)}")
        for k, v in fields.items():
            self._s("DesignCriteria.Properties." + PROJECT_FIELDS[k], str(v))

    # ================================================================ batch / reading

    def _item(self, lst, index):
        n = self.doc.list_len(lst)
        if isinstance(index, bool) or not isinstance(index, int) or not -n <= index < n:
            raise EbfError(f"{lst}: index {index!r} out of range (list has {n})")
        return f"{lst}[{index % n}]"

    def apply(self, ops):
        """Run a list of operations (dicts with "op"): high-level ones by name, plus the low-level
        set / add / remove / clear on paths. Returns one result per op. All or nothing: at the first
        error the document is restored and EbfError says which op failed."""
        if not isinstance(ops, list):
            raise EbfError("apply expects a list of operations")
        results = []
        with self.doc.transaction():
            for n, o in enumerate(ops):
                if not isinstance(o, dict):
                    raise EbfError(f"op #{n}: expected an object with an \"op\" key, got {type(o).__name__}")
                o = dict(o)
                name = o.pop("op", None)
                try:
                    results.append(self._apply_one(name, o))
                except EbfError as e:
                    raise EbfError(f"op #{n} ({name}): {e}") from None
                except KeyError as e:
                    raise EbfError(f"op #{n} ({name}): missing key {e}") from None
                except (TypeError, AttributeError) as e:
                    raise EbfError(f"op #{n} ({name}): bad parameters: {e}") from None
        return results

    def _apply_one(self, name, o):
        d = self.doc
        if name in ("set", "add", "remove", "clear") and "path" not in o:
            raise EbfError("missing key 'path'")
        if name == "set":
            if "value" not in o:
                raise EbfError("missing key 'value'")
            d.set(o["path"], o["value"])
            return None
        if name == "add":
            return d.add(o["path"], values=o.get("value") or o.get("values"), index=o.get("index"))
        if name == "remove":
            d.remove(o["path"])
            return None
        if name == "clear":
            d.clear(o["path"])
            return None
        fn = OPS.get(name)
        if fn is None:
            raise EbfError(f"unknown op {name!r} (see `python -m ebf_api schema`)")
        params = list(inspect.signature(fn).parameters)[1:]
        if "value" in o and "value" not in params:
            o[params[0]] = o.pop("value")
        unknown = [k for k in o if k not in params]
        if unknown:
            raise EbfError(f"unknown parameter(s) {unknown}; {name} takes {params}")
        return fn(self, **o)

    # ---- geometry of the steel (dt_solver's layout of Eriksson's inputs)

    def _layout(self):
        """(shape, inside(x, y)) from dt_solver, or (None, None) when it cannot lay the section out."""
        try:
            from dt_solver.ebf_import import shape_from
            from dt_solver.validate import _inside
            shape = shape_from(self._g("ConcreteExtents.TypicalSection"))
            geom = shape.geometry()
        except Exception:
            return None, None

        def inside(x, y):
            return (any(_inside(p, x, y) for p in geom.solids)
                    and not any(_inside(v, x, y) for v in geom.voids))
        return shape, inside

    def _strand_positions(self):
        try:
            from dt_solver.ebf_import import datum_shift, strands_from
            shape, _ = self._layout()
            if shape is None:
                return None
            return [(s.x, s.y) for s in strands_from(self._g("Reinforcement.StrandGroups"), shape,
                                                     datum_shift(self._g("ConcreteExtents.TypicalSection")))]
        except Exception:
            return None

    def _outside_concrete(self):
        """Messages for every strand, rebar and mesh line wire whose centre is outside the concrete
        (positions as Eriksson lays them out, via dt_solver's geometry). Empty if it cannot tell."""
        shape, inside = self._layout()
        if shape is None:
            return []
        try:
            from dt_solver.ebf_import import _height, _spread, _wires, datum_shift
            shift = datum_shift(self._g("ConcreteExtents.TypicalSection"))
        except Exception:
            return []
        out = []
        geom = shape.geometry()
        # width datums as Eriksson takes them (dt_solver README item 31: moved right where a stem stands out on
        # the left)
        H, x0, x1 = geom.ymax, geom.xmin + shift, geom.xmax + shift
        top = None
        try:
            from dt_solver.ebf_import import topping_from
            tp = self._g("ConcreteExtents.Topping", None) or {}
            top = (topping_from(tp, shape, float(self._g("ConcreteExtents.Length")), [])
                   if tp.get("IsIncluded") else None)
        except Exception:
            top = None
        try:
            # Eriksson's own rule (dt_solver README item 24): a strand is analysed only if the concrete reaches
            # d / (2 sqrt 2) beyond its centre on all four sides (the topping's concrete too: a strand in the
            # topping counts in place)
            from dt_solver.ebf_import import strands_from, strands_in_concrete
            st = strands_from(self._g("Reinforcement.StrandGroups"), shape, shift)
            _, dropped = strands_in_concrete(st, shape, top)
            drop = {id(s) for s in dropped}
            flags = [id(s) in drop for s in st]
        except Exception:
            flags = None
        pos = self._strand_positions() or []
        if flags is None:
            # the d / (2 sqrt 2) rule could not be evaluated (e.g. a topping it cannot read): fall back to the
            # centre-in-concrete test, so a strand outside the concrete is still reported
            flags = [not inside(x, y) for x, y in pos]
        sid = 0
        for gi, n in enumerate(self.strand_counts()):
            bad = [k + 1 for k in range(sid, sid + n) if k < len(flags) and flags[k]]
            if bad:
                x, y = pos[bad[0] - 1] if bad[0] - 1 < len(pos) else (float("nan"), float("nan"))
                out.append(f"strand group {gi}: strand(s) {bad} outside the concrete or within d/(2 sqrt 2) of a "
                           f"face, which Eriksson leaves out of its analysis (e.g. x={x:.2f}, y={y:.2f} in)")
            # kept but above the precast (in the haunch or topping): Eriksson analyses them in place only
            up = [k + 1 for k in range(sid, sid + n) if k < len(flags) and not flags[k] and k < len(pos)
                  and pos[k][1] > H + 1e-9]
            if up:
                x, y = pos[up[0] - 1]
                out.append(f"strand group {gi}: strand(s) {up} above the precast, in the topping, which Eriksson "
                           f"analyses in place only, not at release (e.g. x={x:.2f}, y={y:.2f} in)")
            sid += n
        # bars and mesh wires in a composite topping (or haunch) count from the in-place stage on, as Eriksson
        # keeps them (dt_solver README item 30): reported, not as outside the concrete
        try:
            from dt_solver.validate import _inside
            tops = geom.topping_polys(top) if top is not None and top.present else []
        except Exception:
            tops = []
        in_top = lambda x, y: not inside(x, y) and any(_inside(p, x, y) for p in tops)   # noqa: E731
        for i, g in enumerate(self._g("Reinforcement.Rebar")):
            rows, cols = int(g.get("RowQuantity", 1)), int(g.get("ColumnQuantity", 1))
            yb, yt = _height(g["BottomRowLocation"], H), _height(g["TopRowLocation"], H)
            ys = [(yb + yt) / 2] if rows == 1 else _spread(yb, yt, rows)
            lc, rc = g["LeftColumnLocation"], g["RightColumnLocation"]
            xl = x0 + lc["Location"] if lc.get("Datum", 0) == 0 else x1 - lc["Location"]
            xr = x1 - rc["Location"] if rc.get("Datum", 1) == 1 else x0 + rc["Location"]
            xs = [(xl + xr) / 2] if cols == 1 else _spread(xl, xr, cols)
            bad = [(x, y) for y in ys for x in xs if not inside(x, y) and not in_top(x, y)]
            up = [(x, y) for y in ys for x in xs if in_top(x, y)]
            if bad:
                out.append(f"rebar {i}: {len(bad)} of {len(xs) * len(ys)} bars outside the concrete "
                           f"(e.g. x={bad[0][0]:.2f}, y={bad[0][1]:.2f} in)")
            if up:
                out.append(f"rebar {i}: {len(up)} of {len(xs) * len(ys)} bars above the precast, in the topping, "
                           f"which Eriksson analyses from the in-place stage on (e.g. x={up[0][0]:.2f}, "
                           f"y={up[0][1]:.2f} in)")
        for i, m in enumerate(self._g("Reinforcement.Mesh")):
            w = m.get("LineWire") or {}
            a0, a1 = m.get("StartPositionInCrossSection", 0.0), m.get("EndPositionInCrossSection", 0.0)
            if m.get("Orientation", 1) == 1:
                pts = [(x, m.get("Elevation", 0.0)) for x in _wires(x0 + a0, x1 - a1, w.get("Spacing", 0.0))]
            else:
                pts = [(m.get("Elevation", 0.0) + shift, y) for y in _wires(a0, H - a1, w.get("Spacing", 0.0))]
            bad = [(x, y) for x, y in pts if not inside(x, y) and not in_top(x, y)]
            up = [(x, y) for x, y in pts if in_top(x, y)]
            if not pts:
                out.append(f"mesh {i}: no line wires fit between its extents")
            elif bad:
                out.append(f"mesh {i}: {len(bad)} of {len(pts)} line wires outside the concrete "
                           f"(e.g. x={bad[0][0]:.2f}, y={bad[0][1]:.2f} in)")
            if up:
                out.append(f"mesh {i}: {len(up)} of {len(pts)} line wires above the precast, in the topping, "
                           f"which Eriksson analyses from the in-place stage on (e.g. x={up[0][0]:.2f}, "
                           f"y={up[0][1]:.2f} in)")
        return out

    def summary(self):
        """Key inputs as a plain dict (inches / psi / plf as stored, plus ft where noted). Positions
        along the member are from the start (x_in); heights from the bottom."""
        g = self._g
        L = self.length_in
        H, W = self.section_height_in(), self.section_width_in()
        sec = {"type": self.section_type, "class": self.section_class, "height_in": H, "width_in": W}
        for k, f in SECTION_FIELDS.get(self.section_class, {}).items():
            v = self._sec(f, None)
            if v is not None:
                sec[k] = v
        if self.section_class == "InvertedTSection":
            sec["stem_eccentricity_in"] = self._sec("StemEccentricity", None)
        pre = g("DesignCriteria.Concrete.Precast")
        tp = g("ConcreteExtents.Topping")
        tpc = g("DesignCriteria.Concrete.Topping")

        def loc(d):
            return d["Location"] if d.get("Datum", 0) == 0 else L - d["Location"]

        def height(d):
            return d["Location"] if d.get("Datum", 1) == 1 else H - d["Location"]

        def cases(d, scale=1.0):
            return {SHORT_CASE[f]: d[f] / scale for f in LOAD_FIELDS if d.get(f)}

        ranges = self.strand_ranges()
        groups = []
        for i, sg in enumerate(g("Reinforcement.StrandGroups")):
            groups.append({"index": i, "type": sg["_type"], "ids": f"{ranges[i][0]}-{ranges[i][1]}",
                           "first_id": ranges[i][0], "last_id": ranges[i][1], "stored_id": sg.get("ID"),
                           "rows": sg["RowQuantity"],
                           "columns": sg["ColumnQuantity"], "diameter_in": sg["Diameter"],
                           "bottom_in": sg["BottomRowLocation"]["Location"],
                           "bottom_from": "bottom" if sg["BottomRowLocation"].get("Datum", 1) == 1 else "top",
                           "bottom_row_height_in": height(sg["BottomRowLocation"]),
                           "row_spacing_in": sg["RowSpacing"], "pull": sg["PercentPull"],
                           "total_area_in2": sg.get("TotalArea"),
                           "left_in": sg["LeftColumnLocation"]["Location"], "right_in": sg["RightColumnLocation"]["Location"]})
        sm = "StructuralModel."
        sh = g(sm + "SHOptions")
        br = g(sm + "Bearing")
        dap = g(sm + "Dap")
        tr = g("Reinforcement.TransverseReinforcement")
        lp = g("DesignCriteria.LossParameters")
        inv_anchor = {v: k for k, v in ANCHORAGES.items()}
        inv_shape = {v: k for k, v in STIRRUP_SHAPES.items()}
        _, tf = self._dap_depth_parts()

        def dap_end(k):
            e = dap[k]
            top = H - (tf if e.get("DeckHeldback") else 0.0)
            return {"dapped": e["DapEnd"], "length_in": e["Length"], "recess_height_in": e["Height"],
                    "nib_height_in": (top - e["Height"]) if e["DapEnd"] else None,
                    "deck_held_back": e.get("DeckHeldback", False)}

        def zone(i, t):
            st = t["StartLocation"]
            fe = st.get("Datum", 0) == 1
            x0 = L - st["Location"] - t["ZoneLength"] if fe else st["Location"]
            return {"index": i, "size": BAR_OF_ENUM.get(t["BarSize"], t["BarSize"]), "legs": t["Legs"],
                    "area_in2": t.get("Area"), "spacing_in": t["Spacing"], "start_in": st["Location"],
                    "from_end": fe, "length_in": t["ZoneLength"], "quantity": t["Quantity"],
                    "symmetric": t["Symmetric"], "shape": inv_shape.get(t.get("Shape"), t.get("Shape")),
                    "x_from_in": x0, "x_to_in": x0 + t["ZoneLength"],
                    "use_for_shear": t.get("UseForShear"), "use_for_torsion": t.get("UseForInnerTorsion")}

        def wire(w):
            return ("D" if w.get("BarType", 0) == 1 else "W") + f"{round(w['Area'] * 100, 2):g}"
        return {
            "file": self.doc.path,
            "length_in": L, "length_ft": L / 12.0,
            "section": sec,
            "concrete": {"fc_psi": pre["Fc"], "fci_psi": pre["Fci"], "unit_weight_pcf": pre["Wc"],
                         "ec_psi": pre.get("Ec"), "eci_psi": pre.get("Eci"),
                         "concrete_type": {v: k for k, v in CONCRETE_TYPES.items()}.get(pre.get("ConcreteType")),
                         "lambda": pre.get("UserDefinedLambda") if pre.get("LambdaCalculationMethod") == 1
                         else pre.get("CalculatedLambda")},
            "topping": {"included": bool(tp.get("IsIncluded")), "thickness_in": tp.get("MidThickness"),
                        "width_in": tp.get("Width"),
                        "width_method": "calculated" if tp.get("CalculateWidthMethod") == 0 else "user defined",
                        "haunch_width_in": tp.get("HaunchWidth"), "haunch_thickness_in": tp.get("HaunchThickness"),
                        "fc_psi": tpc.get("Fc"), "unit_weight_pcf": tpc.get("Wc")},
            "strand_groups": groups, "strand_count": self.strand_count(),
            "debonding": [{"index": i, "strand_ids": d["StrandIDs"], "start_in": d["StartDebondingLength"],
                           "end_in": d["EndDebondingLength"]} for i, d in enumerate(g("Reinforcement.Debonding"))],
            "draping": [{"index": i, "strand_ids": d["StrandIDs"], "points": d["DrapePoints"],
                         "first_x_in": loc(d["FirstLocation"]), "first_height_in": d["FirstHeight"],
                         "second_x_in": loc(d["SecondLocation"]) if d["DrapePoints"] > 1 else None,
                         "second_height_in": d["SecondHeight"] if d["DrapePoints"] > 1 else None}
                        for i, d in enumerate(g("Reinforcement.Draping"))],
            "rebar": [{"index": i, "size": BAR_OF_ENUM.get(r["Size"], r["Size"]), "rows": r["RowQuantity"],
                       "columns": r["ColumnQuantity"], "area_in2": r["Area"],
                       "bottom_row_height_in": height(r["BottomRowLocation"]),
                       "top_row_height_in": height(r["TopRowLocation"]),
                       "bottom_from": "bottom" if r["BottomRowLocation"].get("Datum", 1) == 1 else "top",
                       "left_in": r["LeftColumnLocation"]["Location"]
                       if r["LeftColumnLocation"].get("Datum", 0) == 0 else W - r["LeftColumnLocation"]["Location"],
                       "right_in": r["RightColumnLocation"]["Location"]
                       if r["RightColumnLocation"].get("Datum", 1) == 1 else W - r["RightColumnLocation"]["Location"],
                       "start_x_in": loc(r["StartPosition"]), "end_x_in": loc(r["EndPosition"]),
                       "start_anchor": inv_anchor.get(r.get("StartCondition")),
                       "end_anchor": inv_anchor.get(r.get("EndCondition"))}
                      for i, r in enumerate(g("Reinforcement.Rebar"))],
            "mesh": [{"index": i, "orientation": "horizontal" if m["Orientation"] == 1 else "vertical",
                      "elevation_in": m["Elevation"], "wire": wire(m["LineWire"]),
                      "line_wire_area_in2": m["LineWire"]["Area"], "spacing_in": m["LineWire"]["Spacing"],
                      "cross_wire": wire(m["CrossWire"]), "cross_spacing_in": m["CrossWire"]["Spacing"],
                      "start_in_section_in": m["StartPositionInCrossSection"],
                      "end_in_section_in": m["EndPositionInCrossSection"],
                      "start_x_in": m["StartPositionDownLength"], "end_x_in": L - m["EndPositionDownLength"],
                      "use_for_flexure": m.get("UseLineWiresPhiMn"), "use_for_av": m.get("UseForAv")}
                     for i, m in enumerate(g("Reinforcement.Mesh"))],
            "stirrups": {"mode": "provided" if tr.get("TransverseMode") == 1 else "required",
                         "zones": [zone(i, t) for i, t in enumerate(tr["TransverseEntity"])]},
            "line_loads": [{"index": i, "id": d.get("ID"), "start_x_in": loc(d["StartLoad"]), "end_x_in": loc(d["EndLoad"]),
                            "start_plf": cases(d["StartLoad"]), "end_plf": cases(d["EndLoad"]),
                            "eccentricity_in": d["StartLoad"].get("Eccentricity", 0.0)}
                           for i, d in enumerate(g(sm + "DistributedLoads"))],
            "point_loads": [{"index": i, "label": c.get("Label"), "x_in": loc(c), "kips": cases(c, 1000.0),
                             "eccentricity_in": c.get("Eccentricity", 0.0)}
                            for i, c in enumerate(g(sm + "ConcentratedLoads"))],
            "point_moments": [{"index": i, "x_in": loc(c), "kip_ft": cases(c, 12000.0),
                               "vertical": c.get("Orientation", 0) == 0}
                              for i, c in enumerate(g(sm + "PointMoments"))],
            "bearings": {e: {"offset_in": br[k]["Location"]["Location"], "x_in": loc(br[k]["Location"]),
                             "length_in": br[k]["Length"], "width_in": br[k]["Width"],
                             "support": {v: s for s, v in SUPPORT_TYPES.items()}.get(br[k].get("SupportType"))}
                         for e, k in (("start", "StartBearing"), ("end", "EndBearing"))},
            "handling": {k: {"include": sh[f]["IncludeStage"], "left_in": sh[f]["LeftLiftLocation"],
                             "right_in": sh[f]["RightLiftLocation"], "multiplier": sh[f]["LoadMultiplier"],
                             "pick_points": {v: n for n, v in PICK_POINTS.items()}.get(sh[f].get("PickPoints"))}
                         for k, f in (("stripping", "StrippingConfiguration"), ("transportation", "HandlingConfiguration"),
                                      ("erection", "ErectionConfiguration"))},
            "dap": {"dapped": bool(dap.get("Dapped")), "load_eccentricity_in": dap.get("LoadEccentricity"),
                    "nu_vu": dap.get("NuVu"), "ash_cover_in": dap.get("AshCover"),
                    "assumed_bar_diameter_in": dap.get("AssumedBarDiameter"),
                    "thin_webbed": dap.get("ThinWebbedMember"),
                    "start": dap_end("StartDap"), "end": dap_end("EndDap")},
            "ledge": {k: g(sm + "Ledge." + f) / (1000.0 if k.endswith("_kips") else 1.0) for k, f in LEDGE_FIELDS.items()},
            "load_options": {"roof_as_live": g(sm + "TreatRoofLoadsAsLiveLoads"), "pattern_live": g(sm + "PatternLiveLoads"),
                             "self_weight_multiplier": g(sm + "SelfWeightMultiplier"),
                             "auto_add_topping_weight": g(sm + "AutoAddToppingWeight"),
                             "contains_torsion": g(sm + "ContainsTorsion")},
            "losses": {"method": {v: k for k, v in LOSS_METHODS.items()}.get(lp["LossMethod"], lp["LossMethod"]),
                       "initial": lp["ManualInitialLosses"], "final": lp["ManualFinalLosses"],
                       "humidity_pct": lp["Humidity"], "release_days": lp["TimeAtStripping"],
                       "loading_days": lp["TimeAtLoading"],
                       "cure": {v: k for k, v in CURE_METHODS.items()}.get(lp.get("CureMethod"))},
            "combinations": {kind: [{"index": i, "label": c["Label"], "include": c["IncludeCombination"],
                                     "factors": {k: c[k] for k in COMBO_FACTORS if c.get(k)}}
                                    for i, c in enumerate(g(path))]
                             for kind, path in (("service", "DesignCriteria.ServiceCombinations"),
                                                ("strength", "DesignCriteria.StrengthCombinations"))},
        }

    def check(self):
        """Engineering sanity warnings (changes nothing): anything outside the member or the concrete
        after span / section changes, inconsistent strand ids, zones, bearings, and the document checks."""
        w = list(self.doc.validate())
        L, n, H = self.length_in, self.strand_count(), self.section_height_in()
        s = self.summary()
        eps = 1e-6
        for lst, what in (("debonding", "debonding"), ("draping", "draping")):
            seen = {}
            for d in s[lst]:
                bad = [i for i in d["strand_ids"] if not 1 <= i <= n]
                if bad:
                    w.append(f"{what}[{d['index']}] names strands {bad} beyond 1..{n}")
                if len(set(d["strand_ids"])) != len(d["strand_ids"]):
                    w.append(f"{what}[{d['index']}] repeats strand ids")
                for i in d["strand_ids"]:
                    if i in seen:
                        w.append(f"strand {i} is in {what}[{seen[i]}] and {what}[{d['index']}]")
                    seen[i] = d["index"]
        for d in s["debonding"]:
            if max(d["start_in"], d["end_in"]) > L / 2 + eps:
                w.append(f"debonding[{d['index']}] longer than half the member")
        for d in s["draping"]:
            for x, h in ((d["first_x_in"], d["first_height_in"]), (d["second_x_in"], d["second_height_in"])):
                if x is not None and not 0 < x < L:
                    w.append(f"draping[{d['index']}] hold-down at {x} in outside the member")
                if h is not None and H and not 0 < h < H:
                    w.append(f"draping[{d['index']}] height {h} in outside the {H} in section")
        for gr in s["strand_groups"]:
            y0 = gr["bottom_row_height_in"]
            top = y0 + (gr["rows"] - 1) * gr["row_spacing_in"]
            if H and (y0 <= 0 or top >= H):
                w.append(f"strand group {gr['index']}: rows {y0:g}..{top:g} in outside the {H:g} in section")
        for r in s["rebar"]:
            if r["end_x_in"] - r["start_x_in"] <= eps:
                w.append(f"rebar {r['index']}: runs from {r['start_x_in']:g} to {r['end_x_in']:g} in "
                         "(zero length or reversed)")
            if r["start_x_in"] < -eps or r["end_x_in"] > L + eps:
                w.append(f"rebar {r['index']}: extends past the member ends")
        for m in s["mesh"]:
            if m["end_x_in"] - m["start_x_in"] <= eps:
                w.append(f"mesh {m['index']}: start / end leave no length")
        for z in s["stirrups"]["zones"]:
            if z["x_from_in"] < -eps or z["x_to_in"] > L + eps:
                w.append(f"stirrup zone {z['index']} ({z['x_from_in']:g}..{z['x_to_in']:g} in) runs past the member ends")
            elif z["symmetric"] and z["start_in"] + z["length_in"] > L / 2 + eps:
                w.append(f"stirrup zone {z['index']} is symmetric but runs past midspan")
            if z["spacing_in"] > 0 and abs((z["quantity"] - 1) * z["spacing_in"] - z["length_in"]) > 1e-3:
                w.append(f"stirrup zone {z['index']}: quantity {z['quantity']} does not match length / spacing + 1")
        for d in s["line_loads"]:
            if d["start_x_in"] < -eps or d["end_x_in"] > L + eps or d["end_x_in"] - d["start_x_in"] <= eps:
                w.append(f"line load {d['index']} ({d['id']}) spans {d['start_x_in']:g}..{d['end_x_in']:g} in, "
                         f"not inside the {L:g} in member")
        ids = [d["id"] for d in s["line_loads"] if d["id"]]
        for dup in sorted({i for i in ids if ids.count(i) > 1}):
            w.append(f"line load label {dup!r} is used more than once")
        for p in s["point_loads"]:
            if not -eps <= p["x_in"] <= L + eps:
                w.append(f"point load {p['index']} at {p['x_in']:g} in outside the member")
        for p in s["point_moments"]:
            if not -eps <= p["x_in"] <= L + eps:
                w.append(f"point moment {p['index']} at {p['x_in']:g} in outside the member")
        for e, b in s["bearings"].items():
            if not 0 <= b["offset_in"] or b["offset_in"] + b["length_in"] / 2 > L / 2 + eps:
                w.append(f"{e} bearing at {b['offset_in']:g} in from its end is not within half the member")
        for k, h in s["handling"].items():
            if h["include"] and max(h["left_in"], h["right_in"]) >= L / 2:
                w.append(f"{k} lift points beyond midspan")
        for e in ("start", "end"):
            dp = s["dap"][e]
            if dp["dapped"] and (dp["nib_height_in"] is None or dp["nib_height_in"] <= 0 or dp["recess_height_in"] <= 0):
                w.append(f"{e} dap: recess height {dp['recess_height_in']:g} in leaves no nib in the {H:g} in section")
            if dp["dapped"] and dp["length_in"] > L / 4:
                w.append(f"{e} dap longer than a quarter of the member")
        tp = s["topping"]
        if tp["included"] and tp["width_method"] == "calculated":
            try:
                want = self._calculated_topping_width()
            except Exception:
                want = None
            if want is not None and abs((tp["width_in"] or 0.0) - want) > 1e-6:
                w.append(f"stored topping width {tp['width_in']:g} in differs from Eriksson's calculated {want:g} in, "
                         "which it uses (top width + min(16t, bay, L/6) centred / min(6t, bay/2, L/12) aligned); "
                         "run set_topping to store it")
        w.extend(self._stale_group_ids())
        w.extend(self._outside_concrete())
        return w
