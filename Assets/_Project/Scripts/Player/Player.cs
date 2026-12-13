using System.Collections;
using Platformer.Core;
using UnityEngine;

namespace Platformer.Characters
{
    /// <summary>
    /// O'yinchining "markazi": komponentlarni bog'laydi, zarar va o'limga javob beradi,
    /// respawn qiladi. Boshqa skriptlar o'yinchini aynan shu komponent orqali taniydi.
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(PlayerInputReader), typeof(Health))]
    public class Player : MonoBehaviour
    {
        [Header("Zarar olganda")]
        [SerializeField] private Vector2 knockbackVelocity = new(6f, 8f);
        [SerializeField] private float stunDuration = 0.25f;

        [Header("Daxlsizlikda miltillash")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private float blinkInterval = 0.1f;

        private Rigidbody2D rb;
        private Collider2D[] colliders;
        private Coroutine blinkRoutine;

        public PlayerController Controller { get; private set; }
        public PlayerInputReader Input { get; private set; }
        public Health Health { get; private set; }

        private void Awake()
        {
            Controller = GetComponent<PlayerController>();
            Input = GetComponent<PlayerInputReader>();
            Health = GetComponent<Health>();
            rb = GetComponent<Rigidbody2D>();
            colliders = GetComponentsInChildren<Collider2D>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        private void OnEnable()
        {
            Health.Damaged += HandleDamaged;
            Health.Died += HandleDied;
        }

        private void OnDisable()
        {
            Health.Damaged -= HandleDamaged;
            Health.Died -= HandleDied;
        }

        private void HandleDamaged(int amount, Vector2 sourcePosition)
        {
            if (Health.IsDead) return;

            float dir = Mathf.Sign(transform.position.x - sourcePosition.x);
            if (dir == 0f) dir = -Controller.FacingDirection;
            Controller.ApplyKnockback(new Vector2(dir * knockbackVelocity.x, knockbackVelocity.y), stunDuration);

            if (blinkRoutine != null) StopCoroutine(blinkRoutine);
            blinkRoutine = StartCoroutine(BlinkWhileInvincible());
        }

        private void HandleDied()
        {
            Input.InputEnabled = false;
            Controller.ResetMotion();
            Controller.enabled = false;
            rb.simulated = false;
            // LevelManager ham Health.Died ga obuna — respawn'ni u boshqaradi.
        }

        public void Respawn(Vector3 position)
        {
            if (blinkRoutine != null) StopCoroutine(blinkRoutine);
            if (spriteRenderer != null) spriteRenderer.enabled = true;

            transform.position = position;
            rb.simulated = true;
            Controller.enabled = true;
            Controller.ResetMotion();
            Health.ResetHealth();
            Input.InputEnabled = true;
        }

        public void SetControlEnabled(bool value)
        {
            Input.InputEnabled = value;
        }

        private IEnumerator BlinkWhileInvincible()
        {
            if (spriteRenderer == null) yield break;
            var wait = new WaitForSeconds(blinkInterval);
            while (Health.IsInvincible && !Health.IsDead)
            {
                spriteRenderer.enabled = !spriteRenderer.enabled;
                yield return wait;
            }
            spriteRenderer.enabled = !Health.IsDead;
            blinkRoutine = null;
        }

        /// <summary>Boshqa obyektning collider'idan Player'ni topish (bola obyektlar bo'lsa ham).</summary>
        public static bool TryGetFromCollider(Collider2D col, out Player player)
        {
            player = null;
            if (col == null) return false;
            if (col.attachedRigidbody != null && col.attachedRigidbody.TryGetComponent(out player)) return true;
            player = col.GetComponentInParent<Player>();
            return player != null;
        }
    }
}
