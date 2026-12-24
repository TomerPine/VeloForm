namespace Veloform.Core;

public static class Router
{
    /// <summary>
    /// The route with the lowest cost for a profile (Dijkstra's algorithm).
    /// Edge cost = length in meters × the profile's cost factor.
    /// </summary>
    /// <returns>
    /// The route, or null if the profile has no way from <paramref name="start"/> to <paramref name="end"/>.
    /// </returns>
    public static Route? FindRoute(RoutingGraph graph, long start, long end, RideProfile profile)
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(profile);

        // Lowest cost found so far to each node. A missing node is one we haven't reached: infinity.
        var cost = new Dictionary<long, double> { [start] = 0 };
        // The link that gave each node its lowest cost, to rebuild the route at the end
        var arrivedBy = new Dictionary<long, Link>();
        // Nodes whose cost is final
        var done = new HashSet<long>();
        var queue = new PriorityQueue<long, double>();
        queue.Enqueue(start, 0);

        while (queue.TryDequeue(out long node, out double nodeCost))
        {
            // PriorityQueue can't lower a priority, so a node may be queued more than once.
            // Only its first (cheapest) dequeue counts.
            if (!done.Add(node))
                continue;

            if (node == end)
                return BuildRoute(graph, start, end, arrivedBy);

            foreach (Link link in graph.LinksFrom(node))
            {
                if (profile.CostFactor(link.Edge) is not double factor)
                    continue;

                // Relaxation: is it cheaper to reach the neighbor (link.Target) through this node?
                // If so, save the new cost and the link we came by
                double newCost = nodeCost + link.Edge.LengthMeters * factor;
                if (newCost < cost.GetValueOrDefault(link.Target, double.PositiveInfinity))
                {
                    cost[link.Target] = newCost;
                    arrivedBy[link.Target] = link;
                    queue.Enqueue(link.Target, newCost);
                }
            }
        }

        return null;
    }

    private static Route BuildRoute(RoutingGraph graph, long start, long end, Dictionary<long, Link> arrivedBy)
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

        // The real length, not the cost
        double length = links.Sum(link => link.Edge.LengthMeters);
        (double climb, double descent) = Geo.ClimbAndDescent(points);
        return new Route(start, end, links, length, climb, descent, points);
    }

    private static long OtherEnd(Link link) => link.Reversed ? link.Edge.ToNode : link.Edge.FromNode;
}
