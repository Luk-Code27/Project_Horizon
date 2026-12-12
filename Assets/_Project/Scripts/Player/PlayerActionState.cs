using UnityEngine;

namespace ProjectHorizon.Player
{
    /// <summary>
    /// Sammelt, was die Figur gerade tut (angreifen, blocken, getroffen, bewusstlos), damit Bewegung und Sprung darauf
    /// reagieren können, ohne die Kampf-Skripte zu kennen. Die Kampf-Skripte melden ihren Zustand hier an.
    /// </summary>
    public class PlayerActionState : MonoBehaviour
    {
        private float attackSpeedMultiplier = 1f;
        private float blockSpeedMultiplier = 1f;
        private float attackDeceleration;

        /// <summary>True, solange ein Schwertangriff läuft.</summary>
        public bool IsAttacking { get; private set; }

        /// <summary>True, solange der Schild hochgehalten wird.</summary>
        public bool IsBlocking { get; private set; }

        /// <summary>Zeitpunkt (Time.time), zu dem das aktuelle Blocken begonnen hat. Wichtig für die Parade.</summary>
        public float BlockStartTime { get; private set; } = float.NegativeInfinity;

        /// <summary>True, solange die Figur nach einem Treffer kurz die Kontrolle verliert.</summary>
        public bool IsStunned { get; private set; }

        /// <summary>True, solange die Figur bewusstlos ist (0 Lebenspunkte).</summary>
        public bool IsUnconscious { get; private set; }

        /// <summary>Zusätzliche Geschwindigkeit von außen (z. B. Rückstoß), die PlayerMovement mit in seine Bewegung rechnet.</summary>
        public Vector3 ExternalVelocity { get; private set; }

        /// <summary>Ob die Figur gerade selbst handeln darf (nicht getroffen und nicht bewusstlos).</summary>
        public bool HasControl => !IsStunned && !IsUnconscious;

        /// <summary>Ob ein Angriff begonnen werden darf.</summary>
        public bool CanAttack => HasControl;

        /// <summary>Ob geblockt werden darf.</summary>
        public bool CanBlock => HasControl;

        /// <summary>Faktor für das Bewegungstempo (1 = normal, 0 = stehen bleiben).</summary>
        public float MoveSpeedMultiplier
        {
            get
            {
                if (!HasControl)
                {
                    return 0f;
                }

                float multiplier = 1f;
                if (IsAttacking)
                {
                    multiplier = Mathf.Min(multiplier, attackSpeedMultiplier);
                }
                if (IsBlocking)
                {
                    multiplier = Mathf.Min(multiplier, blockSpeedMultiplier);
                }
                return multiplier;
            }
        }

        /// <summary>Ob sich die Figur in Laufrichtung drehen darf. Beim Angriff dreht PlayerMeleeAttack die Figur selbst.</summary>
        public bool CanRotate => !IsAttacking && HasControl;

        /// <summary>Eigene Bremskraft beim Angriff (m/s²), damit die Figur weich ausrollt. 0 = normale Bremskraft.</summary>
        public float DecelerationOverride => IsAttacking ? attackDeceleration : 0f;

        /// <summary>Während eines Angriffs ist Springen gesperrt.</summary>
        public bool CanJump => !IsAttacking && HasControl;

        /// <param name="speedMultiplier">Tempo-Faktor während des Angriffs.</param>
        /// <param name="deceleration">Bremskraft in m/s² beim Abbremsen auf dieses Tempo.</param>
        public void SetAttacking(bool attacking, float speedMultiplier, float deceleration)
        {
            IsAttacking = attacking;
            attackSpeedMultiplier = speedMultiplier;
            attackDeceleration = deceleration;
        }

        public void SetBlocking(bool blocking, float speedMultiplier)
        {
            if (blocking && !IsBlocking)
            {
                BlockStartTime = Time.time;
            }
            IsBlocking = blocking;
            blockSpeedMultiplier = speedMultiplier;
        }

        public void SetStunned(bool stunned)
        {
            IsStunned = stunned;
        }

        public void SetUnconscious(bool unconscious)
        {
            IsUnconscious = unconscious;
        }

        public void SetExternalVelocity(Vector3 velocity)
        {
            ExternalVelocity = velocity;
        }
    }
}
