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

        private const float Height = 1.8f;
        private const float Radius = 0.35f;

        [MenuItem("NRB/Build Player Prefab")]
        public static GameObject Build()
        {
            var tuning = BuilderUtils.GetOrCreateAsset<MovementTuning>(TuningPath);
            var frictionless = GetOrCreateFrictionless();
            var bodyMat = BuilderUtils.GetOrCreateMaterial("M_Player_Placeholder", BuilderUtils.Hex("#0E2A33"), BuilderUtils.Hex("#00F0FF") * 0.6f);
            var noseMat = BuilderUtils.GetOrCreateMaterial("M_Player_Nose", Color.black, BuilderUtils.Hex("#00F0FF") * 3f);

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

            // Placeholder capsule until the Quaternius model arrives on Day 2. Primitive capsule is 2 x 1 units.
            var mesh = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            mesh.name = "PlaceholderBody";
            Object.DestroyImmediate(mesh.GetComponent<Collider>());
            mesh.transform.SetParent(visual, false);
            mesh.transform.localPosition = new Vector3(0f, Height * 0.5f, 0f);
            mesh.transform.localScale = new Vector3(Radius * 2f, Height * 0.5f, Radius * 2f);
            mesh.GetComponent<Renderer>().sharedMaterial = bodyMat;

            // Shows facing direction (+Z of Visual, which the controller turns to ±X).
            var nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
            nose.name = "FacingMarker";
            Object.DestroyImmediate(nose.GetComponent<Collider>());
            nose.transform.SetParent(visual, false);
            nose.transform.localPosition = new Vector3(0f, Height * 0.78f, Radius);
            nose.transform.localScale = new Vector3(0.35f, 0.12f, 0.25f);
            nose.GetComponent<Renderer>().sharedMaterial = noseMat;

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
