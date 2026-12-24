using Autodesk.Revit.UI;
using Newtonsoft.Json.Linq;
using RevitMCPCommandSet.Services;
using RevitMCPSDK.API.Base;

namespace RevitMCPCommandSet.Commands
{
    public class StructuralTakeoffCommand : ExternalEventCommandBase
    {
        private StructuralTakeoffEventHandler _handler => (StructuralTakeoffEventHandler)Handler;

        public override string CommandName => "structural_takeoff";

        public StructuralTakeoffCommand(UIApplication uiApp)
            : base(new StructuralTakeoffEventHandler(), uiApp)
        {
        }

        public override object Execute(JObject parameters, string requestId)
        {
            _handler.SetParameters();

            if (RaiseAndWaitForCompletion(300000))
                return _handler.Result;

            throw new TimeoutException("structural_takeoff timed out");
        }
    }
}
