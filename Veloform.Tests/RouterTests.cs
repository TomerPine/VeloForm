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
    public void FindRoute_PicksShorterOfTwoPaths()
    {
        Route? route = Router.FindRoute(SampleGraph(), 1, 4, RideProfile.Road);

        Assert.NotNull(route);
        Assert.Equal(110, route.LengthMeters);
        Assert.Equal(new long[] { 3, 4 }, route.Links.Select(link => link.Target));
    }

    [Fact]
    public void FindRoute_Points_FollowRidingOrderWithoutDuplicates()
    {
        Route? route = Router.FindRoute(SampleGraph(), 1, 5, RideProfile.Road);

        Assert.NotNull(route);
        Assert.Equal(120, route.LengthMeters);
        Assert.Equal(new[] { P1, P3, P4, P5 }, route.Points);
    }

    [Fact]
    public void FindRoute_AgainstStoredDirection_ReversesPoints()
    {
        // Edges are stored 1→3 and 3→4, so this route rides both reversed
        Route? route = Router.FindRoute(SampleGraph(), 4, 1, RideProfile.Road);

        Assert.NotNull(route);
        Assert.All(route.Links, link => Assert.True(link.Reversed));
        Assert.Equal(new[] { P4, P3, P1 }, route.Points);
    }

    [Fact]
    public void FindRoute_AgainstOneWay_IsNull()
    {
        Assert.Null(Router.FindRoute(SampleGraph(), 5, 1, RideProfile.Road));
    }

    [Fact]
    public void FindRoute_OneWayShortcut_OnlyUsedInItsDirection()
    {
        var graph = new RoutingGraph(
        [
            new Edge(1, 2, 100, "residential", null, false, [P1, P2]),
            new Edge(2, 1, 1, "residential", null, true, [P2, P1]),
        ]);

        Assert.Equal(100, Router.FindRoute(graph, 1, 2, RideProfile.Road)!.LengthMeters);
        Assert.Equal(1, Router.FindRoute(graph, 2, 1, RideProfile.Road)!.LengthMeters);
    }

    [Fact]
    public void FindRoute_NotConnected_IsNull()
    {
        Assert.Null(Router.FindRoute(SampleGraph(), 1, 6, RideProfile.Road));
    }

    [Fact]
    public void FindRoute_SameNode_IsEmptyRoute()
    {
        Route? route = Router.FindRoute(SampleGraph(), 1, 1, RideProfile.Road);

        Assert.NotNull(route);
        Assert.Equal(0, route.LengthMeters);
        Assert.Empty(route.Links);
        Assert.Equal(new[] { P1 }, route.Points);
    }

    [Fact]
    public void FindRoute_NullGraph_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Router.FindRoute(null!, 1, 2, RideProfile.Road));
    }

    // Two ways from 1 to 4: 100 m of dirt through 2, or 300 m of paved road through 3
    private static RoutingGraph DirtOrPavedGraph() => new(
    [
        new Edge(1, 2, 50, "track", null, false, [P1, P2]),
        new Edge(2, 4, 50, "track", null, false, [P2, P4]),
        new Edge(1, 3, 150, "residential", null, false, [P1, P3]),
        new Edge(3, 4, 150, "residential", null, false, [P3, P4]),
    ]);

    [Theory]
    [InlineData("road", 300)]
    [InlineData("gravel", 100)]
    [InlineData("mtb", 100)]
    public void FindRoute_SamePoints_DependsOnProfile(string profileName, double expectedLength)
    {
        RideProfile profile = RideProfile.All.Single(p => p.Name == profileName);

        Assert.Equal(expectedLength, Router.FindRoute(DirtOrPavedGraph(), 1, 4, profile)!.LengthMeters);
    }

    [Fact]
    public void FindRoute_OnlyDirt_IsNullForRoad()
    {
        var graph = new RoutingGraph([new Edge(1, 2, 50, "track", null, false, [P1, P2])]);

        Assert.Null(Router.FindRoute(graph, 1, 2, RideProfile.Road));
        Assert.NotNull(Router.FindRoute(graph, 1, 2, RideProfile.Gravel));
    }

    [Fact]
    public void FindRoute_LengthMeters_IsRealLengthNotCost()
    {
        var graph = new RoutingGraph([new Edge(1, 2, 50, "trunk", null, false, [P1, P2])]);

        Assert.Equal(50, Router.FindRoute(graph, 1, 2, RideProfile.Gravel)!.LengthMeters);
    }

    [Theory]
    [InlineData(-1, "residential")]   // detour just short enough to be worth it
    [InlineData(+1, "trunk")]         // detour just too long
    public void FindRoute_DetourAroundTrunk_DependsOnCostFactor(double extraMeters, string expectedHighway)
    {
        RideProfile road = RideProfile.Road;
        double breakEven = 100 * road.Trunk / road.QuietRoad;

        var graph = new RoutingGraph(
        [
            new Edge(1, 2, 100, "trunk", null, false, [P1, P2]),
            new Edge(1, 2, breakEven + extraMeters, "residential", null, false, [P1, P2]),
        ]);

        Route route = Router.FindRoute(graph, 1, 2, road)!;

        Assert.Equal(expectedHighway, Assert.Single(route.Links).Edge.Highway);
    }

    [Fact]
    public void FindRoute_Reversed_SwapsClimbAndDescent()
    {
        var graph = new RoutingGraph(
        [
            new Edge(1, 2, 500, "residential", null, false,
                [P1 with { Elevation = 50 }, P3 with { Elevation = 90 }, P2 with { Elevation = 80 }]),
        ]);

        Route there = Router.FindRoute(graph, 1, 2, RideProfile.Road)!;
        Route back = Router.FindRoute(graph, 2, 1, RideProfile.Road)!;

        Assert.Equal((40, 10), (there.ClimbMeters, there.DescentMeters));
        Assert.Equal((10, 40), (back.ClimbMeters, back.DescentMeters));
    }
}
