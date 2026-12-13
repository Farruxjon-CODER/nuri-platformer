using UnityEngine;

namespace Platformer.Core
{
    /// <summary>
    /// Platformaga oid umumiy sozlamalar: telefonda 60 FPS, ekran o'chmasin, faqat landscape.
    /// </summary>
    public static class Platform
    {
        /// <summary>Android/iOS da true. Muharrirda sinash uchun: "-mobile" buyrug'i yoki PlayerPrefs "ForceMobile"=1.</summary>
        public static bool IsMobile =>
            Application.isMobilePlatform ||
            System.Environment.CommandLine.Contains("-mobile") ||
            PlayerPrefs.GetInt("ForceMobile", 0) == 1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init()
        {
            if (!Application.isMobilePlatform) return;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.orientation = ScreenOrientation.AutoRotation;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
        }
    }
}
