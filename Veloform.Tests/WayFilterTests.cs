using OsmSharp.Tags;
using Veloform.GraphBuilder;

namespace Veloform.Tests;

public class WayFilterTests
{
    private static TagsCollection Tags(params string?[] keysAndValues)
    {
        var tags = new TagsCollection();
        for (int i = 0; i < keysAndValues.Length; i += 2)
        {
            if (keysAndValues[i + 1] != null)
                tags.Add(keysAndValues[i]!, keysAndValues[i + 1]!);
        }
        return tags;
    }

    [Theory]
    [InlineData("residential", null, null, true)]
    [InlineData("track", null, null, true)]
    [InlineData("cycleway", null, null, true)]
    [InlineData("trunk", null, null, true)]
    [InlineData("motorway", null, null, false)]
    [InlineData("steps", null, null, false)]
    [InlineData("construction", null, null, false)]
    [InlineData("contruction", null, null, false)]          // typo found in the real data
    [InlineData("footway", null, null, false)]
    [InlineData("footway", "yes", null, true)]
    [InlineData("pedestrian", "designated", null, true)]
    [InlineData("residential", "no", null, false)]
    [InlineData("service", null, "private", false)]
    [InlineData("service", "yes", "private", true)]
    [InlineData("track", null, "no", false)]
    public void IsBikeable_ByTags(string highway, string? bicycle, string? access, bool expected)
    {
        var tags = Tags("highway", highway, "bicycle", bicycle, "access", access);

        Assert.Equal(expected, WayFilter.IsBikeable(tags));
    }

    [Fact]
    public void IsBikeable_NullTags_IsFalse()
    {
        Assert.False(WayFilter.IsBikeable(null));
    }

    [Fact]
    public void IsBikeable_NoHighwayTag_IsFalse()
    {
        Assert.False(WayFilter.IsBikeable(Tags("surface", "asphalt")));
    }
}
