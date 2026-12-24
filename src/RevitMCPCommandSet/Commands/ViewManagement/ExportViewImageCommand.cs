using Autodesk.Revit.UI;
using Newtonsoft.Json.Linq;
using RevitMCPCommandSet.Services.ViewManagement;
using RevitMCPSDK.API.Base;

namespace RevitMCPCommandSet.Commands.ViewManagement
{
    public class ExportViewImageCommand : ExternalEventCommandBase
    {
        private ExportViewImageEventHandler _handler => (ExportViewImageEventHandler)Handler;

        public override string CommandName => "export_view_image";

        public ExportViewImageCommand(UIApplication uiApp)
            : base(new ExportViewImageEventHandler(), uiApp)
        {
        }

        public override object Execute(JObject parameters, string requestId)
        {
            _handler.SetParameters(
                parameters?["viewId"]?.Value<long>() ?? 0,
                parameters?["pixelSize"]?.Value<int>() ?? 1600,
                parameters?["highlightIds"]?.ToObject<List<long>>() ?? new List<long>());

            if (RaiseAndWaitForCompletion(120000))
                return _handler.Result;

            throw new TimeoutException("export_view_image timed out");
        }
    }
}
