namespace Veloform.Core;

/// <summary>
/// A piece of road between two junctions. 
/// </summary>
public record Edge(
    long FromNode,
    long ToNode,
    double LengthMeters,
    string Highway,
    string? Surface,
    bool OneWay,
    IReadOnlyList<Coordinate> Geometry); // the points of the edge. Will be used for the GPX.