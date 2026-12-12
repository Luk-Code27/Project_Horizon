using System;
using ProjectHorizon.Player;
using UnityEngine;

namespace ProjectHorizon.Combat
{
    /// <summary>
    /// Nimmt Angriffe auf den Spieler an und entscheidet: unverwundbar, Parade, geblockt oder voller Treffer.
    /// Den Schaden zieht es von Health ab, die sichtbare Reaktion übernimmt PlayerHitReaction über die Events.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(PlayerActionState))]
    public class PlayerDamageReceiver : MonoBehaviour
    {
        [Tooltip("Daten-Asset mit Leben und Verteidigung (PlayerHealthSettings).")]
        [SerializeField] private PlayerHealthSettings settings;

        [Tooltip("Zur Fehlersuche: schreibt jeden Treffer mit Ergebnis in die Console.")]
        [SerializeField] private bool logDebug;

        /// <summary>Voller Treffer, Position des Angreifers. Wird beim letzten Treffer (bewusstlos) nicht gemeldet.</summary>
        public event Action<Vector3> HitTaken;

        /// <summary>Geblockter Treffer, Position des Angreifers.</summary>
        public event Action<Vector3> Blocked;

        /// <summary>Parade, Position des Angreifers.</summary>
        public event Action<Vector3> Parried;

        public PlayerHealthSettings Settings => settings;

        /// <summary>Ob der Spieler gerade überhaupt getroffen werden kann (nicht bewusstlos).</summary>
        public bool CanBeHit => isActiveAndEnabled && !health.IsDefeated && !actionState.IsUnconscious;

        private Health health;
        private PlayerActionState actionState;
        private float invulnerableUntil = float.NegativeInfinity;

        private void Awake()
        {
            health = GetComponent<Health>();
            actionState = GetComponent<PlayerActionState>();

            if (settings == null)
            {
                Debug.LogError("PlayerDamageReceiver: Bitte im Inspector das PlayerHealthSettings-Asset eintragen.", this);
                enabled = false;
                return;
            }

            // Leben kommt aus dem Settings-Asset, nicht aus dem Wert an Health
            health.SetMaxHealth(settings.MaxHealth);
        }

        /// <param name="damage">Schaden in Lebenspunkten bei einem vollen Treffer.</param>
        /// <param name="sourcePosition">Position des Angreifers.</param>
        public HitResult ReceiveAttack(float damage, Vector3 sourcePosition)
        {
            HitResult result = Evaluate(damage, sourcePosition);
            if (logDebug)
            {
                Debug.Log($"[Leben] Angriff mit {damage} Schaden: {result}. Leben jetzt {health.CurrentHealth}.", this);
            }
            return result;
        }

        private HitResult Evaluate(float damage, Vector3 sourcePosition)
        {
            if (!CanBeHit || Time.time < invulnerableUntil)
            {
                return HitResult.Ignored;
            }

            if (actionState.IsBlocking && IsFacing(sourcePosition))
            {
                // Erst kurz vor dem Treffer geblockt: Parade
                if (Time.time - actionState.BlockStartTime <= settings.ParryWindow)
                {
                    invulnerableUntil = Time.time + settings.InvulnerabilityDuration;
                    Parried?.Invoke(sourcePosition);
                    return HitResult.Parried;
                }

                invulnerableUntil = Time.time + settings.InvulnerabilityDuration;
                health.TakeDamage(damage * settings.BlockDamageMultiplier, sourcePosition);
                Blocked?.Invoke(sourcePosition);
                return HitResult.Blocked;
            }

            invulnerableUntil = Time.time + settings.InvulnerabilityDuration;
            health.TakeDamage(damage, sourcePosition);
            if (!health.IsDefeated)
            {
                HitTaken?.Invoke(sourcePosition);
            }
            return HitResult.Hit;
        }

        /// <summary>Steht der Angreifer im Block-Winkel vor der Figur?</summary>
        private bool IsFacing(Vector3 sourcePosition)
        {
            Vector3 toSource = sourcePosition - transform.position;
            toSource.y = 0f;
            if (toSource.sqrMagnitude < 0.0001f)
            {
                return true;
            }
            return Vector3.Angle(transform.forward, toSource) <= settings.BlockAngle * 0.5f;
        }
    }
}
