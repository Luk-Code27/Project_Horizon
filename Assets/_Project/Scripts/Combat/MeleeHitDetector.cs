using System.Collections.Generic;
using UnityEngine;

namespace ProjectHorizon.Combat
{
    /// <summary>
    /// Sucht Ziele im Bereich vor der Figur (Reichweite und Winkel aus PlayerCombatSettings).
    /// Jedes Ziel wird pro Schwung nur einmal getroffen.
    /// </summary>
    public class MeleeHitDetector : MonoBehaviour
    {
        [Tooltip("Daten-Asset mit den Kampfwerten (PlayerCombatSettings).")]
        [SerializeField] private PlayerCombatSettings settings;

        [Tooltip("Trefferbereich in der Scene-Ansicht anzeigen, wenn der Player ausgewählt ist.")]
        [SerializeField] private bool showHitAreaGizmo = true;

        private readonly HashSet<IDamageable> hitThisSwing = new HashSet<IDamageable>();
        private readonly Collider[] overlapResults = new Collider[32];

        private void Awake()
        {
            if (settings == null)
            {
                Debug.LogError("MeleeHitDetector: Bitte im Inspector das PlayerCombatSettings-Asset eintragen.", this);
                enabled = false;
            }
        }

        /// <summary>Neuer Schwung: alle Ziele können wieder getroffen werden.</summary>
        public void BeginSwing()
        {
            hitThisSwing.Clear();
        }

        /// <summary>Trifft alle Ziele im Bereich, die in diesem Schwung noch nicht getroffen wurden.</summary>
        public void DetectHits(float damage)
        {
            if (!enabled)
            {
                return;
            }

            int count = Physics.OverlapSphereNonAlloc(transform.position, settings.Reach, overlapResults,
                settings.TargetLayers, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                Collider other = overlapResults[i];

                // Eigene Collider überspringen
                if (other.transform.IsChildOf(transform))
                {
                    continue;
                }

                IDamageable target = other.GetComponentInParent<IDamageable>();
                if (target == null || !target.CanTakeDamage || hitThisSwing.Contains(target) || !IsInsideHitArea(other))
                {
                    continue;
                }

                hitThisSwing.Add(target);
                target.TakeDamage(damage, transform.position);
            }
        }

        /// <summary>Prüft waagerechte Entfernung und Winkel zum nächsten Punkt des Ziels.</summary>
        private bool IsInsideHitArea(Collider other)
        {
            Vector3 toTarget = other.ClosestPoint(transform.position) - transform.position;
            toTarget.y = 0f;

            if (toTarget.magnitude > settings.Reach)
            {
                return false;
            }

            // Steht das Ziel direkt an der Figur, zählt es immer
            if (toTarget.sqrMagnitude < 0.01f)
            {
                return true;
            }

            return Vector3.Angle(transform.forward, toTarget) <= settings.HitAngle * 0.5f;
        }

        private void OnDrawGizmosSelected()
        {
            if (!showHitAreaGizmo || settings == null)
            {
                return;
            }

            // Trefferbereich als Bogen auf Höhe der Figurmitte
            Gizmos.color = new Color(1f, 0.6f, 0.1f);
            Vector3 center = transform.position;
            float halfAngle = settings.HitAngle * 0.5f;
            const int segments = 24;
            Vector3 previous = center;
            for (int i = 0; i <= segments; i++)
            {
                float angle = Mathf.Lerp(-halfAngle, halfAngle, i / (float)segments);
                Vector3 point = center + Quaternion.Euler(0f, angle, 0f) * transform.forward * settings.Reach;
                Gizmos.DrawLine(previous, point);
                previous = point;
            }
            Gizmos.DrawLine(previous, center);
        }
    }
}
