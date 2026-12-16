// EXTENSION POINT (not implemented): analyze the precast piece selected in the Revit model.
//
// Not on the ribbon and not registered in PrecastSolver.addin. To enable it later, add a button for it in
// App.OnStartup (with a document-required availability class) once the mapping below exists.
//
// How it would work
// -----------------
// 1. Read the selected FamilyInstance (Structural Framing / precast category) on the Revit API thread, i.e. inside
//    Execute here. Never read the model from the WebView or from a background thread.
// 2. Build the solver's JSON model (the same dict a saved .json design holds, see samples\*.json and
//    dt_solver\json_input.py) as a PyDict:
//      product key            <- family / type name or a "Product" type parameter:
//                                double_tee | inverted_tee (T-girder) | l_beam (L-girder) | spandrel
//      "name"                 <- piece mark (e.g. the Mark instance parameter)
//      "length_ft"            <- the instance length (cut length) in feet
//      "section": {"type", ...}  <- type parameters of the family, in inches, e.g. for a double tee:
//                                flange_width_in, flange_thickness_in, stem_height_in, stem_top_width_in,
//                                stem_bottom_width_in, stem_spacing_in, stems
//      "concrete": {fc_psi, fci_psi, unit_weight_pcf}  <- material / project parameters
//      "topping": {thickness_in}, "bearing": {start_in, end_in}  <- instance parameters or connected supports
//      "strands", "mild", "loads", "extras"  <- usually not in the Revit model: start from the product template
//                                (ApiService.ProductTemplate(key)) and overwrite only what Revit knows.
//    Pass the dict through ApiService.OpenFile(Encoding.UTF8.GetBytes(PyJson.Dumps(model)), "piece.json"):
//    that canonicalises it exactly like opening a saved design and returns {product, model}.
// 3. Hand it to the GUI: the app page loads sessionStorage["precast.open"] = {product, model} on start
//    (common.js handOff / app.js init). So: PrecastWindowManager.Show(..., "/") , then on the page run
//    ExecuteScriptAsync("sessionStorage.setItem('precast.open', <json>)") and navigate to /app/<product>.
//    A PrecastWindow.OpenModel(product, modelJson) helper doing that is the natural place for it.
// 4. Writing results back (verdict, strand pattern) would go through an ExternalEvent, because the window is
//    modeless and must not call the Revit API from its own event handlers.
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace PrecastSolver.Revit
{
    [Transaction(TransactionMode.ReadOnly)]
    [Regeneration(RegenerationOption.Manual)]
    public sealed class AnalyzeSelectedPieceCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            // TODO: map the selected piece onto the JSON model as described at the top of this file.
            TaskDialog.Show("Precast Solver", "Analyze selected piece is not available yet. Use the Precast tab to open a design.");
            return Result.Cancelled;
        }
    }
}
