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

        /// <summary>Opens over the Pacific, looking at Japan and the start of its jet stream.</summary>
        public Orbit Orbit { get; private set; } = new Orbit(150, 25);

        Vector3 lastMouse;

        void Update()
        {
            // A long pause, such as a hidden tab, should not turn into a jump.
            float seconds = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (Input.GetMouseButtonDown(0))
                lastMouse = Input.mousePosition;
            if (Input.GetMouseButton(0))
            {
                Vector3 moved = (Input.mousePosition - lastMouse) / Screen.height;
                lastMouse = Input.mousePosition;
                Orbit.Drag(moved.x, moved.y, seconds);
            }
            else
                Orbit.Release();

            float east = Axis(KeyCode.RightArrow, KeyCode.LeftArrow) + Axis(KeyCode.D, KeyCode.A);
            float north = Axis(KeyCode.UpArrow, KeyCode.DownArrow) + Axis(KeyCode.W, KeyCode.S);
            if (!Orbit.Holding && (east != 0 || north != 0))
                Orbit.Steer(east * KeySpeed, north * KeySpeed, seconds);

            // Browsers report very different wheel amounts, so one frame counts as three steps at most.
            Orbit.Zoom(Mathf.Clamp(Input.mouseScrollDelta.y, -3, 3));
            float closer = Axis(KeyCode.Equals, KeyCode.Minus) + Axis(KeyCode.KeypadPlus, KeyCode.KeypadMinus);
            Orbit.Zoom(closer * KeyZoom * seconds);

            Orbit.Step(seconds);
            transform.position = ToUnity(Orbit.Eye);
            transform.rotation = Quaternion.LookRotation(-transform.position, Vector3.up);
        }

        static Vector3 ToUnity(Vec3 v) => new Vector3((float)v.X, (float)v.Y, (float)v.Z);

        static float Axis(KeyCode positive, KeyCode negative) =>
            (Input.GetKey(positive) ? 1 : 0) - (Input.GetKey(negative) ? 1 : 0);
    }
}
