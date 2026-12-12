using System.Collections.Generic;
using UnityEngine;

namespace ProjectHorizon.Combat
{
    /// <summary>
    /// Macht ein Objekt (z. B. einen Gegner) für die Zielerfassung anvisierbar. Alle aktiven Ziele stehen in
    /// einer gemeinsamen Liste, so muss PlayerLockOn nicht jedes Frame die Szene durchsuchen.
    /// Bewusstlose Gegner (Health.IsDefeated) können nicht anvisiert werden.
    /// </summary>
    public class LockOnTarget : MonoBehaviour
    {
        private static readonly List<LockOnTarget> active = new List<LockOnTarget>();

        [Tooltip("Höhe des Zielpunkts über dem Boden (m). Hier sitzt der Marker, und hierhin schaut die Kamera. " +
                 "1,3 ist etwa Brusthöhe.")]
        [SerializeField, Range(0f, 3f)] private float focusHeight = 1.3f;

        private Health health;

        /// <summary>Alle Ziele, die gerade aktiv sind (auch bewusstlose, die prüft IsTargetable).</summary>
        public static IReadOnlyList<LockOnTarget> Active => active;

        /// <summary>Punkt in der Welt, auf den gezielt wird (Brusthöhe).</summary>
        public Vector3 FocusPoint => transform.position + Vector3.up * focusHeight;

        /// <summary>True, solange das Ziel anvisiert werden darf (aktiv und nicht bewusstlos).</summary>
        public bool IsTargetable => isActiveAndEnabled && (health == null || !health.IsDefeated);

        private void Awake()
        {
            // Optional: ohne Health ist das Ziel immer anvisierbar
            health = GetComponent<Health>();
        }

        private void OnEnable()
        {
            active.Add(this);
        }

        private void OnDisable()
        {
            active.Remove(this);
        }
    }
}
