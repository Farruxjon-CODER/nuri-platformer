using Platformer.Core;
using UnityEngine;

namespace Platformer.Characters
{
    /// <summary>
    /// Pixel-art kadrlar bilan animatsiya (Animator'siz): turish, yugurish, sakrash, tushish,
    /// devorda sirpanish, dash, zarar. Sakrash/qo'nishda "squash &amp; stretch".
    /// SpriteRenderer bola obyektda (Visual) bo'lishi kerak, pivot — oyoq ostida.
    /// </summary>
    public class PlayerAnimator : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private PlayerController controller;

        [Header("Kadrlar")]
        [SerializeField] private Sprite[] idle = new Sprite[0];
        [SerializeField] private Sprite[] run = new Sprite[0];
        [SerializeField] private Sprite jump;
        [SerializeField] private Sprite fall;
        [SerializeField] private Sprite wallSlide;
        [SerializeField] private Sprite dash;
        [SerializeField] private Sprite hurt;

        [SerializeField] private float idleFps = 2.5f;
        [SerializeField] private float runFps = 12f;
        [SerializeField] private float squashRecovery = 12f;

        private Transform visual;
        private float animTime;
        private Vector2 scale = Vector2.one;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (controller == null) controller = GetComponentInParent<PlayerController>();
            if (spriteRenderer != null && spriteRenderer.transform != transform) visual = spriteRenderer.transform;
        }

        private void OnEnable()
        {
            if (controller == null) return;
            controller.Jumped += OnJumped;
            controller.Landed += OnLanded;
            controller.Dashed += OnDashed;
        }

        private void OnDisable()
        {
            if (controller == null) return;
            controller.Jumped -= OnJumped;
            controller.Landed -= OnLanded;
            controller.Dashed -= OnDashed;
        }

        private void OnJumped() => scale = new Vector2(0.75f, 1.3f);
        private void OnLanded() => scale = new Vector2(1.3f, 0.75f);
        private void OnDashed() => scale = new Vector2(1.35f, 0.8f);

        private void LateUpdate()
        {
            if (controller == null || spriteRenderer == null) return;

            int facing = controller.IsWallSliding ? -controller.WallDirection : controller.FacingDirection;
            spriteRenderer.flipX = facing < 0;

            animTime += Time.deltaTime;
            Sprite s = PickSprite();
            if (s != null) spriteRenderer.sprite = s;

            if (visual != null)
            {
                scale = Vector2.Lerp(scale, Vector2.one, squashRecovery * Time.deltaTime);
                visual.localScale = new Vector3(scale.x, scale.y, 1f);
            }
        }

        private Sprite PickSprite()
        {
            Vector2 v = controller.Velocity;
            if (controller.IsStunned && hurt != null) return hurt;
            if (controller.IsDashing && dash != null) return dash;
            if (controller.IsWallSliding && wallSlide != null) return wallSlide;
            if (!controller.IsGrounded) return v.y > 0.5f ? jump : fall;

            if (Mathf.Abs(v.x) > 0.6f && run.Length > 0)
            {
                float speedK = Mathf.Clamp(Mathf.Abs(v.x) / 8f, 0.5f, 1.3f);
                return run[(int)(animTime * runFps * speedK) % run.Length];
            }
            return idle.Length > 0 ? idle[(int)(animTime * idleFps) % idle.Length] : null;
        }
    }
}
