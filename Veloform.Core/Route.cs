namespace Veloform.Core;

/// <summary>
/// A route through the graph, from <see cref="StartNode"/> to <see cref="EndNode"/>.
/// </summary>
/// <param name="Links">The links ridden, in order. Empty when start and end are the same node.</param>
/// <param name="Points">Every point along the route, in riding order, ready for GPX.</param>
public sealed record Route(
    long StartNode,
    long EndNode,
    IReadOnlyList<Link> Links,
    double LengthMeters,
    double ClimbMeters,
    double DescentMeters,
    IReadOnlyList<Coordinate> Points);
