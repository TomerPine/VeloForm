using System.Text;

namespace Veloform.Core;

/// <summary>
/// Saves and loads the routing graph in Veloform's binary format (.vgraph).
/// </summary>
/// <remarks>
/// Layout: header ("VGRF", version, edge count), a table of the distinct
/// highway/surface strings, then the edges. Coordinates are stored as
/// int degrees × 10^7 (about 1 cm precision), like OSM itself, and
/// elevations as short meters × 10 (10 cm precision).
/// </remarks>
public static class GraphFile
{
    private static readonly byte[] Magic = "VGRF"u8.ToArray();
    private const int Version = 2;   // raise it whenever the layout changes, so old files are rejected
    private const double CoordinateScale = 1e7;
    private const double ElevationScale = 10;
    private const int NoString = -1;

    public static void Save(string path, IReadOnlyList<Edge> edges)
    {
        using var stream = File.Create(path);
        Write(stream, edges);
    }

    public static List<Edge> Load(string path)
    {
        using var stream = File.OpenRead(path);
        return Read(stream);
    }

    /// <summary>
    /// Writes the edges to a stream in the .vgraph format.
    /// </summary>
    /// <remarks>The stream is left open.</remarks>
    public static void Write(Stream stream, IReadOnlyList<Edge> edges)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(edges);

        // Each distinct string is written once; edges refer to it by index
        var strings = new List<string>();
        var stringIndex = new Dictionary<string, int>();

        int IndexOf(string? value)
        {
            if (value == null)
                return NoString;
            if (!stringIndex.TryGetValue(value, out int index))
            {
                index = strings.Count;
                strings.Add(value);
                stringIndex[value] = index;
            }
            return index;
        }

        foreach (Edge edge in edges)
        {
            IndexOf(edge.Highway);
            IndexOf(edge.Surface);
        }

        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);

        writer.Write(Magic);
        writer.Write(Version);
        writer.Write(edges.Count);

        writer.Write(strings.Count);
        foreach (string value in strings)
            writer.Write(value);

        foreach (Edge edge in edges)
        {
            writer.Write(edge.FromNode);
            writer.Write(edge.ToNode);
            writer.Write((float)edge.LengthMeters);
            writer.Write(IndexOf(edge.Highway));
            writer.Write(IndexOf(edge.Surface));
            writer.Write(edge.OneWay);

            writer.Write(edge.Geometry.Count);
            foreach (Coordinate point in edge.Geometry)
            {
                writer.Write(ToFixed(point.Lat));
                writer.Write(ToFixed(point.Lon));
                writer.Write((short)Math.Round(point.Elevation * ElevationScale));
            }
        }
    }

    /// <summary>
    /// Reads edges from a stream in the .vgraph format.
    /// </summary>
    /// <exception cref="InvalidDataException">
    /// The stream is not a .vgraph file, or was written by another format version.
    /// </exception>
    public static List<Edge> Read(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);

        byte[] magic = reader.ReadBytes(Magic.Length);
        if (!magic.AsSpan().SequenceEqual(Magic))
            throw new InvalidDataException("Not a Veloform graph file.");

        int version = reader.ReadInt32();
        if (version != Version)
            throw new InvalidDataException(
                $"Graph file version {version} is not supported (expected {Version}). Rebuild it with Veloform.GraphBuilder.");

        int edgeCount = reader.ReadInt32();

        int stringCount = reader.ReadInt32();
        var strings = new string[stringCount];
        for (int i = 0; i < stringCount; i++)
            strings[i] = reader.ReadString();

        var edges = new List<Edge>(edgeCount);
        for (int i = 0; i < edgeCount; i++)
        {
            long from = reader.ReadInt64();
            long to = reader.ReadInt64();
            double length = reader.ReadSingle();
            string highway = strings[reader.ReadInt32()];
            int surfaceIndex = reader.ReadInt32();
            string? surface = surfaceIndex == NoString ? null : strings[surfaceIndex];
            bool oneWay = reader.ReadBoolean();

            int pointCount = reader.ReadInt32();
            var geometry = new Coordinate[pointCount];
            for (int p = 0; p < pointCount; p++)
            {
                double lat = FromFixed(reader.ReadInt32());
                double lon = FromFixed(reader.ReadInt32());
                double elevation = reader.ReadInt16() / ElevationScale;
                geometry[p] = new Coordinate(lat, lon, elevation);
            }

            edges.Add(new Edge(from, to, length, highway, surface, oneWay, geometry));
        }

        return edges;
    }

    private static int ToFixed(double degrees) => (int)Math.Round(degrees * CoordinateScale);

    private static double FromFixed(int value) => value / CoordinateScale;
}
