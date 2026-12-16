// Ribbon commands: each opens (or reuses) the Precast Solver window on a page.
using System;
using System.Collections.Generic;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace PrecastSolver.Revit
{
    /// <summary>The buttons work with no project open: the solver does not touch the Revit model.</summary>
    public sealed class AlwaysAvailable : IExternalCommandAvailability
    {
        public bool IsCommandAvailable(UIApplication applicationData, CategorySet selectedCategories) => true;
    }

    /// <summary>"Precast Solver": the launcher (home.html).</summary>
    [Transaction(TransactionMode.ReadOnly)]
    [Regeneration(RegenerationOption.Manual)]
    public sealed class OpenLauncherCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
            => OpenProductCommand.Open(commandData, PrecastAddress.Home, ref message);
    }

    /// <summary>A main product's design app, /app/&lt;product_key&gt; (keys from dt_solver/products/__init__.py).
    /// Without ?new=1 the app restores that product's autosaved design, else starts from the template.</summary>
    public abstract class OpenProductCommand : IExternalCommand
    {
        public sealed class Entry
        {
            public string Key = "", Title = "", Label = "", Initials = "";
            public Type Command = typeof(object);
        }

        public static readonly IReadOnlyList<Entry> MainProducts = new[]
        {
            new Entry { Key = "double_tee",   Title = "Double Tee", Label = "Double\nTee", Initials = "DT", Command = typeof(OpenDoubleTeeCommand) },
            new Entry { Key = "inverted_tee", Title = "T-Girder",   Label = "T-Girder",    Initials = "TG", Command = typeof(OpenTGirderCommand) },
            new Entry { Key = "l_beam",       Title = "L-Girder",   Label = "L-Girder",    Initials = "LG", Command = typeof(OpenLGirderCommand) },
            new Entry { Key = "spandrel",     Title = "Spandrel",   Label = "Spandrel",    Initials = "SP", Command = typeof(OpenSpandrelCommand) },
        };

        protected abstract string ProductKey { get; }

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
            => Open(commandData, PrecastAddress.App(ProductKey), ref message);

        internal static Result Open(ExternalCommandData commandData, string page, ref string message)
        {
            try
            {
                PrecastWindowManager.Show(commandData.Application.MainWindowHandle, page);
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                message = "Precast Solver could not open: " + ex.Message;
                return Result.Failed;
            }
        }
    }

    [Transaction(TransactionMode.ReadOnly)]
    [Regeneration(RegenerationOption.Manual)]
    public sealed class OpenDoubleTeeCommand : OpenProductCommand { protected override string ProductKey => "double_tee"; }

    [Transaction(TransactionMode.ReadOnly)]
    [Regeneration(RegenerationOption.Manual)]
    public sealed class OpenTGirderCommand : OpenProductCommand { protected override string ProductKey => "inverted_tee"; }

    [Transaction(TransactionMode.ReadOnly)]
    [Regeneration(RegenerationOption.Manual)]
    public sealed class OpenLGirderCommand : OpenProductCommand { protected override string ProductKey => "l_beam"; }

    [Transaction(TransactionMode.ReadOnly)]
    [Regeneration(RegenerationOption.Manual)]
    public sealed class OpenSpandrelCommand : OpenProductCommand { protected override string ProductKey => "spandrel"; }
}
