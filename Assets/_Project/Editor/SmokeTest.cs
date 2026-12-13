using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Platformer.Characters;
using Platformer.Core;
using Platformer.Level;
using Platformer.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Platformer.EditorTools
{
    /// <summary>
    /// Avtomatik o'yin testi (Play rejimida): menyu → har bir level → pauza → o'lim/respawn →
    /// level tugatish → keyingi sahna → Game Over. Natija: Logs/smoke_test.log
    /// </summary>
    [InitializeOnLoad, Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class SmokeTest
    {
        private const string Flag = "Platformer.SmokeTest.Run";
        private static readonly string LogPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "smoke_test.log"));

        private static IEnumerator routine;
        private static float waitUntil;
        private static double wallTimeout;
        private static Func<bool> waitCondition;
        private static int failures;
        private static int errorsLogged;
        private static readonly List<string> lines = new();

        static SmokeTest()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        [MenuItem("Tools/Platformer/Dev/Qurish + test (dialogsiz)")]
        public static void BuildAndTest()
        {
            if (GameFlowBuilder.Run(out string error)) Start();
            else Debug.LogError("Qurish xatosi: " + error);
        }

        [MenuItem("Tools/Platformer/4. Avtomatik test (Play)")]
        public static void Start()
        {
            if (EditorApplication.isPlaying) return;
            SessionState.SetBool(Flag, true);
            EditorSceneManager.SaveOpenScenes();
            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Flag, false)) return;
            SessionState.SetBool(Flag, false);
            failures = 0;
            errorsLogged = 0;
            lines.Clear();
            Application.logMessageReceived += OnLog;
            routine = Run();
            waitUntil = 0f;
            waitCondition = null;
            EditorApplication.update += Tick;
        }

        private static void OnLog(string msg, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                errorsLogged++;
                lines.Add($"  !! {type}: {msg}");
            }
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying) { Finish("Play rejimi to'xtatildi"); return; }
            // Muharrir fonda bo'lsa ham o'yin kadrlari ishlashi uchun
            EditorApplication.QueuePlayerLoopUpdate();
            float now = Time.unscaledTime;
            double wall = EditorApplication.timeSinceStartup;
            if (waitCondition != null)
            {
                if (!waitCondition() && now < waitUntil && wall < wallTimeout) return;
                waitCondition = null;
            }
            else if (now < waitUntil) return;

            bool more;
            try { more = routine.MoveNext(); }
            catch (Exception e) { Fail("Test kodi xatosi: " + e); more = false; }
            if (!more) { Finish(null); return; }

            switch (routine.Current)
            {
                case float seconds: waitUntil = now + seconds; break;
                case Func<bool> cond: waitCondition = cond; waitUntil = now + 12f; wallTimeout = wall + 120.0; break;
            }
        }

        private static void Finish(string reason)
        {
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            if (reason != null) Fail(reason);
            SaveSystem.ResetProgress();
            bool ok = failures == 0 && errorsLogged == 0;
            lines.Add(ok ? "SMOKE TEST PASSED" : $"SMOKE TEST FAILED (xatolar: {failures}, konsol xatolari: {errorsLogged})");
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
            File.WriteAllLines(LogPath, lines);
            Debug.Log(string.Join("\n", lines));
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
        }

        private static void Log(string s) => lines.Add("  " + s);
        private static void Fail(string s) { failures++; lines.Add("  FAIL: " + s); }
        private static void Check(bool cond, string what) { if (cond) Log("ok: " + what); else Fail(what); }

        private static string Scene => SceneManager.GetActiveScene().name;

        private static IEnumerator Run()
        {
            lines.Add($"Smoke test {DateTime.Now}");
            yield return 1.5f;
            Check(Object.FindAnyObjectByType<MainMenu>() != null, "MainMenu sahnasi ochildi");
            Check(AudioManager.Instance != null, "AudioManager mavjud");
            SaveSystem.ResetProgress();

            string[] levels = { "Level_01", "Level_02", "Level_03", "Level_04", "Level_05", "Level_06" };
            for (int i = 0; i < levels.Length; i++)
            {
                string name = levels[i];
                if (i == 0) SceneLoader.Load(name);
                yield return (Func<bool>)(() => Scene == name && LevelManager.Instance != null && LevelManager.Instance.Player != null);
                Check(Scene == name, $"{name} yuklandi");
                yield return 1.5f;

                var lm = LevelManager.Instance;
                var player = lm != null ? lm.Player : null;
                if (player == null) { Fail($"{name}: o'yinchi topilmadi"); yield break; }
                Check(player.Controller.IsGrounded, $"{name}: o'yinchi yerda turibdi");
                Check(lm.TotalCoins > 0, $"{name}: tangalar soni {lm.TotalCoins}");

                // Pauza
                var pause = Object.FindAnyObjectByType<PauseMenu>();
                if (pause != null)
                {
                    pause.Pause();
                    Check(Mathf.Approximately(Time.timeScale, 0f) && pause.IsPaused, $"{name}: pauza");
                    pause.Resume();
                    Check(Mathf.Approximately(Time.timeScale, 1f), $"{name}: pauzadan chiqish");
                }
                else Fail($"{name}: PauseMenu yo'q");

                // O'lim va respawn
                int lives = lm.Lives;
                player.Health.Kill();
                yield return 2f;
                Check(!player.Health.IsDead && lm.Lives == lives - 1, $"{name}: o'lim va respawn (hayot {lm.Lives})");

                // Tanga yig'ish
                var coin = Object.FindAnyObjectByType<Coin>();
                if (coin != null)
                {
                    int before = lm.Coins;
                    Teleport(player, coin.transform.position);
                    yield return 0.3f;
                    Check(lm.Coins > before, $"{name}: tanga yig'ildi");
                }

                // Chiqish
                var exit = Object.FindAnyObjectByType<LevelExit>();
                Teleport(player, exit.transform.position);
                yield return (Func<bool>)(() => lm == null || lm.IsFinished);
                Check(lm != null && lm.IsFinished, $"{name}: level tugadi");
                string next = i + 1 < levels.Length ? levels[i + 1] : SceneLoader.MainMenuScene;
                yield return (Func<bool>)(() => Scene == next);
                Check(Scene == next, $"{name} → {next}");
                Check(SaveSystem.IsLevelCompleted(name) && SaveSystem.GetRecord(name) != null, $"{name}: natija saqlandi");
            }

            yield return 1f;
            Check(Object.FindAnyObjectByType<MainMenu>() != null, "Oxirida MainMenu'ga qaytildi");

            // Game Over
            SceneLoader.Load("Level_01");
            yield return (Func<bool>)(() => Scene == "Level_01" && LevelManager.Instance != null);
            yield return 1f;
            var l1 = LevelManager.Instance;
            for (int k = 0; k < 3; k++)
            {
                l1.Player.Health.Kill();
                yield return 1.6f;
            }
            Check(l1.IsGameOver, "Game Over holati");
            var goPanel = GameObject.Find("GameOverPanel");
            Check(goPanel != null && goPanel.activeInHierarchy, "Game Over ekrani ko'rindi");
        }

        private static void Teleport(Player player, Vector3 pos)
        {
            var rb = player.GetComponent<Rigidbody2D>();
            rb.position = pos;
            player.transform.position = pos;
            rb.SetVelocity(Vector2.zero);
        }
    }
}
