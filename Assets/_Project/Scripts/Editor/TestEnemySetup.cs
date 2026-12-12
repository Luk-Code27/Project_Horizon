using System.Linq;
using ProjectHorizon.Combat;
using ProjectHorizon.Enemy;
using ProjectHorizon.UI;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectHorizon.EditorTools
{
    /// <summary>
    /// Legt den Testgegner „TestEnemy“ an: dieselbe Figur in anderer Farbe, mit Lebenspunkten, Trefferreaktion,
    /// Umfallen und Wiederauftauchen, einem kleinen Lebensbalken über dem Kopf, Platzhalter-Waffen und der Gegner-KI
    /// (Character Controller zum Laufen, Ausholen mit Kupfer-Licht, Angriffe).
    /// Dazu ein Ziel für die Zielerfassung (LockOnTarget). Es gibt zwei Testgegner, damit sich der Zielwechsel testen lässt.
    /// Ein vorhandener Testgegner bleibt, nur fehlende Komponenten werden ergänzt.
    /// </summary>
    public static class TestEnemySetup
    {
        public const string EnemyName = "TestEnemy";
        public const string SecondEnemyName = "TestEnemy2";
        private const string ModelName = "Model";
        private const string HealthBarName = "HealthBar";
        private const string EnemyMaterialName = "M_TestEnemy";
        private const string TelegraphLightName = "TelegraphLight";
        private const string AISettingsPath = "Assets/_Project/ScriptableObjects/EnemyAISettings.asset";

        // Character Controller wie beim Player
        private const float ControllerSkinWidth = 0.03f;

        // 5 m vor dem Startpunkt des Spielers, mit Blick zu ihm
        private static readonly Vector3 StartPosition = new Vector3(0f, 0f, 0f);
        private static readonly Quaternion StartRotation = Quaternion.Euler(0f, 180f, 0f);

        // Zweiter Testgegner: 4 m links daneben, etwas näher am Spieler, schräg zu ihm gedreht
        private static readonly Vector3 SecondStartPosition = new Vector3(-4f, 0f, -1f);
        private static readonly Quaternion SecondStartRotation = Quaternion.Euler(0f, 150f, 0f);

        // Größe des Colliders passend zur Figur (etwa 1,8 m groß)
        private const float ColliderHeight = 1.8f;
        private const float ColliderRadius = 0.3f;

        // Lebensbalken: 100 × 12 Einheiten, mal 0,008 = 80 cm breit, gut 2 m über dem Boden
        private static readonly Vector2 HealthBarSize = new Vector2(100f, 12f);
        private const float HealthBarScale = 0.008f;
        private const float HealthBarHeight = 2.15f;

        /// <summary>Legt beide Testgegner an bzw. ergänzt sie.</summary>
        public static void SetUp(AnimatorController enemyAnimatorController, GameObject player)
        {
            SetUpEnemy(enemyAnimatorController, player, EnemyName, StartPosition, StartRotation);
            SetUpEnemy(enemyAnimatorController, player, SecondEnemyName, SecondStartPosition, SecondStartRotation);
        }

        private static void SetUpEnemy(AnimatorController enemyAnimatorController, GameObject player, string enemyName,
            Vector3 startPosition, Quaternion startRotation)
        {
            GameObject enemy = SetupUtility.FindRootObject(enemyName);
            if (enemy == null)
            {
                enemy = new GameObject(enemyName);
                enemy.transform.SetPositionAndRotation(startPosition, startRotation);
                Debug.Log($"{SetupUtility.LogPrefix} Testgegner {enemyName} angelegt.");
            }
            else
            {
                Debug.Log($"{SetupUtility.LogPrefix} Testgegner {enemyName} vorhanden, fehlende Teile werden ergänzt.");
            }

            if (enemy.GetComponent<CapsuleCollider>() == null)
            {
                CapsuleCollider capsule = enemy.AddComponent<CapsuleCollider>();
                capsule.height = ColliderHeight;
                capsule.radius = ColliderRadius;
                capsule.center = new Vector3(0f, ColliderHeight * 0.5f, 0f);
            }

            Health health = SetupUtility.GetOrAddComponent<Health>(enemy);
            // Anvisierbar für die Zielerfassung
            SetupUtility.GetOrAddComponent<LockOnTarget>(enemy);
            Transform model = GetOrCreateModel(enemy, enemyAnimatorController);

            // Trefferreaktion und Umfallen erst nach der Figur hinzufügen, sie brauchen ihren Animator
            EnemyHitReaction hitReaction = SetupUtility.GetOrAddComponent<EnemyHitReaction>(enemy);
            EnemyDefeat defeat = SetupUtility.GetOrAddComponent<EnemyDefeat>(enemy);
            if (model != null)
            {
                Animator animator = model.GetComponent<Animator>();
                SetupUtility.SetSerializedReference(hitReaction, "animator", animator);
                SetupUtility.SetSerializedReference(defeat, "animator", animator);
                SetupUtility.SetSerializedReference(defeat, "model", model);
            }

            if (enemy.transform.Find(HealthBarName) == null)
            {
                CreateHealthBar(enemy.transform, health);
            }

            if (model != null)
            {
                // Schwert und Schild wie beim Spieler, damit man die Angriffe gut sieht
                WeaponSetup.SetUp(enemy);
                SetUpAI(enemy, model, player);
            }
        }

        /// <summary>
        /// Gegner-KI: Character Controller zum Laufen, Bewegung, Angriff, Kupfer-Licht fürs Ausholen und der Zustandsautomat.
        /// Der Capsule Collider bleibt als Trefferfläche für das Schwert des Spielers.
        /// </summary>
        private static void SetUpAI(GameObject enemy, Transform model, GameObject player)
        {
            EnemyAISettings settings = GetOrCreateAISettings();
            Animator animator = model.GetComponent<Animator>();

            if (enemy.GetComponent<CharacterController>() == null)
            {
                CharacterController controller = enemy.AddComponent<CharacterController>();
                controller.height = ColliderHeight;
                controller.radius = ColliderRadius;
                controller.skinWidth = ControllerSkinWidth;
                controller.center = new Vector3(0f, ColliderHeight * 0.5f, 0f);
                // Der Controller schwebt um die Skin Width über dem Boden, die Figur deshalb etwas tiefer setzen
                model.localPosition = new Vector3(0f, -ControllerSkinWidth, 0f);
                Debug.Log($"{SetupUtility.LogPrefix} Character Controller am Testgegner ergänzt.");
            }

            EnemyLocomotion locomotion = SetupUtility.GetOrAddComponent<EnemyLocomotion>(enemy);
            EnemyTelegraph telegraph = SetupUtility.GetOrAddComponent<EnemyTelegraph>(enemy);
            EnemyAttack attack = SetupUtility.GetOrAddComponent<EnemyAttack>(enemy);
            EnemyBrain brain = SetupUtility.GetOrAddComponent<EnemyBrain>(enemy);

            SetupUtility.SetSerializedReference(locomotion, "settings", settings);
            SetupUtility.SetSerializedReference(locomotion, "animator", animator);
            SetupUtility.SetSerializedReference(telegraph, "glowLight", GetOrCreateTelegraphLight(enemy.transform));
            SetupUtility.SetSerializedReference(attack, "settings", settings);
            SetupUtility.SetSerializedReference(attack, "animator", animator);
            SetupUtility.SetSerializedReference(attack, "telegraph", telegraph);
            SetupUtility.SetSerializedReference(brain, "settings", settings);
            SetupUtility.SetSerializedReference(brain, "animator", animator);
            if (player != null)
            {
                SetupUtility.SetSerializedReference(brain, "target", player.transform);
            }

            Debug.Log($"{SetupUtility.LogPrefix} Gegner-KI am Testgegner eingerichtet.");
        }

        /// <summary>Punktlicht vor der Brust, das beim Ausholen kupfern aufglüht. Anfangs aus.</summary>
        private static Light GetOrCreateTelegraphLight(Transform enemy)
        {
            Transform existing = enemy.Find(TelegraphLightName);
            if (existing != null && existing.TryGetComponent(out Light existingLight))
            {
                return existingLight;
            }

            GameObject lightObject = new GameObject(TelegraphLightName);
            lightObject.transform.SetParent(enemy, false);
            lightObject.transform.localPosition = new Vector3(0f, 1.3f, 0.45f);

            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.9f, 0.5f, 0.2f);
            light.range = 3f;
            light.intensity = 0f;
            light.shadows = LightShadows.None;
            light.enabled = false;
            return light;
        }

        private static EnemyAISettings GetOrCreateAISettings()
        {
            EnemyAISettings settings = AssetDatabase.LoadAssetAtPath<EnemyAISettings>(AISettingsPath);
            if (settings != null)
            {
                return settings;
            }

            // Neues Asset mit den Standardwerten aus EnemyAISettings
            settings = ScriptableObject.CreateInstance<EnemyAISettings>();
            AssetDatabase.CreateAsset(settings, AISettingsPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"{SetupUtility.LogPrefix} Werte der Gegner-KI angelegt: {AISettingsPath}");
            return settings;
        }

        private static Transform GetOrCreateModel(GameObject enemy, AnimatorController enemyAnimatorController)
        {
            Transform model = enemy.transform.Find(ModelName);
            if (model == null)
            {
                GameObject characterAsset = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterMaterialSetup.CharacterPath);
                if (characterAsset == null)
                {
                    Debug.LogError($"{SetupUtility.LogPrefix} Figur {CharacterMaterialSetup.CharacterPath} nicht gefunden, Testgegner ohne Figur.");
                    return null;
                }

                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(characterAsset);
                instance.name = ModelName;
                model = instance.transform;
                model.SetParent(enemy.transform, false);
                model.localPosition = Vector3.zero;
                model.localRotation = Quaternion.identity;
                ApplyEnemyMaterial(model);
            }

            Animator animator = SetupUtility.GetOrAddComponent<Animator>(model.gameObject);
            animator.applyRootMotion = false;
            if (animator.avatar == null)
            {
                animator.avatar = AssetDatabase.LoadAllAssetsAtPath(CharacterMaterialSetup.CharacterPath).OfType<Avatar>().FirstOrDefault();
            }
            if (enemyAnimatorController != null)
            {
                animator.runtimeAnimatorController = enemyAnimatorController;
            }
            else
            {
                Debug.LogError($"{SetupUtility.LogPrefix} Ohne EnemyAnimator bleibt der Testgegner unbewegt.", model);
            }

            return model;
        }

        /// <summary>Kopie des Figuren-Materials mit bläulicher Tönung, damit man Gegner und Spieler unterscheidet.</summary>
        private static void ApplyEnemyMaterial(Transform model)
        {
            string path = $"{SetupUtility.MaterialFolder}/{EnemyMaterialName}.mat";
            Material enemyMaterial = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (enemyMaterial == null)
            {
                Material source = AssetDatabase.LoadAssetAtPath<Material>(CharacterMaterialSetup.MaterialPath);
                if (source == null)
                {
                    Debug.LogWarning($"{SetupUtility.LogPrefix} {CharacterMaterialSetup.MaterialPath} nicht gefunden, Testgegner behält sein Material.");
                    return;
                }

                enemyMaterial = new Material(source);
                if (enemyMaterial.HasProperty("_BaseColor"))
                {
                    enemyMaterial.SetColor("_BaseColor", new Color(0.55f, 0.65f, 1f));
                }
                AssetDatabase.CreateAsset(enemyMaterial, path);
            }

            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                renderer.sharedMaterials = Enumerable.Repeat(enemyMaterial, renderer.sharedMaterials.Length).ToArray();
            }
        }

        /// <summary>World-Space-Canvas mit dunklem Hintergrund und roter Füllung.</summary>
        private static void CreateHealthBar(Transform enemy, Health health)
        {
            GameObject bar = new GameObject(HealthBarName, typeof(RectTransform), typeof(Canvas));
            bar.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            RectTransform barRect = bar.GetComponent<RectTransform>();
            barRect.SetParent(enemy, false);
            barRect.sizeDelta = HealthBarSize;
            barRect.localPosition = new Vector3(0f, HealthBarHeight, 0f);
            barRect.localScale = Vector3.one * HealthBarScale;

            RectTransform background = CreateImage("Background", barRect, new Color(0f, 0f, 0f, 0.65f));
            RectTransform fill = CreateImage("Fill", background, new Color(0.85f, 0.15f, 0.15f));
            // Schmaler Rand, damit der Hintergrund als Rahmen sichtbar bleibt
            fill.offsetMin = new Vector2(1.5f, 1.5f);
            fill.offsetMax = new Vector2(-1.5f, -1.5f);

            WorldHealthBar healthBar = bar.AddComponent<WorldHealthBar>();
            SetupUtility.SetSerializedReference(healthBar, "health", health);
            SetupUtility.SetSerializedReference(healthBar, "fill", fill);
            SetupUtility.SetSerializedReference(healthBar, "content", background.gameObject);

            Debug.Log($"{SetupUtility.LogPrefix} Lebensbalken über dem Testgegner angelegt.");
        }

        /// <summary>UI-Bild, das sein Eltern-Objekt ganz ausfüllt.</summary>
        private static RectTransform CreateImage(string name, RectTransform parent, Color color)
        {
            GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            RectTransform rect = imageObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image image = imageObject.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }
    }
}
