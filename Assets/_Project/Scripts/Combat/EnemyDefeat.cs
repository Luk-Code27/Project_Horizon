using System;
using System.Collections;
using UnityEngine;

namespace ProjectHorizon.Combat
{
    /// <summary>
    /// Bei 0 Lebenspunkten fällt der Gegner um (kampfunfähig, USK 12), schrumpft nach kurzer Zeit weg
    /// und taucht auf Wunsch nach einer Weile mit vollem Leben wieder auf.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class EnemyDefeat : MonoBehaviour
    {
        private const string DefeatStateName = "Defeat";
        private const string IdleStateName = "Locomotion";

        [Tooltip("Sichtbare Figur (Kind-Objekt „Model“). Sie wird ausgeblendet und wieder eingeblendet.")]
        [SerializeField] private Transform model;

        [Tooltip("Animator der Figur. Leer lassen, dann wird er in den Kind-Objekten gesucht.")]
        [SerializeField] private Animator animator;

        [Header("Verschwinden")]
        [Tooltip("Wie lange der Gegner nach dem Umfallen liegen bleibt, bevor er verschwindet (Sekunden).")]
        [SerializeField, Range(0f, 10f)] private float vanishDelay = 3f;

        [Tooltip("Wie lange das Wegschrumpfen dauert (Sekunden).")]
        [SerializeField, Range(0.1f, 3f)] private float shrinkDuration = 0.5f;

        [Header("Wiederauftauchen")]
        [Tooltip("An: Der Gegner taucht nach der Wartezeit wieder auf. Aus: Er wird endgültig entfernt.")]
        [SerializeField] private bool respawn = true;

        [Tooltip("Wartezeit nach dem Verschwinden, bis der Gegner wieder auftaucht (Sekunden).")]
        [SerializeField, Range(0f, 60f)] private float respawnDelay = 5f;

        /// <summary>Wird gemeldet, sobald der Gegner wieder aufgetaucht ist (volles Leben, sichtbar).</summary>
        public event Action Respawned;

        private Health health;
        private Collider[] colliders;
        private Vector3 modelScale = Vector3.one;

        private void Awake()
        {
            health = GetComponent<Health>();
            colliders = GetComponents<Collider>();

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
            if (model == null && animator != null)
            {
                model = animator.transform;
            }
            if (model != null)
            {
                modelScale = model.localScale;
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
            StartCoroutine(DefeatSequence());
        }

        private IEnumerator DefeatSequence()
        {
            // Umfallen, danach kann er nicht mehr getroffen werden und blockiert den Weg nicht
            if (animator != null)
            {
                animator.CrossFadeInFixedTime(DefeatStateName, 0.1f, 0);
            }
            SetCollidersEnabled(false);

            yield return new WaitForSeconds(vanishDelay);

            // Wegschrumpfen
            if (model != null)
            {
                float time = 0f;
                while (time < shrinkDuration)
                {
                    time += Time.deltaTime;
                    model.localScale = Vector3.Lerp(modelScale, Vector3.zero, time / shrinkDuration);
                    yield return null;
                }
                model.gameObject.SetActive(false);
            }

            if (!respawn)
            {
                Destroy(gameObject);
                yield break;
            }

            yield return new WaitForSeconds(respawnDelay);
            Respawn();
        }

        /// <summary>Bricht das Umfallen bzw. die Wartezeit ab und lässt den Gegner sofort wieder auftauchen.</summary>
        public void ResetNow()
        {
            StopAllCoroutines();
            Respawn();
        }

        private void Respawn()
        {
            if (model != null)
            {
                model.localScale = modelScale;
                model.gameObject.SetActive(true);
            }
            if (animator != null)
            {
                animator.Play(IdleStateName, 0, 0f);
            }

            SetCollidersEnabled(true);
            health.ResetHealth();
            Respawned?.Invoke();
        }

        private void SetCollidersEnabled(bool value)
        {
            foreach (Collider target in colliders)
            {
                target.enabled = value;
            }
        }
    }
}
