using System;

namespace Earthflow.Core
{
    /// <summary>
    /// One wind map: east and north speed at every half degree, starting at 180° W, 90° N. Each value is stored in
    /// one byte, as in the pictures that tools/wind makes. The particle shader reads the same bytes the same way.
    /// </summary>
    public sealed class WindGrid
    {
        public const int Width = 720, Height = 361;

        /// <summary>East and north for each dot, 128 being calm.</summary>
        public readonly byte[] Dots;
        /// <summary>The speed in m/s that 1 and 255 stand for.</summary>
        public readonly double Strongest;

        public WindGrid(byte[] dots, double strongest)
        {
            if (dots.Length != Width * Height * 2)
                throw new ArgumentException($"Expected {Width * Height * 2} bytes, not {dots.Length}");
            Dots = dots;
            Strongest = strongest;
        }

        /// <summary>Makes a map from a wind given as a direction and speed at each place on the globe, in m/s.</summary>
        public static WindGrid From(Func<Vec3, Vec3> wind, double strongest)
        {
            var dots = new byte[Width * Height * 2];
            for (int row = 0, i = 0; row < Height; row++)
                for (int column = 0; column < Width; column++)
                {
                    double longitude = -180 + column * 0.5, latitude = 90 - row * 0.5;
                    Vec3 v = wind(Sphere.Point(longitude, latitude));
                    dots[i++] = Encode(Vec3.Dot(v, Sphere.East(longitude)) / strongest);
                    dots[i++] = Encode(Vec3.Dot(v, Sphere.North(longitude, latitude)) / strongest);
                }
            return new WindGrid(dots, strongest);
        }

        static byte Encode(double share) => (byte)(Math.Round(share * 127) + 128);

        /// <summary>The wind at a point on the globe, in m/s, blended from the four values around it.</summary>
        public Vec3 At(Vec3 point)
        {
            double longitude = Math.Atan2(point.X, -point.Z) / Sphere.Degrees;
            double latitude = Math.Asin(Math.Max(-1, Math.Min(1, point.Y))) / Sphere.Degrees;
            double x = (longitude + 180) * 2, y = (90 - latitude) * 2;
            int left = (int)Math.Floor(x), top = Math.Min((int)y, Height - 2);
            double right = x - left, down = y - top;
            double east = 0, north = 0;
            for (int i = 0; i < 4; i++)
            {
                double share = ((i & 1) == 0 ? 1 - right : right) * (i < 2 ? 1 - down : down);
                int dot = ((top + (i >> 1)) * Width + (left + (i & 1)) % Width) * 2;
                east += share * (Dots[dot] - 128);
                north += share * (Dots[dot + 1] - 128);
            }
            return (Sphere.East(longitude) * east + Sphere.North(longitude, latitude) * north) * (Strongest / 127);
        }
    }
}
