using System.Collections;
using UnityEngine;

namespace ProjectHorizon.UI
{
    /// <summary>
    /// Blendet den ganzen Bildschirm über eine dunkle Fläche ab und wieder auf (z. B. beim Bewusstlos-Werden).
    /// Die Fläche braucht eine CanvasGroup, deren Alpha hier gesteuert wird.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class ScreenFader : MonoBehaviour
    {
        private CanvasGroup canvasGroup;

        private void Awake()
        {
            canvasGroup = GetComponent<CanvasGroup>();
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }

        /// <summary>Bildschirm wird dunkel.</summary>
        public IEnumerator FadeOut(float duration)
        {
            return FadeTo(1f, duration);
        }

        /// <summary>Bildschirm wird wieder hell.</summary>
        public IEnumerator FadeIn(float duration)
        {
            return FadeTo(0f, duration);
        }

        private IEnumerator FadeTo(float targetAlpha, float duration)
        {
            float startAlpha = canvasGroup.alpha;
            float time = 0f;
            while (time < duration)
            {
                time += Time.deltaTime;
                // Weich ein- und auslaufen
                canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, Mathf.SmoothStep(0f, 1f, time / duration));
                yield return null;
            }
            canvasGroup.alpha = targetAlpha;
        }
    }
}
