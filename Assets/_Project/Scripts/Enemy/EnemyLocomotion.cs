using UnityEngine;

namespace ProjectHorizon.Enemy
{
    /// <summary>
    /// Bewegt den Gegner über seinen Character Controller (kein Root Motion): weiches Beschleunigen, Schwerkraft und
    /// Drehen. Die KI gibt nur die gewünschte Geschwindigkeit und Blickrichtung vor. Die Laufrichtung relativ zur
    /// Blickrichtung geht als MoveX/MoveZ an den Animator (Gehen, Rennen, Rückwärts, Seitwärts).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class EnemyLocomotion : MonoBehaviour
    {
        private static readonly int MoveXHash = Animator.StringToHash("MoveX");
        private static readonly int MoveZHash = Animator.StringToHash("MoveZ");

        // Kleine Kraft nach unten am Boden, damit der Character Controller Bodenkontakt behält
        private const float GroundStickVelocity = -2f;

        [Tooltip("Daten-Asset mit den Werten der Gegner-KI (EnemyAISettings).")]
        [SerializeField] private EnemyAISettings settings;

        [Tooltip("Animator der sichtbaren Figur. Leer lassen, dann wird er in den Kind-Objekten gesucht.")]
        [SerializeField] private Animator animator;

        [Tooltip("Glättung der Animator-Werte MoveX/MoveZ (Sekunden).")]
        [SerializeField, Range(0f, 0.5f)] private float animatorDampTime = 0.1f;

        private CharacterController controller;
        private Collider[] ownColliders;
        private Vector3 desiredVelocity;
        private Vector3 velocity;
        private float verticalVelocity;
        private Vector3 faceDirection;
        private bool hasFaceDirection;

        /// <summary>Aktuelle waagerechte Geschwindigkeit.</summary>
        public Vector3 Velocity => velocity;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            ownColliders = GetComponents<Collider>();

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
            if (settings == null)
            {
                Debug.LogError("EnemyLocomotion: Bitte im Inspector das EnemyAISettings-Asset eintragen.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            IgnoreOwnColliders();
        }

        /// <summary>Gewünschte waagerechte Geschwindigkeit in der Welt (m/s).</summary>
        public void SetDesiredVelocity(Vector3 value)
        {
            value.y = 0f;
            desiredVelocity = value;
        }

        public void Stop()
        {
            desiredVelocity = Vector3.zero;
        }

        /// <summary>Blickrichtung vorgeben, unabhängig von der Laufrichtung (z. B. beim Rückwärtsgehen zum Spieler schauen).</summary>
        public void FaceDirection(Vector3 direction)
        {
            direction.y = 0f;
            hasFaceDirection = direction.sqrMagnitude > 0.0001f;
            faceDirection = hasFaceDirection ? direction.normalized : Vector3.zero;
        }

        /// <summary>Keine feste Blickrichtung: der Gegner schaut in Laufrichtung, im Stand dreht er sich nicht.</summary>
        public void ClearFaceDirection()
        {
            hasFaceDirection = false;
        }

        /// <summary>Setzt den Gegner sofort an eine Stelle und hält ihn an.</summary>
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            bool wasEnabled = controller.enabled;
            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            controller.enabled = wasEnabled;

            velocity = Vector3.zero;
            desiredVelocity = Vector3.zero;
            verticalVelocity = 0f;
            hasFaceDirection = false;
            IgnoreOwnColliders();
        }

        private void Update()
        {
            // Kampfunfähig: EnemyDefeat schaltet die Collider (auch den Character Controller) ab
            if (!controller.enabled)
            {
                return;
            }

            velocity = Vector3.MoveTowards(velocity, desiredVelocity, settings.Acceleration * Time.deltaTime);

            if (controller.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = GroundStickVelocity;
            }
            else
            {
                verticalVelocity += settings.Gravity * Time.deltaTime;
            }

            controller.Move((velocity + Vector3.up * verticalVelocity) * Time.deltaTime);

            Rotate();
            UpdateAnimator();
        }

        private void Rotate()
        {
            Vector3 direction = hasFaceDirection ? faceDirection : velocity;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f)
            {
                return;
            }

            Quaternion targetRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation,
                settings.TurnSpeed * Time.deltaTime);
        }

        private void UpdateAnimator()
        {
            if (animator == null)
            {
                return;
            }

            // Geschwindigkeit aus Sicht des Gegners: x = seitwärts, z = vorwärts
            Vector3 local = transform.InverseTransformDirection(velocity);
            animator.SetFloat(MoveXHash, local.x, animatorDampTime, Time.deltaTime);
            animator.SetFloat(MoveZHash, local.z, animatorDampTime, Time.deltaTime);
        }

        /// <summary>
        /// Der Capsule Collider (Trefferfläche für das Schwert des Spielers) sitzt am selben Objekt wie der Character
        /// Controller. Ohne diese Ausnahme würde der Controller an seinem eigenen Collider hängen bleiben.
        /// Muss nach jedem Aus- und Einschalten der Collider neu gesetzt werden.
        /// </summary>
        private void IgnoreOwnColliders()
        {
            if (controller == null || ownColliders == null)
            {
                return;
            }

            foreach (Collider other in ownColliders)
            {
                if (other != controller && other != null && other.enabled && controller.enabled)
                {
                    Physics.IgnoreCollision(controller, other, true);
                }
            }
        }
    }
}
