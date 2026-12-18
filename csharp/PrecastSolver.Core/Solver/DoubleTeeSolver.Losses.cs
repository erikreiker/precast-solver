// Port of dt_solver/solver.py, class DoubleTeeSolver (part 1, SOLVER-A): prestress losses, stage beams,
// prestress state along the member, fibre stresses and release steel. See csharp/PORTING.md.
using System;
using System.Collections.Generic;
using System.Linq;

namespace PrecastSolver
{
    public partial class DoubleTeeSolver
    {
        // ------------------------------------------------------------ losses (PCI Design Handbook / Zia et al.)

        /// <summary>Area-weighted jacking stress (the single value when all strands share one pull).</summary>
        public double Fpj()
        {
            double A = Dt.Aps;
            if (A == 0) return 0.0;
            double s = 0;
            int n = Math.Min(Dt.Strands.Count, FpjI.Count);
            for (int i = 0; i < n; i++) s += Dt.Strands[i].Area * FpjI[i];
            return s / A;
        }

        /// <summary>Low-relaxation C, Kre and J: the strand's own type, or always (Eriksson, .ebf imports).</summary>
        internal bool LowRelaxationConstants() => Dt.StrandSteel.LowRelaxation || C.Losses.RelaxationConstants == "eriksson";

        public double RelaxationC(double? r = null)
        {
            double rr = r ?? Dt.StrandSteel.Pull;
            if (LowRelaxationConstants())
                return rr >= 0.54 ? rr / 0.21 * (rr / 0.9 - 0.55) : rr / 4.25;
            return rr >= 0.54 ? rr / 0.19 * (rr / 0.85 - 0.55) : rr / 3.4;
        }

        /// <summary>Concrete stress at the strand cg just after transfer (Kcir applied to prestress terms).</summary>
        public double Fcir(double x, double Mg)
        {
            var lo = C.Losses;
            var (P, ycg) = StrandForce(x, FpjI, LtRef);
            if (P <= 0)
                return 0.0;
            var nc = SectionAt(x).Item1;
            var u = nc.U;
            if (u != null)
            {
                double xcg = StrandXcg(x, LtRef);
                return -u.Sigma(P, xcg, ycg, Mg, new List<(double, double)> { (xcg, ycg) }, kp: lo.Kcir)[0];
            }
            double e = nc.Yb - ycg;
            return lo.Kcir * (P / nc.A + P * e * e / nc.I) - Mg * e / nc.I;
        }

        /// <summary>Lateral position of the bonded strand centroid at x (for unsymmetric sections).</summary>
        public double StrandXcg(double x, IList<double> lt)
        {
            double A = 0.0, Ax = 0.0;
            int n = Math.Min(Dt.Strands.Count, lt.Count);
            for (int i = 0; i < n; i++)
            {
                var s = Dt.Strands[i];
                double f = BondFraction(s, x, lt[i]);
                if (f > 0)
                {
                    A += s.Area * f;
                    Ax += s.Area * f * s.X;
                }
            }
            return A != 0 ? Ax / A : 0.0;
        }

        /// <summary>Mean jacking ratio fpj / fpu of the strands at x, weighted by area x transferred fraction
        /// (Eriksson's mean for mixed pulls: its relaxation and loss ratio use it; matched point by point
        /// on the spandrel's 0.11 dummy strands, which transfer over a much shorter length).</summary>
        internal double MeanPull(double x)
        {
            var w = new List<double>();
            int n = Math.Min(Dt.Strands.Count, LtRef.Count);
            for (int i = 0; i < n; i++) w.Add(Dt.Strands[i].Area * BondFraction(Dt.Strands[i], x, LtRef[i]));
            if (Py.Sum(w) <= 0)
            {
                double s = 0;
                int m = Math.Min(Dt.Strands.Count, Pulls.Count);
                for (int i = 0; i < m; i++) s += Dt.Strands[i].Area * Pulls[i];
                return Py.Div(s, Dt.Aps);
            }
            double num = 0;
            int k = Math.Min(w.Count, Pulls.Count);
            for (int i = 0; i < k; i++) num += w[i] * Pulls[i];
            return num / Py.Sum(w);
        }

        /// <summary>Mean jacking ratio fpj / fpu of the strands present at x (past their debonding), weighted by
        /// area alone - not by the transferred fraction. With mixed pulls Eriksson's prestress for the
        /// deflections (the camber of every stage) takes its proportional loss as a fraction of this mean
        /// (README item 3 (c)).</summary>
        internal double PresentPull(double x)
        {
            var w = Dt.Strands.Select(s => Present(s, x) ? s.Area : 0.0).ToList();
            if (Py.Sum(w) <= 0)
            {
                double s = 0;
                int m = Math.Min(Dt.Strands.Count, Pulls.Count);
                for (int i = 0; i < m; i++) s += Dt.Strands[i].Area * Pulls[i];
                return Py.Div(s, Dt.Aps);
            }
            double num = 0;
            int k = Math.Min(w.Count, Pulls.Count);
            for (int i = 0; i < k; i++) num += w[i] * Pulls[i];
            return num / Py.Sum(w);
        }

        /// <summary>Mean jacking ratio fpj / fpu of the strands present at x (as _present_pull), each strand counted
        /// once whatever its area: with manual losses and mixed pulls Eriksson's reported loss is the manual
        /// percentage of this mean (README item 3 (d)).</summary>
        internal double CountPresentPull(double x)
        {
            var w = Dt.Strands.Select(s => Present(s, x) ? 1.0 : 0.0).ToList();
            if (Py.Sum(w) <= 0)
                return Py.Sum(Pulls) / Pulls.Count;
            double num = 0;
            int k = Math.Min(w.Count, Pulls.Count);
            for (int i = 0; i < k; i++) num += w[i] * Pulls[i];
            return num / Py.Sum(w);
        }

        /// <summary>criteria.mixed_pull_fse = "proportional" (Eriksson Beam, .ebf imports) with more than one pull.</summary>
        internal bool ProportionalPulls() => C.MixedPullFse == "proportional" && new HashSet<double>(FpjI).Count > 1;

        static readonly string[] LossKeys = { "ES", "CR", "SH", "RE" };

        /// <summary>Loss components (psi) at x for 'transfer', 'construction' or 'final'.</summary>
        public PyDict LossesAt(double x, string stage, double Mg_rel, double Mg_inplace, double Mds_nc, double Mds_c)
        {
            var lo = C.Losses;
            var sp = Dt.StrandSteel;
            double fpj = Fpj();
            if (lo.Method.ToUpperInvariant() == "MANUAL")
            {
                // Eriksson: the initial loss at release (all ES) and through construction, the final value is
                // the total final loss, split 40 % ES, 25 % CR, 25 % SH, 10 % RE; the in-place camber uses
                // fpj - ES - RE as with the PCI method (half the final loss)
                var split = new Dictionary<string, double> { ["ES"] = 0.40, ["CR"] = 0.25, ["SH"] = 0.25, ["RE"] = 0.10 };
                double tl;
                Dictionary<string, double> parts;
                if (stage == "transfer")
                {
                    tl = lo.ManualInitial; parts = new Dictionary<string, double> { ["ES"] = 1.0 };
                }
                else if (stage == "construction")
                {
                    tl = lo.ManualInitial; parts = split;
                }
                else if (stage == "camber")
                {
                    tl = 0.5 * lo.ManualFinal; parts = new Dictionary<string, double> { ["ES"] = 0.8, ["RE"] = 0.2 };
                }
                else
                {
                    tl = lo.ManualFinal; parts = split;
                }
                // every strand loses the percentage of its own jacking stress (TL_i). With mixed pulls and the
                // proportional split (Eriksson, .ebf imports) the loss it reports - and the one the deflections'
                // prestress takes as a fraction of the present mean (prestress_state) - is the percentage of the
                // count-weighted mean jacking stress of the strands present at x (README item 3 (d))
                double fref = ProportionalPulls() ? CountPresentPull(x) * sp.Fpu : fpj;
                var mo = new PyDict();
                foreach (var k in LossKeys)
                    mo[k] = (parts.TryGetValue(k, out var pk) ? pk : 0.0) * tl * fref;
                mo["TL"] = tl * fref;
                mo["fcir"] = 0.0;
                mo["fcds"] = 0.0;
                mo["TL_i"] = FpjI.Select(f => tl * f).ToList();
                mo["ratio"] = tl;
                return mo;
            }
            var (A, _) = BondedAreaCentroid(x, LtRef);
            if (A <= 0)
                return PyDict.Of("ES", 0.0, "CR", 0.0, "SH", 0.0, "RE", 0.0, "TL", 0.0, "fcir", 0.0, "fcds", 0.0,
                                 "TL_i", Enumerable.Repeat(0.0, Dt.Strands.Count).ToList());
            // losses are evaluated at the centroid of the prestress force (matters when pulls differ)
            var (_, ycg) = StrandForce(x, FpjI, LtRef);
            var (nc, cp) = SectionAt(x);
            double e_nc = nc.Yb - ycg;
            double Mg = stage == "transfer" ? Mg_rel : Mg_inplace;
            double fcir = Fcir(x, Mg);
            double ES = lo.Kes * Eps * fcir / Eci;
            double Kre, J;
            if (lo.RelaxationConstants == "eriksson")
            {
                // Eriksson: the 270 ksi low-relaxation constants whatever the strand type and grade
                Kre = 5000.0; J = 0.04;
            }
            else
            {
                if (sp.LowRelaxation) { Kre = 5000.0; J = 0.04; } else { Kre = 20000.0; J = 0.15; }
                if (sp.Fpu < 260000)
                {
                    if (sp.LowRelaxation) { Kre = 4630.0; J = 0.037; } else { Kre = 18500.0; J = 0.14; }
                }
            }
            double SH_final = 8.2e-6 * lo.Ksh * Eps * (1 - 0.06 * VsRatio) * (100 - lo.Humidity);
            List<double> re_i;
            PyDict out_;
            if (stage == "transfer" || stage == "construction")
            {
                double t = stage == "transfer" ? lo.TimeReleaseHr : lo.TimeErectionHr;
                out_ = PyDict.Of("ES", ES, "CR", 0.0, "SH", 0.0, "fcir", fcir, "fcds", 0.0);
                if (lo.EarlyRelaxation == "eriksson")
                {
                    // Eriksson: the PCI relaxation C [Kre - J (SH + CR + ES)] with the losses at the stage -
                    // its ES, a creep term Kcr Eps fcir / E (E = Eci at release, Ec later; no superimposed dead
                    // load) and the final shrinkage - times log10(t) / 5, t in hours (negative below 1 h, as
                    // Eriksson). From 10^5 h on the stage takes the whole relaxation, and its CR and SH too.
                    // Matched point by point (RE exactly linear in ES) at 0.5 h .. 1.2e5 h (README item 1)
                    double E_t = stage == "transfer" ? Eci : Ec;
                    // the release concrete's Kcr at release (README item 23), the member's later
                    double kcr = stage != "transfer" || lo.KcrInitial == null ? lo.Kcr : lo.KcrInitial.Value;
                    double CR_t = PMax(0.0, kcr * Eps / E_t * fcir);
                    bool final_ = t >= 1e5;
                    double frac = final_ ? 1.0 : (t > 0 ? Math.Log10(t) / 5.0 : 0.0);
                    double bse = Kre - J * (SH_final + CR_t + ES);
                    IList<double> rs = lo.RelaxationPull == "average"
                        ? (IList<double>)Enumerable.Repeat(MeanPull(x), Pulls.Count).ToList() : Pulls;
                    re_i = rs.Select(r => PMax(0.0, bse * RelaxationC(r)) * frac).ToList();
                    if (final_)
                    {
                        out_["CR"] = CR_t;
                        out_["SH"] = SH_final;
                    }
                }
                else if (lo.RelaxationPull == "average")
                {
                    // Eriksson (mixed pulls): relaxation at the transfer-weighted mean pull at x, as in place
                    double v = ReTime(MeanPull(x) * sp.Fpu - ES, t);
                    re_i = Enumerable.Repeat(v, Pulls.Count).ToList();
                }
                else
                    re_i = FpjI.Select(f => ReTime(f - ES, t)).ToList();
            }
            else
            {
                var u = nc.U;
                double fcds;
                if (u != null && !HasTopping)
                {
                    double xcg = StrandXcg(x, LtRef);
                    fcds = u.Sigma(0.0, xcg, ycg, Mds_nc + Mds_c, new List<(double, double)> { (xcg, ycg) })[0];
                }
                else
                {
                    fcds = Mds_nc * e_nc / nc.I;
                    if (HasTopping)
                        fcds += Mds_c * (cp.Yb - ycg) / cp.I;
                    else
                        fcds += Mds_c * e_nc / nc.I;
                }
                double ec = Ec;
                double CR = PMax(0.0, lo.Kcr * Eps / ec * (fcir - fcds));
                double SH = SH_final;
                if (lo.RelaxationPull == "average")
                {
                    double r_avg = MeanPull(x);
                    double v = PMax(0.0, (Kre - J * (SH + CR + ES)) * RelaxationC(r_avg));
                    re_i = Enumerable.Repeat(v, Pulls.Count).ToList();
                }
                else
                    re_i = Pulls.Select(r => PMax(0.0, (Kre - J * (SH + CR + ES)) * RelaxationC(r))).ToList();
                out_ = PyDict.Of("ES", ES, "CR", CR, "SH", SH, "fcir", fcir, "fcds", -fcds);
                if (stage == "camber")
                {
                    // prestress Eriksson uses for the in-place camber that the long-time multiplier scales
                    out_["CR"] = 0.0;
                    out_["SH"] = 0.0;
                }
            }
            double common = out_.D("ES") + out_.D("CR") + out_.D("SH");
            out_["TL_i"] = re_i.Select(r => common + r).ToList();
            double Aps = Dt.Aps;
            double sre = 0;
            int nn = Math.Min(Dt.Strands.Count, re_i.Count);
            for (int i = 0; i < nn; i++) sre += Dt.Strands[i].Area * re_i[i];
            out_["RE"] = Py.Div(sre, Aps);
            out_["TL"] = common + out_.D("RE");
            if (ProportionalPulls())
            {
                // the fraction every strand loses (prestress_state's fse_of): TL of the transferred-area mean jacking
                // stress at x - Eriksson's reported loss ratio, which differs from TL / fpj where a strand of
                // another pull is absent or part-way through its transfer length (README item 41)
                out_["ratio"] = Py.Div(out_.D("TL"), MeanPull(x) * Dt.StrandSteel.Fpu);
            }
            return out_;
        }

        /// <summary>Intrinsic relaxation up to time t (Magura et al.), low-relaxation strand.</summary>
        internal double ReTime(double fsi, double t_hr)
        {
            var sp = Dt.StrandSteel;
            double fpy = sp.LowRelaxation ? 0.9 * sp.Fpu : 0.85 * sp.Fpu;
            double k = sp.LowRelaxation ? 45.0 : 10.0;
            double r = fsi / fpy - 0.55;
            if (r <= 0 || t_hr <= 1)
                return 0.0;
            return fsi * Math.Log10(t_hr) / k * r;
        }

        // ------------------------------------------------------------ stage helpers

        public SimpleBeam BeamFor(string stage)
        {
            var dt = Dt;
            if (stage == "transfer" || stage == "stripping" || stage == "transportation" || stage == "erection")
            {
                HandlingStage hs = stage == "transfer" || stage == "stripping" ? dt.Stripping
                    : stage == "transportation" ? dt.Transportation : dt.Erection;
                if (stage == "transfer" && C.TransferSupports == "ends")
                    return new SimpleBeam(L, 0.0, L);
                return new SimpleBeam(L, hs.LeftLift, L - hs.RightLift);
            }
            return new SimpleBeam(L, dt.BearingStart, L - dt.BearingEnd);
        }

        /// <summary>Shear is reported just right of x (Eriksson's convention), except at the member's far end.</summary>
        internal int Side(double x) => x < L - 1e-6 ? +1 : -1;

        internal List<(double, double)> Moments(SimpleBeam beam, Loading loading)
        {
            var out_ = new List<(double, double)>();
            foreach (var r in Xr)
            {
                double x = r * L;
                var (V, M) = beam.VM(loading, x);
                out_.Add((V, M));
            }
            return out_;
        }

        readonly Dictionary<string, List<double>> _stageLtCache = new Dictionary<string, List<double>>();

        /// <summary>Per-strand transfer length of a stage (prestress_state's iteration on the midspan effective
        /// stress), cached.</summary>
        public List<double> StageLt(string stage)
        {
            if (!_stageLtCache.TryGetValue(stage, out var v))
            {
                v = PrestressLt(stage, BeamFor(stage));
                _stageLtCache[stage] = v;
            }
            return v;
        }

        /// <summary>self._lt_source: (the full solver, the indices of its strands this precast_solver keeps) - the
        /// stages before the composite topping take their transfer length from it (getattr default None).</summary>
        internal (DoubleTeeSolver Full, List<int> Keep)? LtSource;

        /// <summary>prestress_state(stage, beam, lt_only=True): the stage's per-strand transfer length alone.</summary>
        public List<double> PrestressLt(string stage, SimpleBeam beam) => (List<double>)PrestressStateImpl(stage, beam, true);

        /// <summary>Per-point losses and effective force for a stage. Iterates the transfer length on the
        /// midspan effective stress, as Eriksson does (lt_only: PrestressLt). Rows: "x", "losses" (PyDict, "TL_i" a
        /// List&lt;double&gt;), "fse", "fse_i" (List&lt;double&gt;), "fse_defl_i", "P", "ycg", "lt" (List&lt;double&gt;, shared
        /// by all rows), "lt_mean", "fse_lt".</summary>
        public List<PyDict> PrestressState(string stage, SimpleBeam beam) => (List<PyDict>)PrestressStateImpl(stage, beam, false);

        object PrestressStateImpl(string stage, SimpleBeam beam, bool ltOnly)
        {
            var inplaceBeam = BeamFor("inplace");
            var sw = CaseLoading("SW");
            var dtLoad = CaseLoading("Dt") + CaseLoading("Dnc");
            var dcLoad = new Loading();
            foreach (var k in Sustained)
                dcLoad = dcLoad + CaseLoading(k);
            double fpj = Fpj();
            var dbs = Dt.Strands.Select(s => s.Diameter).ToList();
            LtRef = ZipLt(FpjI, dbs);
            double mid = L / 2;
            string kind;
            switch (stage)
            {
                case "transfer": case "stripping": kind = "transfer"; break;
                case "transportation": case "erection": case "construction": kind = "construction"; break;
                case "camber": kind = "camber"; break;
                default: kind = "final"; break;
            }
            var relBeam = BeamFor("transfer");
            if ((stage == "transportation" || stage == "erection") && C.Losses.HandlingLosses == "release")
            {
                // Eriksson: the handling stages take the release losses - ES from the stage's own self-weight
                // moment on its lift points (no dynamic multiplier) and the relaxation at the release time
                kind = "transfer";
                relBeam = BeamFor(stage);
            }

            PyDict Loss(double x, string? k = null)
            {
                double Mg_rel = relBeam.VM(sw, x).Item2;
                double Mg_ip = inplaceBeam.VM(sw, x).Item2;
                double Mnc = inplaceBeam.VM(dtLoad, x).Item2;
                double Mc = inplaceBeam.VM(dcLoad, x).Item2;
                return LossesAt(x, k ?? kind, Mg_rel, Mg_ip, Mnc, Mc);
            }

            double A = Dt.Aps;
            bool proportional = ProportionalPulls();
            bool manual = C.Losses.Method.ToUpperInvariant() == "MANUAL";

            List<double> FseOf(PyDict lo, double x, Func<double, double>? meanPull = null)
            {
                var tli = (List<double>)lo["TL_i"]!;
                if (proportional && !(manual && meanPull == null))
                {
                    // Eriksson: the loss as a fraction of the mean jacking stress at x (weighted by the
                    // transferred area, _mean_pull), applied to every strand: the same force as an absolute
                    // loss, but more of it in the high-pull strands and a longer lt for the low-pull ones.
                    // Manual losses: the stresses' prestress is each strand's own percentage (TL_i, below); only
                    // the deflections' (mean_pull = _present_pull) takes Eriksson's reported loss - the percentage
                    // of the count-weighted present mean (losses_at) - as a fraction of the present mean
                    // (README item 3 (d))
                    double tl;
                    if (manual)
                        tl = lo.D("TL");
                    else
                    {
                        double st = 0;
                        int n = Math.Min(Dt.Strands.Count, tli.Count);
                        for (int i = 0; i < n; i++) st += Dt.Strands[i].Area * tli[i];
                        tl = Py.Div(st, A);
                    }
                    double fref = (meanPull ?? MeanPull)(x) * Dt.StrandSteel.Fpu;
                    return FpjI.Select(f => PMax(f * (1.0 - Py.Div(tl, fref)), 0.0)).ToList();
                }
                var res = new List<double>();
                int m = Math.Min(FpjI.Count, tli.Count);
                for (int i = 0; i < m; i++) res.Add(PMax(FpjI[i] - tli[i], 0.0));
                return res;
            }

            // in-place camber with criteria.camber_lt = "final" (Eriksson Beam, .ebf imports; matched point by
            // point): its transfer length (and the ES / RE and mean pull it implies near the ends) is the in-place
            // stage's, lt = fse db / 3000 with fse after all losses (ACI 318-14 25.4.8.1); the camber force itself
            // stays fpj - ES - RE (CR and SH left out; with mixed pulls its proportional losses are kept, only the
            // lt follows the final stage). Default "camber": lt from the camber stress (longer lt, less camber)
            string ltKind = kind == "camber" && C.CamberLt == "final" ? "final" : kind;
            // the losses at midspan depend on lt where midspan lies inside a debonded strand's (doubled) transfer
            // length. criteria.lt_iteration "fixed_point" (default): 4 passes from fpj db / 3000 toward lt =
            // fse(lt) db / 3000, every strand's lt from the midspan fse; "eriksson" (.ebf imports; README item 34):
            // Eriksson Beam's two passes, the first with lt = 0 (every strand present fully effective), the stage
            // then analysed with the second pass's lt (short of the fixed point; matched on every stage to 1e-12).
            // Each strand's lt comes from the fse at the analysis station nearest the centre of its own bonded
            // length - midspan, unless its debonding differs at the two ends - with every debonded strand counted
            // there at its peak fraction (bond_fraction, _lt_peak): for equal debonding at both ends these are
            // midspan and the strand's own midspan fraction
            // live-load regain (README item 42): the in-place transfer length - and so the development ramp - comes
            // from that fse plus the largest live-load gain (every regain case) at the same station
            var rgKs = ltKind == "final" ? RegainCases() : new List<string>();
            var rgLoad = new Loading();
            foreach (var k in rgKs)
                rgLoad = rgLoad + CaseLoading(k);
            // fse_of of the lt passes below (Python rebinds fse_of to this wrapper for them and restores it after)
            List<double> FseOfLt(PyDict lo, double x)
            {
                var f = FseOf(lo, x);
                if (rgKs.Count == 0)
                    return f;
                var g = RegainI(x, inplaceBeam.VM(rgLoad, x).Item2);
                var o = new List<double>();
                int n = Math.Min(f.Count, g.Count);
                for (int i = 0; i < n; i++) o.Add(f[i] + g[i]);
                return o;
            }
            List<double> fseLt = new List<double>();
            if (LtSource != null && !ltOnly)
            {
                // a stage before the composite topping of a member with strands in the topping (precast_solver):
                // Eriksson's transfer length is the one the same stage iterates with every strand, the topping's
                // included (README 24: the release P near the ends was 1.0 % high with the precast strands' own);
                // the fse each lt came from, 3000 lt / db, for the development ramp (README 34)
                var (full, keep) = LtSource.Value;
                var ltAll = full.StageLt(stage);
                LtRef = keep.Select(i => ltAll[i]).ToList();
                fseLt = new List<double>();
                int nz = Math.Min(LtRef.Count, dbs.Count);
                for (int i = 0; i < nz; i++) fseLt.Add(3000.0 * LtRef[i] / dbs[i]);
            }
            else if (C.LtIteration == "eriksson")
            {
                var stations = Xr.Select(r => r * L).ToList();
                var xm = new List<double>();
                foreach (var s in Dt.Strands)
                {
                    if (Math.Abs(s.DebondStart - s.DebondEnd) <= 1e-9)
                        xm.Add(mid);
                    else
                    {
                        double c = 0.5 * (s.DebondStart + L - s.DebondEnd);
                        xm.Add(Py.MinBy(stations, q => Math.Abs(q - c)));
                    }
                }
                var ltPass = Enumerable.Repeat(0.0, dbs.Count).ToList();
                _ltPeak = true;
                try
                {
                    for (int it = 0; it < 2; it++)
                    {
                        LtRef = ltPass;
                        var at = new Dictionary<double, List<double>>();
                        fseLt = new List<double>();   // per strand: the fse this pass's lt comes from
                        for (int i = 0; i < xm.Count; i++)
                        {
                            double x = xm[i];
                            if (!at.ContainsKey(x))
                                at[x] = FseOfLt(Loss(x, ltKind), x);
                            fseLt.Add(at[x][i]);
                        }
                        ltPass = ZipLt(fseLt, dbs);
                    }
                }
                finally
                {
                    _ltPeak = false;
                }
                LtRef = ltPass;
            }
            else
            {
                for (int it = 0; it < 4; it++)
                {
                    var lm = Loss(mid, ltKind);
                    fseLt = FseOfLt(lm, mid);   // the midspan fse this pass's lt comes from
                    LtRef = ZipLt(fseLt, dbs);
                }
            }
            if (ltOnly)
                return new List<double>(LtRef);
            var lt = new List<double>(LtRef);
            var out_ = new List<PyDict>();
            foreach (var r in Xr)
            {
                double x = r * L;
                var lo = Loss(x);
                var fse_i = FseOf(lo, x);
                double sf = 0;
                int n = Math.Min(Dt.Strands.Count, fse_i.Count);
                for (int i = 0; i < n; i++) sf += Dt.Strands[i].Area * fse_i[i];
                double fse = Py.Div(sf, A);
                var (P, ycg) = StrandForce(x, fse_i, lt);
                // the prestress of the deflections (camber of every stage, _ps_curvature): with mixed pulls
                // Eriksson takes the proportional loss as a fraction of the mean pull of the strands present at
                // x, weighted by area alone (_present_pull), not of the transferred mean its stresses use - the
                // two differ only where strands of different pulls are part-way through their transfer length
                // (README item 3 (c); manual losses: item 3 (d))
                var fse_d = proportional ? FseOf(lo, x, PresentPull) : fse_i;
                var row = new PyDict();
                row["x"] = x;
                row["losses"] = lo;
                row["fse"] = fse;
                row["fse_i"] = fse_i;
                row["fse_defl_i"] = fse_d;
                row["P"] = P;
                row["ycg"] = ycg;
                row["lt"] = lt;
                row["lt_mean"] = Py.Div(Py.Sum(lt), lt.Count);
                row["fse_lt"] = fseLt;
                out_.Add(row);
            }
            return out_;
        }

        // ------------------------------------------------------------ live-load regain (README item 42)

        /// <summary>Concrete stress at the prestress centroid at x (fpj force centroid, as the losses) of a moment M on
        /// the section that carries the superimposed loads: the composite section with a topping, else the
        /// precast (biaxial where the section is unsymmetric) - the f_cds of losses_at for a composite moment.</summary>
        internal double LiveStress(double x, double M)
        {
            var (_, ycg) = StrandForce(x, FpjI, LtRef);
            var (nc, cp) = SectionAt(x);
            var u = nc.U;
            if (u != null && !HasTopping)
            {
                double xcg = StrandXcg(x, LtRef);
                return u.Sigma(0.0, xcg, ycg, M, new List<(double, double)> { (xcg, ycg) })[0];
            }
            if (HasTopping)
                return M * (cp.Yb - ycg) / cp.I;
            return M * (nc.Yb - ycg) / nc.I;
        }

        /// <summary>Load cases of the live-load regain (criteria.losses.live_regain, Eriksson's IncludeLiveLoadRegain;
        /// README item 42) in a combination, each at full value whatever its factor: the gravity live loads L, Lr, S
        /// it holds and the roof live load R in every combination (Eriksson's LR of its 1.0D and 1.4D is that of R
        /// alone; probed on one design with L and R). combo null: all of them (the largest gain).</summary>
        internal List<string> RegainCases(LoadCombination? combo = null)
        {
            var ks = new List<string>();
            if (!C.Losses.LiveRegain || C.Losses.Method.ToUpperInvariant() == "MANUAL")
                return ks;
            foreach (var k in new[] { "L", "Lr", "S" })
                if (LiveCases.Contains(k) && (combo == null || ComboFactor(combo, k) != 0))
                    ks.Add(k);
            if (LiveCases.Contains("R"))
                ks.Add("R");
            return ks;
        }

        /// <summary>Per-strand stress gain (psi) of the live-load regain at x for the live moment M: n f_cl, n = Eps / Ec,
        /// f_cl at the prestress centroid (LiveStress; Eriksson's LR = -n f_cl). With mixed pulls and the
        /// proportional split the gain, a negative loss, is shared as the losses are: x each strand's pull over
        /// the mean pull at x (MeanPull).</summary>
        internal List<double> RegainI(double x, double M)
        {
            double g = Eps / Ec * LiveStress(x, M);
            if (ProportionalPulls())
            {
                double fref = MeanPull(x) * Dt.StrandSteel.Fpu;
                return FpjI.Select(f => Py.Div(g * f, fref)).ToList();
            }
            return Enumerable.Repeat(g, Dt.Strands.Count).ToList();
        }

        /// <summary>The in-place prestress states of a combination with the live-load regain (RegainCases): each
        /// strand's fse + its gain (RegainI), P and its centroid recomputed, the losses with LR = -n f_cl and TL
        /// less it. ps itself without regain.</summary>
        internal List<PyDict> RegainStates(List<PyDict> ps, LoadCombination? combo, Dictionary<string, List<(double V, double M)>> VM)
        {
            var ks = RegainCases(combo);
            if (ks.Count == 0)
                return ps;
            var out_ = new List<PyDict>();
            double A = Dt.Aps;
            for (int i = 0; i < ps.Count; i++)
            {
                var st = ps[i];
                double x = st.D("x");
                double M = 0;
                foreach (var k in ks)
                    if (VM.ContainsKey(k)) M += VM[k][i].M;
                if (Math.Abs(M) < 1e-9)
                {
                    out_.Add(st);
                    continue;
                }
                var gi = RegainI(x, M);
                var fse0 = (List<double>)st["fse_i"]!;
                var fse_i = new List<double>();
                int n = Math.Min(fse0.Count, gi.Count);
                for (int j = 0; j < n; j++) fse_i.Add(PMax(fse0[j] + gi[j], 0.0));
                var (P, ycg) = StrandForce(x, fse_i, (List<double>)st["lt"]!);
                // the loss reported: LR = -n f_cl, a negative loss in TL (shared by pull as TL is)
                double g = Eps / Ec * LiveStress(x, M);
                var lo = ((PyDict)st["losses"]!).Copy();
                lo["LR"] = -g;
                lo["TL"] = lo.D("TL") - g;
                var tli0 = (List<double>)lo["TL_i"]!;
                var tli = new List<double>();
                for (int j = 0; j < Math.Min(tli0.Count, gi.Count); j++) tli.Add(tli0[j] - gi[j]);
                lo["TL_i"] = tli;
                // the reported loss ratio (mixed pulls) with the regain, as Eriksson's TL
                if (lo.ContainsKey("ratio"))
                    lo["ratio"] = Py.Div(lo.D("TL"), MeanPull(x) * Dt.StrandSteel.Fpu);
                double sf = 0;
                int m = Math.Min(Dt.Strands.Count, fse_i.Count);
                for (int j = 0; j < m; j++) sf += Dt.Strands[j].Area * fse_i[j];
                var row = st.Copy();
                row["fse_i"] = fse_i;
                row["fse"] = sf / A;
                row["P"] = P;
                row["ycg"] = ycg;
                row["losses"] = lo;
                out_.Add(row);
            }
            return out_;
        }

        /// <summary>[f / 3000.0 * d for f, d in zip(fs, dbs)]</summary>
        static List<double> ZipLt(IList<double> fs, IList<double> dbs)
        {
            var o = new List<double>();
            int n = Math.Min(fs.Count, dbs.Count);
            for (int i = 0; i < n; i++) o.Add(fs[i] / 3000.0 * dbs[i]);
            return o;
        }

        // ------------------------------------------------------------ stresses

        /// <summary>Fibre stresses (psi, compression negative): bottom &amp; top of precast, top of topping.
        /// Unsymmetric (laterally unrestrained) sections: the most tensile and most compressive
        /// vertex stresses from biaxial bending are returned in place of bottom / top.</summary>
        public (double, double, double) Stresses(double x, double P, double ycg, double M_nc, double M_c, bool composite)
        {
            var (nc, cp) = SectionAt(x);
            var u = nc.U;
            if (u != null && !HasTopping)
            {
                var sig = u.Sigma(P, P != 0 ? StrandXcg(x, LtRef) : u.Xc, P != 0 ? ycg : u.Yc, M_nc + M_c);
                return (Py.Max(sig), Py.Min(sig), 0.0);
            }
            double e = nc.Yb - ycg;
            double fb = -P / nc.A - P * e / nc.Sb + M_nc / nc.Sb;
            double ft = -P / nc.A + P * e / nc.St - M_nc / nc.St;
            double ftt = 0.0;
            if (composite && HasTopping)
            {
                fb += M_c / cp.Sb;
                ft += -M_c * (H - cp.Yb) / cp.I;
                ftt = -M_c * (Hc - cp.Yb) / cp.I * NTop;
            }
            else if (M_c != 0)
            {
                fb += M_c / nc.Sb;
                ft -= M_c / nc.St;
            }
            return (fb, ft, ftt);
        }

        /// <summary>(a, bx, by): fibre stress (tension +) = a + bx x + by y on the precast at x.</summary>
        public (double, double, double) StressPlane(double x, double P, double ycg, double M)
        {
            var nc = SectionAt(x).Item1;
            var u = nc.U;
            if (u != null && !HasTopping)
            {
                double xs = P != 0 ? StrandXcg(x, LtRef) : u.Xc;
                var s3 = u.Sigma(P, xs, P != 0 ? ycg : u.Yc, M, new List<(double, double)> { (0.0, 0.0), (1.0, 0.0), (0.0, 1.0) });
                double s0 = s3[0], sx = s3[1], sy = s3[2];
                return (s0, sx - s0, sy - s0);
            }
            var (fb, ft, _) = Stresses(x, P, ycg, M, 0.0, false);
            double y0 = Geom.Ymin, y1 = H;
            double by = (ft - fb) / (y1 - y0);
            return (fb - by * y0, 0.0, by);
        }

        /// <summary>Resultant of the tensile stresses in the (uncracked) concrete, lb.</summary>
        public double TensionForce((double, double, double) plane)
        {
            var (a, bx, by) = plane;
            double n = Py.Hypot(bx, by);
            if (n < 1e-12)
                return PMax(a, 0.0) * NcGross.A;
            double T = 0.0;
            var polys = Geom.Solids.Select(p => (p, 1.0)).Concat(Geom.Voids.Select(p => (p, -1.0)));
            foreach (var (poly, sg) in polys)
            {
                var (ar, cx, cy) = Shapes.Halfplane(poly, bx / n, by / n, -a / n);
                T += sg * ar * (a + bx * cx + by * cy);
            }
            return PMax(T, 0.0);
        }

        /// <summary>(As required, As provided) for the concrete tension force (ACI 24.5.3.2.1 / R24.5.3.2):
        /// bonded bars in the tensile zone at fs = 0.6 fy &lt;= 30 ksi (as Eriksson), credited for their development.</summary>
        public (double, double) ReleaseSteel(double x, (double, double, double) plane, double fci)
        {
            double fy = Dt.RebarSteel.Fy;
            // Eriksson: fs = 0.6 fy <= 30 ksi (probed with 40, 60 and 75 ksi bars: 24, 30, 30 ksi)
            double fs = PMin(0.6 * fy, 30000.0);
            var (a, bx, by) = plane;
            double prov = 0;
            foreach (var i in BarsAt(x))
            {
                var b = Dt.Bars[i];
                if (a + bx * b.X + by * b.Y > 0)
                    prov += b.Area * BarDeveloped(b, x, fci, initial: true);
            }
            return (Py.Div(TensionForce(plane), fs), prov);
        }
    }
}
