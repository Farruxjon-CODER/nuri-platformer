using Platformer.Characters;
using UnityEngine;

namespace Platformer.Enemies
{
    /// <summary>Dushmanga tegishning umumiy qoidasi: ustidan tushsa — ezadi, aks holda zarar oladi.</summary>
    public static class EnemyContact
    {
        /// <returns>true — dushman ezildi (o'yinchi sakrab ketdi).</returns>
        public static bool Resolve(Collider2D playerCollider, Collider2D self, bool stompable, int damage, float bounceHeight)
        {
            if (!Player.TryGetFromCollider(playerCollider, out var player) || player.Health.IsDead) return false;

            bool above = playerCollider.bounds.min.y >= self.bounds.center.y - 0.05f;
            bool falling = player.Controller.Velocity.y <= 0.5f;
            if (stompable && above && falling)
            {
                player.Controller.Bounce(bounceHeight);
                return true;
            }
            if (!stompable && above && falling)
                player.Controller.Bounce(bounceHeight * 0.8f); // tikanli dushman: zarar + yuqoriga otilish
            player.Health.TakeDamage(damage, self.transform.position);
            return false;
        }
    }
}
