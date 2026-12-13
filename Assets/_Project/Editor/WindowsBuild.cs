using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Platformer.EditorTools
{
    /// <summary>Windows uchun tayyor .exe build. Natija: &lt;loyiha&gt;/Build/Windows/</summary>
    public static class WindowsBuild
    {
        public static readonly string OutputDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Build", "Windows"));

        [MenuItem("Tools/Platformer/5. Windows build (.exe)")]
        public static void BuildMenu()
        {
            var report = Build();
            if (report == null) return;
            bool ok = report.summary.result == BuildResult.Succeeded;
            if (ok) EditorUtility.RevealInFinder(Path.Combine(OutputDir, "Nuri.exe"));
        }

        [MenuItem("Tools/Platformer/Dev/Windows build (papka ochilmasin)")]
        public static void BuildQuiet() => Build();

        public static BuildReport Build()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
            {
                Debug.LogError("Build: Build Settings'da sahna yo'q. Avval 3-qadamni bajaring.");
                return null;
            }
            Directory.CreateDirectory(OutputDir);
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Path.Combine(OutputDir, "Nuri.exe"),
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            string msg = $"BUILD {s.result}: {s.outputPath}  ({s.totalSize / (1024 * 1024)} MB, {s.totalTime.TotalSeconds:0}s, xatolar: {s.totalErrors})";
            if (s.result == BuildResult.Succeeded) Debug.Log(msg); else Debug.LogError(msg);
            File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "build_result.log")), msg);
            return report;
        }
    }
}
