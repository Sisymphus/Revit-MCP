using Autodesk.Revit.UI;
using Newtonsoft.Json.Linq;
using RevitMCPCommandSet.Models.Structure;
using RevitMCPCommandSet.Services;
using RevitMCPSDK.API.Base;

namespace RevitMCPCommandSet.Commands
{
    public class CheckDesignParametersCommand : ExternalEventCommandBase
    {
        private CheckDesignParametersEventHandler _handler => (CheckDesignParametersEventHandler)Handler;

        public override string CommandName => "check_design_parameters";

        public CheckDesignParametersCommand(UIApplication uiApp)
            : base(new CheckDesignParametersEventHandler(), uiApp)
        {
        }

        public override object Execute(JObject parameters, string requestId)
        {
            var rules = parameters?["rules"]?.ToObject<List<DesignRule>>();
            if (rules == null || rules.Count == 0)
                throw new ArgumentException("rules is required");
            _handler.SetParameters(rules);

            if (RaiseAndWaitForCompletion(300000))
                return _handler.Result;

            throw new TimeoutException("check_design_parameters timed out");
        }
    }
}
