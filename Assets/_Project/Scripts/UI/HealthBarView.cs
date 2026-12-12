using UnityEngine;
using UnityEngine.UI;

namespace ProjectHorizon.UI
{
    /// <summary>
    /// Nur die Optik einer Lebensleiste: Rahmen, Hintergrund, Füllung und ein Streifen für gerade verlorenen Schaden.
    /// Welche Werte angezeigt werden, berechnet ein anderes Skript (z. B. PlayerHealthBar) und gibt sie über SetValues weiter.
    /// So lässt sich die Optik später austauschen, ohne die Logik anzufassen.
    /// </summary>
    public class HealthBarView : MonoBehaviour
    {
        [Header("Teile")]
        [Tooltip("Rahmen um die Leiste.")]
        [SerializeField] private Image frame;

        [Tooltip("Hintergrund hinter der Füllung.")]
        [SerializeField] private Image background;

        [Tooltip("Streifen, der den gerade verlorenen Schaden zeigt. Liegt hinter der Füllung.")]
        [SerializeField] private Image damageTrail;

        [Tooltip("Füllung für die aktuellen Lebenspunkte.")]
        [SerializeField] private Image fill;

        [Header("Farben")]
        [Tooltip("Farbe des Rahmens (Indigo).")]
        [SerializeField] private Color frameColor = new Color(0.239f, 0.169f, 0.482f);

        [Tooltip("Farbe des Hintergrunds (dunkles Indigo).")]
        [SerializeField] private Color backgroundColor = new Color(0.086f, 0.055f, 0.184f, 0.9f);

        [Tooltip("Farbe des Schadens-Streifens (Kupfer).")]
        [SerializeField] private Color damageTrailColor = new Color(0.784f, 0.459f, 0.2f);

        [Tooltip("Farbe der Füllung (Violett).")]
        [SerializeField] private Color fillColor = new Color(0.545f, 0.361f, 0.965f);

        private void Awake()
        {
            ApplyColors();
        }

        private void OnValidate()
        {
            // Farben auch im Editor sofort zeigen, wenn sie im Inspector geändert werden
            ApplyColors();
        }

        /// <param name="fillAmount">Anteil der Füllung, 0–1.</param>
        /// <param name="trailAmount">Anteil des Schadens-Streifens, 0–1 (mindestens so groß wie die Füllung).</param>
        public void SetValues(float fillAmount, float trailAmount)
        {
            SetWidth(fill, fillAmount);
            SetWidth(damageTrail, Mathf.Max(fillAmount, trailAmount));
        }

        /// <summary>Füllung von links: der rechte Anker wandert mit dem Anteil.</summary>
        private static void SetWidth(Image image, float amount)
        {
            if (image == null)
            {
                return;
            }

            RectTransform rect = image.rectTransform;
            rect.anchorMax = new Vector2(Mathf.Clamp01(amount), rect.anchorMax.y);
        }

        /// <summary>Überträgt die Farben aus dem Inspector auf die Teile der Leiste.</summary>
        public void ApplyColors()
        {
            SetColor(frame, frameColor);
            SetColor(background, backgroundColor);
            SetColor(damageTrail, damageTrailColor);
            SetColor(fill, fillColor);
        }

        private static void SetColor(Image image, Color color)
        {
            if (image != null)
            {
                image.color = color;
            }
        }
    }
}
