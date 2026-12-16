using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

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
            EnsureScene();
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
