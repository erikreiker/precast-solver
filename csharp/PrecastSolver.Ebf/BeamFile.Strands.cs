// beam.py: strands - groups, debonding and draping.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using static PrecastSolver.Ebf.Beam;

namespace PrecastSolver.Ebf
{
    public sealed partial class BeamFile
    {
        List<object?> Groups() => EbfDocument.ItemsOf(Doc.Node("Reinforcement.StrandGroups"))!;

        /// <summary>Strands per group in Eriksson's numbering (a double-tee group counts both stems).</summary>
        public List<long> StrandCounts()
        {
            var out_ = new List<long>();
            foreach (var g0 in Groups())
            {
                var g = (PyDict)Doc.Deref(g0)!;
                var n = PyV.L(g["RowQuantity"]) * PyV.L(g.Get("ColumnQuantity", 1L));
                out_.Add(n * (EbfDocument.ShortType(g.Get("$type")) == "DoubleTStrand" ? 2 : 1));
            }
            return out_;
        }

        public long StrandCount() => StrandCounts().Sum();

        /// <summary>(first id, last id) of each group, numbered in order through the groups. Eriksson itself numbers
        /// a group's strands from the first number of its ID text ("21-30" -> 21, 22, ...; probed), so every
        /// edit here rewrites the groups' ID texts to these ranges (check() warns when a file's are stale).</summary>
        public List<(long first, long last)> StrandRanges()
        {
            var out_ = new List<(long, long)>();
            long s = 1;
            foreach (var n in StrandCounts())
            {
                out_.Add((s, s + n - 1));
                s += n;
            }
            return out_;
        }

        // re.fullmatch(r"\s*(\d+)\s*-\s*\d+\s*", text): \d / \s as Python's str patterns (Unicode digits / whitespace)
        static readonly Regex GroupIdRe = new Regex(@"^\s*(\d+)\s*-\s*\d+\s*\z", RegexOptions.CultureInvariant);

        /// <summary>int() of a run of (Unicode) decimal digits, as Python's int(str).</summary>
        static long DigitsValue(string s)
        {
            long v = 0;
            foreach (var ch in s) v = checked(v * 10 + (long)char.GetNumericValue(ch));
            return v;
        }

        /// <summary>Write the computed id ranges into every group's ID text ("a-b" texts and blank ones), so that
        /// Eriksson's numbering (from the text) and this API's agree after groups change.</summary>
        void RenumberGroupIds()
        {
            var ranges = StrandRanges();
            for (int i = 0; i < ranges.Count; i++)
            {
                var (a, b) = ranges[i];
                var p = $"Reinforcement.StrandGroups[{i}].ID";
                var cur = G(p, null);
                if (cur == null || (T(cur) && !GroupIdRe.IsMatch(Str(cur))))
                    continue;
                if (!Eq(cur, $"{a}-{b}"))
                    S(p, $"{a}-{b}");
            }
        }

        /// <summary>Groups whose ID text does not start at the computed first id (Eriksson numbers from the text).</summary>
        List<string> StaleGroupIds()
        {
            var out_ = new List<string>();
            var ranges = StrandRanges();
            for (int i = 0; i < ranges.Count; i++)
            {
                var (a, b) = ranges[i];
                var cur = G($"Reinforcement.StrandGroups[{i}].ID", null);
                var m = cur != null ? GroupIdRe.Match(Str(cur)) : null;
                bool ok = m != null && m.Success;
                if (cur != null && (!ok || DigitsValue(m!.Groups[1].Value) != a))
                {
                    string g1 = ok ? m!.Groups[1].Value : "";
                    out_.Add($"strand group {i}: ID text {Repr(cur)} but its strands are {a}-{b} in order; Eriksson numbers "
                             + "them from the text (" + (!ok ? "no numbers: debonding / draping cannot reach them"
                                                          : $"{g1}, {DigitsValue(g1) + 1}, ...") + ")");
                }
            }
            return out_;
        }

        /// <summary>Every strand: id, x / y (in; x from the left edge of the section, y from the bottom), group index,
        /// diameter, whether debonded (start / end lengths) and draped. x / y are None if the section cannot be laid out.</summary>
        public List<PyDict> Strands()
        {
            var counts = StrandCounts();
            var groups = Lst(G("Reinforcement.StrandGroups"));
            var pos = StrandPositions();
            var deb = new Dictionary<PyKey, PyDict>();
            var drp = new Dictionary<PyKey, long>();
            var debs = Lst(G("Reinforcement.Debonding"));
            for (int k = 0; k < debs.Count; k++)
            {
                var d = P(debs[k]);
                foreach (var sid in Lst(d["StrandIDs"]))
                    deb[new PyKey(sid)] = PyDict.Of("entry", (long)k, "start_in", d["StartDebondingLength"], "end_in", d["EndDebondingLength"]);
            }
            var drps = Lst(G("Reinforcement.Draping"));
            for (int k = 0; k < drps.Count; k++)
                foreach (var sid in Lst(P(drps[k])["StrandIDs"])) drp[new PyKey(sid)] = k;
            var out_ = new List<PyDict>();
            long id = 1;
            for (int gi = 0; gi < counts.Count; gi++)
            {
                for (long j = 0; j < counts[gi]; j++)
                {
                    object? x = null, y = null;
                    if (pos != null && pos.Count > 0 && id - 1 < pos.Count) { x = pos[(int)(id - 1)].x; y = pos[(int)(id - 1)].y; }
                    var key = new PyKey(id);
                    out_.Add(PyDict.Of("id", id, "group", (long)gi, "x_in", x, "y_in", y, "diameter_in", P(groups[gi])["Diameter"],
                        "debonded", deb.ContainsKey(key), "debond", deb.TryGetValue(key, out var dd) ? dd : null,
                        "draped", drp.ContainsKey(key), "drape_entry", drp.TryGetValue(key, out var de) ? (object?)de : null));
                    id++;
                }
            }
            return out_;
        }

        /// <summary>Keep debonding / draping on the same physical strands after groups change.
        /// reshaped = (group, old_rows, old_cols, new_rows, new_cols, stems) for an edited group: strands are numbered
        /// row by row, within a row stem by stem, within a stem column by column.</summary>
        void RemapStrandIds(List<long> oldCounts, List<long> newCounts, int? removed = null,
                            (int g, long r0, long c0, long r1, long c1, long stems)? reshaped = null)
        {
            var oldStart = new List<long>();
            long s1 = 1;
            foreach (var n in oldCounts) { oldStart.Add(s1); s1 += n; }
            var newIndex = Enumerable.Range(0, oldCounts.Count).Where(i => i != removed).ToList();

            long? Remap(long sid)
            {
                for (int gi = 0; gi < oldStart.Count; gi++)
                {
                    var st = oldStart[gi];
                    if (st <= sid && sid < st + oldCounts[gi])
                    {
                        if (gi == removed) return null;
                        int ni = newIndex.IndexOf(gi);
                        long local = sid - st;
                        if (reshaped != null && reshaped.Value.g == gi)
                        {
                            var (_, r0, c0, r1, c1, stems) = reshaped.Value;
                            long r = Py.FloorDiv(local, c0 * stems), rest = Py.Mod(local, c0 * stems);
                            long s = Py.FloorDiv(rest, c0), c = Py.Mod(rest, c0);
                            if (r >= r1 || c >= c1) return null;
                            local = r * c1 * stems + s * c1 + c;
                        }
                        if (local >= newCounts[ni]) return null;
                        return newCounts.Take(ni).Sum() + 1 + local;
                    }
                }
                return null;
            }
            foreach (var lst in new[] { "Reinforcement.Debonding", "Reinforcement.Draping" })
            {
                var n = Doc.ListLen(lst);
                for (int k = n - 1; k >= 0; k--)
                {
                    var p = $"{lst}[{k}].StrandIDs";
                    var ids = Lst(G(p));
                    var nw = ids.Select(i => PyV.IsNum(i) ? Remap(PyV.L(i)) : null).Where(r => r != null).Select(r => (object?)r!.Value).ToList();
                    if (!Eq(nw, ids))
                    {
                        if (nw.Count > 0) S(p, nw);
                        else Doc.Remove($"{lst}[{k}]");
                    }
                }
            }
        }

        /// <summary>Merge the given parameters into group dict g (plain values), validating them; nothing is written.
        /// Returns {relative path: value} to write.</summary>
        PyDict StrandValues(PyDict g, bool isDt, object? rows, object? columns, object? diameterIn, object? bottomIn,
                            object? rowSpacingIn, object? leftIn, object? rightIn, object? columnSpacingIn, object? pull,
                            object? bottomFrom)
        {
            double? H = SectionHeightIn(), W = SectionWidthIn();
            var out_ = new PyDict();
            if (isDt && (leftIn != null || rightIn != null || columnSpacingIn != null))
                throw new EbfError("a double-tee strand group sits at the stems: left_in / right_in / column_spacing_in "
                                   + "do not apply (Eriksson places the columns at each stem)");
            if (rows != null) out_["RowQuantity"] = Count(rows, "rows");
            if (columns != null) out_["ColumnQuantity"] = Count(columns, "columns");
            if (diameterIn != null)
            {
                var (d, en, _) = Strand(diameterIn);
                out_["Diameter"] = d;
                out_["StrandDiameter"] = en;
            }
            if (bottomFrom != null)
            {
                if (!PyV.In(bottomFrom, "bottom", "top")) throw new EbfError("bottom_from must be 'bottom' or 'top'");
                out_["BottomRowLocation.Datum"] = Eq(bottomFrom, "bottom") ? 1L : 0L;
            }
            if (bottomIn != null) out_["BottomRowLocation.Location"] = Positive(bottomIn, "bottom_in");
            if (rowSpacingIn != null) out_["RowSpacing"] = Positive(rowSpacingIn, "row_spacing_in");
            if (pull != null) out_["PercentPull"] = Range(pull, "pull", 0.01, 0.85);
            var cols = out_.Has("ColumnQuantity") ? out_["ColumnQuantity"] : PyV.L(g["ColumnQuantity"]);
            if (leftIn != null)
            {
                out_["LeftColumnLocation.Datum"] = 0L;
                out_["LeftColumnLocation.Location"] = Positive(leftIn, "left_in", true);
            }
            if (columnSpacingIn != null)
            {
                if (D(cols) < 2) throw new EbfError("column_spacing_in needs columns > 1");
                if (rightIn != null) throw new EbfError("give right_in or column_spacing_in, not both");
                var xl = out_.Get("LeftColumnLocation.Location");
                if (xl == null)
                {
                    var lc = P(g["LeftColumnLocation"]);
                    xl = Eq(lc.Get("Datum", 0L), 0L) ? lc["Location"] : D(W) - D(lc["Location"]);
                }
                rightIn = D(W) - D(xl) - (D(cols) - 1) * Positive(columnSpacingIn, "column_spacing_in");
            }
            if (rightIn != null)
            {
                out_["RightColumnLocation.Datum"] = 1L;
                out_["RightColumnLocation.Location"] = Finite(rightIn, "right_in");
            }
            else if (!isDt && Eq(cols, 1L) && leftIn != null && Tn(W))
            {
                out_["RightColumnLocation.Datum"] = 1L;        // one column: both edges name the same x
                out_["RightColumnLocation.Location"] = W!.Value - D(out_["LeftColumnLocation.Location"]);
            }

            object? Val(string rel)
            {
                if (out_.Has(rel)) return out_[rel];
                int dot = rel.IndexOf('.');
                if (dot < 0) return g[rel];
                return P(g[rel.Substring(0, dot)])[rel.Substring(dot + 1)];
            }
            long rows_ = PyV.L(Val("RowQuantity")), cols_ = PyV.L(Val("ColumnQuantity"));
            var (_, _, area) = Strand(Val("Diameter"));
            out_["TotalArea"] = Py.Round(rows_ * cols_ * (isDt ? 2 : 1) * area, 6);   // whole group, as Eriksson stores it
            var y0 = D(Val("BottomRowLocation.Location"));
            y0 = Eq(Val("BottomRowLocation.Datum"), 0L) && Tn(H) ? H!.Value - y0 : y0;
            var top = y0 + (rows_ - 1) * D(Val("RowSpacing"));
            if (Tn(H) && (y0 <= 0 || top >= H!.Value))
                throw new EbfError($"strand rows from {Py.F(y0, ".2f")} to {Py.F(top, ".2f")} in are outside the {Py.F(H!.Value, ".2f")} in section");
            if (!isDt && Tn(W))
            {
                object? lcD = Val("LeftColumnLocation.Datum"), lc = Val("LeftColumnLocation.Location");
                object? rcD = Val("RightColumnLocation.Datum"), rc = Val("RightColumnLocation.Location");
                var xl = Eq(lcD, 0L) ? D(lc) : W!.Value - D(lc);
                var xr = Eq(rcD, 1L) ? W!.Value - D(rc) : D(rc);
                if (xl < 0 || xr > W!.Value || xr < 0 || xl > W.Value || (cols_ > 1 && xr <= xl))
                    throw new EbfError($"strand columns from x={Py.F(xl, ".2f")} to {Py.F(xr, ".2f")} in do not fit the {Py.F(W.Value, ".2f")} in width");
            }
            return out_;
        }

        void CheckGroupInConcrete(int gi)
        {
            var bad = OutsideConcrete().Where(m => m.StartsWith($"strand group {gi}:", StringComparison.Ordinal)).ToList();
            if (bad.Count > 0) throw new EbfError(bad[0] + " (strand outside the concrete)");
        }

        /// <summary>Add a strand group (see the op description). Returns the group index.</summary>
        public int AddStrandGroup(PyArg rows, PyArg bottomIn, PyArg columns = default, PyArg diameterIn = default,
                                  PyArg rowSpacingIn = default, PyArg leftIn = default, PyArg rightIn = default,
                                  PyArg pull = default, PyArg bottomFrom = default, PyArg index = default,
                                  PyArg columnSpacingIn = default) => Tx(() =>
        {
            object? rows_ = rows.Value, bottom_in = bottomIn.Value, columns_ = columns.Or(1L), diameter_in = diameterIn.Or(0.5),
                row_spacing_in = rowSpacingIn.Or(2.0), left_in = leftIn.Value, right_in = rightIn.Value, pull_ = pull.Or(0.75),
                bottom_from = bottomFrom.Or("bottom"), index_ = index.Value, column_spacing_in = columnSpacingIn.Value;
            var isDt = SectionClass == "TBeamSection";
            var ncols = Count(columns_, "columns");
            if (!isDt && left_in == null) throw new EbfError("left_in is required for this section type");
            if (!isDt && ncols > 1 && right_in == null && column_spacing_in == null)
                throw new EbfError("right_in or column_spacing_in is required when columns > 1");
            var old = StrandCounts();
            var n = old.Count;
            if (index_ != null && (index_ is bool || !PyV.IsInt(index_))) throw new EbfError("index must be a whole number");
            long idx = index_ == null ? n : (PyV.L(index_) < 0 ? PyV.L(index_) + n + 1 : PyV.L(index_));
            if (!(0 <= idx && idx <= n)) throw new EbfError($"index {Str(index_)} out of range");
            var tname = isDt ? "DoubleTStrand" : "StrandGroup";
            var obj = Doc.NewObject(null, tname);
            var bas = P(Doc.Plain(obj));
            var vals = StrandValues(bas, isDt, rows_, ncols, diameter_in, bottom_in, row_spacing_in, left_in,
                                    right_in, column_spacing_in, pull_, bottom_from);   // validates before writing
            Doc.Add("Reinforcement.StrandGroups", obj: obj, index: (int)idx);
            var path = $"Reinforcement.StrandGroups[{idx}]";
            foreach (var (k, v) in new (string, object)[] { ("StartDebondingLength", 0.0), ("EndDebondingLength", 0.0), ("DrapingID", 0L) })
                if (Doc.Exists($"{path}.{k}")) S($"{path}.{k}", v);
            if (isDt)
            {
                S(path + ".LeftColumnLocation.Datum", 0L);
                S(path + ".LeftColumnLocation.Location", 0.0);
                S(path + ".RightColumnLocation.Datum", 1L);
                S(path + ".RightColumnLocation.Location", D(SectionWidthIn()));
            }
            foreach (var kv in vals) S($"{path}.{kv.Key}", kv.Value);
            if (G(path + ".ID", null) != null) S(path + ".ID", "1-1");
            RemapInserted(old, StrandCounts(), (int)idx);
            RenumberGroupIds();
            CheckGroupInConcrete((int)idx);
            return (int)idx;
        });

        void RemapInserted(List<long> old, List<long> nw, int idx)
        {
            var shiftFrom = old.Take(idx).Sum() + 1;
            var k = nw[idx];
            foreach (var lst in new[] { "Reinforcement.Debonding", "Reinforcement.Draping" })
            {
                for (int j = 0; j < Doc.ListLen(lst); j++)
                {
                    var p = $"{lst}[{j}].StrandIDs";
                    var ids = Lst(G(p));
                    var newIds = ids.Select(i => D(i) >= shiftFrom ? (object?)(PyV.L(i) + k) : i).ToList();
                    if (!Eq(newIds, ids)) S(p, newIds);
                }
            }
        }

        /// <summary>Edit a strand group (only the parameters given change).</summary>
        public void EditStrandGroup(PyArg index, PyArg rows = default, PyArg columns = default, PyArg diameterIn = default,
                                    PyArg bottomIn = default, PyArg rowSpacingIn = default, PyArg leftIn = default,
                                    PyArg rightIn = default, PyArg pull = default, PyArg bottomFrom = default,
                                    PyArg columnSpacingIn = default) => Tx(() =>
        {
            var path = Item("Reinforcement.StrandGroups", index.Value);
            var isDt = EbfDocument.ShortType(Doc.TypeOf(path)) == "DoubleTStrand";
            var old = StrandCounts();
            var g0 = P(G(path));
            var vals = StrandValues(g0, isDt, rows.Value, columns.Value, diameterIn.Value, bottomIn.Value, rowSpacingIn.Value,
                                    leftIn.Value, rightIn.Value, columnSpacingIn.Value, pull.Value, bottomFrom.Value);
            foreach (var kv in vals) S($"{path}.{kv.Key}", kv.Value);
            var g1 = P(G(path));
            var i = ItemIndex(path);
            RemapStrandIds(old, StrandCounts(), reshaped: (i, PyV.L(g0["RowQuantity"]), PyV.L(g0["ColumnQuantity"]),
                PyV.L(g1["RowQuantity"]), PyV.L(g1["ColumnQuantity"]), isDt ? 2 : 1));
            RenumberGroupIds();
            CheckGroupInConcrete(i);
        });

        /// <summary>Remove a strand group; its debonding / draping ids are dropped and later ids shift down.</summary>
        public void RemoveStrandGroup(PyArg index) => Tx(() =>
        {
            var path = Item("Reinforcement.StrandGroups", index.Value);
            var old = StrandCounts();
            var i = ItemIndex(path);
            Doc.Remove(path);
            RemapStrandIds(old, StrandCounts(), removed: i);
            RenumberGroupIds();
        });

        /// <summary>Set the jacking stress (fraction of fpu) of every strand group.</summary>
        public void SetStrandPull(PyArg pull) => Tx(() =>
        {
            var p = Range(pull.Value, "pull", 0.01, 0.85);
            for (int i = 0; i < Groups().Count; i++) S($"Reinforcement.StrandGroups[{i}].PercentPull", p);
        });

        /// <summary>Set strand steel grade.</summary>
        public void SetStrandSteel(PyArg fpuKsi = default, PyArg lowRelaxation = default) => Tx(() =>
        {
            const string s = "DesignCriteria.StrandSteel.";
            var fpu = fpuKsi.Value;
            if (fpu != null)
            {
                if (!PyV.In(fpu, 250L, 270L)) throw new EbfError("fpu_ksi must be 250 or 270");
                S(s + "Ultimate", D(fpu) * 1000.0);
                S(s + "FpuEnum", Eq(fpu, 250L) ? 0L : 1L);
                if (Doc.Exists(s + "StrainCurve.fpu")) S(s + "StrainCurve.fpu", D(fpu) * 1000.0);
            }
            if (lowRelaxation.Value != null)
            {
                S(s + "StrandType", T(lowRelaxation.Value) ? 0L : 1L);
                S("DesignCriteria.LossParameters.StrandType", T(lowRelaxation.Value) ? 0L : 1L);
            }
        });

        // ---- debonding

        List<object?> CheckIds(object? ids, string what)
        {
            var n = StrandCount();
            if (!(ids is List<object?> l) || l.Count == 0) throw new EbfError($"{what}: strand_ids must be a non-empty list");
            var bad = l.Where(i => i is bool || !PyV.IsInt(i) || !(1 <= PyV.L(i) && PyV.L(i) <= n)).ToList();
            if (bad.Count > 0) throw new EbfError($"{what}: strand ids {Repr(bad)} not in 1..{n}");
            if (new HashSet<PyKey>(l.Select(i => new PyKey(i))).Count != l.Count) throw new EbfError($"{what}: repeated strand ids");
            return l.Select(i => (object?)PyV.L(i)).ToList();
        }

        HashSet<PyKey> Taken(string lst, int? skip = null)
        {
            var set = new HashSet<PyKey>();
            var items = Lst(G(lst));
            for (int k = 0; k < items.Count; k++)
                if (k != skip) foreach (var i in Lst(P(items[k])["StrandIDs"])) set.Add(new PyKey(i));
            return set;
        }

        static string SortedOverlap(HashSet<PyKey> taken, List<object?> ids)
        {
            var both = new HashSet<PyKey>(ids.Select(i => new PyKey(i)));
            both.IntersectWith(taken);
            return Repr(PyV.SortedValues(both.Select(k => k.Value)));
        }

        static bool Overlaps(HashSet<PyKey> taken, List<object?> ids) => ids.Any(i => taken.Contains(new PyKey(i)));

        void DebondLengths(object? s, object? e)
        {
            foreach (var (v, nm) in new[] { (s, "length"), (e, "end_length") })
                if (!(0 <= D(v) && D(v) <= LengthIn / 2)) throw new EbfError($"{nm} {Str(v)} in must be within half the member length");
        }

        /// <summary>Debond strands (shield them) from each end. Strand ids are Eriksson's numbers. Returns the entry index.</summary>
        public int AddDebonding(PyArg strandIds, PyArg lengthFt = default, PyArg lengthIn = default,
                                PyArg endLengthFt = default, PyArg endLengthIn = default) => Tx(() =>
        {
            var ids = CheckIds(strandIds.Value, "add_debonding");
            var taken = Taken("Reinforcement.Debonding");
            if (Overlaps(taken, ids))
                throw new EbfError($"strands {SortedOverlap(taken, ids)} are already debonded; edit or remove that entry");
            var s = Length(lengthFt.Value, lengthIn.Value, "length", required: true);
            var e = Length(endLengthFt.Value, endLengthIn.Value, "end_length", @default: s);
            DebondLengths(s, e);
            var i = Doc.Add("Reinforcement.Debonding", typeName: "Debonding");
            var p = $"Reinforcement.Debonding[{i}]";
            S(p + ".StartDebondingLength", s);
            S(p + ".EndDebondingLength", e);
            S(p + ".StrandIDs", ids);
            return i;
        });

        /// <summary>Change a debonding entry (only what is given changes).</summary>
        public void EditDebonding(PyArg index, PyArg strandIds = default, PyArg lengthFt = default, PyArg lengthIn = default,
                                  PyArg endLengthFt = default, PyArg endLengthIn = default) => Tx(() =>
        {
            var p = Item("Reinforcement.Debonding", index.Value);
            var i = ItemIndex(p);
            var cur = P(G(p));
            var ids = strandIds.Value != null ? CheckIds(strandIds.Value, "edit_debonding") : Lst(cur["StrandIDs"]);
            var taken = Taken("Reinforcement.Debonding", skip: i);
            if (Overlaps(taken, ids)) throw new EbfError($"strands {SortedOverlap(taken, ids)} are debonded by another entry");
            var s = Length(lengthFt.Value, lengthIn.Value, "length", @default: cur["StartDebondingLength"]);
            var e = Length(endLengthFt.Value, endLengthIn.Value, "end_length", @default: cur["EndDebondingLength"]);
            DebondLengths(s, e);
            S(p + ".StartDebondingLength", s);
            S(p + ".EndDebondingLength", e);
            S(p + ".StrandIDs", ids);
        });

        /// <summary>Remove one debonding entry.</summary>
        public void RemoveDebonding(PyArg index) => Tx(() => { Doc.Remove(Item("Reinforcement.Debonding", index.Value)); });

        /// <summary>Remove all debonding.</summary>
        public void ClearDebonding() => Tx(() => { Doc.Clear("Reinforcement.Debonding"); });

        // ---- draping

        /// <summary>x stays the value given (a location read from the file keeps its spelling, as in Python).</summary>
        List<(object? x, double h)> DrapePoints(object? x1, object? h1, object? x2, object? h2)
        {
            double L = LengthIn;
            var H = SectionHeightIn();
            var pts = new List<(object? x, object? h)> { (x1, h1) };
            if (x2 != null) pts.Add((x2, h2 ?? h1));
            var out_ = new List<(object?, double)>();
            foreach (var (x, h0) in pts)
            {
                if (!(0 < D(x) && D(x) < L)) throw new EbfError($"hold-down at {Str(x)} in is not inside the {Str(L)} in member");
                var h = Positive(h0, "height_in");
                if (Tn(H) && h >= H!.Value) throw new EbfError($"drape height {Str(h)} in is above the {Str(H.Value)} in section");
                out_.Add((x, h));
            }
            if (out_.Count == 2 && D(out_[1].Item1) <= D(out_[0].Item1)) throw new EbfError("the second hold-down must be after the first");
            return out_;
        }

        void WriteDrape(string p, List<(object? x, double h)> pts, List<object?> ids)
        {
            S(p + ".DrapePoints", (long)pts.Count);
            S(p + ".FirstLocation.Datum", 0L);
            S(p + ".FirstLocation.Location", pts[0].x);
            S(p + ".FirstHeight", pts[0].h);
            S(p + ".FirstPointEnabled", true);
            S(p + ".SecondPointEnabled", pts.Count > 1);
            if (pts.Count > 1)
            {
                S(p + ".SecondLocation.Datum", 0L);
                S(p + ".SecondLocation.Location", pts[1].x);
                S(p + ".SecondHeight", pts[1].h);
            }
            else                                    // as Eriksson saves a one-point drape
            {
                S(p + ".SecondLocation.Datum", 1L);
                S(p + ".SecondLocation.Location", 0.0);
                S(p + ".SecondHeight", 0.0);
            }
            S(p + ".StrandIDs", ids);
        }

        /// <summary>Drape (harp) strands: one or two hold-down points. Returns the entry index.</summary>
        public int AddDrape(PyArg strandIds, PyArg firstHeightIn, PyArg firstFt = default, PyArg firstIn = default,
                            PyArg secondFt = default, PyArg secondIn = default, PyArg secondHeightIn = default) => Tx(() =>
        {
            var ids = CheckIds(strandIds.Value, "add_drape");
            var taken = Taken("Reinforcement.Draping");
            if (Overlaps(taken, ids)) throw new EbfError($"strands {SortedOverlap(taken, ids)} are already draped");
            var pts = DrapePoints(Length(firstFt.Value, firstIn.Value, "first", required: true), firstHeightIn.Value,
                                  Length(secondFt.Value, secondIn.Value, "second"), secondHeightIn.Value);
            var i = Doc.Add("Reinforcement.Draping", typeName: "StrandDraping");
            WriteDrape($"Reinforcement.Draping[{i}]", pts, ids);
            return i;
        });

        /// <summary>Change a drape entry (only what is given changes; onePoint=true drops the second hold-down).</summary>
        public void EditDrape(PyArg index, PyArg strandIds = default, PyArg firstFt = default, PyArg firstIn = default,
                              PyArg firstHeightIn = default, PyArg secondFt = default, PyArg secondIn = default,
                              PyArg secondHeightIn = default, PyArg onePoint = default) => Tx(() =>
        {
            var p = Item("Reinforcement.Draping", index.Value);
            var i = ItemIndex(p);
            var d = P(G(p));
            var L = LengthIn;
            object? At(PyDict loc) => Eq(loc.Get("Datum", 0L), 0L) ? loc["Location"] : L - D(loc["Location"]);
            var ids = strandIds.Value != null ? CheckIds(strandIds.Value, "edit_drape") : Lst(d["StrandIDs"]);
            var taken = Taken("Reinforcement.Draping", skip: i);
            if (Overlaps(taken, ids)) throw new EbfError($"strands {SortedOverlap(taken, ids)} are draped by another entry");
            var x1 = Length(firstFt.Value, firstIn.Value, "first", @default: At(P(d["FirstLocation"])));
            var h1 = firstHeightIn.Value != null ? firstHeightIn.Value : d["FirstHeight"];
            var two = D(d["DrapePoints"]) > 1;
            var x2 = Length(secondFt.Value, secondIn.Value, "second", @default: two ? At(P(d["SecondLocation"])) : null);
            var h2 = secondHeightIn.Value != null ? secondHeightIn.Value : (two ? d["SecondHeight"] : null);
            if (T(onePoint.Or(false))) { x2 = null; h2 = null; }
            WriteDrape(p, DrapePoints(x1, h1, x2, h2), ids);
        });

        /// <summary>Remove one drape entry.</summary>
        public void RemoveDrape(PyArg index) => Tx(() => { Doc.Remove(Item("Reinforcement.Draping", index.Value)); });
    }
}
