using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitMCPCommandSet.Models.Common;
using RevitMCPSDK.API.Interfaces;

namespace RevitMCPCommandSet.Services
{
    public class ManageDocumentsEventHandler : IExternalEventHandler, IWaitableExternalEventHandler
    {
        private readonly ManualResetEvent _resetEvent = new ManualResetEvent(false);
        private string _action;
        private string _path;
        private bool _detach;
        private bool _discardChanges;

        public AIResult<object> Result { get; private set; }

        public void SetParameters(string action, string path, bool detach, bool discardChanges)
        {
            _action = action;
            _path = path;
            _detach = detach;
            _discardChanges = discardChanges;
            _resetEvent.Reset();
        }

        public bool WaitForCompletion(int timeoutMilliseconds = 10000) => _resetEvent.WaitOne(timeoutMilliseconds);

        public void Execute(UIApplication app)
        {
            try
            {
                string message = Run(app);
                Result = new AIResult<object> { Success = true, Message = message, Response = ListDocuments(app) };
            }
            catch (Exception ex)
            {
                Result = new AIResult<object> { Success = false, Message = ex.Message };
            }
            finally
            {
                _resetEvent.Set();
            }
        }

        private string Run(UIApplication app)
        {
            switch (_action)
            {
                case "list":
                    return $"{app.Application.Documents.Size} document(s) loaded";

                case "open":
                    if (!System.IO.File.Exists(_path)) throw new ArgumentException($"File not found: {_path}");
                    var options = new OpenOptions();
                    if (_detach && BasicFileInfo.Extract(_path).IsWorkshared)
                        options.DetachFromCentralOption = DetachFromCentralOption.DetachAndPreserveWorksets;
                    app.OpenAndActivateDocument(ModelPathUtils.ConvertUserVisiblePathToModelPath(_path), options, false);
                    return $"Opened '{app.ActiveUIDocument.Document.Title}'";

                case "activate":
                    // Opening a file that is already open makes it the active one.
                    var toActivate = Find(app);
                    if (string.IsNullOrEmpty(toActivate.PathName))
                        throw new InvalidOperationException(
                            $"'{toActivate.Title}' has no file (detached and never saved), so the API cannot activate it. Click its window in Revit, or save_as it first");
                    app.OpenAndActivateDocument(toActivate.PathName);
                    return $"Activated '{app.ActiveUIDocument.Document.Title}'";

                case "save":
                    var toSave = ActiveDocument(app);
                    if (string.IsNullOrEmpty(toSave.PathName))
                        throw new InvalidOperationException("This document has no file yet, use save_as");
                    string format = BasicFileInfo.Extract(toSave.PathName).Format;
                    if (format != app.Application.VersionNumber)
                        throw new InvalidOperationException(
                            $"The file is in Revit {format} format. Saving would upgrade the original for good, use save_as");
                    GuardProtected(toSave.PathName);
                    toSave.Save();
                    return $"Saved '{toSave.PathName}'";

                case "save_as":
                    if (string.IsNullOrEmpty(_path)) throw new ArgumentException("path is required");
                    if (System.IO.File.Exists(_path)) throw new ArgumentException($"File already exists, not overwritten: {_path}");
                    GuardProtected(_path);
                    var document = ActiveDocument(app);
                    var saveOptions = new SaveAsOptions { OverwriteExistingFile = false };
                    if (document.IsWorkshared)
                        saveOptions.SetWorksharingOptions(new WorksharingSaveAsOptions { SaveAsCentral = true });
                    document.SaveAs(_path, saveOptions);
                    return $"Saved as '{_path}'";

                case "close":
                    var toClose = Find(app);
                    if (toClose.Equals(app.ActiveUIDocument?.Document))
                        throw new InvalidOperationException("Revit cannot close the active document through its API, activate another one first");
                    if (toClose.IsModified && !_discardChanges)
                        throw new InvalidOperationException("The document has unsaved changes. Save it, or set discardChanges");
                    if (toClose.IsModifiable)
                        throw new InvalidOperationException(
                            $"'{toClose.Title}' still has an open transaction (a script stopped halfway), Revit will not close it. Activate it and end the transaction, or close Revit");
                    string title = toClose.Title;
                    toClose.Close(false);
                    return $"Closed '{title}'";

                default:
                    throw new ArgumentException($"Unknown action '{_action}'");
            }
        }

        // Folders listed in REVIT_MCP_PROTECTED_PATHS (separated by ';') hold originals that must never be written.
        private static void GuardProtected(string target)
        {
            string full = System.IO.Path.GetFullPath(target);
            foreach (string root in (Environment.GetEnvironmentVariable("REVIT_MCP_PROTECTED_PATHS") ?? "")
                         .Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (root.Trim().Length == 0) continue;
                string dir = System.IO.Path.GetFullPath(root.Trim()).TrimEnd('\\', '/') + System.IO.Path.DirectorySeparatorChar;
                if (full.StartsWith(dir, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException($"'{full}' is in a protected folder ({root}), not saved. Use save_as to a folder outside it");
            }
        }

        private static Document ActiveDocument(UIApplication app) =>
            app.ActiveUIDocument?.Document ?? throw new InvalidOperationException("No document is open in Revit");

        private Document Find(UIApplication app)
        {
            var matches = app.Application.Documents.Cast<Document>()
                .Where(d => !d.IsLinked)
                .Where(d => string.Equals(d.PathName, _path, StringComparison.OrdinalIgnoreCase)
                         || string.Equals(d.Title, _path, StringComparison.OrdinalIgnoreCase))
                .ToList();
            return matches.Count == 1 ? matches[0]
                : throw new ArgumentException($"{matches.Count} open documents match '{_path}', use the full path");
        }

        private static object ListDocuments(UIApplication app) =>
            app.Application.Documents.Cast<Document>().Select(d => new
            {
                title = d.Title,
                path = d.PathName,
                active = d.Equals(app.ActiveUIDocument?.Document),
                modified = d.IsModified,
                linked = d.IsLinked,
                workshared = d.IsWorkshared,
                family = d.IsFamilyDocument
            }).ToList();

        public string GetName() => "ManageDocuments";
    }
}
