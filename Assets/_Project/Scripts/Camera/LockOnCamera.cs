using ProjectHorizon.Combat;
using Unity.Cinemachine;
using UnityEngine;

namespace ProjectHorizon.CameraControl
{
    /// <summary>
    /// Steuert die Cinemachine-Kamera „LockOnCamera“: Sie sitzt hinter der Figur und schaut auf eine Zielgruppe aus
    /// Figur und anvisiertem Gegner, so sind beide im Bild. Bei aktiver Zielerfassung bekommt sie Vorrang vor der
    /// freien Kamera (Cinemachine blendet weich über), und das Kameradrehen mit der Maus ist aus, weil die Maus dann
    /// das Ziel wechselt. Die Werte kommen aus PlayerLockOnSettings und lassen sich im Play Mode ändern.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class LockOnCamera : MonoBehaviour
    {
        private const int ActivePriority = 100;
        private const int InactivePriority = -100;

        [Header("Verweise (richtet „Testgelände erzeugen“ ein)")]
        [Tooltip("Zielerfassung am Player.")]
        [SerializeField] private PlayerLockOn lockOn;

        [Tooltip("Werte der Zielerfassung (PlayerLockOnSettings), hier stehen auch die Kamerawerte.")]
        [SerializeField] private PlayerLockOnSettings settings;

        [Tooltip("Die Cinemachine-Kamera für den Lock-on (dieses Objekt).")]
        [SerializeField] private CinemachineCamera lockOnCamera;

        [Tooltip("Folgen-Komponente der Lock-on-Kamera (Abstand und Dämpfung).")]
        [SerializeField] private CinemachineFollow follow;

        [Tooltip("Ausrichten-Komponente der Lock-on-Kamera (Schwenk-Dämpfung).")]
        [SerializeField] private CinemachineRotationComposer composer;

        [Tooltip("Zielgruppe aus Figur und Blickpunkt am Gegner, auf die die Kamera schaut.")]
        [SerializeField] private CinemachineTargetGroup targetGroup;

        [Tooltip("Blickpunkt am Gegner. Wandert bei einem Zielwechsel weich zum neuen Gegner.")]
        [SerializeField] private Transform focusPoint;

        [Tooltip("Mauseingabe der freien Kamera (Cinemachine Input Axis Controller an der PlayerCamera). Wird im Lock-on ausgeschaltet.")]
        [SerializeField] private Behaviour freeLookInput;

        [Tooltip("Cinemachine Brain an der Main Camera, für die Überblendzeit. Leer lassen, dann wird er an der Hauptkamera gesucht.")]
        [SerializeField] private CinemachineBrain brain;

        private bool wasLockedOn;
        private Vector3 focusVelocity;

        private void Awake()
        {
            if (brain == null && Camera.main != null)
            {
                brain = Camera.main.GetComponent<CinemachineBrain>();
            }

            if (lockOn == null || settings == null || lockOnCamera == null || follow == null || composer == null ||
                targetGroup == null || focusPoint == null)
            {
                Debug.LogError("LockOnCamera: Verweise fehlen. Bitte Project Horizon > Testgelände erzeugen ausführen.", this);
                enabled = false;
                return;
            }

            lockOnCamera.Priority = InactivePriority;
        }

        private void OnDisable()
        {
            if (lockOnCamera != null)
            {
                lockOnCamera.Priority = InactivePriority;
            }
            if (freeLookInput != null)
            {
                freeLookInput.enabled = true;
            }
            wasLockedOn = false;
        }

        private void LateUpdate()
        {
            bool isLockedOn = lockOn.isActiveAndEnabled && lockOn.IsLockedOn;

            ApplySettings();

            if (isLockedOn)
            {
                Vector3 targetPoint = lockOn.CurrentTarget.FocusPoint;
                if (!wasLockedOn)
                {
                    // Neu eingerastet: Blickpunkt sofort auf den Gegner, kein Wandern vom letzten Ziel her
                    focusPoint.position = targetPoint;
                    focusVelocity = Vector3.zero;
                }
                else
                {
                    focusPoint.position = Vector3.SmoothDamp(focusPoint.position, targetPoint, ref focusVelocity,
                        settings.CameraFocusSmoothTime);
                }
            }

            if (isLockedOn != wasLockedOn)
            {
                if (brain != null)
                {
                    brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut,
                        settings.CameraBlendTime);
                }

                lockOnCamera.Priority = isLockedOn ? ActivePriority : InactivePriority;
                if (freeLookInput != null)
                {
                    // Im Lock-on wechselt die Maus das Ziel, statt die Kamera zu drehen
                    freeLookInput.enabled = !isLockedOn;
                }
                wasLockedOn = isLockedOn;
            }
        }

        /// <summary>Überträgt die Kamerawerte aus dem Settings-Asset, damit Änderungen sofort wirken.</summary>
        private void ApplySettings()
        {
            follow.FollowOffset = settings.CameraOffset;
            follow.TrackerSettings.PositionDamping = settings.CameraPositionDamping;
            composer.Damping = settings.CameraAimDamping;

            // Erstes Mitglied ist die Figur, zweites der Blickpunkt am Gegner
            if (targetGroup.Targets.Count > 0)
            {
                targetGroup.Targets[0].Weight = settings.CameraPlayerWeight;
            }
        }
    }
}
