using System;

namespace Earthflow.Core
{
    /// <summary>
    /// Moves a point along with the wind on a globe of radius 1. The particle shader uses the midpoint method.
    /// The others are here to compare it with.
    /// </summary>
    public static class WindPath
    {
        /// <param name="wind">Speed and direction at a point, in globe radii per second.</param>
        public delegate Vec3 Step(Vec3 point, double seconds, Func<Vec3, Vec3> wind);

        /// <summary>Follows the wind at the starting point.</summary>
        public static Vec3 Euler(Vec3 p, double seconds, Func<Vec3, Vec3> wind) =>
            (p + wind(p) * seconds).Normalized;

        /// <summary>Takes half a step to look ahead, then a full step with the wind found there.</summary>
        public static Vec3 Midpoint(Vec3 p, double seconds, Func<Vec3, Vec3> wind) =>
            (p + wind(Euler(p, seconds / 2, wind)) * seconds).Normalized;

        /// <summary>The classic Runge-Kutta method: four looks at the wind per step.</summary>
        public static Vec3 FourLooks(Vec3 p, double seconds, Func<Vec3, Vec3> wind)
        {
            Vec3 a = wind(p);
            Vec3 b = wind((p + a * (seconds / 2)).Normalized);
            Vec3 c = wind((p + b * (seconds / 2)).Normalized);
            Vec3 d = wind((p + c * seconds).Normalized);
            return (p + (a + b * 2 + c * 2 + d) * (seconds / 6)).Normalized;
        }
    }
}
