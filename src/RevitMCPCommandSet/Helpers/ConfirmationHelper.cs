using System.Runtime.CompilerServices;
using Autodesk.Revit.UI;

namespace RevitMCPCommandSet.Helpers
{
    public static class ConfirmationHelper
    {
        /// <summary>
        /// Shows a native Revit TaskDialog asking the user to confirm a destructive operation.
        /// Returns true if the user clicks Yes, false otherwise.
        /// The user can switch the question off for this Revit session with the Auto Confirm button.
        /// </summary>
        [MethodImpl(MethodImplOptions.NoInlining)] // UnattendedGuard looks for this class on the stack
        public static bool Confirm(string action, int elementCount)
        {
            if (elementCount <= 0) return true;
            if (Environment.GetEnvironmentVariable("REVIT_MCP_AUTO_CONFIRM") == "1") return true;

            var dialog = new TaskDialog("MCP Operation Confirmation")
            {
                MainContent = $"About to {action} {elementCount} element(s). Continue?",
                CommonButtons = TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No,
                DefaultButton = TaskDialogResult.No
            };

            return dialog.Show() == TaskDialogResult.Yes;
        }
    }
}
