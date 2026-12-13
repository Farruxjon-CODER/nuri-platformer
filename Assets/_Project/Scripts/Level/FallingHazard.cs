using System.Collections;
using Platformer.CameraSystem;
using Platformer.Characters;
using Platformer.Core;
using UnityEngine;

namespace Platformer.Level
{
    /// <summary>
    /// Shiftdan osilgan muz sumalak: o'yinchi tagidan o'tsa titraydi va tushadi.
    /// Tegsa zarar beradi, yerga urilib sinadi va biroz vaqtdan keyin qayta paydo bo'ladi.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class FallingHazard : MonoBehaviour
    {
        [SerializeField] private float triggerWidth = 1.3f;
        [SerializeField] private float triggerDepth = 9f;
        [SerializeField] private float shakeTime = 0.35f;
        [SerializeField] private float gravity = 40f;
        [SerializeField] private float respawnTime = 2.5f;
        [SerializeField] private Color shardColor = new(0.75f, 0.9f, 1f);

        private Vector3 home;
        private Collider2D col;
        private SpriteRenderer sr;
        private Transform player;
        private bool busy;
        private int groundMask;

        private void Awake()
        {
            col = GetComponent<Collider2D>();
            col.isTrigger = true;
            sr = GetComponent<SpriteRenderer>();
            home = transform.position;
            groundMask = LayerMask.GetMask("Ground");
        }

        private void Start()
        {
            var p = FindAnyObjectByType<Player>();
            if (p != null) player = p.transform;
        }

        private void Update()
        {
            if (busy || player == null) return;
            Vector2 d = player.position - home;
            if (Mathf.Abs(d.x) < triggerWidth && d.y < 0f && d.y > -triggerDepth) StartCoroutine(Fall());
        }

        private IEnumerator Fall()
        {
            busy = true;
            for (float t = 0; t < shakeTime; t += Time.deltaTime)
            {
                transform.position = home + new Vector3(Mathf.Sin(t * 90f) * 0.06f, 0f, 0f);
                yield return null;
            }
            transform.position = home;
            float vy = 0f;
            while (true)
            {
                vy -= gravity * Time.deltaTime;
                float step = -vy * Time.deltaTime;
                var hit = Physics2D.Raycast(transform.position, Vector2.down, step + 0.4f, groundMask);
                if (hit.collider != null && !hit.collider.isTrigger) break;
                transform.position += Vector3.down * step;
                if (transform.position.y < home.y - 40f) break;
                yield return null;
            }
            Fx.Burst(transform.position, shardColor, 10, 4f, 0.4f, 0.12f, 10f);
            AudioManager.Play(Sfx.Crumble, 0.7f);
            CameraFollow2D.Shake(0.05f, 0.08f);
            sr.enabled = false;
            col.enabled = false;
            yield return new WaitForSeconds(respawnTime);
            transform.position = home;
            col.enabled = true;
            sr.enabled = true;
            var c = sr.color;
            for (float t = 0; t < 0.4f; t += Time.deltaTime)
            {
                sr.color = new Color(c.r, c.g, c.b, t / 0.4f);
                yield return null;
            }
            sr.color = c;
            busy = false;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!busy) return; // osilib turgan sumalak zarar bermaydi
            if (Player.TryGetFromCollider(other, out var p)) p.Health.TakeDamage(1, transform.position);
        }
    }
}
