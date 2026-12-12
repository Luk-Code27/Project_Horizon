using System;
using UnityEngine;

namespace ProjectHorizon.Enemy
{
    /// <summary>
    /// Ein Angriff des Gegners: Animator-Zustand, Schaden und Trefferfenster als Anteil der Animation (0–1).
    /// </summary>
    [Serializable]
    public class EnemyAttackData
    {
        [Tooltip("Name des Zustands im EnemyAnimator (Attack1 = „attack (4)“, Attack2 = „slash“).")]
        [SerializeField] private string stateName;

        [Tooltip("Schaden bei einem vollen Treffer.")]
        [SerializeField, Min(0f)] private float damage;

        [Tooltip("Ab diesem Anteil der Animation trifft der Schlag. Bis hierhin holt der Gegner (verlangsamt) aus.")]
        [SerializeField, Range(0f, 1f)] private float hitStart;

        [Tooltip("Bis zu diesem Anteil der Animation kann der Schlag treffen.")]
        [SerializeField, Range(0f, 1f)] private float hitEnd;

        public EnemyAttackData(string stateName, float damage, float hitStart, float hitEnd)
        {
            this.stateName = stateName;
            this.damage = damage;
            this.hitStart = hitStart;
            this.hitEnd = hitEnd;
        }

        public string StateName => stateName;
        public float Damage => damage;
        public float HitStart => hitStart;
        public float HitEnd => Mathf.Max(hitStart, hitEnd);
    }
}
