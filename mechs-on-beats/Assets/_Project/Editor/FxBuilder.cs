using System.Collections.Generic;
using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Core;
using NeonRhythmBrawl.FX;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// The neon look and hit feel, built from code:
    /// - Prefabs/Scrap_Board / Scrap_Gear + ScrapSpawner: scrap knocked out of robots on staggers and on-beat hits.
    /// - Prefabs/HitSparks.prefab: three world-space particle systems driven by HitSparks.Emit (flash, debris, ring).
    /// - Art/PostFX/NeonPost.asset: Bloom, Vignette, Neutral tonemapping, Chromatic Aberration (pulsed on beat).
    /// - Scene services: HitAudio (Kenney SFX), BeatPulse, the global post Volume, camera post-processing on.
    /// NRB/Add Scene FX adds whatever is missing to the open scene without rebuilding it.
    /// </summary>
    public static class FxBuilder
    {
        public const string SparksPrefabPath = "Assets/_Project/Prefabs/HitSparks.prefab";
        private const string VfxMaterialFolder = "Assets/_Project/Art/Materials/VFX";
        private const string PostFolder = "Assets/_Project/Art/PostFX";
        private const string PostProfilePath = PostFolder + "/NeonPost.asset";
        private const string Sfx = "Assets/_Project/Audio/SFX/Impact/";
        private const string Vfx = "Assets/_Project/Art/VFX/";

        // ---------- Hit sparks ----------

        [MenuItem("NRB/Build Hit Sparks Prefab")]
        public static GameObject BuildSparksPrefab()
        {
            BuilderUtils.EnsureFolder(VfxMaterialFolder);
            var root = new GameObject("HitSparks");

            var flash = NewSystem(root.transform, "Flash",
                VfxMaterial("M_VFX_Flash", Vfx + "vfx_hit_spark_flipbook_4x2.png", 3f), 64);
            {
                var main = flash.main;
                main.startLifetime = 0.18f;
                main.startSpeed = 0f;
                main.startSize = 1.4f;
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                var sheet = flash.textureSheetAnimation;
                sheet.enabled = true;
                sheet.numTilesX = 4;
                sheet.numTilesY = 2;
                var size = flash.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.8f, 1f, 1.2f));
            }

            var debris = NewSystem(root.transform, "Debris",
                VfxMaterial("M_VFX_Debris", Vfx + "additive/vfx_04_glow_orb_add.png", 4f), 512);
            {
                var main = debris.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.4f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 13f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.25f);
                main.gravityModifier = 1.5f;
                var shape = debris.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.1f;
                var drag = debris.limitVelocityOverLifetime;
                drag.enabled = true;
                drag.drag = 4f;
                var r = debris.GetComponent<ParticleSystemRenderer>();
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.velocityScale = 0.06f;
                r.lengthScale = 1.5f;
            }

            var ring = NewSystem(root.transform, "Ring",
                VfxMaterial("M_VFX_Ring", Vfx + "additive/vfx_03_shockwave_ring_add.png", 2.5f), 32);
            {
                var main = ring.main;
                main.startLifetime = 0.3f;
                main.startSpeed = 0f;
                main.startSize = 2.5f;
                var size = ring.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.2f, 0f, 4f), new Keyframe(1f, 1f)));
            }

            var sparks = root.AddComponent<HitSparks>();
            BuilderUtils.SetRef(sparks, "flash", flash);
            BuilderUtils.SetRef(sparks, "debris", debris);
            BuilderUtils.SetRef(sparks, "ring", ring);

            BuilderUtils.EnsureFolder("Assets/_Project/Prefabs");
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, SparksPrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log("[NRB] Built " + SparksPrefabPath);
            return prefab;
        }

        /// <summary>A never-looping, never-auto-playing world-space system that only emits from code.</summary>
        private static ParticleSystem NewSystem(Transform parent, string name, Material material, int maxParticles)
        {
            var go = new GameObject(name, typeof(ParticleSystem));
            go.transform.SetParent(parent, false);
            var ps = go.GetComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;
            // Hit-stop freezes timeScale; sparks keep flying through it, which sells the impact.
            main.useUnscaledTime = true;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            var color = ps.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.4f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        private static Material VfxMaterial(string name, string texturePath, float intensity)
        {
            string path = VfxMaterialFolder + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("NeonRhythmBrawl/NeonAdditive"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
            mat.SetFloat("_Intensity", intensity);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ---------- Scrap (boards and gears knocked out of robots) ----------

        private const string ScrapModelFolder = "Assets/_Project/Art/Props/Debris/";
        private const string ScrapMaterialFolder = "Assets/_Project/Art/Materials/Scrap";
        private static readonly string[] ScrapModels = { "Collectible_Board", "Collectible_Gear" };

        /// <summary>
        /// Prefabs/Scrap_*.prefab from the Cyberpunk Game Kit collectibles: model centred on the root, a
        /// ScrapPiece with its lying-flat rotation, and a transparent copy of each material for the fade-out.
        /// </summary>
        [MenuItem("NRB/Build Scrap Prefabs")]
        public static ScrapPiece[] BuildScrapPrefabs()
        {
            BuilderUtils.EnsureFolder(ScrapMaterialFolder);
            var result = new List<ScrapPiece>();
            foreach (var name in ScrapModels)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ScrapModelFolder + name + ".fbx");
                if (asset == null)
                {
                    Debug.LogError("[NRB] Missing scrap model " + name);
                    continue;
                }

                var root = new GameObject("Scrap_" + name.Replace("Collectible_", ""));
                var model = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                model.transform.SetParent(root.transform, false);
                var renderers = model.GetComponentsInChildren<Renderer>();
                var bounds = renderers[0].bounds;
                foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                model.transform.localPosition = -bounds.center;

                // Lie flat: turn the thinnest axis to point up.
                Vector3 size = bounds.size;
                Vector3 rest = size.z <= size.x && size.z <= size.y ? new Vector3(90f, 0f, 0f)
                             : size.x <= size.y ? new Vector3(0f, 0f, 90f) : Vector3.zero;
                float thickness = Mathf.Min(size.x, Mathf.Min(size.y, size.z));

                var fades = new List<Object>();
                foreach (var r in renderers)
                {
                    r.shadowCastingMode = ShadowCastingMode.On;
                    foreach (var m in r.sharedMaterials) fades.Add(GetOrCreateFadeMaterial(m));
                }

                var piece = root.AddComponent<ScrapPiece>();
                BuilderUtils.SetRefArray(piece, "renderers", renderers);
                BuilderUtils.SetRefArray(piece, "fadeMaterials", fades.ToArray());
                var so = new SerializedObject(piece);
                so.FindProperty("restEuler").vector3Value = rest;
                so.FindProperty("restHalfHeight").floatValue = thickness * 0.5f;
                // The gear is a chunky solid next to the flat board; start it smaller so they read as similar.
                so.FindProperty("sizeMultiplier").floatValue = name.Contains("Gear") ? 0.6f : 1f;
                so.ApplyModifiedPropertiesWithoutUndo();

                string path = "Assets/_Project/Prefabs/" + root.name + ".prefab";
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
                Object.DestroyImmediate(root);
                result.Add(prefab.GetComponent<ScrapPiece>());
                Debug.Log("[NRB] Built " + path);
            }
            return result.ToArray();
        }

        /// <summary>URP Lit, transparent alpha-blended copy of an opaque material (no shadows) for fading.</summary>
        private static Material GetOrCreateFadeMaterial(Material src)
        {
            string path = ScrapMaterialFolder + "/M_Scrap_" + src.name + "_Fade.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(src);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = Shader.Find("Universal Render Pipeline/Lit");
            mat.SetColor("_BaseColor", src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : src.color);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.SetShaderPassEnabled("ShadowCaster", false);
            mat.SetShaderPassEnabled("DepthOnly", false);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ---------- Health pack ----------

        public const string HealthPackPrefabPath = "Assets/_Project/Prefabs/HealthPack.prefab";
        private const string HealthPackModel = "Assets/_Project/Art/Props/Pickups/Pickup_Health.fbx";

        /// <summary>Prefabs/HealthPack.prefab: the Cyberpunk kit's Pickup_Health, ~0.55 m, with a pickup trigger.</summary>
        [MenuItem("NRB/Build Health Pack Prefab")]
        public static NeonRhythmBrawl.Combat.HealthPack BuildHealthPackPrefab()
        {
            var root = new GameObject("HealthPack");
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(HealthPackModel));
            model.transform.SetParent(visual, false);
            var renderers = model.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            // Multiply, don't replace: the kit's FBX root carries its own x100 import scale.
            float scale = 0.55f / Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
            model.transform.localScale *= scale;
            model.transform.localPosition = -(bounds.center - root.transform.position) * scale;
            foreach (var r in renderers) r.shadowCastingMode = ShadowCastingMode.On;

            var trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 0.6f;
            var pack = root.AddComponent<NeonRhythmBrawl.Combat.HealthPack>();
            BuilderUtils.SetRef(pack, "visual", visual);

            BuilderUtils.EnsureFolder("Assets/_Project/Prefabs");
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, HealthPackPrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log("[NRB] Built " + HealthPackPrefabPath);
            return prefab.GetComponent<NeonRhythmBrawl.Combat.HealthPack>();
        }

        // ---------- Post-processing ----------

        public static VolumeProfile GetOrCreatePostProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostProfilePath);
            if (profile != null) return profile; // tuned by hand after creation
            BuilderUtils.EnsureFolder(PostFolder);
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, PostProfilePath);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.value = 1f;
            bloom.intensity.value = 1.4f;
            bloom.scatter.value = 0.65f;

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.value = 0.32f;
            vignette.smoothness.value = 0.45f;
            vignette.color.value = Color.black;

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.value = TonemappingMode.Neutral;

            var chroma = profile.Add<ChromaticAberration>(true);
            chroma.intensity.value = 0f;

            foreach (var component in profile.components)
            {
                component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(component, profile);
            }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        // ---------- Scene ----------

        /// <summary>Adds the FX services to the open scene (skips anything already there) and saves it.</summary>
        [MenuItem("NRB/Add Scene FX")]
        public static void AddSceneFxMenu()
        {
            AddSceneFx();
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        public static void AddSceneFx()
        {
            if (Object.FindAnyObjectByType<HitAudio>() == null)
            {
                var go = new GameObject("HitAudio");
                ApplyHitSoundSet(go.AddComponent<HitAudio>());
            }

            if (Object.FindAnyObjectByType<NeonRhythmBrawl.Combat.HealthPackSpawner>() == null)
            {
                var go = new GameObject("HealthPackSpawner");
                var spawner = go.AddComponent<NeonRhythmBrawl.Combat.HealthPackSpawner>();
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HealthPackPrefabPath);
                BuilderUtils.SetRef(spawner, "prefab", prefab != null ? prefab.GetComponent<NeonRhythmBrawl.Combat.HealthPack>() : BuildHealthPackPrefab());
                BuilderUtils.SetLayerMask(spawner, "ground", "Ground", "OneWay");
                BuilderUtils.SetRef(spawner, "pickupSound",
                    AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/Interface/confirmation_001.ogg"));
            }

            if (Object.FindAnyObjectByType<ScrapSpawner>() == null)
            {
                var go = new GameObject("ScrapSpawner");
                var spawner = go.AddComponent<ScrapSpawner>();
                // Reuse existing scrap prefabs (they may be hand-tuned); only build them if missing.
                var board = AssetDatabase.LoadAssetAtPath<ScrapPiece>("Assets/_Project/Prefabs/Scrap_Board.prefab");
                var gear = AssetDatabase.LoadAssetAtPath<ScrapPiece>("Assets/_Project/Prefabs/Scrap_Gear.prefab");
                Object[] pieces = board != null && gear != null ? new Object[] { board, gear } : BuildScrapPrefabs();
                BuilderUtils.SetRefArray(spawner, "prefabs", pieces);
                BuilderUtils.SetLayerMask(spawner, "ground", "Ground", "OneWay");
            }

            if (Object.FindAnyObjectByType<NeonRhythmBrawl.Combat.HitboxDebugView>() == null)
                new GameObject("HitboxDebugView").AddComponent<NeonRhythmBrawl.Combat.HitboxDebugView>();

            if (Object.FindAnyObjectByType<BeatPulse>() == null) new GameObject("BeatPulse").AddComponent<BeatPulse>();

            if (Object.FindAnyObjectByType<HitSparks>() == null)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SparksPrefabPath);
                if (prefab == null) prefab = BuildSparksPrefab();
                PrefabUtility.InstantiatePrefab(prefab);
            }

            if (Object.FindAnyObjectByType<OnBeatPostFX>() == null)
            {
                var go = new GameObject("PostFX");
                var volume = go.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.sharedProfile = GetOrCreatePostProfile();
                go.AddComponent<OnBeatPostFX>();
            }

            var cam = Camera.main;
            if (cam != null)
            {
                var data = cam.GetComponent<UniversalAdditionalCameraData>();
                if (data == null) data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                data.renderPostProcessing = true;
                cam.allowHDR = true;
                EditorUtility.SetDirty(data);
            }
        }

        /// <summary>
        /// The hit sound set. Every landed hit: Kenney `impactMetal_heavy` (robots, so metal). The player getting hit
        /// keeps a punchy thud so it reads differently. Developer-supplied sounds (Audio/SFX/Custom): on-beat layer,
        /// parry, and "combo landed" on top when Attack3 (the end of both combo routes) connects.
        /// </summary>
        public static void ApplyHitSoundSet(HitAudio audio)
        {
            BuilderUtils.SetRefArray(audio, "hits", Clips(Sfx, "impactMetal_heavy"));
            BuilderUtils.SetRefArray(audio, "playerHurt", Clips(Sfx, "impactMetal_heavy")); // same as landed hits (developer pick)
            BuilderUtils.SetRefArray(audio, "blocked", Clips(Sfx, "impactMetal_light"));
            BuilderUtils.SetRefArray(audio, "parried", new Object[] { Custom("parry") });
            BuilderUtils.SetRefArray(audio, "onBeatLayer", new Object[] { Custom("on_beat") });
            BuilderUtils.SetRefArray(audio, "comboLanded", new Object[] { Custom("combo_landing") });
            BuilderUtils.SetRefArray(audio, "finishers",
                new Object[] { AssetDatabase.LoadAssetAtPath<AttackData>(CombatDataBuilder.ComboPaths[CombatDataBuilder.ComboPaths.Length - 1]) });
            var so = new SerializedObject(audio);
            so.FindProperty("onBeatPitch").floatValue = 1f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static AudioClip Custom(string name) =>
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/Custom/" + name + ".wav");

        [MenuItem("NRB/Apply Hit Sound Set")]
        private static void ApplyHitSoundSetMenu()
        {
            var audio = Object.FindAnyObjectByType<HitAudio>();
            if (audio == null) { Debug.LogWarning("[NRB] No HitAudio in the open scene."); return; }
            ApplyHitSoundSet(audio);
            EditorSceneManager.MarkSceneDirty(audio.gameObject.scene);
            EditorSceneManager.SaveScene(audio.gameObject.scene);
            Debug.Log("[NRB] Hit sound set applied.");
        }

        private const string SciFi = "Assets/_Project/Audio/SFX/SciFi/";

        private static Object[] Clips(string folder, string prefix)
        {
            var list = new List<Object>();
            for (int i = 0; i < 10; i++)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(folder + prefix + "_" + i.ToString("000") + ".ogg");
                if (clip != null) list.Add(clip);
            }
            if (list.Count == 0) Debug.LogWarning("[NRB] No SFX found for " + prefix);
            return list.ToArray();
        }
    }
}
