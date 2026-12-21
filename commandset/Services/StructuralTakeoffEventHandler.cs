using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitMCPCommandSet.Models.Common;
using RevitMCPCommandSet.Utils;
using RevitMCPSDK.API.Interfaces;

namespace RevitMCPCommandSet.Services
{
    public class StructuralTakeoffEventHandler : IExternalEventHandler, IWaitableExternalEventHandler
    {
        private readonly ManualResetEvent _resetEvent = new ManualResetEvent(false);
        private const double SteelDensity = 7850; // kg/m3
        private static readonly BuiltInCategory[] ConcreteCategories =
        {
            BuiltInCategory.OST_StructuralFoundation, BuiltInCategory.OST_StructuralColumns,
            BuiltInCategory.OST_StructuralFraming, BuiltInCategory.OST_Floors, BuiltInCategory.OST_Walls
        };

        public AIResult<object> Result { get; private set; }

        public void SetParameters()
        {

            _resetEvent.Reset();
        }

        public bool WaitForCompletion(int timeoutMilliseconds = 10000) => _resetEvent.WaitOne(timeoutMilliseconds);

        public void Execute(UIApplication app)
        {
            try
            {
                var doc = app.ActiveUIDocument.Document;
                Result = new AIResult<object>
                {
                    Success = true,
                    Message = "Net quantities from the model, no waste or laps added. Linked models are not included.",
                    Response = new { members = Members(doc), rebar = Rebar(doc) }
                };
            }
            catch (Exception ex)
            {
                Result = new AIResult<object> { Success = false, Message = ex.Message };
            }
            finally
            {
                _resetEvent.Set();
            }
        }

        /// <summary>Volume per category, type, level and material. Floor finishes stay apart from the concrete.</summary>
        private static object Members(Document doc)
        {
            var rows = new List<(string Category, string Type, string Level, string Material, double Volume, double Length)>();
            foreach (Element element in new FilteredElementCollector(doc)
                         .WherePasses(new ElementMulticategoryFilter(ConcreteCategories)).WhereElementIsNotElementType())
            {
                if (IsOff(element, BuiltInParameter.WALL_STRUCTURAL_SIGNIFICANT) ||
                    IsOff(element, BuiltInParameter.FLOOR_PARAM_IS_STRUCTURAL)) continue;

                string type = doc.GetElement(element.GetTypeId()) is ElementType t ? $"{t.FamilyName}: {t.Name}" : element.Name;
                double length = (element.get_Parameter(BuiltInParameter.STRUCTURAL_FRAME_CUT_LENGTH)
                    ?? element.get_Parameter(BuiltInParameter.INSTANCE_LENGTH_PARAM))?.AsDouble() ?? 0;
                var materials = element.GetMaterialIds(false);
                foreach (ElementId id in materials)
                    rows.Add((element.Category.Name, type, LevelName(doc, element), doc.GetElement(id)?.Name ?? "?",
                        element.GetMaterialVolume(id), length));
                if (materials.Count == 0)
                    rows.Add((element.Category.Name, type, LevelName(doc, element), "(no material)",
                        element.get_Parameter(BuiltInParameter.HOST_VOLUME_COMPUTED)?.AsDouble() ?? 0, length));
            }

            return rows.GroupBy(r => (r.Category, r.Type, r.Level, r.Material))
                .OrderBy(g => g.Key.Category).ThenBy(g => g.Key.Level).ThenBy(g => g.Key.Type)
                .Select(g => new
                {
                    category = g.Key.Category, type = g.Key.Type, level = g.Key.Level, material = g.Key.Material,
                    count = g.Count(),
                    volumeM3 = Math.Round(UnitUtils.ConvertFromInternalUnits(g.Sum(r => r.Volume), UnitTypeId.CubicMeters), 3),
                    lengthM = Math.Round(UnitUtils.ConvertFromInternalUnits(g.Sum(r => r.Length), UnitTypeId.Meters), 2)
                }).ToList();
        }

        private static object Rebar(Document doc) =>
            new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_Rebar).WhereElementIsNotElementType()
                .GroupBy(bar => bar.GetTypeId())
                .Select(g =>
                {
                    Element type = doc.GetElement(g.Key);
                    double diameter = UnitUtils.ConvertFromInternalUnits(
                        type?.get_Parameter(BuiltInParameter.REBAR_BAR_DIAMETER)?.AsDouble() ?? 0, UnitTypeId.Meters);
                    double length = UnitUtils.ConvertFromInternalUnits(
                        g.Sum(bar => bar.get_Parameter(BuiltInParameter.REBAR_ELEM_TOTAL_LENGTH)?.AsDouble() ?? 0), UnitTypeId.Meters);
                    return new
                    {
                        barType = type?.Name,
                        diameterMm = Math.Round(diameter * 1000, 1),
                        bars = g.Sum(bar => bar.get_Parameter(BuiltInParameter.REBAR_ELEM_QUANTITY_OF_BARS)?.AsInteger() ?? 0),
                        lengthM = Math.Round(length, 2),
                        weightKg = Math.Round(length * Math.PI / 4 * diameter * diameter * SteelDensity, 1)
                    };
                }).OrderBy(r => r.diameterMm).ToList();

        private static bool IsOff(Element element, BuiltInParameter flag) =>
            element.get_Parameter(flag) is Parameter p && p.AsInteger() == 0;

        private static string LevelName(Document doc, Element element)
        {
            foreach (var source in new[]
                     {
                         BuiltInParameter.INSTANCE_REFERENCE_LEVEL_PARAM, BuiltInParameter.FAMILY_BASE_LEVEL_PARAM,
                         BuiltInParameter.FAMILY_LEVEL_PARAM
                     })
            {
                ElementId id = element.get_Parameter(source)?.AsElementId();
                if (id != null && doc.GetElement(id) is Level level) return level.Name;
            }
            return (doc.GetElement(element.LevelId) as Level)?.Name ?? "(no level)";
        }

        public string GetName() => "StructuralTakeoff";
    }
}
