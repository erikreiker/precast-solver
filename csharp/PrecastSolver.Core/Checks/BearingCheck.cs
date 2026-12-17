// Port of dt_solver/checks/bearing.py.
//
// Bearing at the member ends (PCI Design Handbook 8th ed. 5.3 "bearing on concrete" / end-region
// reinforcement; same provisions as the 7th ed.), as Eriksson Beam v5.3 does it (Eriksson's code class is
// PciDesignHandbook_7th.BearingChecks). Computed at each support for every included strength combination.
//
// Per bearing point (the support reaction divided by the number of bearing points, e.g. 2 stems of a tee):
//
//   Vu      factored reaction of the combination                      sum(factor x unfactored reaction)
//   VuSus   its dead ("sustained") part                               sum over the dead cases (+ roof when roof
//                                                                     is not treated as live)
//   Vs      unfactored service reaction: the dead cases always, other cases when their factor is non-zero,
//           with the factor's sign (-E subtracts the seismic reaction); Eriksson (.ebf imports):
//           vs_roof_always - the roof reaction in every combination, whatever its factor; vs_as_loaded - every
//           other case with a non-zero factor as loaded, whatever the factor's sign, the seismic reaction
//           reversed in the -E twins only (reported only)
//   (dapped ends with Eriksson's "modify concrete extents": the dap concrete is removed from the self
//    weight and the crack planes are taken on the nib above the dap: h = depth - dap height, b measured at
//    dap height + 1 % of h)
//   Nu      = (Nu/Vu) x VuSus  -- the horizontal force from restrained volume change acts with the permanent
//             load only (PCI: Nu >= 0.2 Vu "sustained")
//   A1      = bearing length x bearing width;  A2 = A1 / (A1/A2 input)
//   Cr      = (s w / 200)^(Nu/Vu)  PCI modification for the horizontal force, with Eriksson's s w = min(lb^2/2,
//             9 in^2) (lb = bearing length; the bearing width does not enter); 1 when Nu = 0; user value when
//             overridden
//   phiBn   = phi 0.85 f'c Cr A1 sqrt(A2/A1), phi = 0.65  (plain-concrete bearing; Eriksson does not cap
//             sqrt(A2/A1) at 2)
//   reinforcement required when Vu > phiBn; confinement (end-region) steel required when
//             Vu > 2 phi 0.85 f'c A1 (bearing beyond the ACI 22.8 upper limit)
//   Avf     = Vu / (phi fy mu_e)           vertical crack, shear friction (phi = 0.75)
//   An      = Nu / (phi fy)                direct tension
//   As      = Avf + An                     horizontal reinforcement across the vertical crack
//   Ash     = As / mu_e                    vertical reinforcement across the horizontal crack (PCI Ash =
//                                          As fy / (mu_e fys), fys = fy)
//   mu_e    = phi 1000 lambda Acr mu / Vu <= 3.4 (Vu in lb; PCI effective shear-friction coefficient; the
//             cap is 3.4 whatever mu)
//   Acr     = b h  (vertical crack, Avf);  b ld (horizontal crack, Ash, reported only), ld = 21 in
//             h = full depth (precast + haunch + topping); b = section width at 1 % of h above the bottom,
//             except tees: (n - 1)(s/2 + bw) with n stems at spacing s, bw = one stem's width (bw/2 for a single
//             stem) -- Eriksson's width for its T-beam section
//   lambda  from the precast concrete type: normalweight 1.0, sand-lightweight 0.85, all-lightweight 0.75
//             (Eriksson ignores a user-defined lambda here)
//   fy      rebar yield (DesignCriteria.RebarSteel)
//
// Eriksson's "Utilization" field = -phiBn/Vu when no reinforcement is required, else As = Avf + An (in^2);
// we report both utilization = Vu / phiBn and eriksson_utilization.
//
// Units: lb, in, psi inside; ToDict / FromDict use in, ksi.
using System;
using System.Collections.Generic;
using System.Linq;

namespace PrecastSolver.Checks
{
    public sealed class BearingCheck : ICheckModule
    {
        public static readonly BearingCheck Instance = new BearingCheck();
        BearingCheck() { }

        public const string Name = "bearing";
        public const string Title = "Bearing at the supports (PCI bearing on concrete, end-region reinforcement)";
        public const string Intro = "Bearing pad stress on plain concrete and the end reinforcement (shear friction across the vertical "
                                    + "and horizontal cracks at the support) for every strength combination.";
        public const string Doc = "Bearing at the member ends (PCI Design Handbook 8th ed. 5.3 \"bearing on concrete\" / end-region";
        public static readonly IReadOnlyList<string>? AppliesTo = null;   // every section type

        public static readonly IReadOnlyList<string> TeeKinds = new[] { "double tee", "single tee", "multi-stem tee" };
        /// <summary>LAMBDA (insertion order kept: normalweight, sand-lightweight, all-lightweight).</summary>
        public static readonly IReadOnlyList<(string Type, double Lambda)> LambdaList = new[]
        {
            ("normalweight", 1.0), ("sand-lightweight", 0.85), ("all-lightweight", 0.75),
        };
        public static readonly IReadOnlyDictionary<string, double> Lambda =
            LambdaList.ToDictionary(t => t.Type, t => t.Lambda, StringComparer.Ordinal);
        public static readonly IReadOnlyDictionary<long, string> EbfConcrete = new Dictionary<long, string>
        {
            [0] = "all-lightweight", [1] = "sand-lightweight", [2] = "normalweight",
        };

        public sealed class BearingPad
        {
            public double Length { get; set; } = 6.0;     // along the member, in
            public double Width { get; set; } = 6.0;      // across the member, in

            public BearingPad() { }
            public BearingPad(double length, double width) { Length = length; Width = width; }
            public BearingPad Clone() => (BearingPad)MemberwiseClone();
        }

        public sealed class Options
        {
            public BearingPad Start { get; set; } = new BearingPad();
            public BearingPad End { get; set; } = new BearingPad();
            public int BearingPoints { get; set; } = 1;          // bearing points sharing the reaction at each end (2 for a double tee)
            public double FrictionCoeff { get; set; } = 1.4;     // mu (shear friction)
            public double NuVu { get; set; } = 0.2;              // Nu / Vu applied to the sustained reaction
            public double A1A2 { get; set; } = 1.0;              // A1 / A2 (A2 = A1 / this)
            public bool OverrideCr { get; set; } = false;
            public double Cr { get; set; } = 1.0;                // user Cr when override_cr
            public string ConcreteType { get; set; } = "normalweight";
            public double Fy { get; set; } = 60000.0;            // reinforcement yield, psi
            public double Ld { get; set; } = 21.0;               // horizontal crack length (Eriksson's fixed value), in
            public double MuEMax { get; set; } = 3.4;
            public double PhiBearing { get; set; } = 0.65;
            public double PhiShearFriction { get; set; } = 0.75;
            public bool VsRoofAlways { get; set; } = false;    // Eriksson (.ebf imports): the roof reaction is in Vs of every combination
            public bool VsAsLoaded { get; set; } = false;      // Eriksson (.ebf imports): Vs takes the cases as loaded, not with the factor's
                                                               // sign; only the -E twins reverse the seismic reaction

            public Options Clone()
            {
                var o = (Options)MemberwiseClone();
                o.Start = Start.Clone();
                o.End = End.Clone();
                return o;
            }
        }

        public static readonly List<PyDict> Fields = new List<PyDict>
        {
            PyDict.Of("key", "start.length_in", "label", "Bearing length", "unit", "in", "type", "number", "default", 6.0,
                      "group", "Start bearing", "help", "Pad dimension along the member at the start support."),
            PyDict.Of("key", "start.width_in", "label", "Bearing width", "unit", "in", "type", "number", "default", 6.0,
                      "group", "Start bearing", "help", "Pad dimension across the member at the start support."),
            PyDict.Of("key", "end.length_in", "label", "Bearing length", "unit", "in", "type", "number", "default", 6.0,
                      "group", "End bearing", "help", "Pad dimension along the member at the end support."),
            PyDict.Of("key", "end.width_in", "label", "Bearing width", "unit", "in", "type", "number", "default", 6.0,
                      "group", "End bearing", "help", "Pad dimension across the member at the end support."),
            PyDict.Of("key", "bearing_points", "label", "Bearing points per end", "unit", "-", "type", "int", "default", 1,
                      "group", "Design", "help", "Pads sharing each reaction (2 for a double tee: one under each stem)."),
            PyDict.Of("key", "friction_coeff", "label", "Friction coefficient mu", "unit", "-", "type", "number", "default", 1.4,
                      "group", "Design", "help", "Shear-friction coefficient (1.4 for monolithic concrete)."),
            PyDict.Of("key", "nu_vu", "label", "Nu / Vu", "unit", "-", "type", "number", "default", 0.2,
                      "group", "Design", "help", "Horizontal force as a fraction of the sustained factored reaction (at least 0.2)."),
            PyDict.Of("key", "a1_a2", "label", "A1 / A2", "unit", "-", "type", "number", "default", 1.0,
                      "group", "Design", "help", "Loaded area over supporting area; 1 = no confinement benefit."),
            PyDict.Of("key", "concrete_type", "label", "Concrete type", "type", "choice", "default", "normalweight",
                      "choices", LambdaList.Select(t => (object?)t.Type).ToList(), "group", "Design", "help", "Sets lambda for shear friction."),
            PyDict.Of("key", "fy_ksi", "label", "Reinforcement yield fy", "unit", "ksi", "type", "number", "default", 60.0,
                      "group", "Design", "help", "Yield strength of the end-region bars."),
            PyDict.Of("key", "override_cr", "label", "Override Cr", "type", "bool", "default", false, "group", "Advanced",
                      "advanced", true, "help", "Use your own horizontal-force factor Cr instead of the PCI formula."),
            PyDict.Of("key", "cr", "label", "Cr", "unit", "-", "type", "number", "default", 1.0, "group", "Advanced",
                      "advanced", true, "help", "Used when Override Cr is on.", "show_if", PyDict.Of("path", "override_cr", "truthy", true)),
            PyDict.Of("key", "ld_in", "label", "Horizontal crack length", "unit", "in", "type", "number", "default", 21.0,
                      "group", "Advanced", "advanced", true, "help", "Length of the horizontal crack plane (Eriksson: 21 in)."),
            PyDict.Of("key", "mu_e_max", "label", "Maximum mu_e", "unit", "-", "type", "number", "default", 3.4,
                      "group", "Advanced", "advanced", true, "help", "Upper limit of the effective friction coefficient."),
            PyDict.Of("key", "phi_bearing", "label", "phi (bearing)", "unit", "-", "type", "number", "default", 0.65,
                      "group", "Advanced", "advanced", true, "help", "Strength reduction factor for bearing."),
            PyDict.Of("key", "phi_shear_friction", "label", "phi (shear friction)", "unit", "-", "type", "number", "default", 0.75,
                      "group", "Advanced", "advanced", true, "help", "Strength reduction factor for the reinforcement."),
            PyDict.Of("key", "vs_roof_always", "label", "Roof always in the service reaction", "type", "bool", "default", false,
                      "group", "Advanced", "advanced", true,
                      "help", "Eriksson Beam: the reported service reaction Vs carries the roof load in every combination "
                              + "(reported only; .ebf imports turn it on)."),
            PyDict.Of("key", "vs_as_loaded", "label", "Service reaction as loaded", "type", "bool", "default", false,
                      "group", "Advanced", "advanced", true,
                      "help", "Eriksson Beam: the reported service reaction Vs adds each load case of a combination as loaded, "
                              + "whatever the sign of its factor; only the reversed-seismic (-E) combinations subtract the "
                              + "seismic reaction (reported only; .ebf imports turn it on)."),
        };

        public static PyDict ToDict(Options o)
        {
            return PyDict.Of("start", PyDict.Of("length_in", o.Start.Length, "width_in", o.Start.Width),
                             "end", PyDict.Of("length_in", o.End.Length, "width_in", o.End.Width),
                             "bearing_points", o.BearingPoints, "friction_coeff", o.FrictionCoeff, "nu_vu", o.NuVu,
                             "a1_a2", o.A1A2, "concrete_type", o.ConcreteType, "fy_ksi", o.Fy / 1000.0,
                             "override_cr", o.OverrideCr, "cr", o.Cr, "ld_in", o.Ld, "mu_e_max", o.MuEMax,
                             "phi_bearing", o.PhiBearing, "phi_shear_friction", o.PhiShearFriction,
                             "vs_roof_always", o.VsRoofAlways, "vs_as_loaded", o.VsAsLoaded);
        }

        public static Options FromDict(object? input)
        {
            var d = Py.Truthy(input) && input is PyDict pd ? pd : new PyDict();

            BearingPad Pad(object? eo)
            {
                var e = Py.Truthy(eo) && eo is PyDict ed ? ed : new PyDict();
                return new BearingPad(Py.ToDouble(CheckUtil.Get(e, "length_in", 6.0)), Py.ToDouble(CheckUtil.Get(e, "width_in", 6.0)));
            }
            var ct = CheckUtil.Get(d, "concrete_type", "normalweight");
            if (!(ct is string cts && Lambda.ContainsKey(cts)))
                throw new PyValueError($"bearing: concrete_type must be one of {string.Join(", ", LambdaList.Select(t => t.Type))}");
            var start = Pad(d.Get("start"));
            var end = Pad(d.Get("end"));
            return new Options
            {
                Start = start, End = end,
                BearingPoints = (int)Math.Max(1, Py.ToInt(CheckUtil.Get(d, "bearing_points", 1))),
                FrictionCoeff = Py.ToDouble(CheckUtil.Get(d, "friction_coeff", 1.4)), NuVu = Py.ToDouble(CheckUtil.Get(d, "nu_vu", 0.2)),
                A1A2 = Py.ToDouble(CheckUtil.Get(d, "a1_a2", 1.0)), ConcreteType = cts, Fy = Py.ToDouble(CheckUtil.Get(d, "fy_ksi", 60.0)) * 1000.0,
                OverrideCr = Py.Truthy(CheckUtil.Get(d, "override_cr", false)), Cr = Py.ToDouble(CheckUtil.Get(d, "cr", 1.0)),
                Ld = Py.ToDouble(CheckUtil.Get(d, "ld_in", 21.0)), MuEMax = Py.ToDouble(CheckUtil.Get(d, "mu_e_max", 3.4)),
                PhiBearing = Py.ToDouble(CheckUtil.Get(d, "phi_bearing", 0.65)),
                PhiShearFriction = Py.ToDouble(CheckUtil.Get(d, "phi_shear_friction", 0.75)),
                VsRoofAlways = Py.Truthy(CheckUtil.Get(d, "vs_roof_always", false)),
                VsAsLoaded = Py.Truthy(CheckUtil.Get(d, "vs_as_loaded", false)),
            };
        }

        /// <summary>Eriksson StructuralModel.Bearing (BearingInformation) -> Options (every member has bearings).</summary>
        public static Options FromEbf(PyDict p, DoubleTee member)
        {
            var br = CheckUtil.Sub(CheckUtil.Sub(p, "StructuralModel"), "Bearing");
            var dc = CheckUtil.Sub(p, "DesignCriteria");
            var pre = CheckUtil.Sub(CheckUtil.Sub(dc, "Concrete"), "Precast");
            var rs = dc.Get("RebarSteel");
            var ts = dc.Get("TransverseSteel");
            var steel = Py.Truthy(rs) ? rs as PyDict : (Py.Truthy(ts) ? ts as PyDict : null);
            steel ??= new PyDict();

            BearingPad Pad(object? eo)
            {
                var e = Py.Truthy(eo) && eo is PyDict ed ? ed : new PyDict();
                return new BearingPad(Py.ToDouble(CheckUtil.Get(e, "Length", 6.0)), Py.ToDouble(CheckUtil.Get(e, "Width", 6.0)));
            }
            var bpv = CheckUtil.Get(br, "BearingPoints", 1);
            return new Options
            {
                Start = Pad(br.Get("StartBearing")), End = Pad(br.Get("EndBearing")),
                BearingPoints = (int)Math.Max(1, Py.Truthy(bpv) ? Py.ToInt(bpv) : 1),
                FrictionCoeff = Py.ToDouble(CheckUtil.Get(br, "FrictionCoeff", 1.4)), NuVu = Py.ToDouble(CheckUtil.Get(br, "NuVuRatio", 0.2)),
                A1A2 = CheckUtil.FloatOr(CheckUtil.Get(br, "A1A2Ratio", 1.0), 1.0), OverrideCr = Py.Truthy(CheckUtil.Get(br, "OverrideCr", false)),
                Cr = CheckUtil.FloatOr(CheckUtil.Get(br, "UserDefinedCrValue", 0.0), 0.0),
                ConcreteType = EbfConcrete.TryGetValue(Py.ToInt(CheckUtil.Get(pre, "ConcreteType", 2)), out var ctn) ? ctn : "normalweight",
                Fy = Py.ToDouble(CheckUtil.Get(steel, "Yield", 60000.0)), VsRoofAlways = true, VsAsLoaded = true,
            };
        }

        // ---------------------------------------------------------------- geometry

        /// <summary>Dap options when the dap concrete is removed from the member (Eriksson's 'modify concrete
        /// extents'), else null.</summary>
        static DapCheck.Options? DapCut(DoubleTeeSolver solver)
        {
            var d = CheckModules.ExtrasGet(solver.Dt, "dap") as DapCheck.Options;
            return d != null && d.ModifyConcreteExtents ? d : null;
        }

        /// <summary>(b, h): Eriksson's section width for the crack planes and the depth. cut = height of a dap
        /// removed from the section at that end (the nib above it is the bearing section).</summary>
        public static (double B, double H) CrackWidth(DoubleTeeSolver solver, double cut = 0.0)
        {
            double h = solver.Hc - solver.Geom.Ymin - cut;
            double y = solver.Geom.Ymin + cut + 0.01 * h;
            double dy = 1e-4;
            double w = solver.Geom.Band(y - dy / 2, y + dy / 2).Item1 / dy;
            object shape = solver.Dt.Shape;
            var kind = CheckUtil.Kind(shape);
            if (kind != null && TeeKinds.Contains(kind))
            {
                var t = (DoubleTeeShape)shape;
                int sc = t.StemCount;
                int n = Math.Max(1, sc != 0 ? sc : 1);
                double bw = w / n;
                w = n == 1 ? bw / 2.0 : (n - 1) * (t.StemSpacing / 2.0 + bw);
            }
            return (w, h);
        }

        /// <summary>PCI Cr = (s w / 200)^(Nu/Vu); Eriksson's s w = min(lb^2 / 2, 9 in^2).</summary>
        public static double CrFactor(Options opts, BearingPad pad, double Nu, double Vu)
        {
            if (opts.OverrideCr)
                return opts.Cr;
            if (Vu <= 0 || Nu <= 0)
                return 1.0;
            double sw = CheckUtil.Min(Math.Pow(pad.Length, 2) / 2.0, 9.0);
            return Math.Pow(sw / 200.0, Nu / Vu);
        }

        /// <summary>Unfactored reactions per load case at (start, end) of the in-place beam.</summary>
        public static (List<string> Cases, Dictionary<string, (double, double)> R) Reactions(DoubleTeeSolver solver)
        {
            var beam = solver.BeamFor("inplace");
            var cases = new List<string> { "SW", "Dt", "Dnc", "Dc" };
            cases.AddRange(solver.LiveCases);
            var loads = new Dictionary<string, Loading>();
            foreach (var k in cases) loads[k] = solver.CaseLoading(k);
            var dap = DapCut(solver);
            if (dap != null)
            {
                // Eriksson removes the recess concrete (the section below the dap height) from the self weight
                var dt = solver.Dt;
                var notch = new Loading();
                foreach (var (e, x) in new (DapCheck.DapEnd, Func<double, double>)[]
                         { (dap.Start, ln => ln / 2.0), (dap.End, ln => solver.L - ln / 2.0) })
                {
                    if (e.Dapped && e.Height > 0 && e.Length > 0)
                    {
                        double area = solver.Geom.Band(solver.Geom.Ymin, solver.Geom.Ymin + e.Height).Item1;
                        notch.AddPoint(x(e.Length), -area * e.Length * dt.Concrete.UnitWeight / 1728.0
                                                    * dt.SelfWeightMultiplier);
                    }
                }
                loads["SW"] = loads["SW"] + notch;
            }
            var R = new Dictionary<string, (double, double)>();
            foreach (var k in cases) R[k] = beam.Reactions(loads[k]);
            return (cases, R);
        }

        /// <summary>Every bearing quantity for one bearing point and one combination (lb, in, psi).</summary>
        public static PyDict Design(Options opts, BearingPad pad, double Vu, double VuSus, double Vs, double fc, double b, double h,
                                    string label = "")
        {
            double lam = Lambda[opts.ConcreteType];
            double fy = opts.Fy;
            double Nu = opts.NuVu * VuSus;
            double A1 = pad.Length * pad.Width;
            double A2 = opts.A1A2 > 0 ? A1 / opts.A1A2 : A1;
            double Cr = CrFactor(opts, pad, Nu, Vu);
            double phiBn = A1 > 0 ? opts.PhiBearing * 0.85 * fc * Cr * A1 * Math.Sqrt(A2 / A1) : 0.0;
            double AcrVf = b * h;
            double AcrSh = b * opts.Ld;
            double muE = Vu <= 0 ? opts.MuEMax : CheckUtil.Min(opts.PhiShearFriction * 1000.0 * lam * AcrVf * opts.FrictionCoeff / Vu,
                                                               opts.MuEMax);
            double phi = opts.PhiShearFriction;
            double Avf = CheckUtil.Max(Vu, 0.0) / (phi * fy * muE);
            double An = CheckUtil.Max(Nu, 0.0) / (phi * fy);
            double As = Avf + An;
            double Ash = As / muE;
            bool reinf = Vu > phiBn;
            bool conf = Vu > 2.0 * opts.PhiBearing * 0.85 * fc * A1;
            return PyDict.Of("label", label, "Vu", Vu, "VuSus", VuSus, "Vs", Vs, "Nu", Nu, "A1", A1, "A2", A2, "Cr", Cr,
                             "phiBn", phiBn, "utilization", phiBn > 0 ? Vu / phiBn : double.PositiveInfinity,
                             "eriksson_utilization", reinf ? As : (Vu != 0 ? -phiBn / Vu : 0.0),
                             "Acr_vf", AcrVf, "Acr_sh", AcrSh, "mu_e", muE, "Avf", Avf, "An", An, "As", As, "Ash", Ash,
                             "ld", opts.Ld, "fy", fy, "fc", fc, "lambda", lam,
                             "reinforcement_required", reinf, "confinement_required", conf);
        }

        /// <summary>(a["utilization"], a["As"]) &gt; (b["utilization"], b["As"]) as Python compares tuples.</summary>
        static bool KeyGreater(PyDict a, PyDict b)
        {
            double ua = a.D("utilization"), ub = b.D("utilization");
            if (!(ua == ub)) return ua > ub;
            return a.D("As") > b.D("As");
        }

        /// <summary>One load case's part of the service reaction Vs of a combination. The dead cases always; the others when
        /// the combination's factor is non-zero, with the factor's sign (a "-E" combination takes the seismic reaction
        /// off). Eriksson (.ebf imports, README "Bearing design"): the roof reaction in every combination
        /// (vs_roof_always), and the cases as loaded whatever the sign of their factor - a user combination with a
        /// negative wind, live, roof or seismic factor still adds that reaction - the seismic reaction reversed in the
        /// -E twins only (vs_as_loaded; r4 holdouts "T-Spandrel HO4 / HO7").</summary>
        static double VsTerm(Options opts, string kase, double factor, double reaction, bool dead, string label)
        {
            if (dead || (kase == "R" && opts.VsRoofAlways))
                return reaction;
            if (factor == 0)
                return 0.0;
            if (opts.VsAsLoaded)
                return kase == "E" && label.EndsWith(Model.SeismicTwinSuffix, StringComparison.Ordinal) ? -reaction : reaction;
            return factor > 0 ? reaction : -reaction;
        }

        /// <summary>Bearing design at both supports for every included strength combination. Returns
        /// {"start": {"rows": [...], "governing": row}, "end": {...}, "b": .., "h": ..}.</summary>
        public static PyDict Run(DoubleTeeSolver solver, PyDict res, Options opts)
        {
            var (cases, R) = Reactions(solver);
            var dead = solver.DeadCases.ToList();
            double fc = solver.Dt.Concrete.Fc;
            var (b, h) = CrackWidth(solver);
            int n = Math.Max(1, opts.BearingPoints);
            var output = PyDict.Of("b", b, "h", h, "bearing_points", n);
            var dap = DapCut(solver);
            var sides = new[] { ("start", opts.Start), ("end", opts.End) };
            for (int i = 0; i < sides.Length; i++)
            {
                var (side, pad) = sides[i];
                var e = dap != null ? (side == "start" ? dap.Start : dap.End) : null;
                var (bs, hs) = e != null && e.Dapped && e.Height > 0 ? CrackWidth(solver, e.Height) : (b, h);
                var rows = new List<PyDict>();
                foreach (var cb in solver.Combos("strength"))
                {
                    var f = new Dictionary<string, double>();
                    foreach (var k in cases) f[k] = solver.ComboFactor(cb, k);
                    double Vu = 0.0, VuSus = 0.0, Vs = 0.0;
                    foreach (var k in cases) Vu += f[k] * CheckUtil.Item(R[k], i);
                    Vu /= n;
                    foreach (var k in dead) VuSus += f[k] * CheckUtil.Item(R[k], i);
                    VuSus /= n;
                    foreach (var k in cases) Vs += VsTerm(opts, k, f[k], CheckUtil.Item(R[k], i), dead.Contains(k), cb.Label);
                    Vs /= n;
                    rows.Add(Design(opts, pad, Vu, VuSus, Vs, fc, bs, hs, cb.Label));
                }
                PyDict? gov = null;
                foreach (var r in rows)
                    if (gov == null || KeyGreater(r, gov)) gov = r;
                output[side] = PyDict.Of("rows", rows, "governing", gov, "b", bs, "h", hs,
                                         "As_max", MaxOr(rows.Select(r => r.D("As")), 0.0),
                                         "Ash_max", MaxOr(rows.Select(r => r.D("Ash")), 0.0),
                                         "Vu_max", MaxOr(rows.Select(r => r.D("Vu")), 0.0));
            }
            return output;
        }

        /// <summary>max(xs, default=fallback)</summary>
        static double MaxOr(IEnumerable<double> xs, double fallback)
        {
            bool any = false; double m = 0;
            foreach (var x in xs) { if (!any || x > m) { m = x; any = true; } }
            return any ? m : fallback;
        }

        /// <summary>Rows (CheckRow): util = Vu / phiBn (plain-concrete bearing); above 1 the end reinforcement is a
        /// requirement (status 'required', areas in .Required), not a failure.</summary>
        public static List<CheckRow> Checks(PyDict output)
        {
            var rows = new List<CheckRow>();
            foreach (var side in new[] { "start", "end" })
            {
                var so = output.Dict(side);
                var g = so.Get("governing") as PyDict;
                if (g == null)
                    continue;
                // Like shear ("stirrups required"), bearing reinforcement beyond the plain-concrete capacity is a
                // design requirement reported with its areas, not a failure of the member.
                var bse = $"Vu {Py.F(g.D("Vu") / 1000, ".1f")} kip vs plain-concrete phiBn {Py.F(g.D("phiBn") / 1000, ".1f")} kip ({Py.Str(g["label"])})";
                string detail;
                if (g.B("reinforcement_required"))
                    detail = $"{bse}; end reinforcement REQUIRED: As = Avf + An = {Py.F(so.D("As_max"), ".2f")} in2, "
                             + $"Ash = {Py.F(so.D("Ash_max"), ".2f")} in2";
                else
                    detail = $"{bse}; no end reinforcement required";
                bool req = g.B("reinforcement_required");
                rows.Add(new CheckRow($"bearing {side}", true, detail, g.D("utilization"), req ? "required" : null,
                                      req ? PyDict.Of("As", so.D("As_max"), "Ash", so.D("Ash_max")) : null));
                var srows = so.Get("rows") as System.Collections.IEnumerable;
                var rl = new List<PyDict>();
                if (srows != null) foreach (var x in srows) rl.Add((PyDict)x!);
                bool conf = rl.Any(r => r.B("confinement_required"));
                double? uc = null;
                foreach (var r in rl)
                {
                    if (!(r.D("phiBn") > 0)) continue;
                    double v = r.D("Vu") / (2.0 * r.D("phiBn") / CheckUtil.Max(r.D("Cr") * Math.Pow(r.D("A2") / r.D("A1"), 0.5), 1e-12));
                    if (uc == null || v > uc.Value) uc = v;
                }
                rows.Add(new CheckRow($"bearing {side}: confinement", true,
                                      conf ? "confinement reinforcement REQUIRED (Vu > 2 phi 0.85 f'c A1)"
                                           : "not required (Vu <= 2 phi 0.85 f'c A1)", uc, conf ? "required" : null,
                                      conf ? PyDict.Of("confinement", true) : null));
            }
            return rows;
        }

        public static List<string> Report(PyDict output)
        {
            var lines = new List<string>
            {
                $"per bearing point ({Py.Str(output["bearing_points"])} per end); crack planes: b = {Py.F(output.D("b"), ".2f")} in, "
                + $"h = {Py.F(output.D("h"), ".2f")} in",
            };
            foreach (var side in new[] { "start", "end" })
            {
                lines.Add("");
                lines.Add($"{side} bearing");
                lines.Add($"  {Py.F("combination", "34s")} {Py.F("Vu k", ">7s")} {Py.F("Nu k", ">6s")} {Py.F("Cr", ">5s")} {Py.F("phiBn k", ">8s")} {Py.F("Vu/phiBn", ">8s")} "
                          + $"{Py.F("mu_e", ">5s")} {Py.F("Avf", ">5s")} {Py.F("An", ">5s")} {Py.F("As", ">5s")} {Py.F("Ash", ">5s")}");
                foreach (var ro in (System.Collections.IEnumerable)output.Dict(side)["rows"]!)
                {
                    var r = (PyDict)ro!;
                    var label = Py.Str(r["label"]);
                    if (label.Length > 34) label = label.Substring(0, 34);
                    lines.Add($"  {Py.F(label, "34s")} {Py.F(r.D("Vu") / 1000, "7.2f")} {Py.F(r.D("Nu") / 1000, "6.2f")} {Py.F(r.D("Cr"), "5.3f")} "
                              + $"{Py.F(r.D("phiBn") / 1000, "8.1f")} {Py.F(Util(r), "8.3f")} {Py.F(r.D("mu_e"), "5.2f")} {Py.F(r.D("Avf"), "5.2f")} "
                              + $"{Py.F(r.D("An"), "5.2f")} {Py.F(r.D("As"), "5.2f")} {Py.F(r.D("Ash"), "5.2f")}"
                              + (r.B("reinforcement_required") ? "  reinforcement required" : "")
                              + (r.B("confinement_required") ? "  confinement required" : ""));
                }
            }
            return lines;
        }

        /// <summary>r["utilization"]; a JSON round trip turns inf into null.</summary>
        static double Util(PyDict r) => r.Get("utilization") == null ? double.PositiveInfinity : r.D("utilization");

        // ---------------------------------------------------------------- ICheckModule

        string ICheckModule.Name => Name;
        string ICheckModule.Title => Title;
        string ICheckModule.Intro => Intro;
        string ICheckModule.Doc => Doc;
        IReadOnlyList<string>? ICheckModule.AppliesTo => AppliesTo;
        List<PyDict> ICheckModule.Fields => Fields;
        Type ICheckModule.OptionsType => typeof(Options);
        object? ICheckModule.FromEbf(PyDict p, DoubleTee member) => FromEbf(p, member);
        PyDict ICheckModule.ToDict(object opts) => ToDict((Options)opts);
        object ICheckModule.FromDict(object? d) => FromDict(d);
        PyDict ICheckModule.Run(DoubleTeeSolver solver, PyDict res, object opts) => Run(solver, res, (Options)opts);
        List<CheckRow> ICheckModule.Checks(PyDict output) => Checks(output);
        List<string> ICheckModule.Report(PyDict output) => Report(output);
        bool ICheckModule.HasPrepare => false;
        void ICheckModule.Prepare(DoubleTee member, object opts) { }
        bool ICheckModule.HasNoShearZones => false;
        List<(double, double)> ICheckModule.NoShearZones(DoubleTeeSolver solver, object opts) => new List<(double, double)>();
        bool ICheckModule.HasElevation => false;
        List<PyDict>? ICheckModule.Elevation(object opts, DoubleTee member) => null;
    }
}
