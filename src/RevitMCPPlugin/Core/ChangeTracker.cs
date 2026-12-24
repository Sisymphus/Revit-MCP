using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Events;
using Autodesk.Revit.UI;
using Newtonsoft.Json.Linq;

namespace revit_mcp_plugin.Core
{
    /// <summary>
    /// Records which model elements an MCP command added, modified or deleted, and selects them in Revit
    /// so the user sees the change at once. Selecting does not touch the model.
    /// </summary>
    public class ChangeTracker : IExternalEventHandler
    {
        private const int MaxIds = 200;

        private static readonly object _lock = new object();
        private static readonly HashSet<ElementId> _added = new HashSet<ElementId>();
        private static readonly HashSet<ElementId> _modified = new HashSet<ElementId>();
        private static int _deleted;
        private static Document _document;
        private static ExternalEvent _selectEvent;

        public static void Register(UIControlledApplication application) =>
            application.ControlledApplication.DocumentChanged += OnDocumentChanged;

        /// <summary>Needs a valid Revit API context.</summary>
        public static void Initialize() => _selectEvent = _selectEvent ?? ExternalEvent.Create(new ChangeTracker());

        public static void Begin()
        {
            lock (_lock) Clear();
        }

        /// <summary>Summary for the MCP client and a request to select the elements. Null when nothing changed.</summary>
        public static JObject Report()
        {
            lock (_lock)
            {
                if (_added.Count + _modified.Count + _deleted == 0) return null;
                if (_added.Count + _modified.Count > 0) _selectEvent?.Raise();
                return new JObject
                {
                    ["addedCount"] = _added.Count,
                    ["modifiedCount"] = _modified.Count,
                    ["deletedCount"] = _deleted, // includes views, tags and other non-model elements
                    ["addedIds"] = Ids(_added),
                    ["modifiedIds"] = Ids(_modified)
                };
            }
        }

        private static JArray Ids(IEnumerable<ElementId> ids) =>
#if REVIT2024_OR_GREATER
            new JArray(ids.Take(MaxIds).Select(id => id.Value));
#else
            new JArray(ids.Take(MaxIds).Select(id => id.IntegerValue));
#endif

        private static void Clear()
        {
            _added.Clear();
            _modified.Clear();
            _deleted = 0;
            _document = null;
        }

        private static void OnDocumentChanged(object sender, DocumentChangedEventArgs e)
        {
            if (UnattendedGuard.CommandTypesOnStack().Length == 0) return;

            Document document = e.GetDocument();
            lock (_lock)
            {
                if (_document != null && !_document.Equals(document)) Clear();
                _document = document;
                _added.UnionWith(e.GetAddedElementIds().Where(id => IsModelElement(document, id)));
                _modified.UnionWith(e.GetModifiedElementIds().Where(id => IsModelElement(document, id)));
                _modified.ExceptWith(_added);
                foreach (ElementId id in e.GetDeletedElementIds())
                {
                    _added.Remove(id);
                    _modified.Remove(id);
                    _deleted++;
                }
            }
        }

        private static bool IsModelElement(Document document, ElementId id)
        {
            Element element = document.GetElement(id);
            return element != null && !(element is ElementType) && element.Category?.CategoryType == CategoryType.Model;
        }

        public void Execute(UIApplication app)
        {
            lock (_lock)
            {
                UIDocument uiDocument = app.ActiveUIDocument;
                if (uiDocument == null || _document == null || !uiDocument.Document.Equals(_document)) return;
                uiDocument.Selection.SetElementIds(_added.Concat(_modified)
                    .Where(id => uiDocument.Document.GetElement(id) != null).ToList());
            }
        }

        public string GetName() => "Select changed elements";
    }
}
