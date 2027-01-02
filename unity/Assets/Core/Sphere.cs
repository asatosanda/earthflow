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

        public static double Longitude(Vec3 point) => Math.Atan2(point.X, -point.Z) / Degrees;
        public static double Latitude(Vec3 point) => Math.Asin(Math.Max(-1, Math.Min(1, point.Y))) / Degrees;

        /// <summary>The place where a line from the eye first meets the globe, or null if it misses.</summary>
        public static Vec3? Hit(Vec3 eye, Vec3 look)
        {
            look = look.Normalized;
            double toMiddle = -Vec3.Dot(eye, look);
            double missSquared = (eye + look * toMiddle).Length * (eye + look * toMiddle).Length;
            if (toMiddle < 0 || missSquared > 1)
                return null;
            return (eye + look * (toMiddle - Math.Sqrt(1 - missSquared))).Normalized;
        }

        /// <summary>Wraps a longitude to -180 up to 180.</summary>
        public static double Wrap(double longitude) => longitude - 360 * Math.Floor((longitude + 180) / 360);
    }
}
