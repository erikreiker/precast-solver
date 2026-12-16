// Ordered string-keyed dictionary standing in for Python dicts (results, summaries, rows, API bodies).
// Owned by the coordinator: do not edit from a porting agent.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace PrecastSolver
{
    /// <summary>Python dict[str, Any]: insertion-ordered; indexer get throws PyKeyError like d["k"]; set adds or replaces in place.</summary>
    public sealed class PyDict : IDictionary<string, object?>, IReadOnlyDictionary<string, object?>
    {
        readonly List<string> _keys = new List<string>();
        readonly Dictionary<string, object?> _map = new Dictionary<string, object?>(StringComparer.Ordinal);

        public PyDict() { }
        public PyDict(IEnumerable<KeyValuePair<string, object?>> items) { foreach (var kv in items) this[kv.Key] = kv.Value; }

        /// <summary>Collection initializer / literal: new PyDict { ["a"] = 1.0 } or PyDict.Of("a", 1.0, "b", "x").</summary>
        public static PyDict Of(params object?[] kv)
        {
            if (kv.Length % 2 != 0) throw new ArgumentException("PyDict.Of needs key, value pairs");
            var d = new PyDict();
            for (int i = 0; i < kv.Length; i += 2) d[(string)kv[i]!] = kv[i + 1];
            return d;
        }

        public object? this[string key]
        {
            get => _map.TryGetValue(key, out var v) ? v : throw new PyKeyError(key);
            set { if (!_map.ContainsKey(key)) _keys.Add(key); _map[key] = value; }
        }

        // ---- Python-style access
        public bool Has(string key) => _map.ContainsKey(key);
        /// <summary>d.get(k) / d.get(k, fallback): the stored value, even null, when the key exists.</summary>
        public object? Get(string key, object? fallback = null) => _map.TryGetValue(key, out var v) ? v : fallback;
        public T Get<T>(string key) => Cast<T>(this[key], key);
        public T Get<T>(string key, T fallback) => _map.TryGetValue(key, out var v) ? Cast<T>(v, key) : fallback;
        /// <summary>d[k] as double (int/long/bool/double stored). Throws PyKeyError when missing.</summary>
        public double D(string key) => Py.ToDouble(this[key]);
        /// <summary>d.get(k, fallback) as double; a stored None gives fallback only if fallbackOnNull.</summary>
        public double D(string key, double fallback, bool fallbackOnNull = false)
        {
            if (!_map.TryGetValue(key, out var v)) return fallback;
            if (v == null && fallbackOnNull) return fallback;
            return Py.ToDouble(v);
        }
        public double? DN(string key) => _map.TryGetValue(key, out var v) && v != null ? Py.ToDouble(v) : (double?)null;
        public string S(string key) => (string)this[key]!;
        public string? S(string key, string? fallback) => _map.TryGetValue(key, out var v) ? v as string ?? (v == null ? null : Py.Str(v)) : fallback;
        public bool B(string key) => Py.Truthy(this[key]);
        public bool B(string key, bool fallback) => _map.TryGetValue(key, out var v) ? Py.Truthy(v) : fallback;
        public PyDict Dict(string key) => (PyDict)this[key]!;
        public PyDict? DictOrNull(string key) => _map.TryGetValue(key, out var v) ? v as PyDict : null;
        public List<object?> List(string key) => (List<object?>)this[key]!;
        /// <summary>d.setdefault(k, v)</summary>
        public object? SetDefault(string key, object? value) { if (!Has(key)) this[key] = value; return this[key]; }
        public T SetDefault<T>(string key, T value) { if (!Has(key)) this[key] = value; return (T)this[key]!; }
        /// <summary>d.pop(k[, fallback])</summary>
        public object? Pop(string key) { var v = this[key]; Remove(key); return v; }
        public object? Pop(string key, object? fallback) { if (!Has(key)) return fallback; var v = _map[key]; Remove(key); return v; }
        /// <summary>d.update(other)</summary>
        public PyDict Update(IEnumerable<KeyValuePair<string, object?>> other) { foreach (var kv in other.ToList()) this[kv.Key] = kv.Value; return this; }
        /// <summary>dict(d): shallow copy, order kept.</summary>
        public PyDict Copy() => new PyDict(this);
        /// <summary>copy.deepcopy for the JSON-like graph (PyDict, lists, primitives).</summary>
        public PyDict DeepCopy() => (PyDict)DeepCopyValue(this)!;
        public static object? DeepCopyValue(object? v)
        {
            switch (v)
            {
                case PyDict d: var n = new PyDict(); foreach (var kv in d) n[kv.Key] = DeepCopyValue(kv.Value); return n;
                case List<object?> l: return l.Select(DeepCopyValue).ToList();
                case List<PyDict> l: return l.Select(x => (PyDict)DeepCopyValue(x)!).ToList();
                case List<double> l: return new List<double>(l);
                case List<string> l: return new List<string>(l);
                default: return v;
            }
        }

        static T Cast<T>(object? v, string key)
        {
            if (v is T t) return t;
            if (v == null)
            {
                // None into a non-nullable number/bool: Python's float(None) / int(None) raise TypeError
                if (default(T) != null) throw new PyTypeError($"{Py.PyTypeName(null)} where {typeof(T).Name} expected ('{key}')");
                return default!;
            }
            var tt = typeof(T);
            if (tt == typeof(double) || tt == typeof(double?)) return (T)(object)Py.ToDouble(v);
            if (tt == typeof(int) || tt == typeof(int?)) return (T)(object)(int)Py.ToInt(v);
            if (tt == typeof(long) || tt == typeof(long?)) return (T)(object)Py.ToInt(v);
            if (tt == typeof(bool)) return (T)(object)Py.Truthy(v);
            if (tt == typeof(string)) return (T)(object)Py.Str(v);
            throw new PyTypeError($"{key}: expected {tt.Name}, got {Py.PyTypeName(v)}");
        }

        // ---- IDictionary
        public ICollection<string> Keys => _keys.AsReadOnly();
        public ICollection<object?> Values => _keys.Select(k => _map[k]).ToList();
        IEnumerable<string> IReadOnlyDictionary<string, object?>.Keys => _keys;
        IEnumerable<object?> IReadOnlyDictionary<string, object?>.Values => Values;
        public int Count => _keys.Count;
        public bool IsReadOnly => false;
        public void Add(string key, object? value) { if (Has(key)) throw new ArgumentException("duplicate key " + key); this[key] = value; }
        public void Add(KeyValuePair<string, object?> item) => Add(item.Key, item.Value);
        public void Clear() { _keys.Clear(); _map.Clear(); }
        public bool Contains(KeyValuePair<string, object?> item) => _map.TryGetValue(item.Key, out var v) && Equals(v, item.Value);
        public bool ContainsKey(string key) => _map.ContainsKey(key);
        public void CopyTo(KeyValuePair<string, object?>[] array, int arrayIndex) { foreach (var kv in this) array[arrayIndex++] = kv; }
        public IEnumerator<KeyValuePair<string, object?>> GetEnumerator()
        {
            foreach (var k in _keys.ToList()) yield return new KeyValuePair<string, object?>(k, _map[k]);
        }
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        public bool Remove(string key) { if (!_map.Remove(key)) return false; _keys.Remove(key); return true; }
        public bool Remove(KeyValuePair<string, object?> item) => Contains(item) && Remove(item.Key);
        public bool TryGetValue(string key, out object? value) => _map.TryGetValue(key, out value);

        public override string ToString() => Py.Repr(this);
    }
}
