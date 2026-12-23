using OsmSharp;
using OsmSharp.Streams;
using OsmSharp.Tags;
using Veloform.Core;

namespace Veloform.GraphBuilder;

/// <summary>
/// This class will help us get a list of edges of ridable ways from the OSM .pbf file.
/// </summary>
public static class OsmGraphBuilder
{
    
    // OSM may store a long straight road as two points, which would hide any hill between them
    private const double MaxPointGapMeters = 50;

    // What we keep from each bikeable way after pass 1
    private record BikeWay(long[] Nodes, string Highway, string? Surface, bool OneWay);

    /// <summary>
    /// Builds the routing graph of all bikeable roads from an OSM file.
    /// Runs once, offline; the app loads the saved graph and never calls this.
    /// </summary>
    /// <param name="pbfPath">Path to the .osm.pbf file.</param>
    /// <param name="elevationMap">Gives every point in the graph its elevation.</param>
    /// <returns>All edges of the graph; nodes are the edges' endpoints.</returns>
    public static List<Edge> Build(string pbfPath, ElevationMap elevationMap)
    {
        Func<Stream> openFile = () => File.OpenRead(pbfPath);
        Func<Stream, OsmStreamSource> readAsPbf = stream => new PBFOsmStreamSource(stream);

        return Build(openFile, readAsPbf, elevationMap);
    }

    /// <summary>
    /// Same as <see cref="Build(string, ElevationMap)"/>, for any OSM source. Tests use it with small XML maps.
    /// </summary>
    /// <param name="openStream">Opens the OSM data. Called once per pass, so twice.</param>
    /// <param name="createSource">Wraps the stream in an OSM reader (PBF or XML).</param>
    public static List<Edge> Build(Func<Stream> openStream, Func<Stream, OsmStreamSource> createSource, ElevationMap elevationMap)
    {
        // ---- Pass 1: bikeable ways, and how many times each node is used ----
        var ways = new List<BikeWay>();
        var nodeUsage = new Dictionary<long, int>();

        using (Stream stream = openStream())
        {
            foreach (OsmGeo osmGeo in createSource(stream))
            {
                if (osmGeo is not Way way || way.Nodes == null || way.Nodes.Length < 2)
                    continue;
                if (!WayFilter.IsBikeable(way.Tags))
                    continue;

                TagsCollectionBase tags = way.Tags!;
                tags.TryGetValue("highway", out string? highway);
                tags.TryGetValue("surface", out string? surface);
                (long[] nodes, bool oneWay) = ReadDirection(way.Nodes, tags);

                ways.Add(new BikeWay(nodes, highway!, surface, oneWay));

                foreach (long id in nodes)
                    nodeUsage[id] = nodeUsage.GetValueOrDefault(id) + 1;
            }
        }

        // ---- Pass 2: coordinates, only for nodes we actually need ----
        var coords = new Dictionary<long, Coordinate>(nodeUsage.Count);

        using (Stream stream = openStream())
        {
            foreach (OsmGeo osmGeo in createSource(stream))
            {
                // OSM files list all nodes first. The first non-node means we're done.
                if (osmGeo is not Node node)
                    break;

                if (node.Id is long id && nodeUsage.ContainsKey(id)
                    && node.Latitude is double lat && node.Longitude is double lon)
                {
                    coords[id] = new Coordinate(lat, lon);
                }
            }
        }

        // ---- Pass 3: cut every way into edges at junctions ----
        var edges = new List<Edge>();

        foreach (BikeWay way in ways)
        {
            int start = 0;
            for (int i = 1; i < way.Nodes.Length; i++)
            {
                bool isLast = i == way.Nodes.Length - 1;
                bool isJunction = nodeUsage[way.Nodes[i]] >= 2;

                if (isLast || isJunction)
                {
                    Edge? edge = MakeEdge(way, start, i, coords, elevationMap);
                    if (edge != null)
                        edges.Add(edge);
                    start = i;
                }
            }
        }

        return edges;
    }

    /// <summary>
    /// Creates the edge for the part of a way between two of its node positions, inclusive.
    /// </summary>
    /// <param name="from">Index in <c>way.Nodes</c> where the edge starts.</param>
    /// <param name="to">Index in <c>way.Nodes</c> where the edge ends.</param>
    /// <param name="coords">Coordinates of the nodes, from pass 2.</param>
    /// <returns>The edge, or null if a node has no coordinates (the way leaves the map file).</returns>
    private static Edge? MakeEdge(BikeWay way, int from, int to, Dictionary<long, Coordinate> coords, ElevationMap elevationMap)
    {
        var geometry = new List<Coordinate>(to - from + 1);

        for (int i = from; i <= to; i++)
        {
            if (!coords.TryGetValue(way.Nodes[i], out Coordinate? c))
                return null;
            geometry.Add(c);
        }

        double length = Geo.PathLength(geometry);

        // OSM has no elevation, so each point of the edge (the added ones too) gets it from the DEM
        List<Coordinate> geometryWithElevation = FillGaps(geometry)
            .Select(point => point with { Elevation = elevationMap.ElevationAt(point) })
            .ToList();

        return new Edge(way.Nodes[from], way.Nodes[to], length,
                        way.Highway, way.Surface, way.OneWay, geometryWithElevation);
    }

    /// <summary>
    /// Adds points between points that are more than <see cref="MaxPointGapMeters"/> apart.
    /// </summary>
    private static List<Coordinate> FillGaps(List<Coordinate> points)
    {
        var filled = new List<Coordinate> { points[0] };

        for (int i = 1; i < points.Count; i++)
        {
            Coordinate a = points[i - 1];
            Coordinate b = points[i];

            // How many equal parts to split a-b into: 120 m gives 3 parts, so 2 points are added
            int parts = (int)Math.Ceiling(Geo.Distance(a, b) / MaxPointGapMeters);

            for (int part = 1; part < parts; part++)
            {
                double t = (double)part / parts;   // how far along a-b: 0 is a, 1 is b
                filled.Add(new Coordinate(double.Lerp(a.Lat, b.Lat, t), double.Lerp(a.Lon, b.Lon, t)));
            }
            filled.Add(b);
        }

        return filled;
    }

    private static (long[] Nodes, bool OneWay) ReadDirection(long[] nodes, TagsCollectionBase tags)
    {
        tags.TryGetValue("oneway", out string? oneway);
        tags.TryGetValue("oneway:bicycle", out string? onewayBicycle);
        tags.TryGetValue("junction", out string? junction);

        // One-way for cars, but bicycles may ride both ways
        if (onewayBicycle == "no")
            return (nodes, false);

        // One-way against the drawing direction: flip the nodes
        if (oneway == "-1")
        {
            long[] reversed = (long[])nodes.Clone();
            Array.Reverse(reversed);
            return (reversed, true);
        }

        bool isOneWay = oneway is "yes" or "1" or "true" || junction == "roundabout";
        return (nodes, isOneWay);
    }
}