// Port of dt_solver/solver.py module functions checks(res), _defl_detail, _no_chamfer and class CheckRow.
// Line-by-line translation; see csharp/PORTING.md.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PrecastSolver.Checks;

namespace PrecastSolver
{
    public static partial class Solver
    {
        /// <summary>Every pass/fail check of a run: list of (name, ok, detail). Shear above 1.0 is not a failure
        /// (stirrups required) unless Vs exceeds the section limit.</summary>
        public static List<CheckRow> Checks(PyDict res)
        {
            var s = ((StageResult)res["inplace"]!).Summary;
            var output = new List<CheckRow>();
            foreach (var key in new[] { "transfer", "stripping", "transportation", "erection", "construction" })
            {
                if (!res.Has(key))
                    continue;
                var r = ((StageResult)res[key]!).Summary;
                // PY-NOTE: r.get("tension_ok", <default>) evaluates the default first (KeyError if the keys are missing)
                bool tDefault = r.D("max_tension_psi") <= r.D("tension_limit_psi");
                bool t_ok = r.Has("tension_ok") ? Py.Truthy(r["tension_ok"]) : tDefault;
                bool over = r.D("max_tension_psi") > r.D("tension_limit_psi");
                string note = "";
                if (over && t_ok)
                    note = $" - carried by bonded reinforcement ({Py.F(r["As_req_max"], ".2f")} in2 required)";
                else if (!t_ok)
                    note = $" - bonded reinforcement required: {Py.F(r.Get("As_req_at_short", (object)0L), ".2f")} in2, "
                           + $"{Py.F(r.Get("As_prov_at_req", (object)0L), ".2f")} in2 provided (ACI 24.5.3.2.1)";
                output.Add(new CheckRow($"{key} tension", t_ok,
                    $"{Py.F(r["max_tension_psi"], ".0f")} / {Py.F(r["tension_limit_psi"], ".0f")} psi" + note));
                output.Add(new CheckRow($"{key} compression", r.D("max_compression_psi") <= r.D("compression_limit_psi"),
                    $"{Py.F(r["max_compression_psi"], ".0f")} / {Py.F(r["compression_limit_psi"], ".0f")} psi"));
            }
            output.Add(new CheckRow("flexure", s.D("flexure_util") <= 1.0, $"Mu/phiMn {Py.F(s["flexure_util"], ".3f")}"));
            output.Add(new CheckRow("1.2 Mcr", Py.Truthy(s.Get("mcr_ok", true)), $"1.2Mcr {Py.F(1.2 * s.D("Mcr_mid") / 12000, ".1f")} kip-ft"));
            output.Add(new CheckRow("shear section", Py.Truthy(s.Get("shear_section_ok", true)), "Vs,req <= 8 sqrt(f'c) bw d"));
            if (s.Has("torsion_no_core_at_xr"))
                output.Add(new CheckRow("torsion: closed-tie core", false,
                    "no closed-tie core (web too thin for the cover) where torsion design is required, "
                    + $"x/L {Py.F(s["torsion_no_core_at_xr"], ".3f")}"));
            if (s.Has("torsion_section_ok"))
            {
                var basis = s.Get("torsion_section_basis", "ACI") as string;
                string tail = basis == "ACI" ? "ACI 22.7.7.1)" : basis == "Slender" ? "slender spandrel Tu <= Tu,max)"
                    : "Zia-Hsu Tu <= phi Tn,max)";
                bool tok = Py.Truthy(s["torsion_section_ok"]);
                output.Add(new CheckRow("shear + torsion section (" + tail,
                    tok,
                    (s.D("torsion_section_ratio") < 99 ? $"ratio {Py.F(s["torsion_section_ratio"], ".2f")}" : "no torsion capacity (sum x2y = 0)")
                    + $" at x/L {Py.F(s["torsion_section_at_xr"], ".3f")}"
                    + (tok ? "" : " - section too small for shear + torsion: enlarge")));
            }
            if (Py.Truthy(s.Get("crack_control_required")))   // Class C: a detailing limit to meet (status "required", not a pass)
                output.Add(new CheckRow("crack control (ACI 24.3.2)", true,
                    $"bonded reinforcement spacing <= {Py.F(s["crack_spacing_max_in"], ".2f")} in at x/L "
                    + $"{Py.F(s["crack_spacing_at_xr"], ".3f")}", status: "required",
                    required: new PyDict { ["bonded steel spacing max (in)"] = s["crack_spacing_max_in"] }));
            if (s.Has("dap_zone_util"))   // thin-webbed dapped ends: the stirrups alone carry Vu / phi there
                output.Add(new CheckRow("shear at thin-webbed dap (Vs = Vu/phi over dap length + 2h)", s.D("dap_zone_util") <= 1.0,
                    $"Vs req {Py.F(s.D("dap_zone_Vs_req") / 1000, ".1f")} kip"
                    + (Py.Truthy(s.Get("dap_zone_Vs_prov"))
                        ? $", provided Vs {Py.F(s.D("dap_zone_Vs_prov") / 1000, ".1f")} kip (phiVn {Py.F(s.D("dap_zone_phiVn") / 1000, ".1f")} kip)"
                        : "")
                    + $", util {Py.F(s["dap_zone_util"], ".3f")}"));
            if (s.Has("av_min_ok"))   // stirrups provided: check them (otherwise Av required is reported)
            {
                output.Add(new CheckRow("shear (stirrups provided)", s.D("shear_util") <= 1.0, $"Vu/phiVn {Py.F(s["shear_util"], ".3f")}"));
                output.Add(new CheckRow("minimum shear reinforcement", Py.Truthy(s["av_min_ok"]), "Av >= Av,min (ACI 9.6.3)"));
            }
            output.Add(new CheckRow("service class", s.S("service_class") != "C" || s.D("delta_fps_psi", 0.0) <= 36000,
                $"Class {Py.Str(s["service_class"])}"));
            output.Add(new CheckRow("compression", s.D("fc_total_psi") <= s.D("fc_total_limit_psi") && s.D("fc_sust_psi") <= s.D("fc_sust_limit_psi"),
                $"{Py.F(s["fc_total_psi"], ".0f")} / {Py.F(s["fc_total_limit_psi"], ".0f")} psi"));
            if (s.Has("topping_fc_total_psi"))   // composite topping: the top of the topping against its own f'c
                output.Add(new CheckRow("topping compression",
                    s.D("topping_fc_total_psi") <= s.D("topping_fc_total_limit_psi")
                    && s.D("topping_fc_sust_psi") <= s.D("topping_fc_sust_limit_psi"),
                    $"total {Py.F(s["topping_fc_total_psi"], ".0f")} / {Py.F(s["topping_fc_total_limit_psi"], ".0f")} psi, sustained "
                    + $"{Py.F(s["topping_fc_sust_psi"], ".0f")} / {Py.F(s["topping_fc_sust_limit_psi"], ".0f")} psi"));
            output.Add(new CheckRow("live deflection", s.D("defl_live_ratio", 0.0) <= 1.0, DeflDetail(s, "live")));
            output.Add(new CheckRow("total deflection", s.D("defl_total_ratio", 0.0) <= 1.0, DeflDetail(s, "total")));
            if (s.Has("hs_check"))   // horizontal shear (ACI 16.4): ties required / beyond the shear-friction limit
            {
                var hc = (PyDict)s["hs_check"]!;
                bool req = hc.Get("status") as string == "ties required";
                output.Add(new CheckRow("horizontal shear (ACI 16.4)", Py.Truthy(hc["ok"]), Py.Str(hc["detail"]),
                    status: req ? "required" : null,
                    required: req ? new PyDict { ["horizontal shear ties Av (in²/ft)"] = s["hs_Av_req_max_ft"] } : null));
            }
            if (Py.Truthy(res.Get("extras")))
                output.AddRange(CheckModules.CheckRows(res));
            return output;
        }

        /// <summary>Deflection check detail: value and allowable at the same (governing) point.</summary>
        public static string DeflDetail(PyDict s, string kind)
        {
            var dflt = s[$"defl_{kind}_in"];   // evaluated first, as Python's s.get(k, s[...])
            double v = Py.ToDouble(s.Get($"defl_{kind}_check_in", dflt));
            var x = s.Get($"defl_{kind}_check_x_in");
            string where = x != null ? $" at {Py.F(Py.ToDouble(x) / 12, ".1f")} ft" : "";
            return $"{Py.F(Math.Abs(v), ".2f")} in down{where} (allow {Py.F(s[$"defl_{kind}_allow_in"], ".2f")} in)";
        }

        /// <summary>dataclasses.replace(shape, chamfer_stem_flange=0.0, chamfer_stem_bottom=0.0)</summary>
        public static DoubleTeeShape NoChamfer(DoubleTeeShape shape)
        {
            var s = (DoubleTeeShape)shape.Clone();
            s.ChamferStemFlange = 0.0;
            s.ChamferStemBottom = 0.0;
            return s;
        }
    }

    /// <summary>(name, ok, detail) -- unpacks as the plain 3-tuple -- carrying util, status ('required': a design
    /// requirement, reinforcement to provide, not a plain pass) and the reinforcement required (as
    /// dt_solver.checks.dap.CheckRow).</summary>
    public sealed class CheckRow : IPyJson, IReadOnlyList<object?>
    {
        public string Name { get; }
        public bool Ok { get; }
        public string Detail { get; }
        public double? Util { get; set; }
        public string? Status { get; set; }
        public PyDict? Required { get; set; }

        public CheckRow(string name, bool ok, string detail, double? util = null, string? status = null, PyDict? required = null)
        {
            Name = name; Ok = ok; Detail = detail; Util = util; Status = status; Required = required;
        }

        /// <summary>row[0..2] (negative indexes as Python).</summary>
        public object? this[int i]
        {
            get
            {
                int j = i < 0 ? i + 3 : i;
                switch (j)
                {
                    case 0: return Name;
                    case 1: return Ok;
                    case 2: return Detail;
                    default: throw new PyIndexError("tuple index out of range");
                }
            }
        }

        public int Count => 3;

        public void Deconstruct(out string name, out bool ok, out string detail)
        {
            name = Name; ok = Ok; detail = Detail;
        }

        public PyDict AsDict() => new PyDict
        {
            ["name"] = Name, ["ok"] = Ok, ["detail"] = Detail, ["util"] = Util, ["status"] = Status, ["required"] = Required,
        };

        /// <summary>json.dumps of the tuple: [name, ok, detail].</summary>
        public object? ToPy() => new List<object?> { Name, Ok, Detail };

        public IEnumerator<object?> GetEnumerator() { yield return Name; yield return Ok; yield return Detail; }
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public override string ToString() => Py.Repr(new List<object?> { Name, Ok, Detail }).Replace("[", "(").Replace("]", ")");
    }

    /// <summary>Private helpers of the SOLVER-B half of the solver port (Python list / tuple semantics).</summary>
    internal static class SolverB
    {
        /// <summary>A per-strand list of doubles stored in a result dict (List&lt;double&gt;, double[], List&lt;object&gt;).</summary>
        public static List<double> Dl(object? o)
        {
            switch (o)
            {
                case List<double> l: return l;
                case IEnumerable<double> e: return e.ToList();
                case IEnumerable e2:
                    var r = new List<double>();
                    foreach (var v in e2) r.Add(Py.ToDouble(v));
                    return r;
                case null: throw new PyTypeError("'NoneType' object is not iterable");
                default: throw new PyTypeError($"'{Py.PyTypeName(o)}' object is not iterable");
            }
        }

        /// <summary>A list of row dicts stored as a dict value.</summary>
        public static List<PyDict> Rows(object? o)
        {
            switch (o)
            {
                case List<PyDict> l: return l;
                case IEnumerable e: return e.Cast<PyDict>().ToList();
                default: throw new PyTypeError($"'{Py.PyTypeName(o)}' object is not iterable");
            }
        }

        /// <summary>Python tuple a &gt; b (same length): the first unequal items decide.</summary>
        public static bool TupleGt(double[] a, double[] b)
        {
            int n = Math.Min(a.Length, b.Length);
            for (int i = 0; i < n; i++)
            {
                if (a[i] == b[i]) continue;
                return a[i] > b[i];
            }
            return a.Length > b.Length;
        }

        /// <summary>Python max() over tuples (lexicographic, first of equals kept); dflt as max(..., default=).</summary>
        public static double[] MaxTuple(IEnumerable<double[]> xs, double[]? dflt = null)
        {
            double[]? best = null;
            foreach (var x in xs)
                if (best == null || TupleGt(x, best)) best = x;
            if (best == null)
            {
                if (dflt != null) return dflt;
                throw new PyValueError("max() arg is an empty sequence");
            }
            return best;
        }

        /// <summary>Python max(xs, key=lambda t: (a, b, ...)): first of equal keys kept.</summary>
        public static T MaxByKey<T>(IEnumerable<T> xs, Func<T, double[]> key)
        {
            bool any = false; T best = default!; double[] bk = Array.Empty<double>();
            foreach (var x in xs)
            {
                var k = key(x);
                if (!any || TupleGt(k, bk)) { best = x; bk = k; any = true; }
            }
            if (!any) throw new PyValueError("max() arg is an empty sequence");
            return best;
        }

        /// <summary>A stored 2-tuple (ValueTuple, list or array) as double[].</summary>
        public static double[] TupleToArray(object? o)
        {
            switch (o)
            {
                case ValueTuple<double, double> t: return new[] { t.Item1, t.Item2 };
                case double[] a: return a;
                default: return Dl(o).ToArray();
            }
        }
    }
}
