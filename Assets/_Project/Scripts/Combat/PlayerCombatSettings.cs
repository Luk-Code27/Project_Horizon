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
        [Header("Kombo")]
        [Tooltip("Die Schläge der Kombo in ihrer Reihenfolge. Schlag 1 bis 3 gehören zu den Animator-Zuständen Attack1 bis Attack3.")]
        [SerializeField] private MeleeAttackStep[] comboSteps =
        {
            // Werte aus den Armbewegungen der Clips geschätzt, bei Bedarf im Play Mode nachstellen
            new MeleeAttackStep(20f, 0.25f, 0.5f, 0.45f, 0.8f),   // sword and shield attack (4)
            new MeleeAttackStep(20f, 0.3f, 0.6f, 0.55f, 0.8f),    // sword and shield slash
            new MeleeAttackStep(35f, 0.32f, 0.55f, 0.55f, 0.75f), // sword and shield slash (3)
        };

        [Tooltip("Abspieltempo der Angriffe (1 = normal, 1.5 = anderthalbmal so schnell).")]
        [SerializeField, Range(0.5f, 3f)] private float attackSpeed = 1.2f;

        [Tooltip("Überblendzeit in Sekunden beim Wechsel in einen Schlag und zurück ins Laufen.")]
        [SerializeField, Range(0f, 0.5f)] private float crossFadeDuration = 0.1f;

        [Header("Trefferbereich")]
        [Tooltip("Reichweite des Schwerts in Metern, gemessen von der Mitte der Figur.")]
        [SerializeField, Range(0.5f, 5f)] private float reach = 1.6f;

        [Tooltip("Breite des Trefferbereichs vor der Figur in Grad (180 = halbkreis nach vorne).")]
        [SerializeField, Range(10f, 360f)] private float hitAngle = 120f;

        [Tooltip("Ebenen, auf denen Ziele getroffen werden können.")]
        [SerializeField] private LayerMask targetLayers = ~0;

        [Header("Bewegung")]
        [Tooltip("Tempo-Faktor während eines Schlags (0 = stehen bleiben, 1 = normal laufen).")]
        [SerializeField, Range(0f, 1f)] private float attackMoveSpeedMultiplier = 0f;

        [Tooltip("Tempo-Faktor beim Blocken (0 = stehen bleiben, 1 = normal laufen).")]
        [SerializeField, Range(0f, 1f)] private float blockMoveSpeedMultiplier = 0.4f;

        public MeleeAttackStep[] ComboSteps => comboSteps;
        public float AttackSpeed => attackSpeed;
        public float CrossFadeDuration => crossFadeDuration;
        public float Reach => reach;
        public float HitAngle => hitAngle;
        public LayerMask TargetLayers => targetLayers;
        public float AttackMoveSpeedMultiplier => attackMoveSpeedMultiplier;
        public float BlockMoveSpeedMultiplier => blockMoveSpeedMultiplier;
    }
}
