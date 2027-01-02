using System;
using Earthflow.Core;
using UnityEngine;

namespace Earthflow.View
{
    /// <summary>Reads the mouse and keyboard and places the camera.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class GlobeRig : MonoBehaviour
    {
        // Screen heights per second, and zoom steps per second.
        const float KeySpeed = 0.6f, KeyZoom = 8;
        // A press that moves less than this, in screen heights, is a click and not a drag.
        const float ClickDistance = 0.008f;

        public Controls Controls;

        /// <summary>Opens on Japan and the start of its jet stream.</summary>
        public Orbit Orbit { get; private set; } = new Orbit(140, 35);

        /// <summary>A click or tap on the scene, in screen dots.</summary>
        public event Action<Vector3> Clicked;

        Vector3 lastMouse, pressedAt;
        bool dragging;
        Flight flight;
        float flown;

        public bool Flying => flight != null;

        /// <summary>Flies to a view. Any key, drag or scroll takes the camera back.</summary>
        public void FlyTo(double longitude, double latitude, double altitude)
        {
            flight = Orbit.To(longitude, latitude, altitude);
            // People who asked their computer for less motion go there at once.
            flown = Page.ReducedMotion ? 1 : 0;
        }

        /// <summary>Back to the opening view, and stays there. For the speed check.</summary>
        public void Freeze()
        {
            Orbit = new Orbit(140, 35);
            Place();
            enabled = false;
        }

        void Update()
        {
            // A long pause, such as a hidden tab, should not turn into a jump.
            float seconds = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (Input.GetMouseButtonDown(0) && !Controls.Covers(Input.mousePosition))
            {
                dragging = true;
                lastMouse = pressedAt = Input.mousePosition;
            }
            if (Input.GetMouseButtonUp(0) && dragging)
            {
                dragging = false;
                if ((Input.mousePosition - pressedAt).magnitude < ClickDistance * Screen.height)
                    Clicked?.Invoke(pressedAt);
            }
            if (dragging)
            {
                Vector3 moved = (Input.mousePosition - lastMouse) / Screen.height;
                lastMouse = Input.mousePosition;
                Orbit.Drag(moved.x, moved.y, seconds);
            }
            else
                Orbit.Release();

            float east = Axis(KeyCode.RightArrow, KeyCode.LeftArrow) + Axis(KeyCode.D, KeyCode.A);
            float north = Axis(KeyCode.UpArrow, KeyCode.DownArrow) + Axis(KeyCode.W, KeyCode.S);
            // While a button or slider is selected, these keys belong to it.
            if (!Orbit.Holding && !Controls.HasFocus && (east != 0 || north != 0))
                Orbit.Steer(east * KeySpeed, north * KeySpeed, seconds);

            // Browsers report very different wheel amounts, so one frame counts as three steps at most.
            Orbit.Zoom(Mathf.Clamp(Input.mouseScrollDelta.y, -3, 3));
            float closer = Axis(KeyCode.Equals, KeyCode.Minus) + Axis(KeyCode.KeypadPlus, KeyCode.KeypadMinus);
            Orbit.Zoom(closer * KeyZoom * seconds);

            if (dragging || Input.mouseScrollDelta.y != 0 || closer != 0 || !Controls.HasFocus && (east != 0 || north != 0))
                flight = null;
            if (flight != null)
            {
                flown += seconds / (float)flight.Seconds;
                Orbit.Set(flight.AtTime(flown));
                if (flown >= 1)
                    flight = null;
            }
            Orbit.Step(seconds);
            Place();
        }

        void Place()
        {
            transform.position = ToUnity(Orbit.Eye);
            transform.rotation = Quaternion.LookRotation(-transform.position, Vector3.up);
        }

        static Vector3 ToUnity(Vec3 v) => new Vector3((float)v.X, (float)v.Y, (float)v.Z);

        static float Axis(KeyCode positive, KeyCode negative) =>
            (Input.GetKey(positive) ? 1 : 0) - (Input.GetKey(negative) ? 1 : 0);
    }
}
