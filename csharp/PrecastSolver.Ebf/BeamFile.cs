// Port of ebf_api/beam.py: high-level, validated edits of an Eriksson Beam .ebf in engineering units.
//
//     var b = BeamFile.Open("DT 50ft 750.ebf");
//     b.SetSpanFt(60);
//     b.SetUniformLoad(loadsPlf: new Dictionary<string, double> { ["L"] = 500 });
//     b.AddStrandGroup(rows: 1, diameterIn: 0.5, bottomIn: 8.0);
//     b.AddDebonding(strandIds: new[] { 11, 12 }, lengthFt: 5);
//     b.Save("DT 60ft.ebf");
//
// Units (stated in every parameter name):
//   * along the member: *_ft or *_in (either may be given; inches are stored);
//   * section dimensions, heights, offsets, eccentricities: *_in;
//   * stresses *_psi, unit weight *_pcf;
//   * line loads plf (lb/ft, as stored), point loads kips, point moments kip_ft.
// Load cases are named D (superimposed dead, composite), Dnc (dead, non-composite), L (live), Lr (roof),
// E (seismic), W (wind pressure), Ws (wind suction); the Eriksson field names (DeadComposite,
// DeadNonComposite, Live, Roof, Seismic, Pressure, Suction) work as well.
//
// Datums follow Eriksson (see dt_solver/ebf_import.py _loc / _height): lengths along the member are measured
// from the start (Datum 0) or the end (Datum 1); heights from the bottom (Datum 1) or the top (Datum 0);
// column positions from the left (Datum 0) or the right (Datum 1).
//
// Every operation is also callable by name through BeamFile.Apply and listed with its parameters by
// Beam.Schema() (what `ebf schema` prints). Operation arguments are PyArg: a value converts implicitly,
// leaving one out applies the Python default, PyArg.None passes Python's None.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using static PrecastSolver.Ebf.Beam;

namespace PrecastSolver.Ebf
{
    public sealed partial class BeamFile
    {
        /// <summary>The raw document.</summary>
        public EbfDocument Doc { get; }

        public BeamFile(EbfDocument doc)
        {
            Doc = doc;
            var t = EbfDocument.ShortType(doc.TypeOf("ConcreteExtents.TypicalSection") ?? "");
            if (t.Length == 0) throw new EbfError("not an Eriksson Beam project (no ConcreteExtents.TypicalSection)");
        }

        public static BeamFile Open(string path) => new BeamFile(EbfDocument.Open(path));
        public static BeamFile FromBytes(byte[] data) => new BeamFile(EbfDocument.FromBytes(data));

        /// <summary>Write the file. stampFilename=true also sets the project's FileName to the new path (as Eriksson's
        /// own Save does); off by default so an untouched file saves unchanged.</summary>
        public string Save(string? path = null, bool stampFilename = false)
        {
            if (stampFilename && !string.IsNullOrEmpty(path ?? Doc.Path))
                Doc.Set("FileName", System.IO.Path.GetFullPath(!string.IsNullOrEmpty(path) ? path! : Doc.Path!));
            return Doc.Save(path);
        }

        public byte[] ToBytes() => Doc.ToBytes();

        // ---- small accessors
        object? G(string path) => Doc.Get(path);
        object? G(string path, object? @default) => Doc.Get(path, @default);
        void S(string path, object? value) => Doc.Set(path, value);

        T Tx<T>(Func<T> body) => Doc.Transaction(body);
        void Tx(Action body) => Doc.Transaction(body);

        static double D(object? o) => PyV.D(o);
        static bool Eq(object? a, object? b) => PyV.Eq(a, b);
        static bool T(object? o) => PyV.Truthy(o);
        static string Str(object? o) => PyV.Str(o);
        static string Repr(object? o) => PyV.Repr(o);
        static string F(object? x, string spec) => Py.F(PyV.IsNum(x) && !(x is long) ? (object)PyV.D(x) : x, spec);
        static PyDict P(object? o) => (PyDict)o!;
        static List<object?> Lst(object? o) => (List<object?>)o!;

        public string SectionClass => EbfDocument.ShortType(Doc.TypeOf("ConcreteExtents.TypicalSection"));

        public string SectionType
        {
            get
            {
                string t = SectionClass, ts = "ConcreteExtents.TypicalSection";
                if (t == "TBeamSection")
                {
                    var n = PyV.L(G(ts + ".StemQuantity"));
                    return n == 1 ? "single tee" : n == 2 ? "double tee" : "multi-stem tee";
                }
                if (t == "InvertedTSection")
                    return T(G(ts + ".centerStem", G(ts + ".CenterStem", true))) ? "inverted tee" : "L beam";
                switch (t)
                {
                    case "SpandrelSection": return "spandrel";
                    case "HollowCoreSection": return "hollow core";
                    case "StadiumRiserSection": return "stadium riser";
                    default: return t;
                }
            }
        }

        public double LengthIn => D(G("ConcreteExtents.Length"));

        /// <summary>Eriksson field name as stored in this file (older hollow-core files use _camelCase).</summary>
        string SecKey(string field)
        {
            var ts = (PyDict)Doc.Node("ConcreteExtents.TypicalSection")!;
            if (ts.Has(field)) return field;
            var alt = "_" + char.ToLowerInvariant(field[0]) + field.Substring(1);
            foreach (var k in new[] { alt, alt.ToLowerInvariant(), char.ToLowerInvariant(field[0]) + field.Substring(1) })
                if (ts.Has(k)) return k;
            throw new EbfError($"section field {field} not in this file's {SectionClass}");
        }

        object? Sec(string field) => G("ConcreteExtents.TypicalSection." + SecKey(field));

        object? Sec(string field, object? @default)
        {
            try { return G("ConcreteExtents.TypicalSection." + SecKey(field)); }
            catch (EbfError) { return @default; }
        }

        public double? SectionHeightIn()
        {
            var t = SectionClass;
            if (t == "TBeamSection") return D(Sec("FlangeThickness")) + D(Sec("StemHeight"));
            // Eriksson measures StemHeight from the top of the thinner ledge (also an L beam's right ledge, which
            // has no width), the deeper ledge standing up beside the stem (dt_solver README item 31)
            if (t == "InvertedTSection") return D(Sec("StemHeight")) + Math.Min(D(Sec("FlangeLeftThickness")), D(Sec("FlangeRightThickness")));
            if (t == "SpandrelSection") return D(Sec("StemHeight")) + D(Sec("FlangeThickness"));
            if (t == "HollowCoreSection") return D(Sec("SlabThickness"));
            if (t == "StadiumRiserSection")
            {
                var n = PyV.L(Sec("NumberOfRises"));
                return (D(Sec("LegExtension")) + (n - 1) * (D(Sec("RiseHeight")) + D(Sec("DeckThickness")))
                        + D(Sec("DeckThickness")) + D(Sec("TopRiseHeight")));
            }
            var v = G("ConcreteExtents.TypicalSection.SectionProperties.BoundingBox.Height", null);
            return v == null ? (double?)null : D(v);
        }

        public double? SectionWidthIn()
        {
            var t = SectionClass;
            if (t == "InvertedTSection")
            {
                // the flange, or wider where the stem stands out beyond it: Eriksson centres the stem at W / 2 +
                // StemEccentricity (re-derived on opening when an L beam's is 0; dt_solver README item 31) - as
                // dt_solver's shape_from
                double W = D(Sec("FlangeWidth")), bw = D(Sec("StemWidth"));
                double e = DtLayout.StemEccentricity(P(G("ConcreteExtents.TypicalSection")));
                return Py.Max(W, W / 2.0 + e + bw / 2.0) - Py.Min(0.0, W / 2.0 + e - bw / 2.0);
            }
            if (t == "TBeamSection") return D(Sec("FlangeWidth"));
            if (t == "SpandrelSection") return D(Sec("StemThickness")) + D(Sec("FlangeWidth"));
            if (t == "HollowCoreSection") return D(Sec("SlabWidth"));
            if (t == "StadiumRiserSection") return PyV.L(Sec("NumberOfRises")) * D(Sec("DeckLength")) + D(Sec("LegWidth"));
            var v = G("ConcreteExtents.TypicalSection.SectionProperties.BoundingBox.Width", null);
            return v == null ? (double?)null : D(v);
        }

        /// <summary>Python truthiness of an optional number (None or 0 -> false).</summary>
        static bool Tn(double? v) => v.HasValue && v.Value != 0;

        // ================================================================ geometry

        /// <summary>Set the member length (span between member ends) in feet (see the op description).</summary>
        public void SetSpanFt(PyArg value, PyArg scale = default) => Tx(() =>
        {
            SetLengthIn(Positive(value.Value, "span_ft") * 12.0, scale: PyArg.From(scale.Or(false)));
        });

        /// <summary>Set the member length in inches (scale as SetSpanFt).</summary>
        public void SetLengthIn(PyArg value, PyArg scale = default) => Tx(() =>
        {
            var scale_ = scale.Or(false);
            var v = Positive(value.Value, "length_in");
            if (!(60.0 <= v && v <= 2400.0)) throw new EbfError($"length {Str(v)} in is outside 5 ft .. 200 ft");
            if (!(scale_ is bool)) throw new EbfError("scale must be true/false");
            var old = LengthIn;
            S("ConcreteExtents.Length", v);
            if ((bool)scale_ && old > 0) ScalePositions(v / old);
        });

        void ScalePositions(double r)
        {
            void Loc(string p)
            {
                if (Doc.Exists(p + ".Location") && PyV.In(G(p + ".Datum", 0L), 0L, 1L))
                    S(p + ".Location", D(G(p + ".Location")) * r);
            }
            foreach (var p in Paths("StructuralModel.ConcentratedLoads").Concat(Paths("StructuralModel.PointMoments"))) Loc(p);
            foreach (var p in Paths("StructuralModel.DistributedLoads"))
            {
                Loc(p + ".StartLoad");
                Loc(p + ".EndLoad");
            }
            foreach (var p in Paths("Reinforcement.Draping"))
            {
                Loc(p + ".FirstLocation");
                if (D(G(p + ".DrapePoints")) > 1) Loc(p + ".SecondLocation");
            }
            foreach (var p in Paths("Reinforcement.Rebar"))
            {
                Loc(p + ".StartPosition");
                Loc(p + ".EndPosition");
            }
            foreach (var p in Paths(Transverse))
            {
                Loc(p + ".StartLocation");
                var sp = D(G(p + ".Spacing"));
                long q = sp > 0 ? (long)Math.Floor(D(G(p + ".ZoneLength")) * r / sp + 1e-9) + 1 : 1;
                S(p + ".Quantity", q);
                S(p + ".ZoneLength", (q - 1) * sp);
            }
        }

        List<string> Paths(string lst) => Enumerable.Range(0, Doc.ListLen(lst)).Select(i => $"{lst}[{i}]").ToList();

        /// <summary>Change cross-section dimensions of the file's section type (only the dimensions given change).
        /// Returns check() warnings about steel now outside the concrete or above the precast (in the topping).</summary>
        public List<string> SetSection(PyArg dims) => Tx(() =>
        {
            var dims_ = dims.Value;
            var t = SectionClass;
            if (!SectionFields.TryGet(t, out var fields)) throw new EbfError($"section type {t} has no editable dimensions in this API");
            if (!(dims_ is PyDict dd) || dd.Count == 0) throw new EbfError("dims must be a non-empty object of dimension name -> value");
            var unknown = dd.Keys.Where(k => !fields.Has(k)).ToList();
            if (unknown.Count > 0)
            {
                var hint = unknown.Contains("stem_eccentricity_in") ? " (stem_eccentricity_in is derived; set stem_location_in / center_stem)" : "";
                throw new EbfError($"{t}: unknown dimension(s) {ListRepr(unknown)}; valid: {ListRepr(fields.Keys)}{hint}");
            }
            const string bas = "ConcreteExtents.TypicalSection.";
            var nw = new PyDict();
            foreach (var kv in dd)          // validate every value before writing any
            {
                var k = kv.Key;
                object? v = kv.Value;
                if (EnumWords.TryGet(k, out var words))
                {
                    if (words.TryGet(PyV.Str(v).ToLowerInvariant(), out var wv)) v = wv;
                    if (v is bool || !words.Values.Any(x => Eq(x, v))) throw new EbfError($"{k} must be one of {ListRepr(words.Keys)}");
                }
                else if (k == "stem_count" || k == "core_count" || k == "rises") v = Count(v, k);
                else if (k == "center_stems" || k == "center_stem")
                {
                    if (!(v is bool)) throw new EbfError($"{k} must be true/false");
                }
                else if (k == "deck_slope" || k == "leg_slope" || k == "ledge_draft_in" || k == "flange_draft_in") v = Finite(v, k);
                else if (k == "stem_location_in" || k == "first_stem_in") v = Positive(v, k, allowZero: true);
                else v = Positive(v, k, allowZero: k == "core_depth_in");
                nw[SecKey(fields[k])] = v;
            }
            var oldH = SectionHeightIn();
            var oldW = SectionWidthIn();
            var oldStems = StemCentres();
            var oldTf = t == "TBeamSection" ? D(Sec("FlangeThickness", 0.0)) : 0.0;
            foreach (var kv in nw) S(bas + kv.Key, kv.Value);
            CheckSection();
            var H = SectionHeightIn();
            var W = SectionWidthIn();
            // constant-width topping that matched the flange (Eriksson's default) follows it
            const string tp = "ConcreteExtents.Topping.";
            if (Eq(G(tp + "CalculateWidthMethod", 1L), 1L) && Tn(oldW) && Tn(W) && Math.Abs(W!.Value - oldW!.Value) > 1e-9)
            {
                var twv = G(tp + "Width", 0.0);
                var tw = D(T(twv) ? twv : 0.0);
                if (-1e-6 <= tw - oldW.Value && tw - oldW.Value <= 1.0 + 1e-6)          // equal, or flange + joint (143.5 -> 144)
                    S(tp + "Width", tw + (W.Value - oldW.Value));
            }
            if (T(G(tp + "IsIncluded", false)) && Eq(G(tp + "CalculateWidthMethod", 1L), 0L))
                S(tp + "Width", CalculatedToppingWidth());
            // mesh that belongs to the flange / a stem of a tee
            if (t == "TBeamSection")
            {
                var newStems = StemCentres();
                foreach (var p in Paths("Reinforcement.Mesh"))
                {
                    var m = P(G(p));
                    if (Eq(m["Orientation"], 1L) && D(m["Elevation"]) >= D(oldH) - oldTf - 1e-6 && Math.Abs(D(H) - D(oldH)) > 1e-9)
                        S(p + ".Elevation", D(H) - (D(oldH) - D(m["Elevation"])));
                    else if (Eq(m["Orientation"], 0L))
                    {
                        for (int k = 0; k < oldStems.Count; k++)
                        {
                            if (Math.Abs(D(m["Elevation"]) - oldStems[k]) < 1e-6)
                            {
                                // stem k -> new stem k; the last stem stays the last stem
                                int j = k == oldStems.Count - 1 ? newStems.Count - 1 : Math.Min(k, newStems.Count - 1);
                                S(p + ".Elevation", newStems[j < 0 ? j + newStems.Count : j]);
                                break;
                            }
                        }
                    }
                }
            }
            SyncEndSections();
            return Check().Where(w => w.Contains("outside the concrete") || w.Contains("outside the section")
                                      || w.Contains("above the precast")).ToList();
        });

        List<double> StemCentres()
        {
            if (SectionClass != "TBeamSection") return new List<double>();
            var n = PyV.L(Sec("StemQuantity"));
            double s = D(Sec("StemSpacing")), x0 = D(Sec("FirstStemLocation"));
            var res = new List<double>();
            for (long k = 0; k < n; k++) res.Add(x0 + k * s);
            return res;
        }

        /// <summary>Eriksson's calculated (CalculateWidthMethod 0) topping width, which it recomputes on analysis
        /// whatever Width holds: the top width of the precast (stem / wall / flange / slab) plus
        /// min(16 t, MinimumBayWidth, L/6) when centred, min(6 t, bay/2, L/12) when aligned left / right or
        /// offset (probed; dt_solver README item 25).</summary>
        public double CalculatedToppingWidth() =>
            DtLayout.CalculatedToppingWidth(P(G("ConcreteExtents.Topping")), P(G("ConcreteExtents.TypicalSection")),
                                            D(G("ConcreteExtents.Length")));

        /// <summary>ConcreteExtents.Sections[*].iEnd / jEnd are copies of the typical section; keep their dimensions
        /// equal to it (Eriksson rebuilds them from the typical section when it opens a file).</summary>
        void SyncEndSections()
        {
            var ts = (PyDict)Doc.Node("ConcreteExtents.TypicalSection")!;
            foreach (var p in Paths("ConcreteExtents.Sections"))
            {
                foreach (var end in new[] { "iEnd", "jEnd" })
                {
                    if (!Doc.Exists($"{p}.{end}")) continue;
                    var e = Doc.Node($"{p}.{end}");
                    if (ReferenceEquals(e, ts) || !(e is PyDict ed) || !Eq(ed.Get("$type"), ts.Get("$type"))) continue;
                    foreach (var kv in ts)
                    {
                        var k = kv.Key;
                        var v = kv.Value;
                        if (k.StartsWith("$", StringComparison.Ordinal) || v is PyDict || v is List<object?> || !ed.Has(k)
                            || ed[k] is PyDict || ed[k] is List<object?>) continue;
                        if (!Eq(ed[k], v)) Doc.Set($"{p}.{end}.{k}", v);
                    }
                }
            }
        }

        void CheckSection()
        {
            var t = SectionClass;
            const string bas = "ConcreteExtents.TypicalSection.";
            if (t == "TBeamSection")
            {
                var n = PyV.L(Sec("StemQuantity"));
                object? w = Sec("FlangeWidth"), s = Sec("StemSpacing");
                if (T(Sec("CenterLegs")))
                    S(bas + "FirstStemLocation", n > 1 ? (D(w) - (n - 1) * D(s)) / 2.0 : D(w) / 2.0);
                if (Doc.Exists(bas + "MultipleLegs")) S(bas + "MultipleLegs", n > 1);
                var x0 = Sec("FirstStemLocation");
                var half = Math.Max(D(Sec("StemTopWidth")), D(Sec("StemBottomWidth"))) / 2.0;
                if (D(x0) - half < -1e-6 || D(x0) + (n - 1) * D(s) + half > D(w) + 1e-6)
                    throw new EbfError($"stems do not fit in the {Str(w)} in flange (first stem {Str(x0)}, spacing {Str(s)}, {n} stems)");
            }
            else if (t == "HollowCoreSection")
            {
                var th = D(Sec("SlabThickness"));
                var n = PyV.L(Sec("CoreQuantity"));
                if (D(Sec("CoreDepth")) + D(Sec("CoreHeight")) >= th) throw new EbfError("cores do not fit in the slab thickness");
                var room = D(Sec("SlabWidth")) - D(Sec("FirstCoreFromLeft")) - D(Sec("LastCoreFromRight"));
                if (room < -1e-6 || (n > 1 && room / (n - 1) < D(Sec("CoreWidth"))))
                    throw new EbfError("cores overlap or do not fit across the slab width");
            }
            else if (t == "InvertedTSection")
            {
                object? fw = Sec("FlangeWidth"), sw = Sec("StemWidth");
                if (D(sw) > D(fw)) throw new EbfError("stem wider than the flange");
                var centred = T(Sec("centerStem", true));
                if (!centred)
                {
                    var loc = Sec("stemLocation", 0.0);
                    if (D(loc) > D(fw) - D(sw) + 1e-6)
                        throw new EbfError($"stem_location_in {Str(loc)} puts the {Str(sw)} in stem outside the {Str(fw)} in flange");
                }
                // StemEccentricity = offset of the stem centre from the flange centre (sample L beam:
                // flange 32, stem 24, stemLocation 0 -> 4.0); 0 for a centred stem. Eriksson places the stem by it
                // alone, and re-derives an L beam's 0 as (W - bw) / 2 + stemLocation when it opens the file
                // (dt_solver README item 31): a mid-flange stem location cannot be saved as an L beam
                var ecc = centred ? 0.0 : (D(fw) - D(sw)) / 2.0 - D(Sec("stemLocation", 0.0));
                if (!centred && ecc == 0.0 && T(Sec("stemLocation", 0.0)))
                    throw new EbfError($"stem_location_in {Py.F(D(Sec("stemLocation", 0.0)), "g")} centres the {Py.F(D(sw), "g")} in stem on the "
                                       + $"{Py.F(D(fw), "g")} in flange: Eriksson Beam would re-derive its StemEccentricity 0 as "
                                       + $"{Py.F((D(fw) - D(sw)) / 2.0 + D(Sec("stemLocation", 0.0)), "g")} in when it opens the file; "
                                       + "set center_stem true for a centred stem");
                try { S(bas + SecKey("StemEccentricity"), ecc); }
                catch (EbfError) { }
            }
        }

        // ================================================================ concrete

        /// <summary>Set precast concrete strengths and unit weight (see the op description).</summary>
        public void SetConcrete(PyArg fcPsi = default, PyArg fciPsi = default, PyArg unitWeightPcf = default, PyArg ecPsi = default,
                                PyArg eciPsi = default, PyArg recomputeModulus = default, PyArg concreteType = default,
                                PyArg lambdaValue = default) => Tx(() =>
        {
            object? fc_psi = fcPsi.Value, fci_psi = fciPsi.Value, unit_weight_pcf = unitWeightPcf.Value, ec_psi = ecPsi.Value,
                eci_psi = eciPsi.Value, recompute_modulus = recomputeModulus.Or(true), concrete_type = concreteType.Value,
                lambda_value = lambdaValue.Value;
            const string p = "DesignCriteria.Concrete.Precast.";
            object? fc = fc_psi != null ? Range(fc_psi, "fc_psi", 2500L, 20000L) : G(p + "Fc");
            object? fci = fci_psi != null ? Range(fci_psi, "fci_psi", 1500L, 20000L) : G(p + "Fci");
            object? wc = unit_weight_pcf != null ? Range(unit_weight_pcf, "unit_weight_pcf", 90L, 160L) : G(p + "Wc");
            if (D(fci) > D(fc)) throw new EbfError($"f'ci {Str(fci)} psi exceeds f'c {Str(fc)} psi");
            long? ct = null;
            if (concrete_type != null)
            {
                if (!LowerGet(ConcreteTypes, concrete_type, out var c)) throw new EbfError($"concrete_type must be one of {ListRepr(ConcreteTypes.Keys)}");
                ct = c;
            }
            double? lam = lambda_value != null ? Range(lambda_value, "lambda_value", 0.75, 1.0) : (double?)null;
            if (ct != null)
            {
                S(p + "ConcreteType", ct.Value);
                S(p + "CalculatedLambda", ConcreteLambda[ct.Value]);
            }
            if (lam != null)
            {
                S(p + "LambdaCalculationMethod", 1L);
                S(p + "UserDefinedLambda", lam.Value);
            }
            else if (ct != null) S(p + "LambdaCalculationMethod", 0L);
            S(p + "Fc", fc);
            S(p + "Fci", fci);
            S(p + "Wc", wc);
            if (ec_psi != null) S(p + "Ec", Range(ec_psi, "ec_psi", 1e6, 1e7));
            else if (T(recompute_modulus) && (fc_psi != null || unit_weight_pcf != null)) S(p + "Ec", Ec(fc, wc));
            if (eci_psi != null) S(p + "Eci", Range(eci_psi, "eci_psi", 1e6, 1e7));
            else if (T(recompute_modulus) && (fci_psi != null || unit_weight_pcf != null)) S(p + "Eci", Ec(fci, wc));
        });

        /// <summary>Add or change a cast-in-place composite topping (constant thickness).</summary>
        public void SetTopping(PyArg thicknessIn, PyArg widthIn = default, PyArg fcPsi = default, PyArg unitWeightPcf = default,
                               PyArg haunchThicknessIn = default, PyArg haunchWidthIn = default, PyArg alignment = default,
                               PyArg addWeight = default) => Tx(() =>
        {
            const string t = "ConcreteExtents.Topping.";
            var th = Range(thicknessIn.Value, "thickness_in", 0.5, 12L);
            foreach (var k in new[] { "StartThickness", "MidThickness", "EndThickness" }) S(t + k, th);
            S(t + "ToppingType", 1L);
            S(t + "IsIncluded", true);
            if (haunchThicknessIn.Value != null) S(t + "HaunchThickness", Positive(haunchThicknessIn.Value, "haunch_thickness_in", true));
            if (haunchWidthIn.Value != null) S(t + "HaunchWidth", Positive(haunchWidthIn.Value, "haunch_width_in", true));
            if (alignment.Value != null)
            {
                var al = PyV.Str(alignment.Value).ToLowerInvariant();
                long a = al == "left" ? 0 : al == "center" || al == "centre" ? 1 : al == "right" ? 2 : -1;
                if (a < 0) throw new EbfError("alignment must be left, center or right");
                S(t + "ToppingAlignment", a);
            }
            if (widthIn.Value != null)
            {
                S(t + "Width", Positive(widthIn.Value, "width_in"));
                S(t + "CalculateWidthMethod", 1L);
            }
            else if (Eq(G(t + "CalculateWidthMethod", 1L), 0L))
                S(t + "Width", CalculatedToppingWidth());   // Eriksson's calculated width
            else if (!T(G(t + "Width")))
            {
                var sw = SectionWidthIn();
                S(t + "Width", Tn(sw) ? sw!.Value : 0.0);
                S(t + "CalculateWidthMethod", 1L);
            }
            const string c = "DesignCriteria.Concrete.Topping.";
            if (fcPsi.Value != null || unitWeightPcf.Value != null)
            {
                object? fc = fcPsi.Value != null ? Range(fcPsi.Value, "fc_psi", 2500L, 12000L) : G(c + "Fc");
                object? wc = unitWeightPcf.Value != null ? Range(unitWeightPcf.Value, "unit_weight_pcf", 90L, 160L) : G(c + "Wc");
                S(c + "Fc", fc);
                S(c + "Wc", wc);
                S(c + "Ec", Ec(fc, wc));
            }
            S("StructuralModel.AutoAddToppingWeight", T(addWeight.Or(true)));
        });

        /// <summary>Remove the topping (as Eriksson saves an untopped member).</summary>
        public void RemoveTopping() => Tx(() =>
        {
            const string t = "ConcreteExtents.Topping.";
            foreach (var k in new[] { "StartThickness", "MidThickness", "EndThickness" }) S(t + k, 0.0);
            S(t + "IsIncluded", false);
            S("StructuralModel.AutoAddToppingWeight", false);
        });
    }
}
