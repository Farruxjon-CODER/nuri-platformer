using System.IO;
using Platformer.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static Platformer.EditorTools.EditorUtil;

namespace Platformer.EditorTools
{
    /// <summary>
    /// Butun o'yinni quradi: grafika, ovozlar, MainMenu, Level_01..03, Build Settings, o'yin sozlamalari.
    /// </summary>
    public static class GameFlowBuilder
    {
        private const string ScenesDir = "Assets/Scenes";
        private const string SamplePath = ScenesDir + "/SampleScene.unity";
        private const string MenuPath = ScenesDir + "/MainMenu.unity";
        private static readonly string[] LevelNames = { "Level_01", "Level_02", "Level_03", "Level_04", "Level_05", "Level_06" };
        private static string LevelPath(int i) => $"{ScenesDir}/{LevelNames[i]}.unity";

        [MenuItem("Tools/Platformer/3. Butun o'yinni qurish (grafika, ovoz, menyu, 6 level)")]
        public static void RunMenu()
        {
            if (Run(out string error))
                EditorUtility.DisplayDialog("Platformer",
                    "O'yin qurildi ✔\n\n" +
                    "• Pixel-art grafika va animatsiyalar\n• Ovoz effektlari va musiqa\n" +
                    "• MainMenu + 6 ta level\n• Build Settings tayyor\n\nMainMenu ochiq. Play ▶ bosing.", "OK");
            else
                EditorUtility.DisplayDialog("Platformer", error, "OK");
        }

        /// <summary>Dialogsiz qurish (avtomatlashtirish uchun).</summary>
        public static bool Run(out string error)
        {
            error = null;
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                error = "Avval Play rejimidan chiqing.";
                return false;
            }
            EditorSceneManager.SaveOpenScenes();

            ConfigurePlayer();
            var art = GameArt.Build();
            SoundBuilder.BuildAll();

            // ---------- Level_01 (asos sahna) ----------
            string first = LevelPath(0);
            if (!File.Exists(first))
            {
                string src = File.Exists(SamplePath) ? SamplePath : EditorSceneManager.GetActiveScene().path;
                if (string.IsNullOrEmpty(src) || !File.Exists(src))
                {
                    error = "Level sahnasi topilmadi. Avval 1-qadamni bajaring.";
                    return false;
                }
                var scene = EditorSceneManager.OpenScene(src, OpenSceneMode.Single);
                EditorSceneManager.SaveScene(scene, first);
            }
            if (File.Exists(SamplePath)) AssetDatabase.DeleteAsset(SamplePath);

            for (int i = 0; i < LevelNames.Length; i++)
            {
                string path = LevelPath(i);
                if (!File.Exists(path)) AssetDatabase.CopyAsset(first, path);
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                if (!LevelBuilder.Build(i + 1, art))
                {
                    error = "Level qurishda xato — Console'ni ko'ring.";
                    return false;
                }
                EditorSceneManager.SaveScene(scene);
            }

            // ---------- MainMenu ----------
            var menu = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildMainMenu(art);
            EditorSceneManager.SaveScene(menu, MenuPath);

            // ---------- Build Settings ----------
            var scenes = new EditorBuildSettingsScene[LevelNames.Length + 1];
            scenes[0] = new EditorBuildSettingsScene(MenuPath, true);
            for (int i = 0; i < LevelNames.Length; i++) scenes[i + 1] = new EditorBuildSettingsScene(LevelPath(i), true);
            EditorBuildSettings.scenes = scenes;

            CleanupOldAssets();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(MenuPath, OpenSceneMode.Single);
            Debug.Log("Platformer: o'yin qurildi — MainMenu, Level_01..06, grafika, ovoz.");
            return true;
        }

        private static void ConfigurePlayer()
        {
            PlayerSettings.productName = "Nuri: Sarguzasht";
            PlayerSettings.companyName = "IndieUz";
            PlayerSettings.bundleVersion = "1.0";
            PlayerSettings.runInBackground = true;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;

            // Telefon: faqat yotiq (landscape) holat
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            // Android
            try
            {
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.indieuz.nuri");
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
                PlayerSettings.Android.bundleVersionCode = 1;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Android sozlamalari o'rnatilmadi (Android moduli yo'qmi?): " + e.Message);
            }

            SetAppIcon();
        }

        /// <summary>Qahramon spritedan 512x512 ilova ikonkasini yasaydi (Windows .exe va Android uchun).</summary>
        private static void SetAppIcon()
        {
            const string src = "Assets/_Project/Art/Generated/player_idle0.png";
            const string dst = "Assets/_Project/Art/Generated/app_icon.png";
            if (!File.Exists(src)) return;
            var hero = new Texture2D(2, 2);
            hero.LoadImage(File.ReadAllBytes(src));
            const int size = 512;
            var icon = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var top = new Color(0.45f, 0.72f, 0.95f);
            var bottom = new Color(0.98f, 0.8f, 0.45f);
            int scale = size / 20; // 16 px qahramon, atrofida 2 px joy
            int offX = (size - hero.width * scale) / 2, offY = (size - hero.height * scale) / 2 - scale;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    Color c = Color.Lerp(bottom, top, y / (float)size);
                    int hx = (x - offX) / scale, hy = (y - offY) / scale;
                    if (x >= offX && y >= offY && hx < hero.width && hy < hero.height)
                    {
                        Color h = hero.GetPixel(hx, hy);
                        c = Color.Lerp(c, h, h.a);
                    }
                    icon.SetPixel(x, y, c);
                }
            icon.Apply();
            File.WriteAllBytes(dst, icon.EncodeToPNG());
            Object.DestroyImmediate(hero);
            Object.DestroyImmediate(icon);
            AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceSynchronousImport);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(dst);
            if (tex != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { tex }, IconKind.Any);
        }

        private static void CleanupOldAssets()
        {
            const string oldArt = "Assets/_Project/Art/Placeholder";
            const string oldTile = "Assets/_Project/Tiles/GroundTile.asset";
            if (AssetDatabase.IsValidFolder(oldArt)) AssetDatabase.DeleteAsset(oldArt);
            if (File.Exists(oldTile)) AssetDatabase.DeleteAsset(oldTile);
        }

        private static void BuildMainMenu(GameArt art)
        {
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(15, 23, 42, 255);

            // Menyu foni: oddiy (yorug'liksiz) sahna — UI rasmlari bilan
            NewEventSystem();

            var canvas = NewCanvas("MainMenu", 0);
            var root = canvas.transform;
            var center = new Vector2(0.5f, 0.5f);
            var light = new Color32(203, 213, 225, 255);

            var bg = NewFullscreenPanel("Sky", root, Color.white);
            bg.GetComponent<Image>().sprite = art.Sky[0];
            var mountains = NewUI("Mountains", root, new Vector2(0.5f, 0f), new Vector2(0f, -150f), new Vector2(2400f, 812f));
            var mImg = mountains.gameObject.AddComponent<Image>();
            mImg.sprite = art.Mountains;
            mImg.type = Image.Type.Tiled;
            mImg.pixelsPerUnitMultiplier = 1.6f;
            var hills = NewUI("Hills", root, new Vector2(0.5f, 0f), new Vector2(0f, -260f), new Vector2(2400f, 562f));
            var hImg = hills.gameObject.AddComponent<Image>();
            hImg.sprite = art.Hills;
            hImg.type = Image.Type.Tiled;
            hImg.pixelsPerUnitMultiplier = 1.6f;
            NewFullscreenPanel("Dim", root, new Color(0.03f, 0.06f, 0.15f, 0.45f));

            var hero = NewUI("Hero", root, center, new Vector2(-620f, -60f), new Vector2(320f, 320f));
            var heroImg = hero.gameObject.AddComponent<Image>();
            heroImg.sprite = art.PlayerIdle[0];
            heroImg.preserveAspect = true;
            var shroom = NewUI("Shroom", root, center, new Vector2(640f, -170f), new Vector2(200f, 200f));
            var shroomImg = shroom.gameObject.AddComponent<Image>();
            shroomImg.sprite = art.EnemyWalk[0];
            shroomImg.preserveAspect = true;

            NewText("Title", root, center, new Vector2(0f, 360f), new Vector2(1700f, 180f), "NURI: SARGUZASHT", 128,
                HorizontalAlignmentOptions.Center, new Color32(250, 204, 21, 255), bold: true);
            NewText("Subtitle", root, center, new Vector2(0f, 270f), new Vector2(1400f, 60f), $"2D platformer  |  {LevelNames.Length} ta bosqich", 36,
                HorizontalAlignmentOptions.Center, light);
            var info = NewText("Info", root, center, new Vector2(0f, 200f), new Vector2(1600f, 60f), "", 34,
                HorizontalAlignmentOptions.Center, light);

            var main = NewUI("MainPanel", root, center, Vector2.zero, new Vector2(800f, 700f));
            var play = NewButton("PlayButton", main, new Vector2(0f, 80f), "O'YNASH");
            var levels = NewButton("LevelsButton", main, new Vector2(0f, -30f), "LEVELLAR");
            NewButton("MusicButton", main, new Vector2(0f, -140f), "MUSIQA").gameObject.AddComponent<MusicToggleButton>();
            var reset = NewButton("ResetButton", main, new Vector2(0f, -250f), "PROGRESSNI TOZALASH");
            var quit = NewButton("QuitButton", main, new Vector2(0f, -360f), "CHIQISH");

            var select = NewUI("LevelSelectPanel", root, center, Vector2.zero, new Vector2(1400f, 700f));
            NewText("Title", select, center, new Vector2(0f, 110f), new Vector2(900f, 80f), "BOSQICHNI TANLANG", 56,
                HorizontalAlignmentOptions.Center, Color.white, bold: true);
            var buttons = new Object[LevelNames.Length];
            int rows = (LevelNames.Length + 1) / 2;
            for (int i = 0; i < LevelNames.Length; i++)
            {
                // 2 ustun: chapda 1..3, o'ngda 4..6
                int col = i / rows, row = i % rows;
                buttons[i] = NewButton($"Level{i + 1}Button", select, new Vector2(col == 0 ? -330f : 330f, 10f - row * 110f), $"LEVEL {i + 1}", 620f);
            }
            var back = NewButton("BackButton", select, new Vector2(0f, -360f), "ORQAGA");
            select.gameObject.SetActive(false);

            NewText("Controls", root, new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(1860f, 50f),
                "A/D yurish   |   Space sakrash   |   Shift dash   |   Esc pauza   |   Enter yoki sichqoncha - tanlash",
                28, HorizontalAlignmentOptions.Center, light).gameObject.AddComponent<PlatformVisibility>();
            var mobileHint = NewText("ControlsMobile", root, new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(1860f, 50f),
                "Chapdagi tugmalar - yurish   |   O'ngdagi katta tugma - sakrash, kichigi - dash   |   Yuqorida - pauza",
                28, HorizontalAlignmentOptions.Center, light);
            SetBool(mobileHint.gameObject.AddComponent<PlatformVisibility>(), "showOnMobile", true);

            var mm = canvas.gameObject.AddComponent<MainMenu>();
            SetStringArray(mm, "levelScenes", LevelNames);
            SetRef(mm, "mainPanel", main.gameObject);
            SetRef(mm, "levelSelectPanel", select.gameObject);
            SetRef(mm, "playButton", play);
            SetRef(mm, "levelsButton", levels);
            SetRef(mm, "resetButton", reset);
            SetRef(mm, "quitButton", quit);
            SetRef(mm, "infoText", info);
            SetArray(mm, "levelButtons", buttons);
            SetRef(mm, "backButton", back);
        }
    }
}
