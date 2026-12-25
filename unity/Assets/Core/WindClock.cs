using System;

namespace Earthflow.Core
{
    /// <summary>
    /// Keeps the wind's own time, which runs much faster than real time. The same speed-up moves the particles and
    /// the clock, so a particle really follows the wind as it changes.
    /// </summary>
    public sealed class WindClock
    {
        // The jet stream crosses about a twentieth of the screen height per second at any zoom.
        const double SpeedUpPerAltitude = 2400;

        public readonly DateTime Start;
        public readonly double HoursPerMap;
        public readonly int Maps;

        /// <summary>Hours since the first map.</summary>
        public double Hours { get; private set; }

        public WindClock(DateTime start, double hoursPerMap, int maps)
        {
            Start = start;
            HoursPerMap = hoursPerMap;
            Maps = maps;
        }

        public DateTime Now => Start.AddHours(Hours);
        /// <summary>The map at or just before now. There is always a next one.</summary>
        public int Before => Math.Min((int)(Hours / HoursPerMap), Maps - 2);
        /// <summary>How far now is from that map to the next, from 0 to 1.</summary>
        public double Share => Hours / HoursPerMap - Before;

        /// <summary>Seconds of wind per second of real time.</summary>
        public static double SpeedUp(double altitude) => SpeedUpPerAltitude * altitude;

        /// <summary>Moves on, and starts again after the last map.</summary>
        public void Advance(double windSeconds) => Hours = (Hours + windSeconds / 3600) % ((Maps - 1) * HoursPerMap);

        public void Set(double hours) => Hours = Math.Max(0, Math.Min((Maps - 1) * HoursPerMap, hours));
    }
}
