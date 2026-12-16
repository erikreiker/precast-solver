// beam.py: loads, supports and handling, dap and ledge.
using System;
using System.Collections.Generic;
using System.Linq;
using static PrecastSolver.Ebf.Beam;

namespace PrecastSolver.Ebf
{
    public sealed partial class BeamFile
    {
        // ================================================================ loads

        void WriteCases(string path, PyDict values, bool zeroOthers)
        {
            foreach (var f in LoadFields)
            {
                if (!Doc.Exists($"{path}.{f}")) continue;
                if (values.Has(f)) S($"{path}.{f}", values[f]);
                else if (zeroOthers) S($"{path}.{f}", 0.0);
            }
        }

        /// <summary>Set load case values on an existing line (distributed) load, both ends alike unless endLoadsPlf is given.</summary>
        public void SetUniformLoad(PyArg loadsPlf, PyArg endLoadsPlf = default, PyArg index = default) => Tx(() =>
        {
            var p = Item("StructuralModel.DistributedLoads", index.Or(0L));
            var s = Cases(loadsPlf.Value, 1.0, "loads_plf");
            var e = endLoadsPlf.Value != null ? Cases(endLoadsPlf.Value, 1.0, "end_loads_plf") : s;
            WriteCases(p + ".StartLoad", s, false);
            WriteCases(p + ".EndLoad", e, false);
        });

        /// <summary>Live load on the first line load, plf.</summary>
        public void SetLiveLoadPlf(PyArg value) => Tx(() => { SetUniformLoad(PyDict.Of("L", value.Value)); });

        /// <summary>Superimposed (composite) dead load on the first line load, plf.</summary>
        public void SetSuperimposedDeadLoadPlf(PyArg value) => Tx(() => { SetUniformLoad(PyDict.Of("D", value.Value)); });

        void LineExtent(object? x0, object? x1)
        {
            var L = LengthIn;
            if (!(0 <= D(x0) && D(x0) < L) || (x1 != null && !(D(x0) < D(x1) && D(x1) <= L + 1e-6)))
                throw new EbfError($"line load {Str(x0)}..{Str(x1)} in is not inside the {Str(L)} in member");
        }

        void WriteLineExtent(string p, object? x0, object? x1)
        {
            var L = LengthIn;
            S(p + ".StartLoad.Datum", 0L);
            S(p + ".StartLoad.Location", x0);
            if (x1 == null || Math.Abs(D(x1) - L) < 1e-6)
            {
                S(p + ".EndLoad.Datum", 1L);       // to the member end: follows the end if the span changes
                S(p + ".EndLoad.Location", 0.0);
            }
            else
            {
                S(p + ".EndLoad.Datum", 0L);
                S(p + ".EndLoad.Location", x1);
            }
        }

        string UniqueLabel(string lst, string field, string prefix, int? skip = null)
        {
            var items = Lst(G(lst));
            var used = new HashSet<string>();
            for (int k = 0; k < items.Count; k++)
                if (k != skip) used.Add(Str(P(items[k]).Get(field, "")));
            var n = used.Count + 1;
            while (used.Contains($"{prefix}{n}")) n++;
            return $"{prefix}{n}";
        }

        /// <summary>Add a line load from start to end (default the full member). Returns the load index.</summary>
        public int AddLineLoad(PyArg loadsPlf, PyArg endLoadsPlf = default, PyArg startFt = default, PyArg startIn = default,
                               PyArg endFt = default, PyArg endIn = default, PyArg eccentricityIn = default, PyArg label = default) => Tx(() =>
        {
            var lab0 = label.Value;
            var x0 = Length(startFt.Value, startIn.Value, "start", @default: 0.0);
            var x1 = Length(endFt.Value, endIn.Value, "end");
            LineExtent(x0, x1);
            var s = Cases(loadsPlf.Value, 1.0, "loads_plf");
            var e = endLoadsPlf.Value != null ? Cases(endLoadsPlf.Value, 1.0, "end_loads_plf") : s;
            var ecc = Finite(eccentricityIn.Or(0.0), "eccentricity_in");
            const string lst = "StructuralModel.DistributedLoads";
            if (lab0 != null && Lst(G(lst)).Any(d => Str(P(d).Get("ID", "")) == Str(lab0)))
                throw new EbfError($"a line load labelled {Repr(lab0)} already exists");
            var lab = lab0 != null ? Str(lab0) : UniqueLabel(lst, "ID", "L");
            var i = Doc.Add(lst, typeName: "DistributedLoad");
            var p = $"{lst}[{i}]";
            WriteLineExtent(p, x0, x1);
            foreach (var end in new[] { "StartLoad", "EndLoad" })
            {
                S($"{p}.{end}.Eccentricity", ecc);
                S($"{p}.{end}.Orientation", 0L);
            }
            S(p + ".Orientation", 0L);
            S(p + ".LoadType", 0L);
            WriteCases(p + ".StartLoad", s, true);
            WriteCases(p + ".EndLoad", e, true);
            S(p + ".ID", lab);
            return i;
        });

        /// <summary>Change a line load: extent, eccentricity, label, and / or case values.</summary>
        public void EditLineLoad(PyArg index, PyArg loadsPlf = default, PyArg endLoadsPlf = default, PyArg startFt = default,
                                 PyArg startIn = default, PyArg endFt = default, PyArg endIn = default,
                                 PyArg eccentricityIn = default, PyArg label = default, PyArg replaceLoads = default) => Tx(() =>
        {
            const string lst = "StructuralModel.DistributedLoads";
            var p = Item(lst, index.Value);
            var i = ItemIndex(p);
            var d = P(G(p));
            var L = LengthIn;
            object? At(PyDict loc) => Eq(loc.Get("Datum", 0L), 0L) ? loc["Location"] : L - D(loc["Location"]);
            var x0 = Length(startFt.Value, startIn.Value, "start", @default: At(P(d["StartLoad"])));
            var x1 = Length(endFt.Value, endIn.Value, "end", @default: At(P(d["EndLoad"])));
            LineExtent(x0, x1);
            var lab = label.Value;
            if (lab != null)
            {
                var items = Lst(G(lst));
                for (int k = 0; k < items.Count; k++)
                    if (k != i && Str(P(items[k]).Get("ID", "")) == Str(lab)) throw new EbfError($"a line load labelled {Repr(lab)} already exists");
            }
            var s = loadsPlf.Value != null ? Cases(loadsPlf.Value, 1.0, "loads_plf") : null;
            var e = endLoadsPlf.Value != null ? Cases(endLoadsPlf.Value, 1.0, "end_loads_plf") : s;
            double? ecc = eccentricityIn.Value != null ? Finite(eccentricityIn.Value, "eccentricity_in") : (double?)null;
            if (startFt.Value != null || startIn.Value != null || endFt.Value != null || endIn.Value != null)
                WriteLineExtent(p, x0, x1);
            if (ecc != null)
                foreach (var end in new[] { "StartLoad", "EndLoad" }) S($"{p}.{end}.Eccentricity", ecc.Value);
            if (s != null)
            {
                var rep = T(replaceLoads.Or(false));
                WriteCases(p + ".StartLoad", s, rep);
                WriteCases(p + ".EndLoad", e!, rep);
            }
            if (lab != null) S(p + ".ID", Str(lab));
        });

        /// <summary>Remove a line load.</summary>
        public void RemoveLineLoad(PyArg index) => Tx(() => { Doc.Remove(Item("StructuralModel.DistributedLoads", index.Value)); });

        object? PointX(object? x)
        {
            if (!(0 <= D(x) && D(x) <= LengthIn)) throw new EbfError($"location {Str(x)} in is outside the {Str(LengthIn)} in member");
            return x;
        }

        /// <summary>Add a concentrated (point) load. Returns the load index.</summary>
        public int AddPointLoad(PyArg loadsKips, PyArg xFt = default, PyArg xIn = default, PyArg eccentricityIn = default,
                                PyArg fromEnd = default, PyArg label = default) => Tx(() =>
        {
            var x = PointX(Length(xFt.Value, xIn.Value, "x", required: true));
            var vals = Cases(loadsKips.Value, 1000.0, "loads_kips");
            var ecc = Finite(eccentricityIn.Or(0.0), "eccentricity_in");
            var i = Doc.Add("StructuralModel.ConcentratedLoads", typeName: "ConcentratedLoad");
            var p = $"StructuralModel.ConcentratedLoads[{i}]";
            S(p + ".Datum", T(fromEnd.Or(false)) ? 1L : 0L);
            S(p + ".Location", x);
            S(p + ".Eccentricity", ecc);
            S(p + ".Orientation", 0L);
            S(p + ".Label", Str(label.Or("")));
            WriteCases(p, vals, true);
            return i;
        });

        void EditPoint(string lst, object? index, object? values, double scale, string name, object? x, object? fromEnd,
                       object? eccentricityIn, object? label, object? replace)
        {
            var p = Item(lst, index);
            var c = P(G(p));
            var fe = fromEnd == null ? Eq(c.Get("Datum", 0L), 1L) : T(fromEnd);
            if (x == null && fromEnd != null && fe != Eq(c.Get("Datum", 0L), 1L))
                x = LengthIn - D(c["Location"]);       // same point, other datum
            if (x != null) PointX(x);
            var vals = values != null ? Cases(values, scale, name) : null;
            double? ecc = eccentricityIn != null ? Finite(eccentricityIn, "eccentricity_in") : (double?)null;
            if (x != null)
            {
                S(p + ".Datum", fe ? 1L : 0L);
                S(p + ".Location", x);
            }
            if (ecc != null) S(p + ".Eccentricity", ecc.Value);
            if (label != null) S(p + ".Label", Str(label));
            if (vals != null) WriteCases(p, vals, T(replace));
        }

        /// <summary>Change a point load (only what is given changes).</summary>
        public void EditPointLoad(PyArg index, PyArg loadsKips = default, PyArg xFt = default, PyArg xIn = default,
                                  PyArg fromEnd = default, PyArg eccentricityIn = default, PyArg label = default,
                                  PyArg replaceLoads = default) => Tx(() =>
        {
            EditPoint("StructuralModel.ConcentratedLoads", index.Value, loadsKips.Value, 1000.0, "loads_kips",
                      Length(xFt.Value, xIn.Value, "x"), fromEnd.Value, eccentricityIn.Value, label.Value, replaceLoads.Or(false));
        });

        /// <summary>Remove a point load.</summary>
        public void RemovePointLoad(PyArg index) => Tx(() => { Doc.Remove(Item("StructuralModel.ConcentratedLoads", index.Value)); });

        /// <summary>Add an applied (vertical-plane) moment; positive values as Eriksson (stored in lb-in). Returns the index.</summary>
        public int AddPointMoment(PyArg momentsKipFt, PyArg xFt = default, PyArg xIn = default, PyArg fromEnd = default) => Tx(() =>
        {
            var x = PointX(Length(xFt.Value, xIn.Value, "x", required: true));
            var vals = Cases(momentsKipFt.Value, 12000.0, "moments_kip_ft");
            var i = Doc.Add("StructuralModel.PointMoments", typeName: "ConcentratedLoad");
            var p = $"StructuralModel.PointMoments[{i}]";
            S(p + ".Datum", T(fromEnd.Or(false)) ? 1L : 0L);
            S(p + ".Location", x);
            S(p + ".Eccentricity", 0.0);
            S(p + ".Orientation", 0L);
            WriteCases(p, vals, true);
            return i;
        });

        /// <summary>Change an applied moment (only what is given changes).</summary>
        public void EditPointMoment(PyArg index, PyArg momentsKipFt = default, PyArg xFt = default, PyArg xIn = default,
                                    PyArg fromEnd = default, PyArg replaceLoads = default) => Tx(() =>
        {
            EditPoint("StructuralModel.PointMoments", index.Value, momentsKipFt.Value, 12000.0, "moments_kip_ft",
                      Length(xFt.Value, xIn.Value, "x"), fromEnd.Value, null, null, replaceLoads.Or(false));
        });

        /// <summary>Remove an applied moment.</summary>
        public void RemovePointMoment(PyArg index) => Tx(() => { Doc.Remove(Item("StructuralModel.PointMoments", index.Value)); });

        /// <summary>Global load options (only the ones given change).</summary>
        public void SetLoadOptions(PyArg roofAsLive = default, PyArg patternLive = default, PyArg selfWeightMultiplier = default,
                                   PyArg autoAddToppingWeight = default, PyArg containsTorsion = default,
                                   PyArg includeLateral = default) => Tx(() =>
        {
            const string sm = "StructuralModel.";
            foreach (var (v, f) in new[] { (roofAsLive.Value, "TreatRoofLoadsAsLiveLoads"), (patternLive.Value, "PatternLiveLoads"),
                                           (autoAddToppingWeight.Value, "AutoAddToppingWeight"), (containsTorsion.Value, "ContainsTorsion"),
                                           (includeLateral.Value, "IncludeLateralLoads") })
                if (v != null) S(sm + f, T(v));
            if (selfWeightMultiplier.Value != null)
                S(sm + "SelfWeightMultiplier", Range(selfWeightMultiplier.Value, "self_weight_multiplier", 0.0, 2.0));
        });

        // ================================================================ supports and handling

        static List<string>? Ends(object? end, string a, string b)
        {
            var s = end as string;
            if (s == "start") return new List<string> { a };
            if (s == "end") return new List<string> { b };
            if (s == "both") return new List<string> { a, b };
            return null;
        }

        /// <summary>Bearing location and size. offset is from the member end the bearing belongs to.</summary>
        public void SetBearing(PyArg end = default, PyArg offsetIn = default, PyArg offsetFt = default, PyArg lengthIn = default,
                               PyArg widthIn = default, PyArg support = default) => Tx(() =>
        {
            var ends = Ends(end.Or("both"), "StartBearing", "EndBearing");
            if (ends == null) throw new EbfError("end must be 'start', 'end' or 'both'");
            var off = Length(offsetFt.Value, offsetIn.Value, "offset");
            double? ln = lengthIn.Value != null ? Range(lengthIn.Value, "length_in", 0.5, 48L) : (double?)null;
            double? wd = widthIn.Value != null ? Range(widthIn.Value, "width_in", 0.5, 200L) : (double?)null;
            long? st = null;
            if (support.Value != null)
            {
                if (!LowerGet(SupportTypes, support.Value, out var sv)) throw new EbfError($"support must be one of {ListRepr(SupportTypes.Keys)}");
                st = sv;
            }
            foreach (var b in ends)
            {
                var p = "StructuralModel.Bearing." + b;
                var o = off ?? G(p + ".Location.Location");
                var bl = ln.HasValue ? ln.Value : G(p + ".Length");
                if (!(0 <= D(o) && D(o) < LengthIn / 2) || D(o) + D(bl) / 2 > LengthIn / 2)
                    throw new EbfError($"bearing at {Str(o)} in ({Str(bl)} in long) must lie within half the {Str(LengthIn)} in member");
            }
            foreach (var b in ends)
            {
                var p = "StructuralModel.Bearing." + b;
                if (off != null)
                {
                    S(p + ".Location.Datum", b == "StartBearing" ? 0L : 1L);
                    S(p + ".Location.Location", off);
                }
                if (ln != null) S(p + ".Length", ln.Value);
                if (wd != null) S(p + ".Width", wd.Value);
                if (st != null) S(p + ".SupportType", st.Value);
            }
        });

        /// <summary>Stripping / transportation / erection stage: lift points measured from each end.</summary>
        public void SetHandling(PyArg stage, PyArg include = default, PyArg leftFt = default, PyArg leftIn = default,
                                PyArg rightFt = default, PyArg rightIn = default, PyArg multiplier = default,
                                PyArg pickPoints = default) => Tx(() =>
        {
            if (!LowerGet(HandlingStages, stage.Value, out var key)) throw new EbfError($"stage must be one of {ListRepr(HandlingStages.Keys)}");
            var p = "StructuralModel.SHOptions." + key;
            var left = Length(leftFt.Value, leftIn.Value, "left");
            var right = Length(rightFt.Value, rightIn.Value, "right", @default: left);
            var L = LengthIn;
            foreach (var v in new[] { left, right })
                if (v != null && !(0 <= D(v) && D(v) < L / 2)) throw new EbfError($"lift point {Str(v)} in must be within half the member length");
            double? mult = multiplier.Value != null ? Range(multiplier.Value, "multiplier", 0.5, 3.0) : (double?)null;
            var pp = pickPoints.Value;
            long? ppEnum = null;
            if (pp != null)
            {
                if (pp is bool || !(PyV.IsNum(pp) && PickPoints.Any(x => Eq(x.n, pp)))) throw new EbfError("pick_points must be 2, 3 or 4");
                ppEnum = PickPoints.First(x => Eq(x.n, pp)).en;
            }
            foreach (var (v, f) in new[] { (left, "LeftLiftLocation"), (right, "RightLiftLocation") })
                if (v != null) S($"{p}.{f}", v);
            if (include.Value != null) S(p + ".IncludeStage", T(include.Value));
            if (mult != null) S(p + ".LoadMultiplier", mult.Value);
            if (ppEnum != null) S(p + ".PickPoints", ppEnum.Value);
        });

        // ================================================================ dap and ledge

        /// <summary>(precast height, flange thickness removed when the deck is held back).</summary>
        (double H, double tf) DapDepthParts()
        {
            var H = D(SectionHeightIn());
            var tf = SectionClass == "TBeamSection" ? D(Sec("FlangeThickness", 0.0)) : 0.0;
            return (H, tf);
        }

        /// <summary>Dap one or both ends (Eriksson's dap Height is the RECESS height). Returns {recess_height_in, nib_height_in}.</summary>
        public PyDict SetDap(PyArg end, PyArg lengthIn, PyArg recessHeightIn = default, PyArg nibHeightIn = default,
                             PyArg deckHeldBack = default, PyArg loadEccentricityIn = default, PyArg nuVu = default,
                             PyArg ashCoverIn = default, PyArg assumedBarDiameterIn = default, PyArg thinWebbed = default) => Tx(() =>
        {
            var ends = Ends(end.Value, "StartDap", "EndDap");
            if (ends == null) throw new EbfError("end must be 'start', 'end' or 'both'");
            if ((recessHeightIn.Value == null) == (nibHeightIn.Value == null))
                throw new EbfError("give recess_height_in (Eriksson's dap height, from the bottom) or nib_height_in, not both");
            var dhb = deckHeldBack.Or(false);
            if (!(dhb is bool held)) throw new EbfError("deck_held_back must be true/false");
            var (H, tf) = DapDepthParts();
            var top = H - (held ? tf : 0.0);      // top of the nib
            var ln = Range(lengthIn.Value, "length_in", 1.0, LengthIn / 4);
            double h;
            if (recessHeightIn.Value != null) h = Positive(recessHeightIn.Value, "recess_height_in");
            else
            {
                var nib = Positive(nibHeightIn.Value, "nib_height_in");
                h = top - nib;
            }
            if (!(0 < h && h < H - tf))                          // the recess stays in the web, below any flange
                throw new EbfError($"recess height {Py.F(h, "g")} in must be between 0 and {Py.F(H - tf, "g")} in (section height {Py.F(H, "g")} in"
                                   + (tf != 0 ? $" less the {Py.F(tf, "g")} in flange" : "")
                                   + $"); the nib would be {Py.F(top - h, "g")} in deep");
            const string d = "StructuralModel.Dap.";
            var extra = new List<(string, object)>();
            if (loadEccentricityIn.Value != null) extra.Add(("LoadEccentricity", Finite(loadEccentricityIn.Value, "load_eccentricity_in")));
            if (nuVu.Value != null) extra.Add(("NuVu", Range(nuVu.Value, "nu_vu", 0.0, 1.0)));
            if (ashCoverIn.Value != null) extra.Add(("AshCover", Positive(ashCoverIn.Value, "ash_cover_in", true)));
            if (assumedBarDiameterIn.Value != null)
                extra.Add(("AssumedBarDiameter", Range(assumedBarDiameterIn.Value, "assumed_bar_diameter_in", 0.0, 2.0)));
            if (thinWebbed.Value != null)
            {
                if (!(thinWebbed.Value is bool tw)) throw new EbfError("thin_webbed must be true/false");
                extra.Add(("ThinWebbedMember", tw));
            }
            foreach (var e in ends)
            {
                S(d + e + ".DapEnd", true);
                S(d + e + ".Length", ln);
                S(d + e + ".Height", h);
                S(d + e + ".DeckHeldback", held);
            }
            S(d + "Dapped", true);
            foreach (var (k, v) in extra) S(d + k, v);
            return PyDict.Of("recess_height_in", h, "nib_height_in", top - h);
        });

        /// <summary>Remove the dap at one or both ends.</summary>
        public void RemoveDap(PyArg end = default) => Tx(() =>
        {
            var ends = Ends(end.Or("both"), "StartDap", "EndDap");
            if (ends == null) throw new EbfError("end must be 'start', 'end' or 'both'");
            const string d = "StructuralModel.Dap.";
            foreach (var e in ends)
            {
                S(d + e + ".DapEnd", false);
                S(d + e + ".Length", 0.0);
                S(d + e + ".Height", 0.0);
                S(d + e + ".DeckHeldback", false);
            }
            S(d + "Dapped", T(G(d + "StartDap.DapEnd")) || T(G(d + "EndDap.DapEnd")));
        });

        /// <summary>Ledge design options (inverted tees, L beams, spandrels). Only the options given change.</summary>
        public void SetLedgeOptions(PyArg options) => Tx(() =>
        {
            var opts = options.Value;
            if (!(opts is PyDict od)) throw new PyAttributeError($"'{PyV.TypeName(opts)}' object has no attribute 'items'");
            var vals = new List<(string, object)>();
            foreach (var kv in od)
            {
                var k = kv.Key;
                object? v = kv.Value;
                if (!LedgeFields.TryGet(k, out var fld)) throw new EbfError($"unknown ledge option {PyV.ReprStr(k)}; valid: {ListRepr(LedgeFields.Keys)}");
                var f = "StructuralModel.Ledge." + fld;
                if (G(f) is bool)
                {
                    if (!(v is bool bv)) throw new EbfError($"{k} must be true/false");
                    vals.Add((f, bv));
                }
                else
                {
                    var x = Positive(v, k, allowZero: true);
                    vals.Add((f, k.EndsWith("_kips", StringComparison.Ordinal) ? x * 1000.0 : x));
                }
            }
            foreach (var (f, v) in vals) S(f, v);
        });
    }
}
