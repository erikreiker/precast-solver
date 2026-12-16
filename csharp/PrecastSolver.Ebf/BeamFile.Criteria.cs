// beam.py: design criteria - load combinations, allowable stresses, phi factors, losses, project text.
using System;
using System.Collections.Generic;
using System.Linq;
using static PrecastSolver.Ebf.Beam;

namespace PrecastSolver.Ebf
{
    public sealed partial class BeamFile
    {
        static string ComboList(object? kind)
        {
            var k = kind as string;
            if (k == "service") return "DesignCriteria.ServiceCombinations";
            if (k == "strength") return "DesignCriteria.StrengthCombinations";
            throw new EbfError("kind must be 'service' or 'strength'");
        }

        int ComboIndex(string lst, object? index, object? label)
        {
            if (label != null)
            {
                var items = Lst(G(lst));
                for (int i = 0; i < items.Count; i++)
                    if (Eq(P(items[i]).Get("Label"), label)) return i;
                throw new EbfError($"no combination labelled {Repr(label)} in {lst}");
            }
            if (index == null) throw new EbfError("give index or label");
            return ItemIndex(Item(lst, index));
        }

        static PyDict Factors(object? factors)
        {
            var out_ = new PyDict();
            if (factors == null) return out_;
            if (!(factors is PyDict fd)) throw new EbfError("factors must be an object of factor name -> value");
            foreach (var kv in fd)
            {
                if (!ComboFactors.Contains(kv.Key))
                    throw new EbfError($"unknown load factor {PyV.ReprStr(kv.Key)}; valid: {ListRepr(ComboFactors)}");
                out_[kv.Key] = Range(kv.Value, kv.Key, -2.0, 3.0);
            }
            return out_;
        }

        /// <summary>Add a load combination; factors not given are 0. Returns its index.</summary>
        public int AddLoadCombination(PyArg kind, PyArg label, PyArg factors, PyArg include = default) => Tx(() =>
        {
            var lst = ComboList(kind.Value);
            var f = Factors(factors.Value);
            if (Lst(G(lst)).Any(c => Eq(P(c).Get("Label"), Str(label.Value))))
                throw new EbfError($"a {Str(kind.Value)} combination labelled {Repr(label.Value)} already exists");
            var i = Doc.Add(lst, typeName: "LoadCombination");
            var p = $"{lst}[{i}]";
            foreach (var k in ComboFactors)
                if (Doc.Exists($"{p}.{k}")) S($"{p}.{k}", f.Get(k, 0.0));
            S(p + ".Label", Str(label.Value));
            S(p + ".IncludeCombination", T(include.Or(true)));
            return i;
        });

        /// <summary>Change a load combination's factors, label or include flag (find it by index or label).</summary>
        public void EditLoadCombination(PyArg kind, PyArg index = default, PyArg label = default, PyArg factors = default,
                                        PyArg include = default, PyArg newLabel = default) => Tx(() =>
        {
            var lst = ComboList(kind.Value);
            var p = $"{lst}[{ComboIndex(lst, index.Value, label.Value)}]";
            var f = Factors(factors.Value);
            foreach (var kv in f) S($"{p}.{kv.Key}", kv.Value);
            if (include.Value != null) S(p + ".IncludeCombination", T(include.Value));
            if (newLabel.Value != null) S(p + ".Label", Str(newLabel.Value));
        });

        /// <summary>Remove a load combination (by index or label).</summary>
        public void RemoveLoadCombination(PyArg kind, PyArg index = default, PyArg label = default) => Tx(() =>
        {
            var lst = ComboList(kind.Value);
            Doc.Remove($"{lst}[{ComboIndex(lst, index.Value, label.Value)}]");
        });

        /// <summary>Allowable concrete stresses (ACI 318 / PCI; only those given change).</summary>
        public void SetAllowableStresses(PyArg serviceCompressionSustained = default, PyArg serviceCompressionTotal = default,
                                         PyArg serviceTensionClassU = default, PyArg serviceTensionClassC = default,
                                         PyArg transferCompressionEnds = default, PyArg transferCompressionOther = default,
                                         PyArg transferTensionEnds = default, PyArg transferTensionOther = default,
                                         PyArg transferSupport = default, PyArg transferEndZone = default,
                                         PyArg deflectionLimit = default, PyArg liveLoadDeflectionLimit = default) => Tx(() =>
        {
            const string sr = "DesignCriteria.ServiceabilityRequirements.";
            var vals = new List<(string, object)>();
            foreach (var (v, f, lo, hi) in new[]
            {
                (serviceCompressionSustained.Value, "Service.CompressionSustainedLoad", 0.2, 0.8),
                (serviceCompressionTotal.Value, "Service.CompressionTotalLoad", 0.2, 0.8),
                (serviceTensionClassU.Value, "Service.TensionClassULimit", 0.0, 15.0),
                (serviceTensionClassC.Value, "Service.TensionClassCLimit", 0.0, 15.0),
                (transferCompressionEnds.Value, "Transfer.CompressionEndOfSimplySuported", 0.2, 0.8),
                (transferCompressionOther.Value, "Transfer.CompressionAllOtherLocations", 0.2, 0.8),
                (transferTensionEnds.Value, "Transfer.TensionEndOfSimplySuported", 0.0, 15.0),
                (transferTensionOther.Value, "Transfer.TensionAllOtherLocations", 0.0, 15.0),
                (deflectionLimit.Value, "DeflectionLimit", 60.0, 2000.0),
                (liveLoadDeflectionLimit.Value, "LLDeflectionLimit", 60.0, 2000.0),
            })
            {
                if (v != null)
                {
                    var parts = f.Split('.');
                    vals.Add((sr + f, Range(v, parts[parts.Length - 1], lo, hi)));
                }
            }
            foreach (var (v, f, table, name) in new[]
            {
                (transferSupport.Value, "Transfer.SupportType", TransferSupport, "transfer_support"),
                (transferEndZone.Value, "Transfer.EndZoneLength", TransferEndZone, "transfer_end_zone"),
            })
            {
                if (v != null)
                {
                    if (!LowerGet(table, v, out var e)) throw new EbfError($"{name} must be one of {ListRepr(table.Keys)}");
                    vals.Add((sr + f, e));
                }
            }
            foreach (var (p, v) in vals) S(p, v);
        });

        /// <summary>Strength reduction (phi) factors; only those given change.</summary>
        public void SetResistanceFactors(PyArg tension = default, PyArg compression = default, PyArg shear = default,
                                         PyArg torsion = default) => Tx(() =>
        {
            const string rf = "DesignCriteria.ResistanceFactors.";
            var vals = new List<(string, double)>();
            foreach (var (v, f) in new[] { (tension.Value, "Tension"), (compression.Value, "Compression"), (shear.Value, "Shear"), (torsion.Value, "Torsion") })
                if (v != null) vals.Add((rf + f, Range(v, f.ToLowerInvariant(), 0.5, 1.0)));
            foreach (var (p, v) in vals) S(p, v);
        });

        /// <summary>Prestress loss parameters (only those given change).</summary>
        public void SetLosses(PyArg method = default, PyArg initial = default, PyArg final = default, PyArg humidityPct = default,
                              PyArg releaseDays = default, PyArg loadingDays = default, PyArg cure = default,
                              PyArg everywhere = default) => Tx(() =>
        {
            const string lp = "DesignCriteria.LossParameters.";
            var vals = new List<(string, object)>();
            if (method.Value != null)
            {
                if (!LowerGet(LossMethods, method.Value, out var m)) throw new EbfError($"method must be one of {ListRepr(LossMethods.Keys)}");
                vals.Add(("LossMethod", m));
            }
            foreach (var (v, f, nm, lo, hi) in new[]
            {
                (initial.Value, "ManualInitialLosses", "initial", 0.0, 0.5),
                (final.Value, "ManualFinalLosses", "final", 0.0, 0.5),
                (humidityPct.Value, "Humidity", "humidity_pct", 0.0, 100.0),
                (releaseDays.Value, "TimeAtStripping", "release_days", 0.01, 60.0),
                (loadingDays.Value, "TimeAtLoading", "loading_days", 0.1, 3650.0),
            })
                if (v != null) vals.Add((f, Range(v, nm, lo, hi)));
            if (cure.Value != null)
            {
                if (!LowerGet(CureMethods, cure.Value, out var c)) throw new EbfError($"cure must be one of {ListRepr(CureMethods.Keys)}");
                vals.Add(("CureMethod", c));
            }
            if (everywhere.Value != null) vals.Add(("LossLocations", T(everywhere.Value) ? 1L : 0L));
            foreach (var (f, v) in vals) S(lp + f, v);
        });

        /// <summary>Title-block / project text (design number, job number, ...).</summary>
        public void SetProjectInfo(PyArg fields) => Tx(() =>
        {
            var fs = fields.Value;
            if (!(fs is PyDict fd))
            {
                // `for k in fields` iterates a list's items or a string's characters before `.items()` fails
                IEnumerable<object?>? items = fs is List<object?> fl ? fl
                    : fs is string str ? str.Select(ch => (object?)ch.ToString()) : null;
                if (items == null) throw new PyTypeError($"'{PyV.TypeName(fs)}' object is not iterable");
                foreach (var k in items)
                {
                    if (k is PyDict || k is List<object?>) throw new PyTypeError($"unhashable type: '{PyV.TypeName(k)}'");
                    if (!(k is string ks && ProjectFields.Has(ks))) throw new EbfError($"unknown project field {Repr(k)}; valid: {ListRepr(ProjectFields.Keys)}");
                }
                throw new PyAttributeError($"'{PyV.TypeName(fs)}' object has no attribute 'items'");
            }
            foreach (var k in fd.Keys)
                if (!ProjectFields.Has(k)) throw new EbfError($"unknown project field {PyV.ReprStr(k)}; valid: {ListRepr(ProjectFields.Keys)}");
            foreach (var kv in fd) S("DesignCriteria.Properties." + ProjectFields[kv.Key], Str(kv.Value));
        });
    }
}
