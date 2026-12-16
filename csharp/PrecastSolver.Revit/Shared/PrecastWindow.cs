// The Precast Solver window: a WPF Window holding a WebView2 that shows the unchanged GUI pages
// (dt_solver/gui/home.html, app.html, static/*) from the virtual origin https://precast.app/.
//
// Shared between the Revit add-in and the standalone test host (PrecastSolver.Revit.Host links this file).
// It must not use the Revit API: the add-in sets the owner window itself.
using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace PrecastSolver.Revit
{
    public sealed class PrecastWindow : Window
    {
        /// <summary>WebView2 needs a writable user-data folder (cache, localStorage with the recent designs and autosave).</summary>
        public static string UserDataFolder =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PrecastSolver", "WebView2");

        // One environment per process: every WebView2 on the same user-data folder must share the same options.
        static Task<CoreWebView2Environment>? _envTask;
        static string? _lastSaveDir;

        readonly Grid _root = new Grid();
        readonly TextBlock _message = new TextBlock();
        WebView2? _web;
        CoreWebView2Environment? _env;
        PrecastRequestHandler? _handler;
        string _pendingPath;
        bool _ready;

        public PrecastWindow(string startPath = PrecastAddress.Home)
        {
            _pendingPath = startPath;
            Title = "Precast Solver";
            Width = 1400;
            Height = 900;
            MinWidth = 640;
            MinHeight = 420;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            var area = SystemParameters.WorkArea;
            if (Width > area.Width * 0.95) Width = area.Width * 0.95;
            if (Height > area.Height * 0.95) Height = area.Height * 0.95;

            _message.Text = "Loading Precast Solver...";
            _message.Margin = new Thickness(24);
            _message.FontSize = 14;
            _message.TextWrapping = TextWrapping.Wrap;
            _message.Foreground = Brushes.DimGray;
            _root.Children.Add(_message);
            Content = _root;

            Loaded += async (s, e) => await InitAsync();
            Closed += (s, e) => DisposeWebView();
        }

        /// <summary>Show a page, e.g. "/" or "/app/double_tee". Reloads only if a different page is showing.</summary>
        public void ShowPage(string pathAndQuery)
        {
            if (!_ready || _web?.CoreWebView2 == null)
            {
                _pendingPath = pathAndQuery;
                return;
            }
            Uri target = PrecastAddress.For(pathAndQuery);
            Uri? current = null;
            try { current = new Uri(_web.CoreWebView2.Source); } catch (UriFormatException) { }
            // app.js rewrites /app/<key>?new=1 to /app/<key>, so compare paths only.
            if (current != null && PrecastAddress.IsOurs(current.AbsoluteUri) &&
                string.Equals(current.AbsolutePath.TrimEnd('/'), target.AbsolutePath.TrimEnd('/'), StringComparison.OrdinalIgnoreCase))
                return;
            // A page with unsaved changes asks first (app.js beforeunload).
            _web.CoreWebView2.Navigate(target.AbsoluteUri);
        }

        async Task InitAsync()
        {
            // Inside Revit the UI thread may have no SynchronizationContext; WebView2's awaits must come back to this thread.
            if (SynchronizationContext.Current == null)
                SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher));

            try
            {
                Directory.CreateDirectory(UserDataFolder);
#if NETFRAMEWORK
                UseOurWebView2Loader();
#endif
                _envTask ??=CoreWebView2Environment.CreateAsync(null, UserDataFolder, null);
                _env = await _envTask;

                _web = new WebView2 { DefaultBackgroundColor = System.Drawing.Color.White };
                _root.Children.Add(_web);
                await _web.EnsureCoreWebView2Async(_env);
                CoreWebView2 core = _web.CoreWebView2;

                core.Settings.IsStatusBarEnabled = false;
                core.Settings.AreDefaultContextMenusEnabled = true;   // copy / paste in the inputs
                core.Settings.IsZoomControlEnabled = true;
                core.Settings.AreDevToolsEnabled = true;               // F12 for support; the pages hold no secrets

                _handler = new PrecastRequestHandler(core, _env, Dispatcher);
                core.NavigationStarting += OnNavigationStarting;
                core.NewWindowRequested += OnNewWindowRequested;
                core.DownloadStarting += OnDownloadStarting;
                core.DocumentTitleChanged += (s, e) => Title = string.IsNullOrWhiteSpace(core.DocumentTitle) ? "Precast Solver" : core.DocumentTitle;
                core.ProcessFailed += OnProcessFailed;
                core.NavigationCompleted += (s, e) => _message.Visibility = Visibility.Collapsed;

                _ready = true;
                core.Navigate(PrecastAddress.For(_pendingPath).AbsoluteUri);
            }
            catch (WebView2RuntimeNotFoundException)
            {
                _envTask = null;
                ShowError("The Microsoft Edge WebView2 Runtime is not installed. Install it from " +
                          "https://developer.microsoft.com/microsoft-edge/webview2/ and open Precast Solver again.");
            }
            catch (Exception ex)
            {
                if (_envTask != null && _envTask.IsFaulted) _envTask = null;
                ShowError("Precast Solver could not start its browser view.\n\n" + ex.GetType().Name + ": " + ex.Message);
            }
        }

#if NETFRAMEWORK
        // Revit 2021-2024 (.NET Framework): the add-in ships its own WebView2 SDK. The native WebView2Loader.dll sits next to
        // this assembly, not next to Revit.exe where the default DLL search looks, so point WebView2 at it. Must run before
        // the first environment is created in the process; if another add-in already loaded a loader, keep that one.
        static bool _loaderSet;
        static void UseOurWebView2Loader()
        {
            if (_loaderSet) return;
            _loaderSet = true;
            try
            {
                string dir = Path.GetDirectoryName(typeof(PrecastWindow).Assembly.Location) ?? "";
                foreach (string candidate in new[] { dir, Path.Combine(dir, "runtimes", "win-x64", "native"), Path.Combine(dir, "x64") })
                {
                    if (File.Exists(Path.Combine(candidate, "WebView2Loader.dll")))
                    {
                        CoreWebView2Environment.SetLoaderDllFolderPath(candidate);
                        return;
                    }
                }
            }
            catch (Exception) { }
        }

#endif
        void ShowError(string text)
        {
            if (_web != null) _web.Visibility = Visibility.Collapsed;
            _message.Text = text;
            _message.Foreground = Brushes.Firebrick;
            _message.Visibility = Visibility.Visible;
        }

        // Keep the WebView on the virtual origin. A file dropped outside the page's drop zone would otherwise navigate
        // the whole window to file:///..., losing the design; links to other sites open in the default browser.
        void OnNavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
        {
            if (PrecastAddress.IsOurs(e.Uri) || e.Uri == "about:blank") return;
            e.Cancel = true;
            if (e.Uri.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                e.Uri.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                OpenExternal(e.Uri);
        }

        void OnNewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
        {
            e.Handled = true;   // never a second browser window
            if (PrecastAddress.IsOurs(e.Uri)) _web?.CoreWebView2.Navigate(e.Uri);
            else if (e.Uri.StartsWith("http", StringComparison.OrdinalIgnoreCase)) OpenExternal(e.Uri);
        }

        static void OpenExternal(string uri)
        {
            try { Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true }); } catch (Exception) { }
        }

        // "Save .json" and "Export report" create a blob URL and click an <a download> (common.js download()).
        // WebView2 would drop the file into Downloads without asking; ask where to save it instead.
        void OnDownloadStarting(object? sender, CoreWebView2DownloadStartingEventArgs e)
        {
            CoreWebView2Deferral deferral = e.GetDeferral();
            string? saved = null;
            Dispatcher.BeginInvoke(new Action(() =>
            {
                try
                {
                    string suggested = Path.GetFileName(e.ResultFilePath);
                    if (string.IsNullOrEmpty(suggested)) suggested = "download";
                    string ext = Path.GetExtension(suggested).ToLowerInvariant();
                    var dlg = new Microsoft.Win32.SaveFileDialog
                    {
                        FileName = suggested,
                        DefaultExt = ext,
                        AddExtension = true,
                        OverwritePrompt = true,
                        Filter = ext switch
                        {
                            ".json" => "Precast design (*.json)|*.json|All files (*.*)|*.*",
                            ".txt" => "Text report (*.txt)|*.txt|All files (*.*)|*.*",
                            _ => "All files (*.*)|*.*",
                        },
                        InitialDirectory = _lastSaveDir ?? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    };
                    if (dlg.ShowDialog(this) == true)
                    {
                        // The dialog already asked about overwriting; WebView2 would otherwise save as "name (1).json".
                        try { if (File.Exists(dlg.FileName)) File.Delete(dlg.FileName); } catch (Exception) { }
                        e.ResultFilePath = dlg.FileName;
                        e.Handled = true;   // no download flyout
                        _lastSaveDir = Path.GetDirectoryName(dlg.FileName);
                        saved = Path.GetFileName(dlg.FileName);
                    }
                    else
                    {
                        e.Cancel = true;
                    }
                }
                catch (Exception)
                {
                    e.Cancel = true;
                }
                finally
                {
                    deferral.Complete();
                    // tell the page whether the file was written (app.js save() waits for this in the host)
                    try
                    {
                        (sender as CoreWebView2)?.PostWebMessageAsJson(PrecastSolver.PyJson.Dumps(PrecastSolver.PyDict.Of(
                            "type", "download", "saved", saved != null, "name", saved)));
                    }
                    catch (Exception) { }
                }
            }));
        }

        void OnProcessFailed(object? sender, CoreWebView2ProcessFailedEventArgs e)
        {
            if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.BrowserProcessExited)
            {
                ShowError("The browser view stopped. Close this window and open Precast Solver again. " +
                          "Your last design is kept (autosave) and opens from Recent designs.");
                return;
            }
            if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.RenderProcessExited ||
                e.ProcessFailedKind == CoreWebView2ProcessFailedKind.RenderProcessUnresponsive)
            {
                try { _web?.CoreWebView2.Reload(); } catch (Exception) { }
            }
        }

        // Order matters: stop and dispose the WebView first, and only then take the request handler off it. Detaching
        // first would leave a moment in which a request to the virtual origin has no handler and goes to the network.
        void DisposeWebView()
        {
            _ready = false;
            try { _web?.CoreWebView2?.Stop(); } catch (Exception) { }
            try { _web?.Dispose(); } catch (Exception) { }
            try { _handler?.Detach(); } catch (Exception) { }
            _handler = null;
            _web = null;
            _ready = false;
        }
    }
}
