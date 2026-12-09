using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectHorizon.EditorTools
{
    /// <summary>
    /// Erzeugt per Menübefehl die Szene „TestGround“ mit Boden, Kisten, Rampe, Treppe,
    /// Wand und einer Sprunglücke. Nur im Editor verfügbar (liegt in einem Ordner „Editor“).
    /// Menü: Project Horizon > Testgelände erzeugen
    /// </summary>
    public static class TestGroundBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/TestGround.unity";
        private const string MaterialFolder = "Assets/_Project/Materials";

        [MenuItem("Project Horizon/Testgelände erzeugen")]
        private static void BuildTestGround()
        {
            // Vorhandene Szene nur nach Rückfrage überschreiben
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
                !EditorUtility.DisplayDialog("Testgelände erzeugen",
                    "Die Szene TestGround gibt es schon. Soll sie neu erzeugt und überschrieben werden?",
                    "Überschreiben", "Abbrechen"))
            {
                return;
            }

            // Ungespeicherte Änderungen in der offenen Szene nicht verlieren
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            // Neue Szene mit Hauptkamera und Sonnenlicht
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            Material groundMaterial = GetOrCreateMaterial("M_Ground", new Color(0.36f, 0.45f, 0.33f));
            Material obstacleMaterial = GetOrCreateMaterial("M_Obstacle", new Color(0.78f, 0.62f, 0.42f));
            Material rampMaterial = GetOrCreateMaterial("M_Ramp", new Color(0.42f, 0.58f, 0.78f));
            Material wallMaterial = GetOrCreateMaterial("M_Wall", new Color(0.6f, 0.6f, 0.62f));

            Transform environment = new GameObject("Environment").transform;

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

            // Szene speichern und als einzige Szene in die Build-Liste eintragen
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            Debug.Log($"Testgelände erzeugt und gespeichert unter {ScenePath}.");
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

        /// <summary>Lädt ein Material aus dem Materials-Ordner oder legt es neu an (URP/Lit).</summary>
        private static Material GetOrCreateMaterial(string name, Color color)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                return material;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                Debug.LogWarning("Shader „Universal Render Pipeline/Lit“ nicht gefunden, nutze Standard-Shader.");
                shader = Shader.Find("Standard");
            }

            material = new Material(shader) { color = color };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
