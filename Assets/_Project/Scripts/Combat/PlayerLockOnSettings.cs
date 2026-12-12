using UnityEngine;

namespace ProjectHorizon.Combat
{
    /// <summary>
    /// Alle Werte der Zielerfassung (Lock-on) in einem Daten-Asset: Reichweite, Zielwechsel, Drehen,
    /// Lauftempo im Lock-on, Blocken ohne Lock-on und das Verhalten der Lock-on-Kamera.
    /// Änderungen im Play Mode bleiben erhalten.
    /// </summary>
    [CreateAssetMenu(fileName = "PlayerLockOnSettings", menuName = "Project Horizon/Player Lock-On Settings")]
    public class PlayerLockOnSettings : ScriptableObject
    {
        [Header("Ziel erfassen")]
        [Tooltip("Höchstens so weit (m) darf ein Gegner beim Einschalten entfernt sein.")]
        [SerializeField, Range(2f, 40f)] private float acquireRange = 15f;

        [Tooltip("Halber Suchwinkel (Grad) um die Blickrichtung der Kamera. 60 = Gegner bis 60° links oder rechts " +
                 "der Bildmitte werden gefunden.")]
        [SerializeField, Range(10f, 180f)] private float acquireAngle = 60f;

        [Tooltip("Ab dieser Entfernung (m) löst sich die Zielerfassung von selbst.")]
        [SerializeField, Range(2f, 50f)] private float breakRange = 15f;

        [Header("Ziel wechseln (Maus links/rechts)")]
        [Tooltip("So weit (Pixel) muss die Maus kurz hintereinander nach links oder rechts bewegt werden, damit das " +
                 "Ziel wechselt. Größer = man muss deutlicher ziehen.")]
        [SerializeField, Range(5f, 500f)] private float switchMouseThreshold = 80f;

        [Tooltip("In dieser Zeit (s) muss die Bewegung zusammenkommen. Langsames Wandern der Maus zählt so nicht.")]
        [SerializeField, Range(0.05f, 1f)] private float switchGatherTime = 0.25f;

        [Tooltip("Sperre nach einem Zielwechsel (s), damit das Ziel nicht hin und her springt.")]
        [SerializeField, Range(0f, 2f)] private float switchCooldown = 0.3f;

        [Header("Drehen")]
        [Tooltip("So schnell (Grad pro Sekunde) dreht sich die Figur zum Ziel.")]
        [SerializeField, Range(60f, 1440f)] private float turnSpeed = 540f;

        [Header("Laufen im Lock-on")]
        [Tooltip("Tempo vorwärts zum Gegner (m/s). 1,6 passt zum Clip „sword and shield walk“, schneller rutschen die Füße.")]
        [SerializeField, Range(0.3f, 6f)] private float forwardSpeed = 1.6f;

        [Tooltip("Tempo rückwärts (m/s). 1,2 passt zum Clip „sword and shield walk (2)“.")]
        [SerializeField, Range(0.3f, 6f)] private float backwardSpeed = 1.2f;

        [Tooltip("Tempo seitwärts (m/s). 1,25 passt zu den Clips „sword and shield strafe“ und „strafe (2)“.")]
        [SerializeField, Range(0.3f, 6f)] private float strafeSpeed = 1.25f;

        [Tooltip("Faktor fürs Tempo, wenn man im Lock-on (oder zum Gegner gedreht) blockt. Ersetzt dann den " +
                 "Block-Faktor aus den Kampfwerten, weil das Lock-on-Tempo schon langsam ist.")]
        [SerializeField, Range(0f, 1f)] private float blockSpeedMultiplier = 0.8f;

        [Header("Blocken ohne Lock-on")]
        [Tooltip("Beim Blocken dreht sich die Figur zum nächsten Gegner in diesem Umkreis (m). 0 = aus.")]
        [SerializeField, Range(0f, 15f)] private float blockFacingRadius = 6f;

        [Header("Kamera im Lock-on")]
        [Tooltip("Position der Kamera relativ zur Figur (m): x = Schulterversatz nach rechts, y = Höhe, z = Abstand nach hinten (negativ).")]
        [SerializeField] private Vector3 cameraOffset = new Vector3(0.7f, 0.9f, -4.2f);

        [Tooltip("Wie weich die Kamera der Figur folgt (s pro Achse). Größer = träger.")]
        [SerializeField] private Vector3 cameraPositionDamping = new Vector3(0.3f, 0.3f, 0.3f);

        [Tooltip("Wie weich die Kamera auf Figur und Gegner schwenkt (s, waagerecht/senkrecht). Größer = weicher.")]
        [SerializeField] private Vector2 cameraAimDamping = new Vector2(0.5f, 0.5f);

        [Tooltip("Gewicht der Figur beim Ausrichten der Kamera. Der Gegner hat 1. Kleiner = Kamera schaut mehr zum Gegner.")]
        [SerializeField, Range(0.1f, 3f)] private float cameraPlayerWeight = 1f;

        [Tooltip("So schnell (ungefähre Sekunden) wandert der Blickpunkt der Kamera bei einem Zielwechsel zum neuen Gegner.")]
        [SerializeField, Range(0.01f, 1f)] private float cameraFocusSmoothTime = 0.2f;

        [Tooltip("Überblendzeit (s) zwischen der freien Kamera und der Lock-on-Kamera.")]
        [SerializeField, Range(0f, 2f)] private float cameraBlendTime = 0.4f;

        public float AcquireRange => acquireRange;
        public float AcquireAngle => acquireAngle;
        public float BreakRange => breakRange;
        public float SwitchMouseThreshold => switchMouseThreshold;
        public float SwitchGatherTime => switchGatherTime;
        public float SwitchCooldown => switchCooldown;
        public float TurnSpeed => turnSpeed;
        public float ForwardSpeed => forwardSpeed;
        public float BackwardSpeed => backwardSpeed;
        public float StrafeSpeed => strafeSpeed;
        public float BlockSpeedMultiplier => blockSpeedMultiplier;
        public float BlockFacingRadius => blockFacingRadius;
        public Vector3 CameraOffset => cameraOffset;
        public Vector3 CameraPositionDamping => cameraPositionDamping;
        public Vector2 CameraAimDamping => cameraAimDamping;
        public float CameraPlayerWeight => cameraPlayerWeight;
        public float CameraFocusSmoothTime => cameraFocusSmoothTime;
        public float CameraBlendTime => cameraBlendTime;
    }
}
