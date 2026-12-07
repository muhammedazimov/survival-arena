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
        public event Action<Health, float> DamageTaken;

        private void Awake()
        {
            CurrentHealth = MaximumHealth;
        }

        public void ConfigureForSpawn(float value)
        {
            if (gameObject.activeInHierarchy || float.IsNaN(value) || float.IsInfinity(value) || value < 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Spawn health requires an inactive object and a finite positive value.");
            }

            maximumHealth = value;
            CurrentHealth = value;
        }

        public bool Heal(float amount)
        {
            if (!IsAlive || float.IsNaN(amount) || float.IsInfinity(amount) || amount <= 0f ||
                CurrentHealth >= MaximumHealth)
            {
                return false;
            }

            float previous = CurrentHealth;
            CurrentHealth = Mathf.Clamp(previous + amount, 0f, MaximumHealth);
            OnHealthChanged?.Invoke(previous, CurrentHealth);
            return true;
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
            DamageTaken?.Invoke(this, previous - CurrentHealth);
            if (CurrentHealth == 0f)
            {
                OnDeath?.Invoke(this);
            }

            return true;
        }
    }
}
