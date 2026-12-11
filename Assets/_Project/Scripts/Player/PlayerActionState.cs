using UnityEngine;

namespace ProjectHorizon.Player
{
    /// <summary>
    /// Sammelt, was die Figur gerade tut (angreifen, blocken), damit Bewegung und Sprung darauf reagieren können,
    /// ohne die Kampf-Skripte zu kennen. Die Kampf-Skripte melden ihren Zustand hier an.
    /// </summary>
    public class PlayerActionState : MonoBehaviour
    {
        private float attackSpeedMultiplier = 1f;
        private float blockSpeedMultiplier = 1f;
        private bool attackAllowsRotation = true;

        /// <summary>True, solange ein Schwertangriff läuft.</summary>
        public bool IsAttacking { get; private set; }

        /// <summary>True, solange der Schild hochgehalten wird.</summary>
        public bool IsBlocking { get; private set; }

        /// <summary>Faktor für das Bewegungstempo (1 = normal, 0 = stehen bleiben).</summary>
        public float MoveSpeedMultiplier
        {
            get
            {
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

        /// <summary>Ob sich die Figur in Laufrichtung drehen darf.</summary>
        public bool CanRotate => !IsAttacking || attackAllowsRotation;

        /// <summary>Während eines Angriffs ist Springen gesperrt.</summary>
        public bool CanJump => !IsAttacking;

        public void SetAttacking(bool attacking, float speedMultiplier)
        {
            IsAttacking = attacking;
            attackSpeedMultiplier = speedMultiplier;
            attackAllowsRotation = true;
        }

        /// <summary>Während des Ausholens darf sich die Figur noch drehen, im Schwung nicht mehr.</summary>
        public void SetAttackRotation(bool allowRotation)
        {
            attackAllowsRotation = allowRotation;
        }

        public void SetBlocking(bool blocking, float speedMultiplier)
        {
            IsBlocking = blocking;
            blockSpeedMultiplier = speedMultiplier;
        }
    }
}
