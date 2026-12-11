using System.Collections.Generic;
using ProjectHorizon.Player;
using UnityEngine;

namespace ProjectHorizon.Combat
{
    /// <summary>
    /// Schwertangriff mit kleiner Kombo: Linksklick startet Schlag 1, ein weiterer Klick während des Schlags
    /// hängt den nächsten an. Getroffen wird nur im Trefferfenster des Schwungs, jedes Ziel einmal pro Schlag.
    /// </summary>
    [RequireComponent(typeof(PlayerInputReader), typeof(PlayerGravity), typeof(PlayerActionState))]
    [DefaultExecutionOrder(-60)]
    public class PlayerMeleeAttack : MonoBehaviour
    {
        // Namen der Zustände im Animator, müssen zu AnimatorControllerSetup passen
        private static readonly string[] AttackStateNames = { "Attack1", "Attack2", "Attack3" };
        private const string LocomotionStateName = "Locomotion";
        private static readonly int AttackSpeedHash = Animator.StringToHash("AttackSpeed");

        [Tooltip("Daten-Asset mit den Kampfwerten (PlayerCombatSettings).")]
        [SerializeField] private PlayerCombatSettings settings;

        [Tooltip("Animator der sichtbaren Figur. Leer lassen, dann wird er in den Kind-Objekten gesucht.")]
        [SerializeField] private Animator animator;

        [Tooltip("Trefferbereich in der Scene-Ansicht anzeigen, wenn der Player ausgewählt ist.")]
        [SerializeField] private bool showHitAreaGizmo = true;

        private PlayerInputReader input;
        private PlayerGravity gravity;
        private PlayerActionState actionState;

        private readonly HashSet<IDamageable> hitThisSwing = new HashSet<IDamageable>();
        private readonly Collider[] overlapResults = new Collider[32];
        private float[] clipLengths;

        private int currentStep = -1;
        private float attackTimer;
        private float previousProgress;
        private bool nextAttackQueued;

        /// <summary>True, solange ein Schlag läuft.</summary>
        public bool IsAttacking => currentStep >= 0;

        private void Awake()
        {
            input = GetComponent<PlayerInputReader>();
            gravity = GetComponent<PlayerGravity>();
            actionState = GetComponent<PlayerActionState>();

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            if (settings == null || animator == null)
            {
                Debug.LogError("PlayerMeleeAttack: Bitte im Inspector das PlayerCombatSettings-Asset eintragen " +
                               "und prüfen, ob die Figur einen Animator hat.", this);
                enabled = false;
                return;
            }

            CacheClipLengths();
        }

        /// <summary>Merkt sich die Länge der Angriffs-Clips, um den Fortschritt eines Schlags zu berechnen.</summary>
        private void CacheClipLengths()
        {
            clipLengths = new float[AttackStateNames.Length];
            for (int i = 0; i < AttackStateNames.Length; i++)
            {
                clipLengths[i] = 1f;
                if (!animator.HasState(0, Animator.StringToHash(AttackStateNames[i])))
                {
                    Debug.LogError($"PlayerMeleeAttack: Zustand „{AttackStateNames[i]}“ fehlt im Animator. " +
                                   "Bitte Project Horizon > Animator neu bauen ausführen.", this);
                    enabled = false;
                    return;
                }

                foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
                {
                    if (clip.name == AttackStateNames[i])
                    {
                        clipLengths[i] = clip.length;
                    }
                }
            }
        }

        private void OnDisable()
        {
            if (IsAttacking)
            {
                EndAttack();
            }
        }

        private void Update()
        {
            animator.SetFloat(AttackSpeedHash, settings.AttackSpeed);

            if (!IsAttacking)
            {
                // Neuer Angriff nur am Boden und nicht beim Blocken
                if (input.AttackPressedThisFrame && gravity.IsGrounded && !actionState.IsBlocking)
                {
                    StartStep(0);
                }
                return;
            }

            // Fällt die Figur von einer Kante, wird der Schlag abgebrochen
            if (!gravity.IsGrounded)
            {
                EndAttack();
                return;
            }

            MeleeAttackStep step = GetStep(currentStep);
            bool hasNextStep = currentStep + 1 < Mathf.Min(settings.ComboSteps.Length, AttackStateNames.Length);
            if (input.AttackPressedThisFrame && hasNextStep)
            {
                nextAttackQueued = true;
            }

            attackTimer += Time.deltaTime;
            float duration = clipLengths[currentStep] / Mathf.Max(0.01f, settings.AttackSpeed);
            float progress = attackTimer / duration;

            // Drehen nur beim Ausholen, ab dem Schwung bleibt die Richtung fest
            actionState.SetAttackRotation(progress < step.HitStart);

            // Treffer prüfen, solange sich dieser Frame mit dem Trefferfenster überschneidet
            // (so geht auch bei niedriger Bildrate kein Schwung verloren)
            if (previousProgress <= step.HitEnd && progress >= step.HitStart)
            {
                DetectHits(step);
            }
            previousProgress = progress;

            if (nextAttackQueued && progress >= step.ComboStart)
            {
                StartStep(currentStep + 1);
            }
            else if (progress >= step.AttackEnd)
            {
                EndAttack();
            }
        }

        private MeleeAttackStep GetStep(int index)
        {
            return settings.ComboSteps[index];
        }

        private void StartStep(int index)
        {
            if (settings.ComboSteps.Length == 0)
            {
                return;
            }

            currentStep = index;
            attackTimer = 0f;
            previousProgress = 0f;
            nextAttackQueued = false;
            hitThisSwing.Clear();

            actionState.SetAttacking(true, settings.AttackMoveSpeedMultiplier);
            animator.CrossFadeInFixedTime(AttackStateNames[index], settings.CrossFadeDuration, 0);
        }

        private void EndAttack()
        {
            currentStep = -1;
            nextAttackQueued = false;
            actionState.SetAttacking(false, 1f);
            animator.CrossFadeInFixedTime(LocomotionStateName, settings.CrossFadeDuration * 2f, 0);
        }

        /// <summary>
        /// Sucht Ziele im Bereich vor der Figur: innerhalb der Reichweite und des Winkels.
        /// Jedes Ziel wird pro Schlag nur einmal getroffen.
        /// </summary>
        private void DetectHits(MeleeAttackStep step)
        {
            Vector3 origin = transform.position;
            int count = Physics.OverlapSphereNonAlloc(origin, settings.Reach, overlapResults, settings.TargetLayers,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                Collider other = overlapResults[i];

                // Eigene Collider überspringen
                if (other.transform.IsChildOf(transform))
                {
                    continue;
                }

                IDamageable target = other.GetComponentInParent<IDamageable>();
                if (target == null || !target.CanTakeDamage || hitThisSwing.Contains(target))
                {
                    continue;
                }

                if (!IsInsideHitArea(other))
                {
                    continue;
                }

                hitThisSwing.Add(target);
                target.TakeDamage(step.Damage, transform.position);
            }
        }

        /// <summary>Prüft waagerechte Entfernung und Winkel zum nächsten Punkt des Ziels.</summary>
        private bool IsInsideHitArea(Collider other)
        {
            Vector3 closestPoint = other.ClosestPoint(transform.position);
            Vector3 toTarget = closestPoint - transform.position;
            toTarget.y = 0f;

            if (toTarget.magnitude > settings.Reach)
            {
                return false;
            }

            // Steht das Ziel direkt an der Figur, zählt es immer
            if (toTarget.sqrMagnitude < 0.01f)
            {
                return true;
            }

            return Vector3.Angle(transform.forward, toTarget) <= settings.HitAngle * 0.5f;
        }

        private void OnDrawGizmosSelected()
        {
            if (!showHitAreaGizmo || settings == null)
            {
                return;
            }

            // Trefferbereich als Bogen am Boden der Figur
            Gizmos.color = IsAttacking ? new Color(1f, 0.4f, 0.1f) : new Color(1f, 0.8f, 0.2f, 0.6f);
            Vector3 center = transform.position;
            float halfAngle = settings.HitAngle * 0.5f;
            const int segments = 24;
            Vector3 previous = center;
            for (int i = 0; i <= segments; i++)
            {
                float angle = Mathf.Lerp(-halfAngle, halfAngle, i / (float)segments);
                Vector3 point = center + Quaternion.Euler(0f, angle, 0f) * transform.forward * settings.Reach;
                Gizmos.DrawLine(previous, point);
                previous = point;
            }
            Gizmos.DrawLine(previous, center);
        }
    }
}
