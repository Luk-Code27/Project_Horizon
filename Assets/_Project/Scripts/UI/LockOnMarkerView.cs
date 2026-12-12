using UnityEngine;
using UnityEngine.UI;

namespace ProjectHorizon.UI
{
    /// <summary>
    /// Nur die Optik des Lock-on-Markers: eine kleine Kupfer-Raute mit Indigo-Rand, die leicht pulsiert.
    /// Wo sie sitzt und wann sie zu sehen ist, bestimmt LockOnMarker. So lässt sich die Optik später austauschen.
    /// </summary>
    public class LockOnMarkerView : MonoBehaviour
    {
        [Header("Teile")]
        [Tooltip("Rand der Raute.")]
        [SerializeField] private Image frame;

        [Tooltip("Füllung der Raute.")]
        [SerializeField] private Image fill;

        [Tooltip("Gruppe zum Ein- und Ausblenden (am selben Objekt).")]
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Farben")]
        [Tooltip("Farbe des Rands (Indigo).")]
        [SerializeField] private Color frameColor = new Color(0.239f, 0.169f, 0.482f);

        [Tooltip("Farbe der Füllung (Kupfer).")]
        [SerializeField] private Color fillColor = new Color(0.784f, 0.459f, 0.2f);

        [Header("Bewegung")]
        [Tooltip("So stark pulsiert der Marker (0 = gar nicht, 0.15 = 15 % größer und kleiner).")]
        [SerializeField, Range(0f, 0.5f)] private float pulseAmount = 0.12f;

        [Tooltip("Pulsschläge pro Sekunde.")]
        [SerializeField, Range(0f, 5f)] private float pulseSpeed = 1.5f;

        [Tooltip("So schnell (Sekunden) blendet der Marker ein und aus.")]
        [SerializeField, Range(0.01f, 1f)] private float fadeTime = 0.1f;

        private bool isVisible;

        private void Awake()
        {
            ApplyColors();
        }

        private void OnValidate()
        {
            ApplyColors();
        }

        private void Update()
        {
            if (canvasGroup != null)
            {
                float targetAlpha = isVisible ? 1f : 0f;
                canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, targetAlpha, Time.unscaledDeltaTime / fadeTime);
            }

            float pulse = 1f + Mathf.Sin(Time.unscaledTime * pulseSpeed * Mathf.PI * 2f) * pulseAmount;
            transform.localScale = Vector3.one * pulse;
        }

        public void SetVisible(bool visible)
        {
            isVisible = visible;
            if (canvasGroup == null)
            {
                gameObject.SetActive(visible);
            }
        }

        /// <summary>Setzt den Marker auf einen Punkt in Bildschirm-Pixeln (Screen Space Overlay).</summary>
        public void SetScreenPosition(Vector2 screenPosition)
        {
            transform.position = screenPosition;
        }

        /// <summary>Überträgt die Farben aus dem Inspector auf die Teile des Markers.</summary>
        public void ApplyColors()
        {
            if (frame != null)
            {
                frame.color = frameColor;
            }
            if (fill != null)
            {
                fill.color = fillColor;
            }
        }
    }
}
