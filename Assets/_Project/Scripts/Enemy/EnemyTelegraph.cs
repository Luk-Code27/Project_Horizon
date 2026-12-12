using UnityEngine;

namespace ProjectHorizon.Enemy
{
    /// <summary>
    /// Macht das Ausholen des Gegners gut sichtbar: Ein kupferfarbenes Licht an der Figur wird während des Ausholens
    /// immer heller und erlischt beim Schlag schnell. Bewusst ein eigenes Licht statt einer Materialfarbe, damit es sich
    /// nicht mit dem roten Aufleuchten bei Treffern (EnemyHitReaction) in die Quere kommt.
    /// </summary>
    public class EnemyTelegraph : MonoBehaviour
    {
        [Tooltip("Licht, das beim Ausholen aufglüht (Kind-Objekt „TelegraphLight“).")]
        [SerializeField] private Light glowLight;

        [Tooltip("Farbe des Aufglühens (Kupfer).")]
        [SerializeField] private Color glowColor = new Color(0.9f, 0.5f, 0.2f);

        [Tooltip("Helligkeit des Lichts am Ende des Ausholens.")]
        [SerializeField, Range(0f, 30f)] private float maxIntensity = 6f;

        [Tooltip("So schnell erlischt das Licht nach dem Schlag (Anteil pro Sekunde).")]
        [SerializeField, Range(0.5f, 20f)] private float fadeSpeed = 6f;

        private float charge;
        private bool isCharging;

        private void Awake()
        {
            if (glowLight == null)
            {
                glowLight = GetComponentInChildren<Light>();
            }
            if (glowLight == null)
            {
                Debug.LogWarning("EnemyTelegraph: Kein Licht gefunden, das Ausholen ist nur an der Animation erkennbar.", this);
                enabled = false;
                return;
            }

            glowLight.color = glowColor;
            ApplyCharge();
        }

        /// <param name="amount">0 = Beginn des Ausholens, 1 = Schlag kommt jetzt.</param>
        public void SetCharge(float amount)
        {
            isCharging = true;
            charge = Mathf.Clamp01(amount);
        }

        /// <summary>Ausholen vorbei (Schlag oder Abbruch): Licht erlischt schnell.</summary>
        public void Release()
        {
            isCharging = false;
        }

        private void Update()
        {
            if (!isCharging)
            {
                charge = Mathf.MoveTowards(charge, 0f, fadeSpeed * Time.deltaTime);
            }
            ApplyCharge();
        }

        private void ApplyCharge()
        {
            // Quadratisch: erst langsam, kurz vor dem Schlag deutlich heller
            glowLight.intensity = charge * charge * maxIntensity;
            glowLight.enabled = charge > 0.001f;
        }
    }
}
