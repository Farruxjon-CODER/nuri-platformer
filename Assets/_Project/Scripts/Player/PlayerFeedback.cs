using Platformer.CameraSystem;
using Platformer.Core;
using UnityEngine;

namespace Platformer.Characters
{
    /// <summary>
    /// O'yinchi harakatlariga "jon" beradi: ovozlar, chang, dash izi, kamera silkinishi.
    /// O'yin mantiqiga ta'sir qilmaydi — faqat effektlar.
    /// </summary>
    [RequireComponent(typeof(Player))]
    public class PlayerFeedback : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Color dashGhostColor = new(0.45f, 0.85f, 1f, 0.6f);
        [SerializeField] private Color hurtColor = new(1f, 0.35f, 0.3f, 1f);

        private Player player;
        private PlayerController controller;
        private float airMinVelocityY;
        private float ghostTimer;
        private float slideDustTimer;

        private Vector2 Feet => (Vector2)transform.position + Vector2.down * 0.48f;

        private void Awake()
        {
            player = GetComponent<Player>();
            controller = GetComponent<PlayerController>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        private void OnEnable()
        {
            controller.Jumped += OnJumped;
            controller.AirJumped += OnAirJumped;
            controller.WallJumped += OnWallJumped;
            controller.Landed += OnLanded;
            controller.Dashed += OnDashed;
            player.Health.Damaged += OnDamaged;
            player.Health.Died += OnDied;
        }

        private void OnDisable()
        {
            controller.Jumped -= OnJumped;
            controller.AirJumped -= OnAirJumped;
            controller.WallJumped -= OnWallJumped;
            controller.Landed -= OnLanded;
            controller.Dashed -= OnDashed;
            player.Health.Damaged -= OnDamaged;
            player.Health.Died -= OnDied;
        }

        private void FixedUpdate()
        {
            if (controller.IsGrounded) return;
            airMinVelocityY = Mathf.Min(airMinVelocityY, controller.Velocity.y);
        }

        private void Update()
        {
            if (controller.IsDashing)
            {
                ghostTimer -= Time.deltaTime;
                if (ghostTimer <= 0f)
                {
                    ghostTimer = 0.03f;
                    Fx.Ghost(spriteRenderer, dashGhostColor);
                }
            }

            if (controller.IsWallSliding)
            {
                slideDustTimer -= Time.deltaTime;
                if (slideDustTimer <= 0f)
                {
                    slideDustTimer = 0.08f;
                    var side = (Vector2)transform.position + new Vector2(controller.WallDirection * 0.38f, 0.2f);
                    Fx.Burst(side, new Color(0.9f, 0.85f, 0.75f, 0.8f), 1, 1f, 0.3f, 0.12f, -2f, 90f, 60f);
                }
            }
        }

        private void OnJumped()
        {
            if (controller.IsWallSliding) return;
            AudioManager.Play(Sfx.Jump, 0.7f);
            Fx.Dust(Feet, 5, 2f);
        }

        private void OnAirJumped()
        {
            AudioManager.Play(Sfx.AirJump, 0.7f);
            Fx.Burst(Feet, new Color(1f, 1f, 1f, 0.9f), 10, 3.5f, 0.3f, 0.12f, 0f, 270f, 140f);
        }

        private void OnWallJumped()
        {
            AudioManager.Play(Sfx.WallJump, 0.7f);
            var side = (Vector2)transform.position - new Vector2(controller.FacingDirection * 0.4f, 0f);
            Fx.Burst(side, new Color(0.92f, 0.88f, 0.8f, 0.9f), 6, 2.5f, 0.3f, 0.15f, 2f, controller.FacingDirection > 0 ? 0f : 180f, 120f);
        }

        private void OnLanded()
        {
            float impact = -airMinVelocityY;
            airMinVelocityY = 0f;
            if (impact < 4f) return;
            AudioManager.Play(Sfx.Land, Mathf.Clamp01(impact / 18f) + 0.2f);
            Fx.Dust(Feet, impact > 14f ? 10 : 5, Mathf.Clamp(impact * 0.2f, 1.5f, 4f));
            if (impact > 17f) CameraFollow2D.Shake(0.12f, 0.15f);
        }

        private void OnDashed()
        {
            AudioManager.Play(Sfx.Dash, 0.8f);
            CameraFollow2D.Shake(0.06f, 0.1f);
            ghostTimer = 0f;
        }

        private void OnDamaged(int amount, Vector2 source)
        {
            if (player.Health.IsDead) return;
            AudioManager.Play(Sfx.Hurt);
            CameraFollow2D.Shake(0.25f, 0.25f);
            Fx.Burst(transform.position, hurtColor, 10, 4f, 0.4f, 0.14f, 6f);
        }

        private void OnDied()
        {
            AudioManager.Play(Sfx.Death);
            CameraFollow2D.Shake(0.4f, 0.35f);
            Fx.Burst(transform.position, new Color(0.3f, 0.65f, 0.95f), 24, 7f, 0.7f, 0.18f, 10f);
            Fx.Burst(transform.position, new Color(1f, 0.7f, 0.2f), 10, 5f, 0.6f, 0.14f, 10f);
            if (spriteRenderer != null) spriteRenderer.enabled = false; // Respawn'da Player qayta yoqadi
        }
    }
}
