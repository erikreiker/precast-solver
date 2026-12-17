// beam.py: batch (apply), the steel geometry check, summary() and check().
using System;
using System.Collections.Generic;
using System.Linq;
using static PrecastSolver.Ebf.Beam;
using Geometry = PrecastSolver.Geometry;
using Shape = PrecastSolver.Shape;

namespace PrecastSolver.Ebf
{
    public sealed partial class BeamFile
    {
        // ================================================================ batch / reading

        string Item(string lst, object? index)
        {
            var n = Doc.ListLen(lst);
            if (index is bool || !PyV.IsInt(index) || !(-n <= PyV.L(index) && PyV.L(index) < n))
                throw new EbfError($"{lst}: index {Repr(index)} out of range (list has {n})");
            return $"{lst}[{Py.Mod(PyV.L(index), (long)n)}]";
        }

        static int ItemIndex(string path)
        {
            var parts = EbfDocument.ParsePath(path);
            return Convert.ToInt32(parts[parts.Count - 1], System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>Run a list of operations (dicts with "op"): high-level ones by name, plus the low-level set / add /
        /// remove / clear on paths. Returns one result per op. All or nothing: at the first error the document is
        /// restored and EbfError says which op failed.</summary>
        public List<object?> Apply(object? ops)
        {
            ops = PyV.Norm(ops);
            if (!(ops is List<object?> list)) throw new EbfError("apply expects a list of operations");
            var results = new List<object?>();
            Doc.Transaction(() =>
            {
                for (int n = 0; n < list.Count; n++)
                {
                    var o0 = list[n];
                    if (!(o0 is PyDict od))
                        throw new EbfError($"op #{n}: expected an object with an \"op\" key, got {PyV.TypeName(o0)}");
                    var o = od.Copy();
                    var name = o.Pop("op", null);
                    try
                    {
                        results.Add(ApplyOne(name, o));
                    }
                    catch (EbfError e) { throw new EbfError($"op #{n} ({Str(name)}): {e.Message}"); }
                    catch (PyKeyError e) { throw new EbfError($"op #{n} ({Str(name)}): missing key {e.Message}"); }
                    catch (PyTypeError e) { throw new EbfError($"op #{n} ({Str(name)}): bad parameters: {e.Message}"); }
                    catch (PyAttributeError e) { throw new EbfError($"op #{n} ({Str(name)}): bad parameters: {e.Message}"); }
                    catch (InvalidCastException e) { throw new EbfError($"op #{n} ({Str(name)}): bad parameters: {e.Message}"); }
                    catch (NullReferenceException e) { throw new EbfError($"op #{n} ({Str(name)}): bad parameters: {e.Message}"); }
                }
            });
            return results;
        }

        object? ApplyOne(object? name, PyDict o)
        {
            var d = Doc;
            var nm = name as string;
            if ((nm == "set" || nm == "add" || nm == "remove" || nm == "clear") && !o.Has("path")) throw new EbfError("missing key 'path'");
            if (nm == "set")
            {
                if (!o.Has("value")) throw new EbfError("missing key 'value'");
                d.Set(PathArg(o["path"]), o["value"]);
                return null;
            }
            if (nm == "add")
            {
                var v = o.Get("value");
                var values = T(v) ? v : o.Get("values");
                var idx = o.Get("index");
                if (idx != null && !(idx is bool) && !PyV.IsInt(idx))
                {
                    if (!PyV.IsFloat(idx)) throw new PyTypeError($"'<' not supported between instances of '{PyV.TypeName(idx)}' and 'int'");
                    throw new PyTypeError($"'{PyV.TypeName(idx)}' object cannot be interpreted as an integer");
                }
                if (idx is bool b) idx = b ? 1L : 0L;
                return (long)d.Add(PathArg(o["path"]), values: values, index: idx == null ? (int?)null : (int)PyV.L(idx));
            }
            if (nm == "remove")
            {
                d.Remove(PathArg(o["path"]));
                return null;
            }
            if (nm == "clear")
            {
                d.Clear(PathArg(o["path"]));
                return null;
            }
            var fn = nm != null ? Beam.FindOp(nm) : null;
            if (fn == null) throw new EbfError($"unknown op {Repr(name)} (see `python -m ebf_api schema`)");
            var prms = fn.Params.Select(p => p.Name).ToList();
            if (o.Has("value") && !prms.Contains("value"))
            {
                var v = o.Pop("value");
                o[prms[0]] = v;
            }
            var unknown = o.Keys.Where(k => !prms.Contains(k)).ToList();
            if (unknown.Count > 0) throw new EbfError($"unknown parameter(s) {ListRepr(unknown)}; {nm} takes {ListRepr(prms)}");
            return fn.Call(this, o);
        }

        /// <summary>parse_path takes a string or a list of parts (a JSON array in apply()); anything else fails on .strip().</summary>
        static string PathArg(object? p)
        {
            if (p is string s) return s;
            if (p is List<object?> parts) return EbfDocument.FormatPath(parts.Select(x => x is long l ? (object)(int)l : x!));
            throw new PyAttributeError($"'{PyV.TypeName(p)}' object has no attribute 'strip'");
        }

        // ---- geometry of the steel (dt_solver's layout of Eriksson's inputs)

        /// <summary>(shape, inside(x, y)) from dt_solver, or (null, null) when it cannot lay the section out.</summary>
        (Geometry? geom, Func<double, double, bool>? inside, Shape? shape) Layout()
        {
            Shape shape;
            Geometry geom;
            try
            {
                shape = DtLayout.ShapeFrom(P(G("ConcreteExtents.TypicalSection")));
                geom = DtLayout.Geometry(shape);
            }
            catch (Exception)
            {
                return (null, null, null);
            }
            bool Inside(double x, double y) =>
                geom.Solids.Any(p => DtLayout.InsidePoly(p, x, y)) && !geom.Voids.Any(v => DtLayout.InsidePoly(v, x, y));
            return (geom, Inside, shape);
        }

        List<(double x, double y)>? StrandPositions()
        {
            try
            {
                var (geom, _, shape) = Layout();
                if (geom == null) return null;
                return DtLayout.StrandsFrom(Lst(G("Reinforcement.StrandGroups")), shape!,
                                            DtLayout.DatumShift(P(G("ConcreteExtents.TypicalSection"))));
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>Messages for every strand, rebar and mesh line wire whose centre is outside the concrete (positions as
        /// Eriksson lays them out, via dt_solver's geometry). Empty if it cannot tell.</summary>
        List<string> OutsideConcrete()
        {
            var (geom, inside, shape) = Layout();
            if (geom == null || inside == null) return new List<string>();
            double shift;
            try
            {
                shift = DtLayout.DatumShift(P(G("ConcreteExtents.TypicalSection")));
            }
            catch (Exception)
            {
                return new List<string>();
            }
            var out_ = new List<string>();
            // width datums as Eriksson takes them (dt_solver README item 31: moved right where a stem stands out on
            // the left)
            double H = geom.Ymax, x0 = geom.Xmin + shift, x1 = geom.Xmax + shift;
            Topping? top = null;
            try
            {
                var tpv = G("ConcreteExtents.Topping", null);
                var tpd = T(tpv) ? P(tpv) : new PyDict();
                top = DtLayout.ToppingOf(tpd, shape!, D(G("ConcreteExtents.Length")));
            }
            catch (Exception)
            {
                top = null;
            }
            List<bool>? flags;
            try
            {
                // Eriksson's own rule (dt_solver README item 24): a strand is analysed only if the concrete reaches
                // d / (2 sqrt 2) beyond its centre on all four sides (the topping's concrete too: a strand in the
                // topping counts in place)
                flags = DtLayout.StrandsDropped(Lst(G("Reinforcement.StrandGroups")), shape!, top, shift);
            }
            catch (Exception)
            {
                flags = null;
            }
            var pos = StrandPositions() ?? new List<(double, double)>();
            if (flags == null)
                // the d / (2 sqrt 2) rule could not be evaluated (e.g. a topping it cannot read): fall back to the
                // centre-in-concrete test, so a strand outside the concrete is still reported
                flags = pos.Select(p => !inside(p.Item1, p.Item2)).ToList();
            int sid = 0;
            var counts = StrandCounts();
            for (int gi = 0; gi < counts.Count; gi++)
            {
                var n = (int)counts[gi];
                var bad = new List<object?>();
                for (int k = sid; k < sid + n; k++)
                    if (k < flags.Count && flags[k]) bad.Add((long)(k + 1));
                if (bad.Count > 0)
                {
                    int b0 = (int)(long)bad[0]! - 1;
                    var (x, y) = b0 < pos.Count ? pos[b0] : (double.NaN, double.NaN);
                    out_.Add($"strand group {gi}: strand(s) {Repr(bad)} outside the concrete or within d/(2 sqrt 2) of a "
                             + $"face, which Eriksson leaves out of its analysis (e.g. x={Py.F(x, ".2f")}, y={Py.F(y, ".2f")} in)");
                }
                // kept but above the precast (in the haunch or topping): Eriksson analyses them in place only
                var up = new List<object?>();
                for (int k = sid; k < sid + n; k++)
                    if (k < flags.Count && !flags[k] && k < pos.Count && pos[k].Item2 > H + 1e-9) up.Add((long)(k + 1));
                if (up.Count > 0)
                {
                    var (x, y) = pos[(int)(long)up[0]! - 1];
                    out_.Add($"strand group {gi}: strand(s) {Repr(up)} above the precast, in the topping, which Eriksson "
                             + $"analyses in place only, not at release (e.g. x={Py.F(x, ".2f")}, y={Py.F(y, ".2f")} in)");
                }
                sid += n;
            }
            // bars and mesh wires in a composite topping (or haunch) count from the in-place stage on, as Eriksson
            // keeps them (dt_solver README item 30): reported, not as outside the concrete
            List<List<(double, double)>> tops;
            try
            {
                tops = top != null && top.Present ? geom.ToppingPolys(top) : new List<List<(double, double)>>();
            }
            catch (Exception)
            {
                tops = new List<List<(double, double)>>();
            }
            bool InTop(double x, double y) => !inside(x, y) && tops.Any(p => DtLayout.InsidePoly(p, x, y));
            var rebar = Lst(G("Reinforcement.Rebar"));
            for (int i = 0; i < rebar.Count; i++)
            {
                var g = P(rebar[i]);
                long rows = PyV.L(g.Get("RowQuantity", 1L)), cols = PyV.L(g.Get("ColumnQuantity", 1L));
                double yb = DtLayout.Height(P(g["BottomRowLocation"]), H), yt = DtLayout.Height(P(g["TopRowLocation"]), H);
                var ys = rows == 1 ? new List<double> { (yb + yt) / 2 } : DtLayout.Spread(yb, yt, rows);
                PyDict lc = P(g["LeftColumnLocation"]), rc = P(g["RightColumnLocation"]);
                var xl = Eq(lc.Get("Datum", 0L), 0L) ? x0 + D(lc["Location"]) : x1 - D(lc["Location"]);
                var xr = Eq(rc.Get("Datum", 1L), 1L) ? x1 - D(rc["Location"]) : x0 + D(rc["Location"]);
                var xs = cols == 1 ? new List<double> { (xl + xr) / 2 } : DtLayout.Spread(xl, xr, cols);
                var bad = new List<(double, double)>();
                foreach (var y in ys) foreach (var x in xs) if (!inside(x, y) && !InTop(x, y)) bad.Add((x, y));
                var up = new List<(double, double)>();
                foreach (var y in ys) foreach (var x in xs) if (InTop(x, y)) up.Add((x, y));
                if (bad.Count > 0)
                    out_.Add($"rebar {i}: {bad.Count} of {xs.Count * ys.Count} bars outside the concrete "
                             + $"(e.g. x={Py.F(bad[0].Item1, ".2f")}, y={Py.F(bad[0].Item2, ".2f")} in)");
                if (up.Count > 0)
                    out_.Add($"rebar {i}: {up.Count} of {xs.Count * ys.Count} bars above the precast, in the topping, "
                             + $"which Eriksson analyses from the in-place stage on (e.g. x={Py.F(up[0].Item1, ".2f")}, "
                             + $"y={Py.F(up[0].Item2, ".2f")} in)");
            }
            var mesh = Lst(G("Reinforcement.Mesh"));
            for (int i = 0; i < mesh.Count; i++)
            {
                var m = P(mesh[i]);
                var w = m.Get("LineWire") is PyDict wd && wd.Count > 0 ? wd : new PyDict();
                double a0 = D(m.Get("StartPositionInCrossSection", 0.0)), a1 = D(m.Get("EndPositionInCrossSection", 0.0));
                List<(double x, double y)> pts;
                if (Eq(m.Get("Orientation", 1L), 1L))
                    pts = DtLayout.Wires(x0 + a0, x1 - a1, D(w.Get("Spacing", 0.0))).Select(x => (x, D(m.Get("Elevation", 0.0)))).ToList();
                else
                    pts = DtLayout.Wires(a0, H - a1, D(w.Get("Spacing", 0.0))).Select(y => (D(m.Get("Elevation", 0.0)) + shift, y)).ToList();
                var bad = pts.Where(pt => !inside(pt.x, pt.y) && !InTop(pt.x, pt.y)).ToList();
                var up = pts.Where(pt => InTop(pt.x, pt.y)).ToList();
                if (pts.Count == 0) out_.Add($"mesh {i}: no line wires fit between its extents");
                else if (bad.Count > 0)
                    out_.Add($"mesh {i}: {bad.Count} of {pts.Count} line wires outside the concrete "
                             + $"(e.g. x={Py.F(bad[0].x, ".2f")}, y={Py.F(bad[0].y, ".2f")} in)");
                if (up.Count > 0)
                    out_.Add($"mesh {i}: {up.Count} of {pts.Count} line wires above the precast, in the topping, "
                             + $"which Eriksson analyses from the in-place stage on (e.g. x={Py.F(up[0].x, ".2f")}, "
                             + $"y={Py.F(up[0].y, ".2f")} in)");
            }
            return out_;
        }

        /// <summary>Key inputs as a plain dict (inches / psi / plf as stored, plus ft where noted). Positions along the
        /// member are from the start (x_in); heights from the bottom.</summary>
        public PyDict Summary()
        {
            var L = LengthIn;
            double? H = SectionHeightIn(), W = SectionWidthIn();
            var sec = PyDict.Of("type", SectionType, "class", SectionClass, "height_in", H, "width_in", W);
            if (SectionFields.TryGet(SectionClass, out var sf))
                foreach (var kv in sf)
                {
                    var v = Sec(kv.Value, null);
                    if (v != null) sec[kv.Key] = v;
                }
            if (SectionClass == "InvertedTSection") sec["stem_eccentricity_in"] = Sec("StemEccentricity", null);
            var pre = P(G("DesignCriteria.Concrete.Precast"));
            var tp = P(G("ConcreteExtents.Topping"));
            var tpc = P(G("DesignCriteria.Concrete.Topping"));

            object? Loc(PyDict d) => Eq(d.Get("Datum", 0L), 0L) ? d["Location"] : L - D(d["Location"]);
            object? Height(PyDict d) => Eq(d.Get("Datum", 1L), 1L) ? d["Location"] : D(H) - D(d["Location"]);
            PyDict CasesOf(PyDict d, double scale = 1.0)
            {
                var r = new PyDict();
                foreach (var f in LoadFields)
                    if (T(d.Get(f))) r[ShortCase[f]] = D(d[f]) / scale;
                return r;
            }

            var ranges = StrandRanges();
            var groups = new List<object?>();
            var sgs = Lst(G("Reinforcement.StrandGroups"));
            for (int i = 0; i < sgs.Count; i++)
            {
                var sg = P(sgs[i]);
                PyDict brl = P(sg["BottomRowLocation"]);
                groups.Add(PyDict.Of("index", (long)i, "type", sg["_type"], "ids", $"{ranges[i].first}-{ranges[i].last}",
                    "first_id", ranges[i].first, "last_id", ranges[i].last, "stored_id", sg.Get("ID"),
                    "rows", sg["RowQuantity"],
                    "columns", sg["ColumnQuantity"], "diameter_in", sg["Diameter"],
                    "bottom_in", brl["Location"],
                    "bottom_from", Eq(brl.Get("Datum", 1L), 1L) ? "bottom" : "top",
                    "bottom_row_height_in", Height(brl),
                    "row_spacing_in", sg["RowSpacing"], "pull", sg["PercentPull"],
                    "total_area_in2", sg.Get("TotalArea"),
                    "left_in", P(sg["LeftColumnLocation"])["Location"], "right_in", P(sg["RightColumnLocation"])["Location"]));
            }
            const string sm = "StructuralModel.";
            var sh = P(G(sm + "SHOptions"));
            var br = P(G(sm + "Bearing"));
            var dap = P(G(sm + "Dap"));
            var tr = P(G("Reinforcement.TransverseReinforcement"));
            var lp = P(G("DesignCriteria.LossParameters"));
            var (_, tf) = DapDepthParts();

            PyDict DapEnd(string k)
            {
                var e = P(dap[k]);
                var top = D(H) - (T(e.Get("DeckHeldback")) ? tf : 0.0);
                return PyDict.Of("dapped", e["DapEnd"], "length_in", e["Length"], "recess_height_in", e["Height"],
                    "nib_height_in", T(e["DapEnd"]) ? (object?)(top - D(e["Height"])) : null,
                    "deck_held_back", e.Get("DeckHeldback", false));
            }

            PyDict Zone(int i, PyDict t)
            {
                var st = P(t["StartLocation"]);
                var fe = Eq(st.Get("Datum", 0L), 1L);
                object? x0 = fe ? L - D(st["Location"]) - D(t["ZoneLength"]) : st["Location"];
                return PyDict.Of("index", (long)i, "size", BarOfEnumGet(t["BarSize"], t["BarSize"]), "legs", t["Legs"],
                    "area_in2", t.Get("Area"), "spacing_in", t["Spacing"], "start_in", st["Location"],
                    "from_end", fe, "length_in", t["ZoneLength"], "quantity", t["Quantity"],
                    "symmetric", t["Symmetric"], "shape", Inverse(StirrupShapes, t.Get("Shape"), t.Get("Shape")),
                    "x_from_in", x0, "x_to_in", D(x0) + D(t["ZoneLength"]),
                    "use_for_shear", t.Get("UseForShear"), "use_for_torsion", t.Get("UseForInnerTorsion"));
            }

            var debonding = new List<object?>();
            var debs = Lst(G("Reinforcement.Debonding"));
            for (int i = 0; i < debs.Count; i++)
            {
                var d = P(debs[i]);
                debonding.Add(PyDict.Of("index", (long)i, "strand_ids", d["StrandIDs"], "start_in", d["StartDebondingLength"],
                    "end_in", d["EndDebondingLength"]));
            }
            var draping = new List<object?>();
            var drps = Lst(G("Reinforcement.Draping"));
            for (int i = 0; i < drps.Count; i++)
            {
                var d = P(drps[i]);
                var two = D(d["DrapePoints"]) > 1;
                draping.Add(PyDict.Of("index", (long)i, "strand_ids", d["StrandIDs"], "points", d["DrapePoints"],
                    "first_x_in", Loc(P(d["FirstLocation"])), "first_height_in", d["FirstHeight"],
                    "second_x_in", two ? Loc(P(d["SecondLocation"])) : null,
                    "second_height_in", two ? d["SecondHeight"] : null));
            }
            var rebar = new List<object?>();
            var rbs = Lst(G("Reinforcement.Rebar"));
            for (int i = 0; i < rbs.Count; i++)
            {
                var r = P(rbs[i]);
                PyDict lc = P(r["LeftColumnLocation"]), rc = P(r["RightColumnLocation"]);
                rebar.Add(PyDict.Of("index", (long)i, "size", BarOfEnumGet(r["Size"], r["Size"]), "rows", r["RowQuantity"],
                    "columns", r["ColumnQuantity"], "area_in2", r["Area"],
                    "bottom_row_height_in", Height(P(r["BottomRowLocation"])),
                    "top_row_height_in", Height(P(r["TopRowLocation"])),
                    "bottom_from", Eq(P(r["BottomRowLocation"]).Get("Datum", 1L), 1L) ? "bottom" : "top",
                    "left_in", Eq(lc.Get("Datum", 0L), 0L) ? lc["Location"] : D(W) - D(lc["Location"]),
                    "right_in", Eq(rc.Get("Datum", 1L), 1L) ? rc["Location"] : D(W) - D(rc["Location"]),
                    "start_x_in", Loc(P(r["StartPosition"])), "end_x_in", Loc(P(r["EndPosition"])),
                    "start_anchor", Inverse(Anchorages, r.Get("StartCondition")),
                    "end_anchor", Inverse(Anchorages, r.Get("EndCondition"))));
            }
            var meshes = new List<object?>();
            var mss = Lst(G("Reinforcement.Mesh"));
            for (int i = 0; i < mss.Count; i++)
            {
                var m = P(mss[i]);
                meshes.Add(PyDict.Of("index", (long)i, "orientation", Eq(m["Orientation"], 1L) ? "horizontal" : "vertical",
                    "elevation_in", m["Elevation"], "wire", WireName(P(m["LineWire"])),
                    "line_wire_area_in2", P(m["LineWire"])["Area"], "spacing_in", P(m["LineWire"])["Spacing"],
                    "cross_wire", WireName(P(m["CrossWire"])), "cross_spacing_in", P(m["CrossWire"])["Spacing"],
                    "start_in_section_in", m["StartPositionInCrossSection"],
                    "end_in_section_in", m["EndPositionInCrossSection"],
                    "start_x_in", m["StartPositionDownLength"], "end_x_in", L - D(m["EndPositionDownLength"]),
                    "use_for_flexure", m.Get("UseLineWiresPhiMn"), "use_for_av", m.Get("UseForAv")));
            }
            var zones = new List<object?>();
            var tes = Lst(tr["TransverseEntity"]);
            for (int i = 0; i < tes.Count; i++) zones.Add(Zone(i, P(tes[i])));
            var lineLoads = new List<object?>();
            var dls = Lst(G(sm + "DistributedLoads"));
            for (int i = 0; i < dls.Count; i++)
            {
                var d = P(dls[i]);
                lineLoads.Add(PyDict.Of("index", (long)i, "id", d.Get("ID"), "start_x_in", Loc(P(d["StartLoad"])), "end_x_in", Loc(P(d["EndLoad"])),
                    "start_plf", CasesOf(P(d["StartLoad"])), "end_plf", CasesOf(P(d["EndLoad"])),
                    "eccentricity_in", P(d["StartLoad"]).Get("Eccentricity", 0.0)));
            }
            var pointLoads = new List<object?>();
            var cls = Lst(G(sm + "ConcentratedLoads"));
            for (int i = 0; i < cls.Count; i++)
            {
                var c = P(cls[i]);
                pointLoads.Add(PyDict.Of("index", (long)i, "label", c.Get("Label"), "x_in", Loc(c), "kips", CasesOf(c, 1000.0),
                    "eccentricity_in", c.Get("Eccentricity", 0.0)));
            }
            var pointMoments = new List<object?>();
            var pms = Lst(G(sm + "PointMoments"));
            for (int i = 0; i < pms.Count; i++)
            {
                var c = P(pms[i]);
                pointMoments.Add(PyDict.Of("index", (long)i, "x_in", Loc(c), "kip_ft", CasesOf(c, 12000.0),
                    "vertical", Eq(c.Get("Orientation", 0L), 0L)));
            }
            var bearings = new PyDict();
            foreach (var (e, k) in new[] { ("start", "StartBearing"), ("end", "EndBearing") })
            {
                var b = P(br[k]);
                bearings[e] = PyDict.Of("offset_in", P(b["Location"])["Location"], "x_in", Loc(P(b["Location"])),
                    "length_in", b["Length"], "width_in", b["Width"],
                    "support", Inverse(SupportTypes, b.Get("SupportType")));
            }
            var handling = new PyDict();
            foreach (var (k, f) in new[] { ("stripping", "StrippingConfiguration"), ("transportation", "HandlingConfiguration"),
                                           ("erection", "ErectionConfiguration") })
            {
                var c = P(sh[f]);
                object? pick = null;
                var ppv = c.Get("PickPoints");
                foreach (var (n, en) in PickPoints)
                    if (ppv != null && (ppv is bool || PyV.IsNum(ppv)) && Eq(en, ppv)) pick = n;
                handling[k] = PyDict.Of("include", c["IncludeStage"], "left_in", c["LeftLiftLocation"],
                    "right_in", c["RightLiftLocation"], "multiplier", c["LoadMultiplier"], "pick_points", pick);
            }
            var ledge = new PyDict();
            foreach (var kv in LedgeFields)
                ledge[kv.Key] = D(G(sm + "Ledge." + kv.Value)) / (kv.Key.EndsWith("_kips", StringComparison.Ordinal) ? 1000.0 : 1.0);
            var combinations = new PyDict();
            foreach (var (kind, path) in new[] { ("service", "DesignCriteria.ServiceCombinations"), ("strength", "DesignCriteria.StrengthCombinations") })
            {
                var lst = new List<object?>();
                var cs = Lst(G(path));
                for (int i = 0; i < cs.Count; i++)
                {
                    var c = P(cs[i]);
                    var factors = new PyDict();
                    foreach (var k in ComboFactors) if (T(c.Get(k))) factors[k] = c[k];
                    lst.Add(PyDict.Of("index", (long)i, "label", c["Label"], "include", c["IncludeCombination"], "factors", factors));
                }
                combinations[kind] = lst;
            }
            return PyDict.Of(
                "file", Doc.Path,
                "length_in", L, "length_ft", L / 12.0,
                "section", sec,
                "concrete", PyDict.Of("fc_psi", pre["Fc"], "fci_psi", pre["Fci"], "unit_weight_pcf", pre["Wc"],
                    "ec_psi", pre.Get("Ec"), "eci_psi", pre.Get("Eci"),
                    "concrete_type", Inverse(ConcreteTypes, pre.Get("ConcreteType")),
                    "lambda", Eq(pre.Get("LambdaCalculationMethod"), 1L) ? pre.Get("UserDefinedLambda") : pre.Get("CalculatedLambda")),
                "topping", PyDict.Of("included", T(tp.Get("IsIncluded")), "thickness_in", tp.Get("MidThickness"),
                    "width_in", tp.Get("Width"),
                    "width_method", Eq(tp.Get("CalculateWidthMethod"), 0L) ? "calculated" : "user defined",
                    "haunch_width_in", tp.Get("HaunchWidth"), "haunch_thickness_in", tp.Get("HaunchThickness"),
                    "fc_psi", tpc.Get("Fc"), "unit_weight_pcf", tpc.Get("Wc")),
                "strand_groups", groups, "strand_count", StrandCount(),
                "debonding", debonding,
                "draping", draping,
                "rebar", rebar,
                "mesh", meshes,
                "stirrups", PyDict.Of("mode", Eq(tr.Get("TransverseMode"), 1L) ? "provided" : "required", "zones", zones),
                "line_loads", lineLoads,
                "point_loads", pointLoads,
                "point_moments", pointMoments,
                "bearings", bearings,
                "handling", handling,
                "dap", PyDict.Of("dapped", T(dap.Get("Dapped")), "load_eccentricity_in", dap.Get("LoadEccentricity"),
                    "nu_vu", dap.Get("NuVu"), "ash_cover_in", dap.Get("AshCover"),
                    "assumed_bar_diameter_in", dap.Get("AssumedBarDiameter"),
                    "thin_webbed", dap.Get("ThinWebbedMember"),
                    "start", DapEnd("StartDap"), "end", DapEnd("EndDap")),
                "ledge", ledge,
                "load_options", PyDict.Of("roof_as_live", G(sm + "TreatRoofLoadsAsLiveLoads"), "pattern_live", G(sm + "PatternLiveLoads"),
                    "self_weight_multiplier", G(sm + "SelfWeightMultiplier"),
                    "auto_add_topping_weight", G(sm + "AutoAddToppingWeight"),
                    "contains_torsion", G(sm + "ContainsTorsion")),
                "losses", PyDict.Of("method", Inverse(LossMethods, lp["LossMethod"], lp["LossMethod"]),
                    "initial", lp["ManualInitialLosses"], "final", lp["ManualFinalLosses"],
                    "humidity_pct", lp["Humidity"], "release_days", lp["TimeAtStripping"],
                    "loading_days", lp["TimeAtLoading"],
                    "cure", Inverse(CureMethods, lp.Get("CureMethod"))),
                "combinations", combinations);
        }

        /// <summary>Engineering sanity warnings (changes nothing): anything outside the member or the concrete after span /
        /// section changes, inconsistent strand ids, zones, bearings, and the document checks.</summary>
        public List<string> Check()
        {
            var w = new List<string>(Doc.Validate());
            double L = LengthIn;
            long n = StrandCount();
            var H = SectionHeightIn();
            var s = Summary();
            const double eps = 1e-6;
            foreach (var (lst, what) in new[] { ("debonding", "debonding"), ("draping", "draping") })
            {
                var seen = new Dictionary<PyKey, object?>();
                foreach (var d0 in Lst(s[lst]))
                {
                    var d = P(d0);
                    var ids = Lst(d["strand_ids"]);
                    var bad = ids.Where(i => !(1 <= D(i) && D(i) <= n)).ToList();
                    if (bad.Count > 0) w.Add($"{what}[{Str(d["index"])}] names strands {Repr(bad)} beyond 1..{n}");
                    if (new HashSet<PyKey>(ids.Select(i => new PyKey(i))).Count != ids.Count) w.Add($"{what}[{Str(d["index"])}] repeats strand ids");
                    foreach (var i in ids)
                    {
                        var k = new PyKey(i);
                        if (seen.TryGetValue(k, out var prev)) w.Add($"strand {Str(i)} is in {what}[{Str(prev)}] and {what}[{Str(d["index"])}]");
                        seen[k] = d["index"];
                    }
                }
            }
            foreach (var d0 in Lst(s["debonding"]))
            {
                var d = P(d0);
                if (Math.Max(D(d["start_in"]), D(d["end_in"])) > L / 2 + eps) w.Add($"debonding[{Str(d["index"])}] longer than half the member");
            }
            foreach (var d0 in Lst(s["draping"]))
            {
                var d = P(d0);
                foreach (var (x, h) in new[] { (d["first_x_in"], d["first_height_in"]), (d["second_x_in"], d["second_height_in"]) })
                {
                    if (x != null && !(0 < D(x) && D(x) < L)) w.Add($"draping[{Str(d["index"])}] hold-down at {Str(x)} in outside the member");
                    if (h != null && Tn(H) && !(0 < D(h) && D(h) < H!.Value)) w.Add($"draping[{Str(d["index"])}] height {Str(h)} in outside the {Str(H!.Value)} in section");
                }
            }
            foreach (var g0 in Lst(s["strand_groups"]))
            {
                var gr = P(g0);
                var y0 = D(gr["bottom_row_height_in"]);
                var top = y0 + (D(gr["rows"]) - 1) * D(gr["row_spacing_in"]);
                if (Tn(H) && (y0 <= 0 || top >= H!.Value))
                    w.Add($"strand group {Str(gr["index"])}: rows {Py.F(y0, "g")}..{Py.F(top, "g")} in outside the {Py.F(H!.Value, "g")} in section");
            }
            foreach (var r0 in Lst(s["rebar"]))
            {
                var r = P(r0);
                if (D(r["end_x_in"]) - D(r["start_x_in"]) <= eps)
                    w.Add($"rebar {Str(r["index"])}: runs from {F(r["start_x_in"], "g")} to {F(r["end_x_in"], "g")} in "
                          + "(zero length or reversed)");
                if (D(r["start_x_in"]) < -eps || D(r["end_x_in"]) > L + eps) w.Add($"rebar {Str(r["index"])}: extends past the member ends");
            }
            foreach (var m0 in Lst(s["mesh"]))
            {
                var m = P(m0);
                if (D(m["end_x_in"]) - D(m["start_x_in"]) <= eps) w.Add($"mesh {Str(m["index"])}: start / end leave no length");
            }
            foreach (var z0 in Lst(P(s["stirrups"])["zones"]))
            {
                var z = P(z0);
                if (D(z["x_from_in"]) < -eps || D(z["x_to_in"]) > L + eps)
                    w.Add($"stirrup zone {Str(z["index"])} ({F(z["x_from_in"], "g")}..{F(z["x_to_in"], "g")} in) runs past the member ends");
                else if (T(z["symmetric"]) && D(z["start_in"]) + D(z["length_in"]) > L / 2 + eps)
                    w.Add($"stirrup zone {Str(z["index"])} is symmetric but runs past midspan");
                if (D(z["spacing_in"]) > 0 && Math.Abs((D(z["quantity"]) - 1) * D(z["spacing_in"]) - D(z["length_in"])) > 1e-3)
                    w.Add($"stirrup zone {Str(z["index"])}: quantity {Str(z["quantity"])} does not match length / spacing + 1");
            }
            foreach (var d0 in Lst(s["line_loads"]))
            {
                var d = P(d0);
                if (D(d["start_x_in"]) < -eps || D(d["end_x_in"]) > L + eps || D(d["end_x_in"]) - D(d["start_x_in"]) <= eps)
                    w.Add($"line load {Str(d["index"])} ({Str(d["id"])}) spans {F(d["start_x_in"], "g")}..{F(d["end_x_in"], "g")} in, "
                          + $"not inside the {Py.F(L, "g")} in member");
            }
            var lids = Lst(s["line_loads"]).Select(d => P(d)["id"]).Where(T).ToList();
            var dups = new List<object?>();
            foreach (var i in lids)
                if (lids.Count(x => Eq(x, i)) > 1 && !dups.Any(x => Eq(x, i))) dups.Add(i);
            foreach (var dup in PyV.SortedValues(dups)) w.Add($"line load label {Repr(dup)} is used more than once");
            foreach (var p0 in Lst(s["point_loads"]))
            {
                var p = P(p0);
                if (!(-eps <= D(p["x_in"]) && D(p["x_in"]) <= L + eps)) w.Add($"point load {Str(p["index"])} at {F(p["x_in"], "g")} in outside the member");
            }
            foreach (var p0 in Lst(s["point_moments"]))
            {
                var p = P(p0);
                if (!(-eps <= D(p["x_in"]) && D(p["x_in"]) <= L + eps)) w.Add($"point moment {Str(p["index"])} at {F(p["x_in"], "g")} in outside the member");
            }
            foreach (var kv in P(s["bearings"]))
            {
                var b = P(kv.Value);
                if (!(0 <= D(b["offset_in"])) || D(b["offset_in"]) + D(b["length_in"]) / 2 > L / 2 + eps)
                    w.Add($"{kv.Key} bearing at {F(b["offset_in"], "g")} in from its end is not within half the member");
            }
            foreach (var kv in P(s["handling"]))
            {
                var h = P(kv.Value);
                if (T(h["include"]) && Math.Max(D(h["left_in"]), D(h["right_in"])) >= L / 2) w.Add($"{kv.Key} lift points beyond midspan");
            }
            foreach (var e in new[] { "start", "end" })
            {
                var dp = P(P(s["dap"])[e]);
                if (T(dp["dapped"]) && (dp["nib_height_in"] == null || D(dp["nib_height_in"]) <= 0 || D(dp["recess_height_in"]) <= 0))
                    w.Add($"{e} dap: recess height {F(dp["recess_height_in"], "g")} in leaves no nib in the {Py.F(D(H), "g")} in section");
                if (T(dp["dapped"]) && D(dp["length_in"]) > L / 4) w.Add($"{e} dap longer than a quarter of the member");
            }
            var tp = P(s["topping"]);
            if (T(tp["included"]) && Eq(tp["width_method"], "calculated"))
            {
                double? want;
                try
                {
                    want = CalculatedToppingWidth();
                }
                catch (Exception)
                {
                    want = null;
                }
                var tw = tp["width_in"];
                if (want != null && Math.Abs(D(T(tw) ? tw : 0.0) - want.Value) > 1e-6)
                    w.Add($"stored topping width {F(tw, "g")} in differs from Eriksson's calculated {Py.F(want.Value, "g")} in, "
                          + "which it uses (top width + min(16t, bay, L/6) centred / min(6t, bay/2, L/12) aligned); "
                          + "run set_topping to store it");
            }
            w.AddRange(StaleGroupIds());
            w.AddRange(OutsideConcrete());
            return w;
        }
    }
}
