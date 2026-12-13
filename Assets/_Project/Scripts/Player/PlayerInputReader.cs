using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Platformer.Characters
{
    /// <summary>
    /// Klaviatura, gamepad va (keyinroq) mobil ekran tugmalaridan kiritishni o'qiydi.
    /// Boshqaruv: A/D yoki ←/→ — yurish; Space / W / ↑ — sakrash; Shift / X — dash.
    /// Gamepad: chap stik/D-pad — yurish; A (South) — sakrash; X (West) yoki RB — dash.
    /// </summary>
    [DefaultExecutionOrder(-100)] // boshqa skriptlardan oldin o'qilsin
    public class PlayerInputReader : MonoBehaviour
    {
        public float Horizontal { get; private set; }
        /// <summary>Faqat tugma bosilgan kadrda true.</summary>
        public bool JumpPressed { get; private set; }
        public bool JumpHeld { get; private set; }
        /// <summary>Faqat tugma bosilgan kadrda true.</summary>
        public bool DashPressed { get; private set; }

        /// <summary>O'lim, pauza, kat-sahna paytida boshqaruvni o'chirish uchun.</summary>
        public bool InputEnabled { get; set; } = true;

        // Mobil ekran tugmalari uchun (UI Button/EventTrigger'dan chaqiriladi)
        private float mobileHorizontal;
        private bool mobileJumpHeld;
        private bool mobileJumpPressedThisFrame;
        private bool mobileDashPressedThisFrame;

        public void SetMobileHorizontal(float value) => mobileHorizontal = Mathf.Clamp(value, -1f, 1f);
        public void MobileJumpDown() { mobileJumpHeld = true; mobileJumpPressedThisFrame = true; }
        public void MobileJumpUp() => mobileJumpHeld = false;
        public void MobileDash() => mobileDashPressedThisFrame = true;

        private void Update()
        {
            if (!InputEnabled)
            {
                Horizontal = 0f;
                JumpPressed = JumpHeld = DashPressed = false;
                mobileJumpPressedThisFrame = mobileDashPressedThisFrame = false;
                return;
            }

            float h = mobileHorizontal;
            bool jumpPressed = mobileJumpPressedThisFrame;
            bool jumpHeld = mobileJumpHeld;
            bool dashPressed = mobileDashPressedThisFrame;
            mobileJumpPressedThisFrame = mobileDashPressedThisFrame = false;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) h -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) h += 1f;
                jumpPressed |= kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame;
                jumpHeld |= kb.spaceKey.isPressed || kb.wKey.isPressed || kb.upArrowKey.isPressed;
                dashPressed |= kb.leftShiftKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame || kb.xKey.wasPressedThisFrame;
            }

            var gp = Gamepad.current;
            if (gp != null)
            {
                float stick = gp.leftStick.x.ReadValue();
                if (Mathf.Abs(stick) > 0.2f) h += stick;
                h += gp.dpad.x.ReadValue();
                jumpPressed |= gp.buttonSouth.wasPressedThisFrame;
                jumpHeld |= gp.buttonSouth.isPressed;
                dashPressed |= gp.buttonWest.wasPressedThisFrame || gp.rightShoulder.wasPressedThisFrame;
            }
#else
            h += Input.GetAxisRaw("Horizontal");
            jumpPressed |= Input.GetButtonDown("Jump");
            jumpHeld |= Input.GetButton("Jump");
            dashPressed |= Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.X);
#endif

            Horizontal = Mathf.Clamp(h, -1f, 1f);
            JumpPressed = jumpPressed;
            JumpHeld = jumpHeld;
            DashPressed = dashPressed;
        }
    }
}
