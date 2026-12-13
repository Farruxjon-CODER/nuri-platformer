using System;
using System.Collections.Generic;
using System.IO;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Platformer.Core
{
    [Serializable]
    public class LevelRecord
    {
        public string level;
        public float bestTime;
        public int bestCoins;
        public int coinsInLevel;
    }

    [Serializable]
    public class SaveData
    {
        public int totalCoins;
        public List<string> completedLevels = new();
        public List<LevelRecord> records = new();
    }

    /// <summary>
    /// O'yin progressini JSON ko'rinishida Application.persistentDataPath ga saqlaydi.
    /// Windows'da: %USERPROFILE%\AppData\LocalLow\&lt;Company&gt;\&lt;Product&gt;\save.json
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class SaveSystem
    {
        private const string FileName = "save.json";
        private static SaveData data;

        private static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        public static SaveData Data => data ??= Load();

        public static SaveData Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var loaded = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
                    if (loaded != null) return loaded;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Saqlangan fayl o'qilmadi, yangisi yaratiladi: {e.Message}");
            }
            return new SaveData();
        }

        public static void Save()
        {
            try
            {
                File.WriteAllText(FilePath, JsonUtility.ToJson(Data, prettyPrint: true));
            }
            catch (Exception e)
            {
                Debug.LogError($"Saqlashda xato: {e.Message}");
            }
        }

        public static void MarkLevelCompleted(string levelName)
        {
            if (!Data.completedLevels.Contains(levelName))
                Data.completedLevels.Add(levelName);
        }

        public static bool IsLevelCompleted(string levelName) => Data.completedLevels.Contains(levelName);

        public static LevelRecord GetRecord(string levelName)
        {
            Data.records ??= new List<LevelRecord>();
            return Data.records.Find(r => r.level == levelName);
        }

        /// <summary>Level natijasini yozadi. Yangi vaqt rekordi bo'lsa true qaytaradi.</summary>
        public static bool SubmitResult(string levelName, float time, int coins, int coinsInLevel)
        {
            var rec = GetRecord(levelName);
            if (rec == null)
            {
                Data.records.Add(new LevelRecord { level = levelName, bestTime = time, bestCoins = coins, coinsInLevel = coinsInLevel });
                return true;
            }
            rec.coinsInLevel = coinsInLevel;
            rec.bestCoins = Mathf.Max(rec.bestCoins, coins);
            if (time >= rec.bestTime) return false;
            rec.bestTime = time;
            return true;
        }

        /// <summary>0:42.3 ko'rinishida.</summary>
        public static string FormatTime(float seconds)
        {
            int m = (int)(seconds / 60f);
            return $"{m}:{seconds - m * 60f:00.0}";
        }

        public static void ResetProgress()
        {
            data = new SaveData();
            Save();
        }
    }
}
