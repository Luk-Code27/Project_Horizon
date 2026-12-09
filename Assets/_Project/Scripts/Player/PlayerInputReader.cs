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

        /// <summary>Bewegungseingabe (x = links/rechts, y = vor/zurück), Länge höchstens 1.</summary>
        public Vector2 MoveInput { get; private set; }

        /// <summary>True, solange die Renn-Taste gehalten wird.</summary>
        public bool IsSprintHeld { get; private set; }

        /// <summary>True nur in dem Frame, in dem die Sprung-Taste gedrückt wurde.</summary>
        public bool JumpPressedThisFrame { get; private set; }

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
        }

        private void Update()
        {
            MoveInput = Vector2.ClampMagnitude(moveAction.action.ReadValue<Vector2>(), 1f);
            IsSprintHeld = sprintAction.action.IsPressed();
            JumpPressedThisFrame = jumpAction.action.WasPressedThisFrame();
        }
    }
}
