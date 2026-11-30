using NeonRhythmBrawl.Animation;
using NeonRhythmBrawl.Core;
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

        private const string ModelPath = AnimationImportPostprocessor.ReferenceModelPath;

        // Model is ~1.9 m tall.
        private const float Height = 1.85f;
        private const float Radius = 0.35f;

        [MenuItem("NRB/Build Player Prefab")]
        public static GameObject Build()
        {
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

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);

            // Imported Quaternius model, driven by the generated controller. Its own Animator sits on the
            // model root; the physics root stays separate so procedural offsets never fight the Rigidbody.
            var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
            model.name = "Model";
            model.transform.SetParent(visual, false);
            // The Quaternius FBX faces -Z; turn it so the Visual's +Z is "forward", which the controller relies on.
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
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

            BuilderUtils.SetRef(controller, "tuning", tuning);
            BuilderUtils.SetRef(controller, "visual", visual);
            BuilderUtils.SetLayerMask(controller, "groundMask", "Ground");
            BuilderUtils.SetLayerMask(controller, "oneWayMask", "OneWay");

            BuilderUtils.EnsureFolder("Assets/_Project/Prefabs");
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[NRB] Built " + PrefabPath);
            return prefab;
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
