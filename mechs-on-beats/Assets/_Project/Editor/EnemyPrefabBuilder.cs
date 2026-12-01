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
        private const string PunchPath = "Assets/_Project/Data/Attacks/Grunt_Punch.asset";
        private const string KickPath = "Assets/_Project/Data/Attacks/Grunt_Kick.asset";

        // The grunt mirrors the player as closely as a mech can: punches and kicks, both beat-synced.
        private static readonly (string move, string clip)[] Moves = { ("Punch", "Punch"), ("Kick", "Kick") };
        private static readonly string[] HandBones = { "LowerArm.L", "LowerArm.R" };
        private static readonly string[] FootBones = { "Foot.L", "Foot.R", "LowerLeg.L", "LowerLeg.R" };
        private const string ChevronPath = "Assets/_Project/Art/UI/ui_08_warning_chevron.png";

        // Same visual height as the player (cyber model 1.39 m × 1.3 ≈ 1.8 m). Taller grunts swung over the
        // player's head while still connecting, which read as wrong.
        private const float TargetHeight = 1.8f;
        // Humanoid mechs play every clip facing -Z (UAL clips natively, their own via the import's 180° offset),
        // so they get the same 180° turn as the player model.
        private const float ModelYaw = 180f;
        // Collider matches the player's capsule so both sides trade hits at the same heights.
        private const float Height = 1.85f;
        private const float Radius = 0.4f;

        [MenuItem("NRB/Build Grunt Prefab")]
        public static GameObject Build()
        {
            var controller = MechAnimatorBuilder.Build(MechPath, ControllerPath, Moves);
            var tuning = SeedTuning();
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
            // Neon look: dark body, magenta rim, accents and eye glow magenta.
            FxBuilder.ApplyNeonMaterials(model, "Stan", FxBuilder.GruntNeon, "Accent", "Eye");
            var driver = model.AddComponent<AnimationDriver>();
            // Parry swings reuse player attack clips, which carry HitboxOn/Off events. The relay gives them a
            // receiver (it finds none on the enemy, so they're ignored) instead of "no receiver" errors.
            model.AddComponent<AnimationEventRelay>();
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
            BuilderUtils.SetRef(enemy, "feel", feel);

            // HitFlash caches renderers in Awake, so add it after the model exists.
            var flash = root.AddComponent<HitFlash>();
            BuilderUtils.SetRef(flash, "feel", feel);
            var label = root.AddComponent<FsmDebugLabel>();
            var so = new SerializedObject(label);
            so.FindProperty("worldOffset").vector3Value = new Vector3(0f, 2.75f, 0f);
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

            var animator = model.GetComponent<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            animator.avatar = AssetDatabase.LoadAssetAtPath<Avatar>(MechPath);
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            // Raw mechs are 5-7 m tall; pose the idle through the Animator (humanoid clips can't be sampled
            // directly), measure, and scale to the target height with the feet on y = 0.
            animator.Rebind();
            animator.Play("Idle", 0, 0f);
            animator.Update(0f);
            var bounds = MeasureBounds(model);
            float scale = TargetHeight / bounds.size.y;
            model.transform.localScale = Vector3.one * scale;
            model.transform.localPosition = new Vector3(0f, -bounds.min.y * scale, 0f);

            PlayerPrefabBuilder.AddFootFollower(model);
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
            holder.localPosition = new Vector3(0f, 2.35f, 0f);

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

        // Startup is unused for enemy moves (the beat decides when they land); active + recovery run from impact.
        private static AttackData SeedAttack(string path, int active, int recovery, Vector2 offset, Vector2 size,
            float damage, Vector2 knockback, float hitStop, float trauma)
        {
            var attack = AssetDatabase.LoadAssetAtPath<AttackData>(path);
            if (attack != null) return attack;
            attack = ScriptableObject.CreateInstance<AttackData>();
            attack.EditorInit("Enemy", 0, active, recovery, -1, offset, size, damage, knockback, hitStop, trauma, 0f);
            attack.EditorSetUseAnimationEvents(false);
            BuilderUtils.EnsureFolder("Assets/_Project/Data/Attacks");
            AssetDatabase.CreateAsset(attack, path);
            return attack;
        }

        /// <summary>
        /// Keeps the moveset in sync with the mech: creates missing moves with starting values, refreshes clip
        /// lengths every build, and re-detects impact frames only for newly created moves (so hand-tuned
        /// impact values survive).
        /// </summary>
        private static EnemyTuning SeedTuning()
        {
            bool created = AssetDatabase.LoadAssetAtPath<EnemyTuning>(TuningPath) == null;
            var tuning = BuilderUtils.GetOrCreateAsset<EnemyTuning>(TuningPath);
            if (created)
            {
                // "Toughest" enemy: more health than the 60 placeholder.
                var so = new SerializedObject(tuning);
                so.FindProperty("maxHealth").floatValue = 100f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var punch = SeedAttack(PunchPath, 6, 24, new Vector2(1.0f, 1.2f), new Vector2(1.3f, 0.9f),
                10f, new Vector2(5f, 3f), 0.05f, 0.3f);
            var kick = SeedAttack(KickPath, 7, 28, new Vector2(1.2f, 0.9f), new Vector2(1.6f, 0.9f),
                14f, new Vector2(7f, 3.5f), 0.07f, 0.35f);

            var existing = tuning.Attacks ?? new EnemyAttackOption[0];
            var result = new System.Collections.Generic.List<EnemyAttackOption>(existing);
            foreach (var (move, clipName) in Moves)
            {
                var clip = MechAnimatorBuilder.FindClip(MechPath, clipName);
                bool isKick = move == "Kick";
                float impact = MechAnimatorBuilder.DetectImpactNormalized(MechPath, clip, isKick ? FootBones : HandBones);
                Debug.Log($"[NRB] Grunt {move} impact detected at {impact:0.00} of {clip.length:0.00}s.");

                var option = result.Find(o => o.Name == move);
                if (option == null)
                {
                    // Mostly punches like the player's combo, kicks for reach; kicks start a little further out.
                    result.Add(new EnemyAttackOption(move, clipName, isKick ? kick : punch,
                        isKick ? 0.4f : 0.6f, isKick ? 2.3f : 1.8f, impact, clip.length));
                }
                else
                {
                    option.EditorSetClipInfo(clip.length, impact, overwriteImpact: false);
                }
            }
            tuning.EditorSetAttacks(result.ToArray());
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
