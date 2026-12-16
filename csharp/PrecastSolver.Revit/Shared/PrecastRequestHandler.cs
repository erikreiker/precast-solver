// Answers every request the GUI pages make to the virtual origin https://precast-solver.invalid/ from
// PrecastSolver.Api.ApiService.Handle, the in-process replacement of dt_solver/gui/server.py.
// No sockets and no ports: WebView2 hands each request to WebResourceRequested and we build the response.
// The origin uses the reserved .invalid TLD (RFC 2606), so a request that somehow escaped the handler could never
// resolve to a real server on the internet.
//
// The solver calls (POST /api/analyze, /api/preview, /api/validate, /api/loadtable) run at most SolverConcurrency
// at a time on the thread pool, so a user typing quickly cannot pile analyses up and slow Revit down; the others
// queue. Static files and the cheap GET /api/* calls are not gated.
//
// Shared between the Revit add-in and the standalone test host (PrecastSolver.Revit.Host links this file).
// It must not use the Revit API.
using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using PrecastSolver.Api;

namespace PrecastSolver.Revit
{
    public static class PrecastAddress
    {
        /// <summary>The virtual origin the pages are served from. It never reaches the network.</summary>
        public const string Origin = "https://precast-solver.invalid";

        /// <summary>Launcher page.</summary>
        public const string Home = "/";

        /// <summary>A product's design app, e.g. App("double_tee") -> "/app/double_tee".</summary>
        public static string App(string productKey) => "/app/" + Uri.EscapeDataString(productKey);

        public static Uri For(string pathAndQuery)
        {
            if (string.IsNullOrEmpty(pathAndQuery)) pathAndQuery = "/";
            if (!pathAndQuery.StartsWith("/", StringComparison.Ordinal)) pathAndQuery = "/" + pathAndQuery;
            return new Uri(Origin + pathAndQuery);
        }

        public static bool IsOurs(string? uri) =>
            uri != null && (uri.Equals(Origin, StringComparison.OrdinalIgnoreCase) ||
                            uri.StartsWith(Origin + "/", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Hooks a CoreWebView2 up to ApiService. Create it on the UI thread after CoreWebView2 is ready.</summary>
    public sealed class PrecastRequestHandler
    {
        /// <summary>How many solver calls may run at once, across every window in the process.</summary>
        public const int SolverConcurrency = 2;

        static readonly SemaphoreSlim SolverGate = new SemaphoreSlim(SolverConcurrency, SolverConcurrency);

        readonly CoreWebView2 _core;
        readonly CoreWebView2Environment _env;
        readonly Dispatcher _dispatcher;
        volatile bool _detached;

        public PrecastRequestHandler(CoreWebView2 core, CoreWebView2Environment env, Dispatcher dispatcher)
        {
            _core = core;
            _env = env;
            _dispatcher = dispatcher;
            _core.AddWebResourceRequestedFilter(PrecastAddress.Origin + "/*", CoreWebView2WebResourceContext.All);
            _core.WebResourceRequested += OnWebResourceRequested;
        }

        public void Detach()
        {
            _detached = true;   // solver calls still queued at the gate are skipped
            try { _core.WebResourceRequested -= OnWebResourceRequested; } catch (Exception) { }
        }

        /// <summary>The expensive calls: POST /api/analyze, /api/preview, /api/validate, /api/loadtable.</summary>
        static bool IsSolverCall(string method, string pathAndQuery)
        {
            if (method != "POST") return false;
            int q = pathAndQuery.IndexOf('?');
            string path = (q >= 0 ? pathAndQuery.Substring(0, q) : pathAndQuery).TrimEnd('/');
            return path == "/api/analyze" || path == "/api/preview" || path == "/api/validate" || path == "/api/loadtable";
        }

        void OnWebResourceRequested(object? sender, CoreWebView2WebResourceRequestedEventArgs e)
        {
            if (!PrecastAddress.IsOurs(e.Request.Uri)) return;

            // Everything that touches WebView2 objects stays on the UI thread: read the request here,
            // run the solver on the thread pool, then build the response back on the UI thread.
            CoreWebView2Deferral deferral = e.GetDeferral();
            string method;
            string pathAndQuery;
            byte[] body;
            try
            {
                method = (e.Request.Method ?? "GET").ToUpperInvariant();
                pathAndQuery = new Uri(e.Request.Uri).PathAndQuery;   // still percent-encoded, as an HTTP server sees it
                body = ReadAll(e.Request.Content);
            }
            catch (Exception ex)
            {
                Complete(e, deferral, Error(500, ex));
                return;
            }

            // ApiService is pure computation (no Revit API), so a background thread is safe and keeps Revit responsive
            // while analyze runs.
            Task<ApiResponse> work;
            try
            {
                work = IsSolverCall(method, pathAndQuery)
                    ? Task.Run(() => CallGatedAsync(method, pathAndQuery, body))
                    : Task.Run(() => Call(method, pathAndQuery, body));
            }
            catch (Exception ex)
            {
                Complete(e, deferral, Error(500, ex));
                return;
            }

            work.ContinueWith(t =>
            {
                ApiResponse r = t.Status == TaskStatus.RanToCompletion ? t.Result : Error(500, t.Exception?.GetBaseException());
                CompleteOnUiThread(e, deferral, r);
            }, TaskScheduler.Default);
        }

        async Task<ApiResponse> CallGatedAsync(string method, string pathAndQuery, byte[] body)
        {
            await SolverGate.WaitAsync().ConfigureAwait(false);
            try
            {
                // The window closed while this call waited its turn: don't spend a solver slot on it.
                if (_detached) return Error(503, null, "window closed");
                return Call(method, pathAndQuery, body);
            }
            finally
            {
                SolverGate.Release();
            }
        }

        // Called on a thread-pool thread. The deferral is completed on every path: on the UI thread when the
        // dispatcher still runs, otherwise right here (the WebView is gone then, so there's nothing to answer).
        void CompleteOnUiThread(CoreWebView2WebResourceRequestedEventArgs e, CoreWebView2Deferral deferral, ApiResponse r)
        {
            int done = 0;
            void CompleteBare()
            {
                if (Interlocked.Exchange(ref done, 1) == 0)
                    try { deferral.Complete(); } catch (Exception) { }
            }
            try
            {
                if (!_dispatcher.HasShutdownStarted)
                {
                    DispatcherOperation op = _dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (Interlocked.Exchange(ref done, 1) == 0) Complete(e, deferral, r);
                    }));
                    op.Aborted += (s, a) => CompleteBare();   // the dispatcher shut down before running it
                    if (op.Status != DispatcherOperationStatus.Aborted) return;
                }
            }
            catch (Exception) { }
            CompleteBare();
        }

        static ApiResponse Call(string method, string pathAndQuery, byte[] body)
        {
            try
            {
                return ApiService.Handle(method, pathAndQuery, body) ?? Error(500, null);
            }
            catch (Exception ex)   // Handle maps solver errors to 400 itself; this is a last resort
            {
                return Error(500, ex);
            }
        }

        void Complete(CoreWebView2WebResourceRequestedEventArgs e, CoreWebView2Deferral deferral, ApiResponse r)
        {
            try
            {
                var headers = new StringBuilder();
                headers.Append("Content-Type: ").Append(string.IsNullOrEmpty(r.ContentType) ? "application/octet-stream" : r.ContentType).Append("\r\n");
                headers.Append("Cache-Control: no-store\r\n");
                headers.Append("Access-Control-Allow-Origin: ").Append(PrecastAddress.Origin);
                e.Response = _env.CreateWebResourceResponse(new MemoryStream(r.Body ?? Array.Empty<byte>(), false),
                                                            r.Status, Reason(r.Status), headers.ToString());
            }
            catch (Exception)
            {
                // The page navigated away or the WebView was closed while the request ran: nothing to answer.
            }
            finally
            {
                try { deferral.Complete(); } catch (Exception) { }
            }
        }

        static byte[] ReadAll(Stream? s)
        {
            if (s == null) return Array.Empty<byte>();
            using var ms = new MemoryStream();
            s.CopyTo(ms);
            return ms.ToArray();
        }

        static ApiResponse Error(int status, Exception? ex, string? text = null)
        {
            string msg = text ?? (ex == null ? "no response" : ex.GetType().Name + ": " + ex.Message);
            string json = "{\"error\": " + JsonString(msg) + "}";
            return new ApiResponse { Status = status, ContentType = "application/json", Body = Encoding.UTF8.GetBytes(json) };
        }

        static string JsonString(string s)
        {
            var b = new StringBuilder("\"");
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': b.Append("\\\""); break;
                    case '\\': b.Append("\\\\"); break;
                    case '\n': b.Append("\\n"); break;
                    case '\r': b.Append("\\r"); break;
                    case '\t': b.Append("\\t"); break;
                    default:
                        if (c < 0x20) b.Append("\\u").Append(((int)c).ToString("x4")); else b.Append(c);
                        break;
                }
            }
            return b.Append('"').ToString();
        }

        static string Reason(int status) => status switch
        {
            200 => "OK",
            400 => "Bad Request",
            404 => "Not Found",
            500 => "Internal Server Error",
            503 => "Service Unavailable",
            _ => "Status " + status,
        };
    }
}
