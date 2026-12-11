using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ProjectHorizon.EditorTools
{
    /// <summary>
    /// Erzeugt den Animator Controller „EnemyAnimator“ für den Testgegner: Stehen in Kampfhaltung,
    /// zwei Trefferreaktionen und Umfallen. Die Wechsel in Treffer und Umfallen lösen
    /// EnemyHitReaction und EnemyDefeat per Code aus.
    /// Wie beim PlayerAnimator: „Testgelände erzeugen“ legt ihn nur an, wenn er fehlt,
    /// „Animator neu bauen“ baut ihn neu.
    /// </summary>
    public static class EnemyAnimatorSetup
    {
        public const string ControllerPath = AnimationImportSetup.AnimationFolder + "/EnemyAnimator.controller";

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
            AnimationClip hit1 = AnimationImportSetup.LoadClip(AnimationImportSetup.Hit1Path);
            AnimationClip hit2 = AnimationImportSetup.LoadClip(AnimationImportSetup.Hit2Path);
            AnimationClip defeat = AnimationImportSetup.LoadClip(AnimationImportSetup.DefeatPath);
            if (idle == null || hit1 == null || hit2 == null || defeat == null)
            {
                Debug.LogError($"{SetupUtility.LogPrefix} Gegner-Animator nicht gebaut, weil Animationen fehlen (siehe Meldungen oben).");
                return false;
            }

            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;

            // Namen müssen zu EnemyHitReaction und EnemyDefeat passen
            AnimatorState idleState = AnimatorControllerSetup.AddState(stateMachine, "Idle", idle, new Vector3(0f, 0f, 0f));
            AnimatorState hit1State = AnimatorControllerSetup.AddState(stateMachine, "Hit1", hit1, new Vector3(250f, -80f, 0f));
            AnimatorState hit2State = AnimatorControllerSetup.AddState(stateMachine, "Hit2", hit2, new Vector3(250f, 80f, 0f));
            AnimatorControllerSetup.AddState(stateMachine, "Defeat", defeat, new Vector3(500f, 0f, 0f));
            stateMachine.defaultState = idleState;

            // Nach der Trefferreaktion zurück in die Kampfhaltung; Umfallen bleibt liegen (kein Übergang)
            foreach (AnimatorState hitState in new[] { hit1State, hit2State })
            {
                AnimatorStateTransition toIdle = AnimatorControllerSetup.AddTransition(hitState, idleState, HitToIdleDuration);
                toIdle.hasExitTime = true;
                toIdle.exitTime = HitExitTime;
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return true;
        }
    }
}
