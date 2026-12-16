// Python-compatible helpers for the line-by-line port of dt_solver. See csharp/PORTING.md.
// Owned by the coordinator: do not edit from a porting agent (add a private helper in your own file).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text;

namespace PrecastSolver
{
    /// <summary>Base of the Python-named exceptions: ToString()/PyMessage give Python's "Type: message".</summary>
    public class PyException : Exception
    {
        public string PyType { get; }
        public PyException(string pyType, string message) : base(message) { PyType = pyType; }
        public string PyMessage => PyType + ": " + Message;
        public override string ToString() => PyMessage;
    }
    public sealed class PyValueError : PyException { public PyValueError(string m) : base("ValueError", m) { } }
    public sealed class PyTypeError : PyException { public PyTypeError(string m) : base("TypeError", m) { } }
    public sealed class PyZeroDivisionError : PyException { public PyZeroDivisionError(string m = "float division by zero") : base("ZeroDivisionError", m) { } }
    public sealed class PyIndexError : PyException { public PyIndexError(string m) : base("IndexError", m) { } }
    public sealed class PyAttributeError : PyException { public PyAttributeError(string m) : base("AttributeError", m) { } }
    public sealed class PyRuntimeError : PyException { public PyRuntimeError(string m) : base("RuntimeError", m) { } }
    /// <summary>KeyError: Python's str(KeyError('k')) is "'k'" (quoted); Key keeps the bare key.</summary>
    public sealed class PyKeyError : PyException
    {
        public string Key { get; }
        public PyKeyError(string key) : base("KeyError", "'" + key + "'") { Key = key; }
        public PyKeyError(string key, string message) : base("KeyError", message) { Key = key; }
    }

    public static class Py
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        // ------------------------------------------------------------------ arithmetic

        /// <summary>Python round(x, n): correctly rounded, half-even, on the exact binary value.</summary>
        public static double Round(double x, int n = 0)
        {
            if (double.IsNaN(x) || double.IsInfinity(x) || x == 0) return x;
            var q = RoundScaled(x, n);
            // q * 10^-n back to double, correctly rounded
            return ParseF(DigitsToFixed(q, n));
        }

        /// <summary>Python round(x) with no digits: half-even to an integer.</summary>
        public static long RoundInt(double x)
        {
            if (double.IsNaN(x) || double.IsInfinity(x)) throw new PyValueError("cannot convert float NaN or infinity to integer");
            return (long)RoundScaled(x, 0);
        }

        public static double FloorDiv(double a, double b)
        {
            if (b == 0) throw new PyZeroDivisionError("float floor division by zero");
            return Math.Floor(a / b);
        }
        public static long FloorDiv(long a, long b)
        {
            if (b == 0) throw new PyZeroDivisionError("integer division or modulo by zero");
            long q = a / b;
            if ((a % b != 0) && ((a < 0) != (b < 0))) q--;
            return q;
        }
        public static double Mod(double a, double b)
        {
            if (b == 0) throw new PyZeroDivisionError("float modulo");
            double r = a % b;
            if (r != 0 && (r < 0) != (b < 0)) r += b;
            return r;
        }
        public static long Mod(long a, long b)
        {
            if (b == 0) throw new PyZeroDivisionError("integer division or modulo by zero");
            long r = a % b;
            if (r != 0 && (r < 0) != (b < 0)) r += b;
            return r;
        }
        /// <summary>Python a / b on floats: ZeroDivisionError on b == 0 (C# would give inf / nan).</summary>
        public static double Div(double a, double b)
        {
            if (b == 0) throw new PyZeroDivisionError();
            return a / b;
        }
        /// <summary>Python x ** y on floats (a negative base to a fractional power raises in Python 3 only for complex; here NaN -> ValueError).</summary>
        public static double Pow(double x, double y)
        {
            if (x == 0 && y < 0) throw new PyZeroDivisionError("0.0 cannot be raised to a negative power");
            return Math.Pow(x, y);
        }
        public static double Clamp(double v, double lo, double hi) => v < lo ? lo : (v > hi ? hi : v);
        public static bool IsClose(double a, double b, double relTol = 1e-9, double absTol = 0.0)
        {
            if (a == b) return true;
            if (double.IsInfinity(a) || double.IsInfinity(b)) return false;
            double d = Math.Abs(b - a);
            return d <= Math.Abs(relTol * b) || d <= Math.Abs(relTol * a) || d <= absTol;
        }
        static bool IsNegZero(double v) => BitConverter.DoubleToInt64Bits(v) < 0;
        public static double Hypot(double a, double b) => Math.Sqrt(a * a + b * b);
        public static double Copysign(double mag, double sign) =>
            (sign < 0 || (sign == 0 && IsNegZero(sign))) ? -Math.Abs(mag) : Math.Abs(mag);
        public static double Sum(IEnumerable<double> xs)
        {
            // Python sum() is plain left-to-right addition starting at 0 (int 0 + floats).
            double s = 0; foreach (var x in xs) s += x; return s;
        }

        // ------------------------------------------------------------------ sequences

        public static T MinBy<T>(IEnumerable<T> xs, Func<T, double> key)
        {
            bool any = false; T best = default!; double bk = 0;
            foreach (var x in xs)
            {
                var k = key(x);
                if (!any || k < bk) { best = x; bk = k; any = true; }   // first of equals wins, as Python
            }
            if (!any) throw new PyValueError("min() arg is an empty sequence");
            return best;
        }
        public static T MaxBy<T>(IEnumerable<T> xs, Func<T, double> key)
        {
            bool any = false; T best = default!; double bk = 0;
            foreach (var x in xs)
            {
                var k = key(x);
                if (!any || k > bk) { best = x; bk = k; any = true; }
            }
            if (!any) throw new PyValueError("max() arg is an empty sequence");
            return best;
        }
        /// <summary>Python min(): NaN handling as Python (compares with &lt;, first wins).</summary>
        public static double Min(IEnumerable<double> xs)
        {
            bool any = false; double b = 0;
            foreach (var x in xs) { if (!any || x < b) { b = x; any = true; } }
            if (!any) throw new PyValueError("min() arg is an empty sequence");
            return b;
        }
        public static double Max(IEnumerable<double> xs)
        {
            bool any = false; double b = 0;
            foreach (var x in xs) { if (!any || x > b) { b = x; any = true; } }
            if (!any) throw new PyValueError("max() arg is an empty sequence");
            return b;
        }
        public static double Min(params double[] xs) => Min((IEnumerable<double>)xs);
        public static double Max(params double[] xs) => Max((IEnumerable<double>)xs);
        public static List<T> Sorted<T, TK>(IEnumerable<T> xs, Func<T, TK> key, bool reverse = false)
        {
            var l = xs.ToList();
            // stable, as Python; reverse=True keeps equal items in original order too
            return reverse ? l.Select((v, i) => (v, i)).OrderByDescending(t => key(t.v)).ThenBy(t => t.i).Select(t => t.v).ToList()
                           : l.OrderBy(key).ToList();
        }
        public static List<double> Sorted(IEnumerable<double> xs, bool reverse = false) => Sorted(xs, x => x, reverse);
        public static IEnumerable<(T, T)> Pairwise<T>(IList<T> xs)
        {
            for (int i = 0; i + 1 < xs.Count; i++) yield return (xs[i], xs[i + 1]);
        }
        /// <summary>Python list index with negatives: xs[-1].</summary>
        public static T At<T>(IList<T> xs, int i)
        {
            int j = i < 0 ? xs.Count + i : i;
            if (j < 0 || j >= xs.Count) throw new PyIndexError("list index out of range");
            return xs[j];
        }
        /// <summary>Python slice xs[start:stop] (None = null), negatives allowed, clamped.</summary>
        public static List<T> Slice<T>(IList<T> xs, int? start = null, int? stop = null, int step = 1)
        {
            int n = xs.Count;
            var res = new List<T>();
            if (step > 0)
            {
                int a = Norm(start ?? 0, n), b = Norm(stop ?? n, n);
                for (int i = a; i < b; i += step) res.Add(xs[i]);
            }
            else
            {
                int a = start.HasValue ? NormNeg(start.Value, n) : n - 1;
                int b = stop.HasValue ? NormNeg(stop.Value, n) : -1;
                for (int i = a; i > b; i += step) res.Add(xs[i]);
            }
            return res;
            static int Norm(int i, int n) { if (i < 0) i += n; return i < 0 ? 0 : (i > n ? n : i); }
            static int NormNeg(int i, int n) { if (i < 0) i += n; return i < -1 ? -1 : (i > n - 1 ? n - 1 : i); }
        }
        public static IEnumerable<int> Range(int stop) { for (int i = 0; i < stop; i++) yield return i; }
        public static IEnumerable<int> Range(int start, int stop, int step = 1)
        {
            if (step > 0) for (int i = start; i < stop; i += step) yield return i;
            else for (int i = start; i > stop; i += step) yield return i;
        }

        // ------------------------------------------------------------------ truthiness

        public static bool Truthy(object? o)
        {
            switch (o)
            {
                case null: return false;
                case bool b: return b;
                case double d: return d != 0;
                case float f: return f != 0;
                case int i: return i != 0;
                case long l: return l != 0;
                case string s: return s.Length > 0;
                case System.Collections.ICollection c: return c.Count > 0;
                case System.Collections.IEnumerable e: return e.GetEnumerator().MoveNext();
                default: return true;
            }
        }

        // ------------------------------------------------------------------ str / repr / format

        /// <summary>Python str(float) == repr(float): shortest round-trip, "1.0", "1e-05", "1.5e+16", "inf", "nan".</summary>
        public static string Str(double x)
        {
            if (double.IsNaN(x)) return "nan";
            if (double.IsPositiveInfinity(x)) return "inf";
            if (double.IsNegativeInfinity(x)) return "-inf";
            if (x == 0) return (1 / x) < 0 ? "-0.0" : "0.0";
            var (neg, digits, exp10) = ShortestDigits(x);   // value = 0.d1d2... x 10^exp10 -> decimal point after exp10 digits
            int dpos = exp10;                          // position of the decimal point
            int sciExp = dpos - 1;
            var sb = new StringBuilder();
            if (neg) sb.Append('-');
            if (sciExp < -4 || sciExp >= 16)
            {
                sb.Append(digits[0]);
                if (digits.Length > 1) sb.Append('.').Append(digits, 1, digits.Length - 1);
                sb.Append('e').Append(sciExp < 0 ? '-' : '+').Append(Math.Abs(sciExp).ToString("00", Inv));
                return sb.ToString();
            }
            if (dpos <= 0) sb.Append("0.").Append('0', -dpos).Append(digits);
            else if (dpos >= digits.Length) sb.Append(digits).Append('0', dpos - digits.Length).Append(".0");
            else sb.Append(digits, 0, dpos).Append('.').Append(digits, dpos, digits.Length - dpos);
            return sb.ToString();
        }
        public static string Str(long x) => x.ToString(Inv);
        public static string Str(int x) => x.ToString(Inv);
        public static string Str(bool b) => b ? "True" : "False";
        /// <summary>Python str() of any value as dt_solver would print it (None, True, floats, strings, lists).</summary>
        public static string Str(object? o)
        {
            switch (o)
            {
                case null: return "None";
                case bool b: return Str(b);
                case double d: return Str(d);
                case float f: return Str((double)f);
                case int i: return Str(i);
                case long l: return Str(l);
                case string s: return s;
                default: return Repr(o);
            }
        }
        /// <summary>Python repr(): strings quoted with ', lists [a, b], dicts {'k': v}.</summary>
        public static string Repr(object? o)
        {
            switch (o)
            {
                case string s: return "'" + s.Replace("\\", "\\\\").Replace("'", "\\'") + "'";
                case PyDict d: return "{" + string.Join(", ", d.Select(kv => Repr(kv.Key) + ": " + Repr(kv.Value))) + "}";
                case System.Collections.IEnumerable e when !(o is string):
                    var parts = new List<string>(); foreach (var x in e) parts.Add(Repr(x));
                    return "[" + string.Join(", ", parts) + "]";
                default: return Str(o);
            }
        }

        /// <summary>Python format(value, spec) / f"{value:spec}" for numbers: [[fill]align][sign][#][0][width][,|_][.precision][type].</summary>
        public static string F(double x, string spec)
        {
            var s = Spec.Parse(spec);
            string body;
            bool neg = x < 0 || (x == 0 && IsNegZero(x));
            double a = Math.Abs(x);
            char t = s.Type;
            if (double.IsNaN(x)) { body = "nan"; neg = false; }
            else if (double.IsInfinity(x)) body = "inf";
            else
            {
                switch (t)
                {
                    case 'f': case 'F': body = Fixed(a, s.Precision ?? 6); break;
                    case '%': body = Fixed(a * 100, s.Precision ?? 6) + "%"; break;   // Python multiplies exactly? close enough: same as f"{x*100:.nf}%"
                    case 'e': case 'E': body = Exp(a, s.Precision ?? 6, s.Alt); if (t == 'E') body = body.ToUpperInvariant(); break;
                    case 'g': case 'G': body = General(a, s.Precision ?? 6, s.Alt); if (t == 'G') body = body.ToUpperInvariant(); break;
                    case 'd':
                        if (Math.Floor(x) != x) throw new PyValueError("Unknown format code 'd' for object of type 'float'");
                        body = new BigInteger(a).ToString(Inv); break;
                    case '\0':
                        body = s.Precision.HasValue ? General(a, s.Precision.Value, s.Alt, noneType: true) : Str(a); break;
                    default: throw new PyValueError($"Unknown format code '{t}' for object of type 'float'");
                }
                if (s.Grouping != '\0') body = Group(body, s.Grouping);
            }
            return Pad(body, neg, s);
        }
        public static string F(long x, string spec)
        {
            var s = Spec.Parse(spec);
            if (s.Type == 'd' || s.Type == '\0')
            {
                if (s.Precision.HasValue) throw new PyValueError("Precision not allowed in integer format specifier");
                string body = Math.Abs((decimal)x).ToString(Inv);
                if (s.Grouping != '\0') body = Group(body, s.Grouping);
                return Pad(body, x < 0, s);
            }
            return F((double)x, spec);   // int with a float type: Python converts
        }
        public static string F(int x, string spec) => F((long)x, spec);
        public static string F(string x, string spec)
        {
            var s = Spec.Parse(spec);
            string body = s.Precision.HasValue && x.Length > s.Precision.Value ? x.Substring(0, s.Precision.Value) : x;
            var sp = s; if (sp.Align == '\0') sp.Align = '<';
            return Pad(body, false, sp, isString: true);
        }
        /// <summary>Format any boxed value (double/long/int/string/bool) with a spec, as Python format().</summary>
        public static string F(object? o, string spec)
        {
            switch (o)
            {
                case double d: return F(d, spec);
                case float f: return F((double)f, spec);
                case int i: return F(i, spec);
                case long l: return F(l, spec);
                case bool b: return spec.Length == 0 ? Str(b) : F(b ? 1L : 0L, spec);
                case string s: return F(s, spec);
                case null: if (spec.Length == 0) return "None"; throw new PyTypeError("unsupported format string passed to NoneType.__format__");
                default: return F(Str(o), spec);
            }
        }

        struct Spec
        {
            public char Fill, Align, Sign, Grouping, Type; public bool Alt, Zero; public int Width; public int? Precision;
            public static Spec Parse(string spec)
            {
                var s = new Spec { Fill = ' ' };
                int i = 0;
                if (spec.Length >= 2 && "<>=^".IndexOf(spec[1]) >= 0) { s.Fill = spec[0]; s.Align = spec[1]; i = 2; }
                else if (spec.Length >= 1 && "<>=^".IndexOf(spec[0]) >= 0) { s.Align = spec[0]; i = 1; }
                if (i < spec.Length && "+- ".IndexOf(spec[i]) >= 0) s.Sign = spec[i++];
                if (i < spec.Length && spec[i] == '#') { s.Alt = true; i++; }
                if (i < spec.Length && spec[i] == '0') { s.Zero = true; i++; }
                int w0 = i; while (i < spec.Length && char.IsDigit(spec[i])) i++;
                if (i > w0) s.Width = int.Parse(spec.Substring(w0, i - w0), Inv);
                if (i < spec.Length && (spec[i] == ',' || spec[i] == '_')) s.Grouping = spec[i++];
                if (i < spec.Length && spec[i] == '.')
                {
                    i++; int p0 = i; while (i < spec.Length && char.IsDigit(spec[i])) i++;
                    s.Precision = int.Parse(spec.Substring(p0, i - p0), Inv);
                }
                if (i < spec.Length) s.Type = spec[i++];
                if (i != spec.Length) throw new PyValueError("Invalid format specifier");
                if (s.Zero && s.Align == '\0') { s.Fill = '0'; s.Align = '='; }
                return s;
            }
        }

        static string Pad(string body, bool neg, Spec s, bool isString = false)
        {
            string sign = neg ? "-" : (s.Sign == '+' ? "+" : (s.Sign == ' ' ? " " : ""));
            char align = s.Align == '\0' ? (isString ? '<' : '>') : s.Align;
            int len = sign.Length + body.Length;
            if (len >= s.Width) return sign + body;
            int pad = s.Width - len;
            switch (align)
            {
                case '<': return sign + body + new string(s.Fill, pad);
                case '^': int l = pad / 2; return new string(s.Fill, l) + sign + body + new string(s.Fill, pad - l);
                case '=': return sign + new string(s.Fill, pad) + body;
                default: return new string(s.Fill, pad) + sign + body;
            }
        }

        static string Group(string body, char sep)
        {
            int end = 0; while (end < body.Length && char.IsDigit(body[end])) end++;
            string ip = body.Substring(0, end), rest = body.Substring(end);
            var sb = new StringBuilder();
            for (int i = 0; i < ip.Length; i++)
            {
                if (i > 0 && (ip.Length - i) % 3 == 0) sb.Append(sep);
                sb.Append(ip[i]);
            }
            return sb + rest;
        }

        /// <summary>a >= 0 to n decimals, exact half-even rounding of the binary value (Python's %f).</summary>
        static string Fixed(double a, int n) => DigitsToFixed(RoundScaled(a, n), n);

        static string Exp(double a, int p, bool alt)
        {
            if (a == 0) return (p > 0 ? "0." + new string('0', p) : (alt ? "0." : "0")) + "e+00";
            var (q, k) = RoundSig(a, p + 1);
            string d = q.ToString(Inv);
            string m = d.Substring(0, 1) + (p > 0 ? "." + d.Substring(1) : (alt ? "." : ""));
            return m + "e" + (k < 0 ? "-" : "+") + Math.Abs(k).ToString("00", Inv);
        }

        static string General(double a, int p, bool alt, bool noneType = false)
        {
            if (p == 0) p = 1;
            if (a == 0) return noneType ? "0.0" : (alt ? "0." + new string('0', p - 1) : "0");
            var (q, k) = RoundSig(a, p);
            string r;
            if (k < -4 || k >= p)
            {
                string d = q.ToString(Inv);
                string m = d.Substring(0, 1) + (d.Length > 1 ? "." + d.Substring(1) : "");
                if (!alt) m = StripZeros(m);
                r = m + "e" + (k < 0 ? "-" : "+") + Math.Abs(k).ToString("00", Inv);
            }
            else
            {
                r = DigitsToFixed(q, p - 1 - k);
                if (!alt) r = StripZeros(r);
                if (noneType && r.IndexOf('.') < 0) r += ".0";
            }
            return r;
        }

        static string StripZeros(string m)
        {
            if (m.IndexOf('.') < 0) return m;
            m = m.TrimEnd('0');
            return m.EndsWith(".") ? m.Substring(0, m.Length - 1) : m;
        }

        /// <summary>|x| rounded to p significant digits: (digits as integer with exactly p digits, decimal exponent of the first digit).</summary>
        static (BigInteger q, int k) RoundSig(double a, int p)
        {
            int k = (int)Math.Floor(Math.Log10(a));
            // log10 is inexact next to powers of ten: settle k exactly so that 10^k <= a < 10^(k+1)
            while (CompareToPow10(a, k) < 0) k--;
            while (CompareToPow10(a, k + 1) >= 0) k++;
            for (int iter = 0; iter < 3; iter++)
            {
                var q = RoundScaled(a, p - 1 - k);
                var lo = BigInteger.Pow(10, p - 1); var hi = BigInteger.Pow(10, p);
                if (q >= hi) { k++; continue; }
                if (q < lo) { k--; continue; }
                return (q, k);
            }
            var qq = RoundScaled(a, p - 1 - k);
            return (qq, k);
        }

        /// <summary>Running on .NET Framework (Revit 2021-2024), where double formatting differs from .NET Core.</summary>
        public static readonly bool IsNetFramework = typeof(object).Assembly.GetName().Name == "mscorlib";

        /// <summary>Python float(text) for a decimal literal: correctly rounded on every runtime, "-0.0" stays negative.
        /// (.NET Framework's double.Parse is not always correctly rounded and reads "-0" as +0.) False if not a decimal literal.</summary>
        public static bool TryParseFloat(string s, out double value)
        {
            if (!IsNetFramework)
                return double.TryParse(s, NumberStyles.Float, Inv, out value);
            value = 0;
            int i = 0, n = s.Length;
            while (i < n && char.IsWhiteSpace(s[i])) i++;
            while (n > i && char.IsWhiteSpace(s[n - 1])) n--;
            bool neg = false;
            if (i < n && (s[i] == '+' || s[i] == '-')) { neg = s[i] == '-'; i++; }
            var digits = new StringBuilder();
            int frac = 0; bool any = false;
            while (i < n && s[i] >= '0' && s[i] <= '9') { digits.Append(s[i++]); any = true; }
            if (i < n && s[i] == '.') { i++; while (i < n && s[i] >= '0' && s[i] <= '9') { digits.Append(s[i++]); frac++; any = true; } }
            if (!any) return false;
            long exp = 0;
            if (i < n && (s[i] == 'e' || s[i] == 'E'))
            {
                i++; bool en = false, ed = false;
                if (i < n && (s[i] == '+' || s[i] == '-')) { en = s[i] == '-'; i++; }
                while (i < n && s[i] >= '0' && s[i] <= '9') { if (exp < 100000) exp = exp * 10 + (s[i] - '0'); i++; ed = true; }
                if (!ed) return false;
                if (en) exp = -exp;
            }
            if (i != n) return false;
            value = FromDecimal(BigInteger.Parse(digits.ToString(), Inv), (int)Math.Max(Math.Min(exp - frac, 100000), -100000));
            if (neg) value = -value;
            return true;
        }

        /// <summary>N x 10^e10 rounded to the nearest double, ties to even (N &gt;= 0).</summary>
        static double FromDecimal(BigInteger N, int e10)
        {
            if (N.IsZero) return 0.0;
            if (e10 > 400) return double.PositiveInfinity;
            if (e10 < -400 - N.ToString(Inv).Length) return 0.0;
            BigInteger num = N, den = BigInteger.One;
            if (e10 >= 0) num *= BigInteger.Pow(10, e10); else den = BigInteger.Pow(10, -e10);
            long e2 = BitLen(num) - BitLen(den) - 53;
            BigInteger q, r, d2;
            while (true)
            {
                BigInteger n2 = num; d2 = den;
                if (e2 >= 0) d2 <<= (int)e2; else n2 <<= (int)(-e2);
                q = BigInteger.DivRem(n2, d2, out r);
                if (q >= (BigInteger.One << 53)) { e2++; continue; }
                if (q < (BigInteger.One << 52)) { e2--; continue; }
                break;
            }
            if (e2 < -1074)
            {
                e2 = -1074; d2 = den;
                q = BigInteger.DivRem(num << 1074, d2, out r);
            }
            var twice = r * 2;
            if (twice > d2 || (twice == d2 && !q.IsEven)) q += 1;
            if (q == (BigInteger.One << 53)) { q >>= 1; e2++; }
            if (e2 + 52 > 1023) return double.PositiveInfinity;
            long bits = q < (BigInteger.One << 52) ? (long)q : ((e2 + 52 + 1023) << 52) | ((long)q & 0xFFFFFFFFFFFFFL);
            return BitConverter.Int64BitsToDouble(bits);
        }

        static double ParseF(string s) => TryParseFloat(s, out var v) ? v : throw new FormatException(s);

        static long BitLen(BigInteger v)
        {
            var b = v.ToByteArray();
            int top = b.Length - 1;
            while (top > 0 && b[top] == 0) top--;
            long len = top * 8L; int x = b[top];
            while (x > 0) { len++; x >>= 1; }
            return len;
        }

        /// <summary>Exact sign of (a - 10^k) for a finite a &gt; 0.</summary>
        static int CompareToPow10(double a, int k)
        {
            long bits = BitConverter.DoubleToInt64Bits(a);
            int e = (int)((bits >> 52) & 0x7FF);
            long frac = bits & 0xFFFFFFFFFFFFFL;
            BigInteger mant; int e2;
            if (e == 0) { mant = frac; e2 = -1074; } else { mant = frac | (1L << 52); e2 = e - 1075; }
            BigInteger lhs = mant, rhs = BigInteger.One;          // compare mant * 2^e2 with 10^k
            if (e2 >= 0) lhs <<= e2; else rhs <<= -e2;
            if (k >= 0) rhs *= BigInteger.Pow(10, k); else lhs *= BigInteger.Pow(10, -k);
            return lhs.CompareTo(rhs);
        }

        /// <summary>round-half-even of |x| x 10^n to an integer, on the exact binary value (n may be negative). Sign kept.</summary>
        static BigInteger RoundScaled(double x, int n)
        {
            bool neg = x < 0;
            long bits = BitConverter.DoubleToInt64Bits(Math.Abs(x));
            int e = (int)((bits >> 52) & 0x7FF);
            long frac = bits & 0xFFFFFFFFFFFFFL;
            BigInteger mant; int e2;
            if (e == 0) { mant = frac; e2 = -1074; } else { mant = frac | (1L << 52); e2 = e - 1075; }
            // value = mant * 2^e2; want round(mant * 2^e2 * 10^n)
            BigInteger num = mant, den = BigInteger.One;
            if (e2 >= 0) num <<= e2; else den <<= -e2;
            if (n >= 0) num *= BigInteger.Pow(10, n); else den *= BigInteger.Pow(10, -n);
            var q = BigInteger.DivRem(num, den, out var r);
            var twice = r * 2;
            if (twice > den || (twice == den && !q.IsEven)) q += 1;
            return neg ? -q : q;
        }

        /// <summary>integer q, n decimals -> "123.45" (q = 12345, n = 2). n &lt;= 0 -> integer digits.</summary>
        static string DigitsToFixed(BigInteger q, int n)
        {
            bool neg = q.Sign < 0;
            string d = BigInteger.Abs(q).ToString(Inv);
            string r;
            if (n <= 0) r = d == "0" ? "0" : d + new string('0', -n);
            else
            {
                if (d.Length <= n) d = new string('0', n - d.Length + 1) + d;
                r = d.Substring(0, d.Length - n) + "." + d.Substring(d.Length - n);
            }
            return neg ? "-" + r : r;
        }

        /// <summary>Shortest round-trip digits of x (Python repr): (negative, digit string, decimal-point position).</summary>
        static (bool neg, string digits, int point) ShortestDigits(double x)
        {
            bool neg = x < 0;
            string r;
            if (!IsNetFramework) r = Math.Abs(x).ToString("R", Inv);     // .NET Core 3.0+: shortest round-trip, as Python
            else
            {
                // .NET Framework's "R" is not the shortest (0.1/3 -> 17 digits). Python's repr is the shortest string that
                // round-trips, the correctly rounded one among equals: try 15, 16, 17 correctly rounded digits.
                double a = Math.Abs(x);
                r = null!;
                // (subnormals carry fewer bits: search from 1 digit there)
                for (int p = a < 2.2250738585072014e-308 ? 1 : 15; p <= 17; p++)
                {
                    var (q, k) = RoundSig(a, p);
                    string ds = q.ToString(Inv).TrimEnd('0');
                    if (ds.Length == 0) ds = "0";
                    string cand = ds.Substring(0, 1) + (ds.Length > 1 ? "." + ds.Substring(1) : "") + "E" + k.ToString(Inv);
                    if (p == 17 || ParseF(cand) == a) { r = cand; break; }
                }
            }
            int ePos = r.IndexOfAny(new[] { 'E', 'e' });
            int exp = 0;
            string mant = r;
            if (ePos >= 0) { exp = int.Parse(r.Substring(ePos + 1), Inv); mant = r.Substring(0, ePos); }
            int dot = mant.IndexOf('.');
            string digits = dot >= 0 ? mant.Remove(dot, 1) : mant;
            int point = (dot >= 0 ? dot : mant.Length) + exp;
            int lead = 0; while (lead < digits.Length - 1 && digits[lead] == '0') { lead++; point--; }
            digits = digits.Substring(lead).TrimEnd('0');
            if (digits.Length == 0) digits = "0";
            return (neg, digits, point);
        }

        // ------------------------------------------------------------------ misc

        /// <summary>Python's str.title()-free helpers used in messages.</summary>
        public static string Capitalize(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s.Substring(1).ToLowerInvariant();
        public static string Join(string sep, IEnumerable<string> xs) => string.Join(sep, xs);
        public static double ToDouble(object? o)
        {
            switch (o)
            {
                case double d: return d;
                case float f: return f;
                case int i: return i;
                case long l: return l;
                case bool b: return b ? 1 : 0;
                case string s:
                    var t = s.Trim();
                    if (TryParseFloat(t, out var v)) return v;
                    var tl = t.ToLowerInvariant();
                    if (tl == "inf" || tl == "+inf" || tl == "infinity") return double.PositiveInfinity;
                    if (tl == "-inf" || tl == "-infinity") return double.NegativeInfinity;
                    if (tl == "nan") return double.NaN;
                    throw new PyValueError($"could not convert string to float: {Repr(s)}");
                case null: throw new PyTypeError("float() argument must be a string or a real number, not 'NoneType'");
                default: throw new PyTypeError($"float() argument must be a string or a real number, not '{PyTypeName(o)}'");
            }
        }
        public static long ToInt(object? o)
        {
            switch (o)
            {
                case int i: return i;
                case long l: return l;
                case bool b: return b ? 1 : 0;
                case double d:
                    if (double.IsNaN(d)) throw new PyValueError("cannot convert float NaN to integer");
                    if (double.IsInfinity(d)) throw new PyException("OverflowError", "cannot convert float infinity to integer");
                    return (long)Math.Truncate(d);
                case string s:
                    if (long.TryParse(s.Trim(), NumberStyles.Integer, Inv, out var v)) return v;
                    throw new PyValueError($"invalid literal for int() with base 10: {Repr(s)}");
                case null: throw new PyTypeError("int() argument must be a string, a bytes-like object or a real number, not 'NoneType'");
                default: throw new PyTypeError($"int() argument must be a string, a bytes-like object or a real number, not '{PyTypeName(o)}'");
            }
        }
        public static bool IsNumber(object? o) => o is double || o is float || o is int || o is long;   // Python numbers.Real minus bool
        public static string PyTypeName(object? o)
        {
            switch (o)
            {
                case null: return "NoneType";
                case bool _: return "bool";
                case double _: case float _: return "float";
                case int _: case long _: return "int";
                case string _: return "str";
                case PyDict _: return "dict";
                case System.Collections.IList _: return "list";
                default: return o.GetType().Name;
            }
        }
    }
}
