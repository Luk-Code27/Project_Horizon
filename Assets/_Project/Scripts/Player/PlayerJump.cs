using UnityEngine;

namespace ProjectHorizon.Player
{
    /// <summary>
    /// Lässt die Figur springen. Ein Sprung klappt auch kurz nach dem Verlassen einer Kante (Coyote Time)
    /// und wenn die Taste kurz vor der Landung gedrückt wurde (Sprung-Puffer).
    /// </summary>
    [RequireComponent(typeof(PlayerInputReader), typeof(PlayerGravity))]
    [DefaultExecutionOrder(-50)]
    public class PlayerJump : MonoBehaviour
    {
        [Tooltip("Daten-Asset mit den Bewegungswerten (PlayerMovementSettings).")]
        [SerializeField] private PlayerMovementSettings settings;

        private PlayerInputReader input;
        private PlayerGravity gravity;
        private PlayerActionState actionState;
        private float lastGroundedTime = float.NegativeInfinity;
        private float lastJumpPressedTime = float.NegativeInfinity;

        private void Awake()
        {
            input = GetComponent<PlayerInputReader>();
            gravity = GetComponent<PlayerGravity>();
            // Optional: ohne Kampf-Skripte wird nichts gesperrt
            actionState = GetComponent<PlayerActionState>();

            if (settings == null)
            {
                Debug.LogError("PlayerJump: Bitte im Inspector das PlayerMovementSettings-Asset eintragen.", this);
                enabled = false;
            }
        }

        private void Update()
        {
            if (gravity.IsGrounded)
            {
                lastGroundedTime = Time.time;
            }

            if (input.JumpPressedThisFrame)
            {
                lastJumpPressedTime = Time.time;
            }

            // Während eines Angriffs kein Sprung, und der Tastendruck wird auch nicht für später gespeichert
            if (actionState != null && !actionState.CanJump)
            {
                lastJumpPressedTime = float.NegativeInfinity;
                return;
            }

            bool jumpBuffered = Time.time - lastJumpPressedTime <= settings.JumpBufferTime;
            bool canJump = Time.time - lastGroundedTime <= settings.CoyoteTime;

            if (jumpBuffered && canJump)
            {
                // Startgeschwindigkeit, mit der die Figur genau die eingestellte Sprunghöhe erreicht
                float jumpVelocity = Mathf.Sqrt(2f * settings.JumpHeight * -settings.Gravity);
                gravity.SetVerticalVelocity(jumpVelocity);

                // Beide Zeiten zurücksetzen, damit ein Tastendruck nur einen Sprung auslöst
                lastJumpPressedTime = float.NegativeInfinity;
                lastGroundedTime = float.NegativeInfinity;
            }
        }
    }
}
