// Port of dt_solver/products/__init__.py.
// Products: each kind of precast member as its own sub-application (as Eriksson Beam's "new project ->
// section type"): starting design, single-column input form, applicable design checks, result highlights
// and input sanity checks.
//
//     ProductRegistry.ListProducts()                  // [{"key", "title", "short", "kinds", "primary", "icon"}, ...]
//     var p = ProductRegistry.Get("double_tee");       // Product
//     var m = p.New(PyDict.Of("span_ft", 60L, "depth_in", 32L));   // JSON model (PyDict) -> JsonInput.FromDict / save as .json
//     ProductRegistry.ForModel(m).Key                  // product of a JSON model (from section.type)
//     ProductRegistry.ForMember(member).Key            // product of a DoubleTee (from shape.kind)
using System.Collections.Generic;
using System.Linq;

namespace PrecastSolver.Products
{
    public static class ProductRegistry
    {
        /// <summary>PRODUCTS, in the launcher's order.</summary>
        public static readonly IReadOnlyList<Product> Products = new List<Product>
        {
            DoubleTeeProduct.Instance, InvertedTeeProduct.Instance, LBeamProduct.Instance, SpandrelProduct.Instance,
            HollowCoreProduct.Instance, StadiumRiserProduct.Instance, PolygonProduct.Instance
        };

        static readonly Dictionary<string, Product> ByKey = Products.ToDictionary(p => p.Key);

        static readonly Dictionary<string, string> Aliases = new Dictionary<string, string>
        {
            ["dt"] = "double_tee", ["double tee"] = "double_tee", ["tee"] = "double_tee", ["single tee"] = "double_tee",
            ["it"] = "inverted_tee", ["inverted tee"] = "inverted_tee", ["t-girder"] = "inverted_tee", ["t_girder"] = "inverted_tee",
            ["tgirder"] = "inverted_tee", ["l beam"] = "l_beam", ["l-girder"] = "l_beam", ["l_girder"] = "l_beam", ["lb"] = "l_beam",
            ["lgirder"] = "l_beam", ["hc"] = "hollow_core", ["hollow core"] = "hollow_core", ["riser"] = "stadium_riser",
            ["stadium riser"] = "stadium_riser", ["custom"] = "polygon"
        };

        public static Product Get(object? key)
        {
            var k = Py.Str(key).Trim();
            if (ByKey.TryGetValue(k, out var p)) return p;
            var lk = k.ToLowerInvariant();
            if (!Aliases.TryGetValue(lk, out var ak)) ak = lk;
            if (ByKey.TryGetValue(ak, out p)) return p;
            // Python: KeyError(f"unknown product {key!r}; ...") -> str() of a KeyError quotes the message
            var msg = $"unknown product {ProductBase.ReprObj(key)}; one of: {string.Join(", ", Products.Select(x => x.Key))}";
            throw new PyKeyError(k, ProductBase.ReprStr(msg));
        }

        public static Product ForKind(string? kind)
        {
            var k = (string.IsNullOrEmpty(kind) ? "double tee" : kind!).ToLowerInvariant();
            foreach (var p in Products)
                if (p.Kinds.Select(x => x.ToLowerInvariant()).Contains(k)) return p;
            if (k == "tee") return DoubleTeeProduct.Instance;
            var msg = $"no product for section kind {ProductBase.ReprObj(kind)}";
            throw new PyKeyError(kind ?? "", ProductBase.ReprStr(msg));
        }

        /// <summary>Product of a DoubleTee member (any shape).</summary>
        public static Product ForMember(DoubleTee member) => ForKind(member.Shape?.Kind);

        /// <summary>Product of a JSON model (dict), from section.type.</summary>
        public static Product ForModel(PyDict model)
        {
            var sec = model.Get("section") as PyDict;
            var t = sec != null && sec.Count > 0 ? sec.Get("type", "double tee") : "double tee";
            return ForKind(t == null ? null : t as string ?? Py.Str(t));
        }

        public static List<PyDict> ListProducts() => Products.Select(p => p.Describe()).ToList();

        public static PyDict New(string key, PyDict? kw = null) => Get(key).New(kw);
    }
}
