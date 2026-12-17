// Port of dt_solver/solver.py, class DoubleTeeSolver (part 1, SOLVER-A): release / handling stages and the
// deflection helpers they use (_ps_curvature, _nearest, _load_curvature, handling_camber). See csharp/PORTING.md.
using System;
using System.Collections.Generic;
using System.Linq;

namespace PrecastSolver
{
    public partial class DoubleTeeSolver
    {
        // ------------------------------------------------------------ release / handling stages

        public StageResult HandlingStage(string stage, double multiplier)
        {
            var beam = BeamFor(stage);
            var ps = PrestressState(stage, beam);
            var sw = CaseLoading("SW").Scaled(multiplier);
            if (stage == "construction")
            {
                // erected on the bearings, topping and non-composite dead load on the bare tee
                sw = sw + CaseLoading("Dt") + CaseLoading("Dnc");
            }
            var con = Dt.Concrete;
            bool release = stage == "transfer" || stage == "stripping";
            double fci = release ? con.Fci : con.Fc;
            // Eriksson analyses release and the handling stages with the initial concrete (lambda_rules)
            double lam = LamLimit(initial: stage != "construction");
            var c = C;
            var rows = new List<PyDict>();
            int n = Math.Min(Xr.Count, ps.Count);
            for (int k = 0; k < n; k++)
            {
                double r = Xr[k];
                var st = ps[k];
                double x = st.D("x");
                double P = st.D("P"), ycg = st.D("ycg");
                var (V, M) = beam.VM(sw, x, Side(x));
                var (fb, ft, _) = Stresses(x, P, ycg, M, 0.0, false);
                bool endZone = PMin(x, L - x) <= Py.Max((List<double>)st["lt"]!) + 1e-9;
                double tenLim, compLim;
                if (release)
                {
                    tenLim = (endZone ? c.TransferTensionEnd : c.TransferTension) * lam * Math.Sqrt(fci);
                    compLim = (endZone ? c.TransferCompressionEnd : c.TransferCompression) * fci;
                }
                else
                {
                    // handling after release and the construction stage: service limits (ACI 24.5.2 / 24.5.4)
                    tenLim = c.ClassU * lam * Math.Sqrt(fci);
                    compLim = c.ServiceCompTotal * fci;
                }
                double tension = PMax(PMax(0.0, fb), ft);
                double asReq = 0.0, asProv = 0.0;
                if (release && (Dt.Bars.Count > 0 || tension > tenLim))
                {
                    (asReq, asProv) = ReleaseSteel(x, StressPlane(x, P, ycg, M), fci);
                    asReq = tension > tenLim ? asReq : 0.0;   // required only beyond the limit, as Eriksson
                }
                var row = new PyDict();
                row["As_req"] = asReq;
                row["As_prov"] = asProv;
                row["tension_ok"] = tension <= tenLim || (asReq > 0 && asProv >= asReq);
                row["x"] = x;
                row["xr"] = r;
                row["M"] = M;
                row["V"] = V;
                row["P"] = st["P"];
                row["fse"] = st["fse"];
                row["lt"] = st["lt_mean"];
                foreach (var kv in (PyDict)st["losses"]!)
                    row["loss_" + kv.Key] = kv.Value;
                row["f_bot"] = fb;
                row["f_top"] = ft;
                row["tension"] = PMax(PMax(0.0, fb), ft);
                row["compression"] = PMax(PMax(0.0, -fb), -ft);
                row["tension_limit"] = tenLim;
                row["compression_limit"] = compLim;
                rows.Add(row);
            }
            var res = new StageResult(stage, rows);
            var worstT = Solver.NearMax(rows, p => Py.Div(p.D("tension"), p.D("tension_limit")));
            var worstC = Solver.NearMax(rows, p => Py.Div(p.D("compression"), p.D("compression_limit")));
            res.Summary = new PyDict
            {
                ["max_tension_psi"] = worstT["tension"],
                ["tension_limit_psi"] = worstT["tension_limit"],
                ["tension_at_xr"] = worstT["xr"],
                ["max_compression_psi"] = worstC["compression"],
                ["compression_limit_psi"] = worstC["compression_limit"],
                ["compression_at_xr"] = worstC["xr"],
                ["tension_ok"] = rows.All(p => (bool)p["tension_ok"]!),
                ["As_req_max"] = Py.Max(rows.Select(p => p.D("As_req"))),
            };
            var short_ = Py.MaxBy(rows, p => p.D("As_req") - p.D("As_prov"));
            res.Summary["As_prov_at_req"] = short_["As_prov"];
            res.Summary["As_req_at_short"] = short_["As_req"];
            if (!(bool)res.Summary["tension_ok"]!)
                res.Messages.Add($"{stage}: tension {Py.F(worstT.D("tension"), ".0f")} psi exceeds {Py.F(worstT.D("tension_limit"), ".0f")} psi; " +
                                 $"bonded reinforcement {Py.F(short_.D("As_req"), ".2f")} in2 required, {Py.F(short_.D("As_prov"), ".2f")} in2 " +
                                 $"developed at x/L = {Py.F(short_.D("xr"), ".3f")} (ACI 24.5.3.2.1)");
            else if (worstT.D("tension") > worstT.D("tension_limit"))
                res.Messages.Add($"{stage}: tension {Py.F(worstT.D("tension"), ".0f")} psi exceeds {Py.F(worstT.D("tension_limit"), ".0f")} psi; " +
                                 "carried by the bonded reinforcement provided");
            if (worstC.D("compression") > worstC.D("compression_limit"))
                res.Messages.Add($"{stage}: compression {Py.F(worstC.D("compression"), ".0f")} psi exceeds {Py.F(worstC.D("compression_limit"), ".0f")} psi");
            res.Deflection = HandlingCamber(stage, beam, ps, multiplier);
            return res;
        }

        // ------------------------------------------------------------ deflections

        /// <summary>Deflection at x from a curvature function: integrated along the member ("exact", default)
        /// or, with criteria.deflection_integration = "stations" (Eriksson Beam, .ebf imports), from the
        /// curvatures at the analysis stations by the trapezoidal rule (SimpleBeam.deflection_stations) -
        /// for the in-place deflections (inplace=True) at the in-place stage's own stations only
        /// (self.inplace_xr where given: a transfer-stage point such as an end debond point is not one of
        /// them; README item 22).</summary>
        internal double Deflect(SimpleBeam beam, Func<double, double> curvature, double x, bool inplace = false)
        {
            if (C.DeflectionIntegration == "stations")
            {
                var xs = DeflectStations(inplace);
                return beam.DeflectionStations(xs, xs.Select(curvature).ToList(), x);
            }
            return beam.Deflection(curvature, x);
        }

        /// <summary>_deflect with a list of points.</summary>
        internal List<double> Deflect(SimpleBeam beam, Func<double, double> curvature, IList<double> x, bool inplace = false)
        {
            if (C.DeflectionIntegration == "stations")
            {
                var xs = DeflectStations(inplace);
                return beam.DeflectionStations(xs, xs.Select(curvature).ToList(), x);
            }
            return beam.Deflection(curvature, x);
        }

        /// <summary>[r * L for i, r in enumerate(self.xr) if not inplace or self._in_place_station(i)]</summary>
        List<double> DeflectStations(bool inplace)
        {
            var xs = new List<double>();
            for (int i = 0; i < Xr.Count; i++)
                if (!inplace || InPlaceStation(i))
                    xs.Add(Xr[i] * L);
            return xs;
        }

        internal Func<double, double> PsCurvature(List<PyDict> ps, double E)
        {
            return x =>
            {
                int j = Nearest(x);
                // recompute force exactly at x with the stage's fse/lt (the deflections' fse: prestress_state)
                var st = ps[j];
                var fse_i = (List<double>)(st.Has("fse_defl_i") ? st["fse_defl_i"] : st["fse_i"])!;
                var lt = (List<double>)st["lt"]!;
                var (P, ycg) = StrandForce(x, fse_i, lt);
                var nc = SectionAt(x).Item1;
                var u = nc.U;
                if (u != null && P != 0)
                {
                    // lateral strand eccentricity couples into vertical curvature through Izy
                    return u.Curvature(P, StrandXcg(x, lt), ycg, 0.0, E);
                }
                return -P * (nc.Yb - ycg) / (E * nc.I);
            };
        }

        /// <summary>Index of the analysis station nearest to x (self._nearest).</summary>
        public int Nearest(double x)
        {
            double r = x / L;
            double best = 9;
            int bi = 0;
            for (int i = 0; i < Xr.Count; i++)
            {
                double v = Xr[i];
                if (Math.Abs(v - r) < best)
                {
                    best = Math.Abs(v - r);
                    bi = i;
                }
            }
            return bi;
        }

        internal Func<double, double> LoadCurvature(SimpleBeam beam, Loading loading, double E, bool composite = false)
        {
            return x =>
            {
                var sec = SectionAt(x);
                double I = composite ? sec.Item2.I : sec.Item1.I;
                return beam.VM(loading, x).Item2 / (E * I);
            };
        }

        public PyDict HandlingCamber(string stage, SimpleBeam beam, List<PyDict> ps, double multiplier)
        {
            double mid = L / 2;
            var k_ps = PsCurvature(ps, Eci);
            var sw = CaseLoading("SW").Scaled(multiplier);
            double d_ps = Deflect(beam, k_ps, mid);
            double d_sw = Deflect(beam, LoadCurvature(beam, sw, Eci), mid);
            return PyDict.Of("ps_in", d_ps, "sw_in", d_sw, "net_in", d_ps + d_sw);
        }
    }
}
