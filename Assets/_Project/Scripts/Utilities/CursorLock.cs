using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectHorizon.Utilities
{
    /// <summary>
    /// Sperrt und versteckt den Mauszeiger im Spiel. Esc gibt ihn frei, ein Linksklick sperrt ihn wieder.
    /// </summary>
    public class CursorLock : MonoBehaviour
    {
        [Tooltip("Mauszeiger beim Start sofort sperren und ausblenden.")]
        [SerializeField] private bool lockOnStart = true;

        private void Start()
        {
            if (lockOnStart)
            {
                SetLocked(true);
            }
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;

            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                SetLocked(false);
            }
            else if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            {
                SetLocked(true);
            }
        }

        private static void SetLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
