using Platformer.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Platformer.UI
{
    /// <summary>
    /// Bosh menyu: O'ynash (birinchi o'tilmagan level), level tanlash (oldingisi o'tilgan bo'lsa ochiq),
    /// progressni tozalash, chiqish.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] private string[] levelScenes = { "Level_01", "Level_02", "Level_03", "Level_04", "Level_05", "Level_06" };

        [Header("Panellar")]
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject levelSelectPanel;

        [Header("Asosiy panel")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button levelsButton;
        [SerializeField] private Button resetButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private TMP_Text infoText;

        [Header("Level tanlash")]
        [SerializeField] private Button[] levelButtons;
        [SerializeField] private Button backButton;

        private void Awake()
        {
            Time.timeScale = 1f;
            playButton.onClick.AddListener(Play);
            levelsButton.onClick.AddListener(ShowLevelSelect);
            resetButton.onClick.AddListener(ResetProgress);
            quitButton.onClick.AddListener(Quit);
#if UNITY_WEBGL || UNITY_IOS
            // Brauzerda va iOS'da ilovani yopib bo'lmaydi (Apple esa bunday tugmani rad etadi)
            quitButton.gameObject.SetActive(false);
#endif
            backButton.onClick.AddListener(ShowMain);

            for (int i = 0; i < levelButtons.Length; i++)
            {
                int index = i; // closure uchun nusxa
                levelButtons[i].onClick.AddListener(() => LoadLevel(index));
            }
        }

        private void Start() => ShowMain();

        public bool IsUnlocked(int index) => index == 0 || SaveSystem.IsLevelCompleted(levelScenes[index - 1]);

        private void Play()
        {
            for (int i = 0; i < levelScenes.Length; i++)
            {
                if (!SaveSystem.IsLevelCompleted(levelScenes[i]))
                {
                    SceneLoader.Load(levelScenes[i]);
                    return;
                }
            }
            SceneLoader.Load(levelScenes[0]); // hammasi o'tilgan — boshidan
        }

        private void LoadLevel(int index)
        {
            if (index < levelScenes.Length && IsUnlocked(index)) SceneLoader.Load(levelScenes[index]);
        }

        private void ShowMain()
        {
            mainPanel.SetActive(true);
            levelSelectPanel.SetActive(false);
            RefreshInfo();
            Select(playButton);
        }

        private void ShowLevelSelect()
        {
            mainPanel.SetActive(false);
            levelSelectPanel.SetActive(true);

            Button first = backButton;
            for (int i = 0; i < levelButtons.Length; i++)
            {
                bool exists = i < levelScenes.Length;
                levelButtons[i].gameObject.SetActive(exists);
                if (!exists) continue;

                bool unlocked = IsUnlocked(i);
                bool completed = SaveSystem.IsLevelCompleted(levelScenes[i]);
                levelButtons[i].interactable = unlocked;

                var label = levelButtons[i].GetComponentInChildren<TMP_Text>();
                if (label != null)
                {
                    var rec = SaveSystem.GetRecord(levelScenes[i]);
                    string extra = !unlocked ? "   (yopiq)"
                        : completed && rec != null ? $"   {SaveSystem.FormatTime(rec.bestTime)}   {rec.bestCoins}/{rec.coinsInLevel}"
                        : completed ? "   (o'tildi)" : "";
                    label.text = $"LEVEL {i + 1}{extra}";
                }

                if (unlocked && first == backButton) first = levelButtons[i];
            }
            Select(first);
        }

        private void ResetProgress()
        {
            SaveSystem.ResetProgress();
            RefreshInfo();
        }

        private void RefreshInfo()
        {
            if (infoText == null) return;
            int done = 0;
            foreach (var s in levelScenes) if (SaveSystem.IsLevelCompleted(s)) done++;
            infoText.text = done == levelScenes.Length
                ? $"<color=#4ADE80>Barcha levellar o'tildi! Tabriklaymiz!</color>    Tangalar: {SaveSystem.Data.totalCoins}"
                : $"Levellar: {done}/{levelScenes.Length}    Tangalar: {SaveSystem.Data.totalCoins}";
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private static void Select(Button button)
        {
            if (EventSystem.current != null && button != null)
                EventSystem.current.SetSelectedGameObject(button.gameObject);
        }
    }
}
