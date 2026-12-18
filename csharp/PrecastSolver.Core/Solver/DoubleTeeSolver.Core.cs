// Port of dt_solver/solver.py, class DoubleTeeSolver (part 1, SOLVER-A): constructor, every instance field,
// combinations, sections, loads, torsion section, strands along the member, mild reinforcement, stirrups.
// See csharp/PORTING.md. Arithmetic is kept in the Python's order.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using PrecastSolver.Checks;

namespace PrecastSolver
{
    public partial class DoubleTeeSolver
    {
        // ------------------------------------------------------------ fields (every attribute of the Python object)

        public DoubleTee Dt { get; private set; }
        public Criteria C { get; private set; }
        public double L { get; private set; }
        /// <summary>Analysis stations as fractions of the length (sorted, unique).</summary>
        public List<double> Xr { get; private set; }
        /// <summary>Stations that are user analysis points (dt.extra_points_in).</summary>
        public HashSet<double> UserXr { get; private set; }
        /// <summary>self.inplace_xr: the in-place stage's own stations (rounded to 9 places) when given; null = every station.</summary>
        public HashSet<double>? InplaceXr { get; private set; }
        /// <summary>Superimposed loads treated as permanent ("Dc", and "R" unless roof load is live).</summary>
        public string[] Sustained { get; private set; }
        public string[] DeadCases { get; private set; }
        public bool Pattern { get; private set; }
        public string[] LiveCases { get; private set; }
        public bool TorsionPattern { get; private set; }
        /// <summary>Torsion pattern cases: Lpos removes the -e side's live load, Lneg the +e side's.</summary>
        public string[] TorsionCases { get; private set; } = Array.Empty<string>();
        /// <summary>self._curve: strand stress-strain law (strand_stress).</summary>
        internal string Curve = "pci";
        /// <summary>(x0, x1) ranges where design-check modules take the member's shear capacity away.</summary>
        public List<(double, double)> NoShearZones { get; set; } = new List<(double, double)>();

        // _build_sections
        public double Ec { get; private set; }
        public double Eci { get; private set; }
        public double Eps { get; private set; }
        public bool HasTopping { get; private set; }
        public double Ect { get; private set; }
        public double NTop { get; private set; }
        public Geometry Geom { get; private set; } = null!;
        public List<List<(double, double)>> TopPolys { get; private set; } = new List<List<(double, double)>>();
        public Props NcGross { get; private set; } = null!;
        public bool Draped { get; private set; }
        public Props Nc { get; private set; } = null!;
        public Props Comp { get; private set; } = null!;
        public Props CompGross { get; private set; } = null!;
        /// <summary>Top of the precast (y = 0 at its bottom).</summary>
        public double H { get; private set; }
        /// <summary>Top of the topping (= H when untopped).</summary>
        public double Hc { get; private set; }
        /// <summary>self.top_strand: per strand, it lies in the composite topping (in place only; README 24).</summary>
        public List<bool> TopStrand { get; private set; } = new List<bool>();
        public double VsRatio { get; private set; }
        public double PerFoot { get; private set; }
        public double WSw { get; private set; }
        public double WTop { get; private set; }
        public List<double> Pulls { get; private set; } = new List<double>();
        public List<double> FpjI { get; private set; } = new List<double>();

        // private / working attributes (Python leading underscore); internal so the other partial files and
        // the check modules can reach them
        readonly Dictionary<string, (Props, Props)> _secCache = new Dictionary<string, (Props, Props)>();
        /// <summary>self._lt_ref: per-strand transfer length reference (set by PrestressState).</summary>
        internal List<double> LtRef = new List<double>();
        /// <summary>self._last_strand_f: developed stress per strand of the last FlexuralCapacity forces() call.</summary>
        internal List<double> LastStrandF = new List<double>();
        /// <summary>self._ps_inplace (set by Inplace).</summary>
        internal List<PyDict>? PsInplace;
        /// <summary>self._ps_service / self._ps_strength (set by Inplace; getattr default {}): each combination's
        /// in-place prestress states with the live-load regain (README item 42), ps itself without it.</summary>
        internal Dictionary<string, List<PyDict>>? PsService, PsStrength;
        /// <summary>self._cap_strength (set by Inplace; getattr default {}): each strength combination's capacities
        /// (one set per distinct set of regain cases).</summary>
        internal Dictionary<string, List<PyDict>>? CapStrength;
        /// <summary>self._defl_x: deflection output points (getattr(self, "_defl_x", [mid]): null = absent).</summary>
        internal List<double>? DeflX;
        /// <summary>self._fibres (hasattr: null = absent).</summary>
        internal FibreSection? Fibres;
        /// <summary>self._mdc_cache (self.__dict__.setdefault("_mdc_cache", {})), keyed on round(x, 9).</summary>
        internal Dictionary<double, double> MdcCache = new Dictionary<double, double>();
        /// <summary>self._last_fb</summary>
        internal double LastFb;
        /// <summary>self._last_bar_stress: (bar, stress) pairs (getattr default []).</summary>
        internal List<(MildBar, double)> LastBarStress = new List<(MildBar, double)>();
        /// <summary>self._last_Icr</summary>
        internal double LastIcr;
        /// <summary>self._last_crack_face: the cracked face of the last cracked_point ("bottom" / "top"; null uncracked).</summary>
        internal string? LastCrackFace;
        /// <summary>self._last_dfps = max(dfps): the (delta fps, x) pair with the largest delta fps.</summary>
        internal (double, double) LastDfps;
        /// <summary>self._last_cracked_fraction (null = never set)</summary>
        internal double? LastCrackedFraction;
        /// <summary>self._last_cracked_props: (A, cy, I, c) of Eriksson's cracked analysis at the last point.</summary>
        internal (double, double, double, double)? LastCrackedProps;
        /// <summary>self._last_icr_points: the last combination's cracked I per point (null where uncracked).</summary>
        internal List<double?>? LastIcrPoints;
        /// <summary>self._eri_section / self._eri_nc_section (hasattr: null = absent).</summary>
        TransformedCrackedSection? _eriSection, _eriNcSection;

        // ------------------------------------------------------------ construction

        public DoubleTeeSolver(DoubleTee dt, IList<double>? locations = null, IList<double>? inplaceLocations = null)
        {
            Validation.Validate(dt);
            if (Py.Truthy(dt.Extras))   // check modules that adjust the member first (must be idempotent)
                CheckModules.Prepare(dt);
            Dt = dt;
            C = dt.Criteria;
            Curve = C.StrandCurve;   // strand stress-strain law (strand_stress)
            L = dt.Length;
            int n = 100;
            var baseXr = new List<double>();
            for (int i = 0; i < n + 1; i++) baseXr.Add((double)i / n);
            // user analysis points (dt.extra_points_in, in from the left end) join every stage's stations
            // (stations are kept exactly as given: a point on a load discontinuity must stay on it)
            var xr = Py.Sorted(new HashSet<double>(locations ?? (IList<double>)baseXr));
            var user = new List<double>();
            foreach (var x in (IEnumerable<double>?)dt.ExtraPointsIn ?? Array.Empty<double>())
            {
                double r = PMin(PMax(x / L, 0.0), 1.0);
                double hit = Py.MinBy(xr, q => Math.Abs(q - r));
                if (Math.Abs(hit - r) <= 1e-9)
                    user.Add(hit);
                else
                {
                    xr.Add(r);
                    user.Add(r);
                }
            }
            Xr = Py.Sorted(new HashSet<double>(xr));
            UserXr = new HashSet<double>(user);
            // the in-place stage's own stations when they are a subset of the stations (verify_all passes the union of
            // Eriksson's transfer and in-place analysis points and its in-place points here): the in-place cracked
            // fractions take their max over the member at these alone (README 17); None: every station
            if (inplaceLocations == null)
                InplaceXr = null;
            else
            {
                InplaceXr = new HashSet<double>(inplaceLocations.Select(q => Py.Round(q, 9)));
                InplaceXr.UnionWith(user.Select(q => Py.Round(q, 9)));
            }
            // superimposed loads treated as permanent (losses, sustained stress, long-term deflection)
            Sustained = dt.RoofAsLive ? new[] { "Dc" } : new[] { "Dc", "R" };
            DeadCases = dt.RoofAsLive ? Solver.DEAD_CASES.ToArray() : Solver.DEAD_CASES.Concat(new[] { "R" }).ToArray();
            // pattern live load (overhangs): live load also on the span alone and on the overhangs alone
            Pattern = dt.PatternLive && (dt.BearingStart > 1e-6 || dt.BearingEnd > 1e-6);
            LiveCases = Pattern ? Solver.LIVE_CASES.Concat(new[] { "Lspan", "Lovh" }).ToArray() : Solver.LIVE_CASES.ToArray();
            // pattern live load on ledges (Eriksson PatternLiveLoads "torsion" patterns): each live combination
            // is repeated with the eccentric live load on one side removed (live on the -e side only, and on
            // the +e side only); centric live load stays in both. As Eriksson, a variant only when the side it
            // removes carries eccentric live load and some live load is left (on the other side or centric): with
            // eccentric live load on one side only there is one variant (the centric live load alone), or none
            // without centric live load (README item 29)
            var sides = new HashSet<int>();
            if (dt.PatternLive)
            {
                foreach (var ll in dt.LineLoads)
                {
                    if (DGet(ll.WStart, "L") != 0 || DGet(ll.WEnd, "L") != 0)
                        foreach (var p in LineParts(ll, "L", 0))
                            if (p.Item3 != 0 || p.Item4 != 0)
                                sides.Add(EccSign(p.Item5, p.Item6));
                }
                foreach (var pl in dt.PointLoads)
                    if (DGet(pl.P, "L") != 0)
                        sides.Add(EccSign(pl.Ecc));
            }
            // torsion pattern cases: Lpos removes the -e side's live load, Lneg the +e side's
            TorsionCases = new[] { ("Lpos", -1), ("Lneg", 1) }
                .Where(cr => sides.Contains(cr.Item2) && sides.Any(sd => sd != cr.Item2)).Select(cr => cr.Item1).ToArray();
            TorsionPattern = TorsionCases.Length > 0;
            if (TorsionPattern)
                LiveCases = LiveCases.Concat(new[] { "Lneg", "Lpos" }).ToArray();
            BuildSections();
            // (x0, x1) ranges where design-check modules take the member's shear capacity away (dapped ends)
            NoShearZones = new List<(double, double)>();
            if (Py.Truthy(dt.Extras))
                NoShearZones = CheckModules.NoShearZones(this);
        }

        /// <summary>Included combinations; with pattern live load each live combination is repeated with the
        /// live load on the span only and on the overhangs only (as Eriksson).</summary>
        public List<LoadCombination> Combos(string kind)
        {
            var out_ = new List<LoadCombination>();
            foreach (var cb in (kind == "service" ? C.ServiceCombos : C.StrengthCombos))
            {
                if (!cb.Include)
                    continue;
                out_.Add(cb);
                if (Pattern && DGet(cb.Factors, "L") != 0 && SpanPatternDiffers())
                {
                    foreach (var (case_, tag) in new[] { ("Lspan", "live on span"), ("Lovh", "live on overhangs") })
                        out_.Add(new LoadCombination($"{cb.Label} ({tag})", RenameFactor(cb.Factors, "L", case_)));
                }
                if (TorsionPattern && DGet(cb.Factors, "L") != 0)
                {
                    foreach (var (case_, tag) in new[] { ("Lpos", "eccentric live on +e side only"), ("Lneg", "eccentric live on -e side only") })
                    {
                        if (Array.IndexOf(TorsionCases, case_) < 0)
                            continue;
                        out_.Add(new LoadCombination($"{cb.Label} ({tag})", RenameFactor(cb.Factors, "L", case_)));
                    }
                }
            }
            return out_;
        }

        bool? _spanPattern;

        /// <summary>The span / overhang live-load patterns are run only where both keep some live load: live load L
        /// on the span and on an overhang. Otherwise one of them is the full live load and the other none, and
        /// Eriksson does not repeat the combination (as the torsion patterns, README item 29): "T-Spandrel R4-06"
        /// (bearings 18 / 6 in, every live point load on the span) has 3 strength combinations and 3 bearing
        /// results, not 7.</summary>
        bool SpanPatternDiffers()
        {
            if (_spanPattern == null)
            {
                bool Loaded(string case_)
                {
                    var ld = CaseLoading(case_);
                    return ld.Segments.Count > 0 || ld.Points.Count > 0 || ld.Moments.Count > 0;
                }
                _spanPattern = Loaded("Lspan") && Loaded("Lovh");
            }
            return _spanPattern.Value;
        }

        /// <summary>f = dict(factors); f[to] = f.pop(from): the renamed key goes to the end (Python dict order).</summary>
        static PyDict RenameFactor(PyDict factors, string from, string to)
        {
            var f = factors.Copy();
            var v = f.Pop(from);
            f[to] = v;
            return f;
        }

        /// <summary>Side of an eccentric load (+1 / -1, 0 = centric), from its mean eccentricity.</summary>
        internal static int EccSign(double e0, double? e1 = null)
        {
            double e = (e0 + (e1 ?? e0)) / 2;
            return (e > 1e-9 ? 1 : 0) - (e < -1e-9 ? 1 : 0);
        }

        /// <summary>Pieces (x0, x1, w0, w1, e0, e1) of a line load for load case `key`; with a torsion pattern
        /// (drop = side removed) a load whose eccentricity changes sign is split at e = 0 and the part on
        /// the dropped side left out.</summary>
        internal static List<(double, double, double, double, double, double)> LineParts(LineLoad ll, string key, int drop)
        {
            double w0 = DGet(ll.WStart, key);
            double w1 = DGet(WEndOrStart(ll), key);
            double e0 = ll.EccStart;
            double e1 = ll.EccEnd == null ? ll.EccStart : ll.EccEnd.Value;
            var parts = new List<(double, double, double, double, double, double)> { (ll.Start, ll.End, w0, w1, e0, e1) };
            if (e0 * e1 < 0 && ll.End > ll.Start)
            {
                double t = e0 / (e0 - e1);
                double xm = ll.Start + t * (ll.End - ll.Start), wm = w0 + t * (w1 - w0);
                parts = new List<(double, double, double, double, double, double)> { (ll.Start, xm, w0, wm, e0, 0.0), (xm, ll.End, wm, w1, 0.0, e1) };
            }
            if (drop != 0)
                parts = parts.Where(p => EccSign(p.Item5, p.Item6) != drop).ToList();
            return parts;
        }

        // ------------------------------------------------------------ sections

        void BuildSections()
        {
            var dt = Dt;
            Ec = dt.Concrete.EcValue();
            Eci = dt.Concrete.EciValue();
            Eps = dt.StrandSteel.Eps;
            HasTopping = dt.Topping.Present && dt.Topping.Composite;
            Ect = HasTopping ? dt.Topping.Concrete.EcValue() : Ec;
            NTop = HasTopping ? Py.Div(Ect, Ec) : 1.0;
            Geom = dt.Shape.Geometry();
            TopPolys = dt.Topping.Present ? Geom.ToppingPolys(dt.Topping) : new List<List<(double, double)>>();
            NcGross = Geom.Section().Props();
            _secCache.Clear();
            Draped = dt.Strands.Any(s => s.Profile != null && s.Profile.Count > 0);
            H = Geom.Ymax;   // top of the precast (y = 0 at its bottom)
            var hs = new List<double> { H };
            foreach (var p in TopPolys) foreach (var q in p) hs.Add(q.Item2);
            Hc = Py.Max(hs);
            // strands in the composite topping (criteria.topping_strands = "inplace", .ebf imports; README 24): in
            // the composite section and the in-place stage only, not in the precast's
            TopStrand = dt.Strands.Select(s =>
            {
                double ys = s.Y;
                foreach (var q in s.Profile ?? new List<(double, double)>()) ys = PMax(ys, q.Item2);
                return InTopping(ys);
            }).ToList();
            (Nc, Comp) = Transformed(Enumerable.Range(0, dt.Strands.Count).ToList(), dt.Length / 2);
            if (HasTopping)
            {
                var ct = Geom.Section();
                foreach (var p in TopPolys)
                    ct.AddPolygon(p, NTop);
                CompGross = ct.Props();
            }
            else
                CompGross = NcGross;
            // V/S for shrinkage: solid outline (voids ignored, as Eriksson) over the outer perimeter
            double solidArea = Py.Sum(Geom.Solids.Select(p => Section.PolygonTerms(p).A));
            VsRatio = Py.Div(solidArea, Geom.Perimeter());
            // Eriksson reports hollow-core forces and capacities per foot of slab width - of the composite topping's
            // width where that is wider (criteria.per_foot_width = "topping", .ebf imports; README item 25)
            double wPf = Geom.Xmax - Geom.Xmin;
            if (C.PerFootWidth == "topping" && HasTopping && TopPolys.Count > 0)
                wPf = PMax(wPf, Py.Max(TopPolys.SelectMany(p => p).Select(q => q.Item1)) - Py.Min(TopPolys.SelectMany(p => p).Select(q => q.Item1)));
            PerFoot = dt.Shape.Kind == "hollow core" ? Py.Div(12.0, wPf) : 1.0;
            WSw = NcGross.A * dt.Concrete.UnitWeight / 1728.0 * dt.SelfWeightMultiplier;
            double topArea = Py.Sum(TopPolys.Select(p => Section.PolygonTerms(p).A));
            WTop = dt.Topping.Present && dt.Topping.AddWeight
                ? topArea * dt.Topping.Concrete.UnitWeight / 1728.0
                : 0.0;
            // per-strand jacking stress
            var sp = dt.StrandSteel;
            Pulls = dt.Strands.Select(s => s.Pull ?? sp.Pull).ToList();
            FpjI = Pulls.Select(r => r * sp.Fpu).ToList();
        }

        /// <summary>(non-composite, composite) transformed properties at x with the strands in `key` transformed
        /// at (n - 1) Aps, n = Eps / Ec -- Eriksson transforms only the strands bonded at a section.</summary>
        internal (Props, Props) Transformed(IList<int> key, double x)
        {
            var dt = Dt;
            var bars = BarsAt(x);
            var sb = new StringBuilder();
            foreach (var i in key) sb.Append(i).Append(',');
            sb.Append('|');
            foreach (var i in bars) sb.Append(i).Append(',');
            sb.Append('|');
            if (Draped)
                foreach (var i in key) sb.Append(Py.Str(Py.Round(dt.Strands[i].YAt(x), 6))).Append(',');
            string ckey = sb.ToString();
            if (_secCache.TryGetValue(ckey, out var hitv))
                return hitv;
            var nct = NcSection(key, x);
            Func<Section, Props> props = dt.UnsymmetricBending ? (Func<Section, Props>)(sec_ => sec_.PropsUnsymmetric()) : (sec_ => sec_.Props());
            var nc = props(nct);
            Props cp;
            if (HasTopping)
            {
                foreach (var p in TopPolys)
                    nct.AddPolygon(p, NTop);
                // steel in the topping (above the precast): in the composite section only, displacing topping
                // concrete, (E / Ec - n_top) A (Eriksson's CompositeTransformed; README 24, 30)
                foreach (var (y, a, E, xs) in ToppingSteel(key, x))
                    nct.AddPoint(y, a, E / Ec - NTop, xs);
                cp = props(nct);
            }
            else
                cp = nc;
            _secCache[ckey] = (nc, cp);
            return (nc, cp);
        }

        /// <summary>Height y lies above the precast, in a composite topping (or its haunch).</summary>
        public bool InTopping(double y) => HasTopping && y > H + 1e-9;

        /// <summary>(y, area, E, x) of the strands in `key` and the bonded bars at x that lie in the topping.</summary>
        internal List<(double Y, double A, double E, double X)> ToppingSteel(IList<int> key, double x)
        {
            var dt = Dt;
            var out_ = new List<(double, double, double, double)>();
            foreach (var i in key)
                if (TopStrand[i])
                    out_.Add((dt.Strands[i].YAt(x), dt.Strands[i].Area, Eps, dt.Strands[i].X));
            foreach (var i in BarsAt(x))
                if (InTopping(dt.Bars[i].Y))
                    out_.Add((dt.Bars[i].Y, dt.Bars[i].Area, BarSteel(dt.Bars[i]).Es, dt.Bars[i].X));
            return out_;
        }

        /// <summary>Transformed precast section at x: the strands in `key` and the bonded bars at (n - 1) A (steel in the
        /// topping is not part of the precast: _transformed adds it to the composite section).</summary>
        internal Section NcSection(IList<int> key, double x)
        {
            var dt = Dt;
            var nct = Geom.Section();
            foreach (var i in key)
            {
                var s = dt.Strands[i];
                if (!TopStrand[i])
                    nct.AddPoint(s.YAt(x), s.Area, Eps / Ec - 1.0, s.X);
            }
            foreach (var i in BarsAt(x))   // bonded mild steel is transformed too (Eriksson's reinforcement transformation)
            {
                var b = dt.Bars[i];
                if (!InTopping(b.Y))
                    nct.AddPoint(b.Y, b.Area, BarSteel(b).Es / Ec - 1.0, b.X);
            }
            return nct;
        }

        /// <summary>The strand is in the section at x: at or past its debond point at both ends (a strand exactly at
        /// its debond point counts, README item 17). criteria.debond_point_test = "fraction" (Eriksson Beam,
        /// .ebf imports): the test on x/L in floating point, x/L >= ds/L and x/L &lt;= 1 - de/L - at an end debond
        /// point whose fraction (L - de)/L rounds above 1 - de/L the strand is out of the section ("T-L Beam
        /// R4-03": 60 in debonding of a 58 ft member, x/L = 636/696).</summary>
        public bool PastDebond(Strand s, double x)
        {
            if (C.DebondPointTest == "fraction")
            {
                double xf = x / L;
                return xf >= s.DebondStart / L && xf <= 1.0 - s.DebondEnd / L;
            }
            return PMin(x - s.DebondStart, L - x - s.DebondEnd) > -1e-9;
        }

        internal List<int> BondedKey(double x)
        {
            var key = new List<int>();
            for (int i = 0; i < Dt.Strands.Count; i++)
            {
                if (PastDebond(Dt.Strands[i], x))
                    key.Add(i);
            }
            if (key.Count == 0)
                key = Enumerable.Range(0, Dt.Strands.Count).ToList();
            return key;
        }

        /// <summary>Lateral position of the prestress force at x: the strands' x weighted by their force (area x
        /// effective stress x transferred fraction), as strand_force weights their heights. Differs from the
        /// area-weighted strand_xcg only with mixed pulls (the spandrels' 0.11 dummy strands).</summary>
        public double StrandForceXcg(double x, IList<double> fs, IList<double> lt)
        {
            double P = 0.0, Px = 0.0;
            int n = Math.Min(Dt.Strands.Count, Math.Min(fs.Count, lt.Count));   // zip
            for (int i = 0; i < n; i++)
            {
                var s = Dt.Strands[i];
                double f_s = fs[i], l_s = lt[i];
                double f = BondFraction(s, x, l_s);
                if (f > 0)
                {
                    P += s.Area * f_s * f;
                    Px += s.Area * f_s * f * s.X;
                }
            }
            return P != 0 ? Px / P : 0.0;
        }

        /// <summary>Bottom-fibre tension (psi) from the lateral eccentricity of the prestress on a section bent
        /// about its horizontal axis (strands off the vertical centroidal axis of the transformed precast
        /// section): P (xc - xp)(xv - xc) / Iyy at the worst bottom vertex xv (lateral bending about the
        /// vertical axis alone, Izy not coupled), xp the lateral position of the prestress force
        /// (strand_force_xcg: force-weighted, as the force's height ycg). Eriksson Beam adds it to the
        /// bottom-fibre stress of its cracked fraction (percentCracked, README item 18) at points the
        /// service stress alone already cracks (fb > fr), but not to its service stresses or cracking
        /// moment - on inverted tees, L beams and spandrels only, where it is matched (README 18): a hollow
        /// core slab with its strands off centre has none in Eriksson (holdout "HO5 HC asym"), and the term
        /// is 0 here for every other section type, for strand patterns centred on the section and for
        /// unsymmetric-bending sections (stadium riser).</summary>
        public double LateralPsTension(double x, PyDict st)
        {
            var lat = LateralPsTerm(x, st);
            if (lat == null)
                return 0.0;
            double ymin = Geom.Ymin;
            return Py.Max(Geom.Solids.SelectMany(poly => poly).Where(v => v.Item2 <= ymin + 1e-9).Select(v => lat(v.Item1)));
        }

        readonly Dictionary<string, Unsym> _latCache = new Dictionary<string, Unsym>();

        /// <summary>lateral_ps_tension's stress as a function of the fibre's horizontal position, P (xc - xp)
        /// (xv - xc) / Iyy; None where there is none (see lateral_ps_tension).</summary>
        internal Func<double, double>? LateralPsTerm(double x, PyDict st)
        {
            double P = st.D("P");
            if (P <= 0 || !(Dt.Shape is LedgerShape || Dt.Shape is SpandrelShape))
                return null;
            var nc = SectionAt(x).Item1;
            if (nc.U != null)
                return null;
            var key = BondedKey(x);
            string ck = string.Join(",", key) + "|" + Py.Repr(Py.Round(x, 9));
            if (!_latCache.TryGetValue(ck, out var u))
            {
                u = NcSection(key, x).PropsUnsymmetric().U!;
                _latCache[ck] = u;
            }
            double dx = StrandForceXcg(x, SolverB.Dl(st["fse_i"]), SolverB.Dl(st["lt"])) - u.Xc;
            if (Math.Abs(dx) < 1e-9 || u.Iyy <= 0)
                return null;
            return xv => -P * dx * (xv - u.Xc) / u.Iyy;
        }

        /// <summary>Total moment at which the first vertex of an unsymmetric (laterally unrestrained, untopped)
        /// section reaches fr under biaxial bending with the prestress (its service stresses' rule); +inf
        /// if no vertex gains tension with the moment.</summary>
        internal double BiaxialMcr(double x, PyDict st, double fr)
        {
            var u = SectionAt(x).Item1.U!;
            double P = st.D("P");
            double xcg = P != 0 ? StrandXcg(x, SolverB.Dl(st["lt"])) : u.Xc;
            double ycg = P != 0 ? st.D("ycg") : u.Yc;
            var s0 = u.Sigma(P, xcg, ycg, 0.0);
            var s1 = u.Sigma(P, xcg, ycg, 1.0);
            double best = double.PositiveInfinity;
            bool any = false;
            int n = Math.Min(s0.Count, s1.Count);
            for (int i = 0; i < n; i++)
            {
                double a = s0[i], b = s1[i];
                if (b - a > 1e-15)
                {
                    double v = (fr - a) / (b - a);
                    if (!any || v < best) { best = v; any = true; }
                }
            }
            return any ? best : double.PositiveInfinity;
        }

        /// <summary>Contact width between the precast and the topping (bv for horizontal shear).</summary>
        public double InterfaceWidth()
        {
            if (!HasTopping)
                return 0.0;
            double dy = 1e-3;
            double wPre = Geom.Band(H - dy, H).Item1 / dy;
            double wTop = Py.Sum(TopPolys.Select(p => Shapes.Band(p, H, H + dy).Item1)) / dy;
            return wTop > 0 ? PMin(wPre, wTop) : wPre;
        }

        public (Props, Props) SectionAt(double x) => Transformed(BondedKey(x), x);

        // ------------------------------------------------------------ loads

        public Loading CaseLoading(string case_)
        {
            var dt = Dt;
            var ld = new Loading();
            if (case_ == "SW")
            {
                ld.AddUniform(0.0, L, WSw);
                return ld;
            }
            if (case_ == "Dt")
            {
                ld.AddUniform(0.0, L, WTop);
                return ld;
            }
            if (case_ == "Lspan" || case_ == "Lovh")
            {
                double xa = dt.BearingStart, xb = L - dt.BearingEnd;
                return CaseLoading("L").Clip(xa, xb, inside: case_ == "Lspan");
            }
            int drop = case_ == "Lneg" ? 1 : (case_ == "Lpos" ? -1 : 0);   // torsion patterns: side whose live load is removed
            string key = CaseKey(case_);
            foreach (var ll in dt.LineLoads)
            {
                if (drop == 0)
                {
                    ld.AddUniform(ll.Start, ll.End, DGet(ll.WStart, key), DGet(WEndOrStart(ll), key));
                    continue;
                }
                foreach (var (a, b, w0, w1, _, _) in LineParts(ll, key, drop))
                    ld.AddUniform(a, b, w0, w1);
            }
            foreach (var pl in dt.PointLoads)
            {
                if (drop != 0 && EccSign(pl.Ecc) == drop)
                    continue;
                ld.AddPoint(pl.X, DGet(pl.P, key));
            }
            foreach (var pm in dt.PointMoments)
                ld.AddMoment(pm.X, DGet(pm.M, key));
            return ld;
        }

        static string CaseKey(string case_)
        {
            switch (case_)
            {
                case "Dnc": return "Dnc";
                case "Dc": return "D";
                case "Lneg": return "L";
                case "Lpos": return "L";
                default: return case_;
            }
        }

        /// <summary>Distributed / concentrated torques (lb-in/in, lb-in) from eccentric loads of a case.</summary>
        public Loading CaseTorque(string case_)
        {
            var dt = Dt;
            var ld = new Loading();
            if (case_ == "SW" || case_ == "Dt")
                return ld;
            if (case_ == "Lspan" || case_ == "Lovh")
            {
                double xa = dt.BearingStart, xb = L - dt.BearingEnd;
                return CaseTorque("L").Clip(xa, xb, inside: case_ == "Lspan");
            }
            int drop = case_ == "Lneg" ? 1 : (case_ == "Lpos" ? -1 : 0);
            string key = CaseKey(case_);
            foreach (var ll in dt.LineLoads)
            {
                double e0 = ll.EccStart;
                double e1 = ll.EccEnd == null ? ll.EccStart : ll.EccEnd.Value;
                var parts = drop != 0 ? LineParts(ll, key, drop)
                    : new List<(double, double, double, double, double, double)> { (ll.Start, ll.End, DGet(ll.WStart, key), DGet(WEndOrStart(ll), key), e0, e1) };
                foreach (var (a, b, w0, w1, pe0, pe1) in parts)
                    ld.AddUniform(a, b, w0 * pe0, w1 * pe1);
            }
            foreach (var pl in dt.PointLoads)
            {
                if (drop != 0 && EccSign(pl.Ecc) == drop)
                    continue;
                ld.AddPoint(pl.X, DGet(pl.P, key) * pl.Ecc);
            }
            return ld;
        }

        /// <summary>(fyt, fyl) for shear and torsion design (README item 43): fyt of the transverse steel (stirrups,
        /// closed ties, horizontal-shear ties: dt.mild) and fyl of the longitudinal torsion steel (the bars' grade,
        /// dt.rebar_steel). With criteria.shear_fy_limit = "aci" (default) each is at most 60000 psi, ACI 318-14
        /// Table 20.2.2.4(a) for shear and torsion (the 80000 psi of welded deformed wire stirrups in shear is not
        /// taken: conservative); "eriksson" = Eriksson Beam uses the grades as entered (.ebf imports).</summary>
        public (double fyt, double fyl) ShearSteelFy()
        {
            double fyt = Dt.Mild.Fy, fyl = Dt.RebarSteel.Fy;
            if (C.ShearFyLimit != "eriksson")
            {
                fyt = Math.Min(fyt, 60000.0);
                fyl = Math.Min(fyl, 60000.0);
            }
            return (fyt, fyl);
        }

        /// <summary>Zia-Hsu sum(x^2 y) and the tie core of the shear (web) rectangles, inside the tie cover.
        ///
        /// A ledger beam (inverted tee, L beam) or spandrel - a stem on a wider bottom flange - is divided into
        /// rectangles the two ways and the larger sum taken (PCI / Zia-Hsu: the component rectangles that
        /// maximise sum(x^2 y); Eriksson's "Calculated" XXY, README item 32): the full-height stem plus each
        /// ledge's protrusion by its thickness, or the bottom flange over the full width plus the stem above.</summary>
        public (double, List<(double, double)>) TorsionSection()
        {
            double c = C.TorsionCover;
            double xxy = 0.0;
            var cores = new List<(double, double)>();

            double Rect(double b, double h) => b > 1e-9 && h > 1e-9 ? Math.Pow(PMin(b, h), 2) * PMax(b, h) : 0.0;

            foreach (var p in Geom.Shear)
            {
                double w = Py.Max(p.Select(q => q.Item1)) - Py.Min(p.Select(q => q.Item1));
                double h = Py.Max(p.Select(q => q.Item2)) - Py.Min(p.Select(q => q.Item2));
                double x = PMin(w, h) - 2 * c, y = PMax(w, h) - 2 * c;
                if (x > 0 && y > 0)
                    cores.Add((x, y));
                // sum(x^2 y) of the gross rectangles (as Eriksson's "Calculated" XXY)
                xxy += Rect(w, h);
            }
            var shape = Dt.Shape;
            string kind = shape == null ? "" : shape.GetType().Name;
            double W, Hs, bw;
            List<(double a, double t)> ledges;
            if (kind == "LedgerShape" && shape is LedgerShape shp)
            {
                // ledges: (protrusion beyond the stem face, thickness), each side that has one
                var (s0, s1) = shp.StemX();
                W = shp.FlangeWidth; Hs = shp.Height; bw = shp.StemWidth;
                var sides = new List<(double a, double t)> { (s0, shp.FlangeLeftThickness), (W - s1, shp.FlangeRightThickness) };
                var own = C.TorsionXxyLedges;
                if (own != null && own.Count > 0)
                {
                    // Eriksson's ledges on the file's flange (.ebf imports, README 31): signed, a stem standing out
                    // beyond the flange leaves a ledge of negative width on that side, still a ledge with a thickness
                    sides = own.Select(p => (p.Item1, p.Item2)).ToList();
                    W = bw + Py.Sum(sides.Select(at => at.a));
                }
                ledges = sides.Where(at => Math.Abs(at.a) > 1e-9 && at.t > 1e-9).ToList();
                // a protrusion without thickness is no ledge: not in the bottom flange of split (2) either
                W -= Py.Sum(sides.Where(at => at.a > 1e-9 && at.t <= 1e-9).Select(at => at.a));
            }
            else if (kind == "SpandrelShape" && shape is SpandrelShape sps)
            {
                W = sps.StemThickness + sps.FlangeWidth; Hs = sps.Height; bw = sps.StemThickness;
                ledges = sps.FlangeWidth > 1e-9
                    ? new List<(double a, double t)> { (sps.FlangeWidth, sps.FlangeThickness) }
                    : new List<(double a, double t)>();
            }
            else
                return (xxy, cores);
            if (ledges.Count > 0)
            {
                // (1) the full-height stem (above) and each ledge's protrusion; a negative one (torsion_xxy_ledges)
                // by Eriksson's min(a, t)^2 max(a, t) = a^2 t
                double split_stem = xxy + Py.Sum(ledges.Select(at => at.a > 0 ? Rect(at.a, at.t) : at.a * at.a * at.t));
                // (2) the bottom flange over the full width up to the (thinner) ledge's top and the stem above it;
                // with unequal ledges the rest of the taller one is a rectangle of its own - left out by Eriksson
                double t0 = Py.Min(ledges.Select(at => at.t));
                double split_flange = Rect(W, t0) + Rect(bw, Hs - t0);
                if (C.TorsionXxySplit != "eriksson")
                    split_flange += Py.Sum(ledges.Select(at => Rect(at.a, at.t - t0)));
                xxy = PMax(split_stem, split_flange);
            }
            return (xxy, cores);
        }

        public double ComboFactor(LoadCombination combo, string case_)
        {
            var f = combo.Factors;
            if (Array.IndexOf(Solver.DEAD_CASES, case_) >= 0)
                return DGet(f, "D");
            return DGet(f, case_);
        }

        // ------------------------------------------------------------ strands along the member

        /// <summary>self._lt_peak: set only inside prestress_state's transfer-length passes with criteria.lt_iteration =
        /// "eriksson".</summary>
        internal bool _ltPeak = false;

        /// <summary>Multiplier on the transfer length from a member end where the strand is bonded: the strand
        /// development multiplier with criteria.strand_dev_scope = "lt_ld" (Eriksson Beam, README item 41), else 1.</summary>
        internal double LtBondedMultiplier() => C.StrandDevScope == "lt_ld" ? C.StrandDevMultiplier : 1.0;

        /// <summary>Fraction of the strand's effective prestress at x: transfer length lt from a bonded end (x the strand
        /// development multiplier with strand_dev_scope = "lt_ld"), lt x debond_dev_multiplier from a debonded
        /// one.</summary>
        public double BondFraction(Strand s, double x, double lt)
        {
            if (_ltPeak && (s.DebondStart > 0 || s.DebondEnd > 0))
            {
                // Eriksson's transfer-length passes (README item 34): a debonded strand present at x counts at its
                // peak fraction, the one at the centre of its bonded length (its midspan fraction when its
                // debonding is equal at both ends)
                if (!Present(s, x))
                    return 0.0;
                double tp = lt * C.DebondDevMultiplier;
                double dp = 0.5 * (L - s.DebondStart - s.DebondEnd);
                return tp <= 0 || dp >= tp ? 1.0 : dp / tp;
            }
            double out_ = 1.0;
            double bonded = LtBondedMultiplier();
            for (int k = 0; k < 2; k++)
            {
                double start = k == 0 ? x : L - x;
                double deb = k == 0 ? s.DebondStart : s.DebondEnd;
                double t = lt * (deb > 0 ? C.DebondDevMultiplier : bonded);
                double d = start - deb;
                if (d <= 0)
                    return 0.0;
                out_ = PMin(out_, d < t ? d / t : 1.0);
            }
            return out_;
        }

        public bool Present(Strand s, double x) => x > s.DebondStart - 1e-9 && (L - x) > s.DebondEnd - 1e-9;

        /// <summary>A per-strand list from a scalar or a list.</summary>
        internal IList<double> Each(IList<double> v) => v;
        internal IList<double> Each(double v) => Enumerable.Repeat(v, Dt.Strands.Count).ToList();

        /// <summary>Total prestress force and its centroid height at x; fs and lt per strand.</summary>
        public (double P, double Ycg) StrandForce(double x, IList<double> fs, IList<double> lt)
        {
            double P = 0.0, Py_ = 0.0;
            int n = Math.Min(Dt.Strands.Count, Math.Min(fs.Count, lt.Count));   // zip
            for (int i = 0; i < n; i++)
            {
                var s = Dt.Strands[i];
                double f_s = fs[i], l_s = lt[i];
                double f = BondFraction(s, x, l_s);
                if (f > 0)
                {
                    P += s.Area * f_s * f;
                    Py_ += s.Area * f_s * f * s.YAt(x);
                }
            }
            return (P, P != 0 ? Py_ / P : 0.0);
        }
        public (double P, double Ycg) StrandForce(double x, double fs, double lt) => StrandForce(x, Each(fs), Each(lt));

        /// <summary>Vertical component of the prestress of draped strands at x (lb), positive when it acts
        /// upward (strands rising toward the ends: it opposes the shear from gravity load). xr: the station's
        /// own fraction x/L, for criteria.drape_slope_tie = "fraction" (Eriksson's segment choice, README 35).</summary>
        public double VerticalPrestress(double x, IList<double> fs, IList<double> lt, int side = +1, double? xr = null)
        {
            double Vp = 0.0;
            if (!Draped)
                return 0.0;
            bool byFraction = xr != null && C.DrapeSlopeTie == "fraction";
            int n = Math.Min(Dt.Strands.Count, Math.Min(fs.Count, lt.Count));
            for (int i = 0; i < n; i++)
            {
                var s = Dt.Strands[i];
                double f = BondFraction(s, x, lt[i]);
                if (f > 0 && s.Profile != null && s.Profile.Count > 0)
                {
                    // force along the strand pulls toward both ends; the net upward push on the concrete
                    // left of x is -P dy/dx
                    double slope = byFraction ? s.SlopeAtFraction(xr!.Value, L) : s.SlopeAt(x, side);
                    Vp += -s.Area * fs[i] * f * slope;
                }
            }
            return Vp;
        }

        public (double A, double Ycg) BondedAreaCentroid(double x, IList<double> lt)
        {
            double A = 0.0, Ay = 0.0;
            int n = Math.Min(Dt.Strands.Count, lt.Count);
            for (int i = 0; i < n; i++)
            {
                var s = Dt.Strands[i];
                double f = BondFraction(s, x, lt[i]);
                if (f > 0)
                {
                    A += s.Area * f;
                    Ay += s.Area * f * s.YAt(x);
                }
            }
            return (A, A != 0 ? Ay / A : 0.0);
        }

        public (double A, double Ycg) PresentCentroid(double x)
        {
            double A = 0.0, Ay = 0.0;
            foreach (var s in Dt.Strands)
            {
                if (Present(s, x) && PMin(x - s.DebondStart, L - x - s.DebondEnd) > 0)
                {
                    A += s.Area;
                    Ay += s.Area * s.YAt(x);
                }
            }
            return (A, A != 0 ? Ay / A : 0.0);
        }

        // ------------------------------------------------------------ mild reinforcement (rebar, mesh)

        public MildSteel BarSteel(MildBar b) => b.Kind == "mesh" ? Dt.MeshSteel : Dt.RebarSteel;

        public List<int> BarsAt(double x)
        {
            var out_ = new List<int>();
            for (int i = 0; i < Dt.Bars.Count; i++)
            {
                var b = Dt.Bars[i];
                if (b.Start - 1e-9 <= x && x <= b.End + 1e-9)
                    out_.Add(i);
            }
            return out_;
        }

        /// <summary>Development length (in): ACI 25.4.2.3 with (cb + Ktr)/db = 2.5, psi_t = 1.3 for bars with
        /// more than 12 in of concrete cast below them, psi_s = 0.8 for No. 6 and smaller -- as Eriksson;
        /// hooked (25.4.3) and headed (25.4.4) ends develop over ldh / ldt.</summary>
        /// <summary>lambda on a tension stress limit: the concrete's lambda (criteria.lambda_rules "conservative");
        /// Eriksson ("eriksson"): none on the in-place / construction limits, the initial concrete's at release
        /// and handling (README item 23).</summary>
        public double LamLimit(bool initial = false)
        {
            var con = Dt.Concrete;
            if (C.LambdaRules == "eriksson")
                return initial ? con.LamInitial() : 1.0;
            return con.LightweightLambda;
        }

        /// <summary>lambda in a bar's development length: 0.75 for lightweight concrete, 1.0 for normalweight
        /// (ACI 318-14 Tables 25.4.2.4 / 25.4.3.2; Eriksson the same: 0.75 for sand-lightweight too). At release
        /// (initial) the concrete at release decides (Concrete.lambda_initial).</summary>
        public double DevLambda(bool initial = false)
        {
            var con = Dt.Concrete;
            double lam = initial ? con.LamInitial() : con.LightweightLambda;
            return lam >= 1.0 - 1e-12 ? 1.0 : 0.75;
        }

        /// <summary>Development length (in): ACI 25.4.2.3 with (cb + Ktr)/db = 2.5, psi_t = 1.3 for bars with
        /// more than 12 in of concrete cast below them, psi_s = 0.8 for No. 6 and smaller -- as Eriksson;
        /// hooked (25.4.3) and headed (25.4.4) ends develop over ldh / ldt (a mechanical end needs no length:
        /// bar_developed). A bar in the composite topping is developed in the topping's concrete: its f'c (and
        /// lambda), psi_t from the topping concrete cast below it (README 30). at: the bar end (b.start or b.end,
        /// in) the length is measured from - with criteria.bar_cover = "section" its cb comes from the bars
        /// present there (_bar_cover; None: the start).</summary>
        public double BarLd(MildBar b, double fc, string anchor = "straight", bool initial = false, double? at = null)
        {
            bool top = InTopping(b.Y);
            double lam;
            (fc, lam) = DevConcrete(b, fc, initial);
            double fy = BarSteel(b).Fy;
            double sq = PMin(Math.Sqrt(fc), 100.0);          // ACI 25.4.1.4
            double db = b.Diameter;
            if (anchor == "hook")
                return PMax(PMax(fy / (50.0 * lam * sq) * db, 8 * db), 6.0);
            if (anchor == "headed")
                return PMax(PMax(0.016 * fy / sq * db, 8 * db), 6.0);
            double psi_t;
            if (top)
                psi_t = Shapes.DepthBelow(TopPolys, new List<List<(double, double)>>(), b.X, b.Y) > 12.0 ? 1.3 : 1.0;
            else
                psi_t = b.Y - Geom.Ymin > 12.0 ? 1.3 : 1.0;
            double psi_s = db <= 0.75 + 1e-6 ? 0.8 : 1.0;
            double K = 2.5;
            var cover = BarCoverOf(b, at);
            if (cover != null)
            {
                // criteria.bar_cover = "section" (Eriksson, README 20): this bar's own cb (distance to the nearest
                // precast surface, at most half the clear spacing to its neighbours at this bar end), psi_t = 1.3
                // only with more than 12 in of concrete directly below it, and the shorter of ACI 25.4.2.3
                // ((cb + Ktr)/db up to 2.5) and ACI Table 25.4.2.2 (K 1.5 where the clear spacing is at least 2 db
                // and the clear cover at least db, else 1.0)
                var (cb, below, kTable) = cover.Value;
                psi_t = below > 12.0 ? 1.3 : 1.0;
                K = PMin(2.5, PMax(kTable, cb / db));
            }
            double ld = 0.075 * fy * psi_t * psi_s / (lam * sq * K) * db * C.MildDevMultiplier;
            // mesh wires with known cross-wire spacing s develop over two cross wires: ld = max(ACI, 2 s, 8 in)
            // (Eriksson, matched on stem mesh with s = 4, 5, 6, 8 in: 8, 10, 12, 16 in; ACI 25.4.6.2 minimum
            // 8 in for deformed WWR); otherwise the bar minimum of 12 in (25.4.2.1)
            if (b.Kind == "mesh" && b.CrossSpacing > 0)
                return PMax(PMax(ld, 2.0 * b.CrossSpacing), 8.0);
            return PMax(ld, 12.0);
        }

        readonly Dictionary<(double, double, double, string, double, double, double), (double, double, double)?> _barCoverCache =
            new Dictionary<(double, double, double, string, double, double, double), (double, double, double)?>();

        /// <summary>self._neighbour_bars: the member's bars, those in the topping too, for a precast_solver's bar cover
        /// (getattr default None).</summary>
        internal List<MildBar>? NeighbourBars;

        /// <summary>(cb, concrete height below the bar, K of ACI Table 25.4.2.2) of a bar inside the concrete for its
        /// development from the bar end at `at` (in; None: its start), when criteria.bar_cover = "section"; None
        /// otherwise (or for a bar outside the concrete). Eriksson (README item 20): cb is the distance from the
        /// bar centre to the nearest concrete surface or half the clear distance to the nearest other bar or mesh
        /// wire present at that bar end (o.start &lt;= at &lt;= o.end, a bar ending or starting just there included),
        /// whichever is less (strands do not count) - a bar's two ends can differ; the table's K-equivalent is 1.5
        /// where that clear spacing is at least 2 db and the clear cover at least db, else 1.0. A bar in the
        /// composite topping: its surface distance and the concrete below it within the topping (and haunch)
        /// alone - its interface with the precast is a surface (Eriksson: probes "PR DT bars topping6 y33 / y37",
        /// README 30). A mesh wire is developed on its cover alone (no neighbour; it still counts as a neighbour of
        /// the bars; README 39).</summary>
        internal (double Cb, double Below, double KTable)? BarCoverOf(MildBar b, double? at = null)
        {
            if (C.BarCover != "section")
                return null;
            double at_ = at ?? b.Start;
            var key = (b.X, b.Y, b.Diameter, b.Kind, b.Start, b.End, at_);
            if (!_barCoverCache.TryGetValue(key, out var v))
            {
                var g = Geom;
                List<List<(double, double)>>? polys, voids;
                if (InTopping(b.Y) && Shapes.InConcrete(TopPolys, new List<List<(double, double)>>(), b.X, b.Y))
                {
                    polys = TopPolys; voids = new List<List<(double, double)>>();
                }
                else if (Shapes.InConcrete(g.Solids, g.Voids, b.X, b.Y))
                {
                    polys = g.Solids; voids = g.Voids;
                }
                else
                {
                    polys = null; voids = null;
                }
                if (polys != null)
                {
                    double surface = Shapes.SurfaceDistance(polys, voids!, b.X, b.Y);
                    double clear = double.PositiveInfinity;
                    // the neighbours: the member's bars, those in the topping too even before it is cast
                    // (precast_solver's _neighbour_bars; README 20); none for a mesh wire (README 39)
                    var others = b.Kind != "mesh"
                        ? (NeighbourBars != null && NeighbourBars.Count > 0 ? NeighbourBars : Dt.Bars)
                        : new List<MildBar>();
                    foreach (var o in others)
                    {
                        double dist = Py.Hypot(o.X - b.X, o.Y - b.Y);
                        if (dist > 1e-6 && o.Start - 1e-6 <= at_ && at_ <= o.End + 1e-6)
                            clear = PMin(clear, dist - b.Diameter / 2 - o.Diameter / 2);
                    }
                    double db = b.Diameter;
                    double kTable = clear >= 2 * db - 1e-9 && surface - db / 2 >= db - 1e-9 ? 1.5 : 1.0;
                    v = (PMin(surface, clear / 2), Shapes.DepthBelow(polys, voids!, b.X, b.Y), kTable);
                }
                else
                    v = null;
                _barCoverCache[key] = v;
            }
            return v;
        }

        /// <summary>(f'c, lambda) a bar develops in: the given f'c with dev_lambda, or - a bar in the composite topping
        /// (README 30) - the topping concrete's f'c and lambda (0.75 for any lightweight topping).</summary>
        internal (double Fc, double Lam) DevConcrete(MildBar b, double fc, bool initial = false)
        {
            if (InTopping(b.Y))
            {
                var tc = Dt.Topping.Concrete;
                return (tc.Fc, tc.LightweightLambda >= 1.0 - 1e-12 ? 1.0 : 0.75);
            }
            return (fc, DevLambda(initial));
        }

        /// <summary>Compression development length (in) of a deformed bar or wire, ACI 318-14 25.4.9.2:
        /// max(0.02 fy / (lam sqrt(f'c)), 0.0003 fy) db x mild_dev_multiplier, at least 8 in (25.4.9.1), with
        /// psi_r = 1.0 and lam = 0.75 for any lightweight concrete (as 25.4.2.4). Eriksson's AsCompression of
        /// partly developed top bars is exactly this (README item 37). A bar in the composite topping develops
        /// in the topping's concrete, the multiplier included (holdout "HO LB SLW mult1.3 bars": 0.37 % high in
        /// phiMn without it; README 30).</summary>
        public double BarLdc(MildBar b, double fc)
        {
            double lam;
            (fc, lam) = DevConcrete(b, fc);
            double fy = BarSteel(b).Fy;
            double sq = PMin(Math.Sqrt(fc), 100.0);          // ACI 25.4.1.4
            double ld = PMax(0.02 * fy / (lam * sq), 0.0003 * fy) * b.Diameter * C.MildDevMultiplier;
            return PMax(ld, 8.0);
        }

        /// <summary>Fraction of the bar's yield force that can develop at x (linear over ld from each bar end, each
        /// end's ld with that end's neighbours).
        /// compression: the bar lies in the flexural compression zone - with criteria.bar_dev_compression
        /// "aci" / "eriksson" it develops over ldc (ACI 25.4.9; hooks and heads do not help, 25.4.1.2), except
        /// that "eriksson" counts a bar with a hooked start fully developed from max(0.8 x 0.02 fy/(lam sqrt(f'c))
        /// db x mild_dev_multiplier, 8 db, 6 in) past that start (Eriksson Beam; its end hook is not counted;
        /// README item 37). "tension" (default): the tension development length, as a bar in tension.
        /// A mechanically anchored end ("mechanical": a device developing fy, ACI 25.4.5.1) develops the bar
        /// fully from the bar end, in tension and compression, at release and in service (Eriksson's
        /// MechanicallyAnchored the same; README item 37).</summary>
        public double BarDeveloped(MildBar b, double x, double fc, bool initial = false, bool compression = false)
        {
            string mode = compression ? C.BarDevCompression : "tension";
            double out_ = 1.0;
            for (int k = 0; k < 2; k++)
            {
                double d = k == 0 ? x - b.Start : b.End - x;
                string anchor = k == 0 ? b.StartAnchor : b.EndAnchor;
                bool start = k == 0;
                if (d < -1e-9)
                    return 0.0;
                if (anchor == "mechanical")
                    continue;
                if (mode == "tension")
                {
                    // each end's ld with that end's neighbours (README 20)
                    out_ = PMin(out_, d / BarLd(b, fc, anchor, initial, start ? b.Start : b.End));
                }
                else if (!(mode == "eriksson" && start && anchor == "hook"
                           && d >= HookFullCompression(b, fc) - 1e-9))
                    out_ = PMin(out_, d / BarLdc(b, fc));
            }
            return PMax(0.0, PMin(1.0, out_));
        }

        /// <summary>Eriksson Beam: the length past a hooked bar start from which the bar counts fully developed in
        /// compression - max(0.8 x 0.02 fy/(lam sqrt(f'c)) db x mild_dev_multiplier, 8 db, 6 in): ACI 318-14
        /// 25.4.3.1's ldh with a 0.8 factor (Table 25.4.3.2's psi_r) and its minimums (8 db governs only where
        /// fy &lt; 500 lam sqrt(f'c), not probed; probed: #3 / #5 / #8, f'c 3000 / 6000, sand-lightweight,
        /// multiplier 1.5; README item 37). A bar in the composite topping: the topping's concrete (README 30;
        /// not probed with a hook).</summary>
        double HookFullCompression(MildBar b, double fc)
        {
            double lam;
            (fc, lam) = DevConcrete(b, fc);
            double fy = BarSteel(b).Fy;
            double sq = PMin(Math.Sqrt(fc), 100.0);
            return PMax(PMax(0.8 * 0.02 * fy / (lam * sq) * b.Diameter * C.MildDevMultiplier, 8.0 * b.Diameter), 6.0);
        }

        List<(double Lo, double Hi, bool HiOpen, double Rate)>? _stSpans;

        /// <summary>(lo, hi, hi_open, Av/s) of every stirrup zone with criteria.stirrup_credit = "eriksson" (Eriksson
        /// Beam; README item 27), lo and hi as fractions of the member length: a symmetric zone's mirror is a zone
        /// of its own; each reaches 12 in past both ends of its length; where the clear gap to a neighbouring zone
        /// is under 24 in both stop at its middle; zones that touch or overlap keep their full 12 in.
        /// Points exactly on a reach or gap-middle boundary: Eriksson compares the point's fraction x/L with the
        /// zone ends and the 12 in reach taken as fractions (lo = a/L - 12/L, hi = b/L + 12/L, both inclusive; the
        /// gap test a2/L - b/L &lt; 24/L). At a gap middle the earlier zone stops before (b + a2)/2 / L and the later
        /// one starts at (b/L + a2/L)/2 - two float forms of the middle, so the middle point goes to the later zone
        /// or, when the second form rounds up, to neither (Eriksson's Av provided is 0 there). Found on the r3
        /// holdout probe "T-Inverted T H12 60ft stirrup boundary float" (boundaries on points whose fraction does
        /// not round-trip), predicted exactly on "H13 50ft stirrup boundary float" (13 of 13 boundary points; the
        /// earlier form in feet missed 5), and every boundary point of P1, P5, H1 and H2 (README item 27).</summary>
        internal List<(double Lo, double Hi, bool HiOpen, double Rate)> EriksonStirrupSpans()
        {
            if (_stSpans == null)
            {
                double L_ = L;
                var inst = new List<(double, double, double)>();
                foreach (var z in Dt.StirrupZones)
                {
                    if (z.Spacing <= 0)
                        continue;
                    inst.Add((z.Start, z.Start + z.Length, z.Av / z.Spacing));
                    if (z.Symmetric)
                        inst.Add((L_ - z.Start - z.Length, L_ - z.Start, z.Av / z.Spacing));
                }
                bool Gap(double b_, double a2_) => a2_ / L_ > b_ / L_ && a2_ / L_ - b_ / L_ < 24.0 / L_;
                var spans = new List<(double, double, bool, double)>();
                for (int i = 0; i < inst.Count; i++)
                {
                    var (a, b, rate) = inst[i];
                    double lo = a / L_ - 12.0 / L_, hi = b / L_ + 12.0 / L_;
                    bool hiOpen = false;
                    for (int j = 0; j < inst.Count; j++)
                    {
                        if (j == i)
                            continue;
                        var (a2, b2, _) = inst[j];
                        if (Gap(b, a2) && (b + a2) / 2 / L_ <= hi)
                        {
                            hi = (b + a2) / 2 / L_;
                            hiOpen = true;
                        }
                        if (Gap(b2, a))
                            lo = PMax(lo, (b2 / L_ + a / L_) / 2);
                    }
                    spans.Add((lo, hi, hiOpen, rate));
                }
                _stSpans = spans;
            }
            return _stSpans;
        }

        /// <summary>Provided stirrup area per unit length at x (in2/in); xr = x / L as the station's own fraction.</summary>
        public double AvPerIn(double x, double? xr = null)
        {
            double av = Dt.StirrupAvPerIn;
            if (C.StirrupCredit == "eriksson")
            {
                double xf = xr == null ? x / L : xr.Value;
                foreach (var (lo, hi, hiOpen, rate) in EriksonStirrupSpans())
                {
                    if (xf >= lo && (hiOpen ? xf < hi : xf <= hi))
                        av += rate;
                }
                return av;
            }
            foreach (var z in Dt.StirrupZones)
            {
                if (z.Spacing <= 0)
                    continue;
                var spans = new List<(double, double)> { (z.Start - z.Spacing, z.Start + z.Length + z.Spacing) };
                if (z.Symmetric)
                    spans.Add((L - spans[0].Item2, L - spans[0].Item1));
                if (spans.Any(ab => ab.Item1 - 1e-9 <= x && x <= ab.Item2 + 1e-9))
                    av += z.Av / z.Spacing;
            }
            return av;
        }

        // ------------------------------------------------------------ small Python-semantics helpers

        /// <summary>Python min(a, b): b only if b &lt; a (first wins on ties / NaN).</summary>
        internal static double PMin(double a, double b) => b < a ? b : a;
        /// <summary>Python max(a, b): b only if b &gt; a.</summary>
        internal static double PMax(double a, double b) => b > a ? b : a;

        /// <summary>d.get(k, fallback) on a load / factor dict (None or missing = fallback).</summary>
        internal static double DGet(object? d, string k, double fallback = 0.0)
        {
            switch (d)
            {
                case null: return fallback;
                case PyDict p: return p.Has(k) ? Py.ToDouble(p[k]) : fallback;
                case IDictionary<string, double> m: return m.TryGetValue(k, out var v) ? v : fallback;
                case IReadOnlyDictionary<string, double> r: return r.TryGetValue(k, out var v2) ? v2 : fallback;
                case IDictionary<string, object?> o: return o.TryGetValue(k, out var v3) ? Py.ToDouble(v3) : fallback;
                default: throw new PyTypeError("not a dict: " + Py.PyTypeName(d));
            }
        }

        /// <summary>(ll.w_end or ll.w_start): an empty or missing end dict falls back to the start dict.</summary>
        static object? WEndOrStart(LineLoad ll) => Py.Truthy(ll.WEnd) ? (object?)ll.WEnd : ll.WStart;
    }
}
