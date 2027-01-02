using System;

namespace Earthflow.Core
{
    /// <summary>The wind at one place, in the words of a weather report: how fast, and where it comes from.</summary>
    public readonly struct WindReading
    {
        static readonly string[] Names =
        {
            "north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west"
        };

        /// <summary>m/s</summary>
        public readonly double Speed;
        /// <summary>Degrees clockwise from north, from 0 up to 360.</summary>
        public readonly double From;

        public WindReading(Vec3 wind, Vec3 place)
        {
            double longitude = Sphere.Longitude(place), latitude = Sphere.Latitude(place);
            double east = Vec3.Dot(wind, Sphere.East(longitude)), north = Vec3.Dot(wind, Sphere.North(longitude, latitude));
            Speed = Math.Sqrt(east * east + north * north);
            // A west wind blows towards the east, so the direction is turned around.
            From = (Math.Atan2(-east, -north) / Sphere.Degrees + 360) % 360;
        }

        public string FromName => Names[(int)Math.Round(From / 45) % 8];
    }
}
