using System.Reflection;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitMCPCommandSet.Models.Common;
using RevitMCPSDK.API.Interfaces;

namespace RevitMCPCommandSet.Services
{
    public class RunDynamoGraphEventHandler : IExternalEventHandler, IWaitableExternalEventHandler
    {
        private readonly ManualResetEvent _resetEvent = new ManualResetEvent(false);
        private string _path;
        private string _nodeValues;

        public AIResult<object> Result { get; private set; }

        public void SetParameters(string path, string nodeValues)
        {
            _path = path;
            _nodeValues = nodeValues;
            _resetEvent.Reset();
        }

        public bool WaitForCompletion(int timeoutMilliseconds = 10000) => _resetEvent.WaitOne(timeoutMilliseconds);

        public void Execute(UIApplication app)
        {
            try
            {
                if (app.ActiveUIDocument == null)
                    throw new InvalidOperationException("No document is open in Revit");

                Type launcher = AppDomain.CurrentDomain.GetAssemblies()
                    .FirstOrDefault(a => a.GetName().Name == "DynamoRevitDS")?.GetType("Dynamo.Applications.DynamoRevit")
                    ?? throw new InvalidOperationException("Dynamo is not loaded. Open and close Dynamo once in this Revit session");
                PropertyInfo modelProperty = launcher.GetProperty("RevitDynamoModel", BindingFlags.Public | BindingFlags.Static);
                dynamic model = modelProperty.GetValue(null);
                if (model != null && model.State.ToString() == "StartedUI")
                    throw new InvalidOperationException("The Dynamo window is open. Close it first, so your graph is not replaced");

                // Two calls: the first only starts Dynamo without its window, bound to the active document.
                Launch(app, launcher, new Dictionary<string, string> { ["dynModelShutDown"] = "True" });
                model = modelProperty.GetValue(null)
                    ?? throw new InvalidOperationException("Dynamo failed to start");
                Launch(app, launcher, new Dictionary<string, string>
                {
                    ["dynPath"] = _path,
                    ["dynForceManualRun"] = "True", // opening must not run it, or it would run twice
                    ["dynModelNodesInfo"] = _nodeValues
                });

                dynamic workspace = model.CurrentWorkspace;
                if (!string.Equals((string)workspace.FileName, _path, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Dynamo could not open the graph");
                if (!(bool)workspace.RunSettings.RunEnabled)
                    throw new InvalidOperationException("Dynamo cannot run here. Activate a view that is not a perspective 3D view");
                workspace.Run(); // synchronous because of dynAutomation

                Result = ReadResult(workspace);
            }
            catch (Exception ex)
            {
                ex = (ex as TargetInvocationException)?.InnerException ?? ex;
                Result = new AIResult<object> { Success = false, Message = ex.Message };
            }
            finally
            {
                _resetEvent.Set();
            }
        }

        private static void Launch(UIApplication app, Type launcher, Dictionary<string, string> settings)
        {
            settings["dynShowUI"] = "False";
            settings["dynAutomation"] = "True";
            Type dataType = launcher.Assembly.GetType("Dynamo.Applications.DynamoRevitCommandData");
            object data = Activator.CreateInstance(dataType);
            dataType.GetProperty("Application").SetValue(data, app);
            dataType.GetProperty("JournalData").SetValue(data, settings);
            launcher.GetMethod("ExecuteCommand").Invoke(Activator.CreateInstance(launcher), new[] { data });
        }

        /// <summary>Problems of every node, and the values of the nodes at the end of the graph.</summary>
        private static AIResult<object> ReadResult(dynamic workspace)
        {
            var problems = new List<object>();
            var outputs = new List<object>();
            foreach (dynamic node in workspace.Nodes)
            {
                string name = node.Name, state = node.State.ToString();
                if (state == "Warning" || state == "PersistentWarning" || state == "Error" || state == "AstBuildBroken")
                {
                    var messages = new List<string>();
                    foreach (dynamic info in node.NodeInfos) messages.Add((string)info.Message);
                    problems.Add(new { node = name, state, messages });
                }

                bool isEnd = true;
                foreach (dynamic port in node.OutPorts)
                    if (port.Connectors.Count > 0) isEnd = false;
                if (!isEnd && !(bool)node.IsSetAsOutput) continue;

                string value = node.CachedValue?.StringData;
                if (value?.Length > 4000) value = value.Substring(0, 4000) + "... (cut)";
                outputs.Add(new { node = name, value });
            }

            return new AIResult<object>
            {
                Success = problems.Count == 0,
                Message = problems.Count == 0 ? "Graph ran without warnings" : $"Graph ran, {problems.Count} node(s) report a problem",
                Response = new { outputs, problems }
            };
        }

        public string GetName() => "RunDynamoGraph";
    }
}
