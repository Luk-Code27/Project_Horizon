using System.Collections;
using UnityEngine;

namespace ProjectHorizon.Combat
{
    /// <summary>
    /// Lässt alle Renderer einer Figur kurz in einer Farbe aufleuchten (z. B. rot bei einem Treffer)
    /// und klingt dann wieder ab. Ohne Blut oder Wunden (USK 12).
    /// </summary>
    public class HitFlash : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Tooltip("Wurzel der sichtbaren Figur. Leer lassen, dann werden alle Renderer unter diesem Objekt genommen.")]
        [SerializeField] private Transform visualRoot;

        private Renderer[] renderers;
        private Color[] originalColors;
        private MaterialPropertyBlock propertyBlock;
        private Coroutine flashRoutine;

        private void Awake()
        {
            Transform root = visualRoot != null ? visualRoot : transform;
            renderers = root.GetComponentsInChildren<Renderer>(true);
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

        private void OnDisable()
        {
            SetAmount(Color.white, 0f);
            flashRoutine = null;
        }

        /// <summary>Startet das Aufleuchten neu, auch wenn gerade noch eines läuft.</summary>
        public void Flash(Color color, float duration)
        {
            if (!isActiveAndEnabled)
            {
                return;
            }
            if (flashRoutine != null)
            {
                StopCoroutine(flashRoutine);
            }
            flashRoutine = StartCoroutine(FlashRoutine(color, duration));
        }

        private IEnumerator FlashRoutine(Color color, float duration)
        {
            float time = 0f;
            while (time < duration)
            {
                SetAmount(color, 1f - time / duration);
                time += Time.deltaTime;
                yield return null;
            }
            SetAmount(color, 0f);
            flashRoutine = null;
        }

        /// <summary>0 = normale Farbe, 1 = volle Aufleucht-Farbe.</summary>
        private void SetAmount(Color color, float amount)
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
                    propertyBlock.SetColor(BaseColorId, Color.Lerp(originalColors[i], color, amount));
                }
                renderers[i].SetPropertyBlock(propertyBlock);
            }
        }
    }
}
