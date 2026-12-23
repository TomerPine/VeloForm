using System.Text;
using Veloform.Core;

namespace Veloform.Tests;

public class GraphFileTests
{
    private static List<Edge> SampleEdges() =>
    [
        new Edge(1, 2, 123.4, "residential", "asphalt", false,
            [new Coordinate(32.1234567, 35.7654321, 71.3), new Coordinate(32.1240000, 35.7660000)]),
        new Edge(2, 3, 56.7, "track", null, true,
            [new Coordinate(32.1240000, 35.7660000, -427.5), new Coordinate(32.1250000, 35.7670000), new Coordinate(32.1260000, 35.7680000)]),
    ];

    private static List<Edge> RoundTrip(List<Edge> edges)
    {
        using var stream = new MemoryStream();
        GraphFile.Write(stream, edges);
        stream.Position = 0;
        return GraphFile.Read(stream);
    }

    [Fact]
    public void RoundTrip_KeepsEdgeFields()
    {
        List<Edge> original = SampleEdges();

        List<Edge> loaded = RoundTrip(original);

        Assert.Equal(original.Count, loaded.Count);
        for (int i = 0; i < original.Count; i++)
        {
            Assert.Equal(original[i].FromNode, loaded[i].FromNode);
            Assert.Equal(original[i].ToNode, loaded[i].ToNode);
            Assert.Equal(original[i].Highway, loaded[i].Highway);
            Assert.Equal(original[i].Surface, loaded[i].Surface);
            Assert.Equal(original[i].OneWay, loaded[i].OneWay);
            Assert.Equal(original[i].LengthMeters, loaded[i].LengthMeters, precision: 3);  // stored as float
        }
    }

    [Fact]
    public void RoundTrip_KeepsGeometry()
    {
        List<Edge> original = SampleEdges();

        List<Edge> loaded = RoundTrip(original);

        for (int i = 0; i < original.Count; i++)
        {
            Assert.Equal(original[i].Geometry.Count, loaded[i].Geometry.Count);
            for (int p = 0; p < original[i].Geometry.Count; p++)
            {
                Assert.Equal(original[i].Geometry[p].Lat, loaded[i].Geometry[p].Lat, precision: 6);
                Assert.Equal(original[i].Geometry[p].Lon, loaded[i].Geometry[p].Lon, precision: 6);
                Assert.Equal(original[i].Geometry[p].Elevation, loaded[i].Geometry[p].Elevation, precision: 1);
            }
        }
    }

    [Fact]
    public void RoundTrip_EmptyGraph_IsEmpty()
    {
        Assert.Empty(RoundTrip([]));
    }

    [Fact]
    public void Read_NotAGraphFile_ThrowsInvalidDataException()
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("this is not a graph file"));

        Assert.Throws<InvalidDataException>(() => GraphFile.Read(stream));
    }

    [Fact]
    public void Read_OtherFormatVersion_ThrowsInvalidDataException()
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
        {
            writer.Write("VGRF"u8.ToArray());
            writer.Write(99);
            writer.Write(0);
        }
        stream.Position = 0;

        Assert.Throws<InvalidDataException>(() => GraphFile.Read(stream));
    }

    [Fact]
    public void Write_NullEdges_ThrowsArgumentNullException()
    {
        using var stream = new MemoryStream();

        Assert.Throws<ArgumentNullException>(() => GraphFile.Write(stream, null!));
    }
}
