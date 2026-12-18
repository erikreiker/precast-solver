// Port of dt_solver/model.py: input model for a precast, prestressed double tee (or any shapes.* section).
//
// Units throughout: lb, in, psi (moments lb-in, line loads lb/in) -- the same units Eriksson Beam
// uses internally, so results compare directly.
//
// C# notes:
//  - Each dataclass is a sealed class with public mutable properties and the Python defaults; positional
//    constructors follow the dataclass field order (so `Strand(x, y, area=...)` -> new Strand(x, y, area: ...)),
//    and parameterless constructors allow object initialisers.
//  - Clone() is a deep copy (copy.deepcopy / dataclasses.replace(obj, ...) -> var c = obj.Clone(); c.End = ...).
//  - Load dicts (w_start, w_end, P, M, factors) and DoubleTee.extras are PyDict (ordered, as Python's dicts).
//    The load dicts hold boxed doubles: read them with d.D(case, 0.0).
//  - `Concrete.ec()` / `eci()` clash with the fields Ec / Eci: they are EcValue() / EciValue().
//  - `PrecastMember = DoubleTee` has no C# alias: use DoubleTee.
//  - model.DEFAULT_SERVICE / DEFAULT_STRENGTH are Model.DefaultService / Model.DefaultStrength.
using System;
using System.Collections.Generic;
using System.Linq;

namespace PrecastSolver
{
    public sealed class Concrete
    {
        public double Fc { get; set; } = 5000.0;
        public double Fci { get; set; } = 3500.0;
        public double UnitWeight { get; set; } = 150.0;     // pcf
        public double? Ec { get; set; }                      // None = 33 w^1.5 sqrt(f'c)
        public double? Eci { get; set; }
        public double LightweightLambda { get; set; } = 1.0;
        // lambda of the concrete at release and handling (f'ci); None = lightweight_lambda. Eriksson Beam derives
        // it differently from the in-place one (.ebf imports, README item 23)
        public double? LambdaInitial { get; set; }

        public Concrete() { }
        public Concrete(double fc = 5000.0, double fci = 3500.0, double unitWeight = 150.0, double? Ec = null, double? Eci = null,
                        double lightweightLambda = 1.0, double? lambdaInitial = null)
        {
            Fc = fc; Fci = fci; UnitWeight = unitWeight; this.Ec = Ec; this.Eci = Eci; LightweightLambda = lightweightLambda;
            LambdaInitial = lambdaInitial;
        }

        /// <summary>Python lam_initial()</summary>
        public double LamInitial() => LambdaInitial == null ? LightweightLambda : LambdaInitial.Value;

        /// <summary>Python ec(): Ec if set (and non-zero), else 33 w^1.5 sqrt(f'c).</summary>
        public double EcValue() => (Ec.HasValue && Ec.Value != 0) ? Ec.Value : 33.0 * Math.Pow(UnitWeight, 1.5) * Math.Pow(Fc, 0.5);

        /// <summary>Python eci()</summary>
        public double EciValue() => (Eci.HasValue && Eci.Value != 0) ? Eci.Value : 33.0 * Math.Pow(UnitWeight, 1.5) * Math.Pow(Fci, 0.5);

        public Concrete Clone() => (Concrete)MemberwiseClone();
    }

    public sealed class Topping
    {
        public double Thickness { get; set; } = 0.0;     // in; 0 = untopped
        public double Width { get; set; } = 0.0;         // in
        public Concrete Concrete { get; set; } = new Concrete(fc: 4000.0, fci: 0.0);
        public bool Composite { get; set; } = true;
        public bool AddWeight { get; set; } = true;      // include its weight as a non-composite dead load
        public double HaunchThickness { get; set; } = 0.0;   // build-up between the precast and the slab (e.g. over a beam)
        public double HaunchWidth { get; set; } = 0.0;       // 0 = the stem/top width of the section
        // center (on the stem / section top, shifted by `offset`), left or right: the slab's edge flush with that
        // edge of the top of the precast (the stem face of a girder, the wall face of a spandrel)
        public string Alignment { get; set; } = "center";
        public double Offset { get; set; } = 0.0;            // centred slab: its centre this far right (+) of the top's centre, in

        public Topping() { }

        public bool Present => Thickness > 0 && Width > 0;

        public Topping Clone()
        {
            var c = (Topping)MemberwiseClone();
            c.Concrete = Concrete.Clone();
            return c;
        }
    }

    public sealed class Strand
    {
        public double X { get; set; }                    // from left edge of flange, in
        public double Y { get; set; }                    // from bottom of stems, in
        public double Area { get; set; } = 0.153;
        public double Diameter { get; set; } = 0.5;
        public double DebondStart { get; set; } = 0.0;   // debonded length from member start, in
        public double DebondEnd { get; set; } = 0.0;
        public int Id { get; set; } = 0;
        public double? Pull { get; set; }                // fpj / fpu for this strand; None = the member's strand_steel.pull
        // draped (harped) strand: [(distance from member start, height), ...] sorted by distance, straight
        // between points and level beyond the first / last; None = straight at y
        public List<(double, double)>? Profile { get; set; }

        public Strand() { }
        public Strand(double x, double y, double area = 0.153, double diameter = 0.5, double debondStart = 0.0, double debondEnd = 0.0,
                      int id = 0, double? pull = null, List<(double, double)>? profile = null)
        {
            X = x; Y = y; Area = area; Diameter = diameter; DebondStart = debondStart; DebondEnd = debondEnd; Id = id; Pull = pull; Profile = profile;
        }

        public double YAt(double x)
        {
            var p = Profile;
            if (p == null || p.Count == 0) return Y;
            if (x <= p[0].Item1) return p[0].Item2;
            for (int i = 0; i + 1 < p.Count; i++)
            {
                var (x0, y0) = p[i];
                var (x1, y1) = p[i + 1];
                if (x <= x1) return x1 > x0 ? y0 + (y1 - y0) * (x - x0) / (x1 - x0) : y1;
            }
            return p[p.Count - 1].Item2;
        }

        /// <summary>dy/dx of the strand at x (just right of x when side = +1).</summary>
        public double SlopeAt(double x, double side = +1)
        {
            var p = Profile;
            if (p == null || p.Count == 0) return 0.0;
            double xe = x + side * 1e-6;
            for (int i = 0; i + 1 < p.Count; i++)
            {
                var (x0, y0) = p[i];
                var (x1, y1) = p[i + 1];
                if (x0 <= xe && xe <= x1 && x1 > x0) return (y1 - y0) / (x1 - x0);
            }
            return 0.0;
        }

        /// <summary>dy/dx of the segment whose ends, as fractions of the member length (x_i / length), hold the
        /// station's own fraction xr: x_i / L &lt;= xr &lt; x_i+1 / L, compared exactly (the last segment includes its
        /// end). Eriksson Beam's choice at a station on or within float noise of a drape point (README item 35).</summary>
        public double SlopeAtFraction(double xr, double length)
        {
            var p = Profile;
            if (p == null || p.Count == 0) return 0.0;
            var segs = new List<(double a, double b, double m)>();
            for (int i = 0; i + 1 < p.Count; i++)
            {
                var (x0, y0) = p[i];
                var (x1, y1) = p[i + 1];
                if (x1 > x0) segs.Add((x0 / length, x1 / length, (y1 - y0) / (x1 - x0)));
            }
            for (int k = 0; k < segs.Count; k++)
            {
                var (a, b, m) = segs[k];
                if ((a <= xr && xr < b) || (k == segs.Count - 1 && a <= xr && xr <= b)) return m;
            }
            return 0.0;
        }

        public Strand Clone()
        {
            var c = (Strand)MemberwiseClone();
            c.Profile = Profile == null ? null : new List<(double, double)>(Profile);
            return c;
        }
    }

    public sealed class StrandSteel
    {
        public double Fpu { get; set; } = 270000.0;
        public double Eps { get; set; } = 29.0e6;
        public bool LowRelaxation { get; set; } = true;
        public double Pull { get; set; } = 0.70;          // fpj / fpu

        public StrandSteel() { }
        public StrandSteel(double fpu = 270000.0, double Eps = 29.0e6, bool lowRelaxation = true, double pull = 0.70)
        {
            Fpu = fpu; this.Eps = Eps; LowRelaxation = lowRelaxation; Pull = pull;
        }

        public StrandSteel Clone() => (StrandSteel)MemberwiseClone();
    }

    public sealed class MildSteel
    {
        public double Fy { get; set; } = 60000.0;
        public double Es { get; set; } = 29.0e6;

        public MildSteel() { }
        public MildSteel(double fy = 60000.0, double Es = 29.0e6) { Fy = fy; this.Es = Es; }

        public MildSteel Clone() => (MildSteel)MemberwiseClone();
    }

    /// <summary>One longitudinal bar or mesh wire, bonded from `start` to `end` (distances from the member start).</summary>
    public sealed class MildBar
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double Area { get; set; }
        public double Diameter { get; set; }
        public double Start { get; set; }
        public double End { get; set; }
        public string Kind { get; set; } = "rebar";              // rebar | mesh (steel from dt.rebar_steel / dt.mesh_steel)
        public string StartAnchor { get; set; } = "straight";   // straight | hook | headed | mechanical (development at that bar end;
                                                                 // mechanical: a device developing fy, fully developed from the end)
        public string EndAnchor { get; set; } = "straight";
        public bool UseForFlexure { get; set; } = true;          // mesh: Eriksson's "use line wires for phiMn"
        public double CrossSpacing { get; set; } = 0.0;          // mesh: spacing of the sheet's cross wires (in; 0 = unknown); the wire
                                                                  // develops over two cross wires, ld = max(ACI, 2 x spacing) (Eriksson)

        public MildBar() { }
        public MildBar(double x, double y, double area, double diameter, double start, double end, string kind = "rebar",
                       string startAnchor = "straight", string endAnchor = "straight", bool useForFlexure = true, double crossSpacing = 0.0)
        {
            X = x; Y = y; Area = area; Diameter = diameter; Start = start; End = end; Kind = kind;
            StartAnchor = startAnchor; EndAnchor = endAnchor; UseForFlexure = useForFlexure; CrossSpacing = crossSpacing;
        }

        public MildBar Clone() => (MildBar)MemberwiseClone();
    }

    /// <summary>Stirrups at `spacing` from `start` over `length` (in, from the member start); av = area of one
    /// stirrup set across all webs (in2). A zone is credited from one spacing before its first stirrup to one
    /// spacing past its last (criteria.stirrup_credit = "eriksson": 12 in past both ends of its length, overlaps
    /// summed; README item 27); symmetric zones are mirrored about midspan.</summary>
    public sealed class StirrupZone
    {
        public double Start { get; set; }
        public double Length { get; set; }
        public double Spacing { get; set; }
        public double Av { get; set; }
        public bool Symmetric { get; set; } = false;

        public StirrupZone() { }
        public StirrupZone(double start, double length, double spacing, double av, bool symmetric = false)
        {
            Start = start; Length = length; Spacing = spacing; Av = av; Symmetric = symmetric;
        }

        public StirrupZone Clone() => (StirrupZone)MemberwiseClone();
    }

    /// <summary>Uniform (or linearly varying) load per unit length over [start, end] of the member.</summary>
    public sealed class LineLoad
    {
        public double Start { get; set; }
        public double End { get; set; }
        /// <summary>{"D": .., "Dnc": .., "L": .., "Lr": .., "S": .., "R": .., "W": .., "E": ..} lb/in (boxed doubles)</summary>
        public PyDict WStart { get; set; } = new PyDict();
        public PyDict? WEnd { get; set; }
        public double EccStart { get; set; } = 0.0;  // horizontal eccentricity from the section centre line (torsion), in
        public double? EccEnd { get; set; }

        public LineLoad() { }
        public LineLoad(double start, double end, PyDict wStart, PyDict? wEnd = null, double eccStart = 0.0, double? eccEnd = null)
        {
            Start = start; End = end; WStart = wStart; WEnd = wEnd; EccStart = eccStart; EccEnd = eccEnd;
        }

        public LineLoad Clone()
        {
            var c = (LineLoad)MemberwiseClone();
            c.WStart = WStart.DeepCopy();
            c.WEnd = WEnd?.DeepCopy();
            return c;
        }
    }

    public sealed class PointLoad
    {
        public double X { get; set; }
        /// <summary>same case keys, lb (boxed doubles)</summary>
        public PyDict P { get; set; } = new PyDict();
        public double Ecc { get; set; } = 0.0;        // horizontal eccentricity (torsion), in

        public PointLoad() { }
        public PointLoad(double x, PyDict P, double ecc = 0.0) { X = x; this.P = P; Ecc = ecc; }

        public PointLoad Clone()
        {
            var c = (PointLoad)MemberwiseClone();
            c.P = P.DeepCopy();
            return c;
        }
    }

    /// <summary>Applied moment about the bending axis, lb-in per case; positive drops the sagging moment
    /// across x (Eriksson's sign).</summary>
    public sealed class PointMoment
    {
        public double X { get; set; }
        public PyDict M { get; set; } = new PyDict();

        public PointMoment() { }
        public PointMoment(double x, PyDict M) { X = x; this.M = M; }

        public PointMoment Clone()
        {
            var c = (PointMoment)MemberwiseClone();
            c.M = M.DeepCopy();
            return c;
        }
    }

    public sealed class LoadCombination
    {
        public string Label { get; set; } = "";
        /// <summary>case -> factor; "D" applies to all dead cases (boxed doubles)</summary>
        public PyDict Factors { get; set; } = new PyDict();
        public bool Include { get; set; } = true;

        public LoadCombination() { }
        public LoadCombination(string label, PyDict factors, bool include = true) { Label = label; Factors = factors; Include = include; }

        public LoadCombination Clone() => new LoadCombination(Label, Factors.DeepCopy(), Include);
    }

    public sealed class HandlingStage
    {
        public bool Include { get; set; } = true;
        public double LeftLift { get; set; } = 24.0;     // from member start, in
        public double RightLift { get; set; } = 24.0;    // from member end, in
        public double Multiplier { get; set; } = 1.0;    // dynamic / suction multiplier on self weight

        public HandlingStage() { }
        public HandlingStage(bool include = true, double leftLift = 24.0, double rightLift = 24.0, double multiplier = 1.0)
        {
            Include = include; LeftLift = leftLift; RightLift = rightLift; Multiplier = multiplier;
        }

        public HandlingStage Clone() => (HandlingStage)MemberwiseClone();
    }

    public sealed class LossOptions
    {
        public string Method { get; set; } = "PCI";          // PCI (Zia et al.) or MANUAL
        public double Humidity { get; set; } = 70.0;
        public double TimeReleaseHr { get; set; } = 8.0;
        public double TimeErectionHr { get; set; } = 720.0;
        public double ManualInitial { get; set; } = 0.15;
        public double ManualFinal { get; set; } = 0.20;      // total final loss (fraction of fpj), as Eriksson
        public double Kes { get; set; } = 1.0;
        public double Kcir { get; set; } = 0.9;
        public double Kcr { get; set; } = 2.0;
        public double Ksh { get; set; } = 1.0;
        // Kcr of the concrete at release, for the creep term of the relaxation before the in-place stage
        // (early_relaxation "eriksson"); None = Kcr. Eriksson Beam takes it from the release concrete
        // (README item 23: 1.6 when its lambda field makes it sand-lightweight at release, else 2.0)
        public double? KcrInitial { get; set; }
        // mixed pulls: "strand" = relaxation of each strand at its own pull (default, conservative for
        // the main strands); "average" = one relaxation from the mean pull of the strands transferred at
        // each point (area x transferred fraction), as Eriksson does (.ebf imports)
        public string RelaxationPull { get; set; } = "strand";
        // live-load regain (Eriksson LossParameters.IncludeLiveLoadRegain; README item 42): the in-place loss of each
        // load combination less n f_cl, the elastic gain of the live loads (L, Lr, S of the combination at full
        // value, and the roof live load R in every combination) at the prestress centroid; the transfer length from
        // the midspan fse with the largest gain. False (default): no regain (conservative)
        public bool LiveRegain { get; set; }
        // relaxation before the in-place stage (release, stripping, construction): "magura" = intrinsic
        // relaxation of the strand at fpj - ES up to time t (default); "eriksson" = the PCI (Zia et al.)
        // relaxation C [Kre - J (SH + CR + ES)] with the stage's ES and creep Kcr Eps fcir / E (E = Eci at
        // release, Ec later) and the final SH, times log10(t_hr) / 5, as Eriksson does (.ebf imports)
        public string EarlyRelaxation { get; set; } = "magura";
        // relaxation constants Kre, J, C: "pci" = PCI Design Handbook values for the strand type and grade
        // (default); "eriksson" = the 270 ksi low-relaxation values whatever the type and grade (.ebf imports)
        public string RelaxationConstants { get; set; } = "pci";
        // losses at the transportation / erection stages: "construction" = as at the construction stage
        // (default); "release" = ES from the stage's own self weight on its lift points and the relaxation
        // at the release time, as Eriksson does (.ebf imports)
        public string HandlingLosses { get; set; } = "construction";

        public LossOptions() { }

        public LossOptions Clone() => (LossOptions)MemberwiseClone();

        /// <summary>dataclasses.asdict(losses): python field names in declaration order.</summary>
        public PyDict Fields() => PyDict.Of("method", Method, "humidity", Humidity, "time_release_hr", TimeReleaseHr,
            "time_erection_hr", TimeErectionHr, "manual_initial", ManualInitial, "manual_final", ManualFinal,
            "Kes", Kes, "Kcir", Kcir, "Kcr", Kcr, "Ksh", Ksh, "Kcr_initial", KcrInitial, "relaxation_pull", RelaxationPull,
            "live_regain", LiveRegain, "early_relaxation", EarlyRelaxation, "relaxation_constants", RelaxationConstants, "handling_losses", HandlingLosses);

        /// <summary>getattr by python field name.</summary>
        public object? GetField(string name) => Fields().Get(name);
    }

    public sealed class DeflectionMultipliers
    {
        // PCI Design Handbook long-time multipliers (topped values used when a composite topping exists)
        public double ErectionCamber { get; set; } = 1.80;
        public double ErectionSw { get; set; } = 1.85;
        public double InplaceCamber { get; set; } = 2.45;
        public double InplaceCamberTopped { get; set; } = 2.20;
        public double InplaceSw { get; set; } = 2.70;
        public double InplaceSwTopped { get; set; } = 2.40;
        public double InplaceTopping { get; set; } = 2.30;
        public double InplaceDl { get; set; } = 3.00;

        public DeflectionMultipliers() { }

        public DeflectionMultipliers Clone() => (DeflectionMultipliers)MemberwiseClone();

        /// <summary>dataclasses.asdict(deflection)</summary>
        public PyDict Fields() => PyDict.Of("erection_camber", ErectionCamber, "erection_sw", ErectionSw,
            "inplace_camber", InplaceCamber, "inplace_camber_topped", InplaceCamberTopped, "inplace_sw", InplaceSw,
            "inplace_sw_topped", InplaceSwTopped, "inplace_topping", InplaceTopping, "inplace_dl", InplaceDl);

        /// <summary>DeflectionMultipliers(**d): TypeError for an unknown keyword, as the dataclass constructor.</summary>
        public static DeflectionMultipliers FromKwargs(PyDict d)
        {
            var m = new DeflectionMultipliers();
            foreach (var kv in d)
            {
                double v = Py.ToDouble(kv.Value);
                switch (kv.Key)
                {
                    case "erection_camber": m.ErectionCamber = v; break;
                    case "erection_sw": m.ErectionSw = v; break;
                    case "inplace_camber": m.InplaceCamber = v; break;
                    case "inplace_camber_topped": m.InplaceCamberTopped = v; break;
                    case "inplace_sw": m.InplaceSw = v; break;
                    case "inplace_sw_topped": m.InplaceSwTopped = v; break;
                    case "inplace_topping": m.InplaceTopping = v; break;
                    case "inplace_dl": m.InplaceDl = v; break;
                    default: throw new PyTypeError($"DeflectionMultipliers.__init__() got an unexpected keyword argument '{kv.Key}'");
                }
            }
            return m;
        }
    }

    public sealed class Criteria
    {
        public double PhiFlexure { get; set; } = 0.90;
        public double PhiShear { get; set; } = 0.75;
        public double PhiCompression { get; set; } = 0.65;
        public double Ecu { get; set; } = 0.003;
        // stress limits (multipliers of f'c or sqrt(f'c))
        // ACI 318-14 Table 24.5.3.1 / 24.5.3.2: 0.60 f'ci and 3 sqrt(f'ci), 0.70 / 6 at the ends of simply supported members
        public double TransferCompression { get; set; } = 0.60;
        public double TransferCompressionEnd { get; set; } = 0.70;
        public double TransferTension { get; set; } = 3.0;
        public double TransferTensionEnd { get; set; } = 6.0;
        public string TransferSupports { get; set; } = "lifts";  // "lifts" (strip lift points) or "ends"
        public double ServiceCompTotal { get; set; } = 0.60;
        public double ServiceCompSustained { get; set; } = 0.45;
        public double ClassU { get; set; } = 7.5;
        public double ClassT { get; set; } = 12.0;
        public double Fr { get; set; } = 7.5;
        public double DeflTotalLimit { get; set; } = 240.0;   // span / n
        public double DeflLiveLimit { get; set; } = 360.0;
        public bool CheckShearWithinCritical { get; set; } = true;   // also check sections between the support and h/2
        public double TorsionCover { get; set; } = 1.0;                 // cover to the closed ties (torsion core)
        public string TorsionMethod { get; set; } = "ACI";              // ACI (318-14 22.7), PCI (Zia-Hsu, reduces Vc with torsion)
                                                                         // or Slender (PCI slender spandrel, out-of-plane web bending)
        // Eriksson's strand development in flexure: a partly developed strand is a reduced area
        // (A f_dev / fps_ref) at its strain-compatible stress; False = stress capped at f_dev (ACI 25.4.8.3)
        public bool DevAreaModel { get; set; } = true;
        // effective stress of each strand with mixed pulls (e.g. 0.11 "dummy" strands): "absolute" = its
        // jacking stress minus the loss (psi); "proportional" = Eriksson Beam: fpj_i (1 - TL / mean fpj),
        // the same total force but more of it in the high-pull strands and a higher development stress for
        // the low-pull ones (not conservative near the ends; .ebf imports); the deflections' prestress (camber)
        // takes its fraction of the mean of the strands present at x, not of the transferred mean (README 3 (c));
        // with manual losses every strand loses the percentage of its own pull and the reported loss is the
        // percentage of the count-weighted mean pull of the strands present at x (README 3 (d))
        public string MixedPullFse { get; set; } = "absolute";
        // shear where the moment is hogging (overhangs, interior supports): "conservative" = d = max(tension-
        // steel depth, 0.8h) and Mcre at the (tensile) top fibre; "eriksson" = Eriksson Beam's d = h + depth of
        // the tension steel from the compression face and bottom-fibre Mcre (not conservative; .ebf imports)
        public string ShearDHogging { get; set; } = "conservative";
        // PCI (Zia-Hsu) torsion where Tu exceeds phi Tn,max (the section is too small for the torque; a warning
        // either way): "no_concrete" = Tc = Vc = 0, the ties carry Tu / phi and the stirrups Vu / phi (default,
        // conservative); "eriksson" = Eriksson Beam keeps the interaction-reduced Tc and Vc (.ebf imports)
        public string TorsionOverTnmax { get; set; } = "no_concrete";
        // Mcre in Vci (ACI 22.5.8.3.1) where the dead load alone cracks the bottom fibre (Mcre < 0): "aci" keeps
        // the signed Mcre = S (6 lam sqrt(f'c) + fpe - fd), so Vci falls to its minimum 1.7 lam sqrt(f'c) bw d;
        // "eriksson" = Eriksson Beam's |Mcr - Md|, Mcr the bottom-fibre cracking moment at 6 lam sqrt(f'c) of the
        // staged section (the precast alone where the non-composite dead load already cracks it) - not
        // conservative (.ebf imports)
        public string VciMcre { get; set; } = "aci";
        // Vi in Vci (ACI 22.5.8.3.1) where |Mu| exceeds |Md| but |Vu| is below |Vd| (0.9D combinations): "aci"
        // takes Vi = 0, so Vci = 0.6 lam sqrt(f'c) bw d + |Vd| (at least its minimum); "eriksson" = Eriksson
        // Beam's Vi = | |Vu| - |Vd| | (the difference of the magnitudes, also where Vu and Vd have opposite signs),
        // Vci = 0.6 lam sqrt(f'c) bw d + |Vd| + Vi Mcre / (|Mu| - |Md|), the magnitude as where |Mu| < |Md| (not
        // conservative; a result message gives where it raises Vci; .ebf imports; README items 9 and 12)
        public string VciVi { get; set; } = "aci";
        // live-load deflection of cracked (Class T / C) members (ACI 24.2.3.9): "pci" = PCI Design Handbook
        // bilinear, cracked fraction (Ma - Mcr) / Ml with ONE Icr (cracked transformed section at the point of
        // maximum moment) over the whole member - the default; "bilinear" = the same with Icr(x) varying along
        // the member and, on inverted tees, L beams and spandrels, the prestress's lateral bending in the bottom
        // stress of the cracked fraction (Eriksson Beam's rule, README 18; less conservative; .ebf imports);
        // "fibre" = staged
        // strain-compatibility curvatures (no concrete tension beyond fr)
        public string LiveDeflCracked { get; set; } = "pci";
        // transfer length of the prestress in the in-place camber (the force the PCI long-time multiplier
        // scales, fpj - ES - RE): "camber" = lt from that camber stress (default); "final" = the in-place
        // stage's lt, from fse after all losses (ACI 25.4.8.1), as Eriksson Beam (.ebf imports; a shorter lt,
        // slightly more camber)
        public string CamberLt { get; set; } = "camber";
        // transfer length lt = fse db / 3000 (ACI 318-14 25.4.8.1) with each stage's fse at midspan, whose losses
        // depend on lt where midspan lies inside a debonded strand's doubled transfer length: "fixed_point" =
        // iterated toward lt = fse(lt) db / 3000 (4 passes from fpj db / 3000; the default); "eriksson" = Eriksson
        // Beam's two passes, the first with every strand fully effective at midspan (lt = 0), the stage analysed
        // with the second pass's lt - shorter than the fixed point, more prestress in the transfer zone (not
        // conservative; README item 34; .ebf imports). With "eriksson" a strand whose debonding differs at the two
        // ends takes its lt from the station nearest the centre of its bonded length, and the debonded strands
        // count at their peak fraction in both passes
        public string LtIteration { get; set; } = "fixed_point";
        // cracked-section analysis (delta fps, crack control, Icr): "consistent" = staged (precast elastic
        // under Aps min(fse, fdc), fdc = fse + n |fc at the strand centroid under the prestress and all
        // sustained loads|, then the composite no-tension section), the more cracked of the two prestress
        // forces; "eriksson" = Eriksson Beam's own analysis (one strain profile from decompression at
        // f (fse_i + n (fcir + fcds)), a fictitious topping force, its 1 psi neutral-axis bisection;
        // README item 17; .ebf imports)
        public string CrackedPrestress { get; set; } = "consistent";
        // cracked I at hogging points (negative total moment: overhangs, set-back bearings) in the cracked
        // live / total deflection with cracked_prestress = "eriksson" and live_defl_cracked = "bilinear":
        // "uncracked" = the uncracked transformed I there (a top cracked in a hogging zone is reported by a
        // message only); "eriksson" = Eriksson Beam: the mirror image of its cracked analysis - the precast's
        // concrete in compression below the neutral axis, no topping, every bonded strand and bar at its
        // prestrain - under the combination's total moment (its CompositeCracked; the precast-alone analysis
        // under the non-composite moment for the Dnc / topping-weight stages of a topped member, its
        // NonCompositeCracked), each stage's cracked increment at the member's fraction f_k, which the bottom
        // fibre of the sagging span sets (README item 17; .ebf imports)
        public string HoggingDeflIcr { get; set; } = "uncracked";
        // crack-control spacing (Table 24.3.2) with bars: the 5/6 factor applies when "tension_layer" =
        // developed deformed bars (not mesh) in tension at or below the strand centroid, else 2/3; "any" =
        // any bar or mesh wire in the section, in tension or compression; its cover counts in cc (Eriksson
        // Beam; .ebf imports)
        public string CrackControlBars { get; set; } = "tension_layer";
        // cc in the crack-control spacing (Table 24.3.2): "tension_face" = the clear cover to the tension face of
        // the lowest bonded strand and of each bar (ACI 24.3.2); "nearest" = Eriksson Beam: the clear cover of
        // every bonded strand and bar to its nearest precast surface - a bar near a side face or a ledge strand
        // near the ledge top gives a smaller cc and a larger spacing (not conservative; .ebf imports)
        public string CrackControlCover { get; set; } = "tension_face";
        // a negative crack-control spacing (2.5 cc > 15 (40000/fs)): "zero" = reported as 0 (no spacing satisfies
        // the limit); "eriksson" = Eriksson Beam: the negative value as computed (.ebf imports)
        public string CrackSpacingNegative { get; set; } = "zero";
        // reinforcement inside the flexural compression zone (above the neutral axis): "none" = each bar or
        // strand at its own strain-compatible stress (the default); "eriksson" = Eriksson Beam: the stress of
        // the concrete at its level (Popovics curve, eps0 = 0.003) is taken off its stress magnitude - the
        // displaced concrete for a compression bar, but also off the tension of a prestressed strand there,
        // which raises phiMn (not conservative; .ebf imports)
        public string CompZoneSteel { get; set; } = "none";
        // strand stress-strain curve in flexure: "pci" = PCI Design Handbook power formula (Eps x eps to
        // 0.0086, then 270 - 0.04/(eps - 0.007) ksi); "eriksson" = Eriksson Beam's StrandCurve_PCI: Eps x eps
        // up to 0.9 fpu, then the power branch shifted to meet it there, and no stress at a net compressive
        // strain (a low-pull strand in the compression zone carries no compression; .ebf imports)
        public string StrandCurve { get; set; } = "pci";
        // phi where the strands are not fully developed (ACI 21.2.3) and the section is in the transition
        // zone (21.2.2): "min" = the lesser of the two; "interpolate" = Eriksson Beam: 0.65 up to the
        // development-reduced phi (lower; .ebf imports)
        public string PhiDevTransition { get; set; } = "min";
        // weighting of the strands' development phi (ACI 21.2.3) with the area model (dev_area_model):
        // "force" = by each strand's force; "area" = Eriksson Beam: by its developed area A f_dev/fpu (a
        // fully developed strand counts with its whole area whatever its strain-compatible stress; .ebf imports)
        public string PhiDevWeight { get; set; } = "force";
        // development length of straight bars (ACI 25.4.2.3): "fixed" = (cb + Ktr)/db = 2.5 for every bar and
        // psi_t = 1.3 for bars more than 12 in above the section bottom; "section" = Eriksson Beam: each bar's
        // cb (distance to the nearest precast surface) with (cb + Ktr)/db kept within 1.0 .. 2.5, and psi_t =
        // 1.3 only with more than 12 in of concrete directly below the bar (a flange bar between the stems
        // has 1.0; .ebf imports)
        public string BarCover { get; set; } = "fixed";
        // development of a bar inside the flexural compression zone (above the neutral axis) in phiMn:
        // "tension" = its tension development length, as every other bar (conservative); "aci" = the
        // compression development length of ACI 318-14 25.4.9: ldc = max(0.02 fy/(lam sqrt(f'c)), 0.0003 fy) db
        // x mild_dev_multiplier, at least 8 in, hooks and heads not counted (25.4.1.2); "eriksson" = Eriksson
        // Beam: "aci", and a bar whose start is hooked counts fully developed from max(0.8 x 0.02 fy/(lam
        // sqrt(f'c)) db x mild_dev_multiplier, 8 db, 6 in) past its start (not conservative; .ebf imports; README 37)
        public string BarDevCompression { get; set; } = "tension";
        // deflections from curvature: "exact" = integrated along the member; "stations" = Eriksson Beam: the
        // curvature at the analysis stations only, rotation and deflection by the trapezoidal rule between
        // consecutive stations (a kink between stations - the end of a transfer length - is cut off;
        // .ebf imports)
        public string DeflectionIntegration { get; set; } = "exact";
        // loads in the live-load deflection check: "all" = every transient load of the service combination
        // (L, Lr, S, R when not sustained, W, E; conservative); "L" = the floor live load L only (ACI 318-14
        // Table 24.2.2 floors; Eriksson Beam, .ebf imports; a cracked member's L deflection then takes the
        // cracked fraction and Icr of the combination's whole transient load). The total deflection takes every
        // load either way.
        public string LiveDeflCases { get; set; } = "all";
        // dead load in each combination's total deflection: "full" = the full sustained load in every combination
        // (ACI 318-14 24.2); "combination" = scaled by the combination's own factors (0.6D: 0.6 x the long-term
        // dead-load deflections, camber unscaled; a sustained roof load only where the combination has R; the
        // same factors on the sustained moment in Ma of the cracked live / total deflection; Eriksson Beam, .ebf
        // imports)
        public string TotalDeflDead { get; set; } = "full";
        // where the lightweight factor lambda enters the stress limits, the cracked deflection and horizontal
        // shear: "conservative" = lambda x every tension limit (ACI 318-14 Tables 24.5.2.1 / 24.5.3.2 have none),
        // fr = 7.5 lam sqrt(f'c) in the cracked live / total deflection (ACI 24.2.3.5), lambda on the 260 psi row
        // of Table 16.4.4.2 only; "eriksson" = Eriksson Beam: Class U / T limits and the deflection's fr without
        // lambda (not conservative), the release and handling tension limits x the initial concrete's lambda
        // (Concrete.lambda_initial), lambda on 80 / 260 / 500 psi of Table 16.4.4.2 (README item 23; .ebf imports)
        public string LambdaRules { get; set; } = "conservative";
        // width a hollow-core slab's per-foot results (Solver.per_foot; reporting only, no check uses it) are
        // divided by: "slab" = the slab's width; "topping" = the composite topping's width where it is wider than
        // the slab, as Eriksson Beam (README item 25; .ebf imports)
        public string PerFootWidth { get; set; } = "slab";
        // stirrup zones in Vs (ACI 22.5.10.5): "spacing" = a zone gives Av/s from one spacing before its first
        // stirrup to one spacing past its last, a symmetric zone and its mirror counted once where they overlap;
        // "eriksson" = Eriksson Beam: each zone (a symmetric zone's mirror as a zone of its own) reaches 12 in past
        // both ends of its length (to the middle of a narrower gap to the next zone) and adds its Av/s wherever it
        // reaches - overlapping zones, and a zone and its own mirror, are summed (not conservative; .ebf imports)
        public string StirrupCredit { get; set; } = "spacing";
        // Class U / T / C (ACI 24.5.2.1): "bottom" = from the tension in the precompressed tension zone (the
        // bottom); "any" = Eriksson Beam: from the largest tension in any fibre of the precast - also the top over
        // an overhang's bearing or under the prestress alone - or at the top of a composite topping, whichever is the
        // larger fraction of its own concrete's limit (conservative; .ebf imports; README 28, 33)
        public string ServiceClassFibre { get; set; } = "bottom";
        // slender spandrels (torsion_method "Slender"): "none" = the transition-region design wherever the end
        // regions end (an end region reaches h from the inner edge of a bearing pad and over the whole overhang
        // beyond it); "eriksson" = Eriksson Beam's regions: the distance from each pad as |x/L - xb/L| L - Lb/2
        // (bearing location xb from the left end; its float form decides points exactly h or 3h away), so an
        // overhang more than h past its pad's outer edge is out of the end region, and the flexure region, 3h or
        // more from both pads, with no torsion reinforcement designed there (At/s = Al = 0; not conservative;
        // .ebf imports; README item 10)
        public string SlenderFlexureRegion { get; set; } = "none";
        // draped strands' slope in Vp (ACI 22.5.8.3.2) at a station on a drape point: "right" = the segment just
        // right of the station (a station within 1e-6 in of a drape point is taken on it: the flat segment at the
        // first drape point, the rising one at the second); "fraction" = Eriksson Beam: the segment whose ends as
        // fractions of the length hold the station's fraction, x_i/L <= x/L < x_i+1/L compared exactly, so float
        // noise of one ulp decides (a station a hair left of the first drape point gets the sloped segment's Vp,
        // one left of the second none; README item 35; .ebf imports)
        public string DrapeSlopeTie { get; set; } = "right";
        // Vp in Vcw (ACI 22.5.8.3.2), the net vertical component of the draped strands' prestress at the station:
        // "oppose" = counted only where it opposes the shear Vu (else 0); "magnitude" = Eriksson Beam's |net Vp| at
        // every station, whichever way it acts on the shear (between an off-centre drape point and the point of
        // zero shear, or where strands slope opposite ways; not conservative; README item 36; .ebf imports)
        public string VpSign { get; set; } = "oppose";
        // whether a debonded strand exactly at its debond point is in the section: "distance" = from its debond
        // point on, measured in inches (x >= ds, L - x >= de); "fraction" = Eriksson Beam: the test on x/L in
        // floating point (x/L >= ds/L, x/L <= 1 - de/L), which can leave the strand out at an end debond point
        // (.ebf imports; README item 17)
        public string DebondPointTest { get; set; } = "distance";
        // Vs of the stirrups provided in phi Vn: "cap" = at most 8 sqrt(f'c) bw d (the ACI 22.5.1.2 section limit
        // folded into the capacity; conservative); "eriksson" = Eriksson Beam: Av fy d / s with no cap (the
        // section limit is only checked on Vs required; not conservative; .ebf imports; README item 38)
        public string VsCap { get; set; } = "cap";
        // yield strengths in shear and torsion design - fyt of the stirrups / closed ties / horizontal-shear ties
        // (DoubleTee.mild) and fy of the torsion longitudinal steel Al (DoubleTee.rebar_steel): "aci" = each at most
        // 60000 psi (ACI 318-14 Table 20.2.2.4(a), shear and torsion; conservative for welded deformed wire stirrups,
        // allowed 80000 psi in shear); "eriksson" = Eriksson Beam: the grades as entered, e.g. 75 ksi (not
        // conservative above 60 ksi; .ebf imports; README item 43)
        public string ShearFyLimit { get; set; } = "aci";
        public double? TorsionXxy { get; set; }                  // user-defined sum(x^2 y), in^4 (None: from the section)
        // calculated sum(x^2 y) of a ledger beam with unequal ledges (the larger of the two rectangle partitions
        // is taken either way, README item 32): "max" = the bottom-flange partition has every rectangle - the
        // flange up to the thinner ledge's top, the stem above it and the rest of the taller ledge; "eriksson" =
        // Eriksson Beam leaves the rest of the taller ledge out (a smaller sum, conservative; .ebf imports)
        public string TorsionXxySplit { get; set; } = "max";
        // calculated sum(x^2 y) of an .ebf inverted tee / L beam whose stem stands out beyond its flange (README item
        // 31): None = the member's own outline (a stem standing out is the member's edge, no ledge on that side);
        // ((left protrusion, thickness), (right protrusion, thickness)) = Eriksson Beam's ledges on the file's flange,
        // signed - negative on the side where the stem stands out: that side adds protrusion^2 x thickness to the
        // stem partition and its thickness bounds the bottom-flange partition, which spans the flange only (a larger
        // stem partition: not conservative; set by .ebf imports only)
        public List<(double, double)>? TorsionXxyLedges { get; set; }
        // a strand whose centre lies in the composite topping (above the precast): "none" = an input error (a
        // pretensioned strand is cast in the precast); "inplace" = Eriksson Beam: the strand acts in the in-place
        // stage only - its force and the losses of every strand there, the composite section, flexure, the cracked
        // analysis - and not at release, stripping, transportation, erection or construction, whose transfer
        // length is nevertheless the one iterated with every strand (README 24; not physical, .ebf imports)
        public string ToppingStrands { get; set; } = "none";
        public double TorsionSupportLocation { get; set; } = 12.0;   // slender spandrel: bottom tieback height above the bottom, in
        public double TorsionSupportSpacing { get; set; } = 72.0;    // slender spandrel: bottom to top tieback, in
        public double StrandDevMultiplier { get; set; } = 1.0;   // on the ACI 25.4.8.1 development length ld of strands (strand_dev_scope)
        public double DebondDevMultiplier { get; set; } = 2.0;   // on lt and ld from a debonded end (ACI 25.4.8.1(b))
        // flexural development (ACI 25.4.8.3) of a strand debonded at one end only: "strand" = lt and ld x
        // debond_dev_multiplier (ACI 25.4.8.1(b)) from whichever of its bond points is nearer, its bonded member end
        // too (conservative; the default); "end" = Eriksson Beam: multiplied only from an end where the strand is
        // debonded - from its bonded member end it develops as a fully bonded strand - and its stress is the lesser
        // of the two ends' ramps (more steel developed near the bonded end: not conservative; README item 41; .ebf
        // imports). A strand debonded at both ends, by any lengths, is the same either way
        public string DebondDevEnds { get; set; } = "strand";
        // what strand_dev_multiplier scales: "ld" = the development length only (the default); "lt_ld" = Eriksson
        // Beam: the transfer length too, wherever a strand is bonded from a member end - the transfer of its prestress
        // (force, stresses, shear) and the start of its development ramp (a debonded end: lt and ld x
        // debond_dev_multiplier alone, not compounded; README item 41; .ebf imports). Same when the multiplier is 1
        public string StrandDevScope { get; set; } = "ld";
        public double MildDevMultiplier { get; set; } = 1.0;    // on the ACI 25.4.2.3 development length of bars
        // horizontal shear at the topping interface (ACI 16.4 / PCI Design Handbook 5.3.5)
        public string HsDemand { get; set; } = "total";         // total: Vu of all loads; composite: Vu of the loads on the composite section
        public string HsMethod { get; set; } = "ACI";           // ACI: vuh = Vu/(bv d); PCI: Fh = min(0.85 f'c A_topping, Aps fps) over lvh
        public bool HsMue { get; set; } = false;                // roughened: shear friction with mu_e = 1000 lam bv d mu / Vuh <= 2.9
        public string HsFc { get; set; } = "precast";           // f'c for the interface limits: precast | weakest (precast, topping)
        public List<LoadCombination> ServiceCombos { get; set; } = new List<LoadCombination>();
        public List<LoadCombination> StrengthCombos { get; set; } = new List<LoadCombination>();
        public LossOptions Losses { get; set; } = new LossOptions();
        public DeflectionMultipliers Deflection { get; set; } = new DeflectionMultipliers();

        public Criteria() { }

        public Criteria Clone()
        {
            var c = (Criteria)MemberwiseClone();
            c.ServiceCombos = ServiceCombos.Select(x => x.Clone()).ToList();
            c.StrengthCombos = StrengthCombos.Select(x => x.Clone()).ToList();
            c.Losses = Losses.Clone();
            c.Deflection = Deflection.Clone();
            c.TorsionXxyLedges = TorsionXxyLedges == null ? null : new List<(double, double)>(TorsionXxyLedges);
            return c;
        }

        /// <summary>torsion_xxy_ledges from a JSON value: None, or [[left protrusion, thickness], [right protrusion,
        /// thickness]] (the solver reads it as ((float(a), float(t)) for a, t in own)).</summary>
        static List<(double, double)>? LedgesFrom(object? v)
        {
            if (v == null) return null;
            if (v is List<(double, double)> l) return new List<(double, double)>(l);
            var outp = new List<(double, double)>();
            foreach (var item in (System.Collections.IEnumerable)v)
            {
                if (item is ValueTuple<double, double> vt) { outp.Add(vt); continue; }
                var pair = ((System.Collections.IEnumerable)item!).Cast<object?>().ToList();
                if (pair.Count != 2) throw new PyValueError($"too many values to unpack (expected 2)");
                outp.Add((Py.ToDouble(pair[0]), Py.ToDouble(pair[1])));
            }
            return outp;
        }

        /// <summary>The python field names of the scalar fields, in declaration order (dataclasses.fields(Criteria)
        /// without service_combos, strength_combos, losses, deflection).</summary>
        public static readonly string[] ScalarFieldNames =
        {
            "phi_flexure", "phi_shear", "phi_compression", "ecu", "transfer_compression", "transfer_compression_end",
            "transfer_tension", "transfer_tension_end", "transfer_supports", "service_comp_total", "service_comp_sustained",
            "class_u", "class_t", "fr", "defl_total_limit", "defl_live_limit", "check_shear_within_critical", "torsion_cover",
            "torsion_method", "dev_area_model", "mixed_pull_fse", "shear_d_hogging", "torsion_over_tnmax", "vci_mcre", "vci_vi",
            "live_defl_cracked", "camber_lt", "lt_iteration", "cracked_prestress", "hogging_defl_icr", "crack_control_bars",
            "crack_control_cover", "crack_spacing_negative", "comp_zone_steel",
            "strand_curve", "phi_dev_transition", "phi_dev_weight", "bar_cover", "bar_dev_compression", "deflection_integration",
            "live_defl_cases", "total_defl_dead", "lambda_rules", "per_foot_width", "stirrup_credit", "service_class_fibre",
            "slender_flexure_region", "drape_slope_tie", "vp_sign", "debond_point_test", "vs_cap", "shear_fy_limit",
            "torsion_xxy", "torsion_xxy_split", "torsion_xxy_ledges", "topping_strands", "torsion_support_location",
            "torsion_support_spacing", "strand_dev_multiplier",
            "debond_dev_multiplier", "debond_dev_ends", "strand_dev_scope", "mild_dev_multiplier", "hs_demand", "hs_method", "hs_mue", "hs_fc",
        };

        /// <summary>hasattr(crit, name) for a dataclass field (scalar or not).</summary>
        public static bool HasField(string name) =>
            Array.IndexOf(ScalarFieldNames, name) >= 0 || name == "service_combos" || name == "strength_combos" || name == "losses" || name == "deflection";

        /// <summary>getattr(crit, name) for a scalar field (boxed double / bool / string / null).</summary>
        public object? GetField(string name)
        {
            switch (name)
            {
                case "phi_flexure": return PhiFlexure;
                case "phi_shear": return PhiShear;
                case "phi_compression": return PhiCompression;
                case "ecu": return Ecu;
                case "transfer_compression": return TransferCompression;
                case "transfer_compression_end": return TransferCompressionEnd;
                case "transfer_tension": return TransferTension;
                case "transfer_tension_end": return TransferTensionEnd;
                case "transfer_supports": return TransferSupports;
                case "service_comp_total": return ServiceCompTotal;
                case "service_comp_sustained": return ServiceCompSustained;
                case "class_u": return ClassU;
                case "class_t": return ClassT;
                case "fr": return Fr;
                case "defl_total_limit": return DeflTotalLimit;
                case "defl_live_limit": return DeflLiveLimit;
                case "check_shear_within_critical": return CheckShearWithinCritical;
                case "torsion_cover": return TorsionCover;
                case "torsion_method": return TorsionMethod;
                case "dev_area_model": return DevAreaModel;
                case "mixed_pull_fse": return MixedPullFse;
                case "shear_d_hogging": return ShearDHogging;
                case "torsion_over_tnmax": return TorsionOverTnmax;
                case "vci_mcre": return VciMcre;
                case "vci_vi": return VciVi;
                case "live_defl_cracked": return LiveDeflCracked;
                case "camber_lt": return CamberLt;
                case "lt_iteration": return LtIteration;
                case "cracked_prestress": return CrackedPrestress;
                case "hogging_defl_icr": return HoggingDeflIcr;
                case "crack_control_bars": return CrackControlBars;
                case "crack_control_cover": return CrackControlCover;
                case "crack_spacing_negative": return CrackSpacingNegative;
                case "comp_zone_steel": return CompZoneSteel;
                case "strand_curve": return StrandCurve;
                case "phi_dev_transition": return PhiDevTransition;
                case "phi_dev_weight": return PhiDevWeight;
                case "bar_cover": return BarCover;
                case "bar_dev_compression": return BarDevCompression;
                case "deflection_integration": return DeflectionIntegration;
                case "live_defl_cases": return LiveDeflCases;
                case "total_defl_dead": return TotalDeflDead;
                case "lambda_rules": return LambdaRules;
                case "per_foot_width": return PerFootWidth;
                case "stirrup_credit": return StirrupCredit;
                case "service_class_fibre": return ServiceClassFibre;
                case "slender_flexure_region": return SlenderFlexureRegion;
                case "drape_slope_tie": return DrapeSlopeTie;
                case "vp_sign": return VpSign;
                case "debond_point_test": return DebondPointTest;
                case "vs_cap": return VsCap;
                case "shear_fy_limit": return ShearFyLimit;
                case "torsion_xxy": return TorsionXxy;
                case "torsion_xxy_split": return TorsionXxySplit;
                case "torsion_xxy_ledges":
                    return TorsionXxyLedges == null ? null
                        : TorsionXxyLedges.Select(p => (object?)new List<object?> { p.Item1, p.Item2 }).ToList();
                case "topping_strands": return ToppingStrands;
                case "torsion_support_location": return TorsionSupportLocation;
                case "torsion_support_spacing": return TorsionSupportSpacing;
                case "strand_dev_multiplier": return StrandDevMultiplier;
                case "debond_dev_multiplier": return DebondDevMultiplier;
                case "debond_dev_ends": return DebondDevEnds;
                case "strand_dev_scope": return StrandDevScope;
                case "mild_dev_multiplier": return MildDevMultiplier;
                case "hs_demand": return HsDemand;
                case "hs_method": return HsMethod;
                case "hs_mue": return HsMue;
                case "hs_fc": return HsFc;
                default: throw new PyAttributeError($"'Criteria' object has no attribute '{name}'");
            }
        }

        /// <summary>setattr(crit, name, v) for a scalar field (the value converted to the field's type).</summary>
        public void SetField(string name, object? v)
        {
            double D() => Py.ToDouble(v);
            string S() => v as string ?? Py.Str(v);
            bool B() => Py.Truthy(v);
            switch (name)
            {
                case "phi_flexure": PhiFlexure = D(); break;
                case "phi_shear": PhiShear = D(); break;
                case "phi_compression": PhiCompression = D(); break;
                case "ecu": Ecu = D(); break;
                case "transfer_compression": TransferCompression = D(); break;
                case "transfer_compression_end": TransferCompressionEnd = D(); break;
                case "transfer_tension": TransferTension = D(); break;
                case "transfer_tension_end": TransferTensionEnd = D(); break;
                case "transfer_supports": TransferSupports = S(); break;
                case "service_comp_total": ServiceCompTotal = D(); break;
                case "service_comp_sustained": ServiceCompSustained = D(); break;
                case "class_u": ClassU = D(); break;
                case "class_t": ClassT = D(); break;
                case "fr": Fr = D(); break;
                case "defl_total_limit": DeflTotalLimit = D(); break;
                case "defl_live_limit": DeflLiveLimit = D(); break;
                case "check_shear_within_critical": CheckShearWithinCritical = B(); break;
                case "torsion_cover": TorsionCover = D(); break;
                case "torsion_method": TorsionMethod = S(); break;
                case "dev_area_model": DevAreaModel = B(); break;
                case "mixed_pull_fse": MixedPullFse = S(); break;
                case "shear_d_hogging": ShearDHogging = S(); break;
                case "torsion_over_tnmax": TorsionOverTnmax = S(); break;
                case "vci_mcre": VciMcre = S(); break;
                case "vci_vi": VciVi = S(); break;
                case "live_defl_cracked": LiveDeflCracked = S(); break;
                case "camber_lt": CamberLt = S(); break;
                case "lt_iteration": LtIteration = S(); break;
                case "cracked_prestress": CrackedPrestress = S(); break;
                case "hogging_defl_icr": HoggingDeflIcr = S(); break;
                case "crack_control_bars": CrackControlBars = S(); break;
                case "crack_control_cover": CrackControlCover = S(); break;
                case "crack_spacing_negative": CrackSpacingNegative = S(); break;
                case "comp_zone_steel": CompZoneSteel = S(); break;
                case "strand_curve": StrandCurve = S(); break;
                case "phi_dev_transition": PhiDevTransition = S(); break;
                case "phi_dev_weight": PhiDevWeight = S(); break;
                case "bar_cover": BarCover = S(); break;
                case "bar_dev_compression": BarDevCompression = S(); break;
                case "deflection_integration": DeflectionIntegration = S(); break;
                case "live_defl_cases": LiveDeflCases = S(); break;
                case "total_defl_dead": TotalDeflDead = S(); break;
                case "lambda_rules": LambdaRules = S(); break;
                case "per_foot_width": PerFootWidth = S(); break;
                case "stirrup_credit": StirrupCredit = S(); break;
                case "service_class_fibre": ServiceClassFibre = S(); break;
                case "slender_flexure_region": SlenderFlexureRegion = S(); break;
                case "drape_slope_tie": DrapeSlopeTie = S(); break;
                case "vp_sign": VpSign = S(); break;
                case "debond_point_test": DebondPointTest = S(); break;
                case "vs_cap": VsCap = S(); break;
                case "shear_fy_limit": ShearFyLimit = S(); break;
                case "torsion_xxy": TorsionXxy = v == null ? (double?)null : D(); break;
                case "torsion_xxy_split": TorsionXxySplit = S(); break;
                case "torsion_xxy_ledges": TorsionXxyLedges = LedgesFrom(v); break;
                case "topping_strands": ToppingStrands = S(); break;
                case "torsion_support_location": TorsionSupportLocation = D(); break;
                case "torsion_support_spacing": TorsionSupportSpacing = D(); break;
                case "strand_dev_multiplier": StrandDevMultiplier = D(); break;
                case "debond_dev_multiplier": DebondDevMultiplier = D(); break;
                case "debond_dev_ends": DebondDevEnds = S(); break;
                case "strand_dev_scope": StrandDevScope = S(); break;
                case "mild_dev_multiplier": MildDevMultiplier = D(); break;
                case "hs_demand": HsDemand = S(); break;
                case "hs_method": HsMethod = S(); break;
                case "hs_mue": HsMue = B(); break;
                case "hs_fc": HsFc = S(); break;
                default: throw new PyAttributeError($"'Criteria' object has no attribute '{name}'");
            }
        }
    }

    public sealed class DoubleTee
    {
        public string Name { get; set; } = "";
        public double Length { get; set; }                      // overall member length, in
        /// <summary>Any shapes.* section (Python annotates DoubleTeeShape but holds any shape).</summary>
        public Shape Shape { get; set; } = new DoubleTeeShape();
        public Concrete Concrete { get; set; } = new Concrete();
        public List<Strand> Strands { get; set; } = new List<Strand>();
        public StrandSteel StrandSteel { get; set; } = new StrandSteel();
        public MildSteel Mild { get; set; } = new MildSteel();            // transverse steel (stirrups, torsion ties)
        public List<MildBar> Bars { get; set; } = new List<MildBar>();    // longitudinal rebar and mesh wires
        public MildSteel RebarSteel { get; set; } = new MildSteel();
        public MildSteel MeshSteel { get; set; } = new MildSteel();
        public Topping Topping { get; set; } = new Topping();
        public double BearingStart { get; set; } = 0.0;         // support location from member start, in
        public double BearingEnd { get; set; } = 0.0;           // from member end, in
        public double BearingLength { get; set; } = 6.0;        // pad length of the start bearing (the bearing location is its centre)
        // pad length of the end bearing when it differs from the start's (None: bearing_length); each end's own pad
        // sets that end's face of support: the h/2 shear critical section and the slender spandrel end region
        // (README item 10)
        public double? BearingLengthEnd { get; set; }
        public List<LineLoad> LineLoads { get; set; } = new List<LineLoad>();
        public List<PointLoad> PointLoads { get; set; } = new List<PointLoad>();
        public List<PointMoment> PointMoments { get; set; } = new List<PointMoment>();
        public bool PatternLive { get; set; } = false;          // also load the span and each overhang with live load alone
        public double SelfWeightMultiplier { get; set; } = 1.0;
        public HandlingStage Stripping { get; set; } = new HandlingStage(true, 24.0, 24.0, 1.4);
        public HandlingStage Transportation { get; set; } = new HandlingStage(false, 24.0, 24.0, 1.5);
        public HandlingStage Erection { get; set; } = new HandlingStage(false, 24.0, 24.0, 1.2);
        public Criteria Criteria { get; set; } = new Criteria();
        public double StirrupAvPerIn { get; set; } = 0.0;       // provided Av/s (in^2/in) over the whole member, 0 = none
        public List<StirrupZone> StirrupZones { get; set; } = new List<StirrupZone>();  // provided stirrups by zone (added to the above)
        public bool RoofAsLive { get; set; } = true;            // False: case R is a sustained (dead-like) superimposed load
        public bool UnsymmetricBending { get; set; } = false;   // laterally unrestrained unsymmetric section (e.g. stadium riser)
        public List<string> Warnings { get; set; } = new List<string>();  // input notes collected by validate() / importers
        public string Source { get; set; } = "json";            // "ebf" for Eriksson files (some input checks become warnings)
        /// <summary>options of the design checks in dt_solver.checks (dapped ends, ledges, bearings, ...), by check name
        /// (values: the check modules' Options objects)</summary>
        public PyDict Extras { get; set; } = new PyDict();
        // user analysis points (Eriksson Settings.AnalysisPoints): distances from the left end of the member,
        // in; added to the analysis stations of every stage, their rows flagged row["user_point"] = True
        public List<double> ExtraPointsIn { get; set; } = new List<double>();
        public List<string> ExtraPointLabels { get; set; } = new List<string>();   // optional label per point

        public DoubleTee() { }
        public DoubleTee(string name, double length, Shape shape, Concrete concrete, List<Strand> strands)
        {
            Name = name; Length = length; Shape = shape; Concrete = concrete; Strands = strands;
        }

        public double Span => Length - BearingStart - BearingEnd;

        /// <summary>Pad length of the bearing at the member end (the start's unless bearing_length_end is given).</summary>
        public double BearingLengthAtEnd => BearingLengthEnd == null ? BearingLength : BearingLengthEnd.Value;

        public double Aps => Py.Sum(Strands.Select(s => s.Area));

        /// <summary>getattr(dt, "stripping" | "transportation" | "erection")</summary>
        public HandlingStage Handling(string name)
        {
            switch (name)
            {
                case "stripping": return Stripping;
                case "transportation": return Transportation;
                case "erection": return Erection;
                default: throw new PyAttributeError($"'DoubleTee' object has no attribute '{name}'");
            }
        }

        /// <summary>copy.deepcopy(dt). Extras values are deep-copied when they are PyDict or implement
        /// System.ICloneable (check Options), else shared.</summary>
        public DoubleTee Clone()
        {
            var c = (DoubleTee)MemberwiseClone();
            c.Shape = Shape.Clone();
            c.Concrete = Concrete.Clone();
            c.Strands = Strands.Select(s => s.Clone()).ToList();
            c.StrandSteel = StrandSteel.Clone();
            c.Mild = Mild.Clone();
            c.Bars = Bars.Select(b => b.Clone()).ToList();
            c.RebarSteel = RebarSteel.Clone();
            c.MeshSteel = MeshSteel.Clone();
            c.Topping = Topping.Clone();
            c.LineLoads = LineLoads.Select(x => x.Clone()).ToList();
            c.PointLoads = PointLoads.Select(x => x.Clone()).ToList();
            c.PointMoments = PointMoments.Select(x => x.Clone()).ToList();
            c.Stripping = Stripping.Clone();
            c.Transportation = Transportation.Clone();
            c.Erection = Erection.Clone();
            c.Criteria = Criteria.Clone();
            c.StirrupZones = StirrupZones.Select(z => z.Clone()).ToList();
            c.Warnings = new List<string>(Warnings);
            var ex = new PyDict();
            foreach (var kv in Extras)
            {
                object? v = kv.Value;
                if (v is PyDict pd) v = pd.DeepCopy();
                else if (v is ICloneable cl) v = cl.Clone();
                ex[kv.Key] = v;
            }
            c.Extras = ex;
            c.ExtraPointsIn = new List<double>(ExtraPointsIn);
            c.ExtraPointLabels = new List<string>(ExtraPointLabels);
            return c;
        }
    }

    /// <summary>model.py module constants.</summary>
    public static class Model
    {
        static PyDict F(params object[] kv) => PyDict.Of(kv);

        /// <summary>label suffix of the seismic twin an .ebf import adds for every combination with a seismic factor
        /// (Eriksson runs each one with the seismic load reversed); the bearing check's Eriksson service reaction
        /// keys on it</summary>
        public const string SeismicTwinSuffix = " (-E)";

        /// <summary>ASCE 7-16 2.4.1 (Lr, S and R as alternatives)</summary>
        public static readonly List<LoadCombination> DefaultService = new List<LoadCombination>
        {
            new LoadCombination("1.0D", F("D", 1.0)),
            new LoadCombination("1.0D + 1.0L", F("D", 1.0, "L", 1.0)),
            new LoadCombination("1.0D + 1.0Lr", F("D", 1.0, "Lr", 1.0)),
            new LoadCombination("1.0D + 1.0S", F("D", 1.0, "S", 1.0)),
            new LoadCombination("1.0D + 1.0R", F("D", 1.0, "R", 1.0)),
            new LoadCombination("1.0D + 0.75L + 0.75Lr", F("D", 1.0, "L", 0.75, "Lr", 0.75)),
            new LoadCombination("1.0D + 0.75L + 0.75S", F("D", 1.0, "L", 0.75, "S", 0.75)),
            new LoadCombination("1.0D + 0.75L + 0.75R", F("D", 1.0, "L", 0.75, "R", 0.75)),
        };

        /// <summary>ASCE 7-16 2.3.1 (gravity combinations)</summary>
        public static readonly List<LoadCombination> DefaultStrength = new List<LoadCombination>
        {
            new LoadCombination("1.4D", F("D", 1.4)),
            new LoadCombination("1.2D + 1.6L + 0.5Lr", F("D", 1.2, "L", 1.6, "Lr", 0.5)),
            new LoadCombination("1.2D + 1.6L + 0.5S", F("D", 1.2, "L", 1.6, "S", 0.5)),
            new LoadCombination("1.2D + 1.6L + 0.5R", F("D", 1.2, "L", 1.6, "R", 0.5)),
            new LoadCombination("1.2D + 1.6Lr + 1.0L", F("D", 1.2, "Lr", 1.6, "L", 1.0)),
            new LoadCombination("1.2D + 1.6S + 1.0L", F("D", 1.2, "S", 1.6, "L", 1.0)),
            new LoadCombination("1.2D + 1.6R + 1.0L", F("D", 1.2, "R", 1.6, "L", 1.0)),
        };
    }
}
