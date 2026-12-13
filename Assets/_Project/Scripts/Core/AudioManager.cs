using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Platformer.Core
{
    public enum Sfx
    {
        Jump, AirJump, Land, Dash, Coin, Hurt, Stomp, Spring, Checkpoint,
        Heart, Crumble, LevelComplete, GameOver, Click, Death, WallJump,
    }

    /// <summary>
    /// Ovoz effektlari va fon musiqasi. O'yin boshlanishida Resources/AudioManager prefabidan
    /// avtomatik yaratiladi va sahnalar orasida yo'qolmaydi.
    /// Ishlatish: AudioManager.Play(Sfx.Jump);
    /// </summary>
    [AutoStaticsCleanup]
    public partial class AudioManager : MonoBehaviour
    {
        private const string MusicKey = "music_on";
        private const string SfxKey = "sfx_on";

        [Tooltip("Sfx enum tartibida")]
        [SerializeField] private AudioClip[] clips = new AudioClip[0];
        [SerializeField] private AudioClip music;
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.35f;
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.8f;
        [SerializeField, Min(1)] private int voices = 10;

        private static AudioManager instance;
        private AudioSource musicSource;
        private AudioSource[] sources;
        private int nextSource;

        public static AudioManager Instance
        {
            get
            {
                if (instance == null) Boot();
                return instance;
            }
        }

        public static bool MusicOn
        {
            get => PlayerPrefs.GetInt(MusicKey, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(MusicKey, value ? 1 : 0);
                PlayerPrefs.Save();
                if (Instance != null) Instance.ApplyMusic();
            }
        }

        public static bool SfxOn
        {
            get => PlayerPrefs.GetInt(SfxKey, 1) == 1;
            set { PlayerPrefs.SetInt(SfxKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (instance != null) return;
            var prefab = Resources.Load<AudioManager>("AudioManager");
            instance = prefab != null
                ? Instantiate(prefab)
                : new GameObject("AudioManager").AddComponent<AudioManager>();
            instance.name = "AudioManager";
            DontDestroyOnLoad(instance.gameObject);
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;

            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.volume = musicVolume;
            musicSource.clip = music;

            sources = new AudioSource[voices];
            for (int i = 0; i < voices; i++)
            {
                sources[i] = gameObject.AddComponent<AudioSource>();
                sources[i].playOnAwake = false;
            }
            ApplyMusic();
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private void ApplyMusic()
        {
            if (musicSource == null || music == null) return;
            if (MusicOn && !musicSource.isPlaying) musicSource.Play();
            else if (!MusicOn && musicSource.isPlaying) musicSource.Stop();
        }

        public static void Play(Sfx sfx, float volume = 1f, float pitchJitter = 0.06f)
        {
            var am = Instance;
            if (am == null || !SfxOn) return;
            int i = (int)sfx;
            if (i < 0 || i >= am.clips.Length || am.clips[i] == null) return;

            var src = am.sources[am.nextSource];
            am.nextSource = (am.nextSource + 1) % am.sources.Length;
            src.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            src.volume = am.sfxVolume * volume;
            src.clip = am.clips[i];
            src.Play();
        }
    }
}
