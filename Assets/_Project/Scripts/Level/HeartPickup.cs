using Platformer.Characters;
using Platformer.Core;
using UnityEngine;

namespace Platformer.Level
{
    /// <summary>Yurak: o'yinchining jonini 1 taga to'ldiradi (jon to'la bo'lsa olinmaydi).</summary>
    [RequireComponent(typeof(Collider2D))]
    public class HeartPickup : MonoBehaviour
    {
        [SerializeField, Min(1)] private int amount = 1;
        [SerializeField] private float bobAmplitude = 0.12f;
        [SerializeField] private float bobFrequency = 3f;

        private Vector3 startPos;
        private bool taken;

        private void Awake()
        {
            startPos = transform.position;
            GetComponent<Collider2D>().isTrigger = true;
        }

        private void Update()
        {
            float k = Mathf.Sin(Time.time * bobFrequency);
            transform.position = startPos + Vector3.up * k * bobAmplitude;
            float s = 1f + 0.08f * Mathf.Abs(k);
            transform.localScale = new Vector3(s, s, 1f);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (taken || !Player.TryGetFromCollider(other, out var player)) return;
            if (player.Health.IsDead || player.Health.Current >= player.Health.Max) return;

            taken = true;
            player.Health.Heal(amount);
            AudioManager.Play(Sfx.Heart, 0.9f, 0f);
            Fx.Burst(transform.position, new Color(1f, 0.35f, 0.45f), 14, 4f, 0.5f, 0.14f, 3f);
            Destroy(gameObject);
        }
    }
}
