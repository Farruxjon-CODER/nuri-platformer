using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Platformer.Characters;
using Platformer.Enemies;
using Platformer.Level;
using Platformer.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Platformer.Core
{
    /// <summary>
    /// Tayyor build ichidagi avtomatik test. Faqat "-smoketest" buyrug'i bilan ishga tushadi:
    ///   Nuri.exe -smoketest -smokedir "C:\papka"
    /// Menyu → 3 level (pauza, o'lim, tanga, prujina, qulaydigan platforma, dushman, yurak, chiqish) → Game Over.
    /// Natija va skrinshotlar -smokedir papkasiga yoziladi, keyin o'yin yopiladi.
    /// </summary>
    public class SmokeTestRunner : MonoBehaviour
    {
        private readonly List<string> lines = new();
        private int failures;
        private int consoleErrors;
        private string dir;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            var args = Environment.GetCommandLineArgs();
            if (!args.Contains("-smoketest")) return;
            var go = new GameObject("[SmokeTest]");
            DontDestroyOnLoad(go);
            var runner = go.AddComponent<SmokeTestRunner>();
            int i = Array.IndexOf(args, "-smokedir");
            runner.dir = i >= 0 && i + 1 < args.Length ? args[i + 1] : Application.persistentDataPath;
        }

        private void OnEnable() => Application.logMessageReceived += OnLog;
        private void OnDisable() => Application.logMessageReceived -= OnLog;
        private void OnApplicationQuit() { lines.Add($"  (o'yin yopildi, sahna: {Scene})"); Flush(); }
        private string lastScene;
        private void Update()
        {
            if (Scene != lastScene) { lines.Add($"  [sahna: {Scene}]"); lastScene = Scene; }
        }

        private void OnLog(string msg, string stack, LogType type)
        {
            if (type is LogType.Error or LogType.Exception or LogType.Assert)
            {
                consoleErrors++;
                lines.Add($"  !! {type}: {msg}\n{stack}");
                Flush();
            }
        }

        private void Flush()
        {
            try { File.WriteAllLines(Path.Combine(dir, "smoke_test.log"), lines); } catch { }
        }
        private void Log(string s) { lines.Add("  " + s); Flush(); }
        private void Check(bool ok, string what)
        {
            if (!ok) failures++;
            lines.Add((ok ? "  ok: " : "  FAIL: ") + what);
            Flush();
        }

        private Vector2 safePos;
        /// <summary>O'yinchini level boshidagi xavfsiz joyga qaytaradi (o'lgan bo'lsa respawnni kutadi).</summary>
        private IEnumerator Safe(Player p)
        {
            if (p.Health.IsDead) yield return new WaitForSeconds(1.6f);
            Teleport(p, safePos);
            yield return new WaitForSeconds(0.4f);
        }

        private static string Scene => SceneManager.GetActiveScene().name;

        private static IEnumerator WaitFor(Func<bool> cond, float timeout = 12f)
        {
            float end = Time.realtimeSinceStartup + timeout;
            while (!cond() && Time.realtimeSinceStartup < end) yield return null;
        }

        private IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
            yield return null;
            yield return null;
        }

        private static void Teleport(Player p, Vector2 pos)
        {
            var rb = p.GetComponent<Rigidbody2D>();
            rb.position = pos;
            p.transform.position = pos;
            rb.SetVelocity(Vector2.zero);
        }

        /// <summary>Level 4–6 dagi yangi dushman va to'siqlarni tekshiradi (bo'lmasa — o'tkazib yuboradi).</summary>
        private IEnumerator NewMechanics(string name, Player player, LevelManager lm)
        {
            var rb = player.GetComponent<Rigidbody2D>();
            IEnumerator Ready()
            {
                if (player.Health.IsDead) yield return new WaitForSeconds(1.6f);
                yield return new WaitForSeconds(1.3f); // daxlsizlik tugashi
                player.Health.ResetHealth();
            }

            // Tipratikan: ustidan sakrasa — o'yinchi zarar oladi, tipratikan tirik qoladi
            var hog = Object.FindObjectsByType<PatrolEnemy>().FirstOrDefault(pe => !pe.CanBeStomped);
            if (hog != null)
            {
                yield return Ready();
                int hp = player.Health.Current;
                Teleport(player, (Vector2)hog.transform.position + Vector2.up * 1.0f);
                rb.SetVelocity(new Vector2(0f, -4f));
                yield return new WaitForSeconds(0.5f);
                Check(hog != null && hog.GetComponent<Collider2D>().enabled && player.Health.Current < hp,
                    $"{name}: tipratikan ezilmaydi va zarar beradi (jon {hp} → {player.Health.Current})");
                // Tekshirildi — keyingi qadamlarda boshlang'ich nuqtada kutayotgan o'yinchiga xalaqit bermasin
                foreach (var h in Object.FindObjectsByType<PatrolEnemy>().Where(pe => !pe.CanBeStomped)) h.gameObject.SetActive(false);
                yield return Safe(player);
            }

            // Qurbaqa: ustidan sakrab yengiladi
            var frog = Object.FindAnyObjectByType<JumpingEnemy>();
            if (frog != null)
            {
                bool down = false;
                for (int attempt = 1; attempt <= 4 && !down; attempt++)
                {
                    yield return Ready();
                    if (frog == null) { down = true; break; }
                    Teleport(player, (Vector2)frog.transform.position + Vector2.up * 1.1f);
                    rb.SetVelocity(new Vector2(0f, -5f));
                    yield return new WaitForSeconds(0.5f);
                    down = frog == null || !frog.GetComponent<Collider2D>().enabled;
                    Log($"{name}: qurbaqa urinishi {attempt}: {(down ? "yengildi" : "yo'q")}");
                }
                Check(down, $"{name}: qurbaqa ustidan sakrab yengildi");
                foreach (var f in Object.FindObjectsByType<JumpingEnemy>()) f.gameObject.SetActive(false);
                yield return Safe(player);
            }

            // O'q otuvchi gul: o'yinchi yaqin bo'lsa o'q otadi, ustidan sakrab yengiladi
            var plant = Object.FindObjectsByType<ShooterEnemy>().OrderBy(s => s.transform.position.x).FirstOrDefault();
            if (plant != null)
            {
                yield return Ready();
                Vector2 pp = plant.transform.position;
                Teleport(player, pp + new Vector2(-4f, 0.2f));
                float end = Time.time + 3.5f;
                while (Time.time < end && Object.FindObjectsByType<Projectile>().Length == 0) yield return null;
                bool shot = Object.FindObjectsByType<Projectile>().Length > 0;
                yield return Shot($"{name}_shooter");
                Teleport(player, safePos); // o'q itarib, jarlikka tushirib yubormasin
                foreach (var pr in Object.FindObjectsByType<Projectile>()) Object.Destroy(pr.gameObject);
                Check(shot, $"{name}: gul o'q otdi");

                bool down = false;
                for (int attempt = 1; attempt <= 3 && !down; attempt++)
                {
                    yield return Ready();
                    if (plant == null) { down = true; break; }
                    Teleport(player, (Vector2)plant.transform.position + Vector2.up * 1.1f);
                    rb.SetVelocity(new Vector2(0f, -5f));
                    yield return new WaitForSeconds(0.5f);
                    down = plant == null || !plant.GetComponent<Collider2D>().enabled;
                    Log($"{name}: gul urinishi {attempt}: {(down ? "yengildi" : "yo'q")}");
                }
                Check(down, $"{name}: gul ustidan sakrab yengildi");
                foreach (var se in Object.FindObjectsByType<ShooterEnemy>()) se.gameObject.SetActive(false);
                foreach (var pr in Object.FindObjectsByType<Projectile>()) Object.Destroy(pr.gameObject);
                yield return Safe(player);
            }

            // Arra: tegsa zarar beradi va harakatlanadi
            var saw = Object.FindAnyObjectByType<SawBlade>();
            if (saw != null)
            {
                Vector2 p0 = saw.transform.position;
                yield return Ready();
                Check(Vector2.Distance(p0, saw.transform.position) > 0.1f, $"{name}: arra harakatlanmoqda");
                int hp = player.Health.Current;
                Teleport(player, saw.transform.position);
                yield return new WaitForSeconds(0.25f);
                Check(player.Health.Current < hp, $"{name}: arra zarar berdi (jon {hp} → {player.Health.Current})");
                yield return Safe(player);
            }

            // Muz sumalak: tagidan o'tganda tushadi
            var icicle = Object.FindAnyObjectByType<FallingHazard>();
            if (icicle != null)
            {
                yield return Ready();
                Vector2 home = icicle.transform.position;
                Teleport(player, home + Vector2.down * 4.5f);
                yield return new WaitForSeconds(0.15f);
                Teleport(player, safePos); // faqat ishga tushirib, darhol qochamiz
                yield return new WaitForSeconds(0.5f);
                bool fell = icicle.transform.position.y < home.y - 0.3f || !icicle.GetComponent<SpriteRenderer>().enabled;
                Check(fell, $"{name}: muz sumalak tushdi (y {home.y:0.0} → {icicle.transform.position.y:0.0})");
                yield return new WaitForSeconds(3.5f);
                Check(Vector2.Distance(icicle.transform.position, home) < 0.05f && icicle.GetComponent<SpriteRenderer>().enabled,
                    $"{name}: muz sumalak qayta paydo bo'ldi");
            }

            // Yonib-o'chuvchi platforma: bor va yo'q holatlari almashadi
            var timed = Object.FindAnyObjectByType<TimedPlatform>();
            if (timed != null)
            {
                bool seenOn = false, seenOff = false;
                float end = Time.time + 4f;
                while (Time.time < end) { if (timed.IsSolid) seenOn = true; else seenOff = true; yield return null; }
                Check(seenOn && seenOff, $"{name}: yonib-o'chuvchi platforma ishlaydi");
            }

            // Lava: tushsa darhol o'ladi
            var lava = Object.FindObjectsByType<Hazard>().FirstOrDefault(h => h.name.StartsWith("Lava"));
            if (lava != null)
            {
                yield return Ready();
                Teleport(player, (Vector2)lava.transform.position + Vector2.down * 0.6f);
                yield return new WaitForSeconds(0.3f);
                bool died = player.Health.IsDead;
                Check(died, $"{name}: lava o'ldiradi");
                yield return new WaitForSeconds(1.8f);
                if (died) lm.AddLife(); // test uchun yo'qotilgan hayotni qaytaramiz
                yield return Safe(player);
            }
        }

        private IEnumerator Start()
        {
            Directory.CreateDirectory(dir);
            lines.Add($"Build smoke test {DateTime.Now}  ({Screen.width}x{Screen.height})");
            SaveSystem.ResetProgress();

            yield return WaitFor(() => Object.FindAnyObjectByType<MainMenu>() != null, 5f);
            yield return new WaitForSeconds(1f);
            Check(Object.FindAnyObjectByType<MainMenu>() != null, "MainMenu ochildi");
            Check(AudioManager.Instance != null, "AudioManager mavjud");
            yield return Shot("01_menu");

            string[] levels = { "Level_01", "Level_02", "Level_03", "Level_04", "Level_05", "Level_06" };
            for (int i = 0; i < levels.Length; i++)
            {
                string name = levels[i];
                if (i == 0) SceneLoader.Load(name);
                yield return WaitFor(() => Scene == name && LevelManager.Instance != null);
                Check(Scene == name, $"{name} yuklandi");
                {
                    var pl = LevelManager.Instance.Player;
                    var prb = pl.GetComponent<Rigidbody2D>();
                    var groundTm = GameObject.Find("Ground");
                    if (groundTm != null)
                    {
                        var cc = groundTm.GetComponent<CompositeCollider2D>();
                        var tc = groundTm.GetComponent<UnityEngine.Tilemaps.TilemapCollider2D>();
                        Log($"Ground: layer={LayerMask.LayerToName(groundTm.layer)}, composite paths={(cc != null ? cc.pathCount : -1)}, shapes={(tc != null ? tc.shapeCount : -1)}, bounds={(tc != null ? tc.bounds.ToString() : "-")}");
                    }
                    Log($"Player layer={LayerMask.LayerToName(pl.gameObject.layer)}, collides with Ground={!Physics2D.GetIgnoreLayerCollision(pl.gameObject.layer, LayerMask.NameToLayer("Ground"))}");
                    yield return new WaitForSeconds(1.5f);
                }

                var lm = LevelManager.Instance;
                var player = lm.Player;
                safePos = player.transform.position;
                {
                    var pl = player; var lmRef = lm; string lvl = name;
                    pl.Health.Died += () => Log($"   † {lvl}: o'lim pos=({pl.transform.position.x:0.0}, {pl.transform.position.y:0.0}), hayotlar={lmRef.Lives}, t={Time.timeSinceLevelLoad:0.0}");
                    pl.Health.Damaged += (amt, from) => Log($"   - {lvl}: zarar {amt} manba=({from.x:0.0}, {from.y:0.0}) pos=({pl.transform.position.x:0.0}, {pl.transform.position.y:0.0}) jon={pl.Health.Current}");
                }
                Check(player.Controller.IsGrounded, $"{name}: o'yinchi yerda turibdi (y={player.transform.position.y:0.00})");
                Check(lm.TotalCoins > 0, $"{name}: tangalar soni {lm.TotalCoins}");
                yield return Shot($"{i + 2:00}_{name}_start");

                // Pauza
                var pause = Object.FindAnyObjectByType<PauseMenu>();
                pause.Pause();
                yield return new WaitForSecondsRealtime(0.2f);
                Check(Time.timeScale == 0f && pause.IsPaused, $"{name}: pauza");
                if (i == 0) yield return Shot("05_pause");
                pause.Resume();
                Check(Time.timeScale == 1f, $"{name}: pauzadan chiqish");

                // Ekran tugmalari (Android)
                var touch = TouchControls.Instance;
                Check(touch != null, $"{name}: ekran tugmalari mavjud");
                if (touch != null && i == 0)
                {
                    bool wasVisible = touch.Visible;
                    touch.SetVisible(true);
                    touch.SimulatedInput = true;
                    yield return new WaitForSeconds(0.3f);
                    float x0 = player.transform.position.x;
                    touch.Get(TouchButton.Kind.Right).Press(900);
                    yield return new WaitForSeconds(0.6f);
                    touch.Get(TouchButton.Kind.Right).Release(900);
                    Check(player.transform.position.x > x0 + 1f, $"{name}: [→] tugmasi o'ngga yurgizdi ({x0:0.0} → {player.transform.position.x:0.0})");
                    touch.Get(TouchButton.Kind.Left).Press(901);
                    yield return new WaitForSeconds(0.3f);
                    float xl = player.transform.position.x;
                    yield return new WaitForSeconds(0.3f);
                    touch.Get(TouchButton.Kind.Left).Release(901);
                    Check(player.transform.position.x < xl, $"{name}: [←] tugmasi chapga yurgizdi");
                    yield return new WaitForSeconds(0.3f);
                    float y0 = player.transform.position.y, maxY = y0;
                    touch.Get(TouchButton.Kind.Jump).Press(902);
                    for (float t = 0; t < 0.5f; t += Time.deltaTime) { maxY = Mathf.Max(maxY, player.transform.position.y); yield return null; }
                    yield return Shot("07_touch_controls");
                    touch.Get(TouchButton.Kind.Jump).Release(902);
                    Check(maxY > y0 + 1.5f, $"{name}: [SAKRASH] tugmasi sakratdi (+{maxY - y0:0.0})");
                    yield return new WaitForSeconds(1f);
                    bool dashed = false;
                    touch.Get(TouchButton.Kind.Dash).Press(903);
                    for (float t = 0; t < 0.3f; t += Time.deltaTime) { dashed |= player.Controller.IsDashing; yield return null; }
                    touch.Get(TouchButton.Kind.Dash).Release(903);
                    Check(dashed, $"{name}: [DASH] tugmasi ishladi");
                    yield return new WaitForSeconds(0.5f);
                    touch.Get(TouchButton.Kind.Pause).Press(904);
                    touch.Get(TouchButton.Kind.Pause).Release(904);
                    yield return new WaitForSecondsRealtime(0.2f);
                    Check(pause.IsPaused, $"{name}: [PAUZA] tugmasi pauza qildi");
                    pause.Resume();
                    touch.SimulatedInput = false;
                    touch.SetVisible(wasVisible);
                    yield return Safe(player);
                }

                // O'lim va respawn
                int lives = lm.Lives;
                player.Health.Kill();
                yield return new WaitForSeconds(1.8f);
                Check(!player.Health.IsDead && lm.Lives == lives - 1, $"{name}: o'lim va respawn (hayot {lm.Lives})");

                // Tanga
                var coin = Object.FindAnyObjectByType<Coin>();
                int before = lm.Coins;
                Teleport(player, coin.transform.position);
                yield return new WaitForSeconds(0.3f);
                Check(lm.Coins > before, $"{name}: tanga yig'ildi");
                yield return Safe(player);

                // Dushmanni ezish
                var enemy = Object.FindObjectsByType<PatrolEnemy>().FirstOrDefault(pe => pe.CanBeStomped);
                if (enemy != null)
                {
                    bool squashed = false;
                    for (int attempt = 1; attempt <= 3 && !squashed; attempt++)
                    {
                        if (player.Health.IsDead) yield return new WaitForSeconds(1.6f);
                        yield return new WaitForSeconds(1.2f); // daxlsizlik tugashi
                        if (enemy == null) break;
                        Vector2 e = enemy.transform.position;
                        Teleport(player, e + Vector2.up * 1.0f);
                        player.GetComponent<Rigidbody2D>().SetVelocity(new Vector2(0f, -4f));
                        yield return new WaitForSeconds(0.8f);
                        squashed = enemy == null || !enemy.GetComponent<Collider2D>().enabled;
                        if (enemy == null) { Log($"{name}: dushman yo'q qilindi"); break; }
                        Log($"{name}: ezish urinishi {attempt}: dushman x={e.x:0.00} → {enemy.transform.position.x:0.00}, o'yinchi x={player.transform.position.x:0.00}, jon={player.Health.Current}, natija={(squashed ? "ezildi" : "yo'q")}");
                    }
                    Check(squashed, $"{name}: dushman ezildi");
                    yield return Safe(player);
                }

                // Yurak
                var heart = Object.FindAnyObjectByType<HeartPickup>();
                if (heart != null)
                {
                    yield return new WaitForSeconds(1.2f); // daxlsizlik tugashi
                    if (player.Health.IsDead) yield return new WaitForSeconds(1.6f);
                    player.Health.ResetHealth(); // oldingi qadamlardagi tasodifiy zararlarni tozalaymiz
                    player.Health.TakeDamage(1, (Vector2)player.transform.position + Vector2.left);
                    int hp = player.Health.Current;
                    yield return new WaitForSeconds(0.5f);
                    Teleport(player, heart.transform.position);
                    yield return new WaitForSeconds(0.4f);
                    // Yurak olinganini tekshiramiz (keyin tasodifan dushman urishi mumkin — bu test xatosi emas)
                    Check(heart == null || player.Health.Current > hp, $"{name}: yurak olindi ({hp} → {player.Health.Current})");
                    yield return Safe(player);
                }

                // Prujina va qulaydigan platforma: dushmanlar tasodifan xalaqit bermasligi uchun vaqtincha o'chiramiz
                var hiddenEnemies = new List<GameObject>();
                foreach (var f in Object.FindObjectsByType<FlyingEnemy>()) { hiddenEnemies.Add(f.gameObject); f.gameObject.SetActive(false); }
                foreach (var pe in Object.FindObjectsByType<PatrolEnemy>()) { hiddenEnemies.Add(pe.gameObject); pe.gameObject.SetActive(false); }
                foreach (var je in Object.FindObjectsByType<JumpingEnemy>()) { hiddenEnemies.Add(je.gameObject); je.gameObject.SetActive(false); }
                foreach (var se in Object.FindObjectsByType<ShooterEnemy>()) { hiddenEnemies.Add(se.gameObject); se.gameObject.SetActive(false); }
                foreach (var pr in Object.FindObjectsByType<Projectile>()) Object.Destroy(pr.gameObject);
                if (player.Health.IsDead) yield return new WaitForSeconds(1.6f);
                player.Health.ResetHealth();

                // Prujina
                var spring = Object.FindAnyObjectByType<Spring>();
                if (spring != null)
                {
                    Teleport(player, (Vector2)spring.transform.position + Vector2.up * 0.3f);
                    float maxY = player.transform.position.y;
                    for (float t = 0; t < 1.2f; t += Time.deltaTime)
                    {
                        maxY = Mathf.Max(maxY, player.transform.position.y);
                        yield return null;
                    }
                    Check(maxY - spring.transform.position.y > 6f, $"{name}: prujina otdi (balandlik {maxY - spring.transform.position.y:0.0})");
                    if (i == 2) yield return Shot("09_spring");
                    yield return Safe(player);
                }

                // Qulaydigan platforma
                var crumble = Object.FindObjectsByType<CrumblingPlatform>().FirstOrDefault(c => c.GetComponent<Collider2D>().enabled);
                if (crumble != null)
                {
                    var col = crumble.GetComponent<Collider2D>();
                    Teleport(player, (Vector2)crumble.transform.position + Vector2.up * 0.9f);
                    yield return new WaitForSeconds(0.3f);
                    Check(player.Controller.IsGrounded, $"{name}: qulaydigan platformada turibdi");
                    float until = Time.time + 1.5f;
                    while (col.enabled && Time.time < until) yield return null;
                    bool fell = !col.enabled;
                    Teleport(player, safePos); // jarlikka tushib ketmasin
                    Check(fell, $"{name}: platforma qulab tushdi");
                    yield return Safe(player);
                }

                foreach (var go in hiddenEnemies) if (go != null) go.SetActive(true);

                // Ko'rshapalak
                var bat = Object.FindAnyObjectByType<FlyingEnemy>();
                if (bat != null)
                {
                    bool batDown = false;
                    for (int attempt = 1; attempt <= 3 && !batDown; attempt++)
                    {
                        yield return new WaitForSeconds(1.2f);
                        if (player.Health.IsDead) yield return new WaitForSeconds(1.6f);
                        if (bat == null) { batDown = true; break; }
                        Teleport(player, (Vector2)bat.transform.position + Vector2.up * 0.8f);
                        player.GetComponent<Rigidbody2D>().SetVelocity(new Vector2(0f, -4f));
                        yield return new WaitForSeconds(0.5f);
                        batDown = bat == null || !bat.GetComponent<Collider2D>().enabled;
                        Log($"{name}: ko'rshapalak urinishi {attempt}: {(batDown ? "ezildi" : "yo'q")}, jon={player.Health.Current}");
                    }
                    Check(batDown, $"{name}: ko'rshapalak ezildi");
                    yield return Safe(player);
                }

                // Yangi dushmanlar va to'siqlar
                yield return NewMechanics(name, player, lm);

                // Checkpoint atrofidan skrinshot
                var cp = Object.FindAnyObjectByType<Checkpoint>();
                if (cp != null)
                {
                    yield return new WaitForSeconds(1.5f);
                    if (player.Health.IsDead) yield return new WaitForSeconds(1.5f);
                    Teleport(player, cp.transform.position);
                    yield return new WaitForSeconds(1.2f);
                    yield return Shot($"{i + 2:00}_{name}_checkpoint");
                }
                Log($"{name}: hayotlar {lm.Lives}, jon {player.Health.Current}");

                // Chiqish
                if (player.Health.IsDead) yield return new WaitForSeconds(1.5f);
                if (lm.IsGameOver) { Check(false, $"{name}: test davomida hayotlar tugadi"); Finish(); yield break; }
                var exit = Object.FindAnyObjectByType<LevelExit>();
                Teleport(player, exit.transform.position);
                yield return WaitFor(() => lm == null || lm.IsFinished, 3f);
                Check(lm != null && lm.IsFinished, $"{name}: level tugadi");
                yield return new WaitForSecondsRealtime(0.6f);
                if (i == 0) yield return Shot("06_level_complete");
                string next = i + 1 < levels.Length ? levels[i + 1] : SceneLoader.MainMenuScene;
                yield return WaitFor(() => Scene == next);
                Check(Scene == next, $"{name} → {next}");
                var rec = SaveSystem.GetRecord(name);
                Check(SaveSystem.IsLevelCompleted(name) && rec != null, $"{name}: natija saqlandi ({(rec != null ? SaveSystem.FormatTime(rec.bestTime) : "-")})");
            }

            yield return new WaitForSeconds(1f);
            Check(Object.FindAnyObjectByType<MainMenu>() != null, "Oxirida MainMenu'ga qaytildi");
            yield return Shot("10_menu_after");

            // Game Over
            SceneLoader.Load("Level_01");
            yield return WaitFor(() => Scene == "Level_01" && LevelManager.Instance != null);
            yield return new WaitForSeconds(1f);
            var l1 = LevelManager.Instance;
            for (int k = 0; k < 3; k++)
            {
                l1.Player.Health.Kill();
                yield return new WaitForSeconds(1.5f);
            }
            Check(l1.IsGameOver, "Game Over holati");
            var goPanel = GameObject.Find("GameOverPanel");
            Check(goPanel != null && goPanel.activeInHierarchy, "Game Over ekrani ko'rindi");
            yield return Shot("11_game_over");

            Finish();
        }

        private void Finish()
        {
            SaveSystem.ResetProgress();
            bool ok = failures == 0 && consoleErrors == 0;
            lines.Add(ok ? "SMOKE TEST PASSED" : $"SMOKE TEST FAILED (xatolar: {failures}, konsol xatolari: {consoleErrors})");
            Flush();
            Application.Quit(ok ? 0 : 1);
        }
    }
}
