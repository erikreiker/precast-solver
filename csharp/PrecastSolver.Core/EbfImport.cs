// Port of dt_solver/ebf_import.py: build a DoubleTee model from an Eriksson Beam .ebf file (T-beam / double tee projects).
//
// Only the file is read (EbfCodec); Eriksson Beam is not needed.
// Eriksson stores lengths in inches, stresses in psi and line loads in plf.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PrecastSolver.Checks;

namespace PrecastSolver
{
    public static class EbfImport
    {
        /// <summary>child -> owner references (cycles)</summary>
        public static readonly HashSet<string> BackLinks = new HashSet<string>(StringComparer.Ordinal) { "parent", "Parent", "Section" };

        // ------------------------------------------------------------------ Python-semantics helpers for the resolved project

        static PyDict AsDict(object? v)
        {
            if (v is PyDict d) return d;
            throw new PyAttributeError($"'{Py.PyTypeName(v)}' object has no attribute 'get'");
        }
        /// <summary>d[key] as a dict</summary>
        static PyDict Dct(PyDict d, string key) => AsDict(d[key]);
        /// <summary>d.get(key) or {}</summary>
        static PyDict DctOr(PyDict d, string key) => d.Get(key) is PyDict x && x.Count > 0 ? x : (Py.Truthy(d.Get(key)) ? AsDict(d.Get(key)) : new PyDict());
        /// <summary>d.get(key, []) or []</summary>
        static List<object?> LstOr(PyDict d, string key)
        {
            var v = d.Get(key);
            if (!Py.Truthy(v)) return new List<object?>();
            if (v is List<object?> l) return l;
            if (v is System.Collections.IEnumerable e && !(v is string) && !(v is PyDict)) return e.Cast<object?>().ToList();
            throw new PyTypeError($"'{Py.PyTypeName(v)}' object is not iterable");
        }
        /// <summary>d.get(key, []) (a stored None raises TypeError when iterated, as Python)</summary>
        static List<object?> LstGet(PyDict d, string key)
        {
            if (!d.Has(key)) return new List<object?>();
            var v = d[key];
            if (v is List<object?> l) return l;
            throw new PyTypeError($"'{Py.PyTypeName(v)}' object is not iterable");
        }
        /// <summary>d.get(key, fallback) as a number (a stored None raises TypeError, as Python's arithmetic would)</summary>
        static double Num(PyDict d, string key, double fallback) => d.Has(key) ? Py.ToDouble(d[key]) : fallback;
        /// <summary>d.get(key, fallback) or fallback2 as a number</summary>
        static double NumOr(PyDict d, string key, double fallback, double orValue)
        {
            var v = d.Has(key) ? d[key] : fallback;
            return Py.Truthy(v) ? Py.ToDouble(v) : orValue;
        }
        /// <summary>d.get(key) or None</summary>
        static double? NumOrNone(PyDict d, string key)
        {
            var v = d.Get(key);
            return Py.Truthy(v) ? Py.ToDouble(v) : (double?)null;
        }
        /// <summary>d[key] as a number (KeyError when missing)</summary>
        static double Req(PyDict d, string key) => Py.ToDouble(d[key]);
        /// <summary>Python `v == x` for a JSON value v (None / str never equal a number)</summary>
        static bool Eq(object? v, double x) => (Py.IsNumber(v) || v is bool) && Py.ToDouble(v) == x;
        /// <summary>d.get(key, fallback) == x</summary>
        static bool GetEq(PyDict d, string key, double fallback, double x) => d.Has(key) ? Eq(d[key], x) : fallback == x;
        static bool Bool(PyDict d, string key, bool fallback) => d.Has(key) ? Py.Truthy(d[key]) : fallback;
        static object? Or(object? a, object? b) => Py.Truthy(a) ? a : b;
        static PyException NotImplemented(string msg) => new PyException("NotImplementedError", msg);

        // ------------------------------------------------------------------ $ref / $values / $id

        /// <summary>Replace Newtonsoft $ref / $values / $id bookkeeping with plain Python-like objects.</summary>
        public static object? Resolve(object? node)
        {
            var ids = new Dictionary<string, object?>(StringComparer.Ordinal);
            var done = new Dictionary<string, object?>(StringComparer.Ordinal);
            Collect(node, ids);
            return Resolve(node, ids, done);
        }

        static string Key(object? v) => v as string ?? Py.Str(v);

        static object? Resolve(object? node, Dictionary<string, object?> ids, Dictionary<string, object?> done)
        {
            if (node is PyDict d)
            {
                if (d.Has("$ref"))
                {
                    string rf = Key(d["$ref"]);
                    if (!done.ContainsKey(rf))
                    {
                        done[rf] = null;   // guard against cycles
                        if (!ids.TryGetValue(rf, out var target)) throw new PyKeyError(rf);
                        done[rf] = Resolve(target, ids, done);
                    }
                    return done[rf];
                }
                if (d.Has("$values"))
                {
                    var vals = d["$values"] as System.Collections.IEnumerable ?? throw new PyTypeError($"'{Py.PyTypeName(d["$values"])}' object is not iterable");
                    return vals.Cast<object?>().Select(v => Resolve(v, ids, done)).ToList();
                }
                var out_ = new PyDict();
                foreach (var kv in d)
                {
                    if (kv.Key == "$id" || kv.Key == "$type" || BackLinks.Contains(kv.Key)) continue;
                    out_[kv.Key] = Resolve(kv.Value, ids, done);
                }
                if (d.Has("$type"))   // keep the class name: "Eriksson.Core.Section.TBeamSection, ..." -> "TBeamSection"
                {
                    var tn = Key(d["$type"]).Split(',')[0].Split('.');
                    out_["_type"] = tn[tn.Length - 1];
                }
                if (d.Has("$id"))
                {
                    string id = Key(d["$id"]);
                    if (!done.ContainsKey(id)) done[id] = out_;
                }
                return out_;
            }
            if (node is List<object?> l)
                return l.Select(v => Resolve(v, ids, done)).ToList();
            return node;
        }

        static void Collect(object? node, Dictionary<string, object?> ids)
        {
            if (node is PyDict d)
            {
                if (d.Has("$id")) ids[Key(d["$id"])] = d;
                foreach (var kv in d) Collect(kv.Value, ids);
            }
            else if (node is List<object?> l)
            {
                foreach (var v in l) Collect(v, ids);
            }
        }

        /// <summary>Datumed location -> distance from member start.</summary>
        static double Loc(PyDict loc, double length)
        {
            object? d = loc.Get("Datum", 0L);
            double v = Num(loc, "Location", 0.0);
            return Eq(d, 0) ? v : length - v;
        }

        /// <summary>wind pressure (W) and suction (Ws, acting upward) are alternative cases, never added together</summary>
        public static readonly PyDict CaseMap = PyDict.Of("DeadComposite", "D", "DeadNonComposite", "Dnc", "Live", "L", "Roof", "Lr",
                                                          "Seismic", "E", "Pressure", "W", "Suction", "Ws");

        static PyDict CaseValues(PyDict d, bool roofAsLive)
        {
            var out_ = new PyDict();
            foreach (var kv in CaseMap)
            {
                string src = kv.Key, dst = (string)kv.Value!;
                double v = NumOr(d, src, 0.0, 0.0);
                if (src == "Suction") v = -v;
                if (src == "Roof")
                {
                    // Eriksson: roof loads are live load when "treat roof loads as live" is on; otherwise
                    // load case R, factored as R but treated as sustained (losses, long-term deflection)
                    dst = roofAsLive ? "L" : "R";
                }
                out_[dst] = out_.D(dst, 0.0) + v;
            }
            return out_;
        }

        static LoadCombination Combo(PyDict c)
        {
            var f = new PyDict();
            foreach (var k in new[] { "D", "L", "Lr", "R", "W", "E", "S" })
                if (Py.Truthy(c.Get(k))) f[k] = Num(c, k, 0.0);
            var label = c.Has("Label") ? (c["Label"] as string ?? Py.Str(c["Label"])) : "";
            return new LoadCombination(label, f, Bool(c, "IncludeCombination", true));
        }

        /// <summary>Eriksson's strand sizes (area by nominal diameter) for groups saved without TotalArea</summary>
        public static readonly Dictionary<double, double> StrandArea = new Dictionary<double, double>
        {
            [0.375] = 0.085, [0.4375] = 0.115, [0.5] = 0.153, [0.52] = 0.167, [0.5625] = 0.192, [0.6] = 0.217, [0.62] = 0.231, [0.7] = 0.294,
        };

        /// <summary>First present key among names (older files store fields as _camelCase).</summary>
        static object? G(PyDict d, object? dflt, params string[] names)
        {
            foreach (var n in names) if (d.Has(n)) return d[n];
            return dflt;
        }

        static double GD(PyDict d, params string[] names) => Py.ToDouble(G(d, null, names));

        /// <summary>Eriksson typical section -> dt_solver shape (fillets/chamfers ignored, as in Eriksson's properties).</summary>
        public static Shape ShapeFrom(PyDict ts)
        {
            string t = ts.Has("_type") ? Key(ts["_type"]) : "TBeamSection";
            if (t == "TBeamSection")
            {
                int nq = (int)Py.ToInt(ts["StemQuantity"]);
                return new DoubleTeeShape
                {
                    FlangeWidth = Req(ts, "FlangeWidth"), FlangeThickness = Req(ts, "FlangeThickness"), StemHeight = Req(ts, "StemHeight"),
                    StemTopWidth = Req(ts, "StemTopWidth"), StemBottomWidth = Req(ts, "StemBottomWidth"),
                    StemSpacing = Req(ts, "StemSpacing"), StemCount = nq,
                    FirstStem = Bool(ts, "CenterLegs", true) ? (double?)null : Req(ts, "FirstStemLocation"),
                    Kind = nq == 2 ? "double tee" : (nq == 1 ? "single tee" : "multi-stem tee"),
                };
            }
            if (t == "InvertedTSection")
            {
                bool centred = Py.Truthy(G(ts, true, "centerStem", "CenterStem"));
                return new LedgerShape
                {
                    FlangeWidth = Req(ts, "FlangeWidth"), FlangeLeftThickness = Req(ts, "FlangeLeftThickness"),
                    FlangeRightThickness = Req(ts, "FlangeRightThickness"), StemHeight = Req(ts, "StemHeight"),
                    StemWidth = Req(ts, "StemWidth"),
                    StemFromRight = centred ? (double?)null : Py.ToDouble(G(ts, 0.0, "stemLocation", "StemLocation")),
                    Kind = centred ? "inverted tee" : "L beam",
                };
            }
            if (t == "SpandrelSection")
            {
                return new SpandrelShape
                {
                    StemHeight = Req(ts, "StemHeight"), StemThickness = Req(ts, "StemThickness"),
                    FlangeWidth = Req(ts, "FlangeWidth"), FlangeThickness = Req(ts, "FlangeThickness"),
                    FlangeSide = GetEq(ts, "StemSide", 0, 0) ? "right" : "left",
                };
            }
            if (t == "HollowCoreSection")
            {
                return new HollowCoreShape
                {
                    Width = GD(ts, "_slabWidth", "SlabWidth"), Thickness = GD(ts, "_slabThickness", "SlabThickness"),
                    CoreCount = (int)Py.ToInt(G(ts, null, "_coreQuantity", "CoreQuantity")), CoreWidth = GD(ts, "_coreWidth", "CoreWidth"),
                    CoreHeight = GD(ts, "_coreHeight", "CoreHeight"), CoreBottom = GD(ts, "_coreDepth", "CoreDepth"),
                    FirstCore = GD(ts, "_firstCoreFromLeft", "FirstCoreFromLeft"),
                    LastCore = GD(ts, "_lastCoreFromRight", "LastCoreFromRight"),
                    CoreShape = Eq(G(ts, 0L, "_coreshape", "CoreShape"), 0) ? "ellipse" : "rectangle",
                };
            }
            if (t == "StadiumRiserSection")
            {
                if (Py.Truthy(ts.Get("ContainsBarrier")))
                    throw NotImplemented("stadium riser barriers are not modelled");
                return new RiserShape
                {
                    Rises = (int)Py.ToInt(ts["NumberOfRises"]), RiseHeight = Req(ts, "RiseHeight"), TopRiseHeight = Req(ts, "TopRiseHeight"),
                    DeckLength = Req(ts, "DeckLength"), DeckThickness = Req(ts, "DeckThickness"), DeckSlope = Req(ts, "DeckSlope"),
                    LegWidth = Req(ts, "LegWidth"), LegSlope = Req(ts, "LegSlope"), LegExtension = Req(ts, "LegExtension"),
                };
            }
            throw NotImplemented($"Eriksson section type {t} is not supported yet");
        }

        /// <summary>Strand groups -> strands, numbered as Eriksson numbers them (row by row, group by group).</summary>
        public static List<Strand> StrandsFrom(IList<object?> groups, Shape shape)
        {
            var strands = new List<Strand>();
            var geom = shape.Geometry();
            double xLeft = geom.Xmin, xRight = geom.Xmax;
            foreach (var go in groups)
            {
                var g = AsDict(go);
                int rows = (int)Py.ToInt(g["RowQuantity"]), cols = (int)Py.ToInt(g.Get("ColumnQuantity", 1L));
                double dia = Req(g, "Diameter");
                bool perStem = g.Get("_type") as string == "DoubleTStrand";
                // Eriksson's double-tee group fills the first and the last stem only (both at the one stem of a
                // single tee; the middle stems of a multi-stem tee are left empty)
                var stems = new List<double>();
                if (perStem)
                {
                    if (!(shape is DoubleTeeShape ds)) throw new PyAttributeError($"'{shape.GetType().Name}' object has no attribute 'stem_centres'");
                    var c = ds.StemCentres();
                    stems.Add(c[0]); stems.Add(Py.At(c, -1));
                }
                int n = rows * cols * (perStem ? 2 : 1);
                double area;
                if (Py.Truthy(g.Get("TotalArea")))
                {
                    if (n == 0) throw new PyZeroDivisionError();
                    area = Req(g, "TotalArea") / n;
                }
                else area = StrandArea.TryGetValue(Py.Round(dia, 4), out var sa) ? sa : 0.153;
                var brl = Dct(g, "BottomRowLocation");
                double y0 = Req(brl, "Location");
                if (GetEq(brl, "Datum", 1, 0))   // measured down from the top
                    y0 = shape.Height - y0;
                double? pull = Num(g, "PercentPull", 0.75);
                List<double> xs;
                if (perStem)
                {
                    double colSp = Num(g, "ColumnSpacing", 2.0);
                    xs = new List<double>();
                    foreach (var xc in stems)
                        for (int k = 0; k < cols; k++) xs.Add(xc + (k - (cols - 1) / 2.0) * colSp);
                }
                else
                {
                    var lc = Dct(g, "LeftColumnLocation");
                    var rc = Dct(g, "RightColumnLocation");
                    double xl = GetEq(lc, "Datum", 0, 0) ? xLeft + Req(lc, "Location") : xRight - Req(lc, "Location");
                    double xr = GetEq(rc, "Datum", 1, 1) ? xRight - Req(rc, "Location") : xLeft + Req(rc, "Location");
                    xs = cols == 1 ? new List<double> { xl } : Py.Range(cols).Select(k => xl + (xr - xl) * k / (cols - 1)).ToList();
                }
                for (int r = 0; r < rows; r++)
                {
                    foreach (var x in xs)
                        strands.Add(new Strand(x: x, y: y0 + r * Req(g, "RowSpacing"), area: area, diameter: dia, id: strands.Count + 1, pull: pull));
                }
            }
            return strands;
        }

        static readonly Dictionary<long, string> Anchor = new Dictionary<long, string>
        {
            [0] = "straight", [1] = "headed", [2] = "hook", [3] = "hook", [4] = "headed",
        };

        static string AnchorOf(PyDict g, string key)
        {
            object? v = g.Get(key, 0L);
            if ((Py.IsNumber(v) || v is bool) && Py.ToDouble(v) == Math.Floor(Py.ToDouble(v)) && Anchor.TryGetValue((long)Py.ToDouble(v), out var a)) return a;
            return "straight";
        }

        /// <summary>Datumed height (Datum 0 = from the top, 1 = from the bottom) -> height above the bottom.</summary>
        static double Height(PyDict loc, double H) => GetEq(loc, "Datum", 1, 0) ? H - Req(loc, "Location") : Req(loc, "Location");

        static List<double> Spread(double a, double b, int n) =>
            n == 1 ? new List<double> { a } : Py.Range(n).Select(k => a + (b - a) * k / (n - 1)).ToList();

        /// <summary>Wire positions at `spacing`, centred in [a, b] (as Eriksson lays out mesh). (ebf_import._wires)</summary>
        internal static List<double> Wires(double a, double b, double spacing)
        {
            if (spacing <= 0 || b < a) return new List<double>();
            int n = (int)((b - a) / spacing + 1e-9);
            double off = (b - a - n * spacing) / 2;
            return Py.Range(n + 1).Select(k => a + off + k * spacing).ToList();
        }

        /// <summary>Rebar groups and mesh -> MildBar list. Rows (columns) are spaced evenly between the bottom and
        /// top row (left and right column) locations, one row sits midway; bars outside the concrete are dropped.</summary>
        public static List<MildBar> BarsFrom(PyDict reinf, Shape shape, double L)
        {
            var geom = shape.Geometry();
            double H = geom.Ymax, x0 = geom.Xmin, x1 = geom.Xmax;
            Func<double, double, bool> inside = (x, y) =>
                geom.Solids.Any(p => Validation.Inside(p, x, y)) && !geom.Voids.Any(v => Validation.Inside(v, x, y));
            var out_ = new List<MildBar>();
            foreach (var go in LstOr(reinf, "Rebar"))
            {
                var g = AsDict(go);
                int rows = (int)Py.ToInt(g.Get("RowQuantity", 1L)), cols = (int)Py.ToInt(g.Get("ColumnQuantity", 1L));
                double yb = Height(Dct(g, "BottomRowLocation"), H), yt = Height(Dct(g, "TopRowLocation"), H);
                var ys = rows == 1 ? new List<double> { (yb + yt) / 2 } : Spread(yb, yt, rows);
                var lc = Dct(g, "LeftColumnLocation");
                var rc = Dct(g, "RightColumnLocation");
                double xl = GetEq(lc, "Datum", 0, 0) ? x0 + Req(lc, "Location") : x1 - Req(lc, "Location");
                double xr = GetEq(rc, "Datum", 1, 1) ? x1 - Req(rc, "Location") : x0 + Req(rc, "Location");
                var xs = cols == 1 ? new List<double> { (xl + xr) / 2 } : Spread(xl, xr, cols);
                double s = Loc(Dct(g, "StartPosition"), L), e = Loc(Dct(g, "EndPosition"), L);
                (s, e) = (Math.Min(s, e), Math.Max(s, e));
                foreach (var y in ys)
                {
                    foreach (var x in xs)
                    {
                        if (inside(x, y))
                            out_.Add(new MildBar(x, y, Num(g, "Area", 0.0), Num(g, "Diameter", 0.0), s, e,
                                                 startAnchor: AnchorOf(g, "StartCondition"), endAnchor: AnchorOf(g, "EndCondition")));
                    }
                }
            }
            foreach (var mo in LstOr(reinf, "Mesh"))
            {
                var m = AsDict(mo);
                var w = DctOr(m, "LineWire");
                double a0 = Num(m, "StartPositionInCrossSection", 0.0), a1 = Num(m, "EndPositionInCrossSection", 0.0);
                List<(double, double)> pts;
                if (GetEq(m, "Orientation", 1, 1))      // horizontal: wires across the width at an elevation
                {
                    pts = Wires(x0 + a0, x1 - a1, Num(w, "Spacing", 0.0)).Select(x => (x, Num(m, "Elevation", 0.0))).ToList();
                }
                else                                     // vertical: wires up a stem at x = elevation
                {
                    pts = Wires(a0, H - a1, Num(w, "Spacing", 0.0)).Select(y => (Num(m, "Elevation", 0.0), y)).ToList();
                }
                double s = Num(m, "StartPositionDownLength", 0.0), e = L - Num(m, "EndPositionDownLength", 0.0);
                foreach (var (x, y) in pts)
                {
                    if (inside(x, y))
                        out_.Add(new MildBar(x, y, Num(w, "Area", 0.0), Num(w, "Diameter", 0.0), s, e, kind: "mesh",
                                             useForFlexure: Bool(m, "UseLineWiresPhiMn", true),
                                             crossSpacing: NumOr(DctOr(m, "CrossWire"), "Spacing", 0.0, 0.0)));
                }
            }
            return out_;
        }

        /// <summary>MildSizes #3..#11</summary>
        public static readonly double[] BarArea = { 0.11, 0.20, 0.31, 0.44, 0.60, 0.79, 1.00, 1.27, 1.56 };

        /// <summary>Transverse reinforcement zones used for shear, when Eriksson's mode is 'Av provided'.</summary>
        public static List<StirrupZone> StirrupsFrom(PyDict reinf, Shape shape, double L, IList<Strand>? strands = null, double? hTotal = null,
                                                     double fyT = 60000.0, double fyMesh = 60000.0, List<string>? warn = null)
        {
            strands = strands ?? new List<Strand>();
            var tr = DctOr(reinf, "TransverseReinforcement");
            if (!GetEq(tr, "TransverseMode", 0, 1)) return new List<StirrupZone>();
            var out_ = new List<StirrupZone>();
            foreach (var to in LstOr(tr, "TransverseEntity"))
            {
                var t = AsDict(to);
                if (!Bool(t, "UseForShear", true)) continue;
                int size = (int)Py.ToInt(t.Get("BarSize", 0L));
                int legs = Math.Max(1, (int)Py.ToInt(t.Get("Legs", 1L)));
                // Area = bar area x legs (all legs of the stirrup set, across the webs)
                double a;
                if (Py.Truthy(t.Get("Area"))) a = Req(t, "Area");
                else
                {
                    object? ba = t.Get("_barArea");
                    double one = Py.Truthy(ba) ? Py.ToDouble(ba) : (size < BarArea.Length ? Py.At(BarArea, size) : 0.0);
                    a = one * legs;
                }
                double s = Num(t, "Spacing", 0.0);
                int q = (int)Py.ToInt(t.Get("Quantity", 0L));
                double length = Py.Truthy(t.Get("ZoneLength")) ? Req(t, "ZoneLength") : Math.Max(q - 1, 0) * s;
                var sl = Dct(t, "StartLocation");
                double x0 = Loc(sl, L);
                if (GetEq(sl, "Datum", 0, 1))   // measured from the end: zone runs toward the start
                    x0 -= length;
                out_.Add(new StirrupZone(x0, length, s, a, Bool(t, "Symmetric", false)));
            }
            // vertical (stem) mesh with UseForAv: its cross wires are stirrups over the mesh length (Eriksson,
            // 'Av provided' mode only: Av/s = wire area / cross-wire spacing per sheet, summed over the sheets).
            // Credited only when the sheet can act as shear reinforcement (ACI 25.7.1.4 / 25.7.1.5: from about
            // the strand level to within d/4 of the compression face; 9.7.6.2.2: spacing <= min(0.75 h, 24 in)).
            double H = shape.Height;
            double h = (hTotal.HasValue && hTotal.Value != 0) ? hTotal.Value : H;
            double A = Py.Sum(strands.Select(st => st.Area));
            double ycg = A != 0 ? Py.Sum(strands.Select(st => st.Area * st.YAt(L / 2))) / A : 0.0;
            double d = Py.Max(h - ycg, 0.8 * h);
            // Vs from mesh with the mesh yield (ACI 20.2.2.4: <= 80 ksi for welded deformed wire); the zone area
            // is scaled so that Vs = Av fy_t d / s with the member's transverse-steel fy gives that force
            double kFy = fyT != 0 ? Py.Min(fyMesh, 80000.0) / fyT : 1.0;
            foreach (var mo in LstOr(reinf, "Mesh"))
            {
                var m = AsDict(mo);
                var w = DctOr(m, "CrossWire");
                double s = NumOr(w, "Spacing", 0.0, 0.0);
                if (!Py.Truthy(m.Get("UseForAv")) || !GetEq(m, "Orientation", 1, 0) || s <= 0) continue;
                double y0 = Num(m, "StartPositionInCrossSection", 0.0), y1 = H - Num(m, "EndPositionInCrossSection", 0.0);
                bool ok = y0 <= ycg + 1.0 && h - y1 <= d / 4 + 1e-6 && s <= Py.Min(0.75 * h, 24.0) + 1e-9;
                if (!ok)
                {
                    if (warn != null)
                        warn.Add($"stem mesh at x = {Py.F(Num(m, "Elevation", 0.0), "g")} in marked 'use for Av' is not credited " +
                                 "as shear reinforcement: it must run from about the strand level to within d/4 of " +
                                 "the compression face with cross wires at <= min(0.75h, 24 in) (ACI 25.7.1, 9.7.6.2.2)");
                    continue;
                }
                double mx0 = Num(m, "StartPositionDownLength", 0.0), mx1 = L - Num(m, "EndPositionDownLength", 0.0);
                // StirrupZone credits one spacing beyond its first / last stirrup: the mesh covers exactly [x0, x1]
                out_.Add(new StirrupZone(mx0 + s, Py.Max(mx1 - mx0 - 2 * s, 0.0), s, Num(w, "Area", 0.0) * kFy, false));
            }
            return out_;
        }

        static MildSteel Steel(PyDict d) => new MildSteel(fy: Num(d, "Yield", 60000.0), Es: Num(d, "ElasticModulus", 29.0e6));

        /// <summary>load_ebf(path)</summary>
        public static DoubleTee LoadEbf(string path) => LoadEbfObject(EbfCodec.Load(path), path);

        /// <summary>load_ebf on the file's bytes; `path` gives the model name (its file name without extension).</summary>
        public static DoubleTee LoadEbfBytes(byte[] raw, string path = "upload.ebf") => LoadEbfObject(EbfCodec.LoadBytes(raw, path), path);

        /// <summary>os.path.splitext(os.path.basename(path))[0]</summary>
        static string NameOf(string path)
        {
            int i = Math.Max(path.LastIndexOf('/'), path.LastIndexOf('\\'));
            string b = i >= 0 ? path.Substring(i + 1) : path;
            int dot = b.LastIndexOf('.');
            // splitext: a leading dot (".ebf") is not an extension
            int lead = 0; while (lead < b.Length && b[lead] == '.') lead++;
            return dot >= lead ? b.Substring(0, dot) : b;
        }

        static DoubleTee LoadEbfObject(object? raw, string path)
        {
            var p = AsDict(Resolve(raw));
            var ce = Dct(p, "ConcreteExtents");
            double L = Py.ToDouble(ce["Length"]);
            var ts = Dct(ce, "TypicalSection");
            var dc = Dct(p, "DesignCriteria");
            var legacyWarn = new List<string>();
            if (!dc.Has("Concrete"))
            {
                // Eriksson 4.x files (e.g. the shipped templates): ConcreteFinal / ConcreteInitial / ConcreteTopper
                PyDict fin = DctOr(dc, "ConcreteFinal"), tpr = DctOr(dc, "ConcreteTopper");
                PyDict fp = DctOr(fin, "FinalProperties"), ip = DctOr(fin, "InitialProperties");
                object? wc = Or(Or(dc.Get("UnitWeight"), fin.Get("UnitWeight")), 150.0);
                var tp_ = DctOr(tpr, "FinalProperties");
                dc = dc.Copy();
                dc["Concrete"] = PyDict.Of(
                    "Precast", PyDict.Of("Fc", Or(fp.Get("Fc"), fin.Get("Fc", 5000.0)), "Fci", ip.Get("Fc", 3500.0), "Wc", wc,
                                         "Ec", Or(fp.Get("Ec"), fin.Get("ElasticModulus")), "Eci", ip.Get("Ec"), "CalculatedLambda", 1.0),
                    "Topping", PyDict.Of("Fc", Or(tp_.Get("Fc"), tpr.Get("Fc", 4000.0)), "Wc", tpr.Get("UnitWeight", wc),
                                         "Ec", Or(tp_.Get("Ec"), tpr.Get("ElasticModulus"))));
                p = p.Copy();
                p["DesignCriteria"] = dc;
                // name every value that was not in the file and was defaulted
                var dflt = new List<string>();
                if (!Py.Truthy(Or(fp.Get("Fc"), fin.Get("Fc")))) dflt.Add("precast f'c 5000 psi");
                if (!Py.Truthy(ip.Get("Fc"))) dflt.Add("f'ci 3500 psi");
                if (!Py.Truthy(Or(dc.Get("UnitWeight"), fin.Get("UnitWeight")))) dflt.Add("unit weight 150 pcf");
                if (!Py.Truthy(Or(tp_.Get("Fc"), tpr.Get("Fc")))) dflt.Add("topping f'c 4000 psi");
                if (!Py.Truthy(Or(fp.Get("Ec"), fin.Get("ElasticModulus")))) dflt.Add("Ec from f'c (ACI)");
                legacyWarn.Add($"Eriksson {Py.Str(p.Get("FileVersion", "4.x"))} file: concrete read from the legacy " +
                               "ConcreteFinal/ConcreteInitial/ConcreteTopper blocks (normal weight, lambda 1.0)"
                               + (dflt.Count > 0 ? "; defaults used: " + string.Join(", ", dflt) : "; no defaults needed"));
            }
            var pre = Dct(Dct(dc, "Concrete"), "Precast");
            var shape = ShapeFrom(ts);
            var concrete = new Concrete(fc: Req(pre, "Fc"), fci: Req(pre, "Fci"), unitWeight: Req(pre, "Wc"), Ec: NumOrNone(pre, "Ec"),
                                        Eci: NumOrNone(pre, "Eci"), lightweightLambda: NumOr(pre, "CalculatedLambda", 1.0, 1.0));
            var tp = DctOr(ce, "Topping");
            var conc = Dct(dc, "Concrete");
            var tpc = conc.Has("Topping") ? AsDict(conc["Topping"]) : new PyDict();
            var topping = new Topping();
            if (Py.Truthy(tp.Get("IsIncluded")))
            {
                object? ta = tp.Get("ToppingAlignment", 1L);
                string align = Eq(ta, 0) ? "left" : Eq(ta, 1) ? "center" : Eq(ta, 2) ? "right" : "center";
                topping = new Topping
                {
                    Thickness = Num(tp, "MidThickness", 0.0), Width = Num(tp, "Width", 0.0),
                    Concrete = new Concrete(fc: Num(tpc, "Fc", 4000.0), fci: 0.0, unitWeight: Num(tpc, "Wc", 150.0), Ec: NumOrNone(tpc, "Ec")),
                    Composite = true, AddWeight = Bool(Dct(p, "StructuralModel"), "AutoAddToppingWeight", true),
                    HaunchThickness = NumOr(tp, "HaunchThickness", 0.0, 0.0),
                    HaunchWidth = NumOr(tp, "HaunchWidth", 0.0, 0.0), Alignment = align,
                };
            }

            var ss = Dct(dc, "StrandSteel");
            var reinf = Dct(p, "Reinforcement");
            var groups = LstGet(reinf, "StrandGroups");
            var strands = StrandsFrom(groups, shape);
            double pull = groups.Count > 0 ? Num(AsDict(groups[0]), "PercentPull", 0.75) : 0.75;
            foreach (var dbo in LstGet(reinf, "Debonding"))
            {
                var db = AsDict(dbo);
                foreach (var sido in LstGet(db, "StrandIDs"))
                {
                    double sid = Py.ToDouble(sido);
                    if (1 <= sid && sid <= strands.Count)
                    {
                        var st = strands[(int)sid - 1];
                        st.DebondStart = Num(db, "StartDebondingLength", 0.0);
                        st.DebondEnd = Num(db, "EndDebondingLength", 0.0);
                    }
                }
            }
            foreach (var dro in LstGet(reinf, "Draping"))
            {
                var dr = AsDict(dro);
                // the group places the strand at the member ends; the drape points set its height there
                var pts = new List<(double, double)> { (Loc(Dct(dr, "FirstLocation"), L), Num(dr, "FirstHeight", 0.0)) };
                if (Py.ToInt(dr.Get("DrapePoints", 1L)) >= 2)
                    pts.Add((Loc(Dct(dr, "SecondLocation"), L), Num(dr, "SecondHeight", 0.0)));
                pts = pts.Select((v, i) => (v, i)).OrderBy(t => t.v.Item1).ThenBy(t => t.v.Item2).ThenBy(t => t.i).Select(t => t.v).ToList();
                foreach (var sido in LstGet(dr, "StrandIDs"))
                {
                    double sid = Py.ToDouble(sido);
                    if (1 <= sid && sid <= strands.Count)
                    {
                        var s = strands[(int)sid - 1];
                        var prof = new List<(double, double)> { (0.0, s.Y) };
                        prof.AddRange(pts);
                        prof.Add((L, s.Y));
                        s.Profile = prof;
                    }
                }
            }

            var sm = Dct(p, "StructuralModel");
            bool roofAsLive = Bool(sm, "TreatRoofLoadsAsLiveLoads", true);
            var lineLoads = new List<LineLoad>();
            var pointLoads = new List<PointLoad>();
            foreach (var dlo in LstGet(sm, "DistributedLoads"))
            {
                var dl = AsDict(dlo);
                PyDict s = Dct(dl, "StartLoad"), e = Dct(dl, "EndLoad");
                double x0 = Loc(s, L), x1 = Loc(e, L);
                var w0 = new PyDict(); foreach (var kv in CaseValues(s, roofAsLive)) w0[kv.Key] = Py.ToDouble(kv.Value) / 12.0;
                var w1 = new PyDict(); foreach (var kv in CaseValues(e, roofAsLive)) w1[kv.Key] = Py.ToDouble(kv.Value) / 12.0;
                double e0 = NumOr(s, "Eccentricity", 0.0, 0.0), e1 = NumOr(e, "Eccentricity", 0.0, 0.0);
                if (x1 < x0)
                {
                    (x0, x1, w0, w1, e0, e1) = (x1, x0, w1, w0, e1, e0);
                }
                lineLoads.Add(new LineLoad(x0, x1, w0, w1, e0, e1));
            }
            foreach (var clo in LstOr(sm, "ConcentratedLoads"))
            {
                var cl = AsDict(clo);
                pointLoads.Add(new PointLoad(Loc(cl, L), CaseValues(cl, roofAsLive), NumOr(cl, "Eccentricity", 0.0, 0.0)));
            }
            var pointMoments = LstOr(sm, "PointMoments").Select(AsDict).Where(cm => GetEq(cm, "Orientation", 0, 0))
                .Select(cm => new PointMoment(Loc(cm, L), CaseValues(cm, roofAsLive))).ToList();

            var br = Dct(sm, "Bearing");
            PyDict sb = Dct(br, "StartBearing"), eb = Dct(br, "EndBearing");

            HandlingStage Handling(PyDict cfg) =>
                new HandlingStage(Bool(cfg, "IncludeStage", false), Num(cfg, "LeftLiftLocation", 0.0),
                                  Num(cfg, "RightLiftLocation", 0.0), Num(cfg, "LoadMultiplier", 1.0));

            var sh = Dct(sm, "SHOptions");
            // Eriksson analyses every wind / seismic combination when the model carries wind or seismic
            // load (and the option is on), whatever the combination's own include flag
            // (PY-NOTE: Python computes has_lateral here and never uses it)
            bool hasWind = lineLoads.Any(ll => new[] { ll.WStart, ll.WEnd ?? new PyDict() }.Any(w => Math.Abs(w.D("W", 0.0)) > 0))
                           || pointLoads.Any(pl => Math.Abs(pl.P.D("W", 0.0)) > 0);
            bool hasSuction = lineLoads.Any(ll => new[] { ll.WStart, ll.WEnd ?? new PyDict() }.Any(w => Math.Abs(w.D("Ws", 0.0)) > 0))
                              || pointLoads.Any(pl => Math.Abs(pl.P.D("Ws", 0.0)) > 0);

            List<LoadCombination> Combos(string key)
            {
                // the combinations' own include flags decide (a case with wind load whose wind combinations are
                // switched off is analysed without them, as Eriksson does)
                var out_ = LstGet(dc, key).Select(c => Combo(AsDict(c))).ToList();
                if (hasSuction || hasWind)   // Eriksson runs the suction variant whenever there is wind load  # evaluate every wind combination once with pressure and once with suction
                {
                    foreach (var c in out_.ToList())
                    {
                        if (Py.Truthy(c.Factors.Get("W")))
                        {
                            var f = c.Factors.Copy();
                            var wv = f.Pop("W");
                            f["Ws"] = wv;
                            out_.Add(new LoadCombination(c.Label + " (suction)", f, c.Include));
                        }
                    }
                }
                return out_;
            }

            var sr = Dct(dc, "ServiceabilityRequirements");
            var lp = Dct(dc, "LossParameters");
            var ao = Dct(dc, "AnalysisOptions");
            var m = Dct(ao, "DeflectionMultipliers");
            var rf = Dct(dc, "ResistanceFactors");
            object? tmv = ao.Get("TorsionMethod", 0L);
            string tmethod = Eq(tmv, 1) ? "PCI" : Eq(tmv, 2) ? "Slender" : "ACI";
            bool slenderDropped = tmethod == "Slender" && shape.Kind != "spandrel";
            if (slenderDropped) tmethod = "ACI";
            var trn = Dct(sr, "Transfer");
            var svc = Dct(sr, "Service");
            var mE = Dct(m, "Erection");
            var mI = Dct(m, "Inplace");
            var crit = new Criteria
            {
                PhiFlexure = Req(rf, "Tension"), PhiShear = Req(rf, "Shear"), PhiCompression = Req(rf, "Compression"), Ecu = Num(ao, "Ecu", 0.003),
                TransferCompression = Req(trn, "CompressionAllOtherLocations"),
                TransferCompressionEnd = Req(trn, "CompressionEndOfSimplySuported"),
                TransferTension = Req(trn, "TensionAllOtherLocations"),
                TransferTensionEnd = Req(trn, "TensionEndOfSimplySuported"),
                TransferSupports = GetEq(trn, "SupportType", 1, 1) ? "lifts" : "ends",
                ServiceCompTotal = Req(svc, "CompressionTotalLoad"),
                ServiceCompSustained = Req(svc, "CompressionSustainedLoad"),
                ClassU = Req(svc, "TensionClassULimit"), ClassT = Req(svc, "TensionClassCLimit"),
                DeflTotalLimit = Req(sr, "DeflectionLimit"), DeflLiveLimit = Req(sr, "LLDeflectionLimit"),
                StrandDevMultiplier = Num(ao, "StrandDevelopmentMultiplier", 1.0),
                TorsionCover = NumOr(ao, "TorsionCover", 1.0, 1.0),
                // Eriksson TorsionMethods: 0 ACI, 1 ZiaHsu, 2 SlenderSpandrel
                // (SlenderSpandrel is used for spandrel sections only: every Eriksson DT file carries 2)
                TorsionMethod = tmethod,
                // Eriksson's hogging-zone shear d (h + tension depth) and bottom-fibre Mcre: unconservative,
                // used for .ebf imports only (JSON / GUI default "conservative")
                ShearDHogging = "eriksson",
                // Eriksson's cracked analysis (delta fps, Icr): prestress Aps fdc on the precast (not
                // conservative where creep is large; .ebf imports only)
                CrackedPrestress = "eriksson",
                // Eriksson's live deflection: PCI bilinear with Icr(x) along the member
                LiveDeflCracked = "bilinear",
                // Eriksson's crack-control 5/6 factor: any bonded bar or mesh wire in tension
                CrackControlBars = "any",
                // Eriksson's per-strand stress with mixed pulls: fpj_i (1 - TL / mean fpj)
                MixedPullFse = "proportional",
                TorsionXxy = GetEq(ao, "XXYCalculationMethod", 1, 0) ? NumOr(ao, "TorsionXXY", 0.0, 0.0) : (double?)null,
                TorsionSupportLocation = Num(ao, "TorsionSupportLocation", 12.0),
                TorsionSupportSpacing = Num(ao, "TorsionSupportSpacing", 72.0),
                DebondDevMultiplier = Num(ao, "StrandDebondingMultiplier", 2.0),
                MildDevMultiplier = NumOr(ao, "MildDevelopmentMultiplier", 1.0, 1.0),
                HsDemand = GetEq(ao, "HorizontalShearDemand", 0, 1) ? "composite" : "total",
                HsMethod = GetEq(ao, "HorizontalShearMethod", 0, 1) ? "PCI" : "ACI",
                HsMue = Bool(ao, "UseMueHorizontalShear", false),
                HsFc = GetEq(ao, "ShearTopping", 0, 2) ? "weakest" : "precast",
            };
            crit.ServiceCombos = Combos("ServiceCombinations");
            crit.StrengthCombos = Combos("StrengthCombinations");
            crit.Losses = new LossOptions
            {
                Method = GetEq(lp, "LossMethod", 0, 2) ? "MANUAL" : "PCI",
                Humidity = Req(lp, "Humidity"), TimeReleaseHr = Num(lp, "TimeAtStripping", 1.0 / 3) * 24,
                TimeErectionHr = Num(lp, "TimeAtLoading", 30.0) * 24,
                ManualInitial = Num(lp, "ManualInitialLosses", 0.15),
                ManualFinal = Num(lp, "ManualFinalLosses", 0.08),
                // Eriksson: relaxation of mixed pulls at the mean pull (lower total loss)
                RelaxationPull = "average",
            };
            crit.Deflection = new DeflectionMultipliers
            {
                ErectionCamber = Req(mE, "Camber"), ErectionSw = Req(mE, "SW"),
                InplaceCamber = Req(mI, "Camber"), InplaceCamberTopped = Req(mI, "Camber_topped"),
                InplaceSw = Req(mI, "SW"), InplaceSwTopped = Req(mI, "SW_topped"),
                InplaceTopping = Req(mI, "Topping"), InplaceDl = Req(mI, "DL"),
            };
            var warnings = Unsupported(p, tp);
            var trs = Dct(dc, "TransverseSteel");
            var zones = StirrupsFrom(reinf, shape, L, strands: strands,
                                     hTotal: shape.Height + topping.Thickness,
                                     fyT: Req(trs, "Yield"),
                                     fyMesh: Req(Py.Truthy(dc.Get("MeshSteel")) ? AsDict(dc["MeshSteel"]) : trs, "Yield"), warn: warnings);
            var strandSteel = new StrandSteel(fpu: Req(ss, "Ultimate"), Eps: Req(ss, "ElasticModulus"), pull: pull,
                                              lowRelaxation: GetEq(lp, "StrandType", 0, 0));
            var mildSteel = new MildSteel(fy: Req(trs, "Yield"), Es: Req(trs, "ElasticModulus"));
            var bars = BarsFrom(reinf, shape, L);
            var dt = new DoubleTee(NameOf(path), L, shape, concrete, strands)
            {
                StrandSteel = strandSteel,
                Mild = mildSteel,
                Bars = bars,
                StirrupZones = zones,
                RebarSteel = Steel(Py.Truthy(dc.Get("RebarSteel")) ? AsDict(dc["RebarSteel"]) : trs),
                MeshSteel = Steel(Py.Truthy(dc.Get("MeshSteel")) ? AsDict(dc["MeshSteel"]) : trs),
                Topping = topping,
                BearingStart = Loc(Dct(sb, "Location"), L), BearingEnd = L - Loc(Dct(eb, "Location"), L),
                BearingLength = Num(sb, "Length", 6.0),
                LineLoads = lineLoads, PointLoads = pointLoads, PointMoments = pointMoments,
                PatternLive = Bool(sm, "PatternLiveLoads", false),
                SelfWeightMultiplier = Num(sm, "SelfWeightMultiplier", 1.0),
                Stripping = Handling(Dct(sh, "StrippingConfiguration")), Transportation = Handling(Dct(sh, "HandlingConfiguration")),
                Erection = Handling(Dct(sh, "ErectionConfiguration")),
                Criteria = crit, RoofAsLive = roofAsLive,
                // Eriksson bends stadium risers about their inclined axis (no lateral restraint)
                UnsymmetricBending = shape.Kind == "stadium riser",
                Warnings = legacyWarn.Concat(warnings).ToList(), Source = "ebf",
                ExtraPointsIn = AnalysisPoints(p, L),
            };
            if (slenderDropped && (dt.LineLoads.Any(ll => ll.EccStart != 0 || (ll.EccEnd.HasValue && ll.EccEnd.Value != 0))
                                   || dt.PointLoads.Any(pl => pl.Ecc != 0)))
                dt.Warnings.Add("torsion: the file asks for Eriksson's slender-spandrel method, which applies to " +
                                "spandrels only; ACI 318-14 22.7 is used for this section");
            CheckModules.FromEbf(p, dt);
            return dt;
        }

        /// <summary>User analysis points (Settings.AnalysisPoints.AnalysisPoints, Eriksson PointData: AbsoluteLocation
        /// from the left end, RelativeLocation = x / PieceLength), in inches from the left end.</summary>
        public static List<double> AnalysisPoints(PyDict p, double L)
        {
            object? ap = Or(DctOr(DctOr(p, "Settings"), "AnalysisPoints").Get("AnalysisPoints"), new List<object?>());
            if (ap is PyDict apd)
                ap = apd.Get("$values", new List<object?>());
            var out_ = new List<double>();
            foreach (var qo in (System.Collections.IEnumerable)ap!)
            {
                var q = AsDict(qo);
                object? plv = Or(q.Get("PieceLength"), 0.0);
                double pl = Py.ToDouble(plv);
                object? x = q.Get("AbsoluteLocation");
                if (pl != 0 && Math.Abs(pl - L) > 1e-6 && q.Get("RelativeLocation") != null)
                    x = Py.ToDouble(q["RelativeLocation"]) * L;
                if (x != null && -1e-6 <= Py.ToDouble(x) && Py.ToDouble(x) <= L + 1e-6)
                    out_.Add(Py.ToDouble(x));
            }
            return out_;
        }

        /// <summary>Eriksson features dt_solver does not model. Those that would make results wrong raise
        /// NotImplementedError; those that only make them conservative or approximate become warnings.</summary>
        public static List<string> Unsupported(PyDict p, PyDict tp)
        {
            PyDict r = Dct(p, "Reinforcement"), sm = Dct(p, "StructuralModel");
            var stop = new List<string>();
            var warn = new List<string>();
            if (LstOr(sm, "PointMoments").Any(cm => !GetEq(AsDict(cm), "Orientation", 0, 0)))
            {
                // without IncludeLateralLoads Eriksson v5.3 does not use them either (every result identical
                // without them, DT and spandrel); with it they enter its lateral analysis (warned below)
                warn.Add("horizontal (lateral) point moments are ignored (as Eriksson Beam v5.3 does unless " +
                         "lateral loads are included)");
            }
            if (Py.Truthy(sm.Get("ShoringType", 0L)))
                warn.Add("shoring is stored in the file but Eriksson Beam v5.3 does not use it; analysed unshored");
            var dap = DctOr(sm, "Dap");
            bool dapped = Py.Truthy(dap.Get("Dapped")) || new[] { "StartDap", "EndDap" }.Any(k => Py.Truthy(DctOr(dap, k).Get("DapEnd")));
            if (dapped)
            {
                if (!CheckModules.Modules().Any(t => t.Name == "dap"))
                    stop.Add("dapped ends");
            }
            if (stop.Count > 0)
                throw NotImplemented("not modelled by dt_solver, results would be wrong: " + string.Join(", ", stop));
            var tr = DctOr(r, "TransverseReinforcement");
            if (Py.Truthy(tr.Get("TransverseEntity")) && !GetEq(tr, "TransverseMode", 0, 1))
                warn.Add("stirrups in the file are ignored: Eriksson's transverse mode is 'Av required' (Av required is reported)");
            var mesh = LstOr(r, "Mesh").Select(AsDict).ToList();
            if (mesh.Any(m => Py.Truthy(m.Get("UseForAv")) && !GetEq(m, "Orientation", 1, 0)))
                warn.Add("horizontal mesh marked 'use for Av' is not counted as shear reinforcement (stem mesh is)");
            if (mesh.Any(m => Py.Truthy(m.Get("UseForAv")) && GetEq(m, "Orientation", 1, 0)) && !GetEq(tr, "TransverseMode", 0, 1))
                warn.Add("stem mesh marked 'use for Av' is ignored: Eriksson's transverse mode is 'Av required'");
            if (Py.Truthy(sm.Get("IncludeLateralLoads")))
                warn.Add("lateral (horizontal) loads are not modelled; only vertical loads and torsion are analysed");
            if (Py.Truthy(tp.Get("IsIncluded")) && (Math.Abs(Num(tp, "StartThickness", 0) - Num(tp, "MidThickness", 0)) > 1e-6
                                                    || Math.Abs(Num(tp, "EndThickness", 0) - Num(tp, "MidThickness", 0)) > 1e-6))
                warn.Add($"varying topping thickness in the file: Eriksson Beam v5.3 (constant-thickness topping) and " +
                         $"dt_solver use the mid thickness {Py.Str(tp.Get("MidThickness"))} in throughout");
            if (Py.Truthy(sm.Get("ContainsTorsion")))
                warn.Add("torsion from eccentric loads is checked; ledge (hanger / punching) design is not modelled");
            return warn;
        }
    }
}
