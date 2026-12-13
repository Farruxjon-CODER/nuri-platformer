using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Platformer.EditorTools
{
    /// <summary>
    /// Loyiha va sahnani avtomatik tayyorlash: layer'lar, NoFriction material, Tilemap (yer).
    /// Menyu: Tools → Platformer → 1. Loyihani tayyorlash
    /// Qayta ishga tushirish xavfsiz — mavjud narsalar takror yaratilmaydi.
    /// </summary>
    public static class PlatformerSetup
    {
        private const string PhysicsFolder = "Assets/_Project/Physics";
        private const string NoFrictionPath = PhysicsFolder + "/NoFriction.physicsMaterial2D";

        [MenuItem("Tools/Platformer/1. Loyihani tayyorlash (Layer, Material, Tilemap)")]
        public static void RunStep1()
        {
            var report = new System.Text.StringBuilder("Platformer sozlash:\n");

            // A. Layer'lar
            report.AppendLine(EnsureLayer("Ground", 6));
            report.AppendLine(EnsureLayer("Player", 7));
            report.AppendLine(EnsureLayer("Enemy", 8));

            // B. NoFriction material
            report.AppendLine(EnsureNoFrictionMaterial());

            // C. Tilemap
            report.AppendLine(EnsureGroundTilemap());

            AssetDatabase.SaveAssets();
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log(report.ToString());
            EditorUtility.DisplayDialog("Platformer", "1-qadam bajarildi ✔\n\n" + report, "OK");
        }

        private static string EnsureLayer(string layerName, int preferredIndex)
        {
            if (LayerMask.NameToLayer(layerName) != -1)
                return $"• Layer '{layerName}' allaqachon bor";

            var tagManagerAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagManagerAsset == null || tagManagerAsset.Length == 0)
                return $"✖ TagManager topilmadi, '{layerName}' qo'shilmadi";

            var tagManager = new SerializedObject(tagManagerAsset[0]);
            var layers = tagManager.FindProperty("layers");

            int index = -1;
            if (string.IsNullOrEmpty(layers.GetArrayElementAtIndex(preferredIndex).stringValue))
            {
                index = preferredIndex;
            }
            else
            {
                for (int i = 6; i < layers.arraySize; i++) // 0-5 Unity'ning o'z layerlari
                {
                    if (string.IsNullOrEmpty(layers.GetArrayElementAtIndex(i).stringValue)) { index = i; break; }
                }
            }

            if (index == -1) return $"✖ Bo'sh layer joyi qolmagan, '{layerName}' qo'shilmadi";

            layers.GetArrayElementAtIndex(index).stringValue = layerName;
            tagManager.ApplyModifiedPropertiesWithoutUndo();
            return $"• Layer '{layerName}' qo'shildi (#{index})";
        }

        private static string EnsureNoFrictionMaterial()
        {
            if (AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(NoFrictionPath) != null)
                return "• NoFriction material allaqachon bor";

            if (!AssetDatabase.IsValidFolder(PhysicsFolder))
                AssetDatabase.CreateFolder("Assets/_Project", "Physics");

            var mat = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };
            AssetDatabase.CreateAsset(mat, NoFrictionPath);
            return $"• NoFriction material yaratildi ({NoFrictionPath})";
        }

        private static string EnsureGroundTilemap()
        {
            int groundLayer = LayerMask.NameToLayer("Ground");

            Tilemap tilemap = null;
            foreach (var tm in Object.FindObjectsByType<Tilemap>())
            {
                if (tm.gameObject.layer == groundLayer || tm.name == "Ground") { tilemap = tm; break; }
            }

            bool created = false;
            if (tilemap == null)
            {
                var grid = Object.FindAnyObjectByType<Grid>();
                if (grid == null)
                {
                    grid = new GameObject("Grid", typeof(Grid)).GetComponent<Grid>();
                    Undo.RegisterCreatedObjectUndo(grid.gameObject, "Create Grid");
                }

                var go = new GameObject("Ground", typeof(Tilemap), typeof(TilemapRenderer));
                Undo.RegisterCreatedObjectUndo(go, "Create Ground Tilemap");
                go.transform.SetParent(grid.transform, false);
                tilemap = go.GetComponent<Tilemap>();
                created = true;
            }

            var obj = tilemap.gameObject;
            if (groundLayer != -1) obj.layer = groundLayer;

            if (!obj.TryGetComponent(out TilemapCollider2D tileCollider))
                tileCollider = Undo.AddComponent<TilemapCollider2D>(obj);

            if (!obj.TryGetComponent(out Rigidbody2D rb))
                rb = Undo.AddComponent<Rigidbody2D>(obj);
            rb.bodyType = RigidbodyType2D.Static;

            if (!obj.TryGetComponent(out CompositeCollider2D _))
                Undo.AddComponent<CompositeCollider2D>(obj);

            tileCollider.compositeOperation = Collider2D.CompositeOperation.Merge;

            EditorUtility.SetDirty(obj);
            Selection.activeGameObject = obj;

            return created
                ? "• Grid/Ground Tilemap yaratildi (Layer=Ground, Tilemap Collider 2D + Composite (Merge), Rigidbody2D Static)"
                : "• Mavjud Tilemap sozlandi (Layer=Ground, collider'lar, Rigidbody2D Static)";
        }
    }
}
