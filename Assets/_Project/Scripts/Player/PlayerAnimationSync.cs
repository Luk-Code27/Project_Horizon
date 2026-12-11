using UnityEngine;

namespace ProjectHorizon.Player
{
    /// <summary>
    /// Gibt die Werte der Bewegung (Geschwindigkeit, Bodenkontakt, Fallgeschwindigkeit) an den Animator der Figur weiter.
    /// Läuft nach PlayerMovement, damit die Geschwindigkeit aus demselben Frame stammt.
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(PlayerGravity))]
    [DefaultExecutionOrder(100)]
    public class PlayerAnimationSync : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int VerticalVelocityHash = Animator.StringToHash("VerticalVelocity");

        [Tooltip("Animator der sichtbaren Figur. Leer lassen, dann wird er in den Kind-Objekten gesucht.")]
        [SerializeField] private Animator animator;

        [Tooltip("Glättung der Geschwindigkeit in Sekunden, damit die Übergänge zwischen Stehen, Gehen und Rennen weich sind.")]
        [SerializeField, Range(0f, 0.5f)] private float speedDampTime = 0.1f;

        private CharacterController controller;
        private PlayerGravity gravity;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            gravity = GetComponent<PlayerGravity>();

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            if (animator == null)
            {
                Debug.LogError("PlayerAnimationSync: Kein Animator gefunden. Liegt die Figur als Kind unter dem Player?", this);
                enabled = false;
            }
        }

        private void Update()
        {
            // Tatsächliche waagerechte Geschwindigkeit: läuft die Figur gegen eine Wand, steht sie auch in der Animation
            Vector3 horizontalVelocity = controller.velocity;
            horizontalVelocity.y = 0f;

            animator.SetFloat(SpeedHash, horizontalVelocity.magnitude, speedDampTime, Time.deltaTime);
            animator.SetBool(IsGroundedHash, gravity.IsGrounded);
            animator.SetFloat(VerticalVelocityHash, gravity.VerticalVelocity);
        }
    }
}
