using UnityEngine;

namespace ProjectHorizon.EditorTools
{
    /// <summary>
    /// Baut ein Platzhalter-Schwert und einen Platzhalter-Schild aus Unity-Grundformen und hängt sie an die
    /// Hände der Figur (Schwert rechts, Schild links). Ohne Collider, damit sie nicht mit dem Character
    /// Controller oder dem Gegner zusammenstoßen; getroffen wird über PlayerMeleeAttack.
    /// Die Ausrichtung wird aus den Knochen der Figur berechnet (Figur steht im Editor in T-Pose,
    /// Handflächen nach unten). Sitzt etwas schief, kann man „Sword“ bzw. „Shield“ im Editor drehen.
    /// Ein vorhandener Schild wird bei jedem Aufruf auf die Werte unten gesetzt, das Schwert bleibt unverändert.
    /// </summary>
    public static class WeaponSetup
    {
        public const string SwordName = "Sword";
        public const string ShieldName = "Shield";

        // Lage des Schilds: Mitte so weit vom Handgelenk Richtung Ellbogen und so weit außen über dem Unterarm (m)
        private const float ShieldOffsetAlongForearm = 0.12f;
        private const float ShieldOffsetOutward = 0.1f;

        public static void SetUp(GameObject player)
        {
            Animator animator = player.GetComponentInChildren<Animator>();
            if (animator == null || !animator.isHuman)
            {
                Debug.LogError($"{SetupUtility.LogPrefix} Ohne humanoide Figur mit Avatar können keine Waffen angebracht werden.", player);
                return;
            }

            Transform rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            Transform leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            if (rightHand == null || leftHand == null)
            {
                Debug.LogError($"{SetupUtility.LogPrefix} Handknochen der Figur nicht gefunden, Waffen nicht angebracht.", player);
                return;
            }

            if (rightHand.Find(SwordName) == null)
            {
                CreateSword(animator, rightHand, player.transform);
                Debug.Log($"{SetupUtility.LogPrefix} Platzhalter-Schwert an der rechten Hand angebracht.");
            }
            else
            {
                Debug.Log($"{SetupUtility.LogPrefix} Schwert vorhanden, bleibt unverändert.");
            }

            Transform shield = leftHand.Find(ShieldName);
            if (shield == null)
            {
                CreateShield(animator, leftHand, player.transform);
                Debug.Log($"{SetupUtility.LogPrefix} Platzhalter-Schild an der linken Hand angebracht.");
            }
            else
            {
                GetShieldPose(animator, leftHand, player.transform, out Vector3 position, out Quaternion rotation);
                shield.SetPositionAndRotation(position, rotation);
                Debug.Log($"{SetupUtility.LogPrefix} Schild auf die aktuelle Lage am Unterarm gesetzt.");
            }
        }

        /// <summary>
        /// Richtungen der Hand in der Welt: zu den Fingerknöcheln, quer zur Daumenseite und aus dem Handrücken heraus.
        /// </summary>
        private static void GetHandAxes(Animator animator, bool rightSide, Transform hand, Transform player,
            out Vector3 toKnuckles, out Vector3 toThumbSide, out Vector3 backOfHand)
        {
            Transform middle = animator.GetBoneTransform(rightSide ? HumanBodyBones.RightMiddleProximal : HumanBodyBones.LeftMiddleProximal);
            Transform index = animator.GetBoneTransform(rightSide ? HumanBodyBones.RightIndexProximal : HumanBodyBones.LeftIndexProximal);
            Transform little = animator.GetBoneTransform(rightSide ? HumanBodyBones.RightLittleProximal : HumanBodyBones.LeftLittleProximal);
            Transform lowerArm = animator.GetBoneTransform(rightSide ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);

            // Ohne Fingerknochen: Verlängerung des Unterarms bzw. Blickrichtung der Figur als Ersatz
            toKnuckles = middle != null
                ? (middle.position - hand.position).normalized
                : (hand.position - lowerArm.position).normalized;

            Vector3 across = index != null && little != null ? index.position - little.position : player.forward;
            toThumbSide = Vector3.ProjectOnPlane(across, toKnuckles).normalized;

            // In der T-Pose zeigen die Handrücken nach oben
            backOfHand = Vector3.Cross(toKnuckles, toThumbSide).normalized;
            if (Vector3.Dot(backOfHand, Vector3.up) < 0f)
            {
                backOfHand = -backOfHand;
            }
        }

        /// <summary>Schwert mit Griff, Knauf, Parierstange und Klinge, etwa 1 m lang.</summary>
        private static void CreateSword(Animator animator, Transform hand, Transform player)
        {
            GetHandAxes(animator, true, hand, player, out Vector3 toKnuckles, out Vector3 toThumbSide, out Vector3 backOfHand);

            Material bladeMaterial = SetupUtility.GetOrCreateMaterial("M_SwordBlade", new Color(0.78f, 0.8f, 0.84f), 0.8f, 0.75f);
            Material gripMaterial = SetupUtility.GetOrCreateMaterial("M_SwordGrip", new Color(0.35f, 0.22f, 0.12f), 0f, 0.3f);
            Material metalMaterial = SetupUtility.GetOrCreateMaterial("M_SwordGuard", new Color(0.75f, 0.6f, 0.3f), 0.9f, 0.6f);

            // Zuerst ohne Eltern-Objekt bauen (Maßstab 1 = Meter), danach an die Hand hängen
            Transform sword = new GameObject(SwordName).transform;
            // Griff liegt in der Faust: zwischen Handgelenk und Knöcheln, etwas zur Handfläche hin
            sword.position = hand.position + toKnuckles * 0.05f - backOfHand * 0.02f;
            // Klinge (lokal Y) zeigt aus der Faust zur Daumenseite, die Schneide (lokal Z) nach vorn zu den Knöcheln
            sword.rotation = Quaternion.LookRotation(toKnuckles, toThumbSide);

            SetupUtility.CreateVisualPrimitive(PrimitiveType.Cylinder, "Grip", sword,
                Vector3.zero, new Vector3(0.035f, 0.1f, 0.035f), gripMaterial);
            SetupUtility.CreateVisualPrimitive(PrimitiveType.Sphere, "Pommel", sword,
                new Vector3(0f, -0.11f, 0f), new Vector3(0.05f, 0.05f, 0.05f), metalMaterial);
            SetupUtility.CreateVisualPrimitive(PrimitiveType.Cube, "Guard", sword,
                new Vector3(0f, 0.11f, 0f), new Vector3(0.04f, 0.03f, 0.22f), metalMaterial);
            SetupUtility.CreateVisualPrimitive(PrimitiveType.Cube, "Blade", sword,
                new Vector3(0f, 0.525f, 0f), new Vector3(0.015f, 0.8f, 0.06f), bladeMaterial);

            // worldPositionStays = true: Lage und Größe in der Welt bleiben, auch wenn die Knochen skaliert sind
            sword.SetParent(hand, true);
        }

        /// <summary>
        /// Lage des Schilds in der Welt: genau parallel zum Unterarm (sonst ragt der Rand schräg in den Arm)
        /// und ein Stück außen auf der Seite des Handrückens.
        /// </summary>
        private static void GetShieldPose(Animator animator, Transform hand, Transform player,
            out Vector3 position, out Quaternion rotation)
        {
            GetHandAxes(animator, false, hand, player, out _, out _, out Vector3 backOfHand);
            Transform lowerArm = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            Vector3 forearm = (hand.position - lowerArm.position).normalized;

            // Außenrichtung senkrecht zum Unterarm, damit die Schildfläche parallel zum Arm liegt
            Vector3 outward = Vector3.ProjectOnPlane(backOfHand, forearm).normalized;

            position = hand.position - forearm * ShieldOffsetAlongForearm + outward * ShieldOffsetOutward;
            // Lokal Y = Außenseite des Schilds, lokal Z = entlang des Unterarms
            rotation = Quaternion.LookRotation(forearm, outward);
        }

        /// <summary>Runder Schild am Unterarm, Außenseite zeigt vom Handrücken weg.</summary>
        private static void CreateShield(Animator animator, Transform hand, Transform player)
        {
            GetShieldPose(animator, hand, player, out Vector3 position, out Quaternion rotation);

            Material shieldMaterial = SetupUtility.GetOrCreateMaterial("M_Shield", new Color(0.22f, 0.33f, 0.6f), 0.1f, 0.4f);
            Material metalMaterial = SetupUtility.GetOrCreateMaterial("M_SwordGuard", new Color(0.75f, 0.6f, 0.3f), 0.9f, 0.6f);

            Transform shield = new GameObject(ShieldName).transform;
            shield.SetPositionAndRotation(position, rotation);

            SetupUtility.CreateVisualPrimitive(PrimitiveType.Cylinder, "Plate", shield,
                Vector3.zero, new Vector3(0.6f, 0.012f, 0.6f), shieldMaterial);
            SetupUtility.CreateVisualPrimitive(PrimitiveType.Sphere, "Boss", shield,
                new Vector3(0f, 0.015f, 0f), new Vector3(0.12f, 0.05f, 0.12f), metalMaterial);

            shield.SetParent(hand, true);
        }
    }
}
