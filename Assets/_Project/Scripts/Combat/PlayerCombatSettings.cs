using UnityEngine;

namespace ProjectHorizon.Combat
{
    /// <summary>
    /// Alle Kampfwerte des Spielers in einem Daten-Asset. Änderungen im Play Mode bleiben erhalten,
    /// so lassen sich Schaden, Tempo und Reichweite direkt beim Spielen ausprobieren.
    /// </summary>
    [CreateAssetMenu(fileName = "PlayerCombatSettings", menuName = "Project Horizon/Player Combat Settings")]
    public class PlayerCombatSettings : ScriptableObject
    {
        [Header("Leichte Angriffe (Klick)")]
        [Tooltip("Die drei leichten Schläge, gehören zu den Animator-Zuständen Attack1 bis Attack3. " +
                 "Die Kombo wählt sie in zufälliger Reihenfolge, jeden einmal.")]
        [SerializeField] private MeleeAttackStep[] comboSteps =
        {
            // Werte aus den Armbewegungen der Clips geschätzt, bei Bedarf im Play Mode nachstellen
            new MeleeAttackStep(20f, 0.25f, 0.5f, 0.45f, 0.8f),   // sword and shield attack (4)
            new MeleeAttackStep(20f, 0.3f, 0.6f, 0.55f, 0.8f),    // sword and shield slash
            new MeleeAttackStep(35f, 0.32f, 0.55f, 0.55f, 0.75f), // sword and shield slash (3)
        };

        [Tooltip("Abspieltempo der leichten Angriffe (1 = normal, 1.5 = anderthalbmal so schnell).")]
        [SerializeField, Range(0.5f, 3f)] private float attackSpeed = 1.2f;

        [Tooltip("Höchstens so viele leichte Schläge hintereinander, danach kurze Pause.")]
        [SerializeField, Range(1, 3)] private int maxComboLength = 3;

        [Header("Schwerer Angriff (Taste halten)")]
        [Tooltip("Werte des schweren Angriffs (Animator-Zustand HeavyAttack, Clip „sword and shield slash (4)“).")]
        [SerializeField] private MeleeAttackStep heavyAttack = new MeleeAttackStep(50f, 0.48f, 0.64f, 0.8f, 0.88f);

        [Tooltip("Abspieltempo des schweren Angriffs, etwas langsamer als die leichten.")]
        [SerializeField, Range(0.5f, 3f)] private float heavyAttackSpeed = 1f;

        [Tooltip("So lange (Sekunden) muss die Taste gehalten werden, damit ein schwerer Angriff kommt. " +
                 "Kürzere Klicks lösen beim Loslassen einen leichten Schlag aus.")]
        [SerializeField, Range(0.1f, 1f)] private float heavyHoldTime = 0.3f;

        [Tooltip("Strecke in Metern, die die Figur beim schweren Angriff nach vorne setzt (über den Character Controller).")]
        [SerializeField, Range(0f, 3f)] private float heavyLungeDistance = 1.1f;

        [Tooltip("Ab diesem Anteil der Animation beginnt der Vorwärtssatz.")]
        [SerializeField, Range(0f, 1f)] private float heavyLungeStart = 0.05f;

        [Tooltip("Bei diesem Anteil der Animation ist der Vorwärtssatz vorbei.")]
        [SerializeField, Range(0f, 1f)] private float heavyLungeEnd = 0.62f;

        [Tooltip("Steht ein Gegner näher als diese Strecke (m) vor der Figur, stoppt der Vorwärtssatz.")]
        [SerializeField, Range(0.3f, 3f)] private float heavyLungeStopDistance = 1f;

        [Header("Eingabe")]
        [Tooltip("Ab diesem Anteil eines Schlags wird ein Klick für den nächsten Schlag gemerkt (0 = sofort).")]
        [SerializeField, Range(0f, 1f)] private float comboInputOpen = 0.2f;

        [Tooltip("So lange (Sekunden) wird ein Klick gemerkt, wenn gerade kein Angriff möglich ist (z. B. kurz vor der Landung).")]
        [SerializeField, Range(0f, 1f)] private float inputBufferTime = 0.3f;

        [Tooltip("Bewegungseingabe bricht die Ausklingphase nach dem Treffer ab, die Figur läuft sofort los.")]
        [SerializeField] private bool movementCancelsRecovery = true;

        [Header("Überblendungen (Sekunden)")]
        [Tooltip("Vom Laufen oder Stehen in den ersten Schlag.")]
        [SerializeField, Range(0f, 0.5f)] private float crossFadeIn = 0.15f;

        [Tooltip("Von einem Schlag in den nächsten.")]
        [SerializeField, Range(0f, 0.5f)] private float crossFadeCombo = 0.12f;

        [Tooltip("Vom Schlag zurück ins Laufen oder Stehen.")]
        [SerializeField, Range(0f, 1f)] private float crossFadeOut = 0.3f;

        [Header("Trefferbereich")]
        [Tooltip("Reichweite des Schwerts in Metern, gemessen von der Mitte der Figur.")]
        [SerializeField, Range(0.5f, 5f)] private float reach = 1.6f;

        [Tooltip("Breite des Trefferbereichs vor der Figur in Grad (180 = Halbkreis nach vorne).")]
        [SerializeField, Range(10f, 360f)] private float hitAngle = 120f;

        [Tooltip("Ebenen, auf denen Ziele getroffen werden können.")]
        [SerializeField] private LayerMask targetLayers = ~0;

        [Header("Bewegung")]
        [Tooltip("Tempo-Faktor während eines Schlags (0 = ausrollen bis zum Stand, 1 = normal laufen).")]
        [SerializeField, Range(0f, 1f)] private float attackMoveSpeedMultiplier = 0f;

        [Tooltip("Bremskraft beim Angriff in m/s². Kleiner = weicheres Ausrollen.")]
        [SerializeField, Range(1f, 60f)] private float attackDeceleration = 12f;

        [Tooltip("Wie schnell sich die Figur zu Beginn eines Schlags in Lauf- bzw. Kamerarichtung dreht (Grad pro Sekunde).")]
        [SerializeField, Range(180f, 3600f)] private float attackTurnSpeed = 1080f;

        [Tooltip("Tempo-Faktor beim Blocken (0 = stehen bleiben, 1 = normal laufen).")]
        [SerializeField, Range(0f, 1f)] private float blockMoveSpeedMultiplier = 0.4f;

        public MeleeAttackStep[] ComboSteps => comboSteps;
        public float AttackSpeed => attackSpeed;
        public int MaxComboLength => maxComboLength;
        public MeleeAttackStep HeavyAttack => heavyAttack;
        public float HeavyAttackSpeed => heavyAttackSpeed;
        public float HeavyHoldTime => heavyHoldTime;
        public float HeavyLungeDistance => heavyLungeDistance;
        public float HeavyLungeStart => heavyLungeStart;
        public float HeavyLungeEnd => heavyLungeEnd;
        public float HeavyLungeStopDistance => heavyLungeStopDistance;
        public float ComboInputOpen => comboInputOpen;
        public float InputBufferTime => inputBufferTime;
        public bool MovementCancelsRecovery => movementCancelsRecovery;
        public float CrossFadeIn => crossFadeIn;
        public float CrossFadeCombo => crossFadeCombo;
        public float CrossFadeOut => crossFadeOut;
        public float Reach => reach;
        public float HitAngle => hitAngle;
        public LayerMask TargetLayers => targetLayers;
        public float AttackMoveSpeedMultiplier => attackMoveSpeedMultiplier;
        public float AttackDeceleration => attackDeceleration;
        public float AttackTurnSpeed => attackTurnSpeed;
        public float BlockMoveSpeedMultiplier => blockMoveSpeedMultiplier;
    }
}
