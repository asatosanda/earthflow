using System;
using Earthflow.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Earthflow.View
{
    /// <summary>A marker on the globe, and a card that says how the wind blows there.</summary>
    public sealed class Probe
    {
        readonly Controls controls;
        readonly VisualElement card, ring;
        readonly Label where, speed, from;
        Vec3? place;

        public Probe(VisualElement cards, VisualElement screen, Controls controls)
        {
            this.controls = controls;
            ring = Controls.Box(screen, "ring", false);
            card = Controls.Box(cards, "card");
            card.AddToClassList("probe");
            where = Controls.Text(card, "", "quiet");
            speed = Controls.Text(card, "", "reading");
            from = Controls.Text(card, "", "quiet");
            card.Add(new Button(Close) { text = "Close (Esc)" });
            Close();
        }

        /// <summary>Reads the wind at a point on the screen. A point next to the globe closes the probe.</summary>
        public void Place(Vector3 mouse)
        {
            Show(controls.Under(mouse));
        }

        public void Show(Vec3? here)
        {
            if (here == null)
            {
                Close();
                return;
            }
            place = here;
            Controls.Display(card, true);
            Read();
        }

        public void Close()
        {
            place = null;
            Controls.Display(card, false);
            Controls.Display(ring, false);
        }

        public void Read()
        {
            if (!(place is Vec3 here))
                return;
            Controls.Set(where, $"{Side(Sphere.Latitude(here), "N", "S")}, {Side(Sphere.Longitude(here), "E", "W")}");
            if (!controls.Wind.Ready)
            {
                Controls.Set(speed, "Loading");
                Controls.Set(from, " ");
                return;
            }
            var reading = new WindReading(controls.Wind.At(here), here);
            Controls.Set(speed, Speed(reading));
            Controls.Set(from, $"From the {reading.FromName}, {controls.Wind.Maps.Manifest.levels[controls.Wind.Level].name.ToLowerInvariant()}");
        }

        /// <summary>Keeps the ring on its place while the globe turns, and hides it behind the globe.</summary>
        public void Follow()
        {
            if (!(place is Vec3 here))
                return;
            bool seen = Vec3.Dot(here, controls.Rig.Orbit.Eye) > 1;
            Controls.Display(ring, seen);
            if (!seen || ring.panel == null)
                return;
            Vector2 spot = RuntimePanelUtils.CameraTransformWorldToPanel(ring.panel,
                new Vector3((float)here.X, (float)here.Y, (float)here.Z), controls.Camera);
            ring.style.left = spot.x;
            ring.style.top = spot.y;
        }

        public static string Speed(WindReading reading) => $"{reading.Speed:0} m/s ({reading.Speed * 2.23694:0} mph)";

        static string Side(double degrees, string positive, string negative) =>
            $"{Math.Abs(degrees):0.0}° {(degrees < 0 ? negative : positive)}";
    }
}
