using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using PrecastSolver;

namespace PrecastSolver.Tests
{
    /// <summary>Compares the C# API's answer with the Python's recorded one (PyJson trees).
    /// Numbers: |a - b| &lt;= Abs + Rel * max(|a|, |b|). Strings: equal, or equal once every number in them is
    /// compared numerically (allowing one unit in the last printed digit). Keys "trace" are ignored.</summary>
    public sealed class GoldenCompare
    {
        public double Rel = 1e-6, Abs = 1e-6;
        public int MaxDiffs = 60;
        public readonly List<string> Diffs = new List<string>();
        public static readonly HashSet<string> Ignored = new HashSet<string> { "trace" };

        public bool Ok => Diffs.Count == 0;

        public void Compare(object? want, object? got, string path = "$")
        {
            if (Diffs.Count >= MaxDiffs) return;
            if (want == null || got == null)
            {
                if (!(want == null && got == null)) Add(path, want, got);
                return;
            }
            if (Py.IsNumber(want) && Py.IsNumber(got))
            {
                double a = Py.ToDouble(want), b = Py.ToDouble(got);
                if (!NumEq(a, b)) Add(path, want, got);
                return;
            }
            if (want is bool wb) { if (!(got is bool gb && gb == wb)) Add(path, want, got); return; }
            if (want is string ws)
            {
                if (!(got is string gs)) { Add(path, want, got); return; }
                if (StrEq(ws, gs)) return;
                var wl2 = ws.Split('\n'); var gl2 = gs.Split('\n');
                if (wl2.Length > 1 || gl2.Length > 1)
                {
                    int i = 0;
                    while (i < wl2.Length && i < gl2.Length && StrEq(wl2[i], gl2[i])) i++;
                    Diffs.Add($"{path} line {i + 1}: python {(i < wl2.Length ? wl2[i] : "<end>")} | C# {(i < gl2.Length ? gl2[i] : "<end>")}");
                }
                else Add(path, want, got);
                return;
            }
            if (want is PyDict wd)
            {
                if (!(got is PyDict gd)) { Add(path, "dict", Py.PyTypeName(got)); return; }
                foreach (var k in wd.Keys)
                {
                    if (Ignored.Contains(k)) continue;
                    if (!gd.Has(k)) { Diffs.Add($"{path}.{k}: missing in C#"); continue; }
                    Compare(wd[k], gd[k], path + "." + k);
                }
                foreach (var k in gd.Keys)
                    if (!wd.Has(k) && !Ignored.Contains(k)) Diffs.Add($"{path}.{k}: extra in C#");
                return;
            }
            if (want is List<object?> wl)
            {
                var gl = AsList(got);
                if (gl == null) { Add(path, "list", Py.PyTypeName(got)); return; }
                if (gl.Count != wl.Count) { Diffs.Add($"{path}: length {wl.Count} vs C# {gl.Count}"); }
                for (int i = 0; i < Math.Min(wl.Count, gl.Count); i++) Compare(wl[i], gl[i], $"{path}[{i}]");
                return;
            }
            Add(path, want, got);
        }

        static List<object?>? AsList(object? o)
        {
            if (o is List<object?> l) return l;
            if (o is System.Collections.IEnumerable e && !(o is string) && !(o is PyDict))
            {
                var r = new List<object?>(); foreach (var x in e) r.Add(x); return r;
            }
            return null;
        }

        bool NumEq(double a, double b)
        {
            if (double.IsNaN(a) && double.IsNaN(b)) return true;
            if (a == b) return true;
            return Math.Abs(a - b) <= Abs + Rel * Math.Max(Math.Abs(a), Math.Abs(b));
        }

        static readonly Regex Num = new Regex(@"[-+]?\d[\d,]*(?:\.\d+)?(?:[eE][-+]?\d+)?", RegexOptions.Compiled);

        bool StrEq(string a, string b)
        {
            if (a == b) return true;
            var ta = Num.Split(a); var tb = Num.Split(b);
            // text between numbers must match; runs of spaces may differ in length (a "-0.0" vs "0.0" in a padded column)
            static string Ws(string s) => Regex.Replace(s, " +", " ");
            if (ta.Length != tb.Length || !ta.Select(Ws).SequenceEqual(tb.Select(Ws))) return false;
            var na = Num.Matches(a).Cast<Match>().Select(m => m.Value).ToList();
            var nb = Num.Matches(b).Cast<Match>().Select(m => m.Value).ToList();
            if (na.Count != nb.Count) return false;
            for (int i = 0; i < na.Count; i++)
            {
                if (na[i] == nb[i]) continue;
                if (!double.TryParse(na[i].Replace(",", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out var x) ||
                    !double.TryParse(nb[i].Replace(",", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out var y)) return false;
                int dec = na[i].Contains('.') && !na[i].Contains('e') && !na[i].Contains('E') ? na[i].Length - na[i].IndexOf('.') - 1 : 0;
                double ulp = Math.Pow(10, -dec);
                if (Math.Abs(x - y) > ulp * 1.0001 + Rel * Math.Abs(x)) return false;
            }
            return true;
        }

        void Add(string path, object? want, object? got)
        {
            static string S(object? o) { var s = o is string str ? str : PyJson.Dumps(o); return s.Length > 160 ? s.Substring(0, 160) + "..." : s; }
            Diffs.Add($"{path}: python {S(want)} | C# {S(got)}");
        }
    }
}
