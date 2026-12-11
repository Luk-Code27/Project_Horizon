using System.Linq;
using ProjectHorizon.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ProjectHorizon.EditorTools
{
    /// <summary>
    /// Ersetzt die sichtbare Kapsel durch die Mixamo-Figur: blendet die Kapsel aus, hängt die Figur als Kind „Model“
    /// unter den Player, trägt den Animator Controller ein und fügt PlayerAnimationSync hinzu.
    /// </summary>
    public static class PlayerModelSetup
    {
        private const string ModelName = "Model";
        private const string CharacterPath = CharacterMaterialSetup.CharacterPath;

        public static void SetUp(GameObject player, AnimatorController animatorController)
        {
            HideCapsule(player);

            Transform model = player.transform.Find(ModelName);
            if (model == null)
            {
                model = CreateModel(player);
                if (model == null)
                {
                    return;
                }
            }
            else
            {
                Debug.Log($"{SetupUtility.LogPrefix} Figur „{ModelName}“ vorhanden, Animator wird geprüft.");
            }

            PlaceOnGround(player, model);

            Animator animator = SetupUtility.GetOrAddComponent<Animator>(model.gameObject);
            animator.applyRootMotion = false;
            if (animator.avatar == null)
            {
                animator.avatar = AssetDatabase.LoadAllAssetsAtPath(CharacterPath).OfType<Avatar>().FirstOrDefault();
            }
            if (animator.avatar == null)
            {
                Debug.LogError($"{SetupUtility.LogPrefix} Kein Avatar in {CharacterPath} gefunden. " +
                               "Bitte im Inspector der Figur unter Rig auf Humanoid stellen und Apply klicken.", model);
            }

            if (animatorController != null)
            {
                animator.runtimeAnimatorController = animatorController;
            }
            else
            {
                Debug.LogError($"{SetupUtility.LogPrefix} Ohne Animator Controller bleibt die Figur unbewegt.", model);
            }

            PlayerAnimationSync animationSync = SetupUtility.GetOrAddComponent<PlayerAnimationSync>(player);
            SetupUtility.SetSerializedReference(animationSync, "animator", animator);
        }

        /// <summary>
        /// Setzt die Füße der Figur auf den Boden: Unterkante des Character Controllers minus Skin Width,
        /// denn um die Skin Width schwebt der Controller über dem Boden.
        /// </summary>
        private static void PlaceOnGround(GameObject player, Transform model)
        {
            CharacterController controller = player.GetComponent<CharacterController>();
            float feetHeight = controller != null
                ? controller.center.y - controller.height * 0.5f - controller.skinWidth
                : -1f;
            model.localPosition = new Vector3(0f, feetHeight, 0f);
        }

        /// <summary>Entfernt das Aussehen der Kapsel. Der Character Controller und alle Skripte bleiben.</summary>
        private static void HideCapsule(GameObject player)
        {
            MeshRenderer meshRenderer = player.GetComponent<MeshRenderer>();
            if (meshRenderer != null)
            {
                Object.DestroyImmediate(meshRenderer);
            }

            MeshFilter meshFilter = player.GetComponent<MeshFilter>();
            if (meshFilter != null)
            {
                Object.DestroyImmediate(meshFilter);
            }
        }

        private static Transform CreateModel(GameObject player)
        {
            GameObject characterAsset = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPath);
            if (characterAsset == null)
            {
                Debug.LogError($"{SetupUtility.LogPrefix} Figur {CharacterPath} nicht gefunden. Die Kapsel bleibt unsichtbar ohne Figur.");
                return null;
            }

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(characterAsset);
            model.name = ModelName;
            model.transform.SetParent(player.transform, false);
            model.transform.localRotation = Quaternion.identity;

            Debug.Log($"{SetupUtility.LogPrefix} Figur als „{ModelName}“ unter dem Player angelegt.");
            return model.transform;
        }
    }
}
