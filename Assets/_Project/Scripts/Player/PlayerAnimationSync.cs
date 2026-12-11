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

        [Header("Bodenprüfung für die Landung")]
        [Tooltip("Wie weit unter der Kapsel noch Boden gefunden werden muss (m). Groß genug für Rampe und Treppenstufen, " +
                 "klein genug, damit die Landung an Kistenkanten erst startet, wenn die Mitte der Figur über der Kiste ist.")]
        [SerializeField, Range(0.05f, 1f)] private float groundCheckTolerance = 0.35f;

        [Tooltip("Radius der Prüfkugel (m). Etwas Breite macht die Prüfung an Stufenkanten zuverlässiger.")]
        [SerializeField, Range(0.01f, 0.3f)] private float groundCheckRadius = 0.1f;

        [Tooltip("Ebenen, die als Boden zählen.")]
        [SerializeField] private LayerMask groundLayers = ~0;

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
            animator.SetBool(IsGroundedHash, gravity.IsGrounded && HasGroundBelowCenter());
            animator.SetFloat(VerticalVelocityHash, gravity.VerticalVelocity);
        }

        /// <summary>
        /// Prüft mit einer kleinen Kugel direkt unter der Mitte der Kapsel, ob dort wirklich Boden ist.
        /// Der Character Controller meldet Bodenkontakt schon, wenn nur die Rundung eine Kante berührt.
        /// </summary>
        private bool HasGroundBelowCenter()
        {
            // Start im Mittelpunkt der unteren Halbkugel der Kapsel
            float bottomSphereOffset = controller.height * 0.5f - controller.radius;
            Vector3 origin = transform.TransformPoint(controller.center) + Vector3.down * bottomSphereOffset;

            // Bis zur Unterkante der Kapsel, plus Skin Width, plus Toleranz (deckt Rampe und Treppenstufen ab)
            float distance = controller.radius + controller.skinWidth + groundCheckTolerance - groundCheckRadius;
            return Physics.SphereCast(origin, groundCheckRadius, Vector3.down, out _, distance, groundLayers,
                QueryTriggerInteraction.Ignore);
        }
    }
}
