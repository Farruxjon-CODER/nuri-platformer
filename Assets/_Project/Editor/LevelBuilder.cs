using System.Collections.Generic;
using Platformer.CameraSystem;
using Platformer.Characters;
using Platformer.Core;
using Platformer.Enemies;
using Platformer.Level;
using Platformer.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using static Platformer.EditorTools.EditorUtil;

namespace Platformer.EditorTools
{
    /// <summary>
    /// Level sahnasini to'liq quradi: yer (tile), fon (parallaks), tangalar, tikanlar, dushmanlar,
    /// prujinalar, qulaydigan platformalar, yuraklar, checkpoint, chiqish, Player, kamera, HUD, pauza, Game Over.
    /// </summary>
    public static class LevelBuilder
    {
        private const string NoFrictionPath = "Assets/_Project/Physics/NoFriction.physicsMaterial2D";
        private static readonly string[] GeneratedRoots = { "Player", "Level", "LevelManager", "HUD", "EventSystem", "Background" };
        public static readonly string[] LevelTitles = { "YASHIL VODIY", "SHOM QOYALARI", "TUNGI SAYR", "QOR CHO'QQILARI", "OLOVLI G'OR", "OSMON QAL'ASI" };
        public static int LevelCount => LevelTitles.Length;

        private class Layout
        {
            public readonly List<RectInt> Ground = new();
            public readonly List<Vector2> Coins = new();
            public readonly List<Vector2> Spikes = new();
            public readonly List<Vector2> Enemies = new();
            public readonly List<(Vector2 a, Vector2 b)> Bats = new();
            public readonly List<Vector2> Springs = new();
            public readonly List<Vector2> Crumbles = new();
            public readonly List<Vector2> Hearts = new();
            public readonly List<(Vector2 a, Vector2 b)> Movers = new();
            public readonly List<Vector2> Hedgehogs = new();
            public readonly List<Vector2> Frogs = new();
            public readonly List<Vector2> Shooters = new();
            public readonly List<(Vector2 a, Vector2 b)> Saws = new();
            public readonly List<Vector2> Icicles = new();          // shiftning pastki yuzasi (osilish nuqtasi)
            public readonly List<(Vector2 pos, float offset)> Timed = new();
            public readonly List<(int x0, int x1, float top)> Lava = new(); // hujayralar x0..x1, lava yuzasi y
            public Vector2 Spawn, Exit, BoundsMin, BoundsMax;
            public Vector2? Checkpoint;
            public int Theme; // 0 kun, 1 shom, 2 tun, 3 qor, 4 olovli g'or, 5 osmon qal'asi
            public bool Dark => Theme == 2 || Theme == 4;

            /// <summary>Hujayralar (x0..x1, y0..y1) — ikkala chegara ham kiradi.</summary>
            public void Fill(int x0, int x1, int y0, int y1) => Ground.Add(new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1));
        }

        [MenuItem("Tools/Platformer/2. Joriy levelni qayta qurish")]
        public static void RebuildCurrentMenu()
        {
            string scene = EditorSceneManager.GetActiveScene().name;
            int index = int.TryParse(scene.Replace("Level_", ""), out int n) ? Mathf.Clamp(n, 1, LevelCount) : 1;
            if (!EditorUtility.DisplayDialog("Platformer", $"'{scene}' sahnasi Level {index} maketi bo'yicha qaytadan quriladi. Davom etilsinmi?", "Ha", "Yo'q"))
                return;
            var art = GameArt.Build();
            if (Build(index, art)) EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        }

        /// <summary>Faol sahnada levelni quradi. Avvalgi yaratilgan obyektlar o'chiriladi.</summary>
        public static bool Build(int levelIndex, GameArt art)
        {
            int groundLayer = LayerMask.NameToLayer("Ground");
            int playerLayer = LayerMask.NameToLayer("Player");
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            Tilemap ground = FindGroundTilemap(groundLayer);
            var noFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(NoFrictionPath);

            if (groundLayer < 0 || playerLayer < 0 || enemyLayer < 0 || ground == null || noFriction == null)
            {
                Debug.LogError("Platformer: avval 'Tools → Platformer → 1. Loyihani tayyorlash' ni ishga tushiring.");
                return false;
            }

            foreach (var n in GeneratedRoots)
            {
                var go = GameObject.Find(n);
                while (go != null)
                {
                    Object.DestroyImmediate(go);
                    go = GameObject.Find(n);
                }
            }

            var layout = levelIndex switch { 2 => Level2(), 3 => Level3(), 4 => Level4(), 5 => Level5(), 6 => Level6(), _ => Level1() };
            bool night = layout.Dark;

            // ---------- Yer ----------
            var cells = new HashSet<Vector2Int>();
            foreach (var r in layout.Ground)
                for (int x = r.xMin; x < r.xMax; x++)
                    for (int y = r.yMin; y < r.yMax; y++)
                        cells.Add(new Vector2Int(x, y));
            // Sahna almashganda xotiradagi Tile obyektlari bo'shatilishi mumkin — fayldan qayta yuklaymiz
            var (topName, fillName) = layout.Theme switch
            {
                2 => ("StoneTop", "Stone"),
                3 => ("SnowTop", "Ice"),
                4 => ("BasaltTop", "Basalt"),
                5 => ("BrickTop", "Brick"),
                _ => ("GrassTop", "Dirt"),
            };
            Tile top = AssetDatabase.LoadAssetAtPath<Tile>($"{GameArt.TilesFolder}/{topName}.asset");
            Tile fill = AssetDatabase.LoadAssetAtPath<Tile>($"{GameArt.TilesFolder}/{fillName}.asset");
            ground.ClearAllTiles();
            foreach (var c in cells)
                ground.SetTile(new Vector3Int(c.x, c.y, 0), cells.Contains(c + Vector2Int.up) ? fill : top);
            ground.CompressBounds();
            Debug.Log($"LevelBuilder: '{ground.gameObject.scene.name}/{ground.name}' — {cells.Count} hujayra, {ground.GetUsedTilesCount()} xil tile, top={(top != null ? top.name : "NULL")}, fill={(fill != null ? fill.name : "NULL")}, bounds={ground.cellBounds}");
            // Kolliziya: TilemapCollider2D bu tile'lar uchun shakl yaratmadi (build'da shapes=0),
            // shuning uchun har bir to'rtburchak uchun aniq BoxCollider2D qo'yamiz va Composite bilan birlashtiramiz.
            if (ground.TryGetComponent(out TilemapCollider2D tileCollider)) tileCollider.enabled = false;
            foreach (var old in ground.GetComponents<BoxCollider2D>()) Object.DestroyImmediate(old);
            foreach (var r in layout.Ground)
            {
                Vector3 wMin = ground.CellToWorld(new Vector3Int(r.xMin, r.yMin, 0));
                Vector3 wMax = ground.CellToWorld(new Vector3Int(r.xMax, r.yMax, 0));
                Vector3 lMin = ground.transform.InverseTransformPoint(wMin);
                Vector3 lMax = ground.transform.InverseTransformPoint(wMax);
                var box = ground.gameObject.AddComponent<BoxCollider2D>();
                box.offset = (lMin + lMax) / 2f;
                box.size = new Vector2(lMax.x - lMin.x, lMax.y - lMin.y);
                box.compositeOperation = Collider2D.CompositeOperation.Merge;
            }
            if (ground.TryGetComponent(out CompositeCollider2D composite))
            {
                composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
                composite.generationType = CompositeCollider2D.GenerationType.Synchronous;
                composite.GenerateGeometry();
                Debug.Log($"LevelBuilder: yer kollayderi — {layout.Ground.Count} quti, composite yo'llar={composite.pathCount}, shakllar={composite.shapeCount}");
            }
            EditorUtility.SetDirty(ground);

            // ---------- Kamera ----------
            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                camGo.tag = "MainCamera";
                cam = camGo.GetComponent<Camera>();
            }
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(20, 24, 40, 255);
            var camStart = new Vector3(Mathf.Max(layout.Spawn.x, layout.BoundsMin.x + 10.7f), Mathf.Max(layout.Spawn.y + 1f, layout.BoundsMin.y + 6f), -10f);
            cam.transform.position = camStart;

            BuildBackground(art, layout, camStart);
            SetupLighting(layout.Theme);

            // ---------- Level obyektlari ----------
            var level = NewRoot("Level");
            var coins = NewChild("Coins", level.transform);
            var hazards = NewChild("Hazards", level.transform);
            var enemies = NewChild("Enemies", level.transform);
            var props = NewChild("Props", level.transform);

            foreach (var p in layout.Coins)
            {
                var c = NewSprite("Coin", art.CoinSpin[0], p, coins.transform, 3);
                var cc = c.AddComponent<CircleCollider2D>();
                cc.radius = 0.32f;
                cc.isTrigger = true;
                c.AddComponent<Coin>();
                SetArray(c.AddComponent<SpriteFlipbook>(), "frames", art.CoinSpin);
            }

            foreach (var p in layout.Spikes)
            {
                var s = NewSprite("Spike", art.Spike, p, hazards.transform, 2);
                var box = s.AddComponent<BoxCollider2D>();
                box.size = new Vector2(0.8f, 0.3f);
                box.offset = new Vector2(0f, -0.05f);
                box.isTrigger = true;
                s.AddComponent<Hazard>();
            }

            var killZone = NewChild("KillZone", hazards.transform);
            float midX = (layout.BoundsMin.x + layout.BoundsMax.x) / 2f;
            killZone.transform.position = new Vector3(midX, layout.BoundsMin.y - 6f, 0f);
            killZone.AddComponent<BoxCollider2D>().size = new Vector2(layout.BoundsMax.x - layout.BoundsMin.x + 40f, 4f);
            killZone.AddComponent<KillZone>();

            foreach (var p in layout.Enemies)
            {
                var e = NewSprite("Shroom", art.EnemyWalk[0], p, enemies.transform, 5);
                e.layer = enemyLayer;
                var erb = e.AddComponent<Rigidbody2D>();
                erb.gravityScale = 3f;
                erb.mass = 5f;
                erb.freezeRotation = true;
                erb.interpolation = RigidbodyInterpolation2D.Interpolate;
                var box = e.AddComponent<BoxCollider2D>();
                box.size = new Vector2(0.8f, 0.7f);
                box.offset = new Vector2(0f, -0.15f);
                var patrol = e.AddComponent<PatrolEnemy>();
                SetInt(patrol, "groundLayer", 1 << groundLayer);
                SetFloat(patrol, "edgeCheckDistance", 0.8f);
                SetRef(patrol, "deadSprite", art.EnemyDead);
                var flip = e.AddComponent<SpriteFlipbook>();
                SetArray(flip, "frames", art.EnemyWalk);
                SetFloat(flip, "fps", 5f);
            }

            foreach (var (a, b) in layout.Bats)
            {
                var bat = NewSprite("Bat", art.BatFly[0], a, enemies.transform, 6);
                bat.layer = enemyLayer;
                var brb = bat.AddComponent<Rigidbody2D>();
                brb.bodyType = RigidbodyType2D.Kinematic;
                brb.interpolation = RigidbodyInterpolation2D.Interpolate;
                var cc = bat.AddComponent<CircleCollider2D>();
                cc.radius = 0.34f;
                cc.isTrigger = true;
                var fe = bat.AddComponent<FlyingEnemy>();
                SetVector2(fe, "pointA", a);
                SetVector2(fe, "pointB", b);
                var flip = bat.AddComponent<SpriteFlipbook>();
                SetArray(flip, "frames", art.BatFly);
                SetFloat(flip, "fps", 10f);
            }

            foreach (var p in layout.Springs)
            {
                var s = NewSprite("Spring", art.Spring, p, props.transform, 2);
                var box = s.AddComponent<BoxCollider2D>();
                box.size = new Vector2(0.8f, 0.4f);
                box.offset = new Vector2(0f, 0.05f);
                box.isTrigger = true;
                var spring = s.AddComponent<Spring>();
                SetRef(spring, "spriteRenderer", s.GetComponent<SpriteRenderer>());
                SetRef(spring, "idleSprite", art.Spring);
                SetRef(spring, "compressedSprite", art.SpringDown);
                SetFloat(spring, "bounceHeight", 8f);
                if (night) AddLight(s, new Color(1f, 0.6f, 0.5f), 2.5f, 0.8f);
            }

            foreach (var p in layout.Crumbles)
            {
                var c = NewSprite("CrumblingPlatform", art.Crumble, p, props.transform, 1);
                c.layer = groundLayer;
                c.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
                c.AddComponent<BoxCollider2D>();
                c.AddComponent<CrumblingPlatform>();
            }

            foreach (var p in layout.Hearts)
            {
                var h = NewSprite("Heart", art.Heart, p, props.transform, 3);
                var cc = h.AddComponent<CircleCollider2D>();
                cc.radius = 0.35f;
                cc.isTrigger = true;
                h.AddComponent<HeartPickup>();
                if (night) AddLight(h, new Color(1f, 0.4f, 0.5f), 2f, 0.7f);
            }

            int moverIndex = 0;
            foreach (var (a, b) in layout.Movers)
            {
                moverIndex++;
                var wpA = NewChild($"Waypoint {moverIndex}A", level.transform);
                wpA.transform.position = a;
                var wpB = NewChild($"Waypoint {moverIndex}B", level.transform);
                wpB.transform.position = b;
                var mp = NewSprite("MovingPlatform", art.Platform, a, level.transform, 1);
                mp.layer = groundLayer;
                mp.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
                mp.AddComponent<BoxCollider2D>();
                SetArray(mp.AddComponent<MovingPlatform>(), "waypoints", new Object[] { wpA.transform, wpB.transform });
            }

            BuildNewHazards(art, layout, level.transform, hazards.transform, enemies.transform, props.transform, groundLayer, enemyLayer);

            if (layout.Checkpoint.HasValue)
            {
                var cp = NewSprite("Checkpoint", art.FlagOff, layout.Checkpoint.Value, level.transform, 1);
                var cpBox = cp.AddComponent<BoxCollider2D>();
                cpBox.size = new Vector2(1f, 1.5f);
                cpBox.isTrigger = true;
                var checkpoint = cp.AddComponent<Checkpoint>();
                SetRef(checkpoint, "flagRenderer", cp.GetComponent<SpriteRenderer>());
                SetRef(checkpoint, "inactiveSprite", art.FlagOff);
                SetRef(checkpoint, "activeSprite", art.FlagOn);
                if (night) AddLight(cp, new Color(0.5f, 1f, 0.6f), 3f, 0.8f);
            }

            var exit = NewSprite("LevelExit", art.Door, layout.Exit, level.transform, 1);
            exit.AddComponent<BoxCollider2D>().isTrigger = true;
            exit.AddComponent<LevelExit>();
            if (night) AddLight(exit, new Color(1f, 0.85f, 0.5f), 4f, 1f);

            // ---------- Player ----------
            var playerGo = NewRoot("Player");
            playerGo.tag = "Player";
            playerGo.layer = playerLayer;
            playerGo.transform.position = layout.Spawn;
            var rb = playerGo.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.freezeRotation = true;
            var capsule = playerGo.AddComponent<CapsuleCollider2D>();
            capsule.size = new Vector2(0.7f, 0.98f);
            capsule.sharedMaterial = noFriction;
            playerGo.AddComponent<Health>();
            playerGo.AddComponent<PlayerInputReader>();
            var controller = playerGo.AddComponent<PlayerController>();
            var player = playerGo.AddComponent<Player>();

            var visual = NewChild("Visual", playerGo.transform);
            visual.transform.localPosition = new Vector3(0f, -0.49f, 0f);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = art.PlayerIdle[0];
            sr.sortingOrder = 10;

            var anim = playerGo.AddComponent<PlayerAnimator>();
            SetRef(anim, "spriteRenderer", sr);
            SetRef(anim, "controller", controller);
            SetArray(anim, "idle", art.PlayerIdle);
            SetArray(anim, "run", art.PlayerRun);
            SetRef(anim, "jump", art.PlayerJump);
            SetRef(anim, "fall", art.PlayerFall);
            SetRef(anim, "wallSlide", art.PlayerWall);
            SetRef(anim, "dash", art.PlayerDash);
            SetRef(anim, "hurt", art.PlayerHurt);
            SetRef(playerGo.AddComponent<PlayerFeedback>(), "spriteRenderer", sr);

            var groundCheck = NewChild("GroundCheck", playerGo.transform);
            groundCheck.transform.localPosition = new Vector3(0f, -0.5f, 0f);
            SetRef(controller, "groundCheck", groundCheck.transform);
            SetInt(controller, "groundLayer", 1 << groundLayer);
            SetRef(player, "spriteRenderer", sr);
            if (night) AddLight(playerGo, new Color(1f, 0.95f, 0.85f), 7f, 0.9f);

            // ---------- LevelManager ----------
            var lm = NewRoot("LevelManager").AddComponent<LevelManager>();
            SetRef(lm, "player", player);

            // ---------- Kamera kuzatuvi ----------
            var follow = cam.GetComponent<CameraFollow2D>();
            if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow2D>();
            SetRef(follow, "target", playerGo.transform);
            SetBool(follow, "useBounds", true);
            SetVector2(follow, "minBounds", layout.BoundsMin);
            SetVector2(follow, "maxBounds", layout.BoundsMax);

            // ---------- UI ----------
            NewEventSystem();
            BuildHud(art, levelIndex, night);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            return true;
        }

        // ================= Maketlar =================
        // Hujayra = 1 birlik. Asosiy pol yuzasi y = -2 (hujayralar -6..-3).
        // Markazlar: dushman = yuza + 0.5, tanga = yuza + 0.6, tikan = yuza + 0.25, bayroq = yuza + 0.75, eshik = yuza + 1.

        private static Layout Level1()
        {
            var l = new Layout
            {
                Theme = 0,
                Spawn = new Vector2(-10.5f, -1.5f),
                Checkpoint = new Vector2(25.5f, -1.25f),
                Exit = new Vector2(51f, -1f),
                BoundsMin = new Vector2(-15f, -6f),
                BoundsMax = new Vector2(54f, 16f),
            };
            l.Fill(-15, -15, -6, 8);   // chap devor
            l.Fill(-14, 14, -6, -3);   // 1-pol
            l.Fill(4, 7, 0, 0);        // A platforma
            l.Fill(9, 11, 2, 2);       // B platforma (tikanlar ustida)
            l.Fill(23, 52, -6, -3);    // 2-pol (15..22 — jarlik)
            l.Fill(36, 38, -2, -2);    // zinapoya
            l.Fill(39, 41, -1, -1);
            l.Fill(53, 53, -6, 8);     // o'ng devor

            l.Coins.AddRange(new[]
            {
                new Vector2(-6.5f, -1.4f), new Vector2(-5.5f, -1.4f), new Vector2(-4.5f, -1.4f),
                new Vector2(5f, 1.6f), new Vector2(6f, 1.6f), new Vector2(10f, 3.6f),
                new Vector2(19f, 0.5f), new Vector2(30f, -1.4f), new Vector2(31f, -1.4f),
                new Vector2(40f, 0.6f), new Vector2(44f, -1.4f), new Vector2(45f, -1.4f),
            });
            for (int x = 11; x <= 13; x++) l.Spikes.Add(new Vector2(x + 0.5f, -1.75f));
            l.Enemies.AddRange(new[] { new Vector2(-2.5f, -1.5f), new Vector2(29.5f, -1.5f), new Vector2(47.5f, -1.5f) });
            l.Movers.Add((new Vector2(16.5f, -2.25f), new Vector2(21.5f, -2.25f)));
            l.Hearts.Add(new Vector2(34f, -1.4f));
            return l;
        }

        /// <summary>Level 2 — devorlar orasidagi shaxta (wall jump), keng jarlik (double jump + dash).</summary>
        private static Layout Level2()
        {
            var l = new Layout
            {
                Theme = 1,
                Spawn = new Vector2(-10.5f, -1.5f),
                Checkpoint = new Vector2(13.5f, 9.75f),
                Exit = new Vector2(62f, -1f),
                BoundsMin = new Vector2(-15f, -6f),
                BoundsMax = new Vector2(66f, 20f),
            };
            l.Fill(-15, -15, -6, 16);  // chap devor
            l.Fill(-14, 9, -6, -3);    // boshlang'ich pol
            l.Fill(6, 6, 0, 8);        // shaxtaning chap devori (osilgan)
            l.Fill(10, 11, -6, 8);     // shaxtaning o'ng devori (tepasi y = 9)
            l.Fill(12, 18, 8, 8);      // baland platforma (checkpoint)
            l.Fill(29, 38, 8, 8);      // jarlikdan keyingi platforma (19..28 — jarlik)
            l.Fill(39, 64, -6, -3);    // pastki pol
            l.Fill(50, 51, -2, -1);    // to'siq
            l.Fill(65, 65, -6, 16);    // o'ng devor

            l.Coins.AddRange(new[]
            {
                new Vector2(-6f, -1.4f), new Vector2(-4f, -1.4f),
                new Vector2(8.5f, 1f), new Vector2(8.5f, 3f), new Vector2(8.5f, 5f), new Vector2(8.5f, 7f),
                new Vector2(21f, 11f), new Vector2(24f, 11.6f), new Vector2(27f, 11f),
                new Vector2(33f, 9.6f), new Vector2(34f, 9.6f),
                new Vector2(47.5f, -1.4f), new Vector2(50.5f, 0.6f), new Vector2(58f, -1.4f),
            });
            foreach (int x in new[] { 44, 45, 56, 57 }) l.Spikes.Add(new Vector2(x + 0.5f, -1.75f));
            l.Enemies.AddRange(new[] { new Vector2(16.5f, 9.5f), new Vector2(42.5f, -1.5f), new Vector2(54.5f, -1.5f) });
            l.Bats.Add((new Vector2(46f, 1.2f), new Vector2(53f, 1.2f)));
            l.Hearts.Add(new Vector2(37f, 9.6f));
            return l;
        }

        /// <summary>Level 3 (tun) — prujinalar, qulaydigan platformalar, ko'rshapalaklar.</summary>
        private static Layout Level3()
        {
            var l = new Layout
            {
                Theme = 2,
                Spawn = new Vector2(-10.5f, -1.5f),
                Checkpoint = new Vector2(26.5f, 5.75f),
                Exit = new Vector2(58f, -1f),
                BoundsMin = new Vector2(-15f, -6f),
                BoundsMax = new Vector2(62f, 20f),
            };
            l.Fill(-15, -15, -6, 16);  // chap devor
            l.Fill(-14, 2, -6, -3);    // boshlang'ich pol
            l.Fill(4, 10, 2, 4);       // 1-tokcha (yuza 5) — faqat prujina bilan
            l.Fill(25, 32, 2, 4);      // 2-tokcha (checkpoint)
            l.Fill(33, 60, -6, -3);    // pastki pol
            l.Fill(49, 54, 4, 4);      // bonus tokcha
            l.Fill(61, 61, -6, 16);    // o'ng devor

            l.Springs.Add(new Vector2(1.5f, -1.5f));
            l.Springs.Add(new Vector2(47.5f, -1.5f));
            l.Crumbles.AddRange(new[] { new Vector2(14f, 4.75f), new Vector2(18f, 4.75f), new Vector2(22f, 4.75f) });
            l.Bats.Add((new Vector2(5f, 7.6f), new Vector2(10f, 7.6f)));
            l.Bats.Add((new Vector2(39f, 0.9f), new Vector2(46f, 0.9f)));
            l.Enemies.AddRange(new[] { new Vector2(-4.5f, -1.5f), new Vector2(37.5f, -1.5f), new Vector2(54.5f, -1.5f) });
            l.Spikes.Add(new Vector2(41.5f, -1.75f));
            l.Spikes.Add(new Vector2(42.5f, -1.75f));
            l.Hearts.Add(new Vector2(31.5f, 5.6f));

            l.Coins.AddRange(new[]
            {
                new Vector2(-8f, -1.4f), new Vector2(-6f, -1.4f), new Vector2(-2f, -1.4f),
                new Vector2(1.5f, 1.5f), new Vector2(1.5f, 3.5f),
                new Vector2(6f, 5.6f), new Vector2(8f, 5.6f),
                new Vector2(12f, 6.4f), new Vector2(16f, 6.4f), new Vector2(20f, 6.4f), new Vector2(24f, 6.4f),
                new Vector2(28f, 5.6f), new Vector2(29.5f, 5.6f),
                new Vector2(36f, -1.4f), new Vector2(39f, -1.4f),
                new Vector2(50f, 5.6f), new Vector2(51.5f, 5.6f), new Vector2(53f, 5.6f),
                new Vector2(56f, -1.4f),
            });
            return l;
        }

        /// <summary>Level 4 (qor) — tushuvchi muz sumalaklar, tikanli tipratikanlar, sakrovchi qurbaqalar.</summary>
        private static Layout Level4()
        {
            var l = new Layout
            {
                Theme = 3,
                Spawn = new Vector2(-10.5f, -1.5f),
                Checkpoint = new Vector2(33.5f, 0.75f),
                Exit = new Vector2(74f, -1f),
                BoundsMin = new Vector2(-15f, -6f),
                BoundsMax = new Vector2(78f, 20f),
            };
            l.Fill(-15, -15, -6, 16);  // chap devor
            l.Fill(-14, 12, -6, -3);   // A pol
            l.Fill(-2, 12, 3, 5);      // muzli shift (pastki yuzasi y = 3)
            l.Fill(17, 30, -6, -3);    // B pol (13..16 — jarlik)
            l.Fill(22, 27, 5, 5);      // bonus tokcha (yuza 6) — prujina bilan
            l.Fill(31, 36, -6, -1);    // zina (yuza 0) — checkpoint
            l.Fill(43, 58, -6, -1);    // C pol (37..42 — qulaydigan ko'prik)
            l.Fill(46, 56, 5, 6);      // ikkinchi shift (pastki yuzasi y = 5)
            l.Fill(59, 76, -6, -3);    // D pol
            l.Fill(77, 77, -6, 16);    // o'ng devor

            l.Icicles.AddRange(new[] { new Vector2(0.5f, 3f), new Vector2(4.5f, 3f), new Vector2(8.5f, 3f) });
            l.Icicles.AddRange(new[] { new Vector2(47.5f, 5f), new Vector2(50.5f, 5f), new Vector2(53.5f, 5f) });
            l.Hedgehogs.AddRange(new[] { new Vector2(6.5f, -1.5f), new Vector2(51.5f, 0.5f), new Vector2(71.5f, -1.5f) });
            l.Frogs.AddRange(new[] { new Vector2(28.5f, -1.5f), new Vector2(56.5f, 0.5f), new Vector2(68.5f, -1.5f) });
            l.Springs.Add(new Vector2(19.5f, -1.5f));
            l.Crumbles.Add(new Vector2(40f, -0.25f));
            l.Spikes.Add(new Vector2(63.5f, -1.75f));
            l.Spikes.Add(new Vector2(64.5f, -1.75f));
            l.Hearts.Add(new Vector2(26f, 6.6f));

            l.Coins.AddRange(new[]
            {
                new Vector2(-8f, -1.4f), new Vector2(-6f, -1.4f), new Vector2(2.5f, -1.4f), new Vector2(10.5f, -1.4f),
                new Vector2(15f, 0.5f),
                new Vector2(19.5f, 1.5f), new Vector2(19.5f, 3.5f), new Vector2(23f, 6.6f), new Vector2(24.5f, 6.6f),
                new Vector2(38f, 1.5f), new Vector2(42f, 1.5f),
                new Vector2(45f, 0.6f), new Vector2(49f, 0.6f), new Vector2(55f, 0.6f),
                new Vector2(61f, -1.4f), new Vector2(64f, 0.5f), new Vector2(67f, -1.4f), new Vector2(72f, -1.4f),
            });
            return l;
        }

        /// <summary>Level 5 (olovli g'or) — lava, yonib-o'chuvchi platformalar, arra, o't otuvchi gullar.</summary>
        private static Layout Level5()
        {
            var l = new Layout
            {
                Theme = 4,
                Spawn = new Vector2(-10.5f, -1.5f),
                Checkpoint = new Vector2(21.5f, -1.25f),
                Exit = new Vector2(79f, -1f),
                BoundsMin = new Vector2(-15f, -8f),
                BoundsMax = new Vector2(82f, 20f),
            };
            l.Fill(-15, -15, -8, 16);  // chap devor
            l.Fill(-14, 4, -8, -3);    // A pol
            l.Fill(20, 34, -8, -3);    // B pol
            l.Fill(52, 80, -8, -3);    // D pol
            l.Fill(81, 81, -8, 16);    // o'ng devor

            l.Lava.Add((5, 19, -4f));
            l.Lava.Add((35, 51, -4f));
            l.Timed.AddRange(new[]
            {
                (new Vector2(7f, -2.25f), 0f), (new Vector2(10.5f, -2.25f), -0.9f),
                (new Vector2(14f, -2.25f), -1.8f), (new Vector2(17.5f, -2.25f), -2.7f),
            });
            l.Shooters.AddRange(new[] { new Vector2(2.5f, -1.5f), new Vector2(33.5f, -1.5f), new Vector2(75.5f, -1.5f) });
            l.Saws.Add((new Vector2(24f, -1.25f), new Vector2(31f, -1.25f)));
            l.Saws.Add((new Vector2(57f, -1.25f), new Vector2(57f, 3.5f)));
            l.Saws.Add((new Vector2(64f, -1.25f), new Vector2(64f, 3.5f)));
            l.Movers.Add((new Vector2(37.5f, -2.25f), new Vector2(49.5f, -2.25f)));
            l.Bats.Add((new Vector2(39f, 2f), new Vector2(48f, 2f)));
            l.Spikes.Add(new Vector2(69.5f, -1.75f));
            l.Spikes.Add(new Vector2(70.5f, -1.75f));
            l.Hearts.Add(new Vector2(44f, 1.6f));

            l.Coins.AddRange(new[]
            {
                new Vector2(-8f, -1.4f), new Vector2(-5f, -1.4f),
                new Vector2(7f, -0.8f), new Vector2(10.5f, -0.8f), new Vector2(14f, -0.8f), new Vector2(17.5f, -0.8f),
                new Vector2(26f, 1f), new Vector2(29f, 1f),
                new Vector2(40f, -0.8f), new Vector2(47f, -0.8f),
                new Vector2(54f, -1.4f), new Vector2(60.5f, -1.4f), new Vector2(67f, -1.4f), new Vector2(70f, 0.5f), new Vector2(73f, -1.4f),
            });
            return l;
        }

        /// <summary>Level 6 (osmon qal'asi) — final: hamma narsa birga, devordan sakrash minorasi.</summary>
        private static Layout Level6()
        {
            var l = new Layout
            {
                Theme = 5,
                Spawn = new Vector2(-10.5f, -1.5f),
                Checkpoint = new Vector2(25.5f, 10.75f),
                Exit = new Vector2(87f, -1f),
                BoundsMin = new Vector2(-15f, -6f),
                BoundsMax = new Vector2(90f, 24f),
            };
            l.Fill(-15, -15, -6, 20);  // chap devor
            l.Fill(-14, 6, -6, -3);    // A pol
            l.Fill(11, 20, -6, -3);    // B pol (7..10 — jarlik)
            l.Fill(17, 17, 1, 9);      // minoraning chap devori (osilgan)
            l.Fill(21, 22, -6, 9);     // minoraning o'ng devori (tepasi y = 10)
            l.Fill(23, 28, 9, 9);      // baland platforma (checkpoint)
            l.Fill(44, 52, 9, 9);      // osma qal'a devori (29..43 — yonib-o'chuvchi ko'prik)
            l.Fill(53, 68, -6, -3);    // C pol
            l.Fill(73, 88, -6, -3);    // D pol (69..72 — lava)
            l.Fill(74, 82, 4, 5);      // shift (pastki yuzasi y = 4)
            l.Fill(89, 89, -6, 20);    // o'ng devor

            l.Hedgehogs.AddRange(new[] { new Vector2(0.5f, -1.5f), new Vector2(61.5f, -1.5f), new Vector2(66.5f, -1.5f) });
            l.Frogs.AddRange(new[] { new Vector2(4.5f, -1.5f), new Vector2(47.5f, 10.5f) });
            l.Shooters.AddRange(new[] { new Vector2(51.5f, 10.5f), new Vector2(84.5f, -1.5f) });
            l.Saws.Add((new Vector2(12f, -1.25f), new Vector2(16f, -1.25f)));
            l.Saws.Add((new Vector2(58f, -1.25f), new Vector2(58f, 4f)));
            l.Timed.AddRange(new[]
            {
                (new Vector2(31f, 9.75f), 0f), (new Vector2(34.5f, 9.75f), -0.9f),
                (new Vector2(38f, 9.75f), -1.8f), (new Vector2(41.5f, 9.75f), -2.7f),
            });
            l.Bats.Add((new Vector2(55f, 4f), new Vector2(66f, 4f)));
            l.Lava.Add((69, 72, -4f));
            l.Icicles.AddRange(new[] { new Vector2(75.5f, 4f), new Vector2(78.5f, 4f), new Vector2(81.5f, 4f) });
            l.Hearts.Add(new Vector2(45f, 11.6f));

            l.Coins.AddRange(new[]
            {
                new Vector2(-8f, -1.4f), new Vector2(-4f, -1.4f), new Vector2(9f, 0.5f),
                new Vector2(13f, 1f), new Vector2(15f, 1f),
                new Vector2(19.5f, 2f), new Vector2(19.5f, 5f), new Vector2(19.5f, 8f),
                new Vector2(27f, 10.6f), new Vector2(31f, 10.6f), new Vector2(34.5f, 10.6f), new Vector2(38f, 10.6f), new Vector2(41.5f, 10.6f),
                new Vector2(49.5f, 10.6f),
                new Vector2(56f, -1.4f), new Vector2(60f, -1.4f), new Vector2(64f, -1.4f),
                new Vector2(71f, -0.5f), new Vector2(76f, -1.4f), new Vector2(79f, -1.4f), new Vector2(82f, -1.4f),
            });
            return l;
        }

        // ================= Fon va yorug'lik =================

        private static void BuildBackground(GameArt art, Layout layout, Vector3 camStart)
        {
            var root = NewRoot("Background");
            Color mountains, hills, clouds;
            switch (layout.Theme)
            {
                case 1: mountains = new Color(1f, 0.78f, 0.72f); hills = new Color(0.86f, 0.64f, 0.55f); clouds = new Color(1f, 0.86f, 0.76f, 0.9f); break;
                case 2: mountains = new Color(0.42f, 0.48f, 0.74f); hills = new Color(0.28f, 0.36f, 0.54f); clouds = new Color(0.5f, 0.55f, 0.78f, 0.5f); break;
                case 3: mountains = new Color(0.9f, 0.96f, 1.05f); hills = new Color(0.62f, 0.78f, 0.86f); clouds = new Color(1f, 1f, 1f, 0.95f); break;
                case 4: mountains = new Color(0.36f, 0.16f, 0.16f); hills = new Color(0.24f, 0.1f, 0.1f); clouds = new Color(0.5f, 0.22f, 0.18f, 0.45f); break;
                case 5: mountains = new Color(0.86f, 0.72f, 0.92f); hills = new Color(0.74f, 0.62f, 0.86f); clouds = new Color(1f, 0.9f, 0.95f, 0.95f); break;
                default: mountains = Color.white; hills = Color.white; clouds = new Color(1f, 1f, 1f, 0.95f); break;
            }

            var sky = NewSprite("Sky", art.Sky[layout.Theme], camStart, root.transform, -100);
            sky.transform.position = new Vector3(camStart.x, camStart.y, 0f);
            sky.transform.localScale = new Vector3(120f, 7f, 1f);
            SetVector2(sky.AddComponent<ParallaxLayer>(), "factor", Vector2.one);

            if (layout.Theme == 2)
                Tiled(root, "Stars", art.Stars, new Vector3(camStart.x, camStart.y + 1f, 0f), -98, new Vector2(0.97f, 0.97f), Color.white);
            Tiled(root, "Clouds", art.Clouds, new Vector3(camStart.x, camStart.y + 3.5f, 0f), -95, new Vector2(0.9f, 0.92f), clouds);
            Tiled(root, "Mountains", art.Mountains, new Vector3(camStart.x, -7.5f, 0f), -90, new Vector2(0.8f, 0.85f), mountains);
            Tiled(root, "Hills", art.Hills, new Vector3(camStart.x, -7.5f, 0f), -80, new Vector2(0.55f, 0.75f), hills);
        }

        private static void Tiled(GameObject root, string name, Sprite sprite, Vector3 pos, int order, Vector2 factor, Color color)
        {
            var go = NewSprite(name, sprite, pos, root.transform, order);
            go.transform.position = pos;
            var sr = go.GetComponent<SpriteRenderer>();
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = new Vector2(400f, sprite.bounds.size.y);
            sr.color = color;
            SetVector2(go.AddComponent<ParallaxLayer>(), "factor", factor);
        }

        private static void SetupLighting(int theme)
        {
            foreach (var light in Object.FindObjectsByType<Light2D>())
            {
                if (light.lightType != Light2D.LightType.Global) continue;
                switch (theme)
                {
                    case 1: light.intensity = 0.95f; light.color = new Color(1f, 0.9f, 0.82f); break;
                    case 2: light.intensity = 0.5f; light.color = new Color(0.68f, 0.76f, 1f); break;
                    case 3: light.intensity = 1f; light.color = new Color(0.94f, 0.98f, 1f); break;
                    case 4: light.intensity = 0.55f; light.color = new Color(1f, 0.72f, 0.62f); break;
                    case 5: light.intensity = 0.95f; light.color = new Color(1f, 0.92f, 0.96f); break;
                    default: light.intensity = 1f; light.color = Color.white; break;
                }
                EditorUtility.SetDirty(light);
            }
        }

        private static void AddLight(GameObject go, Color color, float radius, float intensity)
        {
            var holder = NewChild("Light", go.transform);
            var light = holder.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.pointLightOuterRadius = radius;
            light.pointLightInnerRadius = radius * 0.2f;
        }

        private static TouchButton NewTouchButton(GameArt art, Transform parent, string name, TouchButton.Kind kind, Sprite icon,
            Vector2 anchor, Vector2 pos, float size, bool slideIn)
        {
            var rt = NewUI(name, parent, anchor, pos, new Vector2(size, size));
            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = art.TouchCircle;
            bg.color = new Color(1f, 1f, 1f, 0.28f);
            var ic = NewUI("Icon", rt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.5f, size * 0.5f)).gameObject.AddComponent<Image>();
            ic.sprite = icon;
            ic.color = new Color(1f, 1f, 1f, 0.95f);
            ic.raycastTarget = false;
            var b = rt.gameObject.AddComponent<TouchButton>();
            SetInt(b, "kind", (int)kind);
            SetRef(b, "background", bg);
            SetBool(b, "slideIn", slideIn);
            return b;
        }


        // ================= Yangi dushmanlar va to'siqlar =================

        private static void BuildNewHazards(GameArt art, Layout layout, Transform level, Transform hazards, Transform enemies, Transform props, int groundLayer, int enemyLayer)
        {
            bool dark = layout.Dark;

            foreach (var p in layout.Hedgehogs)
            {
                var e = NewSprite("Hedgehog", art.HedgehogWalk[0], p, enemies, 5);
                e.layer = enemyLayer;
                var erb = e.AddComponent<Rigidbody2D>();
                erb.gravityScale = 3f;
                erb.mass = 5f;
                erb.freezeRotation = true;
                erb.interpolation = RigidbodyInterpolation2D.Interpolate;
                var box = e.AddComponent<BoxCollider2D>();
                box.size = new Vector2(0.8f, 0.6f);
                box.offset = new Vector2(0f, -0.2f);
                var patrol = e.AddComponent<PatrolEnemy>();
                SetInt(patrol, "groundLayer", 1 << groundLayer);
                SetFloat(patrol, "edgeCheckDistance", 0.8f);
                SetFloat(patrol, "speed", 1.6f);
                SetBool(patrol, "canBeStomped", false);
                var flip = e.AddComponent<SpriteFlipbook>();
                SetArray(flip, "frames", art.HedgehogWalk);
                SetFloat(flip, "fps", 6f);
            }

            foreach (var p in layout.Frogs)
            {
                var e = NewSprite("Frog", art.FrogIdle, p, enemies, 5);
                e.layer = enemyLayer;
                var erb = e.AddComponent<Rigidbody2D>();
                erb.gravityScale = 3f;
                erb.mass = 3f;
                erb.freezeRotation = true;
                erb.interpolation = RigidbodyInterpolation2D.Interpolate;
                var box = e.AddComponent<BoxCollider2D>();
                box.size = new Vector2(0.8f, 0.55f);
                box.offset = new Vector2(0f, -0.22f);
                var frog = e.AddComponent<JumpingEnemy>();
                SetInt(frog, "groundLayer", 1 << groundLayer);
                SetRef(frog, "spriteRenderer", e.GetComponent<SpriteRenderer>());
                SetRef(frog, "idleSprite", art.FrogIdle);
                SetRef(frog, "jumpSprite", art.FrogJump);
                SetRef(frog, "deadSprite", art.FrogDead);
            }

            foreach (var p in layout.Shooters)
            {
                var e = NewSprite("Shooter", art.PlantIdle, p, enemies, 5);
                e.layer = enemyLayer;
                e.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
                var box = e.AddComponent<BoxCollider2D>();
                box.size = new Vector2(0.8f, 0.9f);
                box.isTrigger = true;
                var sh = e.AddComponent<ShooterEnemy>();
                SetRef(sh, "spriteRenderer", e.GetComponent<SpriteRenderer>());
                SetRef(sh, "idleSprite", art.PlantIdle);
                SetRef(sh, "shootSprite", art.PlantShoot);
                SetRef(sh, "deadSprite", art.PlantDead);
                SetRef(sh, "projectileSprite", layout.Theme == 4 ? art.Fireball : art.Seed);
                if (dark) AddLight(e, new Color(0.9f, 0.5f, 1f), 2f, 0.6f);
            }

            foreach (var (a, b) in layout.Saws)
            {
                var saw = NewSprite("Saw", art.Saw, a, hazards, 4);
                saw.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
                var cc = saw.AddComponent<CircleCollider2D>();
                cc.radius = 0.62f;
                cc.isTrigger = true;
                saw.AddComponent<Hazard>();
                var sb = saw.AddComponent<SawBlade>();
                SetVector2(sb, "pointA", a);
                SetVector2(sb, "pointB", b);
                if (dark) AddLight(saw, new Color(1f, 0.8f, 0.6f), 2f, 0.5f);
            }

            foreach (var p in layout.Icicles)
            {
                var ic = NewSprite("Icicle", art.Icicle, p, hazards, 4);
                var box = ic.AddComponent<BoxCollider2D>();
                box.size = new Vector2(0.35f, 0.85f);
                box.offset = new Vector2(0f, -0.5f);
                box.isTrigger = true;
                ic.AddComponent<FallingHazard>();
            }

            foreach (var (pos, offset) in layout.Timed)
            {
                var t = NewSprite("TimedPlatform", art.TimedBlock, pos, props, 1);
                t.layer = groundLayer;
                t.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
                t.AddComponent<BoxCollider2D>();
                SetFloat(t.AddComponent<TimedPlatform>(), "offset", offset);
                if (dark) AddLight(t, new Color(0.4f, 0.9f, 1f), 2.2f, 0.5f);
            }

            int lavaIndex = 0;
            foreach (var (x0, x1, top) in layout.Lava)
            {
                lavaIndex++;
                float w = x1 - x0 + 1, cx = x0 + w / 2f;
                float bottom = layout.BoundsMin.y - 3f;
                var root = NewChild($"Lava {lavaIndex}", hazards);
                root.transform.position = new Vector3(cx, top, 0f);

                var surface = NewSprite("Surface", art.LavaTop[0], new Vector2(cx, top - 0.5f), root.transform, 8);
                var ssr = surface.GetComponent<SpriteRenderer>();
                ssr.drawMode = SpriteDrawMode.Tiled;
                ssr.size = new Vector2(w, 1f);
                var flip = surface.AddComponent<SpriteFlipbook>();
                SetArray(flip, "frames", art.LavaTop);
                SetFloat(flip, "fps", 3f);

                float bodyH = Mathf.Max(1f, top - 1f - bottom);
                var body = NewSprite("Body", art.LavaBody, new Vector2(cx, top - 1f - bodyH / 2f), root.transform, 8);
                var bsr = body.GetComponent<SpriteRenderer>();
                bsr.drawMode = SpriteDrawMode.Tiled;
                bsr.size = new Vector2(w, bodyH);

                var box = root.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.size = new Vector2(w, top - bottom);
                box.offset = new Vector2(0f, -(top - bottom) / 2f - 0.3f);
                SetBool(root.AddComponent<Hazard>(), "killInstantly", true);

                for (float lx = x0 + 1f; lx < x1 + 1f; lx += 4f)
                {
                    var holder = NewChild("Glow", root.transform);
                    holder.transform.position = new Vector3(lx, top, 0f);
                    var light = holder.AddComponent<Light2D>();
                    light.lightType = Light2D.LightType.Point;
                    light.color = new Color(1f, 0.5f, 0.2f);
                    light.intensity = dark ? 0.9f : 0.4f;
                    light.pointLightOuterRadius = 4f;
                    light.pointLightInnerRadius = 0.5f;
                }
            }
        }

        // ================= HUD =================

        private static void BuildHud(GameArt art, int levelIndex, bool night)
        {
            var canvas = NewCanvas("HUD", 100);
            var root = canvas.transform;
            var topLeft = new Vector2(0f, 1f);
            Color ink = night ? new Color32(226, 232, 240, 255) : new Color32(31, 41, 55, 255);

            // Telefon kesigi (notch) ostida qolmasligi uchun HUD elementlari xavfsiz zonada
            var hud = NewUI("SafeArea", root, Vector2.zero, Vector2.zero, Vector2.zero);
            hud.anchorMin = Vector2.zero; hud.anchorMax = Vector2.one; hud.pivot = new Vector2(0.5f, 0.5f);
            hud.offsetMin = hud.offsetMax = Vector2.zero;
            hud.gameObject.AddComponent<SafeAreaFitter>();

            var hearts = new Image[3];
            for (int i = 0; i < hearts.Length; i++)
            {
                var rt = NewUI($"Heart{i + 1}", hud, topLeft, new Vector2(36f + i * 72f, -36f), new Vector2(60f, 60f));
                hearts[i] = rt.gameObject.AddComponent<Image>();
                hearts[i].sprite = art.Heart;
            }

            NewUI("CoinIcon", hud, topLeft, new Vector2(42f, -114f), new Vector2(48f, 48f)).gameObject.AddComponent<Image>().sprite = art.CoinSpin[0];
            var coinsText = NewText("CoinsText", hud, topLeft, new Vector2(102f, -110f), new Vector2(300f, 56f), "x 0", 44, HorizontalAlignmentOptions.Left, ink, bold: true);
            var livesText = NewText("LivesText", hud, new Vector2(1f, 1f), new Vector2(-40f, -40f), new Vector2(400f, 60f), "Hayot: 3", 44, HorizontalAlignmentOptions.Right, ink, bold: true);
            NewText("LevelName", hud, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(900f, 56f),
                $"LEVEL {levelIndex}  |  {LevelTitles[levelIndex - 1]}", 38, HorizontalAlignmentOptions.Center, ink, bold: true);
            var timer = NewText("Timer", hud, new Vector2(0.5f, 1f), new Vector2(0f, -82f), new Vector2(400f, 50f), "0:00.0", 36, HorizontalAlignmentOptions.Center, ink);
            var hintBar = NewUI("HintBar", hud, new Vector2(0f, 0f), new Vector2(18f, 16f), new Vector2(1340f, 52f));
            hintBar.gameObject.AddComponent<Image>().color = new Color(0.03f, 0.05f, 0.1f, 0.55f);
            NewText("Hint", hintBar, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1320f, 52f),
                "A/D yurish   |   Space sakrash (havoda yana 1)   |   devorga bosib Space: devordan sakrash   |   Shift dash   |   Esc pauza",
                24, HorizontalAlignmentOptions.Center, new Color(1f, 1f, 1f, 0.92f));


            // Ekrandagi tugmalar (Android)
            var touchRoot = NewUI("TouchControls", hud, Vector2.zero, Vector2.zero, Vector2.zero);
            touchRoot.anchorMin = Vector2.zero; touchRoot.anchorMax = Vector2.one; touchRoot.pivot = new Vector2(0.5f, 0.5f);
            touchRoot.offsetMin = touchRoot.offsetMax = Vector2.zero;
            var touchButtons = new[]
            {
                NewTouchButton(art, touchRoot, "LeftButton", TouchButton.Kind.Left, art.IconLeft, new Vector2(0f, 0f), new Vector2(50f, 50f), 230f, true),
                NewTouchButton(art, touchRoot, "RightButton", TouchButton.Kind.Right, art.IconRight, new Vector2(0f, 0f), new Vector2(300f, 50f), 230f, true),
                NewTouchButton(art, touchRoot, "JumpButton", TouchButton.Kind.Jump, art.IconJump, new Vector2(1f, 0f), new Vector2(-50f, 70f), 260f, false),
                NewTouchButton(art, touchRoot, "DashButton", TouchButton.Kind.Dash, art.IconDash, new Vector2(1f, 0f), new Vector2(-340f, 40f), 190f, false),
                NewTouchButton(art, touchRoot, "PauseButton", TouchButton.Kind.Pause, art.IconPause, new Vector2(1f, 1f), new Vector2(-40f, -120f), 120f, false),
            };

            // Level tugadi — natijalar
            var complete = NewFullscreenPanel("LevelCompletePanel", root, new Color(0.02f, 0.05f, 0.12f, 0.75f));
            NewText("Title", complete, new Vector2(0.5f, 0.5f), new Vector2(0f, 170f), new Vector2(1400f, 160f), "LEVEL TUGADI!", 110, HorizontalAlignmentOptions.Center, new Color32(250, 204, 21, 255), bold: true);
            var results = NewText("Results", complete, new Vector2(0.5f, 0.5f), new Vector2(0f, -60f), new Vector2(1200f, 240f), "", 52, HorizontalAlignmentOptions.Center, Color.white);
            NewText("Next", complete, new Vector2(0.5f, 0.5f), new Vector2(0f, -250f), new Vector2(1200f, 60f), "Keyingi bosqichga o'tilmoqda...", 32, HorizontalAlignmentOptions.Center, new Color32(148, 163, 184, 255));
            complete.gameObject.SetActive(false);

            // Game Over
            var gameOver = NewFullscreenPanel("GameOverPanel", root, new Color(0.25f, 0f, 0.04f, 0.8f));
            NewText("Title", gameOver, new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), new Vector2(1200f, 160f), "O'YIN TUGADI", 110, HorizontalAlignmentOptions.Center, Color.white, bold: true);
            var retry = NewButton("RetryButton", gameOver, new Vector2(0f, 20f), "QAYTA URINISH");
            var goMenu = NewButton("MenuButton", gameOver, new Vector2(0f, -100f), "BOSH MENYU");
            gameOver.gameObject.SetActive(false);

            // Pauza
            var pause = NewFullscreenPanel("PausePanel", root, new Color(0.06f, 0.09f, 0.16f, 0.82f));
            NewText("Title", pause, new Vector2(0.5f, 0.5f), new Vector2(0f, 260f), new Vector2(1200f, 160f), "PAUZA", 110, HorizontalAlignmentOptions.Center, Color.white, bold: true);
            var resume = NewButton("ResumeButton", pause, new Vector2(0f, 90f), "DAVOM ETISH");
            var restart = NewButton("RestartButton", pause, new Vector2(0f, -25f), "QAYTA BOSHLASH");
            NewButton("MusicButton", pause, new Vector2(0f, -140f), "MUSIQA").gameObject.AddComponent<MusicToggleButton>();
            var pMenu = NewButton("MenuButton", pause, new Vector2(0f, -255f), "BOSH MENYU");
            pause.gameObject.SetActive(false);

            var hudComp = canvas.gameObject.AddComponent<HUD>();
            SetArray(hudComp, "hearts", hearts);
            SetRef(hudComp, "fullHeart", art.Heart);
            SetRef(hudComp, "emptyHeart", art.HeartEmpty);
            SetRef(hudComp, "coinsText", coinsText);
            SetRef(hudComp, "livesText", livesText);
            SetRef(hudComp, "timerText", timer);
            SetRef(hudComp, "resultsText", results);
            SetRef(hudComp, "levelCompletePanel", complete.gameObject);

            var pauseMenu = canvas.gameObject.AddComponent<PauseMenu>();
            SetRef(pauseMenu, "panel", pause.gameObject);
            SetRef(pauseMenu, "resumeButton", resume);
            SetRef(pauseMenu, "restartButton", restart);
            SetRef(pauseMenu, "menuButton", pMenu);

            var touchControls = canvas.gameObject.AddComponent<TouchControls>();
            SetRef(touchControls, "container", touchRoot.gameObject);
            SetArray(touchControls, "buttons", touchButtons);
            SetArray(touchControls, "desktopOnly", new Object[] { hintBar.gameObject });

            var gameOverScreen = canvas.gameObject.AddComponent<GameOverScreen>();
            SetRef(gameOverScreen, "panel", gameOver.gameObject);
            SetRef(gameOverScreen, "retryButton", retry);
            SetRef(gameOverScreen, "menuButton", goMenu);
        }

        private static Tilemap FindGroundTilemap(int groundLayer)
        {
            foreach (var tm in Object.FindObjectsByType<Tilemap>())
                if (tm.name == "Ground" || tm.gameObject.layer == groundLayer) return tm;
            return null;
        }
    }
}
