using Platformer.Characters;
using Platformer.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Platformer.UI
{
    /// <summary>
    /// Android (va sensorli ekranli kompyuter) uchun ekrandagi boshqaruv:
    /// chapda ← →, o'ngda SAKRASH va DASH, yuqorida PAUZA.
    /// Telefonda doim ko'rinadi; Windows'da yashirin, lekin ekranga barmoq tegsa avtomatik chiqadi.
    /// </summary>
    [AutoStaticsCleanup]
    public partial class TouchControls : MonoBehaviour
    {
        [SerializeField] private GameObject container;
        [SerializeField] private TouchButton[] buttons;
        [Tooltip("Telefonda yashiriladigan obyektlar (masalan, klaviatura bo'yicha yordam yozuvi)")]
        [SerializeField] private GameObject[] desktopOnly;

        public static TouchControls Instance { get; private set; }
        private static bool touchSeen;

        private PlayerInputReader reader;
        private PauseMenu pauseMenu;
        private TouchButton left, right;

        public bool Visible => container != null && container.activeSelf;
        /// <summary>Avtomatik test tugmalarni kod orqali bossa, himoya ularni bo'shatib yubormasin.</summary>
        public bool SimulatedInput { get; set; }

        private void Awake()
        {
            Instance = this;
            foreach (var b in buttons)
            {
                if (b == null) continue;
                b.Changed += OnButton;
                if (b.Type == TouchButton.Kind.Left) left = b;
                if (b.Type == TouchButton.Kind.Right) right = b;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            reader = FindAnyObjectByType<PlayerInputReader>();
            pauseMenu = FindAnyObjectByType<PauseMenu>();
            SetVisible(Platform.IsMobile || touchSeen);
        }

        private void Update()
        {
#if ENABLE_INPUT_SYSTEM
            if (!Visible && Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                touchSeen = true;
                SetVisible(true);
            }
#endif
            // Pauza yoki level tugaganda bosilib qolgan tugmalarni bo'shatamiz
            if (Time.timeScale == 0f) ReleaseAll();
#if ENABLE_INPUT_SYSTEM
            // Himoya: ekranda birorta barmoq yo'q va sichqoncha bosilmagan bo'lsa, "yopishib qolgan" tugmalar bo'shatiladi
            else if (!SimulatedInput && Visible)
            {
                bool anyTouch = false;
                if (Touchscreen.current != null)
                    foreach (var t in Touchscreen.current.touches)
                        if (t.press.isPressed) { anyTouch = true; break; }
                bool mouse = Mouse.current != null && Mouse.current.leftButton.isPressed;
                if (!anyTouch && !mouse) ReleaseAll();
            }
#endif
        }

        public void SetVisible(bool visible)
        {
            if (container != null) container.SetActive(visible);
            foreach (var go in desktopOnly)
                if (go != null) go.SetActive(!visible);
            if (!visible) ReleaseAll();
        }

        public void ReleaseAll()
        {
            foreach (var b in buttons)
                if (b != null) b.ReleaseAll();
        }

        /// <summary>Test va tashqi skriptlar uchun: tugmani dasturiy bosish/qo'yib yuborish.</summary>
        public TouchButton Get(TouchButton.Kind kind)
        {
            foreach (var b in buttons)
                if (b != null && b.Type == kind) return b;
            return null;
        }

        private void OnButton(TouchButton button, bool held)
        {
            if (reader == null) reader = FindAnyObjectByType<PlayerInputReader>();
            switch (button.Type)
            {
                case TouchButton.Kind.Left:
                case TouchButton.Kind.Right:
                    float h = (right != null && right.IsHeld ? 1f : 0f) - (left != null && left.IsHeld ? 1f : 0f);
                    if (reader != null) reader.SetMobileHorizontal(h);
                    break;
                case TouchButton.Kind.Jump:
                    if (reader == null) break;
                    if (held) reader.MobileJumpDown(); else reader.MobileJumpUp();
                    break;
                case TouchButton.Kind.Dash:
                    if (held && reader != null) reader.MobileDash();
                    break;
                case TouchButton.Kind.Pause:
                    if (!held) break;
                    if (pauseMenu == null) pauseMenu = FindAnyObjectByType<PauseMenu>();
                    if (pauseMenu != null && !pauseMenu.IsPaused) pauseMenu.Pause();
                    break;
            }
        }
    }
}
