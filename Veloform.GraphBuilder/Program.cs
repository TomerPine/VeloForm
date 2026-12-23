using System.Diagnostics;
using Veloform.Core;
using Veloform.GraphBuilder;

string osmPath = "../data/israel-and-palestine-261210.osm.pbf";
string demFolder = "../data/dem";
string graphPath = "../data/israel.vgraph";

// Build
var stopwatch = Stopwatch.StartNew();
List<Edge> edges = OsmGraphBuilder.Build(osmPath, ElevationMap.Load(demFolder));
stopwatch.Stop();

int nodeCount = edges.SelectMany(e => new[] { e.FromNode, e.ToNode }).Distinct().Count();
double totalKm = edges.Sum(e => e.LengthMeters) / 1000;

Console.WriteLine($"Nodes: {nodeCount}");
Console.WriteLine($"Edges: {edges.Count}");
Console.WriteLine($"Points: {edges.Sum(e => e.Geometry.Count)}");
Console.WriteLine($"Total length: {totalKm:F0} km");
Console.WriteLine($"Build time: {stopwatch.Elapsed.TotalSeconds:F1}s");

// Save
GraphFile.Save(graphPath, edges);
double sizeMb = new FileInfo(graphPath).Length / (1024.0 * 1024.0);
Console.WriteLine($"Saved: {Path.GetFullPath(graphPath)} ({sizeMb:F1} MB)");

// Load it back, to check the file and measure what the app will wait for
stopwatch.Restart();
List<Edge> loaded = GraphFile.Load(graphPath);
stopwatch.Stop();
Console.WriteLine($"Load time: {stopwatch.Elapsed.TotalSeconds:F1}s ({loaded.Count} edges)");
