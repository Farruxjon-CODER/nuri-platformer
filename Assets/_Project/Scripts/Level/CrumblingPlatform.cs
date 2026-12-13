using System.Collections;
using Platformer.Characters;
using Platformer.Core;
using UnityEngine;

namespace Platformer.Level
{
    /// <summary>
    /// Ustiga chiqilganda bir oz titraydi, keyin qulab tushadi va bir necha soniyadan so'ng qaytadi.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class CrumblingPlatform : MonoBehaviour
    {
        [SerializeField] private float shakeTime = 0.5f;
        [SerializeField] private float respawnTime = 3f;
        [SerializeField] private Color debrisColor = new(0.55f, 0.42f, 0.3f);

        private Collider2D col;
        private SpriteRenderer sr;
        private Vector3 home;
        private bool busy;

        private void Awake()
        {
            col = GetComponent<Collider2D>();
            sr = GetComponent<SpriteRenderer>();
            home = transform.position;
        }

        private void OnCollisionEnter2D(Collision2D collision) => Check(collision.collider);
        private void OnCollisionStay2D(Collision2D collision) => Check(collision.collider);

        private void Check(Collider2D other)
        {
            if (busy || !Player.TryGetFromCollider(other, out _)) return;
            if (other.bounds.min.y < col.bounds.max.y - 0.1f) return; // faqat ustidan turganda
            StartCoroutine(CrumbleRoutine());
        }

        private IEnumerator CrumbleRoutine()
        {
            busy = true;
            AudioManager.Play(Sfx.Crumble, 0.7f);

            for (float t = 0f; t < shakeTime; t += Time.deltaTime)
            {
                transform.position = home + (Vector3)(Random.insideUnitCircle * 0.05f);
                if (Random.value < 0.15f)
                    Fx.Burst(transform.position + Vector3.down * 0.2f, debrisColor, 1, 1f, 0.5f, 0.1f, 10f, 270f, 60f);
                yield return null;
            }

            col.enabled = false;
            Fx.Burst(transform.position, debrisColor, 12, 3f, 0.6f, 0.16f, 12f);
            float v = 0f;
            Color c = sr != null ? sr.color : Color.white;
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                v += 25f * Time.deltaTime;
                transform.position += Vector3.down * v * Time.deltaTime;
                if (sr != null) sr.color = new Color(c.r, c.g, c.b, 1f - t / 0.6f);
                yield return null;
            }
            if (sr != null) sr.enabled = false;

            yield return new WaitForSeconds(respawnTime);

            transform.position = home;
            if (sr != null) { sr.color = c; sr.enabled = true; }
            col.enabled = true;
            Fx.Burst(home, new Color(1f, 1f, 1f, 0.7f), 8, 2f, 0.3f, 0.12f, 0f);
            busy = false;
        }
    }
}
