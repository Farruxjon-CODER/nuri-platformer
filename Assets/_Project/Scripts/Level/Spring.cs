using Platformer.Characters;
using Platformer.Core;
using UnityEngine;

namespace Platformer.Level
{
    /// <summary>Prujina: o'yinchini balandga otadi. Collider2D — trigger (prujinaning yuqori qismi).</summary>
    [RequireComponent(typeof(Collider2D))]
    public class Spring : MonoBehaviour
    {
        [SerializeField] private float bounceHeight = 8f;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite idleSprite;
        [SerializeField] private Sprite compressedSprite;

        private float cooldownUntil;
        private float restoreAt;

        private void Awake()
        {
            GetComponent<Collider2D>().isTrigger = true;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void OnTriggerEnter2D(Collider2D other) => TryLaunch(other);
        private void OnTriggerStay2D(Collider2D other) => TryLaunch(other);

        private void TryLaunch(Collider2D other)
        {
            if (Time.time < cooldownUntil || !Player.TryGetFromCollider(other, out var player)) return;
            if (player.Health.IsDead || player.Controller.Velocity.y > 1f) return;

            cooldownUntil = Time.time + 0.25f;
            player.Controller.Bounce(bounceHeight);

            AudioManager.Play(Sfx.Spring, 0.9f, 0.02f);
            Fx.Burst((Vector2)transform.position + Vector2.up * 0.3f, new Color(1f, 0.95f, 0.6f), 8, 3f, 0.3f, 0.12f, 4f, 90f, 120f);
            if (spriteRenderer != null && compressedSprite != null)
            {
                spriteRenderer.sprite = compressedSprite;
                restoreAt = Time.time + 0.18f;
            }
        }

        private void Update()
        {
            if (restoreAt > 0f && Time.time >= restoreAt)
            {
                restoreAt = 0f;
                if (spriteRenderer != null && idleSprite != null) spriteRenderer.sprite = idleSprite;
            }
        }
    }
}
