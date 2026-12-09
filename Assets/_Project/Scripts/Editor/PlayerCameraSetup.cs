using ProjectHorizon.Utilities;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectHorizon.EditorTools
{
    /// <summary>
    /// Richtet die Hauptkamera (Cinemachine Brain, CursorLock) und die Cinemachine-FreeLook-Kamera „PlayerCamera“ ein.
    /// Baut nach, was das Menü GameObject > Cinemachine > Targeted Cameras > FreeLook Camera anlegen würde.
    /// </summary>
    public static class PlayerCameraSetup
    {
        private const string PlayerCameraName = "PlayerCamera";
        private const string MainCameraTag = "MainCamera";
        private static readonly Vector3 StartPosition = new Vector3(0f, 3f, -12f);

        public static void SetUp(Transform cameraTarget, string inputActionsPath)
        {
            SetUpMainCamera();
            SetUpPlayerCamera(cameraTarget, inputActionsPath);
        }

        private static void SetUpMainCamera()
        {
            GameObject mainCamera = GameObject.FindWithTag(MainCameraTag);
            if (mainCamera == null)
            {
                mainCamera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                mainCamera.tag = MainCameraTag;
                Debug.Log($"{SetupUtility.LogPrefix} Keine Main Camera gefunden, neue angelegt.");
            }

            // Der Brain übergibt die Steuerung der echten Kamera an Cinemachine
            SetupUtility.GetOrAddComponent<CinemachineBrain>(mainCamera);
            SetupUtility.GetOrAddComponent<CursorLock>(mainCamera);
        }

        private static void SetUpPlayerCamera(Transform cameraTarget, string inputActionsPath)
        {
            GameObject playerCamera = SetupUtility.FindRootObject(PlayerCameraName);
            bool isNew = playerCamera == null;
            if (isNew)
            {
                playerCamera = new GameObject(PlayerCameraName);
                playerCamera.transform.position = StartPosition;
            }

            CinemachineCamera cinemachineCamera = SetupUtility.GetOrAddComponent<CinemachineCamera>(playerCamera);
            cinemachineCamera.Follow = cameraTarget;

            // Reihenfolge wichtig: erst der Orbit, dann die Eingabe, damit diese die Orbit-Achsen findet
            CinemachineOrbitalFollow orbitalFollow = playerCamera.GetComponent<CinemachineOrbitalFollow>();
            if (orbitalFollow == null)
            {
                orbitalFollow = playerCamera.AddComponent<CinemachineOrbitalFollow>();
                orbitalFollow.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.ThreeRing;
            }

            SetupUtility.GetOrAddComponent<CinemachineRotationComposer>(playerCamera);

            CinemachineInputAxisController axisController =
                SetupUtility.GetOrAddComponent<CinemachineInputAxisController>(playerCamera);
            axisController.SynchronizeControllers();
            AssignLookActions(axisController, inputActionsPath);

            // Wandkollision: Kamera rückt vor Hindernisse, die Spielerfigur selbst wird ignoriert
            CinemachineDeoccluder deoccluder = SetupUtility.GetOrAddComponent<CinemachineDeoccluder>(playerCamera);
            deoccluder.IgnoreTag = PlayerSetup.PlayerTag;
            deoccluder.AvoidObstacles.Enabled = true;

            Debug.Log(isNew
                ? $"{SetupUtility.LogPrefix} PlayerCamera angelegt."
                : $"{SetupUtility.LogPrefix} PlayerCamera vorhanden, fehlende Teile werden ergänzt.");
        }

        /// <summary>
        /// Trägt die Look-Aktion in die beiden Orbit-Achsen ein, falls Cinemachine dort noch nichts eingetragen hat.
        /// </summary>
        private static void AssignLookActions(CinemachineInputAxisController axisController, string inputActionsPath)
        {
            InputActionReference lookAction = inputActionsPath != null
                ? PlayerSetup.FindActionReference(inputActionsPath, "Look")
                : null;

            bool foundAnyLookAxis = false;
            foreach (var controller in axisController.Controllers)
            {
                bool isHorizontal = controller.Name == "Look Orbit X";
                bool isVertical = controller.Name == "Look Orbit Y";
                if (!isHorizontal && !isVertical)
                {
                    continue;
                }

                foundAnyLookAxis = true;
                if (controller.Input == null || controller.Input.InputAction != null)
                {
                    // Cinemachine hat schon eine Look-Aktion eingetragen, die bleibt
                    continue;
                }

                if (lookAction == null)
                {
                    Debug.LogWarning($"{SetupUtility.LogPrefix} Für „{controller.Name}“ fehlt die Look-Aktion. " +
                                     "Bitte an der PlayerCamera unter Cinemachine Input Axis Controller „Player/Look“ eintragen.",
                        axisController);
                    continue;
                }

                controller.Input.InputAction = lookAction;
                // Maus nach oben soll die Kamera nach oben schwenken, deshalb die Y-Achse umkehren
                controller.Input.Gain = isVertical ? -1f : 1f;
            }

            if (!foundAnyLookAxis)
            {
                Debug.LogWarning($"{SetupUtility.LogPrefix} Keine Orbit-Achsen am Cinemachine Input Axis Controller gefunden. " +
                                 "Bitte die PlayerCamera einmal anklicken und die Look-Aktionen prüfen.", axisController);
            }
        }
    }
}
