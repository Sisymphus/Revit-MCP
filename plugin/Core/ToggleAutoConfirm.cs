using System;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace revit_mcp_plugin.Core
{
    /// <summary>
    /// Lets the user stop the plugin asking before each delete or bulk change. Off again after a restart.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    public class ToggleAutoConfirm : IExternalCommand
    {
        private const string Variable = "REVIT_MCP_AUTO_CONFIRM"; // read by ConfirmationHelper in the command set

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            bool enable = Environment.GetEnvironmentVariable(Variable) != "1";
            Environment.SetEnvironmentVariable(Variable, enable ? "1" : null);
            TaskDialog.Show("Revit MCP", enable
                ? "Auto Confirm is ON until Revit closes. The AI can delete and change elements without asking here."
                : "Auto Confirm is OFF. Revit asks before the AI deletes or bulk changes elements.");
            return Result.Succeeded;
        }
    }
}
