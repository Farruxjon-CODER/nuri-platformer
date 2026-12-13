using Platformer.Core;
using Platformer.Level;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Platformer.UI
{
    /// <summary>
    /// Ekrandagi ma'lumotlar: yuraklar (jon), tangalar, hayotlar va "Level tugadi" paneli.
    /// Canvas ichidagi obyektga qo'shiladi.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        [Header("Jon (yuraklar)")]
        [SerializeField] private Image[] hearts;
        [SerializeField] private Sprite fullHeart;
        [SerializeField] private Sprite emptyHeart;

        [Header("Matnlar")]
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private TMP_Text livesText;
        [SerializeField] private TMP_Text timerText;
        [Tooltip("Level tugaganda natijalar yoziladigan matn (panel ichida)")]
        [SerializeField] private TMP_Text resultsText;

        [Header("Panellar")]
        [SerializeField] private GameObject levelCompletePanel;

        private LevelManager level;
        private Health playerHealth;

        private void Start()
        {
            level = LevelManager.Instance;
            if (level == null)
            {
                Debug.LogError("HUD: sahnada LevelManager yo'q!", this);
                return;
            }

            level.CoinsChanged += UpdateCoins;
            level.LivesChanged += UpdateLives;
            level.LevelCompleted += ShowLevelComplete;

            if (level.Player != null)
            {
                playerHealth = level.Player.Health;
                playerHealth.Changed += UpdateHearts;
                UpdateHearts(playerHealth.Current, playerHealth.Max);
            }

            UpdateCoins(level.Coins);
            UpdateLives(level.Lives);
            if (levelCompletePanel != null) levelCompletePanel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (level != null)
            {
                level.CoinsChanged -= UpdateCoins;
                level.LivesChanged -= UpdateLives;
                level.LevelCompleted -= ShowLevelComplete;
            }
            if (playerHealth != null) playerHealth.Changed -= UpdateHearts;
        }

        private void Update()
        {
            if (timerText != null && level != null) timerText.text = SaveSystem.FormatTime(level.ElapsedTime);
        }

        private void UpdateHearts(int current, int max)
        {
            for (int i = 0; i < hearts.Length; i++)
            {
                if (hearts[i] == null) continue;
                hearts[i].gameObject.SetActive(i < max);
                hearts[i].sprite = i < current ? fullHeart : emptyHeart;
            }
        }

        private void UpdateCoins(int coins)
        {
            if (coinsText != null) coinsText.text = $"× {coins}";
        }

        private void UpdateLives(int lives)
        {
            if (livesText != null) livesText.text = $"Hayot: {Mathf.Max(0, lives)}";
        }

        private void ShowLevelComplete()
        {
            if (levelCompletePanel != null) levelCompletePanel.SetActive(true);
            if (resultsText == null || level == null) return;
            string record = level.NewRecord ? "   <color=#FACC15>YANGI REKORD!</color>" : "";
            resultsText.text =
                $"Vaqt: {SaveSystem.FormatTime(level.ElapsedTime)}{record}\n" +
                $"Tangalar: {level.Coins} / {level.TotalCoins}\n" +
                $"Yiqilishlar: {level.Deaths}";
        }
    }
}
