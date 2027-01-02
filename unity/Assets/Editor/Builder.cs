using System;
using System.IO;
using Earthflow.Core;
using Earthflow.View;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Earthflow.Editor
{
    /// <summary>Creates the scene from code and builds the web player.</summary>
    public static class Builder
    {
        const string ScenePath = "Assets/Scenes/Main.unity", PanelPath = "Assets/Scenes/Panel.asset";

        [MenuItem("Earthflow/Create scene")]
        public static void CreateScene()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var viewer = new GameObject("Camera") { tag = "MainCamera" };
            var camera = viewer.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.fieldOfView = (float)Orbit.FieldOfView;
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = 10;
            var rig = viewer.AddComponent<GlobeRig>();

            var globe = new GameObject("Globe").AddComponent<GlobeView>();
            globe.Rig = rig;
            var wind = new GameObject("Wind").AddComponent<WindView>();
            wind.Rig = rig;
            wind.Maps = wind.gameObject.AddComponent<WindMaps>();
            var sun = new GameObject("Sun").AddComponent<SunView>();
            sun.Wind = wind;
            var speed = new GameObject("Checks").AddComponent<SpeedCheck>();
            speed.Globe = globe;
            speed.Wind = wind;
            speed.Sun = sun;
            var document = new GameObject("Controls").AddComponent<UIDocument>();
            document.panelSettings = Panel();
            var controls = document.gameObject.AddComponent<Controls>();
            controls.Globe = globe;
            controls.Rig = rig;
            controls.Wind = wind;
            controls.Sun = sun;
            controls.Speed = speed;
            controls.WindCheck = speed.gameObject.AddComponent<WindCheck>();
            controls.AirCheck = speed.gameObject.AddComponent<AirCheck>();
            controls.ProbeCheck = speed.gameObject.AddComponent<ProbeCheck>();
            controls.ProbeCheck.Wind = wind;
            controls.ProbeCheck.Controls = controls;
            controls.Tour = new GameObject("Tour").AddComponent<Tour>();
            controls.Tour.Rig = rig;
            controls.Tour.Wind = wind;
            rig.Controls = controls;
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        static PanelSettings Panel()
        {
            var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/View/Theme.tss");
            if (theme == null)
                throw new BuildFailedException("Assets/View/Theme.tss did not import");
            var panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet = theme;
            panel.scaleMode = PanelScaleMode.ConstantPixelSize;
            AssetDatabase.CreateAsset(panel, PanelPath);
            return panel;
        }

        // Run with: -batchmode -quit -executeMethod Earthflow.Editor.Builder.Web -customBuildPath <folder>
        public static void Web()
        {
            if (!File.Exists("Assets/StreamingAssets/wind/manifest.json"))
                throw new BuildFailedException("The wind maps are missing. Run: python -m tools.wind.build");
            CreateScene();
            PlayerSettings.companyName = "Asato Sanda";
            PlayerSettings.productName = "Earthflow";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.runInBackground = true;
            PlayerSettings.WebGL.template = "PROJECT:Earthflow";
            // GitHub Pages cannot send compression headers, so the loader unpacks the files itself.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = Argument("-customBuildPath") ?? "Build/web",
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Web build {report.summary.result}: {report.summary.totalErrors} errors");
        }

        static string Argument(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }
    }
}
