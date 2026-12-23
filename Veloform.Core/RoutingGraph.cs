namespace Veloform.Core;

/// <summary>
/// One way to leave a node: an edge, and the node it leads to.
/// </summary>
/// <param name="Reversed">True when riding the edge from ToNode to FromNode.</param>
public readonly record struct Link(Edge Edge, long Target, bool Reversed);

/// <summary>
/// The graph arranged for route search: for each node, the links that leave it.
/// </summary>
/// <remarks>
/// A two-way edge is a link from both of its nodes. A one-way edge is a link only from its FromNode,
/// so a search never rides against the direction.
/// </remarks>
public sealed class RoutingGraph
{
    private static readonly IReadOnlyList<Link> NoLinks = [];

    private readonly Dictionary<long, List<Link>> _links = new();
    private readonly Dictionary<long, Coordinate> _locations = new();

    public RoutingGraph(IReadOnlyList<Edge> edges)
    {
        ArgumentNullException.ThrowIfNull(edges);

        foreach (Edge edge in edges)
        {
            AddLink(edge.FromNode, new Link(edge, edge.ToNode, Reversed: false));
            if (!edge.OneWay)
                AddLink(edge.ToNode, new Link(edge, edge.FromNode, Reversed: true));

            _locations[edge.FromNode] = edge.Geometry[0];
            _locations[edge.ToNode] = edge.Geometry[^1];
        }

        EdgeCount = edges.Count;
    }

    public int NodeCount => _locations.Count;

    public int EdgeCount { get; }

    public IEnumerable<long> Nodes => _locations.Keys;

    /// <summary>
    /// The links that leave a node. Empty for an unknown node, or a dead end of one-way edges.
    /// </summary>
    public IReadOnlyList<Link> LinksFrom(long node) =>
        _links.TryGetValue(node, out List<Link>? links) ? links : NoLinks;

    /// <exception cref="KeyNotFoundException">The node is not in the graph.</exception>
    public Coordinate LocationOf(long node) => _locations[node];

    /// <summary>
    /// The node closest to a point, e.g. where the user clicked on the map,
    /// among the nodes that the profile can ride away from.
    /// </summary>
    /// <exception cref="InvalidOperationException">The graph has no such node.</exception>
    public long NearestNode(Coordinate point, RideProfile profile)
    {
        ArgumentNullException.ThrowIfNull(point);
        ArgumentNullException.ThrowIfNull(profile);

        long? nearest = null;
        double nearestDistance = double.MaxValue;

        foreach ((long node, Coordinate location) in _locations)
        {
            double distance = Geo.Distance(point, location);
            if (distance < nearestDistance && CanLeave(node, profile))
            {
                nearest = node;
                nearestDistance = distance;
            }
        }

        return nearest ?? throw new InvalidOperationException($"No node for the {profile.Name} profile.");
    }

    private bool CanLeave(long node, RideProfile profile) =>
        LinksFrom(node).Any(link => profile.CostFactor(link.Edge) != null);

    private void AddLink(long node, Link link)
    {
        if (!_links.TryGetValue(node, out List<Link>? links))
        {
            links = new List<Link>();
            _links[node] = links;
        }
        links.Add(link);
    }
}
