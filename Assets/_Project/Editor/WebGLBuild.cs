using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Platformer.EditorTools
{
    /// <summary>
    /// Brauzer versiyasi (iPhone Safari, Android Chrome, kompyuter). Natija: &lt;loyiha&gt;/Build/WebGL/
    /// Shablon: Assets/WebGLTemplates/Nuri (yuklanish ekrani, "Telefonni yoting", bosh ekranga qo'shish).
    /// Buyruq qatoridan: Unity.exe -batchmode -quit -projectPath . -executeMethod Platformer.EditorTools.WebGLBuild.Build
    /// </summary>
    public static class WebGLBuild
    {
        public static readonly string OutputDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Build", "WebGL"));
        private static string LogPath => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "build_webgl.log"));

        [MenuItem("Tools/Platformer/7. WebGL build (brauzer)")]
        public static void BuildMenu()
        {
            var report = BuildReportOnly();
            if (report != null && report.summary.result == BuildResult.Succeeded)
                EditorUtility.RevealInFinder(Path.Combine(OutputDir, "index.html"));
        }

        public static void Build() => BuildReportOnly();

        /// <summary>Netlify repo'dagi web/ papkasini e'lon qiladi (netlify.toml): yangi build'ni o'sha yerga ko'chiramiz.</summary>
        private static void CopyToWeb()
        {
            string web = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "web"));
            if (Directory.Exists(web)) Directory.Delete(web, true);
            foreach (var file in Directory.GetFiles(OutputDir, "*", SearchOption.AllDirectories))
            {
                string dest = Path.Combine(web, Path.GetRelativePath(OutputDir, file));
                Directory.CreateDirectory(Path.GetDirectoryName(dest));
                File.Copy(file, dest);
            }
            Debug.Log("WebGL build web/ papkasiga ko'chirildi: commit + push qilinsa Netlify saytni yangilaydi.");
        }

        private static BuildReport BuildReportOnly()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                const string msg = "WEBGL BUILD: Web Build Support moduli o'rnatilmagan (Unity Hub → Installs → Add modules).";
                Debug.LogError(msg);
                File.WriteAllText(LogPath, msg);
                return null;
            }

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
            {
                Debug.LogError("WebGL build: Build Settings'da sahna yo'q.");
                return null;
            }

            var prevGroup = EditorUserBuildSettings.selectedBuildTargetGroup;
            var prevTarget = EditorUserBuildSettings.activeBuildTarget;
            if (prevTarget != BuildTarget.WebGL)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);

            PlayerSettings.WebGL.template = "PROJECT:Nuri";
            // Gzip + fallback: har qanday hostingda (Netlify, GitHub Pages) qo'shimcha header'siz ishlaydi
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.nameFilesAsHashes = true; // yangi versiyada eski fayllar keshdan olinmasin
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;

            if (Directory.Exists(OutputDir)) Directory.Delete(OutputDir, true);
            Directory.CreateDirectory(OutputDir);

            BuildReport report;
            try
            {
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = OutputDir,
                    target = BuildTarget.WebGL,
                    targetGroup = BuildTargetGroup.WebGL,
                    options = BuildOptions.None,
                });
            }
            finally
            {
                // Unity keyingi safar ham avvalgi platformada (Android/Windows) ochilsin
                if (prevTarget != BuildTarget.WebGL)
                    EditorUserBuildSettings.SwitchActiveBuildTarget(prevGroup, prevTarget);
                AssetDatabase.SaveAssets();
            }

            var s = report.summary;
            string result = $"WEBGL BUILD {s.result}: {s.outputPath}  ({s.totalSize / (1024 * 1024)} MB, {s.totalTime.TotalSeconds:0}s, xatolar: {s.totalErrors})";
            if (s.result == BuildResult.Succeeded) Debug.Log(result); else Debug.LogError(result);
            if (s.result == BuildResult.Succeeded) CopyToWeb();
            var errors = report.steps.SelectMany(st => st.messages)
                .Where(m => m.type == LogType.Error || m.type == LogType.Exception)
                .Select(m => "  " + m.content).Take(30);
            File.WriteAllText(LogPath, result + "\n" + string.Join("\n", errors));
            if (Application.isBatchMode) EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
            return report;
        }
    }
}
