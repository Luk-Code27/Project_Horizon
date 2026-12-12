using System.Linq;
using ProjectHorizon.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ProjectHorizon.EditorTools
{
    /// <summary>
    /// Erzeugt den Animator Controller „PlayerAnimator“: Stehen, Gehen und Rennen in einem Blend Tree,
    /// dazu Absprung, Fallen und Landen sowie die Kampf-Zustände (siehe PlayerCombatAnimatorSetup).
    /// „Testgelände erzeugen“ legt ihn nur an, wenn er fehlt. „Animator neu bauen“ baut ihn komplett neu
    /// (gleiche Datei, Verweise bleiben erhalten), dazu den Gegner-Animator, und stellt auch die
    /// Animations-Importe neu ein.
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

        // Überblendzeiten in Sekunden
        private const float ToJumpDuration = 0.15f;
        private const float JumpToFallDuration = 0.25f;
        private const float ToFallDuration = 0.2f;
        private const float ToLandDuration = 0.1f;
        private const float LandToLocomotionDuration = 0.25f;

        // Im Stand läuft die Landung bis zu diesem Anteil durch (0–1), beim Weiterlaufen wird sofort gewechselt
        private const float LandExitTime = 0.5f;
        private const float LandInterruptSpeed = 0.5f;

        [MenuItem("Project Horizon/Animator neu bauen")]
        private static void RebuildFromMenu()
        {
            AnimationImportSetup.SetUp(true);

            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            }
            else
            {
                Clear(controller);
            }

            if (Build(controller))
            {
                Debug.Log($"{SetupUtility.LogPrefix} Animator Controller {ControllerPath} neu gebaut.");
            }

            EnemyAnimatorSetup.Rebuild();
        }

        /// <summary>Gibt den vorhandenen Controller zurück oder legt ihn neu an.</summary>
        public static AnimatorController GetOrCreate()
        {
            AnimatorController existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (existing != null)
            {
                Debug.Log($"{SetupUtility.LogPrefix} {ControllerPath} vorhanden, bleibt unverändert " +
                          "(zum Neubauen: Project Horizon > Animator neu bauen).");
                return existing;
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            if (!Build(controller))
            {
                return null;
            }

            Debug.Log($"{SetupUtility.LogPrefix} Animator Controller {ControllerPath} erzeugt.");
            return controller;
        }

        /// <summary>Entfernt alle Zustände, Übergänge, Blend Trees und Parameter aus dem Controller.</summary>
        public static void Clear(AnimatorController controller)
        {
            // Zusätzliche Ebenen (z. B. Oberkörper fürs Blocken) entfernen, sie werden neu angelegt
            for (int i = controller.layers.Length - 1; i > 0; i--)
            {
                controller.RemoveLayer(i);
            }

            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
            foreach (ChildAnimatorState child in stateMachine.states)
            {
                stateMachine.RemoveState(child.state);
            }
            foreach (AnimatorStateTransition transition in stateMachine.anyStateTransitions)
            {
                stateMachine.RemoveAnyStateTransition(transition);
            }

            // Blend Trees sind Unter-Assets der Controller-Datei und bleiben sonst als Leichen liegen
            string path = AssetDatabase.GetAssetPath(controller);
            foreach (BlendTree blendTree in AssetDatabase.LoadAllAssetsAtPath(path).OfType<BlendTree>())
            {
                AssetDatabase.RemoveObjectFromAsset(blendTree);
                Object.DestroyImmediate(blendTree, true);
            }

            while (controller.parameters.Length > 0)
            {
                controller.RemoveParameter(0);
            }
        }

        /// <summary>Baut Parameter, Zustände und Übergänge in einen leeren Controller.</summary>
        private static bool Build(AnimatorController controller)
        {
            AnimationClip idle = AnimationImportSetup.LoadClip(AnimationImportSetup.IdlePath);
            AnimationClip walk = AnimationImportSetup.LoadClip(AnimationImportSetup.WalkPath);
            AnimationClip run = AnimationImportSetup.LoadClip(AnimationImportSetup.RunPath);
            AnimationClip jumpStart = AnimationImportSetup.LoadClip(AnimationImportSetup.JumpStartPath);
            AnimationClip fall = AnimationImportSetup.LoadClip(AnimationImportSetup.FallPath);
            AnimationClip land = AnimationImportSetup.LoadClip(AnimationImportSetup.LandPath);
            if (idle == null || walk == null || run == null || jumpStart == null || fall == null || land == null)
            {
                Debug.LogError($"{SetupUtility.LogPrefix} Animator Controller nicht gebaut, weil Animationen fehlen (siehe Meldungen oben).");
                return false;
            }

            // Schwellen des Blend Trees passend zu den Geschwindigkeiten aus den Bewegungswerten
            PlayerMovementSettings settings = AssetDatabase.LoadAssetAtPath<PlayerMovementSettings>(SettingsPath);
            float walkSpeed = settings != null ? settings.WalkSpeed : 4f;
            float sprintSpeed = settings != null ? settings.SprintSpeed : 7.5f;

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
            AnimatorState locomotion = controller.CreateBlendTreeInController("Locomotion", out BlendTree locomotionTree, 0);
            // Im selben Zustand die Lock-on-Bewegung (Strafe), umgeschaltet über LockOnBlend (eigene Datei)
            BlendTree blendTree = PlayerLockOnAnimatorSetup.SplitLocomotion(controller, locomotionTree);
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

            // Absprung: in der Luft und auf dem Weg nach oben (aus jedem Zustand außer dem Absprung selbst)
            foreach (AnimatorState from in new[] { locomotion, fallState, landState })
            {
                AnimatorStateTransition toJump = AddTransition(from, jumpStartState, ToJumpDuration);
                toJump.AddCondition(AnimatorConditionMode.IfNot, 0f, IsGroundedParameter);
                toJump.AddCondition(AnimatorConditionMode.Greater, 0.1f, VerticalVelocityParameter);
            }

            // Vom Absprung ins Fallen, sobald der höchste Punkt erreicht ist (kein Warten auf das Clip-Ende)
            AddTransition(jumpStartState, fallState, JumpToFallDuration)
                .AddCondition(AnimatorConditionMode.Less, 0f, VerticalVelocityParameter);

            // Fallen: von einer Kante gelaufen
            AnimatorStateTransition toFall = AddTransition(locomotion, fallState, ToFallDuration);
            toFall.AddCondition(AnimatorConditionMode.IfNot, 0f, IsGroundedParameter);
            toFall.AddCondition(AnimatorConditionMode.Less, FallThreshold, VerticalVelocityParameter);

            // Landen, sobald wieder Boden unter den Füßen ist (auch direkt aus dem Absprung, z. B. auf einer Kiste)
            AddTransition(fallState, landState, ToLandDuration).AddCondition(AnimatorConditionMode.If, 0f, IsGroundedParameter);
            AddTransition(jumpStartState, landState, ToLandDuration).AddCondition(AnimatorConditionMode.If, 0f, IsGroundedParameter);

            // Zurück zur Locomotion: sofort beim Weiterlaufen, im Stand nach der halben Landung
            AddTransition(landState, locomotion, LandToLocomotionDuration)
                .AddCondition(AnimatorConditionMode.Greater, LandInterruptSpeed, SpeedParameter);

            AnimatorStateTransition landFinished = AddTransition(landState, locomotion, LandToLocomotionDuration);
            landFinished.hasExitTime = true;
            landFinished.exitTime = LandExitTime;

            // Angriffe und Blocken (eigene Datei, damit dieses Skript übersichtlich bleibt)
            if (!PlayerCombatAnimatorSetup.AddCombat(controller, stateMachine))
            {
                return false;
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return true;
        }

        public static AnimatorState AddState(AnimatorStateMachine stateMachine, string name, Motion motion, Vector3 position)
        {
            AnimatorState state = stateMachine.AddState(name, position);
            state.motion = motion;
            return state;
        }

        /// <summary>Übergang ohne Wartezeit mit fester Überblenddauer in Sekunden.</summary>
        public static AnimatorStateTransition AddTransition(AnimatorState from, AnimatorState to, float duration)
        {
            AnimatorStateTransition transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.hasFixedDuration = true;
            transition.duration = duration;
            return transition;
        }
    }
}
