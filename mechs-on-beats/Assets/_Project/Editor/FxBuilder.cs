using System.Collections.Generic;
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
    /// - NeonLit materials for imported characters (dark base, neon rim, glowing accents), see <see cref="ApplyNeonMaterials"/>.
    /// - Prefabs/HitSparks.prefab: three world-space particle systems driven by HitSparks.Emit (flash, debris, ring).
    /// - Art/PostFX/NeonPost.asset: Bloom, Vignette, Neutral tonemapping, Chromatic Aberration (pulsed on beat).
    /// - Scene services: HitAudio (Kenney SFX), BeatPulse, the global post Volume, camera post-processing on.
    /// NRB/Add Scene FX adds whatever is missing to the open scene without rebuilding it.
    /// </summary>
    public static class FxBuilder
    {
        public const string SparksPrefabPath = "Assets/_Project/Prefabs/HitSparks.prefab";
        private const string NeonMaterialFolder = "Assets/_Project/Art/Materials/Neon";
        private const string VfxMaterialFolder = "Assets/_Project/Art/Materials/VFX";
        private const string PostFolder = "Assets/_Project/Art/PostFX";
        private const string PostProfilePath = PostFolder + "/NeonPost.asset";
        private const string Sfx = "Assets/_Project/Audio/SFX/Impact/";
        private const string Vfx = "Assets/_Project/Art/VFX/";

        public static readonly Color PlayerNeon = BuilderUtils.Hex("#00F0FF");
        public static readonly Color GruntNeon = BuilderUtils.Hex("#FF2BD6");
        private static readonly Color Navy = BuilderUtils.Hex("#0B0A1F");

        // ---------- Characters ----------

        /// <summary>
        /// Swaps every material on the model's renderers for a NeonLit copy (one asset per source material, named
        /// prefix_source): source colour darkened toward navy, rim in <paramref name="neon"/>, and materials whose
        /// name contains one of <paramref name="glowNames"/> glow in the neon colour.
        /// </summary>
        public static void ApplyNeonMaterials(GameObject model, string prefix, Color neon, params string[] glowNames)
        {
            BuilderUtils.EnsureFolder(NeonMaterialFolder);
            var shader = Shader.Find("NeonRhythmBrawl/NeonLit");
            var made = new Dictionary<Material, Material>();

            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                var mats = renderer.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var src = mats[i];
                    if (src == null) continue;
                    if (src.shader == shader) continue; // already neon (rebuild on an existing prefab)
                    if (!made.TryGetValue(src, out var neonMat))
                    {
                        neonMat = GetOrCreateNeon(prefix + "_" + src.name, src, neon, IsGlow(src.name, glowNames));
                        made[src] = neonMat;
                    }
                    mats[i] = neonMat;
                }
                renderer.sharedMaterials = mats;
            }
        }

        private static bool IsGlow(string name, string[] glowNames)
        {
            foreach (var g in glowNames)
                if (name.IndexOf(g, System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        private static Material GetOrCreateNeon(string name, Material src, Color neon, bool glow)
        {
            string path = NeonMaterialFolder + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("NeonRhythmBrawl/NeonLit"));
                AssetDatabase.CreateAsset(mat, path);
                // Only seeded on creation: after that the material is the developer's to tune.
                Color baseCol = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : src.color;
                mat.SetColor("_BaseColor", Color.Lerp(baseCol * 0.35f, Navy, 0.25f));
                mat.SetColor("_RimColor", neon);
                mat.SetFloat("_RimPower", 3f);
                mat.SetFloat("_RimIntensity", 1.8f);
                mat.SetColor("_EmissionColor", glow ? neon * 1.2f : Color.black);
                mat.SetFloat("_Pulse", glow ? 1f : 0.6f);
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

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
                var audio = go.AddComponent<HitAudio>();
                BuilderUtils.SetRefArray(audio, "lightHits", Clips("impactPunch_medium"));
                BuilderUtils.SetRefArray(audio, "heavyHits", Clips("impactPunch_heavy"));
                BuilderUtils.SetRefArray(audio, "playerHurt", Clips("impactSoft_heavy"));
                BuilderUtils.SetRefArray(audio, "blocked", Clips("impactMetal_medium"));
                BuilderUtils.SetRefArray(audio, "parried", Clips("impactBell_heavy"));
                BuilderUtils.SetRefArray(audio, "onBeatLayer", Clips("impactPlate_light"));
            }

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

        private static Object[] Clips(string prefix)
        {
            var list = new List<Object>();
            for (int i = 0; i < 10; i++)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + prefix + "_" + i.ToString("000") + ".ogg");
                if (clip != null) list.Add(clip);
            }
            if (list.Count == 0) Debug.LogWarning("[NRB] No SFX found for " + prefix);
            return list.ToArray();
        }
    }
}
