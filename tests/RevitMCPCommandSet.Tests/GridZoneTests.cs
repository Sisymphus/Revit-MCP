using RevitMCPCommandSet.Models.Views;
using TUnit.Core;

namespace RevitMCPCommandSet.Tests;

public class GridZoneTests
{
    [Test]
    public async Task Intersect_PerpendicularGrids_ReturnsCrossing()
    {
        var point = GridZone.Intersect(3, 100, 0, -1, -50, 7, 1, 0);
        await Assert.That(point.Value.X).IsEqualTo(3).Within(1e-9);
        await Assert.That(point.Value.Y).IsEqualTo(7).Within(1e-9);
    }

    [Test]
    public async Task Intersect_ParallelGrids_ReturnsNull()
    {
        await Assert.That(GridZone.Intersect(0, 0, 0, 1, 5, 0, 0, -1)).IsNull();
    }
}
