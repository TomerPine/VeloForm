using Veloform.Core;

namespace Veloform.Tests;

public class RouterTests
{
    //        2
    //  100 /   \ 100
    //     1     4 ──10──► 5        6 ── 7  (not connected)
    //   50 \   / 60
    //        3
    private static readonly Coordinate P1 = new(32.000, 35.000);
    private static readonly Coordinate P2 = new(32.001, 35.001);
    private static readonly Coordinate P3 = new(31.999, 35.001);
    private static readonly Coordinate P4 = new(32.000, 35.002);
    private static readonly Coordinate P5 = new(32.000, 35.003);
    private static readonly Coordinate P6 = new(32.100, 35.100);
    private static readonly Coordinate P7 = new(32.100, 35.101);

    private static RoutingGraph SampleGraph() => new(
    [
        new Edge(1, 2, 100, "residential", null, false, [P1, P2]),
        new Edge(2, 4, 100, "residential", null, false, [P2, P4]),
        new Edge(1, 3, 50, "residential", null, false, [P1, P3]),
        new Edge(3, 4, 60, "residential", null, false, [P3, P4]),
        new Edge(4, 5, 10, "residential", null, true, [P4, P5]),
        new Edge(6, 7, 10, "residential", null, false, [P6, P7]),
    ]);

    [Fact]
    public void ShortestRoute_PicksShorterOfTwoPaths()
    {
        Route? route = Router.ShortestRoute(SampleGraph(), 1, 4);

        Assert.NotNull(route);
        Assert.Equal(110, route.LengthMeters);
        Assert.Equal(new long[] { 3, 4 }, route.Links.Select(link => link.Target));
    }

    [Fact]
    public void ShortestRoute_Points_FollowRidingOrderWithoutDuplicates()
    {
        Route? route = Router.ShortestRoute(SampleGraph(), 1, 5);

        Assert.NotNull(route);
        Assert.Equal(120, route.LengthMeters);
        Assert.Equal(new[] { P1, P3, P4, P5 }, route.Points);
    }

    [Fact]
    public void ShortestRoute_AgainstStoredDirection_ReversesPoints()
    {
        // Edges are stored 1→3 and 3→4, so this route rides both reversed
        Route? route = Router.ShortestRoute(SampleGraph(), 4, 1);

        Assert.NotNull(route);
        Assert.All(route.Links, link => Assert.True(link.Reversed));
        Assert.Equal(new[] { P4, P3, P1 }, route.Points);
    }

    [Fact]
    public void ShortestRoute_AgainstOneWay_IsNull()
    {
        Assert.Null(Router.ShortestRoute(SampleGraph(), 5, 1));
    }

    [Fact]
    public void ShortestRoute_OneWayShortcut_OnlyUsedInItsDirection()
    {
        var graph = new RoutingGraph(
        [
            new Edge(1, 2, 100, "residential", null, false, [P1, P2]),
            new Edge(2, 1, 1, "residential", null, true, [P2, P1]),
        ]);

        Assert.Equal(100, Router.ShortestRoute(graph, 1, 2)!.LengthMeters);
        Assert.Equal(1, Router.ShortestRoute(graph, 2, 1)!.LengthMeters);
    }

    [Fact]
    public void ShortestRoute_NotConnected_IsNull()
    {
        Assert.Null(Router.ShortestRoute(SampleGraph(), 1, 6));
    }

    [Fact]
    public void ShortestRoute_SameNode_IsEmptyRoute()
    {
        Route? route = Router.ShortestRoute(SampleGraph(), 1, 1);

        Assert.NotNull(route);
        Assert.Equal(0, route.LengthMeters);
        Assert.Empty(route.Links);
        Assert.Equal(new[] { P1 }, route.Points);
    }

    [Fact]
    public void ShortestRoute_NullGraph_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Router.ShortestRoute(null!, 1, 2));
    }
}
