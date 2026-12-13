using System.Collections.Generic;
using UnityEngine;

namespace Platformer.Core
{
    /// <summary>Fx zarrachalarini harakatlantiradi va qayta ishlatadi. Fx tomonidan avtomatik yaratiladi.</summary>
    public class FxRunner : MonoBehaviour
    {
        private class Particle
        {
            public Transform transform;
            public SpriteRenderer renderer;
            public Vector2 velocity;
            public float life, maxLife, gravity, size;
            public Color color;
            public bool ghost;
        }

        private const int SortingOrder = 12;
        private readonly List<Particle> active = new();
        private readonly Stack<Particle> free = new();
        private Sprite square;

        private void Awake()
        {
            var tex = Texture2D.whiteTexture;
            square = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width);
        }

        private Particle Get()
        {
            if (free.Count > 0)
            {
                var p = free.Pop();
                p.transform.gameObject.SetActive(true);
                return p;
            }
            var go = new GameObject("p");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = SortingOrder;
            return new Particle { transform = go.transform, renderer = sr };
        }

        public void Spawn(Vector2 pos, Vector2 velocity, Color color, float life, float size, float gravity)
        {
            if (active.Count > 400) return;
            var p = Get();
            p.ghost = false;
            p.renderer.sprite = square;
            p.renderer.flipX = false;
            p.renderer.sortingOrder = SortingOrder;
            p.transform.position = pos;
            p.transform.localScale = Vector3.one * size;
            p.velocity = velocity;
            p.color = color;
            p.renderer.color = color;
            p.life = p.maxLife = life;
            p.gravity = gravity;
            p.size = size;
            active.Add(p);
        }

        public void SpawnGhost(SpriteRenderer src, Color tint, float life)
        {
            var p = Get();
            p.ghost = true;
            p.renderer.sprite = src.sprite;
            p.renderer.flipX = src.flipX;
            p.renderer.sortingOrder = src.sortingOrder - 1;
            p.transform.position = src.transform.position;
            p.transform.localScale = src.transform.lossyScale;
            p.velocity = Vector2.zero;
            p.color = tint;
            p.renderer.color = tint;
            p.life = p.maxLife = life;
            p.gravity = 0f;
            p.size = 1f;
            active.Add(p);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var p = active[i];
                p.life -= dt;
                if (p.life <= 0f)
                {
                    p.transform.gameObject.SetActive(false);
                    free.Push(p);
                    active.RemoveAt(i);
                    continue;
                }

                float k = p.life / p.maxLife;
                var c = p.color;
                c.a *= k;
                p.renderer.color = c;
                if (p.ghost) continue;

                p.velocity.y -= p.gravity * dt;
                p.velocity *= 1f - 2f * dt;
                p.transform.position += (Vector3)(p.velocity * dt);
                p.transform.localScale = Vector3.one * (p.size * (0.4f + 0.6f * k));
            }
        }
    }
}
