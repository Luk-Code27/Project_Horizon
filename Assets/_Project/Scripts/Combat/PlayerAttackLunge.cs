using UnityEngine;

namespace ProjectHorizon.Combat
{
    /// <summary>
    /// Vorwärtssatz beim schweren Angriff. Die Bewegung kommt aus dem Code und läuft über den Character Controller,
    /// damit die Figur nicht durch Wände rutscht. Steht ein Gegner direkt vor ihr, bleibt sie stehen.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerAttackLunge : MonoBehaviour
    {
        [Tooltip("Daten-Asset mit den Kampfwerten (PlayerCombatSettings).")]
        [SerializeField] private PlayerCombatSettings settings;

        private CharacterController controller;
        private readonly Collider[] overlapResults = new Collider[16];

        private void Awake()
        {
            controller = GetComponent<CharacterController>();

            if (settings == null)
            {
                Debug.LogError("PlayerAttackLunge: Bitte im Inspector das PlayerCombatSettings-Asset eintragen.", this);
                enabled = false;
            }
        }

        /// <summary>
        /// Bewegt die Figur um das Stück des Vorwärtssatzes, das zwischen zwei Zeitpunkten der Animation liegt
        /// (Anteile 0–1). Weich beschleunigen und abbremsen über eine S-Kurve.
        /// </summary>
        public void Apply(float fromProgress, float toProgress)
        {
            if (!enabled || settings.HeavyLungeDistance <= 0f || IsTargetInFront())
            {
                return;
            }

            float distance = settings.HeavyLungeDistance * (Evaluate(toProgress) - Evaluate(fromProgress));
            if (distance > 0f)
            {
                controller.Move(transform.forward * distance);
            }
        }

        /// <summary>Zurückgelegter Anteil des Vorwärtssatzes (0–1) zu einem Zeitpunkt der Animation.</summary>
        private float Evaluate(float progress)
        {
            float t = Mathf.InverseLerp(settings.HeavyLungeStart, settings.HeavyLungeEnd, progress);
            return Mathf.SmoothStep(0f, 1f, t);
        }

        /// <summary>Prüft, ob ein Gegner näher als die Stopp-Strecke vor der Figur steht.</summary>
        private bool IsTargetInFront()
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position, settings.HeavyLungeStopDistance,
                overlapResults, settings.TargetLayers, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                Collider other = overlapResults[i];
                if (other.transform.IsChildOf(transform))
                {
                    continue;
                }

                IDamageable target = other.GetComponentInParent<IDamageable>();
                if (target == null || !target.CanTakeDamage)
                {
                    continue;
                }

                Vector3 toTarget = other.ClosestPoint(transform.position) - transform.position;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude < 0.0001f || Vector3.Angle(transform.forward, toTarget) < 70f)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
