using UnityEngine;
using UnityEngine.SceneManagement;

namespace Platformer.Core
{
    /// <summary>
    /// Sahnalar orasida o'tish. Har doim Time.timeScale'ni tiklaydi (pauzadan chiqib ketilganda ham).
    /// </summary>
    public static class SceneLoader
    {
        public const string MainMenuScene = "MainMenu";

        public static void Load(string sceneName)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }

        public static void Load(int buildIndex)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(buildIndex);
        }

        public static void ReloadCurrent() => Load(SceneManager.GetActiveScene().name);

        public static void LoadMainMenu()
        {
            if (Application.CanStreamedLevelBeLoaded(MainMenuScene)) Load(MainMenuScene);
            else ReloadCurrent();
        }

        public static bool TryLoadNextInBuild()
        {
            int next = SceneManager.GetActiveScene().buildIndex + 1;
            if (next <= 0 || next >= SceneManager.sceneCountInBuildSettings) return false;
            Load(next);
            return true;
        }
    }
}
