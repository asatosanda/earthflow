using System;
using System.Collections;
using Earthflow.Core;
using UnityEngine;

namespace Earthflow.View
{
    /// <summary>
    /// Opening the page with ?check=wind sends all particles once around the globe on this computer's graphics card,
    /// in a made-up wind that turns like a solid ball. They must come back to where they started.
    /// </summary>
    public sealed class WindCheck : MonoBehaviour
    {
        const double Speed = 100, StepSeconds = 576;
        const int Compared = 500;

        public string Report { get; private set; }

        IEnumerator Start()
        {
            if (!Application.absoluteURL.Contains("check=wind"))
                yield break;
            Report = "Wind check: running";
            yield return null;
            Vec3 axis = Sphere.Point(20, 50);
            WindGrid grid = WindGrid.From(p => Vec3.Cross(axis, p) * Speed, Speed);
            var map = new WindMap(Picture(grid), (float)Speed);
            double radius = Sphere.RadiusKm * 1000, turn = 2 * Math.PI * radius / Speed;
            int steps = (int)Math.Ceiling(turn / StepSeconds);

            using (var field = new ParticleField())
            {
                field.SetCap(Vector3.up, Math.PI);
                field.Move(map, map, 0, 0, 0, false, true);
                Color[] start = field.Read();
                for (int i = 0; i < steps; i++)
                {
                    field.Move(map, map, 0.5, turn / steps, 0, false, false);
                    if (i % 50 == 49)
                        yield return null;
                }
                Color[] end = field.Read();

                double worst = 0, total = 0, fromCore = 0, highest = 0;
                for (int i = 0; i < start.Length; i++)
                {
                    double off = Distance(Place(start[i]), Place(end[i]));
                    worst = Math.Max(worst, off);
                    total += off;
                    highest = Math.Max(highest, Math.Abs(start[i].g));
                }
                for (int i = 0; i < Compared; i++)
                {
                    int n = i * (start.Length / Compared);
                    Vec3 p = Place(start[n]);
                    for (int s = 0; s < steps; s++)
                        p = WindPath.Midpoint(p, turn / steps, q => grid.At(q) * (1 / radius));
                    fromCore = Math.Max(fromCore, Distance(p, Place(end[n])));
                }
                Report = FormattableString.Invariant($"Wind check: {start.Length} particles went once around, {turn * Speed / 1e6:0} thousand km.\n")
                    + FormattableString.Invariant($"Average miss {total / start.Length:0.0} km, largest {worst:0.0} km.\n")
                    + FormattableString.Invariant($"Largest difference from the plain C# version {fromCore:0.0} km. Closest start to a pole {90 - Math.Asin(highest) / Sphere.Degrees:0.0} degrees.");
                Debug.Log(Report);
            }
        }

        static Vec3 Place(Color c) => new Vec3(c.r, c.g, c.b).Normalized;
        static double Distance(Vec3 a, Vec3 b) => (a - b).Length * Sphere.RadiusKm;

        static Texture2D Picture(WindGrid grid)
        {
            var picture = new Texture2D(WindGrid.Width, WindGrid.Height, TextureFormat.RGBA32, false, true);
            var dots = new Color32[WindGrid.Width * WindGrid.Height];
            for (int row = 0, i = 0; row < WindGrid.Height; row++)
                for (int column = 0; column < WindGrid.Width; column++, i += 2)
                    // Unity's pictures start at the bottom, and the map starts in the north.
                    dots[(WindGrid.Height - 1 - row) * WindGrid.Width + column] = new Color32(grid.Dots[i], grid.Dots[i + 1], 0, 255);
            picture.SetPixels32(dots);
            picture.Apply();
            return picture;
        }
    }
}
