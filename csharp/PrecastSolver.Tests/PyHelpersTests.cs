using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PrecastSolver;
using Xunit;

namespace PrecastSolver.Tests
{
    /// <summary>Py.F / Py.Str / Py.Round against Python's own output (py_format_cases.json).</summary>
    public class PyHelpersTests
    {
        static List<object?> Cases()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "py_format_cases.json");
            return (List<object?>)PyJson.Loads(File.ReadAllText(path))!;
        }

        [Fact]
        public void FormatStrRoundMatchPython()
        {
            var bad = new List<string>();
            foreach (PyDict row in Cases())
            {
                double v = row.D("v");
                if (Py.Str(v) != row.S("str")) bad.Add($"str({row.S("str")}) -> {Py.Str(v)}");
                var rounds = row.List("round");
                for (int n = -2; n < 5; n++)
                {
                    double want = Py.ToDouble(rounds[n + 2]), got = Py.Round(v, n);
                    if (!(want == got || (want == 0 && got == 0))) bad.Add($"round({row.S("str")}, {n}) = {Py.Str(want)}, got {Py.Str(got)}");
                }
                foreach (var kv in row.Dict("fmt"))
                {
                    var got = Py.F(v, kv.Key);
                    if (got != (string)kv.Value!) bad.Add($"format({row.S("str")}, '{kv.Key}') = '{kv.Value}', got '{got}'");
                }
            }
            Assert.True(bad.Count == 0, bad.Count + " mismatches:\n" + string.Join("\n", bad.Take(40)));
        }

        [Fact]
        public void JsonRoundTripKeepsOrderAndTypes()
        {
            var d = PyJson.LoadsDict("{\"b\": 1, \"a\": [1.5, \"x\", null, true], \"c\": {\"z\": -2e-3}}");
            Assert.Equal(new[] { "b", "a", "c" }, d.Keys.ToArray());
            Assert.IsType<long>(d["b"]);
            Assert.Equal("{\"b\": 1, \"a\": [1.5, \"x\", null, true], \"c\": {\"z\": -0.002}}", PyJson.Dumps(d));
            Assert.Equal("[null, 1.0]", PyJson.Dumps(new List<object?> { double.NaN, 1.0 }));
        }
    }
}
