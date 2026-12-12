using ProjectHorizon.Combat;
using UnityEngine;

namespace ProjectHorizon.UI
{
    /// <summary>
    /// Logik der Lebensleiste: liest die Lebenspunkte des Spielers und rechnet aus, was angezeigt wird.
    /// Die Füllung folgt dem Schaden weich, der Schadens-Streifen bleibt kurz stehen und läuft dann langsam hinterher.
    /// Beim Auffüllen springen beide sofort hoch. Gezeichnet wird von HealthBarView.
    /// </summary>
    public class PlayerHealthBar : MonoBehaviour
    {
        [Tooltip("Lebenspunkte des Spielers.")]
        [SerializeField] private Health health;

        [Tooltip("Optik der Leiste.")]
        [SerializeField] private HealthBarView view;

        [Header("Verhalten")]
        [Tooltip("So schnell (ungefähre Sekunden) folgt die Füllung einem Treffer.")]
        [SerializeField, Range(0.01f, 1f)] private float fillSmoothTime = 0.12f;

        [Tooltip("So lange (Sekunden) bleibt der Schadens-Streifen nach einem Treffer stehen.")]
        [SerializeField, Range(0f, 2f)] private float trailDelay = 0.5f;

        [Tooltip("So schnell läuft der Schadens-Streifen danach hinterher (Anteil der Leiste pro Sekunde).")]
        [SerializeField, Range(0.05f, 3f)] private float trailSpeed = 0.6f;

        private float shownFill = 1f;
        private float shownTrail = 1f;
        private float fillVelocity;
        private float lastDamageTime = float.NegativeInfinity;
        private float lastFraction = 1f;

        private void Awake()
        {
            if (health == null || view == null)
            {
                Debug.LogError("PlayerHealthBar: Bitte im Inspector Health (vom Player) und HealthBarView eintragen.", this);
                enabled = false;
            }
        }

        private void Start()
        {
            // Health setzt sein Leben im Awake, deshalb erst hier den Startwert übernehmen
            lastFraction = health.Fraction;
            shownFill = lastFraction;
            shownTrail = lastFraction;
            view.SetValues(shownFill, shownTrail);
        }

        private void Update()
        {
            float target = Mathf.Clamp01(health.Fraction);

            if (target > lastFraction)
            {
                // Aufgefüllt: sofort anzeigen
                shownFill = target;
                shownTrail = target;
                fillVelocity = 0f;
            }
            else if (target < lastFraction)
            {
                lastDamageTime = Time.time;
            }
            lastFraction = target;

            shownFill = Mathf.SmoothDamp(shownFill, target, ref fillVelocity, fillSmoothTime);

            if (Time.time - lastDamageTime >= trailDelay)
            {
                shownTrail = Mathf.MoveTowards(shownTrail, shownFill, trailSpeed * Time.deltaTime);
            }
            shownTrail = Mathf.Max(shownTrail, shownFill);

            view.SetValues(shownFill, shownTrail);
        }
    }
}
