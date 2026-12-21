using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitMCPCommandSet.Models.Common;
using RevitMCPCommandSet.Models.Structure;
using RevitMCPCommandSet.Utils;
using RevitMCPSDK.API.Interfaces;

namespace RevitMCPCommandSet.Services
{
    public class CheckDesignParametersEventHandler : IExternalEventHandler, IWaitableExternalEventHandler
    {
        private readonly ManualResetEvent _resetEvent = new ManualResetEvent(false);
        private const int MaxListed = 100;
        private List<DesignRule> _rules;

        public AIResult<object> Result { get; private set; }

        public void SetParameters(List<DesignRule> rules)
        {
            _rules = rules;
            _resetEvent.Reset();
        }

        public bool WaitForCompletion(int timeoutMilliseconds = 10000) => _resetEvent.WaitOne(timeoutMilliseconds);

        public void Execute(UIApplication app)
        {
            try
            {
                var doc = app.ActiveUIDocument.Document;
                var failedIds = new List<ElementId>();
                var results = _rules.Select(rule => Check(doc, rule, failedIds)).ToList();
                app.ActiveUIDocument.Selection.SetElementIds(failedIds.Distinct().ToList());
                Result = new AIResult<object>
                {
                    Success = true,
                    Message = $"{failedIds.Distinct().Count()} element(s) fail, now selected in Revit",
                    Response = results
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

        private static object Check(Document doc, DesignRule rule, List<ElementId> failedIds)
        {
            if (CategoryResolver.ResolveToId(doc, rule.Category) == null)
                throw new ArgumentException($"Unknown category '{rule.Category}'");

            int passed = 0, failedCount = 0;
            var failed = new List<object>();
            var noValue = new List<long>();
            var elements = CategoryResolver.CollectByCategory(doc, rule.Category)
                .Where(e => TypeName(doc, e).IndexOf(rule.TypeContains ?? "", StringComparison.OrdinalIgnoreCase) >= 0)
                .ToList();

            foreach (Element element in elements)
            {
                bool? ok = Evaluate(doc, element, rule, out string value);
                if (ok == true) { passed++; continue; }
                if (ok == null) { noValue.Add(element.Id.GetValue()); continue; }

                failedCount++;
                failedIds.Add(element.Id);
                if (failed.Count < MaxListed)
                    failed.Add(new { id = element.Id.GetValue(), type = TypeName(doc, element), value });
            }

            return new
            {
                rule = rule.Name,
                status = elements.Count == 0 ? "NOT CHECKED: no elements match"
                    : failedCount > 0 ? "FAIL"
                    : noValue.Count > 0 ? "INCOMPLETE: some elements have no value" : "PASS",
                unit = string.IsNullOrEmpty(rule.RelativeTo) ? rule.Unit : $"ratio to {rule.RelativeTo}",
                elements = elements.Count,
                passed,
                failedCount,
                failed,
                noValueCount = noValue.Count,
                noValueIds = noValue.Take(MaxListed).ToList()
            };
        }

        /// <summary>Null when the element has no usable value, which must never count as a pass.</summary>
        private static bool? Evaluate(Document doc, Element element, DesignRule rule, out string text)
        {
            text = null;
            Parameter parameter = Find(doc, element, rule.Parameter);
            if (parameter == null || !parameter.HasValue) return null;

            if (rule.Min == null && rule.Max == null)
            {
                text = parameter.AsString() ?? parameter.AsValueString();
                return string.IsNullOrWhiteSpace(text) ? (bool?)null : rule.Accepts(text);
            }

            double value;
            if (!string.IsNullOrEmpty(rule.RelativeTo))
            {
                Parameter reference = Find(doc, element, rule.RelativeTo);
                if (reference == null || !IsNumber(parameter) || !IsNumber(reference) || Raw(reference) == 0) return null;
                if (parameter.Definition.GetDataType() != reference.Definition.GetDataType())
                    throw new ArgumentException($"'{rule.Parameter}' and '{rule.RelativeTo}' measure different things");
                value = Raw(parameter) / Raw(reference);
            }
            else
            {
                if (!IsNumber(parameter)) return null;
                value = Raw(parameter);
                ForgeTypeId spec = parameter.Definition.GetDataType();
                if (parameter.StorageType == StorageType.Double && UnitUtils.IsMeasurableSpec(spec))
                {
                    ForgeTypeId unit = UnitFor(rule.Unit);
                    if (unit == null || !UnitUtils.IsValidUnit(spec, unit))
                        throw new ArgumentException($"Unit '{rule.Unit}' does not fit parameter '{rule.Parameter}'");
                    value = UnitUtils.ConvertFromInternalUnits(value, unit);
                }
            }

            text = Math.Round(value, 4).ToString(System.Globalization.CultureInfo.InvariantCulture);
            return rule.Accepts(value);
        }

        private static ForgeTypeId UnitFor(string unit)
        {
            switch (unit)
            {
                case "mm": return UnitTypeId.Millimeters;
                case "cm": return UnitTypeId.Centimeters;
                case "m": return UnitTypeId.Meters;
                case "mm2": return UnitTypeId.SquareMillimeters;
                case "cm2": return UnitTypeId.SquareCentimeters;
                case "m2": return UnitTypeId.SquareMeters;
                case "m3": return UnitTypeId.CubicMeters;
                case "deg": return UnitTypeId.Degrees;
                case "MPa": return UnitTypeId.Megapascals;
                case "kN": return UnitTypeId.Kilonewtons;
                default: return null;
            }
        }

        private static bool IsNumber(Parameter p) =>
            p.HasValue && (p.StorageType == StorageType.Double || p.StorageType == StorageType.Integer);

        private static double Raw(Parameter p) =>
            p.StorageType == StorageType.Integer ? p.AsInteger() : p.AsDouble();

        /// <summary>By name or BuiltInParameter name, on the element first and then on its type.</summary>
        private static Parameter Find(Document doc, Element element, string name)
        {
            foreach (Element source in new[] { element, doc.GetElement(element.GetTypeId()) })
            {
                if (source == null) continue;
                Parameter parameter = Enum.TryParse(name, out BuiltInParameter builtIn)
                    ? source.get_Parameter(builtIn) : source.LookupParameter(name);
                if (parameter != null) return parameter;
            }
            return null;
        }

        private static string TypeName(Document doc, Element element) =>
            doc.GetElement(element.GetTypeId()) is ElementType type ? $"{type.FamilyName}: {type.Name}" : element.Name;

        public string GetName() => "CheckDesignParameters";
    }
}
