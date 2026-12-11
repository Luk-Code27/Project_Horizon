using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ProjectHorizon.EditorTools
{
    /// <summary>
    /// Ergänzt den PlayerAnimator um den Kampf: drei leichte und ein schwerer Angriff in der Grund-Ebene (die Kombo steuert
    /// PlayerMeleeAttack per Code) und eine Oberkörper-Ebene fürs Blocken, damit die Beine weiterlaufen.
    /// Wird von AnimatorControllerSetup beim Bauen des Controllers aufgerufen.
    /// </summary>
    public static class PlayerCombatAnimatorSetup
    {
        public const string UpperBodyMaskPath = AnimationImportSetup.AnimationFolder + "/UpperBodyMask.mask";

        // Namen müssen zu PlayerMeleeAttack und PlayerBlock passen
        private const string AttackSpeedParameter = "AttackSpeed";
        private const string IsBlockingParameter = "IsBlocking";
        private const string UpperBodyLayerName = "UpperBody";

        // Überblendzeiten in Sekunden
        private const float BlockInDuration = 0.1f;
        private const float BlockOutDuration = 0.15f;

        public static bool AddCombat(AnimatorController controller, AnimatorStateMachine baseStateMachine)
        {
            AnimationClip attack1 = AnimationImportSetup.LoadClip(AnimationImportSetup.Attack1Path);
            AnimationClip attack2 = AnimationImportSetup.LoadClip(AnimationImportSetup.Attack2Path);
            AnimationClip attack3 = AnimationImportSetup.LoadClip(AnimationImportSetup.Attack3Path);
            AnimationClip heavyAttack = AnimationImportSetup.LoadClip(AnimationImportSetup.HeavyAttackPath);
            AnimationClip blockStart = AnimationImportSetup.LoadClip(AnimationImportSetup.BlockStartPath);
            AnimationClip blockIdle = AnimationImportSetup.LoadClip(AnimationImportSetup.BlockIdlePath);
            AnimationClip blockEnd = AnimationImportSetup.LoadClip(AnimationImportSetup.BlockEndPath);
            if (attack1 == null || attack2 == null || attack3 == null || heavyAttack == null ||
                blockStart == null || blockIdle == null || blockEnd == null)
            {
                Debug.LogError($"{SetupUtility.LogPrefix} Kampf-Animationen fehlen (siehe Meldungen oben), Animator nicht vollständig gebaut.");
                return false;
            }

            // Angriffstempo als Parameter, Standard 1 = normales Tempo
            controller.AddParameter(new AnimatorControllerParameter
            {
                name = AttackSpeedParameter,
                type = AnimatorControllerParameterType.Float,
                defaultFloat = 1f,
            });
            controller.AddParameter(IsBlockingParameter, AnimatorControllerParameterType.Bool);

            // Angriffe: keine Übergänge, PlayerMeleeAttack blendet per Code hinein und zurück zur Locomotion.
            // Das Tempo setzt PlayerMeleeAttack beim Start jedes Angriffs über den Parameter AttackSpeed.
            AnimationClip[] attacks = { attack1, attack2, attack3, heavyAttack };
            string[] stateNames = { "Attack1", "Attack2", "Attack3", "HeavyAttack" };
            for (int i = 0; i < attacks.Length; i++)
            {
                AnimatorState state = AnimatorControllerSetup.AddState(baseStateMachine, stateNames[i], attacks[i],
                    new Vector3(0f, 200f + i * 70f, 0f));
                state.speedParameter = AttackSpeedParameter;
                state.speedParameterActive = true;
            }

            AddUpperBodyLayer(controller, blockStart, blockIdle, blockEnd);
            return true;
        }

        /// <summary>Ebene nur für den Oberkörper: Schild hoch, halten, runter.</summary>
        private static void AddUpperBodyLayer(AnimatorController controller, AnimationClip blockStart,
            AnimationClip blockIdle, AnimationClip blockEnd)
        {
            controller.AddLayer(UpperBodyLayerName);
            AnimatorControllerLayer[] layers = controller.layers;
            int index = layers.Length - 1;
            layers[index].avatarMask = GetOrCreateUpperBodyMask();
            layers[index].defaultWeight = 1f;
            layers[index].blendingMode = AnimatorLayerBlendingMode.Override;
            controller.layers = layers;

            AnimatorStateMachine stateMachine = controller.layers[index].stateMachine;

            // Leerer Zustand: die Ebene ändert nichts, der ganze Körper folgt der Grund-Ebene
            AnimatorState empty = stateMachine.AddState("Empty", new Vector3(0f, 0f, 0f));
            stateMachine.defaultState = empty;

            AnimatorState start = AnimatorControllerSetup.AddState(stateMachine, "BlockStart", blockStart, new Vector3(250f, -80f, 0f));
            AnimatorState hold = AnimatorControllerSetup.AddState(stateMachine, "BlockIdle", blockIdle, new Vector3(500f, 0f, 0f));
            AnimatorState end = AnimatorControllerSetup.AddState(stateMachine, "BlockEnd", blockEnd, new Vector3(250f, 80f, 0f));

            AnimatorControllerSetup.AddTransition(empty, start, BlockInDuration)
                .AddCondition(AnimatorConditionMode.If, 0f, IsBlockingParameter);

            // Schild oben: in die Halte-Schleife, sobald die Animation durch ist
            AnimatorStateTransition startToHold = AnimatorControllerSetup.AddTransition(start, hold, BlockInDuration);
            startToHold.hasExitTime = true;
            startToHold.exitTime = 0.9f;

            // Taste losgelassen: Schild runter, auch mitten im Hochnehmen
            AnimatorControllerSetup.AddTransition(start, end, BlockOutDuration)
                .AddCondition(AnimatorConditionMode.IfNot, 0f, IsBlockingParameter);
            AnimatorControllerSetup.AddTransition(hold, end, BlockOutDuration)
                .AddCondition(AnimatorConditionMode.IfNot, 0f, IsBlockingParameter);

            // Schnell wieder gedrückt: direkt wieder hoch
            AnimatorControllerSetup.AddTransition(end, start, BlockInDuration)
                .AddCondition(AnimatorConditionMode.If, 0f, IsBlockingParameter);

            AnimatorStateTransition endToEmpty = AnimatorControllerSetup.AddTransition(end, empty, BlockOutDuration);
            endToEmpty.hasExitTime = true;
            endToEmpty.exitTime = 0.8f;
        }

        /// <summary>Avatar Mask mit Oberkörper, Kopf und Armen. Beine und Wurzel bleiben bei der Grund-Ebene.</summary>
        private static AvatarMask GetOrCreateUpperBodyMask()
        {
            AvatarMask mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(UpperBodyMaskPath);
            if (mask == null)
            {
                mask = new AvatarMask();
                AssetDatabase.CreateAsset(mask, UpperBodyMaskPath);
            }

            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
            {
                AvatarMaskBodyPart part = (AvatarMaskBodyPart)i;
                bool upperBody = part == AvatarMaskBodyPart.Body || part == AvatarMaskBodyPart.Head ||
                                 part == AvatarMaskBodyPart.LeftArm || part == AvatarMaskBodyPart.RightArm ||
                                 part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers ||
                                 part == AvatarMaskBodyPart.LeftHandIK || part == AvatarMaskBodyPart.RightHandIK;
                mask.SetHumanoidBodyPartActive(part, upperBody);
            }

            EditorUtility.SetDirty(mask);
            return mask;
        }
    }
}
