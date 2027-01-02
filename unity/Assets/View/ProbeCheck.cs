using System;
using System.Collections;
using System.Globalization;
using Earthflow.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace Earthflow.View
{
    /// <summary>
    /// Opening the page with ?check=probe compares the probe with NOAA's own numbers, from before tools/wind rounded
    /// them, and measures how close to the pointer a click lands.
    /// </summary>
    public sealed class ProbeCheck : MonoBehaviour
    {
        public WindView Wind;
        public Controls Controls;

        public string Report { get; private set; }

        IEnumerator Start()
        {
            if (!Application.absoluteURL.Contains("check=probe"))
                yield break;
            Report = "Probe check: running";
            string[] lines;
            using (UnityWebRequest request = UnityWebRequest.Get($"{Application.streamingAssetsPath}/wind/probe-cases.csv"))
            {
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success)
                {
                    Report = "Probe check: could not load the list of places";
                    yield break;
                }
                lines = request.downloadHandler.text.Trim().Split('\n');
            }
            while (!Wind.Running)
                yield return null;
            Wind.Paused = true;

            double worst = 0, total = 0, fastest = 0;
            for (int i = 1; i < lines.Length; i++)
            {
                double[] n = Array.ConvertAll(lines[i].Split(','), part => double.Parse(part, CultureInfo.InvariantCulture));
                if (Wind.Level != (int)n[0] || Wind.Clock.Hours != n[1])
                {
                    Wind.Show((int)n[0]);
                    Wind.GoTo(n[1]);
                    while (!Wind.Ready)
                        yield return null;
                }
                Vec3 noaa = Sphere.East(n[2]) * n[4] + Sphere.North(n[2], n[3]) * n[5];
                double off = (Wind.At(Sphere.Point(n[2], n[3])) - noaa).Length;
                worst = Math.Max(worst, off);
                total += off;
                fastest = Math.Max(fastest, noaa.Length);
            }

            // From a place on the globe to the screen, and back as if someone clicked there.
            double miss = 0;
            int clicks = 0;
            Orbit orbit = Controls.Rig.Orbit;
            for (int east = -40; east <= 40; east += 10)
                for (int north = -40; north <= 40; north += 10, clicks++)
                {
                    Vec3 place = Sphere.Point(orbit.Longitude + east, orbit.Latitude + north);
                    Vector3 dot = Controls.Camera.WorldToScreenPoint(new Vector3((float)place.X, (float)place.Y, (float)place.Z));
                    miss = Math.Max(miss, Controls.Under(dot) is Vec3 hit ? (hit - place).Length * Sphere.RadiusKm : double.PositiveInfinity);
                }
            Report = FormattableString.Invariant($"Probe check: {lines.Length - 1} places and times, compared with NOAA's own numbers.\n")
                + FormattableString.Invariant($"Average difference {total / (lines.Length - 1):0.00} m/s, largest {worst:0.00} m/s. The fastest wind was {fastest:0} m/s.\n")
                + FormattableString.Invariant($"{clicks} clicks landed within {miss:0.0} km of where they should.");
            Debug.Log(Report);
        }
    }
}
