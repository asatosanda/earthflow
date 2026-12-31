using Earthflow.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Earthflow.View
{
    /// <summary>Runs the wind: its clock, its particles, and their trails.</summary>
    public sealed class WindView : MonoBehaviour
    {
        const int RowsPerPart = 10;
        const float CaptureSeconds = 0.2f, LongestFrame = 0.05f;

        static readonly int Particles = Shader.PropertyToID("_Particles"), FirstRow = Shader.PropertyToID("_FirstRow"),
            SinceCapture = Shader.PropertyToID("_SinceCapture"), Fastest = Shader.PropertyToID("_FastestColor"),
            Width = Shader.PropertyToID("_Width"), Strength = Shader.PropertyToID("_Strength"),
            Colors = Shader.PropertyToID("_Colors"), GlobeLight = Shader.PropertyToID("_GlobeLight");

        public GlobeRig Rig;
        public WindMaps Maps;

        public WindClock Clock { get; private set; }
        /// <summary>The height shown, as a number into the manifest's levels.</summary>
        public int Level { get; private set; } = 2;
        public bool Paused { get; private set; }
        /// <summary>The wind keeps moving, but is not drawn.</summary>
        public bool Hidden { get; private set; }
        public bool Running { get; private set; }
        public Texture2D ColorScale { get; private set; }
        /// <summary>Hours of wind per second.</summary>
        public double HoursPerSecond => WindClock.SpeedUp(Rig.Orbit.Altitude) * Maps.Manifest.levels[Level].speedUp / 3600;

        readonly MaterialPropertyBlock[] parts = new MaterialPropertyBlock[ParticleField.Side / RowsPerPart];
        ParticleField field;
        Material trails;
        Mesh mesh;
        WindMap before, after;
        double share;
        float sinceCapture;
        int shownLevel = -1;

        void OnEnable() => Shader.SetGlobalFloat(GlobeLight, Hidden ? 1 : 0.55f);
        void OnDisable() => Shader.SetGlobalFloat(GlobeLight, 1);

        void Start()
        {
            if (!ParticleField.Supported)
            {
                Debug.LogError("This graphics card cannot store particles in floating-point pictures.");
                enabled = false;
                return;
            }
            field = new ParticleField();
            trails = new Material(Resources.Load<Shader>("Trails"));
            ColorScale = MakeColors();
            trails.SetTexture(Colors, ColorScale);
            trails.SetFloat(Strength, 0.6f);
            mesh = TrailMesh();
            for (int i = 0; i < parts.Length; i++)
            {
                parts[i] = new MaterialPropertyBlock();
                parts[i].SetFloat(FirstRow, i * RowsPerPart);
            }
        }

        void Update()
        {
            for (int i = 0; Maps.Manifest != null && i < Maps.Manifest.levels.Length; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                    Level = i;
            if (Input.GetKeyDown(KeyCode.Space))
                Paused = !Paused;
            if (Input.GetKeyDown(KeyCode.H))
            {
                Hidden = !Hidden;
                Shader.SetGlobalFloat(GlobeLight, Hidden ? 1 : 0.55f);
            }
        }

        void LateUpdate()
        {
            if (Maps.Manifest == null)
                return;
            Clock ??= new WindClock(Maps.Manifest.Start, Maps.Manifest.hours, Maps.Manifest.count);
            Maps.Need(Level, Clock.Before);
            // Until the next maps arrive, the clock waits and the last wind keeps blowing.
            bool ready = Maps.TryGet(Level, Clock.Before, out WindMap first) & Maps.TryGet(Level, Clock.Before + 1, out WindMap second);
            bool fresh = ready && shownLevel != Level;
            if (ready)
            {
                (before, after, share) = (first, second, Clock.Share);
                shownLevel = Level;
                Running = true;
            }
            if (!Running)
                return;

            float seconds = Paused ? 0 : Mathf.Min(Time.unscaledDeltaTime, LongestFrame);
            double windSeconds = seconds * HoursPerSecond * 3600;
            sinceCapture += seconds;
            bool capture = sinceCapture >= CaptureSeconds;
            if (capture)
                sinceCapture %= CaptureSeconds;
            Vec3 middle = Sphere.Point(Rig.Orbit.Longitude, Rig.Orbit.Latitude);
            field.SetCap(new Vector3((float)middle.X, (float)middle.Y, (float)middle.Z),
                ViewCap.Radius(Rig.Orbit.Distance, (double)Screen.width / Screen.height));
            field.Move(before, after, share, windSeconds, seconds, capture, fresh);
            if (ready)
                Clock.Advance(windSeconds);
            if (!Hidden)
                Draw();
        }

        void Draw()
        {
            trails.SetTexture(Particles, field.Places);
            trails.SetFloat(SinceCapture, sinceCapture / CaptureSeconds);
            trails.SetFloat(Fastest, Maps.Manifest.levels[shownLevel].range);
            trails.SetFloat(Width, Mathf.Max(1, Screen.height / 900f));
            foreach (MaterialPropertyBlock part in parts)
                Graphics.DrawMesh(mesh, Matrix4x4.identity, trails, 0, null, 0, part, ShadowCastingMode.Off, false);
        }

        void OnDestroy() => field?.Dispose();

        /// <summary>One ribbon for each particle in ten rows. The vertices hold numbers for the shader, not places.</summary>
        static Mesh TrailMesh()
        {
            const int points = ParticleField.Blocks, count = ParticleField.Side * RowsPerPart;
            var vertices = new Vector3[count * points * 2];
            var triangles = new int[count * (points - 1) * 6];
            for (int particle = 0, v = 0, t = 0; particle < count; particle++)
                for (int point = 0; point < points; point++, v += 2)
                {
                    vertices[v] = new Vector3(particle, point, -1);
                    vertices[v + 1] = new Vector3(particle, point, 1);
                    if (point == points - 1)
                        continue;
                    foreach (int corner in new[] { 0, 1, 2, 2, 1, 3 })
                        triangles[t++] = v + corner;
                }
            var mesh = new Mesh { vertices = vertices, triangles = triangles, bounds = new Bounds(Vector3.zero, Vector3.one * 100) };
            mesh.UploadMeshData(true);
            return mesh;
        }

        static Texture2D MakeColors()
        {
            var stops = new[]
            {
                new Color(0.30f, 0.45f, 0.85f), new Color(0.35f, 0.80f, 0.90f), new Color(0.95f, 0.95f, 0.70f),
                new Color(1.00f, 0.65f, 0.25f), new Color(0.95f, 0.25f, 0.35f)
            };
            var texture = new Texture2D(256, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 256; x++)
            {
                float place = x / 255f * (stops.Length - 1);
                int i = Mathf.Min((int)place, stops.Length - 2);
                texture.SetPixel(x, 0, Color.Lerp(stops[i], stops[i + 1], place - i));
            }
            texture.Apply();
            return texture;
        }
    }
}
