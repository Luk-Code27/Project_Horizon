using ProjectHorizon.Player;
using UnityEngine;

namespace ProjectHorizon.Combat
{
    /// <summary>
    /// Blocken mit dem Schild, solange die rechte Maustaste gehalten wird. Die Animation läuft nur im
    /// Oberkörper, die Beine laufen weiter. Was ein geblockter Treffer bewirkt (weniger Schaden, Parade),
    /// entscheidet PlayerDamageReceiver über IsBlocking und BlockStartTime in PlayerActionState.
    /// </summary>
    [RequireComponent(typeof(PlayerInputReader), typeof(PlayerActionState))]
    [DefaultExecutionOrder(-60)]
    public class PlayerBlock : MonoBehaviour
    {
        private static readonly int IsBlockingHash = Animator.StringToHash("IsBlocking");

        [Tooltip("Daten-Asset mit den Kampfwerten (PlayerCombatSettings).")]
        [SerializeField] private PlayerCombatSettings settings;

        [Tooltip("Animator der sichtbaren Figur. Leer lassen, dann wird er in den Kind-Objekten gesucht.")]
        [SerializeField] private Animator animator;

        private PlayerInputReader input;
        private PlayerActionState actionState;

        private void Awake()
        {
            input = GetComponent<PlayerInputReader>();
            actionState = GetComponent<PlayerActionState>();

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            if (settings == null || animator == null)
            {
                Debug.LogError("PlayerBlock: Bitte im Inspector das PlayerCombatSettings-Asset eintragen " +
                               "und prüfen, ob die Figur einen Animator hat.", this);
                enabled = false;
                return;
            }

            if (!HasParameter(animator, IsBlockingHash))
            {
                Debug.LogError("PlayerBlock: Parameter „IsBlocking“ fehlt im Animator. " +
                               "Bitte Project Horizon > Animator neu bauen ausführen.", this);
                enabled = false;
            }
        }

        private static bool HasParameter(Animator target, int nameHash)
        {
            foreach (AnimatorControllerParameter parameter in target.parameters)
            {
                if (parameter.nameHash == nameHash)
                {
                    return true;
                }
            }
            return false;
        }

        private void OnDisable()
        {
            if (actionState != null)
            {
                actionState.SetBlocking(false, 1f);
            }
        }

        private void Update()
        {
            // Während eines Schlags, nach einem Treffer und bewusstlos wird nicht geblockt, danach sofort, falls die Taste noch gehalten wird
            bool blocking = input.IsBlockHeld && !actionState.IsAttacking && actionState.CanBlock;

            actionState.SetBlocking(blocking, settings.BlockMoveSpeedMultiplier);
            animator.SetBool(IsBlockingHash, blocking);
        }
    }
}
