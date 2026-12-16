// document.py: loads / dumps / shift - the lossless JSON layer of an .ebf file.
//   loads: json.loads(text, parse_float=RawFloat, parse_constant=RawFloat) - objects -> PyDict (order
//          kept), arrays -> List<object?>, integers -> long, other numbers -> RawFloat (spelling kept).
//   dumps: exactly as Newtonsoft's Formatting.None (keys in order, no spaces).
//   shift: every code point moved by +-14 (wrapping at 0xFFFF as the Python does), UTF-8 with surrogatepass.
// The codec part is a private copy (document.py has its own shift too); it does not use Core's EbfCodec.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Text;

namespace PrecastSolver.Ebf
{
    internal static class EbfJson
    {
        public const int JsonShift = 14;
        public const int Wrap = 0xFFFF;
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        // ---------------------------------------------------------------- dumps

        public static string Dumps(object? node)
        {
            var sb = new StringBuilder();
            Dump(node, sb);
            return sb.ToString();
        }

        static void Dump(object? n, StringBuilder w)
        {
            switch (n)
            {
                case PyDict d:
                    {
                        w.Append('{');
                        bool first = true;
                        foreach (var kv in d)
                        {
                            if (!first) w.Append(',');
                            first = false;
                            DumpStr(kv.Key, w);
                            w.Append(':');
                            Dump(kv.Value, w);
                        }
                        w.Append('}');
                        return;
                    }
                case List<object?> l:
                    w.Append('[');
                    for (int i = 0; i < l.Count; i++)
                    {
                        if (i > 0) w.Append(',');
                        Dump(l[i], w);
                    }
                    w.Append(']');
                    return;
                case string s: DumpStr(s, w); return;
                case bool b: w.Append(b ? "true" : "false"); return;
                case null: w.Append("null"); return;
                case RawFloat r: w.Append(r.Raw); return;
                case double d2: w.Append(EbfNum.NetDouble(d2)); return;
                case float f: w.Append(EbfNum.NetDouble(f)); return;
                default:
                    if (PyV.IsInt(n)) { w.Append(PyV.Str(n)); return; }
                    if (n is IList il)
                    {
                        w.Append('[');
                        for (int i = 0; i < il.Count; i++) { if (i > 0) w.Append(','); Dump(PyV.Norm(il[i]), w); }
                        w.Append(']');
                        return;
                    }
                    throw new EbfError($"cannot write {PyV.TypeName(n)} {PyV.Repr(n)} into an .ebf file");
            }
        }

        /// <summary>json.dumps(s, ensure_ascii=False) plus Newtonsoft's extra escapes (U+0085, U+2028, U+2029).</summary>
        public static void DumpStr(string s, StringBuilder w)
        {
            w.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': w.Append("\\\""); break;
                    case '\\': w.Append("\\\\"); break;
                    case '\n': w.Append("\\n"); break;
                    case '\r': w.Append("\\r"); break;
                    case '\t': w.Append("\\t"); break;
                    case '\b': w.Append("\\b"); break;
                    case '\f': w.Append("\\f"); break;
                    case (char)0x85: w.Append("\\u0085"); break;
                    case (char)0x2028: w.Append("\\u2028"); break;
                    case (char)0x2029: w.Append("\\u2029"); break;
                    default:
                        if (c < 0x20) w.Append("\\u").Append(((int)c).ToString("x4", Inv));
                        else w.Append(c);
                        break;
                }
            }
            w.Append('"');
        }

        // ---------------------------------------------------------------- loads

        public static object? Loads(string text)
        {
            var p = new Parser(text);
            p.Ws();
            var v = p.Value();
            p.Ws();
            if (p.Pos != text.Length) throw p.Err("Extra data");
            return v;
        }

        sealed class Parser
        {
            readonly string _s;
            public int Pos;
            public Parser(string s) { _s = s; }

            public PyValueError Err(string what, int? at = null)
            {
                int pos = at ?? Pos;
                int line = 1, col = 1;
                for (int i = 0; i < pos && i < _s.Length; i++) { if (_s[i] == '\n') { line++; col = 1; } else col++; }
                return new PyValueError($"{what}: line {line} column {col} (char {pos})");
            }

            public void Ws()
            {
                while (Pos < _s.Length)
                {
                    char c = _s[Pos];
                    if (c == ' ' || c == '\t' || c == '\n' || c == '\r') Pos++; else break;
                }
            }

            public object? Value()
            {
                if (Pos >= _s.Length) throw Err("Expecting value");
                char c = _s[Pos];
                switch (c)
                {
                    case '{': return Obj();
                    case '[': return Arr();
                    case '"': return Str();
                    case 't': return Lit("true", true);
                    case 'f': return Lit("false", false);
                    case 'n': return Lit("null", null);
                    case 'N': return Const("NaN");
                    case 'I': return Const("Infinity");
                    default:
                        if (c == '-' && Pos + 1 < _s.Length && _s[Pos + 1] == 'I') return Const("-Infinity");
                        if (c == '-' || (c >= '0' && c <= '9')) return Num();
                        throw Err("Expecting value");
                }
            }

            object? Lit(string word, object? v)
            {
                if (string.CompareOrdinal(_s, Pos, word, 0, word.Length) != 0) throw Err("Expecting value");
                Pos += word.Length;
                return v;
            }

            object Const(string word)
            {
                if (string.CompareOrdinal(_s, Pos, word, 0, word.Length) != 0) throw Err("Expecting value");
                Pos += word.Length;
                return new RawFloat(word);
            }

            object Num()
            {
                // Python: (-?(?:0|[1-9]\d*))(\.\d+)?([eE][-+]?\d+)?
                int st = Pos;
                if (_s[Pos] == '-') Pos++;
                if (Pos >= _s.Length || !(_s[Pos] >= '0' && _s[Pos] <= '9')) { Pos = st; throw Err("Expecting value"); }
                if (_s[Pos] == '0') Pos++;
                else while (Pos < _s.Length && _s[Pos] >= '0' && _s[Pos] <= '9') Pos++;
                int intEnd = Pos;
                bool isFloat = false;
                if (Pos + 1 < _s.Length && _s[Pos] == '.' && _s[Pos + 1] >= '0' && _s[Pos + 1] <= '9')
                {
                    isFloat = true;
                    Pos++;
                    while (Pos < _s.Length && _s[Pos] >= '0' && _s[Pos] <= '9') Pos++;
                }
                if (Pos < _s.Length && (_s[Pos] == 'e' || _s[Pos] == 'E'))
                {
                    int save = Pos;
                    int q = Pos + 1;
                    if (q < _s.Length && (_s[q] == '+' || _s[q] == '-')) q++;
                    if (q < _s.Length && _s[q] >= '0' && _s[q] <= '9')
                    {
                        while (q < _s.Length && _s[q] >= '0' && _s[q] <= '9') q++;
                        Pos = q;
                        isFloat = true;
                    }
                    else Pos = save;
                }
                var t = _s.Substring(st, Pos - st);
                if (isFloat) return new RawFloat(t);
                if (long.TryParse(t, NumberStyles.AllowLeadingSign, Inv, out var l)) return l;
                return BigInteger.Parse(t, NumberStyles.AllowLeadingSign, Inv);
            }

            string Str()
            {
                int start = Pos;
                Pos++;
                var sb = new StringBuilder();
                while (true)
                {
                    if (Pos >= _s.Length) throw Err("Unterminated string starting at", start);
                    char c = _s[Pos++];
                    if (c == '"') break;
                    if (c != '\\')
                    {
                        if (c < 0x20) throw Err("Invalid control character at", Pos - 1);
                        sb.Append(c);
                        continue;
                    }
                    if (Pos >= _s.Length) throw Err("Unterminated string starting at", start);
                    char e = _s[Pos++];
                    switch (e)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'n': sb.Append('\n'); break;
                        case 't': sb.Append('\t'); break;
                        case 'r': sb.Append('\r'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'u':
                            if (Pos + 4 > _s.Length || !IsHex4(Pos)) throw Err("Invalid \\uXXXX escape", Pos - 1);
                            sb.Append((char)Convert.ToInt32(_s.Substring(Pos, 4), 16));
                            Pos += 4;
                            break;
                        default: throw Err("Invalid \\escape", Pos - 2);
                    }
                }
                return sb.ToString();
            }

            bool IsHex4(int p)
            {
                for (int i = p; i < p + 4; i++)
                {
                    char c = _s[i];
                    if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F'))) return false;
                }
                return true;
            }

            PyDict Obj()
            {
                Pos++;
                var d = new PyDict();
                Ws();
                if (Pos < _s.Length && _s[Pos] == '}') { Pos++; return d; }
                while (true)
                {
                    Ws();
                    if (Pos >= _s.Length || _s[Pos] != '"') throw Err("Expecting property name enclosed in double quotes");
                    var k = Str();
                    Ws();
                    if (Pos >= _s.Length || _s[Pos] != ':') throw Err("Expecting ':' delimiter");
                    Pos++;
                    Ws();
                    d[k] = Value();   // duplicate keys: last wins, first position kept (as Python)
                    Ws();
                    if (Pos < _s.Length && _s[Pos] == ',') { Pos++; continue; }
                    if (Pos < _s.Length && _s[Pos] == '}') { Pos++; return d; }
                    throw Err("Expecting ',' delimiter");
                }
            }

            List<object?> Arr()
            {
                Pos++;
                var l = new List<object?>();
                Ws();
                if (Pos < _s.Length && _s[Pos] == ']') { Pos++; return l; }
                while (true)
                {
                    Ws();
                    l.Add(Value());
                    Ws();
                    if (Pos < _s.Length && _s[Pos] == ',') { Pos++; continue; }
                    if (Pos < _s.Length && _s[Pos] == ']') { Pos++; return l; }
                    throw Err("Expecting ',' delimiter");
                }
            }
        }

        // ---------------------------------------------------------------- shift + UTF-8 (surrogatepass)

        /// <summary>UTF-8 bytes (surrogatepass) -> code points.</summary>
        public static List<int> DecodeUtf8(byte[] data, int offset)
        {
            var cps = new List<int>(data.Length - offset);
            int i = offset, n = data.Length;
            while (i < n)
            {
                int b0 = data[i];
                if (b0 < 0x80) { cps.Add(b0); i++; continue; }
                int need, cp, min;
                if ((b0 & 0xE0) == 0xC0) { need = 1; cp = b0 & 0x1F; min = 0x80; }
                else if ((b0 & 0xF0) == 0xE0) { need = 2; cp = b0 & 0x0F; min = 0x800; }
                else if ((b0 & 0xF8) == 0xF0) { need = 3; cp = b0 & 0x07; min = 0x10000; }
                else throw Utf8Error(b0, i, "invalid start byte");
                if (i + need >= n) throw Utf8Error(b0, i, "unexpected end of data");
                for (int k = 1; k <= need; k++)
                {
                    int b = data[i + k];
                    if ((b & 0xC0) != 0x80) throw Utf8Error(b0, i, "invalid continuation byte");
                    cp = (cp << 6) | (b & 0x3F);
                }
                if (cp < min || cp > 0x10FFFF) throw Utf8Error(b0, i, "invalid start byte");
                cps.Add(cp);
                i += need + 1;
            }
            return cps;
        }

        static PyValueError Utf8Error(int b, int pos, string why) =>
            new PyValueError($"'utf-8' codec can't decode byte 0x{b:x2} in position {pos}: {why}");

        /// <summary>Code points -> C# string (astral code points as surrogate pairs, lone surrogates kept).</summary>
        public static string FromCodePoints(List<int> cps, int amount)
        {
            var sb = new StringBuilder(cps.Count);
            foreach (var c0 in cps)
            {
                int code = ShiftCode(c0, amount);
                if (code <= 0xFFFF) sb.Append((char)code);
                else
                {
                    int v = code - 0x10000;
                    sb.Append((char)(0xD800 + (v >> 10))).Append((char)(0xDC00 + (v & 0x3FF)));
                }
            }
            return sb.ToString();
        }

        static int ShiftCode(int cp, int amount)
        {
            int code = cp + amount;
            if (code > Wrap) code -= Wrap;
            else if (code < 0) code += Wrap;
            return code;
        }

        /// <summary>shift(text, amount).encode("utf-8", errors="surrogatepass").</summary>
        public static byte[] ShiftEncode(string text, int amount)
        {
            var bytes = new List<byte>(text.Length + 16);
            for (int i = 0; i < text.Length; i++)
            {
                int cp = text[i];
                if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                {
                    cp = 0x10000 + ((text[i] - 0xD800) << 10) + (text[i + 1] - 0xDC00);
                    i++;
                }
                int code = ShiftCode(cp, amount);
                if (code < 0x80) bytes.Add((byte)code);
                else if (code < 0x800) { bytes.Add((byte)(0xC0 | (code >> 6))); bytes.Add((byte)(0x80 | (code & 0x3F))); }
                else if (code < 0x10000)
                {
                    bytes.Add((byte)(0xE0 | (code >> 12))); bytes.Add((byte)(0x80 | ((code >> 6) & 0x3F)));
                    bytes.Add((byte)(0x80 | (code & 0x3F)));
                }
                else
                {
                    bytes.Add((byte)(0xF0 | (code >> 18))); bytes.Add((byte)(0x80 | ((code >> 12) & 0x3F)));
                    bytes.Add((byte)(0x80 | ((code >> 6) & 0x3F))); bytes.Add((byte)(0x80 | (code & 0x3F)));
                }
            }
            return bytes.ToArray();
        }

        /// <summary>shift(text, amount) on a C# string (Python str semantics: by code point).</summary>
        public static string Shift(string text, int amount)
        {
            var cps = new List<int>(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                int cp = text[i];
                if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                {
                    cp = 0x10000 + ((text[i] - 0xD800) << 10) + (text[i + 1] - 0xDC00);
                    i++;
                }
                cps.Add(cp);
            }
            return FromCodePoints(cps, amount);
        }
    }
}
