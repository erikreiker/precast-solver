// Revit 2025 entry point: the "Precast" ribbon tab with the Design panel.
using System;
using System.IO;
using System.Reflection;
using Autodesk.Revit.UI;

namespace PrecastSolver.Revit
{
    public sealed class App : IExternalApplication
    {
        public const string TabName = "Precast";
        public const string PanelName = "Design";

        static readonly string AddinDir = Path.GetDirectoryName(typeof(App).Assembly.Location) ?? "";

        public Result OnStartup(UIControlledApplication application)
        {
            // Load PrecastSolver.Core (and anything it needs) from the add-in folder.
            AppDomain.CurrentDomain.AssemblyResolve += ResolveFromAddinFolder;

            try { application.CreateRibbonTab(TabName); }
            catch (Autodesk.Revit.Exceptions.ArgumentException) { /* another add-in already made the tab */ }

            RibbonPanel panel = application.CreateRibbonPanel(TabName, PanelName);
            string asm = typeof(App).Assembly.Location;

            panel.AddItem(Button("PrecastSolverHome", "Precast\nSolver", typeof(OpenLauncherCommand), asm,
                "Open the Precast Solver launcher: start a design by product, open an Eriksson .ebf or a saved .json, recent designs.",
                "PS"));
            panel.AddSeparator();
            foreach (var p in OpenProductCommand.MainProducts)
                panel.AddItem(Button("PrecastSolver_" + p.Key, p.Label, p.Command, asm,
                    "Open the " + p.Title + " design app (restores your last " + p.Title + " design).", p.Initials));

            // "Analyze selected piece" (AnalyzeSelectedPieceCommand) is deliberately not on the ribbon yet.
            return Result.Succeeded;
        }

        public Result OnShutdown(UIControlledApplication application)
        {
            PrecastWindowManager.CloseIfOpen();
            AppDomain.CurrentDomain.AssemblyResolve -= ResolveFromAddinFolder;
            return Result.Succeeded;
        }

        static PushButtonData Button(string name, string text, Type command, string asm, string tip, string initials)
        {
            return new PushButtonData(name, text, asm, command.FullName)
            {
                ToolTip = tip,
                AvailabilityClassName = typeof(AlwaysAvailable).FullName,
                LargeImage = RibbonIcons.Make(initials, 32),
                Image = RibbonIcons.Make(initials, 16),
            };
        }

        static Assembly? ResolveFromAddinFolder(object? sender, ResolveEventArgs args)
        {
            string name = new AssemblyName(args.Name).Name ?? "";
            if (!name.StartsWith("PrecastSolver", StringComparison.OrdinalIgnoreCase)) return null;
            string path = Path.Combine(AddinDir, name + ".dll");
            return File.Exists(path) ? Assembly.LoadFrom(path) : null;
        }
    }
}
