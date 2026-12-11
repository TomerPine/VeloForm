using System.Diagnostics;
using OsmSharp;
using OsmSharp.Streams;
using Veloform.GraphBuilder;

// Open the OSM file
string path = "../data/israel-and-palestine-261210.osm.pbf";
using var file = File.OpenRead(path);
var source = new PBFOsmStreamSource(file);

// Save counts for each highway value
var counts = new Dictionary<string, int>();
// Save counts for bikable routes
int bikeableCount = 0; 

var stopwatch = Stopwatch.StartNew();


foreach (OsmGeo osmGeo in source)
{
    // Skip Nodes and relations
    if (osmGeo is not Way way)
        continue;

    // Skip ways without tags
    if (way.Tags == null)
        continue;

    // Skip ways without the `highway` tag.
    if (!way.Tags.TryGetValue("highway", out string? highway))
        continue;

    
    counts[highway] = counts.GetValueOrDefault(highway) + 1;
    if (WayFilter.IsBikeable(way.Tags)) bikeableCount++;
}

stopwatch.Stop();


foreach (var pair in counts.OrderByDescending(p => p.Value))
{
    Console.WriteLine($"{pair.Key}: {pair.Value}");
}

Console.WriteLine();
Console.WriteLine($"Total ways with highway: {counts.Values.Sum()}");
Console.WriteLine($"Bikeable ways: {bikeableCount}");
Console.WriteLine($"Time: {stopwatch.Elapsed.TotalSeconds:F1}s");