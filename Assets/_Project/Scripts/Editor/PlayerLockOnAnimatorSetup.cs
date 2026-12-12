using UnityEditor.Animations;
using UnityEngine;

namespace ProjectHorizon.EditorTools
{
    /// <summary>
    /// Ergänzt den Locomotion-Zustand des PlayerAnimators um die Lock-on-Bewegung: Der Zustand heißt weiter
    /// „Locomotion“ (darauf blenden Angriff, Treffer und Aufwachen zurück), enthält aber zwei Blend Trees.
    /// LockOnBlend = 0: der bisherige Baum über Speed (Stehen, Gehen, Rennen).
    /// LockOnBlend = 1: ein 2D-Baum über MoveX/MoveZ mit Kampf-Idle, Gehen vor- und rückwärts und Seitwärtsgehen aus
    /// dem Sword-and-Shield-Pack (dieselben Clips wie beim Gegner). PlayerAnimationSync blendet weich um.
    /// Wird nur über „Animator neu bauen“ bzw. beim ersten Anlegen des Controllers ausgeführt.
    /// </summary>
    public static class PlayerLockOnAnimatorSetup
    {
        // Parameter-Namen, müssen zu PlayerAnimationSync passen
        private const string MoveXParameter = "MoveX";
        private const string MoveZParameter = "MoveZ";
        private const string LockOnBlendParameter = "LockOnBlend";

        // Tempo der Clips laut Hüftbewegung (m/s), wie beim Gegner. PlayerLockOnSettings nutzt dieselben Werte.
        private const float WalkForwardSpeed = 1.6f;
        private const float WalkBackwardSpeed = 1.2f;
        private const float StrafeLeftSpeed = 1.2f;
        private const float StrafeRightSpeed = 1.3f;

        /// <summary>
        /// Macht aus dem Blend Tree des Locomotion-Zustands einen Umschalter zwischen normaler und Lock-on-Bewegung.
        /// Gibt den Baum für die normale Bewegung zurück, den AnimatorControllerSetup wie bisher befüllt.
        /// </summary>
        public static BlendTree SplitLocomotion(AnimatorController controller, BlendTree locomotionTree)
        {
            controller.AddParameter(MoveXParameter, AnimatorControllerParameterType.Float);
            controller.AddParameter(MoveZParameter, AnimatorControllerParameterType.Float);
            controller.AddParameter(LockOnBlendParameter, AnimatorControllerParameterType.Float);

            locomotionTree.blendType = BlendTreeType.Simple1D;
            locomotionTree.blendParameter = LockOnBlendParameter;
            locomotionTree.useAutomaticThresholds = false;

            BlendTree normalTree = locomotionTree.CreateBlendTreeChild(0f);
            normalTree.name = "Normal";

            AnimationClip idle = AnimationImportSetup.LoadClip(AnimationImportSetup.CombatIdlePath);
            AnimationClip walk = AnimationImportSetup.LoadClip(AnimationImportSetup.EnemyWalkPath);
            AnimationClip walkBack = AnimationImportSetup.LoadClip(AnimationImportSetup.EnemyWalkBackPath);
            AnimationClip strafeLeft = AnimationImportSetup.LoadClip(AnimationImportSetup.EnemyStrafeLeftPath);
            AnimationClip strafeRight = AnimationImportSetup.LoadClip(AnimationImportSetup.EnemyStrafeRightPath);
            if (idle == null || walk == null || walkBack == null || strafeLeft == null || strafeRight == null)
            {
                Debug.LogWarning($"{SetupUtility.LogPrefix} Clips für die Lock-on-Bewegung fehlen (siehe Meldungen oben), " +
                                 "im Lock-on laufen die normalen Animationen.");
                return normalTree;
            }

            BlendTree strafeTree = locomotionTree.CreateBlendTreeChild(1f);
            strafeTree.name = "LockOn";
            strafeTree.blendType = BlendTreeType.FreeformDirectional2D;
            strafeTree.blendParameter = MoveXParameter;
            strafeTree.blendParameterY = MoveZParameter;
            strafeTree.useAutomaticThresholds = false;
            strafeTree.AddChild(idle, Vector2.zero);
            strafeTree.AddChild(walk, new Vector2(0f, WalkForwardSpeed));
            strafeTree.AddChild(walkBack, new Vector2(0f, -WalkBackwardSpeed));
            strafeTree.AddChild(strafeLeft, new Vector2(-StrafeLeftSpeed, 0f));
            strafeTree.AddChild(strafeRight, new Vector2(StrafeRightSpeed, 0f));

            return normalTree;
        }
    }
}
