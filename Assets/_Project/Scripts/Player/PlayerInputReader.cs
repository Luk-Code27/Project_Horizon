using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectHorizon.Player
{
    /// <summary>
    /// Liest die Eingaben aus den Input Actions und stellt sie den anderen Spieler-Skripten bereit.
    /// Läuft vor allen anderen Spieler-Skripten, damit diese im selben Frame die aktuellen Eingaben sehen.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class PlayerInputReader : MonoBehaviour
    {
        [Header("Input Actions")]
        [Tooltip("Aktion für die Bewegung, hier „Player/Move“ aus InputSystem_Actions eintragen.")]
        [SerializeField] private InputActionReference moveAction;

        [Tooltip("Aktion für das Rennen, hier „Player/Sprint“ eintragen.")]
        [SerializeField] private InputActionReference sprintAction;

        [Tooltip("Aktion für das Springen, hier „Player/Jump“ eintragen.")]
        [SerializeField] private InputActionReference jumpAction;

        [Tooltip("Aktion für den Schwertangriff, hier „Player/Attack“ eintragen (linke Maustaste).")]
        [SerializeField] private InputActionReference attackAction;

        [Tooltip("Aktion für das Blocken, hier „Player/Block“ eintragen (rechte Maustaste).")]
        [SerializeField] private InputActionReference blockAction;

        /// <summary>Bewegungseingabe (x = links/rechts, y = vor/zurück), Länge höchstens 1.</summary>
        public Vector2 MoveInput { get; private set; }

        /// <summary>True, solange die Renn-Taste gehalten wird.</summary>
        public bool IsSprintHeld { get; private set; }

        /// <summary>True nur in dem Frame, in dem die Sprung-Taste gedrückt wurde.</summary>
        public bool JumpPressedThisFrame { get; private set; }

        /// <summary>True nur in dem Frame, in dem die Angriffs-Taste gedrückt wurde.</summary>
        public bool AttackPressedThisFrame { get; private set; }

        /// <summary>True nur in dem Frame, in dem die Angriffs-Taste losgelassen wurde.</summary>
        public bool AttackReleasedThisFrame { get; private set; }

        /// <summary>True, solange die Angriffs-Taste gehalten wird.</summary>
        public bool IsAttackHeld { get; private set; }

        /// <summary>True, solange die Block-Taste gehalten wird.</summary>
        public bool IsBlockHeld { get; private set; }

        private void OnEnable()
        {
            // Ohne alle drei Verweise kann die Figur nicht gesteuert werden
            if (moveAction == null || sprintAction == null || jumpAction == null)
            {
                Debug.LogError("PlayerInputReader: Bitte im Inspector Move, Sprint und Jump eintragen.", this);
                enabled = false;
                return;
            }

            moveAction.action.Enable();
            sprintAction.action.Enable();
            jumpAction.action.Enable();

            // Angriff und Block sind optional: ohne sie läuft die Bewegung trotzdem, aber es gibt einen Hinweis
            if (attackAction == null || blockAction == null)
            {
                Debug.LogWarning("PlayerInputReader: Attack oder Block ist nicht eingetragen, Angreifen bzw. Blocken geht nicht. " +
                                 "Bitte Project Horizon > Testgelände erzeugen ausführen.", this);
            }
            if (attackAction != null)
            {
                attackAction.action.Enable();
            }
            if (blockAction != null)
            {
                blockAction.action.Enable();
            }
        }

        private void Update()
        {
            MoveInput = Vector2.ClampMagnitude(moveAction.action.ReadValue<Vector2>(), 1f);
            IsSprintHeld = sprintAction.action.IsPressed();
            JumpPressedThisFrame = jumpAction.action.WasPressedThisFrame();
            AttackPressedThisFrame = attackAction != null && attackAction.action.WasPressedThisFrame();
            AttackReleasedThisFrame = attackAction != null && attackAction.action.WasReleasedThisFrame();
            IsAttackHeld = attackAction != null && attackAction.action.IsPressed();
            IsBlockHeld = blockAction != null && blockAction.action.IsPressed();
        }
    }
}
