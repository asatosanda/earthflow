using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Earthflow.View
{
    /// <summary>
    /// Opening the page with ?check=speed measures frame times with nothing drawn, and then adding the globe, the
    /// sun and air, the wind, and the buttons. The view and the date are always the same, so that two runs can be
    /// compared. If the empty screen is just as slow, the browser is holding the speed down, not Earthflow.
    /// </summary>
    public sealed class SpeedCheck : MonoBehaviour
    {
        const float Settle = 2, Seconds = 8;

        public GlobeView Globe;
        public WindView Wind;
        public SunView Sun;

        public string Report { get; private set; }
        /// <summary>True while the buttons are part of the measurement.</summary>
        public bool WithButtons { get; private set; }

        readonly StringBuilder text = new StringBuilder();

        IEnumerator Start()
        {
            if (!Application.absoluteURL.Contains("check=speed"))
                yield break;
            Report = "Speed check: loading. Keep this tab in front.";
            Wind.Rig.Freeze();
            while (Globe.Remaining > 0 || Globe.Drawn == 0 || !Wind.Running)
                yield return null;
            text.AppendLine("Earthflow speed check");
            text.AppendLine($"{SystemInfo.graphicsDeviceName}, {Screen.width} x {Screen.height} pixels");
            Wind.GoTo(0);
            Wind.enabled = false;
            Globe.enabled = false;
            Sun.enabled = false;
            yield return Measure("Empty screen");
            Globe.enabled = true;
            yield return Measure("Globe");
            Sun.enabled = true;
            yield return Measure("Globe, sun and air");
            Wind.enabled = true;
            yield return Measure($"Globe, sun, air and {ParticleField.Count:N0} particles");
            WithButtons = true;
            yield return Measure("Everything, with the buttons");
            WithButtons = false;
            Report = text.ToString();
            Debug.Log($"Speed check done\n{text}");
        }

        IEnumerator Measure(string name)
        {
            Report = $"Speed check: {name.ToLowerInvariant()}. Keep this tab in front.";
            yield return new WaitForSecondsRealtime(Settle);
            var frames = new List<float>();
            for (float end = Time.realtimeSinceStartup + Seconds; Time.realtimeSinceStartup < end;)
            {
                yield return null;
                frames.Add(Time.unscaledDeltaTime * 1000);
            }
            frames.Sort();
            text.AppendLine(FormattableString.Invariant($"{name}: {frames.Count / Seconds:0} fps, middle frame {frames[frames.Count / 2]:0.0} ms, ")
                + FormattableString.Invariant($"slowest 1% {frames[frames.Count * 99 / 100]:0.0} ms"));
        }
    }
}
