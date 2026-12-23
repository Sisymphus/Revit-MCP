using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Events;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Events;

namespace revit_mcp_plugin.Core
{
    /// <summary>
    /// Keeps Revit from stopping at a dialog while an MCP command runs, and records what it said.
    /// Dialogs raised by the user's own work are left alone.
    /// </summary>
    public static class UnattendedGuard
    {
        private const string CommandSetAssembly = "RevitMCPCommandSet";
        private const int CancelResult = 2; // IDCANCEL, also TaskDialogResult.Cancel

        // shortcut: one shared log, two MCP clients calling at once would mix messages; make it per-request then
        private static readonly ConcurrentQueue<string> _messages = new ConcurrentQueue<string>();
        private static volatile bool _rolledBack;

        public static string[] Messages => _messages.ToArray();

        public static bool RolledBack => _rolledBack;

        public static void Register(UIControlledApplication application)
        {
            application.DialogBoxShowing += OnDialogBoxShowing;
            application.ControlledApplication.FailuresProcessing += OnFailuresProcessing;
        }

        // The save reminder fires from a timer, not from anyone's action, and while it is open every
        // queued MCP command waits. Cancel it (no save) within 4 h of an MCP command; Revit asks again later.
        private const string SaveReminder = "TaskDialog_Project_Not_Saved_Recently";
        private static readonly TimeSpan RecentWork = TimeSpan.FromHours(4); // as long as a Dynamo job may run
        private static DateTime _lastCommand = DateTime.MinValue;

        public static void Begin()
        {
            _lastCommand = DateTime.UtcNow;
            while (_messages.TryDequeue(out _)) { }
            _rolledBack = false;
        }

        // Both events fire on the thread that caused them, so our command is on the stack if it did.
        internal static Type[] CommandTypesOnStack() =>
            (new StackTrace().GetFrames() ?? new StackFrame[0])
            .Select(frame => frame.GetMethod()?.DeclaringType)
            .Where(type => type?.Assembly.GetName().Name == CommandSetAssembly)
            .ToArray();

        private static void OnDialogBoxShowing(object sender, DialogBoxShowingEventArgs e)
        {
            if (e.DialogId == SaveReminder && DateTime.UtcNow - _lastCommand < RecentWork)
            {
                _messages.Enqueue("Dialog cancelled [" + SaveReminder + "] save reminder while MCP was working, nothing saved");
                e.OverrideResult(CancelResult);
                return;
            }

            Type[] commandTypes = CommandTypesOnStack();
            if (commandTypes.Length == 0) return;
            // The question before a destructive change is for the user, never answer it here.
            if (commandTypes.Any(type => type.Name == "ConfirmationHelper")) return;

            string text = (e as TaskDialogShowingEventArgs)?.Message
                          ?? (e as MessageBoxShowingEventArgs)?.Message;
            // Cancel would abort opening the file; this is "Ignore and continue opening the project".
            bool missingLinks = e.DialogId == "TaskDialog_Unresolved_References";
            _messages.Enqueue($"Dialog {(missingLinks ? "ignored" : "cancelled")} [{e.DialogId}] {text}".TrimEnd());
            e.OverrideResult(missingLinks ? (int)TaskDialogResult.CommandLink2 : CancelResult);
        }

        private static void OnFailuresProcessing(object sender, FailuresProcessingEventArgs e)
        {
            if (CommandTypesOnStack().Length == 0) return;

            FailuresAccessor accessor = e.GetFailuresAccessor();
            bool hasError = false;
            foreach (FailureMessageAccessor failure in accessor.GetFailureMessages())
            {
                _messages.Enqueue($"{failure.GetSeverity()}: {failure.GetDescriptionText()}");
                if (failure.GetSeverity() == FailureSeverity.Warning)
                    accessor.DeleteWarning(failure);
                else
                    hasError = true;
            }

            if (!hasError) return;

            // Roll back rather than accept Revit's default fix, which can delete elements.
            _rolledBack = true;
            FailureHandlingOptions options = accessor.GetFailureHandlingOptions();
            options.SetClearAfterRollback(true);
            accessor.SetFailureHandlingOptions(options);
            e.SetProcessingResult(FailureProcessingResult.ProceedWithRollBack);
        }
    }
}
