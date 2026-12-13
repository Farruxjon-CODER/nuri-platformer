using Platformer.Characters;
using UnityEngine;

namespace Platformer.Level
{
    /// <summary>
    /// Xarita ostiga qo'yiladigan keng trigger: jarlikka tushgan o'yinchini o'ldiradi,
    /// boshqa obyektlarni (dushmanlar, qutilar) yo'q qiladi.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class KillZone : MonoBehaviour
    {
        private void Awake() => GetComponent<Collider2D>().isTrigger = true;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (Player.TryGetFromCollider(other, out var player))
            {
                player.Health.Kill();
                return;
            }

            GameObject target = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
            Destroy(target);
        }
    }
}
