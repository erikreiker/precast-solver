// Port of dt_solver/solver.py (part 1, SOLVER-A): module functions strand_stress / beta1 and the result
// containers Point and StageResult. See csharp/PORTING.md.
using System;
using System.Collections.Generic;

namespace PrecastSolver
{
    /// <summary>solver.py module functions (strand_stress, beta1, ...). SOLVER-B adds Checks, DeflDetail, ... in
    /// another partial file.</summary>
    public static partial class Solver
    {
        public static readonly string[] DEAD_CASES = { "SW", "Dt", "Dnc", "Dc" };
        public static readonly string[] LIVE_CASES = { "L", "Lr", "S", "R", "W", "Ws", "E" };
        /// <summary>the floor live load L and its patterns</summary>
        public static readonly string[] L_CASES = { "L", "Lspan", "Lovh", "Lneg", "Lpos" };
        /// <summary>Eriksson Beam's least cracked I (CompositeCracked / NonCompositeCracked Izz): this share of the uncracked
        /// transformed I (criteria.cracked_prestress = "eriksson"; README item 17)</summary>
        public const double ERIKSSON_ICR_FLOOR = 0.05;

        // ---------------------------------------------------------------- strand stress-strain (PCI)

        /// <summary>Strand stress (psi) at strain eps.
        /// "pci": PCI Design Handbook power formula for 250/270 ksi strand: Eps x eps up to 0.0086 (0.0076),
        /// then 270 - 0.04/(eps - 0.007) (250 - 0.04/(eps - 0.0064)) ksi (with the Handbook's Eps = 28,500 ksi
        /// exactly its curve).
        /// "eriksson": Eriksson Beam's StrandCurve_PCI (README 19): Eps x eps up to fpy = 0.9 fpu, then
        /// fpu - 0.04/(eps - eps0) ksi with eps0 = fpy/Eps - 0.04/(fpu - fpy), i.e. the power branch shifted to
        /// meet the straight line at fpy (probed with Eps 25,000 - 30,000 ksi and fse 145 - 182 ksi: exact).
        /// It gives no stress at a net compressive strain: a strand whose prestrain the flexural compression
        /// zone overcomes (a low-pull strand near the compression face) carries no compression, where the
        /// "pci" curve gives it Eps x eps (README 19).</summary>
        public static double StrandStress(double eps, double fpu, double Eps, string curve = "pci")
        {
            if (curve == "eriksson")
            {
                if (eps <= 0.0)
                    return 0.0;
                double fpy = 0.9 * fpu;
                if (Eps * eps <= fpy)
                    return Eps * eps;
                return fpu - 40.0 / (eps - (fpy / Eps - 40.0 / (fpu - fpy)));
            }
            if (fpu >= 260000)
                return eps <= 0.0086 ? Eps * eps : (270.0 - 0.04 / (eps - 0.007)) * 1000.0;
            return eps <= 0.0076 ? Eps * eps : (250.0 - 0.04 / (eps - 0.0064)) * 1000.0;
        }

        /// <summary>Concrete compressive stress (psi, &gt; 0) at compressive strain eps &gt; 0 on the Popovics curve
        /// f = f'c n r / (n - 1 + r^n), r = eps / eps0, n = Ec / (Ec - f'c / eps0) -- Eriksson Beam's stress of
        /// the concrete displaced by reinforcement inside the compression zone (README 19).</summary>
        public static double ConcreteStress(double eps, double fc, double Ec, double eps0 = 0.003)
        {
            if (eps <= 0.0)
                return 0.0;
            double esec = fc / eps0;
            if (Ec <= esec * 1.0001)
            {
                double a = Ec * eps;
                return fc < a ? fc : a;   // min(Ec * eps, fc)
            }
            double n = Ec / (Ec - esec);
            double r = eps / eps0;
            return fc * n * r / (n - 1.0 + Math.Pow(r, n));
        }

        public static double Beta1(double fc)
        {
            double v = 0.85 - 0.05 * (fc - 4000.0) / 1000.0;
            // min(0.85, max(0.65, v)) with Python's first-wins semantics
            double m = v > 0.65 ? v : 0.65;
            return m < 0.85 ? m : 0.85;
        }
    }

    // ---------------------------------------------------------------- results containers

    public sealed class Point
    {
        public double X { get; set; }                 // from member start, in
        public double Xr { get; set; }                // x / length
        public PyDict Values { get; set; } = new PyDict();

        public Point(double x, double xr, PyDict? values = null)
        {
            X = x; Xr = xr; Values = values ?? new PyDict();
        }
    }

    /// <summary>A stage's results. Rows (points, combos' lists, strength lists, capacity) are PyDict rows with
    /// the Python keys; Combos and Strength map a combination label to its List&lt;PyDict&gt; of rows.</summary>
    public sealed class StageResult
    {
        public string Name { get; set; }
        /// <summary>Per-station rows (handling stages); empty for "inplace".</summary>
        public List<PyDict> Points { get; set; }
        /// <summary>label -> List&lt;PyDict&gt; per point (service combinations, "inplace").</summary>
        public PyDict Combos { get; set; } = new PyDict();
        public List<string> Messages { get; set; } = new List<string>();
        public PyDict Summary { get; set; } = new PyDict();

        // attributes the Python sets after construction (getattr(res, "strength", None) etc.: null = absent)
        /// <summary>"inplace" only: label -> List&lt;PyDict&gt; strength rows per point.</summary>
        public PyDict? Strength { get; set; }
        /// <summary>"inplace" only: capacity row per point.</summary>
        public List<PyDict>? Capacity { get; set; }
        /// <summary>Handling stages: {"ps_in","sw_in","net_in"}; "inplace": the in-place deflection dict.</summary>
        public PyDict? Deflection { get; set; }

        public StageResult(string name, List<PyDict> points)
        {
            Name = name; Points = points;
        }

        /// <summary>Rows of one combination in Combos (typed access).</summary>
        public List<PyDict> ComboRows(string label) => (List<PyDict>)Combos[label]!;
        /// <summary>Rows of one combination in Strength (typed access).</summary>
        public List<PyDict> StrengthRows(string label) => (List<PyDict>)Strength![label]!;
        /// <summary>res.combos.items() typed.</summary>
        public IEnumerable<KeyValuePair<string, List<PyDict>>> ComboItems()
        {
            foreach (var kv in Combos) yield return new KeyValuePair<string, List<PyDict>>(kv.Key, (List<PyDict>)kv.Value!);
        }
        /// <summary>res.strength.items() typed (empty when Strength is null).</summary>
        public IEnumerable<KeyValuePair<string, List<PyDict>>> StrengthItems()
        {
            if (Strength == null) yield break;
            foreach (var kv in Strength) yield return new KeyValuePair<string, List<PyDict>>(kv.Key, (List<PyDict>)kv.Value!);
        }
    }
}
