using System;
using System.Collections.Generic;
using System.Linq;

namespace PrecastSolver
{
    public static partial class Solver
    {
        /// <summary>solver.near_max: max by key, not swayed by round-off. Of the items within
        /// rel x max(|peak|, 1) of the peak: the first (tie null), or the one with the largest tie(item), first of equals.</summary>
        public static T NearMax<T>(IEnumerable<T> items, Func<T, double> key, Func<T, double>? tie = null, double rel = 1e-9)
        {
            var list = items.ToList();
            double top = Py.Max(list.Select(key));
            double lim = top - rel * Math.Max(Math.Abs(top), 1.0);
            var near = list.Where(t => key(t) >= lim).ToList();
            return tie == null ? near[0] : Py.MaxBy(near, tie);
        }
    }
}
