using Autodesk.Revit.UI;
using Newtonsoft.Json.Linq;
using RevitMCPCommandSet.Services;
using RevitMCPSDK.API.Base;

namespace RevitMCPCommandSet.Commands
{
    public class RunDynamoGraphCommand : ExternalEventCommandBase
    {
        private RunDynamoGraphEventHandler _handler => (RunDynamoGraphEventHandler)Handler;

        public override string CommandName => "run_dynamo_graph";

        public RunDynamoGraphCommand(UIApplication uiApp)
            : base(new RunDynamoGraphEventHandler(), uiApp)
        {
        }

        public override object Execute(JObject parameters, string requestId)
        {
            _handler.SetParameters(
                parameters["path"].Value<string>(),
                parameters["nodeValues"]?.ToString() ?? "[]");

            if (RaiseAndWaitForCompletion(900000))
                return _handler.Result;

            throw new TimeoutException("run_dynamo_graph timed out");
        }
    }
}
