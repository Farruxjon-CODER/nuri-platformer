using Platformer.Characters;
using UnityEngine;

namespace Platformer.Enemies
{
    /// <summary>Dushman o'qi: to'g'ri uchadi, o'yinchiga zarar beradi, devorga tegsa yo'qoladi.</summary>
    public class Projectile : MonoBehaviour
    {
        private Vector2 velocity;
        private float life = 4f;
        private int groundMask;

        public static Projectile Spawn(Vector2 pos, Vector2 velocity, Sprite sprite, int layer)
        {
            var go = new GameObject("Projectile");
            go.layer = layer;
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 7;
            sr.flipX = velocity.x > 0f;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            var cc = go.AddComponent<CircleCollider2D>();
            cc.radius = 0.18f;
            cc.isTrigger = true;
            var p = go.AddComponent<Projectile>();
            p.velocity = velocity;
            p.groundMask = LayerMask.GetMask("Ground");
            return p;
        }

        private void Update()
        {
            life -= Time.deltaTime;
            if (life <= 0f) { Destroy(gameObject); return; }
            Vector2 step = velocity * Time.deltaTime;
            if (Physics2D.Raycast(transform.position, velocity.normalized, step.magnitude + 0.15f, groundMask))
            {
                Platformer.Core.Fx.Dust(transform.position, 3);
                Destroy(gameObject);
                return;
            }
            transform.position += (Vector3)step;
            transform.Rotate(0f, 0f, -720f * Time.deltaTime * Mathf.Sign(velocity.x));
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!Player.TryGetFromCollider(other, out var player)) return;
            player.Health.TakeDamage(1, transform.position);
            Destroy(gameObject);
        }
    }
}
