using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildWebLab
{
    [MenuItem("Tools/Game Mechanics Lab/Build Web")]
    public static void Build()
    {
        string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/Lab"));
        string destination = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Site/unity/Build"));

        var compression = PlayerSettings.WebGL.compressionFormat;
        bool fallback = PlayerSettings.WebGL.decompressionFallback;
        var preloadedAssets = PlayerSettings.GetPreloadedAssets();
        try
        {
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                locationPathName = output,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            });

            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new BuildFailedException($"Web build failed: {report.summary.result}");
            }

            // The site supplies its own HTML and only needs Unity's runtime files.
            Directory.CreateDirectory(destination);
            string build = Path.Combine(output, "Build");
            foreach (string suffix in new[] { ".loader.js", ".data.unityweb", ".framework.js.unityweb", ".wasm.unityweb" })
            {
                File.Copy(Path.Combine(build, "Lab" + suffix), Path.Combine(destination, "lab" + suffix), true);
            }
        }
        finally
        {
            PlayerSettings.WebGL.compressionFormat = compression;
            PlayerSettings.WebGL.decompressionFallback = fallback;
            PlayerSettings.SetPreloadedAssets(preloadedAssets);
        }
    }
}
