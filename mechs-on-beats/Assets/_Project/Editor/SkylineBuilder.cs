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
        public static GameObject Build(Vector3 centre, Vector2 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "Skyline";
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.position = centre;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = GetOrCreateMaterial();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            go.AddComponent<SkylineBackdrop>();
            return go;
        }

        private static Material GetOrCreateMaterial()
        {
            // Mirrored repeat: the picture continues as its own mirror image, so the sideways repeat has no seam.
            var importer = AssetImporter.GetAtPath(TexturePath) as TextureImporter;
            if (importer != null && importer.wrapMode != TextureWrapMode.Mirror)
            {
                importer.wrapMode = TextureWrapMode.Mirror;
                importer.SaveAndReimport();
            }

            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(mat, MaterialPath);
            }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath));
            mat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
        }
    }
}
