using Platformer.Characters;
using UnityEngine;

namespace Platformer.Level
{
    /// <summary>Level oxiridagi eshik/bayroq. Collider2D "Is Trigger" bo'lishi kerak.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class LevelExit : MonoBehaviour
    {
        [Tooltip("0 dan katta bo'lsa — kamida shuncha tanga yig'ilmaguncha eshik ochilmaydi")]
        [SerializeField, Min(0)] private int requiredCoins = 0;

        private void Awake() => GetComponent<Collider2D>().isTrigger = true;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!Player.TryGetFromCollider(other, out _)) return;

            var level = LevelManager.Instance;
            if (level == null) return;

            if (level.Coins < requiredCoins)
            {
                Debug.Log($"Eshik yopiq: yana {requiredCoins - level.Coins} ta tanga kerak.");
                return;
            }

            level.CompleteLevel();
        }
    }
}
