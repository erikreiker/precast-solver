// Port of dt_solver/solver.py: cast_solver, precast_solver, run, _flag_user_points.
// Line-by-line translation; see csharp/PORTING.md.
using System;
using System.Collections.Generic;
using System.Linq;
using PrecastSolver.Checks;
using static PrecastSolver.SolverB;

namespace PrecastSolver
{
    public partial class DoubleTeeSolver
    {
        // ------------------------------------------------------------ everything

        /// <summary>Solver for the member in its casting position when it is cast flat (e.g. a spandrel cast
        /// on its outer face): the section is turned 90 degrees, so the wall thickness is the depth and
        /// the strands' lateral positions become their heights. Used for release and stripping.</summary>
        public DoubleTeeSolver CastSolver()
        {
            if (!(Dt.Shape is SpandrelShape sp && sp.CastFlat))
                return this;
            var g = Geom;
            double x0 = g.Xmin;
            Func<List<(double, double)>, List<(double, double)>> turn =
                pts => pts.Select(p => (p.Item2, p.Item1 - x0)).ToList();
            var d = Dt.Clone();   // copy.deepcopy (DoubleTee.Clone is deep)
            d.Shape = new PolygonShape
            {
                Outline = turn(g.Solids[0]),
                Voids = g.Voids.Select(v => turn(v)).ToList(),
                Shear = g.Solids.Select(p => turn(p)).ToList(),
                Kind = sp.Kind + " (cast flat)",
            };
            foreach (var s in d.Strands)
            {
                // a drape is vertical in place, i.e. across the thickness-free direction when cast flat
                double sx = s.X, sy = s.Y;
                s.X = sy; s.Y = sx - x0; s.Profile = null;
            }
            foreach (var b in d.Bars)
            {
                double bx = b.X, by = b.Y;
                b.X = by; b.Y = bx - x0;
            }
            d.Topping = new Topping();
            d.UnsymmetricBending = false;
            var cast = new DoubleTeeSolver(d, Xr);
            if (NeighbourBars != null)
            {
                cast.NeighbourBars = NeighbourBars.Select(b => b.Clone()).ToList();
                foreach (var b in cast.NeighbourBars)
                {
                    double bx = b.X, by = b.Y;
                    b.X = by; b.Y = bx - x0;
                }
            }
            if (LtSource != null)
                cast.LtSource = LtSource;   // same strands in the same order (precast_solver)
            return cast;
        }

        DoubleTeeSolver? _precast;

        /// <summary>Solver for the stages before the composite topping exists (release, stripping, transportation,
        /// erection, construction): the member without the strands and bars that lie in the topping (README 24,
        /// 30); this solver itself when there are none. Its transfer length at each stage is the one this solver
        /// iterates for that stage with every strand (Eriksson: probe "HX IT ledges10-16 nodnc live25", two strands
        /// in the topping - release P near the ends 1.0 % high with the precast strands' own lt, exact with it).</summary>
        public DoubleTeeSolver PrecastSolver()
        {
            if (_precast == null)
            {
                var dt = Dt;
                var keep = Enumerable.Range(0, TopStrand.Count).Where(i => !TopStrand[i]).ToList();
                var bars = dt.Bars.Where(b => !InTopping(b.Y)).ToList();
                if (keep.Count == dt.Strands.Count && bars.Count == dt.Bars.Count)
                    _precast = this;
                else
                {
                    // copy.copy(dt) with its own strands, bars and warnings (Clone is deep: the same values)
                    var d = dt.Clone();
                    d.Strands = keep.Select(i => dt.Strands[i].Clone()).ToList();
                    d.Bars = bars.Select(b => b.Clone()).ToList();
                    d.Warnings = new List<string>(dt.Warnings);
                    var pre = new DoubleTeeSolver(d, Xr);
                    pre.InplaceXr = InplaceXr;
                    // a bar's neighbours in its cb (criteria.bar_cover = "section") include the bars in the topping
                    // at release too (Eriksson: probe "PR IT haunch and stem bars stacked", README 20)
                    pre.NeighbourBars = new List<MildBar>(dt.Bars);
                    if (keep.Count < dt.Strands.Count)
                        pre.LtSource = (this, keep);
                    _precast = pre;
                }
            }
            return _precast;
        }

        public PyDict Run()
        {
            var dt = Dt;
            var pre = PrecastSolver();
            var cast = pre.CastSolver();
            var output = new PyDict { ["transfer"] = cast.HandlingStage("transfer", 1.0) };
            if (dt.Stripping.Include)
                output["stripping"] = cast.HandlingStage("stripping", dt.Stripping.Multiplier);
            if (dt.Transportation.Include)
                output["transportation"] = pre.HandlingStage("transportation", dt.Transportation.Multiplier);
            if (dt.Erection.Include)
                output["erection"] = pre.HandlingStage("erection", dt.Erection.Multiplier);
            output["construction"] = pre.HandlingStage("construction", 1.0);
            output["inplace"] = Inplace();
            FlagUserPoints(output);
            if (dt.Extras != null && dt.Extras.Count > 0)
                output["extras"] = CheckModules.RunAll(this, output);
            return output;
        }

        /// <summary>row["user_point"] = True on every per-station row at a user analysis point (all stages:
        /// handling points, service combinations, strength combinations and capacities); False elsewhere.</summary>
        void FlagUserPoints(PyDict output)
        {
            var flags = Xr.Select(r => UserXr.Contains(r)).ToList();
            foreach (var v in output.Values)
            {
                if (!(v is StageResult res))
                    continue;
                var lists = new List<List<PyDict>?> { res.Points };
                foreach (var kv in res.Combos) lists.Add(kv.Value as List<PyDict>);
                if (res.Strength != null)
                    foreach (var kv in res.Strength) lists.Add(kv.Value as List<PyDict>);
                if (res.Capacity != null)
                    lists.Add(res.Capacity);
                foreach (var rows in lists)
                {
                    if (rows != null && rows.Count == flags.Count)
                        for (int i = 0; i < rows.Count; i++)
                            rows[i]["user_point"] = flags[i];
                }
            }
        }
    }
}
