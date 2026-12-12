using System;
using System.Collections;
using ProjectHorizon.Player;
using ProjectHorizon.UI;
using UnityEngine;

namespace ProjectHorizon.Combat
{
    /// <summary>
    /// Bei 0 Lebenspunkten wird der Spieler bewusstlos (kein Tod, kein Blut, USK 12). Nach kurzer Zeit blendet der
    /// Bildschirm ab, der Spieler wacht mit vollem Leben am Startpunkt wieder auf und meldet das über Revived
    /// (darauf setzt sich z. B. der Gegner zurück).
    /// </summary>
    [RequireComponent(typeof(Health), typeof(PlayerActionState), typeof(CharacterController))]
    public class PlayerUnconscious : MonoBehaviour
    {
        // Namen der Zustände im Animator, müssen zu PlayerCombatAnimatorSetup bzw. AnimatorControllerSetup passen
        private const string UnconsciousStateName = "Unconscious";
        private const string LocomotionStateName = "Locomotion";

        [Tooltip("Daten-Asset mit Leben und Zeiten fürs Abblenden (PlayerHealthSettings).")]
        [SerializeField] private PlayerHealthSettings settings;

        [Tooltip("Animator der sichtbaren Figur. Leer lassen, dann wird er in den Kind-Objekten gesucht.")]
        [SerializeField] private Animator animator;

        [Tooltip("Blendet den Bildschirm ab und auf. Ohne Fader springt das Bild einfach um.")]
        [SerializeField] private ScreenFader screenFader;

        [Tooltip("Hier wacht der Spieler wieder auf. Leer lassen, dann an der Stelle, an der er beim Spielstart stand.")]
        [SerializeField] private Transform spawnPoint;

        /// <summary>Wird gemeldet, sobald der Spieler am Startpunkt wieder mit vollem Leben steht (Bild noch dunkel).</summary>
        public event Action Revived;

        public bool IsUnconscious => actionState != null && actionState.IsUnconscious;

        private Health health;
        private PlayerActionState actionState;
        private CharacterController controller;
        private PlayerMeleeAttack meleeAttack;
        private Vector3 startPosition;
        private Quaternion startRotation;

        private void Awake()
        {
            health = GetComponent<Health>();
            actionState = GetComponent<PlayerActionState>();
            controller = GetComponent<CharacterController>();
            meleeAttack = GetComponent<PlayerMeleeAttack>();
            startPosition = transform.position;
            startRotation = transform.rotation;

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            if (settings == null || animator == null)
            {
                Debug.LogError("PlayerUnconscious: Bitte im Inspector das PlayerHealthSettings-Asset eintragen " +
                               "und prüfen, ob die Figur einen Animator hat.", this);
                enabled = false;
                return;
            }

            if (!animator.HasState(0, Animator.StringToHash(UnconsciousStateName)))
            {
                Debug.LogError("PlayerUnconscious: Zustand „Unconscious“ fehlt im Animator. " +
                               "Bitte Project Horizon > Animator neu bauen ausführen.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            health.Defeated += OnDefeated;
        }

        private void OnDisable()
        {
            health.Defeated -= OnDefeated;
        }

        private void OnDefeated(Health defeated)
        {
            if (!actionState.IsUnconscious)
            {
                StartCoroutine(UnconsciousSequence());
            }
        }

        private IEnumerator UnconsciousSequence()
        {
            // Zusammensacken: keine Steuerung mehr, laufender Angriff bricht ab
            actionState.SetUnconscious(true);
            actionState.SetExternalVelocity(Vector3.zero);
            if (meleeAttack != null)
            {
                meleeAttack.CancelAttack();
            }
            animator.CrossFadeInFixedTime(UnconsciousStateName, 0.2f, 0);

            yield return new WaitForSeconds(settings.UnconsciousDelay);

            if (screenFader != null)
            {
                yield return screenFader.FadeOut(settings.FadeOutDuration);
            }

            // Im Dunkeln: zum Startpunkt, Leben auffüllen, Figur wieder hinstellen
            MoveToSpawn();
            health.ResetHealth();
            animator.Play(LocomotionStateName, 0, 0f);
            Revived?.Invoke();

            yield return new WaitForSeconds(settings.BlackDuration);

            if (screenFader != null)
            {
                yield return screenFader.FadeIn(settings.FadeInDuration);
            }

            actionState.SetUnconscious(false);
        }

        /// <summary>Den Character Controller kurz ausschalten, sonst überschreibt er die neue Position.</summary>
        private void MoveToSpawn()
        {
            Vector3 position = spawnPoint != null ? spawnPoint.position : startPosition;
            Quaternion rotation = spawnPoint != null ? spawnPoint.rotation : startRotation;

            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            controller.enabled = true;
        }
    }
}
