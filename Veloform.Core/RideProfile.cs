namespace Veloform.Core;

/// <summary>
/// How much a type of ride likes each kind of road.
/// </summary>
/// <remarks>
/// Each value is a cost factor: 1 is ideal, and 4 means a detour up to 4 times longer is better.
/// Null means the profile never rides there.
/// </remarks>
public sealed record RideProfile(
    string Name,
    double? UnpavedTrack,
    double? UnpavedPath,
    double Cycleway,
    double QuietRoad,
    double Secondary,
    double Primary,
    double Trunk)
{
    // No unpaved roads at all: road tires are pumped too hard for them
    public static readonly RideProfile Road = new("road",
        UnpavedTrack: null, UnpavedPath: null, Cycleway: 1, QuietRoad: 1, Secondary: 1.2, Primary: 2, Trunk: 4);
    // Can go on road
    public static readonly RideProfile Gravel = new("gravel",
        UnpavedTrack: 1, UnpavedPath: 1.5, Cycleway: 1.5, QuietRoad: 2, Secondary: 4, Primary: 7, Trunk: 10);

    public static readonly RideProfile Mtb = new("mtb",
        UnpavedTrack: 1, UnpavedPath: 1, Cycleway: 2, QuietRoad: 3, Secondary: 5, Primary: 8, Trunk: 12);

    public static IReadOnlyList<RideProfile> All { get; } = [Road, Gravel, Mtb];

    private static readonly HashSet<string> PavedSurfaces =
    [
        "paved", "asphalt", "concrete", "concrete:plates", "concrete:lanes",
        "paving_stones", "interlock", "bricks", "sett", "cobblestone", "wood", "metal",
    ];

    /// <returns>The factor to multiply the edge's length by, or null if the profile can't ride it.</returns>
    public double? CostFactor(Edge edge)
    {
        if (!IsPaved(edge))
            return edge.Highway is "path" or "bridleway" ? UnpavedPath : UnpavedTrack;

        return edge.Highway switch
        {
            "trunk" or "trunk_link" => Trunk,
            "primary" or "primary_link" => Primary,
            "secondary" or "secondary_link" => Secondary,
            "cycleway" or "footway" or "pedestrian" or "track" or "path" or "bridleway" => Cycleway,
            _ => QuietRoad,
        };
    }

    // Most tracks and paths in OSM have no surface tag. Guessing "unpaved" keeps road bikes off dirt.
    private static bool IsPaved(Edge edge) =>
        edge.Surface == null
            ? edge.Highway is not ("track" or "path" or "bridleway")
            : PavedSurfaces.Contains(edge.Surface);
}
