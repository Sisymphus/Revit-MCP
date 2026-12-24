using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitMCPCommandSet.Models.Common;
using RevitMCPCommandSet.Models.Views;
using RevitMCPCommandSet.Utils;
using RevitMCPSDK.API.Interfaces;

namespace RevitMCPCommandSet.Services.ViewManagement
{
    public class CreatePartialPlansEventHandler : IExternalEventHandler, IWaitableExternalEventHandler
    {
        private readonly ManualResetEvent _resetEvent = new ManualResetEvent(false);
        private long _parentViewId;
        private List<GridZone> _zones;
        private double _offsetMm;
        private int _scale;
        private long _viewTemplateId;

        public AIResult<object> Result { get; private set; }

        public void SetParameters(long parentViewId, List<GridZone> zones, double offsetMm, int scale, long viewTemplateId)
        {
            _parentViewId = parentViewId;
            _zones = zones;
            _offsetMm = offsetMm;
            _scale = scale;
            _viewTemplateId = viewTemplateId;
            _resetEvent.Reset();
        }

        public bool WaitForCompletion(int timeoutMilliseconds = 10000) => _resetEvent.WaitOne(timeoutMilliseconds);

        public void Execute(UIApplication app)
        {
            try
            {
                var doc = app.ActiveUIDocument.Document;
                var element = _parentViewId > 0 ? doc.GetElement(Utils.ElementIdExtensions.FromLong(_parentViewId)) : doc.ActiveView;
                if (!(element is ViewPlan parent) || parent.IsTemplate)
                    throw new ArgumentException("The parent view must be a plan view");

                var grids = new FilteredElementCollector(doc).OfClass(typeof(Grid)).Cast<Grid>()
                    .ToDictionary(g => g.Name);
                var usedNames = new HashSet<string>(
                    new FilteredElementCollector(doc).OfClass(typeof(View)).Select(v => v.Name),
                    StringComparer.OrdinalIgnoreCase);

                var created = new List<object>();
                var failed = new List<object>();

                using (var tx = new Transaction(doc, "Create Partial Plans"))
                {
                    tx.Start();
                    foreach (var zone in _zones)
                    {
                        // Undoes a half-made callout without losing the other zones.
                        using (var zoneTx = new SubTransaction(doc))
                        {
                            zoneTx.Start();
                            try
                            {
                                if (string.IsNullOrWhiteSpace(zone.Name))
                                    throw new ArgumentException("Zone has no name");
                                if (usedNames.Contains(zone.Name))
                                    throw new ArgumentException("A view with this name already exists, left untouched");

                                var (first, second) = GetCorners(zone, grids, parent);
                                var view = ViewSection.CreateCallout(doc, parent.Id, parent.GetTypeId(), first, second);
                                view.Name = zone.Name;
                                view.Scale = _scale > 0 ? _scale : parent.Scale;
                                if (_viewTemplateId > 0)
                                    view.ViewTemplateId = Utils.ElementIdExtensions.FromLong(_viewTemplateId);

                                zoneTx.Commit();
                                usedNames.Add(zone.Name);
                                created.Add(new { viewId = view.Id.GetValue(), name = zone.Name, scale = view.Scale });
                            }
                            catch (Exception ex)
                            {
                                zoneTx.RollBack();
                                failed.Add(new { name = zone.Name, reason = ex.Message });
                            }
                        }
                    }
                    tx.Commit();
                }

                Result = new AIResult<object>
                {
                    Success = failed.Count == 0,
                    Message = $"Created {created.Count} of {_zones.Count} partial plans from '{parent.Name}'",
                    Response = new { created, failed }
                };
            }
            catch (Exception ex)
            {
                Result = new AIResult<object> { Success = false, Message = $"Create partial plans failed: {ex.Message}" };
            }
            finally
            {
                _resetEvent.Set();
            }
        }

        /// <summary>Opposite corners of the zone, aligned to the view so rotated plans work too.</summary>
        private (XYZ, XYZ) GetCorners(GridZone zone, Dictionary<string, Grid> grids, View view)
        {
            if (zone.GridsA.Count != 2 || zone.GridsB.Count != 2)
                throw new ArgumentException("gridsA and gridsB each need exactly two grid names");

            var corners = (from a in zone.GridsA
                           from b in zone.GridsB
                           select Cross(FindLine(grids, a), FindLine(grids, b), a, b)).ToList();

            XYZ right = view.RightDirection, up = view.UpDirection;
            double offset = _offsetMm / 304.8;
            double minU = corners.Min(p => p.DotProduct(right)) - offset, maxU = corners.Max(p => p.DotProduct(right)) + offset;
            double minV = corners.Min(p => p.DotProduct(up)) - offset, maxV = corners.Max(p => p.DotProduct(up)) + offset;
            if (maxU - minU < 1e-3 || maxV - minV < 1e-3)
                throw new ArgumentException("The four grids do not enclose an area");
            return (right * minU + up * minV, right * maxU + up * maxV);
        }

        private static Line FindLine(Dictionary<string, Grid> grids, string name)
        {
            if (!grids.TryGetValue(name, out var grid))
                throw new ArgumentException($"Grid '{name}' not found");
            return grid.Curve as Line ?? throw new ArgumentException($"Grid '{name}' is not straight");
        }

        private static XYZ Cross(Line a, Line b, string nameA, string nameB)
        {
            var point = GridZone.Intersect(
                a.Origin.X, a.Origin.Y, a.Direction.X, a.Direction.Y,
                b.Origin.X, b.Origin.Y, b.Direction.X, b.Direction.Y);
            if (point == null)
                throw new ArgumentException($"Grids '{nameA}' and '{nameB}' are parallel");
            return new XYZ(point.Value.X, point.Value.Y, 0);
        }

        public string GetName() => "Create Partial Plans";
    }
}
