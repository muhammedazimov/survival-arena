using System;
using UnityEngine;

namespace SurvivalArena.Combat
{
    public sealed class Health : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(1f)] private float maximumHealth = 100f;

        public float MaximumHealth => Mathf.Max(1f, maximumHealth);
        public float CurrentHealth { get; private set; }
        public bool IsAlive => CurrentHealth > 0f;

        public event Action<float, float> OnHealthChanged;
        public event Action<Health> OnDeath;

        private void Awake()
        {
            CurrentHealth = MaximumHealth;
        }

        public bool TakeDamage(float amount)
        {
            if (!IsAlive || float.IsNaN(amount) || float.IsInfinity(amount) || amount <= 0f)
            {
                return false;
            }

            float previous = CurrentHealth;
            CurrentHealth = Mathf.Clamp(previous - amount, 0f, MaximumHealth);
            OnHealthChanged?.Invoke(previous, CurrentHealth);
            if (CurrentHealth == 0f)
            {
                OnDeath?.Invoke(this);
            }

            return true;
        }
    }
}
