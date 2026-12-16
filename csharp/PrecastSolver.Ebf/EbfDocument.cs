// Port of ebf_api/document.py: lossless, path-addressable access to Eriksson Beam .ebf files.
//
// An .ebf file is Newtonsoft JSON ($type with full assembly names, $id / $ref object references, $values
// wrappers around collections), every UTF-16 code unit shifted by +14 and written as UTF-8 without a BOM.
// EbfDocument keeps that JSON tree as parsed, so
//  * untouched files save byte for byte as they were read (number spellings such as 6E-06 and
//    1.5030000000000001 are kept, key order is kept, nothing is re-serialized);
//  * $ref is resolved transparently when reading a path, and a write through a $ref lands on the referenced
//    object (that is what Eriksson sees, because it is one object);
//  * new objects are cloned from an object of the same $type already in the file, or from the bundled
//    templates (embedded resources EbfTemplates/*.json), and get fresh $id numbers;
//  * before every save the reference order is checked: Newtonsoft needs each $id to be written before the
//    first $ref to it, so a definition is moved forward when an edit would break that.
//
// Path syntax (see README): ConcreteExtents.Length, StructuralModel.DistributedLoads[0].StartLoad.Live,
// Reinforcement.StrandGroups[-1], StructuralModel.DistributedLoads[ID=L1].EndLoad.Live. $values wrappers
// are skipped automatically, so Reinforcement.Debonding[0].StrandIDs is the list of ids.
//
// Tree values: PyDict (objects, key order kept), List<object?> (arrays), string, bool, null, long (ints),
// RawFloat (numbers read from a file) and double (numbers written by this API).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace PrecastSolver.Ebf
{
    public sealed partial class EbfDocument
    {
        public const int JsonShift = EbfJson.JsonShift;

        // Field-name rules applied by EbfDocument.Set (low-level writes): enum ranges from Eriksson's .NET
        // enums (checked with the 32-bit runtime), and fields that cannot be negative.
        public static readonly IReadOnlyDictionary<string, (int lo, int hi)> EnumRanges = new Dictionary<string, (int, int)>
        {
            ["Datum"] = (0, 1), ["StrandDiameter"] = (0, 7), ["Size"] = (0, 133), ["BarSize"] = (0, 133), ["Shape"] = (0, 12),
            ["Orientation"] = (0, 1), ["BarType"] = (0, 1), ["StartCondition"] = (0, 4), ["EndCondition"] = (0, 4),
            ["EndCondition1"] = (0, 7), ["EndCondition2"] = (0, 7), ["LossMethod"] = (0, 2), ["StrandType"] = (0, 1),
            ["CureMethod"] = (0, 1), ["LossLocations"] = (0, 1), ["ConcreteType"] = (0, 2), ["LambdaCalculationMethod"] = (0, 1),
            ["TransverseMode"] = (0, 1), ["SupportType"] = (0, 1), ["PickPoints"] = (0, 2), ["DownwardFace"] = (0, 3),
            ["ToppingType"] = (0, 1), ["ToppingAlignment"] = (0, 3), ["CalculateWidthMethod"] = (0, 1), ["LoadType"] = (0, 1),
            ["FpuEnum"] = (0, 1), ["StemSide"] = (0, 1), ["TorsionMethod"] = (0, 2), ["SimplySupportedDuration"] = (0, 4),
            ["SectionType"] = (0, 10), ["_coreshape"] = (0, 1), ["CoreShape"] = (0, 1), ["Strength"] = (0, 1), ["StressLimit"] = (0, 1),
        };
        public static readonly IReadOnlyCollection<string> MinOne = new HashSet<string>
            { "RowQuantity", "ColumnQuantity", "StemQuantity", "NumberOfRises", "Legs", "DrapePoints" };
        public static readonly IReadOnlyCollection<string> NonNegative = new HashSet<string>
        {
            "Length", "Location", "RowSpacing", "Spacing", "ZoneLength", "Quantity", "Area", "Diameter", "TotalArea",
            "StartDebondingLength", "EndDebondingLength", "FlangeWidth", "FlangeThickness", "StemHeight", "StemTopWidth",
            "StemBottomWidth", "StemSpacing", "StemWidth", "StemThickness", "FlangeLeftThickness", "FlangeRightThickness",
            "CoreQuantity", "_coreQuantity", "Width", "MidThickness", "StartThickness", "EndThickness", "Height",
            "Fc", "Fci", "Wc", "Ec", "Eci", "Humidity", "LoadMultiplier", "LeftLiftLocation", "RightLiftLocation",
            "Elevation", "StartPositionInCrossSection", "EndPositionInCrossSection", "StartPositionDownLength",
            "EndPositionDownLength", "PercentPull", "FirstHeight", "SecondHeight",
        };

        /// <summary>Sentinel for "no default given" (Python's Ellipsis default of get()).</summary>
        public static readonly object NoDefault = new object();

        // ---------------------------------------------------------------- module-level functions

        /// <summary>net_double: a double as Newtonsoft (.NET Framework "R") writes it.</summary>
        public static string NetDouble(double value) => EbfNum.NetDouble(value);
        public static string NetDouble(object value) => EbfNum.NetDouble(PyV.D(value));

        /// <summary>Serialize a tree exactly as Newtonsoft's Formatting.None does (keys in order, no spaces).</summary>
        public static string Dumps(object? node) => EbfJson.Dumps(node);

        /// <summary>json.loads with numbers kept as written (RawFloat).</summary>
        public static object? Loads(string text) => EbfJson.Loads(text);

        public static string Shift(string text, int amount) => EbfJson.Shift(text, amount);

        static readonly Regex Token = new Regex(@"\G\s*(?:([^.\[\]]+)|\[([^\]]*)\])\s*\.?", RegexOptions.CultureInvariant);
        static readonly Regex IntIndex = new Regex(@"^-?[0-9]+\z", RegexOptions.CultureInvariant);

        /// <summary>'A.B[0].C[ID=L1]' -> ['A', 'B', 0, 'C', ('ID', 'L1')] (strings, ints, (key, value) tuples).</summary>
        public static List<object> ParsePath(string path)
        {
            var out_ = new List<object>();
            int pos = 0;
            path = PyStrip(path);
            while (pos < path.Length)
            {
                var m = Token.Match(path, pos);
                if (!m.Success || m.Index != pos || m.Index + m.Length == pos)
                    throw new EbfError($"bad path {PyV.ReprStr(path)} at {PyV.ReprStr(path.Substring(pos))}");
                if (m.Groups[1].Success)
                {
                    out_.Add(PyStrip(m.Groups[1].Value));
                }
                else
                {
                    var idx = PyStrip(m.Groups[2].Value);
                    if (IntIndex.IsMatch(idx)) out_.Add(int.Parse(idx, System.Globalization.CultureInfo.InvariantCulture));
                    else if (idx.IndexOf('=') >= 0)
                    {
                        int eq = idx.IndexOf('=');
                        out_.Add((PyStrip(idx.Substring(0, eq)), PyStrip(idx.Substring(eq + 1)).Trim('\'', '"')));
                    }
                    else throw new EbfError($"bad index [{idx}] in {PyV.ReprStr(path)}");
                }
                pos = m.Index + m.Length;
            }
            return out_;
        }

        /// <summary>parse_path for a path given as parts already.</summary>
        public static List<object> ParsePath(IEnumerable<object> parts) => parts.ToList();

        static List<object> Parts(object path)
        {
            if (path is string s) return ParsePath(s);
            if (path is IEnumerable<object> e) return e.ToList();
            throw new EbfError($"bad path {PyV.Repr(path)}");
        }

        public static string FormatPath(IEnumerable<object> parts)
        {
            var sb = new StringBuilder();
            foreach (var p in parts)
            {
                if (p is int || p is long) sb.Append('[').Append(PyV.Str(p)).Append(']');
                else if (p is ValueTuple<string, string> t) sb.Append('[').Append(t.Item1).Append('=').Append(t.Item2).Append(']');
                else { if (sb.Length > 0) sb.Append('.'); sb.Append((string)p); }
            }
            return sb.ToString();
        }

        /// <summary>'Eriksson.Core.Project.Beam.Rebar, ErikssonDataStructure, ...' -> 'Rebar'</summary>
        public static string ShortType(string? t)
        {
            if (string.IsNullOrEmpty(t)) return "";
            string head = t!.Split(',')[0];
            if (t.Contains("`1[["))   // collection: name the element type
            {
                int i = t.IndexOf("[[", StringComparison.Ordinal);
                head = t.Substring(i + 2).Split(',')[0];
            }
            var parts = head.Split('.');
            return parts[parts.Length - 1];
        }
        internal static string ShortType(object? t) => ShortType(t as string);

        static readonly char[] PyWs = new[] { 0x20, 0x09, 0x0A, 0x0D, 0x0B, 0x0C, 0x1C, 0x1D, 0x1E, 0x1F, 0x85, 0xA0,
            0x1680, 0x2000, 0x2001, 0x2002, 0x2003, 0x2004, 0x2005, 0x2006, 0x2007, 0x2008, 0x2009, 0x200A,
            0x2028, 0x2029, 0x202F, 0x205F, 0x3000 }.Select(c => (char)c).ToArray();   // Python str.strip() whitespace
        internal static string PyStrip(string s) => s.Trim(PyWs);

        // ---------------------------------------------------------------- the document

        public object? Root { get; set; }
        public string? Path { get; set; }
        readonly byte[]? _original;
        bool _dirty;
        bool _bom;
        Dictionary<PyKey, PyDict?> _ids = new Dictionary<PyKey, PyDict?>();
        List<object?> _dupIds = new List<object?>();
        long _nextId;

        public EbfDocument(object? root, byte[]? originalBytes = null, string? path = null)
        {
            Root = root;
            Path = path;
            _original = originalBytes;
            _dirty = false;
            Reindex();
        }

        // ---- load / save

        public static EbfDocument Open(string path)
        {
            var data = File.ReadAllBytes(path);
            var doc = FromBytes(data);
            doc.Path = System.IO.Path.GetFullPath(path);
            return doc;
        }

        public static EbfDocument FromBytes(byte[] data)
        {
            bool bom = data.Length >= 3 && data[0] == 0xEF && data[1] == 0xBB && data[2] == 0xBF;   // Eriksson writes none; accept one
            var cps = EbfJson.DecodeUtf8(data, bom ? 3 : 0);
            if (cps.Count == 0 || cps[0] - JsonShift != '{')
                throw new EbfError("not a shifted-JSON .ebf file (legacy BinaryFormatter files are not supported)");
            var doc = new EbfDocument(EbfJson.Loads(EbfJson.FromCodePoints(cps, -JsonShift)), originalBytes: data);
            doc._bom = bom;
            return doc;
        }

        /// <summary>From plain (decoded, unshifted) JSON text, e.g. the output of eriksson_beam decode.</summary>
        public static EbfDocument FromJsonText(string text) => new EbfDocument(EbfJson.Loads(text));

        public string ToJsonText()
        {
            NormalizeReferences();
            return EbfJson.Dumps(Root);
        }

        public byte[] ToBytes()
        {
            var text = ToJsonText();
            var data = EbfJson.ShiftEncode(text, JsonShift);
            if (!_bom) return data;
            var withBom = new byte[data.Length + 3];
            withBom[0] = 0xEF; withBom[1] = 0xBB; withBom[2] = 0xBF;
            Buffer.BlockCopy(data, 0, withBom, 3, data.Length);
            return withBom;
        }

        public string Save(string? path = null)
        {
            path = string.IsNullOrEmpty(path) ? Path : path;
            if (string.IsNullOrEmpty(path)) throw new EbfError("no path to save to");
            var problems = Validate();
            if (problems.Count > 0)
                throw new EbfError("refusing to save an invalid document: " + string.Join("; ", problems.Take(5)));
            var data = ToBytes();
            File.WriteAllBytes(path!, data);
            Path = System.IO.Path.GetFullPath(path!);
            return Path;
        }

        public bool Modified => _dirty;

        /// <summary>Python's `with doc.transaction():` - if the body throws, the document is put back exactly as it was.</summary>
        public T Transaction<T>(Func<T> body)
        {
            var saved = PyDict.DeepCopyValue(Root);
            var dirty = _dirty;
            try
            {
                return body();
            }
            catch
            {
                Root = saved;
                _dirty = dirty;
                Reindex();
                throw;
            }
        }

        public void Transaction(Action body) => Transaction<object?>(() => { body(); return null; });

        public EbfDocument Copy() => new EbfDocument(PyDict.DeepCopyValue(Root), _original, Path);

        // ---- index of $id

        void Reindex()
        {
            _ids = new Dictionary<PyKey, PyDict?>();
            var dup = new List<object?>();
            void Walk(object? n)
            {
                if (n is PyDict d)
                {
                    var i = d.Get("$id");
                    if (i != null)
                    {
                        var k = new PyKey(i);
                        if (_ids.ContainsKey(k)) dup.Add(i);
                        _ids[k] = d;
                    }
                    foreach (var kv in d) Walk(kv.Value);
                }
                else if (n is List<object?> l)
                {
                    foreach (var v in l) Walk(v);
                }
            }
            Walk(Root);
            _dupIds = dup;
            long mx = 0;
            foreach (var k in _ids.Keys)
            {
                var s = PyV.Str(k.Value);
                if (s.Length > 0 && s.All(c => c >= '0' && c <= '9') && long.TryParse(s, out var v) && v > mx) mx = v;
            }
            _nextId = mx + 1;
        }

        /// <summary>The $id values currently indexed (Python's doc._ids keys), for tests.</summary>
        public List<object?> IdKeys() => _ids.Keys.Select(k => k.Value).ToList();
        internal void ReindexForTests() => Reindex();

        public string NewId()
        {
            while (_ids.ContainsKey(new PyKey(_nextId.ToString(System.Globalization.CultureInfo.InvariantCulture)))) _nextId++;
            var i = _nextId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            _nextId++;
            _ids[new PyKey(i)] = null;   // reserved until Reindex
            return i;
        }

        /// <summary>A {"$ref": n} stub -> the object it refers to (anything else unchanged).</summary>
        public object? Deref(object? node)
        {
            int seen = 0;
            while (node is PyDict d && d.Has("$ref"))
            {
                var r = d["$ref"];
                PyDict? target = null;
                if (r != null) _ids.TryGetValue(new PyKey(r), out target);
                if (target == null) throw new EbfError($"dangling $ref {PyV.Str(r)}");
                node = target;
                seen++;
                if (seen > 50) throw new EbfError("reference cycle");
            }
            return node;
        }

        /// <summary>The list behind a collection node ({"$type", "$values"} wrapper or a bare list).</summary>
        public static List<object?>? ItemsOf(object? node)
        {
            if (node is PyDict d && d.Has("$values")) return d["$values"] as List<object?>;
            if (node is List<object?> l) return l;
            return null;
        }

        // ---- path navigation

        (object cont, object key) Step(object? node, object part, string pathForError)
        {
            node = Deref(node);
            if (part is string name)
            {
                if (!(node is PyDict d) || d.Has("$values")) throw new EbfError($"{pathForError}: '{name}' is not a field here");
                if (!d.Has(name))
                {
                    var have = string.Join(", ", d.Keys.Where(k => !k.StartsWith("$", StringComparison.Ordinal)));
                    if (have.Length > 300) have = have.Substring(0, 300);
                    throw new EbfError($"{pathForError}: no field '{name}' (have: {have})");
                }
                return (d, name);
            }
            var items = ItemsOf(node);
            if (items == null) throw new EbfError($"{pathForError}: not a list");
            if (part is ValueTuple<string, string> kw)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    var it = Deref(items[i]);
                    if (it is PyDict id && PyV.Str(id.Get(kw.Item1)) == kw.Item2) return (items, i);
                }
                throw new EbfError($"{pathForError}: no item with {kw.Item1}={kw.Item2}");
            }
            int p = Convert.ToInt32(part, System.Globalization.CultureInfo.InvariantCulture);
            int idx = p < 0 ? p + items.Count : p;
            if (!(0 <= idx && idx < items.Count))
                throw new EbfError($"{pathForError}: index {p} out of range (list has {items.Count})");
            return (items, idx);
        }

        /// <summary>-> (container, key) of the slot `path` names; container is a PyDict (key string) or a list (key int).</summary>
        public (object container, object key) Locate(object path)
        {
            var parts = Parts(path);
            if (parts.Count == 0) throw new EbfError("empty path");
            object? node = Root;
            for (int n = 0; n < parts.Count; n++)
            {
                var (cont, key) = Step(node, parts[n], FormatPath(parts.Take(n + 1)));
                if (n == parts.Count - 1) return (cont, key);
                node = GetSlot(cont, key);
            }
            throw new InvalidOperationException();
        }

        internal static object? GetSlot(object cont, object key) =>
            cont is PyDict d ? d[(string)key] : ((List<object?>)cont)[(int)key];

        internal static void SetSlot(object cont, object key, object? value)
        {
            if (cont is PyDict d) d[(string)key] = value;
            else ((List<object?>)cont)[(int)key] = value;
        }

        /// <summary>The live node at `path` (PyDict / list / scalar), with $ref resolved.</summary>
        public object? Node(object path)
        {
            if (Parts(path).Count == 0) return Root;
            var (cont, key) = Locate(path);
            return Deref(GetSlot(cont, key));
        }

        public bool Exists(object path)
        {
            try { Locate(path); return true; }
            catch (EbfError) { return false; }
        }

        /// <summary>Value at `path`: scalars as plain values, objects / lists as plain resolved copies (no $type / $id
        /// bookkeeping; `_type` names the class). Throws EbfError if missing.</summary>
        public object? Get(object path) => Get(path, NoDefault);

        /// <summary>Value at `path`, or `default` when the path does not exist.</summary>
        public object? Get(object path, object? @default)
        {
            object? n;
            try { n = Node(path); }
            catch (EbfError)
            {
                if (!ReferenceEquals(@default, NoDefault)) return @default;
                throw;
            }
            return Plain(n);
        }

        public object? Plain(object? node) => Plain(node, new HashSet<object>(RefEq.Instance));

        object? Plain(object? node, HashSet<object> stack)
        {
            node = Deref(node);
            if (node is PyDict d)
            {
                if (stack.Contains(d)) return PyDict.Of("_ref", "(cycle)");
                stack.Add(d);
                try
                {
                    if (d.Has("$values"))
                    {
                        var vals = d["$values"];
                        if (vals is List<object?> vl) return vl.Select(v => Plain(v, stack)).ToList();
                        return Plain(vals, stack);
                    }
                    var out_ = new PyDict();
                    foreach (var kv in d)
                    {
                        if (kv.Key == "$id" || kv.Key == "$type") continue;
                        if ((kv.Key == "parent" || kv.Key == "Parent" || kv.Key == "Section") && kv.Value is PyDict rv && rv.Has("$ref"))
                        {
                            out_[kv.Key] = PyDict.Of("_ref", PathOf(Deref(rv)));
                            continue;
                        }
                        out_[kv.Key] = Plain(kv.Value, stack);
                    }
                    if (d.Has("$type")) out_["_type"] = ShortType(d["$type"]);
                    return out_;
                }
                finally { stack.Remove(d); }
            }
            if (node is List<object?> l) return l.Select(v => Plain(v, stack)).ToList();
            if (node is RawFloat r) return r.Value;
            return node;
        }

        public string? TypeOf(object path)
        {
            var n = Node(path);
            return n is PyDict d ? d.Get("$type") as string : null;
        }

        // ---- writing values

        /// <summary>Set a scalar (or a list of scalars, e.g. StrandIDs) at `path`, keeping the field's JSON kind:
        /// an int field stays an int (enums are ints), a float field is written as a .NET double, a bool stays a
        /// bool. Writing the value it already has changes nothing.</summary>
        public void Set(string path, object? value)
        {
            value = PyV.Norm(value);
            var (cont, key) = Locate(path);
            if (key is string ks && ks.StartsWith("$", StringComparison.Ordinal))
                throw new EbfError($"{path}: $type / $id / $ref / $values are bookkeeping and cannot be set");
            var cur = Deref(GetSlot(cont, key));
            var nw = Coerce(path, cur, value);
            CheckField(path, key, nw);
            if (cur is PyDict cd)   // list of scalars inside a $values wrapper
            {
                var vals = (List<object?>)cd["$values"]!;
                if (!PyV.Eq(vals, nw))
                {
                    var nl = (List<object?>)nw!;
                    vals.Clear(); vals.AddRange(nl);
                    _dirty = true;
                }
                return;
            }
            if (cur is List<object?> cl)
            {
                if (!PyV.Eq(cl, nw))
                {
                    var nl = (List<object?>)nw!;
                    cl.Clear(); cl.AddRange(nl);
                    _dirty = true;
                }
                return;
            }
            if (SameType(cur, nw) && PyV.Eq(cur, nw) && !(PyV.IsFloat(cur) && double.IsNaN(PyV.D(cur))))
                return;                         // same value: keep the original spelling
            if (cur is RawFloat rf && PyV.IsFloat(nw) && rf.Value == PyV.D(nw)) return;
            SetSlot(cont, key, nw);
            _dirty = true;
        }

        static bool SameType(object? a, object? b)
        {
            if (a == null || b == null) return a == null && b == null;
            if (a is RawFloat || b is RawFloat) return a is RawFloat && b is RawFloat;
            if (a is bool || b is bool) return a is bool && b is bool;
            if (PyV.IsInt(a) && PyV.IsInt(b)) return true;
            if (PyV.IsFloat(a) && PyV.IsFloat(b)) return true;
            return a.GetType() == b.GetType();
        }

        object? Coerce(string path, object? cur, object? value)
        {
            if (value is RawFloat rv) value = rv.Value;
            if (cur is bool)
            {
                if (value is string sv && (sv.ToLowerInvariant() == "true" || sv.ToLowerInvariant() == "false"))
                    return sv.ToLowerInvariant() == "true";
                if (!(value is bool)) throw new EbfError($"{path}: expects true/false, got {PyV.Repr(value)}");
                return value;
            }
            if (PyV.IsInt(cur))
            {
                if (value is bool) throw new EbfError($"{path}: expects an integer, got {PyV.Repr(value)}");
                if (value is string s1) value = Num(path, s1);
                if (!PyV.IsNum(value) || PyV.D(value) != (double)PyV.L(value))
                    throw new EbfError($"{path}: expects an integer (enum or count), got {PyV.Repr(value)}");
                return PyV.L(value);
            }
            if (PyV.IsFloat(cur))
            {
                if (value is bool) throw new EbfError($"{path}: expects a number, got {PyV.Repr(value)}");
                if (value is string s2) value = Num(path, s2);
                if (!PyV.IsNum(value) || double.IsNaN(PyV.D(value)) || double.IsInfinity(PyV.D(value)))
                    throw new EbfError($"{path}: expects a finite number, got {PyV.Repr(value)}");
                return PyV.D(value);
            }
            if (cur is string)
            {
                if (!(value is string)) throw new EbfError($"{path}: expects text, got {PyV.Repr(value)}");
                return value;
            }
            if (cur == null)
            {
                if (value is PyDict || value is List<object?>) throw new EbfError($"{path}: is null; only a scalar can be written here");
                return value;
            }
            if ((cur is PyDict pd && pd.Has("$values")) || cur is List<object?>)
            {
                var items = ItemsOf(cur) ?? new List<object?>();
                if (!(value is List<object?> vl)) throw new EbfError($"{path}: is a list; give a list");
                if (items.Any(v => v is PyDict || v is List<object?>) || vl.Any(v => v is PyDict || v is List<object?>))
                    throw new EbfError($"{path}: is a list of objects; use add / remove instead of set");
                object? proto = items.Count > 0 ? items[0] : (path.EndsWith("IDs", StringComparison.Ordinal) ? (object)0L : null);
                var out_ = new List<object?>();
                foreach (var v in vl) out_.Add(proto != null ? Coerce(path, proto, v) : v);
                return out_;
            }
            throw new EbfError($"{path}: is an object; set its fields, or use add / remove for list items");
        }

        // ---- structural edits

        public int ListLen(object path)
        {
            var items = ItemsOf(Node(path));
            if (items == null) throw new EbfError($"{PathText(path)}: not a list");
            return items.Count;
        }

        static string PathText(object path) => path is string s ? s : PyV.Repr(PyV.Norm(path));

        /// <summary>Deep copy of an object with fresh $id numbers. References inside the copy to objects inside the
        /// copy are re-pointed; references to objects outside it are kept.</summary>
        public object? Clone(object nodeOrPath)
        {
            var src = nodeOrPath is string s ? Node(s) : Deref(nodeOrPath);
            var inner = new List<object?>();
            void Collect(object? n)
            {
                if (n is PyDict d)
                {
                    if (d.Has("$id")) inner.Add(d["$id"]);
                    foreach (var kv in d) Collect(kv.Value);
                }
                else if (n is List<object?> l) foreach (var v in l) Collect(v);
            }
            Collect(src);
            var mapping = new Dictionary<PyKey, object?>();
            foreach (var old in inner) mapping[new PyKey(old)] = NewId();
            object? Cp(object? n)
            {
                if (n is PyDict d)
                {
                    if (d.Has("$ref"))
                    {
                        var r = d["$ref"];
                        return PyDict.Of("$ref", mapping.TryGetValue(new PyKey(r), out var m) ? m : r);
                    }
                    var o = new PyDict();
                    foreach (var kv in d) o[kv.Key] = kv.Key == "$id" ? mapping[new PyKey(kv.Value)] : Cp(kv.Value);
                    return o;
                }
                if (n is List<object?> l) return l.Select(Cp).ToList();
                return n;
            }
            return Cp(src);
        }

        /// <summary>All object definitions whose $type short name (or full name) is `typeName`.</summary>
        public List<PyDict> FindByType(string typeName)
        {
            var out_ = new List<PyDict>();
            void Walk(object? n)
            {
                if (n is PyDict d)
                {
                    var t = d.Get("$type") as string;
                    if (!string.IsNullOrEmpty(t) && !d.Has("$values") && (t == typeName || ShortType(t) == typeName)) out_.Add(d);
                    foreach (var kv in d) Walk(kv.Value);
                }
                else if (n is List<object?> l) foreach (var v in l) Walk(v);
            }
            Walk(Root);
            return out_;
        }

        /// <summary>A fresh object for the list at `listPath` (or of `typeName`): the bundled template (an object
        /// Eriksson wrote for that list), else a clone of the list's last item, else a clone of any same-type object
        /// elsewhere in this file. It is not inserted yet (see Add).</summary>
        public object? NewObject(string? listPath = null, string? typeName = null)
        {
            var items = !string.IsNullOrEmpty(listPath) ? ItemsOf(Node(listPath!)) : null;
            if (typeName == null && !string.IsNullOrEmpty(listPath)) typeName = ElementType(listPath!);
            if (LoadTemplate(listPath: listPath, typeName: typeName) != null) return FromTemplate(listPath, typeName);
            if (items != null && items.Count > 0)
            {
                var last = Deref(items[items.Count - 1]);
                if (last is PyDict ld && (typeName == null || ShortType(ld.Get("$type")) == ShortType(typeName)
                                          || PyV.Eq(ld.Get("$type"), typeName)))
                    return Clone(ld);
            }
            if (!string.IsNullOrEmpty(typeName))
            {
                var found = FindByType(typeName!);
                if (found.Count > 0) return Clone(found[0]);
            }
            throw new EbfError($"no object of type {(string.IsNullOrEmpty(typeName) ? "?" : typeName)} in this file and no bundled template for "
                               + $"{(string.IsNullOrEmpty(listPath) ? typeName : listPath)}");
        }

        string? ElementType(string listPath)
        {
            var n = Node(listPath);
            var t = n is PyDict d ? (d.Get("$type", "") as string ?? "") : "";
            int i = t.IndexOf("[[", StringComparison.Ordinal);
            if (i >= 0)
            {
                var rest = t.Substring(i + 2);
                int j = rest.IndexOf("]]", StringComparison.Ordinal);
                return j >= 0 ? rest.Substring(0, j) : rest;
            }
            return null;
        }

        object? FromTemplate(string? listPath, string? typeName)
        {
            var tpl = LoadTemplate(listPath: listPath, typeName: typeName);
            if (tpl == null)
                throw new EbfError($"no object of type {(string.IsNullOrEmpty(typeName) ? "?" : typeName)} in this file and no bundled template for "
                                   + $"{(string.IsNullOrEmpty(listPath) ? typeName : listPath)}");
            var obj = PyDict.DeepCopyValue(tpl["object"]);   // numbers stay RawFloat (spelling kept)
            // assembly version of this file
            var version = AssemblyVersion();
            if (!string.IsNullOrEmpty(version)) obj = RetargetVersion(obj, version!);
            // external references were stored as {"$ref": "@path"}: point them at this file's object
            var inner = new List<object?>();
            void Collect(object? n)
            {
                if (n is PyDict d)
                {
                    if (d.Has("$id")) inner.Add(d["$id"]);
                    foreach (var kv in d) Collect(kv.Value);
                }
                else if (n is List<object?> l) foreach (var v in l) Collect(v);
            }
            Collect(obj);
            var mapping = new Dictionary<PyKey, object?>();
            foreach (var old in inner) mapping[new PyKey(old)] = NewId();
            object? Fix(object? n)
            {
                if (n is PyDict d)
                {
                    if (d.Has("$ref"))
                    {
                        var r = d["$ref"];
                        if (r is string rs && rs.StartsWith("@", StringComparison.Ordinal))
                        {
                            var target = Node(rs.Substring(1)) as PyDict;
                            if (target == null || !target.Has("$id")) throw new EbfError($"template reference target {rs.Substring(1)} has no $id");
                            return PyDict.Of("$ref", target["$id"]);
                        }
                        return PyDict.Of("$ref", mapping.TryGetValue(new PyKey(r), out var m) ? m : r);
                    }
                    var o = new PyDict();
                    foreach (var kv in d) o[kv.Key] = kv.Key == "$id" ? mapping[new PyKey(kv.Value)] : Fix(kv.Value);
                    return o;
                }
                if (n is List<object?> l) return l.Select(Fix).ToList();
                return n;
            }
            return Fix(obj);
        }

        static readonly Regex VersionRe = new Regex(@"ErikssonDataStructure, Version=([0-9.]+)", RegexOptions.CultureInvariant);
        static readonly Regex VersionSub = new Regex(@"(ErikssonDataStructure, Version=)[0-9.]+", RegexOptions.CultureInvariant);

        string? AssemblyVersion()
        {
            var t = (Root as PyDict)?.Get("$type", "") as string ?? "";
            var m = VersionRe.Match(t);
            return m.Success ? m.Groups[1].Value : null;
        }

        static object? RetargetVersion(object? obj, string version)
        {
            object? Fix(object? n)
            {
                if (n is PyDict d)
                {
                    var o = new PyDict();
                    foreach (var kv in d)
                        o[kv.Key] = kv.Key == "$type" && kv.Value is string s
                            ? VersionSub.Replace(s, m => m.Groups[1].Value + version)
                            : Fix(kv.Value);
                    return o;
                }
                if (n is List<object?> l) return l.Select(Fix).ToList();
                return n;
            }
            return Fix(obj);
        }

        /// <summary>Append (or insert at `index`) an object to the list at `listPath` and return its index. `obj`
        /// defaults to NewObject(listPath, typeName); `values` is a dict of relative paths -> values set on the new
        /// object (e.g. {"StartLoad.Live": 500}).</summary>
        public int Add(string listPath, object? values = null, object? obj = null, int? index = null, string? typeName = null)
        {
            var items = ItemsOf(Node(listPath));
            if (items == null) throw new EbfError($"{listPath}: not a list");
            if (obj == null) obj = Reset(NewObject(listPath, typeName));
            int idx;
            if (index == null) idx = items.Count;
            else if (index.Value < 0) idx = index.Value + items.Count + 1;
            else idx = index.Value;
            if (!(0 <= idx && idx <= items.Count)) throw new EbfError($"{listPath}: index out of range");
            values = PyV.Norm(values);
            var obj_ = obj;
            Transaction(() =>
            {
                items.Insert(idx, obj_);
                Reindex();
                _dirty = true;
                var lp = FormatPath(ParsePath(listPath));
                if (values != null && PyV.Truthy(values))
                {
                    if (!(values is PyDict vd))
                        throw new PyAttributeError($"'{PyV.TypeName(values)}' object has no attribute 'items'");
                    foreach (var kv in vd)
                        Set(!kv.Key.StartsWith("[", StringComparison.Ordinal) ? $"{lp}[{idx}].{kv.Key}" : $"{lp}[{idx}]{kv.Key}", kv.Value);
                }
            });
            return idx;
        }

        /// <summary>Append a scalar to a list of scalars (e.g. a Debonding entry's StrandIDs).</summary>
        public void AppendValue(string listPath, object? value)
        {
            value = PyV.Norm(value);
            var items = ItemsOf(Node(listPath));
            if (items == null) throw new EbfError($"{listPath}: not a list");
            if (items.Any(v => v is PyDict || v is List<object?>)) throw new EbfError($"{listPath}: holds objects; use add");
            items.Add(items.Count > 0 ? Coerce(listPath, items[0], value) : value);
            _dirty = true;
        }

        /// <summary>Remove the list item at `path` (e.g. "Reinforcement.Rebar[1]"). If another part of the file still
        /// refers to an object defined inside it, that definition is moved there.</summary>
        public object? Remove(string path)
        {
            var (cont, key) = Locate(path);
            if (!(cont is List<object?> l)) throw new EbfError($"{path}: only list items can be removed (set fields instead)");
            int i = (int)key;
            var removed = l[i];
            l.RemoveAt(i);
            _dirty = true;
            Rehome(removed);
            Reindex();
            return removed;
        }

        public void Clear(string listPath)
        {
            var items = ItemsOf(Node(listPath));
            if (items == null) throw new EbfError($"{listPath}: not a list");
            while (items.Count > 0)
            {
                var removed = items[items.Count - 1];
                items.RemoveAt(items.Count - 1);
                Rehome(removed);
            }
            Reindex();
            _dirty = true;
        }

        void Rehome(object? removed)
        {
            var defs = new List<(object? id, PyDict d)>();
            var seenIds = new Dictionary<PyKey, int>();
            void Collect(object? n)
            {
                if (n is PyDict d)
                {
                    if (d.Has("$id"))
                    {
                        var k = new PyKey(d["$id"]);
                        if (seenIds.TryGetValue(k, out var at)) defs[at] = (d["$id"], d);   // dict: last wins, first position
                        else { seenIds[k] = defs.Count; defs.Add((d["$id"], d)); }
                    }
                    foreach (var kv in d) Collect(kv.Value);
                }
                else if (n is List<object?> l) foreach (var v in l) Collect(v);
            }
            Collect(removed);
            if (defs.Count == 0) return;
            foreach (var (rid, d) in defs)
            {
                var slot = FirstRefSlot(rid);
                if (slot != null) SetSlot(slot.Value.cont, slot.Value.key, d);
            }
        }

        (object cont, object key)? FirstRefSlot(object? rid)
        {
            (object cont, object key)? found = null;
            bool IsRef(object? v) => v is PyDict vd && vd.Count == 1 && PyV.Eq(vd.Get("$ref"), rid) && vd.Has("$ref");
            void Walk(object? n)
            {
                if (found != null) return;
                if (n is PyDict d)
                {
                    foreach (var kv in d)
                    {
                        if (IsRef(kv.Value)) { found = (d, kv.Key); return; }
                        Walk(kv.Value);
                        if (found != null) return;
                    }
                }
                else if (n is List<object?> l)
                {
                    for (int i = 0; i < l.Count; i++)
                    {
                        if (IsRef(l[i])) { found = (l, i); return; }
                        Walk(l[i]);
                        if (found != null) return;
                    }
                }
            }
            Walk(Root);
            return found;
        }

        // ---- reference order and validation

        /// <summary>Yield (container, key, value) in serialization order.</summary>
        IEnumerable<(object? cont, object? key, object? n)> WalkSlots()
        {
            var stack = new Stack<(object? cont, object? key, object? n)>();
            stack.Push((null, null, Root));
            while (stack.Count > 0)
            {
                var item = stack.Pop();
                yield return item;
                var n = item.n;
                if (n is PyDict d)
                {
                    var keys = d.Keys.ToList();
                    for (int i = keys.Count - 1; i >= 0; i--) stack.Push((d, keys[i], d[keys[i]]));
                }
                else if (n is List<object?> l)
                {
                    for (int i = l.Count - 1; i >= 0; i--) stack.Push((l, i, l[i]));
                }
            }
        }

        /// <summary>Make sure every $id is written before the first $ref to it (Newtonsoft resolves references while
        /// reading, so a forward $ref fails to load). Moves definitions forward when needed; a file Eriksson wrote is
        /// never changed by this.</summary>
        public void NormalizeReferences()
        {
            for (int iter = 0; iter < 1000; iter++)
            {
                var seen = new HashSet<PyKey>();
                (object? cont, object? key, object? rid)? bad = null;
                foreach (var (cont, key, n) in WalkSlots())
                {
                    if (n is PyDict d)
                    {
                        if (d.Has("$ref") && d.Count == 1)
                        {
                            if (!seen.Contains(new PyKey(d["$ref"])))
                            {
                                bad = (cont, key, d["$ref"]);
                                break;
                            }
                        }
                        else if (d.Has("$id")) seen.Add(new PyKey(d["$id"]));
                    }
                }
                if (bad == null) return;
                var (bc, bk, rid) = bad.Value;
                PyDict? target = null;
                if (rid != null) _ids.TryGetValue(new PyKey(rid), out target);
                if (target == null) throw new EbfError($"dangling $ref {PyV.Str(rid)}");
                // swap: the definition moves here, its old place becomes a reference
                foreach (var (c2, k2, n2) in WalkSlots())
                {
                    if (ReferenceEquals(n2, target))
                    {
                        SetSlot(c2!, k2!, PyDict.Of("$ref", rid));
                        break;
                    }
                }
                SetSlot(bc!, bk!, target);
                _dirty = true;
            }
            throw new EbfError("could not order references");
        }

        /// <summary>Problems that would stop Eriksson opening the file ([] when fine).</summary>
        public List<string> Validate()
        {
            Reindex();
            var problems = _dupIds.Select(i => $"duplicate $id {PyV.Str(i)}").ToList();
            var seen = new HashSet<PyKey>();
            foreach (var (cont, key, n) in WalkSlots())
            {
                if (!(n is PyDict d)) continue;
                if (d.Has("$ref"))
                {
                    var r = d["$ref"];
                    if (d.Count != 1) problems.Add($"$ref object with extra keys at {PyV.Str(key)}");
                    if (!_ids.ContainsKey(new PyKey(r))) problems.Add($"dangling $ref {PyV.Str(r)}");
                    else if (!seen.Contains(new PyKey(r))) problems.Add($"$ref {PyV.Str(r)} before its definition (call normalize_references)");
                }
                if (d.Has("$id")) seen.Add(new PyKey(d["$id"]));
                if (d.Has("$values") && !(d["$values"] is List<object?>)) problems.Add("$values that is not a list");
                var ids = d.Get("StrandIDs");
                if (ids is PyDict idd && idd.Get("$values") is List<object?> v)
                {
                    bool badId = v.Any(i => i is bool || !PyV.IsInt(i) || PyV.L(i) < 1);
                    int distinct = new HashSet<PyKey>(v.Select(i => new PyKey(i))).Count;
                    if (badId || distinct != v.Count) problems.Add($"StrandIDs {PyV.Repr(v)} must be unique positive whole numbers");
                }
                var keys = d.Keys.ToList();
                // Newtonsoft needs $id / $type first in an object
                var meta = keys.Where(k => k == "$id" || k == "$type").ToList();
                if (meta.Count > 0 && !keys.Take(meta.Count).SequenceEqual(meta))
                    problems.Add($"$id/$type not first in object at {PyV.Str(key)}");
            }
            return problems;
        }

        // ---- paths of nodes, flattening and diff

        /// <summary>Path to where `target` is defined (first non-$ref occurrence).</summary>
        public string? PathOf(object? target)
        {
            List<object>? Walk(object? n, List<object> parts)
            {
                if (ReferenceEquals(n, target)) return parts;
                if (n is PyDict d)
                {
                    if (d.Has("$ref")) return null;
                    var items = d.Get("$values");
                    if (items != null)
                    {
                        if (items is List<object?> il)
                            for (int i = 0; i < il.Count; i++)
                            {
                                var r = Walk(il[i], new List<object>(parts) { i });
                                if (r != null) return r;
                            }
                        return null;
                    }
                    foreach (var kv in d)
                    {
                        if (kv.Key.StartsWith("$", StringComparison.Ordinal)) continue;
                        var r = Walk(kv.Value, new List<object>(parts) { kv.Key });
                        if (r != null) return r;
                    }
                }
                else if (n is List<object?> l)
                {
                    for (int i = 0; i < l.Count; i++)
                    {
                        var r = Walk(l[i], new List<object>(parts) { i });
                        if (r != null) return r;
                    }
                }
                return null;
            }
            var res = Walk(Root, new List<object>());
            return res != null ? FormatPath(res) : null;
        }

        sealed class RefMark { public object? Rid; }

        /// <summary>{path: scalar} for every value in the file; a $ref shows as '-> &lt;path of target&gt;' and an object's
        /// class as '&lt;path&gt;.$type'. $id numbers are left out (they are renumbered freely), so two files can be compared.</summary>
        public PyDict Flatten()
        {
            var out_ = new PyDict();
            var defPaths = new Dictionary<PyKey, string>();
            void Walk(object? n, List<object> parts)
            {
                if (n is PyDict d)
                {
                    if (d.Has("$ref")) { out_[FormatPath(parts)] = new RefMark { Rid = d["$ref"] }; return; }
                    if (d.Has("$id")) defPaths[new PyKey(d["$id"])] = FormatPath(parts);
                    if (d.Has("$type")) out_[parts.Count > 0 ? FormatPath(parts) + ".$type" : "$type"] = ShortType(d["$type"]);
                    var items = d.Get("$values");
                    if (items != null)
                    {
                        var il = items as List<object?> ?? new List<object?>();
                        out_[FormatPath(parts) + ".$count"] = (long)il.Count;
                        for (int i = 0; i < il.Count; i++) Walk(il[i], new List<object>(parts) { i });
                        return;
                    }
                    foreach (var kv in d)
                        if (!kv.Key.StartsWith("$", StringComparison.Ordinal)) Walk(kv.Value, new List<object>(parts) { kv.Key });
                }
                else if (n is List<object?> l)
                {
                    out_[FormatPath(parts) + ".$count"] = (long)l.Count;
                    for (int i = 0; i < l.Count; i++) Walk(l[i], new List<object>(parts) { i });
                }
                else out_[FormatPath(parts)] = n is RawFloat r ? (object)r.Value : n;
            }
            Walk(Root, new List<object>());
            foreach (var k in out_.Keys.ToList())
            {
                if (out_[k] is RefMark m)
                    out_[k] = "-> " + (defPaths.TryGetValue(new PyKey(m.Rid), out var p) ? p : $"$id {PyV.Str(m.Rid)}");
            }
            return out_;
        }

        /// <summary>Differences to another document: list of {"path", "a", "b"} (a missing side is None, flagged by "only").</summary>
        public List<PyDict> Diff(EbfDocument other, IEnumerable<string>? ignore = null)
        {
            var ign = new HashSet<string>(ignore ?? new[] { "FileName" });
            var a = Flatten();
            var b = other.Flatten();
            var out_ = new List<PyDict>();
            foreach (var k in a.Keys.Concat(b.Keys.Where(x => !a.Has(x))).ToList())
            {
                if (ign.Contains(k)) continue;
                if (!b.Has(k)) out_.Add(PyDict.Of("path", k, "a", a[k], "b", null, "only", "a"));
                else if (!a.Has(k)) out_.Add(PyDict.Of("path", k, "a", null, "b", b[k], "only", "b"));
                else if (!PyV.Eq(a[k], b[k]) && !(PyV.IsFloat(a[k]) && PyV.IsFloat(b[k]) && double.IsNaN(PyV.D(a[k])) && double.IsNaN(PyV.D(b[k]))))
                    out_.Add(PyDict.Of("path", k, "a", a[k], "b", b[k]));
            }
            return out_;
        }

        // ---------------------------------------------------------------- module helpers

        static readonly string[] LoadFieldsReset = { "DeadComposite", "DeadNonComposite", "Live", "Roof", "Seismic", "Pressure", "Suction", "Topping" };
        static readonly string[] FactorFields = { "O", "D", "E", "H_Max", "H_Min", "L", "Lr", "R", "T", "W" };

        /// <summary>Clear what must not be inherited from a template / cloned item: loads, load factors (a new
        /// combination is included), strand id lists.</summary>
        internal static object? Reset(object? obj)
        {
            void Zero(PyDict d, string[] fields)
            {
                foreach (var f in fields)
                    if (d.Has(f) && PyV.IsFloat(d[f])) d[f] = 0.0;
            }
            var t = obj is PyDict od ? ShortType(od.Get("$type", "")) : "";
            var o = obj as PyDict;
            if (t == "LoadCombination")
            {
                Zero(o!, FactorFields);
                if (o!.Has("IncludeCombination")) o["IncludeCombination"] = true;
                if (o.Has("Label")) o["Label"] = "";
            }
            else if (t == "ConcentratedLoad") Zero(o!, LoadFieldsReset);
            else if (t == "DistributedLoad")
            {
                foreach (var end in new[] { "StartLoad", "EndLoad" })
                    if (o!.Get(end) is PyDict ed) Zero(ed, LoadFieldsReset);
            }
            if (o != null && o.Get("StrandIDs") is PyDict sd && sd.Has("$values")) sd["$values"] = new List<object?>();
            return obj;
        }

        static void CheckField(string path, object key, object? value)
        {
            if (!(key is string k) || value is bool || value is List<object?> || value is PyDict || value is string || value == null) return;
            if (EnumRanges.TryGetValue(k, out var r))
            {
                var v = PyV.D(value);
                if (!(r.lo <= v && v <= r.hi)) throw new EbfError($"{path}: {PyV.Str(value)} is not a valid {k} (allowed {r.lo}..{r.hi})");
            }
            if (MinOne.Contains(k) && PyV.D(value) < 1) throw new EbfError($"{path}: must be at least 1, got {PyV.Str(value)}");
            if (NonNegative.Contains(k) && PyV.D(value) < 0) throw new EbfError($"{path}: cannot be negative, got {PyV.Str(value)}");
        }

        static object Num(string path, string text)
        {
            object? v;
            try { v = PyJson.Loads(text); }
            catch (PyValueError) { throw new EbfError($"{path}: {PyV.ReprStr(text)} is not a number"); }
            if (!PyV.IsNum(v) || v is bool) throw new EbfError($"{path}: {PyV.ReprStr(text)} is not a number");
            return v!;
        }
    }
}
