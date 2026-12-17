using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FireRescue.EditorTools
{
    /// <summary>Batch entry point: makes the one scene if it is missing, then builds the Windows player.</summary>
    public static class BuildScript
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string OutPath = "Build/Windows/FireRescue.exe";

        [MenuItem("Fire Rescue/Build Windows")]
        public static void BuildWindows()
        {
            EnsurePipeline();
            EnsureScene();
            ModernModelsBuilder.Ensure();
            PlayerSettings.companyName = "MindAttic";
            PlayerSettings.productName = "Fire Rescue";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = OutPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log("[FireRescue] build " + report.summary.result + " -> " + OutPath + " (" + report.summary.totalSize + " bytes)");
            if (Application.isBatchMode)
                EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        const string WebGLOutPath = "Build/WebGL";

        /// <summary>
        /// Batch entry point for the playable web build (the GitHub Page). Uncompressed, because GitHub Pages
        /// can't send the Content-Encoding header that Brotli or gzip builds need.
        /// </summary>
        [MenuItem("Fire Rescue/Build WebGL")]
        public static void BuildWebGL()
        {
            EnsurePipeline();
            EnsureScene();
            ModernModelsBuilder.Ensure();
            PlayerSettings.companyName = "MindAttic";
            PlayerSettings.productName = "Fire Rescue";
            PlayerSettings.runInBackground = true;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.defaultWebScreenWidth = 960;
            PlayerSettings.defaultWebScreenHeight = 540;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = WebGLOutPath,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log("[FireRescue] WebGL build " + report.summary.result + " -> " + WebGLOutPath + " (" + report.summary.totalSize + " bytes)");
            if (Application.isBatchMode)
                EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        const string PipelinePath = "Assets/Settings/FireRescueURP.asset";
        const string RendererPath = "Assets/Settings/FireRescueURP_Renderer.asset";

        /// <summary>
        /// Unity 7 has no built-in render pipeline: with no pipeline asset assigned, cameras (and the IMGUI
        /// overlay the game draws through) render nothing and the window stays black. Make a URP asset and
        /// assign it to Graphics and every quality level.
        /// </summary>
        [MenuItem("Fire Rescue/Ensure Render Pipeline")]
        public static void EnsurePipeline()
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (asset == null)
            {
                Directory.CreateDirectory("Assets/Settings");
                var data = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(data, RendererPath);
                asset = UniversalRenderPipelineAsset.Create(data);
                AssetDatabase.CreateAsset(asset, PipelinePath);
            }
            GraphicsSettings.defaultRenderPipeline = asset;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = asset;
            }
            QualitySettings.SetQualityLevel(current, false);
            AssetDatabase.SaveAssets();
            Debug.Log("[FireRescue] render pipeline: " + PipelinePath);
        }

        /// <summary>Batch entry: assign the pipeline, then quit.</summary>
        public static void EnsurePipelineAndExit()
        {
            EnsurePipeline();
            EnsureScene();
            ModernModelsBuilder.Ensure();
            AssetDatabase.SaveAssets();
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var cam = new GameObject("Camera") { tag = "MainCamera" };
                Camera c = cam.AddComponent<Camera>();
                c.orthographic = true;
                c.clearFlags = CameraClearFlags.SolidColor;
                c.backgroundColor = Color.black;
                cam.AddComponent<AudioListener>();
                new GameObject("Fire Rescue").AddComponent<FireRescueGame>();
                Directory.CreateDirectory("Assets/Scenes");
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
