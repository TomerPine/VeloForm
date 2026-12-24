using System.Runtime.CompilerServices;
using System.Xml.Linq;
using Veloform.Core;

public class GpxWriterTests
{
    /// <summary>
    /// 
    /// </summary>
    [Fact]
    public void Write_OneCoordinate_ContainsTheCoordinate()
    {
        var points = new List<Coordinate>
        {
            new Coordinate(32, 35)
        };

        string gpx = GpxWriter.Write("Track", points);

        Assert.Contains("lat=\"32.000000\"", gpx);
        Assert.Contains("lon=\"35.000000\"", gpx);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\n\t")]
    [InlineData(null)]
    public void Write_EmptyOrWhiteSpaceName_UsesDefaultTrackName(string? name)
    {
        var points = new List<Coordinate>
        {
            new Coordinate(32, 35)
        };

        string gpx = GpxWriter.Write(name!, points);

        Assert.Contains("<name>My Track</name>", gpx);
    }

    [Fact]
    public void Write_NullList_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => GpxWriter.Write("Name", null!));
    }

    [Fact]
    public void Write_TheePoints_ContainsThreePointsInOrder()
    {
        var points = new List<Coordinate>
        {
            new Coordinate(32.50, 35.0),
            new Coordinate(32.55, 35.0),
            new Coordinate(32.60, 35.0)
        };

        string gpx = GpxWriter.Write("TestName", points);

        XNamespace ns = "http://www.topografix.com/GPX/1/1";
        var trkpts = XDocument.Parse(gpx).Descendants(ns + "trkpt").ToList(); // Descendants returns all elements im the reee

        Assert.Equal(3, trkpts.Count); // Check if the gpx contains exactly three points.
        
        // Check if the points are in the correct order:
        Assert.Equal("32.500000", trkpts[0].Attribute("lat")!.Value);
        Assert.Equal("32.550000", trkpts[1].Attribute("lat")!.Value);
        Assert.Equal("32.600000", trkpts[2].Attribute("lat")!.Value);
    }

    [Fact]
    public void Write_PointWithElevation_ContainsEle()
    {
        string gpx = GpxWriter.Write("Track", [new Coordinate(32, 35, 71.3)]);

        Assert.Contains("<ele>71.3</ele>", gpx);
    }
}
