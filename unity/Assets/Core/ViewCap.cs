using System;

namespace Earthflow.Core
{
    /// <summary>The round part of the globe that can be on screen. Particles live only there, so none are wasted.</summary>
    public static class ViewCap
    {
        /// <summary>The angle from the middle of the view to the cap's edge, in radians.</summary>
        public static double Radius(double distance, double aspect)
        {
            double corner = Math.Atan(Math.Tan(Orbit.FieldOfView / 2 * Sphere.Degrees) * Math.Sqrt(1 + aspect * aspect));
            double reach = distance * Math.Sin(corner);
            // Past 1 the corner of the screen looks into space, and the horizon is the limit.
            return reach < 1 ? Math.Asin(reach) - corner : Math.Acos(1 / distance);
        }

        /// <summary>The share of particles that must move when the cap grows, to keep them evenly spread.</summary>
        public static double Newcomers(double radiusBefore, double radiusNow) =>
            radiusNow <= radiusBefore ? 0 : 1 - (1 - Math.Cos(radiusBefore)) / (1 - Math.Cos(radiusNow));
    }
}
