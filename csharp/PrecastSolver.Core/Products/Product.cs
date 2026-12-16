// Port of dt_solver/products/base.py, class Product.
//
// A product is one kind of precast member (double tee, inverted tee girder, ...) treated as its own
// sub-application, as Eriksson Beam's "new project -> section type": its own starting design, its own
// single-column input form (wording, units, tables), the design-check modules that apply, the result
// highlights shown first, and input sanity checks.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using static PrecastSolver.Products.ProductBase;

namespace PrecastSolver.Products
{
    public abstract class Product
    {
        public virtual string Key => "";
        public virtual string Title => "";
        /// <summary>one-line description for the launcher card</summary>
        public virtual string Short => "";
        /// <summary>shape.kind values (and JSON section.type values) handled by this product</summary>
        public virtual string[] Kinds => new string[0];
        /// <summary>starting design in samples\ (embedded resource "Samples/&lt;file&gt;")</summary>
        public virtual string Sample => "";
        /// <summary>one of the main products (shown first)</summary>
        public virtual bool Primary => false;
        /// <summary>SVG markup (viewBox 0 0 120 60) of a sketch of the section</summary>
        public virtual string Icon => "";
        /// <summary>Python class name, for the new() argument error message.</summary>
        protected virtual string PyClassName => GetType().Name.Replace("Product", "");

        // ---- starting design and model helpers

        /// <summary>Embedded resource name prefix of the sample designs.</summary>
        public const string SampleResourcePrefix = "Samples/";

        /// <summary>Text of an embedded sample design (samples\&lt;file&gt;).</summary>
        public static string ReadSample(string file)
        {
            var asm = typeof(Product).GetTypeInfo().Assembly;
            using (var st = asm.GetManifestResourceStream(SampleResourcePrefix + file))
            {
                if (st != null)
                    using (var rd = new StreamReader(st, new UTF8Encoding(false), true)) return rd.ReadToEnd();
            }
            // not embedded (development build): the repository's samples\ folder above the assembly
            var dir = new DirectoryInfo(Path.GetDirectoryName(asm.Location) ?? ".");
            while (dir != null)
            {
                var p = Path.Combine(dir.FullName, "samples", file);
                if (File.Exists(p)) return File.ReadAllText(p, new UTF8Encoding(false));
                dir = dir.Parent;
            }
            throw new FileNotFoundException($"[Errno 2] No such file or directory: '{file}' (embedded resource {SampleResourcePrefix}{file})");
        }

        /// <summary>Starting JSON model (explicit form: every strand listed).</summary>
        public virtual PyDict Template()
        {
            var d = PyJson.LoadsDict(ReadSample(Sample));
            var name = d.Get("name");
            var out_ = JsonInput.ToDict(JsonInput.FromDict(d));
            out_["name"] = Py.Truthy(name) ? name : Title;
            return Normalize(out_);
        }

        /// <summary>Bring a model (e.g. read from an .ebf) into the form this product's inputs edit; must not
        /// change the analysis. Default: unchanged.</summary>
        public virtual PyDict Normalize(PyDict model) => model;

        /// <summary>New design from the template. kw: the Python keyword arguments by their Python names
        /// (length_ft, name, fc_psi, fci_psi, overrides = {"dotted.path": value}, and the product's own).</summary>
        public virtual PyDict New(PyDict? kw = null)
        {
            var a = new NewArgs(kw);
            var extra = a.Unknown(new[] { "length_ft", "name", "fc_psi", "fci_psi", "overrides" });
            if (extra.Count > 0)
                throw new PyTypeError($"{Key}.new() got unexpected argument(s): {string.Join(", ", extra.OrderBy(x => x, StringComparer.Ordinal))}");
            var m = Template();
            Common(m, a["length_ft"], a["name"], a["fc_psi"], a["fci_psi"]);
            return Finish(m, a["overrides"] as PyDict);
        }

        /// <summary>Keyword arguments of new(): missing = None.</summary>
        protected sealed class NewArgs
        {
            readonly PyDict _kw;
            public NewArgs(PyDict? kw) { _kw = kw ?? new PyDict(); }
            public object? this[string k] => _kw.Get(k);
            public List<string> Unknown(IEnumerable<string> known)
            {
                var ks = new HashSet<string>(known);
                return _kw.Keys.Where(k => !ks.Contains(k)).ToList();
            }
        }

        /// <summary>Subclasses' explicit signatures: Python's TypeError for an unexpected keyword argument.</summary>
        protected NewArgs CheckArgs(PyDict? kw, params string[] known)
        {
            var a = new NewArgs(kw);
            var extra = a.Unknown(known);
            if (extra.Count > 0)
                throw new PyTypeError($"{PyClassName}.new() got an unexpected keyword argument '{extra[0]}'");
            return a;
        }

        protected void Common(PyDict m, object? lengthFt = null, object? name = null, object? fcPsi = null, object? fciPsi = null)
        {
            if (lengthFt != null)
            {
                var old = m["length_ft"];
                m["length_ft"] = Py.ToDouble(lengthFt);
                RescaleLengths(m, Py.ToDouble(old), Py.ToDouble(lengthFt));
            }
            if (name != null) m["name"] = name;
            if (fcPsi != null) m.Dict("concrete")["fc_psi"] = Py.ToDouble(fcPsi);
            if (fciPsi != null) m.Dict("concrete")["fci_psi"] = Py.ToDouble(fciPsi);
            if (name == null && lengthFt != null) m["name"] = $"{Title} {Py.F(Py.ToDouble(lengthFt), "g")} ft";
        }

        protected PyDict Finish(PyDict m, PyDict? overrides)
        {
            foreach (var kv in overrides ?? new PyDict()) SetPath(m, kv.Key, kv.Value);
            return m;
        }

        // ---- form
        public virtual PyDict SectionForm() => throw new NotImplementedException();

        /// <summary>Ordered single-column form: list of sections.</summary>
        public List<PyDict> Form()
        {
            var secs = Sections();
            var paths = new HashSet<string?>();
            foreach (var s in secs) foreach (PyDict f in s.List("fields")) paths.Add(f.Get("path") as string);
            foreach (var (fld, target) in new[] { (RoofAsLive(), "loads"), (Unsymmetric(), "criteria") })
            {
                if (!paths.Contains((string)fld["path"]!))
                    foreach (var s in secs)
                        if ((string)s["id"]! == target) s.List("fields").Add(fld.Copy());
            }
            var extra = CheckModules().Select(m => CheckSection(m.Name, m.Mod, CheckDefaults(m.Name))).ToList();
            // check modules go after the loads (before handling / criteria)
            int i = secs.FindIndex(s => (string)s["id"]! == "handling");
            if (i < 0) i = secs.Count;
            secs = secs.Take(i).Concat(extra).Concat(secs.Skip(i)).ToList();
            if (!secs.Any(s => (string)s["id"]! == "points"))
            {
                int j = secs.FindIndex(s => (string)s["id"]! == "criteria");
                if (j < 0) j = secs.Count;
                secs.Insert(j, PointsSection());
            }
            return secs;
        }

        public virtual List<PyDict> Sections() => new List<PyDict>
        {
            MemberSection(), SectionForm(), ToppingSection(), MaterialsSection(),
            StrandsSection("Strand positions in the section."), ReinforcementSection(), LoadsForm(),
            HandlingSection(), CriteriaSection()
        };

        public virtual PyDict LoadsForm() =>
            Section("loads", "Loads", "Self weight and topping are included automatically.",
                    L(LineLoadTable(), PointLoadTable(), MomentTable(),
                      Boolean("pattern_live", "Pattern live load (span and overhangs, and each ledge, loaded separately)", "",
                              "advanced", true)), "keywords", L("load"));

        /// <summary>product-specific starting values of the check modules' inputs {module: {field key: value}}</summary>
        protected virtual Dictionary<string, PyDict> CheckDefaultsTable => new Dictionary<string, PyDict>();

        public PyDict CheckDefaults(string name)
        {
            var d = name == "bearing" ? PyDict.Of("start.length_in", 6.0, "end.length_in", 6.0) : new PyDict();
            if (CheckDefaultsTable.TryGetValue(name, out var own)) d.Update(own);
            return d;
        }

        /// <summary>dt_solver.checks modules whose APPLIES_TO includes this product's section kinds (None = all).</summary>
        public List<(string Name, PrecastSolver.Checks.ICheckModule Mod)> CheckModules()
        {
            var out_ = new List<(string Name, PrecastSolver.Checks.ICheckModule Mod)>();
            foreach (var (name, mod) in ProductInterop.Modules())
            {
                var ap = mod.AppliesTo;
                if (ap == null || Kinds.Any(k => ap.Contains(k)) ||
                    Kinds.Any(k => ap.Select(a => a.ToLowerInvariant()).Contains(k.ToLowerInvariant())))
                    out_.Add((name, mod));
            }
            return out_;
        }

        // ---- input sanity checks (beyond dt_solver.validate)

        /// <summary>[{"path", "message", "level": error | warning | info, "row"}]</summary>
        public virtual List<PyDict> Validate(PyDict model) => new List<PyDict>();

        // ---- results
        public virtual string[] HighlightKeys => new[] { "flexure", "shear", "service", "camber", "live_deflection" };

        public virtual List<PyDict> Highlights(DoubleTee dt, DoubleTeeSolver solver, PyDict res)
        {
            var out_ = new List<PyDict>();
            foreach (var k in HighlightKeys)
            {
                var h = Results.Highlight(k, dt, solver, res);
                if (h != null && h.Count > 0) out_.Add(h);
            }
            return out_;
        }

        public PyDict Describe() =>
            PyDict.Of("key", Key, "title", Title, "short", Short, "kinds", new List<object?>(Kinds),
                      "primary", Primary, "icon", Icon);

        public PyDict Schema()
        {
            var d = Describe();
            d["form"] = Form().Cast<object?>().ToList();
            d["checks"] = CheckModules().Select(m => (object?)PyDict.Of("name", m.Name, "title", ProductInterop.TitleOf(m.Mod, m.Name))).ToList();
            d["highlights"] = new List<object?>(HighlightKeys);
            d["ledge"] = LedgeInfo();
            return d;
        }

        /// <summary>Ledges carrying eccentric loads: {"sides", "sign" {side: +1 | -1}, ...} or None.</summary>
        public virtual PyDict? LedgeInfo() => null;

        // ---- small helpers for the products' model code (Python truthiness on JSON values)

        /// <summary>model.get(key, {}) as a dict (None or a non-dict gives an empty dict).</summary>
        protected static PyDict DictOf(PyDict d, string key) => d.Get(key) as PyDict ?? new PyDict();

        /// <summary>Python `(v or d)` as a number.</summary>
        protected static double Or(object? v, double d) => Py.Truthy(v) ? Py.ToDouble(v) : d;

        protected static List<PyDict> RowsAt(PyDict m, string path) => ProductInterop.Rows(GetPath(m, path, L()));

        protected static PyDict Msg(string path, string level, string message, int? row = null)
        {
            var d = PyDict.Of("path", path);
            if (row.HasValue) d["row"] = (long)row.Value;
            d["level"] = level; d["message"] = message;
            return d;
        }
    }
}
