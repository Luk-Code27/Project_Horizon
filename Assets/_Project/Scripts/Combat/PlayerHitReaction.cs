using System.Collections;
using ProjectHorizon.Player;
using UnityEngine;

namespace ProjectHorizon.Combat
{
    /// <summary>
    /// Sichtbare Reaktion des Spielers auf Treffer: Trefferanimation, rotes Aufleuchten, kurzer Kontrollverlust und
    /// leichter Rückstoß. Der Rückstoß läuft über PlayerActionState in die eine Bewegung von PlayerMovement
    /// (Character Controller, kein Root Motion). Bei geblockten Treffern und Paraden zuckt nur der Schild.
    /// </summary>
    [RequireComponent(typeof(PlayerDamageReceiver), typeof(PlayerActionState))]
    [DefaultExecutionOrder(-55)]
    public class PlayerHitReaction : MonoBehaviour
    {
        // Namen der Zustände im Animator, müssen zu PlayerCombatAnimatorSetup passen
        private static readonly string[] HitStateNames = { "Hit1", "Hit2" };
        private const string BlockImpactStateName = "BlockImpact";
        private const string LocomotionStateName = "Locomotion";
        private const string UpperBodyLayerName = "UpperBody";

        [Tooltip("Animator der sichtbaren Figur. Leer lassen, dann wird er in den Kind-Objekten gesucht.")]
        [SerializeField] private Animator animator;

        [Tooltip("Lässt die Figur bei Treffern rot aufleuchten. Leer lassen, dann wird HitFlash am Player gesucht.")]
        [SerializeField] private HitFlash hitFlash;

        private PlayerDamageReceiver receiver;
        private PlayerActionState actionState;
        private PlayerMeleeAttack meleeAttack;
        private PlayerHealthSettings settings;
        private Coroutine stunRoutine;
        private Coroutine knockbackRoutine;
        private int nextHitState;
        private int upperBodyLayer = -1;

        private void Awake()
        {
            receiver = GetComponent<PlayerDamageReceiver>();
            actionState = GetComponent<PlayerActionState>();
            meleeAttack = GetComponent<PlayerMeleeAttack>();
            settings = receiver.Settings;

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
            if (hitFlash == null)
            {
                hitFlash = GetComponent<HitFlash>();
            }

            if (settings == null || animator == null)
            {
                Debug.LogError("PlayerHitReaction: PlayerHealthSettings an PlayerDamageReceiver oder der Animator der Figur fehlt.", this);
                enabled = false;
                return;
            }

            upperBodyLayer = animator.GetLayerIndex(UpperBodyLayerName);
            bool hasStates = animator.HasState(0, Animator.StringToHash(HitStateNames[0])) &&
                             animator.HasState(0, Animator.StringToHash(HitStateNames[1])) &&
                             upperBodyLayer >= 0 &&
                             animator.HasState(upperBodyLayer, Animator.StringToHash(BlockImpactStateName));
            if (!hasStates)
            {
                Debug.LogError("PlayerHitReaction: Treffer-Zustände fehlen im Animator. " +
                               "Bitte Project Horizon > Animator neu bauen ausführen.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            receiver.HitTaken += OnHitTaken;
            receiver.Blocked += OnBlocked;
            receiver.Parried += OnParried;
        }

        private void OnDisable()
        {
            receiver.HitTaken -= OnHitTaken;
            receiver.Blocked -= OnBlocked;
            receiver.Parried -= OnParried;

            StopAllCoroutines();
            stunRoutine = null;
            knockbackRoutine = null;
            if (actionState != null)
            {
                actionState.SetStunned(false);
                actionState.SetExternalVelocity(Vector3.zero);
            }
        }

        private void OnHitTaken(Vector3 sourcePosition)
        {
            if (meleeAttack != null)
            {
                meleeAttack.CancelAttack();
            }

            animator.CrossFadeInFixedTime(HitStateNames[nextHitState], settings.HitCrossFade, 0, 0f);
            nextHitState = (nextHitState + 1) % HitStateNames.Length;

            if (hitFlash != null)
            {
                hitFlash.Flash(settings.FlashColor, settings.FlashDuration);
            }

            RestartRoutine(ref stunRoutine, StunRoutine());
            RestartRoutine(ref knockbackRoutine, KnockbackRoutine(sourcePosition, settings.KnockbackDistance));
        }

        private void OnBlocked(Vector3 sourcePosition)
        {
            PlayBlockImpact();
            RestartRoutine(ref knockbackRoutine,
                KnockbackRoutine(sourcePosition, settings.KnockbackDistance * settings.BlockKnockbackMultiplier));
        }

        private void OnParried(Vector3 sourcePosition)
        {
            // Bei der Parade bleibt die Figur stehen, nur der Schild fängt den Schlag ab
            PlayBlockImpact();
        }

        private void PlayBlockImpact()
        {
            animator.CrossFadeInFixedTime(BlockImpactStateName, 0.05f, upperBodyLayer, 0f);
        }

        private void RestartRoutine(ref Coroutine routine, IEnumerator newRoutine)
        {
            if (routine != null)
            {
                StopCoroutine(routine);
            }
            routine = StartCoroutine(newRoutine);
        }

        /// <summary>Kurz keine Kontrolle, danach zurück ins Laufen oder Stehen.</summary>
        private IEnumerator StunRoutine()
        {
            actionState.SetStunned(true);
            yield return new WaitForSeconds(settings.HitStunDuration);
            actionState.SetStunned(false);
            stunRoutine = null;

            // Bewusstlos geworden? Dann übernimmt PlayerUnconscious die Animation
            if (!actionState.IsUnconscious)
            {
                animator.CrossFadeInFixedTime(LocomotionStateName, settings.HitRecoverCrossFade, 0);
            }
        }

        /// <summary>
        /// Schiebt die Figur vom Angreifer weg. Die Geschwindigkeit nimmt gleichmäßig auf 0 ab,
        /// dabei ergibt sich genau die eingestellte Strecke.
        /// </summary>
        private IEnumerator KnockbackRoutine(Vector3 sourcePosition, float distance)
        {
            Vector3 direction = transform.position - sourcePosition;
            direction.y = 0f;
            direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : -transform.forward;

            float duration = settings.KnockbackDuration;
            float startSpeed = 2f * distance / duration;
            float time = 0f;
            while (time < duration)
            {
                actionState.SetExternalVelocity(direction * (startSpeed * (1f - time / duration)));
                time += Time.deltaTime;
                yield return null;
            }

            actionState.SetExternalVelocity(Vector3.zero);
            knockbackRoutine = null;
        }
    }
}
