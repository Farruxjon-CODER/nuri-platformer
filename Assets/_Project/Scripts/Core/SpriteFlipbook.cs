using UnityEngine;

namespace Platformer.Core
{
    /// <summary>Sprite'larni ketma-ket almashtirib oddiy animatsiya qiladi (tanga, dushman, ko'rshapalak).</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteFlipbook : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames = new Sprite[0];
        [SerializeField, Min(0.1f)] private float fps = 8f;
        [SerializeField] private bool randomStart = true;

        private SpriteRenderer sr;
        private float time;

        public float Fps { get => fps; set => fps = value; }

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            if (randomStart) time = Random.value * 10f;
        }

        private void Update()
        {
            if (frames.Length == 0) return;
            time += Time.deltaTime;
            sr.sprite = frames[(int)(time * fps) % frames.Length];
        }
    }
}
