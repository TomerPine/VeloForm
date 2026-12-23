using System.Text;
using OsmSharp.Streams;
using Veloform.Core;
using Veloform.GraphBuilder;

namespace Veloform.Tests;

public class OsmGraphBuilderTests
{
    // Five nodes around one junction (node 2):
    //
    //          4
    //          |
    //   1 ---- 2 ---- 3
    //          |
    //          5
    private const string Nodes = """
        <node id="1" version="1" lat="32.0000" lon="35.0000"></node>
        <node id="2" version="1" lat="32.0000" lon="35.0010"></node>
        <node id="3" version="1" lat="32.0000" lon="35.0020"></node>
        <node id="4" version="1" lat="32.0010" lon="35.0010"></node>
        <node id="5" version="1" lat="31.9990" lon="35.0010"></node>
        """;

    // Rises 1000 m per degree to the east: 0 m at 35°E, so 1 m at 35.001°E
    private static readonly DemTile SlopeTile = new(
        new float[,] { { 0, 500, 1000 }, { 0, 500, 1000 }, { 0, 500, 1000 } },
        northWest: new Coordinate(33, 35),
        pixelsPerDegree: 2);

    private static string Way(int id, string tags, params int[] nodes)
    {
        string refs = string.Concat(nodes.Select(n => $"<nd ref=\"{n}\" />"));
        return $"<way id=\"{id}\" version=\"1\">{refs}{tags}</way>";
    }

    private static string Tag(string key, string value) => $"<tag k=\"{key}\" v=\"{value}\" />";

    private static List<Edge> BuildFromXml(params string[] ways)
    {
        string xml = $"""
            <?xml version="1.0" encoding="UTF-8"?>
            <osm version="0.6">
            {Nodes}
            {string.Join("\n", ways)}
            </osm>
            """;
        byte[] bytes = Encoding.UTF8.GetBytes(xml);

        Func<Stream> openXml = () => new MemoryStream(bytes);
        Func<Stream, OsmStreamSource> readAsXml = stream => new XmlOsmStreamSource(stream);

        return OsmGraphBuilder.Build(openXml, readAsXml, new ElevationMap([SlopeTile]));
    }

    [Fact]
    public void Build_TwoCrossingWays_SplitsAtJunction()
    {
        List<Edge> edges = BuildFromXml(
            Way(10, Tag("highway", "residential"), 1, 2, 3),
            Way(11, Tag("highway", "residential"), 4, 2, 5));

        Assert.Equal(4, edges.Count);
        Assert.Contains(edges, e => e.FromNode == 1 && e.ToNode == 2);
        Assert.Contains(edges, e => e.FromNode == 2 && e.ToNode == 3);
        Assert.Contains(edges, e => e.FromNode == 4 && e.ToNode == 2);
        Assert.Contains(edges, e => e.FromNode == 2 && e.ToNode == 5);
    }

    [Fact]
    public void Build_SingleWay_IsOneEdge()
    {
        List<Edge> edges = BuildFromXml(Way(10, Tag("highway", "track"), 1, 2, 3));

        Edge edge = Assert.Single(edges);
        Assert.Equal(1, edge.FromNode);
        Assert.Equal(3, edge.ToNode);
        Assert.Equal("track", edge.Highway);
    }

    [Fact]
    public void Build_EdgeLength_MatchesGeometry()
    {
        List<Edge> edges = BuildFromXml(Way(10, Tag("highway", "residential"), 1, 2, 3));

        Edge edge = Assert.Single(edges);
        Assert.Equal(Geo.PathLength(edge.Geometry.ToList()), edge.LengthMeters, precision: 6);
        Assert.InRange(edge.LengthMeters, 180, 200);  // 0.002° of longitude at 32°N ≈ 189 m
    }

    [Fact]
    public void Build_Motorway_IsNotInGraph()
    {
        List<Edge> edges = BuildFromXml(Way(10, Tag("highway", "motorway"), 1, 2, 3));

        Assert.Empty(edges);
    }

    [Fact]
    public void Build_CrossingMotorway_DoesNotSplitBikeableWay()
    {
        List<Edge> edges = BuildFromXml(
            Way(10, Tag("highway", "residential"), 1, 2, 3),
            Way(11, Tag("highway", "motorway"), 4, 2, 5));

        Edge edge = Assert.Single(edges);
        Assert.Equal(1, edge.FromNode);
        Assert.Equal(3, edge.ToNode);
    }

    [Fact]
    public void Build_OnewayMinusOne_ReversesDirection()
    {
        List<Edge> edges = BuildFromXml(
            Way(10, Tag("highway", "residential") + Tag("oneway", "-1"), 1, 2, 3));

        Edge edge = Assert.Single(edges);
        Assert.True(edge.OneWay);
        Assert.Equal(3, edge.FromNode);
        Assert.Equal(1, edge.ToNode);
    }

    [Theory]
    [InlineData("oneway", "yes", true)]
    [InlineData("junction", "roundabout", true)]
    [InlineData("oneway", "no", false)]
    public void Build_OnewayTags_SetOneWay(string key, string value, bool expected)
    {
        List<Edge> edges = BuildFromXml(
            Way(10, Tag("highway", "residential") + Tag(key, value), 1, 2, 3));

        Assert.Equal(expected, Assert.Single(edges).OneWay);
    }

    [Fact]
    public void Build_OnewayButBicyclesBothWays_IsNotOneWay()
    {
        List<Edge> edges = BuildFromXml(
            Way(10, Tag("highway", "residential") + Tag("oneway", "yes") + Tag("oneway:bicycle", "no"), 1, 2, 3));

        Assert.False(Assert.Single(edges).OneWay);
    }

    [Fact]
    public void Build_KeepsSurface()
    {
        List<Edge> edges = BuildFromXml(
            Way(10, Tag("highway", "track") + Tag("surface", "gravel"), 1, 2, 3));

        Assert.Equal("gravel", Assert.Single(edges).Surface);
    }

    [Fact]
    public void Build_LongSegment_GetsPointsAtMost50MetersApart()
    {
        // Nodes 1 and 2 are 94 m apart, so one point is added between them
        List<Edge> edges = BuildFromXml(Way(10, Tag("highway", "track"), 1, 2));

        IReadOnlyList<Coordinate> points = Assert.Single(edges).Geometry;
        Assert.Equal(3, points.Count);
        Assert.Equal(35.0005, points[1].Lon, precision: 6);
    }

    [Fact]
    public void Build_Points_GetElevationFromMap()
    {
        List<Edge> edges = BuildFromXml(Way(10, Tag("highway", "track"), 1, 2));

        IReadOnlyList<Coordinate> points = Assert.Single(edges).Geometry;
        Assert.Equal(0, points[0].Elevation, precision: 6);
        Assert.Equal(0.5, points[1].Elevation, precision: 6);
        Assert.Equal(1, points[2].Elevation, precision: 6);
    }
}
