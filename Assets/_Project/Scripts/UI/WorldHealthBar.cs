using ProjectHorizon.Combat;
using UnityEngine;

namespace ProjectHorizon.UI
{
    /// <summary>
    /// Kleiner Lebensbalken über dem Kopf eines Ziels (World-Space-Canvas). Zeigt immer zur Kamera
    /// und wird ausgeblendet, solange das Ziel kampfunfähig ist.
    /// </summary>
    public class WorldHealthBar : MonoBehaviour
    {
        [Tooltip("Lebenspunkte, die angezeigt werden. Leer lassen, dann wird Health im Eltern-Objekt gesucht.")]
        [SerializeField] private Health health;

        [Tooltip("Füllung des Balkens (RectTransform). Ihre Breite zeigt den Anteil der Lebenspunkte.")]
        [SerializeField] private RectTransform fill;

        [Tooltip("Inhalt des Balkens, der beim Kampfunfähig-Werden ausgeblendet wird (z. B. der Hintergrund).")]
        [SerializeField] private GameObject content;

        private Transform cameraTransform;

        private void Awake()
        {
            if (health == null)
            {
                health = GetComponentInParent<Health>();
            }
            if (Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            if (health == null || fill == null)
            {
                Debug.LogError("WorldHealthBar: Bitte im Inspector Health und Fill eintragen.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (health == null)
            {
                return;
            }
            health.Changed += Refresh;
            Refresh(health);
        }

        private void OnDisable()
        {
            if (health != null)
            {
                health.Changed -= Refresh;
            }
        }

        private void Start()
        {
            // Health setzt seine Lebenspunkte im Awake, deshalb hier noch einmal sicher aktualisieren
            Refresh(health);
        }

        private void LateUpdate()
        {
            // Balken immer parallel zum Bildschirm, damit er aus jeder Richtung lesbar ist
            if (cameraTransform != null)
            {
                transform.rotation = cameraTransform.rotation;
            }
        }

        private void Refresh(Health target)
        {
            if (fill == null)
            {
                return;
            }

            // Füllung von links: rechter Anker wandert mit dem Anteil der Lebenspunkte
            fill.anchorMax = new Vector2(Mathf.Clamp01(target.Fraction), 1f);

            if (content != null)
            {
                content.SetActive(!target.IsDefeated);
            }
        }
    }
}
