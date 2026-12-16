using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ARTD.EditorTools
{
    public static class AndroidBuild
    {
        const string OutputDir = "Builds";

        [MenuItem("AR TD/Build Android APK")]
        public static void BuildApk()
        {
            Directory.CreateDirectory(OutputDir);
            EditorUserBuildSettings.buildAppBundle = false;

            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = Path.Combine(OutputDir, "LanthornBeshadowed.apk"),
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            };

            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            Debug.Log($"[AndroidBuild] Result: {summary.result}, size: {summary.totalSize / (1024f * 1024f):0.0} MB, " +
                      $"time: {summary.totalTime}, errors: {summary.totalErrors}, warnings: {summary.totalWarnings}");

            if (Application.isBatchMode && summary.result != BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }
    }
}
