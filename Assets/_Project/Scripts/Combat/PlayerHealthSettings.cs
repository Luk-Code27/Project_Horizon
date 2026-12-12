using UnityEngine;

namespace ProjectHorizon.Combat
{
    /// <summary>
    /// Lebenspunkte, Verteidigung und Trefferreaktion des Spielers in einem Daten-Asset.
    /// Änderungen im Play Mode bleiben erhalten, so lassen sich die Werte direkt beim Spielen ausprobieren.
    /// </summary>
    [CreateAssetMenu(fileName = "PlayerHealthSettings", menuName = "Project Horizon/Player Health Settings")]
    public class PlayerHealthSettings : ScriptableObject
    {
        [Header("Leben")]
        [Tooltip("Lebenspunkte bei vollem Leben.")]
        [SerializeField, Min(1f)] private float maxHealth = 100f;

        [Tooltip("Nach einem Treffer so lange (Sekunden) unverwundbar.")]
        [SerializeField, Range(0f, 3f)] private float invulnerabilityDuration = 0.5f;

        [Header("Blocken und Parade")]
        [Tooltip("Anteil des Schadens, der beim Blocken noch ankommt (0,2 = 20 %).")]
        [SerializeField, Range(0f, 1f)] private float blockDamageMultiplier = 0.2f;

        [Tooltip("Geblockt wird nur, wenn der Angreifer in diesem Winkel vor der Figur steht (Grad, 180 = ganze Vorderseite).")]
        [SerializeField, Range(10f, 360f)] private float blockAngle = 120f;

        [Tooltip("Parade: Wer höchstens so lange (Sekunden) vor dem Treffer zu blocken beginnt, nimmt keinen Schaden " +
                 "und bringt den Gegner ins Taumeln.")]
        [SerializeField, Range(0f, 1f)] private float parryWindow = 0.3f;

        [Header("Rückstoß")]
        [Tooltip("Strecke (m), die die Figur bei einem Treffer nach hinten geschoben wird (über den Character Controller).")]
        [SerializeField, Range(0f, 3f)] private float knockbackDistance = 0.6f;

        [Tooltip("Dauer des Rückstoßes (Sekunden). Er wird dabei weich langsamer.")]
        [SerializeField, Range(0.05f, 1f)] private float knockbackDuration = 0.2f;

        [Tooltip("Anteil des Rückstoßes bei einem geblockten Treffer (0,5 = halbe Strecke).")]
        [SerializeField, Range(0f, 1f)] private float blockKnockbackMultiplier = 0.5f;

        [Header("Trefferreaktion")]
        [Tooltip("So lange (Sekunden) kann man nach einem Treffer weder laufen noch angreifen oder blocken.")]
        [SerializeField, Range(0f, 2f)] private float hitStunDuration = 0.4f;

        [Tooltip("Überblendzeit in die Trefferanimation (Sekunden).")]
        [SerializeField, Range(0f, 0.3f)] private float hitCrossFade = 0.05f;

        [Tooltip("Überblendzeit von der Trefferanimation zurück ins Laufen oder Stehen (Sekunden).")]
        [SerializeField, Range(0f, 0.5f)] private float hitRecoverCrossFade = 0.25f;

        [Tooltip("Farbe, in der die Figur bei einem Treffer kurz aufleuchtet.")]
        [SerializeField] private Color flashColor = new Color(1f, 0.25f, 0.25f);

        [Tooltip("Wie lange das Aufleuchten dauert (Sekunden).")]
        [SerializeField, Range(0.05f, 1f)] private float flashDuration = 0.25f;

        [Header("Bewusstlos und Aufwachen")]
        [Tooltip("So lange (Sekunden) liegt die Figur bewusstlos da, bevor der Bildschirm abblendet.")]
        [SerializeField, Range(0f, 5f)] private float unconsciousDelay = 2f;

        [Tooltip("Dauer des Abblendens (Sekunden).")]
        [SerializeField, Range(0.05f, 3f)] private float fadeOutDuration = 0.6f;

        [Tooltip("So lange (Sekunden) bleibt der Bildschirm dunkel.")]
        [SerializeField, Range(0f, 3f)] private float blackDuration = 0.8f;

        [Tooltip("Dauer des Aufblendens (Sekunden).")]
        [SerializeField, Range(0.05f, 3f)] private float fadeInDuration = 0.8f;

        public float MaxHealth => maxHealth;
        public float InvulnerabilityDuration => invulnerabilityDuration;
        public float BlockDamageMultiplier => blockDamageMultiplier;
        public float BlockAngle => blockAngle;
        public float ParryWindow => parryWindow;
        public float KnockbackDistance => knockbackDistance;
        public float KnockbackDuration => knockbackDuration;
        public float BlockKnockbackMultiplier => blockKnockbackMultiplier;
        public float HitStunDuration => hitStunDuration;
        public float HitCrossFade => hitCrossFade;
        public float HitRecoverCrossFade => hitRecoverCrossFade;
        public Color FlashColor => flashColor;
        public float FlashDuration => flashDuration;
        public float UnconsciousDelay => unconsciousDelay;
        public float FadeOutDuration => fadeOutDuration;
        public float BlackDuration => blackDuration;
        public float FadeInDuration => fadeInDuration;
    }
}
