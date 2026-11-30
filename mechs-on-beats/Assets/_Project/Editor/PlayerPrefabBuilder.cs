using NeonRhythmBrawl.Animation;
using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Core;
using NeonRhythmBrawl.FX;
using NeonRhythmBrawl.Player;
using UnityEditor;
using UnityEngine;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// Builds Prefabs/Player.prefab: physics root (pivot at the feet) plus a separate Visual child,
    /// so procedural animation and the imported model can be swapped in later without touching physics.
    /// </summary>
    public static class PlayerPrefabBuilder
    {
        public const string PrefabPath = "Assets/_Project/Prefabs/Player.prefab";
        private const string TuningPath = "Assets/_Project/Data/MovementTuning.asset";
        private const string PhysicsMaterialPath = "Assets/_Project/Data/PM_Frictionless.asset";

        // Cyberpunk Game Kit character (Quaternius, CC0), 1.39 m tall, scaled up to fill the 1.85 m capsule
        // the movement was tuned around. Yaw verified in Play mode: under Humanoid playback it faces -Z,
        // even though its bind-pose arms suggest +Z, so it needs the same 180° turn as the Superhero model.
        private const string ModelPath = "Assets/_Project/Art/Characters/BaseCharacters/Models/Cyber_Character.fbx";
        private const float ModelScale = 1.3f;
        private const float ModelYaw = 180f;

        private const float Height = 1.85f;
        private const float Radius = 0.35f;

        [MenuItem("NRB/Build Player Prefab")]
        public static GameObject Build()
        {
            CombatDataBuilder.Build();
            var tuning = BuilderUtils.GetOrCreateAsset<MovementTuning>(TuningPath);
            var frictionless = GetOrCreateFrictionless();

            var root = new GameObject("Player") { layer = LayerMask.NameToLayer("Player") };

            var body = root.AddComponent<Rigidbody>();
            body.mass = 1f;
            body.useGravity = false;
            body.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.height = Height;
            capsule.radius = Radius;
            capsule.center = new Vector3(0f, Height * 0.5f, 0f);
            // Without zero friction the player sticks to walls when pushing into them mid-air.
            capsule.sharedMaterial = frictionless;

            root.AddComponent<PlayerInputReader>();
            var controller = root.AddComponent<PlayerController>();
            root.AddComponent<FsmDebugLabel>();
            var hitbox = root.AddComponent<Hitbox>();
            var hurtbox = root.AddComponent<Hurtbox>();
            var health = root.AddComponent<Health>();
            var healthSo = new SerializedObject(health);
            healthSo.FindProperty("max").floatValue = 7f; // hit points: one per segment, one per landed hit
            healthSo.ApplyModifiedPropertiesWithoutUndo();

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);

            // Imported Quaternius model, driven by the generated controller. Its own Animator sits on the
            // model root; the physics root stays separate so procedural offsets never fight the Rigidbody.
            var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
            model.name = "Model";
            model.transform.SetParent(visual, false);
            // The Visual's +Z must be "forward"; the controller turns the Visual to face ±X.
            model.transform.localRotation = Quaternion.Euler(0f, ModelYaw, 0f);
            model.transform.localScale = Vector3.one * ModelScale;

            // Melee brawler: the pack's sword mesh is skinned to a Weapon bone, so hiding it is enough.
            var sword = FindDeep(model.transform, "Sword");
            if (sword != null) sword.gameObject.SetActive(false);
            // Explicit check: ?? skips Unity's fake-null for destroyed/missing components.
            var animator = model.GetComponent<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = AnimatorBuilder.LoadOrBuild();
            animator.avatar = AssetDatabase.LoadAssetAtPath<Avatar>(ModelPath);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var driver = model.AddComponent<AnimationDriver>();
            BuilderUtils.SetRef(driver, "animator", animator);
            BuilderUtils.SetRef(controller, "animationDriver", driver);
            AddFootFollower(model);
            // Animation events fire on the Animator's GameObject; the relay hands them to the controller.
            model.AddComponent<AnimationEventRelay>();

            BuilderUtils.SetRef(controller, "tuning", tuning);
            BuilderUtils.SetRef(controller, "visual", visual);
            BuilderUtils.SetLayerMask(controller, "groundMask", "Ground");
            BuilderUtils.SetLayerMask(controller, "oneWayMask", "OneWay");

            var feel = AssetDatabase.LoadAssetAtPath<FeelTuning>(CombatDataBuilder.FeelPath);
            BuilderUtils.SetRef(controller, "feel", feel);
            BuilderUtils.SetRef(controller, "hitbox", hitbox);
            BuilderUtils.SetRef(controller, "hurtbox", hurtbox);
            BuilderUtils.SetRef(controller, "health", health);
            BuilderUtils.SetLayerMask(controller, "enemyMask", "Enemy");
            BuilderUtils.SetRefArray(controller, "combo", CombatDataBuilder.LoadCombo());
            BuilderUtils.SetRef(controller, "kick", AssetDatabase.LoadAssetAtPath<AttackData>(CombatDataBuilder.KickPath));
            BuilderUtils.SetRef(controller, "airPunch", AssetDatabase.LoadAssetAtPath<AttackData>(CombatDataBuilder.AirPunchPath));
            BuilderUtils.SetRef(controller, "airUppercut", AssetDatabase.LoadAssetAtPath<AttackData>(CombatDataBuilder.AirUppercutPath));
            BuilderUtils.SetRef(controller, "airKick", AssetDatabase.LoadAssetAtPath<AttackData>(CombatDataBuilder.AirKickPath));
            BuilderUtils.SetRef(controller, "diveStomp", AssetDatabase.LoadAssetAtPath<AttackData>(CombatDataBuilder.DiveStompPath));
            BuilderUtils.SetRef(hitbox, "feel", feel);
            BuilderUtils.SetLayerMask(hitbox, "targetMask", "Enemy");

            // HitFlash caches renderers in Awake; added last so the model is already there.
            var flash = root.AddComponent<HitFlash>();
            BuilderUtils.SetRef(flash, "feel", feel);
            var flashSo = new SerializedObject(flash);
            flashSo.FindProperty("flashColor").colorValue = BuilderUtils.Hex("#00F0FF");
            flashSo.ApplyModifiedPropertiesWithoutUndo();

            BuilderUtils.EnsureFolder("Assets/_Project/Prefabs");
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[NRB] Built " + PrefabPath);
            return prefab;
        }

        /// <summary>The cyber/mech rigs' feet sit outside the leg chain; see FootFollower.</summary>
        internal static void AddFootFollower(GameObject model)
        {
            var leftEnd = FindDeep(model.transform, "LowerLeg.L_end");
            var rightEnd = FindDeep(model.transform, "LowerLeg.R_end");
            var leftFoot = FindDeep(model.transform, "Foot.L");
            var rightFoot = FindDeep(model.transform, "Foot.R");
            var body = FindDeep(model.transform, "Body");
            if (leftEnd == null || rightEnd == null || leftFoot == null || rightFoot == null) return;

            var follower = model.AddComponent<FootFollower>();
            var so = new SerializedObject(follower);
            var feet = so.FindProperty("feet");
            feet.arraySize = 2;
            feet.GetArrayElementAtIndex(0).FindPropertyRelative("shinEnd").objectReferenceValue = leftEnd;
            feet.GetArrayElementAtIndex(0).FindPropertyRelative("foot").objectReferenceValue = leftFoot;
            feet.GetArrayElementAtIndex(1).FindPropertyRelative("shinEnd").objectReferenceValue = rightEnd;
            feet.GetArrayElementAtIndex(1).FindPropertyRelative("foot").objectReferenceValue = rightFoot;
            so.FindProperty("rotationReference").objectReferenceValue = body;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform child in root)
            {
                var found = FindDeep(child, name);
                if (found != null) return found;
            }
            return null;
        }

        private static PhysicsMaterial GetOrCreateFrictionless()
        {
            var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(PhysicsMaterialPath);
            if (mat == null)
            {
                BuilderUtils.EnsureFolder("Assets/_Project/Data");
                mat = new PhysicsMaterial("Frictionless");
                AssetDatabase.CreateAsset(mat, PhysicsMaterialPath);
            }
            mat.staticFriction = 0f;
            mat.dynamicFriction = 0f;
            mat.frictionCombine = PhysicsMaterialCombine.Minimum;
            mat.bounciness = 0f;
            mat.bounceCombine = PhysicsMaterialCombine.Minimum;
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
