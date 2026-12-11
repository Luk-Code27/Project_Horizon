using UnityEditor;
using UnityEngine;

namespace ProjectHorizon.EditorTools
{
    /// <summary>
    /// Kleine Hilfsfunktionen für die Einrichtungs-Skripte im Editor.
    /// </summary>
    public static class SetupUtility
    {
        /// <summary>Präfix für alle Meldungen in der Console, damit man sie leicht findet.</summary>
        public const string LogPrefix = "[Testgelände]";

        /// <summary>Ordner für die selbst angelegten Materialien.</summary>
        public const string MaterialFolder = "Assets/_Project/Materials";

        /// <summary>Holt eine Komponente oder fügt sie hinzu, falls sie noch fehlt.</summary>
        public static T GetOrAddComponent<T>(GameObject target) where T : Component
        {
            T component = target.GetComponent<T>();
            return component != null ? component : target.AddComponent<T>();
        }

        /// <summary>
        /// Trägt einen Verweis in ein privates [SerializeField]-Feld ein, so als hätte man ihn im Inspector hineingezogen.
        /// Gibt false zurück, wenn es das Feld nicht gibt.
        /// </summary>
        public static bool SetSerializedReference(Object target, string fieldName, Object value)
        {
            SerializedObject serializedObject = new SerializedObject(target);
            SerializedProperty property = serializedObject.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogError($"{LogPrefix} Feld „{fieldName}“ an {target.GetType().Name} nicht gefunden.", target);
                return false;
            }

            property.objectReferenceValue = value;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        /// <summary>
        /// Lädt ein Material aus dem Materials-Ordner oder legt es neu an (URP/Lit).
        /// Vorhandene Materialien bleiben unverändert, damit eigene Anpassungen erhalten bleiben.
        /// </summary>
        public static Material GetOrCreateMaterial(string name, Color color, float metallic = 0f, float smoothness = 0.5f)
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
                Debug.LogWarning($"{LogPrefix} Shader „Universal Render Pipeline/Lit“ nicht gefunden, nutze Standard-Shader.");
                shader = Shader.Find("Standard");
            }

            material = new Material(shader) { color = color };
            if (material.HasProperty("_Metallic"))
            {
                material.SetFloat("_Metallic", metallic);
            }
            if (material.HasProperty("_Smoothness"))
            {
                material.SetFloat("_Smoothness", smoothness);
            }
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>
        /// Erzeugt eine Unity-Grundform ohne Collider (für Requisiten wie Waffen, die nichts blockieren sollen).
        /// </summary>
        public static Transform CreateVisualPrimitive(PrimitiveType type, string name, Transform parent,
            Vector3 localPosition, Vector3 localScale, Material material)
        {
            GameObject primitive = GameObject.CreatePrimitive(type);
            primitive.name = name;
            Object.DestroyImmediate(primitive.GetComponent<Collider>());
            primitive.transform.SetParent(parent, false);
            primitive.transform.localPosition = localPosition;
            primitive.transform.localRotation = Quaternion.identity;
            primitive.transform.localScale = localScale;
            primitive.GetComponent<MeshRenderer>().sharedMaterial = material;
            return primitive.transform;
        }

        /// <summary>Sucht ein Objekt in der obersten Ebene der Hierarchy über seinen Namen.</summary>
        public static GameObject FindRootObject(string name)
        {
            foreach (GameObject root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root.name == name)
                {
                    return root;
                }
            }

            return null;
        }
    }
}
