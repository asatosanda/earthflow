using System;

namespace Earthflow.Core
{
    /// <summary>
    /// Places on a globe of radius 1. Y points to the north pole, and longitude 0 on the equator is at -Z.
    /// Unity's axes are left-handed, so east is on the right when seen from outside.
    /// </summary>
    public static class Sphere
    {
        public const double Degrees = Math.PI / 180;
        public const double RadiusKm = 6371;

        public static Vec3 Point(double longitude, double latitude)
        {
            double lon = longitude * Degrees, lat = latitude * Degrees;
            return new Vec3(Math.Cos(lat) * Math.Sin(lon), Math.Sin(lat), -Math.Cos(lat) * Math.Cos(lon));
        }

        public static Vec3 East(double longitude) =>
            new Vec3(Math.Cos(longitude * Degrees), 0, Math.Sin(longitude * Degrees));

        public static Vec3 North(double longitude, double latitude)
        {
            double lon = longitude * Degrees, lat = latitude * Degrees;
            return new Vec3(-Math.Sin(lat) * Math.Sin(lon), Math.Cos(lat), Math.Sin(lat) * Math.Cos(lon));
        }

        /// <summary>Wraps a longitude to -180 up to 180.</summary>
        public static double Wrap(double longitude) => longitude - 360 * Math.Floor((longitude + 180) / 360);
    }
}
