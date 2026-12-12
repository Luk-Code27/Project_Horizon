using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ProjectHorizon.EditorTools
{
    /// <summary>
    /// Erzeugt den Animator Controller „EnemyAnimator“ für den Testgegner: Laufen in alle Richtungen (Blend Tree),
    /// zwei Angriffe, Taumeln, zwei Trefferreaktionen und Umfallen. Die Wechsel lösen EnemyAttack, EnemyBrain,
    /// EnemyHitReaction und EnemyDefeat per Code aus.
    /// Wie beim PlayerAnimator: „Testgelände erzeugen“ legt ihn nur an, wenn er fehlt,
    /// „Animator neu bauen“ baut ihn neu.
    /// </summary>
    public static class EnemyAnimatorSetup
    {
        public const string ControllerPath = AnimationImportSetup.AnimationFolder + "/EnemyAnimator.controller";

        private const string MoveXParameter = "MoveX";
        private const string MoveZParameter = "MoveZ";
        private const string AttackSpeedParameter = "AttackSpeed";
        private const string StaggerSpeedParameter = "StaggerSpeed";

        private const float HitToIdleDuration = 0.2f;
        private const float HitExitTime = 0.85f;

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

        /// <summary>Baut den Controller komplett neu (gleiche Datei, Verweise bleiben erhalten).</summary>
        public static void Rebuild()
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            }
            else
            {
                AnimatorControllerSetup.Clear(controller);
            }

            if (Build(controller))
            {
                Debug.Log($"{SetupUtility.LogPrefix} Animator Controller {ControllerPath} neu gebaut.");
            }
        }

        private static bool Build(AnimatorController controller)
        {
            AnimationClip idle = AnimationImportSetup.LoadClip(AnimationImportSetup.CombatIdlePath);
            AnimationClip walk = AnimationImportSetup.LoadClip(AnimationImportSetup.EnemyWalkPath);
            AnimationClip run = AnimationImportSetup.LoadClip(AnimationImportSetup.EnemyRunPath);
            AnimationClip walkBack = AnimationImportSetup.LoadClip(AnimationImportSetup.EnemyWalkBackPath);
            AnimationClip strafeLeft = AnimationImportSetup.LoadClip(AnimationImportSetup.EnemyStrafeLeftPath);
            AnimationClip strafeRight = AnimationImportSetup.LoadClip(AnimationImportSetup.EnemyStrafeRightPath);
            AnimationClip attack1 = AnimationImportSetup.LoadClip(AnimationImportSetup.Attack1Path);
            AnimationClip attack2 = AnimationImportSetup.LoadClip(AnimationImportSetup.Attack2Path);
            AnimationClip hit1 = AnimationImportSetup.LoadClip(AnimationImportSetup.Hit1Path);
            AnimationClip hit2 = AnimationImportSetup.LoadClip(AnimationImportSetup.Hit2Path);
            AnimationClip defeat = AnimationImportSetup.LoadClip(AnimationImportSetup.DefeatPath);
            if (idle == null || walk == null || run == null || walkBack == null || strafeLeft == null || strafeRight == null ||
                attack1 == null || attack2 == null || hit1 == null || hit2 == null || defeat == null)
            {
                Debug.LogError($"{SetupUtility.LogPrefix} Gegner-Animator nicht gebaut, weil Animationen fehlen (siehe Meldungen oben).");
                return false;
            }

            // Parameter: Laufrichtung aus Sicht des Gegners (EnemyLocomotion), Tempo von Angriff und Taumeln (EnemyAttack, EnemyBrain)
            controller.AddParameter(MoveXParameter, AnimatorControllerParameterType.Float);
            controller.AddParameter(MoveZParameter, AnimatorControllerParameterType.Float);
            AddFloatParameter(controller, AttackSpeedParameter, 1f);
            AddFloatParameter(controller, StaggerSpeedParameter, 1f);

            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;

            // Locomotion: Stehen, Gehen, Rennen, Rückwärts und Seitwärts, je nach Geschwindigkeit in m/s.
            // Die Positionen entsprechen dem Tempo der Clips, damit die Füße nicht rutschen.
            AnimatorState locomotion = controller.CreateBlendTreeInController("Locomotion", out BlendTree blendTree, 0);
            blendTree.blendType = BlendTreeType.FreeformDirectional2D;
            blendTree.blendParameter = MoveXParameter;
            blendTree.blendParameterY = MoveZParameter;
            blendTree.useAutomaticThresholds = false;
            blendTree.AddChild(idle, Vector2.zero);
            blendTree.AddChild(walk, new Vector2(0f, 1.6f));
            blendTree.AddChild(run, new Vector2(0f, 4.5f));
            blendTree.AddChild(walkBack, new Vector2(0f, -1.2f));
            blendTree.AddChild(strafeLeft, new Vector2(-1.2f, 0f));
            blendTree.AddChild(strafeRight, new Vector2(1.3f, 0f));
            stateMachine.defaultState = locomotion;

            // Namen müssen zu EnemyHitReaction, EnemyDefeat, EnemyAttack (EnemyAISettings) und EnemyBrain passen
            AnimatorState hit1State = AnimatorControllerSetup.AddState(stateMachine, "Hit1", hit1, new Vector3(300f, -80f, 0f));
            AnimatorState hit2State = AnimatorControllerSetup.AddState(stateMachine, "Hit2", hit2, new Vector3(300f, 80f, 0f));
            AnimatorControllerSetup.AddState(stateMachine, "Defeat", defeat, new Vector3(550f, 0f, 0f));

            // Angriffe: keine Übergänge, EnemyAttack blendet hinein, EnemyBrain zurück zur Locomotion.
            // Das Tempo (verlangsamtes Ausholen, dann normal) kommt über den Parameter AttackSpeed.
            AnimatorState attack1State = AnimatorControllerSetup.AddState(stateMachine, "Attack1", attack1, new Vector3(0f, 200f, 0f));
            AnimatorState attack2State = AnimatorControllerSetup.AddState(stateMachine, "Attack2", attack2, new Vector3(0f, 270f, 0f));
            foreach (AnimatorState attackState in new[] { attack1State, attack2State })
            {
                attackState.speedParameter = AttackSpeedParameter;
                attackState.speedParameterActive = true;
            }

            // Taumeln nach Parade oder schwerem Treffer: Trefferanimation, langsamer abgespielt (StaggerSpeed)
            AnimatorState staggerState = AnimatorControllerSetup.AddState(stateMachine, "Stagger", hit1, new Vector3(300f, 200f, 0f));
            staggerState.speedParameter = StaggerSpeedParameter;
            staggerState.speedParameterActive = true;

            // Nach der Trefferreaktion zurück zur Locomotion; Umfallen bleibt liegen (kein Übergang)
            foreach (AnimatorState hitState in new[] { hit1State, hit2State })
            {
                AnimatorStateTransition toLocomotion = AnimatorControllerSetup.AddTransition(hitState, locomotion, HitToIdleDuration);
                toLocomotion.hasExitTime = true;
                toLocomotion.exitTime = HitExitTime;
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return true;
        }

        private static void AddFloatParameter(AnimatorController controller, string name, float defaultValue)
        {
            controller.AddParameter(name, AnimatorControllerParameterType.Float);

            // Standardwert über eine Kopie der Parameter-Liste setzen, die dann zurückgeschrieben wird
            AnimatorControllerParameter[] parameters = controller.parameters;
            foreach (AnimatorControllerParameter parameter in parameters)
            {
                if (parameter.name == name)
                {
                    parameter.defaultFloat = defaultValue;
                }
            }
            controller.parameters = parameters;
        }
    }
}
