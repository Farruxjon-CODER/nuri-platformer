using Platformer.CameraSystem;
using Platformer.Characters;
using Platformer.Core;
using UnityEngine;

namespace Platformer.Enemies
{
    /// <summary>
    /// Qurbaqa: joyida kutadi, o'yinchi yaqinlashsa uning tomoniga sakraydi. Ustidan sakrab yengiladi.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class JumpingEnemy : MonoBehaviour
    {
        [SerializeField] private float jumpInterval = 1.6f;
        [SerializeField] private float jumpHeight = 2.6f;
        [SerializeField] private float jumpDistance = 2.6f;
        [SerializeField] private float detectRange = 9f;
        [SerializeField] private LayerMask groundLayer;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite idleSprite, jumpSprite, deadSprite;
        [SerializeField, Min(1)] private int contactDamage = 1;
        [SerializeField] private float stompBounceHeight = 2.8f;

        private Rigidbody2D rb;
        private Collider2D col;
        private float timer;
        private bool isDead;
        private Transform player;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            col = GetComponent<Collider2D>();
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            timer = jumpInterval * Random.Range(0.4f, 1f);
        }

        private void Start()
        {
            var p = FindAnyObjectByType<Player>();
            if (p != null) player = p.transform;
        }

        private bool Grounded()
        {
            var b = col.bounds;
            return Physics2D.BoxCast(b.center, new Vector2(b.size.x * 0.8f, 0.05f), 0f, Vector2.down, b.extents.y + 0.06f, groundLayer);
        }

        private void FixedUpdate()
        {
            if (isDead) return;
            bool grounded = Grounded();
            Vector2 v = rb.GetVelocity();
            if (grounded && v.y <= 0.01f)
            {
                v.x = Mathf.MoveTowards(v.x, 0f, 30f * Time.fixedDeltaTime);
                rb.SetVelocity(v);
                if (spriteRenderer != null) spriteRenderer.sprite = idleSprite;

                timer -= Time.fixedDeltaTime;
                if (timer <= 0f && player != null && Vector2.Distance(player.position, transform.position) < detectRange)
                {
                    timer = jumpInterval;
                    float dir = Mathf.Sign(player.position.x - transform.position.x);
                    float g = Physics2D.gravity.y * rb.gravityScale;
                    float vy = Mathf.Sqrt(-2f * g * jumpHeight);
                    float airTime = 2f * vy / -g;
                    rb.SetVelocity(new Vector2(dir * jumpDistance / airTime, vy));
                    if (spriteRenderer != null) spriteRenderer.flipX = dir > 0f;
                }
            }
            else if (spriteRenderer != null) spriteRenderer.sprite = jumpSprite;
        }

        private void OnCollisionEnter2D(Collision2D c) => Contact(c.collider);
        private void OnCollisionStay2D(Collision2D c) => Contact(c.collider);

        private void Contact(Collider2D other)
        {
            if (isDead) return;
            if (EnemyContact.Resolve(other, col, true, contactDamage, stompBounceHeight)) Die();
        }

        public void Die()
        {
            if (isDead) return;
            isDead = true;
            col.enabled = false;
            rb.simulated = false;
            AudioManager.Play(Sfx.Stomp);
            CameraFollow2D.Shake(0.1f, 0.12f);
            Fx.Burst(transform.position, new Color(0.4f, 0.85f, 0.4f), 12, 4.5f, 0.45f, 0.15f, 8f);
            if (spriteRenderer != null && deadSprite != null) spriteRenderer.sprite = deadSprite;
            Destroy(gameObject, 0.6f);
        }
    }
}
