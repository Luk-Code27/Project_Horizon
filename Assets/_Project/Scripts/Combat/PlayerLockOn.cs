using ProjectHorizon.Player;
using UnityEngine;

namespace ProjectHorizon.Combat
{
    /// <summary>
    /// Zielerfassung (Lock-on): schaltet mit der Lock-on-Taste auf den nächsten Gegner vor der Kamera ein und wieder aus,
    /// löst sich bei zu großer Entfernung oder wenn das Ziel bewusstlos ist, und wechselt das Ziel bei einer deutlichen
    /// Mausbewegung nach links oder rechts. Beim Blocken ohne Lock-on liefert es den nächsten Gegner in der Nähe.
    /// Bewegt und dreht selbst nichts: PlayerMovement und PlayerMeleeAttack fragen hier nach Richtung und Tempo.
    /// </summary>
    [RequireComponent(typeof(PlayerInputReader), typeof(PlayerActionState), typeof(PlayerMovement))]
    [DefaultExecutionOrder(-50)]
    public class PlayerLockOn : MonoBehaviour
    {
        [Tooltip("Daten-Asset mit den Werten der Zielerfassung (PlayerLockOnSettings).")]
        [SerializeField] private PlayerLockOnSettings settings;

        private PlayerInputReader input;
        private PlayerActionState actionState;
        private PlayerMovement movement;

        private float gatheredMouseX;
        private float nextSwitchTime;
        private LockOnTarget blockTarget;

        /// <summary>Das anvisierte Ziel, null ohne Lock-on.</summary>
        public LockOnTarget CurrentTarget { get; private set; }

        /// <summary>True, solange ein Ziel erfasst ist.</summary>
        public bool IsLockedOn => CurrentTarget != null;

        /// <summary>Gegner, zu dem sich die Figur gerade dreht: das Lock-on-Ziel oder beim Blocken der nächste Gegner.</summary>
        public LockOnTarget FacingTarget { get; private set; }

        /// <summary>
        /// True, wenn die Figur zum Gegner schaut und sich seitlich, vor- und rückwärts bewegt (Strafe-Animationen).
        /// Rennt man im Lock-on (Shift), ist das aus: die Figur läuft frei in Laufrichtung, das Ziel bleibt erfasst.
        /// </summary>
        public bool IsStrafing { get; private set; }

        public PlayerLockOnSettings Settings => settings;

        private void Awake()
        {
            input = GetComponent<PlayerInputReader>();
            actionState = GetComponent<PlayerActionState>();
            movement = GetComponent<PlayerMovement>();

            if (settings == null)
            {
                Debug.LogError("PlayerLockOn: Bitte im Inspector das PlayerLockOnSettings-Asset eintragen.", this);
                enabled = false;
            }
        }

        private void OnDisable()
        {
            CurrentTarget = null;
            FacingTarget = null;
            IsStrafing = false;
        }

        private void Update()
        {
            // Bewusstlos: kein Ziel mehr
            if (actionState.IsUnconscious)
            {
                Release();
            }
            else if (input.LockOnPressedThisFrame)
            {
                if (IsLockedOn)
                {
                    Release();
                }
                else
                {
                    CurrentTarget = FindBestTarget();
                    gatheredMouseX = 0f;
                }
            }

            // Ziel bewusstlos oder zu weit weg: automatisch lösen
            if (IsLockedOn && (!CurrentTarget.IsTargetable || HorizontalDistance(CurrentTarget) > settings.BreakRange))
            {
                Release();
            }

            if (IsLockedOn)
            {
                UpdateTargetSwitch();
            }

            UpdateFacing();
        }

        /// <summary>Hebt die Zielerfassung auf.</summary>
        public void Release()
        {
            CurrentTarget = null;
            gatheredMouseX = 0f;
        }

        /// <summary>Wandelt die Eingabe in eine Richtung um, bezogen auf die Richtung zum Ziel (vorwärts = zum Gegner).</summary>
        public Vector3 GetTargetRelativeDirection(Vector2 moveInput)
        {
            if (!IsLockedOn || !TryGetDirectionTo(CurrentTarget, out Vector3 forward))
            {
                return movement.GetCameraRelativeDirection(moveInput);
            }

            Vector3 right = Vector3.Cross(Vector3.up, forward);
            return Vector3.ClampMagnitude(forward * moveInput.y + right * moveInput.x, 1f);
        }

        /// <summary>Waagerechte Richtung zum Gegner, zu dem sich die Figur drehen soll. False, wenn es keinen gibt.</summary>
        public bool TryGetFacingDirection(out Vector3 direction)
        {
            direction = Vector3.zero;
            return FacingTarget != null && TryGetDirectionTo(FacingTarget, out direction);
        }

        /// <summary>Waagerechte Richtung zum Lock-on-Ziel (für Angriffe). False ohne Lock-on.</summary>
        public bool TryGetLockedDirection(out Vector3 direction)
        {
            direction = Vector3.zero;
            return IsLockedOn && TryGetDirectionTo(CurrentTarget, out direction);
        }

        /// <summary>
        /// Zieltempo beim Strafen: vorwärts, rückwärts und seitwärts eigene Werte (passend zu den Clips),
        /// schräg dazwischen. Blocken und Angreifen bremsen wie sonst auch.
        /// </summary>
        public float GetStrafeSpeed(Vector3 moveDirection)
        {
            if (!TryGetFacingDirection(out Vector3 forward))
            {
                forward = transform.forward;
            }

            Vector3 right = Vector3.Cross(Vector3.up, forward);
            float forwardAmount = Vector3.Dot(moveDirection, forward);
            float sideAmount = Vector3.Dot(moveDirection, right);
            float forwardSpeed = forwardAmount >= 0f ? settings.ForwardSpeed : settings.BackwardSpeed;
            float speed = new Vector2(sideAmount * settings.StrafeSpeed, forwardAmount * forwardSpeed).magnitude;

            float multiplier = actionState.MoveSpeedMultiplier;
            if (actionState.IsBlocking && !actionState.IsAttacking && actionState.HasControl)
            {
                // Lock-on-Tempo ist schon langsam, beim Blocken deshalb ein eigener, milderer Faktor
                multiplier = settings.BlockSpeedMultiplier;
            }
            return speed * multiplier;
        }

        /// <summary>Zu welchem Gegner sich die Figur dreht und ob sie dabei strafet.</summary>
        private void UpdateFacing()
        {
            if (IsLockedOn)
            {
                FacingTarget = CurrentTarget;
                blockTarget = null;
            }
            else if (actionState.IsBlocking && settings.BlockFacingRadius > 0f)
            {
                // Beim Blocken: nächster Gegner in der Nähe. Das bisherige Ziel bleibt, solange es nah genug ist,
                // damit die Figur zwischen zwei gleich weit entfernten Gegnern nicht hin und her dreht.
                if (blockTarget == null || !blockTarget.IsTargetable ||
                    HorizontalDistance(blockTarget) > settings.BlockFacingRadius)
                {
                    blockTarget = FindNearestTarget(settings.BlockFacingRadius);
                }
                FacingTarget = blockTarget;
            }
            else
            {
                blockTarget = null;
                FacingTarget = null;
            }

            // Rennen im Lock-on: frei laufen (außer beim Blocken)
            bool isFreeRunning = IsLockedOn && input.IsSprintHeld && input.MoveInput.sqrMagnitude > 0.01f &&
                                 !actionState.IsBlocking;
            IsStrafing = FacingTarget != null && actionState.HasControl && !isFreeRunning;
        }

        /// <summary>
        /// Zielwechsel: die waagerechte Mausbewegung wird kurz gesammelt (älteres verblasst). Erst wenn sie deutlich
        /// genug ist, wird gewechselt, danach greift eine kurze Sperre.
        /// </summary>
        private void UpdateTargetSwitch()
        {
            if (Time.time < nextSwitchTime)
            {
                gatheredMouseX = 0f;
                return;
            }

            float fade = Mathf.Exp(-Time.deltaTime / settings.SwitchGatherTime);
            gatheredMouseX = gatheredMouseX * fade + input.LookInput.x;

            if (Mathf.Abs(gatheredMouseX) < settings.SwitchMouseThreshold)
            {
                return;
            }

            LockOnTarget next = FindNeighbourTarget(gatheredMouseX > 0f);
            gatheredMouseX = 0f;
            nextSwitchTime = Time.time + settings.SwitchCooldown;
            if (next != null)
            {
                CurrentTarget = next;
            }
        }

        /// <summary>Gegner im Suchkegel vor der Kamera: bevorzugt nah und nah an der Bildmitte.</summary>
        private LockOnTarget FindBestTarget()
        {
            Vector3 viewDirection = movement.GetCameraForward();
            LockOnTarget best = null;
            float bestScore = float.MaxValue;

            foreach (LockOnTarget target in LockOnTarget.Active)
            {
                if (!target.IsTargetable || !TryGetDirectionTo(target, out Vector3 direction))
                {
                    continue;
                }

                float distance = HorizontalDistance(target);
                float angle = Vector3.Angle(viewDirection, direction);
                if (distance > settings.AcquireRange || angle > settings.AcquireAngle)
                {
                    continue;
                }

                // Entfernung zählt, ein Gegner am Bildrand zählt aber wie einer, der doppelt so weit weg ist
                float score = distance * (1f + angle / settings.AcquireAngle);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = target;
                }
            }

            return best;
        }

        /// <summary>Nächster anvisierbarer Gegner im Umkreis, egal in welcher Richtung.</summary>
        private LockOnTarget FindNearestTarget(float radius)
        {
            LockOnTarget nearest = null;
            float nearestDistance = radius;

            foreach (LockOnTarget target in LockOnTarget.Active)
            {
                if (!target.IsTargetable)
                {
                    continue;
                }

                float distance = HorizontalDistance(target);
                if (distance <= nearestDistance)
                {
                    nearestDistance = distance;
                    nearest = target;
                }
            }

            return nearest;
        }

        /// <summary>Nächster Gegner rechts bzw. links vom aktuellen Ziel (vom Spieler aus gesehen).</summary>
        private LockOnTarget FindNeighbourTarget(bool toTheRight)
        {
            if (!TryGetDirectionTo(CurrentTarget, out Vector3 currentDirection))
            {
                return null;
            }

            LockOnTarget best = null;
            float bestAngle = float.MaxValue;

            foreach (LockOnTarget target in LockOnTarget.Active)
            {
                if (target == CurrentTarget || !target.IsTargetable || HorizontalDistance(target) > settings.AcquireRange ||
                    !TryGetDirectionTo(target, out Vector3 direction))
                {
                    continue;
                }

                // Positiver Winkel = rechts vom aktuellen Ziel
                float angle = Vector3.SignedAngle(currentDirection, direction, Vector3.up);
                if (!toTheRight)
                {
                    angle = -angle;
                }

                if (angle > 0f && angle < bestAngle)
                {
                    bestAngle = angle;
                    best = target;
                }
            }

            return best;
        }

        private bool TryGetDirectionTo(LockOnTarget target, out Vector3 direction)
        {
            direction = target.transform.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f)
            {
                direction = Vector3.zero;
                return false;
            }

            direction.Normalize();
            return true;
        }

        private float HorizontalDistance(LockOnTarget target)
        {
            Vector3 offset = target.transform.position - transform.position;
            offset.y = 0f;
            return offset.magnitude;
        }
    }
}
