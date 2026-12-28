using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Starfall.Mobile.Editor
{
    internal static class AndroidPackage
    {
        public static void Build(string scene)
        {
            string directory = Path.GetFullPath("../output/mobile");
            Directory.CreateDirectory(directory);
            string output = Path.Combine(directory, "StarfallArena.apk");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { scene }, locationPathName = output,
                target = BuildTarget.Android, options = BuildOptions.None
            });
            var summary = report.summary;
            Debug.Log($"Android build result={summary.result}; errors={summary.totalErrors}; warnings={summary.totalWarnings}");
            if (summary.totalWarnings > 0)
                foreach (var step in report.steps)
                    foreach (var message in step.messages)
                        if (message.type == LogType.Warning) Debug.Log($"Build note ({step.name}): {message.content}");
            if (summary.result != BuildResult.Succeeded || !File.Exists(output))
                throw new BuildFailedException("Android APK build failed. Check the Unity build log.");
            // Import settings alone didn't catch the Android RGBA32 fallback on the original field.
            foreach (var file in report.packedAssets)
                foreach (var asset in file.contents)
                    if (asset.sourceAssetPath == "Assets/Art/GardenFloor.png")
                    {
                        Debug.Log($"Garden floor packed size: {asset.packedSize} bytes");
                        if (asset.packedSize >= 2048 * 2048 * 4)
                            Debug.LogWarning("Garden floor reached RGBA32 size. Check Android texture compression.");
                    }
            Debug.Log($"APK: {output} ({new FileInfo(output).Length} bytes)");
        }
    }
}
