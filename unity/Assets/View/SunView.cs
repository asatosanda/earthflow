using System;
using Earthflow.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Earthflow.View
{
    /// <summary>Puts the Sun where it was at the wind's date and time, and draws the glow of the air.</summary>
    public sealed class SunView : MonoBehaviour
    {
        // Used until the wind's clock has loaded.
        static readonly DateTime FirstMoment = new DateTime(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc);
        static readonly int SunId = Shader.PropertyToID("_Sun"), TableId = Shader.PropertyToID("_AirTable"),
            ExposureId = Shader.PropertyToID("_Exposure");

        public WindView Wind;

        public bool Sunlight { get; set; } = true;
        /// <summary>Only shows with the sunlight on, because the air glows with it.</summary>
        public bool Glow { get; set; } = true;

        Material air;
        Mesh mesh;

        void Awake()
        {
            Shader.SetGlobalTexture(TableId, TablePicture());
            Shader.SetGlobalFloat(ExposureId, 3);
        }

        void Start()
        {
            air = new Material(Resources.Load<Shader>("Air"));
            mesh = GlobeView.Grid(180, 90);
        }

        void OnDisable() => Shader.SetGlobalVector(SunId, Vector4.zero);

        void LateUpdate()
        {
            Vec3 sun = Sun.Direction(Wind.Clock?.Now ?? FirstMoment);
            Shader.SetGlobalVector(SunId, new Vector4((float)sun.X, (float)sun.Y, (float)sun.Z, Sunlight ? 1 : 0));
            if (Sunlight && Glow)
                Graphics.DrawMesh(mesh, Matrix4x4.identity, air, 0, null, 0, null, ShadowCastingMode.Off, false);
        }

        static Texture2D TablePicture()
        {
            Vec3[] table = Air.MakeTable(64);
            var picture = new Texture2D(Air.TableWidth, Air.TableHeight, TextureFormat.RGBAHalf, false, true)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            picture.SetPixels(Array.ConvertAll(table, c => new Color((float)c.X, (float)c.Y, (float)c.Z, 1)));
            picture.Apply(false, true);
            return picture;
        }
    }
}
