using System;
using System.Collections;
using Earthflow.Core;
using UnityEngine;

namespace Earthflow.View
{
    /// <summary>
    /// Opening the page with ?check=air compares the glow from this computer's graphics card with the slow
    /// calculation in C#, for lines of sight across the globe and just above its edge.
    /// </summary>
    public sealed class AirCheck : MonoBehaviour
    {
        const int Lines = 48, SlowSteps = 200;
        const double Distance = 3.4;

        static readonly double[] SunAngles = { 0, 60, 85, 100, 150 };

        public string Report { get; private set; }

        IEnumerator Start()
        {
            if (!Application.absoluteURL.Contains("check=air"))
                yield break;
            Report = "Air check: running";
            // SunView sets the Sun for the screen, so this check puts its own in place right before drawing.
            var material = new Material(Resources.Load<Shader>("AirCheck"));
            Vec3 middle = Sphere.Point(0, 0), side = Sphere.East(0), eye = middle * Distance;
            material.SetVector("_Eye", ToUnity(eye));

            var looks = new Vec3[Lines];
            var picture = new Texture2D(Lines, 1, TextureFormat.RGBAFloat, false, true) { filterMode = FilterMode.Point };
            for (int i = 0; i < Lines; i++)
            {
                // Two thirds cross the globe, and the rest pass 1 to 91 km above the ground.
                double miss = i < 32 ? i / 32.0 : 1 + (1 + (i - 32) * 6) / Sphere.RadiusKm;
                double tilt = Math.Asin(miss / Distance);
                looks[i] = middle * -Math.Cos(tilt) + side * Math.Sin(tilt);
                Vector4 look = ToUnity(looks[i]);
                picture.SetPixel(i, 0, new Color(look.x, look.y, look.z));
            }
            picture.Apply();

            var target = new RenderTexture(Lines, 1, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            var copy = new Texture2D(Lines, 1, TextureFormat.RGBAFloat, false, true);
            double worst = 0, total = 0, brightest = 0;
            foreach (double angle in SunAngles)
            {
                Vec3 sun = middle * Math.Cos(angle * Sphere.Degrees) + side * Math.Sin(angle * Sphere.Degrees);
                Shader.SetGlobalVector("_Sun", ToUnity(sun));
                Graphics.Blit(picture, target, material);
                RenderTexture.active = target;
                copy.ReadPixels(new Rect(0, 0, Lines, 1), 0, 0);
                RenderTexture.active = null;
                Color[] fast = copy.GetPixels();
                for (int i = 0; i < Lines; i++)
                {
                    Vec3 slow = Air.Glow(eye * Sphere.RadiusKm, looks[i], sun, SlowSteps, (r, c) => Air.ToSpace(r, c, SlowSteps));
                    double off = Math.Max(Math.Abs(fast[i].r - slow.X), Math.Max(Math.Abs(fast[i].g - slow.Y), Math.Abs(fast[i].b - slow.Z)));
                    worst = Math.Max(worst, off);
                    total += off;
                    brightest = Math.Max(brightest, slow.Z);
                }
                yield return null;
            }
            Report = FormattableString.Invariant($"Air check: {Lines * SunAngles.Length} lines of sight, compared with the slow calculation.\n")
                + FormattableString.Invariant($"Average difference {total / (Lines * SunAngles.Length):0.0000}, largest {worst:0.0000}, ")
                + FormattableString.Invariant($"where a white field in full sunlight is 1 and the brightest air is {brightest:0.00}.");
            Debug.Log(Report);
        }

        static Vector4 ToUnity(Vec3 v) => new Vector4((float)v.X, (float)v.Y, (float)v.Z, 1);
    }
}
