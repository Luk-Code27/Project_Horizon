using UnityEngine;

namespace ProjectHorizon.Enemy
{
    /// <summary>
    /// Alle Werte der Gegner-KI in einem Daten-Asset: Wahrnehmung, Tempo, Angriffe, Abstand und Taumeln.
    /// Änderungen im Play Mode bleiben erhalten, so lässt sich der Gegner direkt beim Spielen einstellen.
    /// </summary>
    [CreateAssetMenu(fileName = "EnemyAISettings", menuName = "Project Horizon/Enemy AI Settings")]
    public class EnemyAISettings : ScriptableObject
    {
        [Header("Wahrnehmung")]
        [Tooltip("Kommt der Spieler näher als dieser Radius (m), bemerkt ihn der Gegner.")]
        [SerializeField, Range(1f, 50f)] private float detectionRadius = 10f;

        [Tooltip("Ist der Spieler weiter weg als dieser Radius (m), gibt der Gegner auf und geht zurück.")]
        [SerializeField, Range(1f, 80f)] private float loseRadius = 16f;

        [Tooltip("So lange (Sekunden) dreht sich der Gegner zum Spieler, bevor er losläuft.")]
        [SerializeField, Range(0f, 3f)] private float noticeDuration = 0.5f;

        [Header("Bewegung (passend zum Tempo der Animationen)")]
        [Tooltip("Gehen (m/s). Die Geh-Animation ist für etwa 1,6 m/s gemacht.")]
        [SerializeField, Range(0.5f, 5f)] private float walkSpeed = 1.6f;

        [Tooltip("Rennen (m/s). Die Renn-Animation ist für etwa 4,5 m/s gemacht.")]
        [SerializeField, Range(1f, 10f)] private float runSpeed = 4.5f;

        [Tooltip("Rückwärtsgehen (m/s). Die Animation ist für etwa 1,2 m/s gemacht.")]
        [SerializeField, Range(0.3f, 4f)] private float backwardSpeed = 1.2f;

        [Tooltip("Seitwärtsgehen beim Umkreisen (m/s). Die Animationen sind für etwa 1,2–1,3 m/s gemacht.")]
        [SerializeField, Range(0.3f, 4f)] private float strafeSpeed = 1.25f;

        [Tooltip("Ist der Spieler weiter weg als diese Strecke (m), rennt der Gegner, sonst geht er.")]
        [SerializeField, Range(1f, 20f)] private float runDistance = 5f;

        [Tooltip("Beschleunigen und Abbremsen (m/s²).")]
        [SerializeField, Range(1f, 50f)] private float acceleration = 10f;

        [Tooltip("Drehgeschwindigkeit (Grad pro Sekunde).")]
        [SerializeField, Range(30f, 1440f)] private float turnSpeed = 360f;

        [Tooltip("Schwerkraft (m/s², negativ).")]
        [SerializeField, Range(-50f, -1f)] private float gravity = -20f;

        [Header("Angriff")]
        [Tooltip("Die Angriffe des Gegners. Er wählt jedes Mal zufällig einen davon.")]
        [SerializeField] private EnemyAttackData[] attacks =
        {
            // Trefferfenster aus den Armbewegungen der Clips geschätzt, bei Bedarf im Play Mode nachstellen
            new EnemyAttackData("Attack1", 15f, 0.25f, 0.5f), // sword and shield attack (4), schneller Stich
            new EnemyAttackData("Attack2", 25f, 0.3f, 0.6f),  // sword and shield slash, weiter Hieb
        };

        [Tooltip("Ab dieser Entfernung (m) zum Spieler beginnt der Gegner einen Angriff.")]
        [SerializeField, Range(0.5f, 5f)] private float attackRange = 1.7f;

        [Tooltip("Reichweite des Schlags (m). Steht der Spieler im Trefferfenster weiter weg, geht der Schlag ins Leere.")]
        [SerializeField, Range(0.5f, 5f)] private float attackReach = 2.1f;

        [Tooltip("Breite des Trefferbereichs vor dem Gegner (Grad).")]
        [SerializeField, Range(10f, 360f)] private float hitAngle = 100f;

        [Tooltip("Ausholen (Telegraphing): So lange (Sekunden) dauert der Teil der Animation bis zum Treffer. " +
                 "Länger = leichter zu blocken.")]
        [SerializeField, Range(0.1f, 3f)] private float windUpDuration = 0.7f;

        [Tooltip("Abspieltempo des eigentlichen Schlags nach dem Ausholen (1 = normal).")]
        [SerializeField, Range(0.3f, 3f)] private float attackSpeed = 1f;

        [Tooltip("Angriffstempo: frühestens so viele Sekunden nach dem Ende eines Angriffs kommt der nächste.")]
        [SerializeField, Range(0f, 10f)] private float attackCooldown = 2.5f;

        [Header("Nach dem Angriff")]
        [Tooltip("Erholungspause nach einem Angriff (Sekunden), der Gegner bleibt stehen.")]
        [SerializeField, Range(0f, 3f)] private float recoveryDuration = 0.8f;

        [Tooltip("Abstand (m), den der Gegner nach einem Angriff zum Spieler aufbaut.")]
        [SerializeField, Range(1f, 10f)] private float keepDistance = 3.5f;

        [Tooltip("Höchstens so lange (Sekunden) geht der Gegner rückwärts, auch wenn der Abstand noch nicht erreicht ist.")]
        [SerializeField, Range(0.2f, 5f)] private float retreatMaxDuration = 2f;

        [Tooltip("So lange (Sekunden) umkreist der Gegner den Spieler mindestens, bevor er wieder angreift.")]
        [SerializeField, Range(0f, 5f)] private float circleDurationMin = 1f;

        [Tooltip("So lange (Sekunden) umkreist der Gegner den Spieler höchstens am Stück.")]
        [SerializeField, Range(0f, 8f)] private float circleDurationMax = 2f;

        [Header("Treffer und Taumeln")]
        [Tooltip("So lange (Sekunden) bleibt der Gegner nach einem normalen Treffer stehen (nicht während eines Angriffs).")]
        [SerializeField, Range(0f, 2f)] private float flinchDuration = 0.6f;

        [Tooltip("So lange (Sekunden) taumelt der Gegner nach einer Parade. Er wehrt sich nicht, Treffer unterbrechen ihn nicht.")]
        [SerializeField, Range(0.2f, 5f)] private float parryStaggerDuration = 1.5f;

        [Tooltip("So lange (Sekunden) taumelt der Gegner, wenn ein schwerer Angriff des Spielers ihn trifft (unterbricht auch seinen Angriff).")]
        [SerializeField, Range(0.1f, 3f)] private float heavyStaggerDuration = 0.8f;

        [Header("Überblendungen")]
        [Tooltip("Überblendzeit zwischen den Animationen des Gegners (Sekunden).")]
        [SerializeField, Range(0f, 0.5f)] private float crossFade = 0.15f;

        public float DetectionRadius => detectionRadius;
        public float LoseRadius => Mathf.Max(loseRadius, detectionRadius);
        public float NoticeDuration => noticeDuration;
        public float WalkSpeed => walkSpeed;
        public float RunSpeed => runSpeed;
        public float BackwardSpeed => backwardSpeed;
        public float StrafeSpeed => strafeSpeed;
        public float RunDistance => runDistance;
        public float Acceleration => acceleration;
        public float TurnSpeed => turnSpeed;
        public float Gravity => gravity;
        public EnemyAttackData[] Attacks => attacks;
        public float AttackRange => attackRange;
        public float AttackReach => attackReach;
        public float HitAngle => hitAngle;
        public float WindUpDuration => windUpDuration;
        public float AttackSpeed => attackSpeed;
        public float AttackCooldown => attackCooldown;
        public float RecoveryDuration => recoveryDuration;
        public float KeepDistance => keepDistance;
        public float RetreatMaxDuration => retreatMaxDuration;
        public float CircleDurationMin => circleDurationMin;
        public float CircleDurationMax => Mathf.Max(circleDurationMin, circleDurationMax);
        public float FlinchDuration => flinchDuration;
        public float ParryStaggerDuration => parryStaggerDuration;
        public float HeavyStaggerDuration => heavyStaggerDuration;
        public float CrossFade => crossFade;
    }
}
