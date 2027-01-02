using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Networking;

namespace Earthflow.View
{
    /// <summary>What tools/wind writes next to the maps.</summary>
    [Serializable]
    public sealed class WindManifest
    {
        [Serializable]
        public sealed class Level
        {
            public string folder, name, height;
            /// <summary>The speed in m/s at the fast end of the color scale.</summary>
            public float range;
            /// <summary>Extra speed-up for heights where the wind is slow.</summary>
            public float speedUp;
            public float[] strongest;
        }

        public string start;
        public int hours, count;
        public Level[] levels;

        public DateTime Start => DateTime.Parse(start, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal);
    }

    /// <summary>Downloads wind maps shortly before they are needed, and frees old ones.</summary>
    public sealed class WindMaps : MonoBehaviour
    {
        const float RetrySeconds = 2;

        public WindManifest Manifest { get; private set; }
        /// <summary>True after a download failed, until one works again.</summary>
        public bool Trouble { get; private set; }

        readonly Dictionary<(int Level, int Map), WindMap> loaded = new Dictionary<(int, int), WindMap>();
        readonly HashSet<(int, int)> requested = new HashSet<(int, int)>();
        readonly List<(int, int)> old = new List<(int, int)>();

        IEnumerator Start()
        {
            while (Manifest == null)
                yield return Fetch("wind/manifest.json", bytes =>
                    Manifest = JsonUtility.FromJson<WindManifest>(System.Text.Encoding.UTF8.GetString(bytes)));
        }

        public bool TryGet(int level, int map, out WindMap found) => loaded.TryGetValue((level, map), out found);

        /// <summary>Asks for a map and the two after it.</summary>
        public void Need(int level, int map)
        {
            for (int i = 0; i < 3; i++)
            {
                // After the last map the wind starts again.
                (int, int) key = (level, (map + i) % Manifest.count);
                if (!loaded.ContainsKey(key) && requested.Add(key))
                    StartCoroutine(Load(key.Item1, key.Item2));
            }
        }

        /// <summary>Frees all maps except one and the two after it. Call it only when the particles use those.</summary>
        public void KeepOnly(int level, int map)
        {
            old.Clear();
            foreach ((int Level, int Map) key in loaded.Keys)
                if (key.Level != level || (key.Map - map + Manifest.count) % Manifest.count > 2)
                    old.Add(key);
            foreach ((int, int) key in old)
            {
                Destroy(loaded[key].Picture);
                loaded.Remove(key);
            }
        }

        IEnumerator Load(int level, int map)
        {
            WindManifest.Level about = Manifest.levels[level];
            yield return Fetch($"wind/{about.folder}/{map}.png", bytes =>
            {
                // Linear, because the colors are numbers and must not be adjusted like a photo.
                var picture = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                // Stays readable, for the probe.
                picture.LoadImage(bytes, false);
                loaded[(level, map)] = new WindMap(picture, about.strongest[map]);
            });
            requested.Remove((level, map));
        }

        IEnumerator Fetch(string file, Action<byte[]> use)
        {
            using (UnityWebRequest request = UnityWebRequest.Get($"{Application.streamingAssetsPath}/{file}"))
            {
                yield return request.SendWebRequest();
                Trouble = request.result != UnityWebRequest.Result.Success;
                if (!Trouble)
                {
                    use(request.downloadHandler.data);
                    yield break;
                }
            }
            yield return new WaitForSecondsRealtime(RetrySeconds);
        }
    }
}
