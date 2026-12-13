using System;
using System.IO;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

namespace Platformer.Diagnostics
{
    /// <summary>
    /// Konsol xabarlari va kompilyatsiya xatolarini Logs/console_bridge.log fayliga yozadi.
    /// Alohida assembly'da — o'yin kodida xato bo'lsa ham ishlashda davom etadi.
    /// </summary>
    [InitializeOnLoad]
    internal static class ConsoleLogBridge
    {
        private static readonly string LogPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "console_bridge.log"));
        private static readonly object Gate = new();

        static ConsoleLogBridge()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
            Application.logMessageReceivedThreaded -= OnLog;
            Application.logMessageReceivedThreaded += OnLog;
            CompilationPipeline.compilationStarted -= OnCompileStarted;
            CompilationPipeline.compilationStarted += OnCompileStarted;
            CompilationPipeline.assemblyCompilationFinished -= OnAssemblyCompiled;
            CompilationPipeline.assemblyCompilationFinished += OnAssemblyCompiled;
            Write("INFO", "=== Domain reload (scripts loaded) ===");
        }

        private static void OnCompileStarted(object _) => Write("INFO", "=== Compilation started ===");

        private static void OnAssemblyCompiled(string assembly, CompilerMessage[] messages)
        {
            int errors = 0;
            foreach (var m in messages)
            {
                if (m.type == CompilerMessageType.Error) errors++;
                if (m.type == CompilerMessageType.Error || m.type == CompilerMessageType.Warning)
                    Write(m.type == CompilerMessageType.Error ? "COMPILE-ERROR" : "COMPILE-WARN", $"{m.file}({m.line}): {m.message}");
            }
            Write("INFO", $"Compiled {Path.GetFileName(assembly)} — errors: {errors}");
        }

        private static void OnLog(string condition, string stackTrace, LogType type)
        {
            string tag = type switch
            {
                LogType.Error => "ERROR",
                LogType.Exception => "EXCEPTION",
                LogType.Assert => "ASSERT",
                LogType.Warning => "WARN",
                _ => "LOG",
            };
            string text = condition;
            if (type == LogType.Exception || type == LogType.Error)
                text += "\n" + stackTrace;
            Write(tag, text);
        }

        private static void Write(string tag, string text)
        {
            try
            {
                lock (Gate)
                    File.AppendAllText(LogPath, $"[{DateTime.Now:HH:mm:ss}] {tag}: {text}\n");
            }
            catch { /* log yozilmasa ham muharrir ishlashi kerak */ }
        }
    }
}
