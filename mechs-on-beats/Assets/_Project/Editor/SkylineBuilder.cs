using NeonRhythmBrawl.FX;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// The neon city skyline (Art/Background/bg_skyline.png) as the far backdrop of street stages. "NRB/Stage 1/Add
    /// Skyline" adds it to the open scene (skips it if there) and lowers Stage 1's building fronts into a low street
    /// wall so the city shows above them (the camera's slight downward tilt only shows ~4.5 m up at the back of the
    /// street, so tall fronts hid everything behind them).
    /// </summary>
    public static class SkylineBuilder
    {
        public const string TexturePath = "Assets/_Project/Art/Background/bg_skyline.png";
        private const string MaterialPath = "Assets/_Project/Art/Materials/M_Skyline.mat";

        /// <summary>Street-wall heights for Stage 1's Building_1..8 (low enough for the skyline to show over them).</summary>
        internal static readonly float[] WallHeights = { 2.2f, 3.0f, 1.6f, 2.6f, 3.2f, 1.8f, 2.8f, 2.2f };

        [MenuItem("NRB/Stage 1/Add Skyline")]
        public static void AddToOpenScene()
        {
            if (Object.FindAnyObjectByType<SkylineBackdrop>() == null) Build();
            else Debug.Log("[NRB] Skyline already in the scene.");
            LowerBuildingFronts();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        /// <summary>Creates the skyline quad in the open scene.</summary>
        public static GameObject Build()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "Skyline";
            Object.DestroyImmediate(go.GetComponent<Collider>());
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = GetOrCreateMaterial();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            go.AddComponent<SkylineBackdrop>();
            Debug.Log("[NRB] Added the skyline backdrop. Tune it on its SkylineBackdrop component.");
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

        /// <summary>Stage 1's Building_N / Trim_N / Awning_N under Level/Backdrop become a low wall (x, z and width kept).</summary>
        private static void LowerBuildingFronts()
        {
            var backdrop = GameObject.Find("Level/Backdrop");
            if (backdrop == null) return;
            int changed = 0;
            for (int i = 0; i < WallHeights.Length; i++)
            {
                var building = backdrop.transform.Find("Building_" + (i + 1));
                if (building == null) continue;
                float h = WallHeights[i];
                Undo.RecordObject(building, "Lower building fronts");
                var p = building.position;
                var s = building.localScale;
                building.position = new Vector3(p.x, h / 2f - 0.5f, p.z);
                building.localScale = new Vector3(s.x, h, s.z);
                Move(backdrop.transform.Find("Trim_" + (i + 1)), h - 0.6f);
                Move(backdrop.transform.Find("Awning_" + (i + 1)), h * 0.45f);
                changed++;
            }
            if (changed > 0) Debug.Log($"[NRB] Lowered {changed} building fronts into a street wall so the skyline shows.");
        }

        private static void Move(Transform t, float y)
        {
            if (t == null) return;
            Undo.RecordObject(t, "Lower building fronts");
            t.position = new Vector3(t.position.x, y, t.position.z);
        }
    }
}
