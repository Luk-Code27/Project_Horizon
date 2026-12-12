using ProjectHorizon.Combat;
using UnityEditor;
using UnityEngine;

namespace ProjectHorizon.EditorTools
{
    /// <summary>
    /// Ergänzt den Player um Leben und Verteidigung: Daten-Asset PlayerHealthSettings, Health, PlayerDamageReceiver,
    /// HitFlash, PlayerHitReaction und PlayerUnconscious, dazu den Startpunkt „PlayerSpawn“, an dem er nach dem
    /// Bewusstlos-Werden aufwacht. Vorhandene Komponenten und Werte bleiben unverändert.
    /// </summary>
    public static class PlayerHealthSetup
    {
        private const string SettingsPath = "Assets/_Project/ScriptableObjects/PlayerHealthSettings.asset";
        private const string SpawnPointName = "PlayerSpawn";

        /// <summary>Richtet alles ein und gibt die Lebenspunkte des Players zurück (für die Lebensleiste).</summary>
        public static Health SetUp(GameObject player)
        {
            PlayerHealthSettings settings = GetOrCreateSettings();
            Animator animator = player.GetComponentInChildren<Animator>();

            Health health = SetupUtility.GetOrAddComponent<Health>(player);
            PlayerDamageReceiver receiver = SetupUtility.GetOrAddComponent<PlayerDamageReceiver>(player);
            HitFlash hitFlash = SetupUtility.GetOrAddComponent<HitFlash>(player);
            PlayerHitReaction hitReaction = SetupUtility.GetOrAddComponent<PlayerHitReaction>(player);
            PlayerUnconscious unconscious = SetupUtility.GetOrAddComponent<PlayerUnconscious>(player);

            SetupUtility.SetSerializedReference(receiver, "settings", settings);
            SetupUtility.SetSerializedReference(unconscious, "settings", settings);
            SetupUtility.SetSerializedReference(hitReaction, "hitFlash", hitFlash);
            SetupUtility.SetSerializedReference(unconscious, "spawnPoint", GetOrCreateSpawnPoint(player.transform));
            if (animator != null)
            {
                SetupUtility.SetSerializedReference(hitFlash, "visualRoot", animator.transform);
                SetupUtility.SetSerializedReference(hitReaction, "animator", animator);
                SetupUtility.SetSerializedReference(unconscious, "animator", animator);
            }

            Debug.Log($"{SetupUtility.LogPrefix} Leben und Trefferreaktion am Player eingerichtet.");
            return health;
        }

        /// <summary>Leeres Objekt an der aktuellen Position des Players. Kann im Editor verschoben werden.</summary>
        private static Transform GetOrCreateSpawnPoint(Transform player)
        {
            GameObject spawn = SetupUtility.FindRootObject(SpawnPointName);
            if (spawn != null)
            {
                return spawn.transform;
            }

            spawn = new GameObject(SpawnPointName);
            spawn.transform.SetPositionAndRotation(player.position, player.rotation);
            Debug.Log($"{SetupUtility.LogPrefix} Startpunkt „{SpawnPointName}“ an der Position des Players angelegt.");
            return spawn.transform;
        }

        private static PlayerHealthSettings GetOrCreateSettings()
        {
            PlayerHealthSettings settings = AssetDatabase.LoadAssetAtPath<PlayerHealthSettings>(SettingsPath);
            if (settings != null)
            {
                return settings;
            }

            // Neues Asset mit den Standardwerten aus PlayerHealthSettings
            settings = ScriptableObject.CreateInstance<PlayerHealthSettings>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"{SetupUtility.LogPrefix} Lebenswerte angelegt: {SettingsPath}");
            return settings;
        }
    }
}
