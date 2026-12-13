using Platformer.Core;
using Platformer.Level;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Platformer.UI
{
    /// <summary>Hayotlar tugaganda "O'YIN TUGADI" ekranini ko'rsatadi.</summary>
    public class GameOverScreen : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button menuButton;

        private LevelManager level;

        private void Awake()
        {
            if (retryButton != null) retryButton.onClick.AddListener(SceneLoader.ReloadCurrent);
            if (menuButton != null) menuButton.onClick.AddListener(SceneLoader.LoadMainMenu);
            if (panel != null) panel.SetActive(false);
        }

        private void Start()
        {
            level = LevelManager.Instance;
            if (level != null) level.GameOver += Show;
        }

        private void OnDestroy()
        {
            if (level != null) level.GameOver -= Show;
        }

        private void Show()
        {
            if (panel != null) panel.SetActive(true);
            if (EventSystem.current != null && retryButton != null)
                EventSystem.current.SetSelectedGameObject(retryButton.gameObject);
        }
    }
}
