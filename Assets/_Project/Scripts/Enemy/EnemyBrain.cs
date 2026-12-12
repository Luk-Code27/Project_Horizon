using ProjectHorizon.Combat;
using UnityEngine;

namespace ProjectHorizon.Enemy
{
    /// <summary>
    /// Einfache Gegner-KI als Zustandsautomat: Stehen, Spieler bemerken, hinlaufen, angreifen, Erholungspause,
    /// danach rückwärts auf Abstand gehen und den Spieler umkreisen, bis der nächste Angriff erlaubt ist.
    /// Normale Treffer unterbrechen nur das Laufen, ein schwerer Angriff des Spielers oder eine Parade lassen ihn taumeln.
    /// Die eigentliche Bewegung macht EnemyLocomotion, den Schlag EnemyAttack.
    /// </summary>
    [RequireComponent(typeof(EnemyLocomotion), typeof(EnemyAttack), typeof(Health))]
    [DefaultExecutionOrder(-10)]
    public class EnemyBrain : MonoBehaviour
    {
        private enum State
        {
            Idle,
            Notice,
            Chase,
            Attack,
            Recover,
            Retreat,
            Circle,
            Flinch,
            Stagger,
            ReturnHome,
            Defeated,
        }

        // Namen im EnemyAnimator, müssen zu EnemyAnimatorSetup passen
        private const string LocomotionStateName = "Locomotion";
        private const string StaggerStateName = "Stagger";
        private const string StaggerClipName = "Hit1";
        private static readonly int StaggerSpeedHash = Animator.StringToHash("StaggerSpeed");

        // Ab dieser Entfernung (m) gilt der Startpunkt als erreicht
        private const float HomeReachedDistance = 0.3f;

        [Tooltip("Daten-Asset mit den Werten der Gegner-KI (EnemyAISettings).")]
        [SerializeField] private EnemyAISettings settings;

        [Tooltip("Der Spieler. Leer lassen, dann wird das Objekt mit dem Tag „Player“ gesucht.")]
        [SerializeField] private Transform target;

        [Tooltip("Animator der sichtbaren Figur. Leer lassen, dann wird er in den Kind-Objekten gesucht.")]
        [SerializeField] private Animator animator;

        [Tooltip("Zur Fehlersuche: schreibt jeden Zustandswechsel in die Console.")]
        [SerializeField] private bool logStateChanges;

        private EnemyLocomotion locomotion;
        private EnemyAttack attack;
        private Health health;
        private EnemyHitReaction hitReaction;
        private EnemyDefeat defeat;
        private PlayerDamageReceiver targetReceiver;
        private PlayerUnconscious targetUnconscious;
        private PlayerMeleeAttack targetMelee;

        private State state;
        private float stateTime;
        private float stateDuration;
        private float circleSign = 1f;
        private float lastAttackEndTime = float.NegativeInfinity;
        private float staggerClipLength = 1f;
        private Vector3 startPosition;
        private Quaternion startRotation;

        private void Awake()
        {
            locomotion = GetComponent<EnemyLocomotion>();
            attack = GetComponent<EnemyAttack>();
            health = GetComponent<Health>();
            hitReaction = GetComponent<EnemyHitReaction>();
            defeat = GetComponent<EnemyDefeat>();
            startPosition = transform.position;
            startRotation = transform.rotation;

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
            if (target == null)
            {
                GameObject player = GameObject.FindWithTag("Player");
                target = player != null ? player.transform : null;
            }

            if (settings == null || animator == null || target == null)
            {
                Debug.LogError("EnemyBrain: Bitte im Inspector das EnemyAISettings-Asset und den Player eintragen " +
                               "und prüfen, ob die Figur einen Animator hat.", this);
                enabled = false;
                return;
            }

            targetReceiver = target.GetComponent<PlayerDamageReceiver>();
            targetUnconscious = target.GetComponent<PlayerUnconscious>();
            targetMelee = target.GetComponent<PlayerMeleeAttack>();
            if (targetReceiver == null)
            {
                Debug.LogError("EnemyBrain: Am Player fehlt PlayerDamageReceiver. Bitte Play Mode beenden, warten, bis Unity " +
                               "fertig kompiliert hat, und Project Horizon > Testgelände erzeugen ausführen.", this);
                enabled = false;
                return;
            }

            if (!HasAnimatorStates())
            {
                Debug.LogError("EnemyBrain: Zustände für die Gegner-KI fehlen im EnemyAnimator. " +
                               "Bitte Project Horizon > Animator neu bauen ausführen.", this);
                enabled = false;
                return;
            }

            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                if (clip.name == StaggerClipName)
                {
                    staggerClipLength = clip.length;
                }
            }
        }

        private bool HasAnimatorStates()
        {
            return animator.runtimeAnimatorController != null &&
                   animator.HasState(0, Animator.StringToHash(LocomotionStateName)) &&
                   animator.HasState(0, Animator.StringToHash(StaggerStateName)) &&
                   attack.HasAllStates();
        }

        private void OnEnable()
        {
            health.Damaged += OnDamaged;
            health.Defeated += OnDefeated;
            attack.Finished += OnAttackFinished;
            attack.Parried += OnAttackParried;
            if (defeat != null)
            {
                defeat.Respawned += ResetBrain;
            }
            if (targetUnconscious != null)
            {
                targetUnconscious.Revived += OnPlayerRevived;
            }
        }

        private void OnDisable()
        {
            health.Damaged -= OnDamaged;
            health.Defeated -= OnDefeated;
            attack.Finished -= OnAttackFinished;
            attack.Parried -= OnAttackParried;
            if (defeat != null)
            {
                defeat.Respawned -= ResetBrain;
            }
            if (targetUnconscious != null)
            {
                targetUnconscious.Revived -= OnPlayerRevived;
            }
        }

        private void Update()
        {
            stateTime += Time.deltaTime;

            switch (state)
            {
                case State.Idle: UpdateIdle(); break;
                case State.Notice: UpdateNotice(); break;
                case State.Chase: UpdateChase(); break;
                case State.Attack: UpdateAttack(); break;
                case State.Recover: UpdateRecover(); break;
                case State.Retreat: UpdateRetreat(); break;
                case State.Circle: UpdateCircle(); break;
                case State.Flinch: UpdateFlinch(); break;
                case State.Stagger: UpdateStagger(); break;
                case State.ReturnHome: UpdateReturnHome(); break;
            }
        }

        // ---------- Zustände ----------

        private void UpdateIdle()
        {
            locomotion.Stop();
            locomotion.ClearFaceDirection();
            if (TargetAvailable && DistanceToTarget <= settings.DetectionRadius)
            {
                Enter(State.Notice);
            }
        }

        private void UpdateNotice()
        {
            locomotion.Stop();
            locomotion.FaceDirection(DirectionToTarget);
            if (stateTime >= settings.NoticeDuration)
            {
                Enter(State.Chase);
            }
        }

        private void UpdateChase()
        {
            if (LostTarget())
            {
                return;
            }

            float distance = DistanceToTarget;
            if (distance <= settings.AttackRange)
            {
                if (CanAttack)
                {
                    StartAttack();
                }
                else
                {
                    StartCircle();
                }
                return;
            }

            // Von weitem rennen, aus der Nähe gehen
            float speed = distance > settings.RunDistance ? settings.RunSpeed : settings.WalkSpeed;
            locomotion.SetDesiredVelocity(DirectionToTarget * speed);
            locomotion.ClearFaceDirection();
        }

        private void UpdateAttack()
        {
            locomotion.Stop();
            // Beim Ausholen folgt er dem Spieler mit dem Blick, im Schlag bleibt die Richtung fest
            if (attack.IsWindingUp)
            {
                locomotion.FaceDirection(DirectionToTarget);
            }
            else
            {
                locomotion.ClearFaceDirection();
            }
        }

        private void UpdateRecover()
        {
            locomotion.Stop();
            locomotion.FaceDirection(DirectionToTarget);
            if (stateTime >= settings.RecoveryDuration)
            {
                Enter(State.Retreat);
            }
        }

        private void UpdateRetreat()
        {
            if (LostTarget())
            {
                return;
            }

            locomotion.FaceDirection(DirectionToTarget);
            if (DistanceToTarget >= settings.KeepDistance || stateTime >= settings.RetreatMaxDuration)
            {
                StartCircle();
                return;
            }
            locomotion.SetDesiredVelocity(-DirectionToTarget * settings.BackwardSpeed);
        }

        private void UpdateCircle()
        {
            if (LostTarget())
            {
                return;
            }

            Vector3 toTarget = DirectionToTarget;
            float distance = DistanceToTarget;
            locomotion.FaceDirection(toTarget);

            if (stateTime >= stateDuration)
            {
                if (CanAttack)
                {
                    Enter(State.Chase);
                    return;
                }
                // Noch nicht bereit: weiter umkreisen, eventuell in die andere Richtung
                StartCircle();
                return;
            }

            // Seitwärts um den Spieler, dabei grob den Abstand halten
            Vector3 sideways = Vector3.Cross(Vector3.up, toTarget) * circleSign;
            Vector3 desired = sideways * settings.StrafeSpeed;
            if (distance < settings.KeepDistance - 0.5f)
            {
                desired -= toTarget * settings.BackwardSpeed;
            }
            else if (distance > settings.KeepDistance + 1.5f)
            {
                desired += toTarget * settings.WalkSpeed * 0.5f;
            }
            locomotion.SetDesiredVelocity(desired);
        }

        private void UpdateFlinch()
        {
            locomotion.Stop();
            if (stateTime >= settings.FlinchDuration)
            {
                animator.CrossFadeInFixedTime(LocomotionStateName, settings.CrossFade, 0);
                Enter(TargetAvailable ? State.Chase : State.ReturnHome);
            }
        }

        private void UpdateStagger()
        {
            locomotion.Stop();
            locomotion.ClearFaceDirection();
            if (stateTime >= stateDuration)
            {
                animator.CrossFadeInFixedTime(LocomotionStateName, settings.CrossFade, 0);
                // Taumeln zählt wie ein beendeter Angriff, er greift also nicht sofort wieder an
                lastAttackEndTime = Time.time;
                Enter(TargetAvailable ? State.Chase : State.ReturnHome);
            }
        }

        private void UpdateReturnHome()
        {
            if (TargetAvailable && DistanceToTarget <= settings.DetectionRadius)
            {
                Enter(State.Notice);
                return;
            }

            Vector3 toHome = startPosition - transform.position;
            toHome.y = 0f;
            if (toHome.magnitude <= HomeReachedDistance)
            {
                locomotion.Stop();
                locomotion.FaceDirection(startRotation * Vector3.forward);
                if (Quaternion.Angle(transform.rotation, startRotation) < 5f)
                {
                    Enter(State.Idle);
                }
                return;
            }

            locomotion.SetDesiredVelocity(toHome.normalized * settings.WalkSpeed);
            locomotion.ClearFaceDirection();
        }

        // ---------- Übergänge ----------

        private void Enter(State newState)
        {
            if (logStateChanges)
            {
                Debug.Log($"[Gegner] {state} → {newState}", this);
            }

            state = newState;
            stateTime = 0f;

            // Während eines eigenen Angriffs und beim Taumeln leuchtet er bei Treffern nur auf
            if (hitReaction != null)
            {
                hitReaction.PlayAnimation = newState != State.Attack && newState != State.Stagger && newState != State.Defeated;
            }
        }

        private void StartAttack()
        {
            Enter(State.Attack);
            locomotion.Stop();
            attack.Begin(targetReceiver);
        }

        private void StartCircle()
        {
            circleSign = Random.value < 0.5f ? -1f : 1f;
            stateDuration = Random.Range(settings.CircleDurationMin, settings.CircleDurationMax);
            Enter(State.Circle);
        }

        private void StartStagger(float duration)
        {
            attack.Cancel();
            // Schon am Taumeln: nicht verkürzen
            float remaining = state == State.Stagger ? stateDuration - stateTime : 0f;
            duration = Mathf.Max(duration, remaining);

            Enter(State.Stagger);
            stateDuration = duration;
            locomotion.Stop();

            // Trefferanimation so verlangsamen, dass sie das ganze Taumeln ausfüllt
            animator.SetFloat(StaggerSpeedHash, Mathf.Clamp(staggerClipLength / Mathf.Max(0.05f, duration), 0.1f, 3f));
            animator.CrossFadeInFixedTime(StaggerStateName, 0.1f, 0, 0f);
        }

        /// <summary>Spieler außer Reichweite oder bewusstlos: zurück zum Startpunkt.</summary>
        private bool LostTarget()
        {
            if (TargetAvailable && DistanceToTarget <= settings.LoseRadius)
            {
                return false;
            }
            Enter(State.ReturnHome);
            return true;
        }

        // ---------- Ereignisse ----------

        private void OnDamaged(float amount, Vector3 sourcePosition)
        {
            if (state == State.Defeated || health.IsDefeated)
            {
                return;
            }

            // Schwerer Angriff des Spielers: unterbricht auch einen laufenden Angriff
            if (targetMelee != null && targetMelee.IsHeavyAttack)
            {
                StartStagger(settings.HeavyStaggerDuration);
                return;
            }

            // Normale Treffer unterbrechen weder Angriff noch Taumeln
            if (state == State.Attack || state == State.Stagger)
            {
                return;
            }

            // Sonst kurz stehen bleiben (EnemyHitReaction spielt die Trefferanimation)
            Enter(State.Flinch);
            locomotion.Stop();
        }

        private void OnDefeated(Health defeated)
        {
            attack.Cancel();
            locomotion.Stop();
            Enter(State.Defeated);
        }

        private void OnAttackFinished()
        {
            if (state != State.Attack)
            {
                return;
            }

            lastAttackEndTime = Time.time;
            animator.CrossFadeInFixedTime(LocomotionStateName, settings.CrossFade, 0);
            Enter(State.Recover);
        }

        private void OnAttackParried()
        {
            StartStagger(settings.ParryStaggerDuration);
        }

        /// <summary>Spieler ist wieder aufgewacht: Gegner mit vollem Leben zurück an den Startpunkt.</summary>
        private void OnPlayerRevived()
        {
            if (health.IsDefeated && defeat != null)
            {
                // Lässt ihn sofort wieder auftauchen, das meldet Respawned und ruft ResetBrain auf
                defeat.ResetNow();
                return;
            }

            health.ResetHealth();
            ResetBrain();
        }

        /// <summary>Zurück an den Startpunkt, in Kampfhaltung stehen, Angriff sofort wieder möglich.</summary>
        private void ResetBrain()
        {
            attack.Cancel();
            locomotion.Teleport(startPosition, startRotation);
            animator.Play(LocomotionStateName, 0, 0f);
            lastAttackEndTime = float.NegativeInfinity;
            Enter(State.Idle);
        }

        // ---------- Hilfen ----------

        /// <summary>Spieler vorhanden und nicht bewusstlos.</summary>
        private bool TargetAvailable => targetReceiver.CanBeHit;

        private bool CanAttack => Time.time - lastAttackEndTime >= settings.AttackCooldown;

        private float DistanceToTarget
        {
            get
            {
                Vector3 toTarget = target.position - transform.position;
                toTarget.y = 0f;
                return toTarget.magnitude;
            }
        }

        private Vector3 DirectionToTarget
        {
            get
            {
                Vector3 toTarget = target.position - transform.position;
                toTarget.y = 0f;
                return toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : transform.forward;
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (settings == null)
            {
                return;
            }

            // Erkennungsradius (Kupfer) und Abstand nach Angriffen (Violett)
            Gizmos.color = new Color(0.85f, 0.5f, 0.2f);
            Gizmos.DrawWireSphere(transform.position, settings.DetectionRadius);
            Gizmos.color = new Color(0.55f, 0.36f, 0.96f);
            Gizmos.DrawWireSphere(transform.position, settings.KeepDistance);
        }
    }
}
