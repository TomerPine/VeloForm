using BitMiracle.LibTiff.Classic;
using Veloform.Core;

namespace Veloform.GraphBuilder;

/// <summary> 
/// One tile of the elevation map (DEM): a grid of heights, about 30 m apart,
/// for an area of 1° of latitude by 1° of longitude (about 111 × 94 km in Israel).
/// </summary>
public sealed class DemTile // digital elevation model
{
    private readonly float[,] _heights;   // [row, column], from the north-west corner
    private readonly double _north;
    private readonly double _west;
    private readonly double _pixelsPerDegree;

    /// <param name="heights">Heights in meters: rows go south, columns go east.</param>
    /// <param name="northWest">Location of the first height.</param>
    public DemTile(float[,] heights, Coordinate northWest, double pixelsPerDegree)
    {
        _heights = heights;
        _north = northWest.Lat;
        _west = northWest.Lon;
        _pixelsPerDegree = pixelsPerDegree;
    }

    /// <summary>
    /// The whole degrees where the tile starts, as in its file name: N32 E035 is (32, 35).
    /// </summary>
    public (int Lat, int Lon) SouthWestCorner => ((int)Math.Round(_north) - 1, (int)Math.Round(_west));

    /// <summary>
    /// Loads a Copernicus GLO-30 GeoTIFF file.
    /// </summary>
    public static DemTile Load(string path)
    {
        Tiff.SetErrorHandler(new QuietTiffErrorHandler());
        using Tiff tiff = Tiff.Open(path, "r") ?? throw new InvalidDataException($"Can't read {path}");

        int width = tiff.GetField(TiffTag.IMAGEWIDTH)[0].ToInt();
        int height = tiff.GetField(TiffTag.IMAGELENGTH)[0].ToInt();
        double degreesPerPixel = tiff.GetField(TiffTag.GEOTIFF_MODELPIXELSCALETAG)[1].ToDoubleArray()[0];
        double[] tiePoint = tiff.GetField(TiffTag.GEOTIFF_MODELTIEPOINTTAG)[1].ToDoubleArray();
        var northWest = new Coordinate(Lat: tiePoint[4], Lon: tiePoint[3]);

        return new DemTile(ReadHeights(tiff, width, height), northWest, 1 / degreesPerPixel);
    }

    /// <summary>
    /// Height in meters at a point, interpolated between the 4 heights around it.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The point is not in this tile.</exception>
    public double ElevationAt(Coordinate point)
    {
        double row = (_north - point.Lat) * _pixelsPerDegree;
        double column = (point.Lon - _west) * _pixelsPerDegree;

        int rows = _heights.GetLength(0);
        int columns = _heights.GetLength(1);
        if (row < 0 || row > rows || column < 0 || column > columns)
            throw new ArgumentOutOfRangeException(nameof(point), point, "The point is not in this tile.");

        // After the last row or column comes the next tile, so the last height is used there (up to 30 m off)
        int top = Math.Min((int)row, rows - 1);
        int left = Math.Min((int)column, columns - 1);
        int bottom = Math.Min(top + 1, rows - 1);
        int right = Math.Min(left + 1, columns - 1);

        double north = double.Lerp(_heights[top, left], _heights[top, right], column - left);
        double south = double.Lerp(_heights[bottom, left], _heights[bottom, right], column - left);
        return double.Lerp(north, south, row - top);
    }

    // The file stores the grid in blocks, so each block is copied to its place
    private static float[,] ReadHeights(Tiff tiff, int width, int height)
    {
        int blockWidth = tiff.GetField(TiffTag.TILEWIDTH)[0].ToInt();
        int blockHeight = tiff.GetField(TiffTag.TILELENGTH)[0].ToInt();

        var heights = new float[height, width];
        var buffer = new byte[tiff.TileSize()];

        for (int blockRow = 0; blockRow < height; blockRow += blockHeight)
        {
            for (int blockColumn = 0; blockColumn < width; blockColumn += blockWidth)
            {
                if (tiff.ReadTile(buffer, 0, blockColumn, blockRow, 0, 0) < 0)
                    throw new InvalidDataException("Can't read the heights from the file.");

                int rows = Math.Min(blockHeight, height - blockRow);
                int columns = Math.Min(blockWidth, width - blockColumn);
                for (int row = 0; row < rows; row++)
                {
                    for (int column = 0; column < columns; column++)
                    {
                        int offset = (row * blockWidth + column) * sizeof(float);
                        heights[blockRow + row, blockColumn + column] = BitConverter.ToSingle(buffer, offset);
                    }
                }
            }
        }

        return heights;
    }

    // LibTiff prints a warning for every GeoTIFF tag, although it reads them correctly
    private sealed class QuietTiffErrorHandler : TiffErrorHandler
    {
        public override void WarningHandler(Tiff tif, string method, string format, params object[] args) { }
    }
}
