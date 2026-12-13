using System;
using System.Collections;
using Platformer.Characters;
using Platformer.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Platformer.Level
{
    /// <summary>
    /// Har bir level sahnasida bittadan bo'ladi: tangalar, hayotlar, checkpoint,
    /// o'lim → respawn, Game Over, level tugashi va keyingi sahnaga o'tish.
    /// </summary>
    [AutoStaticsCleanup]
    public partial class LevelManager : MonoBehaviour
    {
        public static LevelManager Instance { get; private set; }

        [SerializeField] private Player player;
        [SerializeField, Min(1)] private int startingLives = 3;
        [SerializeField] private float respawnDelay = 1f;
        [Tooltip("Bo'sh qoldirilsa, Build Settings'dagi keyingi sahna yuklanadi; u ham bo'lmasa — bosh menyu")]
        [SerializeField] private string nextSceneName;
        [SerializeField] private float levelCompleteDelay = 3.5f;

        private Vector3 respawnPoint;

        public int Coins { get; private set; }
        public int Lives { get; private set; }
        public Player Player => player;
        public bool IsFinished { get; private set; }
        public bool IsGameOver { get; private set; }
        /// <summary>Leveldagi vaqt (pauza hisobga olinmaydi).</summary>
        public float ElapsedTime { get; private set; }
        public int TotalCoins { get; private set; }
        public int Deaths { get; private set; }
        /// <summary>Oxirgi natija yangi vaqt rekordimi.</summary>
        public bool NewRecord { get; private set; }

        public event Action<int> CoinsChanged;
        public event Action<int> LivesChanged;
        public event Action LevelCompleted;
        /// <summary>Hayotlar tugadi. Obunachi bo'lmasa level avtomatik qayta boshlanadi.</summary>
        public event Action GameOver;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("Sahnada ikkita LevelManager bor — ortiqchasi o'chirildi.", this);
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Time.timeScale = 1f;

            if (player == null) player = FindAnyObjectByType<Player>();
            Lives = startingLives;
        }

        private void Start()
        {
            if (player == null)
            {
                Debug.LogError("LevelManager: sahnada Player topilmadi!", this);
                return;
            }
            respawnPoint = player.transform.position;
            TotalCoins = FindObjectsByType<Coin>().Length;
            player.Health.Died += HandlePlayerDied;

            CoinsChanged?.Invoke(Coins);
            LivesChanged?.Invoke(Lives);
        }

        private void OnDestroy()
        {
            if (player != null) player.Health.Died -= HandlePlayerDied;
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!IsFinished && !IsGameOver) ElapsedTime += Time.deltaTime;
        }

        public void AddCoins(int amount)
        {
            Coins += amount;
            CoinsChanged?.Invoke(Coins);
        }

        public void SetCheckpoint(Vector3 position)
        {
            respawnPoint = position;
        }

        private void HandlePlayerDied()
        {
            if (IsFinished || IsGameOver) return;
            Deaths++;
            StartCoroutine(RespawnRoutine());
        }

        /// <summary>Qo'shimcha hayot (bonus yoki test uchun).</summary>
        public void AddLife()
        {
            Lives++;
            LivesChanged?.Invoke(Lives);
        }

        private IEnumerator RespawnRoutine()
        {
            Lives--;
            LivesChanged?.Invoke(Lives);

            yield return new WaitForSeconds(respawnDelay);

            if (Lives <= 0)
            {
                IsGameOver = true;
                AudioManager.Play(Sfx.GameOver, 1f, 0f);
                if (GameOver != null) GameOver.Invoke();
                else SceneLoader.ReloadCurrent();
                yield break;
            }

            player.Respawn(respawnPoint);
        }

        public void CompleteLevel()
        {
            if (IsFinished || IsGameOver) return;
            IsFinished = true;

            player.SetControlEnabled(false);

            string sceneName = SceneManager.GetActiveScene().name;
            SaveSystem.Data.totalCoins += Coins;
            SaveSystem.MarkLevelCompleted(sceneName);
            NewRecord = SaveSystem.SubmitResult(sceneName, ElapsedTime, Coins, TotalCoins);
            SaveSystem.Save();
            AudioManager.Play(Sfx.LevelComplete, 1f, 0f);

            LevelCompleted?.Invoke();
            StartCoroutine(LoadNextLevelRoutine());
        }

        private IEnumerator LoadNextLevelRoutine()
        {
            yield return new WaitForSecondsRealtime(levelCompleteDelay);

            if (!string.IsNullOrEmpty(nextSceneName)) SceneLoader.Load(nextSceneName);
            else if (!SceneLoader.TryLoadNextInBuild()) SceneLoader.LoadMainMenu();
        }
    }
}
