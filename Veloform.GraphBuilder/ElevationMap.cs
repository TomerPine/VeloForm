using Veloform.Core;

namespace Veloform.GraphBuilder;

/// <summary>
/// Elevation of any point, from all the DEM tiles together.
/// </summary>
public sealed class ElevationMap
{
    private readonly Dictionary<(int Lat, int Lon), DemTile> _tiles;

    public ElevationMap(IEnumerable<DemTile> tiles)
    {
        _tiles = tiles.ToDictionary(tile => tile.SouthWestCorner);
    }

    public static ElevationMap Load(string folder) =>
        new(Directory.GetFiles(folder, "*.tif").Select(DemTile.Load));

    /// <summary>
    /// Height in meters at a point. 0 where there is no tile: Copernicus has no tiles for open sea.
    /// </summary>
    public double ElevationAt(Coordinate point)
    {
        var corner = ((int)Math.Floor(point.Lat), (int)Math.Floor(point.Lon));
        return _tiles.TryGetValue(corner, out DemTile? tile) ? tile.ElevationAt(point) : 0;
    }
}
