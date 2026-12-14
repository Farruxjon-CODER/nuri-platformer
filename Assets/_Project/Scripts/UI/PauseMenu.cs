using Platformer.Core;
using Platformer.Level;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Platformer.UI
{
    /// <summary>
    /// Pauza: Esc / P (gamepad: Start). Vaqtni to'xtatadi, o'yinchi boshqaruvini o'chiradi.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button menuButton;

        public bool IsPaused { get; private set; }

        private void Awake()
        {
            if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
            if (restartButton != null) restartButton.onClick.AddListener(SceneLoader.ReloadCurrent);
            if (menuButton != null) menuButton.onClick.AddListener(SceneLoader.LoadMainMenu);
            if (panel != null) panel.SetActive(false);
        }

        private void Update()
        {
#if UNITY_WEBGL
            // Telefon brauzerida ekranni qulflab bo'lmaydi: telefon tik burilsa o'yin to'xtaydi
            if (!IsPaused && Platform.IsMobile && Screen.height > Screen.width) { Pause(); return; }
#endif
            if (!PausePressed()) return;
            if (IsPaused) Resume();
            else Pause();
        }

        private static bool PausePressed()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var gp = Gamepad.current;
            return (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame)) ||
                   (gp != null && gp.startButton.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
#endif
        }

        public void Pause()
        {
            var level = LevelManager.Instance;
            if (level != null && (level.IsFinished || level.IsGameOver)) return;

            IsPaused = true;
            Time.timeScale = 0f;
            if (panel != null) panel.SetActive(true);
            if (level != null && level.Player != null) level.Player.SetControlEnabled(false);
            if (EventSystem.current != null && resumeButton != null)
                EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
        }

        public void Resume()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            if (panel != null) panel.SetActive(false);

            var level = LevelManager.Instance;
            if (level != null && level.Player != null && !level.Player.Health.IsDead && !level.IsFinished)
                level.Player.SetControlEnabled(true);
        }

        // Boshqa ilovaga yoki boshqa tabga o'tilganda o'yin to'xtab tursin
        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && !IsPaused && Platform.IsMobile) Pause();
        }

        private void OnDestroy()
        {
            if (IsPaused) Time.timeScale = 1f;
        }
    }
}
