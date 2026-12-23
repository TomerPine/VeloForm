using Veloform.Core;

namespace Veloform.Tests;

public class RideProfileTests
{
    private static Edge MakeEdge(string highway, string? surface) =>
        new(1, 2, 100, highway, surface, false, [new Coordinate(32, 35), new Coordinate(32, 35.001)]);

    [Theory]
    [InlineData("track", null)]          // no surface tag: assume dirt
    [InlineData("path", null)]
    [InlineData("track", "gravel")]
    [InlineData("residential", "unpaved")]
    [InlineData("cycleway", "compacted")]
    public void CostFactor_Unpaved_IsForbiddenForRoadOnly(string highway, string? surface)
    {
        Edge edge = MakeEdge(highway, surface);

        Assert.Null(RideProfile.Road.CostFactor(edge));
        Assert.NotNull(RideProfile.Gravel.CostFactor(edge));
        Assert.NotNull(RideProfile.Mtb.CostFactor(edge));
    }

    [Theory]
    [InlineData("residential", null)]    // no surface tag: assume paved
    [InlineData("track", "asphalt")]
    [InlineData("path", "paving_stones")]
    [InlineData("cycleway", null)]
    public void CostFactor_Paved_IsIdealForRoad(string highway, string? surface)
    {
        Assert.Equal(1, RideProfile.Road.CostFactor(MakeEdge(highway, surface)));
    }

    [Fact]
    public void CostFactor_BusierRoads_CostMoreInEveryProfile()
    {
        string[] quietToBusy = ["residential", "secondary", "primary", "trunk"];

        foreach (RideProfile profile in RideProfile.All)
        {
            var factors = quietToBusy.Select(highway => profile.CostFactor(MakeEdge(highway, null))!.Value).ToList();
            Assert.Equal(factors.Order(), factors);
        }
    }

    [Fact]
    public void CostFactor_LinkRoads_CostLikeTheirMainRoad()
    {
        foreach (RideProfile profile in RideProfile.All)
        {
            Assert.Equal(profile.Trunk, profile.CostFactor(MakeEdge("trunk_link", null)));
            Assert.Equal(profile.Primary, profile.CostFactor(MakeEdge("primary_link", null)));
            Assert.Equal(profile.Secondary, profile.CostFactor(MakeEdge("secondary_link", null)));
        }
    }

    [Fact]
    public void CostFactor_Unpaved_TellsPathFromTrack()
    {
        RideProfile gravel = RideProfile.Gravel;

        Assert.Equal(gravel.UnpavedPath, gravel.CostFactor(MakeEdge("path", null)));
        Assert.Equal(gravel.UnpavedTrack, gravel.CostFactor(MakeEdge("track", null)));
    }
}
