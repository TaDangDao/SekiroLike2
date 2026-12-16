using System;
using UnityEngine;

namespace SekiroLike.Core
{
    // HealthComponent owns health values and death notification for any combat actor.
    public class HealthComponent : MonoBehaviour
    {
        [Min(1f)] public float maxHealth = 100f;
        public bool destroyOnDeath;

        public event Action<float, float> OnHealthChanged;
        public event Action OnDeath;

        public float CurrentHealth { get; private set; }
        public bool IsDead => CurrentHealth <= 0f;
        public float Normalized => maxHealth <= 0f ? 0f : CurrentHealth / maxHealth;

        void Awake()
        {
            // Awake initializes runtime health from the inspector maximum before any combat event can read it.
            CurrentHealth = maxHealth;
        }

        public void TakeDamage(float amount)
        {
            // amount is clamped by early return: dead actors and non-positive damage should not change health.
            if (IsDead || amount <= 0f)
            {
                return;
            }

            // Mathf.Max prevents health from dropping below zero, which keeps IsDead and UI values stable.
            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

            if (CurrentHealth <= 0f)
            {
                Die();
            }
        }

        public void Heal(float amount)
        {
            // amount is the number of health points to restore; dead actors are not revived by simple healing.
            if (IsDead || amount <= 0f)
            {
                return;
            }

            // Mathf.Min caps healing at maxHealth so normalized health never exceeds 1.
            CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        public void Kill()
        {
            // Kill forces health to zero and then uses the same death path as normal damage.
            if (IsDead)
            {
                return;
            }

            CurrentHealth = 0f;
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
            Die();
        }

        public void ResetHealth()
        {
            // ResetHealth is used by setup or respawn code to refill health and notify UI listeners.
            CurrentHealth = maxHealth;
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        void Die()
        {
            // Die emits the death event once health reaches zero and optionally disables the GameObject.
            Debug.Log($"{name} died.");
            OnDeath?.Invoke();

            if (destroyOnDeath)
            {
                gameObject.SetActive(false);
            }
        }
    }
}
