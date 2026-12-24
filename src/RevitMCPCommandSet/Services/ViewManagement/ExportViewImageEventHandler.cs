using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitMCPCommandSet.Models.Common;
using RevitMCPCommandSet.Utils;
using RevitMCPSDK.API.Interfaces;

namespace RevitMCPCommandSet.Services.ViewManagement
{
    public class ExportViewImageEventHandler : IExternalEventHandler, IWaitableExternalEventHandler
    {
        private readonly ManualResetEvent _resetEvent = new ManualResetEvent(false);
        private long _viewId;
        private int _pixelSize;
        private List<long> _highlightIds;

        public AIResult<object> Result { get; private set; }

        public void SetParameters(long viewId, int pixelSize, List<long> highlightIds)
        {
            _highlightIds = highlightIds;
            _viewId = viewId;
            _pixelSize = pixelSize;
            _resetEvent.Reset();
        }

        public bool WaitForCompletion(int timeoutMilliseconds = 10000) => _resetEvent.WaitOne(timeoutMilliseconds);

        public void Execute(UIApplication app)
        {
            try
            {
                var doc = app.ActiveUIDocument.Document;
                var view = _viewId > 0 ? doc.GetElement(Utils.ElementIdExtensions.FromLong(_viewId)) as View : doc.ActiveView;
                if (view == null || !view.CanBePrinted)
                    throw new ArgumentException("Not a view or sheet that Revit can export as an image");

                // Revit appends the view name to the file name, so find the result in a folder of its own.
                string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "RevitMcpImage_" + Guid.NewGuid().ToString("N"));
                System.IO.Directory.CreateDirectory(folder);

                var options = new ImageExportOptions
                {
                    ExportRange = ExportRange.SetOfViews,
                    FilePath = System.IO.Path.Combine(folder, "view"),
                    HLRandWFViewsFileType = ImageFileType.PNG,
                    ShadowViewsFileType = ImageFileType.PNG,
                    ZoomType = ZoomFitType.FitToPage,
                    FitDirection = FitDirectionType.Horizontal,
                    PixelSize = _pixelSize
                };
                options.SetViewsAndSheets(new List<ElementId> { view.Id });
                // The image shows selected elements in the selection color; the change tracker selects every
                // element an MCP command added, so clear the selection for the export and put it back afterwards.
                var selection = app.ActiveUIDocument.Selection;
                var selected = selection.GetElementIds();
                selection.SetElementIds(new List<ElementId>());
                try
                {
                    if (_highlightIds.Count == 0)
                    {
                        doc.ExportImage(options);
                    }
                    else
                    {
                        // Rolled back after the export, so the view keeps its own graphics.
                        using (var group = new TransactionGroup(doc, "Highlight for image"))
                        {
                            group.Start();
                            Highlight(doc, view);
                            doc.ExportImage(options);
                            group.RollBack();
                        }
                    }
                }
                finally
                {
                    selection.SetElementIds(selected);
                }

                Result = new AIResult<object>
                {
                    Success = true,
                    Message = $"Exported '{view.Title}'",
                    Response = new { path = System.IO.Directory.GetFiles(folder, "*.png").Single(), viewId = view.Id.GetValue(), viewName = view.Title }
                };
            }
            catch (Exception ex)
            {
                Result = new AIResult<object> { Success = false, Message = $"Export view image failed: {ex.Message}" };
            }
            finally
            {
                _resetEvent.Set();
            }
        }

        private void Highlight(Document doc, View view)
        {
            if (!view.AreGraphicsOverridesAllowed())
                throw new ArgumentException("Elements cannot be highlighted on this view, use a model view instead of a sheet");

            var red = new Color(230, 30, 30);
            ElementId solid = new FilteredElementCollector(doc).OfClass(typeof(FillPatternElement))
                .Cast<FillPatternElement>().First(p => p.GetFillPattern().IsSolidFill).Id;
            var style = new OverrideGraphicSettings()
                .SetProjectionLineColor(red).SetCutLineColor(red)
                .SetSurfaceForegroundPatternColor(red).SetSurfaceForegroundPatternId(solid)
                .SetCutForegroundPatternColor(red).SetCutForegroundPatternId(solid);

            using (var tx = new Transaction(doc, "Highlight"))
            {
                tx.Start();
                foreach (ElementId id in _highlightIds.Select(Utils.ElementIdExtensions.FromLong).Where(id => doc.GetElement(id) != null))
                    view.SetElementOverrides(id, style);
                tx.Commit();
            }
        }

        public string GetName() => "Export View Image";
    }
}
