using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Platformer.EditorTools
{
    /// <summary>Oddiy piksel "tuvali": to'rtburchak, ellips, avtomatik kontur, PNG sifatida saqlash.</summary>
    internal class PixelCanvas
    {
        public readonly int W, H;
        private readonly Color32[] px;

        public PixelCanvas(int w, int h) { W = w; H = h; px = new Color32[w * h]; }

        public bool In(int x, int y) => x >= 0 && y >= 0 && x < W && y < H;
        public void Set(int x, int y, Color32 c) { if (In(x, y)) px[y * W + x] = c; }
        public Color32 Get(int x, int y) => In(x, y) ? px[y * W + x] : default;
        public bool Filled(int x, int y) => In(x, y) && px[y * W + x].a > 0;

        public void Rect(int x0, int y0, int x1, int y1, Color32 c)
        {
            if (x1 < x0) (x0, x1) = (x1, x0);
            if (y1 < y0) (y0, y1) = (y1, y0);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++) Set(x, y, c);
        }

        public void Ellipse(float cx, float cy, float rx, float ry, Color32 c, int minY = int.MinValue)
        {
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (y < minY) continue;
                    float dx = (x - cx) / rx, dy = (y - cy) / ry;
                    if (dx * dx + dy * dy <= 1f) Set(x, y, c);
                }
        }

        /// <summary>Shakl atrofiga 1 pikselli kontur chizadi.</summary>
        public void Outline(Color32 c)
        {
            var src = (Color32[])px.Clone();
            bool F(int x, int y) => x >= 0 && y >= 0 && x < W && y < H && src[y * W + x].a > 0;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    if (src[y * W + x].a == 0 && (F(x - 1, y) || F(x + 1, y) || F(x, y - 1) || F(x, y + 1)))
                        px[y * W + x] = c;
        }

        public Sprite Save(string path, int ppu, Vector2 pivot, bool fullRect = false)
        {
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            settings.spriteMeshType = fullRect ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            settings.spriteGenerateFallbackPhysicsOutline = false;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }

    /// <summary>
    /// O'yinning barcha grafikasi — kod bilan chiziladigan original pixel-art (16 px = 1 birlik).
    /// Qahramon: sharfli kichik sayyoh "Nuri". Dushmanlar: qo'ziqorin va ko'rshapalak.
    /// </summary>
    public class GameArt
    {
        public const string Folder = "Assets/_Project/Art/Generated";
        public const string TilesFolder = "Assets/_Project/Tiles";
        private const int PPU = 16;
        private static readonly Vector2 Center = new(0.5f, 0.5f);
        private static readonly Vector2 Bottom = new(0.5f, 0f);

        // Palitra
        private static readonly Color32 Clear = new(0, 0, 0, 0);
        private static readonly Color32 Ink = new(32, 28, 48, 255);
        private static readonly Color32 Hood = new(64, 156, 222, 255), HoodD = new(40, 110, 170, 255), HoodL = new(130, 205, 245, 255);
        private static readonly Color32 Skin = new(255, 220, 180, 255);
        private static readonly Color32 Scarf = new(245, 158, 30, 255), ScarfD = new(205, 95, 20, 255);
        private static readonly Color32 Pants = new(52, 66, 110, 255), Boot = new(96, 62, 44, 255);
        private static readonly Color32 White = new(255, 255, 255, 255);

        public Sprite[] PlayerIdle, PlayerRun;
        public Sprite PlayerJump, PlayerFall, PlayerWall, PlayerDash, PlayerHurt;
        public Sprite[] EnemyWalk, BatFly, CoinSpin;
        public Sprite EnemyDead, Heart, HeartEmpty, Spring, SpringDown, Crumble, Platform, Spike, FlagOff, FlagOn, Door;
        public Sprite[] Sky = new Sprite[6];
        public Sprite Mountains, Hills, Clouds, Stars;
        // Ekran tugmalari (Android)
        public Sprite TouchCircle, IconLeft, IconRight, IconJump, IconDash, IconPause;
        public Tile GrassTop, Dirt, StoneTop, Stone, SnowTop, Ice, BasaltTop, Basalt, BrickTop, Brick;
        // Yangi dushmanlar va to'siqlar
        public Sprite[] HedgehogWalk, LavaTop;
        public Sprite LavaBody, FrogIdle, FrogJump, FrogDead, PlantIdle, PlantShoot, PlantDead, Seed, Fireball, Saw, Icicle, TimedBlock;

        public static GameArt Build()
        {
            EditorUtil.EnsureFolder(Folder);
            EditorUtil.EnsureFolder(TilesFolder);
            var a = new GameArt();
            try
            {
                AssetDatabase.DisallowAutoRefresh();
                a.BuildCharacters();
                a.BuildProps();
                a.BuildTiles();
                a.BuildBackgrounds();
                a.BuildExtras();
            }
            finally
            {
                AssetDatabase.AllowAutoRefresh();
            }
            AssetDatabase.SaveAssets();
            return a;
        }

        // ===================== Yangi dushmanlar va to'siqlar =====================

        private void BuildExtras()
        {
            Sky[3] = Save(Gradient(new Color32(120, 176, 230, 255), new Color32(232, 244, 255, 255)), "sky_ice", Center);
            Sky[4] = Save(Gradient(new Color32(24, 8, 14, 255), new Color32(120, 36, 22, 255)), "sky_lava", Center);
            Sky[5] = Save(Gradient(new Color32(70, 64, 150, 255), new Color32(252, 186, 196, 255)), "sky_dawn", Center);

            // Tipratikan (tikanli — ustidan sakrab bo'lmaydi)
            var spine = new Color32(96, 66, 52, 255); var spineL = new Color32(150, 112, 84, 255);
            var face = new Color32(236, 204, 160, 255); var foot = new Color32(70, 46, 38, 255);
            HedgehogWalk = new Sprite[2];
            for (int f = 0; f < 2; f++)
            {
                var c = new PixelCanvas(16, 16);
                for (int i = 0; i < 6; i++)
                {
                    int x = 5 + i * 2, h = 3 + (i % 2) * 2;
                    c.Rect(x, 7, x, 7 + h, spine);
                    c.Set(x, 7 + h, spineL);
                }
                c.Ellipse(9.5f, 5f, 6f, 4.2f, spine, 1);
                for (int i = 0; i < 4; i++) c.Set(7 + i * 2, 6 + (i % 2), spineL);
                c.Ellipse(4.5f, 4f, 3.2f, 2.6f, face, 1);
                c.Set(1, 4, Ink); c.Set(4, 5, Ink);
                if (f == 0) { c.Rect(5, 0, 6, 1, foot); c.Rect(11, 0, 12, 1, foot); }
                else { c.Rect(6, 0, 7, 1, foot); c.Rect(10, 0, 11, 1, foot); }
                c.Outline(Ink);
                HedgehogWalk[f] = Save(c, $"hedgehog{f}", Center);
            }

            // Qurbaqa
            var green = new Color32(84, 186, 92, 255); var greenD = new Color32(50, 132, 64, 255); var belly = new Color32(214, 238, 160, 255);
            PixelCanvas Frog(int pose)
            {
                var c = new PixelCanvas(16, 16);
                if (pose == 0)
                {
                    c.Rect(1, 0, 4, 1, greenD); c.Rect(11, 0, 14, 1, greenD);
                    c.Ellipse(7.5f, 4f, 6.6f, 3.8f, green, 0);
                    c.Ellipse(7.5f, 3f, 4f, 2f, belly);
                    c.Ellipse(4.5f, 8f, 2f, 2f, green); c.Ellipse(10.5f, 8f, 2f, 2f, green);
                    c.Set(4, 8, Ink); c.Set(10, 8, Ink);
                    c.Rect(5, 5, 10, 5, greenD);
                }
                else if (pose == 1)
                {
                    c.Rect(2, 0, 3, 4, greenD); c.Rect(12, 0, 13, 4, greenD);
                    c.Ellipse(7.5f, 8f, 5.2f, 5f, green, 3);
                    c.Ellipse(7.5f, 7f, 3f, 3f, belly);
                    c.Ellipse(4.5f, 12f, 2f, 2f, green); c.Ellipse(10.5f, 12f, 2f, 2f, green);
                    c.Set(4, 12, Ink); c.Set(10, 12, Ink);
                }
                else
                {
                    c.Ellipse(7.5f, 1.5f, 7f, 2f, green, 0);
                    c.Rect(4, 2, 4, 2, Ink); c.Rect(11, 2, 11, 2, Ink);
                }
                c.Outline(Ink);
                return c;
            }
            FrogIdle = Save(Frog(0), "frog_idle", Center);
            FrogJump = Save(Frog(1), "frog_jump", Center);
            FrogDead = Save(Frog(2), "frog_dead", Center);

            // O'q otuvchi gul (og'zi chapga qaragan)
            var petal = new Color32(176, 84, 206, 255); var petalD = new Color32(120, 50, 150, 255); var stem = new Color32(70, 150, 70, 255);
            PixelCanvas Plant(int pose)
            {
                var c = new PixelCanvas(16, 16);
                if (pose == 2)
                {
                    c.Rect(7, 0, 8, 3, stem);
                    c.Ellipse(5f, 3f, 3.5f, 2f, petalD);
                    c.Outline(Ink);
                    return c;
                }
                c.Rect(7, 0, 8, 6, stem);
                c.Ellipse(4f, 2f, 3f, 1.5f, stem); c.Ellipse(11f, 2f, 3f, 1.5f, stem);
                float r = pose == 1 ? 5.4f : 5f;
                c.Ellipse(8.5f, 10f, r, r - 0.6f, petal);
                c.Ellipse(10f, 12f, 1.6f, 1.3f, new Color32(220, 160, 240, 255));
                int open = pose == 1 ? 2 : 1;
                c.Rect(2, 10 - open, 6, 10 + open - 1, new Color32(60, 16, 40, 255));
                c.Rect(9, 10, 9, 11, Ink);
                c.Outline(Ink);
                return c;
            }
            PlantIdle = Save(Plant(0), "plant_idle", Center);
            PlantShoot = Save(Plant(1), "plant_shoot", Center);
            PlantDead = Save(Plant(2), "plant_dead", Center);

            {
                var c = new PixelCanvas(8, 8);
                c.Ellipse(3.5f, 3.5f, 2.6f, 2.2f, new Color32(150, 110, 60, 255));
                c.Set(2, 4, new Color32(210, 180, 120, 255));
                c.Outline(Ink);
                Seed = Save(c, "seed", Center);
            }
            {
                var c = new PixelCanvas(8, 8);
                c.Ellipse(3.5f, 3.5f, 3.3f, 3.3f, new Color32(240, 90, 30, 255));
                c.Ellipse(3.5f, 3.5f, 2.2f, 2.2f, new Color32(255, 170, 40, 255));
                c.Ellipse(3.5f, 3.5f, 1f, 1f, new Color32(255, 240, 160, 255));
                Fireball = Save(c, "fireball", Center);
            }

            // Arra (diametri 1.5 birlik)
            {
                var c = new PixelCanvas(24, 24);
                var metal = new Color32(176, 184, 196, 255); var metalD = new Color32(120, 128, 142, 255); var hub = new Color32(70, 74, 88, 255);
                for (int y = 0; y < 24; y++)
                    for (int x = 0; x < 24; x++)
                    {
                        float dx = x - 11.5f, dy = y - 11.5f, r = Mathf.Sqrt(dx * dx + dy * dy);
                        float ang = Mathf.Atan2(dy, dx) / (Mathf.PI * 2f) + 0.5f;
                        bool tooth = r <= 11.6f && Mathf.Repeat(ang * 12f, 1f) < 0.5f;
                        if (r <= 9.4f || tooth) c.Set(x, y, r > 7.5f ? metalD : metal);
                    }
                c.Ellipse(11.5f, 11.5f, 3f, 3f, hub);
                c.Ellipse(11.5f, 11.5f, 1f, 1f, metal);
                c.Rect(6, 11, 8, 12, new Color32(225, 230, 238, 255));
                c.Outline(Ink);
                Saw = Save(c, "saw", Center);
            }

            // Muz sumalak (pivot tepada — shiftga osiladi)
            {
                var c = new PixelCanvas(8, 16);
                var ice = new Color32(176, 220, 250, 255); var iceL = new Color32(240, 250, 255, 255);
                for (int y = 1; y < 16; y++)
                {
                    float half = (y / 15f) * 3.4f;
                    int x0 = Mathf.RoundToInt(3.5f - half), x1 = Mathf.RoundToInt(3.5f + half);
                    c.Rect(x0, y, x1, y, ice);
                    if (y > 4) c.Set(Mathf.Max(x0, 2), y, iceL);
                }
                c.Outline(new Color32(70, 110, 160, 255));
                Icicle = Save(c, "icicle", new Vector2(0.5f, 1f));
            }

            // Yonib-o'chuvchi blok (2 x 0.5)
            {
                var c = new PixelCanvas(32, 8);
                c.Rect(0, 0, 31, 7, new Color32(40, 170, 200, 255));
                c.Rect(1, 1, 30, 6, new Color32(90, 220, 240, 255));
                for (int x = 3; x < 30; x += 6) c.Rect(x, 3, x + 2, 4, new Color32(220, 255, 255, 255));
                c.Rect(0, 7, 31, 7, new Color32(200, 250, 255, 255));
                TimedBlock = Save(c, "timed_block", Center);
            }

            // Lava: yuza (2 kadr) va ichi
            LavaTop = new Sprite[2];
            var lava = new Color32(232, 80, 30, 255); var lavaL = new Color32(255, 150, 40, 255); var lavaY = new Color32(255, 226, 110, 255);
            for (int f = 0; f < 2; f++)
            {
                var c = new PixelCanvas(16, 16);
                for (int x = 0; x < 16; x++)
                {
                    int top = 13 + Mathf.RoundToInt(Mathf.Sin((x + f * 4) / 16f * Mathf.PI * 4f) * 1.4f);
                    c.Rect(x, 0, x, top, lava);
                    c.Rect(x, top - 2, x, top, lavaL);
                    c.Set(x, top, lavaY);
                }
                var rnd = new System.Random(5 + f);
                for (int i = 0; i < 6; i++) c.Set(rnd.Next(16), rnd.Next(1, 9), lavaL);
                LavaTop[f] = Save(c, $"lava_top{f}", Center, fullRect: true);
            }
            {
                var c = new PixelCanvas(16, 16);
                c.Rect(0, 0, 15, 15, new Color32(200, 56, 24, 255));
                var rnd = new System.Random(9);
                for (int i = 0; i < 10; i++) c.Set(rnd.Next(16), rnd.Next(16), lava);
                LavaBody = Save(c, "lava_body", Center, fullRect: true);
            }
        }

        // ===================== Ekran tugmalari =====================

        private void BuildTouchIcons()
        {
            var white = new Color32(255, 255, 255, 255);
            var ink = new Color32(20, 26, 40, 255);

            // Doira: yarim shaffof ichi + oq hoshiya (rangi Image.color bilan beriladi)
            {
                var c = new PixelCanvas(32, 32);
                c.Ellipse(15.5f, 15.5f, 15.5f, 15.5f, new Color32(255, 255, 255, 235));
                c.Ellipse(15.5f, 15.5f, 13.6f, 13.6f, new Color32(255, 255, 255, 110));
                TouchCircle = Save(c, "ui_touch_circle", Center, true);
            }

            PixelCanvas Icon() => new PixelCanvas(16, 16);

            // Chap / o'ng uchburchak
            PixelCanvas Arrow(bool right)
            {
                var c = Icon();
                for (int i = 0; i <= 8; i++)
                {
                    int x = right ? 4 + i : 11 - i;
                    int half = 7 - Mathf.RoundToInt(i * 0.85f);
                    c.Rect(x, 8 - half - 1 + 1, x, 7 + half - 1 + 1, white);
                }
                c.Outline(ink);
                return c;
            }
            IconLeft = Save(Arrow(false), "ui_icon_left", Center, true);
            IconRight = Save(Arrow(true), "ui_icon_right", Center, true);

            // Sakrash: yuqoriga strelka
            {
                var c = Icon();
                for (int i = 0; i <= 6; i++) c.Rect(7 - i, 13 - i, 8 + i, 13 - i, white);
                c.Rect(6, 2, 9, 7, white);
                c.Outline(ink);
                IconJump = Save(c, "ui_icon_jump", Center, true);
            }

            // Dash: ikki qavat chevron
            {
                var c = Icon();
                for (int k = 0; k < 2; k++)
                    for (int i = 0; i <= 5; i++)
                    {
                        int x = 2 + k * 6 + i;
                        c.Rect(x, 2 + i, x + 1, 2 + i, white);
                        c.Rect(x, 13 - i, x + 1, 13 - i, white);
                    }
                c.Outline(ink);
                IconDash = Save(c, "ui_icon_dash", Center, true);
            }

            // Pauza: ikki ustun
            {
                var c = Icon();
                c.Rect(4, 3, 6, 12, white);
                c.Rect(9, 3, 11, 12, white);
                c.Outline(ink);
                IconPause = Save(c, "ui_icon_pause", Center, true);
            }
        }

        private static Sprite Save(PixelCanvas c, string name, Vector2 pivot, bool fullRect = false) =>
            c.Save($"{Folder}/{name}.png", PPU, pivot, fullRect);

        // ===================== Qahramon =====================

        private enum Pose { Idle0, Idle1, Run0, Run1, Run2, Run3, Jump, Fall, Wall, Dash, Hurt }

        private void BuildCharacters()
        {
            PlayerIdle = new[] { Save(DrawPlayer(Pose.Idle0), "player_idle0", Bottom), Save(DrawPlayer(Pose.Idle1), "player_idle1", Bottom) };
            PlayerRun = new[]
            {
                Save(DrawPlayer(Pose.Run0), "player_run0", Bottom), Save(DrawPlayer(Pose.Run1), "player_run1", Bottom),
                Save(DrawPlayer(Pose.Run2), "player_run2", Bottom), Save(DrawPlayer(Pose.Run3), "player_run3", Bottom),
            };
            PlayerJump = Save(DrawPlayer(Pose.Jump), "player_jump", Bottom);
            PlayerFall = Save(DrawPlayer(Pose.Fall), "player_fall", Bottom);
            PlayerWall = Save(DrawPlayer(Pose.Wall), "player_wall", Bottom);
            PlayerDash = Save(DrawPlayer(Pose.Dash), "player_dash", Bottom);
            PlayerHurt = Save(DrawPlayer(Pose.Hurt), "player_hurt", Bottom);

            EnemyWalk = new[] { Save(DrawShroom(0), "shroom_walk0", Center), Save(DrawShroom(1), "shroom_walk1", Center) };
            EnemyDead = Save(DrawShroomDead(), "shroom_dead", Center);
            BatFly = new[] { Save(DrawBat(0), "bat0", Center), Save(DrawBat(1), "bat1", Center), Save(DrawBat(2), "bat2", Center), Save(DrawBat(1), "bat3", Center) };
        }

        private static PixelCanvas DrawPlayer(Pose pose)
        {
            var c = new PixelCanvas(16, 16);
            int dx = 0, dy = 0;
            (int x, int y0)[] legs;
            Action<PixelCanvas, int, int> tail = (cv, ox, oy) => cv.Rect(3 + ox, 6 + oy, 4 + ox, 7 + oy, ScarfD);

            switch (pose)
            {
                case Pose.Idle1: dy = -1; legs = new[] { (5, 0), (8, 0) }; break;
                case Pose.Run0:
                    legs = new[] { (3, 1), (9, 0) };
                    tail = (cv, ox, oy) => { cv.Rect(2 + ox, 7 + oy, 4 + ox, 7 + oy, ScarfD); cv.Set(1 + ox, 8 + oy, ScarfD); };
                    break;
                case Pose.Run1:
                case Pose.Run3:
                    dy = 1; legs = new[] { (6, 0) };
                    tail = (cv, ox, oy) => { cv.Rect(2 + ox, 6 + oy, 4 + ox, 6 + oy, ScarfD); cv.Set(1 + ox, 7 + oy, ScarfD); };
                    break;
                case Pose.Run2:
                    legs = new[] { (4, 0), (10, 1) };
                    tail = (cv, ox, oy) => { cv.Rect(2 + ox, 7 + oy, 4 + ox, 7 + oy, ScarfD); cv.Set(1 + ox, 6 + oy, ScarfD); };
                    break;
                case Pose.Jump:
                    legs = new[] { (5, 2), (8, 1) };
                    tail = (cv, ox, oy) => cv.Rect(3 + ox, 4 + oy, 4 + ox, 6 + oy, ScarfD);
                    break;
                case Pose.Fall:
                    legs = new[] { (4, 0), (9, 0) };
                    tail = (cv, ox, oy) => { cv.Rect(3 + ox, 8 + oy, 4 + ox, 9 + oy, ScarfD); cv.Set(2 + ox, 10 + oy, ScarfD); };
                    break;
                case Pose.Wall:
                    legs = new[] { (6, 1), (9, 0) };
                    tail = (cv, ox, oy) => cv.Rect(3 + ox, 8 + oy, 4 + ox, 9 + oy, ScarfD);
                    break;
                case Pose.Dash:
                    dx = 1; dy = -1; legs = new[] { (2, 2), (5, 1) };
                    tail = (cv, ox, oy) => cv.Rect(0, 6 + oy, 4 + ox, 7 + oy, ScarfD);
                    break;
                default: legs = new[] { (5, 0), (8, 0) }; break;
            }

            // Oyoqlar (tanadan oldin — tana ularning ustida)
            int legTop = 2 + dy;
            foreach (var (lx, ly0) in legs)
            {
                int x = lx + (pose == Pose.Dash ? 0 : 0);
                c.Rect(x, ly0 + 1, x + 1, Mathf.Max(ly0 + 1, legTop), Pants);
                c.Rect(x, ly0, x + 2, ly0, Boot);
            }

            tail(c, dx, dy);

            // Tana
            int ox = dx, oy = dy;
            c.Rect(5 + ox, 3 + oy, 10 + ox, 6 + oy, Hood);
            c.Rect(5 + ox, 3 + oy, 5 + ox, 6 + oy, HoodD);
            c.Rect(8 + ox, 4 + oy, 9 + ox, 5 + oy, HoodL);
            // Sharf
            c.Rect(5 + ox, 7 + oy, 10 + ox, 7 + oy, Scarf);
            c.Set(5 + ox, 7 + oy, ScarfD);
            // Bosh (kapyushon)
            c.Rect(4 + ox, 8 + oy, 11 + ox, 12 + oy, Hood);
            c.Rect(5 + ox, 13 + oy, 10 + ox, 13 + oy, Hood);
            c.Set(5 + ox, 14 + oy, Hood);
            c.Set(10 + ox, 14 + oy, Hood);
            c.Rect(4 + ox, 8 + oy, 4 + ox, 12 + oy, HoodD);
            c.Set(6 + ox, 13 + oy, HoodL);
            c.Set(7 + ox, 13 + oy, HoodL);
            // Yuz
            c.Rect(7 + ox, 9 + oy, 10 + ox, 11 + oy, Skin);
            if (pose == Pose.Hurt)
            {
                c.Set(8 + ox, 10 + oy, Ink); c.Set(10 + ox, 10 + oy, Ink);
                c.Set(9 + ox, 9 + oy, Ink);
            }
            else
            {
                c.Rect(8 + ox, 10 + oy, 8 + ox, 11 + oy, Ink);
                c.Rect(10 + ox, 10 + oy, 10 + ox, 11 + oy, Ink);
            }

            c.Outline(Ink);
            return c;
        }

        private static readonly Color32 Cap = new(222, 62, 62, 255), CapD = new(165, 38, 52, 255), Spot = new(255, 240, 228, 255);
        private static readonly Color32 Stem = new(245, 226, 192, 255), StemD = new(212, 188, 150, 255), Foot = new(92, 60, 50, 255);

        private static PixelCanvas DrawShroom(int frame)
        {
            var c = new PixelCanvas(16, 16);
            if (frame == 0) { c.Rect(3, 0, 6, 1, Foot); c.Rect(9, 0, 12, 1, Foot); }
            else { c.Rect(2, 1, 5, 1, Foot); c.Rect(3, 0, 5, 0, Foot); c.Rect(10, 0, 13, 1, Foot); }
            int b = frame == 0 ? 0 : 1;
            c.Rect(4, 2, 11, 6 + b, Stem);
            c.Rect(11, 2, 11, 6 + b, StemD);
            c.Rect(5, 4, 5, 5, Ink);
            c.Rect(8, 4, 8, 5, Ink);
            c.Ellipse(7.5f, 7f + b, 7.6f, 6.6f, Cap, 7 + b);
            c.Rect(1, 7 + b, 14, 7 + b, CapD);
            c.Ellipse(4f, 11f + b, 1.4f, 1.4f, Spot);
            c.Ellipse(10f, 12f + b, 1.3f, 1.1f, Spot);
            c.Ellipse(8f, 9f + b, 0.9f, 0.8f, Spot);
            c.Outline(Ink);
            return c;
        }

        private static PixelCanvas DrawShroomDead()
        {
            var c = new PixelCanvas(16, 16);
            c.Rect(3, 0, 12, 1, Stem);
            c.Ellipse(7.5f, 2f, 7.6f, 3.5f, Cap, 2);
            c.Rect(1, 2, 14, 2, CapD);
            c.Ellipse(4f, 4f, 1.2f, 0.9f, Spot);
            c.Ellipse(10f, 4f, 1.2f, 0.9f, Spot);
            c.Set(5, 1, Ink); c.Set(8, 1, Ink);
            c.Outline(Ink);
            return c;
        }

        private static readonly Color32 BatBody = new(124, 72, 166, 255), BatWing = new(74, 42, 104, 255), BatEye = new(255, 222, 70, 255);

        private static PixelCanvas DrawBat(int frame)
        {
            var c = new PixelCanvas(16, 16);
            int[][] up = { new[] { 8, 1, 4 }, new[] { 9, 0, 4 }, new[] { 10, 0, 3 }, new[] { 11, 0, 1 } };
            int[][] mid = { new[] { 7, 0, 4 }, new[] { 8, 0, 4 }, new[] { 9, 1, 3 } };
            int[][] down = { new[] { 7, 1, 4 }, new[] { 6, 0, 4 }, new[] { 5, 0, 3 }, new[] { 4, 0, 1 } };
            var rows = frame == 0 ? up : frame == 1 ? mid : down;
            foreach (var r in rows)
            {
                c.Rect(r[1], r[0], r[2], r[0], BatWing);
                c.Rect(15 - r[2], r[0], 15 - r[1], r[0], BatWing);
            }
            c.Ellipse(7.5f, 7.5f, 3.2f, 3.3f, BatBody);
            c.Set(5, 11, BatBody); c.Set(10, 11, BatBody);
            c.Set(5, 8, BatEye); c.Set(8, 8, BatEye);
            c.Set(6, 5, White); c.Set(8, 5, White);
            c.Outline(Ink);
            return c;
        }

        // ===================== Narsalar =====================

        private static readonly Color32 Gold = new(255, 204, 51, 255), GoldD = new(214, 140, 20, 255), GoldL = new(255, 246, 190, 255), GoldInk = new(110, 64, 12, 255);
        private static readonly Color32 Red = new(235, 64, 82, 255), RedL = new(255, 160, 170, 255), RedInk = new(96, 20, 34, 255);

        private void BuildProps()
        {
            float[] widths = { 4.6f, 3.2f, 1.2f, 3.2f };
            CoinSpin = new Sprite[widths.Length];
            for (int i = 0; i < widths.Length; i++)
            {
                var c = new PixelCanvas(12, 12);
                float rx = widths[i];
                c.Ellipse(5.5f, 5.5f, rx, 4.8f, GoldD);
                if (rx > 1.5f) c.Ellipse(5.5f, 5.5f, rx - 1.1f, 3.7f, Gold);
                if (rx > 2.5f) c.Rect(Mathf.RoundToInt(5.5f - rx * 0.4f), 4, Mathf.RoundToInt(5.5f - rx * 0.4f), 7, GoldL);
                c.Outline(GoldInk);
                CoinSpin[i] = Save(c, $"coin{i}", Center);
            }

            Heart = Save(DrawHeart(Red, RedL, RedInk), "heart", Center);
            HeartEmpty = Save(DrawHeart(new Color32(74, 74, 96, 255), new Color32(110, 110, 135, 255), new Color32(30, 30, 46, 255)), "heart_empty", Center);

            BuildTouchIcons();

            Spring = Save(DrawSpring(false), "spring", Center);
            SpringDown = Save(DrawSpring(true), "spring_down", Center);

            // Qulaydigan platforma (2 x 0.5)
            {
                var c = new PixelCanvas(32, 8);
                var wood = new Color32(160, 116, 76, 255);
                c.Rect(0, 0, 31, 7, wood);
                c.Rect(0, 6, 31, 6, new Color32(198, 154, 102, 255));
                c.Rect(0, 1, 31, 1, new Color32(120, 84, 54, 255));
                var crack = new Color32(78, 52, 36, 255);
                int[] cx = { 9, 20, 27 };
                foreach (int x in cx) { c.Set(x, 5, crack); c.Set(x + 1, 4, crack); c.Set(x, 3, crack); c.Set(x + 1, 2, crack); }
                Border(c, new Color32(58, 38, 28, 255));
                Crumble = Save(c, "crumble", Center);
            }

            // Harakatlanuvchi platforma (3 x 0.5)
            {
                var c = new PixelCanvas(48, 8);
                c.Rect(0, 0, 47, 7, new Color32(124, 130, 148, 255));
                c.Rect(0, 6, 47, 6, new Color32(178, 184, 200, 255));
                for (int x = 2; x < 46; x += 8) { c.Rect(x, 2, x + 3, 3, new Color32(250, 196, 40, 255)); }
                c.Rect(1, 4, 1, 4, new Color32(80, 84, 96, 255));
                c.Rect(46, 4, 46, 4, new Color32(80, 84, 96, 255));
                Border(c, new Color32(40, 42, 56, 255));
                Platform = Save(c, "platform", Center);
            }

            // Tikanlar (1 x 0.5)
            {
                var c = new PixelCanvas(16, 8);
                var metal = new Color32(206, 212, 224, 255);
                var shade = new Color32(150, 156, 174, 255);
                for (int i = 0; i < 3; i++)
                {
                    float cx = 2.5f + i * 5.25f;
                    for (int y = 0; y < 7; y++)
                    {
                        float half = 2.6f * (1f - y / 7f);
                        for (int x = 0; x < 16; x++)
                            if (Mathf.Abs(x - cx) <= half) c.Set(x, y, x < cx ? shade : metal);
                    }
                }
                c.Rect(0, 0, 15, 0, new Color32(110, 114, 130, 255));
                c.Outline(Ink);
                Spike = Save(c, "spike", Center);
            }

            FlagOff = Save(DrawFlag(new Color32(160, 160, 176, 255), new Color32(120, 120, 136, 255)), "flag_off", Center);
            FlagOn = Save(DrawFlag(new Color32(64, 206, 116, 255), new Color32(36, 150, 80, 255)), "flag_on", Center);

            // Chiqish eshigi (1 x 2)
            {
                var c = new PixelCanvas(16, 32);
                var stone = new Color32(128, 122, 140, 255);
                c.Rect(1, 0, 14, 24, stone);
                c.Ellipse(7.5f, 24f, 6.6f, 6.4f, stone, 24);
                var wood = new Color32(150, 92, 52, 255);
                c.Rect(4, 0, 11, 22, wood);
                c.Ellipse(7.5f, 22f, 3.6f, 3.8f, wood, 22);
                c.Rect(7, 0, 7, 24, new Color32(112, 66, 38, 255));
                c.Rect(4, 8, 11, 8, new Color32(112, 66, 38, 255));
                c.Rect(4, 16, 11, 16, new Color32(112, 66, 38, 255));
                c.Set(10, 11, Gold); c.Set(10, 12, GoldL);
                c.Rect(7, 28, 8, 29, Gold); c.Set(7, 29, GoldL);
                for (int y = 2; y < 23; y += 6) { c.Set(2, y, new Color32(100, 96, 112, 255)); c.Set(13, y + 3, new Color32(100, 96, 112, 255)); }
                c.Outline(Ink);
                Door = Save(c, "door", Center);
            }
        }

        private static PixelCanvas DrawHeart(Color32 fill, Color32 light, Color32 ink)
        {
            var c = new PixelCanvas(12, 12);
            for (int y = 0; y < 12; y++)
                for (int x = 0; x < 12; x++)
                {
                    float u = (x + 0.5f - 6f) / 4.6f, v = (y + 0.5f - 5.4f) / 4.6f;
                    float a = u * u + v * v - 1f;
                    if (a * a * a - u * u * v * v * v <= 0f) c.Set(x, y, fill);
                }
            c.Set(3, 7, light); c.Set(3, 8, light); c.Set(4, 8, light);
            c.Outline(ink);
            return c;
        }

        private static PixelCanvas DrawSpring(bool down)
        {
            var c = new PixelCanvas(16, 16);
            c.Rect(2, 0, 13, 1, new Color32(86, 92, 108, 255));
            int top = down ? 4 : 8;
            for (int y = 2; y < top; y++)
                c.Rect(4, y, 11, y, (y % 2 == 0) ? new Color32(186, 192, 208, 255) : new Color32(128, 134, 152, 255));
            c.Rect(1, top, 14, top + 1, new Color32(232, 70, 60, 255));
            c.Rect(1, top + 1, 14, top + 1, new Color32(255, 136, 116, 255));
            c.Outline(Ink);
            return c;
        }

        private static PixelCanvas DrawFlag(Color32 cloth, Color32 clothD)
        {
            var c = new PixelCanvas(16, 24);
            c.Rect(1, 0, 6, 1, new Color32(90, 90, 104, 255));
            c.Rect(3, 2, 4, 21, new Color32(176, 176, 190, 255));
            c.Rect(3, 22, 4, 22, Gold);
            for (int y = 13; y <= 21; y++)
            {
                int w = Mathf.RoundToInt(10f * (1f - Mathf.Abs(y - 17) / 5f));
                if (w > 0) c.Rect(5, y, 4 + w, y, y < 17 ? clothD : cloth);
            }
            c.Outline(Ink);
            return c;
        }

        private static void Border(PixelCanvas c, Color32 col)
        {
            c.Rect(0, 0, c.W - 1, 0, col);
            c.Rect(0, c.H - 1, c.W - 1, c.H - 1, col);
            c.Rect(0, 0, 0, c.H - 1, col);
            c.Rect(c.W - 1, 0, c.W - 1, c.H - 1, col);
        }

        // ===================== Plitkalar =====================

        private void BuildTiles()
        {
            GrassTop = MakeTile("GrassTop", DrawGround(true, false));
            Dirt = MakeTile("Dirt", DrawGround(false, false));
            StoneTop = MakeTile("StoneTop", DrawGround(true, true));
            Stone = MakeTile("Stone", DrawGround(false, true));

            // Qor: muz g'isht + qor qatlami
            var iceS = new Color32(150, 186, 222, 255); var iceLine = new Color32(104, 140, 186, 255); var iceL = new Color32(205, 230, 250, 255);
            Ice = MakeTile("Ice", DrawBricks(iceS, iceLine, iceL, 5, false, default, default));
            SnowTop = MakeTile("SnowTop", DrawBricks(iceS, iceLine, iceL, 5, true, new Color32(246, 250, 255, 255), new Color32(190, 214, 240, 255)));
            // Vulqon toshi: qora-jigarrang + cho'g' yoriqlar
            var bas = new Color32(58, 44, 46, 255); var basLine = new Color32(34, 24, 28, 255); var ember = new Color32(232, 96, 40, 255);
            Basalt = MakeTile("Basalt", DrawBricks(bas, basLine, ember, 9, false, default, default));
            BasaltTop = MakeTile("BasaltTop", DrawBricks(bas, basLine, ember, 9, true, new Color32(255, 150, 60, 255), new Color32(170, 60, 30, 255)));
            // Qal'a: qumtosh g'isht
            var sand = new Color32(214, 176, 128, 255); var sandLine = new Color32(150, 112, 82, 255); var sandL = new Color32(240, 210, 166, 255);
            Brick = MakeTile("Brick", DrawBricks(sand, sandLine, sandL, 13, false, default, default));
            BrickTop = MakeTile("BrickTop", DrawBricks(sand, sandLine, sandL, 13, true, new Color32(250, 236, 206, 255), new Color32(190, 150, 110, 255)));
        }

        private static PixelCanvas DrawBricks(Color32 body, Color32 line, Color32 light, int seed, bool top, Color32 cap, Color32 capShade)
        {
            var c = new PixelCanvas(16, 16);
            var rnd = new System.Random(seed);
            c.Rect(0, 0, 15, 15, body);
            for (int row = 0; row < 4; row++)
            {
                int y = row * 4;
                c.Rect(0, y, 15, y, line);
                int off = row % 2 == 0 ? 2 : 6;
                c.Rect(off, y, off, y + 3, line);
                c.Rect(off + 8, y, off + 8, y + 3, line);
                c.Rect(off + 2, y + 3, off + 4, y + 3, light);
            }
            for (int i = 0; i < 6; i++) c.Set(rnd.Next(16), rnd.Next(16), line);
            if (top)
            {
                for (int x = 0; x < 16; x++)
                {
                    int bottom = 12 - (rnd.Next(3) == 0 ? rnd.Next(1, 4) : 0);
                    c.Rect(x, bottom, x, 15, cap);
                    c.Set(x, bottom, capShade);
                }
                c.Rect(0, 15, 15, 15, cap);
            }
            return c;
        }

        private Tile MakeTile(string name, PixelCanvas c)
        {
            var sprite = Save(c, "tile_" + name.ToLowerInvariant(), Center, fullRect: true);
            string path = $"{TilesFolder}/{name}.asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, path);
            }
            tile.sprite = sprite;
            tile.colliderType = Tile.ColliderType.Grid;
            EditorUtility.SetDirty(tile);
            return tile;
        }

        private static PixelCanvas DrawGround(bool top, bool stone)
        {
            var c = new PixelCanvas(16, 16);
            var rnd = new System.Random(stone ? 77 : 31);
            if (!stone)
            {
                var dirt = new Color32(151, 98, 62, 255);
                c.Rect(0, 0, 15, 15, dirt);
                for (int i = 0; i < 22; i++)
                    c.Set(rnd.Next(16), rnd.Next(16), rnd.Next(2) == 0 ? new Color32(124, 78, 48, 255) : new Color32(178, 122, 80, 255));
                for (int i = 0; i < 2; i++)
                {
                    int x = rnd.Next(1, 13), y = rnd.Next(1, 9);
                    c.Rect(x, y, x + 1, y, new Color32(168, 158, 148, 255));
                    c.Rect(x, y - 1, x + 1, y - 1, new Color32(118, 108, 100, 255));
                }
                if (top)
                {
                    for (int x = 0; x < 16; x++)
                    {
                        int bottom = 11 - (rnd.Next(3) == 0 ? rnd.Next(1, 3) : 0);
                        c.Rect(x, bottom, x, 15, new Color32(98, 180, 60, 255));
                        c.Set(x, bottom, new Color32(64, 135, 45, 255));
                    }
                    c.Rect(0, 15, 15, 15, new Color32(152, 218, 92, 255));
                    for (int i = 0; i < 4; i++) c.Set(rnd.Next(16), 14, new Color32(152, 218, 92, 255));
                }
            }
            else
            {
                var s = new Color32(92, 98, 124, 255);
                var line = new Color32(60, 64, 86, 255);
                var light = new Color32(120, 126, 154, 255);
                c.Rect(0, 0, 15, 15, s);
                for (int row = 0; row < 4; row++)
                {
                    int y = row * 4;
                    c.Rect(0, y, 15, y, line);
                    int off = row % 2 == 0 ? 0 : 4;
                    c.Rect(off, y, off, y + 3, line);
                    c.Rect(off + 8, y, off + 8, y + 3, line);
                    c.Rect(off + 1, y + 3, off + 3, y + 3, light);
                }
                for (int i = 0; i < 10; i++) c.Set(rnd.Next(16), rnd.Next(16), new Color32(80, 86, 110, 255));
                if (top)
                {
                    for (int x = 0; x < 16; x++)
                    {
                        int bottom = 12 - (rnd.Next(3) == 0 ? rnd.Next(1, 4) : 0);
                        c.Rect(x, bottom, x, 15, new Color32(74, 140, 104, 255));
                        c.Set(x, bottom, new Color32(48, 100, 76, 255));
                    }
                    c.Rect(0, 15, 15, 15, new Color32(120, 190, 140, 255));
                }
            }
            return c;
        }

        // ===================== Fon =====================

        private void BuildBackgrounds()
        {
            Sky[0] = Save(Gradient(new Color32(104, 178, 240, 255), new Color32(196, 232, 250, 255)), "sky_day", Center);
            Sky[1] = Save(Gradient(new Color32(84, 72, 150, 255), new Color32(255, 172, 112, 255)), "sky_sunset", Center);
            Sky[2] = Save(Gradient(new Color32(10, 14, 40, 255), new Color32(44, 54, 104, 255)), "sky_night", Center);

            const int W = 256;
            float Wave(int x, float k, float phase) => Mathf.Sin((x / (float)W * k + phase) * Mathf.PI * 2f);

            // Uzoq tog'lar (pastki qismi to'liq — jarliklar orasidan bo'shliq ko'rinmasin)
            {
                var c = new PixelCanvas(W, 208);
                var body = new Color32(156, 176, 206, 255);
                var shade = new Color32(132, 152, 186, 255);
                var snow = new Color32(242, 246, 255, 255);
                float H(int x) => 160f + 26f * Wave(x, 2, 0.1f) + 10f * Wave(x, 5, 0.37f) + 4f * Wave(x, 11, 0.8f);
                for (int x = 0; x < W; x++)
                {
                    int hi = Mathf.Clamp(Mathf.RoundToInt(H(x)), 0, 207);
                    bool dark = H(x + 1) < H(x);
                    for (int y = 0; y <= hi; y++) c.Set(x, y, dark ? shade : body);
                    if (hi > 184) for (int y = Mathf.Max(184, hi - 5); y <= hi; y++) c.Set(x, y, snow);
                }
                Mountains = Save(c, "bg_mountains", new Vector2(0.5f, 0f), fullRect: true);
            }

            // Yaqin tepaliklar
            {
                var c = new PixelCanvas(W, 144);
                var g = new Color32(104, 172, 112, 255);
                var gd = new Color32(84, 146, 98, 255);
                for (int x = 0; x < W; x++)
                {
                    float h = 104f + 16f * Wave(x, 3, 0.2f) + 8f * Wave(x, 7, 0.6f);
                    int hi = Mathf.Clamp(Mathf.RoundToInt(h), 0, 143);
                    for (int y = 0; y <= hi; y++) c.Set(x, y, g);
                    c.Set(x, hi, new Color32(150, 208, 136, 255));
                    c.Set(x, hi - 1, new Color32(128, 192, 124, 255));
                }
                var rnd = new System.Random(21);
                for (int i = 0; i < 26; i++)
                {
                    int bx = rnd.Next(4, W - 8), by = rnd.Next(8, 80);
                    if (!c.Filled(bx, by + 6)) continue;
                    c.Ellipse(bx, by, rnd.Next(3, 6), 2.5f, gd);
                }
                Hills = Save(c, "bg_hills", new Vector2(0.5f, 0f), fullRect: true);
            }

            // Bulutlar
            {
                var c = new PixelCanvas(W, 48);
                var rnd = new System.Random(5);
                for (int i = 0; i < 5; i++)
                {
                    float cx = 20 + i * 50 + rnd.Next(0, 20), cy = 18 + rnd.Next(0, 16);
                    var under = new Color32(214, 226, 240, 255);
                    c.Ellipse(cx, cy - 1, 14, 5, under);
                    c.Ellipse(cx - 7, cy + 1, 7, 5, White);
                    c.Ellipse(cx + 3, cy + 3, 8, 6, White);
                    c.Ellipse(cx + 10, cy, 6, 4, White);
                }
                Clouds = Save(c, "bg_clouds", Center, fullRect: true);
            }

            // Yulduzlar
            {
                var c = new PixelCanvas(W, 128);
                var rnd = new System.Random(9);
                for (int i = 0; i < 90; i++)
                {
                    int x = rnd.Next(W), y = rnd.Next(128);
                    c.Set(x, y, rnd.Next(4) == 0 ? new Color32(255, 240, 180, 255) : new Color32(220, 230, 255, 200));
                    if (rnd.Next(8) == 0) { c.Set(x + 1, y, new Color32(200, 210, 255, 140)); c.Set(x - 1, y, new Color32(200, 210, 255, 140)); c.Set(x, y + 1, new Color32(200, 210, 255, 140)); c.Set(x, y - 1, new Color32(200, 210, 255, 140)); }
                }
                c.Ellipse(200, 100, 7, 7, new Color32(250, 246, 220, 255));
                c.Ellipse(203, 102, 5.5f, 5.5f, Clear);
                Stars = Save(c, "bg_stars", Center, fullRect: true);
            }
        }

        private static PixelCanvas Gradient(Color32 top, Color32 bottom)
        {
            var c = new PixelCanvas(4, 64);
            for (int y = 0; y < 64; y++)
            {
                var col = Color32.Lerp(bottom, top, y / 63f);
                // Piksel-art uslubida bosqichli gradient
                float t = Mathf.Floor(y / 8f) / 7f;
                col = Color32.Lerp(bottom, top, t);
                c.Rect(0, y, 3, y, col);
            }
            return c;
        }
    }
}
