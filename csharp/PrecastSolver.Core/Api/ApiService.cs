// Port of dt_solver/gui/server.py (everything except the socket server): the GUI's JSON API and its page / static
// file routes. Handle(method, pathAndQuery, body) reproduces Handler.do_GET / do_POST; the Revit host (WebView2) and
// the tests call it or the endpoint methods directly.
//
// Pages
//   GET  /                          launcher: new design by product, open .ebf / .json, recent designs
//   GET  /app/<product>             the product's design app (inputs, drawings, results)
//   GET  /static/<file>             css / js
// API (JSON)
//   GET  /api/products              products for the launcher
//   GET  /api/product/<key>         product schema: single-column form, applicable checks, highlights
//   GET  /api/product/<key>/template  starting design (JSON model)
//   POST /api/detect                model -> {"product"}
//   POST /api/validate              model -> {"product", "issues": [{path, row, section, level, message}]}
//   POST /api/preview               model -> geometry, strands, bars, section properties, elevation data
//   POST /api/analyze               model -> verdict, governing check, checks with utilization, highlights,
//                                   curves along the member, stages, extras, report text
//   POST /api/loadtable             {model, spans, sdl_plf, class_u} -> allowable live load rows
//   POST /api/open?name=<file>      raw .ebf or .json bytes -> {"product", "model"}
//   POST /api/import_ebf            raw .ebf bytes -> model (kept for scripts)
//   GET  /api/templates, /api/template?name=..   (kept for scripts) starting designs by name
//
// The endpoint methods return the value already passed through Clean (inf / nan -> null, tuples -> lists), as the
// Python sends it (json.dumps(clean(body))), so the golden files compare directly.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using PrecastSolver.Checks;
using PrecastSolver.Products;

namespace PrecastSolver.Api
{
    public sealed class ApiResponse
    {
        public int Status;
        public string ContentType = "application/json";
        public byte[] Body = new byte[0];

        public string Text => new UTF8Encoding(false).GetString(Body);
    }

    public static class ApiService
    {
        static readonly Dictionary<string, string> Static = new Dictionary<string, string>
        {
            [".css"] = "text/css; charset=utf-8", [".js"] = "text/javascript; charset=utf-8", [".svg"] = "image/svg+xml",
            [".html"] = "text/html; charset=utf-8", [".png"] = "image/png", [".ico"] = "image/x-icon",
        };

        /// <summary>TEMPLATES: product title -> product key (starting designs).</summary>
        static PyDict Templates()
        {
            var d = new PyDict();
            foreach (var p in ProductRegistry.Products) d[p.Title] = p.Key;
            return d;
        }

        /// <summary>JSON-safe: inf/nan -> None, tuples -> lists.</summary>
        public static object? Clean(object? o)
        {
            switch (o)
            {
                case null: return null;
                case double d: return Report.IsFinite(d) ? (object)d : null;
                case float f: return Report.IsFinite(f) ? (object)(double)f : null;
                case string _: case bool _: case int _: case long _: case decimal _: return o;
                case IPyJson pj: return Clean(pj.ToPy());
                case PyDict pd:
                    {
                        var n = new PyDict();
                        foreach (var kv in pd) n[kv.Key] = Clean(kv.Value);
                        return n;
                    }
                case IDictionary dict:
                    {
                        var n = new PyDict();
                        foreach (DictionaryEntry e in dict) n[Convert.ToString(e.Key, CultureInfo.InvariantCulture)!] = Clean(e.Value);
                        return n;
                    }
                case object vt when vt.GetType().IsValueType && vt.GetType().FullName!.StartsWith("System.ValueTuple`"):
                    {
                        var l = new List<object?>();
                        foreach (var fi in vt.GetType().GetFields()) l.Add(Clean(fi.GetValue(vt)));
                        return l;
                    }
                case IEnumerable e2:
                    {
                        var l = new List<object?>();
                        foreach (var x in e2) l.Add(Clean(x));
                        return l;
                    }
                default: return o;
            }
        }

        static PyDict CleanDict(object? o) => (PyDict)Clean(o)!;

        public static PyDict Template(string name)
        {
            var t = Templates();
            var p = ProductRegistry.Get(t.Get(name, name) is string k ? k : name);
            return CleanDict(p.Template());
        }

        static PyDict PropsDict(Props p) =>
            new PyDict { ["A"] = p.A, ["yb"] = p.Yb, ["I"] = p.I, ["H"] = p.H, ["Sb"] = p.Sb, ["St"] = p.St };

        // ---------------------------------------------------------------- preview (drawings)

        static PyDict Elevation(DoubleTee dt, DoubleTeeSolver s, PyDict model)
        {
            var L = dt.Length;
            var tops = new List<double>();
            foreach (var poly in s.TopPolys)
                foreach (var q in Report.Pairs(poly)) tops.Add(q.Item2);
            var output = new PyDict
            {
                ["L"] = L, ["H"] = s.Geom.Ymax, ["H_total"] = Py.Max(new[] { s.Geom.Ymax }.Concat(tops)), ["ymin"] = s.Geom.Ymin,
                ["bearings"] = new List<object?> { dt.BearingStart, L - dt.BearingEnd }, ["bearing_length"] = dt.BearingLength,
                ["topping"] = tops.Count > 0 ? Py.Max(tops) - s.Geom.Ymax : 0.0, ["lifts"] = new PyDict(),
            };
            var lifts = output.Dict("lifts");
            foreach (var (k, h) in new[] { ("stripping", dt.Stripping), ("transportation", dt.Transportation), ("erection", dt.Erection) })
            {
                if (h.Include)
                    lifts[k] = new List<object?> { h.LeftLift, L - h.RightLift };
            }
            // group the strands by (y, debond start, debond end, profile), counting them (first key kept)
            var keys = new List<string>();
            var first = new Dictionary<string, (double y, double ds, double de, List<(double, double)>? prof)>();
            var count = new Dictionary<string, int>();
            foreach (var q in dt.Strands)
            {
                var y = Py.Round(q.Y, 3);
                var ds = Py.Round(q.DebondStart, 2);
                var de = Py.Round(q.DebondEnd, 2);
                List<(double, double)>? prof = null;
                if (Report.HasProfile(q.Profile))
                    prof = Report.Pairs(q.Profile).Select(t => (Py.Round(t.Item1, 2), Py.Round(t.Item2, 3))).ToList();
                // tuple equality: -0.0 == 0.0 in Python, so the key uses v + 0.0
                var key = string.Join("|", new[] { y, ds, de }.Select(v => Py.Str(v + 0.0)))
                          + "|" + (prof == null ? "None" : string.Join(";", prof.Select(t => Py.Str(t.Item1 + 0.0) + "," + Py.Str(t.Item2 + 0.0))));
                if (!count.ContainsKey(key))
                {
                    keys.Add(key);
                    first[key] = (y, ds, de, prof);
                    count[key] = 0;
                }
                count[key] += 1;
            }
            output["strands"] = keys.Select(k => (object?)new PyDict
            {
                ["y"] = first[k].y, ["ds"] = first[k].ds, ["de"] = first[k].de,
                ["profile"] = first[k].prof != null && first[k].prof!.Count > 0
                    ? first[k].prof!.Select(t => (object?)new List<object?> { t.Item1, t.Item2 }).ToList() : null,
                ["n"] = (long)count[k],
            }).ToList();
            output["bars"] = dt.Bars.Select(b => (object?)new PyDict { ["y"] = b.Y, ["x0"] = b.Start, ["x1"] = b.End, ["kind"] = b.Kind }).ToList();
            var zones = new List<object?>();
            foreach (var z in dt.StirrupZones)
            {
                zones.Add(new PyDict { ["x0"] = z.Start, ["x1"] = z.Start + z.Length, ["s"] = z.Spacing });
                if (z.Symmetric)
                    zones.Add(new PyDict { ["x0"] = L - z.Start - z.Length, ["x1"] = L - z.Start, ["s"] = z.Spacing });
            }
            output["stirrups"] = zones;
            output["lines"] = dt.LineLoads.Select(ll => (object?)new PyDict
            {
                ["x0"] = ll.Start, ["x1"] = ll.End, ["w0"] = SumValues(ll.WStart) * 12,
                ["w1"] = SumValues(Py.Truthy(ll.WEnd) ? ll.WEnd : ll.WStart) * 12, ["ecc"] = ll.EccStart,
                ["cases"] = Report.Items(ll.WStart).Where(kv => Py.Truthy(kv.Value)).Select(kv => kv.Key)
                                  .OrderBy(k => k, StringComparer.Ordinal).Select(k => (object?)k).ToList(),
            }).ToList();
            output["points"] = dt.PointLoads.Select(p => (object?)new PyDict { ["x"] = p.X, ["P"] = SumValues(p.P) / 1000, ["ecc"] = p.Ecc }).ToList();
            output["moments"] = dt.PointMoments.Select(m => (object?)new PyDict { ["x"] = m.X }).ToList();
            output["extras"] = ExtrasDrawing(dt);
            return output;
        }

        static double SumValues(object? d) => Py.Sum(Report.Values(d).Select(Py.ToDouble));

        static PyDict Flat(object? d, string prefix = "")
        {
            var output = new PyDict();
            foreach (var kv in Report.Items(d))
            {
                if (kv.Value is PyDict || kv.Value is IDictionary)
                    output.Update(Flat(kv.Value, prefix + kv.Key + "."));
                else
                    output[prefix + kv.Key] = kv.Value;
            }
            return output;
        }

        /// <summary>Shapes for the elevation from the check modules: a module may define elevation(opts, member) -> list of
        /// {"type": "notch", "end": "start" | "end", "length", "depth"} (in); otherwise daps are guessed from the
        /// option names (length / depth per end).</summary>
        static List<object?> ExtrasDrawing(DoubleTee dt)
        {
            // PY-NOTE: no Python check module defines elevation(), so only the dap guess below is ported.
            var shapes = new List<object?>();
            foreach (var (name, mod) in CheckModules.Modules())
            {
                var opts = ExtraOpts(dt, name);
                if (opts == null)
                    continue;
                if (name != "dap")
                    continue;
                PyDict flat;
                try
                {
                    flat = Flat(mod.ToDict(opts));
                }
                catch (Exception)
                {
                    continue;
                }
                var num = new PyDict();
                foreach (var kv in flat)
                    if (Py.IsNumber(kv.Value)) num[kv.Key] = kv.Value;
                bool both = !num.Keys.Any(k => Regex.IsMatch(k, "(end|right)"));
                foreach (var (end, pat) in new[] { ("start", "(start|left)"), ("end", "(end|right)") })
                {
                    if (flat.Get(end + ".dapped") is bool b && b == false)
                        continue;
                    double? Pick(string rx)
                    {
                        foreach (var kv in num)
                        {
                            var k = kv.Key;
                            if (Regex.IsMatch(k, rx) && !k.Contains("bear") && (both || Regex.IsMatch(k, pat)))
                                return Py.ToDouble(kv.Value) * (k.EndsWith("_ft") ? 12.0 : 1.0);
                        }
                        return null;
                    }
                    double? ln = Pick("length|extension"), dp = Pick("depth|height");
                    if (ln.HasValue && ln.Value != 0 && dp.HasValue && dp.Value != 0)
                        shapes.Add(new PyDict { ["type"] = "notch", ["end"] = end, ["length"] = ln.Value, ["depth"] = dp.Value });
                }
            }
            return shapes;
        }

        /// <summary>dt.extras.get(name)</summary>
        static object? ExtraOpts(DoubleTee dt, string name)
        {
            foreach (var kv in Report.Items(dt.Extras))
                if (kv.Key == name) return kv.Value;
            return null;
        }

        public static PyDict Preview(PyDict model)
        {
            var dt = JsonInput.FromDict(model);
            var s = new DoubleTeeSolver(dt, new List<double> { 0.5 });
            var g = s.Geom;
            var output = new PyDict
            {
                ["solids"] = g.Solids, ["voids"] = g.Voids, ["shear"] = g.Shear, ["topping"] = s.TopPolys,
                ["strands"] = dt.Strands.Select(q => (object?)new PyDict
                {
                    ["x"] = q.X, ["y"] = q.Y, ["area"] = q.Area, ["debonded"] = q.DebondStart != 0 || q.DebondEnd != 0,
                    ["pull"] = q.Pull ?? dt.StrandSteel.Pull,
                    ["y_mid"] = Report.HasProfile(q.Profile) ? (object?)q.YAt(dt.Length / 2) : null,
                }).ToList(),
                ["bars"] = dt.Bars.Select(b => (object?)new PyDict { ["x"] = b.X, ["y"] = b.Y, ["area"] = b.Area, ["kind"] = b.Kind }).ToList(),
                ["props"] = new PyDict
                {
                    ["precast gross"] = PropsDict(s.NcGross), ["precast transformed"] = PropsDict(s.Nc),
                    ["composite gross"] = PropsDict(s.CompGross), ["composite transformed"] = PropsDict(s.Comp),
                },
                ["aps"] = dt.Aps, ["self_weight_plf"] = s.WSw * 12, ["topping_plf"] = s.WTop * 12, ["vs"] = s.VsRatio,
                ["kind"] = dt.Shape.Kind, ["describe"] = dt.Shape.Describe(), ["depth"] = g.H,
                ["elevation"] = Elevation(dt, s, model), ["warnings"] = dt.Warnings,
                ["load_width_ft"] = LoadWidth(model),
            };
            return CleanDict(output);
        }

        static object? LoadWidth(PyDict model)
        {
            try
            {
                return Loads.LoadWidthFt(model);
            }
            catch (Exception)
            {
                return null;
            }
        }

        // ---------------------------------------------------------------- analysis

        public static PyDict Analyze(PyDict model)
        {
            var dt = JsonInput.FromDict(model);
            var prod = ProductRegistry.ForMember(dt);
            var s = new DoubleTeeSolver(dt);
            // report rows at the named locations (supports, h/2, transfer, harp and load points, user points)
            var named = Stations.NamedLocations(dt, s.H);
            // s.xr = stations(dt, s.H): Xr has a private setter, so the list is replaced in place
            var stationsXr = Stations.StationsValue(dt, s.H);
            s.Xr.Clear();
            s.Xr.AddRange(stationsXr);
            var res = s.Run();
            var ip = Report.Stage(res, "inplace");
            var strength = Report.RowLists(ip.Strength);
            var cap = Report.Rows(ip.Capacity);
            var combos = Report.RowLists(ip.Combos);
            var xr = s.Xr.ToList();
            int n = xr.Count;
            var range = Enumerable.Range(0, n).ToList();
            var curves = new PyDict
            {
                ["x_ft"] = xr.Select(r => (object?)(r * s.L / 12)).ToList(),
                ["xr"] = xr.Select(r => (object?)r).ToList(),
            };
            List<object?> Curve(Func<int, object?> f) => range.Select(f).ToList();
            curves["Mu"] = Curve(j => Py.Max(strength.Select(rows => rows[j].D("Mu"))) / 12000);
            curves["Mu_min"] = Curve(j => Py.Min(strength.Select(rows => rows[j].D("Mu"))) / 12000);
            curves["phiMn"] = Curve(j => cap[j].D("phiMn") / 12000);
            curves["phiMn_neg"] = Curve(j => cap[j].Has("phiMn_neg") ? (object?)(cap[j].D("phiMn_neg") / 12000) : null);
            curves["Vu"] = Curve(j => Py.Max(strength.Select(rows => Math.Abs(rows[j].D("Vu")))) / 1000);
            curves["phiVn"] = Curve(j => Py.Min(strength.Select(rows => rows[j].D("phiVn"))) / 1000);
            curves["Tu"] = Curve(j => Py.Max(strength.Select(rows => Math.Abs(rows[j].D("Tu", 0.0)))) / 12000);
            curves["Vs_req"] = Curve(j => Py.Max(strength.Select(rows => rows[j].D("Vs_req"))) / 1000);
            curves["Av_req"] = Curve(j => Py.Max(strength.Select(rows => Math.Max(rows[j].D("Av_req_per_in", 0.0), rows[j].D("Av_min_per_in", 0.0)))) * 12);
            curves["Av_prov"] = Curve(j => Py.Min(strength.Select(rows => rows[j].D("Av_prov_per_in", 0.0))) * 12);
            curves["f_bot"] = Curve(j => Py.Max(combos.Select(rows => rows[j].D("f_bot"))));
            curves["f_top"] = Curve(j => Py.Min(combos.Select(rows => rows[j].D("f_top"))));
            curves["P"] = Curve(j => combos[0][j].D("P") / 1000);
            curves["fse"] = Curve(j => combos[0][j].D("fse") / 1000);
            var stages = new PyDict();
            foreach (var key in new[] { "transfer", "stripping", "transportation", "erection", "construction" })
            {
                if (res.Has(key))
                {
                    var st = Report.Stage(res, key);
                    var pts = Report.Rows(st.Points);
                    stages[key] = new PyDict
                    {
                        ["summary"] = st.Summary, ["messages"] = st.Messages,
                        ["f_bot"] = pts.Select(p => p["f_bot"]).ToList(), ["f_top"] = pts.Select(p => p["f_top"]).ToList(),
                        ["t_lim"] = pts.Select(p => p["tension_limit"]).ToList(),
                        ["c_lim"] = pts.Select(p => (object?)(-p.D("compression_limit"))).ToList(),
                        ["M"] = pts.Select(p => (object?)(p.D("M") / 12000)).ToList(),
                    };
                }
            }
            var sm = ip.Summary.Copy();
            sm["per_foot"] = s.PerFoot;
            var summ = Results.Summarize(prod, dt, s, res);
            var titles = new PyDict();
            foreach (var (name, mod) in CheckModules.Modules()) titles[name] = mod.Title ?? name;
            var warnings = new List<object?>(dt.Warnings.Cast<object?>());
            var extras = res.Get("extras");
            foreach (var kv in Report.Items(Py.Truthy(extras) ? extras : null))
            {
                if (!(kv.Value is PyDict v))
                    continue;
                foreach (var wo in v.Get("warnings", (object?)new List<object?>()) as IEnumerable ?? new List<object?>())
                {
                    var w = Py.Str(wo);
                    if (dt.Warnings.Contains(w))
                        continue;
                    var title = Py.Str(titles.Get(kv.Key, kv.Key));
                    var cut = title.IndexOf(" (", StringComparison.Ordinal);
                    warnings.Add($"{(cut >= 0 ? title.Substring(0, cut) : title)}: {w}");
                }
            }
            var messages = new List<object?>();
            foreach (var kv in res)
                if (kv.Key != "extras")
                    messages.AddRange(((StageResult)kv.Value!).Messages.Cast<object?>());
            var output = new PyDict
            {
                ["product"] = prod.Key, ["summary"] = sm, ["pass"] = summ["pass"], ["verdict"] = summ["verdict"],
                ["required"] = summ["required"], ["governing"] = summ["governing"],
                ["checks"] = summ["checks"], ["highlights"] = summ["highlights"],
                ["warnings"] = warnings,
                ["messages"] = messages,
                ["extras"] = res.Has("extras") ? res["extras"] : new PyDict(), ["extras_titles"] = titles,
                ["curves"] = curves, ["stages"] = stages, ["locations"] = Stations.LocationTable(dt, s, res, named),
                ["topped"] = s.HasTopping, ["span_ft"] = dt.Span / 12,
                ["service_limits"] = new PyDict
                {
                    ["class_u"] = sm["class_u_limit_psi"], ["class_t"] = sm["class_t_limit_psi"],
                    ["comp"] = -sm.D("fc_total_limit_psi"),
                },
                ["report"] = Report.TextReport(dt, s, res),
            };
            return CleanDict(output);
        }

        public static object LoadTable(PyDict body)
        {
            var dt = JsonInput.FromDict(AsModel(body["model"]));
            var spansO = body.Get("spans");
            var spans = Py.Truthy(spansO) ? ((IEnumerable)spansO!).Cast<object?>().ToList() : new List<object?>();
            var sdl = body.Get("sdl_plf");
            return Clean(LoadTables.LoadTable(dt, spans, sdl == null ? (double?)null : Py.ToDouble(sdl),
                allowClassT: !Py.Truthy(body.Get("class_u", (object?)false))))!;
        }

        // ---------------------------------------------------------------- validation

        static PyDict SectionIndex(IEnumerable<PyDict> form)
        {
            var idx = new PyDict();
            foreach (var sec in form)
                foreach (var fo in (IEnumerable)sec["fields"]!)
                {
                    var f = (PyDict)fo!;
                    if (Py.Truthy(f.Get("path")))
                        idx[Py.Str(f["path"])] = sec["id"];
                }
            return idx;
        }

        static object? SectionFor(string? path, PyDict idx)
        {
            if (string.IsNullOrEmpty(path))
                return null;
            if (idx.Has(path!))
                return idx[path!];
            (string p, object? sid)? best = null;
            foreach (var kv in idx)
            {
                var p = kv.Key;
                if (path!.StartsWith(p + ".", StringComparison.Ordinal) || p.StartsWith(path + ".", StringComparison.Ordinal))
                {
                    if (best == null || p.Length > best.Value.p.Length)
                        best = (p, kv.Value);
                }
            }
            return best?.sid;
        }

        /// <summary>Expanded bar index (json_input.mild_from_dict order: bars, groups, mesh, wires) -> (table path, row).</summary>
        static (string path, int? row) MildSource(PyDict model, int i)
        {
            var mo = model.Get("mild", (object?)new PyDict());
            var m = Py.Truthy(mo) ? (PyDict)mo! : new PyDict();
            foreach (var key in new[] { "bars", "groups", "mesh", "wires" })
            {
                var lo = m.Get(key, (object?)new List<object?>());
                var list = Py.Truthy(lo) ? ((IEnumerable)lo!).Cast<object?>().ToList() : new List<object?>();
                for (int r = 0; r < list.Count; r++)
                {
                    var q = list[r];
                    int n;
                    try
                    {
                        n = JsonInput.MildFromDict(new PyDict { [key] = new List<object?> { q } }, Py.ToDouble(model.Get("length_ft", (object?)0L)) * 12.0, null).Count;
                    }
                    catch (Exception)
                    {
                        n = 1;
                    }
                    if (i < n)
                        return ("mild." + key, r);
                    i -= n;
                }
            }
            return ("mild.bars", null);
        }

        /// <summary>Input problems of the dapped-end check found before the analysis (the support beyond the nib).</summary>
        static List<PyDict> DapWarnings(PyDict model)
        {
            var output = new List<PyDict>();
            var exs = model.Get("extras");
            var ex = (Py.Truthy(exs) ? (PyDict)exs! : new PyDict()).Get("dap") as PyDict;
            if (ex == null || ex.Count == 0 || (ex.Get("enabled") is bool en && en == false))
                return output;
            var bo = model.Get("bearing", (object?)new PyDict());
            var b = Py.Truthy(bo) ? (PyDict)bo! : new PyDict();
            foreach (var (side, key) in new[] { ("start", "start_in"), ("end", "end_in") })
            {
                var eo = ex.Get(side);
                var e = Py.Truthy(eo) ? (PyDict)eo! : new PyDict();
                var bv = b.Get(key);
                double bval = Py.Truthy(bv) ? Py.ToDouble(bv) : 0.0;
                if (Py.Truthy(e.Get("dapped", (object?)true)) && e.Get("length_in") != null && bval > e.D("length_in") + 1e-9)
                    output.Add(new PyDict
                    {
                        ["level"] = "warning", ["path"] = $"extras.dap.{side}.length_in",
                        ["message"] = $"{side} dap: the support ({Py.F(bv, "g")} in from the end) is beyond the "
                                      + $"{Py.F(e["length_in"], "g")} in dap, so the nib does not carry the reaction",
                    });
            }
            return output;
        }

        public static PyDict ValidateModel(PyDict model)
        {
            Product prod;
            try
            {
                prod = ProductRegistry.ForModel(model);
            }
            catch (PyKeyError e)
            {
                return CleanDict(new PyDict
                {
                    ["product"] = null,
                    ["issues"] = new List<object?> { new PyDict { ["level"] = "error", ["message"] = e.Message, ["path"] = "section", ["section"] = null } },
                });
            }
            var issues = new List<PyDict>();
            try
            {
                var dt = JsonInput.FromDict(model);
                foreach (var w in Validation.Validate(dt))
                    issues.Add(new PyDict { ["level"] = w.StartsWith("release limits", StringComparison.Ordinal) ? "info" : "warning", ["message"] = w });
            }
            catch (PyKeyError e)
            {
                issues.Add(new PyDict { ["level"] = "error", ["message"] = $"missing value: {e.Key}", ["key"] = e.Key });
            }
            catch (PyException e) when (e is PyValueError || e is PyTypeError || e is PyZeroDivisionError || e is PyIndexError || e is PyAttributeError)
            {
                issues.Add(new PyDict { ["level"] = "error", ["message"] = e.Message });
            }
            catch (Exception e) when (e is InvalidCastException || e is NullReferenceException || e is ArgumentOutOfRangeException
                                      || e is IndexOutOfRangeException || e is FormatException || e is DivideByZeroException)
            {
                // C# runtime errors standing in for Python's TypeError / AttributeError / IndexError / ValueError
                issues.Add(new PyDict { ["level"] = "error", ["message"] = e.Message });
            }
            foreach (var it in issues)
            {
                var (path, row) = ProductBase.PathForMessage(Py.Str(it["message"]));
                if (path == null && Py.Truthy(it.Get("key")))
                    path = TableWithColumn(prod, Py.Str(it["key"]));
                if (path == "mild.bars" && row != null)
                    (path, row) = MildSource(model, row.Value);
                it["path"] = path;
                it["row"] = row.HasValue ? (object?)(long)row.Value : null;
            }
            issues.AddRange(DapWarnings(model));
            try
            {
                foreach (var x in prod.Validate(model)) issues.Add(x);
            }
            catch (Exception e)   // a product hook must never break the GUI
            {
                issues.Add(new PyDict { ["level"] = "warning", ["message"] = $"product check failed: {e.Message}" });
            }
            var idx = SectionIndex(prod.Form());
            foreach (var it in issues)
            {
                it.SetDefault("row", null);
                it["section"] = SectionFor(it.Get("path") as string, idx);
            }
            return CleanDict(new PyDict { ["product"] = prod.Key, ["issues"] = issues });
        }

        static string? TableWithColumn(Product prod, string key)
        {
            foreach (var sec in prod.Form())
                foreach (var fo in (IEnumerable)sec["fields"]!)
                {
                    var f = (PyDict)fo!;
                    if (Py.Str(f.Get("type")) == "table" && ((IEnumerable)f["columns"]!).Cast<PyDict>().Any(c => Py.Str(c["key"]) == key))
                        return Py.Str(f["path"]);
                }
            return null;
        }

        // ---------------------------------------------------------------- products

        public static object ListProducts() => Clean(ProductRegistry.ListProducts())!;

        public static object ProductSchema(string key) => Clean(ProductRegistry.Get(key).Schema())!;

        public static object ProductTemplate(string key) => Clean(ProductRegistry.Get(key).Template())!;

        public static object Detect(PyDict model) => new PyDict { ["product"] = ProductRegistry.ForModel(model).Key };

        // ---------------------------------------------------------------- files

        public static PyDict ImportEbf(byte[] raw) => JsonInput.ToDict(EbfImport.LoadEbfBytes(raw));

        /// <summary>Any JSON design (shorthand such as strands.rows_in, debond, lift_in, mild groups) -> the explicit form the
        /// GUI edits, every value filled in; name, source and switched-off checks are kept.</summary>
        public static PyDict Canonical(PyDict model)
        {
            var output = JsonInput.ToDict(JsonInput.FromDict(model));
            foreach (var k in new[] { "name", "source" })
                if (model.Has(k))
                    output[k] = model[k];
            var off = new PyDict();
            var ex = model.Get("extras");
            foreach (var kv in Report.Items(Py.Truthy(ex) ? ex : null))
                if (kv.Value is PyDict v && v.Get("enabled") is bool b && b == false)
                    off[kv.Key] = v;
            if (off.Count > 0)
                ((PyDict)output.SetDefault("extras", new PyDict())!).Update(off);
            return output;
        }

        static bool IsAsciiSpace(byte b) => b == (byte)' ' || b == (byte)'\t' || b == (byte)'\n' || b == (byte)'\r' || b == 0x0b || b == 0x0c;

        public static object OpenFile(byte[] raw, string name = "")
        {
            name ??= "";
            int i = 0;
            while (i < raw.Length && IsAsciiSpace(raw[i])) i++;
            bool looksJson = i < raw.Length && (raw[i] == (byte)'{' || raw[i] == 0xEF);
            PyDict model;
            if (name.ToLowerInvariant().EndsWith(".json", StringComparison.Ordinal) || looksJson)
            {
                // raw.decode("utf-8-sig")
                var text = new UTF8Encoding(false, true).GetString(raw);
                if (text.Length > 0 && text[0] == (char)0xFEFF) text = text.Substring(1);
                model = Canonical(AsModel(PyJson.Loads(text)));
            }
            else
            {
                model = ImportEbf(raw);
                if (name.Length > 0)
                    model["name"] = Regex.Replace(Basename(name), @"\.ebf$", "", RegexOptions.IgnoreCase);
            }
            var prod = ProductRegistry.ForModel(model);
            return Clean(new PyDict { ["product"] = prod.Key, ["model"] = prod.Normalize(model) })!;
        }

        /// <summary>os.path.basename (Windows: both separators).</summary>
        static string Basename(string p)
        {
            int k = p.LastIndexOfAny(new[] { '/', '\\' });
            return k >= 0 ? p.Substring(k + 1) : p;
        }

        static PyDict AsModel(object? o)
        {
            if (o is PyDict d) return d;
            throw new PyAttributeError($"'{Py.PyTypeName(o)}' object has no attribute 'get'");
        }

        // ---------------------------------------------------------------- HTTP routing (Handler.do_GET / do_POST)

        static ApiResponse Send(int code, object? body, string ctype = "application/json")
        {
            var data = body as byte[] ?? new UTF8Encoding(false).GetBytes(PyJson.Dumps(Clean(body)));
            return new ApiResponse { Status = code, ContentType = ctype, Body = data };
        }

        static ApiResponse? Resource(string logicalName, string ctype)
        {
            var asm = typeof(ApiService).Assembly;
            // os.path.isfile on Windows is case-insensitive
            var res = asm.GetManifestResourceNames().FirstOrDefault(n => string.Equals(n, logicalName, StringComparison.OrdinalIgnoreCase));
            if (res == null) return null;
            using (var s = asm.GetManifestResourceStream(res)!)
            using (var ms = new MemoryStream())
            {
                s.CopyTo(ms);
                return Send(200, ms.ToArray(), ctype);
            }
        }

        /// <summary>Python type name of an exception, for "Type: message" bodies.</summary>
        public static string ErrorType(Exception e)
        {
            switch (e)
            {
                case PyException pe: return pe.PyType;
                case KeyNotFoundException _: return "KeyError";
                case InvalidCastException _: return "TypeError";
                case NullReferenceException _: return "AttributeError";
                case DivideByZeroException _: return "ZeroDivisionError";
                case ArgumentOutOfRangeException _: case IndexOutOfRangeException _: return "IndexError";
                case FormatException _: return "ValueError";
                case IOException _: return "OSError";
                case DecoderFallbackException _: return "UnicodeDecodeError";
                default: return e.GetType().Name;
            }
        }

        static string ErrorText(Exception e) => $"{ErrorType(e)}: {e.Message}";

        /// <summary>urlparse: (path, query); the fragment and ;params of the last segment are dropped.</summary>
        static (string path, string query) UrlParse(string url)
        {
            var u = url ?? "";
            int h = u.IndexOf('#');
            if (h >= 0) u = u.Substring(0, h);
            string query = "";
            int q = u.IndexOf('?');
            if (q >= 0) { query = u.Substring(q + 1); u = u.Substring(0, q); }
            int slash = u.LastIndexOf('/');
            int semi = u.IndexOf(';', slash < 0 ? 0 : slash);
            if (semi >= 0) u = u.Substring(0, semi);
            return (u, query);
        }

        /// <summary>urllib.parse.unquote (UTF-8, invalid sequences replaced).</summary>
        static string Unquote(string s, bool plus = false)
        {
            if (plus) s = s.Replace('+', ' ');
            if (s.IndexOf('%') < 0) return s;
            var bytes = new List<byte>();
            var sb = new StringBuilder();
            void Flush()
            {
                if (bytes.Count == 0) return;
                sb.Append(Encoding.UTF8.GetString(bytes.ToArray()));
                bytes.Clear();
            }
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '%' && i + 2 < s.Length && IsHex(s[i + 1]) && IsHex(s[i + 2]))
                {
                    bytes.Add(Convert.ToByte(s.Substring(i + 1, 2), 16));
                    i += 2;
                    continue;
                }
                Flush();
                sb.Append(s[i]);
            }
            Flush();
            return sb.ToString();
        }

        static bool IsHex(char c) => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');

        /// <summary>parse_qs(query).get(key, [fallback])[0] (blank values dropped, as Python's default).</summary>
        static string QueryParam(string query, string key, string fallback)
        {
            foreach (var part in query.Split('&'))
            {
                if (part.Length == 0) continue;
                int eq = part.IndexOf('=');
                if (eq < 0) continue;   // strict_parsing=False: a field without '=' is ignored (blank)
                var k = Unquote(part.Substring(0, eq), true);
                var v = Unquote(part.Substring(eq + 1), true);
                if (k == key && v.Length > 0) return v;
            }
            return fallback;
        }

        /// <summary>os.path.splitext(name)[1]: the extension, leading dots of the name not counted.</summary>
        static string SplitExt(string name)
        {
            int dot = name.LastIndexOf('.');
            if (dot <= 0) return "";
            for (int k = 0; k < dot; k++)
                if (name[k] != '.') return name.Substring(dot);
            return "";
        }

        /// <summary>Every route of Handler.do_GET / do_POST: status, content type and body as the Python server sends them.</summary>
        public static ApiResponse Handle(string method, string pathAndQuery, byte[]? body)
        {
            if (string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase))
                return DoGet(pathAndQuery);
            if (string.Equals(method, "POST", StringComparison.OrdinalIgnoreCase))
                return DoPost(pathAndQuery, body ?? new byte[0]);
            // BaseHTTPRequestHandler: no do_<METHOD> -> 501
            return Send(501, Encoding.UTF8.GetBytes($"Unsupported method ({Py.Repr(method)})"), "text/html;charset=utf-8");
        }

        static ApiResponse DoGet(string url)
        {
            var (rawPath, query) = UrlParse(url);
            var p = Unquote(rawPath);
            try
            {
                if (p == "/" || p == "/index.html")
                    return Resource("Gui/home.html", Static[".html"]) ?? throw new FileNotFoundException("home.html");
                if (p.StartsWith("/app/", StringComparison.Ordinal))
                {
                    ProductRegistry.Get(p.Substring(5).Trim('/'));
                    return Resource("Gui/app.html", Static[".html"]) ?? throw new FileNotFoundException("app.html");
                }
                if (p.StartsWith("/static/", StringComparison.Ordinal))
                {
                    var name = Basename(p);
                    var ext = SplitExt(name).ToLowerInvariant();
                    if (Static.ContainsKey(ext) && name.Length > 0)
                    {
                        var r = Resource("Gui/static/" + name, Static[ext]);
                        if (r != null) return r;
                    }
                    return Send(404, new PyDict { ["error"] = "not found" });
                }
                if (p == "/api/products")
                    return Send(200, ProductRegistry.ListProducts());
                var m = Regex.Match(p, @"^/api/product/([\w-]+)(/template)?$");
                if (m.Success)
                {
                    var prod = ProductRegistry.Get(m.Groups[1].Value);
                    return Send(200, m.Groups[2].Success ? (object)prod.Template() : prod.Schema());
                }
                if (p == "/api/templates")
                    return Send(200, Templates().Keys.ToList());
                if (p == "/api/template")
                {
                    var name = QueryParam(query, "name", Templates().Keys.First());
                    return Send(200, Template(name));
                }
            }
            catch (Exception e) when (e is PyKeyError || e is KeyNotFoundException)
            {
                return Send(404, new PyDict { ["error"] = e.Message });
            }
            catch (Exception e)
            {
                return Send(400, new PyDict { ["error"] = ErrorText(e) });
            }
            return Send(404, new PyDict { ["error"] = "not found" });
        }

        static ApiResponse DoPost(string url, byte[] raw)
        {
            var (path, query) = UrlParse(url);
            try
            {
                if (path == "/api/import_ebf")
                    return Send(200, ImportEbf(raw));
                if (path == "/api/open")
                    return Send(200, OpenFile(raw, QueryParam(query, "name", "")));
                var body = PyJson.Loads(raw.Length > 0 ? raw : Encoding.UTF8.GetBytes("{}"));
                if (path == "/api/detect")
                    return Send(200, Detect(AsModel(body)));
                if (path == "/api/validate")
                    return Send(200, ValidateModel(AsModel(body)));
                if (path == "/api/preview")
                    return Send(200, Preview(AsModel(body)));
                if (path == "/api/analyze")
                    return Send(200, Analyze(AsModel(body)));
                if (path == "/api/loadtable")
                    return Send(200, LoadTable(AsModel(body)));
                return Send(404, new PyDict { ["error"] = "not found" });
            }
            catch (Exception e)
            {
                return Send(400, new PyDict { ["error"] = ErrorText(e), ["trace"] = e.ToString() });
            }
        }
    }
}
