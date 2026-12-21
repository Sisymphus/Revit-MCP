using Autodesk.Revit.UI;
using Newtonsoft.Json.Linq;
using RevitMCPCommandSet.Services;
using RevitMCPSDK.API.Base;

namespace RevitMCPCommandSet.Commands
{
    public class ManageDocumentsCommand : ExternalEventCommandBase
    {
        private ManageDocumentsEventHandler _handler => (ManageDocumentsEventHandler)Handler;

        public override string CommandName => "manage_documents";

        public ManageDocumentsCommand(UIApplication uiApp)
            : base(new ManageDocumentsEventHandler(), uiApp)
        {
        }

        public override object Execute(JObject parameters, string requestId)
        {
            _handler.SetParameters(
                parameters?["action"]?.Value<string>(),
                parameters?["path"]?.Value<string>(),
                parameters?["detach"]?.Value<bool>() ?? true,
                parameters?["discardChanges"]?.Value<bool>() ?? false);

            if (RaiseAndWaitForCompletion(900000))
                return _handler.Result;

            throw new TimeoutException("manage_documents timed out");
        }
    }
}
