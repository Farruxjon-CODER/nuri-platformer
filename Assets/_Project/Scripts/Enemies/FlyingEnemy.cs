using Platformer.CameraSystem;
using Platformer.Characters;
using Platformer.Core;
using UnityEngine;

namespace Platformer.Enemies
{
    /// <summary>
    /// Uchuvchi dushman: ikki nuqta orasida to'lqinsimon uchadi.
    /// Ustidan sakrab yo'q qilish mumkin, yon tomondan tegsa zarar beradi.
    /// </summary>
    [RequireComponent(typeof(Collider2D), typeof(Rigidbody2D))]
    public class FlyingEnemy : MonoBehaviour
    {
        [SerializeField] private Vector2 pointA;
        [SerializeField] private Vector2 pointB;
        [SerializeField] private float speed = 2.5f;
        [SerializeField] private float waveAmplitude = 0.35f;
        [SerializeField] private float waveFrequency = 3f;
        [SerializeField, Min(1)] private int contactDamage = 1;
        [SerializeField] private float stompBounceHeight = 2.8f;
        [SerializeField] private SpriteRenderer spriteRenderer;

        private Rigidbody2D rb;
        private Collider2D col;
        private float progress;
        private float phase;
        private bool isDead;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            col = GetComponent<Collider2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            col.isTrigger = true;
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (pointA == pointB) { pointA = transform.position; pointB = pointA + Vector2.right * 4f; }
            phase = Random.value * 6f;
        }

        private void FixedUpdate()
        {
            if (isDead) return;
            float dist = Mathf.Max(0.01f, Vector2.Distance(pointA, pointB));
            progress += speed * Time.fixedDeltaTime / dist;
            float t = Mathf.PingPong(progress, 1f);
            Vector2 pos = Vector2.Lerp(pointA, pointB, Mathf.SmoothStep(0f, 1f, t));
            pos.y += Mathf.Sin((Time.time + phase) * waveFrequency) * waveAmplitude;

            bool movingToB = Mathf.Repeat(progress, 2f) < 1f;
            float dirX = (pointB.x - pointA.x) * (movingToB ? 1f : -1f);
            if (spriteRenderer != null && Mathf.Abs(dirX) > 0.01f) spriteRenderer.flipX = dirX > 0f;

            rb.MovePosition(pos);
        }

        private void OnTriggerEnter2D(Collider2D other) => HandleContact(other);
        private void OnTriggerStay2D(Collider2D other) => HandleContact(other);

        private void HandleContact(Collider2D other)
        {
            if (isDead || !Player.TryGetFromCollider(other, out var player) || player.Health.IsDead) return;

            bool above = other.bounds.min.y >= col.bounds.center.y - 0.05f;
            bool falling = player.Controller.Velocity.y <= 0.5f;
            if (above && falling)
            {
                player.Controller.Bounce(stompBounceHeight);
                Die();
            }
            else
            {
                player.Health.TakeDamage(contactDamage, transform.position);
            }
        }

        public void Die()
        {
            if (isDead) return;
            isDead = true;
            col.enabled = false;
            AudioManager.Play(Sfx.Stomp);
            CameraFollow2D.Shake(0.1f, 0.12f);
            Fx.Burst(transform.position, new Color(0.65f, 0.4f, 0.85f), 14, 4.5f, 0.5f, 0.15f, 8f);
            var flip = GetComponent<SpriteFlipbook>();
            if (flip != null) flip.enabled = false;
            if (spriteRenderer != null) spriteRenderer.flipY = true;
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 3f;
            rb.SetVelocity(new Vector2(0f, 4f));
            Destroy(gameObject, 1.2f);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(pointA, pointB);
        }
    }
}
