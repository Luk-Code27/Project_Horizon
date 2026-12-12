using System.Collections;
using UnityEngine;

namespace ProjectHorizon.Combat
{
    /// <summary>
    /// Reaktion des Gegners auf einen Treffer: kurze Trefferanimation und kurzes rotes Aufleuchten.
    /// Bewusst ohne Blut oder Wunden (USK 12).
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class EnemyHitReaction : MonoBehaviour
    {
        // Namen der Zustände im Gegner-Animator, müssen zu EnemyAnimatorSetup passen
        private static readonly string[] HitStateNames = { "Hit1", "Hit2" };
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Tooltip("Animator der sichtbaren Figur. Leer lassen, dann wird er in den Kind-Objekten gesucht.")]
        [SerializeField] private Animator animator;

        [Header("Aufleuchten")]
        [Tooltip("Farbe, in der der Gegner bei einem Treffer kurz aufleuchtet.")]
        [SerializeField] private Color flashColor = new Color(1f, 0.25f, 0.25f);

        [Tooltip("Wie lange das Aufleuchten dauert (Sekunden). Es klingt in dieser Zeit wieder ab.")]
        [SerializeField, Range(0.05f, 1f)] private float flashDuration = 0.25f;

        [Header("Animation")]
        [Tooltip("Überblendzeit in die Trefferanimation (Sekunden).")]
        [SerializeField, Range(0f, 0.3f)] private float hitCrossFade = 0.05f;

        /// <summary>
        /// Ob ein Treffer die Trefferanimation abspielt. Die Gegner-KI schaltet das während eines eigenen Angriffs
        /// und beim Taumeln aus, dann leuchtet der Gegner nur rot auf.
        /// </summary>
        public bool PlayAnimation { get; set; } = true;

        private Health health;
        private Renderer[] renderers;
        private Color[] originalColors;
        private MaterialPropertyBlock propertyBlock;
        private Coroutine flashRoutine;
        private int nextHitState;

        private void Awake()
        {
            health = GetComponent<Health>();
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            // Nur Figuren-Renderer mit Grundfarbe einfärben (der Lebensbalken ist UI und kein Renderer)
            renderers = GetComponentsInChildren<Renderer>(true);
            originalColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                Material material = renderers[i].sharedMaterial;
                originalColors[i] = material != null && material.HasProperty(BaseColorId)
                    ? material.GetColor(BaseColorId)
                    : Color.white;
            }
            propertyBlock = new MaterialPropertyBlock();
        }

        private void OnEnable()
        {
            health.Damaged += OnDamaged;
        }

        private void OnDisable()
        {
            health.Damaged -= OnDamaged;
            if (flashRoutine != null)
            {
                StopCoroutine(flashRoutine);
                flashRoutine = null;
            }
            SetFlashAmount(0f);
        }

        private void OnDamaged(float amount, Vector3 sourcePosition)
        {
            if (flashRoutine != null)
            {
                StopCoroutine(flashRoutine);
            }
            flashRoutine = StartCoroutine(Flash());

            // Beim letzten Treffer übernimmt EnemyDefeat die Animation (Umfallen)
            if (!health.IsDefeated && animator != null && PlayAnimation)
            {
                animator.CrossFadeInFixedTime(HitStateNames[nextHitState], hitCrossFade, 0, 0f);
                nextHitState = (nextHitState + 1) % HitStateNames.Length;
            }
        }

        private IEnumerator Flash()
        {
            float time = 0f;
            while (time < flashDuration)
            {
                SetFlashAmount(1f - time / flashDuration);
                time += Time.deltaTime;
                yield return null;
            }
            SetFlashAmount(0f);
            flashRoutine = null;
        }

        /// <summary>0 = normale Farbe, 1 = volle Aufleucht-Farbe.</summary>
        private void SetFlashAmount(float amount)
        {
            if (renderers == null)
            {
                return;
            }

            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null)
                {
                    continue;
                }

                // Ein leerer Block hebt die Überschreibung auf, der Renderer zeigt wieder sein Material
                propertyBlock.Clear();
                if (amount > 0f)
                {
                    propertyBlock.SetColor(BaseColorId, Color.Lerp(originalColors[i], flashColor, amount));
                }
                renderers[i].SetPropertyBlock(propertyBlock);
            }
        }
    }
}
