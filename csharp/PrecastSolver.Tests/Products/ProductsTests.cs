using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PrecastSolver;
using PrecastSolver.Products;
using Xunit;

namespace PrecastSolver.Tests.Products
{
    /// <summary>The products package against the Python's answers: list / schema / template (golden/out/_products.json)
    /// and the results.summarize fields of every recorded analyze (verdict, checks, highlights, required, governing)
    /// plus the location table.</summary>
    public class ProductsTests
    {
        static PyDict Products() => PyJson.LoadsDict(File.ReadAllText(Path.Combine(GoldenTests.Root, "out", "_products.json")));

        /// <summary>server.clean + json round trip: inf / nan -> None, objects -> their JSON form.</summary>
        static object? Clean(object? o) => PyJson.Loads(PyJson.Dumps(o));

        static void AssertOk(GoldenCompare cmp, string what) =>
            Assert.True(cmp.Ok, $"{what}: {cmp.Diffs.Count}{(cmp.Diffs.Count >= cmp.MaxDiffs ? "+" : "")} differences\n" + string.Join("\n", cmp.Diffs));

        [Fact]
        public void ListMatchesPython()
        {
            var cmp = new GoldenCompare();
            cmp.Compare(Products()["list"], Clean(ProductRegistry.ListProducts()), "list");
            AssertOk(cmp, "list");
        }

        public static IEnumerable<object[]> Keys() => ProductRegistry.Products.Select(p => new object[] { p.Key });

        [Theory]
        [MemberData(nameof(Keys))]
        public void SchemaMatchesPython(string key)
        {
            var cmp = new GoldenCompare { MaxDiffs = 200 };
            cmp.Compare(Products().Dict("schema")[key], Clean(ProductRegistry.Get(key).Schema()), "schema." + key);
            AssertOk(cmp, key);
        }

        [Theory]
        [MemberData(nameof(Keys))]
        public void TemplateMatchesPython(string key)
        {
            var cmp = new GoldenCompare();
            cmp.Compare(Products().Dict("template")[key], Clean(ProductRegistry.Get(key).Template()), "template." + key);
            AssertOk(cmp, key);
        }

        [Fact]
        public void RegistryLookups()
        {
            Assert.Equal("inverted_tee", ProductRegistry.Get("T-Girder").Key);
            Assert.Equal("l_beam", ProductRegistry.Get(" lb ").Key);
            Assert.Equal("double_tee", ProductRegistry.ForKind("tee").Key);
            Assert.Equal("double_tee", ProductRegistry.ForModel(new PyDict()).Key);
            Assert.Equal("spandrel", ProductRegistry.ForModel(PyDict.Of("section", PyDict.Of("type", "Spandrel"))).Key);
            var e = Assert.Throws<PyKeyError>(() => ProductRegistry.Get("nope"));
            Assert.Equal("KeyError: \"unknown product 'nope'; one of: double_tee, inverted_tee, l_beam, spandrel, hollow_core, stadium_riser, polygon\"",
                         e.PyMessage);
        }

        [Fact]
        public void PathForMessage()
        {
            Assert.Equal(("strands.list", (int?)2), ProductBase.PathForMessage("strand 3 is above the section"));
            Assert.Equal(("stripping.left_in", (int?)null), ProductBase.PathForMessage("stripping lift outside the member"));
            Assert.Equal(("criteria.losses.humidity", (int?)null), ProductBase.PathForMessage("criteria.losses.humidity must be 0-100"));
            Assert.Equal(((string?)null, (int?)null), ProductBase.PathForMessage("something else"));
        }

        [Fact]
        public void NewDoubleTee()
        {
            var m = ProductRegistry.Get("double_tee").New(PyDict.Of("span_ft", 60L, "width_ft", 12L, "depth_in", 32L,
                "strand_rows_in", new List<object?> { 2L, 4L }, "debond", PyDict.Of("4", 60L), "live_psf", 50L));
            var strands = (List<object?>)m.Dict("strands")["list"]!;
            Assert.Equal(4, strands.Count);   // two rows, one strand per stem
            Assert.Equal(60.0, ((PyDict)strands[2]!).D("debond_start_in"));
            Assert.Equal(143.5, m.Dict("section").D("flange_width_in"));
            Assert.Throws<PyTypeError>(() => ProductRegistry.Get("double_tee").New(PyDict.Of("bogus", 1L)));
        }

        // ---------------------------------------------------------------- results.summarize / stations.location_table

        public static IEnumerable<object[]> Designs() => GoldenTests.Designs();

        static readonly string[] SummaryKeys = { "verdict", "pass", "checks", "highlights", "required", "governing" };

        [Theory]
        [MemberData(nameof(Designs))]
        public void SummarizeMatchesPython(string name)
        {
            var rec = PyJson.LoadsDict(File.ReadAllText(Path.Combine(GoldenTests.Root, "out", name + ".json")));
            var model = (rec["open"] as PyDict)?.DictOrNull("model");
            var want = rec.Get("analyze") as PyDict;
            if (model == null || want == null || want.Has("error")) return;   // nothing analysed in Python
            // gui/server.analyze, the parts that feed results.summarize and stations.location_table
            var dt = JsonInput.FromDict(model.DeepCopy());
            var prod = ProductRegistry.ForMember(dt);
            var s = new DoubleTeeSolver(dt);
            var named = Stations.NamedLocations(dt, s.H);
            var xr = Stations.StationsValue(dt, s.H);
            s.Xr.Clear(); s.Xr.AddRange(xr);
            var res = s.Run();
            var summ = (PyDict)Clean(Results.Summarize(prod, dt, s, res))!;
            var cmp = new GoldenCompare();
            Assert.Equal(want["product"], prod.Key);
            foreach (var k in SummaryKeys) cmp.Compare(want[k], summ[k], k);
            cmp.Compare(want["locations"], Clean(Stations.LocationTable(dt, s, res, named)), "locations");
            AssertOk(cmp, name);
        }
    }
}
