using Veloform.Core;

namespace Veloform.Tests;

public class RoutingGraphTests
{
    //   1 ==== 2 ---> 3
    //  (two-way) (one-way)
    private static readonly Coordinate P1 = new(32.000, 35.000);
    private static readonly Coordinate P2 = new(32.000, 35.001);
    private static readonly Coordinate P3 = new(32.000, 35.002);

    private static RoutingGraph SampleGraph() => new(
    [
        new Edge(1, 2, 94, "residential", null, false, [P1, P2]),
        new Edge(2, 3, 94, "residential", null, true, [P2, P3]),
    ]);

    [Fact]
    public void Counts_NodesAndEdges()
    {
        RoutingGraph graph = SampleGraph();

        Assert.Equal(3, graph.NodeCount);
        Assert.Equal(2, graph.EdgeCount);
    }

    [Fact]
    public void LinksFrom_TwoWayEdge_GoesBothWays()
    {
        RoutingGraph graph = SampleGraph();

        Assert.Contains(graph.LinksFrom(1), link => link.Target == 2 && !link.Reversed);
        Assert.Contains(graph.LinksFrom(2), link => link.Target == 1 && link.Reversed);
    }

    [Fact]
    public void LinksFrom_OneWayEdge_OnlyForward()
    {
        RoutingGraph graph = SampleGraph();

        Assert.Contains(graph.LinksFrom(2), link => link.Target == 3);
        Assert.Empty(graph.LinksFrom(3));
    }

    [Fact]
    public void LinksFrom_UnknownNode_IsEmpty()
    {
        Assert.Empty(SampleGraph().LinksFrom(999));
    }

    [Fact]
    public void LocationOf_ReturnsNodeCoordinate()
    {
        RoutingGraph graph = SampleGraph();

        Assert.Equal(P1, graph.LocationOf(1));
        Assert.Equal(P3, graph.LocationOf(3));
    }

    [Fact]
    public void LocationOf_UnknownNode_Throws()
    {
        Assert.Throws<KeyNotFoundException>(() => SampleGraph().LocationOf(999));
    }

    [Fact]
    public void Constructor_NullEdges_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new RoutingGraph(null!));
    }
}
