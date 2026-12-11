using System;
using UnityEngine;

namespace ProjectHorizon.Combat
{
    /// <summary>
    /// Werte für einen Schlag der Kombo. Alle Zeiten sind Anteile der Animation (0 = Anfang, 1 = Ende),
    /// so bleiben sie richtig, wenn das Angriffstempo geändert wird.
    /// </summary>
    [Serializable]
    public class MeleeAttackStep
    {
        [Tooltip("Schaden dieses Schlags in Lebenspunkten.")]
        [SerializeField, Min(0f)] private float damage = 20f;

        [Tooltip("Ab diesem Anteil der Animation trifft der Schlag (Beginn des Schwungs).")]
        [SerializeField, Range(0f, 1f)] private float hitStart = 0.3f;

        [Tooltip("Bis zu diesem Anteil der Animation trifft der Schlag (Ende des Schwungs).")]
        [SerializeField, Range(0f, 1f)] private float hitEnd = 0.55f;

        [Tooltip("Cancel-Fenster: ab diesem Anteil startet der nächste Schlag, wenn vorher erneut geklickt wurde.")]
        [SerializeField, Range(0f, 1f)] private float comboStart = 0.5f;

        [Tooltip("Ab diesem Anteil ist der Schlag vorbei und die Figur kann wieder laufen.")]
        [SerializeField, Range(0f, 1f)] private float attackEnd = 0.8f;

        /// <summary>Leerer Konstruktor für Unity (neuer Eintrag im Inspector bekommt die Standardwerte oben).</summary>
        public MeleeAttackStep()
        {
        }

        public MeleeAttackStep(float damage, float hitStart, float hitEnd, float comboStart, float attackEnd)
        {
            this.damage = damage;
            this.hitStart = hitStart;
            this.hitEnd = hitEnd;
            this.comboStart = comboStart;
            this.attackEnd = attackEnd;
        }

        public float Damage => damage;
        public float HitStart => hitStart;
        public float HitEnd => hitEnd;
        public float ComboStart => comboStart;
        public float AttackEnd => attackEnd;
    }
}
