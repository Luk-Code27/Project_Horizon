using System.Linq;
using ProjectHorizon.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectHorizon.EditorTools
{
    /// <summary>
    /// Legt die Spielerfigur (Kapsel) mit allen Komponenten an oder vervollständigt eine vorhandene.
    /// </summary>
    public static class PlayerSetup
    {
        public const string PlayerName = "Player";
        public const string PlayerTag = "Player";
        public const string CameraTargetName = "CameraTarget";
        private const string SettingsPath = "Assets/_Project/ScriptableObjects/PlayerMovementSettings.asset";
        private static readonly Vector3 StartPosition = new Vector3(0f, 1f, -5f);
        // Unity-Standardwerte des Character Controllers und die Werte passend zur Mixamo-Figur
        private const float DefaultControllerHeight = 2f;
        private const float DefaultControllerRadius = 0.5f;
        private const float ModelControllerHeight = 1.8f;
        private const float ModelControllerRadius = 0.3f;
        private const float ModelControllerSkinWidth = 0.03f;
        private static readonly Vector3 CameraTargetOffset = new Vector3(0f, 0.6f, 0f);

        /// <summary>
        /// Richtet den Player ein und gibt das CameraTarget zurück (für die Kamera).
        /// </summary>
        public static Transform SetUp(string inputActionsPath, AnimatorController animatorController)
        {
            GameObject player = SetupUtility.FindRootObject(PlayerName);
            if (player == null)
            {
                player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                player.name = PlayerName;
                player.transform.SetPositionAndRotation(StartPosition, Quaternion.identity);
                Debug.Log($"{SetupUtility.LogPrefix} Player angelegt.");
            }
            else
            {
                Debug.Log($"{SetupUtility.LogPrefix} Player vorhanden, fehlende Teile werden ergänzt.");
            }

            player.tag = PlayerTag;

            // Der Character Controller bringt einen eigenen Collider mit, der Capsule Collider stört nur
            CapsuleCollider capsuleCollider = player.GetComponent<CapsuleCollider>();
            if (capsuleCollider != null)
            {
                Object.DestroyImmediate(capsuleCollider);
            }

            CharacterController controller = SetupUtility.GetOrAddComponent<CharacterController>(player);
            FitControllerToModel(controller);
            SetupUtility.GetOrAddComponent<PlayerStepOffset>(player);
            PlayerInputReader inputReader = SetupUtility.GetOrAddComponent<PlayerInputReader>(player);
            PlayerGravity gravity = SetupUtility.GetOrAddComponent<PlayerGravity>(player);
            PlayerMovement movement = SetupUtility.GetOrAddComponent<PlayerMovement>(player);
            PlayerJump jump = SetupUtility.GetOrAddComponent<PlayerJump>(player);

            AssignInputActions(inputReader, inputActionsPath);
            AssignSettings(gravity, movement, jump);
            PlayerModelSetup.SetUp(player, animatorController);

            return GetOrCreateCameraTarget(player.transform);
        }

        /// <summary>
        /// Passt die Kapsel an die Figur an (etwa 1,8 m groß, schmale Schultern), aber nur solange der
        /// Character Controller noch auf Unitys Standardwerten steht. Eigene Werte bleiben unangetastet.
        /// Die Unterkante bleibt dabei an derselben Stelle, die Figur wird danach passend dazu gesetzt.
        /// </summary>
        private static void FitControllerToModel(CharacterController controller)
        {
            bool hasDefaultSize = Mathf.Approximately(controller.height, DefaultControllerHeight) &&
                                  Mathf.Approximately(controller.radius, DefaultControllerRadius);
            if (!hasDefaultSize)
            {
                return;
            }

            float bottom = controller.center.y - controller.height * 0.5f;
            controller.height = ModelControllerHeight;
            controller.radius = ModelControllerRadius;
            controller.skinWidth = ModelControllerSkinWidth;
            controller.center = new Vector3(0f, bottom + ModelControllerHeight * 0.5f, 0f);
            Debug.Log($"{SetupUtility.LogPrefix} Character Controller an die Figur angepasst " +
                      $"(Höhe {ModelControllerHeight} m, Radius {ModelControllerRadius} m, Skin Width {ModelControllerSkinWidth} m).");
        }

        /// <summary>Sucht die InputActionReference zu einer Aktion in der Action Map „Player“.</summary>
        public static InputActionReference FindActionReference(string inputActionsPath, string actionName)
        {
            InputActionReference reference = AssetDatabase.LoadAllAssetsAtPath(inputActionsPath)
                .OfType<InputActionReference>()
                .FirstOrDefault(r => r.action != null && r.action.name == actionName &&
                                     r.action.actionMap != null && r.action.actionMap.name == "Player");

            if (reference == null)
            {
                Debug.LogError($"{SetupUtility.LogPrefix} Aktion „Player/{actionName}“ in {inputActionsPath} nicht gefunden. " +
                               "Bitte im Inspector von Hand eintragen.");
            }

            return reference;
        }

        private static void AssignInputActions(PlayerInputReader inputReader, string inputActionsPath)
        {
            if (inputActionsPath == null)
            {
                Debug.LogError($"{SetupUtility.LogPrefix} Ohne InputSystem_Actions können Move, Sprint, Jump, Attack, Block, LockOn und Look " +
                               "nicht eingetragen werden. Bitte im Inspector von Hand eintragen.", inputReader);
                return;
            }

            SetupUtility.SetSerializedReference(inputReader, "moveAction", FindActionReference(inputActionsPath, "Move"));
            SetupUtility.SetSerializedReference(inputReader, "sprintAction", FindActionReference(inputActionsPath, "Sprint"));
            SetupUtility.SetSerializedReference(inputReader, "jumpAction", FindActionReference(inputActionsPath, "Jump"));
            SetupUtility.SetSerializedReference(inputReader, "attackAction", FindActionReference(inputActionsPath, "Attack"));
            SetupUtility.SetSerializedReference(inputReader, "blockAction", FindActionReference(inputActionsPath, "Block"));
            SetupUtility.SetSerializedReference(inputReader, "lockOnAction", FindActionReference(inputActionsPath, "LockOn"));
            SetupUtility.SetSerializedReference(inputReader, "lookAction", FindActionReference(inputActionsPath, "Look"));
        }

        private static void AssignSettings(PlayerGravity gravity, PlayerMovement movement, PlayerJump jump)
        {
            PlayerMovementSettings settings = AssetDatabase.LoadAssetAtPath<PlayerMovementSettings>(SettingsPath);
            if (settings == null)
            {
                Debug.LogError($"{SetupUtility.LogPrefix} {SettingsPath} nicht gefunden. Bitte das Asset über " +
                               "Rechtsklick > Create > Project Horizon > Player Movement Settings neu anlegen und eintragen.");
                return;
            }

            SetupUtility.SetSerializedReference(gravity, "settings", settings);
            SetupUtility.SetSerializedReference(movement, "settings", settings);
            SetupUtility.SetSerializedReference(jump, "settings", settings);
        }

        private static Transform GetOrCreateCameraTarget(Transform player)
        {
            Transform cameraTarget = player.Find(CameraTargetName);
            if (cameraTarget == null)
            {
                cameraTarget = new GameObject(CameraTargetName).transform;
                cameraTarget.SetParent(player, false);
                cameraTarget.localPosition = CameraTargetOffset;
            }

            return cameraTarget;
        }
    }
}
