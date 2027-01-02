using System;

namespace Earthflow.Core
{
    /// <summary>
    /// A camera that circles the globe with north up and looks at its center. It keeps gliding when let go.
    /// Every movement uses its exact solution over time, so it feels the same at any frame rate.
    /// </summary>
    public sealed class Orbit
    {
        public const double FieldOfView = 40;
        // Distances from the ground, in globe radii. The lowest shows about one picture dot per screen dot.
        public const double Lowest = 0.12, Highest = 3.5;
        const double MaxLatitude = 85;
        const double GlideSeconds = 0.4, KeySeconds = 0.12, ZoomSeconds = 0.12, MeasureSeconds = 0.05;

        public double Longitude { get; private set; }
        public double Latitude { get; private set; }
        public double Altitude { get; private set; } = 2.4;
        public double Distance => 1 + Altitude;
        public bool Holding { get; private set; }

        double targetAltitude = 2.4, eastSpeed, northSpeed;

        public Orbit(double longitude, double latitude)
        {
            Longitude = longitude;
            Latitude = latitude;
        }

        public Vec3 Eye => Sphere.Point(Longitude, Latitude) * Distance;

        // The screen's height on the ground, in globe radii, for each globe radius of altitude.
        static readonly double WidthPerAltitude = 2 * Math.Tan(FieldOfView / 2 * Sphere.Degrees);

        /// <summary>The height of the view on the ground straight below, in degrees of arc.</summary>
        double ViewDegrees => Altitude * WidthPerAltitude / Sphere.Degrees;

        /// <summary>A flight from here to another view.</summary>
        public Flight To(double longitude, double latitude, double altitude) => new Flight(
            Sphere.Point(Longitude, Latitude), Altitude * WidthPerAltitude,
            Sphere.Point(longitude, latitude), altitude * WidthPerAltitude);

        /// <summary>Jumps to a view of a flight and stops all gliding.</summary>
        public void Set((Vec3 Place, double Width) view)
        {
            Longitude = Sphere.Longitude(view.Place);
            Latitude = Math.Max(-MaxLatitude, Math.Min(MaxLatitude, Sphere.Latitude(view.Place)));
            Altitude = targetAltitude = Math.Max(Lowest, Math.Min(Highest, view.Width / WidthPerAltitude));
            eastSpeed = northSpeed = 0;
        }

        /// <summary>Moves the globe with the pointer. Distances are in screen heights, right and up.</summary>
        public void Drag(double right, double up, double seconds)
        {
            Holding = true;
            double east = -right * ViewDegrees, north = -up * ViewDegrees;
            Move(east, north);
            if (seconds <= 0)
                return;
            // Follows the recent speed, so holding still before letting go leaves nothing to glide.
            double keep = Math.Exp(-seconds / MeasureSeconds);
            eastSpeed = eastSpeed * keep + east / seconds * (1 - keep);
            northSpeed = northSpeed * keep + north / seconds * (1 - keep);
        }

        public void Release() => Holding = false;

        /// <summary>Steers from the keyboard, in screen heights per second.</summary>
        public void Steer(double east, double north, double seconds)
        {
            double keep = Math.Exp(-seconds / KeySeconds);
            eastSpeed = eastSpeed * keep + east * ViewDegrees * (1 - keep);
            northSpeed = northSpeed * keep + north * ViewDegrees * (1 - keep);
        }

        /// <summary>Positive steps move closer. One step changes the height by about 10%.</summary>
        public void Zoom(double steps) =>
            targetAltitude = Math.Max(Lowest, Math.Min(Highest, targetAltitude * Math.Pow(0.9, steps)));

        public void Step(double seconds)
        {
            Altitude = targetAltitude * Math.Pow(Altitude / targetAltitude, Math.Exp(-seconds / ZoomSeconds));
            if (Holding)
                return;
            double keep = Math.Exp(-seconds / GlideSeconds), glide = GlideSeconds * (1 - keep);
            Move(eastSpeed * glide, northSpeed * glide);
            eastSpeed *= keep;
            northSpeed *= keep;
        }

        void Move(double east, double north)
        {
            Longitude = Sphere.Wrap(Longitude + east / Math.Cos(Latitude * Sphere.Degrees));
            Latitude = Math.Max(-MaxLatitude, Math.Min(MaxLatitude, Latitude + north));
        }
    }
}
