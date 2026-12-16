using System.Collections.Generic;
using System.Text;
using PrecastSolver;
using PrecastSolver.Api;
using Xunit;

namespace PrecastSolver.Tests.Api
{
    /// <summary>ApiService.Handle: the routing, status codes, content types and error bodies of dt_solver/gui/server.py's Handler.</summary>
    public class ApiHandleTests
    {
        static ApiResponse Get(string path) => ApiService.Handle("GET", path, null);
        static ApiResponse Post(string path, string body) => ApiService.Handle("POST", path, Encoding.UTF8.GetBytes(body));
        static PyDict Json(ApiResponse r) => PyJson.LoadsDict(r.Text);

        [Fact]
        public void UnknownGetRouteIs404NotFound()
        {
            var r = Get("/nothing/here");
            Assert.Equal(404, r.Status);
            Assert.Equal("application/json", r.ContentType);
            Assert.Equal("{\"error\": \"not found\"}", r.Text);
        }

        [Fact]
        public void UnknownPostRouteIs404NotFound()
        {
            var r = Post("/api/nothing", "{}");
            Assert.Equal(404, r.Status);
            Assert.Equal("{\"error\": \"not found\"}", r.Text);
        }

        [Theory]
        [InlineData("/")]
        [InlineData("/index.html")]
        public void HomePageIsServed(string path)
        {
            var r = Get(path);
            Assert.Equal(200, r.Status);
            Assert.Equal("text/html; charset=utf-8", r.ContentType);
            Assert.Contains("<", r.Text);
        }

        [Fact]
        public void AppPageNeedsAKnownProduct()
        {
            var ok = Get("/app/double_tee");
            Assert.Equal(200, ok.Status);
            Assert.Equal("text/html; charset=utf-8", ok.ContentType);
            var bad = Get("/app/no_such_product");
            Assert.Equal(404, bad.Status);
            Assert.Contains("unknown product", Json(bad).S("error"));
        }

        [Theory]
        [InlineData("/static/style.css", "text/css; charset=utf-8")]
        [InlineData("/static/app.js", "text/javascript; charset=utf-8")]
        [InlineData("/static/common.js", "text/javascript; charset=utf-8")]
        [InlineData("/static/home.js", "text/javascript; charset=utf-8")]
        public void StaticFilesAreServedWithTheirContentType(string path, string ctype)
        {
            var r = Get(path);
            Assert.Equal(200, r.Status);
            Assert.Equal(ctype, r.ContentType);
            Assert.True(r.Body.Length > 0);
        }

        [Theory]
        [InlineData("/static/missing.css")]
        [InlineData("/static/app.exe")]
        [InlineData("/static/")]
        public void MissingOrUnknownStaticFilesAre404(string path)
        {
            var r = Get(path);
            Assert.Equal(404, r.Status);
            Assert.Equal("not found", Json(r).S("error"));
        }

        [Fact]
        public void QueryStringIsIgnoredForStaticFiles()
        {
            Assert.Equal(200, Get("/static/style.css?v=3").Status);
        }

        [Fact]
        public void ProductsListSchemaAndTemplate()
        {
            var list = Get("/api/products");
            Assert.Equal(200, list.Status);
            Assert.Equal("application/json", list.ContentType);
            Assert.StartsWith("[", list.Text);
            var schema = Get("/api/product/double_tee");
            Assert.Equal(200, schema.Status);
            Assert.True(Json(schema).Has("form"));
            var tmpl = Get("/api/product/double_tee/template");
            Assert.Equal(200, tmpl.Status);
            Assert.True(Json(tmpl).Has("strands"));
        }

        [Fact]
        public void UnknownProductIs404WithTheKeyErrorText()
        {
            var r = Get("/api/product/zzz");
            Assert.Equal(404, r.Status);
            Assert.Contains("unknown product", Json(r).S("error"));
            Assert.False(Json(r).Has("trace"));
        }

        [Fact]
        public void TemplatesByName()
        {
            var names = Get("/api/templates");
            Assert.Equal(200, names.Status);
            Assert.StartsWith("[", names.Text);
            var first = Get("/api/template");
            Assert.Equal(200, first.Status);
            var blank = Get("/api/template?name=");     // parse_qs drops blank values: the first template
            Assert.Equal(first.Text, blank.Text);
        }

        [Fact]
        public void BadJsonBodyIs400WithTypeMessageAndTrace()
        {
            var r = Post("/api/analyze", "{not json");
            Assert.Equal(400, r.Status);
            Assert.Equal("application/json", r.ContentType);
            var d = Json(r);
            Assert.StartsWith("ValueError: Expecting property name enclosed in double quotes", d.S("error"));
            Assert.True(d.Has("trace"));
        }

        [Fact]
        public void EmptyBodyIsAnEmptyModel()
        {
            var r = Post("/api/detect", "");
            Assert.Equal(200, r.Status);
            Assert.Equal("double_tee", Json(r).S("product"));
        }

        [Fact]
        public void DetectReadsTheSectionType()
        {
            var r = Post("/api/detect", "{\"section\": {\"type\": \"hollow core\"}}");
            Assert.Equal(200, r.Status);
            Assert.Equal("hollow_core", Json(r).S("product"));
        }

        [Fact]
        public void ErrorsInsideAnEndpointAre400()
        {
            var r = Post("/api/loadtable", "{}");    // body["model"] missing: KeyError
            Assert.Equal(400, r.Status);
            Assert.Equal("KeyError: 'model'", Json(r).S("error"));
        }

        [Fact]
        public void UnsupportedMethodIs501()
        {
            Assert.Equal(501, ApiService.Handle("PUT", "/api/products", null).Status);
        }

        [Fact]
        public void CleanTurnsNonFiniteIntoNullAndTuplesIntoLists()
        {
            var c = (PyDict)ApiService.Clean(new PyDict { ["a"] = double.PositiveInfinity, ["b"] = (1.0, 2.0), ["c"] = double.NaN, ["d"] = 1.5 })!;
            Assert.Null(c["a"]);
            Assert.Null(c["c"]);
            Assert.Equal(new List<object?> { 1.0, 2.0 }, (List<object?>)c["b"]!);
            Assert.Equal(1.5, c["d"]);
            Assert.Equal("{\"a\": null, \"b\": [1.0, 2.0], \"c\": null, \"d\": 1.5}", PyJson.Dumps(c));
        }
    }
}
