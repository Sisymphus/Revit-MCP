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

        public AIResult<object> Result { get; private set; }

        public void SetParameters(long viewId, int pixelSize)
        {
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
                doc.ExportImage(options);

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

        public string GetName() => "Export View Image";
    }
}
