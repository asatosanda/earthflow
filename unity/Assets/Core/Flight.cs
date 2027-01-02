using System;

namespace Earthflow.Core
{
    /// <summary>
    /// A camera flight between two views, after van Wijk and Nuij (2003), "Smooth and efficient zooming and panning".
    /// It climbs while it travels, and the picture seems to move at the same speed all the way.
    /// </summary>
    public sealed class Flight
    {
        // How much climbing is preferred over moving sideways. Close to the 1.42 that people liked best in their test.
        public static readonly double Climb = Math.Sqrt(2);
        // Path length per second, chosen by eye.
        const double Speed = 0.55, Shortest = 1.2, Longest = 6;

        readonly Vec3 from, side;
        readonly double angle, startWidth, endWidth, bend;

        /// <summary>The length of the path as the eye sees it. Zooming by a factor of 4, or moving sideways by 0.7 of a
        /// screen, each count as about 1.</summary>
        public double Length { get; }
        public double Seconds => Math.Max(Shortest, Math.Min(Longest, Length / Speed));

        /// <param name="from">A place on the globe.</param>
        /// <param name="startWidth">How much ground the screen shows, in globe radii.</param>
        public Flight(Vec3 from, double startWidth, Vec3 to, double endWidth)
        {
            this.from = from;
            this.startWidth = startWidth;
            this.endWidth = endWidth;
            // The shortest way over the globe is part of a circle through both places.
            Vec3 across = to - from * Vec3.Dot(from, to);
            angle = Math.Atan2(across.Length, Vec3.Dot(from, to));
            side = across.Length > 1e-9 ? across.Normalized : default;
            if (angle < 1e-4 || side.Length < 0.5)
            {
                angle = 0;
                Length = Math.Abs(Math.Log(endWidth / startWidth)) / Climb;
                return;
            }
            double c = Climb * Climb, moved = c * c * angle * angle, grown = endWidth * endWidth - startWidth * startWidth;
            bend = Bend((grown + moved) / (2 * startWidth * c * angle));
            Length = (Bend((grown - moved) / (2 * endWidth * c * angle)) - bend) / Climb;
        }

        // The same as ln(√(b² + 1) - b), without losing digits when b is large.
        static double Bend(double b) => -Math.Log(Math.Abs(b) + Math.Sqrt(b * b + 1)) * Math.Sign(b);

        /// <summary>The view after a part of the path, from 0 to Length.</summary>
        public (Vec3 Place, double Width) At(double along)
        {
            if (angle == 0)
                return (from, startWidth * Math.Exp(Math.Sign(endWidth - startWidth) * Climb * along));
            double width = startWidth * Math.Cosh(bend) / Math.Cosh(Climb * along + bend);
            double moved = startWidth / (Climb * Climb) * (Math.Cosh(bend) * Math.Tanh(Climb * along + bend) - Math.Sinh(bend));
            return (from * Math.Cos(moved) + side * Math.Sin(moved), width);
        }

        /// <summary>The view after a share of the time, from 0 to 1. Starts and stops gently.</summary>
        public (Vec3 Place, double Width) AtTime(double share)
        {
            share = Math.Max(0, Math.Min(1, share));
            return At(Length * share * share * (3 - 2 * share));
        }
    }
}
