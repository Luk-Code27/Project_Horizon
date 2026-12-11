using ProjectHorizon.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ProjectHorizon.EditorTools
{
    /// <summary>
    /// Erzeugt den Animator Controller „PlayerAnimator“: Stehen, Gehen und Rennen in einem Blend Tree,
    /// dazu Absprung, Fallen und Landen. Ein vorhandener Controller wird nicht verändert.
    /// </summary>
    public static class AnimatorControllerSetup
    {
        public const string ControllerPath = AnimationImportSetup.AnimationFolder + "/PlayerAnimator.controller";
        private const string SettingsPath = "Assets/_Project/ScriptableObjects/PlayerMovementSettings.asset";

        // Parameter-Namen, müssen zu PlayerAnimationSync passen
        private const string SpeedParameter = "Speed";
        private const string IsGroundedParameter = "IsGrounded";
        private const string VerticalVelocityParameter = "VerticalVelocity";

        // Ab dieser Fallgeschwindigkeit (m/s) gilt die Figur als fallend, damit kleine Stufen nicht reichen
        private const float FallThreshold = -4f;

        public static AnimatorController GetOrCreate()
        {
            AnimatorController existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (existing != null)
            {
                Debug.Log($"{SetupUtility.LogPrefix} {ControllerPath} vorhanden, bleibt unverändert.");
                return existing;
            }

            AnimationClip idle = AnimationImportSetup.LoadClip(AnimationImportSetup.IdlePath);
            AnimationClip walk = AnimationImportSetup.LoadClip(AnimationImportSetup.WalkPath);
            AnimationClip run = AnimationImportSetup.LoadClip(AnimationImportSetup.RunPath);
            AnimationClip jumpStart = AnimationImportSetup.LoadClip(AnimationImportSetup.JumpStartPath);
            AnimationClip fall = AnimationImportSetup.LoadClip(AnimationImportSetup.FallPath);
            AnimationClip land = AnimationImportSetup.LoadClip(AnimationImportSetup.LandPath);
            if (idle == null || walk == null || run == null || jumpStart == null || fall == null || land == null)
            {
                Debug.LogError($"{SetupUtility.LogPrefix} Animator Controller nicht erzeugt, weil Animationen fehlen (siehe Meldungen oben).");
                return null;
            }

            // Schwellen des Blend Trees passend zu den Geschwindigkeiten aus den Bewegungswerten
            PlayerMovementSettings settings = AssetDatabase.LoadAssetAtPath<PlayerMovementSettings>(SettingsPath);
            float walkSpeed = settings != null ? settings.WalkSpeed : 4f;
            float sprintSpeed = settings != null ? settings.SprintSpeed : 7.5f;

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter(SpeedParameter, AnimatorControllerParameterType.Float);
            controller.AddParameter(IsGroundedParameter, AnimatorControllerParameterType.Bool);
            controller.AddParameter(VerticalVelocityParameter, AnimatorControllerParameterType.Float);

            // Stehen ist der Startzustand, IsGrounded deshalb anfangs true
            AnimatorControllerParameter[] parameters = controller.parameters;
            foreach (AnimatorControllerParameter parameter in parameters)
            {
                if (parameter.name == IsGroundedParameter)
                {
                    parameter.defaultBool = true;
                }
            }
            controller.parameters = parameters;

            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;

            // Locomotion: weiches Überblenden zwischen Idle, Walk und Run je nach Geschwindigkeit
            AnimatorState locomotion = controller.CreateBlendTreeInController("Locomotion", out BlendTree blendTree, 0);
            blendTree.blendType = BlendTreeType.Simple1D;
            blendTree.blendParameter = SpeedParameter;
            blendTree.useAutomaticThresholds = false;
            blendTree.AddChild(idle, 0f);
            blendTree.AddChild(walk, walkSpeed);
            blendTree.AddChild(run, sprintSpeed);
            stateMachine.defaultState = locomotion;

            AnimatorState jumpStartState = AddState(stateMachine, "JumpStart", jumpStart, new Vector3(300f, -80f, 0f));
            AnimatorState fallState = AddState(stateMachine, "Fall", fall, new Vector3(550f, 0f, 0f));
            AnimatorState landState = AddState(stateMachine, "Land", land, new Vector3(300f, 80f, 0f));

            // Absprung: in der Luft und auf dem Weg nach oben (auch aus dem Fallen, z. B. Sprung kurz nach einer Kante)
            AnimatorStateTransition toJump = AddTransition(locomotion, jumpStartState, 0.1f);
            toJump.AddCondition(AnimatorConditionMode.IfNot, 0f, IsGroundedParameter);
            toJump.AddCondition(AnimatorConditionMode.Greater, 0.1f, VerticalVelocityParameter);

            AnimatorStateTransition fallToJump = AddTransition(fallState, jumpStartState, 0.1f);
            fallToJump.AddCondition(AnimatorConditionMode.Greater, 0.1f, VerticalVelocityParameter);

            AnimatorStateTransition landToJump = AddTransition(landState, jumpStartState, 0.1f);
            landToJump.AddCondition(AnimatorConditionMode.IfNot, 0f, IsGroundedParameter);
            landToJump.AddCondition(AnimatorConditionMode.Greater, 0.1f, VerticalVelocityParameter);

            // Fallen: von einer Kante gelaufen
            AnimatorStateTransition toFall = AddTransition(locomotion, fallState, 0.2f);
            toFall.AddCondition(AnimatorConditionMode.IfNot, 0f, IsGroundedParameter);
            toFall.AddCondition(AnimatorConditionMode.Less, FallThreshold, VerticalVelocityParameter);

            // Nach dem Absprung ins Fallen übergehen
            AnimatorStateTransition jumpToFall = AddTransition(jumpStartState, fallState, 0.15f);
            jumpToFall.hasExitTime = true;
            jumpToFall.exitTime = 0.9f;

            // Landen, sobald wieder Boden unter den Füßen ist (auch direkt aus dem Absprung, z. B. auf einer Kiste)
            AddTransition(fallState, landState, 0.05f).AddCondition(AnimatorConditionMode.If, 0f, IsGroundedParameter);
            AddTransition(jumpStartState, landState, 0.1f).AddCondition(AnimatorConditionMode.If, 0f, IsGroundedParameter);

            // Zurück zur Locomotion: nach der Landung, oder sofort, wenn der Spieler weiterläuft
            AnimatorStateTransition landToLocomotion = AddTransition(landState, locomotion, 0.25f);
            landToLocomotion.hasExitTime = true;
            landToLocomotion.exitTime = 0.7f;

            AnimatorStateTransition landToMove = AddTransition(landState, locomotion, 0.2f);
            landToMove.AddCondition(AnimatorConditionMode.Greater, 2f, SpeedParameter);

            AssetDatabase.SaveAssets();
            Debug.Log($"{SetupUtility.LogPrefix} Animator Controller {ControllerPath} erzeugt.");
            return controller;
        }

        private static AnimatorState AddState(AnimatorStateMachine stateMachine, string name, Motion motion, Vector3 position)
        {
            AnimatorState state = stateMachine.AddState(name, position);
            state.motion = motion;
            return state;
        }

        /// <summary>Übergang ohne Wartezeit mit fester Überblenddauer in Sekunden.</summary>
        private static AnimatorStateTransition AddTransition(AnimatorState from, AnimatorState to, float duration)
        {
            AnimatorStateTransition transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.hasFixedDuration = true;
            transition.duration = duration;
            return transition;
        }
    }
}
