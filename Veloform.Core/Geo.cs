using System.Drawing;
using System.Reflection.Metadata.Ecma335;

namespace Veloform.Core;

public static class Geo
{
    // Helper class for calcualtions

    public static class Constants
    {
        public const int R = 6371000; // [meters]
        public const double ClimbThreshold = 3; // [meters]
    }
    /// <summary>
    ///  Calculates the distance bettween two coordinates using the haversine formula
    /// </summary>
    /// <param name="cordA"></param>
    /// <param name="cordB"></param>
    /// <returns>Distance in meters.</returns>
    public static double Distance(Coordinate cordA, Coordinate cordB)
    {
        
        // a = sin²(Δφ/2) + cos(φ1) · cos(φ2) · sin²(Δλ/2)
        // d = 2R · atan2(√a, √(1−a))
        double phi1 = double.DegreesToRadians(cordA.Lat);
        double phi2 = double.DegreesToRadians(cordB.Lat);
        double deltaPhi = double.DegreesToRadians(cordB.Lat - cordA.Lat);
        double deltaLambda = double.DegreesToRadians(cordB.Lon - cordA.Lon);

        double a = Math.Pow(Math.Sin(deltaPhi / 2), 2) + Math.Cos(phi1) * 
                   Math.Cos(phi2) * Math.Pow(Math.Sin(deltaLambda / 2), 2);

        return 2 * Constants.R * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        
    }


    /// <summary>
    /// Calculates the total length of a path.
    /// </summary>
    /// <param name="points">Points along the path, in order.</param>
    /// <returns>Length in meters. If fewer than two points, returns 0.</returns>
    public static double PathLength(IReadOnlyList<Coordinate> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        double len = 0;

        for(int i = 0; i < points.Count - 1; i++)
            len += Distance(points[i], points[i + 1]);
            
        return len;
        
    }

    /// <summary>
    /// Total meters climbed and descended along a path.
    /// </summary>
    /// <remarks>
    /// Elevation data is noisy, so a change of direction smaller than <see cref="Constants.ClimbThreshold"/>
    /// is ignored. Without this, a flat road would add up to a climb. 3 m gave results close to Garmin's on real rides.
    /// </remarks>
    /// <param name="points">Points along the path, in order.</param>
    public static (double Climb, double Descent) ClimbAndDescent(IReadOnlyList<Coordinate> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        if (points.Count == 0)
            return (0, 0);

        double climb = 0;
        double descent = 0;
        double legStart = points[0].Elevation; // the last peak or valley
        double legEnd = legStart;              // the farthest we got from it: the next peak or valley, so far

        foreach (Coordinate point in points)
        {
            bool sameDirection = (point.Elevation - legEnd) * (legEnd - legStart) >= 0;
            if (sameDirection)
            {
                legEnd = point.Elevation;
            }
            else if (Math.Abs(point.Elevation - legEnd) >= Constants.ClimbThreshold)
            {
                // The direction really changed: legEnd was a peak or a valley, and a new leg starts from it.
                // A smaller difference is treated as noise, and the current leg goes on.
                AddLeg();
                legStart = legEnd;
                legEnd = point.Elevation;
            }
        }
        AddLeg();

        return (climb, descent);

        void AddLeg()
        {
            double change = legEnd - legStart;

            // A leg smaller than the threshold is noise in the elevation data, so it isn't counted
            if (change >= Constants.ClimbThreshold)
                climb += change;
            else if (change <= -Constants.ClimbThreshold)
                descent -= change;
        }
    }
}
