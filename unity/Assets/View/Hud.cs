using System.Globalization;
using Earthflow.Core;
using UnityEngine;

namespace Earthflow.View
{
    /// <summary>Simple text on the screen until the real controls arrive in milestone 4.</summary>
    public sealed class Hud : MonoBehaviour
    {
        public GlobeView Globe;
        public GlobeRig Rig;
        public WindView Wind;
        public SpeedCheck Speed;
        public WindCheck WindCheck;
        public AirCheck AirCheck;

        float smoothedFrame = 1 / 60f;
        bool announced;
        GUIStyle style, credit;

        void Update()
        {
            smoothedFrame = Mathf.Lerp(smoothedFrame, Time.unscaledDeltaTime, 0.05f);
            // The browser check waits for this line.
            if (!announced && Globe.Remaining == 0 && Globe.Drawn > 0 && Wind.Running)
            {
                announced = true;
                Debug.Log($"Earthflow ready: {Globe.Drawn} tiles");
            }
        }

        void OnGUI()
        {
            float scale = Mathf.Max(1, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float width = Screen.width / scale, height = Screen.height / scale;
            style ??= new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = false };
            credit ??= new GUIStyle(style) { fontSize = 11, alignment = TextAnchor.LowerRight };
            string status = Status();
            Vector2 size = style.CalcSize(new GUIContent(status));
            Shade(new Rect(8, 6, size.x + 16, size.y + 12));
            GUI.Label(new Rect(16, 12, size.x, size.y), status, style);
            Shade(new Rect(width - 488, height - 34, 480, 26));
            GUI.Label(new Rect(width - 616, height - 36, 600, 24),
                "Pictures: NASA GIBS, Blue Marble. Wind: NOAA Global Forecast System, simplified.", credit);
            if (Wind.Running && !Wind.Hidden)
                Legend(height);
        }

        /// <summary>A dark background, so the text stays readable on top of the wind.</summary>
        static void Shade(Rect area) =>
            GUI.DrawTexture(area, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(0, 0, 0, 0.6f), 0, 6);

        void Legend(float height)
        {
            WindManifest.Level level = Wind.Maps.Manifest.levels[Wind.Level];
            Shade(new Rect(8, height - 60, 310, 52));
            GUI.DrawTexture(new Rect(16, height - 26, 200, 10), Wind.ColorScale);
            GUI.Label(new Rect(16, height - 54, 400, 24), $"Wind from 0 to {level.range:0} m/s ({level.range * 2.23694f:0} mph) or more", style);
        }

        string WindStatus()
        {
            if (Wind.Maps.Trouble)
                return "The wind maps are not loading. Trying again.";
            if (!Wind.Running)
                return "Loading the wind";
            string date = Wind.Clock.Now.ToString("d MMMM yyyy, HH:mm", CultureInfo.InvariantCulture);
            double minutes = Wind.HoursPerSecond * 60;
            string pace = minutes >= 60 ? $"{minutes / 60:0.0} hours" : $"{minutes:0} minutes";
            return $"{Wind.Maps.Manifest.levels[Wind.Level].name}, {date} UTC\n"
                + (Wind.Paused ? "Paused" : $"Each second shows {pace} of wind");
        }

        string Status()
        {
            string check = Speed.Report ?? WindCheck.Report ?? AirCheck.Report;
            if (check != null)
                return check;
            Orbit orbit = Rig.Orbit;
            string pictures = Globe.ServiceDown ? "NASA's picture service is not answering. Showing the built-in picture."
                : Globe.Remaining > 0 ? $"Loading {Globe.Remaining} pictures" : "All pictures loaded";
            return "Earthflow\nDrag to turn, scroll to zoom, or use the arrow keys with + and -\n"
                + "1, 2, 3: height. Space: pause. L: sunlight. H: hide the wind\n"
                + $"{Side(orbit.Latitude, "N", "S")}, {Side(orbit.Longitude, "E", "W")}, "
                + $"{orbit.Altitude * Sphere.RadiusKm:N0} km up. {1 / smoothedFrame:0} fps\n{pictures}\n{WindStatus()}";
        }

        static string Side(double degrees, string positive, string negative) =>
            $"{System.Math.Abs(degrees):0.0}° {(degrees < 0 ? negative : positive)}";
    }
}
