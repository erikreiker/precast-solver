// Standalone test host for the Revit add-in's window: no Revit needed.
//   PrecastSolver.Revit.Host.exe                 launcher
//   PrecastSolver.Revit.Host.exe /app/spandrel   a product app
using System;
using System.Windows;
using PrecastSolver.Revit;

namespace PrecastSolver.Revit.Host
{
    public static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            string page = args.Length > 0 ? args[0] : PrecastAddress.Home;
            var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            var window = new PrecastWindow(page) { WindowStartupLocation = WindowStartupLocation.CenterScreen };
            return app.Run(window);
        }
    }
}
