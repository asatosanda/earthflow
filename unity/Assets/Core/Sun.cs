using System;

namespace Earthflow.Core
{
    /// <summary>
    /// The place on Earth where the Sun is straight overhead. Uses the short formula of the Astronomical Almanac,
    /// which treats Earth's path as a slightly stretched circle and is meant for 1950 to 2050.
    /// </summary>
    public static class Sun
    {
        static readonly DateTime Noon2000 = new DateTime(2000, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        public static (double Longitude, double Latitude) Overhead(DateTime utc)
        {
            double days = (utc - Noon2000).TotalDays;
            double mean = 280.460 + 0.9856474 * days;
            double anomaly = (357.528 + 0.9856003 * days) * Sphere.Degrees;
            // The Sun's place along its yearly path, and the tilt of Earth's axis.
            double along = (mean + 1.915 * Math.Sin(anomaly) + 0.020 * Math.Sin(2 * anomaly)) * Sphere.Degrees;
            double tilt = (23.439 - 0.0000004 * days) * Sphere.Degrees;
            double ascension = Math.Atan2(Math.Cos(tilt) * Math.Sin(along), Math.Cos(along)) / Sphere.Degrees;
            double latitude = Math.Asin(Math.Sin(tilt) * Math.Sin(along)) / Sphere.Degrees;
            // How far Earth has turned.
            double turned = 280.46061837 + 360.98564736629 * days;
            return (Sphere.Wrap(ascension - turned), latitude);
        }

        /// <summary>The direction to the Sun, which is so far away that it is the same everywhere on Earth.</summary>
        public static Vec3 Direction(DateTime utc)
        {
            (double longitude, double latitude) = Overhead(utc);
            return Sphere.Point(longitude, latitude);
        }
    }
}
