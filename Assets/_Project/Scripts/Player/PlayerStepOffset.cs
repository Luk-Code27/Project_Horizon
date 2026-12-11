using UnityEngine;

namespace ProjectHorizon.Player
{
    /// <summary>
    /// Nutzt die Step Offset des Character Controllers nur am Boden. In der Luft steht sie auf 0,
    /// damit die Figur bei einem Sprung nicht an Kisten- oder Plattformkanten hochgeschoben wird.
    /// Läuft nach PlayerGravity und vor PlayerMovement.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [DefaultExecutionOrder(-30)]
    public class PlayerStepOffset : MonoBehaviour
    {
        private CharacterController controller;
        private float groundStepOffset;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            // Den im Inspector eingestellten Wert als Wert für den Boden merken
            groundStepOffset = controller.stepOffset;
        }

        private void Update()
        {
            controller.stepOffset = controller.isGrounded ? groundStepOffset : 0f;
        }

        private void OnDisable()
        {
            // Beim Abschalten den ursprünglichen Wert wiederherstellen
            if (controller != null)
            {
                controller.stepOffset = groundStepOffset;
            }
        }
    }
}
