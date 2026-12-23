using Veloform.Core;
using Veloform.GraphBuilder;

namespace Veloform.Tests;

public class DemTileTests
{
    // One height every 0.5°, from (33, 35) in the north-west:
    //
    //   100  200
    //   300  400
    private static DemTile SampleTile() => new(
        new float[,] { { 100, 200 }, { 300, 400 } },
        northWest: new Coordinate(33, 35),
        pixelsPerDegree: 2);

    [Theory]
    [InlineData(33.0, 35.0, 100)]     // exactly on each height
    [InlineData(33.0, 35.5, 200)]
    [InlineData(32.5, 35.0, 300)]
    [InlineData(32.5, 35.5, 400)]
    [InlineData(33.0, 35.25, 150)]    // halfway east
    [InlineData(32.75, 35.0, 200)]    // halfway south
    [InlineData(32.75, 35.25, 250)]   // center of all four
    [InlineData(32.0, 36.0, 400)]     // past the last height: uses it
    public void ElevationAt_InterpolatesBetweenHeights(double lat, double lon, double expected)
    {
        Assert.Equal(expected, SampleTile().ElevationAt(new Coordinate(lat, lon)), precision: 6);
    }

    [Theory]
    [InlineData(33.1, 35.5)]
    [InlineData(31.9, 35.5)]
    [InlineData(32.5, 34.9)]
    [InlineData(32.5, 36.1)]
    public void ElevationAt_OutsideTile_Throws(double lat, double lon)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => SampleTile().ElevationAt(new Coordinate(lat, lon)));
    }
}
