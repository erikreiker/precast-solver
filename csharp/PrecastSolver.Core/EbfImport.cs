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

        /// <summary>wind pressure (W) and suction (Ws) are alternative cases, never added together. Eriksson applies the
        /// suction load with the sign it is entered with, downward positive like every other load (probed: a
        /// positive suction raises the midspan moment, stresses and deflection of its combinations in proportion
        /// to pressure; negating it put the in-place stresses and Mu of those combinations far off)</summary>
        public static readonly PyDict CaseMap = PyDict.Of("DeadComposite", "D", "DeadNonComposite", "Dnc", "Live", "L", "Roof", "Lr",
                                                          "Seismic", "E", "Pressure", "W", "Suction", "Ws");

        static PyDict CaseValues(PyDict d, bool roofAsLive)
        {
            var out_ = new PyDict();
            foreach (var kv in CaseMap)
            {
                string src = kv.Key, dst = (string)kv.Value!;
                double v = NumOr(d, src, 0.0, 0.0);
                if (src == "Roof")
                {
                    // Eriksson: roof loads are load case R, factored with the combinations' R factor; "treat roof
                    // loads as live" on = a transient load, off = sustained (losses, long-term deflection). Probed:
                    // with it on, Eriksson's 1.0D + 1.0L leaves the roof load out and 1.0D + 1.0R carries it
                    // (Mu, Vu, Vs and vuh exact; merged into L they were 8-25 % off)
                    dst = "R";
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

        /// <summary>(e, note): the offset of an inverted tee's / L beam's stem centre from the flange centre (+ right) as
        /// Eriksson Beam places the stem once it has opened the file, and a warning when the file's own fields say
        /// otherwise (README 31). Probed on 29 files written field by field: the outline follows `StemEccentricity`
        /// alone - `stemLocation` changes nothing while e is not 0, and `centerStem` does not centre a stem whose e
        /// is not 0 - except that on opening a file whose uncentred (L beam) stem has e exactly 0, Eriksson
        /// re-derives it as (W - bw) / 2 + stemLocation (W 32, bw 24: stemLocation 0 -> 4, 2 -> 6, 4 -> 8, 10 ->
        /// 14, -2 -> 2; W 40 -> 8; bw 16 -> 8; e 1e-9 is kept).</summary>
        public static (double E, string? Note) StemEccentricity(PyDict ts)
        {
            double W = Req(ts, "FlangeWidth"), bw = Req(ts, "StemWidth");
            bool centred = Py.Truthy(G(ts, true, "centerStem", "CenterStem"));
            object? loc = G(ts, null, "stemLocation", "StemLocation");
            object? ev = G(ts, 0.0, "StemEccentricity", "_stemEccentricity");
            double e = Py.Truthy(ev) ? Py.ToDouble(ev) : 0.0;
            double half = (W - bw) / 2.0;
            if (!centred && e == 0.0)
            {
                e = half + (Py.Truthy(loc) ? Py.ToDouble(loc) : 0.0);
                if (Py.Truthy(loc))
                    return (e, $"StemEccentricity 0 with stemLocation {Py.F(Py.ToDouble(loc), "g")} in: Eriksson Beam re-derives the eccentricity"
                               + $" as (W - bw) / 2 + stemLocation = {Py.F(e, "g")} in when it opens the file - the stem's right face"
                               + $" {Py.F(-(half - e), "g")} in {(e > half ? "beyond" : "inside")} the right edge of the {Py.F(W, "g")} in"
                               + " flange; analysed as Eriksson places it");
                return (e, null);
            }
            if (centred && e != 0.0)
                return (e, $"the stem is set centred but StemEccentricity is {Py.F(e, "g")} in: Eriksson Beam offsets it by that much;"
                           + " analysed as Eriksson places it");
            if (!centred && loc != null && Math.Abs((half - e) - Py.ToDouble(loc)) > 1e-6)
                return (e, $"stemLocation {Py.F(Py.ToDouble(loc), "g")} in (the stem's right face from the right edge) disagrees with "
                           + $"StemEccentricity {Py.F(e, "g")} in (right face {Py.F(half - e, "g")} in from it): Eriksson Beam places the stem by "
                           + "StemEccentricity; analysed as Eriksson places it");
            return (e, null);
        }

        static string SectionType(PyDict ts) => ts.Has("_type") ? Key(ts["_type"]) : "TBeamSection";

        /// <summary>How far right of the member's own left edge Eriksson's width datums lie (README 31). Eriksson lays strand,
        /// bar and mesh positions across the width from the flange's left edge, the right datum the member's width
        /// further on: the member's own edges, except where an inverted tee's / L beam's stem stands out beyond the
        /// flange's LEFT edge, by d - then both datums lie d to the right of them (probe: W 32, bw 24, e -6, stem 2 in
        /// out on the left: the strands 2 in right of their datums' positions, those 2 in from the right datum on the
        /// member's right face and dropped, README 24). 0 for every other section.</summary>
        public static double DatumShift(PyDict ts)
        {
            if (SectionType(ts) != "InvertedTSection")
                return 0.0;
            double e = StemEccentricity(ts).E;
            return Py.Max(0.0, -(Req(ts, "FlangeWidth") / 2.0 + e - Req(ts, "StemWidth") / 2.0));
        }

        /// <summary>Eriksson's ledges for its Calculated sum(x^2 y) where an inverted tee's / L beam's stem stands out beyond the
        /// flange (README 31; criteria.torsion_xxy_ledges): ((left protrusion, thickness), (right protrusion, thickness))
        /// on the file's flange, the stem placed by stem_eccentricity - signed, negative on the side where the stem stands
        /// out. None when the stem is within the flange (the shape's own ledges are Eriksson's then).</summary>
        public static List<(double, double)>? XxyLedges(PyDict ts)
        {
            if (SectionType(ts) != "InvertedTSection")
                return null;
            double W = Req(ts, "FlangeWidth"), bw = Req(ts, "StemWidth");
            double s0 = W / 2.0 + StemEccentricity(ts).E - bw / 2.0;
            double a_left = s0, a_right = W - s0 - bw;
            if (a_left >= -1e-9 && a_right >= -1e-9)
                return null;
            return new List<(double, double)> { (a_left, Req(ts, "FlangeLeftThickness")), (a_right, Req(ts, "FlangeRightThickness")) };
        }

        /// <summary>Eriksson typical section -> dt_solver shape (fillets/chamfers ignored, as in Eriksson's properties).
        /// Import notes (e.g. an L beam's stem placed otherwise than its stemLocation says) go to `warn`.</summary>
        public static Shape ShapeFrom(PyDict ts, List<string>? warn = null)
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
                double tl = Req(ts, "FlangeLeftThickness"), tr = Req(ts, "FlangeRightThickness");
                // Eriksson measures StemHeight from the top of the THINNER ledge, H = StemHeight + min(tl, tr), the
                // deeper ledge standing up beside the stem from the bottom - also when the thinner one is an L beam's
                // right ledge, which has no width (probed: ledges 10 / 16 and 16 / 10 under a 24 in stem both give
                // H = 34 in, A = 1024 in2, Izz = 99,537 in4; the L beam's 16 in ledge with its hidden 11.5 in right
                // ledge 40 in, its 10 in ledge 38.5 in). LedgerShape's stem height is above the deeper of the two.
                double hs = Req(ts, "StemHeight") + Py.Min(tl, tr) - Py.Max(tl, tr);
                // the stem's centre is at W / 2 + StemEccentricity, as Eriksson has it once it has opened the file
                // (stem_eccentricity: not stemLocation, nor centerStem). A stem standing out beyond the flange widens the
                // member, with no ledge on that side (W 32, bw 24, e 8: stem 12..36, Eriksson's NonCompositeGross 36 in
                // wide, A 1092 in2); the member is then modelled by its own width, the stem at its edge
                double W = Req(ts, "FlangeWidth"), bw = Req(ts, "StemWidth");
                var (e, note) = StemEccentricity(ts);
                if (note != null && note.Length > 0 && warn != null)
                    warn.Add(note);
                double e0 = W / 2.0 + e - bw / 2.0;
                double e1 = e0 + bw;
                if (e0 > W + 1e-9 || e1 < -1e-9)
                    throw NotImplemented($"StemEccentricity {Py.F(e, "g")} in puts the {Py.F(bw, "g")} in stem off the {Py.F(W, "g")} in flange");
                double x_lo = Py.Min(0.0, e0), x_hi = Py.Max(W, e1);
                var shape = new LedgerShape
                {
                    FlangeWidth = x_hi - x_lo, FlangeLeftThickness = tl,
                    FlangeRightThickness = tr, StemHeight = hs,
                    StemWidth = bw,
                    StemFromRight = centred && e == 0.0 ? (double?)null : x_hi - e1,
                    Kind = centred ? "inverted tee" : "L beam",
                };
                var (s0, s1) = shape.StemX();
                if ((s0 > 1e-9 && tl > shape.Height + 1e-9) || (s1 < shape.FlangeWidth - 1e-9 && tr > shape.Height + 1e-9))
                    // (Eriksson's bounding Height is then the ledge's: probe "HO IT ledges8-30 hs20 guard", stem top 28 in,
                    // Height 30 in)
                    throw NotImplemented($"a ledge ({Py.F(Py.Max(tl, tr), "g")} in) standing above the top of the stem ({Py.F(shape.Height, "g")} in"
                                         + $" = StemHeight {Py.F(Req(ts, "StemHeight"), "g")} + the thinner ledge {Py.F(Py.Min(tl, tr), "g")} in) is not"
                                         + " modelled");
                return shape;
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

        static readonly System.Text.RegularExpressions.Regex GroupIdRe =
            new System.Text.RegularExpressions.Regex(@"\A\s*(\d+)\s*-.*\z", System.Text.RegularExpressions.RegexOptions.Singleline);

        /// <summary>The number Eriksson gives a group's first strand: the leading number of its ID text "a-b" (probed:
        /// "21-30" -> 21, 22, ... whatever the earlier groups hold; "22-22" -> 22, ...). A text without a dash
        /// ("", "21", "21 30") gives the group no numbers, so debonding / draping ids never reach it (None).</summary>
        public static int? GroupFirstId(PyDict g)
        {
            object? idv = g.Get("ID");
            string text = Py.Truthy(idv) ? (idv as string ?? Py.Str(idv)) : "";
            var m = GroupIdRe.Match(text);
            if (!m.Success) return null;
            long v = 0;   // int(): any Unicode decimal digits
            foreach (char ch in m.Groups[1].Value) v = v * 10 + (long)char.GetNumericValue(ch);
            return (int)v;
        }

        /// <summary>Strand groups -> strands, in order (row by row, column by column, group by group). Strand.id is
        /// Eriksson's number, counted from the group's ID text (group_first_id); 0 when the group has none. The
        /// width datums are the member's edges moved `shift` to the right (datum_shift).</summary>
        public static List<Strand> StrandsFrom(IList<object?> groups, Shape shape, double shift = 0.0)
        {
            var strands = new List<Strand>();
            var geom = shape.Geometry();
            double xLeft = geom.Xmin + shift, xRight = geom.Xmax + shift;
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
                    // a one-column group sits midway between its left and right column locations, as a one-column
                    // rebar group does (probed: Eriksson's strand list; L 2 from the left and R 2 from the right of a
                    // 16 in spandrel put its transformed Cx / Iyy at a column x = 8, not 2; README 24)
                    xs = cols == 1 ? new List<double> { (xl + xr) / 2.0 } : Py.Range(cols).Select(k => xl + (xr - xl) * k / (cols - 1)).ToList();
                }
                int? first = GroupFirstId(g);
                int kk = 0;
                for (int r = 0; r < rows; r++)
                {
                    foreach (var x in xs)
                    {
                        strands.Add(new Strand(x: x, y: y0 + r * Req(g, "RowSpacing"), area: area, diameter: dia,
                                               id: first != null ? first.Value + kk : 0, pull: pull));
                        kk += 1;
                    }
                }
            }
            return strands;
        }

        /// <summary>int(d.get(key, dflt) if d.get(key) is not None else dflt)</summary>
        static long IntOrDefault(PyDict d, string key, long dflt)
        {
            var v = d.Get(key);
            return v == null ? dflt : Py.ToInt(v);
        }

        /// <summary>ConcreteExtents.Topping -> Topping as Eriksson Beam v5.3 analyses it (README item 25):
        /// - width: CalculateWidthMethod = Calculated (0) recomputes it, whatever Width holds (often stale):
        ///   top width of the precast (girder / L beam stem, spandrel wall, double tee flange, slab) plus the
        ///   overhang min(16 t, MinimumBayWidth, L/6) when centred, min(6 t, bay/2, L/12) when aligned left / right
        ///   or offset (t = mid thickness, L = member length); UserDefined (1) keeps Width;
        /// - alignment Left / Right: slab edge flush with that edge of the precast top (stem face); Offset (3):
        ///   centred on the top, shifted by Eccentricity (+ right);
        /// - haunch: as wide as the top of the precast (girder / L beam stem, spandrel wall) whatever HaunchWidth
        ///   says; none on double / single tees and hollow core (Eriksson ignores HaunchThickness there).</summary>
        public static Topping ToppingFrom(PyDict tp, Shape shape, double L, List<string> warn)
        {
            double t = NumOr(tp, "MidThickness", 0.0, 0.0);
            long al = IntOrDefault(tp, "ToppingAlignment", 1);
            string align = al == 0 ? "left" : al == 1 ? "center" : al == 2 ? "right" : "center";
            double offset = al == 3 ? NumOr(tp, "Eccentricity", 0.0, 0.0) : 0.0;
            double width = NumOr(tp, "Width", 0.0, 0.0);
            var g = shape.Geometry();
            var (t0, t1) = g.TopEdges ?? (g.Xmin, g.Xmax);
            if (IntOrDefault(tp, "CalculateWidthMethod", 1) == 0)
            {
                double bay = NumOr(tp, "MinimumBayWidth", 0.0, 0.0);
                double over;
                if (al == 1)
                    over = Py.Min(16.0 * t, bay, L / 6.0);
                else
                    over = Py.Min(6.0 * t, bay / 2.0, L / 12.0);
                double calc = (t1 - t0) + Py.Max(over, 0.0);
                if (Math.Abs(calc - width) > 1e-6)
                    warn.Add($"topping width {Py.F(calc, "g")} in as Eriksson calculates it (top {Py.F(t1 - t0, "g")} in + overhang " +
                             $"{Py.F(Py.Max(over, 0.0), "g")} in); the file's stored width {Py.F(width, "g")} in is not used");
                width = calc;
            }
            double ht = NumOr(tp, "HaunchThickness", 0.0, 0.0);
            double hw = NumOr(tp, "HaunchWidth", 0.0, 0.0);
            if (ht > 0 && g.HaunchWidth == null)
            {
                // double / single tee and hollow core probed: no haunch area and the slab not raised
                warn.Add($"haunch {Py.F(ht, "g")} in ignored on a {shape.Kind} (as Eriksson Beam: the slab sits on the precast)");
                ht = 0.0;
            }
            if (ht > 0 && hw != 0 && g.HaunchWidth != null && g.HaunchWidth.Value != 0 && Math.Abs(hw - g.HaunchWidth.Value) > 1e-6)
                warn.Add($"haunch width {Py.F(hw, "g")} in in the file; Eriksson Beam uses the top width {Py.F(g.HaunchWidth.Value, "g")} in");
            bool NotIn(object? v) => !(v == null || Eq(v, t));   // v not in (None, t)
            if (NotIn(tp.Get("StartThickness")) || NotIn(tp.Get("EndThickness")))
                warn.Add($"topping thickness varies along the member in the file ({Py.Str(tp.Get("StartThickness"))}/{Py.F(t, "g")}/" +
                         $"{Py.Str(tp.Get("EndThickness"))} in): Eriksson Beam takes the local thickness at each point (probed), " +
                         $"dt_solver the mid thickness {Py.F(t, "g")} in throughout - results differ away from midspan");
            return new Topping
            {
                Thickness = t, Width = width, Composite = true, HaunchThickness = ht,
                HaunchWidth = 0.0, Alignment = align, Offset = offset,
            };
        }

        static bool OnEdge(IList<(double, double)> poly, double x, double y)
        {
            int n = poly.Count;
            for (int i = 0; i < n; i++)
            {
                var (x0, y0) = poly[i];
                var (x1, y1) = poly[(i + 1) % n];
                if (Math.Min(x0, x1) - 1e-9 <= x && x <= Math.Max(x0, x1) + 1e-9 && Math.Min(y0, y1) - 1e-9 <= y && y <= Math.Max(y0, y1) + 1e-9
                    && Math.Abs((x1 - x0) * (y - y0) - (y1 - y0) * (x - x0)) < 1e-6 * Math.Max(1.0, Py.Hypot(x1 - x0, y1 - y0)))
                    return true;
            }
            return false;
        }

        /// <summary>Eriksson Beam's strand inclusion (README item 24): a strand counts when the four points
        /// d / (2 sqrt 2) to the left, right, below and above its centre all lie in the concrete -- the precast plus
        /// haunch and topping, edges included, core (void) interiors excluded. A strand whose centre is above the
        /// precast (in the haunch or topping) is analysed in place but not at release (criteria.topping_strands =
        /// "inplace", which load_ebf sets). Returns (kept, dropped).</summary>
        public static (List<Strand> Kept, List<Strand> Dropped) StrandsInConcrete(IList<Strand> strands, Shape shape, Topping? topping)
        {
            var g = shape.Geometry();
            var solids = new List<List<(double, double)>>(g.Solids);
            if (topping != null && topping.Present) solids.AddRange(g.ToppingPolys(topping));

            bool Concrete(double x, double y) =>
                solids.Any(p => Validation.Inside(p, x, y))
                && !g.Voids.Any(v => Validation.Inside(v, x, y) && !OnEdge(v, x, y));

            var kept = new List<Strand>();
            var dropped = new List<Strand>();
            foreach (var s in strands)
            {
                double r = s.Diameter / (2.0 * Math.Sqrt(2.0));
                bool ok = new[] { (s.X - r, s.Y), (s.X + r, s.Y), (s.X, s.Y - r), (s.X, s.Y + r) }
                          .All(pt => Concrete(pt.Item1, pt.Item2));
                (ok ? kept : dropped).Add(s);
            }
            return (kept, dropped);
        }

        // Eriksson's bar-end conditions: Straight, Headed, Hook90, Hook180, MechanicallyAnchored (a device developing
        // fy: fully developed from the bar end everywhere, README item 37)
        static readonly Dictionary<long, string> Anchor = new Dictionary<long, string>
        {
            [0] = "straight", [1] = "headed", [2] = "hook", [3] = "hook", [4] = "mechanical",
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
        /// top row (left and right column) locations, one row sits midway (heights from the top measured from the
        /// top of the precast, also for a bar in the topping); bars outside the concrete are dropped - a bar in the
        /// composite topping (or haunch) is kept, as Eriksson keeps it (README item 30). Width datums (and a
        /// vertical mesh's x) are moved `shift` to the right, as the strands' (datum_shift).</summary>
        public static List<MildBar> BarsFrom(PyDict reinf, Shape shape, double L, double shift = 0.0, Topping? topping = null)
        {
            var geom = shape.Geometry();
            double H = geom.Ymax, x0 = geom.Xmin + shift, x1 = geom.Xmax + shift;
            var tops = topping != null && topping.Present ? geom.ToppingPolys(topping) : new List<List<(double, double)>>();
            Func<double, double, bool> inside = (x, y) =>
                (geom.Solids.Any(p => Validation.Inside(p, x, y)) && !geom.Voids.Any(v => Validation.Inside(v, x, y)))
                || tops.Any(p => Validation.Inside(p, x, y));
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
                    pts = Wires(a0, H - a1, Num(w, "Spacing", 0.0)).Select(y => (Num(m, "Elevation", 0.0) + shift, y)).ToList();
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

        /// <summary>Eriksson ConcreteTypes: 0 AllLightweight, 1 SandLightweight, 2 Normalweight</summary>
        public static readonly Dictionary<long, double> TypeLambda = new Dictionary<long, double> { [0] = 0.75, [1] = 0.85, [2] = 1.0 };

        /// <summary>The precast's lambda field (Eriksson's ConcreteProperties.GetLambda): UserDefinedLambda when
        /// LambdaCalculationMethod = UserDefined (1), else CalculatedLambda (1.0 when absent).</summary>
        public static double FieldLambda(PyDict c)
        {
            object? m = c.Get("LambdaCalculationMethod", 0L);
            object? v = Py.ToInt(Py.Truthy(m) ? m : 0L) == 1 ? c.Get("UserDefinedLambda") : c.Get("CalculatedLambda");
            return v == null ? 1.0 : Py.ToDouble(v);
        }

        /// <summary>(in-place lambda, release lambda, PCI Kcr, release Kcr) as Eriksson Beam v5.3 uses them (README 23).
        ///
        /// In place (shear, torsion, horizontal shear, cracking moment, development) Eriksson takes lambda from
        /// the precast ConcreteType alone: 1.0 / 0.85 / 0.75, whatever the stored CalculatedLambda and whatever
        /// LambdaCalculationMethod / UserDefinedLambda say. Its release and handling stages (the f'ci concrete) go
        /// by the lambda field instead (UserDefinedLambda when LambdaCalculationMethod = UserDefined, else
        /// CalculatedLambda): exactly 1.0 -> 1.0, exactly 0.75 -> 0.75, any other value -> 0.85. Probed on 27
        /// combinations of type, method and stored values (Service.AllStresses[0].Lambda per stage, transfer
        /// tension limit, development of release bars, Vcw, horizontal-shear and torsion lambda). Creep: PCI's
        /// Kcr = 1.6 for sand-lightweight, 2.0 otherwise (all-lightweight included; CR x 0.8 exactly) - in place
        /// from the type; in the creep term of the release-stage relaxation from the release lambda (1.6 when it is
        /// 0.85; probed with type / field normalweight / 0.6, sand / 1.0, sand / 0.7, all-lightweight / 1.0).</summary>
        static (double Lam, double LamI, double Kcr, double KcrI) Lambdas(PyDict c)
        {
            long ct = IntOrDefault(c, "ConcreteType", 2);
            double lam = TypeLambda.TryGetValue(ct, out var tl) ? tl : 1.0;
            double fieldLam = FieldLambda(c);
            double lamI = fieldLam == 1.0 ? 1.0 : (fieldLam == 0.75 ? 0.75 : 0.85);
            return (lam, lamI, ct == 1 ? 1.6 : 2.0, lamI == 0.85 ? 1.6 : 2.0);
        }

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
            var shape = ShapeFrom(ts, legacyWarn);
            var (lam, lamI, kcr, kcrI) = Lambdas(pre);
            var concrete = new Concrete(fc: Req(pre, "Fc"), fci: Req(pre, "Fci"), unitWeight: Req(pre, "Wc"), Ec: NumOrNone(pre, "Ec"),
                                        Eci: NumOrNone(pre, "Eci"), lightweightLambda: lam,
                                        lambdaInitial: lamI != lam ? lamI : (double?)null);
            var tp = DctOr(ce, "Topping");
            var conc = Dct(dc, "Concrete");
            var tpc = conc.Has("Topping") ? AsDict(conc["Topping"]) : new PyDict();
            var topping = new Topping();
            var topWarn = new List<string>();
            if (Py.Truthy(tp.Get("IsIncluded")))
            {
                topping = ToppingFrom(tp, shape, L, topWarn);
                topping.Concrete = new Concrete(fc: Num(tpc, "Fc", 4000.0), fci: 0.0, unitWeight: Num(tpc, "Wc", 150.0), Ec: NumOrNone(tpc, "Ec"));
                topping.AddWeight = Bool(Dct(p, "StructuralModel"), "AutoAddToppingWeight", true);
            }

            var ss = Dct(dc, "StrandSteel");
            var reinf = Dct(p, "Reinforcement");
            var groups = LstGet(reinf, "StrandGroups");
            double shift = DatumShift(ts);
            var strands = StrandsFrom(groups, shape, shift);
            double pull = groups.Count > 0 ? Num(AsDict(groups[0]), "PercentPull", 0.75) : 0.75;
            // debonding / draping name strands by Eriksson's numbers, which count from each group's ID text (README
            // item 24): a stale text after a group was resized moves them to other strands, or to strands of two groups
            var byId = new Dictionary<int, List<Strand>>();
            foreach (var s in strands)
            {
                if (s.Id != 0)
                {
                    if (!byId.TryGetValue(s.Id, out var lst)) byId[s.Id] = lst = new List<Strand>();
                    lst.Add(s);
                }
            }
            List<Strand> ById(object? sid)
            {
                // by_id.get(sid, []): a number equal to an int key (3.0 == 3; True == 1) finds it
                if ((Py.IsNumber(sid) || sid is bool) && !(sid is string))
                {
                    double v = Py.ToDouble(sid);
                    if (v == Math.Floor(v) && v >= int.MinValue && v <= int.MaxValue && byId.TryGetValue((int)v, out var l))
                        return l;
                }
                return new List<Strand>();
            }
            bool sequential = true;
            for (int k = 0; k < strands.Count; k++) if (strands[k].Id != k + 1) { sequential = false; break; }
            if (!sequential)
                legacyWarn.Add("strand group ID texts (" + string.Join(", ", groups.Select(go =>
                                   { var idv = AsDict(go).Get("ID"); return Py.Repr(Py.Truthy(idv) ? (idv as string ?? Py.Str(idv)) : ""); }))
                               + ") do not number the strands 1.." + strands.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)
                               + " in order; Eriksson numbers "
                               + "each group from its text, so debonding / draping follow those numbers (README item 24)");
            foreach (var dbo in LstGet(reinf, "Debonding"))
            {
                var db = AsDict(dbo);
                foreach (var sido in LstGet(db, "StrandIDs"))
                {
                    foreach (var st in ById(sido))
                    {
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
                    foreach (var s in ById(sido))
                    {
                        var prof = new List<(double, double)> { (0.0, s.Y) };
                        prof.AddRange(pts);
                        prof.Add((L, s.Y));
                        s.Profile = prof;
                    }
                }
            }
            // strands on or too near a face are not in Eriksson's analysis (after debonding / draping: those refer to
            // the strand numbers of every placed strand)
            var (keptStrands, outStrands) = StrandsInConcrete(strands, shape, topping);
            strands = keptStrands;
            if (outStrands.Count > 0)
                topWarn.Add("strand(s) " + string.Join(", ", outStrands.Select(s => $"{Py.Str(s.Id)} at ({Py.F(s.X, "g")}, {Py.F(s.Y, "g")})"))
                            + " left out: Eriksson Beam drops a strand unless the concrete reaches d/(2 sqrt 2) beyond "
                            + "its centre on all four sides (README item 24)");
            double h_pre = shape.Geometry().Ymax;
            var inTop = strands.Where(s => Py.Max(new[] { s.Y }.Concat((s.Profile ?? new List<(double, double)>()).Select(q => q.Item2))) > h_pre + 1e-9).ToList();
            if (inTop.Count > 0)
                topWarn.Add("strand(s) " + string.Join(", ", inTop.Select(s => $"{Py.Str(s.Id)} at ({Py.F(s.X, "g")}, {Py.F(s.Y, "g")})"))
                            + $" lie in the topping, above the {Py.F(h_pre, "g")} in precast: analysed in place only, not at "
                            + "release, handling or construction, as Eriksson Beam does (README item 24)");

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
                    // a load entered backwards (its start lies past its end along the member, e.g. End-datum start 50 /
                    // end 400): Eriksson Beam v5.3 applies it by its analysis points -- its torsion takes the load only
                    // from the first analysis point after the span start to the last one before the span end, its shear
                    // differently again; entered start-to-end the same load is exact (r4 probes, README item 40).
                    // dt_solver applies it over its span.
                    topWarn.Add($"line load {lineLoads.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)} is entered backwards (start at {Py.F(x0, "g")} in, end at {Py.F(x1, "g")} in "
                                + "from the member start): Eriksson Beam applies such a load only between the analysis "
                                + "points inside it, dt_solver over its whole span; enter it start-to-end");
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

            List<LoadCombination> Combos(string key)
            {
                // the combinations' own include flags decide (a case with wind load whose wind combinations are
                // switched off is analysed without them, as Eriksson does)
                var out_ = LstGet(dc, key).Select(c => Combo(AsDict(c))).ToList();
                // every wind combination is evaluated once with pressure and once with suction - by Eriksson also
                // without any wind load in the model (r2 discovery probes "T-Inverted T P2 30ft unloaded fc5000" and
                // "P3 pattern live one side": 9 combinations and 9 bearing results, 6 combinations + 3 suction twins)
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
                // Eriksson runs every seismic combination with the seismic load both ways (+E and -E): probed,
                // each E combination gives two result sets with equal and opposite E deflections, and with the
                // reversed variant every in-place stress, Mu, vuh and Av of those combinations matches
                foreach (var c in out_.ToList())
                {
                    if (Py.Truthy(c.Factors.Get("E")))
                    {
                        var f = c.Factors.Copy();
                        f["E"] = -Py.ToDouble(f["E"]);
                        out_.Add(new LoadCombination(c.Label + Model.SeismicTwinSuffix, f, c.Include));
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
                // Eriksson's Zia-Hsu torsion past phi Tn,max: the reduced Tc and Vc are kept (JSON / GUI default
                // "no_concrete": Tc = Vc = 0)
                TorsionOverTnmax = "eriksson",
                // Eriksson's calculated sum(x^2 y) with unequal ledges: the bottom-flange partition leaves the rest
                // of the taller ledge out (README item 32; JSON / GUI default "max")
                TorsionXxySplit = "eriksson",
                // ... and a stem standing out beyond the flange: a ledge of negative width on that side (README item 31;
                // JSON / GUI default None, the member's own outline)
                TorsionXxyLedges = XxyLedges(ts),
                // Eriksson's Vci where the dead load alone cracks the bottom fibre: Mcre = |Mcr - Md| instead of
                // ACI's negative value (not conservative; .ebf imports only, JSON / GUI default "aci")
                VciMcre = "eriksson",
                // Eriksson's Vi = |Vu - Vd| where |Mu| > |Md| but |Vu| < |Vd| (0.9D combinations; ACI's Vi = 0
                // there is lower; .ebf imports only, JSON / GUI default "aci")
                VciVi = "eriksson",
                // Eriksson's cracked analysis (delta fps, crack control, Icr; README item 17): one strain profile
                // from decompression, fictitious topping force, its neutral-axis bisection (.ebf imports only)
                CrackedPrestress = "eriksson",
                // Eriksson's live deflection: PCI bilinear with Icr(x) along the member
                LiveDeflCracked = "bilinear",
                // ... and its top-cracked section at hogging points (overhangs), with the member's cracked fraction
                // (README item 17; JSON / GUI default "uncracked")
                HoggingDeflIcr = "eriksson",
                // Eriksson's crack-control 5/6 factor: any bar or mesh wire in the section, in tension or not
                CrackControlBars = "any",
                // ... cc of every bonded strand and bar to its nearest precast surface (README item 30)
                CrackControlCover = "nearest",
                // ... and a negative spacing limit reported as computed (README item 30)
                CrackSpacingNegative = "eriksson",
                // Eriksson's deflections: in-place camber with the in-place (final) transfer length; curvature at
                // its analysis stations, trapezoidal rule between them
                CamberLt = "final",
                DeflectionIntegration = "stations",
                // Eriksson's transfer length: two passes on the midspan fse, the first with every strand fully
                // effective there (README item 34; JSON / GUI default "fixed_point")
                LtIteration = "eriksson",
                // Eriksson's live-load deflection: the live load L alone (wind, seismic, roof in the total only)
                LiveDeflCases = "L",
                // Eriksson's total deflection: each combination's own dead-load factor (0.6D) and roof factor
                TotalDeflDead = "combination",
                // Eriksson's stirrup zones: 12 in past each end (to the middle of a narrower gap), overlaps summed
                StirrupCredit = "eriksson",
                // Eriksson's Class U / T / C: from the largest tension in any fibre of the precast
                ServiceClassFibre = "any",
                // Eriksson's slender spandrel regions: the flexure region (3h or more from the bearings) with no
                // torsion steel, and its distance |x/L - xb/L| L - Lb/2 from each pad (README item 10)
                SlenderFlexureRegion = "eriksson",
                // Eriksson's Vp at a station on a drape point: the strand segment holding the station's fraction x/L,
                // compared exactly with the drape points' fractions (README item 35)
                DrapeSlopeTie = "fraction",
                // Eriksson's Vp in Vcw: the magnitude of the net vertical prestress, whichever way it acts on the shear
                // (README item 36; not conservative)
                VpSign = "magnitude",
                // Eriksson's debond-point test on x/L in floating point (a strand exactly at an end debond point can
                // be out of the section; README item 17)
                DebondPointTest = "fraction",
                // Eriksson's phi Vn: Vs = Av fy d / s of the stirrups provided, not capped at 8 sqrt(f'c) bw d
                // (README item 38)
                VsCap = "eriksson",
                // Eriksson's shear and torsion steel: the transverse and rebar grades as entered (75 ksi used as 75),
                // not limited to ACI's 60 ksi (README item 43)
                ShearFyLimit = "eriksson",
                // Eriksson's per-strand stress with mixed pulls: fpj_i (1 - TL / mean fpj)
                MixedPullFse = "proportional",
                // Eriksson's flexure: concrete stress (Popovics) taken off bars and strands above the neutral
                // axis (not conservative for strands), and phi interpolated from 0.65 to the development phi
                CompZoneSteel = "eriksson",
                PhiDevTransition = "interpolate",
                PhiDevWeight = "area",
                // bar development: each bar's own cover cb and psi_t from the concrete below it (Eriksson)
                BarCover = "section",
                // ... and a bar above the neutral axis over its compression development length (ACI 25.4.9), a
                // hooked start counted fully developed from 0.8 ldh (README item 37)
                BarDevCompression = "eriksson",
                // Eriksson's strand curve (StrandCurve_PCI): Eps eps to 0.9 fpu, power branch shifted to meet it
                StrandCurve = "eriksson",
                // strands in the composite topping: in place only, not at release (README 24; not physical)
                ToppingStrands = "inplace",
                TorsionXxy = GetEq(ao, "XXYCalculationMethod", 1, 0) ? NumOr(ao, "TorsionXXY", 0.0, 0.0) : (double?)null,
                TorsionSupportLocation = Num(ao, "TorsionSupportLocation", 12.0),
                TorsionSupportSpacing = Num(ao, "TorsionSupportSpacing", 72.0),
                DebondDevMultiplier = Num(ao, "StrandDebondingMultiplier", 2.0),
                // Eriksson's development of a strand debonded at one end only: the multiplier only from the debonded
                // end, the lesser of the two ends' ramps (README item 41; JSON / GUI default "strand")
                DebondDevEnds = "end",
                // Eriksson's strand development multiplier scales the transfer length too (README item 41)
                StrandDevScope = "lt_ld",
                MildDevMultiplier = NumOr(ao, "MildDevelopmentMultiplier", 1.0, 1.0),
                HsDemand = GetEq(ao, "HorizontalShearDemand", 0, 1) ? "composite" : "total",
                HsMethod = GetEq(ao, "HorizontalShearMethod", 0, 1) ? "PCI" : "ACI",
                HsMue = Bool(ao, "UseMueHorizontalShear", false),
                HsFc = GetEq(ao, "ShearTopping", 0, 2) ? "weakest" : "precast",
            };
            crit.ServiceCombos = Combos("ServiceCombinations");
            crit.StrengthCombos = Combos("StrengthCombinations");
            // Eriksson's lambda: in-place from the concrete type, release from the lambda field; none on the
            // Class U / T limits or in the cracked deflection's fr; on all of Table 16.4.4.2 (README item 23)
            crit.LambdaRules = "eriksson";
            // hollow core: Eriksson's per-foot results per foot of the topping's width where wider (README item 25)
            crit.PerFootWidth = "topping";
            crit.Losses = new LossOptions
            {
                Method = GetEq(lp, "LossMethod", 0, 2) ? "MANUAL" : "PCI", Kcr = kcr,
                KcrInitial = kcrI != kcr ? kcrI : (double?)null,
                Humidity = Req(lp, "Humidity"), TimeReleaseHr = Num(lp, "TimeAtStripping", 1.0 / 3) * 24,
                TimeErectionHr = Num(lp, "TimeAtLoading", 30.0) * 24,
                ManualInitial = Num(lp, "ManualInitialLosses", 0.15),
                ManualFinal = Num(lp, "ManualFinalLosses", 0.08),
                // Eriksson: relaxation of mixed pulls at the mean pull (lower total loss)
                RelaxationPull = "average",
                // Eriksson's live-load regain of prestress, when the file asks for it (README item 42)
                LiveRegain = Bool(lp, "IncludeLiveLoadRegain", false),
                // Eriksson: relaxation before the in-place stage = PCI relaxation x log10(t) / 5,
                // the low-relaxation 270 ksi constants for every strand, and the release losses
                // at transportation / erection (README item 1)
                EarlyRelaxation = "eriksson", RelaxationConstants = "eriksson",
                HandlingLosses = "release",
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
            var bars = BarsFrom(reinf, shape, L, shift, topping);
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
                BearingLengthEnd = eb.Get("Length") != null && Math.Abs(Py.ToDouble(eb["Length"]) - Num(sb, "Length", 6.0)) > 1e-9
                    ? Py.ToDouble(eb["Length"]) : (double?)null,
                LineLoads = lineLoads, PointLoads = pointLoads, PointMoments = pointMoments,
                PatternLive = Bool(sm, "PatternLiveLoads", false),
                SelfWeightMultiplier = Num(sm, "SelfWeightMultiplier", 1.0),
                Stripping = Handling(Dct(sh, "StrippingConfiguration")), Transportation = Handling(Dct(sh, "HandlingConfiguration")),
                Erection = Handling(Dct(sh, "ErectionConfiguration")),
                Criteria = crit, RoofAsLive = roofAsLive,
                // Eriksson bends stadium risers about their inclined axis (no lateral restraint)
                UnsymmetricBending = shape.Kind == "stadium riser",
                Warnings = legacyWarn.Concat(topWarn).Concat(warnings).ToList(), Source = "ebf",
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
            // (varying topping thickness: warned by topping_from)
            if (Py.Truthy(sm.Get("ContainsTorsion")))
                warn.Add("torsion from eccentric loads is checked; ledge (hanger / punching) design is not modelled");
            warn.AddRange(UnreadOptions(p));
            return warn;
        }

        /// <summary>Eriksson inputs dt_solver does not read (README "Input checks"): (path, value every sample and verification
        /// file holds, what dt_solver does instead). A file with another value gets a warning: the effect is not modelled
        /// and was not probed.</summary>
        public static readonly List<(string Path, object Default, string Ours)> Unread = BuildUnread();

        static List<(string, object, string)> BuildUnread()
        {
            var u = new List<(string, object, string)>
            {
                ("DesignCriteria.ServiceabilityRequirements.Service.PercentTransientLoadSustrained", 0.0,
                 "no part of the transient load is taken as sustained"),
                ("DesignCriteria.AnalysisOptions.DeflectionStiffnessMultiplier", 1.0, "deflections with the full stiffness"),
                ("DesignCriteria.AnalysisOptions.UseMildReinInDeflections", false, "mild steel left out of the deflections"),
                ("DesignCriteria.Concrete.Precast.ElasticityMultiplier", 1.0, "Ec of the precast as given"),
                ("DesignCriteria.Concrete.Topping.ElasticityMultiplier", 1.0, "Ec of the topping as given"),
                ("DesignCriteria.AnalysisOptions.FlexureCapacityIgnoreDistance", 0.0, "flexural capacity checked to the ends"),
                ("DesignCriteria.AnalysisOptions.ShearCover", 0.0, "shear d from the steel depths"),
                ("DesignCriteria.AnalysisOptions.ReduceShearNearSupports", false, "no shear reduction near the supports"),
                ("DesignCriteria.AnalysisOptions.ReduceTorsionNearSupports", false, "no torsion reduction near the supports"),
                ("DesignCriteria.AnalysisOptions.UseFlangeInShear", false, "the web alone resists shear"),
                ("DesignCriteria.AnalysisOptions.UseFlangeInTorsion", false, "the web (and ledges) alone resist torsion"),
                ("DesignCriteria.AnalysisOptions.TreatAsSlab", false, "checked as a beam"),
                ("DesignCriteria.AnalysisOptions.CompositeNonComposite", 0L, "composite topping"),
                ("StructuralModel.SelfWeightEccentricity", 0.0, "self weight through the shear centre (no torsion)"),
                ("StructuralModel.IgnoreLeftCantileverLoading", false, "loads on the start overhang applied"),
                ("StructuralModel.IgnoreRightCantileverLoading", false, "loads on the end overhang applied"),
            };
            foreach (var k in new[] { "Stripping", "Handling", "Erection" })
                u.Add(($"StructuralModel.SHOptions.{k}Configuration.PickPoints", 0L, $"{k.ToLowerInvariant()} on one pair of lift points"));
            return u;
        }

        /// <summary>Python ==: numbers (and bools) by value, anything else never equal to a number / bool default.</summary>
        static bool PyEqDefault(object? v, object dflt)
        {
            if ((Py.IsNumber(v) || v is bool) && (Py.IsNumber(dflt) || dflt is bool))
                return Py.ToDouble(v) == Py.ToDouble(dflt);
            return false;
        }

        public static List<string> UnreadOptions(PyDict p)
        {
            var out_ = new List<string>();
            foreach (var (path, dflt, ours) in Unread)
            {
                object? v = p;
                foreach (var k in path.Split('.'))
                    v = v is PyDict vd ? vd.Get(k) : null;
                if (v == null || PyEqDefault(v, dflt) || (dflt is double dd && (Py.IsNumber(v) || v is bool)
                                                          && Math.Abs(Py.ToDouble(v) - dd) < 1e-12))
                    continue;
                out_.Add($"{path} = {Py.Repr(v)} is not read by dt_solver ({ours}); Eriksson's result may differ");
            }
            var dcd = DctOr(p, "DesignCriteria");
            var lp = DctOr(dcd, "LossParameters");
            if (GetEq(lp, "LossMethod", 0, 1))
                out_.Add("time-dependent losses (LossMethod 1) are not modelled: PCI Design Handbook losses are used");
            var rf = DctOr(dcd, "ResistanceFactors");
            if (rf.Get("Torsion") != null && Math.Abs(Py.ToDouble(rf["Torsion"]) - Py.ToDouble(rf.Get("Shear", rf["Torsion"]))) > 1e-12)
                out_.Add($"torsion phi {Py.Str(rf["Torsion"])} differs from the shear phi {Py.Str(rf.Get("Shear"))}; dt_solver uses the " +
                         "shear phi for torsion");
            int i = 0;
            foreach (var dlo in LstOr(DctOr(p, "StructuralModel"), "DistributedLoads"))
            {
                var dl = AsDict(dlo);
                object? lt = dl.Get("LoadType", 0L);
                bool ltIn = lt == null || Eq(lt, 0);   // in (0, None)
                if (!ltIn || Py.Truthy(Or(dl.Get("TributaryWidth"), 0.0)))
                    out_.Add($"line load {i}: LoadType {Py.Str(dl.Get("LoadType"))} / tributary width {Py.Str(dl.Get("TributaryWidth"))} " +
                             "not read; its values are applied as plf");
                i++;
            }
            return out_;
        }
    }
}
