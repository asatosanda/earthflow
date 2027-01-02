using System;
using System.Globalization;
using Earthflow.Core;
using UnityEngine;

namespace Earthflow.View
{
    /// <summary>What Resources/Tour.json holds. docs/TOUR.md explains how to write it.</summary>
    [Serializable]
    public sealed class TourText
    {
        [Serializable]
        public sealed class Stop
        {
            public string title, text, time, height;
            public View view;
            public Place marker;

            public double Hours(DateTime start) =>
                (DateTime.Parse(time, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal) - start).TotalHours;
        }

        [Serializable]
        public sealed class View
        {
            public double longitude, latitude, altitude;
        }

        [Serializable]
        public sealed class Place
        {
            public double longitude, latitude;
        }

        public bool placeholder;
        public Stop[] stops;
    }

    /// <summary>The jet stream tour: flies from stop to stop and sets the date and height of the wind at each.</summary>
    public sealed class Tour : MonoBehaviour
    {
        public GlobeRig Rig;
        public WindView Wind;

        public TourText Text { get; private set; }
        /// <summary>The stop shown, or -1 outside the tour.</summary>
        public int Index { get; private set; } = -1;
        public bool Running => Index >= 0;
        public bool AtLast => Index == Text.stops.Length - 1;
        public TourText.Stop Stop => Text.stops[Index];

        /// <summary>Tells where the marker of a new stop is. Null after the tour.</summary>
        public event Action<Vec3?> Arrived;

        bool opened;

        void Awake() => Text = JsonUtility.FromJson<TourText>(Resources.Load<TextAsset>("Tour").text);

        void Update()
        {
            // A link that ends in ?tour starts here.
            if (opened || !Wind.Running)
                return;
            opened = true;
            if (Application.absoluteURL.Contains("?tour"))
                Go(0);
        }

        public void Go(int index)
        {
            if (!Wind.Running)
                return;
            Index = index;
            int level = Array.FindIndex(Wind.Maps.Manifest.levels, l => l.folder == Stop.height);
            if (level != Wind.Level)
                Wind.Show(level);
            Wind.GoTo(Stop.Hours(Wind.Clock.Start));
            Wind.HoldTime = true;
            Wind.Hidden = false;
            Wind.Paused = false;
            Rig.FlyTo(Stop.view.longitude, Stop.view.latitude, Stop.view.altitude);
            Arrived?.Invoke(Marker);
        }

        public void Next()
        {
            if (AtLast)
                Leave();
            else
                Go(Index + 1);
        }

        public void Back()
        {
            if (Index > 0)
                Go(Index - 1);
        }

        public void Leave()
        {
            Index = -1;
            Wind.HoldTime = false;
            Arrived?.Invoke(null);
        }

        Vec3 Marker => Sphere.Point(Stop.marker.longitude, Stop.marker.latitude);

        /// <summary>The stop's text, with the real wind at its marker in place of {speed} and {from}.</summary>
        public string Words()
        {
            if (!Stop.text.Contains("{"))
                return Stop.text;
            if (!Wind.Ready)
                return Stop.text.Replace("{speed}", "...").Replace("{from}", "...");
            var reading = new WindReading(Wind.At(Marker), Marker);
            return Stop.text.Replace("{speed}", Probe.Speed(reading)).Replace("{from}", reading.FromName);
        }
    }
}
