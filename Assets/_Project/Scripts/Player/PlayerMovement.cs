using UnityEngine;

namespace ProjectHorizon.Player
{
    /// <summary>
    /// Bewegt die Figur relativ zur Kamera (Laufen und Rennen) und dreht sie in Laufrichtung.
    /// Der Character Controller ist kein Physik-Rigidbody, deshalb läuft die Bewegung in Update.
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(PlayerInputReader), typeof(PlayerGravity))]
    public class PlayerMovement : MonoBehaviour
    {
        [Tooltip("Daten-Asset mit den Bewegungswerten (PlayerMovementSettings).")]
        [SerializeField] private PlayerMovementSettings settings;

        [Tooltip("Kamera, relativ zu der gelaufen wird. Leer lassen, dann wird die Hauptkamera genommen.")]
        [SerializeField] private Transform cameraTransform;

        private CharacterController controller;
        private PlayerInputReader input;
        private PlayerGravity gravity;
        private PlayerActionState actionState;
        private Vector3 horizontalVelocity;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            input = GetComponent<PlayerInputReader>();
            gravity = GetComponent<PlayerGravity>();
            // Optional: ohne Kampf-Skripte läuft die Bewegung wie bisher
            actionState = GetComponent<PlayerActionState>();

            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            if (settings == null)
            {
                Debug.LogError("PlayerMovement: Bitte im Inspector das PlayerMovementSettings-Asset eintragen.", this);
                enabled = false;
            }
        }

        private void Update()
        {
            Vector3 moveDirection = GetCameraRelativeDirection(input.MoveInput);
            bool hasInput = moveDirection.sqrMagnitude > 0.0001f;

            // Zielgeschwindigkeit: Laufen oder Rennen
            float targetSpeed = input.IsSprintHeld ? settings.SprintSpeed : settings.WalkSpeed;
            if (actionState != null)
            {
                // Beim Angreifen und Blocken langsamer oder gar nicht
                targetSpeed *= actionState.MoveSpeedMultiplier;
            }
            Vector3 targetVelocity = moveDirection * targetSpeed;

            // Weich beschleunigen bzw. abbremsen, in der Luft schwächer
            float rate = hasInput ? settings.Acceleration : settings.Deceleration;
            bool isSlowingDown = targetVelocity.sqrMagnitude < horizontalVelocity.sqrMagnitude;
            if (actionState != null && actionState.DecelerationOverride > 0f && isSlowingDown)
            {
                // Beim Angriff weich ausrollen statt schlagartig stehen bleiben
                rate = actionState.DecelerationOverride;
            }
            if (!gravity.IsGrounded)
            {
                rate *= settings.AirControl;
            }
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, rate * Time.deltaTime);

            // Waagerechte und senkrechte Bewegung zusammen ausführen
            Vector3 velocity = horizontalVelocity + Vector3.up * gravity.VerticalVelocity;
            if (actionState != null)
            {
                // Rückstoß o. Ä. in dieselbe Bewegung einrechnen (nur ein Move pro Frame)
                velocity += actionState.ExternalVelocity;
            }
            controller.Move(velocity * Time.deltaTime);

            bool canRotate = actionState == null || actionState.CanRotate;
            if (hasInput && canRotate)
            {
                RotateTowards(moveDirection);
            }
        }

        /// <summary>Wandelt die Eingabe in eine Richtung in der Welt um, bezogen auf die Blickrichtung der Kamera.</summary>
        public Vector3 GetCameraRelativeDirection(Vector2 moveInput)
        {
            Vector3 forward = Vector3.forward;
            Vector3 right = Vector3.right;

            if (cameraTransform != null)
            {
                // Nur die waagerechte Blickrichtung zählt, sonst würde die Figur in den Boden laufen
                forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
                right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
            }

            return Vector3.ClampMagnitude(forward * moveInput.y + right * moveInput.x, 1f);
        }

        /// <summary>Waagerechte Blickrichtung der Kamera (ohne Kamera: Blickrichtung der Figur).</summary>
        public Vector3 GetCameraForward()
        {
            if (cameraTransform == null)
            {
                return transform.forward;
            }

            Vector3 forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up);
            return forward.sqrMagnitude > 0.0001f ? forward.normalized : transform.forward;
        }

        /// <summary>Dreht die Figur gleichmäßig in die angegebene Richtung.</summary>
        private void RotateTowards(Vector3 direction)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation,
                settings.TurnSpeed * Time.deltaTime);
        }
    }
}
