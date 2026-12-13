using Platformer.CameraSystem;
using Platformer.Characters;
using Platformer.Core;
using UnityEngine;

namespace Platformer.Enemies
{
    /// <summary>
    /// Oddiy patrul dushman: platforma chetiga yoki devorga yetganda orqaga buriladi.
    /// O'yinchiga yon tomondan tegsa zarar beradi; o'yinchi ustidan sakrasa — o'ladi.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class PatrolEnemy : MonoBehaviour
    {
        [Header("Harakat")]
        [SerializeField] private float speed = 2f;
        [SerializeField] private bool startFacingRight = false;
        [SerializeField] private LayerMask groundLayer;
        [Tooltip("Chetni tekshirish nuqtasi markazdan qancha oldinda")]
        [SerializeField] private float edgeCheckOffset = 0.5f;
        [SerializeField] private float edgeCheckDistance = 0.6f;
        [SerializeField] private float wallCheckDistance = 0.55f;

        [Header("Jang")]
        [SerializeField, Min(1)] private int contactDamage = 1;
        [SerializeField] private bool canBeStomped = true;
        public bool CanBeStomped => canBeStomped;
        [SerializeField] private float stompBounceHeight = 2.5f;

        [Header("Vizual")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Animator animator;
        [SerializeField] private float destroyDelay = 0.4f;
        [Tooltip("Ezilgandagi kadr (ixtiyoriy)")]
        [SerializeField] private Sprite deadSprite;

        private static readonly int DieHash = Animator.StringToHash("Die");

        private Rigidbody2D rb;
        private Collider2D col;
        private int direction;
        private bool isDead;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            col = GetComponent<Collider2D>();
            rb.freezeRotation = true;
            direction = startFacingRight ? 1 : -1;
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
        }

        private void FixedUpdate()
        {
            if (isDead) return;

            Vector2 pos = rb.position;
            Vector2 edgeOrigin = pos + new Vector2(direction * edgeCheckOffset, 0f);
            bool groundAhead = Physics2D.Raycast(edgeOrigin, Vector2.down, edgeCheckDistance, groundLayer);
            bool wallAhead = Physics2D.Raycast(pos, new Vector2(direction, 0f), wallCheckDistance, groundLayer);

            if (!groundAhead || wallAhead) Flip();

            Vector2 v = rb.GetVelocity();
            v.x = direction * speed;
            rb.SetVelocity(v);
        }

        private void Flip()
        {
            direction = -direction;
            if (spriteRenderer != null) spriteRenderer.flipX = direction > 0;
        }

        private void OnCollisionEnter2D(Collision2D collision) => HandlePlayerContact(collision.collider);
        private void OnCollisionStay2D(Collision2D collision) => HandlePlayerContact(collision.collider);

        private void HandlePlayerContact(Collider2D other)
        {
            if (isDead || !Player.TryGetFromCollider(other, out var player)) return;

            bool playerAbove = other.bounds.min.y >= col.bounds.center.y;
            bool playerFalling = player.Controller.Velocity.y <= 0.5f;

            if (canBeStomped && playerAbove && playerFalling)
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
            rb.SetVelocity(Vector2.zero);
            rb.simulated = false;

            AudioManager.Play(Sfx.Stomp);
            CameraFollow2D.Shake(0.1f, 0.12f);
            Fx.Burst(transform.position, new Color(0.95f, 0.35f, 0.3f), 12, 4.5f, 0.45f, 0.15f, 8f);

            if (animator != null) animator.SetTrigger(DieHash);
            else if (deadSprite != null && spriteRenderer != null)
            {
                var flip = GetComponent<SpriteFlipbook>();
                if (flip != null) flip.enabled = false;
                spriteRenderer.sprite = deadSprite;
            }
            else transform.localScale = new Vector3(transform.localScale.x, transform.localScale.y * 0.3f, 1f); // "yassilanish"

            Destroy(gameObject, destroyDelay);
        }

        private void OnDrawGizmosSelected()
        {
            int dir = Application.isPlaying ? direction : (startFacingRight ? 1 : -1);
            Vector3 pos = transform.position;
            Vector3 edgeOrigin = pos + new Vector3(dir * edgeCheckOffset, 0f);
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(edgeOrigin, edgeOrigin + Vector3.down * edgeCheckDistance);
            Gizmos.color = Color.magenta;
            Gizmos.DrawLine(pos, pos + new Vector3(dir * wallCheckDistance, 0f));
        }
    }
}
