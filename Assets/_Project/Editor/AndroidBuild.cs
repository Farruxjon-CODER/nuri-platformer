using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Platformer.EditorTools
{
    /// <summary>Android uchun .apk build. Natija: &lt;loyiha&gt;/Build/Android/Nuri.apk</summary>
    public static class AndroidBuild
    {
        public static readonly string OutputDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Build", "Android"));
        private static string LogPath => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "build_android.log"));

        [MenuItem("Tools/Platformer/6. Android build (.apk)")]
        public static void BuildMenu()
        {
            var report = Build();
            if (report != null && report.summary.result == BuildResult.Succeeded)
                EditorUtility.RevealInFinder(Path.Combine(OutputDir, "Nuri.apk"));
        }

        [MenuItem("Tools/Platformer/Dev/Android build (papka ochilmasin)")]
        public static void BuildQuiet() => Build();

        public static BuildReport Build()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                const string msg = "ANDROID BUILD: Android Build Support moduli o'rnatilmagan. " +
                                   "Unity Hub → Installs → 6000.7.0f1 → Add modules → Android Build Support (OpenJDK va Android SDK & NDK bilan) ni o'rnating.";
                Debug.LogError(msg);
                File.WriteAllText(LogPath, msg);
                return null;
            }

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
            {
                Debug.LogError("Android build: Build Settings'da sahna yo'q. Avval 3-qadamni bajaring.");
                return null;
            }
            Directory.CreateDirectory(OutputDir);
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            var android = UnityEditor.Build.NamedBuildTarget.Android;
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.SetApplicationIdentifier(android, "com.indieuz.nuri");
            EditorUserBuildSettings.buildAppBundle = false; // .apk — telefonga to'g'ridan-to'g'ri o'rnatish uchun
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Path.Combine(OutputDir, "Nuri.apk"),
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            string result = $"ANDROID BUILD {s.result}: {s.outputPath}  ({s.totalSize / (1024 * 1024)} MB, {s.totalTime.TotalSeconds:0}s, xatolar: {s.totalErrors})";
            if (s.result == BuildResult.Succeeded) Debug.Log(result); else Debug.LogError(result);
            var errors = report.steps.SelectMany(st => st.messages)
                .Where(m => m.type == LogType.Error || m.type == LogType.Exception)
                .Select(m => "  " + m.content).Take(30);
            File.WriteAllText(LogPath, result + "\n" + string.Join("\n", errors));
            return report;
        }
    }
}
