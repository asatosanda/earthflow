using System;
using System.Collections.Generic;

namespace Earthflow.Core
{
    /// <summary>What the camera sees: enough to decide which tiles matter.</summary>
    public readonly struct Viewpoint
    {
        public readonly double Longitude, Latitude, Distance, Aspect;
        public readonly int ScreenHeight;

        public Viewpoint(double longitude, double latitude, double distance, double aspect, int screenHeight)
        {
            Longitude = longitude;
            Latitude = latitude;
            Distance = distance;
            Aspect = aspect;
            ScreenHeight = screenHeight;
        }
    }

    /// <summary>
    /// Chooses which tiles to draw and download. A tile is replaced by its four children when one of its dots
    /// would cover more than one screen dot. It stays underneath until the children in view are ready.
    /// </summary>
    public sealed class TileSelector
    {
        /// <summary>How many tiles to keep in memory, about 1.4 MB each.</summary>
        public const int KeptTiles = 200;
        /// <summary>Taller screens get the detail of this height, which limits memory and downloads.</summary>
        public const int SharpestScreen = 1200;

        /// <summary>Tiles to draw, coarse ones first.</summary>
        public readonly List<TileId> Draw = new List<TileId>();
        /// <summary>Tiles in view that are not loaded, coarse ones first and then nearest to the middle.</summary>
        public readonly List<TileId> Wanted = new List<TileId>();

        readonly Vec3[] sides = new Vec3[4];
        readonly Dictionary<TileId, double> nearness = new Dictionary<TileId, double>();
        readonly Comparison<TileId> byLevel, byNeed;
        Func<TileId, float> opacity;
        Viewpoint view;
        Vec3 below, eye;
        double dotAngle, tanHalf;

        public TileSelector()
        {
            byLevel = (a, b) => a.Level.CompareTo(b.Level);
            byNeed = (a, b) => a.Level != b.Level ? a.Level.CompareTo(b.Level) : nearness[b].CompareTo(nearness[a]);
        }

        /// <param name="opacityOf">0 for a tile that is not loaded, 1 for one that has fully faded in.</param>
        public void Select(Viewpoint from, Func<TileId, float> opacityOf)
        {
            view = from;
            opacity = opacityOf;
            Draw.Clear();
            Wanted.Clear();
            nearness.Clear();
            below = Sphere.Point(view.Longitude, view.Latitude);
            eye = below * view.Distance;
            tanHalf = Math.Tan(Orbit.FieldOfView / 2 * Sphere.Degrees);
            dotAngle = 2 * tanHalf / Math.Min(view.ScreenHeight, SharpestScreen);
            FindSides();

            for (int row = 0; row < TileId.RowsAt(TileId.FirstLevel); row++)
                for (int column = 0; column < TileId.ColumnsAt(TileId.FirstLevel); column++)
                    Visit(new TileId(TileId.FirstLevel, row, column));
            Draw.Sort(byLevel);
            Wanted.Sort(byNeed);
        }

        /// <summary>Returns whether nothing of what is underneath still shows.</summary>
        bool Visit(TileId id)
        {
            double cosine = CosineToNearest(id);
            // The horizon is where the line of sight touches the globe.
            if (cosine < 1 / view.Distance || !InView(id))
                return true;
            float shown = opacity(id);
            if (shown <= 0)
            {
                Wanted.Add(id);
                nearness[id] = cosine;
            }
            if (id.Level < TileId.LastLevel && TooCoarse(id, cosine))
            {
                bool covered = true;
                for (int i = 0; i < 4; i++)
                    covered &= Visit(id.Child(i));
                if (covered)
                    return true;
            }
            if (shown > 0)
                Draw.Add(id);
            return shown >= 1;
        }

        bool TooCoarse(TileId id, double cosine)
        {
            double distance = Math.Sqrt(1 + view.Distance * view.Distance - 2 * view.Distance * cosine);
            // Near the poles a dot is much narrower than it is tall. Using the average of the two sizes keeps
            // hundreds of sliver-shaped tiles from loading there.
            double widest = id.North > 0 && id.South < 0 ? 0 : Math.Min(Math.Abs(id.North), Math.Abs(id.South));
            double dot = id.Span / TileId.Pixels * Sphere.Degrees * Math.Sqrt(Math.Cos(widest * Sphere.Degrees));
            return dot > dotAngle * distance;
        }

        /// <summary>The cosine of the angle between the point below the camera and the tile's nearest point.</summary>
        double CosineToNearest(TileId id)
        {
            double away = Math.Abs(Sphere.Wrap(id.West + id.Span / 2 - view.Longitude)) - id.Span / 2;
            double latitude = view.Latitude;
            if (away > 0)
            {
                // The nearest point is on the tile's closest side, a meridian. This is its latitude there.
                double lat = view.Latitude * Sphere.Degrees;
                latitude = Math.Atan2(Math.Sin(lat), Math.Cos(lat) * Math.Cos(away * Sphere.Degrees)) / Sphere.Degrees;
                // Past a quarter turn the angle comes out beyond a pole, and the pole's side is nearest.
                latitude = Math.Max(-90, Math.Min(90, latitude));
            }
            else
                away = 0;
            latitude = Math.Max(id.South, Math.Min(id.North, latitude));
            return Vec3.Dot(Sphere.Point(view.Longitude + away, latitude), below);
        }

        void FindSides()
        {
            Vec3 ahead = below * -1, right = Sphere.East(view.Longitude), up = Sphere.North(view.Longitude, view.Latitude);
            double tanWide = tanHalf * view.Aspect;
            double tall = 1 / Math.Sqrt(1 + tanHalf * tanHalf), wide = 1 / Math.Sqrt(1 + tanWide * tanWide);
            sides[0] = (ahead * tanWide + right) * wide;
            sides[1] = (ahead * tanWide - right) * wide;
            sides[2] = (ahead * tanHalf + up) * tall;
            sides[3] = (ahead * tanHalf - up) * tall;
        }

        /// <summary>Tests a ball around the tile against the four sides of the view.</summary>
        bool InView(TileId id)
        {
            Vec3 center = Sphere.Point(id.West + id.Span / 2, id.North - id.Span / 2);
            double radius = Math.Max((Sphere.Point(id.West, id.North) - center).Length,
                (Sphere.Point(id.West, id.South) - center).Length);
            foreach (Vec3 side in sides)
                if (Vec3.Dot(center - eye, side) < -radius)
                    return false;
            return true;
        }
    }
}
