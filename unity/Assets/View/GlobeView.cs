using System;
using System.Collections;
using System.Collections.Generic;
using Earthflow.Core;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Rendering;

namespace Earthflow.View
{
    /// <summary>Downloads NASA's map tiles and draws the globe. A built-in picture is always underneath.</summary>
    public sealed class GlobeView : MonoBehaviour
    {
        const int TileGrid = 32;
        const float FadeSeconds = 0.25f;

        sealed class Tile
        {
            public Texture2D Picture;
            public MaterialPropertyBlock Properties;
            public float Opacity;
            public int LastUsed;
        }

        static readonly int Bounds = Shader.PropertyToID("_Bounds"), Opacity = Shader.PropertyToID("_Opacity"),
            MainTex = Shader.PropertyToID("_MainTex");
        // The shader moves the vertices, so Unity must not judge visibility from the flat mesh.
        static readonly Bounds Everywhere = new Bounds(Vector3.zero, Vector3.one * 100);

        public GlobeRig Rig;

        public bool ServiceDown => queue.ServiceDown;
        public int Remaining => selector.Wanted.Count;
        public int Drawn => selector.Draw.Count;

        readonly TileSelector selector = new TileSelector();
        readonly DownloadQueue queue = new DownloadQueue();
        readonly Dictionary<TileId, Tile> tiles = new Dictionary<TileId, Tile>();
        readonly Queue<(TileId, byte[])> arrived = new Queue<(TileId, byte[])>();
        readonly Material[] materials = new Material[TileId.LastLevel + 1];
        Func<TileId, float> opacityOf;
        MaterialPropertyBlock backup;
        Mesh tileMesh, globeMesh;

        void Start()
        {
            opacityOf = Use;
            var shader = Resources.Load<Shader>("Globe");
            // Finer levels have a later queue, so they are drawn on top. Level 0 is the built-in picture.
            for (int level = 0; level < materials.Length; level++)
                materials[level] = new Material(shader) { renderQueue = (int)RenderQueue.Transparent + level };
            tileMesh = Grid(TileGrid, TileGrid);
            globeMesh = Grid(180, 90);
            // Kept as a JPEG file, because Unity would unpack it into something many times larger.
            TryRead(Resources.Load<TextAsset>("Earth.jpg").bytes, out Texture2D picture);
            backup = Properties(picture, -180, 90, 360, 180);
            backup.SetFloat(Opacity, 1);
        }

        void LateUpdate()
        {
            Orbit orbit = Rig.Orbit;
            // Unpacking a picture takes a few milliseconds, so only one is done per frame.
            if (arrived.Count > 0)
            {
                (TileId id, byte[] bytes) = arrived.Dequeue();
                Unpack(id, bytes);
            }
            selector.Select(new Viewpoint(orbit.Longitude, orbit.Latitude, orbit.Distance,
                (float)Screen.width / Screen.height, Screen.height), opacityOf);
            while (queue.TryStart(selector.Wanted, Time.realtimeSinceStartupAsDouble, out TileId next))
                StartCoroutine(Download(next));

            Render(globeMesh, materials[0], backup);
            foreach (TileId id in selector.Draw)
            {
                Tile tile = tiles[id];
                tile.Opacity = Mathf.Min(1, tile.Opacity + Time.unscaledDeltaTime / FadeSeconds);
                tile.Properties.SetFloat(Opacity, tile.Opacity);
                Render(tileMesh, materials[id.Level], tile.Properties);
            }
            if (tiles.Count > TileSelector.KeptTiles)
                ForgetOldest();
        }

        /// <summary>How far a tile has faded in. Asking also marks it as in use, even if finer tiles hide it.</summary>
        float Use(TileId id)
        {
            if (!tiles.TryGetValue(id, out Tile tile))
                return 0;
            tile.LastUsed = Time.frameCount;
            return Mathf.Max(tile.Opacity, 0.001f);
        }

        void Render(Mesh mesh, Material material, MaterialPropertyBlock properties) =>
            Graphics.DrawMesh(mesh, Matrix4x4.identity, material, 0, null, 0, properties, ShadowCastingMode.Off, false);

        IEnumerator Download(TileId id)
        {
            using (UnityWebRequest request = UnityWebRequest.Get(id.Url))
            {
                request.timeout = 20;
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.Success)
                    arrived.Enqueue((id, request.downloadHandler.data));
                else
                    queue.Failed(id, Time.realtimeSinceStartupAsDouble);
            }
        }

        void Unpack(TileId id, byte[] bytes)
        {
            if (!TryRead(bytes, out Texture2D picture))
            {
                queue.Failed(id, Time.realtimeSinceStartupAsDouble);
                return;
            }
            tiles[id] = new Tile
            {
                Picture = picture,
                Properties = Properties(picture, id.West, id.North, id.Span, id.Span),
                LastUsed = Time.frameCount
            };
            queue.Finished(id);
        }

        static bool TryRead(byte[] jpeg, out Texture2D picture)
        {
            picture = new Texture2D(2, 2, TextureFormat.RGB24, true);
            if (!picture.LoadImage(jpeg, true))
            {
                Destroy(picture);
                return false;
            }
            picture.wrapMode = TextureWrapMode.Clamp;
            picture.filterMode = FilterMode.Trilinear;
            picture.anisoLevel = 4;
            return true;
        }

        static MaterialPropertyBlock Properties(Texture picture, double west, double north, double width, double height)
        {
            var properties = new MaterialPropertyBlock();
            properties.SetTexture(MainTex, picture);
            properties.SetVector(Bounds, new Vector4((float)(west * Sphere.Degrees), (float)(north * Sphere.Degrees),
                (float)(width * Sphere.Degrees), (float)(height * Sphere.Degrees)));
            return properties;
        }

        /// <summary>Frees the tile that has been out of view longest, unless every tile is in use.</summary>
        void ForgetOldest()
        {
            TileId oldest = default;
            int frame = Time.frameCount;
            foreach (KeyValuePair<TileId, Tile> entry in tiles)
                if (entry.Value.LastUsed < frame)
                {
                    frame = entry.Value.LastUsed;
                    oldest = entry.Key;
                }
            if (frame == Time.frameCount)
                return;
            Destroy(tiles[oldest].Picture);
            tiles.Remove(oldest);
        }

        /// <summary>A flat grid from 0 to 1. The shaders bend it onto the globe.</summary>
        internal static Mesh Grid(int across, int down)
        {
            var vertices = new Vector3[(across + 1) * (down + 1)];
            for (int y = 0, i = 0; y <= down; y++)
                for (int x = 0; x <= across; x++)
                    vertices[i++] = new Vector3((float)x / across, (float)y / down, 0);
            var triangles = new int[across * down * 6];
            for (int y = 0, i = 0; y < down; y++)
                for (int x = 0; x < across; x++)
                {
                    int a = y * (across + 1) + x, b = a + across + 1;
                    triangles[i++] = a;
                    triangles[i++] = a + 1;
                    triangles[i++] = b;
                    triangles[i++] = a + 1;
                    triangles[i++] = b + 1;
                    triangles[i++] = b;
                }
            var mesh = new Mesh { vertices = vertices, triangles = triangles, bounds = Everywhere };
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
