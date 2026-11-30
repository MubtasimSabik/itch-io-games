using NeonRhythmBrawl.Animation;
using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Core;
using NeonRhythmBrawl.Enemies;
using NeonRhythmBrawl.FX;
using UnityEditor;
using UnityEngine;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// Builds Prefabs/Grunt.prefab around an Animated Mech Pack robot: physics root (pivot at the feet), a
    /// Visual child with the mech and its generated controller, combat components, and a beat-pulsing
    /// telegraph chevron. Data assets are created on first build only, so Inspector tuning survives rebuilds.
    /// </summary>
    public static class EnemyPrefabBuilder
    {
        public const string PrefabPath = "Assets/_Project/Prefabs/Grunt.prefab";
        // Stan: slim red bot whose punch reads clearly. Swap the mech here to change the grunt's look.
        private const string MechPath = AnimationImportPostprocessor.MechsFolder + "Mech_Stan.fbx";
        private const string ControllerPath = "Assets/_Project/Art/Characters/Animators/Mech_Stan.controller";
        private const string TuningPath = "Assets/_Project/Data/Enemies/Grunt_Tuning.asset";
        private const string AttackPath = "Assets/_Project/Data/Attacks/Grunt_Punch.asset";
        private const string ChevronPath = "Assets/_Project/Art/UI/ui_08_warning_chevron.png";

        private const float TargetHeight = 2.1f;
        private const float ModelYaw = 0f; // mechs face +Z (pole targets in front, left arm at -X)
        private const float Height = 2.0f;
        private const float Radius = 0.45f;

        [MenuItem("NRB/Build Grunt Prefab")]
        public static GameObject Build()
        {
            var controller = MechAnimatorBuilder.Build(MechPath, ControllerPath);
            var punch = MechAnimatorBuilder.FindClip(MechPath, MechAnimatorBuilder.PunchClip);
            float impact = MechAnimatorBuilder.DetectImpactNormalized(MechPath, punch);
            Debug.Log($"[NRB] Grunt punch impact detected at {impact:0.00} of {punch.length:0.00}s.");

            var attack = SeedAttack();
            var tuning = SeedTuning(attack, punch.length, impact);
            var feel = AssetDatabase.LoadAssetAtPath<FeelTuning>(CombatDataBuilder.FeelPath);

            var root = new GameObject("Grunt") { layer = LayerMask.NameToLayer("Enemy") };
            var body = root.AddComponent<Rigidbody>();
            body.useGravity = false;
            body.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
            body.interpolation = RigidbodyInterpolation.Interpolate;

            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.height = Height;
            capsule.radius = Radius;
            capsule.center = new Vector3(0f, Height * 0.5f, 0f);
            capsule.sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>("Assets/_Project/Data/PM_Frictionless.asset");

            root.AddComponent<Health>();
            var hurtbox = root.AddComponent<Hurtbox>();
            var hitbox = root.AddComponent<Hitbox>();
            BuilderUtils.SetRef(hitbox, "feel", feel);
            BuilderUtils.SetLayerMask(hitbox, "targetMask", "Player");
            SetBool(hitbox, "applyBeatBonus", false);

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            var model = BuildModel(visual, controller);
            var driver = model.AddComponent<AnimationDriver>();
            BuilderUtils.SetRef(driver, "animator", model.GetComponent<Animator>());

            var telegraph = BuildTelegraph(root.transform);

            var enemy = root.AddComponent<EnemyController>();
            BuilderUtils.SetRef(enemy, "tuning", tuning);
            BuilderUtils.SetRef(enemy, "visual", visual);
            BuilderUtils.SetRef(enemy, "animationDriver", driver);
            BuilderUtils.SetRef(enemy, "hitbox", hitbox);
            BuilderUtils.SetRef(enemy, "hurtbox", hurtbox);
            BuilderUtils.SetRef(enemy, "telegraph", telegraph);
            BuilderUtils.SetLayerMask(enemy, "groundMask", "Ground");

            // HitFlash caches renderers in Awake, so add it after the model exists.
            var flash = root.AddComponent<HitFlash>();
            BuilderUtils.SetRef(flash, "feel", feel);
            var label = root.AddComponent<FsmDebugLabel>();
            var so = new SerializedObject(label);
            so.FindProperty("worldOffset").vector3Value = new Vector3(0f, 3.1f, 0f);
            so.ApplyModifiedPropertiesWithoutUndo();

            BuilderUtils.EnsureFolder("Assets/_Project/Prefabs");
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[NRB] Built " + PrefabPath);
            return prefab;
        }

        private static GameObject BuildModel(Transform visual, RuntimeAnimatorController controller)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MechPath));
            model.name = "Model";
            model.transform.SetParent(visual, false);
            model.transform.localRotation = Quaternion.Euler(0f, ModelYaw, 0f);

            // Raw mechs are 5-7 m tall; measure the idle pose and scale to the target height, feet on y = 0.
            var idle = MechAnimatorBuilder.FindClip(MechPath, "Idle");
            idle.SampleAnimation(model, 0f);
            var bounds = MeasureBounds(model);
            float scale = TargetHeight / bounds.size.y;
            model.transform.localScale = Vector3.one * scale;
            model.transform.localPosition = new Vector3(0f, -bounds.min.y * scale, 0f);

            var animator = model.GetComponent<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return model;
        }

        private static Bounds MeasureBounds(GameObject model)
        {
            var bounds = new Bounds();
            bool first = true;
            foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh = new Mesh();
                smr.BakeMesh(mesh, true);
                var b = GeometryUtility.CalculateBounds(mesh.vertices, smr.transform.localToWorldMatrix);
                Object.DestroyImmediate(mesh);
                if (first) { bounds = b; first = false; }
                else bounds.Encapsulate(b);
            }
            // Relative to the model root so later re-parenting doesn't matter.
            bounds.center -= model.transform.position;
            return bounds;
        }

        private static TelegraphIndicator BuildTelegraph(Transform parent)
        {
            var holder = new GameObject("Telegraph").transform;
            holder.SetParent(parent, false);
            holder.localPosition = new Vector3(0f, 2.7f, 0f);

            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Chevron";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(holder, false);

            var mat = AssetDatabase.LoadAssetAtPath<Material>(BuilderUtils.MaterialFolder + "/M_Telegraph.mat");
            if (mat == null)
            {
                BuilderUtils.EnsureFolder(BuilderUtils.MaterialFolder);
                mat = new Material(Shader.Find("Sprites/Default"));
                AssetDatabase.CreateAsset(mat, BuilderUtils.MaterialFolder + "/M_Telegraph.mat");
            }
            mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(ChevronPath);
            mat.color = BuilderUtils.Hex("#FF2BD6");
            EditorUtility.SetDirty(mat);
            var renderer = quad.GetComponent<Renderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var indicator = holder.gameObject.AddComponent<TelegraphIndicator>();
            BuilderUtils.SetRef(indicator, "icon", renderer);
            return indicator;
        }

        private static AttackData SeedAttack()
        {
            var attack = AssetDatabase.LoadAssetAtPath<AttackData>(AttackPath);
            if (attack != null) return attack;
            attack = ScriptableObject.CreateInstance<AttackData>();
            // Startup is unused (the beat decides when it lands); active + recovery run from the impact.
            attack.EditorInit("Attack", 0, 6, 24, -1,
                new Vector2(1.0f, 1.2f), new Vector2(1.3f, 0.9f), 10f, new Vector2(5f, 3f), 0.05f, 0.3f, 0f);
            attack.EditorSetUseAnimationEvents(false);
            BuilderUtils.EnsureFolder("Assets/_Project/Data/Attacks");
            AssetDatabase.CreateAsset(attack, AttackPath);
            return attack;
        }

        private static EnemyTuning SeedTuning(AttackData attack, float clipLength, float impact)
        {
            bool created = AssetDatabase.LoadAssetAtPath<EnemyTuning>(TuningPath) == null;
            var tuning = BuilderUtils.GetOrCreateAsset<EnemyTuning>(TuningPath);
            tuning.EditorSetAttack(attack, clipLength);
            if (created)
            {
                var so = new SerializedObject(tuning);
                so.FindProperty("impactNormalized").floatValue = impact;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(tuning);
            return tuning;
        }

        private static void SetBool(Object target, string field, bool value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
