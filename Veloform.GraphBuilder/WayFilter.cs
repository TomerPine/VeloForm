using OsmSharp.Tags;

namespace Veloform.GraphBuilder;

/// <summary>
/// Decides which OSM ways can be ridden on a bicycle.
/// </summary>
public static class WayFilter
{
    // Ridable unless access tags forbid it
    private static readonly HashSet<string> AllowedHighways = new()
    {
        "trunk", "trunk_link", "primary", "primary_link",
        "secondary", "secondary_link", "tertiary", "tertiary_link",
        "unclassified", "residential", "living_street", "service", "road",
        "track", "path", "cycleway", "bridleway",
    };

    // Ridable only when bicycles are explicitly allowed:
    private static readonly HashSet<string> NeedsBicycleTag = new() { "footway", "pedestrian" };

    private static readonly HashSet<string> BicycleAllowedValues = new() { "yes", "designated", "permissive" };
    private static readonly HashSet<string> AccessDeniedValues = new() { "no", "private" };

    public static bool IsBikeable(TagsCollectionBase? tags)
    {
        // If there are no tags, or highway, return false
        if (tags == null || !tags.TryGetValue("highway", out string? highway))
            return false;
        // If bicycles are not allowed, return false
        tags.TryGetValue("bicycle", out string? bicycle);
        if (bicycle == "no")
            return false;
        
        bool bicycleAllowed = bicycle != null && BicycleAllowedValues.Contains(bicycle);

        if (NeedsBicycleTag.Contains(highway!))
            return bicycleAllowed;

        if (!AllowedHighways.Contains(highway!))
            return false;

        if (tags.TryGetValue("access", out string? access)
            && AccessDeniedValues.Contains(access!)
            && !bicycleAllowed)
            return false;

        return true;
    }
}