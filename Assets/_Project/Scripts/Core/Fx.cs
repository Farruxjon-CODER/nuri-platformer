using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Platformer.Core
{
    /// <summary>
    /// Yengil zarracha effektlari (chang, uchqun, portlash) va dash "sharpasi".
    /// ParticleSystem'siz — pool'dagi kichik sprite'lar bilan ishlaydi.
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class Fx
    {
        private static FxRunner runner;

        private static FxRunner Runner
        {
            get
            {
                if (runner == null) runner = new GameObject("[Fx]").AddComponent<FxRunner>();
                return runner;
            }
        }

        /// <param name="angle">Yo'nalish burchagi (gradus, 90 = yuqoriga)</param>
        /// <param name="spread">Tarqalish burchagi (360 = har tomonga)</param>
        public static void Burst(Vector2 position, Color color, int count, float speed = 4f, float life = 0.45f,
            float size = 0.14f, float gravity = 8f, float angle = 90f, float spread = 360f)
        {
            if (!Application.isPlaying) return;
            var r = Runner;
            for (int i = 0; i < count; i++)
            {
                float a = (angle + Random.Range(-spread, spread) * 0.5f) * Mathf.Deg2Rad;
                var v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed * Random.Range(0.4f, 1f);
                r.Spawn(position, v, color, life * Random.Range(0.7f, 1.2f), size * Random.Range(0.7f, 1.3f), gravity);
            }
        }

        /// <summary>Oyoq ostidan chang.</summary>
        public static void Dust(Vector2 feet, int count = 6, float speed = 2.5f) =>
            Burst(feet, new Color(0.92f, 0.88f, 0.8f, 0.9f), count, speed, 0.35f, 0.16f, -1f, 90f, 160f);

        /// <summary>Sprite'ning bir zumlik nusxasi — tez harakatda iz qoldiradi.</summary>
        public static void Ghost(SpriteRenderer source, Color tint, float life = 0.22f)
        {
            if (!Application.isPlaying || source == null || source.sprite == null) return;
            Runner.SpawnGhost(source, tint, life);
        }
    }
}
