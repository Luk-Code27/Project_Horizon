using ProjectHorizon.Player;
using UnityEngine;

namespace ProjectHorizon.Combat
{
    /// <summary>
    /// Wertet die Angriffs-Taste aus: kurzer Klick = leichter Schlag (beim Loslassen), gehalten = schwerer Angriff
    /// (sobald die Haltezeit erreicht ist). Die letzte Anforderung wird gemerkt (Input Buffer), bis
    /// PlayerMeleeAttack sie abholt.
    /// </summary>
    [RequireComponent(typeof(PlayerInputReader))]
    [DefaultExecutionOrder(-70)]
    public class PlayerAttackInput : MonoBehaviour
    {
        [Tooltip("Daten-Asset mit den Kampfwerten (PlayerCombatSettings).")]
        [SerializeField] private PlayerCombatSettings settings;

        [Tooltip("Zur Fehlersuche: schreibt Drücken, Loslassen und erkannte Angriffe in die Console.")]
        [SerializeField] private bool logDebug = true;

        private PlayerInputReader input;
        private bool isPressActive;
        private float pressStartTime;
        private AttackRequest pendingRequest = AttackRequest.None;
        private float pendingTime = float.NegativeInfinity;

        private void Awake()
        {
            input = GetComponent<PlayerInputReader>();

            if (settings == null)
            {
                Debug.LogError("PlayerAttackInput: Bitte im Inspector das PlayerCombatSettings-Asset eintragen.", this);
                enabled = false;
            }
        }

        private void Update()
        {
            if (input.AttackPressedThisFrame)
            {
                isPressActive = true;
                pressStartTime = Time.time;
                Log("Angriffs-Taste gedrückt.");
            }

            if (input.AttackReleasedThisFrame)
            {
                Log($"Angriffs-Taste losgelassen nach {Time.time - pressStartTime:0.00} s.");
            }

            if (!isPressActive)
            {
                return;
            }

            if (!input.IsAttackHeld)
            {
                // Losgelassen, bevor die Haltezeit erreicht war: leichter Schlag
                Register(AttackRequest.Light);
            }
            else if (Time.time - pressStartTime >= settings.HeavyHoldTime)
            {
                // Lange genug gehalten: schwerer Angriff, ohne aufs Loslassen zu warten
                Register(AttackRequest.Heavy);
            }
        }

        private void Register(AttackRequest request)
        {
            isPressActive = false;
            pendingRequest = request;
            pendingTime = Time.time;
            Log(request == AttackRequest.Heavy ? "Schwerer Angriff angefordert (Taste gehalten)." : "Leichter Schlag angefordert (Klick).");
        }

        private void Log(string message)
        {
            if (logDebug)
            {
                Debug.Log($"[Kampf] {message}", this);
            }
        }

        /// <summary>
        /// Gibt die gemerkte Anforderung zurück, wenn sie nicht vor dem angegebenen Zeitpunkt kam.
        /// Ältere Anforderungen zählen nicht (z. B. Klicks ganz am Anfang eines Schlags).
        /// </summary>
        public bool TryGetRequest(float notBefore, out AttackRequest request)
        {
            bool isValid = pendingRequest != AttackRequest.None && pendingTime >= notBefore;
            request = isValid ? pendingRequest : AttackRequest.None;
            return isValid;
        }

        /// <summary>Löscht die gemerkte Anforderung, nachdem ein Angriff gestartet wurde.</summary>
        public void ClearRequest()
        {
            pendingRequest = AttackRequest.None;
        }
    }
}
