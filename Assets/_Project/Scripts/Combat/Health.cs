using System;
using UnityEngine;

namespace ProjectHorizon.Combat
{
    /// <summary>
    /// Lebenspunkte eines Ziels. Meldet Treffer und das Kampfunfähig-Werden über Events,
    /// auf die Trefferreaktion, Lebensbalken und Umfallen reagieren.
    /// </summary>
    public class Health : MonoBehaviour, IDamageable
    {
        [Tooltip("Lebenspunkte bei vollem Leben.")]
        [SerializeField, Min(1f)] private float maxHealth = 100f;

        /// <summary>Wird nach jeder Änderung der Lebenspunkte gemeldet (Treffer und Zurücksetzen).</summary>
        public event Action<Health> Changed;

        /// <summary>Wird bei jedem Treffer gemeldet: Schaden und Position des Angreifers.</summary>
        public event Action<float, Vector3> Damaged;

        /// <summary>Wird einmal gemeldet, wenn die Lebenspunkte auf 0 fallen.</summary>
        public event Action<Health> Defeated;

        public float MaxHealth => maxHealth;
        public float CurrentHealth { get; private set; }
        public bool IsDefeated => CurrentHealth <= 0f;
        public float Fraction => CurrentHealth / maxHealth;
        public bool CanTakeDamage => isActiveAndEnabled && !IsDefeated;

        private void Awake()
        {
            CurrentHealth = maxHealth;
        }

        public void TakeDamage(float amount, Vector3 sourcePosition)
        {
            if (!CanTakeDamage || amount <= 0f)
            {
                return;
            }

            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
            Damaged?.Invoke(amount, sourcePosition);
            Changed?.Invoke(this);

            if (IsDefeated)
            {
                Defeated?.Invoke(this);
            }
        }

        /// <summary>Setzt ein neues Maximum (z. B. aus einem Settings-Asset) und füllt die Lebenspunkte auf.</summary>
        public void SetMaxHealth(float value)
        {
            maxHealth = Mathf.Max(1f, value);
            CurrentHealth = maxHealth;
            Changed?.Invoke(this);
        }

        /// <summary>Setzt die Lebenspunkte wieder auf voll (z. B. beim Wiederauftauchen).</summary>
        public void ResetHealth()
        {
            CurrentHealth = maxHealth;
            Changed?.Invoke(this);
        }
    }
}
