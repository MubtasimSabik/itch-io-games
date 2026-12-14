using NeonRhythmBrawl.FX;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// The neon city skyline (Art/Background/bg_skyline.png) as the far backdrop of street stages: a world-space quad
    /// far behind the level (move and scale it by hand; <see cref="SkylineBackdrop"/> keeps the picture from stretching).
    /// "NRB/Stage 1/Add Skyline" adds one to the open scene if it has none.
    /// </summary>
    public static class SkylineBuilder
    {
        public const string TexturePath = "Assets/_Project/Art/Background/bg_skyline.png";
        private const string MaterialPath = "Assets/_Project/Art/Materials/M_Skyline.mat";

        [MenuItem("NRB/Stage 1/Add Skyline")]
        public static void AddToOpenScene()
        {
            if (Object.FindAnyObjectByType<SkylineBackdrop>() != null)
            {
                Debug.Log("[NRB] Skyline already in the scene.");
                return;
            }
            Build(new Vector3(76f, 12f, 100f), new Vector2(250f, 32f));
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        /// <summary>Creates the skyline quad at <paramref name="centre"/>, <paramref name="size"/> metres (width, height).</summary>
        public static GameObject Build(Vector3 centre, Vector2 size) =>
            BuildBackdrop("Skyline", TexturePath, MaterialPath, centre, size);

        /// <summary>
        /// A backdrop quad like the skyline for any picture: a world quad you move and scale by hand. With
        /// <paramref name="repeat"/> the picture repeats (mirrored, seamless) along the quad (the skyline); without it
        /// the picture is shown exactly once (the indoor halls: size the quad to the picture's proportions).
        /// <paramref name="tint"/> above 1 pushes the lines and lights into the bloom; <paramref name="beatPulse"/>
        /// brightens it on each beat. Both live on its SkylineBackdrop component afterwards.
        /// </summary>
        public static GameObject BuildBackdrop(string name, string texturePath, string materialPath, Vector3 centre, Vector2 size,
            bool repeat = true, float tint = 1f, float beatPulse = 0f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.position = centre;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = GetOrCreateMaterial(texturePath, materialPath, repeat);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            var backdrop = go.AddComponent<SkylineBackdrop>();
            var so = new SerializedObject(backdrop);
            so.FindProperty("repeat").boolValue = repeat;
            so.FindProperty("tint").colorValue = new Color(tint, tint, tint, 1f);
            so.FindProperty("beatPulse").floatValue = beatPulse;
            so.ApplyModifiedPropertiesWithoutUndo();
            backdrop.Refresh();
            return go;
        }

        private static Material GetOrCreateMaterial(string texturePath, string materialPath, bool repeat)
        {
            // Repeating: mirrored, so the sideways repeat has no seam. Shown once: clamped, so no edge bleeds in.
            var wrap = repeat ? TextureWrapMode.Mirror : TextureWrapMode.Clamp;
            var importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
            // Shown-once pictures keep their real size: the default import squashes a 1376x768 picture to 1024x1024.
            bool keepSize = !repeat && importer != null &&
                            (importer.npotScale != TextureImporterNPOTScale.None || importer.maxTextureSize < 2048);
            if (importer != null && (importer.wrapMode != wrap || keepSize))
            {
                importer.wrapMode = wrap;
                if (!repeat)
                {
                    importer.npotScale = TextureImporterNPOTScale.None;
                    importer.maxTextureSize = 2048;
                }
                importer.SaveAndReimport();
            }

            var mat = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(mat, materialPath);
            }
            mat.SetColor("_BaseColor", Color.white); // brightness lives on the SkylineBackdrop's tint
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
        }
    }
}
