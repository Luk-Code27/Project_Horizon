using System.Collections.Generic;
using ProjectHorizon.Player;
using UnityEngine;

namespace ProjectHorizon.Combat
{
    /// <summary>
    /// Steuert die Angriffe: leichte Schläge als kleine Kombo in zufälliger Reihenfolge, schwerer Angriff bei
    /// gehaltener Taste. Der nächste Schlag startet schon im Cancel-Fenster des vorigen, Bewegung bricht die
    /// Ausklingphase ab. Getroffen wird nur im Trefferfenster des Schwungs (MeleeHitDetector).
    /// </summary>
    [RequireComponent(typeof(PlayerInputReader), typeof(PlayerGravity), typeof(PlayerActionState))]
    [RequireComponent(typeof(PlayerMovement), typeof(PlayerAttackInput), typeof(MeleeHitDetector))]
    [RequireComponent(typeof(PlayerAttackLunge))]
    [DefaultExecutionOrder(-60)]
    public class PlayerMeleeAttack : MonoBehaviour
    {
        // Namen der Zustände im Animator, müssen zu PlayerCombatAnimatorSetup passen
        private static readonly string[] LightStateNames = { "Attack1", "Attack2", "Attack3" };
        private const string HeavyStateName = "HeavyAttack";
        private const string LocomotionStateName = "Locomotion";
        private const int HeavyAttackId = -2;
        private const int NoAttackId = -1;
        private static readonly int AttackSpeedHash = Animator.StringToHash("AttackSpeed");

        [Tooltip("Daten-Asset mit den Kampfwerten (PlayerCombatSettings).")]
        [SerializeField] private PlayerCombatSettings settings;

        [Tooltip("Animator der sichtbaren Figur. Leer lassen, dann wird er in den Kind-Objekten gesucht.")]
        [SerializeField] private Animator animator;

        [Tooltip("Zur Fehlersuche: schreibt Start und Ende jedes Angriffs in die Console.")]
        [SerializeField] private bool logDebug = true;

        private PlayerInputReader input;
        private PlayerGravity gravity;
        private PlayerActionState actionState;
        private PlayerMovement movement;
        private PlayerAttackInput attackInput;
        private MeleeHitDetector hitDetector;
        private PlayerAttackLunge lunge;
        private PlayerLockOn lockOn;

        private readonly Dictionary<string, float> clipLengths = new Dictionary<string, float>();
        private readonly List<int> unusedLightAttacks = new List<int>();

        private int currentAttack = NoAttackId;
        private int comboCount;
        private float attackTimer;
        private float previousProgress;
        private float inputOpenTime;
        private Vector3 targetDirection;

        /// <summary>True, solange ein Angriff läuft.</summary>
        public bool IsAttacking => currentAttack != NoAttackId;

        /// <summary>True, solange der schwere Angriff läuft (er kann Gegnerangriffe unterbrechen).</summary>
        public bool IsHeavyAttack => IsHeavy;

        private bool IsHeavy => currentAttack == HeavyAttackId;

        private MeleeAttackStep CurrentStep => IsHeavy ? settings.HeavyAttack : settings.ComboSteps[currentAttack];

        private int LightAttackCount => Mathf.Min(settings.ComboSteps.Length, LightStateNames.Length);

        private void Awake()
        {
            input = GetComponent<PlayerInputReader>();
            gravity = GetComponent<PlayerGravity>();
            actionState = GetComponent<PlayerActionState>();
            movement = GetComponent<PlayerMovement>();
            attackInput = GetComponent<PlayerAttackInput>();
            hitDetector = GetComponent<MeleeHitDetector>();
            lunge = GetComponent<PlayerAttackLunge>();
            // Optional: mit Zielerfassung zielen die Schläge auf den anvisierten Gegner
            lockOn = GetComponent<PlayerLockOn>();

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

            if (!HasAllHelpers())
            {
                enabled = false;
                return;
            }

            CacheClipLengths();
        }

        /// <summary>
        /// Prüft, ob die Hilfs-Komponenten am Player hängen. [RequireComponent] ergänzt sie nur beim Hinzufügen
        /// von PlayerMeleeAttack, nicht bei einem schon vorhandenen PlayerMeleeAttack aus einer älteren Version.
        /// </summary>
        private bool HasAllHelpers()
        {
            string missing = "";
            if (attackInput == null)
            {
                missing += " PlayerAttackInput";
            }
            if (hitDetector == null)
            {
                missing += " MeleeHitDetector";
            }
            if (lunge == null)
            {
                missing += " PlayerAttackLunge";
            }
            if (movement == null)
            {
                missing += " PlayerMovement";
            }

            if (missing.Length == 0)
            {
                return true;
            }

            Debug.LogError($"PlayerMeleeAttack: Am Player fehlen Komponenten:{missing}. Bitte Play Mode beenden, warten, " +
                           "bis Unity fertig kompiliert hat, und Project Horizon > Testgelände erzeugen ausführen.", this);
            return false;
        }

        /// <summary>Merkt sich die Länge der Angriffs-Clips, um den Fortschritt eines Schlags zu berechnen.</summary>
        private void CacheClipLengths()
        {
            List<string> stateNames = new List<string>(LightStateNames) { HeavyStateName };
            foreach (string stateName in stateNames)
            {
                if (!animator.HasState(0, Animator.StringToHash(stateName)))
                {
                    Debug.LogError($"PlayerMeleeAttack: Zustand „{stateName}“ fehlt im Animator. " +
                                   "Bitte Project Horizon > Animator neu bauen ausführen.", this);
                    enabled = false;
                    return;
                }

                clipLengths[stateName] = 1f;
            }

            // Die Clips heißen so wie ihre Zustände (siehe AnimationImportSetup)
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                if (clipLengths.ContainsKey(clip.name))
                {
                    clipLengths[clip.name] = clip.length;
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
            if (!IsAttacking)
            {
                TryStartFromIdle();
                return;
            }

            // Getroffen oder bewusstlos: Angriff abbrechen, die Animation übernimmt die Trefferreaktion
            if (!actionState.CanAttack)
            {
                CancelAttack();
                return;
            }

            // Fällt die Figur von einer Kante, wird der Angriff abgebrochen
            if (!gravity.IsGrounded)
            {
                EndAttack();
                return;
            }

            MeleeAttackStep step = CurrentStep;
            attackTimer += Time.deltaTime;
            float progress = attackTimer / GetDuration();

            // Ab hier werden Klicks für den nächsten Schlag gemerkt
            if (progress >= settings.ComboInputOpen && float.IsPositiveInfinity(inputOpenTime))
            {
                inputOpenTime = Time.time;
            }

            // Beim Ausholen in Lauf- bzw. Kamerarichtung drehen, im Schwung bleibt die Richtung fest
            if (progress < step.HitStart)
            {
                UpdateTargetDirection(false);
                RotateTowardsTarget();
            }

            if (IsHeavy)
            {
                lunge.Apply(previousProgress, progress);
            }

            // Treffer prüfen, solange sich dieser Frame mit dem Trefferfenster überschneidet
            // (so geht auch bei niedriger Bildrate kein Schwung verloren)
            if (previousProgress <= step.HitEnd && progress >= step.HitStart)
            {
                hitDetector.DetectHits(step.Damage);
            }
            previousProgress = progress;

            bool hasRequest = attackInput.TryGetRequest(inputOpenTime, out AttackRequest request);

            // Cancel-Fenster: nächster Schlag der Kombo
            if (hasRequest && progress >= step.ComboStart && CanChain(request))
            {
                StartAttack(request, false);
                return;
            }

            if (progress >= step.AttackEnd)
            {
                // Kombo ist voll, aber es wurde weiter geklickt: gleich eine neue Kombo beginnen
                if (hasRequest)
                {
                    StartAttack(request, true);
                }
                else
                {
                    EndAttack();
                }
                return;
            }

            // Ausklingphase: Bewegung bricht den Angriff ab, damit man sofort weiterlaufen kann
            bool isRecovering = progress >= Mathf.Max(step.HitEnd, step.ComboStart);
            if (settings.MovementCancelsRecovery && isRecovering && !hasRequest && input.MoveInput.sqrMagnitude > 0.01f)
            {
                EndAttack();
            }
        }

        private void TryStartFromIdle()
        {
            // Input Buffer: ein Klick kurz vorher (z. B. vor der Landung) zählt noch
            if (!attackInput.TryGetRequest(Time.time - settings.InputBufferTime, out AttackRequest request))
            {
                return;
            }

            if (!actionState.CanAttack)
            {
                return;
            }

            if (!gravity.IsGrounded || actionState.IsBlocking)
            {
                if (logDebug)
                {
                    Debug.Log($"[Kampf] {request} wartet: " + (actionState.IsBlocking ? "Spieler blockt." : "Figur ist nicht am Boden."), this);
                }
                return;
            }

            StartAttack(request, true);
        }

        /// <summary>Ob die Anforderung als nächster Schlag an den laufenden Angriff angehängt werden darf.</summary>
        private bool CanChain(AttackRequest request)
        {
            if (IsHeavy)
            {
                // Der schwere Angriff beendet die Kombo
                return false;
            }

            if (request == AttackRequest.Heavy)
            {
                return true;
            }

            return comboCount < settings.MaxComboLength && unusedLightAttacks.Count > 0;
        }

        /// <param name="newCombo">true = Kombo beginnt von vorn, alle leichten Schläge sind wieder verfügbar.</param>
        private void StartAttack(AttackRequest request, bool newCombo)
        {
            if (LightAttackCount == 0 && request == AttackRequest.Light)
            {
                return;
            }

            attackInput.ClearRequest();
            float crossFade = IsAttacking ? settings.CrossFadeCombo : settings.CrossFadeIn;

            if (newCombo)
            {
                comboCount = 0;
                unusedLightAttacks.Clear();
                for (int i = 0; i < LightAttackCount; i++)
                {
                    unusedLightAttacks.Add(i);
                }
            }

            string stateName;
            float speed;
            if (request == AttackRequest.Heavy)
            {
                currentAttack = HeavyAttackId;
                stateName = HeavyStateName;
                speed = settings.HeavyAttackSpeed;
            }
            else
            {
                // Zufällig einer der leichten Schläge, die in dieser Kombo noch nicht dran waren
                int pick = Random.Range(0, unusedLightAttacks.Count);
                currentAttack = unusedLightAttacks[pick];
                unusedLightAttacks.RemoveAt(pick);
                stateName = LightStateNames[currentAttack];
                speed = settings.AttackSpeed;
            }

            comboCount++;
            attackTimer = 0f;
            previousProgress = 0f;
            inputOpenTime = float.PositiveInfinity;
            hitDetector.BeginSwing();
            UpdateTargetDirection(true);

            actionState.SetAttacking(true, settings.AttackMoveSpeedMultiplier, settings.AttackDeceleration);
            animator.SetFloat(AttackSpeedHash, speed);
            animator.CrossFadeInFixedTime(stateName, crossFade, 0);

            if (logDebug)
            {
                Debug.Log($"[Kampf] Angriff gestartet: {stateName} ({request}, Schlag {comboCount} der Kombo, Tempo {speed}).", this);
            }
        }

        private void EndAttack()
        {
            if (logDebug)
            {
                Debug.Log("[Kampf] Angriff beendet, zurück zur Locomotion.", this);
            }

            currentAttack = NoAttackId;
            actionState.SetAttacking(false, 1f, 0f);
            animator.CrossFadeInFixedTime(LocomotionStateName, settings.CrossFadeOut, 0);
        }

        /// <summary>
        /// Bricht einen laufenden Angriff ab, ohne zur Locomotion zurückzublenden. Für Trefferreaktion und
        /// Bewusstlosigkeit, die selbst ihre Animation starten.
        /// </summary>
        public void CancelAttack()
        {
            if (!IsAttacking)
            {
                return;
            }

            if (logDebug)
            {
                Debug.Log("[Kampf] Angriff abgebrochen (getroffen oder bewusstlos).", this);
            }

            currentAttack = NoAttackId;
            actionState.SetAttacking(false, 1f, 0f);
        }

        private float GetDuration()
        {
            string stateName = IsHeavy ? HeavyStateName : LightStateNames[currentAttack];
            float speed = IsHeavy ? settings.HeavyAttackSpeed : settings.AttackSpeed;
            return clipLengths[stateName] / Mathf.Max(0.01f, speed);
        }

        /// <summary>
        /// Zielrichtung: Laufrichtung, wenn eine Richtung gedrückt wird, sonst (nur beim Start) die Blickrichtung der Kamera.
        /// Im Lock-on immer die Richtung zum anvisierten Gegner.
        /// </summary>
        private void UpdateTargetDirection(bool useCameraWithoutInput)
        {
            if (lockOn != null && lockOn.isActiveAndEnabled && lockOn.TryGetLockedDirection(out Vector3 toTarget))
            {
                targetDirection = toTarget;
                return;
            }

            Vector3 moveDirection = movement.GetCameraRelativeDirection(input.MoveInput);
            if (moveDirection.sqrMagnitude > 0.0001f)
            {
                targetDirection = moveDirection.normalized;
            }
            else if (useCameraWithoutInput)
            {
                targetDirection = movement.GetCameraForward();
            }
        }

        private void RotateTowardsTarget()
        {
            if (targetDirection.sqrMagnitude < 0.0001f)
            {
                return;
            }

            Quaternion targetRotation = Quaternion.LookRotation(targetDirection, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation,
                settings.AttackTurnSpeed * Time.deltaTime);
        }
    }
}
