using Platformer.Characters;
using UnityEngine;

namespace Platformer.Level
{
    /// <summary>
    /// Tikanlar, olov va boshqa xavfli joylar. Trigger yoki oddiy collider bilan ishlaydi.
    /// Kill Instantly yoqilsa — darhol o'ldiradi (masalan, lava).
    /// </summary>
    public class Hazard : MonoBehaviour
    {
        [SerializeField, Min(1)] private int damage = 1;
        [SerializeField] private bool killInstantly = false;

        private void OnTriggerStay2D(Collider2D other) => TryHurt(other);
        private void OnCollisionStay2D(Collision2D collision) => TryHurt(collision.collider);

        private void TryHurt(Collider2D other)
        {
            if (!Player.TryGetFromCollider(other, out var player)) return;

            if (killInstantly) player.Health.Kill();
            else player.Health.TakeDamage(damage, transform.position); // daxlsizlik spamni to'xtatadi
        }
    }
}
