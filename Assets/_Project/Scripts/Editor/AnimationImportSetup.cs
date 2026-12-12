using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ProjectHorizon.EditorTools
{
    /// <summary>
    /// Stellt die Import-Einstellungen der Mixamo-Animationen ein: Clip-Name, Schleife, Zuschnitt und
    /// wie die Bewegung des Körpers behandelt wird. Normal wird eine Datei nur geändert, solange ihre
    /// Clip-Einstellungen noch unberührt sind. „Animator neu bauen“ überschreibt auch die Clips, die dieses
    /// Skript früher selbst angelegt hat (erkennbar am Clip-Namen).
    /// </summary>
    public static class AnimationImportSetup
    {
        public const string AnimationFolder = "Assets/_Project/Art/Animations";

        public const string IdlePath = AnimationFolder + "/Idle.fbx";
        public const string WalkPath = AnimationFolder + "/Walking.fbx";
        public const string RunPath = AnimationFolder + "/Running.fbx";
        public const string JumpStartPath = AnimationFolder + "/Jumping.fbx";
        public const string FallPath = AnimationFolder + "/Falling Idle.fbx";
        public const string LandPath = AnimationFolder + "/Falling To Landing.fbx";

        // Kampf-Animationen aus dem Mixamo-Pack „Pro Sword and Shield“ (Clips heißen in den Dateien oft nur
        // „mixamo.com“, deshalb über den Dateinamen zugeordnet). Nur Clips, die auf der Stelle bleiben.
        public const string CombatFolder = AnimationFolder + "/Combat";
        public const string Attack1Path = CombatFolder + "/sword and shield attack (4).fbx";
        public const string Attack2Path = CombatFolder + "/sword and shield slash.fbx";
        public const string Attack3Path = CombatFolder + "/sword and shield slash (3).fbx";
        public const string HeavyAttackPath = CombatFolder + "/sword and shield slash (4).fbx";
        public const string BlockStartPath = CombatFolder + "/sword and shield block.fbx";
        public const string BlockIdlePath = CombatFolder + "/sword and shield block idle.fbx";
        public const string BlockEndPath = CombatFolder + "/sword and shield block (2).fbx";
        public const string CombatIdlePath = CombatFolder + "/sword and shield idle.fbx";
        public const string Hit1Path = CombatFolder + "/sword and shield impact (2).fbx";
        public const string Hit2Path = CombatFolder + "/sword and shield impact (3).fbx";
        public const string DefeatPath = CombatFolder + "/sword and shield death.fbx";

        // Spieler: Treffer beim Blocken (der Clip beginnt in der Blockhaltung) und Bewusstlos-Werden
        public const string BlockImpactPath = CombatFolder + "/sword and shield impact.fbx";
        public const string UnconsciousPath = CombatFolder + "/sword and shield death (2).fbx";

        // Gegner: Laufen in alle Richtungen. Tempo der Clips laut Hüftbewegung: Gehen 1,6 m/s, Rennen 4,5 m/s,
        // Rückwärts 1,2 m/s, Seitwärts 1,2–1,3 m/s (EnemyAISettings nutzt dieselben Werte, damit nichts rutscht)
        public const string EnemyWalkPath = CombatFolder + "/sword and shield walk.fbx";
        public const string EnemyRunPath = CombatFolder + "/sword and shield run.fbx";
        public const string EnemyWalkBackPath = CombatFolder + "/sword and shield walk (2).fbx";
        // In der FBX bewegt sich „strafe (2)“ zur linken Seite der Figur, „strafe“ zur rechten
        public const string EnemyStrafeLeftPath = CombatFolder + "/sword and shield strafe (2).fbx";
        public const string EnemyStrafeRightPath = CombatFolder + "/sword and shield strafe.fbx";

        /// <summary>Gewünschte Einstellungen für einen Clip.</summary>
        private struct ClipSpec
        {
            public string Path;
            public string Name;
            public bool Loop;
            // Zuschnitt in Frames (30 pro Sekunde), -1 = ganzer Clip
            public int FirstFrame;
            public int LastFrame;
            // true = Höhenbewegung der Hüfte bleibt sichtbar in der Pose, false = sie wird verworfen
            public bool BakeHeightIntoPose;
            // true = waagerechte Bewegung der Hüfte wird aus der Pose herausgenommen und verworfen (die Figur bleibt
            // mittig über dem Character Controller, der Vorwärtssatz kommt aus dem Code)
            public bool DiscardHorizontalMotion;
        }

        private static readonly ClipSpec[] Specs =
        {
            new ClipSpec { Path = IdlePath, Name = "Idle", Loop = true, FirstFrame = -1, LastFrame = -1, BakeHeightIntoPose = true },
            new ClipSpec { Path = WalkPath, Name = "Walk", Loop = true, FirstFrame = -1, LastFrame = -1, BakeHeightIntoPose = true },
            new ClipSpec { Path = RunPath, Name = "Run", Loop = true, FirstFrame = -1, LastFrame = -1, BakeHeightIntoPose = true },
            // Jumping: Frame 0–14 ist die Hocke, bei Frame 15 hat die Hüfte wieder Stehhöhe und bewegt sich
            // nach oben, Frame 23 ist der höchste Punkt. Start bei 15 vermeidet das Absacken aus dem Stand.
            // Die Höhe kommt aus dem Code, deshalb wird die Hüftbewegung hier nicht in die Pose übernommen.
            new ClipSpec { Path = JumpStartPath, Name = "JumpStart", Loop = false, FirstFrame = 15, LastFrame = 23, BakeHeightIntoPose = false },
            new ClipSpec { Path = FallPath, Name = "Fall", Loop = true, FirstFrame = -1, LastFrame = -1, BakeHeightIntoPose = true },
            // Falling To Landing: Frame 0–7 ist noch Fallen, bei Frame 8 berühren die Füße den Boden
            new ClipSpec { Path = LandPath, Name = "Land", Loop = false, FirstFrame = 8, LastFrame = -1, BakeHeightIntoPose = true },

            // Kampf: alles in die Pose übernommen, die Figur bleibt an ihrem Platz
            new ClipSpec { Path = Attack1Path, Name = "Attack1", Loop = false, FirstFrame = -1, LastFrame = -1, BakeHeightIntoPose = true },
            new ClipSpec { Path = Attack2Path, Name = "Attack2", Loop = false, FirstFrame = -1, LastFrame = -1, BakeHeightIntoPose = true },
            new ClipSpec { Path = Attack3Path, Name = "Attack3", Loop = false, FirstFrame = -1, LastFrame = -1, BakeHeightIntoPose = true },
            // Schwerer Angriff: Sprungschlag mit gut 1 m Vorwärtsbewegung. Die Bewegung nach vorn kommt aus
            // PlayerAttackLunge über den Character Controller, deshalb wird sie hier nicht in die Pose übernommen.
            new ClipSpec { Path = HeavyAttackPath, Name = "HeavyAttack", Loop = false, FirstFrame = -1, LastFrame = -1, BakeHeightIntoPose = true, DiscardHorizontalMotion = true },
            new ClipSpec { Path = BlockStartPath, Name = "BlockStart", Loop = false, FirstFrame = -1, LastFrame = -1, BakeHeightIntoPose = true },
            new ClipSpec { Path = BlockIdlePath, Name = "BlockIdle", Loop = true, FirstFrame = -1, LastFrame = -1, BakeHeightIntoPose = true },
            new ClipSpec { Path = BlockEndPath, Name = "BlockEnd", Loop = false, FirstFrame = -1, LastFrame = -1, BakeHeightIntoPose = true },
            new ClipSpec { Path = CombatIdlePath, Name = "CombatIdle", Loop = true, FirstFrame = -1, LastFrame = -1, BakeHeightIntoPose = true },
            new ClipSpec { Path = Hit1Path, Name = "Hit1", Loop = false, FirstFrame = -1, LastFrame = -1, BakeHeightIntoPose = true },
            new ClipSpec { Path = Hit2Path, Name = "Hit2", Loop = false, FirstFrame = -1, LastFrame = -1, BakeHeightIntoPose = true },
            // Umfallen nach hinten: die Bewegung des Körpers bleibt sichtbar, ohne Wunden oder Blut
            new ClipSpec { Path = DefeatPath, Name = "Defeat", Loop = false, FirstFrame = -1, LastFrame = -1, BakeHeightIntoPose = true },

            // Spieler: Schild fängt einen Schlag ab (nur Oberkörper) und Zusammensacken bei 0 Lebenspunkten.
            // Beim Zusammensacken bleibt der Körper über dem Character Controller, die Bewegung nach vorn wird verworfen.
            new ClipSpec { Path = BlockImpactPath, Name = "BlockImpact", Loop = false, FirstFrame = -1, LastFrame = -1, BakeHeightIntoPose = true },
            new ClipSpec { Path = UnconsciousPath, Name = "Unconscious", Loop = false, FirstFrame = -1, LastFrame = -1, BakeHeightIntoPose = true, DiscardHorizontalMotion = true },

            // Gegner: Laufen über den Character Controller, die Vorwärts- und Seitwärtsbewegung der Clips wird verworfen
            new ClipSpec { Path = EnemyWalkPath, Name = "EnemyWalk", Loop = true, FirstFrame = -1, LastFrame = -1, BakeHeightIntoPose = true, DiscardHorizontalMotion = true },
            new ClipSpec { Path = EnemyRunPath, Name = "EnemyRun", Loop = true, FirstFrame = -1, LastFrame = -1, BakeHeightIntoPose = true, DiscardHorizontalMotion = true },
            new ClipSpec { Path = EnemyWalkBackPath, Name = "EnemyWalkBack", Loop = true, FirstFrame = -1, LastFrame = -1, BakeHeightIntoPose = true, DiscardHorizontalMotion = true },
            new ClipSpec { Path = EnemyStrafeLeftPath, Name = "EnemyStrafeLeft", Loop = true, FirstFrame = -1, LastFrame = -1, BakeHeightIntoPose = true, DiscardHorizontalMotion = true },
            new ClipSpec { Path = EnemyStrafeRightPath, Name = "EnemyStrafeRight", Loop = true, FirstFrame = -1, LastFrame = -1, BakeHeightIntoPose = true, DiscardHorizontalMotion = true },
        };

        /// <param name="overwriteGenerated">true = auch Clips neu einstellen, die dieses Skript schon angelegt hat.</param>
        public static void SetUp(bool overwriteGenerated)
        {
            foreach (ClipSpec spec in Specs)
            {
                ApplySpec(spec, overwriteGenerated);
            }
        }

        /// <summary>Lädt den (ersten) Animationsclip aus einer FBX-Datei.</summary>
        public static AnimationClip LoadClip(string path)
        {
            AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__preview__"));

            if (clip == null)
            {
                Debug.LogError($"{SetupUtility.LogPrefix} Keine Animation in {path} gefunden.");
            }

            return clip;
        }

        private static void ApplySpec(ClipSpec spec, bool overwriteGenerated)
        {
            ModelImporter importer = AssetImporter.GetAtPath(spec.Path) as ModelImporter;
            if (importer == null)
            {
                Debug.LogError($"{SetupUtility.LogPrefix} {spec.Path} nicht gefunden. Liegt die Datei unter diesem Namen in {AnimationFolder}?");
                return;
            }

            if (importer.animationType != ModelImporterAnimationType.Human)
            {
                Debug.LogWarning($"{SetupUtility.LogPrefix} {spec.Path} steht nicht auf Rig > Humanoid. " +
                                 "Bitte im Inspector unter Rig auf Humanoid stellen und den Avatar der Figur wählen.");
            }

            ModelImporterClipAnimation[] current = importer.clipAnimations;
            bool isGenerated = current.Length == 1 && current[0].name == spec.Name;
            if (current.Length > 0 && !(overwriteGenerated && isGenerated))
            {
                Debug.Log($"{SetupUtility.LogPrefix} {spec.Path}: Clip-Einstellungen schon angepasst, bleiben unverändert.");
                return;
            }

            ModelImporterClipAnimation[] defaults = importer.defaultClipAnimations;
            if (defaults.Length == 0)
            {
                Debug.LogError($"{SetupUtility.LogPrefix} {spec.Path} enthält keine Animation.");
                return;
            }

            ModelImporterClipAnimation clip = defaults[0];
            clip.name = spec.Name;
            clip.loopTime = spec.Loop;
            if (spec.FirstFrame >= 0)
            {
                clip.firstFrame = spec.FirstFrame;
            }
            if (spec.LastFrame >= 0)
            {
                clip.lastFrame = spec.LastFrame;
            }

            // Drehung und waagerechte Bewegung immer in die Pose übernehmen: die Figur bleibt an ihrem Platz,
            // die eigentliche Bewegung kommt aus den Spieler-Skripten (kein Root Motion)
            clip.lockRootRotation = true;
            clip.keepOriginalOrientation = true;
            clip.lockRootPositionXZ = !spec.DiscardHorizontalMotion;
            clip.keepOriginalPositionXZ = true;
            clip.lockRootHeightY = spec.BakeHeightIntoPose;
            clip.keepOriginalPositionY = spec.BakeHeightIntoPose;

            importer.clipAnimations = new[] { clip };
            importer.SaveAndReimport();
            Debug.Log($"{SetupUtility.LogPrefix} {spec.Path}: Clip „{spec.Name}“ eingerichtet.");
        }
    }
}
