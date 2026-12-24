using Veloform.Core;

public class GeoTests
{
    [Fact]
    public void Distance_SamePoint_IsZero()
    {
        var p = new Coordinate(32.0, 35.0);
        Assert.Equal(0, Geo.Distance(p, p), precision: 3);
    }

    [Fact]
    public void Distance_OneDegreeLatitude_IsAbout111Km()
    {
        var a = new Coordinate(32.0, 35.0);
        var b = new Coordinate(33.0, 35.0);
        Assert.InRange(Geo.Distance(a, b), 110_000, 112_000);
    }



    [Fact]
    public void PathLength_EmptyList_IsZero()
    {
        var points = new List<Coordinate>();
        Assert.Equal(0, Geo.PathLength(points));
    }

    [Fact]
    public void PathLength_NullList_ArgumentNullExceptionThrown()
    {
        Assert.Throws<ArgumentNullException>(() => Geo.PathLength(null!));
    }

    [Fact]
    public void PathLength_ThreePoints_IsSumOfSegments()
    {
        var a = new Coordinate(32.0, 35.0);
        var b = new Coordinate(32.5, 35.0);
        var c = new Coordinate(33.0, 35.0);

        double expected = Geo.Distance(a, b) + Geo.Distance(b, c);

        Assert.Equal(expected, Geo.PathLength([a, b, c]), precision: 6);
    }

    [Theory]
    [InlineData(new double[] { 70, 77 }, 7, 0)]
    [InlineData(new double[] { 70, 72, 75, 77, 70 }, 7, 7)]            // the whole climb counts, up to the peak
    [InlineData(new double[] { 50, 80, 78, 100 }, 50, 0)]              // a small dip doesn't split a climb
    [InlineData(new double[] { 50, 80, 60, 100 }, 70, 20)]             // a big one does
    [InlineData(new double[] { 70, 71, 70, 71, 70, 71 }, 0, 0)]        // noise on a flat road
    [InlineData(new double[] { 70 }, 0, 0)]
    [InlineData(new double[] { }, 0, 0)]
    public void ClimbAndDescent_IgnoresNoise(double[] elevations, double expectedClimb, double expectedDescent)
    {
        List<Coordinate> points = elevations.Select(e => new Coordinate(32, 35, e)).ToList();

        (double climb, double descent) = Geo.ClimbAndDescent(points);

        Assert.Equal(expectedClimb, climb, precision: 6);
        Assert.Equal(expectedDescent, descent, precision: 6);
    }
}
