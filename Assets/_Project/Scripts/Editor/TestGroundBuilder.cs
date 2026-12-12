using System.Linq;
using ProjectHorizon.Combat;
using ProjectHorizon.UI;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectHorizon.EditorTools
{
    /// <summary>
    /// Richtet per Menübefehl das komplette Testgelände ein: Input-Datei an ihren Platz, Szene „TestGround“
    /// mit Boden und Hindernissen, animierte Spielerfigur mit Platzhalter-Waffen, Leben und Lebensleiste,
    /// Cinemachine-Kamera, Mauszeiger-Sperre, Zielerfassung und zwei Testgegner mit KI.
    /// Kann beliebig oft ausgeführt werden: Vorhandenes bleibt erhalten, nur Fehlendes wird ergänzt.
    /// Nur im Editor verfügbar (liegt in einem Ordner „Editor“).
    /// Menü: Project Horizon > Testgelände erzeugen
    /// </summary>
    public static class TestGroundBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/TestGround.unity";
        private const string EnvironmentName = "Environment";
        private const string InputActionsOldPath = "Assets/InputSystem_Actions.inputactions";
        private const string InputActionsNewPath = "Assets/_Project/Input/InputSystem_Actions.inputactions";

        [MenuItem("Project Horizon/Testgelände erzeugen")]
        private static void BuildTestGround()
        {
            string inputActionsPath = MoveInputActions();

            // Material der Figur und Animationen vorbereiten, bevor die Szene geöffnet wird (das Neu-Importieren kann kurz dauern)
            CharacterMaterialSetup.SetUp();
            AnimationImportSetup.SetUp(false);
            AnimatorController animatorController = AnimatorControllerSetup.GetOrCreate();
            AnimatorController enemyAnimatorController = EnemyAnimatorSetup.GetOrCreate();

            if (!OpenOrCreateScene())
            {
                return;
            }

            if (SetupUtility.FindRootObject(EnvironmentName) == null)
            {
                BuildEnvironment();
                Debug.Log($"{SetupUtility.LogPrefix} Boden und Hindernisse angelegt.");
            }
            else
            {
                Debug.Log($"{SetupUtility.LogPrefix} Environment vorhanden, bleibt unverändert.");
            }

            Transform cameraTarget = PlayerSetup.SetUp(inputActionsPath, animatorController);
            PlayerCameraSetup.SetUp(cameraTarget, inputActionsPath);

            // Nahkampf: Kampf-Komponenten und Platzhalter-Waffen
            GameObject player = cameraTarget.parent.gameObject;
            PlayerCombatSetup.SetUp(player);
            WeaponSetup.SetUp(player);
            // Leben, Lebensleiste und Abblenden für den Spieler
            Health playerHealth = PlayerHealthSetup.SetUp(player);
            ScreenFader screenFader = HudSetup.SetUp(playerHealth);
            if (player.TryGetComponent(out PlayerUnconscious unconscious))
            {
                SetupUtility.SetSerializedReference(unconscious, "screenFader", screenFader);
            }

            // Zielerfassung: Lock-on-Kamera, Marker im HUD (braucht Kamera und HUD von oben)
            PlayerLockOnSetup.SetUp(player, cameraTarget);

            // Zwei Testgegner mit KI, die den Player angreifen
            TestEnemySetup.SetUp(enemyAnimatorController, player);

            // Szene speichern und in die Build-Liste eintragen
            Scene scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                Debug.LogError($"{SetupUtility.LogPrefix} Szene konnte nicht unter {ScenePath} gespeichert werden.");
                return;
            }
            AddSceneToBuildSettings();

            Debug.Log($"{SetupUtility.LogPrefix} Fertig. Szene gespeichert unter {ScenePath}. Jetzt Play drücken.");
        }

        /// <summary>
        /// Verschiebt InputSystem_Actions nach _Project/Input (über die AssetDatabase, Verweise bleiben erhalten).
        /// Gibt den aktuellen Pfad zurück oder null, wenn die Datei nicht gefunden wurde.
        /// </summary>
        private static string MoveInputActions()
        {
            if (AssetDatabase.LoadMainAssetAtPath(InputActionsNewPath) != null)
            {
                return InputActionsNewPath;
            }

            if (AssetDatabase.LoadMainAssetAtPath(InputActionsOldPath) == null)
            {
                Debug.LogError($"{SetupUtility.LogPrefix} InputSystem_Actions weder unter {InputActionsOldPath} noch unter " +
                               $"{InputActionsNewPath} gefunden. Bitte die Datei im Project-Fenster suchen und nach " +
                               "Assets/_Project/Input ziehen, dann den Befehl erneut ausführen.");
                return null;
            }

            string error = AssetDatabase.MoveAsset(InputActionsOldPath, InputActionsNewPath);
            if (!string.IsNullOrEmpty(error))
            {
                Debug.LogError($"{SetupUtility.LogPrefix} InputSystem_Actions konnte nicht verschoben werden: {error}");
                return InputActionsOldPath;
            }

            Debug.Log($"{SetupUtility.LogPrefix} InputSystem_Actions nach {InputActionsNewPath} verschoben.");
            return InputActionsNewPath;
        }

        /// <summary>Öffnet die vorhandene Szene TestGround oder legt sie neu an.</summary>
        private static bool OpenOrCreateScene()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.path == ScenePath)
            {
                return true;
            }

            // Ungespeicherte Änderungen in der offenen Szene nicht verlieren
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.LogWarning($"{SetupUtility.LogPrefix} Abgebrochen.");
                return false;
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                return true;
            }

            // Neue Szene mit Hauptkamera und Sonnenlicht
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            return EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static void AddSceneToBuildSettings()
        {
            if (EditorBuildSettings.scenes.Any(buildScene => buildScene.path == ScenePath))
            {
                return;
            }

            EditorBuildSettings.scenes = EditorBuildSettings.scenes
                .Append(new EditorBuildSettingsScene(ScenePath, true))
                .ToArray();
        }

        /// <summary>Baut Boden, Kisten, Rampe, Treppe, Wand und Sprunglücke.</summary>
        private static void BuildEnvironment()
        {
            Material groundMaterial = SetupUtility.GetOrCreateMaterial("M_Ground", new Color(0.36f, 0.45f, 0.33f));
            Material obstacleMaterial = SetupUtility.GetOrCreateMaterial("M_Obstacle", new Color(0.78f, 0.62f, 0.42f));
            Material rampMaterial = SetupUtility.GetOrCreateMaterial("M_Ramp", new Color(0.42f, 0.58f, 0.78f));
            Material wallMaterial = SetupUtility.GetOrCreateMaterial("M_Wall", new Color(0.6f, 0.6f, 0.62f));

            Transform environment = new GameObject(EnvironmentName).transform;
            // Boden: 50 × 50 m, Oberkante auf Höhe 0
            CreateBlock("Ground", environment, new Vector3(0f, -0.5f, 0f), new Vector3(50f, 1f, 50f), groundMaterial);

            // Kisten in verschiedenen Höhen (die höchste ist mit dem Standard-Sprung gerade noch erreichbar)
            CreateBlock("Crate_Low", environment, new Vector3(-3f, 0.25f, 4f), new Vector3(1.5f, 0.5f, 1.5f), obstacleMaterial);
            CreateBlock("Crate_Medium", environment, new Vector3(0f, 0.5f, 4f), new Vector3(1.5f, 1f, 1.5f), obstacleMaterial);
            CreateBlock("Crate_High", environment, new Vector3(3f, 0.65f, 4f), new Vector3(1.5f, 1.3f, 1.5f), obstacleMaterial);

            // Rampe mit 20° Steigung und Plattform am oberen Ende
            CreateBlock("Ramp", environment, new Vector3(-8f, 1.25f, 5f), new Vector3(3f, 0.3f, 8f), rampMaterial,
                Quaternion.Euler(-20f, 0f, 0f));
            CreateBlock("Ramp_Platform", environment, new Vector3(-8f, 1.35f, 11f), new Vector3(3f, 2.7f, 4.5f), obstacleMaterial);

            // Treppe: 8 Stufen à 25 cm Höhe und 40 cm Tiefe, oben eine Plattform
            Transform stairs = new GameObject("Stairs").transform;
            stairs.SetParent(environment);
            const int stepCount = 8;
            const float stepHeight = 0.25f;
            const float stepDepth = 0.4f;
            for (int i = 0; i < stepCount; i++)
            {
                float height = (i + 1) * stepHeight;
                CreateBlock($"Step_{i + 1:00}", stairs,
                    new Vector3(8f, height * 0.5f, 2f + i * stepDepth),
                    new Vector3(3f, height, stepDepth), obstacleMaterial);
            }
            CreateBlock("Stairs_Platform", stairs, new Vector3(8f, 1f, 6.5f), new Vector3(3f, 2f, 3f), obstacleMaterial);

            // Hohe Wand, die man nicht überspringen kann (gut zum Testen der Kamera)
            CreateBlock("Wall", environment, new Vector3(0f, 1.5f, 15f), new Vector3(12f, 3f, 0.5f), wallMaterial);

            // Zwei Plattformen mit 2 m Lücke für Sprünge mit Anlauf
            CreateBlock("Gap_Platform_A", environment, new Vector3(14f, 0.5f, -6f), new Vector3(4f, 1f, 4f), obstacleMaterial);
            CreateBlock("Gap_Platform_B", environment, new Vector3(14f, 0.5f, -12f), new Vector3(4f, 1f, 4f), obstacleMaterial);
        }

        /// <summary>Erzeugt einen Würfel mit Collider an der angegebenen Stelle.</summary>
        private static void CreateBlock(string name, Transform parent, Vector3 position, Vector3 size, Material material)
        {
            CreateBlock(name, parent, position, size, material, Quaternion.identity);
        }

        private static void CreateBlock(string name, Transform parent, Vector3 position, Vector3 size, Material material,
            Quaternion rotation)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetParent(parent);
            block.transform.SetPositionAndRotation(position, rotation);
            block.transform.localScale = size;
            block.GetComponent<MeshRenderer>().sharedMaterial = material;
            block.isStatic = true;
        }
    }
}
