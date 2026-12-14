using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// Builds the WebGL player into &lt;project&gt;/Build/WebGL. Usable from the menu or from
    /// the command line:
    /// <code>Unity -batchmode -quit -projectPath . -buildTarget WebGL -executeMethod SlotGame.EditorTools.WebGLBuilder.Build</code>
    /// </summary>
    public static class WebGLBuilder
    {
        private const string OutputFolder = "Build/WebGL";

        // Custom page in Assets/WebGLTemplates/SlotGame: scales the game to fit the browser
        // window at 16:9 instead of the default template's fixed 1280x720 canvas, which is cut
        // off on laptop screens with display scaling.
        private const string WebTemplate = "PROJECT:SlotGame";

        [MenuItem("Tools/Slot Game/3. Build WebGL", priority = 20)]
        public static void Build()
        {
            string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            if (scenes.Length == 0)
            {
                Fail("No scenes in Build Settings. Run 'Tools > Slot Game > 2. Build Scene, Prefabs and Animations' first.");
                return;
            }

            PlayerSettings.WebGL.template = WebTemplate;
            AssetDatabase.SaveAssets();

            string projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? throw new InvalidOperationException("Project root not found.");
            string outputPath = Path.Combine(projectRoot, OutputFolder);

            // Start clean so files from older builds never linger in the committed build.
            if (Directory.Exists(outputPath))
            {
                Directory.Delete(outputPath, true);
            }

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[WebGLBuilder] Build succeeded in {summary.totalTime.TotalSeconds:F0}s → {outputPath}");
            }
            else
            {
                Fail($"[WebGLBuilder] Build {summary.result} with {summary.totalErrors} error(s).");
            }
        }

        private static void Fail(string message)
        {
            Debug.LogError(message);
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
        }
    }
}
