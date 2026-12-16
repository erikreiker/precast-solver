// One modeless Precast Solver window per Revit session, owned by Revit's main window and reused.
using System;
using System.Windows;
using System.Windows.Interop;

namespace PrecastSolver.Revit
{
    public static class PrecastWindowManager
    {
        static PrecastWindow? _window;

        /// <summary>Open the window on `page`, or bring the open one forward and switch it to `page`.</summary>
        public static void Show(IntPtr revitMainWindow, string page)
        {
            if (_window != null)
            {
                if (_window.WindowState == WindowState.Minimized) _window.WindowState = WindowState.Normal;
                _window.Activate();
                _window.ShowPage(page);
                return;
            }

            var w = new PrecastWindow(page) { ShowInTaskbar = false };
            if (revitMainWindow != IntPtr.Zero)
                new WindowInteropHelper(w).Owner = revitMainWindow;   // stays above Revit, minimizes with it
            w.Closed += (s, e) => { if (ReferenceEquals(_window, w)) _window = null; };
            _window = w;
            w.Show();   // modeless: Revit stays usable
        }

        public static void CloseIfOpen()
        {
            try { _window?.Close(); } catch (Exception) { }
            _window = null;
        }
    }
}
