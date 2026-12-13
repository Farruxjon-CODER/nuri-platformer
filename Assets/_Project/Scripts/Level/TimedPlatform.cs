using UnityEngine;

namespace Platformer.Level
{
    /// <summary>
    /// Yonib-o'chuvchi platforma: belgilangan vaqt bor bo'ladi, keyin yo'qoladi.
    /// Yo'qolishdan oldin miltillab ogohlantiradi. Offset bilan bir nechtasini navbatma-navbat ishlatish mumkin.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class TimedPlatform : MonoBehaviour
    {
        [SerializeField] private float onTime = 2f;
        [SerializeField] private float offTime = 1.5f;
        [SerializeField] private float offset;
        [SerializeField] private float warnTime = 0.6f;

        private Collider2D col;
        private SpriteRenderer sr;
        private Color baseColor;

        public bool IsSolid => col.enabled;

        private void Awake()
        {
            col = GetComponent<Collider2D>();
            sr = GetComponent<SpriteRenderer>();
            baseColor = sr.color;
        }

        private void Update()
        {
            float period = onTime + offTime;
            float t = Mathf.Repeat(Time.timeSinceLevelLoad + offset, period);
            bool on = t < onTime;
            col.enabled = on;
            if (!on)
            {
                sr.color = new Color(baseColor.r, baseColor.g, baseColor.b, 0.15f);
                return;
            }
            float left = onTime - t;
            bool blink = left < warnTime && Mathf.Repeat(left * 10f, 1f) < 0.5f;
            sr.color = new Color(baseColor.r, baseColor.g, baseColor.b, blink ? 0.45f : 1f);
        }
    }
}
