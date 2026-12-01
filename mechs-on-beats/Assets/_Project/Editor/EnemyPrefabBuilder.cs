using System.Collections.Generic;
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
    /// Builds enemy prefabs around Animated Mech Pack robots from a <see cref="Spec"/>: physics root (pivot at the
    /// feet), a Visual child with the mech and its generated controller, combat components, and a beat-pulsing
    /// telegraph chevron. Data assets (tuning, attacks) are created on first build only, so Inspector tuning
    /// survives rebuilds. The grunt and the four bosses (<see cref="BossSpecs"/>) are all specs.
    /// </summary>
    public static class EnemyPrefabBuilder
    {
        public const string PrefabPath = "Assets/_Project/Prefabs/Grunt.prefab";
        private const string BossFolder = AnimationImportPostprocessor.MechsFolder + "Bosses/";
        private const string ChevronPath = "Assets/_Project/Art/UI/ui_08_warning_chevron.png";

        private static readonly string[] HandBones = { "LowerArm.L", "LowerArm.R" };
        private static readonly string[] FootBones = { "Foot.L", "Foot.R", "LowerLeg.L", "LowerLeg.R" };

        // Collider matches the player's capsule at grunt size, so both sides trade hits at the same heights.
        private const float PlayerHeight = 1.85f;
        private const float PlayerRadius = 0.4f;
        // The grunt's model height (matches the player); bosses are sized relative to it.
        private const float GruntHeight = 1.8f;

        /// <summary>One attack in a spec. Hitbox values are at grunt size and scaled with the mech.</summary>
        public class MoveSpec
        {
            public string Move;          // "Punch" / "Kick": animator states TelegraphPunch / AttackPunch
            public string Clip;          // mech clip
            public bool IsKick;          // impact detected from feet instead of hands
            public float Weight;
            public float Range;
            public int Active = 6;
            public int Recovery = 24;
            public Vector2 Offset;
            public Vector2 Size;
            public float Damage;
            public Vector2 Knockback;
            public float HitStop = 0.06f;
            public float Trauma = 0.3f;
            public float LeapAirTime;       // > 0: a leap attack (jump at the player, strike on landing)
            public float LeapMaxDistance = 7f;
        }

        public class Spec
        {
            public string Name;            // prefab / asset prefix
            public string PrefabPath;
            public string RigFbx;          // the animated rig (humanoid flat Stan/Mike, or a Generic mech)
            public string SkinFbx;         // optional textured mesh to put on the rig (bosses)
            public string TexturePath;     // optional: material with this texture on the model
            public string ControllerPath;
            public string TuningPath;
            public string DisplayName;
            public Color HudColor = new Color(1f, 0.17f, 0.84f);
            public float MaxHealth;
            public float MoveSpeed = 3f;
            public float GuardChance = 0.3f;
            public Vector2 ShoveVelocity = new Vector2(9f, 3f);
            public float TargetHeight;     // > 0: scale to this height (the grunt matches the player)
            public float FixedScale;       // > 0: use this model scale instead (bosses: 0.32)
            public string GenericParryClip; // Generic mechs only: own clip used as "Parry" (the shove)
            public MoveSpec[] Moves;
        }

        // ---------- Specs ----------

        private static Spec GruntSpec() => new Spec
        {
            Name = "Grunt",
            PrefabPath = PrefabPath,
            RigFbx = AnimationImportPostprocessor.MechsFolder + "Mech_Stan.fbx",
            ControllerPath = "Assets/_Project/Art/Characters/Animators/Mech_Stan.controller",
            TuningPath = "Assets/_Project/Data/Enemies/Grunt_Tuning.asset",
            DisplayName = "GRUNT",
            MaxHealth = 100f,
            // Same visual height as the player (cyber model ≈ 1.8 m); taller grunts swung over the player's head.
            TargetHeight = 1.8f,
            Moves = new[]
            {
                // Mostly punches like the player's combo, kicks for reach; kicks start a little further out.
                new MoveSpec { Move = "Punch", Clip = "Punch", Weight = 0.6f, Range = 1.8f, Active = 6, Recovery = 24,
                    Offset = new Vector2(1.0f, 1.2f), Size = new Vector2(1.3f, 0.9f), Damage = 10f, Knockback = new Vector2(5f, 3f),
                    HitStop = 0.05f, Trauma = 0.3f },
                new MoveSpec { Move = "Kick", Clip = "Kick", IsKick = true, Weight = 0.4f, Range = 2.3f, Active = 7, Recovery = 28,
                    Offset = new Vector2(1.2f, 0.9f), Size = new Vector2(1.6f, 0.9f), Damage = 14f, Knockback = new Vector2(7f, 3.5f),
                    HitStop = 0.07f, Trauma = 0.35f },
            },
        };

        /// <summary>
        /// Boss versions of the four mechs (developer design 2026-12-02): textured, scale 0.32 (grunt is ~0.28),
        /// tougher. Roster roles: Stan toughest all-rounder, Mike heavy puncher, George heavy kicker, Leela kicks only
        /// and is slow (the easiest). Stan and Mike keep the humanoid flat rig (guard, hit reactions) wearing the
        /// textured mesh; George and Leela are Generic and use the textured FBX directly.
        /// </summary>
        public static Spec[] BossSpecs() => new[]
        {
            new Spec
            {
                Name = "Boss_Stan", RigFbx = AnimationImportPostprocessor.MechsFolder + "Mech_Stan.fbx",
                // Same flat red look as the grunt, just bigger (developer pick): no textured reskin.
                DisplayName = "STAN", HudColor = BuilderUtils.Hex("#FF4A3D"), MaxHealth = 250f, MoveSpeed = 3.2f, GuardChance = 0.35f, FixedScale = 0.32f,
                Moves = new[]
                {
                    new MoveSpec { Move = "Punch", Clip = "Punch", Weight = 0.6f, Range = 1.9f, Active = 6, Recovery = 22,
                        Offset = new Vector2(1.0f, 1.2f), Size = new Vector2(1.3f, 0.9f), Damage = 14f, Knockback = new Vector2(5.5f, 3f) },
                    new MoveSpec { Move = "Kick", Clip = "Kick", IsKick = true, Weight = 0.4f, Range = 2.4f, Active = 7, Recovery = 26,
                        Offset = new Vector2(1.2f, 0.9f), Size = new Vector2(1.6f, 0.9f), Damage = 18f, Knockback = new Vector2(7.5f, 3.5f),
                        HitStop = 0.07f, Trauma = 0.35f },
                },
            },
            new Spec
            {
                Name = "Boss_Mike", RigFbx = AnimationImportPostprocessor.MechsFolder + "Mech_Mike.fbx",
                SkinFbx = BossFolder + "Boss_Mike.fbx", TexturePath = BossFolder + "Textures/Boss_Mike_Texture.png",
                DisplayName = "MIKE", HudColor = BuilderUtils.Hex("#5EC4FF"), MaxHealth = 300f, MoveSpeed = 2.7f, GuardChance = 0.3f, FixedScale = 0.32f,
                ShoveVelocity = new Vector2(12f, 3.5f),
                Moves = new[]
                {
                    // Heavy hitter: mostly big punches; rare kicks hit softer than its punches.
                    new MoveSpec { Move = "Punch", Clip = "Punch", Weight = 0.85f, Range = 2.0f, Active = 6, Recovery = 26,
                        Offset = new Vector2(1.1f, 1.2f), Size = new Vector2(1.5f, 1.0f), Damage = 22f, Knockback = new Vector2(8f, 3.5f),
                        HitStop = 0.09f, Trauma = 0.45f },
                    new MoveSpec { Move = "Kick", Clip = "Kick", IsKick = true, Weight = 0.15f, Range = 2.3f, Active = 7, Recovery = 26,
                        Offset = new Vector2(1.2f, 0.9f), Size = new Vector2(1.5f, 0.9f), Damage = 10f, Knockback = new Vector2(5f, 2.5f) },
                },
            },
            new Spec
            {
                Name = "Boss_George", RigFbx = BossFolder + "Boss_George.fbx",
                TexturePath = BossFolder + "Textures/Boss_George_Texture.png",
                DisplayName = "GEORGE", HudColor = BuilderUtils.Hex("#6FD68E"), MaxHealth = 280f, MoveSpeed = 3f, GuardChance = 0f, FixedScale = 0.32f,
                GenericParryClip = "Punch", ShoveVelocity = new Vector2(12f, 3.5f),
                Moves = new[]
                {
                    // Opposite of Mike: mostly heavy kicks, rare weaker punches.
                    new MoveSpec { Move = "Kick", Clip = "Kick", IsKick = true, Weight = 0.6f, Range = 2.5f, Active = 7, Recovery = 28,
                        Offset = new Vector2(1.3f, 0.9f), Size = new Vector2(1.7f, 1.0f), Damage = 22f, Knockback = new Vector2(9f, 4f),
                        HitStop = 0.09f, Trauma = 0.45f },
                    new MoveSpec { Move = "Punch", Clip = "Punch", Weight = 0.1f, Range = 1.9f, Active = 6, Recovery = 22,
                        Offset = new Vector2(1.0f, 1.2f), Size = new Vector2(1.3f, 0.9f), Damage = 10f, Knockback = new Vector2(5f, 2.5f) },
                    // Thick legs: a heavier jump-stomp than Leela's (slower to come down, wider slam, more damage).
                    new MoveSpec { Move = "Stomp", Clip = "Jump", Weight = 0.3f, Range = 6f, Active = 6, Recovery = 36,
                        Offset = new Vector2(0f, 0.4f), Size = new Vector2(3.2f, 1.0f), Damage = 24f, Knockback = new Vector2(7f, 7f),
                        HitStop = 0.12f, Trauma = 0.7f, LeapAirTime = 0.6f, LeapMaxDistance = 7f },
                },
            },
            new Spec
            {
                // Flat grey metal look (the flat-colour export), developer pick; no texture.
                Name = "Boss_Leela", RigFbx = AnimationImportPostprocessor.MechsFolder + "Mech_Leela.fbx",
                DisplayName = "LEELA", HudColor = BuilderUtils.Hex("#C9CFDA"), MaxHealth = 200f, MoveSpeed = 2.1f, GuardChance = 0f, FixedScale = 0.32f,
                GenericParryClip = "Kick",
                Moves = new[]
                {
                    // No arms: kicks only, and slower than the rest.
                    new MoveSpec { Move = "Kick", Clip = "Kick", IsKick = true, Weight = 0.6f, Range = 2.4f, Active = 7, Recovery = 30,
                        Offset = new Vector2(1.2f, 0.9f), Size = new Vector2(1.6f, 1.0f), Damage = 16f, Knockback = new Vector2(7f, 3.5f),
                        HitStop = 0.07f, Trauma = 0.35f },
                    // Leggy bot: jumps at the player and stomps down on the beat; a wide slam around her feet.
                    new MoveSpec { Move = "Stomp", Clip = "Jump", Weight = 0.4f, Range = 6f, Active = 6, Recovery = 34,
                        Offset = new Vector2(0f, 0.4f), Size = new Vector2(2.8f, 0.9f), Damage = 20f, Knockback = new Vector2(6f, 6f),
                        HitStop = 0.1f, Trauma = 0.6f, LeapAirTime = 0.55f, LeapMaxDistance = 7f },
                },
            },
        };

        // ---------- Menus ----------

        [MenuItem("NRB/Build Grunt Prefab")]
        public static GameObject Build() => Build(GruntSpec());

        [MenuItem("NRB/Build Boss Prefabs")]
        public static void BuildBosses()
        {
            foreach (var spec in BossSpecs()) Build(spec);
        }

        // ---------- Build ----------

        public static GameObject Build(Spec spec)
        {
            string prefabPath = spec.PrefabPath ?? "Assets/_Project/Prefabs/" + spec.Name + ".prefab";
            string controllerPath = spec.ControllerPath ?? "Assets/_Project/Art/Characters/Animators/" + spec.Name + ".controller";
            spec.TuningPath ??= "Assets/_Project/Data/Enemies/" + spec.Name + "_Tuning.asset";

            // Hand edits to an existing prefab's size survive rebuilds: keep its root and model scale.
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Vector3? keptRootScale = existing != null ? existing.transform.localScale : (Vector3?)null;
            var existingModel = existing != null ? existing.transform.Find("Visual/Model") : null;
            float? keptModelScale = existingModel != null ? existingModel.localScale.x : (float?)null;

            var moves = new List<(string, string)>();
            foreach (var m in spec.Moves) moves.Add((m.Move, m.Clip));
            var controller = MechAnimatorBuilder.Build(spec.RigFbx, controllerPath, moves, spec.GenericParryClip);
            bool humanoid = AnimationImportPostprocessor.IsHumanoidMech(spec.RigFbx);
            var feel = AssetDatabase.LoadAssetAtPath<FeelTuning>(CombatDataBuilder.FeelPath);

            var root = new GameObject(spec.Name) { layer = LayerMask.NameToLayer("Enemy") };
            var body = root.AddComponent<Rigidbody>();
            body.useGravity = false;
            body.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
            body.interpolation = RigidbodyInterpolation.Interpolate;

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            var model = BuildModel(visual, controller, spec, humanoid, keptModelScale, out float height);
            var driver = model.AddComponent<AnimationDriver>();
            // Parry swings reuse player attack clips, which carry HitboxOn/Off events. The relay gives them a
            // receiver (it finds none on the enemy, so they're ignored) instead of "no receiver" errors.
            model.AddComponent<AnimationEventRelay>();
            BuilderUtils.SetRef(driver, "animator", model.GetComponent<Animator>());

            // Collider and hitboxes grow with the mech, relative to the player-sized grunt (which stays exactly 1).
            float size = spec.FixedScale > 0f ? height / GruntHeight : 1f;
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.height = PlayerHeight * size;
            capsule.radius = PlayerRadius * size;
            capsule.center = new Vector3(0f, capsule.height * 0.5f, 0f);
            capsule.sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>("Assets/_Project/Data/PM_Frictionless.asset");

            root.AddComponent<Health>();
            var hurtbox = root.AddComponent<Hurtbox>();
            var hitbox = root.AddComponent<Hitbox>();
            BuilderUtils.SetRef(hitbox, "feel", feel);
            BuilderUtils.SetLayerMask(hitbox, "targetMask", "Player");
            SetBool(hitbox, "applyBeatBonus", false);

            var tuning = SeedTuning(spec, size);
            var telegraph = BuildTelegraph(root.transform, capsule.height + 0.5f);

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
            so.FindProperty("worldOffset").vector3Value = new Vector3(0f, capsule.height + 0.9f, 0f);
            so.ApplyModifiedPropertiesWithoutUndo();

            BuilderUtils.EnsureFolder("Assets/_Project/Prefabs");
            if (keptRootScale.HasValue) root.transform.localScale = keptRootScale.Value;
            float builtHeight = capsule.height;
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log($"[NRB] Built {prefabPath} (height {builtHeight:0.00} m).");
            return prefab;
        }

        private static GameObject BuildModel(Transform visual, RuntimeAnimatorController controller, Spec spec, bool humanoid,
            float? keptScale, out float height)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(spec.RigFbx));
            model.name = "Model";
            model.transform.SetParent(visual, false);
            // Humanoid mechs play every clip facing -Z (UAL clips natively, their own via the import's 180° offset),
            // so they get the same 180° turn as the player model. Generic mechs' own clips face +Z already.
            model.transform.localRotation = Quaternion.Euler(0f, humanoid ? 180f : 0f, 0f);

            if (spec.SkinFbx != null) Reskin(model, spec.SkinFbx);
            if (spec.TexturePath != null) ApplyTexture(model, spec.Name, spec.TexturePath);

            var animator = model.GetComponent<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            animator.avatar = AssetDatabase.LoadAssetAtPath<Avatar>(spec.RigFbx);
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            // Raw mechs are 5-7 m tall; pose the idle through the Animator (humanoid clips can't be sampled
            // directly), measure, then scale (to a height, or a fixed boss scale) with the feet on y = 0.
            animator.Rebind();
            animator.Play("Idle", 0, 0f);
            animator.Update(0f);
            var bounds = MeasureBounds(model);
            float scale = keptScale ?? (spec.FixedScale > 0f ? spec.FixedScale : spec.TargetHeight / bounds.size.y);
            model.transform.localScale = Vector3.one * scale;
            model.transform.localPosition = new Vector3(0f, -bounds.min.y * scale, 0f);
            height = bounds.size.y * scale;

            if (humanoid) PlayerPrefabBuilder.AddFootFollower(model);
            return model;
        }

        /// <summary>
        /// Puts the textured export's mesh on the flat rig's skinned renderer, rebinding its bones by name. The
        /// textured FBX lacks the *_end leaf bones the humanoid feet map to, so it can't drive the rig itself.
        /// </summary>
        private static void Reskin(GameObject model, string skinFbx)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(skinFbx).GetComponentInChildren<SkinnedMeshRenderer>();
            var target = model.GetComponentInChildren<SkinnedMeshRenderer>();
            var byName = new Dictionary<string, Transform>();
            foreach (var t in model.GetComponentsInChildren<Transform>(true)) byName[t.name] = t;

            var bones = new Transform[source.bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                if (!byName.TryGetValue(source.bones[i].name, out bones[i]))
                    Debug.LogError($"[NRB] Reskin: bone '{source.bones[i].name}' missing on {model.name}.");
            }
            target.sharedMesh = source.sharedMesh;
            target.bones = bones;
            if (source.rootBone != null && byName.TryGetValue(source.rootBone.name, out var rootBone)) target.rootBone = rootBone;
            target.sharedMaterials = source.sharedMaterials;
            target.localBounds = source.localBounds;
        }

        private static void ApplyTexture(GameObject model, string name, string texturePath)
        {
            string folder = BuilderUtils.MaterialFolder + "/Mechs";
            BuilderUtils.EnsureFolder(folder);
            string path = folder + "/M_" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.SetFloat("_Smoothness", 0.25f);
                mat.SetFloat("_Metallic", 0.2f);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
            mat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(mat);
            foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
            }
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

        private static TelegraphIndicator BuildTelegraph(Transform parent, float height)
        {
            var holder = new GameObject("Telegraph").transform;
            holder.SetParent(parent, false);
            holder.localPosition = new Vector3(0f, height, 0f);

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
        private static AttackData SeedAttack(string path, MoveSpec m, float size)
        {
            var attack = AssetDatabase.LoadAssetAtPath<AttackData>(path);
            if (attack != null) return attack;
            attack = ScriptableObject.CreateInstance<AttackData>();
            attack.EditorInit("Enemy", 0, m.Active, m.Recovery, -1, m.Offset * size, m.Size * size, m.Damage, m.Knockback,
                m.HitStop, m.Trauma, 0f);
            attack.EditorSetUseAnimationEvents(false);
            BuilderUtils.EnsureFolder("Assets/_Project/Data/Attacks");
            AssetDatabase.CreateAsset(attack, path);
            return attack;
        }

        /// <summary>
        /// Keeps the moveset in sync with the mech: creates missing moves with starting values, refreshes clip
        /// lengths every build, and re-detects impact frames only for newly created moves (so hand-tuned
        /// impact values survive). Stats are seeded only when the tuning asset is created.
        /// </summary>
        private static EnemyTuning SeedTuning(Spec spec, float size)
        {
            bool created = AssetDatabase.LoadAssetAtPath<EnemyTuning>(spec.TuningPath) == null;
            BuilderUtils.EnsureFolder("Assets/_Project/Data/Enemies");
            var tuning = BuilderUtils.GetOrCreateAsset<EnemyTuning>(spec.TuningPath);
            if (created)
            {
                var so = new SerializedObject(tuning);
                so.FindProperty("displayName").stringValue = spec.DisplayName;
                so.FindProperty("hudColor").colorValue = spec.HudColor;
                so.FindProperty("maxHealth").floatValue = spec.MaxHealth;
                so.FindProperty("moveSpeed").floatValue = spec.MoveSpeed;
                so.FindProperty("reactiveGuardChance").floatValue = spec.GuardChance;
                so.FindProperty("shoveVelocity").vector2Value = spec.ShoveVelocity;
                // Bigger mechs need more room before they count as "touching" for the shove.
                so.FindProperty("pushContactDistance").floatValue = 1.3f * size;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var existing = tuning.Attacks ?? new EnemyAttackOption[0];
            var result = new List<EnemyAttackOption>(existing);
            foreach (var m in spec.Moves)
            {
                // The grunt keeps its original asset names (Grunt_Punch / Grunt_Kick).
                var attack = SeedAttack("Assets/_Project/Data/Attacks/" + spec.Name + "_" + m.Move + ".asset", m, size);
                var clip = MechAnimatorBuilder.FindClip(spec.RigFbx, m.Clip);
                float impact = m.LeapAirTime > 0f
                    ? MechAnimatorBuilder.DetectLandingNormalized(spec.RigFbx, clip)
                    : MechAnimatorBuilder.DetectImpactNormalized(spec.RigFbx, clip, m.IsKick ? FootBones : HandBones);
                Debug.Log($"[NRB] {spec.Name} {m.Move} impact detected at {impact:0.00} of {clip.length:0.00}s.");

                var option = result.Find(o => o.Name == m.Move);
                if (option == null)
                {
                    option = new EnemyAttackOption(m.Move, m.Clip, attack, m.Weight, m.Range * size, impact, clip.length);
                    if (m.LeapAirTime > 0f) option.EditorSetLeap(m.LeapAirTime, m.LeapMaxDistance);
                    result.Add(option);
                }
                else
                    option.EditorSetClipInfo(clip.length, impact, overwriteImpact: false);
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
