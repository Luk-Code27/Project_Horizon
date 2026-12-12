using ProjectHorizon.CameraControl;
using ProjectHorizon.Combat;
using ProjectHorizon.UI;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectHorizon.EditorTools
{
    /// <summary>
    /// Richtet die Zielerfassung (Lock-on) ein: Daten-Asset PlayerLockOnSettings, PlayerLockOn am Player,
    /// die Cinemachine-Kamera „LockOnCamera“ mit Zielgruppe aus Figur und Gegner, und den Kupfer-Marker im HUD.
    /// Vorhandenes bleibt erhalten, nur Fehlendes wird ergänzt.
    /// </summary>
    public static class PlayerLockOnSetup
    {
        private const string SettingsPath = "Assets/_Project/ScriptableObjects/PlayerLockOnSettings.asset";
        private const string LockOnCameraName = "LockOnCamera";
        private const string TargetGroupName = "LockOnTargetGroup";
        private const string FocusPointName = "LockOnFocus";
        private const string PlayerCameraName = "PlayerCamera";
        private const string HudName = "HUD";
        private const string FaderName = "ScreenFade";
        private const string MarkerName = "LockOnMarker";

        // Marker: Raute mit 26 Einheiten Kantenlänge (bei 1920 × 1080), Rand 4 Einheiten
        private const float MarkerSize = 26f;
        private const float MarkerFrameThickness = 4f;

        public static void SetUp(GameObject player, Transform cameraTarget)
        {
            PlayerLockOnSettings settings = GetOrCreateSettings();

            PlayerLockOn lockOn = SetupUtility.GetOrAddComponent<PlayerLockOn>(player);
            SetupUtility.SetSerializedReference(lockOn, "settings", settings);

            SetUpCamera(lockOn, settings, cameraTarget);
            SetUpMarker(lockOn);

            Debug.Log($"{SetupUtility.LogPrefix} Zielerfassung am Player eingerichtet.");
        }

        private static void SetUpCamera(PlayerLockOn lockOn, PlayerLockOnSettings settings, Transform cameraTarget)
        {
            // Zielgruppe: Figur und Blickpunkt am Gegner, die Kamera schaut auf die Mitte dazwischen
            GameObject groupObject = SetupUtility.FindRootObject(TargetGroupName);
            if (groupObject == null)
            {
                groupObject = new GameObject(TargetGroupName);
                Debug.Log($"{SetupUtility.LogPrefix} {TargetGroupName} angelegt.");
            }
            CinemachineTargetGroup targetGroup = SetupUtility.GetOrAddComponent<CinemachineTargetGroup>(groupObject);

            Transform focusPoint = groupObject.transform.Find(FocusPointName);
            if (focusPoint == null)
            {
                focusPoint = new GameObject(FocusPointName).transform;
                focusPoint.SetParent(groupObject.transform, false);
            }

            bool hasExpectedMembers = targetGroup.Targets.Count == 2 &&
                                      targetGroup.Targets[0].Object == cameraTarget &&
                                      targetGroup.Targets[1].Object == focusPoint;
            if (!hasExpectedMembers)
            {
                targetGroup.Targets.Clear();
                targetGroup.AddMember(cameraTarget, settings.CameraPlayerWeight, 0.5f);
                targetGroup.AddMember(focusPoint, 1f, 0.5f);
            }

            // Lock-on-Kamera: folgt der Figur von hinten (dreht mit ihr mit) und schaut auf die Zielgruppe
            GameObject cameraObject = SetupUtility.FindRootObject(LockOnCameraName);
            bool isNew = cameraObject == null;
            if (isNew)
            {
                cameraObject = new GameObject(LockOnCameraName);
                cameraObject.transform.position = cameraTarget.TransformPoint(settings.CameraOffset);
            }

            CinemachineCamera lockOnCamera = SetupUtility.GetOrAddComponent<CinemachineCamera>(cameraObject);
            lockOnCamera.Follow = cameraTarget;
            lockOnCamera.LookAt = groupObject.transform;
            lockOnCamera.Priority = -100;
            lockOnCamera.BlendHint |= CinemachineCore.BlendHints.InheritPosition;

            CinemachineFollow follow = cameraObject.GetComponent<CinemachineFollow>();
            if (follow == null)
            {
                follow = cameraObject.AddComponent<CinemachineFollow>();
                follow.TrackerSettings.BindingMode = BindingMode.LockToTargetWithWorldUp;
                follow.FollowOffset = settings.CameraOffset;
            }
            CinemachineRotationComposer composer = SetupUtility.GetOrAddComponent<CinemachineRotationComposer>(cameraObject);

            // Wandkollision wie bei der freien Kamera
            CinemachineDeoccluder deoccluder = SetupUtility.GetOrAddComponent<CinemachineDeoccluder>(cameraObject);
            deoccluder.IgnoreTag = PlayerSetup.PlayerTag;
            deoccluder.AvoidObstacles.Enabled = true;

            LockOnCamera controller = SetupUtility.GetOrAddComponent<LockOnCamera>(cameraObject);
            SetupUtility.SetSerializedReference(controller, "lockOn", lockOn);
            SetupUtility.SetSerializedReference(controller, "settings", settings);
            SetupUtility.SetSerializedReference(controller, "lockOnCamera", lockOnCamera);
            SetupUtility.SetSerializedReference(controller, "follow", follow);
            SetupUtility.SetSerializedReference(controller, "composer", composer);
            SetupUtility.SetSerializedReference(controller, "targetGroup", targetGroup);
            SetupUtility.SetSerializedReference(controller, "focusPoint", focusPoint);

            GameObject mainCamera = GameObject.FindWithTag("MainCamera");
            if (mainCamera != null && mainCamera.TryGetComponent(out CinemachineBrain brain))
            {
                SetupUtility.SetSerializedReference(controller, "brain", brain);
            }

            // Freie Kamera: Mauseingabe im Lock-on aus, und beim Zurückwechseln an der Stelle der Lock-on-Kamera weitermachen
            GameObject playerCamera = SetupUtility.FindRootObject(PlayerCameraName);
            if (playerCamera != null)
            {
                if (playerCamera.TryGetComponent(out CinemachineInputAxisController axisController))
                {
                    SetupUtility.SetSerializedReference(controller, "freeLookInput", axisController);
                }
                if (playerCamera.TryGetComponent(out CinemachineCamera freeLookCamera))
                {
                    freeLookCamera.BlendHint |= CinemachineCore.BlendHints.InheritPosition;
                }
            }
            else
            {
                Debug.LogWarning($"{SetupUtility.LogPrefix} {PlayerCameraName} nicht gefunden, die Maus dreht im Lock-on weiter die Kamera.");
            }

            Debug.Log(isNew
                ? $"{SetupUtility.LogPrefix} {LockOnCameraName} angelegt."
                : $"{SetupUtility.LogPrefix} {LockOnCameraName} vorhanden, fehlende Teile werden ergänzt.");
        }

        /// <summary>Kupfer-Raute im HUD, unter der Abblend-Fläche.</summary>
        private static void SetUpMarker(PlayerLockOn lockOn)
        {
            GameObject hud = SetupUtility.FindRootObject(HudName);
            if (hud == null)
            {
                Debug.LogWarning($"{SetupUtility.LogPrefix} HUD nicht gefunden, kein Lock-on-Marker angelegt.");
                return;
            }

            Transform marker = hud.transform.Find(MarkerName);
            if (marker == null)
            {
                marker = CreateMarker(hud.transform);
                Debug.Log($"{SetupUtility.LogPrefix} Lock-on-Marker im HUD angelegt.");
            }

            if (marker.TryGetComponent(out LockOnMarker logic))
            {
                SetupUtility.SetSerializedReference(logic, "lockOn", lockOn);
            }

            // Abblenden bleibt ganz oben
            Transform fader = hud.transform.Find(FaderName);
            if (fader != null)
            {
                fader.SetAsLastSibling();
            }
        }

        private static Transform CreateMarker(Transform hud)
        {
            GameObject markerObject = new GameObject(MarkerName, typeof(RectTransform), typeof(CanvasGroup));
            RectTransform markerRect = markerObject.GetComponent<RectTransform>();
            markerRect.SetParent(hud, false);
            markerRect.anchorMin = Vector2.zero;
            markerRect.anchorMax = Vector2.zero;
            markerRect.sizeDelta = Vector2.one * MarkerSize;

            CanvasGroup group = markerObject.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            // Um 45° gedrehtes Quadrat = Raute
            GameObject diamond = new GameObject("Diamond", typeof(RectTransform));
            RectTransform diamondRect = diamond.GetComponent<RectTransform>();
            diamondRect.SetParent(markerRect, false);
            diamondRect.anchorMin = Vector2.zero;
            diamondRect.anchorMax = Vector2.one;
            diamondRect.offsetMin = Vector2.zero;
            diamondRect.offsetMax = Vector2.zero;
            diamondRect.localRotation = Quaternion.Euler(0f, 0f, 45f);

            Image frame = CreateImage("Frame", diamondRect, 0f);
            Image fill = CreateImage("Fill", frame.rectTransform, MarkerFrameThickness);

            LockOnMarkerView view = markerObject.AddComponent<LockOnMarkerView>();
            SetupUtility.SetSerializedReference(view, "frame", frame);
            SetupUtility.SetSerializedReference(view, "fill", fill);
            SetupUtility.SetSerializedReference(view, "canvasGroup", group);
            view.ApplyColors();

            LockOnMarker logic = markerObject.AddComponent<LockOnMarker>();
            SetupUtility.SetSerializedReference(logic, "view", view);

            return markerRect;
        }

        /// <summary>UI-Bild, das sein Eltern-Objekt bis auf einen Rand ausfüllt. Die Farbe setzt LockOnMarkerView.</summary>
        private static Image CreateImage(string name, RectTransform parent, float inset)
        {
            GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            RectTransform rect = imageObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.one * inset;
            rect.offsetMax = -Vector2.one * inset;

            Image image = imageObject.GetComponent<Image>();
            image.raycastTarget = false;
            return image;
        }

        private static PlayerLockOnSettings GetOrCreateSettings()
        {
            PlayerLockOnSettings settings = AssetDatabase.LoadAssetAtPath<PlayerLockOnSettings>(SettingsPath);
            if (settings != null)
            {
                return settings;
            }

            // Neues Asset mit den Standardwerten aus PlayerLockOnSettings
            settings = ScriptableObject.CreateInstance<PlayerLockOnSettings>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"{SetupUtility.LogPrefix} Werte der Zielerfassung angelegt: {SettingsPath}");
            return settings;
        }
    }
}
