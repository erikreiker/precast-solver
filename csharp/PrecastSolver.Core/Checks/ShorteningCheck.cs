// Port of dt_solver/checks/shortening.py.
//
// Volume-change shortening of the member at construction (erection), as Eriksson Beam v5.3 reports it
// in its deflection summary ("Shortening": axial, flexure top / bottom, total top / centroid / bottom;
// Results.Construction.Shortening). Elastic shortening from the prestress, creep and shrinkage to the time
// at loading per ACI 209R (as referenced by the PCI Design Handbook), plus the end rotation times the
// distance to the precast centroid. Matched black-box against Eriksson's engine.
//
// Axial (at the centroid):
//   dx     = integral over the member of P(x) / (At(x) Eci) dx       P = construction-stage prestress force
//                                                                   (initial ES + relaxation to erection;
//                                                                   manual losses: fpj (1 - initial / 2)),
//                                                                   At = transformed precast area
//   creep  = 1 + Ct,   Ct = t^0.6 / (10 + t^0.6) x 2.35 x gRH x gvs          (ACI 209R eqs. 2-8, 2-11)
//            gRH = 1.27 - 0.0067 H for H > 40 %, else 1.0                       (ACI 209R eq. 2-14)
//            gvs = 2/3 (1 + 1.13 exp(-0.54 V/S))                               (ACI 209R eq. 2-21)
//   shrink = t / (55 + t) x 780e-6 x gRH,sh x gvs,sh x L                       (ACI 209R eqs. 2-9, 2-10;
//                                                                              steam-cure time function
//                                                                              whatever the cure method)
//            gRH,sh = 1.0 (H <= 40), 1.40 - 0.0102 H (40 < H <= 80), 3.00 - 0.030 H (H > 80)
//            gvs,sh = max(1.23 - 0.152 V/S, 0.2)   (ACI 209R average-thickness form 1.23 - 0.038 h with
//                                                   h = 4 V/S; Eriksson floors it at 0.2)
//   axial  = dx x creep + shrink
//   t = time at loading (days, Eriksson's LossParameters.TimeAtLoading), H = relative humidity (%),
//   V/S = net area / total perimeter including void (core) perimeters, L = member length.
//
// Flexure (no creep or shrinkage):
//   theta  = half the total curvature over the member length (the end rotation of a symmetric member):
//            1/2 integral of k(x) = (P (yb,t - ycg) - Msw(x)) / (Eci It(x)) dx
//            (prestress at construction about the transformed section, self weight only on the in-place
//            bearings -- cantilevers included; topping and superimposed loads do not enter)
//   flexure bottom = 2 yb tan(theta),  flexure top = -2 (h - yb) tan(theta)   (yb = gross precast
//                                                                            centroid, h = precast depth)
// Totals: top / centroid / bottom = axial + flexure (top, 0, bottom). Positive = shortening (in).
using System;
using System.Collections.Generic;
using System.Linq;

namespace PrecastSolver.Checks
{
    public sealed class ShorteningCheck : ICheckModule
    {
        public static readonly ShorteningCheck Instance = new ShorteningCheck();
        ShorteningCheck() { }

        public const string Name = "shortening";
        public const string Title = "Volume-change shortening at construction (ACI 209R creep and shrinkage)";
        public const string Intro = "Shortening of the member at erection from prestress, creep and shrinkage, at the top, centroid "
                                    + "and bottom of the precast -- for bearing, connection and joint detailing.";
        public const string Doc = "Volume-change shortening of the member at construction (erection), as Eriksson Beam v5.3 reports it";
        public static readonly IReadOnlyList<string> AppliesTo = new[] { "double tee" };   // the user needs it for double tees only (matched on DT cases)

        public static bool Applies(object? shape)
        {
            var k = CheckUtil.Kind(shape);
            return k != null && AppliesTo.Contains(k);
        }

        public const double Cu = 2.35;          // ultimate creep coefficient (ACI 209R)
        public const double EshU = 780e-6;      // ultimate shrinkage strain (ACI 209R)

        public sealed class Options
        {
            public double? TimeDays { get; set; } = null;      // null: the losses' time to erection (Eriksson TimeAtLoading)
            public double? Humidity { get; set; } = null;      // null: the losses' relative humidity
            public double UltimateCreep { get; set; } = Cu;
            public double UltimateShrinkage { get; set; } = EshU;

            public Options Clone() => (Options)MemberwiseClone();
        }

        public static readonly List<PyDict> Fields = new List<PyDict>
        {
            PyDict.Of("key", "time_days", "label", "Age at construction", "unit", "days", "type", "number", "default", null,
                      "group", "Volume change", "help", "Time from release to erection; blank = the prestress-loss time at loading."),
            PyDict.Of("key", "humidity_pct", "label", "Relative humidity", "unit", "%", "type", "number", "default", null,
                      "group", "Volume change", "help", "Ambient relative humidity; blank = the value used for prestress losses."),
            PyDict.Of("key", "ultimate_creep", "label", "Ultimate creep coefficient", "unit", "-", "type", "number", "default", Cu,
                      "group", "Advanced", "advanced", true, "help", "ACI 209R standard value 2.35."),
            PyDict.Of("key", "ultimate_shrinkage_ue", "label", "Ultimate shrinkage strain", "unit", "microstrain", "type", "number",
                      "default", 780.0, "group", "Advanced", "advanced", true, "help", "ACI 209R standard value 780e-6."),
        };

        public static PyDict ToDict(Options o)
        {
            return PyDict.Of("time_days", o.TimeDays, "humidity_pct", o.Humidity, "ultimate_creep", o.UltimateCreep,
                             "ultimate_shrinkage_ue", o.UltimateShrinkage * 1e6);
        }

        public static Options FromDict(object? input)
        {
            var d = Py.Truthy(input) && input is PyDict pd ? pd : new PyDict();
            object? t = d.Get("time_days"), h = d.Get("humidity_pct");
            static bool Blank(object? v) => v == null || (v is string s && s.Length == 0);
            return new Options
            {
                TimeDays = Blank(t) ? (double?)null : Py.ToDouble(t), Humidity = Blank(h) ? (double?)null : Py.ToDouble(h),
                UltimateCreep = Py.ToDouble(CheckUtil.Get(d, "ultimate_creep", Cu)),
                UltimateShrinkage = Py.ToDouble(CheckUtil.Get(d, "ultimate_shrinkage_ue", EshU * 1e6)) * 1e-6,
            };
        }

        /// <summary>Eriksson reports the shortening for every member; time and humidity come from the loss parameters
        /// (already on the member's criteria), so the defaults apply. Double tees only.</summary>
        public static Options? FromEbf(PyDict p, DoubleTee member)
        {
            return Applies(member?.Shape) ? new Options() : null;
        }

        // ---------------------------------------------------------------- factors

        public static double CreepRh(double H) => H <= 40 ? 1.0 : 1.27 - 0.0067 * H;

        public static double CreepVs(double vs) => 2.0 / 3.0 * (1 + 1.13 * Math.Exp(-0.54 * vs));

        public static double ShrinkRh(double H)
        {
            if (H <= 40)
                return 1.0;
            return H <= 80 ? 1.40 - 0.0102 * H : 3.00 - 0.030 * H;
        }

        public static double ShrinkVs(double vs) => CheckUtil.Max(1.23 - 0.152 * vs, 0.2);

        /// <summary>With manual (lump-sum) losses Eriksson's shortening takes the prestress after half the initial loss,
        /// fpj (1 - initial / 2), where its construction stage carries fpj (1 - initial).</summary>
        public static double ManualFactor(LossOptions lo)
        {
            if ((lo.Method ?? "").ToUpperInvariant() != "MANUAL")
                return 1.0;
            double mi = lo.ManualInitial;
            return mi < 1 ? (1 - mi / 2) / (1 - mi) : 1.0;
        }

        /// <summary>Net area over the whole perimeter, the core perimeters included.</summary>
        public static double VsRatio(DoubleTeeSolver solver)
        {
            var g = solver.Geom;
            double per = g.Perimeter();
            foreach (var p in g.Voids) per += Section.Perimeter(p);
            return per > 0 ? solver.NcGross.A / per : 0.0;
        }

        // ---------------------------------------------------------------- analysis

        /// <summary>Integration stations: the analysis points plus fine subdivisions and the strand transfer /
        /// debond points (the integrands have kinks there).</summary>
        static List<double> Grid(DoubleTeeSolver solver)
        {
            double L = solver.L;
            var xs = new HashSet<double>();
            foreach (var r in solver.Xr) xs.Add(Py.Round(r * L, 9));
            for (int i = 0; i < 601; i++) xs.Add(L * i / 600);
            foreach (var s in solver.Dt.Strands)
            {
                foreach (var a in new[] { s.DebondStart, L - s.DebondEnd })
                    if (0 <= a && a <= L)
                        xs.Add(a);
            }
            return Py.Sorted(xs);
        }

        public static PyDict Run(DoubleTeeSolver solver, PyDict res, Options o)
        {
            // the construction stage is the member without the steel in its topping (README 24, 30)
            solver = solver.PrecastSolver();
            var dt = solver.Dt;
            var lo = solver.C.Losses;
            double t = o.TimeDays ?? lo.TimeErectionHr / 24.0;
            double H = o.Humidity ?? lo.Humidity;
            double L = solver.L, Eci = solver.Eci;
            var beam = solver.BeamFor("inplace");
            var ps = solver.PrestressState("construction", beam);
            var sw = solver.CaseLoading("SW");
            var xset = new HashSet<double>(Grid(solver));
            var lt0 = CheckUtil.Doubles(ps[0]["lt"]);
            for (int j = 0; j < Math.Min(dt.Strands.Count, lt0.Count); j++)   // transfer-length ends are kinks of P(x)
            {
                var s_ = dt.Strands[j];
                double l_ = lt0[j];
                foreach (var a in new[] { s_.DebondStart + l_, L - s_.DebondEnd - l_ })
                    if (0 < a && a < L)
                        xset.Add(a);
            }
            var xs = Py.Sorted(xset);
            var axialF = new List<double>();
            var curvF = new List<double>();
            double fac = ManualFactor(lo);
            foreach (var x in xs)
            {
                var st = ps[solver.Nearest(x)];
                var (P0, ycg) = solver.StrandForce(x, CheckUtil.Doubles(st["fse_i"]), CheckUtil.Doubles(st["lt"]));
                double P = P0 * fac;
                var nc = solver.SectionAt(x).Item1;
                var u = nc.U;
                double I = u != null ? u.Izz : nc.I;
                double M = beam.VM(sw, x).Item2;
                axialF.Add(P / (nc.A * Eci));
                curvF.Add(((P != 0 ? P * (nc.Yb - ycg) : 0.0) - M) / (Eci * I));
            }
            double dx = 0.0, theta = 0.0;
            for (int i = 0; i < xs.Count - 1; i++)
            {
                double h_ = xs[i + 1] - xs[i];
                dx += h_ * (axialF[i] + axialF[i + 1]) / 2;
                theta += h_ * (curvF[i] + curvF[i + 1]) / 4;
            }
            double vs = VsRatio(solver);
            double ftc = t > 0 ? Math.Pow(t, 0.6) / (10 + Math.Pow(t, 0.6)) : 0.0;
            double ct = ftc * o.UltimateCreep * CreepRh(H) * CreepVs(vs);
            double fsh = t > 0 ? t / (55 + t) : 0.0;
            double shrink = fsh * o.UltimateShrinkage * ShrinkRh(H) * ShrinkVs(vs) * L;
            double axial = dx * (1 + ct) + shrink;
            double yb = solver.NcGross.Yb - solver.Geom.Ymin;
            double h = solver.H - solver.Geom.Ymin;
            double fb = 2 * yb * Math.Tan(theta), ft = -2 * (h - yb) * Math.Tan(theta);
            return PyDict.Of("time_days", t, "humidity", H, "vs", vs, "elastic", dx, "creep_coefficient", ct, "creep", dx * ct,
                             "shrinkage", shrink, "axial", axial, "end_rotation", theta, "flexure_top", ft, "flexure_bottom", fb,
                             "total_top", axial + ft, "total_centroid", axial, "total_bottom", axial + fb);
        }

        public static List<CheckRow> Checks(PyDict output)
        {
            return new List<CheckRow>
            {
                new CheckRow("shortening (informational)", true,
                             $"top {Py.F(output.D("total_top"), ".3f")} in, centroid {Py.F(output.D("total_centroid"), ".3f")} in, bottom {Py.F(output.D("total_bottom"), ".3f")} in"),
            };
        }

        public static List<string> Report(PyDict output)
        {
            string F(string k, string spec) => Py.F(output.D(k), spec);
            return new List<string>
            {
                $"t = {F("time_days", ".1f")} days, RH = {F("humidity", ".0f")} %, V/S = {F("vs", ".3f")} in",
                $"elastic (prestress) {F("elastic", ".4f")} in, creep coefficient Ct = {F("creep_coefficient", ".4f")} -> "
                + $"creep {F("creep", ".4f")} in, shrinkage {F("shrinkage", ".4f")} in",
                $"axial shortening {F("axial", ".4f")} in; end rotation {F("end_rotation", ".6f")} rad",
                $"flexure: top {F("flexure_top", "+.4f")} in, bottom {F("flexure_bottom", "+.4f")} in",
                $"total shortening: top {F("total_top", ".4f")} in, centroid {F("total_centroid", ".4f")} in, "
                + $"bottom {F("total_bottom", ".4f")} in",
            };
        }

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
