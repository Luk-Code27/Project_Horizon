using ProjectHorizon.Combat;
using UnityEngine;

namespace ProjectHorizon.Player
{
    /// <summary>
    /// Gibt die Werte der Bewegung (Geschwindigkeit, Bodenkontakt, Fallgeschwindigkeit) an den Animator der Figur weiter.
    /// Läuft nach PlayerMovement, damit die Geschwindigkeit aus demselben Frame stammt.
    /// Mit Zielerfassung kommen Laufrichtung relativ zur Figur (MoveX/MoveZ) und die Überblendung zu den
    /// Strafe-Animationen (LockOnBlend) dazu.
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(PlayerGravity))]
    [DefaultExecutionOrder(100)]
    public class PlayerAnimationSync : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int VerticalVelocityHash = Animator.StringToHash("VerticalVelocity");
        private static readonly int MoveXHash = Animator.StringToHash("MoveX");
        private static readonly int MoveZHash = Animator.StringToHash("MoveZ");
        private static readonly int LockOnBlendHash = Animator.StringToHash("LockOnBlend");

        [Tooltip("Animator der sichtbaren Figur. Leer lassen, dann wird er in den Kind-Objekten gesucht.")]
        [SerializeField] private Animator animator;

        [Tooltip("Glättung der Geschwindigkeit in Sekunden, damit die Übergänge zwischen Stehen, Gehen und Rennen weich sind.")]
        [SerializeField, Range(0f, 0.5f)] private float speedDampTime = 0.1f;

        [Tooltip("Überblendzeit (ungefähre Sekunden) zwischen normaler Bewegung und den Strafe-Animationen im Lock-on.")]
        [SerializeField, Range(0f, 0.5f)] private float lockOnBlendDampTime = 0.15f;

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
        private PlayerLockOn lockOn;
        private bool hasLockOnParameters;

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
                return;
            }

            // Optional: Zielerfassung. Fehlen die Parameter, ist der Animator noch nicht neu gebaut.
            lockOn = GetComponent<PlayerLockOn>();
            hasLockOnParameters = HasParameter(MoveXHash) && HasParameter(MoveZHash) && HasParameter(LockOnBlendHash);
            if (lockOn != null && !hasLockOnParameters)
            {
                Debug.LogWarning("PlayerAnimationSync: Parameter MoveX, MoveZ oder LockOnBlend fehlen im Animator, im Lock-on " +
                                 "laufen deshalb die normalen Animationen. Bitte Project Horizon > Animator neu bauen ausführen.", this);
            }
        }

        private bool HasParameter(int nameHash)
        {
            foreach (AnimatorControllerParameter parameter in animator.parameters)
            {
                if (parameter.nameHash == nameHash)
                {
                    return true;
                }
            }
            return false;
        }

        private void Update()
        {
            // Tatsächliche waagerechte Geschwindigkeit: läuft die Figur gegen eine Wand, steht sie auch in der Animation
            Vector3 horizontalVelocity = controller.velocity;
            horizontalVelocity.y = 0f;

            animator.SetFloat(SpeedHash, horizontalVelocity.magnitude, speedDampTime, Time.deltaTime);
            animator.SetBool(IsGroundedHash, gravity.IsGrounded && HasGroundBelowCenter());
            animator.SetFloat(VerticalVelocityHash, gravity.VerticalVelocity);

            if (hasLockOnParameters)
            {
                // Laufrichtung relativ zur Figur: x = seitwärts (rechts positiv), z = vorwärts
                float moveX = Vector3.Dot(horizontalVelocity, transform.right);
                float moveZ = Vector3.Dot(horizontalVelocity, transform.forward);
                bool isStrafing = lockOn != null && lockOn.isActiveAndEnabled && lockOn.IsStrafing;

                animator.SetFloat(MoveXHash, moveX, speedDampTime, Time.deltaTime);
                animator.SetFloat(MoveZHash, moveZ, speedDampTime, Time.deltaTime);
                animator.SetFloat(LockOnBlendHash, isStrafing ? 1f : 0f, lockOnBlendDampTime, Time.deltaTime);
            }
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
