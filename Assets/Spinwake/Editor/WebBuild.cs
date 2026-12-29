using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// Builds the game for the browser into Builds/Web and leaves the project settings as they were.
public static class WebBuild
{
    [MenuItem("Tools/Build Web")]
    public static void Build()
    {
        var format = PlayerSettings.WebGL.compressionFormat;
        bool fallback = PlayerSettings.WebGL.decompressionFallback;
        try
        {
            // the fallback lets any static host serve the compressed files without special headers
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = "Builds/Web",
                targetGroup = BuildTargetGroup.WebGL,
                target = BuildTarget.WebGL,
            });
            Debug.Log($"Web build: {report.summary.result}, {report.summary.totalSize / 1048576} MB, {report.summary.totalErrors} errors");
        }
        finally
        {
            PlayerSettings.WebGL.compressionFormat = format;
            PlayerSettings.WebGL.decompressionFallback = fallback;
        }
    }
}
