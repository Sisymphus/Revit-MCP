namespace RevitMCPCommandSet.Models.Structure
{
    /// <summary>One requirement for a parameter of every element in a category.</summary>
    public class DesignRule
    {
        public string Name { get; set; } = "";
        public string Category { get; set; } = "";
        public string TypeContains { get; set; } = "";
        public string Parameter { get; set; } = "";
        public string RelativeTo { get; set; } = "";
        public string Unit { get; set; } = "";
        public double? Min { get; set; }
        public double? Max { get; set; }
        public List<string> OneOf { get; set; } = new List<string>();

        public bool Accepts(double value) =>
            (Min == null || value >= Min.Value - Tolerance(Min.Value)) &&
            (Max == null || value <= Max.Value + Tolerance(Max.Value));

        public bool Accepts(string text) =>
            OneOf.Count == 0 || OneOf.Any(o => string.Equals(o.Trim(), text.Trim(), StringComparison.OrdinalIgnoreCase));

        // Feet to millimetres and back leaves rounding noise, 400 mm must pass "min 400".
        private static double Tolerance(double limit) => 1e-6 * Math.Max(1, Math.Abs(limit));
    }
}
