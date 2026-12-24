using Autodesk.Revit.UI;
using Newtonsoft.Json.Linq;
using RevitMCPCommandSet.Models.Views;
using RevitMCPCommandSet.Services.ViewManagement;
using RevitMCPSDK.API.Base;

namespace RevitMCPCommandSet.Commands.ViewManagement
{
    public class CreatePartialPlansCommand : ExternalEventCommandBase
    {
        private CreatePartialPlansEventHandler _handler => (CreatePartialPlansEventHandler)Handler;

        public override string CommandName => "create_partial_plans";

        public CreatePartialPlansCommand(UIApplication uiApp)
            : base(new CreatePartialPlansEventHandler(), uiApp)
        {
        }

        public override object Execute(JObject parameters, string requestId)
        {
            var zones = parameters?["zones"]?.ToObject<List<GridZone>>();
            if (zones == null || zones.Count == 0)
                throw new ArgumentException("zones is required");

            _handler.SetParameters(
                parameters["parentViewId"]?.Value<long>() ?? 0,
                zones,
                parameters["offset"]?.Value<double>() ?? 1000,
                parameters["scale"]?.Value<int>() ?? 0,
                parameters["viewTemplateId"]?.Value<long>() ?? 0);

            if (RaiseAndWaitForCompletion(120000))
                return _handler.Result;

            throw new TimeoutException("create_partial_plans timed out");
        }
    }
}
