using System;
using Earthflow.Core;
using UnityEngine;

namespace Earthflow.View
{
    /// <summary>A wind map on the graphics card, and the speed that its largest value stands for.</summary>
    public sealed class WindMap
    {
        public readonly Texture2D Picture;
        public readonly float Strongest;

        WindGrid grid;

        public WindMap(Texture2D picture, float strongest)
        {
            Picture = picture;
            picture.wrapModeU = TextureWrapMode.Repeat;
            picture.wrapModeV = TextureWrapMode.Clamp;
            picture.filterMode = FilterMode.Bilinear;
            Strongest = strongest;
        }

        /// <summary>The same map in C#, made when it is first needed.</summary>
        public WindGrid Grid => grid ??= Read();

        WindGrid Read()
        {
            Color32[] colors = Picture.GetPixels32();
            var dots = new byte[colors.Length * 2];
            for (int i = 0; i < colors.Length; i++)
            {
                // Unity's pictures start at the bottom, and the map starts in the north.
                Color32 color = colors[(WindGrid.Height - 1 - i / WindGrid.Width) * WindGrid.Width + i % WindGrid.Width];
                dots[i * 2] = color.r;
                dots[i * 2 + 1] = color.g;
            }
            return new WindGrid(dots, Strongest);
        }
    }

    /// <summary>The places of all particles, kept and moved on the graphics card. See Particles.cginc.</summary>
    public sealed class ParticleField : IDisposable
    {
        // These match Particles.cginc.
        public const int Side = 320, Blocks = 7, Count = Side * Side;

        static readonly int Particles = Shader.PropertyToID("_Particles"), Before = Shader.PropertyToID("_WindBefore"),
            After = Shader.PropertyToID("_WindAfter"), Wind = Shader.PropertyToID("_Wind"), Cap = Shader.PropertyToID("_Cap"),
            LeaveBelow = Shader.PropertyToID("_LeaveBelow"), Newcomers = Shader.PropertyToID("_Newcomers"),
            Aging = Shader.PropertyToID("_Aging"), Capture = Shader.PropertyToID("_Capture"),
            Fresh = Shader.PropertyToID("_Fresh"), Frame = Shader.PropertyToID("_Frame");

        readonly Material mover = new Material(Resources.Load<Shader>("MoveParticles"));
        RenderTexture now = Create(), next = Create();
        double capRadius = Math.PI;
        int frame;

        public static bool Supported => SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBFloat);

        public Texture Places => now;

        /// <summary>The part of the globe where particles live. When it grows, some move to fill the new part.</summary>
        public void SetCap(Vector3 middle, double radius)
        {
            mover.SetVector(Cap, new Vector4(middle.x, middle.y, middle.z, (float)Math.Cos(radius)));
            mover.SetFloat(LeaveBelow, radius * 1.1 < Math.PI ? (float)Math.Cos(radius * 1.1) : -2);
            mover.SetFloat(Newcomers, (float)ViewCap.Newcomers(capRadius, radius));
            capRadius = radius;
        }

        public void Move(WindMap before, WindMap after, double share, double windSeconds, float realSeconds,
            bool capture, bool fresh)
        {
            mover.SetTexture(Before, before.Picture);
            mover.SetTexture(After, after.Picture);
            mover.SetVector(Wind, new Vector4(before.Strongest, after.Strongest, (float)share,
                (float)(windSeconds / (Sphere.RadiusKm * 1000))));
            mover.SetFloat(Aging, realSeconds);
            mover.SetFloat(Capture, capture ? 1 : 0);
            mover.SetFloat(Fresh, fresh ? 1 : 0);
            mover.SetInteger(Frame, ++frame);
            mover.SetTexture(Particles, now);
            Graphics.Blit(null, next, mover);
            (now, next) = (next, now);
        }

        /// <summary>Copies the places back from the graphics card. Slow, so only checks use it.</summary>
        public Color[] Read()
        {
            var copy = new Texture2D(Side, Side, TextureFormat.RGBAFloat, false, true);
            RenderTexture active = RenderTexture.active;
            RenderTexture.active = now;
            copy.ReadPixels(new Rect(0, 0, Side, Side), 0, 0);
            RenderTexture.active = active;
            Color[] places = copy.GetPixels();
            UnityEngine.Object.Destroy(copy);
            return places;
        }

        static RenderTexture Create()
        {
            var texture = new RenderTexture(Side * Blocks, Side, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.Create();
            return texture;
        }

        public void Dispose()
        {
            now.Release();
            next.Release();
            UnityEngine.Object.Destroy(mover);
        }
    }
}
