using Platformer.Characters;
using Platformer.Core;
using UnityEngine;

namespace Platformer.Level
{
    /// <summary>
    /// O'yinchi tegib o'tganda respawn nuqtasini shu yerga o'tkazadi.
    /// Collider2D "Is Trigger" bo'lishi kerak.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Checkpoint : MonoBehaviour
    {
        [Tooltip("Respawn nuqtasi (bo'sh bo'lsa — checkpointning o'zi)")]
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private SpriteRenderer flagRenderer;
        [SerializeField] private Sprite inactiveSprite;
        [SerializeField] private Sprite activeSprite;
        [Tooltip("Faollashganda o'yinchi jonini to'ldirish")]
        [SerializeField] private bool healPlayer = true;

        private bool activated;

        private void Awake()
        {
            GetComponent<Collider2D>().isTrigger = true;
            if (flagRenderer != null && inactiveSprite != null) flagRenderer.sprite = inactiveSprite;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (activated || !Player.TryGetFromCollider(other, out var player)) return;
            if (LevelManager.Instance == null) return;

            activated = true;
            LevelManager.Instance.SetCheckpoint(spawnPoint != null ? spawnPoint.position : transform.position);

            if (healPlayer) player.Health.Heal(player.Health.Max);
            if (flagRenderer != null && activeSprite != null) flagRenderer.sprite = activeSprite;
            AudioManager.Play(Sfx.Checkpoint, 0.8f, 0f);
            Fx.Burst((Vector2)transform.position + Vector2.up * 0.5f, new Color(0.4f, 1f, 0.55f), 16, 5f, 0.6f, 0.14f, 6f, 90f, 120f);
        }
    }
}
