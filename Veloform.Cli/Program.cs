// Finds a route between two points for a ride profile, and saves it as GPX.

using System.Diagnostics;
using System.Globalization;
using Veloform.Core;

const string GraphPath = "../data/israel.vgraph";
const string GpxPath = "../data/route.gpx";

RideProfile? profile = RideProfile.All.FirstOrDefault(p => p.Name == args.ElementAtOrDefault(4));
if (args.Length != 5 || profile == null)
{
    Console.WriteLine("Usage: dotnet run -c Release -- <from lat> <from lon> <to lat> <to lon> <road|gravel|mtb>");
    return;
}

double[] numbers = args.Take(4).Select(arg => double.Parse(arg, CultureInfo.InvariantCulture)).ToArray();
var from = new Coordinate(numbers[0], numbers[1]);
var to = new Coordinate(numbers[2], numbers[3]);

var stopwatch = Stopwatch.StartNew();
var graph = new RoutingGraph(GraphFile.Load(GraphPath));
Console.WriteLine($"Graph loaded: {graph.NodeCount} nodes, {graph.EdgeCount} edges ({stopwatch.ElapsedMilliseconds} ms)");

stopwatch.Restart();
long start = graph.NearestNode(from, profile);
long end = graph.NearestNode(to, profile);
Console.WriteLine($"Nearest nodes found ({stopwatch.ElapsedMilliseconds} ms)");

// A large distance here means the profile has no road near the point
Console.WriteLine($"  Start: node {start}, {Geo.Distance(from, graph.LocationOf(start)):F0} m from the point");
Console.WriteLine($"  End:   node {end}, {Geo.Distance(to, graph.LocationOf(end)):F0} m from the point");

stopwatch.Restart();
Route? route = Router.FindRoute(graph, start, end, profile);
stopwatch.Stop();

if (route == null)
{
    Console.WriteLine($"No {profile.Name} route between the points ({stopwatch.ElapsedMilliseconds} ms)");
    return;
}

Console.WriteLine($"Route ({profile.Name}): {route.LengthMeters / 1000:F2} km, {route.Points.Count} points ({stopwatch.ElapsedMilliseconds} ms)");
Console.WriteLine($"  Climb: {route.ClimbMeters:F0} m, descent: {route.DescentMeters:F0} m");

var lengthByRoad = route.Links
    .GroupBy(link => link.Edge.Highway)
    .Select(group => (Highway: group.Key, Km: group.Sum(link => link.Edge.LengthMeters) / 1000))
    .OrderByDescending(road => road.Km);
foreach ((string highway, double km) in lengthByRoad)
    Console.WriteLine($"  {highway}: {km:F2} km");

File.WriteAllText(GpxPath, GpxWriter.Write($"Veloform {profile.Name} route", route.Points));
Console.WriteLine($"Saved: {Path.GetFullPath(GpxPath)}");
