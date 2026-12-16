// JSON <-> Python-like values (PyDict, List<object?>, long, double, string, bool, null), as json.loads / json.dumps.
// Owned by the coordinator: do not edit from a porting agent.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace PrecastSolver
{
    /// <summary>Objects that serialise themselves as a Python-like value (PyDict, list, ...).</summary>
    public interface IPyJson { object? ToPy(); }

    public static class PyJson
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>json.loads: objects -> PyDict (order kept), arrays -> List&lt;object?&gt;, integers -> long, other numbers -> double.
        /// Accepts NaN / Infinity literals as Python does, and a UTF-8 BOM.</summary>
        public static object? Loads(string text)
        {
            if (text.Length > 0 && text[0] == (char)0xFEFF) text = text.Substring(1);
            var p = new Parser(text);
            p.Ws();
            var v = p.Value();
            p.Ws();
            if (p.Pos != text.Length) throw p.Err("Extra data");
            return v;
        }
        public static object? Loads(byte[] utf8) => Loads(new UTF8Encoding(false).GetString(utf8));
        public static PyDict LoadsDict(string text) => Loads(text) as PyDict ?? throw new PyTypeError("expected a JSON object");

        /// <summary>json.dumps(clean(o)): inf/nan -> null (server.clean), tuples/lists -> arrays, PyDict keeps order.
        /// indent null = compact separators (", ", ": ") as Python's default.</summary>
        public static string Dumps(object? o, int? indent = null, bool sortKeys = false, bool clean = true)
        {
            var sb = new StringBuilder();
            Write(sb, o, indent, 0, sortKeys, clean);
            return sb.ToString();
        }

        static void Write(StringBuilder sb, object? o, int? indent, int level, bool sortKeys, bool clean)
        {
            switch (o)
            {
                case null: sb.Append("null"); return;
                case bool b: sb.Append(b ? "true" : "false"); return;
                case string s: Str(sb, s); return;
                case double d: Num(sb, d, clean); return;
                case float f: Num(sb, f, clean); return;
                case int i: sb.Append(i.ToString(Inv)); return;
                case long l: sb.Append(l.ToString(Inv)); return;
                case decimal m: sb.Append(m.ToString(Inv)); return;
                case IPyJson pj: Write(sb, pj.ToPy(), indent, level, sortKeys, clean); return;
                case PyDict d: WriteObj(sb, d, indent, level, sortKeys, clean); return;
                case IDictionary dict:
                    var pd = new PyDict(); foreach (DictionaryEntry e in dict) pd[Convert.ToString(e.Key, Inv)!] = e.Value;
                    WriteObj(sb, pd, indent, level, sortKeys, clean); return;
                case object vt when vt.GetType().IsValueType && vt.GetType().FullName!.StartsWith("System.ValueTuple`"):
                    var tl = new List<object?>();
                    foreach (var fi in vt.GetType().GetFields()) tl.Add(fi.GetValue(vt));   // Item1..Item7 (no 8+ tuples here)
                    Write(sb, tl, indent, level, sortKeys, clean); return;
                case IEnumerable e2:
                    var items = new List<object?>(); foreach (var x in e2) items.Add(x);
                    if (items.Count == 0) { sb.Append("[]"); return; }
                    sb.Append('[');
                    for (int k = 0; k < items.Count; k++)
                    {
                        if (k > 0) sb.Append(indent.HasValue ? "," : ", ");
                        Nl(sb, indent, level + 1);
                        Write(sb, items[k], indent, level + 1, sortKeys, clean);
                    }
                    Nl(sb, indent, level);
                    sb.Append(']'); return;
                default: throw new PyTypeError($"Object of type {o.GetType().Name} is not JSON serializable");
            }
        }

        static void WriteObj(StringBuilder sb, PyDict d, int? indent, int level, bool sortKeys, bool clean)
        {
            if (d.Count == 0) { sb.Append("{}"); return; }
            var keys = new List<string>(d.Keys);
            if (sortKeys) keys.Sort(StringComparer.Ordinal);
            sb.Append('{');
            for (int k = 0; k < keys.Count; k++)
            {
                if (k > 0) sb.Append(indent.HasValue ? "," : ", ");
                Nl(sb, indent, level + 1);
                Str(sb, keys[k]); sb.Append(": ");
                Write(sb, d[keys[k]], indent, level + 1, sortKeys, clean);
            }
            Nl(sb, indent, level);
            sb.Append('}');
        }

        static void Nl(StringBuilder sb, int? indent, int level)
        {
            if (!indent.HasValue) return;
            sb.Append('\n').Append(' ', indent.Value * level);
        }

        static void Num(StringBuilder sb, double d, bool clean)
        {
            if (double.IsNaN(d) || double.IsInfinity(d))
            {
                if (clean) { sb.Append("null"); return; }
                sb.Append(double.IsNaN(d) ? "NaN" : (d > 0 ? "Infinity" : "-Infinity")); return;
            }
            sb.Append(Py.Str(d));
        }

        static void Str(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (var c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    default:
                        if (c < 0x20 || c > 0x7e) sb.Append("\\u").Append(((int)c).ToString("x4", Inv));   // ensure_ascii, as Python's default
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }

        // ------------------------------------------------------------------ parser (small, Python-compatible)

        sealed class Parser
        {
            readonly string _s; public int Pos;
            public Parser(string s) { _s = s; }
            public PyValueError Err(string what)
            {
                int line = 1, col = 1;
                for (int i = 0; i < Pos && i < _s.Length; i++) { if (_s[i] == '\n') { line++; col = 1; } else col++; }
                return new PyValueError($"{what}: line {line} column {col} (char {Pos})");   // json.JSONDecodeError is a ValueError
            }
            public void Ws() { while (Pos < _s.Length && (_s[Pos] == ' ' || _s[Pos] == '\t' || _s[Pos] == '\n' || _s[Pos] == '\r')) Pos++; }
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
                    case 'N': return Lit("NaN", double.NaN);
                    case 'I': return Lit("Infinity", double.PositiveInfinity);
                    default:
                        if (c == '-' && Pos + 1 < _s.Length && _s[Pos + 1] == 'I') { Pos++; Lit("Infinity", null); return double.NegativeInfinity; }
                        if (c == '-' || (c >= '0' && c <= '9')) return Num();
                        throw Err("Expecting value");
                }
            }
            object? Lit(string word, object? v)
            {
                if (string.CompareOrdinal(_s, Pos, word, 0, word.Length) != 0) throw Err("Expecting value");
                Pos += word.Length; return v;
            }
            object Num()
            {
                int st = Pos; bool isFloat = false;
                if (_s[Pos] == '-') Pos++;
                while (Pos < _s.Length && char.IsDigit(_s[Pos])) Pos++;
                if (Pos < _s.Length && _s[Pos] == '.') { isFloat = true; Pos++; while (Pos < _s.Length && char.IsDigit(_s[Pos])) Pos++; }
                if (Pos < _s.Length && (_s[Pos] == 'e' || _s[Pos] == 'E'))
                {
                    isFloat = true; Pos++;
                    if (Pos < _s.Length && (_s[Pos] == '+' || _s[Pos] == '-')) Pos++;
                    while (Pos < _s.Length && char.IsDigit(_s[Pos])) Pos++;
                }
                var t = _s.Substring(st, Pos - st);
                if (!isFloat && long.TryParse(t, NumberStyles.AllowLeadingSign, Inv, out var l)) return l;
                if (Py.TryParseFloat(t, out var dv)) return dv;
                throw Err("Expecting value");
            }
            string Str()
            {
                Pos++; var sb = new StringBuilder();
                while (true)
                {
                    if (Pos >= _s.Length) throw Err("Unterminated string starting at");
                    char c = _s[Pos++];
                    if (c == '"') break;
                    if (c != '\\') { sb.Append(c); continue; }
                    char e = _s[Pos++];
                    switch (e)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 't': sb.Append('\t'); break;
                        case 'r': sb.Append('\r'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'u': sb.Append((char)Convert.ToInt32(_s.Substring(Pos, 4), 16)); Pos += 4; break;
                        default: sb.Append(e); break;
                    }
                }
                return sb.ToString();
            }
            PyDict Obj()
            {
                Pos++; var d = new PyDict(); Ws();
                if (Pos < _s.Length && _s[Pos] == '}') { Pos++; return d; }
                while (true)
                {
                    Ws();
                    if (Pos >= _s.Length || _s[Pos] != '"') throw Err("Expecting property name enclosed in double quotes");
                    var k = Str(); Ws();
                    if (Pos >= _s.Length || _s[Pos] != ':') throw Err("Expecting ':' delimiter");
                    Pos++; Ws();
                    d[k] = Value(); Ws();   // duplicate keys: last wins, first position kept (as Python)
                    if (Pos < _s.Length && _s[Pos] == ',') { Pos++; continue; }
                    if (Pos < _s.Length && _s[Pos] == '}') { Pos++; return d; }
                    throw Err("Expecting ',' delimiter");
                }
            }
            List<object?> Arr()
            {
                Pos++; var l = new List<object?>(); Ws();
                if (Pos < _s.Length && _s[Pos] == ']') { Pos++; return l; }
                while (true)
                {
                    Ws(); l.Add(Value()); Ws();
                    if (Pos < _s.Length && _s[Pos] == ',') { Pos++; continue; }
                    if (Pos < _s.Length && _s[Pos] == ']') { Pos++; return l; }
                    throw Err("Expecting ',' delimiter");
                }
            }
        }
    }
}
