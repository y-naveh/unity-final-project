using System;
using UnityEngine;

namespace ArenaSurvivor.Core
{
    /// <summary>
    /// Shared health component used by both the player and all enemy types.
    /// Clamps health strictly to [0, maxHealth] and notifies listeners through C# events.
    /// </summary>
    public class Health : MonoBehaviour
    {
        [Header("Health Settings")]
        [Tooltip("Maximum hit points for this entity.")]
        [Min(1f)] [SerializeField] private float maxHealth = 100f;

        /// <summary>Raised whenever current or maximum health changes (currentHealth, maxHealth).</summary>
        public event Action<float, float> OnHealthChanged;

        /// <summary>Raised whenever positive damage is applied (damageAmount).</summary>
        public event Action<float> OnDamaged;

        /// <summary>Raised once when health drops to zero.</summary>
        public event Action OnDied;

        public float CurrentHealth { get; private set; }
        public float MaxHealth => maxHealth;
        public bool IsDead => CurrentHealth <= 0f;

        private void Awake()
        {
            maxHealth = Mathf.Max(1f, maxHealth);
            if (CurrentHealth <= 0f) CurrentHealth = maxHealth;
        }

        private void OnValidate()
        {
            maxHealth = Mathf.Max(1f, maxHealth);
        }

        /// <summary>
        /// Sets a new maximum health value and restores current health to full.
        /// </summary>
        public void Initialize(float newMaxHealth)
        {
            maxHealth = Mathf.Max(1f, newMaxHealth);
            CurrentHealth = maxHealth;
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        /// <summary>
        /// Applies damage, clamps health to [0, maxHealth], and raises damage/death events.
        /// </summary>
        public void TakeDamage(float amount)
        {
            if (amount <= 0f || IsDead) return;

            CurrentHealth = Mathf.Clamp(CurrentHealth - amount, 0f, maxHealth);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
            OnDamaged?.Invoke(amount);

            if (CurrentHealth <= 0f)
            {
                OnDied?.Invoke();
            }
        }

        /// <summary>
        /// Restores health up to maxHealth while alive.
        /// </summary>
        public void Heal(float amount)
        {
            if (amount <= 0f || IsDead) return;

            float previous = CurrentHealth;
            CurrentHealth = Mathf.Clamp(CurrentHealth + amount, 0f, maxHealth);
            if (!Mathf.Approximately(previous, CurrentHealth))
            {
                OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
            }
        }

        /// <summary>
        /// Increases maximum health and optionally heals by the same bonus amount.
        /// </summary>
        public void IncreaseMaxHealth(float bonusAmount, bool healByAmount = true)
        {
            if (bonusAmount <= 0f) return;

            maxHealth += bonusAmount;
            if (healByAmount && !IsDead)
            {
                CurrentHealth = Mathf.Clamp(CurrentHealth + bonusAmount, 0f, maxHealth);
            }

            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }
    }
}
