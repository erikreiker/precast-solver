// Python value semantics for the ebf_api port: the JSON tree and operation arguments are Python-like
// values (null, bool, long, double, RawFloat, string, PyDict, List<object?>), and the Python code relies
// on int/float/bool distinctions, numeric equality across them, truthiness, str() and repr().
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text;

namespace PrecastSolver.Ebf
{
    internal static class PyV
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>Python isinstance(o, int) and not bool.</summary>
        public static bool IsInt(object? o) => o is long || o is int || o is short || o is sbyte || o is byte || o is ushort
                                               || o is uint || o is ulong || o is BigInteger;
        /// <summary>Python isinstance(o, float) (RawFloat is a float).</summary>
        public static bool IsFloat(object? o) => o is double || o is float || o is RawFloat;
        /// <summary>Python isinstance(o, (int, float)) and not bool.</summary>
        public static bool IsNum(object? o) => IsInt(o) || IsFloat(o);
        /// <summary>A dict-like node (PyDict).</summary>
        public static bool IsDict(object? o) => o is PyDict;
        /// <summary>A list node.</summary>
        public static bool IsList(object? o) => o is List<object?>;

        /// <summary>float(o) for numbers and bools.</summary>
        public static double D(object? o)
        {
            switch (o)
            {
                case double d: return d;
                case RawFloat r: return r.Value;
                case long l: return l;
                case int i: return i;
                case bool b: return b ? 1.0 : 0.0;
                case float f: return f;
                case BigInteger bi: return (double)bi;
                case short s: return s;
                case byte by: return by;
                case uint ui: return ui;
                case ulong ul: return ul;
                case string str: return EbfNum.FloatFromString(str);
                case null: throw new PyTypeError("float() argument must be a string or a real number, not 'NoneType'");
                default: throw new PyTypeError($"float() argument must be a string or a real number, not '{TypeName(o)}'");
            }
        }

        /// <summary>int(o): truncates floats; raises like Python on inf / nan.</summary>
        public static long L(object? o)
        {
            switch (o)
            {
                case long l: return l;
                case int i: return i;
                case bool b: return b ? 1 : 0;
                case BigInteger bi: return (long)bi;
                case double _: case RawFloat _: case float _:
                    double d = D(o);
                    if (double.IsNaN(d)) throw new PyValueError("cannot convert float NaN to integer");
                    if (double.IsInfinity(d)) throw new PyException("OverflowError", "cannot convert float infinity to integer");
                    return (long)Math.Truncate(d);
                default:
                    if (IsInt(o)) return Convert.ToInt64(o, Inv);
                    return Py.ToInt(o);
            }
        }

        /// <summary>Python truthiness.</summary>
        public static bool Truthy(object? o)
        {
            switch (o)
            {
                case null: return false;
                case bool b: return b;
                case RawFloat r: return r.Value != 0;
                case string s: return s.Length > 0;
                case PyDict d: return d.Count > 0;
                case ICollection c: return c.Count > 0;
                default:
                    if (IsNum(o)) return D(o) != 0;
                    return true;
            }
        }

        static bool IsNumLike(object? o) => IsNum(o) || o is bool;

        /// <summary>Python ==: numbers (and bools) compare by value, lists / dicts element-wise.</summary>
        public static bool Eq(object? a, object? b)
        {
            if (ReferenceEquals(a, b)) return !(a is double da && double.IsNaN(da)) && !(a is RawFloat ra && double.IsNaN(ra.Value));
            if (a == null || b == null) return false;
            if (IsNumLike(a) && IsNumLike(b))
            {
                if ((IsInt(a) || a is bool) && (IsInt(b) || b is bool))
                {
                    return ToBig(a) == ToBig(b);
                }
                return D(a) == D(b);
            }
            if (a is string sa) return b is string sb && string.Equals(sa, sb, StringComparison.Ordinal);
            if (a is PyDict pa)
            {
                if (!(b is PyDict pb) || pa.Count != pb.Count) return false;
                foreach (var kv in pa)
                {
                    if (!pb.TryGetValue(kv.Key, out var v2) || !Eq(kv.Value, v2)) return false;
                }
                return true;
            }
            if (a is IList la && !(a is string))
            {
                if (!(b is IList lb) || b is string || la.Count != lb.Count) return false;
                for (int i = 0; i < la.Count; i++) if (!Eq(la[i], lb[i])) return false;
                return true;
            }
            return a.Equals(b);
        }

        static BigInteger ToBig(object o)
        {
            switch (o)
            {
                case bool b: return b ? BigInteger.One : BigInteger.Zero;
                case BigInteger bi: return bi;
                default: return new BigInteger(Convert.ToInt64(o, Inv));
            }
        }

        /// <summary>x in (values...) with Python ==.</summary>
        public static bool In(object? x, params object?[] values)
        {
            foreach (var v in values) if (Eq(x, v)) return true;
            return false;
        }

        /// <summary>Python type(o).__name__ for the values seen here.</summary>
        public static string TypeName(object? o)
        {
            switch (o)
            {
                case null: return "NoneType";
                case bool _: return "bool";
                case RawFloat _: return "RawFloat";
                case PyDict _: return "dict";
                case string _: return "str";
                default:
                    if (IsFloat(o)) return "float";
                    if (IsInt(o)) return "int";
                    if (o is IList) return "list";
                    return o.GetType().Name;
            }
        }

        /// <summary>Python str(o).</summary>
        public static string Str(object? o)
        {
            switch (o)
            {
                case null: return "None";
                case bool b: return b ? "True" : "False";
                case string s: return s;
                case RawFloat r: return Py.Str(r.Value);
                case double d: return Py.Str(d);
                case float f: return Py.Str((double)f);
                default:
                    if (IsInt(o)) return ToBig(o).ToString(Inv);
                    return Repr(o);
            }
        }

        /// <summary>Python repr(o).</summary>
        public static string Repr(object? o)
        {
            switch (o)
            {
                case string s: return ReprStr(s);
                case PyDict d: return "{" + string.Join(", ", d.Select(kv => ReprStr(kv.Key) + ": " + Repr(kv.Value))) + "}";
                case IList l:
                    var parts = new List<string>();
                    foreach (var x in l) parts.Add(Repr(x));
                    return "[" + string.Join(", ", parts) + "]";
                case null: case bool _: return Str(o);
                default:
                    if (IsNum(o)) return Str(o);
                    if (o is IEnumerable e)
                    {
                        var ps = new List<string>();
                        foreach (var x in e) ps.Add(Repr(x));
                        return "[" + string.Join(", ", ps) + "]";
                    }
                    return Str(o);
            }
        }

        /// <summary>Python repr(str): single quotes unless the text has ' and no ".</summary>
        public static string ReprStr(string s)
        {
            char q = s.IndexOf('\'') >= 0 && s.IndexOf('"') < 0 ? '"' : '\'';
            var sb = new StringBuilder();
            sb.Append(q);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == q || c == '\\') { sb.Append('\\').Append(c); continue; }
                switch (c)
                {
                    case '\t': sb.Append("\\t"); continue;
                    case '\n': sb.Append("\\n"); continue;
                    case '\r': sb.Append("\\r"); continue;
                }
                if (c < 0x20 || c == 0x7f) { sb.Append("\\x").Append(((int)c).ToString("x2", Inv)); continue; }
                if (c >= 0x80 && c <= 0xa0) { sb.Append("\\x").Append(((int)c).ToString("x2", Inv)); continue; }
                if (char.IsHighSurrogate(c) && i + 1 < s.Length && char.IsLowSurrogate(s[i + 1]))
                {
                    sb.Append(c).Append(s[i + 1]); i++; continue;
                }
                if (char.IsSurrogate(c)) { sb.Append("\\u").Append(((int)c).ToString("x4", Inv)); continue; }
                if (c == (char)0x2028 || c == (char)0x2029 || c == (char)0x85 || c == (char)0xAD)
                {
                    sb.Append(c <= 0xff ? "\\x" + ((int)c).ToString("x2", Inv) : "\\u" + ((int)c).ToString("x4", Inv));
                    continue;
                }
                sb.Append(c);
            }
            sb.Append(q);
            return sb.ToString();
        }

        /// <summary>Normalise a value handed in by C# code to the Python-like kinds used here:
        /// int types -> long, float -> double, arrays / lists -> List&lt;object?&gt;, dictionaries -> PyDict.</summary>
        public static object? Norm(object? v)
        {
            switch (v)
            {
                case null: return null;
                case bool _: case long _: case double _: case string _: case RawFloat _: case BigInteger _: return v;
                case int i: return (long)i;
                case short s: return (long)s;
                case byte b: return (long)b;
                case sbyte sb: return (long)sb;
                case ushort us: return (long)us;
                case uint ui: return (long)ui;
                case ulong ul: return ul <= long.MaxValue ? (object)(long)ul : new BigInteger(ul);
                case float f: return (double)f;
                case decimal m: return (double)m;
                case PyDict d:
                    {
                        bool clean = true;
                        foreach (var kv in d) if (!IsCanonical(kv.Value)) { clean = false; break; }
                        if (clean) return d;
                        var n = new PyDict();
                        foreach (var kv in d) n[kv.Key] = Norm(kv.Value);
                        return n;
                    }
                case List<object?> l:
                    {
                        bool clean = true;
                        foreach (var x in l) if (!IsCanonical(x)) { clean = false; break; }
                        if (clean) return l;
                        return l.Select(Norm).ToList();
                    }
                case IDictionary dict:
                    {
                        var n = new PyDict();
                        foreach (DictionaryEntry e in dict) n[Convert.ToString(e.Key, Inv)!] = Norm(e.Value);
                        return n;
                    }
                case IEnumerable e:
                    {
                        var l = new List<object?>();
                        foreach (var x in e) l.Add(Norm(x));
                        return l;
                    }
                default:
                    var t = v.GetType();
                    if (t.IsValueType && t.FullName!.StartsWith("System.ValueTuple`", StringComparison.Ordinal))
                    {
                        var l = new List<object?>();
                        foreach (var fi in t.GetFields()) l.Add(Norm(fi.GetValue(v)));
                        return l;
                    }
                    return v;
            }
        }

        static bool IsCanonical(object? v)
        {
            switch (v)
            {
                case null: case bool _: case long _: case double _: case string _: case RawFloat _: case BigInteger _: return true;
                case PyDict d: foreach (var kv in d) if (!IsCanonical(kv.Value)) return false; return true;
                case List<object?> l: foreach (var x in l) if (!IsCanonical(x)) return false; return true;
                default: return false;
            }
        }

        /// <summary>sorted() of a set of numbers / strings, as Python would order them.</summary>
        public static List<object?> SortedValues(IEnumerable<object?> xs)
        {
            var l = xs.ToList();
            if (l.All(x => x is string)) return l.OrderBy(x => (string)x!, StringComparer.Ordinal).ToList();
            return l.OrderBy(x => D(x)).ToList();
        }
    }

    /// <summary>Reference-identity comparer (Python `is` / id()).</summary>
    internal sealed class RefEq : IEqualityComparer<object>
    {
        public static readonly RefEq Instance = new RefEq();
        public new bool Equals(object? a, object? b) => ReferenceEquals(a, b);
        public int GetHashCode(object o) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o);
    }

    /// <summary>Hashable key with Python's equality for the scalar keys used here ($id values, strand ids).</summary>
    internal readonly struct PyKey : IEquatable<PyKey>
    {
        readonly object? _v;
        public PyKey(object? v) { _v = v is RawFloat r ? (object)r.Value : v; }
        public object? Value => _v;
        public bool Equals(PyKey o) => PyV.Eq(_v, o._v) || (_v == null && o._v == null);
        public override bool Equals(object? obj) => obj is PyKey k && Equals(k);
        public override int GetHashCode()
        {
            if (_v == null) return 0;
            if (_v is string s) return StringComparer.Ordinal.GetHashCode(s);
            if (_v is bool || PyV.IsNum(_v))
            {
                double d = PyV.D(_v);
                if (d == Math.Floor(d) && !double.IsInfinity(d)) return ((long)d).GetHashCode();
                return d.GetHashCode();
            }
            return _v.GetHashCode();
        }
    }
}
