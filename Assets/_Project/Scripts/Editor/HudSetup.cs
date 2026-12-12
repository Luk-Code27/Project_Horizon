using ProjectHorizon.Combat;
using ProjectHorizon.UI;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectHorizon.EditorTools
{
    /// <summary>
    /// Legt das HUD an: einen Canvas über dem ganzen Bildschirm mit der Lebensleiste oben links (Platzhalter in Indigo,
    /// Violett und Kupfer) und einer dunklen Fläche zum Abblenden. Ein vorhandenes HUD bleibt, nur Fehlendes wird ergänzt.
    /// </summary>
    public static class HudSetup
    {
        private const string HudName = "HUD";
        private const string HealthBarName = "PlayerHealthBar";
        private const string FaderName = "ScreenFade";

        // Lebensleiste: Größe und Abstand zum Bildschirmrand bei 1920 × 1080 (skaliert mit der Auflösung)
        private static readonly Vector2 HealthBarSize = new Vector2(360f, 24f);
        private static readonly Vector2 HealthBarMargin = new Vector2(32f, 32f);
        private const float FrameThickness = 3f;

        // Abblend-Farbe: fast schwarzes Indigo
        private static readonly Color FadeColor = new Color(0.03f, 0.02f, 0.07f);

        /// <summary>Richtet das HUD ein und gibt den Fader zurück (für PlayerUnconscious).</summary>
        public static ScreenFader SetUp(Health playerHealth)
        {
            Transform hud = GetOrCreateHud();

            Transform healthBar = hud.Find(HealthBarName);
            if (healthBar == null)
            {
                healthBar = CreateHealthBar(hud);
                Debug.Log($"{SetupUtility.LogPrefix} Lebensleiste oben links angelegt.");
            }
            if (healthBar.TryGetComponent(out PlayerHealthBar logic))
            {
                SetupUtility.SetSerializedReference(logic, "health", playerHealth);
            }

            Transform fader = hud.Find(FaderName);
            if (fader == null)
            {
                fader = CreateFader(hud);
                Debug.Log($"{SetupUtility.LogPrefix} Abblend-Fläche angelegt.");
            }
            // Abblenden immer ganz oben, also als letztes Kind zeichnen
            fader.SetAsLastSibling();

            return fader.GetComponent<ScreenFader>();
        }

        private static Transform GetOrCreateHud()
        {
            GameObject hud = SetupUtility.FindRootObject(HudName);
            if (hud != null)
            {
                return hud.transform;
            }

            hud = new GameObject(HudName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            Canvas canvas = hud.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = hud.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Debug.Log($"{SetupUtility.LogPrefix} HUD-Canvas angelegt.");
            return hud.transform;
        }

        /// <summary>Rahmen, Hintergrund, Kupfer-Streifen und Füllung, dazu Logik (PlayerHealthBar) und Optik (HealthBarView).</summary>
        private static Transform CreateHealthBar(Transform hud)
        {
            GameObject bar = new GameObject(HealthBarName, typeof(RectTransform));
            RectTransform barRect = bar.GetComponent<RectTransform>();
            barRect.SetParent(hud, false);
            barRect.anchorMin = new Vector2(0f, 1f);
            barRect.anchorMax = new Vector2(0f, 1f);
            barRect.pivot = new Vector2(0f, 1f);
            barRect.sizeDelta = HealthBarSize;
            barRect.anchoredPosition = new Vector2(HealthBarMargin.x, -HealthBarMargin.y);

            Image frame = CreateImage("Frame", barRect, Vector2.zero);
            Image background = CreateImage("Background", frame.rectTransform, Vector2.one * FrameThickness);
            Image trail = CreateImage("DamageTrail", background.rectTransform, Vector2.zero);
            Image fill = CreateImage("Fill", background.rectTransform, Vector2.zero);

            HealthBarView view = bar.AddComponent<HealthBarView>();
            SetupUtility.SetSerializedReference(view, "frame", frame);
            SetupUtility.SetSerializedReference(view, "background", background);
            SetupUtility.SetSerializedReference(view, "damageTrail", trail);
            SetupUtility.SetSerializedReference(view, "fill", fill);
            view.ApplyColors();

            PlayerHealthBar logic = bar.AddComponent<PlayerHealthBar>();
            SetupUtility.SetSerializedReference(logic, "view", view);

            return barRect;
        }

        private static Transform CreateFader(Transform hud)
        {
            Image image = CreateImage(FaderName, (RectTransform)hud, Vector2.zero);
            image.color = FadeColor;

            CanvasGroup group = image.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            image.gameObject.AddComponent<ScreenFader>();
            return image.transform;
        }

        /// <summary>UI-Bild, das sein Eltern-Objekt bis auf einen Rand ausfüllt. Die Farbe setzt HealthBarView.</summary>
        private static Image CreateImage(string name, RectTransform parent, Vector2 inset)
        {
            GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            RectTransform rect = imageObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = inset;
            rect.offsetMax = -inset;

            Image image = imageObject.GetComponent<Image>();
            image.raycastTarget = false;
            return image;
        }
    }
}
