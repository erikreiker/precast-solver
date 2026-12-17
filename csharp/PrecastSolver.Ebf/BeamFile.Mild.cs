// beam.py: mild steel - rebar groups, welded wire mesh and stirrup zones.
using System;
using System.Collections.Generic;
using System.Linq;
using static PrecastSolver.Ebf.Beam;

namespace PrecastSolver.Ebf
{
    public sealed partial class BeamFile
    {
        void UpdateContainsMild()
        {
            var has = Doc.ListLen("Reinforcement.Rebar") > 0 || Doc.ListLen("Reinforcement.Mesh") > 0;
            S("Reinforcement.ContainsMild", has);
        }

        PyDict RebarValues(object? size, object? bottomIn, object? leftIn, object? rows, object? columns, object? topIn,
                           object? rightIn, object? bottomFrom, object? topFrom, object? s, object? e,
                           object? startAnchor, object? endAnchor)
        {
            var (_, (en, dia, area)) = Bar(size);
            long nrows = Count(rows, "rows"), ncols = Count(columns, "columns");
            double H = D(SectionHeightIn()), W = D(SectionWidthIn()), L = LengthIn;
            if (!PyV.In(bottomFrom, "bottom", "top") || !PyV.In(topFrom, "bottom", "top"))
                throw new EbfError("bottom_from / top_from must be 'bottom' or 'top'");
            var yb = Positive(bottomIn, "bottom_in", true);
            var left = Positive(leftIn, "left_in", true);
            var ybAbs = Eq(bottomFrom, "bottom") ? yb : H - yb;
            if (nrows == 1 && topIn == null)       // one row: top row = bottom row, same datum (moves together)
            {
                topIn = yb;
                topFrom = bottomFrom;
            }
            if (topIn == null) throw new EbfError("top_in is required when rows > 1");
            var top = Positive(topIn, "top_in", true);
            var ytAbs = Eq(topFrom, "bottom") ? top : H - top;
            if (ncols == 1 && rightIn == null) rightIn = W - left;
            if (rightIn == null) throw new EbfError("right_in is required when columns > 1");
            var right = Positive(rightIn, "right_in", true);
            foreach (var y in new[] { ybAbs, ytAbs })
                if (!(0 < y && y < H)) throw new EbfError($"bar height {Str(y)} in is outside the {Str(H)} in section");
            if (nrows > 1 && ytAbs <= ybAbs)
                throw new EbfError($"top row ({Str(ytAbs)} in) must be above the bottom row ({Str(ybAbs)} in)");
            if (!(left <= W) || !(right <= W) || (ncols > 1 && W - right <= left))
                throw new EbfError($"bar columns {Str(left)} in from the left .. {Str(right)} in from the right do not fit "
                                   + $"the {Str(W)} in width");
            if (D(s) < 0 || D(e) < 0 || D(s) + D(e) >= L)
                throw new EbfError($"bar from {Str(s)} in (start) to {Str(e)} in (from the end) does not fit the {Str(L)} in member");
            var anchors = new List<long>();
            foreach (var a in new[] { startAnchor, endAnchor })
            {
                if (!LowerGet(Anchorages, a, out var av)) throw new EbfError($"anchorage {Repr(a)} not one of {ListRepr(Anchorages.Keys)}");
                anchors.Add(av);
            }
            return PyDict.Of("Size", en, "Diameter", dia, "Area", area, "RowQuantity", nrows, "ColumnQuantity", ncols,
                "BottomRowLocation.Datum", Eq(bottomFrom, "bottom") ? 1L : 0L, "BottomRowLocation.Location", yb,
                "TopRowLocation.Datum", Eq(topFrom, "bottom") ? 1L : 0L, "TopRowLocation.Location", top,
                "LeftColumnLocation.Datum", 0L, "LeftColumnLocation.Location", left,
                "RightColumnLocation.Datum", 1L, "RightColumnLocation.Location", right,
                "StartPosition.Datum", 0L, "StartPosition.Location", s, "EndPosition.Datum", 1L, "EndPosition.Location", e,
                "StartCondition", anchors[0], "EndCondition", anchors[1]);
        }

        void WriteChecked(string p, PyDict vals, string kind, int i)
        {
            foreach (var kv in vals) S($"{p}.{kv.Key}", kv.Value);
            UpdateContainsMild();
            // a bar or mesh wire in the composite topping is allowed (Eriksson analyses it from the in-place stage on,
            // dt_solver README item 30); check() still reports it
            var bad = OutsideConcrete().Where(m => m.StartsWith($"{kind} {i}:", StringComparison.Ordinal) && !m.Contains("above the precast")).ToList();
            if (bad.Count > 0) throw new EbfError(bad[0]);
        }

        /// <summary>Add a longitudinal rebar group (see the op description). Returns the group index.</summary>
        public int AddRebar(PyArg size, PyArg bottomIn, PyArg leftIn, PyArg rows = default, PyArg columns = default,
                            PyArg topIn = default, PyArg rightIn = default, PyArg bottomFrom = default, PyArg topFrom = default,
                            PyArg startFt = default, PyArg startIn = default, PyArg endFt = default, PyArg endIn = default,
                            PyArg startAnchor = default, PyArg endAnchor = default) => Tx(() =>
        {
            var vals = RebarValues(size.Value, bottomIn.Value, leftIn.Value, rows.Or(1L), columns.Or(1L), topIn.Value, rightIn.Value,
                                   bottomFrom.Or("bottom"), topFrom.Or("top"),
                                   Length(startFt.Value, startIn.Value, "start", @default: 2.0),
                                   Length(endFt.Value, endIn.Value, "end", @default: 2.0),
                                   startAnchor.Or("straight"), endAnchor.Or("straight"));
            var i = Doc.Add("Reinforcement.Rebar", typeName: "Rebar");
            WriteChecked($"Reinforcement.Rebar[{i}]", vals, "rebar", i);
            return i;
        });

        /// <summary>Change a rebar group (only what is given changes; the others keep their current values, positions
        /// re-expressed with the default datums).</summary>
        public void EditRebar(PyArg index, PyArg size = default, PyArg bottomIn = default, PyArg leftIn = default,
                              PyArg rows = default, PyArg columns = default, PyArg topIn = default, PyArg rightIn = default,
                              PyArg bottomFrom = default, PyArg topFrom = default, PyArg startFt = default, PyArg startIn = default,
                              PyArg endFt = default, PyArg endIn = default, PyArg startAnchor = default, PyArg endAnchor = default) => Tx(() =>
        {
            var p = Item("Reinforcement.Rebar", index.Value);
            var i = ItemIndex(p);
            var r = P(G(p));
            double W = D(SectionWidthIn()), L = LengthIn;
            var curBottomFrom = Eq(P(r["BottomRowLocation"]).Get("Datum", 1L), 1L) ? "bottom" : "top";
            var curTopFrom = Eq(P(r["TopRowLocation"]).Get("Datum", 1L), 1L) ? "bottom" : "top";
            PyDict lc = P(r["LeftColumnLocation"]), rc = P(r["RightColumnLocation"]);
            var curLeft = Eq(lc.Get("Datum", 0L), 0L) ? lc["Location"] : W - D(lc["Location"]);
            var curRight = Eq(rc.Get("Datum", 1L), 1L) ? rc["Location"] : W - D(rc["Location"]);
            PyDict sp = P(r["StartPosition"]), ep = P(r["EndPosition"]);
            var curS = Eq(sp.Get("Datum", 0L), 0L) ? sp["Location"] : L - D(sp["Location"]);
            var curE = Eq(ep.Get("Datum", 1L), 1L) ? ep["Location"] : L - D(ep["Location"]);
            var nrows = rows.Value != null ? rows.Value : r["RowQuantity"];
            var ncols = columns.Value != null ? columns.Value : r["ColumnQuantity"];
            var keepTop = topIn.Value == null && !(Eq(nrows, 1L) && (bottomIn.Value != null || bottomFrom.Value != null));
            var keepRight = rightIn.Value == null && !(Eq(ncols, 1L) && leftIn.Value != null);
            var vals = RebarValues(
                size.Value != null ? size.Value : BarOfEnumGet(r["Size"], "#4"),
                bottomIn.Value != null ? bottomIn.Value : P(r["BottomRowLocation"])["Location"],
                leftIn.Value != null ? leftIn.Value : curLeft, nrows, ncols,
                topIn.Value != null ? topIn.Value : (keepTop ? P(r["TopRowLocation"])["Location"] : null),
                rightIn.Value != null ? rightIn.Value : (keepRight ? curRight : null),
                T(bottomFrom.Value) ? bottomFrom.Value : curBottomFrom,
                T(topFrom.Value) ? topFrom.Value : (keepTop || topIn.Value != null ? curTopFrom : "top"),
                Length(startFt.Value, startIn.Value, "start", @default: curS), Length(endFt.Value, endIn.Value, "end", @default: curE),
                T(startAnchor.Value) ? startAnchor.Value : Inverse(Anchorages, r.Get("StartCondition", 0L), "straight"),
                T(endAnchor.Value) ? endAnchor.Value : Inverse(Anchorages, r.Get("EndCondition", 0L), "straight"));
            WriteChecked(p, vals, "rebar", i);
        });

        /// <summary>Remove a rebar group.</summary>
        public void RemoveRebar(PyArg index) => Tx(() =>
        {
            Doc.Remove(Item("Reinforcement.Rebar", index.Value));
            UpdateContainsMild();
        });

        PyDict MeshValues(object? orientation, object? elevationIn, object? spacingIn, object? wire, object? crossWire,
                          object? crossSpacingIn, object? startInSectionIn, object? endInSectionIn, object? s, object? e,
                          object? useForFlexure, object? useForAv)
        {
            var os = PyV.Str(orientation).ToLowerInvariant();
            long o = os == "horizontal" ? 1 : os == "vertical" ? 0 : -1;
            if (o < 0) throw new EbfError("orientation must be 'horizontal' or 'vertical'");
            var (a, d, bt) = Wire(wire);
            var (ca, cd, cbt) = Wire(T(crossWire) ? crossWire : wire);
            var sp = Positive(spacingIn, "spacing_in");
            var csp = Positive(crossSpacingIn != null ? crossSpacingIn : sp, "cross_spacing_in");
            var el = Finite(elevationIn, "elevation_in");
            var lim = o == 1 ? SectionHeightIn() : SectionWidthIn();
            if (Tn(lim) && !(0 < el && el < lim!.Value)) throw new EbfError($"elevation {Str(el)} in outside the section");
            var a0 = Positive(startInSectionIn, "start_in_section_in", true);
            var a1 = Positive(endInSectionIn, "end_in_section_in", true);
            var across = o == 1 ? SectionWidthIn() : SectionHeightIn();
            if (Tn(across) && a0 + a1 >= across!.Value)
                throw new EbfError($"mesh extents {Str(a0)} + {Str(a1)} in leave no room across the {Str(across.Value)} in section");
            if (D(s) < 0 || D(e) < 0 || D(s) + D(e) >= LengthIn) throw new EbfError("mesh start / end do not fit the member");
            return PyDict.Of("Orientation", o, "Elevation", el, "BarType", bt,
                "LineWire.Area", a, "LineWire.Diameter", d, "LineWire.BarType", bt, "LineWire.Spacing", sp,
                "CrossWire.Area", ca, "CrossWire.Diameter", cd, "CrossWire.BarType", cbt, "CrossWire.Spacing", csp,
                "StartPositionInCrossSection", a0, "EndPositionInCrossSection", a1,
                "StartPositionDownLength", s, "EndPositionDownLength", e,
                "UseLineWiresPhiMn", T(useForFlexure), "UseForAv", T(useForAv));
        }

        /// <summary>Add welded wire mesh (see the op description). Returns the mesh index.</summary>
        public int AddMesh(PyArg orientation, PyArg elevationIn, PyArg spacingIn, PyArg wire = default, PyArg crossWire = default,
                           PyArg crossSpacingIn = default, PyArg startInSectionIn = default, PyArg endInSectionIn = default,
                           PyArg startFt = default, PyArg startIn = default, PyArg endFt = default, PyArg endIn = default,
                           PyArg useForFlexure = default, PyArg useForAv = default) => Tx(() =>
        {
            var vals = MeshValues(orientation.Value, elevationIn.Value, spacingIn.Value, wire.Or("D4"), crossWire.Value,
                                  crossSpacingIn.Value, startInSectionIn.Or(0.0), endInSectionIn.Or(0.0),
                                  Length(startFt.Value, startIn.Value, "start", @default: 0.0),
                                  Length(endFt.Value, endIn.Value, "end", @default: 0.0), useForFlexure.Or(true), useForAv.Or(false));
            var i = Doc.Add("Reinforcement.Mesh", typeName: "Mesh");
            WriteChecked($"Reinforcement.Mesh[{i}]", vals, "mesh", i);
            return i;
        });

        static string WireName(PyDict w) =>
            (Eq(w.Get("BarType", 0L), 1L) ? "D" : "W") + Py.F(Py.Round(D(w["Area"]) * 100, 2), "g");

        /// <summary>Change a mesh (only what is given changes).</summary>
        public void EditMesh(PyArg index, PyArg orientation = default, PyArg elevationIn = default, PyArg spacingIn = default,
                             PyArg wire = default, PyArg crossWire = default, PyArg crossSpacingIn = default,
                             PyArg startInSectionIn = default, PyArg endInSectionIn = default, PyArg startFt = default,
                             PyArg startIn = default, PyArg endFt = default, PyArg endIn = default, PyArg useForFlexure = default,
                             PyArg useForAv = default) => Tx(() =>
        {
            var p = Item("Reinforcement.Mesh", index.Value);
            var i = ItemIndex(p);
            var m = P(G(p));
            var vals = MeshValues(
                T(orientation.Value) ? orientation.Value : (Eq(m["Orientation"], 1L) ? "horizontal" : "vertical"),
                elevationIn.Value != null ? elevationIn.Value : m["Elevation"],
                spacingIn.Value != null ? spacingIn.Value : P(m["LineWire"])["Spacing"],
                T(wire.Value) ? wire.Value : WireName(P(m["LineWire"])),
                T(crossWire.Value) ? crossWire.Value : (T(wire.Value) ? wire.Value : WireName(P(m["CrossWire"]))),
                crossSpacingIn.Value != null ? crossSpacingIn.Value : P(m["CrossWire"])["Spacing"],
                startInSectionIn.Value != null ? startInSectionIn.Value : m["StartPositionInCrossSection"],
                endInSectionIn.Value != null ? endInSectionIn.Value : m["EndPositionInCrossSection"],
                Length(startFt.Value, startIn.Value, "start", @default: m["StartPositionDownLength"]),
                Length(endFt.Value, endIn.Value, "end", @default: m["EndPositionDownLength"]),
                useForFlexure.Value == null ? m.Get("UseLineWiresPhiMn", true) : useForFlexure.Value,
                useForAv.Value == null ? m.Get("UseForAv", false) : useForAv.Value);
            WriteChecked(p, vals, "mesh", i);
        });

        /// <summary>Remove a mesh.</summary>
        public void RemoveMesh(PyArg index) => Tx(() =>
        {
            Doc.Remove(Item("Reinforcement.Mesh", index.Value));
            UpdateContainsMild();
        });

        // ---- stirrups

        PyDict StirrupValues(object? size, object? spacingIn, object? legs, object? start, object? zl, object? quantity,
                             object? symmetric, object? shape, object? fromEnd, object? useForShear, object? useForTorsion)
        {
            var (_, (en, dia, area)) = Bar(size);
            var nlegs = Count(legs, "legs");
            var sp = Range(spacingIn, "spacing_in", 1.0, 48.0);
            if (zl == null && quantity == null) throw new EbfError("give length_ft / length_in or quantity");
            if (zl != null && quantity != null) throw new EbfError("give a zone length or quantity, not both");
            // Eriksson: Quantity = ZoneLength / Spacing + 1; whole stirrups only, the zone ends on the last one
            long q = zl == null ? Count(quantity, "quantity") : (long)Math.Floor(Positive(zl, "length", true) / sp + 1e-9) + 1;
            var zone = (q - 1) * sp;
            if (!LowerGet(StirrupShapes, shape, out var shapeEnum)) throw new EbfError($"shape must be one of {ListRepr(StirrupShapes.Keys)}");
            var st = Positive(start, "start", true);
            var L = LengthIn;
            var fe = T(fromEnd);
            if (st + zone > L + 1e-6)
                throw new EbfError($"zone {Str(st)}..{Str(st + zone)} in from the {(fe ? "end" : "start")} does not fit "
                                   + $"the {Str(L)} in member");
            if (T(symmetric) && st + zone > L / 2 + 1e-6)
                throw new EbfError($"symmetric zone {Str(st)}..{Str(st + zone)} in from the {(fe ? "end" : "start")} "
                                   + $"must end by midspan ({Str(L / 2)} in)");
            return PyDict.Of("BarSize", en, "_barArea", area, "Area", Py.Round(area * nlegs, 6), "Legs", nlegs, "Spacing", sp,
                "ZoneLength", zone, "Quantity", q,
                "StartLocation.Datum", fe ? 1L : 0L, "StartLocation.Location", st,
                "Symmetric", T(symmetric), "Shape", shapeEnum,
                "UseForShear", T(useForShear), "UseForInnerTorsion", T(useForTorsion),
                "UseForOuterTorsion", T(useForTorsion));
        }

        /// <summary>Add a stirrup (transverse reinforcement) zone and switch Eriksson to 'Av provided'. Returns the zone index.</summary>
        public int AddStirrupZone(PyArg size, PyArg spacingIn, PyArg legs = default, PyArg startFt = default,
                                  PyArg startIn = default, PyArg lengthFt = default, PyArg lengthIn = default,
                                  PyArg quantity = default, PyArg symmetric = default, PyArg shape = default,
                                  PyArg fromEnd = default, PyArg useForShear = default, PyArg useForTorsion = default) => Tx(() =>
        {
            var vals = StirrupValues(size.Value, spacingIn.Value, legs.Or(2L), Length(startFt.Value, startIn.Value, "start", @default: 2.0),
                                     Length(lengthFt.Value, lengthIn.Value, "length"), quantity.Value, symmetric.Or(true),
                                     shape.Or("vertical"), fromEnd.Or(false), useForShear.Or(true), useForTorsion.Or(false));
            var i = Doc.Add(Transverse, typeName: "TransverseReinforcementEntity");
            var p = $"{Transverse}[{i}]";
            foreach (var kv in vals)
                if (Doc.Exists($"{p}.{kv.Key}")) S($"{p}.{kv.Key}", kv.Value);
            S("Reinforcement.TransverseReinforcement.TransverseMode", 1L);
            return i;
        });

        /// <summary>Change a stirrup zone (only what is given changes; give length or quantity).</summary>
        public void EditStirrupZone(PyArg index, PyArg size = default, PyArg spacingIn = default, PyArg legs = default,
                                    PyArg startFt = default, PyArg startIn = default, PyArg lengthFt = default,
                                    PyArg lengthIn = default, PyArg quantity = default, PyArg symmetric = default, PyArg shape = default,
                                    PyArg fromEnd = default, PyArg useForShear = default, PyArg useForTorsion = default) => Tx(() =>
        {
            var p = Item(Transverse, index.Value);
            var t = P(G(p));
            var zl = Length(lengthFt.Value, lengthIn.Value, "length");
            var qty = quantity.Value;
            if (zl == null && qty == null)
            {
                if (spacingIn.Value != null) zl = t["ZoneLength"];     // keep the zone length, re-fit the stirrups
                else qty = t["Quantity"];
            }
            var vals = StirrupValues(
                T(size.Value) ? size.Value : BarOfEnumGet(t["BarSize"], "#3"), spacingIn.Value != null ? spacingIn.Value : t["Spacing"],
                legs.Value != null ? legs.Value : t["Legs"],
                Length(startFt.Value, startIn.Value, "start", @default: P(t["StartLocation"])["Location"]), zl, qty,
                symmetric.Value == null ? t["Symmetric"] : symmetric.Value,
                T(shape.Value) ? shape.Value : Inverse(StirrupShapes, t["Shape"], "vertical"),
                fromEnd.Value == null ? Eq(P(t["StartLocation"]).Get("Datum", 0L), 1L) : fromEnd.Value,
                useForShear.Value == null ? t.Get("UseForShear", true) : useForShear.Value,
                useForTorsion.Value == null ? t.Get("UseForInnerTorsion", false) : useForTorsion.Value);
            foreach (var kv in vals)
                if (Doc.Exists($"{p}.{kv.Key}")) S($"{p}.{kv.Key}", kv.Value);
        });

        /// <summary>Remove a stirrup zone.</summary>
        public void RemoveStirrupZone(PyArg index) => Tx(() => { Doc.Remove(Item(Transverse, index.Value)); });

        /// <summary>Eriksson's transverse design mode: 'provided' (check the stirrup zones) or 'required' (report Av required).</summary>
        public void SetStirrupMode(PyArg mode) => Tx(() =>
        {
            var ms = PyV.Str(mode.Value).ToLowerInvariant();
            long m = ms == "provided" ? 1 : ms == "required" ? 0 : -1;
            if (m < 0) throw new EbfError("mode must be 'provided' or 'required'");
            S("Reinforcement.TransverseReinforcement.TransverseMode", m);
        });
    }
}
