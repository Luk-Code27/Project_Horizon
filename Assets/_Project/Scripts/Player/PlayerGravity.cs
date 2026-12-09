using UnityEngine;

namespace ProjectHorizon.Player
{
    /// <summary>
    /// Berechnet die senkrechte Geschwindigkeit der Figur (Fallen, Sprungkraft).
    /// Die eigentliche Bewegung führt PlayerMovement aus.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [DefaultExecutionOrder(-40)]
    public class PlayerGravity : MonoBehaviour
    {
        [Tooltip("Daten-Asset mit den Bewegungswerten (PlayerMovementSettings).")]
        [SerializeField] private PlayerMovementSettings settings;

        private CharacterController controller;

        /// <summary>Aktuelle senkrechte Geschwindigkeit in m/s (positiv = nach oben).</summary>
        public float VerticalVelocity { get; private set; }

        /// <summary>True, wenn die Figur beim letzten Bewegen den Boden berührt hat.</summary>
        public bool IsGrounded => controller.isGrounded;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();

            if (settings == null)
            {
                Debug.LogError("PlayerGravity: Bitte im Inspector das PlayerMovementSettings-Asset eintragen.", this);
                enabled = false;
            }
        }

        private void Update()
        {
            // Mit dem Kopf an eine Decke gestoßen: Aufwärtsbewegung sofort stoppen
            if ((controller.collisionFlags & CollisionFlags.Above) != 0 && VerticalVelocity > 0f)
            {
                VerticalVelocity = 0f;
            }

            if (controller.isGrounded && VerticalVelocity < 0f)
            {
                // Am Boden leicht nach unten drücken, damit die Figur auf Rampen und Stufen haften bleibt
                VerticalVelocity = settings.GroundedStickVelocity;
            }
            else
            {
                VerticalVelocity += settings.Gravity * Time.deltaTime;
                VerticalVelocity = Mathf.Max(VerticalVelocity, settings.MaxFallSpeed);
            }
        }

        /// <summary>Setzt die senkrechte Geschwindigkeit, z. B. beim Absprung.</summary>
        public void SetVerticalVelocity(float velocity)
        {
            VerticalVelocity = velocity;
        }
    }
}
