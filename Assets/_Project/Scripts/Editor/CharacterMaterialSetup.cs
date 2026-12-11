using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ProjectHorizon.EditorTools
{
    /// <summary>
    /// Holt die in der Figur-FBX eingebetteten Texturen heraus, legt ein URP/Lit-Material an und
    /// lässt die FBX statt ihres eingebauten Materials dieses Material verwenden.
    /// </summary>
    public static class CharacterMaterialSetup
    {
        public const string CharacterPath = "Assets/_Project/Art/Characters/akai_e_espiritu.fbx";
        private const string CharacterFolder = "Assets/_Project/Art/Characters";
        private const string MaterialPath = CharacterFolder + "/M_Akai.mat";
        private const string DiffusePath = CharacterFolder + "/akai_diffuse.png";
        private const string NormalPath = CharacterFolder + "/akai_normal.png";
        private const string UrpLitShader = "Universal Render Pipeline/Lit";

        public static void SetUp()
        {
            ModelImporter importer = AssetImporter.GetAtPath(CharacterPath) as ModelImporter;
            if (importer == null)
            {
                Debug.LogError($"{SetupUtility.LogPrefix} Figur {CharacterPath} nicht gefunden.");
                return;
            }

            ExtractTextures(importer);
            PrepareNormalMap();

            Material material = GetOrCreateMaterial();
            if (material == null)
            {
                return;
            }

            RemapEmbeddedMaterials(importer, material);
        }

        /// <summary>Kopiert die eingebetteten Texturen als eigene Dateien in den Characters-Ordner.</summary>
        private static void ExtractTextures(ModelImporter importer)
        {
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(DiffusePath) != null)
            {
                return;
            }

            if (!importer.ExtractTextures(CharacterFolder))
            {
                Debug.LogWarning($"{SetupUtility.LogPrefix} Aus {CharacterPath} konnten keine Texturen herausgeholt werden.");
            }
            AssetDatabase.Refresh();

            if (AssetDatabase.LoadAssetAtPath<Texture2D>(DiffusePath) == null)
            {
                Debug.LogError($"{SetupUtility.LogPrefix} {DiffusePath} fehlt nach dem Herausholen. " +
                               "Bitte im Inspector der Figur unter Materials auf „Extract Textures…“ klicken und Art/Characters wählen.");
            }
            else
            {
                Debug.Log($"{SetupUtility.LogPrefix} Texturen nach {CharacterFolder} herausgeholt.");
            }
        }

        /// <summary>Stellt eine vorhandene Normal Map auf den passenden Texturtyp.</summary>
        private static void PrepareNormalMap()
        {
            TextureImporter normalImporter = AssetImporter.GetAtPath(NormalPath) as TextureImporter;
            if (normalImporter != null && normalImporter.textureType != TextureImporterType.NormalMap)
            {
                normalImporter.textureType = TextureImporterType.NormalMap;
                normalImporter.SaveAndReimport();
            }
        }

        /// <summary>Lädt oder erzeugt M_Akai und trägt die Texturen ein.</summary>
        private static Material GetOrCreateMaterial()
        {
            Shader shader = Shader.Find(UrpLitShader);
            if (shader == null)
            {
                Debug.LogError($"{SetupUtility.LogPrefix} Shader „{UrpLitShader}“ nicht gefunden. Ist URP aktiv?");
                return null;
            }

            Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, MaterialPath);
                Debug.Log($"{SetupUtility.LogPrefix} Material {MaterialPath} angelegt.");
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
            }

            Texture2D diffuse = AssetDatabase.LoadAssetAtPath<Texture2D>(DiffusePath);
            if (diffuse != null)
            {
                material.SetTexture("_BaseMap", diffuse);
                material.SetColor("_BaseColor", Color.white);
            }

            Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(NormalPath);
            if (normal != null)
            {
                material.SetTexture("_BumpMap", normal);
                material.EnableKeyword("_NORMALMAP");
            }

            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
            return material;
        }

        /// <summary>Sagt der FBX, dass sie für jedes eingebaute Material M_Akai verwenden soll.</summary>
        private static void RemapEmbeddedMaterials(ModelImporter importer, Material material)
        {
            bool alreadyRemapped = importer.GetExternalObjectMap().Values.Contains(material);
            Material[] embeddedMaterials = AssetDatabase.LoadAllAssetsAtPath(CharacterPath).OfType<Material>().ToArray();
            if (alreadyRemapped && embeddedMaterials.Length == 0)
            {
                return;
            }

            if (embeddedMaterials.Length == 0)
            {
                Debug.LogWarning($"{SetupUtility.LogPrefix} In {CharacterPath} wurde kein Material gefunden. " +
                                 "Bitte M_Akai von Hand auf die Figur ziehen.");
                return;
            }

            foreach (Material embedded in embeddedMaterials)
            {
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), embedded.name), material);
            }

            importer.SaveAndReimport();
            Debug.Log($"{SetupUtility.LogPrefix} Figur verwendet jetzt das Material {MaterialPath}.");
        }
    }
}
