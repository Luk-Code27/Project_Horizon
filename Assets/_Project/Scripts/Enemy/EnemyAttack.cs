using System;
using System.Collections.Generic;
using ProjectHorizon.Combat;
using UnityEngine;

namespace ProjectHorizon.Enemy
{
    /// <summary>
    /// Ein Angriff des Gegners: Erst holt er sichtbar aus (der Anfang der Animation läuft verlangsamt, dazu glüht
    /// EnemyTelegraph auf), dann schlägt er in normalem Tempo zu. Im Trefferfenster wird einmal geprüft, ob der
    /// Spieler in Reichweite und vor ihm steht. Ob das ein Treffer, Block oder eine Parade ist, entscheidet PlayerDamageReceiver.
    /// </summary>
    public class EnemyAttack : MonoBehaviour
    {
        private static readonly int AttackSpeedHash = Animator.StringToHash("AttackSpeed");

        private enum Phase
        {
            None,
            WindUp,
            Strike,
        }

        [Tooltip("Daten-Asset mit den Werten der Gegner-KI (EnemyAISettings).")]
        [SerializeField] private EnemyAISettings settings;

        [Tooltip("Animator der sichtbaren Figur. Leer lassen, dann wird er in den Kind-Objekten gesucht.")]
        [SerializeField] private Animator animator;

        [Tooltip("Aufglühen beim Ausholen. Leer lassen, dann wird EnemyTelegraph am Gegner gesucht.")]
        [SerializeField] private EnemyTelegraph telegraph;

        /// <summary>Der Angriff ist zu Ende (Animation durch).</summary>
        public event Action Finished;

        /// <summary>Der Spieler hat pariert. Der Angriff ist damit abgebrochen.</summary>
        public event Action Parried;

        public bool IsBusy => phase != Phase.None;
        public bool IsWindingUp => phase == Phase.WindUp;

        private readonly Dictionary<string, float> clipLengths = new Dictionary<string, float>();
        private Phase phase;
        private EnemyAttackData current;
        private PlayerDamageReceiver target;
        private float progress;
        private float clipLength;
        private bool hasHit;

        private void Awake()
        {
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
            if (telegraph == null)
            {
                telegraph = GetComponent<EnemyTelegraph>();
            }

            if (settings == null || animator == null || animator.runtimeAnimatorController == null)
            {
                Debug.LogError("EnemyAttack: Bitte im Inspector das EnemyAISettings-Asset eintragen " +
                               "und prüfen, ob die Figur einen Animator mit EnemyAnimator hat.", this);
                enabled = false;
                return;
            }

            // Die Clips heißen so wie ihre Zustände (siehe AnimationImportSetup und EnemyAnimatorSetup)
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                clipLengths[clip.name] = clip.length;
            }
        }

        /// <summary>Prüft, ob alle Angriffs-Zustände im Animator vorhanden sind.</summary>
        public bool HasAllStates()
        {
            // Kann vor dem eigenen Awake aufgerufen werden (EnemyBrain läuft früher), deshalb selbst nachsehen
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
            if (settings == null || animator == null || settings.Attacks == null || settings.Attacks.Length == 0)
            {
                return false;
            }

            foreach (EnemyAttackData attack in settings.Attacks)
            {
                if (attack == null || !animator.HasState(0, Animator.StringToHash(attack.StateName)))
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>Startet einen zufällig gewählten Angriff gegen den Spieler.</summary>
        public void Begin(PlayerDamageReceiver targetReceiver)
        {
            EnemyAttackData[] attacks = settings.Attacks;
            current = attacks[UnityEngine.Random.Range(0, attacks.Length)];
            target = targetReceiver;
            progress = 0f;
            hasHit = false;
            clipLength = clipLengths.TryGetValue(current.StateName, out float length) ? length : 1f;
            phase = Phase.WindUp;

            animator.SetFloat(AttackSpeedHash, GetWindUpSpeed());
            animator.CrossFadeInFixedTime(current.StateName, settings.CrossFade, 0, 0f);
            if (telegraph != null)
            {
                telegraph.SetCharge(0f);
            }
        }

        /// <summary>Bricht den Angriff ab (z. B. Taumeln). Die Animation übernimmt der Aufrufer.</summary>
        public void Cancel()
        {
            phase = Phase.None;
            if (telegraph != null)
            {
                telegraph.Release();
            }
        }

        private void Update()
        {
            if (phase == Phase.None)
            {
                return;
            }

            float speed = phase == Phase.WindUp ? GetWindUpSpeed() : settings.AttackSpeed;
            float previousProgress = progress;
            progress += Time.deltaTime * speed / Mathf.Max(0.01f, clipLength);

            if (phase == Phase.WindUp)
            {
                if (telegraph != null)
                {
                    telegraph.SetCharge(current.HitStart > 0f ? progress / current.HitStart : 1f);
                }

                if (progress >= current.HitStart)
                {
                    // Ausholen vorbei: ab jetzt normales Tempo
                    phase = Phase.Strike;
                    animator.SetFloat(AttackSpeedHash, settings.AttackSpeed);
                    if (telegraph != null)
                    {
                        telegraph.Release();
                    }
                }
            }

            // Treffer prüfen, solange sich dieser Frame mit dem Trefferfenster überschneidet
            if (!hasHit && previousProgress <= current.HitEnd && progress >= current.HitStart)
            {
                TryHit();
                if (phase == Phase.None)
                {
                    return;
                }
            }

            if (progress >= 1f)
            {
                phase = Phase.None;
                Finished?.Invoke();
            }
        }

        private void TryHit()
        {
            if (target == null || !IsInsideHitArea(target.transform.position))
            {
                return;
            }

            hasHit = true;
            HitResult result = target.ReceiveAttack(current.Damage, transform.position);
            if (result == HitResult.Parried)
            {
                Cancel();
                Parried?.Invoke();
            }
        }

        private bool IsInsideHitArea(Vector3 targetPosition)
        {
            Vector3 toTarget = targetPosition - transform.position;
            toTarget.y = 0f;
            if (toTarget.magnitude > settings.AttackReach)
            {
                return false;
            }
            if (toTarget.sqrMagnitude < 0.01f)
            {
                return true;
            }
            return Vector3.Angle(transform.forward, toTarget) <= settings.HitAngle * 0.5f;
        }

        /// <summary>Tempo, bei dem der Teil bis zum Treffer genau so lange dauert wie die Ausholzeit.</summary>
        private float GetWindUpSpeed()
        {
            float windUpLength = current.HitStart * clipLength;
            return Mathf.Clamp(windUpLength / Mathf.Max(0.05f, settings.WindUpDuration), 0.05f, settings.AttackSpeed);
        }

        private void OnDrawGizmosSelected()
        {
            if (settings == null)
            {
                return;
            }

            // Reichweite des Schlags (rot) und Angriffsbeginn (gelb)
            Gizmos.color = new Color(1f, 0.3f, 0.2f);
            Gizmos.DrawWireSphere(transform.position, settings.AttackReach);
            Gizmos.color = new Color(1f, 0.85f, 0.2f);
            Gizmos.DrawWireSphere(transform.position, settings.AttackRange);
        }
    }
}
