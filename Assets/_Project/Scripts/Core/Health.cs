using System;
using UnityEngine;

namespace Platformer.Core
{
    public interface IDamageable
    {
        /// <returns>Zarar haqiqatan berilgan bo'lsa true (masalan, daxlsizlik paytida false).</returns>
        bool TakeDamage(int amount, Vector2 sourcePosition);
    }

    /// <summary>
    /// Umumiy jon tizimi: o'yinchi ham, dushman ham ishlatishi mumkin.
    /// Zarardan keyin qisqa vaqt daxlsizlik (invincibility frames) beradi.
    /// </summary>
    public class Health : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(1)] private int maxHealth = 3;
        [Tooltip("Zarar olgandan keyin necha soniya daxlsiz bo'ladi")]
        [SerializeField, Min(0f)] private float invincibilityTime = 1f;

        private float invincibleUntil;

        public int Current { get; private set; }
        public int Max => maxHealth;
        public bool IsDead => Current <= 0;
        public bool IsInvincible => Time.time < invincibleUntil;

        /// <summary>(joriy, maksimal)</summary>
        public event Action<int, int> Changed;
        /// <summary>(zarar miqdori, zarar manbasi pozitsiyasi)</summary>
        public event Action<int, Vector2> Damaged;
        public event Action Died;

        private void Awake()
        {
            Current = maxHealth;
        }

        public bool TakeDamage(int amount, Vector2 sourcePosition)
        {
            if (amount <= 0 || IsDead || IsInvincible) return false;

            Current = Mathf.Max(0, Current - amount);
            invincibleUntil = Time.time + invincibilityTime;

            Changed?.Invoke(Current, maxHealth);
            Damaged?.Invoke(amount, sourcePosition);

            if (IsDead) Died?.Invoke();
            return true;
        }

        /// <summary>Daxlsizlikka qaramay darhol o'ldiradi (masalan, jarlikka tushganda).</summary>
        public void Kill()
        {
            if (IsDead) return;
            Current = 0;
            Changed?.Invoke(Current, maxHealth);
            Died?.Invoke();
        }

        public void Heal(int amount)
        {
            if (amount <= 0 || IsDead) return;
            Current = Mathf.Min(maxHealth, Current + amount);
            Changed?.Invoke(Current, maxHealth);
        }

        public void ResetHealth()
        {
            Current = maxHealth;
            invincibleUntil = 0f;
            Changed?.Invoke(Current, maxHealth);
        }
    }
}
