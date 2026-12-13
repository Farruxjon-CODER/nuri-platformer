using Platformer.CameraSystem;
using Platformer.Characters;
using Platformer.Core;
using UnityEngine;

namespace Platformer.Enemies
{
    /// <summary>
    /// O'q otuvchi o'simlik: joyida turadi, o'yinchi yaqin bo'lsa uning tomoniga urug' otadi.
    /// Ustidan sakrab yengiladi, urug'lardan sakrab yoki dash bilan qochish kerak.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ShooterEnemy : MonoBehaviour
    {
        [SerializeField] private float fireInterval = 2.2f;
        [SerializeField] private float range = 11f;
        [SerializeField] private float projectileSpeed = 6f;
        [SerializeField] private Vector2 muzzleOffset = new(0.45f, 0.1f);
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite idleSprite, shootSprite, deadSprite, projectileSprite;
        [SerializeField] private Color projectileGlow = new(1f, 0.6f, 0.2f);
        [SerializeField, Min(1)] private int contactDamage = 1;
        [SerializeField] private float stompBounceHeight = 3f;

        private Collider2D col;
        private float timer;
        private bool isDead;
        private Transform player;

        private void Awake()
        {
            col = GetComponent<Collider2D>();
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            timer = fireInterval * Random.Range(0.5f, 1f);
        }

        private void Start()
        {
            var p = FindAnyObjectByType<Player>();
            if (p != null) player = p.transform;
        }

        private void Update()
        {
            if (isDead || player == null) return;
            float dx = player.position.x - transform.position.x;
            if (spriteRenderer != null) spriteRenderer.flipX = dx > 0f;

            timer -= Time.deltaTime;
            if (timer < 0.25f && spriteRenderer != null) spriteRenderer.sprite = shootSprite; // otishdan oldin ogohlantirish
            if (timer > 0f) return;
            timer = fireInterval;
            if (spriteRenderer != null) spriteRenderer.sprite = idleSprite;
            if (Mathf.Abs(dx) > range || Mathf.Abs(player.position.y - transform.position.y) > 4f) return;

            float dir = Mathf.Sign(dx);
            var pos = (Vector2)transform.position + new Vector2(muzzleOffset.x * dir, muzzleOffset.y);
            Projectile.Spawn(pos, new Vector2(dir * projectileSpeed, 0f), projectileSprite, gameObject.layer);
        }

        private void OnTriggerEnter2D(Collider2D other) => Contact(other);
        private void OnTriggerStay2D(Collider2D other) => Contact(other);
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
            AudioManager.Play(Sfx.Stomp);
            CameraFollow2D.Shake(0.1f, 0.12f);
            Fx.Burst(transform.position, new Color(0.5f, 0.8f, 0.3f), 14, 4.5f, 0.5f, 0.15f, 8f);
            if (spriteRenderer != null && deadSprite != null) spriteRenderer.sprite = deadSprite;
            Destroy(gameObject, 0.6f);
        }
    }
}
