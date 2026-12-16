// document.py: EbfError, RawFloat and net_double (numbers kept as written / written as .NET "R").
using System;
using System.Globalization;
using System.Numerics;

namespace PrecastSolver.Ebf
{
    /// <summary>Bad path, bad value or a file Eriksson would not accept (Python: class EbfError(ValueError)).</summary>
    public class EbfError : PyException
    {
        public EbfError(string message) : base("EbfError", message) { }
    }

    /// <summary>A float that remembers how it was spelled in the file (e.g. <c>6E-06</c>), so an untouched
    /// value is written back exactly. Arithmetic on it gives a plain double (use <see cref="Value"/>).</summary>
    public sealed class RawFloat : IPyJson
    {
        public double Value { get; }
        public string Raw { get; }

        public RawFloat(string text)
        {
            Raw = text;
            Value = EbfNum.FloatFromString(text);
        }

        public static implicit operator double(RawFloat r) => r.Value;
        public object? ToPy() => Value;
        public override string ToString() => Py.Str(Value);
        public override bool Equals(object? obj) => obj is RawFloat r ? r.Value == Value : (PyV.IsNum(obj) && PyV.D(obj) == Value);
        public override int GetHashCode() => Value.GetHashCode();
    }

    /// <summary>Number formatting / parsing that does not depend on the runtime's double conversions
    /// (.NET Framework 4.8's double.Parse / "R" are not always correctly rounded; .NET Core 3.0+ are).</summary>
    public static class EbfNum
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>Python float(text): correctly rounded; "NaN", "Infinity", "-Infinity", "inf" accepted.</summary>
        public static double FloatFromString(string text)
        {
            var t = text.Trim();
            var tl = t.ToLowerInvariant();
            if (tl == "nan" || tl == "+nan" || tl == "-nan") return double.NaN;
            if (tl == "inf" || tl == "+inf" || tl == "infinity" || tl == "+infinity") return double.PositiveInfinity;
            if (tl == "-inf" || tl == "-infinity") return double.NegativeInfinity;
#if NETSTANDARD2_0
            if (TryExactParse(t, out var v)) return v;
#else
            if (double.TryParse(t, NumberStyles.Float, Inv, out var v)) return v;
#endif
            throw new PyValueError($"could not convert string to float: {PyV.ReprStr(text)}");
        }

        /// <summary>Correctly rounded decimal -> double (round half to even), for runtimes whose parser is not.</summary>
        public static bool TryExactParse(string s, out double value)
        {
            value = 0;
            int i = 0, n = s.Length;
            bool neg = false;
            if (i < n && (s[i] == '+' || s[i] == '-')) { neg = s[i] == '-'; i++; }
            var digits = new System.Text.StringBuilder();
            int fracDigits = 0; bool any = false;
            while (i < n && s[i] >= '0' && s[i] <= '9') { digits.Append(s[i]); i++; any = true; }
            if (i < n && s[i] == '.')
            {
                i++;
                while (i < n && s[i] >= '0' && s[i] <= '9') { digits.Append(s[i]); i++; fracDigits++; any = true; }
            }
            if (!any) return false;
            long exp = 0;
            if (i < n && (s[i] == 'e' || s[i] == 'E'))
            {
                i++;
                bool eneg = false;
                if (i < n && (s[i] == '+' || s[i] == '-')) { eneg = s[i] == '-'; i++; }
                bool ed = false;
                while (i < n && s[i] >= '0' && s[i] <= '9') { if (exp < 100000) exp = exp * 10 + (s[i] - '0'); i++; ed = true; }
                if (!ed) return false;
                if (eneg) exp = -exp;
            }
            if (i != n) return false;
            var N = BigInteger.Parse(digits.ToString(), Inv);
            long e10 = exp - fracDigits;
            value = FromDecimal(N, (int)Math.Max(Math.Min(e10, 100000), -100000));
            if (neg) value = -value;
            return true;
        }

        /// <summary>N x 10^e10 rounded to the nearest double (ties to even). N >= 0.</summary>
        static double FromDecimal(BigInteger N, int e10)
        {
            if (N.IsZero) return 0.0;
            if (e10 > 400) return double.PositiveInfinity;
            if (e10 < -400 - N.ToString(Inv).Length) return 0.0;
            BigInteger num = N, den = BigInteger.One;
            if (e10 >= 0) num *= BigInteger.Pow(10, e10); else den = BigInteger.Pow(10, -e10);
            // value = num / den; find e2 with 2^52 <= num / den / 2^e2 < 2^53
            long e2 = BitLength(num) - BitLength(den) - 53;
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
                // subnormal: fixed exponent -1074
                long shift = -1074 - e2;
                e2 = -1074;
                BigInteger n2 = num << 1074; d2 = den;
                q = BigInteger.DivRem(n2, d2, out r);
                _ = shift;
            }
            var twice = r * 2;
            if (twice > d2 || (twice == d2 && !q.IsEven)) q += 1;
            if (q == (BigInteger.One << 53)) { q >>= 1; e2++; }
            if (e2 + 52 > 1023) return double.PositiveInfinity;
            long bits;
            if (q < (BigInteger.One << 52)) bits = (long)q;                      // subnormal (e2 == -1074)
            else bits = ((e2 + 52 + 1023) << 52) | ((long)q & 0xFFFFFFFFFFFFFL);
            return BitConverter.Int64BitsToDouble(bits);
        }

        static long BitLength(BigInteger v)
        {
            long n = 0;
            var b = v.ToByteArray();
            int top = b.Length - 1;
            while (top > 0 && b[top] == 0) top--;
            n = top * 8L;
            int x = b[top];
            while (x > 0) { n++; x >>= 1; }
            return n;
        }

        /// <summary>net_double: format a float the way Newtonsoft (.NET Framework, "R" format) writes a double:
        /// shortest round-trip digits, exponent as <c>E-06</c> / <c>E+15</c>, and always a <c>.0</c> or exponent.</summary>
        public static string NetDouble(double value)
        {
            if (double.IsNaN(value)) return "NaN";
            if (double.IsInfinity(value)) return value > 0 ? "Infinity" : "-Infinity";
            if (value == 0) return BitConverter.DoubleToInt64Bits(value) < 0 ? "-0.0" : "0.0";
            string sign = value < 0 ? "-" : "";
            double a = Math.Abs(value);
            // shortest round-trip digits; .NET Framework's "R" uses 15 digits when they round-trip,
            // otherwise 17
            var parts = FormatE(a, 14).Split('e');
            string mant = parts[0], exp = parts[1];
            if (ParseExact(mant + "e" + exp) != a)
            {
                parts = FormatE(a, 16).Split('e');
                mant = parts[0]; exp = parts[1];
            }
            string digits = mant.Replace(".", "").TrimEnd('0');
            if (digits.Length == 0) digits = "0";
            int e = int.Parse(exp, NumberStyles.AllowLeadingSign, Inv);
            if (-5 < e && e < 15)                             // .NET "R": fixed notation in this range
            {
                string ip, fp;
                if (e >= 0)
                {
                    ip = digits.Length >= e + 1 ? digits.Substring(0, e + 1) : digits.PadRight(e + 1, '0');
                    fp = digits.Length > e + 1 ? digits.Substring(e + 1) : "";
                }
                else
                {
                    ip = "0";
                    fp = new string('0', -e - 1) + digits;
                }
                return sign + ip + "." + (fp.Length > 0 ? fp : "0");
            }
            string m = digits.Substring(0, 1) + (digits.Length > 1 ? "." + digits.Substring(1) : "");
            return sign + m + "E" + (e > 0 ? "+" : "-") + Math.Abs(e).ToString("00", Inv);
        }

        /// <summary>Python's f"{a:.{prec}e}" for a finite a > 0, correctly rounded (half to even on the exact binary
        /// value), on every runtime: "9.99999999999999e+13".</summary>
        internal static string FormatE(double a, int prec)
        {
            long bits = BitConverter.DoubleToInt64Bits(a);
            int bexp = (int)((bits >> 52) & 0x7FF);
            long frac = bits & 0xFFFFFFFFFFFFFL;
            BigInteger m = bexp == 0 ? frac : frac | (1L << 52);
            int e2 = bexp == 0 ? -1074 : bexp - 1075;
            // a = D x 10^p exactly
            BigInteger D;
            int p;
            if (e2 >= 0) { D = m << e2; p = 0; }
            else { D = m * BigInteger.Pow(5, -e2); p = e2; }
            string s = D.ToString(Inv);
            int keep = prec + 1;
            int exp10 = s.Length - 1 + p;
            string digits;
            if (s.Length <= keep) digits = s.PadRight(keep, '0');
            else
            {
                var head = BigInteger.Parse(s.Substring(0, keep), Inv);
                string rest = s.Substring(keep);
                int first = rest[0] - '0';
                bool restNonZero = rest.Substring(1).TrimEnd('0').Length > 0;
                if (first > 5 || (first == 5 && (restNonZero || !head.IsEven))) head += 1;
                digits = head.ToString(Inv);
                if (digits.Length > keep) { digits = digits.Substring(0, keep); exp10++; }   // 9.99.. rounded up to 10.0..
            }
            string mant = prec > 0 ? digits[0] + "." + digits.Substring(1) : digits.Substring(0, 1);
            return mant + "e" + (exp10 < 0 ? "-" : "+") + Math.Abs(exp10).ToString("00", Inv);
        }

        static double ParseExact(string s)
        {
            if (TryExactParse(s, out var v)) return v;
            return double.Parse(s, NumberStyles.Float, Inv);
        }
    }
}
