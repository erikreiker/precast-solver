// Port of ebf_api/tests/test_api.py (47 unittests) to xunit. The solver's reader (dt_solver.ebf_import.load_ebf)
// is Core's EbfImport.LoadEbf. Not ported: the Cli tests (they run `python -m ebf_api` in a subprocess; the C#
// `ebf` exe is compared with the Python CLI separately), the document.py-is-ASCII check of test_bom_and_escapes,
// and the dt_solver.checks.dap part of test_dap_and_ledge.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PrecastSolver.Ebf;
using Xunit;

namespace PrecastSolver.Tests.Ebf
{
    internal static class EbfTestPaths
    {
        public static readonly string Root = FindRoot();

        /// <summary>Up from the test binaries, else up from this source file (binaries built with --artifacts-path elsewhere).</summary>
        static string FindRoot([System.Runtime.CompilerServices.CallerFilePath] string source = "")
        {
            foreach (var start in new[] { AppContext.BaseDirectory, Path.GetDirectoryName(source) ?? "" })
            {
                var d = start.Length > 0 ? new DirectoryInfo(start) : null;
                while (d != null && !(Directory.Exists(Path.Combine(d.FullName, "verification", "cases"))
                                      && Directory.Exists(Path.Combine(d.FullName, "ebf_api"))))
                    d = d.Parent;
                if (d != null) return d.FullName;
            }
            throw new InvalidOperationException("repository root not found");
        }

        public static string Cases => Path.Combine(Root, "verification", "cases");
        public static string Case(string name) => Path.Combine(Cases, name + ".ebf");
    }

    public abstract class EbfTempDir : IDisposable
    {
        protected readonly string Tmp;

        protected EbfTempDir()
        {
            Tmp = Path.Combine(Path.GetTempPath(), "ebf_tests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Tmp);
        }

        public void Dispose()
        {
            try { Directory.Delete(Tmp, true); } catch (IOException) { }
        }

        protected string Out(string name = "out") => Path.Combine(Tmp, name + ".ebf");

        protected static string Case(string name) => EbfTestPaths.Case(name);

        /// <summary>Save, re-open with ebf_api (ids valid) and with the solver's reader.</summary>
        protected (string path, DoubleTee dt) Roundtrip(BeamFile b, string name = "out")
        {
            var p = b.Save(Out(name));
            Assert.Empty(EbfDocument.Open(p).Validate());
            return (p, EbfImport.LoadEbf(p));
        }

        protected static double N(object? v) => PyV.D(v);
        protected static List<object?> L(params object?[] xs) => xs.ToList();
        /// <summary>The document's values as the solver's reader sees them (plain floats, not RawFloat).</summary>
        protected static object? PlainOf(object? v)
        {
            switch (v)
            {
                case RawFloat r: return r.Value;
                case PyDict d:
                {
                    var o = new PyDict();
                    foreach (var kv in d) o[kv.Key] = PlainOf(kv.Value);
                    return o;
                }
                case List<object?> l: return l.Select(PlainOf).ToList();
                default: return v;
            }
        }
        protected static void AssertPyEq(object? expected, object? actual) =>
            Assert.True(PyV.Eq(expected, actual), $"expected {PyV.Repr(expected)}, got {PyV.Repr(actual)}");
        protected static void Near(double expected, double actual, int places = 7) =>
            Assert.True(Math.Round(Math.Abs(expected - actual), places) == 0, $"{expected} != {actual}");
    }

    public class EbfRoundTripTests
    {
        [Fact]
        public void EveryCaseIsByteIdentical()
        {
            var files = Directory.GetFiles(EbfTestPaths.Cases, "*.ebf").OrderBy(x => x, StringComparer.Ordinal).ToList();
            var samples = Path.Combine(EbfTestPaths.Root, "samples");
            if (Directory.Exists(samples)) files.AddRange(Directory.GetFiles(samples, "*.ebf").OrderBy(x => x, StringComparer.Ordinal));
            Assert.True(files.Count >= 37);
            foreach (var p in files)
            {
                var raw = File.ReadAllBytes(p);
                var d = EbfDocument.FromBytes(raw);
                Assert.True(raw.SequenceEqual(d.ToBytes()), Path.GetFileName(p));
                Assert.Empty(d.Validate());
                Assert.False(d.Modified);
            }
        }

        [Fact]
        public void SettingTheSameValueKeepsTheBytes()
        {
            var raw = File.ReadAllBytes(EbfTestPaths.Case("T-Hollow Core Slab"));
            var d = EbfDocument.FromBytes(raw);
            var v = d.Get("Reinforcement.StrandGroups[0].TotalArea");      // stored as 1.5030000000000001
            d.Set("Reinforcement.StrandGroups[0].TotalArea", v);
            d.Set("ConcreteExtents.Length", 360L);                          // int given for a float field
            Assert.True(raw.SequenceEqual(d.ToBytes()));
        }

        [Fact]
        public void NetDoubleMatchesNewtonsoft()
        {
            foreach (var (v, s) in new[] { (6e-06, "6E-06"), (1.5030000000000001, "1.5030000000000001"), (0.1, "0.1"),
                                           (100.0, "100.0"), (1e-5, "1E-05"), (0.0020689655172413794, "0.0020689655172413794"),
                                           (2.0 / 3.0, "0.66666666666666663"), (720.0, "720.0"), (-60000.0, "-60000.0") })
                Assert.Equal(s, EbfNum.NetDouble(v));
        }
    }

    public class EbfDocumentTests : EbfTempDir
    {
        [Fact]
        public void PathsAndRefWriteThrough()
        {
            var d = EbfDocument.Open(Case("DT 50ft 750"));
            Assert.Equal(600.0, N(d.Get("ConcreteExtents.Length")));
            Assert.Equal(750.0, N(d.Get("StructuralModel.DistributedLoads[ID=L1].StartLoad.Live")));
            AssertPyEq(L(3L, 4L), d.Get("Reinforcement.Debonding[-1].StrandIDs"));
            // jEnd is a $ref to iEnd: reading resolves it, writing lands on iEnd
            Assert.Equal(30.0, N(d.Get("ConcreteExtents.Sections[0].jEnd.StemHeight")));
            d.Set("ConcreteExtents.Sections[0].jEnd.StemHeight", 28.0);
            Assert.Equal(28.0, N(d.Get("ConcreteExtents.Sections[0].iEnd.StemHeight")));
            Assert.True(((PyDict)((PyDict)d.Node("ConcreteExtents.Sections[0]")!)["jEnd"]!).Has("$ref"));
        }

        [Fact]
        public void TypeChecks()
        {
            var d = EbfDocument.Open(Case("DT 50ft 750"));
            Assert.Throws<EbfError>(() => d.Set("ConcreteExtents.TypicalSection.StemQuantity", 2.5));   // int field
            Assert.Throws<EbfError>(() => d.Set("Reinforcement.IsMemberPrestressed", 1L));            // bool field
            Assert.Throws<EbfError>(() => d.Set("ConcreteExtents.Length", "long"));
            Assert.Throws<EbfError>(() => d.Set("ConcreteExtents.TypicalSection", 3L));               // object
            Assert.Throws<EbfError>(() => d.Set("ConcreteExtents.Nope", 3L));
            Assert.Throws<EbfError>(() => d.Get("StructuralModel.DistributedLoads[5]"));
            d.Set("ConcreteExtents.TypicalSection.StemQuantity", 3.0);                                 // integral float is fine
            Assert.IsType<long>(d.Get("ConcreteExtents.TypicalSection.StemQuantity"));
            d.Set("Reinforcement.Debonding[0].StrandIDs", L(1L, 2L, 9L));
            AssertPyEq(L(1L, 2L, 9L), d.Get("Reinforcement.Debonding[0].StrandIDs"));
        }

        [Fact]
        public void NewObjectsGetUniqueIds()
        {
            var d = EbfDocument.Open(Case("DT 50ft 750"));
            var before = new HashSet<string>(d.IdKeys().Select(k => PyV.Str(k)));
            var i = d.Add("StructuralModel.DistributedLoads", PyDict.Of("StartLoad.Live", 10L, "EndLoad.Live", 20L, "ID", "L2"));
            var j = d.Add("Reinforcement.Rebar");                       // empty list: bundled template
            var k = d.Add("Reinforcement.TransverseReinforcement.TransverseEntity");
            d.ReindexForTests();
            Assert.Empty(d.Validate());
            var ids = d.IdKeys().Select(x => PyV.Str(x)).ToList();
            var nw = ids.Where(x => !before.Contains(x)).ToList();
            Assert.NotEmpty(nw);
            Assert.True(nw.All(x => x.All(char.IsDigit)));
            Assert.Equal(ids.Count, ids.Distinct().Count());
            Assert.Equal(20.0, N(d.Get($"StructuralModel.DistributedLoads[{i}].EndLoad.Live")));
            Assert.Equal((0, 0), (j, k));
            // round trip through bytes keeps everything
            var d2 = EbfDocument.FromBytes(d.ToBytes());
            Assert.Empty(d2.Diff(d));
            Assert.Empty(d2.Validate());
        }

        [Fact]
        public void TemplateReferencePointsAtThisFile()
        {
            var d = EbfDocument.Open(Case("Single tee 50ft"));
            d.Clear("Reinforcement.StrandGroups");
            d.Add("Reinforcement.StrandGroups", typeName: "DoubleTStrand");
            var sec = ((PyDict)d.Node("Reinforcement.StrandGroups[0]")!)["Section"];
            AssertPyEq(PyDict.Of("$ref", ((PyDict)d.Node("ConcreteExtents.TypicalSection")!)["$id"]), sec);
            Assert.Empty(d.Validate());
        }

        [Fact]
        public void TemplateVersionFollowsTheFile()
        {
            var d = EbfDocument.Open(Case("DT 50ft 750"));
            var text = d.ToJsonText().Replace("ErikssonDataStructure, Version=5.1.2.0", "ErikssonDataStructure, Version=5.9.9.0");
            var d2 = EbfDocument.FromJsonText(text);
            d2.Add("Reinforcement.Rebar");
            Assert.Contains("Version=5.9.9.0", (string)((PyDict)d2.Node("Reinforcement.Rebar[0]")!)["$type"]!);
            Assert.DoesNotContain("ErikssonDataStructure, Version=5.1.2.0", d2.ToJsonText());
        }

        [Fact]
        public void RemovingADefinitionMovesItToItsReference()
        {
            var d = EbfDocument.Open(Case("DT 50ft 750"));
            var sc = d.Node("ConcreteExtents.Sections[0].iEnd.Material.StrainCurve");
            var ts = (PyDict)((PyDict)d.Node("ConcreteExtents")!)["TypicalSection"]!;
            Assert.True(((PyDict)((PyDict)ts["Material"]!)["StrainCurve"]!).Has("$ref"));
            d.Remove("ConcreteExtents.Sections[0]");
            Assert.Same(sc, d.Node("ConcreteExtents.TypicalSection.Material.StrainCurve"));
            Assert.Empty(d.Validate());
        }

        [Fact]
        public void ForwardReferenceIsReordered()
        {
            var d = EbfDocument.Open(Case("DT 50ft 750"));
            // put a $ref ahead of its definition (StrainCurve #10 is defined in Sections[0].iEnd)
            var ce = (PyDict)d.Node("ConcreteExtents")!;
            var tsMat = (PyDict)((PyDict)ce["TypicalSection"]!)["Material"]!;
            var secs = (List<object?>)((PyDict)ce["Sections"]!)["$values"]!;
            var iendMat = (PyDict)((PyDict)((PyDict)secs[0]!)["iEnd"]!)["Material"]!;
            var t = tsMat["StrainCurve"];
            tsMat["StrainCurve"] = iendMat["StrainCurve"];
            iendMat["StrainCurve"] = t;
            // Sections comes before TypicalSection, so now the ref precedes the def
            Assert.Contains(d.Validate(), p => p.Contains("before its definition"));
            d.NormalizeReferences();
            Assert.Empty(d.Validate());
        }

        [Fact]
        public void Diff()
        {
            var a = EbfDocument.Open(Case("DT 50ft 750"));
            var b = EbfDocument.Open(Case("DT 60ft"));
            var paths = new HashSet<string>(a.Diff(b).Select(r => (string)r["path"]!));
            Assert.True(paths.SetEquals(new[] { "ConcreteExtents.Length", "StructuralModel.DistributedLoads[0].EndLoad.Live",
                                                "StructuralModel.DistributedLoads[0].StartLoad.Live" }));
        }
    }

    public class EbfHighLevelTests : EbfTempDir
    {
        [Fact]
        public void SpanAndLoads()
        {
            var b = BeamFile.Open(Case("DT 50ft 750"));
            b.SetSpanFt(60);
            b.SetLiveLoadPlf(500);
            b.SetSuperimposedDeadLoadPlf(80);
            var (_, dt) = Roundtrip(b);
            Assert.Equal(720.0, dt.Length);
            Near(500.0, Py.ToDouble(dt.LineLoads[0].WStart["L"]) * 12);
            Near(80.0, Py.ToDouble(dt.LineLoads[0].WStart["D"]) * 12);
            Assert.Throws<EbfError>(() => b.SetSpanFt(-3));
        }

        [Fact]
        public void SectionDimensions()
        {
            var b = BeamFile.Open(Case("DT 50ft 750"));
            b.SetSection(PyDict.Of("stem_height_in", 26.0, "flange_width_in", 120.0, "stem_spacing_in", 60.0));
            Near(30.0, N(b.Doc.Get("ConcreteExtents.TypicalSection.FirstStemLocation")));
            var (_, dt) = Roundtrip(b);
            Near(28.0, dt.Shape.Height);
            Assert.Throws<EbfError>(() => b.SetSection(PyDict.Of("stem_spacing_in", 200.0)));      // stems outside the flange
            Assert.Throws<EbfError>(() => b.SetSection(PyDict.Of("stem_hieght_in", 20L)));
            var hc = BeamFile.Open(Case("T-Hollow Core Slab"));
            hc.SetSection(PyDict.Of("slab_thickness_in", 10.0, "core_height_in", 6.0));
            (_, dt) = Roundtrip(hc, "hc");
            Near(10.0, dt.Shape.Height);
            var sp = BeamFile.Open(Case("T-Spandrel"));
            sp.SetSection(PyDict.Of("stem_height_in", 72.0, "stem_side", "right"));
            (_, dt) = Roundtrip(sp, "sp");
            Near(72.0 + 14.0, dt.Shape.Height);    // wall above the ledge + ledge
        }

        [Fact]
        public void ConcreteAndTopping()
        {
            var b = BeamFile.Open(Case("DT 50ft 750"));
            b.SetConcrete(fcPsi: 6000, fciPsi: 4500, unitWeightPcf: 145);
            b.SetTopping(thicknessIn: 2.0, fcPsi: 5000);
            var (_, dt) = Roundtrip(b);
            Assert.Equal((6000.0, 4500.0, 145.0), (dt.Concrete.Fc, dt.Concrete.Fci, dt.Concrete.UnitWeight));
            Near(Py.Round(33 * Math.Pow(145, 1.5) * Math.Sqrt(6000), -1), dt.Concrete.Ec!.Value);
            Near(2.0, dt.Topping.Thickness);
            b.RemoveTopping();
            (_, dt) = Roundtrip(b, "untopped");
            Assert.Equal(0.0, dt.Topping.Thickness);
            Assert.Throws<EbfError>(() => b.SetConcrete(fciPsi: 7000));
        }

        [Fact]
        public void StrandGroupsAndDebonding()
        {
            var b = BeamFile.Open(Case("DT 50ft 750"));
            var i = b.AddStrandGroup(rows: 1, bottomIn: 8.0, diameterIn: 0.6, pull: 0.75);
            Assert.Equal(1, i);
            Assert.Equal("11-12", b.Doc.Get("Reinforcement.StrandGroups[1].ID"));
            b.AddDebonding(L(11L, 12L), lengthFt: 4);
            var (_, dt) = Roundtrip(b);
            Assert.Equal(12, dt.Strands.Count);
            Near(8.0, dt.Strands[10].Y);
            Near(0.6, dt.Strands[10].Diameter);
            Near(48.0, dt.Strands[11].DebondStart);
            Near(60.0, dt.Strands[2].DebondStart);       // existing debonding kept
            Assert.Throws<EbfError>(() => b.AddDebonding(L(3L), lengthFt: 2));    // already debonded
            Assert.Throws<EbfError>(() => b.AddDebonding(L(13L), lengthFt: 2));   // no strand 13
            // a group inserted first shifts the debonded ids
            b.AddStrandGroup(rows: 1, bottomIn: 4.0, index: 0);
            AssertPyEq(L(5L, 6L), b.Doc.Get("Reinforcement.Debonding[0].StrandIDs"));
            AssertPyEq(L(13L, 14L), b.Doc.Get("Reinforcement.Debonding[1].StrandIDs"));
            // fewer rows drops the ids that no longer exist
            b.EditStrandGroup(1, rows: 1);
            Assert.Equal(new List<long> { 2, 2, 2 }, b.StrandCounts());
            Assert.Equal(1, b.Doc.ListLen("Reinforcement.Debonding"));
            AssertPyEq(L(5L, 6L), b.Doc.Get("Reinforcement.Debonding[0].StrandIDs"));
            (_, dt) = Roundtrip(b, "edited");
            Assert.Equal(6, dt.Strands.Count);
        }

        [Fact]
        public void StrandsOtherSections()
        {
            var b = BeamFile.Open(Case("T-Inverted T"));
            b.AddStrandGroup(rows: 1, columns: 4, bottomIn: 6.0, diameterIn: 0.6, leftIn: 10.0, rightIn: 10.0);
            var (_, dt) = Roundtrip(b);
            Assert.Equal(36, dt.Strands.Count);
            Assert.Equal(new[] { 10.0, 16.667, 23.333, 30.0 }, dt.Strands.Skip(32).Select(s => Py.Round(s.X, 3)).ToArray());
            b.RemoveStrandGroup(1);                       // 16 strands, ids 5-20
            AssertPyEq(L(6L, 8L, 11L, 13L), b.Doc.Get("Reinforcement.Debonding[0].StrandIDs"));
            (_, dt) = Roundtrip(b, "removed");
            Assert.Equal(20, dt.Strands.Count);
            Assert.Throws<EbfError>(() => b.AddStrandGroup(rows: 1, columns: 2, bottomIn: 50.0, leftIn: 4, rightIn: 4));   // above the section
        }

        [Fact]
        public void ReshapingAGroupKeepsDebondedStrands()
        {
            var b = BeamFile.Open(Case("T-Inverted T"));     // debonded 22, 24, 27, 29 in group 2 (ids 21-30, 10 columns)
            b.EditStrandGroup(2, columns: 8, leftIn: 11.5, rightIn: 11.5);
            AssertPyEq(L(22L, 24L, 27L), b.Doc.Get("Reinforcement.Debonding[0].StrandIDs"));   // column 9 is gone
            var before = b.ToBytes();
            Assert.Throws<EbfError>(() => b.EditStrandGroup(0, rows: 3));   // a third row at y=17 in, x=2 in is beside the stem
            Assert.True(before.SequenceEqual(b.ToBytes()));
            b.EditStrandGroup(0, columns: 3, rightIn: 2.0);  // 2 more strands before group 2
            AssertPyEq(L(24L, 26L, 29L), b.Doc.Get("Reinforcement.Debonding[0].StrandIDs"));
            var g2 = (PyDict)((List<object?>)b.Summary()["strand_groups"]!)[2]!;
            AssertPyEq(L("23-30", 23L, 30L), L(g2["ids"], g2["first_id"], g2["last_id"]));    // computed, not stored
            // every group's text is rewritten: Eriksson numbers a group's strands from its ID text (probed)
            Assert.Equal("23-30", b.Doc.Get("Reinforcement.StrandGroups[2].ID"));
            Assert.DoesNotContain(b.Check(), w => w.Contains("ID text"));
            Assert.Equal("1-6", b.Doc.Get("Reinforcement.StrandGroups[0].ID"));     // edited group: rewritten
            var st = b.Strands();
            Assert.Equal(32, st.Count);
            AssertPyEq(L(24L, 26L, 29L), st.Where(s => (bool)s["debonded"]!).Select(s => s["id"]).ToList());
            Assert.True(st.Where(s => PyV.In(s["id"], 23L, 30L)).All(s => PyV.Eq(s["group"], 2L)));
            Assert.Equal((2.0, 2.0), (N(st[0]["x_in"]), N(st[0]["y_in"])));
            var (_, dt) = Roundtrip(b);
            Assert.Equal(32, dt.Strands.Count);
            Assert.Equal(new[] { 24, 26, 29 }, dt.Strands.Where(s => s.DebondStart != 0).Select(s => s.Id).ToArray());
        }

        [Fact]
        public void Drape()
        {
            var b = BeamFile.Open(Case("DT 50ft 750"));
            b.AddDrape(L(9L, 10L), firstHeightIn: 3.0, firstFt: 20, secondFt: 30);
            var (_, dt) = Roundtrip(b);
            var y = dt.Strands[8].Y;
            Assert.Equal(new List<(double, double)> { (0.0, y), (240.0, 3.0), (360.0, 3.0), (600.0, y) }, dt.Strands[8].Profile);
            Assert.Throws<EbfError>(() => b.AddDrape(L(7L), firstHeightIn: 40.0, firstFt: 25));
        }

        [Fact]
        public void RebarAndMesh()
        {
            var b = BeamFile.Open(Case("DT 50ft 750"));
            b.AddRebar("#6", bottomIn: 3.0, leftIn: 35.75, columns: 2, rightIn: 35.75);
            b.AddMesh("horizontal", elevationIn: 31.0, spacingIn: 12.0, startInSectionIn: 6.0, endInSectionIn: 6.0,
                      startIn: 6.0, endIn: 6.0);
            var (_, dt) = Roundtrip(b);
            var bars = dt.Bars.Where(m => m.Kind != "mesh").ToList();
            var mesh = dt.Bars.Where(m => m.Kind == "mesh").ToList();
            Assert.Equal(2, bars.Count);
            Near(0.44, bars[0].Area);
            Near(3.0, bars[0].Y);
            Assert.Equal(11, mesh.Count);
            Assert.Equal(true, b.Doc.Get("Reinforcement.ContainsMild"));
            b.RemoveRebar(0);
            b.RemoveMesh(0);
            Assert.Equal(false, b.Doc.Get("Reinforcement.ContainsMild"));
            Assert.Throws<EbfError>(() => b.AddRebar("#12", bottomIn: 3, leftIn: 3));
        }

        [Fact]
        public void Stirrups()
        {
            var b = BeamFile.Open(Case("DT 60ft"));
            b.AddStirrupZone("#3", spacingIn: 6.0, lengthIn: 72.0, legs: 2);
            var (_, dt) = Roundtrip(b);
            Assert.Single(dt.StirrupZones);
            var z = dt.StirrupZones[0];
            Near(6.0, z.Spacing);
            Near(0.22, z.Av);
            AssertPyEq(13L, b.Doc.Get("Reinforcement.TransverseReinforcement.TransverseEntity[0].Quantity"));
            Assert.Throws<EbfError>(() => b.AddStirrupZone("#3", spacingIn: 6.0, lengthFt: 40));    // symmetric past midspan
        }

        [Fact]
        public void PointLoadsAndMoments()
        {
            var b = BeamFile.Open(Case("DT 50ft 750"));
            b.AddPointLoad(PyDict.Of("D", 2L, "L", 4L), xFt: 12.5);
            b.AddPointMoment(PyDict.Of("D", 100000 / 12000.0, "L", 200000 / 12000.0), xFt: 15);
            b.AddLineLoad(PyDict.Of("D", 50L, "Lr", 30L), startFt: 10, endFt: 30, eccentricityIn: 2.0);
            var (_, dt) = Roundtrip(b);
            Assert.Single(dt.PointLoads);
            Near(150.0, dt.PointLoads[0].X);
            Near(4000.0, Py.ToDouble(dt.PointLoads[0].P["L"]));
            Near(100000.0, Py.ToDouble(dt.PointMoments[0].M["D"]));
            var ll = dt.LineLoads[1];
            Assert.Equal((120.0, 360.0), (ll.Start, ll.End));
            Near(50.0, Py.ToDouble(ll.WStart["D"]) * 12);
            b.RemovePointLoad(0);
            b.RemovePointMoment(0);
            b.RemoveLineLoad(1);
            (_, dt) = Roundtrip(b, "removed");
            Assert.Equal((0, 0, 1), (dt.PointLoads.Count, dt.PointMoments.Count, dt.LineLoads.Count));
            Assert.Throws<EbfError>(() => b.AddPointLoad(PyDict.Of("X", 1L), xFt: 3));
        }

        [Fact]
        public void BearingHandlingOptions()
        {
            var b = BeamFile.Open(Case("DT 50ft 750"));
            b.SetBearing("both", offsetIn: 6.0, lengthIn: 4.0);
            b.SetHandling("erection", include: true, leftFt: 3, multiplier: 1.3);
            b.SetLoadOptions(patternLive: true, selfWeightMultiplier: 1.1);
            b.SetStrandPull(0.75);
            var (_, dt) = Roundtrip(b);
            Assert.Equal((6.0, 6.0), (dt.BearingStart, dt.BearingEnd));     // each from its own end
            Assert.True(dt.Erection.Include);
            Near(36.0, dt.Erection.LeftLift);
            Near(1.3, dt.Erection.Multiplier);
            Assert.True(dt.PatternLive);
            Near(1.1, dt.SelfWeightMultiplier);
            Near(0.75, dt.Strands[0].Pull!.Value);
        }

        [Fact]
        public void CombinationsAndLosses()
        {
            var b = BeamFile.Open(Case("DT 50ft 750"));
            b.AddLoadCombination("strength", "1.4D only", PyDict.Of("D", 1.4));
            b.EditLoadCombination("service", label: "1.0D + 1.0L", factors: PyDict.Of("L", 0.8));
            b.SetLosses(method: "manual", initial: 0.10, final: 0.12);
            var (_, dt) = Roundtrip(b);
            var labels = dt.Criteria.StrengthCombos.Select(c => c.Label).ToList();
            Assert.Contains("1.4D only", labels);
            AssertPyEq(PyDict.Of("D", 1.4), dt.Criteria.StrengthCombos[labels.IndexOf("1.4D only")].Factors);
            var svc = dt.Criteria.ServiceCombos.ToDictionary(c => c.Label);
            Near(0.8, Py.ToDouble(svc["1.0D + 1.0L"].Factors["L"]));
            Assert.Equal("MANUAL", dt.Criteria.Losses.Method);
            Near(0.12, dt.Criteria.Losses.ManualFinal);
            b.RemoveLoadCombination("strength", label: "1.4D only");
            var strength = (List<object?>)((PyDict)b.Summary()["combinations"]!)["strength"]!;
            Assert.DoesNotContain("1.4D only", strength.Select(c => ((PyDict)c!)["label"]));
        }

        [Fact]
        public void DapAndLedge()
        {
            var b = BeamFile.Open(Case("DT 50ft 750"));               // 32 in deep, 2 in flange
            var r = b.SetDap("start", lengthIn: 8.0, recessHeightIn: 14.0);
            AssertPyEq(PyDict.Of("recess_height_in", 14.0, "nib_height_in", 18.0), r);
            Assert.Equal(14.0, N(b.Doc.Get("StructuralModel.Dap.StartDap.Height")));    // Eriksson: recess height
            b.SetDap("end", lengthIn: 8.0, nibHeightIn: 16.0, deckHeldBack: true);    // 32 - 2 - 16 = 14
            Assert.Equal(14.0, N(b.Doc.Get("StructuralModel.Dap.EndDap.Height")));
            Assert.Equal(16.0, N(((PyDict)((PyDict)b.Summary()["dap"]!)["end"]!)["nib_height_in"]));
            Assert.Throws<EbfError>(() => b.SetDap("start", lengthIn: 8.0, recessHeightIn: 14.0, nibHeightIn: 18.0));   // one or the other
            Assert.Throws<EbfError>(() => b.SetDap("start", lengthIn: 8.0, recessHeightIn: 31.0));     // into the flange
            b.RemoveDap("end");
            var p = b.Save(Out());
            var raw = EbfDocument.Open(p);
            Assert.Equal(true, raw.Get("StructuralModel.Dap.Dapped"));
            Assert.Equal(true, raw.Get("StructuralModel.Dap.StartDap.DapEnd"));
            Assert.Equal(false, raw.Get("StructuralModel.Dap.EndDap.DapEnd"));
            try
            {
                var dt = EbfImport.LoadEbf(p);       // the solver reads the dap ... (dt_solver.checks.dap part not ported)
                Assert.NotNull(dt);
            }
            catch (PyException e) when (e.PyType == "NotImplementedError")   // ...or refuses dapped ends until it has one
            {
                Assert.Contains("dap", e.Message);
            }
            b.RemoveDap("both");
            Assert.Equal(false, b.Doc.Get("StructuralModel.Dap.Dapped"));
            var it = BeamFile.Open(Case("T-Inverted T"));
            it.SetLedgeOptions(PyDict.Of("vu_left_kips", 40L, "cover_in", 1.5, "closed_ties", false));
            Assert.Equal(40000.0, N(it.Doc.Get("StructuralModel.Ledge.VuLeft")));
            Roundtrip(it);
            Assert.Throws<EbfError>(() => it.SetLedgeOptions(PyDict.Of("bogus", 1L)));
            Assert.Throws<EbfError>(() => b.SetDap("start", lengthIn: 8.0, recessHeightIn: 40.0));
        }

        [Fact]
        public void TemplatesUsedForEmptyLists()
        {
            var b = BeamFile.Open(Case("DT 48ft pull75 fci4500"));    // no debonding, no draping
            Assert.Equal(0, b.Doc.ListLen("Reinforcement.Debonding"));
            b.AddDebonding(L(1L, 2L), lengthIn: 30);
            b.AddDrape(L(7L, 8L), firstHeightIn: 4.0, firstFt: 24);
            var (_, dt) = Roundtrip(b);
            Near(30.0, dt.Strands[0].DebondStart);
            Assert.Equal(3, dt.Strands[6].Profile!.Count);
        }

        [Fact]
        public void ApplyAndSummary()
        {
            var b = BeamFile.Open(Case("DT 50ft 750"));
            var res = b.Apply(L(
                PyDict.Of("op", "set_span_ft", "value", 55L),
                PyDict.Of("op", "set_uniform_load", "loads_plf", PyDict.Of("L", 600L)),
                PyDict.Of("op", "add_point_load", "x_ft", 20L, "loads_kips", PyDict.Of("D", 1.5)),
                PyDict.Of("op", "set", "path", "DesignCriteria.Properties.DesignNumber", "value", "T99"),
                PyDict.Of("op", "add", "path", "DesignCriteria.ServiceCombinations", "value", PyDict.Of("Label", "test", "D", 1.0))));
            AssertPyEq(0L, res[2]);
            var s = b.Summary();
            Assert.Equal(55.0, N(s["length_ft"]));
            Assert.Equal(600.0, N(((PyDict)((PyDict)((List<object?>)s["line_loads"]!)[0]!)["start_plf"]!)["L"]));
            AssertPyEq(PyDict.Of("D", 1.5), ((PyDict)((List<object?>)s["point_loads"]!)[0]!)["kips"]);
            var service = (List<object?>)((PyDict)s["combinations"]!)["service"]!;
            Assert.Equal("test", ((PyDict)service[service.Count - 1]!)["label"]);
            PyJson.Dumps(s, clean: false);
            Assert.Throws<EbfError>(() => b.Apply(L(PyDict.Of("op", "no_such_op"))));
            Assert.Throws<EbfError>(() => b.Apply(L(PyDict.Of("op", "set_span_ft", "valu", 3L))));
        }

        [Fact]
        public void SchemaListsEveryOperation()
        {
            var s = Beam.Schema();
            var names = ((List<object?>)s["operations"]!).Select(o => (string)((PyDict)o!)["op"]!).ToHashSet();
            foreach (var n in new[] { "set_span_ft", "set_section", "add_strand_group", "add_debonding", "add_drape", "add_rebar",
                                      "add_mesh", "add_stirrup_zone", "add_point_load", "add_point_moment", "add_line_load", "set_bearing",
                                      "set_handling", "set_dap", "set_ledge_options", "add_load_combination", "set_losses" })
                Assert.Contains(n, names);
            PyJson.Dumps(s, clean: false);
        }

        [Fact]
        public void EveryCaseSummarises()
        {
            foreach (var p in Directory.GetFiles(EbfTestPaths.Cases, "*.ebf").OrderBy(x => x, StringComparer.Ordinal))
            {
                var b = BeamFile.Open(p);
                var s = b.Summary();
                Assert.True(PyV.D(s["strand_count"]) > 0, p);
                PyJson.Dumps(PyV.Norm(s), clean: false);
                var dt = EbfImport.LoadEbf(p);      // the API's section size agrees with the solver's shape
                var g = dt.Shape.Geometry();
                Near(dt.Shape.Height, b.SectionHeightIn()!.Value, 6);
                Near(g.Xmax - g.Xmin, b.SectionWidthIn()!.Value, 6);
                var laid = EbfImport.StrandsFrom((List<object?>)PlainOf(b.Doc.Get("Reinforcement.StrandGroups"))!, dt.Shape);
                Assert.Equal(laid.Count, b.StrandCount());
                // strands on / too near a face are left out of the analysis (dt_solver README item 24) and
                // reported by check()
                var out_ = laid.Count - dt.Strands.Count;
                Assert.True(out_ >= 0, p);
                Assert.Equal(out_ > 0, b.Check().Any(w => w.Contains("d/(2 sqrt 2)")));
            }
        }
    }

    public class EbfReviewFixesTests : EbfTempDir
    {
        static void AssertUnchanged(BeamFile b, Action fn)
        {
            var before = b.ToBytes();
            Assert.Throws<EbfError>(fn);
            Assert.True(before.SequenceEqual(b.ToBytes()));
        }

        [Fact]
        public void FailedOpsLeaveTheFileUntouched()
        {
            var b = BeamFile.Open(Case("DT 50ft 750"));
            AssertUnchanged(b, () => b.AddStrandGroup(rows: 1, bottomIn: 100));
            AssertUnchanged(b, () => b.EditStrandGroup(0, rows: 20));
            AssertUnchanged(b, () => b.SetSection(PyDict.Of("stem_spacing_in", 200L)));
            AssertUnchanged(b, () => b.AddLoadCombination("service", "x", PyDict.Of("D", 9L)));
            AssertUnchanged(b, () => b.Apply(L(PyDict.Of("op", "set_span_ft", "value", 40L), PyDict.Of("op", "bogus"))));
            AssertUnchanged(b, () => b.SetConcrete(fcPsi: 6000, ecPsi: 5));
            AssertUnchanged(b, () => b.AddRebar("#5", bottomIn: 3.0, leftIn: 10.0));     // in the air under the flange
            AssertUnchanged(b, () => b.AddMesh("vertical", elevationIn: 10.0, spacingIn: 6.0));
            Assert.True(File.ReadAllBytes(Case("DT 50ft 750")).SequenceEqual(b.ToBytes()));
        }

        [Fact]
        public void LBeamStemEccentricityFollowsTheGeometry()
        {
            var b = BeamFile.Open(Case("T-L Beam"));     // flange 32, stem 24, stemLocation 0 -> 4.0 (as Eriksson saved)
            Assert.Equal(4.0, N(((PyDict)b.Summary()["section"]!)["stem_eccentricity_in"]));
            b.SetSection(PyDict.Of("flange_width_in", 36.0));
            Assert.Equal(6.0, N(b.Doc.Get("ConcreteExtents.TypicalSection.StemEccentricity")));
            b.SetSection(PyDict.Of("stem_location_in", 2.0));
            Assert.Equal(4.0, N(b.Doc.Get("ConcreteExtents.TypicalSection.StemEccentricity")));
            Assert.Equal(36.0, N(b.Doc.Get("ConcreteExtents.Sections[0].iEnd.FlangeWidth")));   // end sections synced
            Roundtrip(b);
            Assert.Throws<EbfError>(() => b.SetSection(PyDict.Of("stem_eccentricity_in", 3.0)));   // derived, not an input
            Assert.Throws<EbfError>(() => b.SetSection(PyDict.Of("stem_location_in", 20.0)));      // stem off the flange
            // centred: StemEccentricity 0, which Eriksson re-derives as 6 + 6 = 12 on opening (README 31)
            Assert.Throws<EbfError>(() => b.SetSection(PyDict.Of("stem_location_in", 6.0)));
            Assert.Equal(4.0, N(b.Doc.Get("ConcreteExtents.TypicalSection.StemEccentricity")));
            b.SetSection(PyDict.Of("center_stem", true));
            Assert.Equal(0.0, N(b.Doc.Get("ConcreteExtents.TypicalSection.StemEccentricity")));
        }

        [Fact]
        public void SectionChangeUpdatesDependents()
        {
            var b = BeamFile.Open(Case("DT 50ft mesh"));    // flange mesh at 31 (H 32), stem mesh at x 35.75
            b.SetSection(PyDict.Of("stem_height_in", 26.0, "flange_width_in", 120.0, "stem_spacing_in", 60.0));
            Assert.Equal(120.5, N(b.Doc.Get("ConcreteExtents.Topping.Width")));     // 143.5 + 0.5 joint -> 120 + 0.5
            Assert.Equal(27.0, N(b.Doc.Get("Reinforcement.Mesh[0].Elevation")));      // 1 in below the top
            Assert.Equal(30.0, N(b.Doc.Get("Reinforcement.Mesh[1].Elevation")));      // first stem centre
            Assert.Equal(26.0, N(b.Doc.Get("ConcreteExtents.Sections[0].iEnd.StemHeight")));
            Assert.Empty(b.Check().Where(w => w.Contains("outside")));
            Roundtrip(b);
            var st = BeamFile.Open(Case("DT 50ft 750"));
            Assert.Equal(true, st.Doc.Get("ConcreteExtents.TypicalSection.MultipleLegs"));
            st.SetSection(PyDict.Of("stem_count", 1L));                         // a single tee
            Assert.Equal(false, st.Doc.Get("ConcreteExtents.TypicalSection.MultipleLegs"));
            Assert.Equal(71.75, N(st.Doc.Get("ConcreteExtents.TypicalSection.FirstStemLocation")));
            var dt = BeamFile.Open(Case("DT 50ft 750"));
            dt.AddRebar("#6", bottomIn: 20.0, leftIn: 35.75);
            var warnings = dt.SetSection(PyDict.Of("stem_height_in", 16.0));     // the bar is now above the section
            Assert.Contains(warnings, w => w.StartsWith("rebar 0:", StringComparison.Ordinal));
        }

        [Fact]
        public void CheckCatchesWhatASpanChangeLeavesBehind()
        {
            var b = BeamFile.Open(Case("DT 50ft 750"));
            b.AddLineLoad(PyDict.Of("D", 10L), startFt: 0, endFt: 45);
            b.AddRebar("#5", bottomIn: 3.0, leftIn: 35.75, startFt: 30, endFt: 2);
            b.AddStirrupZone("#3", spacingIn: 6.0, startFt: 2, lengthFt: 20);
            var z = b.AddStirrupZone("#3", spacingIn: 12.0, startFt: 2, lengthFt: 10, fromEnd: true, symmetric: false);
            var zs = (PyDict)((List<object?>)((PyDict)b.Summary()["stirrups"]!)["zones"]!)[z]!;
            Assert.Equal((600.0 - 24.0 - 120.0, 600.0 - 24.0), (N(zs["x_from_in"]), N(zs["x_to_in"])));
            Assert.Empty(b.Check());
            b.SetSpanFt(30);
            var w = string.Join(" | ", b.Check());
            foreach (var text in new[] { "line load", "rebar 0: runs from 360 to 336", "is symmetric but runs past midspan" })
                Assert.Contains(text, w);
            var b2 = BeamFile.Open(Case("DT 50ft 750"));
            b2.Apply(L(PyDict.Of("op", "set", "path", "StructuralModel.Bearing.StartBearing.Location.Location", "value", 400.0),
                       PyDict.Of("op", "set", "path", "Reinforcement.StrandGroups[0].BottomRowLocation.Location", "value", 40.0)));
            w = string.Join(" | ", b2.Check());
            Assert.Contains("start bearing", w);
            Assert.Contains("strand group 0", w);
            Assert.Contains("outside the concrete", w);
        }

        [Fact]
        public void OutsideConcreteWithoutTheInclusionRule()
        {
            // when dt_solver's d / (2 sqrt 2) rule cannot be evaluated, a strand outside the concrete is still reported
            // (centre test) - not silently dropped
            var b = BeamFile.Open(Case("DT 50ft 750"));
            b.Apply(L(PyDict.Of("op", "set", "path", "Reinforcement.StrandGroups[0].BottomRowLocation.Location", "value", 40.0)));
            string w;
            DtLayout.StrandsInConcreteFault = () => new InvalidOperationException("unreadable");
            try { w = string.Join(" | ", b.Check()); }
            finally { DtLayout.StrandsInConcreteFault = null; }
            Assert.Contains("strand group 0", w);
            Assert.Contains("outside the concrete", w);
            var b2 = BeamFile.Open(Case("DT 50ft 750"));
            DtLayout.StrandsInConcreteFault = () => new InvalidOperationException("unreadable");
            try { Assert.DoesNotContain(b2.Check(), m => m.Contains("outside the concrete")); }
            finally { DtLayout.StrandsInConcreteFault = null; }
        }

        [Fact]
        public void SetSpanScale()
        {
            var b = BeamFile.Open(Case("DT 50ft 750"));
            b.AddPointLoad(PyDict.Of("D", 1L), xFt: 25);
            b.AddStirrupZone("#3", spacingIn: 6.0, startFt: 2, lengthFt: 10);
            b.SetSpanFt(60, scale: true);
            var s = b.Summary();
            Near(360.0, N(((PyDict)((List<object?>)s["point_loads"]!)[0]!)["x_in"]));
            var z = (PyDict)((List<object?>)((PyDict)s["stirrups"]!)["zones"]!)[0]!;
            Near(28.8, N(z["start_in"]));
            AssertPyEq(L(25L, 144.0), L(z["quantity"], z["length_in"]));
            Assert.Empty(b.Check());
        }

        [Fact]
        public void NewItemsDoNotInheritLoadsOrFactors()
        {
            var b = BeamFile.Open(Case("DT 50ft 750"));
            var last = (PyDict)b.Doc.Get("DesignCriteria.ServiceCombinations[-1]")!;
            Assert.True(N(last["E"]) != 0 || !(bool)last["IncludeCombination"]!);      // what a clone would have copied
            var i = b.Doc.Add("DesignCriteria.ServiceCombinations", values: PyDict.Of("Label", "test", "D", 1.0));
            var c = (PyDict)b.Doc.Get($"DesignCriteria.ServiceCombinations[{i}]")!;
            AssertPyEq(L(1.0, 0.0, 0.0, true), L(c["D"], c["L"], c["E"], c["IncludeCombination"]));
            var j = b.AddLoadCombination("service", "1.0D + 0.5L", PyDict.Of("D", 1.0, "L", 0.5));
            c = (PyDict)b.Doc.Get($"DesignCriteria.ServiceCombinations[{j}]")!;
            AssertPyEq(L(0.0, 0.0, true), L(c["E"], c["W"], c["IncludeCombination"]));
            var k = b.Doc.Add("StructuralModel.ConcentratedLoads");
            AssertPyEq(new PyDict(), ((PyDict)((List<object?>)b.Summary()["point_loads"]!)[k]!)["kips"]);
        }

        [Fact]
        public void LineLoadLabelsAreUnique()
        {
            var b = BeamFile.Open(Case("DT 50ft 750"));
            b.AddLineLoad(PyDict.Of("D", 10L));
            b.AddLineLoad(PyDict.Of("D", 20L));
            b.RemoveLineLoad(1);
            b.AddLineLoad(PyDict.Of("D", 30L));
            var ids = ((List<object?>)b.Summary()["line_loads"]!).Select(d => PyV.Str(((PyDict)d!)["id"])).ToList();
            Assert.Equal(ids.Count, ids.Distinct().Count());
            Assert.Throws<EbfError>(() => b.AddLineLoad(PyDict.Of("D", 1L), label: ids[0]));
        }

        [Fact]
        public void StirrupQuantityIsWholeStirrups()
        {
            var b = BeamFile.Open(Case("DT 60ft"));
            var i = b.AddStirrupZone("#3", spacingIn: 6.0, lengthIn: 75.0);
            var z = (PyDict)b.Doc.Get($"Reinforcement.TransverseReinforcement.TransverseEntity[{i}]")!;
            AssertPyEq(L(13L, 72.0), L(z["Quantity"], z["ZoneLength"]));
            b.EditStirrupZone(i, spacingIn: 8.0);                    // keeps the length, re-fits
            z = (PyDict)b.Doc.Get($"Reinforcement.TransverseReinforcement.TransverseEntity[{i}]")!;
            AssertPyEq(L(10L, 72.0), L(z["Quantity"], z["ZoneLength"]));
            b.EditStirrupZone(i, quantity: 5);
            Assert.Equal(32.0, N(b.Doc.Get($"Reinforcement.TransverseReinforcement.TransverseEntity[{i}].ZoneLength")));
        }

        [Fact]
        public void LowLevelSetIsChecked()
        {
            var b = BeamFile.Open(Case("DT 50ft 750"));
            AssertUnchanged(b, () => b.Doc.Set("Reinforcement.StrandGroups[0].StrandDiameter", 9L));
            AssertUnchanged(b, () => b.Doc.Set("Reinforcement.StrandGroups[0].RowQuantity", 0L));
            AssertUnchanged(b, () => b.Doc.Set("ConcreteExtents.Length", -5.0));
            AssertUnchanged(b, () => b.Doc.Set("StructuralModel.SHOptions.StrippingConfiguration.PickPoints", 3L));
            b.Doc.Set("Reinforcement.Debonding[0].StrandIDs", L(3L, 3L));
            Assert.Contains(b.Doc.Validate(), p => p.Contains("StrandIDs"));
            b.Doc.Set("Reinforcement.Debonding[0].StrandIDs", L(3L, 40L));
            Assert.Contains(b.Check(), w => w.Contains("beyond"));
        }

        [Fact]
        public void ConcreteModulusAndLightweight()
        {
            var b = BeamFile.Open(Case("DT 50ft 750"));
            b.SetConcrete(fcPsi: 5000, fciPsi: 3500, unitWeightPcf: 150);     // as Eriksson stores them
            Assert.Equal((4286830.0, 3586620.0), (N(b.Doc.Get("DesignCriteria.Concrete.Precast.Ec")),
                                                  N(b.Doc.Get("DesignCriteria.Concrete.Precast.Eci"))));
            b.SetConcrete(unitWeightPcf: 115, concreteType: "sand_lightweight");
            var pre = (PyDict)b.Doc.Get("DesignCriteria.Concrete.Precast")!;
            AssertPyEq(L(1L, 0.85, 0L), L(pre["ConcreteType"], pre["CalculatedLambda"], pre["LambdaCalculationMethod"]));
            b.SetConcrete(lambdaValue: 0.8);
            pre = (PyDict)b.Doc.Get("DesignCriteria.Concrete.Precast")!;
            AssertPyEq(L(0.8, 1L), L(pre["UserDefinedLambda"], pre["LambdaCalculationMethod"]));
            Assert.Equal(0.8, N(((PyDict)b.Summary()["concrete"]!)["lambda"]));
            var (_, dt) = Roundtrip(b);
            Near(115.0, dt.Concrete.UnitWeight);
        }

        [Fact]
        public void CalculatedToppingWidth()
        {
            var it = BeamFile.Open(Case("T-Inverted T"));     // calculated width 72 = 16 x 3 + 24
            Assert.Equal(72.0, it.CalculatedToppingWidth());
            it.SetTopping(thicknessIn: 4.0);
            Assert.Equal(88.0, N(it.Doc.Get("ConcreteExtents.Topping.Width")));
            var lb = BeamFile.Open(Case("T-L Beam"));         // 42 = 6 x 3 + 24
            Assert.Equal(42.0, lb.CalculatedToppingWidth());
            lb.SetTopping(thicknessIn: 4.0);
            Assert.Equal(48.0, N(lb.Doc.Get("ConcreteExtents.Topping.Width")));
            lb.Doc.Set("ConcreteExtents.Topping.Width", 60.0);
            Assert.Contains(lb.Check(), w => w.Contains("calculated"));
        }

        [Fact]
        public void BomAndEscapes()
        {
            var data = File.ReadAllBytes(Case("DT 50ft 750"));
            var withBom = new byte[] { 0xEF, 0xBB, 0xBF }.Concat(data).ToArray();
            var d = EbfDocument.FromBytes(withBom);
            Assert.Equal(600.0, N(d.Get("ConcreteExtents.Length")));
            Assert.True(withBom.SequenceEqual(d.ToBytes()));
            // (test_api.py also checks that document.py is plain ASCII: not applicable to the C# port)
            d.Set("DesignCriteria.Properties.Description", "a" + (char)0x2028 + "b" + (char)0x2029 + "c" + (char)0x85);
            Assert.Contains("a\\u2028b\\u2029c\\u0085", d.ToJsonText());
        }

        [Fact]
        public void StrandGroupDetails()
        {
            var b = BeamFile.Open(Case("DT 50ft 750"));
            Assert.Throws<EbfError>(() => b.EditStrandGroup(0, leftIn: 3.0));     // a double-tee group sits at the stems
            var st = b.Strands();
            Assert.Equal(10, st.Count);
            var debonded = ((List<object?>)b.Summary()["debonding"]!)
                .SelectMany(d => (List<object?>)((PyDict)d!)["strand_ids"]!).Select(x => PyV.L(x)).Distinct().Count();
            Assert.Equal(debonded, st.Count(s => (bool)s["debonded"]!));
            var it = BeamFile.Open(Case("T-Inverted T"));
            var i = it.AddStrandGroup(rows: 1, columns: 4, bottomIn: 6.0, diameterIn: 0.6, leftIn: 10.0, columnSpacingIn: 5.0);
            var g = (PyDict)((List<object?>)it.Summary()["strand_groups"]!)[i]!;
            Assert.Equal(40.0 - 10.0 - 15.0, N(g["right_in"]));
            Assert.Equal(new[] { 10.0, 15.0, 20.0, 25.0 }, it.Strands().Skip(it.Strands().Count - 4).Select(s => N(s["x_in"])).ToArray());
        }

        [Fact]
        public void OnePointDrapeAndEditOps()
        {
            var b = BeamFile.Open(Case("DT 50ft 750"));
            var i = b.AddDrape(L(9L, 10L), firstHeightIn: 3.0, firstFt: 25);
            AssertPyEq(1L, b.Doc.Get($"Reinforcement.Draping[{i}].SecondLocation.Datum"));    // as Eriksson
            b.EditDrape(i, secondFt: 30, secondHeightIn: 3.0);
            PyDict Item(string list, int k) => (PyDict)((List<object?>)b.Summary()[list]!)[k]!;
            Assert.Equal(360.0, N(Item("draping", i)["second_x_in"]));
            b.EditDrape(i, onePoint: true);
            AssertPyEq(1L, Item("draping", i)["points"]);
            b.EditDebonding(0, lengthFt: 3);
            Assert.Equal(36.0, N(Item("debonding", 0)["start_in"]));
            var p = b.AddPointLoad(PyDict.Of("D", 2L), xFt: 10, label: "P1");
            b.EditPointLoad(p, xFt: 12, loadsKips: PyDict.Of("L", 3L));
            var pl = Item("point_loads", p);
            AssertPyEq(L(144.0, PyDict.Of("D", 2.0, "L", 3.0)), L(pl["x_in"], pl["kips"]));
            b.EditPointLoad(p, loadsKips: PyDict.Of("L", 1L), replaceLoads: true);
            AssertPyEq(PyDict.Of("L", 1.0), Item("point_loads", p)["kips"]);
            var m = b.AddPointMoment(PyDict.Of("D", 5L), xFt: 10);
            b.EditPointMoment(m, xFt: 11);
            Assert.Equal(132.0, N(Item("point_moments", m)["x_in"]));
            var k = b.AddLineLoad(PyDict.Of("D", 50L), startFt: 10, endFt: 30);
            b.EditLineLoad(k, endFt: 40, eccentricityIn: 3.0, loadsPlf: PyDict.Of("L", 20L));
            var ll = Item("line_loads", k);
            AssertPyEq(L(480.0, 3.0, PyDict.Of("D", 50.0, "L", 20.0)), L(ll["end_x_in"], ll["eccentricity_in"], ll["start_plf"]));
            var r = b.AddRebar("#5", bottomIn: 3.0, leftIn: 35.75);
            b.EditRebar(r, size: "#6", bottomIn: 4.0, endAnchor: "hook90");
            var rb = Item("rebar", r);
            AssertPyEq(L("#6", 4.0, "hook90", 35.75), L(rb["size"], rb["bottom_row_height_in"], rb["end_anchor"], rb["left_in"]));
            var me = b.AddMesh("horizontal", elevationIn: 31.0, spacingIn: 12.0, startInSectionIn: 6.0, endInSectionIn: 6.0);
            b.EditMesh(me, spacingIn: 6.0, wire: "D2.9");
            var ms = Item("mesh", me);
            AssertPyEq(L(6.0, "D2.9", "D2.9"), L(ms["spacing_in"], ms["wire"], ms["cross_wire"]));
            Roundtrip(b);
        }

        [Fact]
        public void CriteriaOps()
        {
            var b = BeamFile.Open(Case("DT 50ft 750"));
            b.SetAllowableStresses(serviceTensionClassU: 6.0, transferSupport: "simply_supported",
                                   transferEndZone: "double_transfer_length", deflectionLimit: 360);
            var sr = (PyDict)b.Doc.Get("DesignCriteria.ServiceabilityRequirements")!;
            AssertPyEq(L(6.0, 0L, 1L, 360.0), L(((PyDict)sr["Service"]!)["TensionClassULimit"], ((PyDict)sr["Transfer"]!)["SupportType"],
                                                ((PyDict)sr["Transfer"]!)["EndZoneLength"], sr["DeflectionLimit"]));
            b.SetResistanceFactors(shear: 0.7);
            Assert.Equal(0.7, N(b.Doc.Get("DesignCriteria.ResistanceFactors.Shear")));
            b.SetDap("both", lengthIn: 8.0, recessHeightIn: 14.0, assumedBarDiameterIn: 0.75, thinWebbed: true);
            AssertPyEq(L(0.75, true), L(b.Doc.Get("StructuralModel.Dap.AssumedBarDiameter"), b.Doc.Get("StructuralModel.Dap.ThinWebbedMember")));
            b.SetLosses(cure: "accelerated");
            Assert.Equal("accelerated", ((PyDict)b.Summary()["losses"]!)["cure"]);
            Assert.Throws<EbfError>(() => b.SetAllowableStresses(transferSupport: "sideways"));
            Roundtrip(b);
        }

        [Fact]
        public void SchemaHasEnumsAndHelp()
        {
            var s = Beam.Schema();
            Assert.True(((PyDict)s["enums"]!).Has("transfer_support"));
            Assert.True(((PyDict)s["enums"]!).Has("stirrup_shapes"));
            Assert.Contains("downward", (string)((PyDict)s["load_cases"]!)["Ws"]!);   // Eriksson applies suction with the sign entered
            var ops = ((List<object?>)s["operations"]!).Cast<PyDict>().ToList();
            var names = ops.Select(o => (string)o["op"]!).ToHashSet();
            foreach (var n in new[] { "edit_point_load", "edit_line_load", "edit_rebar", "edit_mesh", "edit_stirrup_zone",
                                      "edit_debonding", "edit_drape", "set_allowable_stresses", "set_resistance_factors",
                                      "edit_point_moment" })
                Assert.Contains(n, names);
            var dap = ops.First(o => (string)o["op"]! == "set_dap");
            Assert.Contains("RECESS", (string)dap["description"]!);
            var pnames = ((List<object?>)dap["params"]!).Select(p => (string)((PyDict)p!)["name"]!).ToHashSet();
            Assert.True(pnames.IsSupersetOf(new[] { "recess_height_in", "nib_height_in" }));
        }

        [Fact]
        public void MissingArgumentIsPythonsTypeError()
        {
            var b = BeamFile.Open(Case("DT 50ft 750"));
            var e = Assert.Throws<EbfError>(() => b.Apply(L(PyDict.Of("op", "add_point_load", "x_ft", 3L))));
            Assert.Equal("op #0 (add_point_load): bad parameters: BeamFile.add_point_load() missing 1 required positional argument: 'loads_kips'",
                         e.Message);
        }
    }
}
