#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace IPLLegends.EditorTools
{
    /// <summary>Creates a reproducible ARM64 Android APK from the enabled project scenes.</summary>
    public static class AndroidBuildPipeline
    {
        private const string OutputPath = "Build/Android/IPLLegends.apk";

        [MenuItem("IPLLegends/Build/Android ARM64 APK")]
        public static void BuildAndroidApk()
        {
            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            if (scenes.Length == 0)
                throw new InvalidOperationException("No enabled scenes are registered in Build Settings.");

            foreach (string scene in scenes)
            {
                if (!File.Exists(scene))
                    throw new FileNotFoundException("A registered build scene is missing: " + scene, scene);
            }

            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                throw new InvalidOperationException("Unity could not switch to the Android build target. Install Android Build Support, SDK, NDK and OpenJDK.");

            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            EditorUserBuildSettings.buildAppBundle = false;

            string absoluteOutput = Path.GetFullPath(OutputPath);
            Directory.CreateDirectory(Path.GetDirectoryName(absoluteOutput));

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = absoluteOutput,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Android APK build failed: " + report.summary.result +
                    " — " + report.summary.totalErrors + " errors. See the Unity build log.");

            Debug.Log("IPLLegends Android ARM64 APK created: " + absoluteOutput +
                " (" + report.summary.totalSize + " bytes)");
        }
    }
}
#endif
