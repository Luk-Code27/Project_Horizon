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
