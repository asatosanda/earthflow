using System;

namespace Earthflow.Core
{
    /// <summary>
    /// Sunlight scattered once by the air. Distances are in kilometers, and the three parts of a color are red,
    /// green and blue light at 680, 550 and 440 nm. Air.cginc is the same model for the graphics card.
    /// </summary>
    public static class Air
    {
        public const double Ground = Sphere.RadiusKm, Top = Ground + 100;
        public const double GasHeight = 8, HazeHeight = 1.2, HazeForward = 0.8;
        // Scattering per km at sea level. Air molecules: the sea level optical depths of Bodhaine et al. (1999),
        // divided by the 8 km scale height. Haze and ozone: Hillaire (2020), table 1.
        public static readonly Vec3 Gas = new Vec3(0.04096, 0.09707, 0.2426) * (1 / GasHeight);
        public const double Haze = 0.003996, HazeLoss = 0.003996 + 0.0044;
        public static readonly Vec3 Ozone = new Vec3(0.000650, 0.001881, 0.000085);
        /// <summary>The table's size: the angle of the ray, and its height.</summary>
        public const int TableWidth = 128, TableHeight = 64;
        public const int Steps = 8;

        static readonly double Horizon = Math.Sqrt(Top * Top - Ground * Ground);

        public delegate Vec3 Light(double radius, double cosine);

        static double GasAt(double height) => Math.Exp(-height / GasHeight);
        static double HazeAt(double height) => Math.Exp(-height / HazeHeight);
        static double OzoneAt(double height) => Math.Max(0, 1 - Math.Abs(height - 25) / 15);

        static Vec3 Times(Vec3 a, Vec3 b) => new Vec3(a.X * b.X, a.Y * b.Y, a.Z * b.Z);
        static Vec3 Fade(Vec3 depth) => new Vec3(Math.Exp(-depth.X), Math.Exp(-depth.Y), Math.Exp(-depth.Z));

        /// <summary>Distance from a point at this radius to the top of the air, along a ray at this angle to up.</summary>
        static double ToTop(double radius, double cosine) =>
            -radius * cosine + Math.Sqrt(Math.Max(0, radius * radius * (cosine * cosine - 1) + Top * Top));

        static bool HitsGround(double radius, double cosine) =>
            cosine < 0 && radius * radius * (1 - cosine * cosine) < Ground * Ground;

        /// <summary>The share of light that gets from a point to space, added up in small steps.</summary>
        public static Vec3 ToSpace(double radius, double cosine, int steps)
        {
            double length = ToTop(radius, cosine), gas = 0, haze = 0, ozone = 0;
            for (int i = 0; i < steps; i++)
            {
                double along = length * (i + 0.5) / steps;
                double height = Math.Sqrt(radius * radius + along * along + 2 * radius * cosine * along) - Ground;
                gas += GasAt(height);
                haze += HazeAt(height);
                ozone += OzoneAt(height);
            }
            Vec3 loss = Gas * gas + new Vec3(1, 1, 1) * (HazeLoss * haze) + Ozone * ozone;
            return Fade(loss * (length / steps));
        }

        /// <summary>
        /// ToSpace for all heights and angles, worked out ahead of time. Rows and columns are spread as in Bruneton
        /// and Neyret (2008), so that they are closest together near the ground and the horizon.
        /// </summary>
        public static Vec3[] MakeTable(int steps)
        {
            var table = new Vec3[TableWidth * TableHeight];
            for (int row = 0; row < TableHeight; row++)
                for (int column = 0; column < TableWidth; column++)
                {
                    double level = Horizon * row / (TableHeight - 1);
                    double radius = Math.Sqrt(level * level + Ground * Ground);
                    double shortest = Top - radius, longest = level + Horizon;
                    double length = shortest + (longest - shortest) * column / (TableWidth - 1);
                    double cosine = length < 1e-9 ? 1 : (Horizon * Horizon - level * level - length * length) / (2 * radius * length);
                    table[row * TableWidth + column] = ToSpace(radius, Math.Max(-1, Math.Min(1, cosine)), steps);
                }
            return table;
        }

        public static Vec3 Lookup(Vec3[] table, double radius, double cosine)
        {
            double level = Math.Sqrt(Math.Max(0, radius * radius - Ground * Ground));
            double shortest = Top - radius, longest = level + Horizon;
            double x = Clamp((ToTop(radius, cosine) - shortest) / (longest - shortest)) * (TableWidth - 1);
            double y = Clamp(level / Horizon) * (TableHeight - 1);
            int left = Math.Min((int)x, TableWidth - 2), low = Math.Min((int)y, TableHeight - 2);
            x -= left;
            y -= low;
            int i = low * TableWidth + left;
            return (table[i] * (1 - x) + table[i + 1] * x) * (1 - y)
                + (table[i + TableWidth] * (1 - x) + table[i + TableWidth + 1] * x) * y;
        }

        static double Clamp(double share) => Math.Max(0, Math.Min(1, share));

        /// <summary>
        /// The light the air adds to a line of sight from space, as a share of sunlight, times pi. A white field
        /// facing the Sun without air has 1 on this scale.
        /// </summary>
        /// <param name="toSpace">ToSpace, exact or from the table.</param>
        public static Vec3 Glow(Vec3 eye, Vec3 look, Vec3 sun, int steps, Light toSpace)
        {
            // The place where the line comes closest to the center of Earth.
            double toMiddle = -Vec3.Dot(eye, look);
            Vec3 middle = eye + look * toMiddle;
            double closest = middle.Length;
            if (closest >= Top || toMiddle < 0)
                return default;
            double half = Math.Sqrt(Top * Top - closest * closest);
            bool ground = closest < Ground;
            double inner = ground ? Math.Sqrt(Ground * Ground - closest * closest) : 0;

            Vec3 gas = default, haze = default;
            // The near half of the line, and the far half if the ground is not in the way.
            for (int side = -1; side <= (ground ? -1 : 1); side += 2)
                for (int i = 0; i < steps; i++)
                {
                    // Steps are shortest where the air is thickest.
                    double share = (i + 0.5) / steps;
                    double along = side * (inner + (half - inner) * share * share);
                    double size = (half - inner) * 2 * share / steps;
                    Vec3 point = middle + look * along;
                    double radius = point.Length, height = radius - Ground;
                    double towardsSun = Vec3.Dot(point, sun) / radius;
                    if (HitsGround(radius, towardsSun))
                        continue;
                    Vec3 light = Times(toSpace(radius, towardsSun), Back(point, radius, look, toSpace)) * size;
                    gas += light * GasAt(height);
                    haze += light * HazeAt(height);
                }
            double cosine = Vec3.Dot(look, sun), g = HazeForward;
            double gasShare = 3 / (16 * Math.PI) * (1 + cosine * cosine);
            // Cornette and Shanks (1992): haze scatters mostly forward.
            double hazeShare = 3 / (8 * Math.PI) * (1 - g * g) * (1 + cosine * cosine)
                / ((2 + g * g) * Math.Pow(1 + g * g - 2 * g * cosine, 1.5));
            return (Times(gas, Gas) * gasShare + haze * (Haze * hazeShare)) * Math.PI;
        }

        /// <summary>The share of light that gets from a point back to the eye in space.</summary>
        static Vec3 Back(Vec3 point, double radius, Vec3 look, Light toSpace) =>
            toSpace(radius, -Vec3.Dot(point, look) / radius);
    }
}
