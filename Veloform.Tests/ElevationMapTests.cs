using Veloform.Core;
using Veloform.GraphBuilder;

namespace Veloform.Tests;

public class ElevationMapTests
{
    // A tile where every height is the same, so the result shows which tile was used
    private static DemTile FlatTile(int lat, int lon, float height) => new(
        new float[,] { { height, height }, { height, height } },
        northWest: new Coordinate(lat + 1, lon),
        pixelsPerDegree: 2);

    [Theory]
    [InlineData(32.6, 35.3, 100)]    // in tile (32, 35)
    [InlineData(32.6, 34.9, 200)]    // in tile (32, 34)
    [InlineData(31.8, 35.3, 300)]    // in tile (31, 35)
    [InlineData(33.5, 34.5, 0)]      // no tile there: sea
    public void ElevationAt_UsesTheTileOfThePoint(double lat, double lon, double expected)
    {
        var map = new ElevationMap([FlatTile(32, 35, 100), FlatTile(32, 34, 200), FlatTile(31, 35, 300)]);

        Assert.Equal(expected, map.ElevationAt(new Coordinate(lat, lon)));
    }
}
