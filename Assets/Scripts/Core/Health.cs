using System;
using UnityEngine;

namespace ArenaSurvivor.Core
{
    public class Health : MonoBehaviour
    {
        [Header("Health Settings")]
        [Tooltip("Maximum hit points for this entity.")]
        [Min(1f)] [SerializeField] private float maxHealth = 100f;

        public event Action<float, float> OnHealthChanged;
        public event Action<float> OnDamaged;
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

        public void Initialize(float newMaxHealth)
        {
            maxHealth = Mathf.Max(1f, newMaxHealth);
            CurrentHealth = maxHealth;
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        public void TakeDamage(float amount)
        {
            if (amount <= 0f || IsDead) return;

            CurrentHealth = Mathf.Clamp(CurrentHealth - amount, 0f, maxHealth);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
            OnDamaged?.Invoke(amount);

            if (CurrentHealth <= 0f) OnDied?.Invoke();
        }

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
