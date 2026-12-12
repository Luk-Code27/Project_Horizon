using ProjectHorizon.Combat;
using UnityEngine;

namespace ProjectHorizon.UI
{
    /// <summary>
    /// Logik des Lock-on-Markers: rechnet aus, wo der anvisierte Gegner auf dem Bildschirm ist, und ob der Marker
    /// zu sehen sein soll. Gezeichnet wird von LockOnMarkerView. Läuft nach der Kamera, damit der Marker nicht nachzieht.
    /// </summary>
    [DefaultExecutionOrder(10000)]
    public class LockOnMarker : MonoBehaviour
    {
        [Tooltip("Zielerfassung am Player.")]
        [SerializeField] private PlayerLockOn lockOn;

        [Tooltip("Optik des Markers.")]
        [SerializeField] private LockOnMarkerView view;

        [Tooltip("Kamera, aus deren Sicht der Marker gesetzt wird. Leer lassen, dann wird die Hauptkamera genommen.")]
        [SerializeField] private Camera viewCamera;

        private void Awake()
        {
            if (viewCamera == null)
            {
                viewCamera = Camera.main;
            }

            if (lockOn == null || view == null || viewCamera == null)
            {
                Debug.LogError("LockOnMarker: Bitte im Inspector PlayerLockOn (vom Player) und LockOnMarkerView eintragen " +
                               "und prüfen, ob es eine Main Camera gibt.", this);
                enabled = false;
                return;
            }

            view.SetVisible(false);
        }

        private void OnDisable()
        {
            if (view != null)
            {
                view.SetVisible(false);
            }
        }

        private void LateUpdate()
        {
            LockOnTarget target = lockOn.isActiveAndEnabled ? lockOn.CurrentTarget : null;
            if (target == null)
            {
                view.SetVisible(false);
                return;
            }

            Vector3 screenPoint = viewCamera.WorldToScreenPoint(target.FocusPoint);
            // Hinter der Kamera (z negativ): nichts anzeigen, sonst erschiene der Marker gespiegelt
            bool isInFront = screenPoint.z > 0f;
            view.SetVisible(isInFront);
            if (isInFront)
            {
                view.SetScreenPosition(screenPoint);
            }
        }
    }
}
