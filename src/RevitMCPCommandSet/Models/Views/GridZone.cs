namespace RevitMCPCommandSet.Models.Views
{
    /// <summary>Area between two grids in one direction and two grids in the other.</summary>
    public class GridZone
    {
        public string Name { get; set; } = "";
        public List<string> GridsA { get; set; } = new List<string>();
        public List<string> GridsB { get; set; } = new List<string>();

        /// <summary>
        /// Intersection of two infinite 2D lines given as point + direction. Null when parallel.
        /// </summary>
        public static (double X, double Y)? Intersect(
            double ax, double ay, double adx, double ady,
            double bx, double by, double bdx, double bdy)
        {
            double cross = adx * bdy - ady * bdx;
            if (Math.Abs(cross) < 1e-9) return null;
            double t = ((bx - ax) * bdy - (by - ay) * bdx) / cross;
            return (ax + t * adx, ay + t * ady);
        }
    }
}
