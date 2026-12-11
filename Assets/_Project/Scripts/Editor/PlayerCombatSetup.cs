using ProjectHorizon.Combat;
using ProjectHorizon.Player;
using UnityEditor;
using UnityEngine;

namespace ProjectHorizon.EditorTools
{
    /// <summary>
    /// Ergänzt den Player um den Nahkampf: Daten-Asset mit den Kampfwerten, PlayerActionState,
    /// PlayerMeleeAttack und PlayerBlock. Vorhandene Komponenten und Werte bleiben unverändert.
    /// </summary>
    public static class PlayerCombatSetup
    {
        private const string SettingsPath = "Assets/_Project/ScriptableObjects/PlayerCombatSettings.asset";

        public static void SetUp(GameObject player)
        {
            PlayerCombatSettings settings = GetOrCreateSettings();
            Animator animator = player.GetComponentInChildren<Animator>();

            SetupUtility.GetOrAddComponent<PlayerActionState>(player);
            PlayerMeleeAttack meleeAttack = SetupUtility.GetOrAddComponent<PlayerMeleeAttack>(player);
            PlayerBlock block = SetupUtility.GetOrAddComponent<PlayerBlock>(player);

            SetupUtility.SetSerializedReference(meleeAttack, "settings", settings);
            SetupUtility.SetSerializedReference(block, "settings", settings);
            if (animator != null)
            {
                SetupUtility.SetSerializedReference(meleeAttack, "animator", animator);
                SetupUtility.SetSerializedReference(block, "animator", animator);
            }

            Debug.Log($"{SetupUtility.LogPrefix} Kampf-Komponenten am Player eingerichtet.");
        }

        private static PlayerCombatSettings GetOrCreateSettings()
        {
            PlayerCombatSettings settings = AssetDatabase.LoadAssetAtPath<PlayerCombatSettings>(SettingsPath);
            if (settings != null)
            {
                return settings;
            }

            // Neues Asset mit den Standardwerten aus PlayerCombatSettings
            settings = ScriptableObject.CreateInstance<PlayerCombatSettings>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"{SetupUtility.LogPrefix} Kampfwerte angelegt: {SettingsPath}");
            return settings;
        }
    }
}
