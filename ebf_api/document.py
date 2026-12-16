"""Lossless, path-addressable access to Eriksson Beam .ebf files (pure Python).

An .ebf file is Newtonsoft JSON (``$type`` with full assembly names, ``$id`` / ``$ref`` object
references, ``$values`` wrappers around collections), every UTF-16 code unit shifted by +14 and
written as UTF-8 without a BOM. :class:`EbfDocument` keeps that JSON tree as parsed, so

* untouched files save byte for byte as they were read (number spellings such as ``6E-06`` and
  ``1.5030000000000001`` are kept, key order is kept, nothing is re-serialized);
* ``$ref`` is resolved transparently when reading a path, and a write through a ``$ref`` lands
  on the referenced object (that is what Eriksson sees, because it is one object);
* new objects are cloned from an object of the same ``$type`` already in the file, or from the
  bundled templates in ``ebf_api/templates``, and get fresh ``$id`` numbers;
* before every save the reference order is checked: Newtonsoft needs each ``$id`` to be written
  before the first ``$ref`` to it, so a definition is moved forward when an edit would break that.

Path syntax (see README): ``ConcreteExtents.Length``,
``StructuralModel.DistributedLoads[0].StartLoad.Live``, ``Reinforcement.StrandGroups[-1]``,
``StructuralModel.DistributedLoads[ID=L1].EndLoad.Live``. ``$values`` wrappers are skipped
automatically, so ``Reinforcement.Debonding[0].StrandIDs`` is the list of ids.
"""
import copy
import json
import math
import os
import re

JSON_SHIFT = 14
WRAP = 0xFFFF
TEMPLATE_DIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "templates")


class EbfError(ValueError):
    """Bad path, bad value or a file Eriksson would not accept."""


# Field-name rules applied by EbfDocument.set (low-level writes): enum ranges from Eriksson's .NET
# enums (checked with the 32-bit runtime), and fields that cannot be negative.
ENUM_RANGES = {
    "Datum": (0, 1), "StrandDiameter": (0, 7), "Size": (0, 133), "BarSize": (0, 133), "Shape": (0, 12),
    "Orientation": (0, 1), "BarType": (0, 1), "StartCondition": (0, 4), "EndCondition": (0, 4),
    "EndCondition1": (0, 7), "EndCondition2": (0, 7), "LossMethod": (0, 2), "StrandType": (0, 1),
    "CureMethod": (0, 1), "LossLocations": (0, 1), "ConcreteType": (0, 2), "LambdaCalculationMethod": (0, 1),
    "TransverseMode": (0, 1), "SupportType": (0, 1), "PickPoints": (0, 2), "DownwardFace": (0, 3),
    "ToppingType": (0, 1), "ToppingAlignment": (0, 3), "CalculateWidthMethod": (0, 1), "LoadType": (0, 1),
    "FpuEnum": (0, 1), "StemSide": (0, 1), "TorsionMethod": (0, 2), "SimplySupportedDuration": (0, 4),
    "SectionType": (0, 10), "_coreshape": (0, 1), "CoreShape": (0, 1), "Strength": (0, 1), "StressLimit": (0, 1)}
MIN_ONE = {"RowQuantity", "ColumnQuantity", "StemQuantity", "NumberOfRises", "Legs", "DrapePoints"}
NON_NEGATIVE = {
    "Length", "Location", "RowSpacing", "Spacing", "ZoneLength", "Quantity", "Area", "Diameter", "TotalArea",
    "StartDebondingLength", "EndDebondingLength", "FlangeWidth", "FlangeThickness", "StemHeight", "StemTopWidth",
    "StemBottomWidth", "StemSpacing", "StemWidth", "StemThickness", "FlangeLeftThickness", "FlangeRightThickness",
    "CoreQuantity", "_coreQuantity", "Width", "MidThickness", "StartThickness", "EndThickness", "Height",
    "Fc", "Fci", "Wc", "Ec", "Eci", "Humidity", "LoadMultiplier", "LeftLiftLocation", "RightLiftLocation",
    "Elevation", "StartPositionInCrossSection", "EndPositionInCrossSection", "StartPositionDownLength",
    "EndPositionDownLength", "PercentPull", "FirstHeight", "SecondHeight"}


# ---------------------------------------------------------------- numbers kept as written

class RawFloat(float):
    """A float that remembers how it was spelled in the file (e.g. ``6E-06``), so an untouched
    value is written back exactly. Arithmetic on it gives a plain float."""

    def __new__(cls, text):
        obj = float.__new__(cls, text)
        obj.raw = text
        return obj

    def __deepcopy__(self, memo):
        return self

    def __copy__(self):
        return self


def _parse_constant(text):  # NaN / Infinity, should Newtonsoft ever write them
    return RawFloat(text)


def net_double(value):
    """Format a float the way Newtonsoft (.NET Framework, "R" format) writes a double:
    shortest round-trip digits, exponent as ``E-06`` / ``E+15``, and always a ``.0`` or exponent."""
    value = float(value)
    if math.isnan(value):
        return "NaN"
    if math.isinf(value):
        return "Infinity" if value > 0 else "-Infinity"
    if value == 0:
        return "-0.0" if math.copysign(1.0, value) < 0 else "0.0"
    sign = "-" if value < 0 else ""
    # shortest round-trip digits; .NET Framework's "R" uses 15 digits when they round-trip,
    # otherwise 17
    mant, exp = f"{abs(value):.14e}".split("e")
    if float(f"{mant}e{exp}") != abs(value):
        mant, exp = f"{abs(value):.16e}".split("e")
    digits = mant.replace(".", "").rstrip("0") or "0"
    e = int(exp)
    if -5 < e < 15:                                  # .NET "R": fixed notation in this range
        if e >= 0:
            ip = digits[:e + 1].ljust(e + 1, "0")
            fp = digits[e + 1:]
        else:
            ip = "0"
            fp = "0" * (-e - 1) + digits
        return sign + ip + "." + (fp or "0")
    m = digits[0] + ("." + digits[1:] if len(digits) > 1 else "")
    return f"{sign}{m}E{'+' if e > 0 else '-'}{abs(e):02d}"


_NEWTONSOFT_EXTRA_ESCAPES = {"\u0085": "\\u0085", "\u2028": "\\u2028", "\u2029": "\\u2029"}


def _dump_str(s):
    out = json.dumps(s, ensure_ascii=False)
    for ch, esc in _NEWTONSOFT_EXTRA_ESCAPES.items():
        if ch in out:
            out = out.replace(ch, esc)
    return out


def dumps(node):
    """Serialize a tree exactly as Newtonsoft's Formatting.None does (keys in order, no spaces)."""
    parts = []
    _dump(node, parts.append)
    return "".join(parts)


def _dump(n, w):
    if isinstance(n, dict):
        w("{")
        first = True
        for k, v in n.items():
            if not first:
                w(",")
            first = False
            w(_dump_str(k))
            w(":")
            _dump(v, w)
        w("}")
    elif isinstance(n, list):
        w("[")
        for i, v in enumerate(n):
            if i:
                w(",")
            _dump(v, w)
        w("]")
    elif isinstance(n, str):
        w(_dump_str(n))
    elif n is True:
        w("true")
    elif n is False:
        w("false")
    elif n is None:
        w("null")
    elif isinstance(n, RawFloat):
        w(n.raw)
    elif isinstance(n, int):
        w(str(n))
    elif isinstance(n, float):
        w(net_double(n))
    else:
        raise EbfError(f"cannot write {type(n).__name__} {n!r} into an .ebf file")


def loads(text):
    return json.loads(text, parse_float=RawFloat, parse_constant=_parse_constant)


def shift(text, amount):
    out = []
    for ch in text:
        code = ord(ch) + amount
        if code > WRAP:
            code -= WRAP
        elif code < 0:
            code += WRAP
        out.append(chr(code))
    return "".join(out)


# ---------------------------------------------------------------- paths

_TOKEN = re.compile(r"\s*(?:([^.\[\]]+)|\[([^\]]*)\])\s*\.?")


def parse_path(path):
    """'A.B[0].C[ID=L1]' -> ['A', 'B', 0, 'C', ('ID', 'L1')]"""
    if isinstance(path, (list, tuple)):
        return list(path)
    out, pos, path = [], 0, path.strip()
    while pos < len(path):
        m = _TOKEN.match(path, pos)
        if not m or m.end() == pos:
            raise EbfError(f"bad path {path!r} at {path[pos:]!r}")
        name, idx = m.group(1), m.group(2)
        if name is not None:
            out.append(name.strip())
        else:
            idx = idx.strip()
            if re.fullmatch(r"-?\d+", idx):
                out.append(int(idx))
            elif "=" in idx:
                k, v = idx.split("=", 1)
                out.append((k.strip(), v.strip().strip("'\"")))
            else:
                raise EbfError(f"bad index [{idx}] in {path!r}")
        pos = m.end()
    return out


def format_path(parts):
    s = ""
    for p in parts:
        if isinstance(p, int):
            s += f"[{p}]"
        elif isinstance(p, tuple):
            s += f"[{p[0]}={p[1]}]"
        else:
            s += ("." if s else "") + p
    return s


def short_type(t):
    """'Eriksson.Core.Project.Beam.Rebar, ErikssonDataStructure, ...' -> 'Rebar'"""
    if not t:
        return ""
    head = t.split(",")[0]
    if "`1[[" in t:   # collection: name the element type
        head = t.split("[[", 1)[1].split(",")[0]
    return head.split(".")[-1]


# ---------------------------------------------------------------- the document

class EbfDocument:
    """The raw JSON tree of one .ebf file, with path access and safe structural edits."""

    def __init__(self, root, original_bytes=None, path=None):
        self.root = root
        self.path = path
        self._original = original_bytes
        self._dirty = False
        self._reindex()

    # ---- load / save

    @classmethod
    def open(cls, path):
        with open(path, "rb") as f:
            data = f.read()
        doc = cls.from_bytes(data)
        doc.path = os.path.abspath(path)
        return doc

    @classmethod
    def from_bytes(cls, data):
        bom = data.startswith(b"\xef\xbb\xbf")   # Eriksson writes none; accept one (as eriksson_beam.codec)
        text = (data[3:] if bom else data).decode("utf-8", errors="surrogatepass")
        if not text or ord(text[0]) - JSON_SHIFT != ord("{"):
            raise EbfError("not a shifted-JSON .ebf file (legacy BinaryFormatter files are not supported)")
        doc = cls(loads(shift(text, -JSON_SHIFT)), original_bytes=data)
        doc._bom = bom
        return doc

    @classmethod
    def from_json_text(cls, text):
        """From plain (decoded, unshifted) JSON text, e.g. the output of eriksson_beam decode."""
        return cls(loads(text))

    def to_json_text(self):
        self.normalize_references()
        return dumps(self.root)

    def to_bytes(self):
        text = self.to_json_text()
        data = shift(text, JSON_SHIFT).encode("utf-8", errors="surrogatepass")
        return b"\xef\xbb\xbf" + data if getattr(self, "_bom", False) else data

    def save(self, path=None):
        path = path or self.path
        if not path:
            raise EbfError("no path to save to")
        problems = self.validate()
        if problems:
            raise EbfError("refusing to save an invalid document: " + "; ".join(problems[:5]))
        data = self.to_bytes()
        with open(path, "wb") as f:
            f.write(data)
        self.path = os.path.abspath(path)
        return self.path

    @property
    def modified(self):
        return self._dirty

    def transaction(self):
        """Context manager: if the block raises, the document is put back exactly as it was.

            with doc.transaction():
                doc.set(...); doc.add(...)
        """
        return _Transaction(self)

    def copy(self):
        return EbfDocument(copy.deepcopy(self.root), self._original, self.path)

    # ---- index of $id

    def _reindex(self):
        self._ids = {}
        dup = []

        def walk(n):
            if isinstance(n, dict):
                i = n.get("$id")
                if i is not None:
                    if i in self._ids:
                        dup.append(i)
                    self._ids[i] = n
                for v in n.values():
                    walk(v)
            elif isinstance(n, list):
                for v in n:
                    walk(v)
        walk(self.root)
        self._dup_ids = dup
        nums = [int(i) for i in self._ids if str(i).isdigit()]
        self._next_id = max(nums, default=0) + 1

    def new_id(self):
        while str(self._next_id) in self._ids:
            self._next_id += 1
        i = str(self._next_id)
        self._next_id += 1
        self._ids[i] = None   # reserved until _reindex
        return i

    def deref(self, node):
        """A {"$ref": n} stub -> the object it refers to (anything else unchanged)."""
        seen = 0
        while isinstance(node, dict) and "$ref" in node:
            target = self._ids.get(node["$ref"])
            if target is None:
                raise EbfError(f"dangling $ref {node['$ref']}")
            node = target
            seen += 1
            if seen > 50:
                raise EbfError("reference cycle")
        return node

    @staticmethod
    def items_of(node):
        """The Python list behind a collection node ({"$type", "$values"} wrapper or a bare list)."""
        if isinstance(node, dict) and "$values" in node:
            return node["$values"]
        if isinstance(node, list):
            return node
        return None

    # ---- path navigation

    def _step(self, node, part, path_for_error):
        node = self.deref(node)
        if isinstance(part, str):
            if not isinstance(node, dict) or "$values" in node:
                raise EbfError(f"{path_for_error}: '{part}' is not a field here")
            if part not in node:
                raise EbfError(f"{path_for_error}: no field '{part}' (have: {', '.join(k for k in node if not k.startswith('$'))[:300]})")
            return node, part
        items = self.items_of(node)
        if items is None:
            raise EbfError(f"{path_for_error}: not a list")
        if isinstance(part, tuple):
            key, want = part
            for i, it in enumerate(items):
                it = self.deref(it)
                if isinstance(it, dict) and str(it.get(key)) == want:
                    return items, i
            raise EbfError(f"{path_for_error}: no item with {key}={want}")
        idx = part + len(items) if part < 0 else part
        if not 0 <= idx < len(items):
            raise EbfError(f"{path_for_error}: index {part} out of range (list has {len(items)})")
        return items, idx

    def locate(self, path):
        """-> (container, key) of the slot `path` names; container is a dict or a list."""
        parts = parse_path(path)
        if not parts:
            raise EbfError("empty path")
        node = self.root
        for n, part in enumerate(parts):
            cont, key = self._step(node, part, format_path(parts[:n + 1]))
            if n == len(parts) - 1:
                return cont, key
            node = cont[key]

    def node(self, path):
        """The live node at `path` (dict / list / scalar), with $ref resolved."""
        if not parse_path(path):
            return self.root
        cont, key = self.locate(path)
        return self.deref(cont[key])

    def exists(self, path):
        try:
            self.locate(path)
            return True
        except EbfError:
            return False

    def get(self, path, default=Ellipsis):
        """Value at `path`: scalars as Python values, objects / lists as plain resolved copies
        (no $type / $id bookkeeping; `_type` names the class). Raises EbfError if missing
        unless `default` is given."""
        try:
            n = self.node(path)
        except EbfError:
            if default is not Ellipsis:
                return default
            raise
        return self.plain(n)

    def plain(self, node, _stack=None):
        node = self.deref(node)
        _stack = _stack or set()
        if isinstance(node, dict):
            if id(node) in _stack:
                return {"_ref": "(cycle)"}
            _stack = _stack | {id(node)}
            if "$values" in node:
                return [self.plain(v, _stack) for v in node["$values"]]
            out = {}
            for k, v in node.items():
                if k in ("$id", "$type"):
                    continue
                if k in ("parent", "Parent", "Section") and isinstance(v, dict) and "$ref" in v:
                    out[k] = {"_ref": self.path_of(self.deref(v))}
                    continue
                out[k] = self.plain(v, _stack)
            if "$type" in node:
                out["_type"] = short_type(node["$type"])
            return out
        if isinstance(node, list):
            return [self.plain(v, _stack) for v in node]
        if isinstance(node, RawFloat):
            return float(node)
        return node

    def type_of(self, path):
        n = self.node(path)
        return n.get("$type") if isinstance(n, dict) else None

    # ---- writing values

    def set(self, path, value):
        """Set a scalar (or a list of scalars, e.g. StrandIDs) at `path`, keeping the field's
        JSON kind: an int field stays an int (enums are ints), a float field is written as a
        .NET double, a bool stays a bool. Writing the value it already has changes nothing."""
        cont, key = self.locate(path)
        if isinstance(key, str) and key.startswith("$"):
            raise EbfError(f"{path}: $type / $id / $ref / $values are bookkeeping and cannot be set")
        cur = self.deref(cont[key])
        new = self._coerce(path, cur, value)
        _check_field(path, key, new)
        if isinstance(cur, dict):   # list of scalars inside a $values wrapper
            if cur["$values"] != new:
                cur["$values"][:] = new
                self._dirty = True
            return
        if isinstance(cur, list):
            if cur != new:
                cur[:] = new
                self._dirty = True
            return
        if type(cur) is type(new) and cur == new and not (isinstance(cur, float) and math.isnan(cur)):
            return                         # same value: keep the original spelling
        if isinstance(cur, RawFloat) and isinstance(new, float) and float(cur) == new:
            return
        cont[key] = new
        self._dirty = True

    def _coerce(self, path, cur, value):
        if isinstance(value, RawFloat):
            value = float(value)
        if isinstance(cur, bool):
            if isinstance(value, str) and value.lower() in ("true", "false"):
                return value.lower() == "true"
            if not isinstance(value, bool):
                raise EbfError(f"{path}: expects true/false, got {value!r}")
            return value
        if isinstance(cur, int):
            if isinstance(value, bool):
                raise EbfError(f"{path}: expects an integer, got {value!r}")
            if isinstance(value, str):
                value = _num(path, value)
            if not isinstance(value, (int, float)) or float(value) != int(value):
                raise EbfError(f"{path}: expects an integer (enum or count), got {value!r}")
            return int(value)
        if isinstance(cur, float):
            if isinstance(value, bool):
                raise EbfError(f"{path}: expects a number, got {value!r}")
            if isinstance(value, str):
                value = _num(path, value)
            if not isinstance(value, (int, float)) or not math.isfinite(float(value)):
                raise EbfError(f"{path}: expects a finite number, got {value!r}")
            return float(value)
        if isinstance(cur, str):
            if not isinstance(value, str):
                raise EbfError(f"{path}: expects text, got {value!r}")
            return value
        if cur is None:
            if isinstance(value, (dict, list)):
                raise EbfError(f"{path}: is null; only a scalar can be written here")
            return value
        if isinstance(cur, dict) and "$values" in cur or isinstance(cur, list):
            items = self.items_of(cur)
            if not isinstance(value, (list, tuple)):
                raise EbfError(f"{path}: is a list; give a list")
            if any(isinstance(v, (dict, list)) for v in items) or any(isinstance(v, (dict, list)) for v in value):
                raise EbfError(f"{path}: is a list of objects; use add / remove instead of set")
            proto = items[0] if items else (0 if path.endswith("IDs") else None)
            out = []
            for v in value:
                out.append(self._coerce(path, proto, v) if proto is not None else v)
            return out
        raise EbfError(f"{path}: is an object; set its fields, or use add / remove for list items")

    # ---- structural edits

    def list_len(self, path):
        items = self.items_of(self.node(path))
        if items is None:
            raise EbfError(f"{path}: not a list")
        return len(items)

    def clone(self, node_or_path):
        """Deep copy of an object with fresh $id numbers. References inside the copy to objects
        inside the copy are re-pointed; references to objects outside it are kept."""
        src = self.node(node_or_path) if isinstance(node_or_path, str) else self.deref(node_or_path)
        inner = []

        def collect(n):
            if isinstance(n, dict):
                if "$id" in n:
                    inner.append(n["$id"])
                for v in n.values():
                    collect(v)
            elif isinstance(n, list):
                for v in n:
                    collect(v)
        collect(src)
        mapping = {old: self.new_id() for old in inner}

        def cp(n):
            if isinstance(n, dict):
                if "$ref" in n:
                    return {"$ref": mapping.get(n["$ref"], n["$ref"])}
                return {k: (mapping[v] if k == "$id" else cp(v)) for k, v in n.items()}
            if isinstance(n, list):
                return [cp(v) for v in n]
            return n
        return cp(src)

    def find_by_type(self, type_name):
        """All object definitions whose $type short name (or full name) is `type_name`."""
        out = []

        def walk(n):
            if isinstance(n, dict):
                t = n.get("$type")
                if t and "$values" not in n and (t == type_name or short_type(t) == type_name):
                    out.append(n)
                for v in n.values():
                    walk(v)
            elif isinstance(n, list):
                for v in n:
                    walk(v)
        walk(self.root)
        return out

    def new_object(self, list_path=None, type_name=None):
        """A fresh object for the list at `list_path` (or of `type_name`): the bundled template
        (an object Eriksson wrote for that list), else a clone of the list's last item, else a clone
        of any same-type object elsewhere in this file. Loads, load factors and strand-id lists
        are reset (zero / empty, combinations included); other fields keep the template's values.
        It is not inserted yet (see add)."""
        items = self.items_of(self.node(list_path)) if list_path else None
        if type_name is None and list_path:
            type_name = self._element_type(list_path)
        if load_template(list_path=list_path, type_name=type_name) is not None:
            return self._from_template(list_path, type_name)
        if items:
            last = self.deref(items[-1])
            if isinstance(last, dict) and (type_name is None or short_type(last.get("$type")) == short_type(type_name)
                                           or last.get("$type") == type_name):
                return self.clone(last)
        if type_name:
            found = self.find_by_type(type_name)
            if found:
                return self.clone(found[0])
        raise EbfError(f"no object of type {type_name or '?'} in this file and no bundled template for "
                       f"{list_path or type_name}")

    def _element_type(self, list_path):
        n = self.node(list_path)
        t = n.get("$type", "") if isinstance(n, dict) else ""
        if "[[" in t:
            return t.split("[[", 1)[1].split("]]")[0]
        return None

    def _from_template(self, list_path, type_name):
        tpl = load_template(list_path=list_path, type_name=type_name)
        if tpl is None:
            raise EbfError(f"no object of type {type_name or '?'} in this file and no bundled template for "
                           f"{list_path or type_name}")
        obj = copy.deepcopy(tpl["object"])   # numbers stay RawFloat (spelling kept)
        # assembly version of this file
        version = self._assembly_version()
        if version:
            obj = _retarget_version(obj, version)
        # external references were stored as {"$ref": "@path"}: point them at this file's object
        inner = []

        def collect(n):
            if isinstance(n, dict):
                if "$id" in n:
                    inner.append(n["$id"])
                for v in n.values():
                    collect(v)
            elif isinstance(n, list):
                for v in n:
                    collect(v)
        collect(obj)
        mapping = {old: self.new_id() for old in inner}

        def fix(n):
            if isinstance(n, dict):
                if "$ref" in n:
                    r = n["$ref"]
                    if isinstance(r, str) and r.startswith("@"):
                        target = self.node(r[1:])
                        if "$id" not in target:
                            raise EbfError(f"template reference target {r[1:]} has no $id")
                        return {"$ref": target["$id"]}
                    return {"$ref": mapping.get(r, r)}
                return {k: (mapping[v] if k == "$id" else fix(v)) for k, v in n.items()}
            if isinstance(n, list):
                return [fix(v) for v in n]
            return n
        return fix(obj)

    def _assembly_version(self):
        m = re.search(r"ErikssonDataStructure, Version=([\d.]+)", self.root.get("$type", ""))
        return m.group(1) if m else None

    def add(self, list_path, values=None, obj=None, index=None, type_name=None):
        """Append (or insert at `index`) an object to the list at `list_path` and return its
        index. `obj` defaults to new_object(list_path, type_name); `values` is a dict of
        relative paths -> values set on the new object (e.g. {"StartLoad.Live": 500})."""
        items = self.items_of(self.node(list_path))
        if items is None:
            raise EbfError(f"{list_path}: not a list")
        if obj is None:
            obj = _reset(self.new_object(list_path, type_name))
        if index is None:
            index = len(items)
        elif index < 0:
            index += len(items) + 1
        if not 0 <= index <= len(items):
            raise EbfError(f"{list_path}: index out of range")
        with self.transaction():
            items.insert(index, obj)
            self._reindex()
            self._dirty = True
            lp = format_path(parse_path(list_path))
            for rel, v in (values or {}).items():
                self.set(f"{lp}[{index}].{rel}" if not rel.startswith("[") else f"{lp}[{index}]{rel}", v)
        return index

    def append_value(self, list_path, value):
        """Append a scalar to a list of scalars (e.g. a Debonding entry's StrandIDs)."""
        items = self.items_of(self.node(list_path))
        if items is None:
            raise EbfError(f"{list_path}: not a list")
        if any(isinstance(v, (dict, list)) for v in items):
            raise EbfError(f"{list_path}: holds objects; use add")
        items.append(self._coerce(list_path, items[0], value) if items else value)
        self._dirty = True

    def remove(self, path):
        """Remove the list item at `path` (e.g. "Reinforcement.Rebar[1]"). If another part of the
        file still refers to an object defined inside it, that definition is moved there."""
        cont, key = self.locate(path)
        if not isinstance(cont, list):
            raise EbfError(f"{path}: only list items can be removed (set fields instead)")
        removed = cont.pop(key)
        self._dirty = True
        self._rehome(removed)
        self._reindex()
        return removed

    def clear(self, list_path):
        items = self.items_of(self.node(list_path))
        if items is None:
            raise EbfError(f"{list_path}: not a list")
        while items:
            removed = items.pop()
            self._rehome(removed)
        self._reindex()
        self._dirty = True

    def _rehome(self, removed):
        defs = {}

        def collect(n):
            if isinstance(n, dict):
                if "$id" in n:
                    defs[n["$id"]] = n
                for v in n.values():
                    collect(v)
            elif isinstance(n, list):
                for v in n:
                    collect(v)
        collect(removed)
        if not defs:
            return
        for rid, d in defs.items():
            slot = self._first_ref_slot(rid)
            if slot is not None:
                cont, key = slot
                cont[key] = d

    def _first_ref_slot(self, rid):
        found = []

        def walk(n):
            if found:
                return
            if isinstance(n, dict):
                for k, v in n.items():
                    if isinstance(v, dict) and v.get("$ref") == rid and len(v) == 1:
                        found.append((n, k))
                        return
                    walk(v)
            elif isinstance(n, list):
                for i, v in enumerate(n):
                    if isinstance(v, dict) and v.get("$ref") == rid and len(v) == 1:
                        found.append((n, i))
                        return
                    walk(v)
        walk(self.root)
        return found[0] if found else None

    # ---- reference order and validation

    def _walk_slots(self):
        """Yield (container, key, value) in serialization order."""
        stack = [(None, None, self.root)]
        while stack:
            cont, key, n = stack.pop()
            yield cont, key, n
            if isinstance(n, dict):
                for k in reversed(list(n.keys())):
                    stack.append((n, k, n[k]))
            elif isinstance(n, list):
                for i in range(len(n) - 1, -1, -1):
                    stack.append((n, i, n[i]))

    def normalize_references(self):
        """Make sure every $id is written before the first $ref to it (Newtonsoft resolves
        references while reading, so a forward $ref fails to load). Moves definitions forward
        when needed; a file Eriksson wrote is never changed by this."""
        for _ in range(1000):
            seen, bad = set(), None
            for cont, key, n in self._walk_slots():
                if isinstance(n, dict):
                    if "$ref" in n and len(n) == 1:
                        if n["$ref"] not in seen:
                            bad = (cont, key, n["$ref"])
                            break
                    elif "$id" in n:
                        seen.add(n["$id"])
            if bad is None:
                return
            cont, key, rid = bad
            target = self._ids.get(rid)
            if target is None:
                raise EbfError(f"dangling $ref {rid}")
            # swap: the definition moves here, its old place becomes a reference
            for c2, k2, n2 in self._walk_slots():
                if n2 is target:
                    c2[k2] = {"$ref": rid}
                    break
            cont[key] = target
            self._dirty = True
        raise EbfError("could not order references")

    def validate(self):
        """Problems that would stop Eriksson opening the file ([] when fine)."""
        self._reindex()
        problems = [f"duplicate $id {i}" for i in self._dup_ids]
        seen = set()
        for cont, key, n in self._walk_slots():
            if isinstance(n, dict):
                if "$ref" in n:
                    if len(n) != 1:
                        problems.append(f"$ref object with extra keys at {key}")
                    if n["$ref"] not in self._ids:
                        problems.append(f"dangling $ref {n['$ref']}")
                    elif n["$ref"] not in seen:
                        problems.append(f"$ref {n['$ref']} before its definition (call normalize_references)")
                if "$id" in n:
                    seen.add(n["$id"])
                if "$values" in n and not isinstance(n["$values"], list):
                    problems.append("$values that is not a list")
                ids = n.get("StrandIDs")
                if isinstance(ids, dict) and isinstance(ids.get("$values"), list):
                    v = ids["$values"]
                    if any(isinstance(i, bool) or not isinstance(i, int) or i < 1 for i in v) or len(set(v)) != len(v):
                        problems.append(f"StrandIDs {v} must be unique positive whole numbers")
                keys = list(n.keys())
                # Newtonsoft needs $id / $type first in an object
                meta = [k for k in keys if k in ("$id", "$type")]
                if meta and keys[:len(meta)] != meta:
                    problems.append(f"$id/$type not first in object at {key}")
        return problems

    # ---- paths of nodes, flattening and diff

    def path_of(self, target):
        """Path to where `target` is defined (first non-$ref occurrence)."""
        def walk(n, parts):
            if n is target:
                return parts
            if isinstance(n, dict):
                if "$ref" in n:
                    return None
                items = n.get("$values")
                if items is not None:
                    for i, v in enumerate(items):
                        r = walk(v, parts + [i])
                        if r is not None:
                            return r
                    return None
                for k, v in n.items():
                    if k.startswith("$"):
                        continue
                    r = walk(v, parts + [k])
                    if r is not None:
                        return r
            elif isinstance(n, list):
                for i, v in enumerate(n):
                    r = walk(v, parts + [i])
                    if r is not None:
                        return r
            return None
        r = walk(self.root, [])
        return format_path(r) if r is not None else None

    def flatten(self):
        """{path: scalar} for every value in the file; a $ref shows as '-> <path of target>'
        and an object's class as '<path>.$type'. $id numbers are left out (they are renumbered
        freely), so two files can be compared."""
        out = {}
        def_paths = {}

        def walk(n, parts):
            if isinstance(n, dict):
                if "$ref" in n:
                    out[format_path(parts)] = ("->", n["$ref"])
                    return
                if "$id" in n:
                    def_paths[n["$id"]] = format_path(parts)
                if "$type" in n:
                    out[format_path(parts) + ".$type" if parts else "$type"] = short_type(n["$type"])
                items = n.get("$values")
                if items is not None:
                    out[format_path(parts) + ".$count"] = len(items)
                    for i, v in enumerate(items):
                        walk(v, parts + [i])
                    return
                for k, v in n.items():
                    if not k.startswith("$"):
                        walk(v, parts + [k])
            elif isinstance(n, list):
                out[format_path(parts) + ".$count"] = len(n)
                for i, v in enumerate(n):
                    walk(v, parts + [i])
            else:
                out[format_path(parts)] = float(n) if isinstance(n, RawFloat) else n
        walk(self.root, [])
        for k, v in out.items():
            if isinstance(v, tuple):
                out[k] = "-> " + def_paths.get(v[1], f"$id {v[1]}")
        return out

    def diff(self, other, ignore=("FileName",)):
        """Differences to another document: list of {"path", "a", "b"} (a missing side is None,
        flagged by "only")."""
        a, b = self.flatten(), other.flatten()
        out = []
        for k in list(a.keys()) + [k for k in b if k not in a]:
            if k in ignore:
                continue
            if k not in b:
                out.append({"path": k, "a": a[k], "b": None, "only": "a"})
            elif k not in a:
                out.append({"path": k, "a": None, "b": b[k], "only": "b"})
            elif a[k] != b[k] and not (isinstance(a[k], float) and isinstance(b[k], float)
                                       and math.isnan(a[k]) and math.isnan(b[k])):
                out.append({"path": k, "a": a[k], "b": b[k]})
        return out


class _Transaction:
    def __init__(self, doc):
        self.doc = doc

    def __enter__(self):
        self.root = copy.deepcopy(self.doc.root)
        self.dirty = self.doc._dirty
        return self.doc

    def __exit__(self, exc_type, exc, tb):
        if exc_type is not None:
            self.doc.root = self.root
            self.doc._dirty = self.dirty
            self.doc._reindex()
        return False


_LOAD_FIELDS = ("DeadComposite", "DeadNonComposite", "Live", "Roof", "Seismic", "Pressure", "Suction", "Topping")
_FACTOR_FIELDS = ("O", "D", "E", "H_Max", "H_Min", "L", "Lr", "R", "T", "W")


def _reset(obj):
    """Clear what must not be inherited from a template / cloned item: loads, load factors
    (a new combination is included), strand id lists."""
    def zero(d, fields):
        for f in fields:
            if f in d and isinstance(d[f], float):
                d[f] = 0.0
    t = short_type(obj.get("$type", "")) if isinstance(obj, dict) else ""
    if t == "LoadCombination":
        zero(obj, _FACTOR_FIELDS)
        if "IncludeCombination" in obj:
            obj["IncludeCombination"] = True
        if "Label" in obj:
            obj["Label"] = ""
    elif t == "ConcentratedLoad":
        zero(obj, _LOAD_FIELDS)
    elif t == "DistributedLoad":
        for end in ("StartLoad", "EndLoad"):
            if isinstance(obj.get(end), dict):
                zero(obj[end], _LOAD_FIELDS)
    if isinstance(obj, dict) and isinstance(obj.get("StrandIDs"), dict) and "$values" in obj["StrandIDs"]:
        obj["StrandIDs"]["$values"] = []
    return obj


def _check_field(path, key, value):
    if not isinstance(key, str) or isinstance(value, (bool, list, dict, str)) or value is None:
        return
    if key in ENUM_RANGES:
        lo, hi = ENUM_RANGES[key]
        if not lo <= value <= hi:
            raise EbfError(f"{path}: {value} is not a valid {key} (allowed {lo}..{hi})")
    if key in MIN_ONE and value < 1:
        raise EbfError(f"{path}: must be at least 1, got {value}")
    if key in NON_NEGATIVE and value < 0:
        raise EbfError(f"{path}: cannot be negative, got {value}")


def _num(path, text):
    try:
        v = json.loads(text)
    except ValueError:
        raise EbfError(f"{path}: {text!r} is not a number")
    if not isinstance(v, (int, float)) or isinstance(v, bool):
        raise EbfError(f"{path}: {text!r} is not a number")
    return v


def _retarget_version(obj, version):
    def fix(n):
        if isinstance(n, dict):
            return {k: (re.sub(r"(ErikssonDataStructure, Version=)[\d.]+", r"\g<1>" + version, v)
                        if k == "$type" else fix(v)) for k, v in n.items()}
        if isinstance(n, list):
            return [fix(v) for v in n]
        return n
    return fix(obj)


# ---------------------------------------------------------------- bundled templates

_TEMPLATES = None


def templates():
    """{name: {"type", "lists", "object", "source"}} from ebf_api/templates/*.json."""
    global _TEMPLATES
    if _TEMPLATES is None:
        _TEMPLATES = {}
        if os.path.isdir(TEMPLATE_DIR):
            for fn in sorted(os.listdir(TEMPLATE_DIR)):
                if fn.endswith(".json"):
                    with open(os.path.join(TEMPLATE_DIR, fn), encoding="utf-8") as f:
                        _TEMPLATES[fn[:-5]] = loads(f.read())
    return _TEMPLATES


def load_template(list_path=None, type_name=None, name=None):
    tp = templates()
    if name:
        return tp.get(name)
    lp = format_path(parse_path(list_path)) if list_path else None
    for t in tp.values():
        if type_name and short_type(t["type"]) != short_type(type_name) and t["type"] != type_name:
            continue
        if lp and lp not in t.get("lists", []) and not type_name:
            continue
        return t
    return None
