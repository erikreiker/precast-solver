// An operation argument with Python call semantics: "not given" (default(PyArg), the Python default
// applies) is different from "given as None" (PyArg.None). Plain C# values convert implicitly, so
//     b.AddStrandGroup(rows: 1, bottomIn: 8.0, diameterIn: 0.6)
// works, and apply() passes the JSON values through PyArg.From(...) unchanged, so the operations check
// types and ranges exactly as the Python does.
using System.Collections.Generic;

namespace PrecastSolver.Ebf
{
    public readonly struct PyArg
    {
        readonly object? _value;
        readonly bool _given;

        PyArg(object? value, bool given) { _value = value; _given = given; }

        /// <summary>An argument given with this value (normalised: ints -> long, lists -> List&lt;object?&gt;, dicts -> PyDict).</summary>
        public static PyArg From(object? value) => new PyArg(PyV.Norm(value), true);

        /// <summary>An argument given as None.</summary>
        public static readonly PyArg None = new PyArg(null, true);

        public bool IsGiven => _given;

        /// <summary>The value, or `dflt` (the Python default) when the argument was not given.</summary>
        public object? Or(object? dflt) => _given ? _value : dflt;

        /// <summary>The value; None when not given.</summary>
        public object? Value => _given ? _value : null;

        public static implicit operator PyArg(double v) => new PyArg(v, true);
        public static implicit operator PyArg(int v) => new PyArg((long)v, true);
        public static implicit operator PyArg(long v) => new PyArg(v, true);
        public static implicit operator PyArg(bool v) => new PyArg(v, true);
        public static implicit operator PyArg(string? v) => new PyArg(v, true);
        public static implicit operator PyArg(PyDict? v) => From(v);
        public static implicit operator PyArg(List<object?>? v) => From(v);
        public static implicit operator PyArg(int[]? v) => From(v);
        public static implicit operator PyArg(long[]? v) => From(v);
        public static implicit operator PyArg(double[]? v) => From(v);
        public static implicit operator PyArg(List<int>? v) => From(v);
        public static implicit operator PyArg(List<long>? v) => From(v);
        public static implicit operator PyArg(Dictionary<string, double>? v) => From(v);
        public static implicit operator PyArg(Dictionary<string, object?>? v) => From(v);

        public override string ToString() => _given ? PyV.Repr(_value) : "<not given>";
    }
}
