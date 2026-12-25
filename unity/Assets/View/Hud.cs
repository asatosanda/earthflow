using Earthflow.Core;
using UnityEngine;

namespace Earthflow.View
{
    /// <summary>Simple text on the screen until the real controls arrive in milestone 4.</summary>
    public sealed class Hud : MonoBehaviour
    {
        public GlobeView Globe;
        public GlobeRig Rig;

        float smoothedFrame = 1 / 60f;
        bool announced;
        GUIStyle style, credit;

        void Update()
        {
            smoothedFrame = Mathf.Lerp(smoothedFrame, Time.unscaledDeltaTime, 0.05f);
            // The browser check waits for this line.
            if (!announced && Globe.Remaining == 0 && Globe.Drawn > 0)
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
            GUI.Label(new Rect(16, 12, 700, 100), Status(), style);
            GUI.Label(new Rect(width - 616, height - 36, 600, 24),
                "Pictures: NASA Global Imagery Browse Services (GIBS), Blue Marble", credit);
        }

        string Status()
        {
            Orbit orbit = Rig.Orbit;
            string pictures = Globe.ServiceDown ? "NASA's picture service is not answering. Showing the built-in picture."
                : Globe.Remaining > 0 ? $"Loading {Globe.Remaining} pictures" : "All pictures loaded";
            return "Earthflow\nDrag to turn, scroll to zoom, or use the arrow keys with + and -\n"
                + $"{Side(orbit.Latitude, "N", "S")}, {Side(orbit.Longitude, "E", "W")}, "
                + $"{orbit.Altitude * Sphere.RadiusKm:N0} km up. {1 / smoothedFrame:0} fps\n{pictures}";
        }

        static string Side(double degrees, string positive, string negative) =>
            $"{System.Math.Abs(degrees):0.0}° {(degrees < 0 ? negative : positive)}";
    }
}
