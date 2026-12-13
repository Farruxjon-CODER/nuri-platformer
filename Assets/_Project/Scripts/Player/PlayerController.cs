using System;
using Platformer.Core;
using Platformer.Level;
using UnityEngine;

namespace Platformer.Characters
{
    /// <summary>
    /// Platformer harakati: tezlanish/sekinlashish, aniq balandlikka sakrash,
    /// coyote time, jump buffer, o'zgaruvchan sakrash balandligi, tezroq tushish,
    /// double jump, devorda sirpanish va devordan sakrash, dash,
    /// harakatlanuvchi platformalarda turish.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(PlayerInputReader))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Yurish")]
        [SerializeField] private float moveSpeed = 8f;
        [SerializeField] private float acceleration = 70f;
        [SerializeField] private float deceleration = 80f;
        [Tooltip("Havoda boshqaruv kuchi (0 = umuman yo'q, 1 = yerdagidek)")]
        [SerializeField, Range(0f, 1f)] private float airControl = 0.65f;

        [Header("Sakrash")]
        [Tooltip("Sakrash balandligi (Unity birligida)")]
        [SerializeField] private float jumpHeight = 3.2f;
        [Tooltip("Platformadan tushib ketgandan keyin ham sakrash mumkin bo'lgan vaqt")]
        [SerializeField] private float coyoteTime = 0.1f;
        [Tooltip("Yerga tegishidan biroz oldin bosilgan sakrashni eslab qolish vaqti")]
        [SerializeField] private float jumpBufferTime = 0.12f;
        [Tooltip("Tugma erta qo'yib yuborilganda yuqoriga tezlik shu songa ko'paytiriladi")]
        [SerializeField, Range(0f, 1f)] private float jumpCutMultiplier = 0.5f;
        [SerializeField] private float fallGravityMultiplier = 1.8f;
        [SerializeField] private float maxFallSpeed = 20f;
        [Tooltip("1 = ikki marta sakrash (double jump), 0 = o'chirilgan")]
        [SerializeField, Min(0)] private int extraAirJumps = 1;

        [Header("Devor (wall slide / wall jump)")]
        [SerializeField] private bool canWallSlide = true;
        [SerializeField] private bool canWallJump = true;
        [Tooltip("Devorda sirpanishning maksimal tezligi")]
        [SerializeField] private float wallSlideSpeed = 3f;
        [Tooltip("Devordan sakrash tezligi: X — devordan uzoqlashish, Y — yuqoriga")]
        [SerializeField] private Vector2 wallJumpVelocity = new(8f, 12f);
        [Tooltip("Devordan sakragandan keyin gorizontal boshqaruv qancha vaqt bloklanadi")]
        [SerializeField] private float wallJumpLockTime = 0.15f;
        [SerializeField] private float wallCoyoteTime = 0.1f;
        [SerializeField] private float wallCheckDistance = 0.08f;

        [Header("Dash")]
        [SerializeField] private bool canDash = true;
        [SerializeField] private float dashSpeed = 20f;
        [SerializeField] private float dashDuration = 0.15f;
        [SerializeField] private float dashCooldown = 0.35f;
        [SerializeField] private float dashBufferTime = 0.1f;

        [Header("Yerni tekshirish")]
        [SerializeField] private Transform groundCheck;
        [SerializeField] private Vector2 groundCheckSize = new(0.6f, 0.1f);
        [SerializeField] private LayerMask groundLayer;

        private Rigidbody2D rb;
        private Collider2D bodyCollider;
        private PlayerInputReader input;
        private float baseGravity;

        private float coyoteCounter;
        private float jumpBufferCounter;
        private int airJumpsLeft;
        private bool isJumping;
        private bool jumpCutRequested;
        private float stunnedUntil;
        private Vector2 platformVelocity;

        private float wallCoyoteCounter;
        private int lastWallDirection;
        private float wallJumpLockUntil;

        private float dashBufferCounter;
        private bool dashAvailable = true;
        private float dashEndTime;
        private float nextDashTime;
        private int dashDirection = 1;

        public bool IsGrounded { get; private set; }
        public bool IsWallSliding { get; private set; }
        public bool IsDashing { get; private set; }
        /// <summary>-1 chap devor, 1 o'ng devor, 0 devor yo'q (faqat havoda).</summary>
        public int WallDirection { get; private set; }
        public int FacingDirection { get; private set; } = 1;
        public Vector2 Velocity => rb.GetVelocity();
        public bool IsStunned => Time.time < stunnedUntil;
        private bool HorizontalLocked => IsStunned || Time.time < wallJumpLockUntil;

        public event Action Jumped;
        public event Action Landed;
        public event Action WallJumped;
        /// <summary>Havoda qo'shimcha (double) sakrash.</summary>
        public event Action AirJumped;
        public event Action Dashed;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();
            input = GetComponent<PlayerInputReader>();
            baseGravity = rb.gravityScale;
            rb.freezeRotation = true;

            if (groundCheck == null)
                Debug.LogError($"{name}: PlayerController'da Ground Check belgilanmagan!", this);
        }

        private void Update()
        {
            if (input.JumpPressed) jumpBufferCounter = jumpBufferTime;
            else jumpBufferCounter -= Time.deltaTime;

            if (input.DashPressed) dashBufferCounter = dashBufferTime;
            else dashBufferCounter -= Time.deltaTime;

            if (isJumping && !input.JumpHeld && rb.GetVelocity().y > 0f)
                jumpCutRequested = true;

            if (!HorizontalLocked && !IsDashing)
            {
                if (input.Horizontal > 0.01f) FacingDirection = 1;
                else if (input.Horizontal < -0.01f) FacingDirection = -1;
            }
        }

        private void FixedUpdate()
        {
            UpdateGrounded();
            UpdateWalls();

            if (IsGrounded || WallDirection != 0) dashAvailable = true;

            // --- Dash davom etyapti: gravitatsiyasiz, to'g'ri chiziqda ---
            if (IsDashing)
            {
                if (Time.time >= dashEndTime) EndDash();
                else
                {
                    rb.SetVelocity(new Vector2(dashDirection * dashSpeed, 0f));
                    return;
                }
            }

            if (canDash && dashBufferCounter > 0f && dashAvailable && !IsStunned && Time.time >= nextDashTime)
            {
                StartDash();
                return;
            }

            Vector2 v = rb.GetVelocity();

            // --- Gorizontal harakat ---
            if (!HorizontalLocked)
            {
                float target = input.Horizontal * moveSpeed + platformVelocity.x;
                float rate = Mathf.Abs(input.Horizontal) > 0.01f ? acceleration : deceleration;
                if (!IsGrounded) rate *= airControl;
                v.x = Mathf.MoveTowards(v.x, target, rate * Time.fixedDeltaTime);
            }

            // --- Sakrash: yerdan → devordan → havodan ---
            if (jumpBufferCounter > 0f && !IsStunned)
            {
                if (coyoteCounter > 0f)
                {
                    DoJump(ref v, jumpHeight);
                }
                else if (canWallJump && wallCoyoteCounter > 0f)
                {
                    DoWallJump(ref v);
                }
                else if (airJumpsLeft > 0)
                {
                    airJumpsLeft--;
                    DoJump(ref v, jumpHeight);
                    AirJumped?.Invoke();
                }
            }

            if (jumpCutRequested)
            {
                if (v.y > 0f) v.y *= jumpCutMultiplier;
                jumpCutRequested = false;
                isJumping = false;
            }

            // --- Devorda sirpanish: havoda, devorga qarab bosib turilganda ---
            bool pushingIntoWall = WallDirection != 0 && Mathf.Abs(input.Horizontal) > 0.01f &&
                                   (int)Mathf.Sign(input.Horizontal) == WallDirection;
            IsWallSliding = canWallSlide && !IsGrounded && pushingIntoWall && v.y < 0f;
            if (IsWallSliding)
            {
                v.y = Mathf.Max(v.y, -wallSlideSpeed);
                airJumpsLeft = extraAirJumps;
            }

            // --- Gravitatsiya: tushishda og'irroq ---
            rb.gravityScale = v.y < 0f ? baseGravity * fallGravityMultiplier : baseGravity;
            v.y = Mathf.Max(v.y, -maxFallSpeed);

            rb.SetVelocity(v);
        }

        private void UpdateGrounded()
        {
            bool wasGrounded = IsGrounded;
            Collider2D groundCol = groundCheck != null
                ? Physics2D.OverlapBox(groundCheck.position, groundCheckSize, 0f, groundLayer)
                : null;

            // Yuqoriga sakrayotganda bir zumda "yerda" deb hisoblanmasin
            IsGrounded = groundCol != null && rb.GetVelocity().y <= 0.01f + platformVelocity.y;

            platformVelocity = Vector2.zero;
            if (IsGrounded && groundCol.attachedRigidbody != null &&
                groundCol.attachedRigidbody.TryGetComponent(out MovingPlatform platform))
            {
                platformVelocity = platform.Velocity;
            }

            if (IsGrounded)
            {
                coyoteCounter = coyoteTime;
                airJumpsLeft = extraAirJumps;
                isJumping = false;
                if (!wasGrounded) Landed?.Invoke();
            }
            else
            {
                coyoteCounter -= Time.fixedDeltaTime;
            }
        }

        private void UpdateWalls()
        {
            WallDirection = 0;
            if (!IsGrounded && bodyCollider != null)
            {
                Bounds b = bodyCollider.bounds;
                var size = new Vector2(wallCheckDistance, b.size.y * 0.6f);
                bool right = Physics2D.OverlapBox(new Vector2(b.max.x + wallCheckDistance * 0.5f, b.center.y), size, 0f, groundLayer);
                bool left = Physics2D.OverlapBox(new Vector2(b.min.x - wallCheckDistance * 0.5f, b.center.y), size, 0f, groundLayer);

                if (right && !left) WallDirection = 1;
                else if (left && !right) WallDirection = -1;
                else if (left && right) WallDirection = FacingDirection;
            }

            if (WallDirection != 0)
            {
                wallCoyoteCounter = wallCoyoteTime;
                lastWallDirection = WallDirection;
            }
            else
            {
                wallCoyoteCounter -= Time.fixedDeltaTime;
            }
        }

        private void DoJump(ref Vector2 v, float height, bool notify = true)
        {
            // v = sqrt(2 * g * h) — aniq "height" balandlikka ko'taradi
            float g = -Physics2D.gravity.y * baseGravity;
            v.y = Mathf.Sqrt(2f * g * height);

            jumpBufferCounter = 0f;
            coyoteCounter = 0f;
            isJumping = true;
            jumpCutRequested = false;
            IsGrounded = false;
            if (notify) Jumped?.Invoke();
        }

        private void DoWallJump(ref Vector2 v)
        {
            int away = -lastWallDirection;
            v = new Vector2(away * wallJumpVelocity.x, wallJumpVelocity.y);
            FacingDirection = away;
            wallJumpLockUntil = Time.time + wallJumpLockTime;

            jumpBufferCounter = 0f;
            wallCoyoteCounter = 0f;
            coyoteCounter = 0f;
            airJumpsLeft = extraAirJumps;
            isJumping = true;
            jumpCutRequested = false;
            WallJumped?.Invoke();
            Jumped?.Invoke();
        }

        private void StartDash()
        {
            IsDashing = true;
            dashAvailable = false;
            dashBufferCounter = 0f;
            dashDirection = Mathf.Abs(input.Horizontal) > 0.01f ? (int)Mathf.Sign(input.Horizontal) : FacingDirection;
            FacingDirection = dashDirection;
            dashEndTime = Time.time + dashDuration;
            nextDashTime = dashEndTime + dashCooldown;
            isJumping = false;
            jumpCutRequested = false;
            rb.gravityScale = 0f;
            rb.SetVelocity(new Vector2(dashDirection * dashSpeed, 0f));
            Dashed?.Invoke();
        }

        private void EndDash()
        {
            IsDashing = false;
            rb.gravityScale = baseGravity;
            Vector2 v = rb.GetVelocity();
            v.x = dashDirection * moveSpeed;
            rb.SetVelocity(v);
        }

        /// <summary>Dushman ustiga sakraganda yuqoriga irg'itish.</summary>
        public void Bounce(float height)
        {
            if (IsDashing) EndDash();
            Vector2 v = rb.GetVelocity();
            DoJump(ref v, height, notify: false);
            isJumping = false; // bounce balandligi tugma qo'yib yuborilsa ham kesilmaydi
            airJumpsLeft = extraAirJumps;
            dashAvailable = true;
            rb.SetVelocity(v);
        }

        /// <summary>Zarar olganda orqaga uloqtirish va qisqa vaqt boshqaruvni olib qo'yish.</summary>
        public void ApplyKnockback(Vector2 velocity, float stunDuration)
        {
            if (IsDashing) EndDash();
            rb.SetVelocity(velocity);
            stunnedUntil = Time.time + stunDuration;
            isJumping = false;
            jumpCutRequested = false;
        }

        public void ResetMotion()
        {
            rb.SetVelocity(Vector2.zero);
            rb.gravityScale = baseGravity;
            jumpBufferCounter = 0f;
            coyoteCounter = 0f;
            dashBufferCounter = 0f;
            wallCoyoteCounter = 0f;
            isJumping = false;
            jumpCutRequested = false;
            stunnedUntil = 0f;
            wallJumpLockUntil = 0f;
            platformVelocity = Vector2.zero;
            IsDashing = false;
            IsWallSliding = false;
            dashAvailable = true;
        }

        private void OnDrawGizmosSelected()
        {
            if (groundCheck != null)
            {
                Gizmos.color = IsGrounded ? Color.green : Color.red;
                Gizmos.DrawWireCube(groundCheck.position, groundCheckSize);
            }

            var col = bodyCollider != null ? bodyCollider : GetComponent<Collider2D>();
            if (col == null) return;
            Bounds b = col.bounds;
            var size = new Vector3(wallCheckDistance, b.size.y * 0.6f, 0f);
            Gizmos.color = WallDirection == 1 ? Color.green : Color.yellow;
            Gizmos.DrawWireCube(new Vector3(b.max.x + wallCheckDistance * 0.5f, b.center.y), size);
            Gizmos.color = WallDirection == -1 ? Color.green : Color.yellow;
            Gizmos.DrawWireCube(new Vector3(b.min.x - wallCheckDistance * 0.5f, b.center.y), size);
        }
    }
}
