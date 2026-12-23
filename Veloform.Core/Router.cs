namespace Veloform.Core;

public static class Router
{
    /// <summary>
    /// The shortest route between two nodes (Dijkstra's algorithm, weighted by edge length).
    /// </summary>
    /// <returns>The route, or null if <paramref name="end"/> can't be reached from <paramref name="start"/>.</returns>
    public static Route? ShortestRoute(RoutingGraph graph, long start, long end)
    {
        ArgumentNullException.ThrowIfNull(graph);

        var distance = new Dictionary<long, double> { [start] = 0 };
        var arrivedBy = new Dictionary<long, Link>();
        var done = new HashSet<long>();
        var queue = new PriorityQueue<long, double>();
        queue.Enqueue(start, 0);

        while (queue.TryDequeue(out long node, out double nodeDistance))
        {
            // PriorityQueue can't lower a priority, so a node may be queued more than once.
            // Only its first (shortest) dequeue counts.
            if (!done.Add(node))
                continue;

            if (node == end)
                return BuildRoute(graph, start, end, nodeDistance, arrivedBy);

            foreach (Link link in graph.LinksFrom(node))
            {
                // Relaxation: keep the way through this node if it's shorter than the best one so far
                double newDistance = nodeDistance + link.Edge.LengthMeters;
                if (newDistance < distance.GetValueOrDefault(link.Target, double.PositiveInfinity))
                {
                    distance[link.Target] = newDistance;
                    arrivedBy[link.Target] = link;
                    queue.Enqueue(link.Target, newDistance);
                }
            }
        }

        return null;
    }

    private static Route BuildRoute(RoutingGraph graph, long start, long end, double length,
                                    Dictionary<long, Link> arrivedBy)
    {
        // Walk back from the end to the start, then flip to riding order
        var links = new List<Link>();
        for (long node = end; node != start; )
        {
            Link link = arrivedBy[node];
            links.Add(link);
            node = OtherEnd(link);
        }
        links.Reverse();

        var points = new List<Coordinate> { graph.LocationOf(start) };
        foreach (Link link in links)
        {
            IReadOnlyList<Coordinate> geometry = link.Edge.Geometry;
            // Skip the first point: it's the last point of the previous link
            for (int i = 1; i < geometry.Count; i++)
                points.Add(link.Reversed ? geometry[geometry.Count - 1 - i] : geometry[i]);
        }

        return new Route(start, end, links, length, points);
    }

    private static long OtherEnd(Link link) => link.Reversed ? link.Edge.ToNode : link.Edge.FromNode;
}
