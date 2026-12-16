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
PICK_POINTS = {2: 0, 3: 1, 4: 2}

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
        "stem_eccentricity_in": "StemEccentricity", "ledge_draft_in": "LedgeDraft"},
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
    """Register a BeamFile method as a high-level operation (for apply() and schema())."""
    def deco(fn):
        fn._op = {"description": description, "params": param_help}
        OPS[fn.__name__] = fn
        return fn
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
             "description": "append a new item to the list at path (cloned from the list's last item, another "
                            "same-type object in the file, or a bundled template) and set the given fields"},
            {"op": "remove", "params": ["path"], "description": "remove the list item at path, e.g. Reinforcement.Rebar[1]"},
            {"op": "clear", "params": ["path"], "description": "remove every item of the list at path"},
        ],
        "units": "along member *_ft or *_in; section/heights *_in; *_psi; *_pcf; line loads plf; point loads kips; "
                 "moments kip_ft",
        "load_cases": {"D": "DeadComposite (superimposed dead)", "Dnc": "DeadNonComposite", "L": "Live",
                       "Lr": "Roof", "E": "Seismic", "W": "Pressure (wind)", "Ws": "Suction (wind)",
                       "Topping": "Topping"},
        "bar_sizes": list(BAR_SIZES), "strand_diameters_in": sorted({0.375, 0.438, 0.5, 0.52, 0.563, 0.6, 0.7}),
        "section_dimensions": {k: list(v) for k, v in SECTION_FIELDS.items()},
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
            return self._sec("StemHeight") + max(self._sec("FlangeLeftThickness"), self._sec("FlangeRightThickness"))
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
        if t in ("TBeamSection", "InvertedTSection"):
            return self._sec("FlangeWidth")
        if t == "SpandrelSection":
            return self._sec("StemThickness") + self._sec("FlangeWidth")
        if t == "HollowCoreSection":
            return self._sec("SlabWidth")
        if t == "StadiumRiserSection":
            return int(self._sec("NumberOfRises")) * self._sec("DeckLength") + self._sec("LegWidth")
        return self._g("ConcreteExtents.TypicalSection.SectionProperties.BoundingBox.Width", None)

    # ================================================================ geometry

    @op("Set the member length (span between member ends) in feet. Bearings, lifts and loads measured "
        "from the end follow the end; check drape points, stirrup zones and loads measured from the start.",
        value="new length, ft")
    def set_span_ft(self, value: float):
        self.set_length_in(_positive(value, "span_ft") * 12.0)

    @op("Set the member length in inches.", value="new length, in")
    def set_length_in(self, value: float):
        v = _positive(value, "length_in")
        if not 60.0 <= v <= 2400.0:
            raise EbfError(f"length {v} in is outside 5 ft .. 200 ft")
        self._s("ConcreteExtents.Length", v)

    @op("Change cross-section dimensions of the file's section type (only the dimensions given change). "
        "See schema['section_dimensions'] for the names per type. For tees with centred stems the first "
        "stem location is recomputed.",
        dims="dimension name -> value, e.g. {'stem_height_in': 26, 'flange_width_in': 120}")
    def set_section(self, dims: dict):
        t = self.section_class
        fields = SECTION_FIELDS.get(t)
        if fields is None:
            raise EbfError(f"section type {t} has no editable dimensions in this API")
        unknown = [k for k in dims if k not in fields]
        if unknown:
            raise EbfError(f"{t}: unknown dimension(s) {unknown}; valid: {list(fields)}")
        base = "ConcreteExtents.TypicalSection."
        for k, v in dims.items():
            key = self._sec_key(fields[k])
            if k in ENUM_WORDS:
                v = ENUM_WORDS[k].get(str(v).lower(), v)
                if v not in ENUM_WORDS[k].values():
                    raise EbfError(f"{k} must be one of {list(ENUM_WORDS[k])}")
            elif k in ("stem_count", "core_count", "rises"):
                v = _count(v, k)
            elif k in ("center_stems", "center_stem"):
                if not isinstance(v, bool):
                    raise EbfError(f"{k} must be true/false")
            elif k in ("deck_slope", "leg_slope"):
                v = _finite(v, k)
            elif k in ("stem_eccentricity_in", "stem_location_in", "first_stem_in", "ledge_draft_in", "flange_draft_in"):
                v = _finite(v, k)
            else:
                v = _positive(v, k, allow_zero=k in ("core_depth_in",))
            self._s(base + key, v)
        self._check_section()

    def _check_section(self):
        t = self.section_class
        base = "ConcreteExtents.TypicalSection."
        if t == "TBeamSection":
            n, w, s = int(self._sec("StemQuantity")), self._sec("FlangeWidth"), self._sec("StemSpacing")
            if self._sec("CenterLegs"):
                self._s(base + "FirstStemLocation", (w - (n - 1) * s) / 2.0 if n > 1 else w / 2.0)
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
            if self._sec("StemWidth") > self._sec("FlangeWidth"):
                raise EbfError("stem wider than the flange")

    # ================================================================ concrete

    @op("Set precast concrete strengths and unit weight. Ec / Eci are recomputed (ACI 33 wc^1.5 sqrt f'c, "
        "rounded to 10 psi, as Eriksson does) unless given or recompute_modulus is false.",
        fc_psi="28-day f'c", fci_psi="release f'ci", unit_weight_pcf="wc", ec_psi="Ec override",
        eci_psi="Eci override", recompute_modulus="recompute Ec/Eci from f'c and wc")
    def set_concrete(self, fc_psi: float = None, fci_psi: float = None, unit_weight_pcf: float = None,
                     ec_psi: float = None, eci_psi: float = None, recompute_modulus: bool = True):
        p = "DesignCriteria.Concrete.Precast."
        fc = _range(fc_psi, "fc_psi", 2500, 20000) if fc_psi is not None else self._g(p + "Fc")
        fci = _range(fci_psi, "fci_psi", 1500, 20000) if fci_psi is not None else self._g(p + "Fci")
        wc = _range(unit_weight_pcf, "unit_weight_pcf", 90, 160) if unit_weight_pcf is not None else self._g(p + "Wc")
        if fci > fc:
            raise EbfError(f"f'ci {fci} psi exceeds f'c {fc} psi")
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
        thickness_in="topping thickness", width_in="effective topping width (default: keep, or the section width)",
        fc_psi="topping f'c", unit_weight_pcf="topping wc", haunch_thickness_in="haunch thickness",
        haunch_width_in="haunch width", alignment="left / center / right", add_weight="add the topping weight to the dead load")
    def set_topping(self, thickness_in: float, width_in: float = None, fc_psi: float = None,
                    unit_weight_pcf: float = None, haunch_thickness_in: float = None, haunch_width_in: float = None,
                    alignment: str = None, add_weight: bool = True):
        t = "ConcreteExtents.Topping."
        th = _range(thickness_in, "thickness_in", 0.5, 12)
        for k in ("StartThickness", "MidThickness", "EndThickness"):
            self._s(t + k, th)
        self._s(t + "ToppingType", 1)
        self._s(t + "IsIncluded", True)
        if width_in is not None:
            self._s(t + "Width", _positive(width_in, "width_in"))
            self._s(t + "CalculateWidthMethod", 1)
        elif not self._g(t + "Width"):
            self._s(t + "Width", float(self.section_width_in() or 0.0))
            self._s(t + "CalculateWidthMethod", 1)
        if haunch_thickness_in is not None:
            self._s(t + "HaunchThickness", _positive(haunch_thickness_in, "haunch_thickness_in", True))
        if haunch_width_in is not None:
            self._s(t + "HaunchWidth", _positive(haunch_width_in, "haunch_width_in", True))
        if alignment is not None:
            al = {"left": 0, "center": 1, "centre": 1, "right": 2}.get(str(alignment).lower())
            if al is None:
                raise EbfError("alignment must be left, center or right")
            self._s(t + "ToppingAlignment", al)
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

    def _renumber_groups(self):
        start = 1
        for i, n in enumerate(self.strand_counts()):
            p = f"Reinforcement.StrandGroups[{i}].ID"
            cur = self._g(p, None)
            if cur is None or (cur and not re.fullmatch(r"\d+-\d+", str(cur))):
                start += n
                continue
            self._s(p, f"{start}-{start + n - 1}")
            start += n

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

    def _strand_fields(self, path, is_dt, rows, columns, diameter_in, bottom_in, row_spacing_in, left_in,
                       right_in, pull, bottom_from):
        H = self.section_height_in()
        if rows is not None:
            self._s(path + ".RowQuantity", _count(rows, "rows"))
        if columns is not None:
            self._s(path + ".ColumnQuantity", _count(columns, "columns"))
        if diameter_in is not None:
            d, enum, _ = _strand(diameter_in)
            self._s(path + ".Diameter", d)
            self._s(path + ".StrandDiameter", enum)
        if bottom_from is not None:
            if bottom_from not in ("bottom", "top"):
                raise EbfError("bottom_from must be 'bottom' or 'top'")
            self._s(path + ".BottomRowLocation.Datum", 1 if bottom_from == "bottom" else 0)
        if bottom_in is not None:
            self._s(path + ".BottomRowLocation.Location", _positive(bottom_in, "bottom_in"))
        if row_spacing_in is not None:
            self._s(path + ".RowSpacing", _positive(row_spacing_in, "row_spacing_in"))
        if pull is not None:
            self._s(path + ".PercentPull", _range(pull, "pull", 0.01, 0.85))
        W = self.section_width_in()
        if left_in is not None:
            self._s(path + ".LeftColumnLocation.Datum", 0)
            self._s(path + ".LeftColumnLocation.Location", _positive(left_in, "left_in", True))
        if right_in is not None:
            self._s(path + ".RightColumnLocation.Datum", 1)
            self._s(path + ".RightColumnLocation.Location", _positive(right_in, "right_in", True))
        g = self._g(path)
        if not is_dt and int(g["ColumnQuantity"]) == 1 and left_in is not None and right_in is None and W:
            self._s(path + ".RightColumnLocation.Datum", 1)        # one column: both edges name the same x
            self._s(path + ".RightColumnLocation.Location", W - left_in)
        # area of the whole group, as Eriksson stores it
        g = self._g(path)
        _, _, area = _strand(g["Diameter"])
        n = int(g["RowQuantity"]) * int(g["ColumnQuantity"]) * (2 if is_dt else 1)
        self._s(path + ".TotalArea", round(n * area, 6))
        # geometry checks
        y0 = g["BottomRowLocation"]["Location"]
        y0 = H - y0 if g["BottomRowLocation"]["Datum"] == 0 and H else y0
        top = y0 + (int(g["RowQuantity"]) - 1) * g["RowSpacing"]
        if H and (y0 <= 0 or top >= H):
            raise EbfError(f"strand rows from {y0:.2f} to {top:.2f} in are outside the {H:.2f} in section")
        if not is_dt and W:
            xl = g["LeftColumnLocation"]["Location"] if g["LeftColumnLocation"]["Datum"] == 0 else W - g["LeftColumnLocation"]["Location"]
            xr = W - g["RightColumnLocation"]["Location"] if g["RightColumnLocation"]["Datum"] == 1 else g["RightColumnLocation"]["Location"]
            if xl < 0 or xr > W or (int(g["ColumnQuantity"]) > 1 and xr <= xl):
                raise EbfError(f"strand columns from x={xl:.2f} to {xr:.2f} in do not fit the {W:.2f} in width")

    @op("Add a strand group. Double tees: rows x columns per stem, placed at the stems (left/right ignored). "
        "Other sections: columns spread evenly from left_in (from the left edge) to right_in (from the right edge). "
        "Strand IDs of later groups shift; debonding and draping are kept on the same strands.",
        rows="number of rows", columns="number of columns (per stem for tees)", diameter_in="0.375 .. 0.7",
        bottom_in="bottom row height", row_spacing_in="spacing between rows", left_in="first column from the left edge",
        right_in="last column from the right edge", pull="fraction of fpu (e.g. 0.75)",
        bottom_from="'bottom' (default) or 'top': datum of bottom_in", index="insert position (default: last)")
    def add_strand_group(self, rows: int, bottom_in: float, columns: int = 1, diameter_in: float = 0.5,
                         row_spacing_in: float = 2.0, left_in: float = None, right_in: float = None,
                         pull: float = 0.75, bottom_from: str = "bottom", index: int = None):
        is_dt = self.section_class == "TBeamSection"
        if not is_dt and left_in is None:
            raise EbfError("left_in is required for this section type")
        if not is_dt and columns > 1 and right_in is None:
            raise EbfError("right_in is required when columns > 1")
        old = self.strand_counts()
        tname = "DoubleTStrand" if is_dt else "StrandGroup"
        obj = self.doc.new_object(None, tname)
        n = len(old)
        idx = n if index is None else (index + n + 1 if index < 0 else index)
        if not 0 <= idx <= n:
            raise EbfError(f"index {index} out of range")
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
        self._strand_fields(path, is_dt, rows, columns, diameter_in, bottom_in, row_spacing_in, left_in,
                            right_in if (right_in is not None or columns > 1) else None, pull, bottom_from)
        if self._g(path + ".ID", None) is not None:
            self._s(path + ".ID", "1-1")   # placeholder, renumbered below
        new = self.strand_counts()
        # shift ids of the groups after the new one
        self._remap_inserted(old, new, idx)
        self._renumber_groups()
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
        "ids of strands that no longer exist are dropped.",
        index="group index (0-based)")
    def edit_strand_group(self, index: int, rows: int = None, columns: int = None, diameter_in: float = None,
                          bottom_in: float = None, row_spacing_in: float = None, left_in: float = None,
                          right_in: float = None, pull: float = None, bottom_from: str = None):
        path = self._item("Reinforcement.StrandGroups", index)
        is_dt = short_type(self.doc.type_of(path)) == "DoubleTStrand"
        old = self.strand_counts()
        g0 = self._g(path)
        self._strand_fields(path, is_dt, rows, columns, diameter_in, bottom_in, row_spacing_in,
                            None if is_dt else left_in, None if is_dt else right_in, pull, bottom_from)
        g1 = self._g(path)
        i = int(parse_path(path)[-1])
        self._remap_strand_ids(old, self.strand_counts(), reshaped=(
            i, int(g0["RowQuantity"]), int(g0["ColumnQuantity"]), int(g1["RowQuantity"]), int(g1["ColumnQuantity"]),
            2 if is_dt else 1))
        self._renumber_groups()

    @op("Remove a strand group; its debonding / draping ids are dropped and later ids shift down.",
        index="group index (0-based)")
    def remove_strand_group(self, index: int):
        path = self._item("Reinforcement.StrandGroups", index)
        old = self.strand_counts()
        i = int(parse_path(path)[-1])
        self.doc.remove(path)
        self._remap_strand_ids(old, self.strand_counts(), removed=i)
        self._renumber_groups()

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
        if not ids:
            raise EbfError(f"{what}: strand_ids is empty")
        bad = [i for i in ids if isinstance(i, bool) or not isinstance(i, int) or not 1 <= i <= n]
        if bad:
            raise EbfError(f"{what}: strand ids {bad} not in 1..{n}")
        if len(set(ids)) != len(ids):
            raise EbfError(f"{what}: repeated strand ids")
        return [int(i) for i in ids]

    @op("Debond strands (shield them) from each end. Strand ids are Eriksson's numbers "
        "(row by row, group by group; a double-tee group numbers both stems).",
        strand_ids="list of strand ids", length_ft="debonded length at the start (also at the end unless given)",
        end_length_ft="debonded length at the end")
    def add_debonding(self, strand_ids: list, length_ft: float = None, length_in: float = None,
                      end_length_ft: float = None, end_length_in: float = None):
        ids = self._check_ids(list(strand_ids), "add_debonding")
        taken = {i for d in self._g("Reinforcement.Debonding") for i in d["StrandIDs"]}
        if taken & set(ids):
            raise EbfError(f"strands {sorted(taken & set(ids))} are already debonded; edit or remove that entry")
        s = _length(length_ft, length_in, "length", required=True)
        e = _length(end_length_ft, end_length_in, "end_length", default=s)
        for v, nm in ((s, "length"), (e, "end_length")):
            if not 0 <= v <= self.length_in / 2:
                raise EbfError(f"{nm} {v} in must be within half the member length")
        i = self.doc.add("Reinforcement.Debonding", type_name="Debonding")
        p = f"Reinforcement.Debonding[{i}]"
        self._s(p + ".StartDebondingLength", s)
        self._s(p + ".EndDebondingLength", e)
        self._s(p + ".StrandIDs", ids)
        return i

    @op("Remove one debonding entry.", index="entry index (0-based)")
    def remove_debonding(self, index: int):
        self.doc.remove(self._item("Reinforcement.Debonding", index))

    @op("Remove all debonding.")
    def clear_debonding(self):
        self.doc.clear("Reinforcement.Debonding")

    # ---- draping

    @op("Drape (harp) strands: one or two hold-down points; heights are the strand height above the bottom "
        "at the hold-down. The strands keep their group position at the member ends.",
        strand_ids="strand ids to drape", first_ft="first hold-down from the start", first_height_in="strand height there",
        second_ft="second hold-down from the start (two-point drape)", second_height_in="strand height there")
    def add_drape(self, strand_ids: list, first_height_in: float, first_ft: float = None, first_in: float = None,
                  second_ft: float = None, second_in: float = None, second_height_in: float = None):
        ids = self._check_ids(list(strand_ids), "add_drape")
        taken = {i for d in self._g("Reinforcement.Draping") for i in d["StrandIDs"]}
        if taken & set(ids):
            raise EbfError(f"strands {sorted(taken & set(ids))} are already draped")
        L, H = self.length_in, self.section_height_in()
        x1 = _length(first_ft, first_in, "first", required=True)
        x2 = _length(second_ft, second_in, "second")
        pts = [(x1, first_height_in)] + ([(x2, second_height_in if second_height_in is not None else first_height_in)]
                                         if x2 is not None else [])
        for x, h in pts:
            if not 0 < x < L:
                raise EbfError(f"hold-down at {x} in is not inside the {L} in member")
            h = _positive(h, "height_in")
            if H and h >= H:
                raise EbfError(f"drape height {h} in is above the {H} in section")
        i = self.doc.add("Reinforcement.Draping", type_name="StrandDraping")
        p = f"Reinforcement.Draping[{i}]"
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
        else:
            self._s(p + ".SecondLocation.Location", 0.0)
            self._s(p + ".SecondHeight", 0.0)
        self._s(p + ".StrandIDs", ids)
        return i

    @op("Remove one drape entry.", index="entry index (0-based)")
    def remove_drape(self, index: int):
        self.doc.remove(self._item("Reinforcement.Draping", index))

    # ================================================================ mild steel

    def _update_contains_mild(self):
        has = self.doc.list_len("Reinforcement.Rebar") > 0 or self.doc.list_len("Reinforcement.Mesh") > 0
        self._s("Reinforcement.ContainsMild", has)

    @op("Add a longitudinal rebar group: rows spread from bottom_in to top_in (one row sits at bottom_in), "
        "columns from left_in (from the left edge) to right_in (from the right edge; one column sits at left_in), "
        "running from start (measured from the member start) to end (measured from the member end).",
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
        key, (enum, dia, area) = _bar(size)
        rows, columns = _count(rows, "rows"), _count(columns, "columns")
        H, W, L = self.section_height_in(), self.section_width_in(), self.length_in
        if bottom_from not in ("bottom", "top") or top_from not in ("bottom", "top"):
            raise EbfError("bottom_from / top_from must be 'bottom' or 'top'")
        yb = _positive(bottom_in, "bottom_in", True)
        yb_abs = yb if bottom_from == "bottom" else H - yb
        if rows == 1 and top_in is None:
            top_in, top_from = (H - yb_abs, "top")
        if top_in is None:
            raise EbfError("top_in is required when rows > 1")
        yt_abs = top_in if top_from == "bottom" else H - top_in
        if columns == 1 and right_in is None:
            right_in = W - left_in
        if right_in is None:
            raise EbfError("right_in is required when columns > 1")
        for y in (yb_abs, yt_abs):
            if not 0 < y < H:
                raise EbfError(f"bar height {y} in is outside the {H} in section")
        if not 0 <= left_in <= W or not 0 <= right_in <= W:
            raise EbfError(f"bar columns outside the {W} in width")
        s = _length(start_ft, start_in, "start", default=2.0)
        e = _length(end_ft, end_in, "end", default=2.0)
        if s < 0 or e < 0 or s + e >= L:
            raise EbfError(f"bar from {s} in (start) to {e} in (from the end) does not fit the {L} in member")
        anchors = []
        for a in (start_anchor, end_anchor):
            if str(a).lower() not in ANCHORAGES:
                raise EbfError(f"anchorage {a!r} not one of {list(ANCHORAGES)}")
            anchors.append(ANCHORAGES[str(a).lower()])
        i = self.doc.add("Reinforcement.Rebar", type_name="Rebar")
        p = f"Reinforcement.Rebar[{i}]"
        vals = {"Size": enum, "Diameter": dia, "Area": area, "RowQuantity": rows, "ColumnQuantity": columns,
                "BottomRowLocation.Datum": 1 if bottom_from == "bottom" else 0, "BottomRowLocation.Location": yb,
                "TopRowLocation.Datum": 1 if top_from == "bottom" else 0, "TopRowLocation.Location": float(top_in),
                "LeftColumnLocation.Datum": 0, "LeftColumnLocation.Location": float(left_in),
                "RightColumnLocation.Datum": 1, "RightColumnLocation.Location": float(right_in),
                "StartPosition.Datum": 0, "StartPosition.Location": s, "EndPosition.Datum": 1, "EndPosition.Location": e,
                "StartCondition": anchors[0], "EndCondition": anchors[1]}
        for k, v in vals.items():
            self._s(f"{p}.{k}", v)
        self._update_contains_mild()
        return i

    @op("Remove a rebar group.", index="group index (0-based)")
    def remove_rebar(self, index: int):
        self.doc.remove(self._item("Reinforcement.Rebar", index))
        self._update_contains_mild()

    @op("Add welded wire mesh. Horizontal mesh: line wires across the width at elevation_in. Vertical mesh: "
        "line wires up a stem whose centre is at x = elevation_in.",
        orientation="'horizontal' or 'vertical'", elevation_in="height (horizontal) or x of the stem (vertical)",
        wire="line wire size, e.g. D4 or W2.9", spacing_in="line wire spacing", cross_wire="cross wire size",
        cross_spacing_in="cross wire spacing", start_in_section_in="clear distance from the left edge / bottom",
        end_in_section_in="clear distance from the right edge / top", start_ft="mesh start, from the member start",
        end_ft="mesh end, back from the member end", use_for_flexure="count line wires in phiMn",
        use_for_av="count as shear reinforcement")
    def add_mesh(self, orientation: str, elevation_in: float, spacing_in: float, wire: str = "D4",
                 cross_wire: str = None, cross_spacing_in: float = None, start_in_section_in: float = 0.0,
                 end_in_section_in: float = 0.0, start_ft: float = None, start_in: float = None,
                 end_ft: float = None, end_in: float = None, use_for_flexure: bool = True, use_for_av: bool = False):
        o = {"horizontal": 1, "vertical": 0}.get(str(orientation).lower())
        if o is None:
            raise EbfError("orientation must be 'horizontal' or 'vertical'")
        a, d, bt = _wire(wire)
        ca, cd, cbt = _wire(cross_wire or wire)
        sp = _positive(spacing_in, "spacing_in")
        csp = _positive(cross_spacing_in if cross_spacing_in is not None else sp, "cross_spacing_in")
        lim = self.section_height_in() if o == 1 else self.section_width_in()
        if lim and not 0 < elevation_in < lim:
            raise EbfError(f"elevation {elevation_in} in outside the section")
        s = _length(start_ft, start_in, "start", default=0.0)
        e = _length(end_ft, end_in, "end", default=0.0)
        if s < 0 or e < 0 or s + e >= self.length_in:
            raise EbfError("mesh start / end do not fit the member")
        i = self.doc.add("Reinforcement.Mesh", type_name="Mesh")
        p = f"Reinforcement.Mesh[{i}]"
        vals = {"Orientation": o, "Elevation": float(elevation_in), "BarType": bt,
                "LineWire.Area": a, "LineWire.Diameter": d, "LineWire.BarType": bt, "LineWire.Spacing": sp,
                "CrossWire.Area": ca, "CrossWire.Diameter": cd, "CrossWire.BarType": cbt, "CrossWire.Spacing": csp,
                "StartPositionInCrossSection": _positive(start_in_section_in, "start_in_section_in", True),
                "EndPositionInCrossSection": _positive(end_in_section_in, "end_in_section_in", True),
                "StartPositionDownLength": s, "EndPositionDownLength": e,
                "UseLineWiresPhiMn": bool(use_for_flexure), "UseForAv": bool(use_for_av)}
        for k, v in vals.items():
            self._s(f"{p}.{k}", v)
        self._update_contains_mild()
        return i

    @op("Remove a mesh.", index="mesh index (0-based)")
    def remove_mesh(self, index: int):
        self.doc.remove(self._item("Reinforcement.Mesh", index))
        self._update_contains_mild()

    # ---- stirrups

    @op("Add a stirrup (transverse reinforcement) zone and switch Eriksson to 'Av provided'. Quantity follows "
        "Eriksson: length / spacing + 1. symmetric=true mirrors the zone at the other end.",
        size="#3 .. #11", legs="legs per stirrup set (all webs)", spacing_in="spacing",
        start_ft="zone start (from the start, or from the end with from_end)", length_ft="zone length",
        quantity="number of stirrups (instead of a length)", symmetric="mirror at the other end",
        shape="vertical / closed / u_open_up / ...", from_end="measure start from the member end",
        use_for_shear="use in shear", use_for_torsion="use for torsion (inner and outer)")
    def add_stirrup_zone(self, size: str, spacing_in: float, legs: int = 2, start_ft: float = None,
                         start_in: float = None, length_ft: float = None, length_in: float = None,
                         quantity: int = None, symmetric: bool = True, shape: str = "vertical",
                         from_end: bool = False, use_for_shear: bool = True, use_for_torsion: bool = False):
        key, (enum, dia, area) = _bar(size)
        legs = _count(legs, "legs")
        sp = _range(spacing_in, "spacing_in", 1.0, 48.0)
        start = _length(start_ft, start_in, "start", default=2.0)
        zl = _length(length_ft, length_in, "length")
        if zl is None and quantity is None:
            raise EbfError("give length_ft / length_in or quantity")
        if zl is None:
            zl = (_count(quantity, "quantity") - 1) * sp
        if str(shape).lower() not in STIRRUP_SHAPES:
            raise EbfError(f"shape must be one of {list(STIRRUP_SHAPES)}")
        L = self.length_in
        if start < 0 or start + zl > L + 1e-6 or (symmetric and start + zl > L / 2 + 1e-6):
            raise EbfError(f"zone {start}..{start + zl} in does not fit the {L} in member"
                           + (" (symmetric zones must end by midspan)" if symmetric else ""))
        i = self.doc.add("Reinforcement.TransverseReinforcement.TransverseEntity", type_name="TransverseReinforcementEntity")
        p = f"Reinforcement.TransverseReinforcement.TransverseEntity[{i}]"
        vals = {"BarSize": enum, "_barArea": area, "Area": round(area * legs, 6), "Legs": legs, "Spacing": sp,
                "ZoneLength": zl, "Quantity": int(round(zl / sp)) + 1,
                "StartLocation.Datum": 1 if from_end else 0, "StartLocation.Location": start,
                "Symmetric": bool(symmetric), "Shape": STIRRUP_SHAPES[str(shape).lower()],
                "UseForShear": bool(use_for_shear), "UseForInnerTorsion": bool(use_for_torsion),
                "UseForOuterTorsion": bool(use_for_torsion)}
        for k, v in vals.items():
            if self.doc.exists(f"{p}.{k}"):
                self._s(f"{p}.{k}", v)
        self._s("Reinforcement.TransverseReinforcement.TransverseMode", 1)
        return i

    @op("Remove a stirrup zone.", index="zone index (0-based)")
    def remove_stirrup_zone(self, index: int):
        self.doc.remove(self._item("Reinforcement.TransverseReinforcement.TransverseEntity", index))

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

    @op("Add a line load from start to end (default the full member).",
        loads_plf="case -> plf at the start", end_loads_plf="case -> plf at the end (default = start)",
        start_ft="start, from the member start", end_ft="end, from the member start (default: member end)",
        eccentricity_in="eccentricity (torsion)", label="ID shown in Eriksson (default L<n>)")
    def add_line_load(self, loads_plf: dict, end_loads_plf: dict = None, start_ft: float = None,
                      start_in: float = None, end_ft: float = None, end_in: float = None,
                      eccentricity_in: float = 0.0, label: str = None):
        L = self.length_in
        x0 = _length(start_ft, start_in, "start", default=0.0)
        x1 = _length(end_ft, end_in, "end")
        if not 0 <= x0 < L or (x1 is not None and not x0 < x1 <= L + 1e-6):
            raise EbfError(f"line load {x0}..{x1} in is not inside the {L} in member")
        s = _cases(loads_plf, 1.0, "loads_plf")
        e = _cases(end_loads_plf, 1.0, "end_loads_plf") if end_loads_plf is not None else s
        n = self.doc.list_len("StructuralModel.DistributedLoads")
        i = self.doc.add("StructuralModel.DistributedLoads", type_name="DistributedLoad")
        p = f"StructuralModel.DistributedLoads[{i}]"
        self._s(p + ".StartLoad.Datum", 0)
        self._s(p + ".StartLoad.Location", x0)
        if x1 is None or abs(x1 - L) < 1e-6:
            self._s(p + ".EndLoad.Datum", 1)
            self._s(p + ".EndLoad.Location", 0.0)
        else:
            self._s(p + ".EndLoad.Datum", 0)
            self._s(p + ".EndLoad.Location", x1)
        for end in ("StartLoad", "EndLoad"):
            self._s(f"{p}.{end}.Eccentricity", _finite(eccentricity_in, "eccentricity_in"))
            self._s(f"{p}.{end}.Orientation", 0)
        self._s(p + ".Orientation", 0)
        self._s(p + ".LoadType", 0)
        self._write_cases(p + ".StartLoad", s, True)
        self._write_cases(p + ".EndLoad", e, True)
        self._s(p + ".ID", label if label is not None else f"L{n + 1}")
        return i

    @op("Remove a line load.", index="line load index (0-based)")
    def remove_line_load(self, index: int):
        self.doc.remove(self._item("StructuralModel.DistributedLoads", index))

    @op("Add a concentrated (point) load.", x_ft="location, from the start (or the end with from_end)",
        loads_kips="case -> kips, e.g. {'D': 2, 'L': 4}", eccentricity_in="eccentricity (torsion)",
        from_end="measure x from the member end")
    def add_point_load(self, loads_kips: dict, x_ft: float = None, x_in: float = None,
                       eccentricity_in: float = 0.0, from_end: bool = False, label: str = ""):
        x = _length(x_ft, x_in, "x", required=True)
        if not 0 <= x <= self.length_in:
            raise EbfError(f"point load at {x} in is outside the member")
        vals = _cases(loads_kips, 1000.0, "loads_kips")
        i = self.doc.add("StructuralModel.ConcentratedLoads", type_name="ConcentratedLoad")
        p = f"StructuralModel.ConcentratedLoads[{i}]"
        self._s(p + ".Datum", 1 if from_end else 0)
        self._s(p + ".Location", x)
        self._s(p + ".Eccentricity", _finite(eccentricity_in, "eccentricity_in"))
        self._s(p + ".Orientation", 0)
        self._s(p + ".Label", str(label))
        self._write_cases(p, vals, True)
        return i

    @op("Remove a point load.", index="point load index (0-based)")
    def remove_point_load(self, index: int):
        self.doc.remove(self._item("StructuralModel.ConcentratedLoads", index))

    @op("Add an applied (vertical-plane) moment; positive values as Eriksson (stored in lb-in).",
        x_ft="location from the start", moments_kip_ft="case -> kip-ft, e.g. {'D': 8.3}")
    def add_point_moment(self, moments_kip_ft: dict, x_ft: float = None, x_in: float = None, from_end: bool = False):
        x = _length(x_ft, x_in, "x", required=True)
        if not 0 <= x <= self.length_in:
            raise EbfError(f"moment at {x} in is outside the member")
        vals = _cases(moments_kip_ft, 12000.0, "moments_kip_ft")
        i = self.doc.add("StructuralModel.PointMoments", type_name="ConcentratedLoad")
        p = f"StructuralModel.PointMoments[{i}]"
        self._s(p + ".Datum", 1 if from_end else 0)
        self._s(p + ".Location", x)
        self._s(p + ".Eccentricity", 0.0)
        self._s(p + ".Orientation", 0)
        self._write_cases(p, vals, True)
        return i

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
        for b in ends:
            p = "StructuralModel.Bearing." + b
            if off is not None:
                if not 0 <= off < self.length_in / 2:
                    raise EbfError(f"bearing offset {off} in must be under half the length")
                self._s(p + ".Location.Datum", 0 if b == "StartBearing" else 1)
                self._s(p + ".Location.Location", off)
            if length_in is not None:
                self._s(p + ".Length", _range(length_in, "length_in", 0.5, 48))
            if width_in is not None:
                self._s(p + ".Width", _range(width_in, "width_in", 0.5, 200))
            if support is not None:
                s = {"pin": 0, "fixed": 1}.get(str(support).lower())
                if s is None:
                    raise EbfError("support must be 'pin' or 'fixed'")
                self._s(p + ".SupportType", s)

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
        for v, f in ((left, "LeftLiftLocation"), (right, "RightLiftLocation")):
            if v is not None:
                if not 0 <= v < L / 2:
                    raise EbfError(f"lift point {v} in must be within half the member length")
                self._s(f"{p}.{f}", v)
        if include is not None:
            self._s(p + ".IncludeStage", bool(include))
        if multiplier is not None:
            self._s(p + ".LoadMultiplier", _range(multiplier, "multiplier", 0.5, 3.0))
        if pick_points is not None:
            if pick_points not in PICK_POINTS:
                raise EbfError("pick_points must be 2, 3 or 4")
            self._s(p + ".PickPoints", PICK_POINTS[pick_points])

    # ================================================================ dap and ledge

    @op("Dap one or both ends: the reduced-depth nib is length_in long and height_in deep (the nib depth). "
        "Turns Eriksson's dap design on.",
        end="'start', 'end' or 'both'", length_in="dap length along the member", height_in="depth of the nib",
        deck_held_back="flange held back at the dap", load_eccentricity_in="reaction eccentricity",
        nu_vu="Nu / Vu ratio", ash_cover_in="cover to Ash")
    def set_dap(self, end: str, length_in: float, height_in: float, deck_held_back: bool = False,
                load_eccentricity_in: float = None, nu_vu: float = None, ash_cover_in: float = None):
        ends = {"start": ["StartDap"], "end": ["EndDap"], "both": ["StartDap", "EndDap"]}.get(end)
        if ends is None:
            raise EbfError("end must be 'start', 'end' or 'both'")
        H = self.section_height_in()
        ln = _range(length_in, "length_in", 1.0, self.length_in / 4)
        h = _positive(height_in, "height_in")
        if H and h >= H:
            raise EbfError(f"nib depth {h} in must be less than the {H} in section height")
        d = "StructuralModel.Dap."
        for e in ends:
            self._s(d + e + ".DapEnd", True)
            self._s(d + e + ".Length", ln)
            self._s(d + e + ".Height", h)
            self._s(d + e + ".DeckHeldback", bool(deck_held_back))
        self._s(d + "Dapped", True)
        if load_eccentricity_in is not None:
            self._s(d + "LoadEccentricity", _finite(load_eccentricity_in, "load_eccentricity_in"))
        if nu_vu is not None:
            self._s(d + "NuVu", _range(nu_vu, "nu_vu", 0.0, 1.0))
        if ash_cover_in is not None:
            self._s(d + "AshCover", _positive(ash_cover_in, "ash_cover_in", True))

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

    @op("Ledge design options (inverted tees, L beams, spandrels). Only the options given change.",
        options="name -> value: " + ", ".join(LEDGE_FIELDS))
    def set_ledge_options(self, options: dict):
        for k, v in options.items():
            if k not in LEDGE_FIELDS:
                raise EbfError(f"unknown ledge option {k!r}; valid: {list(LEDGE_FIELDS)}")
            f = "StructuralModel.Ledge." + LEDGE_FIELDS[k]
            if isinstance(self._g(f), bool):
                if not isinstance(v, bool):
                    raise EbfError(f"{k} must be true/false")
                self._s(f, v)
            else:
                v = _positive(v, k, allow_zero=True)
                self._s(f, v * 1000.0 if k.endswith("_kips") else v)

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
        return index

    def _write_factors(self, path, factors):
        for k, v in (factors or {}).items():
            if k not in COMBO_FACTORS:
                raise EbfError(f"unknown load factor {k!r}; valid: {list(COMBO_FACTORS)}")
            self._s(f"{path}.{k}", _range(v, k, -2.0, 3.0))

    @op("Add a load combination; unspecified factors are 0.",
        kind="'service' or 'strength'", label="e.g. '1.2D + 1.6L'", factors="factor name -> value: D L Lr R W E T O H_Max H_Min",
        include="include it in the analysis")
    def add_load_combination(self, kind: str, label: str, factors: dict, include: bool = True):
        lst = self._combo_list(kind)
        i = self.doc.add(lst, type_name="LoadCombination")
        p = f"{lst}[{i}]"
        self._write_factors(p, {k: 0.0 for k in COMBO_FACTORS if self.doc.exists(f"{p}.{k}")})
        self._write_factors(p, factors)
        self._s(p + ".Label", str(label))
        self._s(p + ".IncludeCombination", bool(include))
        return i

    @op("Change a load combination's factors, label or include flag (find it by index or label).")
    def edit_load_combination(self, kind: str, index: int = None, label: str = None, factors: dict = None,
                              include: bool = None, new_label: str = None):
        lst = self._combo_list(kind)
        p = f"{lst}[{self._combo_index(lst, index, label)}]"
        self.doc.node(p)
        self._write_factors(p, factors)
        if include is not None:
            self._s(p + ".IncludeCombination", bool(include))
        if new_label is not None:
            self._s(p + ".Label", str(new_label))

    @op("Remove a load combination (by index or label).")
    def remove_load_combination(self, kind: str, index: int = None, label: str = None):
        lst = self._combo_list(kind)
        self.doc.remove(f"{lst}[{self._combo_index(lst, index, label)}]")

    @op("Prestress loss parameters (only those given change).",
        method="'pci', 'time_dependent' or 'manual'", initial="manual initial loss fraction (e.g. 0.10)",
        final="manual final (long-term) loss fraction", humidity_pct="relative humidity %",
        release_days="age at release (stripping), days", loading_days="age at loading, days",
        cure="'moist' or 'accelerated'", everywhere="compute losses everywhere (false: midspan only)")
    def set_losses(self, method: str = None, initial: float = None, final: float = None, humidity_pct: float = None,
                   release_days: float = None, loading_days: float = None, cure: str = None, everywhere: bool = None):
        lp = "DesignCriteria.LossParameters."
        if method is not None:
            m = LOSS_METHODS.get(str(method).lower())
            if m is None:
                raise EbfError(f"method must be one of {list(LOSS_METHODS)}")
            self._s(lp + "LossMethod", m)
        if initial is not None:
            self._s(lp + "ManualInitialLosses", _range(initial, "initial", 0.0, 0.5))
        if final is not None:
            self._s(lp + "ManualFinalLosses", _range(final, "final", 0.0, 0.5))
        if humidity_pct is not None:
            self._s(lp + "Humidity", _range(humidity_pct, "humidity_pct", 0.0, 100.0))
        if release_days is not None:
            self._s(lp + "TimeAtStripping", _range(release_days, "release_days", 0.01, 60.0))
        if loading_days is not None:
            self._s(lp + "TimeAtLoading", _range(loading_days, "loading_days", 0.1, 3650.0))
        if cure is not None:
            c = {"moist": 0, "accelerated": 1}.get(str(cure).lower())
            if c is None:
                raise EbfError("cure must be 'moist' or 'accelerated'")
            self._s(lp + "CureMethod", c)
        if everywhere is not None:
            self._s(lp + "LossLocations", 1 if everywhere else 0)

    @op("Title-block / project text (design number, job number, ...).",
        fields="name -> text: " + ", ".join(PROJECT_FIELDS))
    def set_project_info(self, fields: dict):
        for k, v in fields.items():
            if k not in PROJECT_FIELDS:
                raise EbfError(f"unknown project field {k!r}; valid: {list(PROJECT_FIELDS)}")
            self._s("DesignCriteria.Properties." + PROJECT_FIELDS[k], str(v))

    # ================================================================ batch / reading

    def _item(self, lst, index):
        n = self.doc.list_len(lst)
        if isinstance(index, bool) or not isinstance(index, int) or not -n <= index < n:
            raise EbfError(f"{lst}: index {index!r} out of range (list has {n})")
        return f"{lst}[{index % n}]"

    def apply(self, ops):
        """Run a list of operations (dicts with "op"): high-level ones by name, plus the low-level
        set / add / remove / clear on paths. Returns one result per op. Stops at the first error
        (EbfError says which op)."""
        results = []
        for n, o in enumerate(ops):
            o = dict(o)
            name = o.pop("op", None)
            try:
                results.append(self._apply_one(name, o))
            except EbfError as e:
                raise EbfError(f"op #{n} ({name}): {e}") from None
            except TypeError as e:
                raise EbfError(f"op #{n} ({name}): bad parameters: {e}") from None
        return results

    def _apply_one(self, name, o):
        d = self.doc
        if name == "set":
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
        if "value" in o:
            params = [p for p in list(inspect.signature(fn).parameters)[1:]]
            if "value" not in params:
                o[params[0]] = o.pop("value")
        return fn(self, **o)

    def summary(self):
        """Key inputs as a plain dict (inches / psi / plf as stored, plus ft where noted)."""
        g = self._g
        L = self.length_in
        ts = "ConcreteExtents.TypicalSection."
        sec = {"type": self.section_type, "class": self.section_class,
               "height_in": self.section_height_in(), "width_in": self.section_width_in()}
        for k, f in SECTION_FIELDS.get(self.section_class, {}).items():
            v = self._sec(f, None)
            if v is not None:
                sec[k] = v
        pre = g("DesignCriteria.Concrete.Precast")
        tp = g("ConcreteExtents.Topping")
        tpc = g("DesignCriteria.Concrete.Topping")

        def loc(d):
            return d["Location"] if d.get("Datum", 0) == 0 else L - d["Location"]

        def cases(d, scale=1.0):
            return {SHORT_CASE[f]: d[f] / scale for f in LOAD_FIELDS if d.get(f)}

        groups = []
        for i, sg in enumerate(g("Reinforcement.StrandGroups")):
            groups.append({"index": i, "type": sg["_type"], "ids": sg.get("ID"), "rows": sg["RowQuantity"],
                           "columns": sg["ColumnQuantity"], "diameter_in": sg["Diameter"],
                           "bottom_in": sg["BottomRowLocation"]["Location"],
                           "bottom_from": "bottom" if sg["BottomRowLocation"].get("Datum", 1) == 1 else "top",
                           "row_spacing_in": sg["RowSpacing"], "pull": sg["PercentPull"],
                           "total_area_in2": sg.get("TotalArea"),
                           "left_in": sg["LeftColumnLocation"]["Location"], "right_in": sg["RightColumnLocation"]["Location"]})
        sm = "StructuralModel."
        sh = g(sm + "SHOptions")
        br = g(sm + "Bearing")
        dap = g(sm + "Dap")
        tr = g("Reinforcement.TransverseReinforcement")
        lp = g("DesignCriteria.LossParameters")
        return {
            "file": self.doc.path,
            "length_in": L, "length_ft": L / 12.0,
            "section": sec,
            "concrete": {"fc_psi": pre["Fc"], "fci_psi": pre["Fci"], "unit_weight_pcf": pre["Wc"],
                         "ec_psi": pre.get("Ec"), "eci_psi": pre.get("Eci")},
            "topping": {"included": bool(tp.get("IsIncluded")), "thickness_in": tp.get("MidThickness"),
                        "width_in": tp.get("Width"), "fc_psi": tpc.get("Fc"), "unit_weight_pcf": tpc.get("Wc")},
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
                       "start_x_in": loc(r["StartPosition"]), "end_x_in": loc(r["EndPosition"])}
                      for i, r in enumerate(g("Reinforcement.Rebar"))],
            "mesh": [{"index": i, "orientation": "horizontal" if m["Orientation"] == 1 else "vertical",
                      "elevation_in": m["Elevation"], "line_wire_area_in2": m["LineWire"]["Area"],
                      "spacing_in": m["LineWire"]["Spacing"]} for i, m in enumerate(g("Reinforcement.Mesh"))],
            "stirrups": {"mode": "provided" if tr.get("TransverseMode") == 1 else "required",
                         "zones": [{"index": i, "size": BAR_OF_ENUM.get(t["BarSize"], t["BarSize"]), "legs": t["Legs"],
                                    "spacing_in": t["Spacing"], "start_in": t["StartLocation"]["Location"],
                                    "from_end": t["StartLocation"].get("Datum", 0) == 1,
                                    "length_in": t["ZoneLength"], "quantity": t["Quantity"],
                                    "symmetric": t["Symmetric"]} for i, t in enumerate(tr["TransverseEntity"])]},
            "line_loads": [{"index": i, "id": d.get("ID"), "start_x_in": loc(d["StartLoad"]), "end_x_in": loc(d["EndLoad"]),
                            "start_plf": cases(d["StartLoad"]), "end_plf": cases(d["EndLoad"]),
                            "eccentricity_in": d["StartLoad"].get("Eccentricity", 0.0)}
                           for i, d in enumerate(g(sm + "DistributedLoads"))],
            "point_loads": [{"index": i, "x_in": loc(c), "kips": cases(c, 1000.0),
                             "eccentricity_in": c.get("Eccentricity", 0.0)}
                            for i, c in enumerate(g(sm + "ConcentratedLoads"))],
            "point_moments": [{"index": i, "x_in": loc(c), "kip_ft": cases(c, 12000.0),
                               "vertical": c.get("Orientation", 0) == 0}
                              for i, c in enumerate(g(sm + "PointMoments"))],
            "bearings": {"start_offset_in": br["StartBearing"]["Location"]["Location"],
                         "end_offset_in": br["EndBearing"]["Location"]["Location"],
                         "length_in": br["StartBearing"]["Length"], "width_in": br["StartBearing"]["Width"]},
            "handling": {k: {"include": sh[f]["IncludeStage"], "left_in": sh[f]["LeftLiftLocation"],
                             "right_in": sh[f]["RightLiftLocation"], "multiplier": sh[f]["LoadMultiplier"]}
                         for k, f in (("stripping", "StrippingConfiguration"), ("transportation", "HandlingConfiguration"),
                                      ("erection", "ErectionConfiguration"))},
            "dap": {"dapped": bool(dap.get("Dapped")),
                    **{e: {"dapped": dap[k]["DapEnd"], "length_in": dap[k]["Length"], "height_in": dap[k]["Height"]}
                       for e, k in (("start", "StartDap"), ("end", "EndDap"))}},
            "ledge": {k: g(sm + "Ledge." + f) / (1000.0 if k.endswith("_kips") else 1.0) for k, f in LEDGE_FIELDS.items()},
            "load_options": {"roof_as_live": g(sm + "TreatRoofLoadsAsLiveLoads"), "pattern_live": g(sm + "PatternLiveLoads"),
                             "self_weight_multiplier": g(sm + "SelfWeightMultiplier"),
                             "auto_add_topping_weight": g(sm + "AutoAddToppingWeight"),
                             "contains_torsion": g(sm + "ContainsTorsion")},
            "losses": {"method": {v: k for k, v in LOSS_METHODS.items()}.get(lp["LossMethod"], lp["LossMethod"]),
                       "initial": lp["ManualInitialLosses"], "final": lp["ManualFinalLosses"],
                       "humidity_pct": lp["Humidity"], "release_days": lp["TimeAtStripping"],
                       "loading_days": lp["TimeAtLoading"]},
            "combinations": {kind: [{"index": i, "label": c["Label"], "include": c["IncludeCombination"],
                                     "factors": {k: c[k] for k in COMBO_FACTORS if c.get(k)}}
                                    for i, c in enumerate(g(path))]
                             for kind, path in (("service", "DesignCriteria.ServiceCombinations"),
                                                ("strength", "DesignCriteria.StrengthCombinations"))},
        }

    def check(self):
        """Engineering sanity warnings (does not change anything): items outside the member after a
        span change, debonded / draped ids that no longer exist, and the document checks."""
        w = list(self.doc.validate())
        L, n = self.length_in, self.strand_count()
        s = self.summary()
        for d in s["debonding"]:
            if any(i > n for i in d["strand_ids"]):
                w.append(f"debonding[{d['index']}] names strands beyond {n}")
            if max(d["start_in"], d["end_in"]) > L / 2:
                w.append(f"debonding[{d['index']}] longer than half the member")
        for d in s["draping"]:
            for x in (d["first_x_in"], d["second_x_in"]):
                if x is not None and not 0 < x < L:
                    w.append(f"draping[{d['index']}] hold-down at {x} in outside the member")
        for z in s["stirrups"]["zones"]:
            if z["start_in"] + z["length_in"] > L + 1e-6:
                w.append(f"stirrup zone {z['index']} runs past the member end")
        for p in s["point_loads"] + s["point_moments"]:
            if not 0 <= p["x_in"] <= L:
                w.append(f"point load/moment {p['index']} at {p['x_in']} in outside the member")
        for k, h in s["handling"].items():
            if h["include"] and max(h["left_in"], h["right_in"]) >= L / 2:
                w.append(f"{k} lift points beyond midspan")
        return w
